
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;



namespace JobApplicationAutomation.Web.Controllers;

public class JobApplicationController : Controller
{
    private readonly JobApplicationDbContext _context;

    public JobApplicationController(JobApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? stage)
    {
        var applications = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .AsNoTracking()
            .OrderByDescending(a => a.DateApplied ?? a.CreatedDate)
            .ToListAsync();

        bool IsClosed(string? status)
        {
            var value = (status ?? string.Empty).Trim();
            return value.Contains("reject", StringComparison.OrdinalIgnoreCase)
                || value.Contains("withdraw", StringComparison.OrdinalIgnoreCase)
                || value.Contains("hire", StringComparison.OrdinalIgnoreCase)
                || value.Equals("Closed", StringComparison.OrdinalIgnoreCase);
        }

        bool IsNotApplied(string? status) => string.Equals(
            (status ?? string.Empty).Trim(), "Not Applied", StringComparison.OrdinalIgnoreCase);
        bool IsRecruiterContact(string? status) =>
            (status ?? string.Empty).Contains("recruiter", StringComparison.OrdinalIgnoreCase)
            || (status ?? string.Empty).Contains("contact", StringComparison.OrdinalIgnoreCase);
        bool IsInterviewing(string? status) =>
            (status ?? string.Empty).Contains("interview", StringComparison.OrdinalIgnoreCase);
        bool IsOffer(string? status) =>
            (status ?? string.Empty).Contains("offer", StringComparison.OrdinalIgnoreCase);
        bool IsApplied(string? status) =>
            !IsNotApplied(status)
            && (status ?? string.Empty).Contains("applied", StringComparison.OrdinalIgnoreCase)
            && !IsClosed(status) && !IsRecruiterContact(status)
            && !IsInterviewing(status) && !IsOffer(status);

        applications = (stage ?? string.Empty).ToLowerInvariant() switch
        {
            "notapplied" => applications.Where(a => IsNotApplied(a.ApplicationStatus)).ToList(),
            "applied" => applications.Where(a => IsApplied(a.ApplicationStatus)).ToList(),
            "recruiter" => applications.Where(a => IsRecruiterContact(a.ApplicationStatus)).ToList(),
            "interviewing" => applications.Where(a => IsInterviewing(a.ApplicationStatus)).ToList(),
            "offers" => applications.Where(a => IsOffer(a.ApplicationStatus)).ToList(),
            "closed" => applications.Where(a => IsClosed(a.ApplicationStatus)).ToList(),
            _ => applications
        };

        ViewBag.SelectedStage = stage ?? string.Empty;
        return View(applications);
    }



    // Centralized view of extracted opportunities and tracked job applications.
    [HttpGet]
    public async Task<IActionResult> ApplicationPipeline()
    {
        var today = DateTime.Today;
        var agingCutoff = today.AddDays(-14);

        var extractedOpportunities = await _context.ExtractedJobOpportunities
            .AsNoTracking()
            .ToListAsync();

        var applications = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .AsNoTracking()
            .ToListAsync();

        var followUpTasks = await _context.JobFollowUpTasks
            .AsNoTracking()
            .ToListAsync();

        bool HasEvaluation(ExtractedJobOpportunity opportunity) =>
            !string.IsNullOrWhiteSpace(opportunity.AiEvaluation);

        bool IsClosed(string? status)
        {
            var value = (status ?? string.Empty).Trim();
            return value.Contains("reject", StringComparison.OrdinalIgnoreCase)
                || value.Contains("withdraw", StringComparison.OrdinalIgnoreCase)
                || value.Contains("hire", StringComparison.OrdinalIgnoreCase)
                || value.Equals("Closed", StringComparison.OrdinalIgnoreCase);
        }

        bool IsNotApplied(string? status) =>
            string.Equals(
                (status ?? string.Empty).Trim(),
                "Not Applied",
                StringComparison.OrdinalIgnoreCase);

        bool IsRecruiterContact(string? status) =>
            (status ?? string.Empty).Contains("recruiter", StringComparison.OrdinalIgnoreCase)
            || (status ?? string.Empty).Contains("contact", StringComparison.OrdinalIgnoreCase);

        bool IsInterviewing(string? status) =>
            (status ?? string.Empty).Contains("interview", StringComparison.OrdinalIgnoreCase);

        bool IsOffer(string? status) =>
            (status ?? string.Empty).Contains("offer", StringComparison.OrdinalIgnoreCase);

        bool IsApplied(string? status) =>
            !IsNotApplied(status)
            && (status ?? string.Empty).Contains("applied", StringComparison.OrdinalIgnoreCase)
            && !IsClosed(status)
            && !IsRecruiterContact(status)
            && !IsInterviewing(status)
            && !IsOffer(status);

        var agingOpportunities = extractedOpportunities
            .Where(o =>
                o.DateExtracted.Date <= agingCutoff
                && !string.Equals(o.ExtractionStatus, "Rejected", StringComparison.OrdinalIgnoreCase)
                && (
                    string.Equals(o.ExtractionStatus, "PendingReview", StringComparison.OrdinalIgnoreCase)
                    || string.IsNullOrWhiteSpace(o.ApplicationDecision)
                    || string.Equals(o.ApplicationDecision, "Conditional Match", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(o.ApplicationDecision, "Contact Recruiter", StringComparison.OrdinalIgnoreCase)
                ))
            .OrderBy(o => o.DateExtracted)
            .ToList();

        var overdueTasks = followUpTasks.Count(t =>
            t.Status != "Completed"
            && t.Status != "Cancelled"
            && t.DueDate.HasValue
            && t.DueDate.Value.Date < today);

        var overdueApplicationFollowUps = applications.Count(a =>
            !IsClosed(a.ApplicationStatus)
            && a.FollowUpDate.HasValue
            && a.FollowUpDate.Value.Date < today);

        var model = new ApplicationPipelineDashboardViewModel
        {
            TotalOpportunities = extractedOpportunities.Count,
            DiscoveredOpportunities = extractedOpportunities.Count,
            EvaluatedOpportunities = extractedOpportunities.Count(HasEvaluation),
            ApprovedOpportunities = extractedOpportunities.Count(o =>
                string.Equals(o.ExtractionStatus, "Approved", StringComparison.OrdinalIgnoreCase)),
            PendingOpportunityReview = extractedOpportunities.Count(o =>
                string.Equals(o.ExtractionStatus, "PendingReview", StringComparison.OrdinalIgnoreCase)),
            UndecidedOpportunities = extractedOpportunities.Count(o =>
                string.IsNullOrWhiteSpace(o.ApplicationDecision)),
            TotalApplications = applications.Count,
            NotAppliedCount = applications.Count(a => IsNotApplied(a.ApplicationStatus)),
            AppliedCount = applications.Count(a => IsApplied(a.ApplicationStatus)),
            RecruiterContactCount = applications.Count(a => IsRecruiterContact(a.ApplicationStatus)),
            InterviewingCount = applications.Count(a => IsInterviewing(a.ApplicationStatus)),
            OfferCount = applications.Count(a => IsOffer(a.ApplicationStatus)),
            ClosedCount = applications.Count(a => IsClosed(a.ApplicationStatus)),
            UpcomingInterviewCount = applications.Count(a =>
                a.InterviewDate.HasValue && a.InterviewDate.Value.Date >= today),
            OverdueTaskCount = overdueTasks,
            OverdueApplicationFollowUpCount = overdueApplicationFollowUps,
            AgingOpportunityCount = agingOpportunities.Count,
            RecentApplications = applications
                .OrderByDescending(a => a.ModifiedDate ?? a.DateApplied ?? a.CreatedDate)
                .Take(10)
                .Select(a => new ApplicationPipelineItemViewModel
                {
                    Id = a.Id,
                    JobTitle = a.JobOpportunity?.JobTitle ?? "Unknown position",
                    CompanyName = a.JobOpportunity?.CompanyName ?? "Unknown company",
                    ApplicationStatus = string.IsNullOrWhiteSpace(a.ApplicationStatus)
                        ? "Unspecified"
                        : a.ApplicationStatus,
                    DateApplied = a.DateApplied,
                    InterviewDate = a.InterviewDate,
                    FollowUpDate = a.FollowUpDate
                })
                .ToList(),
            AgingOpportunities = agingOpportunities
                .Take(10)
                .Select(o => new AgingOpportunityPipelineItemViewModel
                {
                    Id = o.Id,
                    JobTitle = o.JobTitle,
                    CompanyName = o.CompanyName,
                    ApplicationDecision = string.IsNullOrWhiteSpace(o.ApplicationDecision)
                        ? "Undecided"
                        : o.ApplicationDecision,
                    ExtractionStatus = o.ExtractionStatus,
                    DateExtracted = o.DateExtracted,
                    DaysWaiting = Math.Max(0, (today - o.DateExtracted.Date).Days)
                })
                .ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? jobOpportunityId = null)
    {
        // The manual Create page is only for opportunities that do not yet
        // have an application. A supplied ID supports links from opportunity details.
        bool canPreselect = jobOpportunityId.HasValue &&
            await _context.JobOpportunities.AnyAsync(j =>
                j.Id == jobOpportunityId.Value &&
                !_context.JobApplications.Any(a => a.JobOpportunityId == j.Id));

        if (jobOpportunityId.HasValue && !canPreselect)
        {
            TempData["WarningMessage"] =
                "That opportunity already has an application or is no longer available for application creation.";
            jobOpportunityId = null;
        }

        var model = new JobApplication
        {
            JobOpportunityId = canPreselect ? jobOpportunityId!.Value : 0,
            ApplicationStatus = "Not Applied"
        };

        await LoadAvailableJobOpportunities(jobOpportunityId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(JobApplication application)
    {
        // These details are intentionally optional at initial application creation.
        // Non-nullable string properties otherwise receive implicit MVC Required validation.
        ModelState.Remove(nameof(JobApplication.ApplicationMethod));
        ModelState.Remove(nameof(JobApplication.ApplicationUrl));
        ModelState.Remove(nameof(JobApplication.ResumeVersion));
        ModelState.Remove(nameof(JobApplication.CoverLetter));
        ModelState.Remove(nameof(JobApplication.RecruiterName));
        ModelState.Remove(nameof(JobApplication.RecruiterEmail));
        ModelState.Remove(nameof(JobApplication.Notes));

        // Confirm that the selected opportunity exists and has not already
        // been converted into an application.
        bool opportunityExists = await _context.JobOpportunities
            .AnyAsync(j => j.Id == application.JobOpportunityId);

        if (!opportunityExists)
        {
            ModelState.AddModelError(
                nameof(JobApplication.JobOpportunityId),
                "Please select a valid job opportunity.");
        }
        else
        {
            bool applicationAlreadyExists = await _context.JobApplications
                .AnyAsync(a => a.JobOpportunityId == application.JobOpportunityId);

            if (applicationAlreadyExists)
            {
                ModelState.AddModelError(
                    nameof(JobApplication.JobOpportunityId),
                    "An application already exists for this opportunity. Open the existing application instead of creating a duplicate.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadAvailableJobOpportunities(application.JobOpportunityId);
            return View(application);
        }

        application.CreatedDate = DateTime.UtcNow;
        application.ModifiedDate = null;

        // Empty form inputs can bind as null. Keep the entity's existing
        // non-null database columns compatible without requiring user input.
        application.ApplicationMethod ??= string.Empty;
        application.ApplicationUrl ??= string.Empty;
        application.ResumeVersion ??= string.Empty;
        application.CoverLetter ??= string.Empty;
        application.RecruiterName ??= string.Empty;
        application.RecruiterEmail ??= string.Empty;
        application.Notes ??= string.Empty;

        if (string.IsNullOrWhiteSpace(application.ApplicationStatus))
        {
            application.ApplicationStatus = "Not Applied";
        }

        _context.JobApplications.Add(application);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Job application successfully created. You can now generate the tailored resume and cover letter.";

        return RedirectToAction(nameof(Details), new { id = application.Id });
    }

    // Create page: show only opportunities that do not already have an application.
    // Keep the selected opportunity in the list when redisplaying a validation error.
    private async Task LoadAvailableJobOpportunities(int? selectedId = null)
    {
        var opportunities = await _context.JobOpportunities
            .Where(j =>
                !_context.JobApplications.Any(a => a.JobOpportunityId == j.Id) ||
                (selectedId.HasValue && j.Id == selectedId.Value))
            .OrderBy(j => j.CompanyName)
            .ThenBy(j => j.JobTitle)
            .ThenBy(j => j.Location)
            .ToListAsync();

        ViewBag.JobOpportunities = opportunities.Select(j => new SelectListItem
        {
            Value = j.Id.ToString(),
            Text = $"{j.CompanyName} — {j.JobTitle}" +
                (string.IsNullOrWhiteSpace(j.Location) ? string.Empty : $" — {j.Location}"),
            Selected = selectedId.HasValue && j.Id == selectedId.Value
        }).ToList();

        ViewBag.AvailableOpportunityCount = opportunities.Count;
    }

    // Edit page: retain the full opportunity list so an existing application
    // can continue to display its currently associated opportunity.
    private async Task LoadJobOpportunities(int? selectedId = null)
    {
        var opportunities = await _context.JobOpportunities
            .OrderBy(j => j.CompanyName)
            .ThenBy(j => j.JobTitle)
            .ToListAsync();

        ViewBag.JobOpportunities = new SelectList(
            opportunities.Select(j => new
            {
                j.Id,
                DisplayName = $"{j.CompanyName} — {j.JobTitle}" +
                    (string.IsNullOrWhiteSpace(j.Location) ? string.Empty : $" — {j.Location}")
            }),
            "Id",
            "DisplayName",
            selectedId);
    }


    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var application = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .Include(a => a.FollowUpTasks)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application == null)
            return NotFound();

        return View(application);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var application = await _context.JobApplications
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application == null)
            return NotFound();

        await LoadJobOpportunities(application.JobOpportunityId);

        ViewBag.CompanyName = await _context.JobOpportunities
            .Where(j => j.Id == application.JobOpportunityId)
            .Select(j => j.CompanyName)
            .FirstOrDefaultAsync() ?? string.Empty;

        return View(application);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        JobApplication model,
        string? companyName)
    {
        if (id != model.Id)
            return NotFound();

        var application = await _context.JobApplications
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application == null)
            return NotFound();

        bool opportunityExists = await _context.JobOpportunities
            .AnyAsync(j => j.Id == model.JobOpportunityId);

        if (!opportunityExists)
        {
            ModelState.AddModelError(
                "JobOpportunityId",
                "Please select a valid job opportunity.");
        }

        // Non-nullable string properties otherwise receive implicit MVC Required validation.
        ModelState.Remove(nameof(JobApplication.ApplicationMethod));
        ModelState.Remove(nameof(JobApplication.ApplicationUrl));
        ModelState.Remove(nameof(JobApplication.ResumeVersion));
        ModelState.Remove(nameof(JobApplication.CoverLetter));
        ModelState.Remove(nameof(JobApplication.RecruiterName));
        ModelState.Remove(nameof(JobApplication.RecruiterEmail));
        ModelState.Remove(nameof(JobApplication.InterviewNotes));
        ModelState.Remove(nameof(JobApplication.Notes));
        ModelState.Remove(nameof(JobApplication.Outcome));

        if (!ModelState.IsValid)
        {
            await LoadJobOpportunities(model.JobOpportunityId);
            ViewBag.CompanyName = companyName ?? string.Empty;
            return View(model);
        }

        var jobOpportunity = await _context.JobOpportunities
            .FirstOrDefaultAsync(j => j.Id == model.JobOpportunityId);

        if (jobOpportunity == null)
            return NotFound();

        // Company name belongs to JobOpportunity, not JobApplication.
        // Updating it here supports recruiter opportunities whose client was
        // initially undisclosed without duplicating the value in the application.
        jobOpportunity.CompanyName = companyName?.Trim() ?? string.Empty;

        // Update editable application fields only.
        application.JobOpportunityId = model.JobOpportunityId;
        application.DateApplied = model.DateApplied;
        application.ApplicationStatus = model.ApplicationStatus;
        application.ApplicationMethod = model.ApplicationMethod ?? string.Empty;
        application.ApplicationUrl = model.ApplicationUrl ?? string.Empty;
        application.ResumeVersion = model.ResumeVersion ?? string.Empty;
        application.CoverLetter = model.CoverLetter ?? string.Empty;
        application.RecruiterName = model.RecruiterName ?? string.Empty;
        application.RecruiterEmail = model.RecruiterEmail ?? string.Empty;
        application.InterviewDate = model.InterviewDate;
        application.InterviewNotes = model.InterviewNotes ?? string.Empty;
        application.FollowUpDate = model.FollowUpDate;
        application.Notes = model.Notes ?? string.Empty;
        application.Outcome = model.Outcome ?? string.Empty;
        application.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Job application successfully updated.";

        return RedirectToAction(nameof(Index));
    }


    // Centralized dashboard for follow-up tasks across all applications.
    [HttpGet]
    public async Task<IActionResult> FollowUpTasks(
        string? search,
        string? status,
        string? priority,
        string? taskType,
        string sortBy = "dueDate",
        string sortOrder = "asc")
    {
        var today = DateTime.Today;
        var tasksQuery = _context.JobFollowUpTasks
            .Include(t => t.JobApplication)
                .ThenInclude(a => a!.JobOpportunity)
            .AsNoTracking();

        var allTasks = await tasksQuery.ToListAsync();

        var model = new FollowUpTaskDashboardViewModel
        {
            TotalCount = allTasks.Count,
            PendingCount = allTasks.Count(t => t.Status == "Pending"),
            InProgressCount = allTasks.Count(t => t.Status == "In Progress"),
            CompletedCount = allTasks.Count(t => t.Status == "Completed"),
            CancelledCount = allTasks.Count(t => t.Status == "Cancelled"),
            OverdueCount = allTasks.Count(t =>
                t.Status != "Completed" &&
                t.Status != "Cancelled" &&
                t.DueDate.HasValue &&
                t.DueDate.Value.Date < today),
            UpcomingCount = allTasks.Count(t =>
                t.Status != "Completed" &&
                t.Status != "Cancelled" &&
                t.DueDate.HasValue &&
                t.DueDate.Value.Date >= today &&
                t.DueDate.Value.Date <= today.AddDays(7)),
            Search = search ?? string.Empty,
            SelectedStatus = status ?? string.Empty,
            SelectedPriority = priority ?? string.Empty,
            SelectedTaskType = taskType ?? string.Empty,
            SortBy = sortBy,
            SortOrder = sortOrder
        };

        IEnumerable<JobFollowUpTask> filtered = allTasks;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(t =>
                t.TaskTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (t.Description ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (t.JobApplication?.JobOpportunity?.CompanyName ?? "")
                    .Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (t.JobApplication?.JobOpportunity?.JobTitle ?? "")
                    .Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status))
            filtered = filtered.Where(t => t.Status == status);

        if (!string.IsNullOrWhiteSpace(priority))
            filtered = filtered.Where(t => t.Priority == priority);

        if (!string.IsNullOrWhiteSpace(taskType))
            filtered = filtered.Where(t => t.TaskType == taskType);

        filtered = (sortBy.ToLowerInvariant(), sortOrder.ToLowerInvariant()) switch
        {
            ("priority", "desc") => filtered
                .OrderByDescending(t => t.Priority == "High" ? 3 : t.Priority == "Normal" ? 2 : 1)
                .ThenBy(t => t.DueDate),
            ("priority", _) => filtered
                .OrderBy(t => t.Priority == "High" ? 1 : t.Priority == "Normal" ? 2 : 3)
                .ThenBy(t => t.DueDate),
            ("company", "desc") => filtered.OrderByDescending(
                t => t.JobApplication!.JobOpportunity!.CompanyName),
            ("company", _) => filtered.OrderBy(
                t => t.JobApplication!.JobOpportunity!.CompanyName),
            ("title", "desc") => filtered.OrderByDescending(t => t.TaskTitle),
            ("title", _) => filtered.OrderBy(t => t.TaskTitle),
            ("dueDate", "desc") => filtered.OrderByDescending(t => t.DueDate),
            _ => filtered.OrderBy(t => t.DueDate)
        };

        model.Tasks = filtered.Select(t => new FollowUpTaskDashboardItemViewModel
        {
            Id = t.Id,
            JobApplicationId = t.JobApplicationId,
            TaskTitle = t.TaskTitle,
            TaskType = t.TaskType,
            Description = t.Description,
            DueDate = t.DueDate,
            Priority = t.Priority,
            Status = t.Status,
            CompanyName = t.JobApplication?.JobOpportunity?.CompanyName ?? "Unknown company",
            JobTitle = t.JobApplication?.JobOpportunity?.JobTitle ?? "Unknown position",
            CompletedDate = t.CompletedDate
        }).ToList();

        return View(model);
    }

    // Create a follow-up task for a job application.
    [HttpGet]
    public async Task<IActionResult> CreateTask(int? jobApplicationId)
    {
        if (jobApplicationId == null)
            return NotFound();

        var applicationExists = await _context.JobApplications
            .AnyAsync(a => a.Id == jobApplicationId.Value);

        if (!applicationExists)
            return NotFound();

        return View(new JobFollowUpTask
        {
            JobApplicationId = jobApplicationId.Value,
            TaskType = "Follow-up",
            Priority = "Normal",
            Status = "Pending"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTask(JobFollowUpTask model)
    {
        var applicationExists = await _context.JobApplications
            .AnyAsync(a => a.Id == model.JobApplicationId);

        if (!applicationExists)
            return NotFound();

        ModelState.Remove(nameof(JobFollowUpTask.JobApplication));
        ModelState.Remove(nameof(JobFollowUpTask.CreatedDate));
        ModelState.Remove(nameof(JobFollowUpTask.CompletedDate));
        ModelState.Remove(nameof(JobFollowUpTask.ModifiedDate));

        if (string.IsNullOrWhiteSpace(model.TaskTitle))
            ModelState.AddModelError(nameof(model.TaskTitle), "Task title is required.");

        if (string.IsNullOrWhiteSpace(model.TaskType))
            ModelState.AddModelError(nameof(model.TaskType), "Task type is required.");

        if (!ModelState.IsValid)
            return View(model);

        model.Id = 0;
        model.CreatedDate = DateTime.UtcNow;
        model.ModifiedDate = null;
        model.CompletedDate = null;
        model.Status = "Pending";

        _context.JobFollowUpTasks.Add(model);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Follow-up task successfully created.";

        return RedirectToAction(nameof(Details), new { id = model.JobApplicationId });
    }

    // Edit an existing follow-up task.
    [HttpGet]
    public async Task<IActionResult> EditTask(int? id)
    {
        if (id == null)
            return NotFound();

        var task = await _context.JobFollowUpTasks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id.Value);

        if (task == null)
            return NotFound();

        return View(task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTask(int id, JobFollowUpTask model)
    {
        if (id != model.Id)
            return NotFound();

        var task = await _context.JobFollowUpTasks
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return NotFound();

        ModelState.Remove(nameof(JobFollowUpTask.JobApplication));
        ModelState.Remove(nameof(JobFollowUpTask.CreatedDate));
        ModelState.Remove(nameof(JobFollowUpTask.CompletedDate));
        ModelState.Remove(nameof(JobFollowUpTask.ModifiedDate));

        if (string.IsNullOrWhiteSpace(model.TaskTitle))
            ModelState.AddModelError(nameof(model.TaskTitle), "Task title is required.");

        if (string.IsNullOrWhiteSpace(model.TaskType))
            ModelState.AddModelError(nameof(model.TaskType), "Task type is required.");

        var allowedStatuses = new[] { "Pending", "In Progress", "Completed", "Cancelled" };
        if (!allowedStatuses.Contains(model.Status))
            ModelState.AddModelError(nameof(model.Status), "Select a valid task status.");

        if (!ModelState.IsValid)
            return View(model);

        task.TaskTitle = model.TaskTitle;
        task.TaskType = model.TaskType;
        task.Description = model.Description;
        task.DueDate = model.DueDate;
        task.Priority = model.Priority;
        task.Status = model.Status;
        if (task.Status != "Completed")
            task.CompletedDate = null;
        task.Notes = model.Notes;
        task.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Follow-up task successfully updated.";

        return RedirectToAction(nameof(Details),
            new { id = task.JobApplicationId });
    }

    // Mark a follow-up task as completed.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteTask(int id, bool returnToDashboard = false)
    {
        var task = await _context.JobFollowUpTasks
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return NotFound();

        if (task.Status != "Completed")
        {
            task.Status = "Completed";
            task.CompletedDate = DateTime.UtcNow;
            task.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Follow-up task marked as completed.";
        }

        return RedirectToAction(nameof(Details),
            new { id = task.JobApplicationId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var application = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application == null)
            return NotFound();

        return View(application);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var application = await _context.JobApplications
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application == null)
            return NotFound();

        _context.JobApplications.Remove(application);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Job application successfully deleted.";

        return RedirectToAction(nameof(Index));
    }

}
