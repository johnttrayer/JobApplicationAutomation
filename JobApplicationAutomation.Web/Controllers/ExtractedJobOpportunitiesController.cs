
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Services;
using JobApplicationAutomation.Services.Browser;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using JobApplicationAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;


namespace JobApplicationAutomation.Web.Controllers;

public class ExtractedJobOpportunitiesController : Controller
{
    private readonly JobApplicationDbContext _context;
    private readonly JobPostingResearchProcessingService _researchProcessingService;
    private readonly PersistentBrowserService _browserService;
    private readonly IConfiguration _configuration;
    private readonly IJobOpportunityEvaluationProcessingService _evaluationProcessingService;
    private readonly IManualJobPostingExtractionService _manualPostingExtractionService;

    public ExtractedJobOpportunitiesController(
        JobApplicationDbContext context,
        JobPostingResearchProcessingService researchProcessingService,
        PersistentBrowserService browserService,
        IConfiguration configuration,
        IJobOpportunityEvaluationProcessingService evaluationProcessingService,
        IManualJobPostingExtractionService manualPostingExtractionService)
    {
        _context = context;
        _researchProcessingService = researchProcessingService;
        _browserService = browserService;
        _configuration = configuration;
        _evaluationProcessingService = evaluationProcessingService;
        _manualPostingExtractionService = manualPostingExtractionService;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? workArrangement,
        string? applicationDecision,
        string? extractionStatus,
        string? researchStatus,
        string? evaluationStatus,
        string? sortBy = "date",
        string? sortOrder = "desc",
        int page = 1)
    {
        // Keep summary counts independent of the active filters.
        ViewBag.TotalCount = await _context.ExtractedJobOpportunities.CountAsync();
        ViewBag.PendingReviewCount = await _context.ExtractedJobOpportunities
            .CountAsync(j => j.ExtractionStatus == "PendingReview");
        ViewBag.ApprovedCount = await _context.ExtractedJobOpportunities
            .CountAsync(j => j.ExtractionStatus == "Approved");
        ViewBag.RejectedCount = await _context.ExtractedJobOpportunities
            .CountAsync(j => j.ExtractionStatus == "Rejected");

        var query = _context.ExtractedJobOpportunities
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string searchTerm = search.Trim();

            query = query.Where(j =>
                j.JobTitle.Contains(searchTerm) ||
                j.CompanyName.Contains(searchTerm) ||
                j.Location.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(workArrangement))
        {
            query = query.Where(j => j.WorkArrangement == workArrangement);
        }

        if (!string.IsNullOrWhiteSpace(applicationDecision))
        {
            query = query.Where(j =>
                j.ApplicationDecision == applicationDecision);
        }

        if (!string.IsNullOrWhiteSpace(extractionStatus))
        {
            query = query.Where(j =>
                j.ExtractionStatus == extractionStatus);
        }

        if (!string.IsNullOrWhiteSpace(researchStatus))
        {
            query = query.Where(j =>
                j.ResearchStatus == researchStatus);
        }

        if (evaluationStatus == "Evaluated")
        {
            query = query.Where(j => j.AiEvaluation != null && j.AiEvaluation != "");
        }
        else if (evaluationStatus == "NotEvaluated")
        {
            query = query.Where(j => j.AiEvaluation == null || j.AiEvaluation == "");
        }

        var opportunities = await query.ToListAsync();

        // Scores are stored in the evaluation JSON, so score sorting is
        // performed after the filtered records are loaded.
        if (sortBy == "professional")
        {
            opportunities = sortOrder == "asc"
                ? opportunities
                    .OrderByDescending(j => GetEvaluationScore(j.AiEvaluation, true).HasValue)
                    .ThenBy(j => GetEvaluationScore(j.AiEvaluation, true))
                    .ToList()
                : opportunities
                    .OrderByDescending(j => GetEvaluationScore(j.AiEvaluation, true))
                    .ToList();
        }
        else if (sortBy == "feasibility")
        {
            opportunities = sortOrder == "asc"
                ? opportunities
                    .OrderByDescending(j => GetEvaluationScore(j.AiEvaluation, false).HasValue)
                    .ThenBy(j => GetEvaluationScore(j.AiEvaluation, false))
                    .ToList()
                : opportunities
                    .OrderByDescending(j => GetEvaluationScore(j.AiEvaluation, false))
                    .ToList();
        }
        else
        {
            opportunities = (sortBy, sortOrder) switch
            {
                ("company", "asc") => opportunities
                    .OrderBy(j => j.CompanyName).ThenBy(j => j.JobTitle).ToList(),
                ("company", _) => opportunities
                    .OrderByDescending(j => j.CompanyName).ThenBy(j => j.JobTitle).ToList(),
                ("title", "asc") => opportunities
                    .OrderBy(j => j.JobTitle).ThenBy(j => j.CompanyName).ToList(),
                ("title", _) => opportunities
                    .OrderByDescending(j => j.JobTitle).ThenBy(j => j.CompanyName).ToList(),
                ("date", "asc") => opportunities
                    .OrderBy(j => j.DateExtracted).ToList(),
                _ => opportunities
                    .OrderByDescending(j => j.DateExtracted).ToList()
            };
        }

        const int pageSize = 25;
        var filteredCount = opportunities.Count;
        var totalPages = (int)Math.Ceiling(filteredCount / (double)pageSize);
        page = Math.Clamp(page, 1, Math.Max(totalPages, 1));
        var pagedOpportunities = opportunities
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        ViewBag.Search = search ?? string.Empty;
        ViewBag.WorkArrangement = workArrangement ?? string.Empty;
        ViewBag.WorkArrangements = await _context.ExtractedJobOpportunities
            .AsNoTracking()
            .Where(j => j.WorkArrangement != null && j.WorkArrangement != "")
            .Select(j => j.WorkArrangement!)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync();
        ViewBag.ApplicationDecision = applicationDecision ?? string.Empty;
        ViewBag.ExtractionStatus = extractionStatus ?? string.Empty;
        ViewBag.ResearchStatus = researchStatus ?? string.Empty;
        ViewBag.EvaluationStatus = evaluationStatus ?? string.Empty;
        ViewBag.SortBy = sortBy ?? "date";
        ViewBag.SortOrder = sortOrder ?? "desc";
        ViewBag.FilteredCount = filteredCount;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalPages = totalPages;

        return View(pagedOpportunities);
    }

    public async Task<IActionResult> DecisionDashboard(
        string? decision,
        string? search)
    {
        var allOpportunities = _context.ExtractedJobOpportunities.AsNoTracking();

        // Counts are global and remain unchanged when the dashboard is filtered.
        var model = new OpportunityDecisionDashboardViewModel
        {
            TotalCount = await allOpportunities.CountAsync(),
            UndecidedCount = await allOpportunities.CountAsync(j =>
                j.ApplicationDecision == null || j.ApplicationDecision == string.Empty),
            ApplyCount = await allOpportunities.CountAsync(j => j.ApplicationDecision == "Apply"),
            ConditionalMatchCount = await allOpportunities.CountAsync(j => j.ApplicationDecision == "Conditional Match"),
            ContactRecruiterCount = await allOpportunities.CountAsync(j => j.ApplicationDecision == "Contact Recruiter"),
            DeprioritizeCount = await allOpportunities.CountAsync(j => j.ApplicationDecision == "Deprioritize"),
            PassCount = await allOpportunities.CountAsync(j => j.ApplicationDecision == "Pass"),
            SelectedDecision = decision ?? string.Empty,
            Search = search ?? string.Empty
        };

        var query = allOpportunities.AsQueryable();

        if (!string.IsNullOrWhiteSpace(decision))
        {
            if (decision == "Undecided")
            {
                query = query.Where(j =>
                    j.ApplicationDecision == null || j.ApplicationDecision == string.Empty);
            }
            else
            {
                query = query.Where(j => j.ApplicationDecision == decision);
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string searchTerm = search.Trim();
            query = query.Where(j =>
                j.JobTitle.Contains(searchTerm) ||
                j.CompanyName.Contains(searchTerm) ||
                j.Location.Contains(searchTerm));
        }

        var opportunities = await query
            .OrderByDescending(j => j.DateDecisionMade)
            .ThenByDescending(j => j.DateExtracted)
            .ToListAsync();

        model.FilteredCount = opportunities.Count;
        model.Opportunities = opportunities.Select(j => new OpportunityDecisionDashboardItemViewModel
        {
            Id = j.Id,
            JobTitle = j.JobTitle,
            CompanyName = j.CompanyName,
            Location = j.Location,
            WorkArrangement = j.WorkArrangement,
            ApplicationDecision = j.ApplicationDecision,
            DecisionRationale = j.DecisionRationale,
            RecommendedNextAction = j.RecommendedNextAction,
            DateDecisionMade = j.DateDecisionMade,
            DateExtracted = j.DateExtracted,
            ExtractionStatus = j.ExtractionStatus,
            ProfessionalMatchScore = GetEvaluationScore(j.AiEvaluation, true),
            EmploymentFeasibilityScore = GetEvaluationScore(j.AiEvaluation, false)
        }).ToList();

        return View(model);
    }

    private static int? GetEvaluationScore(string? evaluationJson, bool professionalMatch)
    {
        if (string.IsNullOrWhiteSpace(evaluationJson))
            return null;

        try
        {
            var evaluation = System.Text.Json.JsonSerializer.Deserialize<JobOpportunityEvaluationResult>(
                evaluationJson,
                new System.Text.Json.JsonSerializerOptions(
                    System.Text.Json.JsonSerializerDefaults.Web));

            return evaluation == null
                ? null
                : professionalMatch
                    ? evaluation.ProfessionalMatchScore
                    : evaluation.EmploymentFeasibilityScore;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var opportunity = await _context.ExtractedJobOpportunities
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == id);

        if (opportunity == null)
            return NotFound();

        ViewBag.PendingManualReviewId = await _context.ManualJobPostingReviews
            .Where(r => r.ExtractedJobOpportunityId == opportunity.Id && r.Decision == "Pending")
            .OrderByDescending(r => r.CreatedUtc)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync();

        // A successfully applied manual posting analysis qualifies for application
        // creation even when automated research previously failed.
        ViewBag.ManualPostingAnalysisCompleted =
            await HasCompletedManualPostingAnalysisAsync(opportunity.Id, CancellationToken.None);

        return View(opportunity);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDecision(
        int id,
        string applicationDecision,
        string? decisionRationale,
        string? recommendedNextAction)
    {
        var opportunity = await _context.ExtractedJobOpportunities
            .FirstOrDefaultAsync(j => j.Id == id);

        if (opportunity == null)
            return NotFound();

        string[] allowedDecisions =
        {
            "Apply",
            "Conditional Match",
            "Contact Recruiter",
            "Deprioritize",
            "Pass"
        };

        string selectedDecision = (applicationDecision ?? string.Empty).Trim();

        if (!allowedDecisions.Contains(
                selectedDecision,
                StringComparer.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Please select a valid application decision.";
            return RedirectToAction(nameof(Details), new { id });
        }

        string rationale = (decisionRationale ?? string.Empty).Trim();
        string nextAction = (recommendedNextAction ?? string.Empty).Trim();

        if (rationale.Length > 2000 || nextAction.Length > 2000)
        {
            TempData["Error"] =
                "Decision rationale and next action must each be 2,000 characters or fewer.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // Persist the user's decision separately from ExtractionStatus.
        // This does not approve/reject the extracted record or submit an application.
        opportunity.ApplicationDecision = allowedDecisions.First(
            decision => decision.Equals(
                selectedDecision,
                StringComparison.OrdinalIgnoreCase));

        opportunity.DecisionRationale = rationale;
        opportunity.RecommendedNextAction = nextAction;
        opportunity.DateDecisionMade = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Your application decision and follow-up action have been saved.";

        return RedirectToAction(nameof(Details), new { id });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateApplication(
        int id,
        CancellationToken cancellationToken)
    {
        var extractedOpportunity = await _context.ExtractedJobOpportunities
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

        if (extractedOpportunity == null)
            return NotFound();

        if (!string.Equals(
                extractedOpportunity.ApplicationDecision,
                "Apply",
                StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] =
                "Set your application decision to Apply before creating a job application.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!string.Equals(
                extractedOpportunity.ExtractionStatus,
                "Approved",
                StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] =
                "Approve the extracted opportunity before creating a job application.";
            return RedirectToAction(nameof(Details), new { id });
        }

        bool manualPostingAnalysisCompleted =
            await HasCompletedManualPostingAnalysisAsync(id, cancellationToken);

        bool automatedResearchCompleted = string.Equals(
            extractedOpportunity.ResearchStatus,
            "Completed",
            StringComparison.OrdinalIgnoreCase);

        if (!automatedResearchCompleted && !manualPostingAnalysisCompleted)
        {
            TempData["Error"] =
                "Complete automated job posting research or successfully complete a manual posting analysis before creating a job application.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (string.IsNullOrWhiteSpace(extractedOpportunity.SourceEmailId))
        {
            TempData["Error"] =
                "The extracted opportunity does not have a source email reference and cannot be converted automatically.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // SQL Server retry-on-failure requires the complete transaction,
        // including all queries and saves, to run inside the execution strategy.
        var executionStrategy = _context.Database.CreateExecutionStrategy();

        var result = await executionStrategy.ExecuteAsync(async () =>
        {
            // A retry must not reuse entities left tracked by a failed attempt.
            _context.ChangeTracker.Clear();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            // Reuse a previously created JobOpportunity for this extracted record.
            // SourceEmailId plus job title, company, and location distinguishes
            // multiple job postings that may have appeared in the same email.
            var sourceCandidates = await _context.JobOpportunities
                .Where(j => j.SourceEmailId == extractedOpportunity.SourceEmailId)
                .ToListAsync(cancellationToken);

            string Normalize(string? value) => string.Join(
                " ",
                (value ?? string.Empty).Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries))
                .Trim()
                .ToLowerInvariant();

            var matchingOpportunities = sourceCandidates
                .Where(j =>
                    Normalize(j.JobTitle) == Normalize(extractedOpportunity.JobTitle) &&
                    Normalize(j.CompanyName) == Normalize(extractedOpportunity.CompanyName) &&
                    Normalize(j.Location) == Normalize(extractedOpportunity.Location))
                .OrderBy(j => j.Id)
                .ToList();

            if (matchingOpportunities.Count > 0)
            {
                var matchingOpportunityIds = matchingOpportunities
                    .Select(j => j.Id)
                    .ToList();

                var existingApplication = await _context.JobApplications
                    .Where(a => matchingOpportunityIds.Contains(a.JobOpportunityId))
                    .OrderByDescending(a => a.CreatedDate)
                    .FirstOrDefaultAsync(cancellationToken);

                if (existingApplication != null)
                {
                    await transaction.CommitAsync(cancellationToken);

                    return (
                        ApplicationId: existingApplication.Id,
                        AlreadyExists: true);
                }
            }

            JobOpportunity jobOpportunity;

            if (matchingOpportunities.Count > 0)
            {
                jobOpportunity = matchingOpportunities[0];
            }
            else
            {
                jobOpportunity = new JobOpportunity
                {
                    JobTitle = extractedOpportunity.JobTitle,
                    CompanyName = extractedOpportunity.CompanyName,
                    Location = extractedOpportunity.Location,
                    EmploymentType = extractedOpportunity.EmploymentType,
                    WorkArrangement = extractedOpportunity.WorkArrangement,
                    SalaryRange = extractedOpportunity.SalaryRange,
                    JobDescription = !string.IsNullOrWhiteSpace(extractedOpportunity.FullJobDescription)
                        ? extractedOpportunity.FullJobDescription
                        : extractedOpportunity.JobDescription,
                    PostingUrl = !string.IsNullOrWhiteSpace(extractedOpportunity.FinalPostingUrl)
                        ? extractedOpportunity.FinalPostingUrl
                        : extractedOpportunity.PostingUrl,
                    Source = extractedOpportunity.Source,
                    SourceEmailId = extractedOpportunity.SourceEmailId,
                    MatchScore = GetEvaluationScore(extractedOpportunity.AiEvaluation, true),
                    AiEvaluation = extractedOpportunity.AiEvaluation,
                    Status = "New",
                    DateDiscovered = extractedOpportunity.DateExtracted,
                    DateReviewed = extractedOpportunity.DateReviewed,
                    CreatedDate = DateTime.UtcNow
                };

                _context.JobOpportunities.Add(jobOpportunity);
                await _context.SaveChangesAsync(cancellationToken);
            }

            var application = new JobApplication
            {
                JobOpportunityId = jobOpportunity.Id,
                ApplicationStatus = "Not Applied",
                ApplicationUrl = !string.IsNullOrWhiteSpace(extractedOpportunity.ApplyUrl)
                    ? extractedOpportunity.ApplyUrl
                    : !string.IsNullOrWhiteSpace(extractedOpportunity.FinalPostingUrl)
                        ? extractedOpportunity.FinalPostingUrl
                        : extractedOpportunity.PostingUrl,
                CreatedDate = DateTime.UtcNow
            };

            _context.JobApplications.Add(application);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (
                ApplicationId: application.Id,
                AlreadyExists: false);
        });

        if (result.AlreadyExists)
        {
            TempData["Warning"] =
                "A job application already exists for this opportunity. The existing application has been opened.";
        }
        else
        {
            TempData["SuccessMessage"] =
                "A job application record was created. No application was submitted to the employer.";
        }

        return RedirectToAction(
            "Details",
            "JobApplication",
            new { id = result.ApplicationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var opportunity = await _context.ExtractedJobOpportunities
            .FirstOrDefaultAsync(j => j.Id == id);

        if (opportunity == null)
            return NotFound();

        if (opportunity.ExtractionStatus == "Rejected")
        {
            TempData["Error"] =
                "A rejected opportunity cannot be approved without further review.";

            return RedirectToAction(nameof(Details), new { id });
        }

        opportunity.ExtractionStatus = "Approved";
        opportunity.DateReviewed = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Job opportunity approved successfully.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var opportunity = await _context.ExtractedJobOpportunities
            .FirstOrDefaultAsync(j => j.Id == id);

        if (opportunity == null)
            return NotFound();

        opportunity.ExtractionStatus = "Rejected";
        opportunity.DateReviewed = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Job opportunity rejected successfully.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(1_000_000)]
    public async Task<IActionResult> AnalyzePosting(
        int id,
        string? sourceUrl,
        string? rawPostingContent,
        CancellationToken cancellationToken)
    {
        var opportunity = await _context.ExtractedJobOpportunities
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

        if (opportunity == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(rawPostingContent))
        {
            TempData["Error"] = "Paste the job posting text or HTML before analyzing it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (rawPostingContent.Length > 100_000)
        {
            TempData["Error"] = "The pasted posting exceeds the 100,000-character limit.";
            return RedirectToAction(nameof(Details), new { id });
        }

        string normalizedSourceUrl = (sourceUrl ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSourceUrl) &&
            (!Uri.TryCreate(normalizedSourceUrl, UriKind.Absolute, out var parsedUrl) ||
             (parsedUrl.Scheme != Uri.UriSchemeHttp && parsedUrl.Scheme != Uri.UriSchemeHttps)))
        {
            TempData["Error"] = "Please enter a valid http or https source URL, or leave the URL blank.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var result = await _manualPostingExtractionService.ExtractAsync(
                rawPostingContent,
                normalizedSourceUrl,
                opportunity.JobTitle,
                opportunity.CompanyName,
                cancellationToken);

            string matchStatus = IdentityMatches(
                opportunity.JobTitle, result.JobTitle,
                opportunity.CompanyName, result.CompanyName)
                ? "Matched"
                : "Different";

            var comparison = new
            {
                OriginalJobTitle = opportunity.JobTitle,
                OriginalCompanyName = opportunity.CompanyName,
                ExtractedJobTitle = result.JobTitle,
                ExtractedCompanyName = result.CompanyName,
                MatchStatus = matchStatus,
                ComparedUtc = DateTime.UtcNow
            };

            var review = new ManualJobPostingReview
            {
                ExtractedJobOpportunityId = opportunity.Id,
                SourceUrl = normalizedSourceUrl,
                RawPostingContent = rawPostingContent,
                ExtractedDataJson = JsonSerializer.Serialize(result),
                ComparisonJson = JsonSerializer.Serialize(comparison),
                OriginalJobTitle = opportunity.JobTitle,
                OriginalCompanyName = opportunity.CompanyName,
                ExtractedJobTitle = result.JobTitle ?? string.Empty,
                ExtractedCompanyName = result.CompanyName ?? string.Empty,
                MatchStatus = matchStatus,
                Decision = "Pending",
                AppliedValuesJson = string.Empty,
                CreatedUtc = DateTime.UtcNow
            };

            _context.ManualJobPostingReviews.Add(review);
            await _context.SaveChangesAsync(cancellationToken);

            // Analysis persists only the review/audit record. The opportunity and ResearchStatus remain unchanged.
            return RedirectToAction(nameof(ReviewPosting), new { reviewId = review.Id });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Unable to analyze the pasted job posting: {ex.Message}";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ReviewPosting(int reviewId, CancellationToken cancellationToken)
    {
        var review = await _context.ManualJobPostingReviews
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review == null)
            return NotFound();

        var opportunity = await _context.ExtractedJobOpportunities
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == review.ExtractedJobOpportunityId, cancellationToken);

        if (opportunity == null)
            return NotFound();

        ManualJobPostingExtractionResult? extraction;
        try
        {
            extraction = JsonSerializer.Deserialize<ManualJobPostingExtractionResult>(review.ExtractedDataJson);
        }
        catch (JsonException)
        {
            TempData["Error"] = "The saved extraction data could not be read. The review record has been retained.";
            return RedirectToAction(nameof(PostingReviewHistory), new { id = opportunity.Id });
        }

        if (extraction == null)
        {
            TempData["Error"] = "The saved extraction data is empty or invalid.";
            return RedirectToAction(nameof(PostingReviewHistory), new { id = opportunity.Id });
        }

        return View(new ManualJobPostingReviewViewModel
        {
            Review = review,
            Opportunity = opportunity,
            Extraction = extraction
        });
    }

    [HttpGet]
    public async Task<IActionResult> PostingReviewHistory(int id, CancellationToken cancellationToken)
    {
        var opportunityExists = await _context.ExtractedJobOpportunities
            .AnyAsync(j => j.Id == id, cancellationToken);
        if (!opportunityExists)
            return NotFound();

        ViewBag.OpportunityId = id;
        var reviews = await _context.ManualJobPostingReviews
            .AsNoTracking()
            .Where(r => r.ExtractedJobOpportunityId == id)
            .OrderByDescending(r => r.CreatedUtc)
            .ToListAsync(cancellationToken);

        return View("PostingReviewHistory", (IReadOnlyList<ManualJobPostingReview>)reviews);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyPostingReview(
        int reviewId,
        string decision,
        CancellationToken cancellationToken)
    {
        var review = await _context.ManualJobPostingReviews
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review == null)
            return NotFound();

        if (review.Decision != "Pending")
        {
            TempData["Error"] = "This posting review has already been decided and cannot be applied again.";
            return RedirectToAction(nameof(ReviewPosting), new { reviewId });
        }

        string selectedDecision = (decision ?? string.Empty).Trim();
        if (selectedDecision is not ("Supplement" or "Replace" or "Cancel"))
        {
            TempData["Error"] = "Select a valid posting review decision.";
            return RedirectToAction(nameof(ReviewPosting), new { reviewId });
        }

        var opportunity = await _context.ExtractedJobOpportunities
            .FirstOrDefaultAsync(j => j.Id == review.ExtractedJobOpportunityId, cancellationToken);
        if (opportunity == null)
            return NotFound();

        if (selectedDecision == "Cancel")
        {
            review.Decision = "Cancelled";
            review.AppliedValuesJson = JsonSerializer.Serialize(new { Applied = false, Reason = "User cancelled; opportunity left unchanged." });
        }
        else
        {
            ManualJobPostingExtractionResult? extracted;
            try
            {
                extracted = JsonSerializer.Deserialize<ManualJobPostingExtractionResult>(review.ExtractedDataJson);
            }
            catch (JsonException)
            {
                TempData["Error"] = "The saved extraction data could not be read. No opportunity changes were made.";
                return RedirectToAction(nameof(ReviewPosting), new { reviewId });
            }

            if (extracted == null)
            {
                TempData["Error"] = "The saved extraction data is empty. No opportunity changes were made.";
                return RedirectToAction(nameof(ReviewPosting), new { reviewId });
            }

            var applied = new Dictionary<string, string>();
            ApplyIfPresent(extracted.JobTitle, value => opportunity.JobTitle = value, nameof(opportunity.JobTitle), applied);
            ApplyIfPresent(extracted.CompanyName, value => opportunity.CompanyName = value, nameof(opportunity.CompanyName), applied);
            ApplyIfPresent(extracted.Location, value => opportunity.Location = value, nameof(opportunity.Location), applied);
            ApplyIfPresent(extracted.WorkArrangement, value => opportunity.WorkArrangement = value, nameof(opportunity.WorkArrangement), applied);
            ApplyIfPresent(extracted.EmploymentType, value => opportunity.EmploymentType = value, nameof(opportunity.EmploymentType), applied);
            ApplyIfPresent(extracted.SalaryRange, value => opportunity.SalaryRange = value, nameof(opportunity.SalaryRange), applied);
            ApplyIfPresent(extracted.FullJobDescription, value =>
            {
                opportunity.FullJobDescription = value;
                opportunity.JobDescription = value;
            }, nameof(opportunity.FullJobDescription), applied);
            ApplyIfPresent(extracted.PostingUrl, value => opportunity.PostingUrl = value, nameof(opportunity.PostingUrl), applied);
            ApplyIfPresent(extracted.ApplyUrl, value => opportunity.ApplyUrl = value, nameof(opportunity.ApplyUrl), applied);

            // ResearchStatus, research notes/dates, extraction status, and application decisions are deliberately untouched.
            review.Decision = selectedDecision == "Supplement" ? "Supplemented" : "Replaced";
            review.AppliedValuesJson = JsonSerializer.Serialize(applied);
        }

        review.DecidedUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        TempData["Success"] = selectedDecision switch
        {
            "Supplement" => "The existing opportunity was supplemented with the available posting details.",
            "Replace" => "The opportunity posting details were replaced using the confirmed pasted posting.",
            _ => "The posting review was cancelled. The existing opportunity was left unchanged."
        };

        return RedirectToAction(nameof(Details), new { id = opportunity.Id });
    }

    private Task<bool> HasCompletedManualPostingAnalysisAsync(
        int extractedJobOpportunityId,
        CancellationToken cancellationToken)
    {
        return _context.ManualJobPostingReviews.AnyAsync(
            r => r.ExtractedJobOpportunityId == extractedJobOpportunityId
                 && (r.Decision == "Supplemented" || r.Decision == "Replaced"),
            cancellationToken);
    }

    private static bool IdentityMatches(string? originalTitle, string? extractedTitle,
        string? originalCompany, string? extractedCompany)
    {
        static string Normalize(string? value) =>
            string.Join(" ", (value ?? string.Empty).Trim().ToUpperInvariant()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        string oldTitle = Normalize(originalTitle);
        string newTitle = Normalize(extractedTitle);
        string oldCompany = Normalize(originalCompany);
        string newCompany = Normalize(extractedCompany);

        return oldTitle.Length > 0 && newTitle.Length > 0 && oldCompany.Length > 0 && newCompany.Length > 0
            && oldTitle == newTitle && oldCompany == newCompany;
    }

    private static void ApplyIfPresent(string? value, Action<string> setter,
        string fieldName, IDictionary<string, string> applied)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        string normalized = value.Trim();
        setter(normalized);
        applied[fieldName] = normalized;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Research(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            bool completed =
                await _researchProcessingService.ResearchOpportunityAsync(
                    id, cancellationToken);

            if (completed)
            {
                TempData["Success"] =
                    "Job posting research completed successfully.";
            }
            else
            {
                TempData["Warning"] =
                    "Research finished, but manual review may be required. " +
                    "Please inspect the research results.";
            }
        }
        catch (KeyNotFoundException)
        {
            TempData["Error"] =
                "The extracted job opportunity could not be found.";
        }
        catch (InvalidOperationException ex)
        {
            // Display the specific reason research was blocked.
            TempData["Error"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["Error"] =
                "An unexpected error occurred while researching the posting.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Evaluate(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var opportunity = await _context.ExtractedJobOpportunities
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    j => j.Id == id,
                    cancellationToken);

            if (opportunity == null)
                return NotFound();

            if (opportunity.ResearchStatus != "Completed")
            {
                TempData["Error"] =
                    "Please complete job posting research before evaluating this opportunity.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var result =
                await _evaluationProcessingService.EvaluateOpportunityAsync(
                    id,
                    cancellationToken);

            if (result.Success)
            {
                TempData["Success"] = result.Message;
            }
            else
            {
                TempData["Error"] = result.Message;
            }
        }
        catch (Exception)
        {
            TempData["Error"] =
                "An unexpected error occurred while evaluating the opportunity.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public IActionResult TestBrowserCaptureConnection()
    {
        var configuredToken = _configuration["BrowserCapture:ApiToken"];

        var requestToken = Request.Headers[
            "X-Browser-Capture-Token"
        ].ToString();

        if (string.IsNullOrWhiteSpace(configuredToken) ||
            string.IsNullOrWhiteSpace(requestToken))
        {
            return Unauthorized();
        }

        var configuredBytes = Encoding.UTF8.GetBytes(configuredToken);
        var requestBytes = Encoding.UTF8.GetBytes(requestToken);

        if (configuredBytes.Length != requestBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(
                configuredBytes,
                requestBytes))
        {
            return Unauthorized();
        }

        return Ok(new
        {
            success = true,
            message = "Successfully connected to JobApplicationAutomation."
        });
    }


    [HttpPost]
    [Consumes("application/json")]
    public async Task<IActionResult> CaptureFromBrowser(
        [FromBody] BrowserJobCaptureRequest request,
        CancellationToken cancellationToken)
    {
        // Validate the browser capture token.
        string? configuredToken =
            _configuration["BrowserCapture:ApiToken"];

        string suppliedToken =
            Request.Headers["X-Browser-Capture-Token"].ToString();

        if (string.IsNullOrWhiteSpace(configuredToken) ||
            string.IsNullOrWhiteSpace(suppliedToken))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Browser capture authorization is required."
            });
        }

        byte[] expectedBytes = Encoding.UTF8.GetBytes(configuredToken);
        byte[] suppliedBytes = Encoding.UTF8.GetBytes(suppliedToken);

        if (expectedBytes.Length != suppliedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(
                expectedBytes, suppliedBytes))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Invalid browser capture authorization."
            });
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Invalid job capture information."
            });
        }

        // Validate the Indeed posting URL.
        if (!Uri.TryCreate(
                request.PostingUrl,
                UriKind.Absolute,
                out Uri? postingUri) ||
            (postingUri.Scheme != Uri.UriSchemeHttps &&
             postingUri.Scheme != Uri.UriSchemeHttp) ||
            (postingUri.Host != "indeed.com" &&
             !postingUri.Host.EndsWith(
                 ".indeed.com",
                 StringComparison.OrdinalIgnoreCase)) ||
            !string.IsNullOrEmpty(postingUri.UserInfo))
        {
            return BadRequest(new
            {
                success = false,
                message = "The posting URL is not a valid Indeed URL."
            });
        }

        // Validate the optional Apply URL.
        if (!string.IsNullOrWhiteSpace(request.ApplyUrl) &&
            (!Uri.TryCreate(
                request.ApplyUrl,
                UriKind.Absolute,
                out Uri? applyUri) ||
             (applyUri.Scheme != Uri.UriSchemeHttps &&
              applyUri.Scheme != Uri.UriSchemeHttp)))
        {
            return BadRequest(new
            {
                success = false,
                message = "The application URL is invalid."
            });
        }

        // Load existing opportunity identification information.
        var existingOpportunities = await _context.ExtractedJobOpportunities
            .Select(j => new
            {
                j.Id,
                j.JobTitle,
                j.CompanyName,
                j.PostingUrl,
                j.FinalPostingUrl
            })
            .ToListAsync(cancellationToken);

        // First attempt: match the unique Indeed job identifier.
        string? incomingJobKey = GetIndeedJobKey(request.PostingUrl);

        var matches = new List<int>();

        if (!string.IsNullOrWhiteSpace(incomingJobKey))
        {
            matches = existingOpportunities
                .Where(j =>
                    GetIndeedJobKey(j.PostingUrl) == incomingJobKey ||
                    GetIndeedJobKey(j.FinalPostingUrl) == incomingJobKey)
                .Select(j => j.Id)
                .Distinct()
                .ToList();
        }

        // Second attempt: match normalized job title and company.
        if (matches.Count == 0 &&
            !string.IsNullOrWhiteSpace(request.CompanyName))
        {
            string normalizedTitle = NormalizeText(request.JobTitle);
            string normalizedCompany = NormalizeText(request.CompanyName);

            matches = existingOpportunities
                .Where(j =>
                    NormalizeText(j.JobTitle) == normalizedTitle &&
                    NormalizeText(j.CompanyName) == normalizedCompany)
                .Select(j => j.Id)
                .Distinct()
                .ToList();
        }

        // Never update an ambiguous match.
        if (matches.Count > 1)
        {
            return Conflict(new
            {
                success = false,
                message = "Multiple extracted opportunities match this posting. Manual review is required."
            });
        }

        // Do not silently create a new record.
        if (matches.Count == 0)
        {
            return NotFound(new
            {
                success = false,
                message = "No matching extracted opportunity was found. The original Gmail extraction must be reviewed."
            });
        }

        // Load the matching opportunity.
        var opportunity = await _context.ExtractedJobOpportunities
            .FirstOrDefaultAsync(
                j => j.Id == matches[0],
                cancellationToken);

        if (opportunity == null)
        {
            return NotFound(new
            {
                success = false,
                message = "The matching opportunity could not be loaded."
            });
        }

        // Update browser-captured information.
        // Preserve original Gmail source information.
        opportunity.JobTitle = request.JobTitle.Trim();

        if (!string.IsNullOrWhiteSpace(request.CompanyName))
            opportunity.CompanyName = request.CompanyName.Trim();

        if (!string.IsNullOrWhiteSpace(request.Location))
            opportunity.Location = request.Location.Trim();

        if (!string.IsNullOrWhiteSpace(request.WorkArrangement))
            opportunity.WorkArrangement = request.WorkArrangement.Trim();

        if (!string.IsNullOrWhiteSpace(request.SalaryRange))
            opportunity.SalaryRange = request.SalaryRange.Trim();

        if (!string.IsNullOrWhiteSpace(request.EmploymentType))
            opportunity.EmploymentType = request.EmploymentType.Trim();

        if (!string.IsNullOrWhiteSpace(request.JobDescription))
            opportunity.FullJobDescription = request.JobDescription.Trim();

        opportunity.FinalPostingUrl = request.PostingUrl.Trim();

        if (!string.IsNullOrWhiteSpace(request.ApplyUrl))
            opportunity.ApplyUrl = request.ApplyUrl.Trim();

        opportunity.ResearchStatus = "Completed";
        opportunity.DateResearched = DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(opportunity.ResearchNotes))
        {
            opportunity.ResearchNotes =
                "Job information captured from the authenticated Indeed browser.";
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            success = true,
            message = "Indeed job information successfully updated.",
            opportunityId = opportunity.Id,
            jobTitle = opportunity.JobTitle,
            companyName = opportunity.CompanyName
        });
    }

    [HttpGet]
    public async Task<IActionResult> OpenIndeed()
    {
        try
        {
            await _browserService.OpenIndeedAsync();

            TempData["Success"] =
                "Indeed browser opened. Sign in if necessary.";
        }
        catch (Exception)
        {
            TempData["Error"] =
                "Unable to open the Indeed browser.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static string? GetIndeedJobKey(string? postingUrl)
    {
        if (string.IsNullOrWhiteSpace(postingUrl) ||
            !Uri.TryCreate(postingUrl, UriKind.Absolute, out Uri? uri))
        {
            return null;
        }

        foreach (string parameter in uri.Query.TrimStart('?').Split('&'))
        {
            string[] parts = parameter.Split('=', 2);

            if (parts.Length == 2 &&
                Uri.UnescapeDataString(parts[0].Replace("+", " "))
                    .Equals("jk", StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(parts[1].Replace("+", " "));
            }
        }

        return null;
    }

    private static string NormalizeText(string? value)
    {
        return string.Join(
            " ",
            (value ?? string.Empty)
                .Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries))
            .Trim()
            .ToLowerInvariant();
    }
}
