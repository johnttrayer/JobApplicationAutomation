using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Services.Services;

public class JobOpportunityExtractionProcessingService
    : IJobOpportunityExtractionProcessingService
{
    private readonly JobApplicationDbContext _dbContext;
    private readonly IJobOpportunityExtractionService _extractionService;

    public JobOpportunityExtractionProcessingService(
        JobApplicationDbContext dbContext,
        IJobOpportunityExtractionService extractionService)
    {
        _dbContext = dbContext;
        _extractionService = extractionService;
    }

    public async Task<JobOpportunityExtractionProcessResult>
        ExtractAndSaveAsync(
            int gmailMessageRecordId,
            CancellationToken cancellationToken = default)
    {
        // Track the local Gmail record so extraction outcome can be persisted.
        // This does not update or modify the message in Gmail.
        var message = await _dbContext.GmailMessages
            .FirstOrDefaultAsync(
                m => m.Id == gmailMessageRecordId,
                cancellationToken);

        if (message == null)
        {
            throw new InvalidOperationException(
                $"Gmail message record {gmailMessageRecordId} was not found.");
        }

        if (message.TriageStatus != "Relevant")
        {
            throw new InvalidOperationException(
                "Only Gmail messages marked Relevant can be processed for " +
                "job extraction. Current triage status: " +
                $"{message.TriageStatus}.");
        }

        if (!message.IsProcessed ||
            message.MessageCategory is not ("Job Posting" or "Recruiter Outreach"))
        {
            throw new InvalidOperationException(
                "Only classified Job Posting or Recruiter Outreach messages " +
                "marked Relevant can be processed for job extraction.");
        }

        var result = new JobOpportunityExtractionProcessResult
        {
            GmailMessageRecordId = message.Id,
            SourceEmailId = message.GmailMessageId,
            EmailSubject = message.Subject
        };

        JobOpportunityExtractionResult extraction;

        try
        {
            extraction = await _extractionService.ExtractOpportunitiesAsync(
                message.Subject,
                message.From,
                message.Body,
                cancellationToken,
                message.Id);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            message.OpportunityExtractionStatus = "Failed";
            message.OpportunityExtractionSummary =
                "Extraction failed. Review the application logs before retrying.";
            message.DateOpportunityExtractionProcessed = DateTime.UtcNow;

            // Persist the failure state even if the web request is ending.
            await _dbContext.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        result.OpportunitiesExtracted = extraction.Opportunities.Count;

        // Track duplicates within this extraction operation.
        // These sets prevent duplicate opportunities from being added
        // before the database changes are saved.
        var seenPostingUrls = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var seenTitleCompanyKeys = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        // When the recruiter does not disclose the client and no posting URL
        // is available, only suppress a repeat from this same source email.
        // A title-only match across different emails is not reliable enough:
        // recruiters routinely advertise confidential client opportunities.
        var seenSameEmailUnknownCompanyTitleKeys = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var opportunity in extraction.Opportunities)
        {
            var postingUrl = opportunity.PostingUrl?.Trim() ?? string.Empty;
            var jobTitle = opportunity.JobTitle?.Trim() ?? string.Empty;
            var companyName = opportunity.CompanyName?.Trim() ?? string.Empty;

            // A job title is essential to create a useful opportunity.
            // CompanyName is intentionally allowed to be empty because
            // recruiter emails often withhold the end-client's identity.
            if (string.IsNullOrWhiteSpace(jobTitle))
            {
                result.DuplicatesSkipped++;
                continue;
            }

            var hasCompanyName = !string.IsNullOrWhiteSpace(companyName);
            var hasPostingUrl = !string.IsNullOrWhiteSpace(postingUrl);
            var titleCompanyKey = hasCompanyName
                ? $"{jobTitle.ToUpperInvariant()}\u001F{companyName.ToUpperInvariant()}"
                : string.Empty;
            var sameEmailUnknownCompanyTitleKey =
                $"{message.GmailMessageId}\u001F{jobTitle.ToUpperInvariant()}";

            // Prefer URL identity. Use title + company only when the
            // employer is actually known. For undisclosed clients without
            // URLs, use title + source email to prevent a retry of this
            // same email from creating another copy.
            var duplicateInCurrentExtraction =
                (hasPostingUrl && seenPostingUrls.Contains(postingUrl)) ||
                (hasCompanyName && seenTitleCompanyKeys.Contains(titleCompanyKey)) ||
                (!hasCompanyName && !hasPostingUrl &&
                 seenSameEmailUnknownCompanyTitleKeys.Contains(
                     sameEmailUnknownCompanyTitleKey));

            if (hasPostingUrl)
            {
                seenPostingUrls.Add(postingUrl);
            }

            if (hasCompanyName)
            {
                seenTitleCompanyKeys.Add(titleCompanyKey);
            }
            else if (!hasPostingUrl)
            {
                seenSameEmailUnknownCompanyTitleKeys.Add(
                    sameEmailUnknownCompanyTitleKey);
            }

            var duplicateExists = duplicateInCurrentExtraction;

            // Exact posting URL is the strongest cross-record duplicate key.
            if (!duplicateExists && hasPostingUrl)
            {
                duplicateExists = await _dbContext.ExtractedJobOpportunities
                    .AnyAsync(
                        existing => existing.PostingUrl == postingUrl,
                        cancellationToken);

                if (!duplicateExists)
                {
                    duplicateExists = await _dbContext.JobOpportunities
                        .AnyAsync(
                            existing => existing.PostingUrl == postingUrl,
                            cancellationToken);
                }
            }

            // Fall back to title + company only when the employer is known.
            // Never use a title-only cross-email match for confidential
            // recruiter submissions; it can hide a legitimate opportunity.
            if (!duplicateExists && hasCompanyName)
            {
                duplicateExists =
                    await _dbContext.ExtractedJobOpportunities.AnyAsync(
                        existing =>
                            existing.JobTitle.ToLower() == jobTitle.ToLower() &&
                            existing.CompanyName.ToLower() == companyName.ToLower(),
                        cancellationToken);

                if (!duplicateExists)
                {
                    duplicateExists =
                        await _dbContext.JobOpportunities.AnyAsync(
                            existing =>
                                existing.JobTitle.ToLower() == jobTitle.ToLower() &&
                                existing.CompanyName.ToLower() == companyName.ToLower(),
                            cancellationToken);
                }
            }

            // For an undisclosed client with no URL, suppress only a previous
            // record extracted from this exact Gmail message. This protects
            // against reprocessing the same email without conflating other
            // recruiters' opportunities with the same job title.
            if (!duplicateExists && !hasCompanyName && !hasPostingUrl)
            {
                duplicateExists =
                    await _dbContext.ExtractedJobOpportunities.AnyAsync(
                        existing =>
                            existing.SourceEmailId == message.GmailMessageId &&
                            existing.JobTitle.ToLower() == jobTitle.ToLower() &&
                            existing.CompanyName == string.Empty,
                        cancellationToken);

                if (!duplicateExists)
                {
                    duplicateExists =
                        await _dbContext.JobOpportunities.AnyAsync(
                            existing =>
                                existing.SourceEmailId == message.GmailMessageId &&
                                existing.JobTitle.ToLower() == jobTitle.ToLower() &&
                                existing.CompanyName == string.Empty,
                            cancellationToken);
                }
            }

            if (duplicateExists)
            {
                result.DuplicatesSkipped++;
                continue;
            }

            var extractedOpportunity = new ExtractedJobOpportunity
            {
                JobTitle = jobTitle,
                CompanyName = companyName,
                Location = opportunity.Location,
                EmploymentType = opportunity.EmploymentType,
                WorkArrangement = opportunity.WorkArrangement,
                // ExtractedJobOpportunities.SalaryRange is nvarchar(150).
                // Keep only the salary paragraph and enforce the database limit
                // so malformed/over-inclusive model output cannot fail the batch.
                SalaryRange = NormalizeSalaryRange(opportunity.SalaryRange),
                JobDescription = opportunity.JobDescription,
                PostingUrl = postingUrl,
                Source = DetermineSource(message.From),
                SourceEmailId = message.GmailMessageId,
                ExtractionConfidence = opportunity.ExtractionConfidence,
                AiEvaluation = opportunity.AiEvaluation,
                ExtractionStatus = "PendingReview",
                DateExtracted = DateTime.UtcNow
            };

            _dbContext.ExtractedJobOpportunities.Add(extractedOpportunity);
            result.OpportunitiesSaved++;
        }

        if (result.OpportunitiesExtracted > 0)
        {
            result.ExtractionStatus = "OpportunitiesFound";
            result.ExtractionSummary =
                $"{result.OpportunitiesExtracted} job opportunity(ies) identified; " +
                $"{result.OpportunitiesSaved} saved and " +
                $"{result.DuplicatesSkipped} duplicate(s) skipped.";
        }
        else
        {
            result.ExtractionStatus = "NoOpportunity";
            result.ExtractionSummary =
                string.IsNullOrWhiteSpace(extraction.NoOpportunityReason)
                    ? "No specific job opening was identified in this email."
                    : extraction.NoOpportunityReason.Trim();
        }

        message.OpportunityExtractionStatus = result.ExtractionStatus;
        message.OpportunityExtractionSummary =
            result.ExtractionSummary.Length <= 2000
                ? result.ExtractionSummary
                : result.ExtractionSummary[..2000];
        message.DateOpportunityExtractionProcessed = DateTime.UtcNow;

        // Save both the extraction outcome and any extracted opportunities.
        await _dbContext.SaveChangesAsync(cancellationToken);

        return result;
    }

    private static string NormalizeSalaryRange(string? salaryRange)
    {
        if (string.IsNullOrWhiteSpace(salaryRange))
            return string.Empty;

        var normalized = salaryRange.Replace("\r\n", "\n").Trim();

        // The extraction model occasionally includes the paragraph following
        // the compensation details. SalaryRange should contain compensation
        // only, so discard subsequent paragraphs before applying the limit.
        var firstParagraph = normalized
            .Split("\n\n", 2, StringSplitOptions.None)[0]
            .Trim();

        if (firstParagraph.Length <= 150)
            return firstParagraph;

        // Preserve a complete word where possible while guaranteeing that the
        // value fits the nvarchar(150) column.
        var truncated = firstParagraph[..150];
        var lastSpace = truncated.LastIndexOfAny(new[] { ' ', '\t', '\n' });

        if (lastSpace > 0)
            truncated = truncated[..lastSpace];

        return truncated.Trim();
    }

    private static string DetermineSource(string from)
    {
        if (from.Contains("indeed", StringComparison.OrdinalIgnoreCase))
            return "Indeed";

        if (from.Contains("linkedin", StringComparison.OrdinalIgnoreCase))
            return "LinkedIn";

        if (from.Contains("ziprecruiter", StringComparison.OrdinalIgnoreCase))
            return "ZipRecruiter";

        if (from.Contains("glassdoor", StringComparison.OrdinalIgnoreCase))
            return "Glassdoor";

        return "Email";
    }
}
