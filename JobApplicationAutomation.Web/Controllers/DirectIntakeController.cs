using System.Text.Json;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

public class DirectIntakeController : Controller
{
    private readonly JobApplicationDbContext _context;
    private readonly IManualJobPostingExtractionService _extractionService;
    private readonly IJobOpportunityEvaluationProcessingService _evaluationService;
    private readonly ILogger<DirectIntakeController> _logger;

    public DirectIntakeController(
        JobApplicationDbContext context,
        IManualJobPostingExtractionService extractionService,
        IJobOpportunityEvaluationProcessingService evaluationService,
        ILogger<DirectIntakeController> logger)
    {
        _context = context;
        _extractionService = extractionService;
        _evaluationService = evaluationService;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Create() => View(new DirectJobIntakeViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        DirectJobIntakeViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        string? sourceUrl = model.PostingUrl?.Trim();
        if (!string.IsNullOrWhiteSpace(sourceUrl) &&
            (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var sourceUri) ||
             (sourceUri.Scheme != Uri.UriSchemeHttp && sourceUri.Scheme != Uri.UriSchemeHttps) ||
             !string.IsNullOrEmpty(sourceUri.UserInfo)))
        {
            ModelState.AddModelError(nameof(model.PostingUrl),
                "Enter a valid HTTP or HTTPS job posting URL.");
            return View(model);
        }

        try
        {
            var extracted = await _extractionService.ExtractAsync(
                model.RawJobDescription.Trim(), sourceUrl, string.Empty, string.Empty,
                cancellationToken);

            if (string.IsNullOrWhiteSpace(extracted.JobTitle))
            {
                ModelState.AddModelError(nameof(model.RawJobDescription),
                    "The supplied content did not contain a recognizable job title. Please provide more of the job description.");
                return View(model);
            }

            string postingUrl = FirstNonEmpty(extracted.PostingUrl, sourceUrl);
            if (!string.IsNullOrWhiteSpace(postingUrl) &&
                (!Uri.TryCreate(postingUrl, UriKind.Absolute, out var extractedUri) ||
                 (extractedUri.Scheme != Uri.UriSchemeHttp && extractedUri.Scheme != Uri.UriSchemeHttps)))
            {
                // Do not persist a URL inferred or returned in an invalid form.
                postingUrl = string.Empty;
            }

            // Avoid creating a second application for the same known posting.
            var existingOpportunity = await FindExistingOpportunityAsync(
                postingUrl, extracted.JobTitle, extracted.CompanyName, cancellationToken);
            if (existingOpportunity != null)
            {
                var existingApplication = await _context.JobApplications
                    .Where(a => a.JobOpportunityId == existingOpportunity.Id)
                    .OrderByDescending(a => a.CreatedDate)
                    .FirstOrDefaultAsync(cancellationToken);

                if (existingApplication != null)
                {
                    TempData["Warning"] = "An application for this posting already exists. The existing application has been opened.";
                    return RedirectToAction("Details", "JobApplication", new { id = existingApplication.Id });
                }
            }

            string sourceKey = "DIRECT:" + Guid.NewGuid().ToString("N");
            string fullDescription = FirstNonEmpty(extracted.FullJobDescription, model.RawJobDescription.Trim());
            var opportunity = new ExtractedJobOpportunity
            {
                JobTitle = Limit(extracted.JobTitle, 250),
                CompanyName = Limit(extracted.CompanyName, 200),
                Location = Limit(extracted.Location, 250),
                WorkArrangement = Limit(FirstNonEmpty(extracted.WorkArrangement, "Unknown"), 50),
                EmploymentType = Limit(extracted.EmploymentType, 100),
                SalaryRange = Limit(extracted.SalaryRange, 150),
                JobDescription = fullDescription,
                FullJobDescription = fullDescription,
                PostingUrl = Limit(postingUrl, 2000),
                FinalPostingUrl = Limit(postingUrl, 2000),
                ApplyUrl = Limit(FirstNonEmpty(extracted.ApplyUrl, postingUrl), 2000),
                Source = "DirectIntake",
                // Existing schema requires a source key. DIRECT: is an internal correlation key,
                // not a Gmail message ID; Source identifies the actual intake channel.
                SourceEmailId = sourceKey,
                ExtractionConfidence = extracted.ExtractionConfidence,
                ExtractionStatus = "Approved",
                ReviewNotes = "Created through Direct Job Intake. User supplied the posting directly; normal Gmail extraction and opportunity approval were bypassed.",
                DateExtracted = DateTime.UtcNow,
                DateReviewed = DateTime.UtcNow,
                ResearchStatus = "PendingResearch",
                ResearchNotes = "Direct intake completed AI extraction and professional-fit evaluation. Automated employer/posting research was not run."
            };

            _context.ExtractedJobOpportunities.Add(opportunity);
            await _context.SaveChangesAsync(cancellationToken);

            // Evaluation is retained as an advisory result. The user's selected policy is
            // to create an application regardless of the recommendation returned by AI.
            var evaluation = await _evaluationService.EvaluateOpportunityAsync(
                opportunity.Id, cancellationToken);

            if (!evaluation.Success)
            {
                TempData["Error"] = "The posting was extracted and saved as an approved opportunity, but AI evaluation did not complete. No application was created yet. Error: " + evaluation.Message;
                return RedirectToAction("Details", "ExtractedJobOpportunities", new { id = opportunity.Id });
            }

            // The AI's ApplicationDecision remains unchanged. Application creation is
            // intentionally independent of that recommendation per the user's instruction.
            var executionStrategy = _context.Database.CreateExecutionStrategy();
            int applicationId = await executionStrategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

                var persisted = await _context.ExtractedJobOpportunities
                    .FirstAsync(x => x.Id == opportunity.Id, cancellationToken);

                var jobOpportunity = new JobOpportunity
                {
                    JobTitle = persisted.JobTitle,
                    CompanyName = persisted.CompanyName,
                    Location = persisted.Location,
                    EmploymentType = persisted.EmploymentType,
                    WorkArrangement = persisted.WorkArrangement,
                    SalaryRange = persisted.SalaryRange,
                    JobDescription = persisted.FullJobDescription,
                    PostingUrl = Limit(FirstNonEmpty(persisted.FinalPostingUrl, persisted.PostingUrl), 2000),
                    Source = "DirectIntake",
                    SourceEmailId = persisted.SourceEmailId,
                    MatchScore = ReadMatchScore(persisted.AiEvaluation),
                    AiEvaluation = persisted.AiEvaluation,
                    Status = "New",
                    DateDiscovered = persisted.DateExtracted,
                    DateReviewed = persisted.DateReviewed,
                    CreatedDate = DateTime.UtcNow
                };

                _context.JobOpportunities.Add(jobOpportunity);
                await _context.SaveChangesAsync(cancellationToken);

                var application = new JobApplication
                {
                    JobOpportunityId = jobOpportunity.Id,
                    ApplicationStatus = "Not Applied",
                    ApplicationUrl = Limit(FirstNonEmpty(persisted.ApplyUrl, persisted.FinalPostingUrl, persisted.PostingUrl), 2000),
                    CreatedDate = DateTime.UtcNow,
                    Notes = "Created through Direct Job Intake. AI evaluation is advisory; the user elected to create an application regardless of its recommendation."
                };

                _context.JobApplications.Add(application);
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return application.Id;
            });

            TempData["SuccessMessage"] = "The job description was analyzed, an approved opportunity was created, and a new application is ready for tailored resume and cover-letter generation. No application was submitted to the employer.";
            return RedirectToAction("Details", "JobApplication", new { id = applicationId });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Direct job intake failed.");
            ModelState.AddModelError(string.Empty,
                "Unable to complete direct job intake. " + ex.Message);
            return View(model);
        }
    }

    private async Task<JobOpportunity?> FindExistingOpportunityAsync(
        string postingUrl, string jobTitle, string companyName,
        CancellationToken cancellationToken)
    {
        var candidates = await _context.JobOpportunities
            .AsNoTracking()
            .Where(x => x.PostingUrl != string.Empty || x.JobTitle == jobTitle)
            .ToListAsync(cancellationToken);

        string Normalize(string? value) => string.Join(" ",
            (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Trim().ToLowerInvariant();

        return candidates.FirstOrDefault(x =>
            (!string.IsNullOrWhiteSpace(postingUrl) &&
             string.Equals(Normalize(x.PostingUrl), Normalize(postingUrl), StringComparison.Ordinal)) ||
            (!string.IsNullOrWhiteSpace(companyName) &&
             Normalize(x.JobTitle) == Normalize(jobTitle) &&
             Normalize(x.CompanyName) == Normalize(companyName)));
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim() ?? string.Empty;

    private static string Limit(string? value, int maximumLength)
    {
        string normalized = value?.Trim() ?? string.Empty;
        return normalized.Length <= maximumLength
            ? normalized
            : normalized[..maximumLength];
    }

    private static int? ReadMatchScore(string? evaluationJson)
    {
        if (string.IsNullOrWhiteSpace(evaluationJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(evaluationJson);
            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (property.Name.Equals("professionalMatchScore", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.TryGetInt32(out int score))
                    return Math.Clamp(score, 0, 100);
            }
        }
        catch (JsonException) { }
        return null;
    }
}
