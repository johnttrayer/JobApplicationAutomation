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

        foreach (var opportunity in extraction.Opportunities)
        {
            var postingUrl = opportunity.PostingUrl?.Trim() ?? string.Empty;
            var jobTitle = opportunity.JobTitle?.Trim() ?? string.Empty;
            var companyName = opportunity.CompanyName?.Trim() ?? string.Empty;

            // Check for an existing opportunity from this email
            // Build normalized keys for duplicate detection.
            if (string.IsNullOrWhiteSpace(jobTitle) ||
                string.IsNullOrWhiteSpace(companyName))
            {
                result.DuplicatesSkipped++;
                continue;
            }

            var titleCompanyKey =
                $"{jobTitle.ToUpperInvariant()}\u001F{companyName.ToUpperInvariant()}";

            // Check whether this opportunity has already appeared
            // in the current extraction results.
            var duplicateInCurrentExtraction =
                (!string.IsNullOrWhiteSpace(postingUrl) &&
                 seenPostingUrls.Contains(postingUrl)) ||
                seenTitleCompanyKeys.Contains(titleCompanyKey);

            // Record this opportunity so subsequent results
            // can be checked against it, even if it already exists
            // in the database.
            if (!string.IsNullOrWhiteSpace(postingUrl))
            {
                seenPostingUrls.Add(postingUrl);
            }

            seenTitleCompanyKeys.Add(titleCompanyKey);

            var duplicateExists = duplicateInCurrentExtraction;

            // Check the database only if this is not already
            // a duplicate within the current extraction.
            if (!duplicateExists &&
                !string.IsNullOrWhiteSpace(postingUrl))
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

            // Fall back to matching normalized title and company.
            if (!duplicateExists)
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
                SalaryRange = opportunity.SalaryRange,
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
