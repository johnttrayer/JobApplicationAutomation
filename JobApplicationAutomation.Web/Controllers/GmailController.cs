
using Google.Apis.Auth.AspNetCore3;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Gmail.Models;
using JobApplicationAutomation.Gmail.Services;
using JobApplicationAutomation.Services;
using JobApplicationAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JobApplicationAutomation.Services.Interfaces;


namespace JobApplicationAutomation.Web.Controllers;

public class GmailController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [GoogleScopedAuthorize(
        "https://www.googleapis.com/auth/gmail.readonly")]
    public async Task<IActionResult> Connect(
        [FromServices] IGoogleAuthProvider auth)
    {
        // Obtain the authenticated Google credential.
        await auth.GetCredentialAsync();

        // Retrieve the scopes authorized by the user.
        var scopes = await auth.GetCurrentScopesAsync();

        return View("Connected", scopes);
    }

    [GoogleScopedAuthorize(
        "https://www.googleapis.com/auth/gmail.readonly")]
    public async Task<IActionResult> Labels(
        [FromServices] IGoogleAuthProvider auth,
        [FromServices] IGmailLabelSyncService gmailLabelSyncService,
        CancellationToken cancellationToken)
    {
        // Obtain the authenticated Google credential.
        var credential = await auth.GetCredentialAsync(
            cancellationToken: cancellationToken);

        // Synchronize Gmail labels with the database.
        var monitoredLabels = await gmailLabelSyncService.SyncLabelsAsync(
            credential,
            cancellationToken);

        // Convert database records into the Web view model.
        var labels = monitoredLabels.Select(label =>
            new GmailLabelViewModel
            {
                Id = label.GmailLabelId,
                Name = label.Name,
                Type = label.Type,
                IsSelected = label.IsSelected
            }).ToList();

        return View(labels);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [GoogleScopedAuthorize(
        "https://www.googleapis.com/auth/gmail.readonly")]
    public async Task<IActionResult> SaveLabelSelections(
        [FromForm] List<GmailLabelViewModel> labels,
        [FromServices] JobApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (labels == null || labels.Count == 0)
        {
            return RedirectToAction(nameof(Labels));
        }

        // Extract submitted selections, using Gmail IDs only
        // to locate existing database records.
        var submittedSelections = labels
            .Where(label => !string.IsNullOrWhiteSpace(label.Id))
            .GroupBy(label => label.Id)
            .ToDictionary(
                group => group.Key,
                group => group.Last().IsSelected);

        var submittedIds = submittedSelections.Keys.ToList();

        // Retrieve existing records. Never create records from form data.
        var existingLabels = await dbContext.MonitoredGmailLabels
            .Where(label => submittedIds.Contains(label.GmailLabelId))
            .ToListAsync(cancellationToken);

        // Update only the selection property.
        foreach (var existingLabel in existingLabels)
        {
            if (submittedSelections.TryGetValue(
                existingLabel.GmailLabelId, out var isSelected))
            {
                existingLabel.IsSelected = isSelected;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        TempData["LabelSelectionMessage"] =
            "Gmail label selections saved successfully.";

        return RedirectToAction(nameof(Labels));
    }

    [GoogleScopedAuthorize(
        "https://www.googleapis.com/auth/gmail.readonly")]
    public async Task<IActionResult> TestMessages(
        [FromServices] IGoogleAuthProvider auth,
        [FromServices] JobApplicationDbContext dbContext,
        [FromServices] IGmailMessageService gmailMessageService,
        int maxResults = 25,
        CancellationToken cancellationToken = default)
    {
        // Limit the test retrieval size.
        maxResults = Math.Clamp(maxResults, 1, 100);

        // Obtain the authenticated Google credential.
        var credential = await auth.GetCredentialAsync(
            cancellationToken: cancellationToken);

        // Retrieve only labels selected for monitoring.
        var selectedLabelIds = await dbContext.MonitoredGmailLabels
            .Where(label => label.IsSelected)
            .Select(label => label.GmailLabelId)
            .ToListAsync(cancellationToken);

        if (selectedLabelIds.Count == 0)
        {
            TempData["MessageError"] =
                "No Gmail labels have been selected for monitoring.";

            return View("TestMessages",
                new List<GmailMessageInfo>());
        }

        // Retrieve messages from selected Gmail labels.
        var messages = await gmailMessageService.GetMessagesAsync(
            credential,
            selectedLabelIds,
            maxResults,
            cancellationToken);

        return View("TestMessages", messages);
    }

    [GoogleScopedAuthorize(
    "https://www.googleapis.com/auth/gmail.readonly")]
    public async Task<IActionResult> SyncMessages(
    [FromServices] IGoogleAuthProvider auth,
    [FromServices] IGmailMessageSyncService messageSyncService,
    int maxResults = 100,
    CancellationToken cancellationToken = default)
    {
        var credential = await auth.GetCredentialAsync(
            cancellationToken: cancellationToken);

        var result = await messageSyncService.SyncMessagesAsync(
            credential,
            maxResults,
            cancellationToken);

        return View("SyncMessages", result);
    }

    [HttpGet]
    public async Task<IActionResult> Messages(
        [FromServices] JobApplicationDbContext dbContext,
        int page = 1,
        int pageSize = 25,
        string filter = "Active",
        string classification = "All",
        CancellationToken cancellationToken = default)
    {
        // Validate pagination and filter parameters.
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 100);

        var validFilters = new[]
        {
            "Active",
            "All",
            "Pending",
            "Relevant",
            "NeedsReview",
            "Irrelevant",
            "Ignored"
        };

        if (!validFilters.Contains(filter))
        {
            filter = "Active";
        }

        var validClassifications = new[]
        {
            "All",
            "Unclassified",
            "Job Posting",
            "Recruiter Outreach",
            "Application Confirmation",
            "Interview Invitation",
            "Application Update",
            "Rejection",
            "Other"
        };

        if (!validClassifications.Contains(classification))
        {
            classification = "All";
        }

        // Counts include every stored message, regardless of the active filter.
        var allMessages = dbContext.GmailMessages.AsNoTracking();

        ViewBag.TotalStoredMessages = await allMessages.CountAsync(cancellationToken);
        ViewBag.PendingCount = await allMessages.CountAsync(
            m => m.TriageStatus == "Pending", cancellationToken);
        ViewBag.RelevantCount = await allMessages.CountAsync(
            m => m.TriageStatus == "Relevant", cancellationToken);
        ViewBag.NeedsReviewCount = await allMessages.CountAsync(
            m => m.TriageStatus == "NeedsReview", cancellationToken);
        ViewBag.IrrelevantCount = await allMessages.CountAsync(
            m => m.TriageStatus == "Irrelevant", cancellationToken);
        ViewBag.IgnoredCount = await allMessages.CountAsync(
            m => m.TriageStatus == "Ignored", cancellationToken);

        // By default, keep irrelevant and ignored messages out of the main list.
        var query = allMessages.AsQueryable();

        switch (filter)
        {
            case "Active":
                query = query.Where(m =>
                    m.TriageStatus != "Irrelevant" &&
                    m.TriageStatus != "Ignored");
                break;

            case "Pending":
            case "Relevant":
            case "NeedsReview":
            case "Irrelevant":
            case "Ignored":
                query = query.Where(m => m.TriageStatus == filter);
                break;

            case "All":
                // Intentionally show every stored message.
                break;
        }

        // Apply the independent AI classification filter.
        if (classification == "Unclassified")
        {
            query = query.Where(m => !m.IsProcessed);
        }
        else if (classification != "All")
        {
            query = query.Where(m =>
                m.IsProcessed && m.MessageCategory == classification);
        }

        var totalMessages = await query.CountAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            (double)totalMessages / pageSize);

        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }
        else if (totalPages == 0)
        {
            page = 1;
        }

        var messages = await query
            .OrderByDescending(message => message.MessageDate)
            .ThenByDescending(message => message.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(message => new GmailMessageViewModel
            {
                Id = message.Id,
                GmailMessageId = message.GmailMessageId,
                Subject = message.Subject,
                From = message.From,
                MessageDate = message.MessageDate,
                Snippet = message.Snippet,
                IsProcessed = message.IsProcessed,
                MessageCategory = message.MessageCategory,
                OpportunityExtractionStatus = message.OpportunityExtractionStatus,
                OpportunityExtractionSummary = message.OpportunityExtractionSummary
            })
            .ToListAsync(cancellationToken);

        // The existing list item model does not expose TriageStatus.
        // Supply status values separately so no unrelated view model needs to change.
        var messageIds = messages.Select(m => m.Id).ToList();

        ViewBag.MessageStatuses = await allMessages
            .Where(m => messageIds.Contains(m.Id))
            .Select(m => new { m.Id, m.TriageStatus })
            .ToDictionaryAsync(m => m.Id, m => m.TriageStatus, cancellationToken);

        ViewBag.SelectedFilter = filter;
        ViewBag.SelectedClassification = classification;

        var viewModel = new GmailMessageListViewModel
        {
            Messages = messages,
            TotalMessages = totalMessages,
            CurrentPage = page,
            PageSize = pageSize
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkUpdateTriageStatus(
        [FromForm] List<int> selectedIds,
        string status,
        [FromServices] JobApplicationDbContext dbContext,
        [FromServices] ILogger<GmailController> logger,
        int page = 1,
        int pageSize = 25,
        string filter = "Active",
        string classification = "All",
        CancellationToken cancellationToken = default)
    {
        var allowedStatuses = new[]
        {
            "Relevant",
            "Irrelevant",
            "NeedsReview",
            "Ignored"
        };

        if (!allowedStatuses.Contains(status))
        {
            TempData["MessageError"] = "Please select a valid bulk triage action.";
            return RedirectToAction(nameof(Messages), new { page, pageSize, filter, classification });
        }

        var ids = (selectedIds ?? new List<int>())
            .Where(id => id > 0)
            .Distinct()
            .Take(100)
            .ToList();

        if (ids.Count == 0)
        {
            TempData["MessageError"] = "Select at least one message first.";
            return RedirectToAction(nameof(Messages), new { page, pageSize, filter, classification });
        }

        try
        {
            var messagesToUpdate = await dbContext.GmailMessages
                .Where(message => ids.Contains(message.Id))
                .ToListAsync(cancellationToken);

            foreach (var message in messagesToUpdate)
            {
                message.TriageStatus = status;
                message.DateTriaged = DateTime.UtcNow;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            TempData["MessageSuccess"] =
                $"{messagesToUpdate.Count} message(s) successfully marked {status}. " +
                "The original Gmail messages were not changed.";
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Bulk Gmail message triage update failed.");
            TempData["MessageError"] =
                "The selected messages could not be updated. Please check the application logs.";
        }

        return RedirectToAction(nameof(Messages), new { page, pageSize, filter, classification });
    }

    [HttpGet]
    public async Task<IActionResult> MessageDetails(
        [FromServices] JobApplicationDbContext dbContext,
        int id,
        CancellationToken cancellationToken = default)
    {
        var message = await dbContext.GmailMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(
                message => message.Id == id,
                cancellationToken);

        if (message == null)
        {
            return NotFound();
        }

        var viewModel = new GmailMessageDetailsViewModel
        {
            Id = message.Id,
            GmailMessageId = message.GmailMessageId,
            ThreadId = message.ThreadId,
            Subject = message.Subject,
            From = message.From,
            To = message.To,
            MessageDate = message.MessageDate,
            Snippet = message.Snippet,
            Body = message.Body,
            LabelIds = message.LabelIds
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .ToList(),
            IsProcessed = message.IsProcessed,
            MessageCategory = message.MessageCategory,
            ClassificationConfidence = message.ClassificationConfidence,
            IsRelevant = message.IsRelevant,
            ClassificationSummary = message.ClassificationSummary,
            DateRetrieved = message.DateRetrieved,
            TriageStatus = message.TriageStatus,
            TriageConfidence = message.TriageConfidence,
            TriageSummary = message.TriageSummary,
            DateTriaged = message.DateTriaged
        };

        return View(viewModel);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClassifyMessage(
        int id,
        [FromServices] IGmailMessageProcessingService processingService,
        [FromServices] ILogger<GmailController> logger,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var processed = await processingService.ProcessMessageAsync(
                id,
                cancellationToken);

            TempData["SuccessMessage"] = processed
                ? "The email was successfully classified by AI."
                : "This email has already been classified.";
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Individual Gmail message classification failed for record {Id}",
                id);

            TempData["ErrorMessage"] =
                "Classification failed. Please check the application logs.";
        }

        return RedirectToAction(
            nameof(MessageDetails),
            new { id });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReclassifyMessage(
        int id,
        [FromServices] IGmailMessageProcessingService processingService,
        [FromServices] ILogger<GmailController> logger,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await processingService.ReclassifyMessageAsync(
                id,
                cancellationToken);

            TempData["SuccessMessage"] =
                "The email was successfully reclassified by AI.";
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Individual Gmail message reclassification failed for record {Id}",
                id);

            TempData["ErrorMessage"] =
                "Reclassification failed. Please check the application logs.";
        }

        return RedirectToAction(
            nameof(MessageDetails),
            new { id });
    }

    [HttpGet]
    public async Task<IActionResult> ExtractJobOpportunities(
        [FromServices] JobApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var viewModel = await BuildExtractionViewModelAsync(
            dbContext,
            cancellationToken);

        return View(viewModel);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExtractJobOpportunities(
        int selectedMessageId,
        [FromServices] JobApplicationDbContext dbContext,
        [FromServices] IJobOpportunityExtractionProcessingService
            extractionService,
        [FromServices] ILogger<GmailController> logger,
        CancellationToken cancellationToken = default)
    {
        var viewModel = new GmailJobExtractionViewModel
        {
            SelectedMessageId = selectedMessageId
        };

        try
        {
            var result = await extractionService.ExtractAndSaveAsync(
                selectedMessageId,
                cancellationToken);

            viewModel.OpportunitiesExtracted =
                result.OpportunitiesExtracted;

            viewModel.OpportunitiesSaved =
                result.OpportunitiesSaved;

            viewModel.DuplicatesSkipped =
                result.DuplicatesSkipped;

            viewModel.EmailSubject = result.EmailSubject;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Job opportunity extraction failed for Gmail record {Id}",
                selectedMessageId);

            viewModel.ErrorMessage =
                "The extraction operation failed. Please check the " +
                "application logs for details.";
        }

        var refreshedViewModel = await BuildExtractionViewModelAsync(
            dbContext,
            cancellationToken);

        refreshedViewModel.SelectedMessageId =
            viewModel.SelectedMessageId;

        refreshedViewModel.OpportunitiesExtracted =
            viewModel.OpportunitiesExtracted;

        refreshedViewModel.OpportunitiesSaved =
            viewModel.OpportunitiesSaved;

        refreshedViewModel.DuplicatesSkipped =
            viewModel.DuplicatesSkipped;

        refreshedViewModel.EmailSubject =
            viewModel.EmailSubject;

        refreshedViewModel.ErrorMessage =
            viewModel.ErrorMessage;

        return View(refreshedViewModel);
    }

    [HttpGet]
    public async Task<IActionResult> MessageTriage(
        [FromServices] JobApplicationDbContext dbContext,
        string status = "Pending",
        CancellationToken cancellationToken = default)
    {
        // Allow only recognized triage statuses.
        var validStatuses = new[]
        {
        "Pending",
        "Relevant",
        "Irrelevant",
        "NeedsReview",
        "Ignored"
    };

        if (!validStatuses.Contains(status))
        {
            status = "Pending";
        }

        // Retrieve counts for each triage status.
        var viewModel = new GmailMessageTriageViewModel
        {
            PendingCount = await dbContext.GmailMessages
                .CountAsync(m => m.TriageStatus == "Pending",
                    cancellationToken),

            RelevantCount = await dbContext.GmailMessages
                .CountAsync(m => m.TriageStatus == "Relevant",
                    cancellationToken),

            IrrelevantCount = await dbContext.GmailMessages
                .CountAsync(m => m.TriageStatus == "Irrelevant",
                    cancellationToken),

            NeedsReviewCount = await dbContext.GmailMessages
                .CountAsync(m => m.TriageStatus == "NeedsReview",
                    cancellationToken),

            IgnoredCount = await dbContext.GmailMessages
                .CountAsync(m => m.TriageStatus == "Ignored",
                    cancellationToken),

            SelectedStatus = status
        };

        // Retrieve messages for the selected status.
        viewModel.Messages = await dbContext.GmailMessages
            .AsNoTracking()
            .Where(m => m.TriageStatus == status)
            .OrderByDescending(m => m.MessageDate)
            .ThenByDescending(m => m.Id)
            .Take(100)
            .Select(m => new GmailMessageTriageItemViewModel
            {
                Id = m.Id,
                Subject = m.Subject,
                From = m.From,
                MessageDate = m.MessageDate,
                TriageStatus = m.TriageStatus,
                TriageConfidence = m.TriageConfidence,
                TriageSummary = m.TriageSummary,
                DateTriaged = m.DateTriaged
            })
            .ToListAsync(cancellationToken);

        return View(viewModel);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTriageStatus(
        int id,
        string status,
        string? returnUrl,
        [FromServices] JobApplicationDbContext dbContext,
        [FromServices] ILogger<GmailController> logger,
        CancellationToken cancellationToken = default)
    {
        var allowedStatuses = new[]
        {
            "Relevant",
            "Irrelevant",
            "NeedsReview",
            "Ignored"
        };

        if (!allowedStatuses.Contains(status))
        {
            TempData["TriageErrorMessage"] =
                "The requested triage status is invalid.";

            return RedirectToAction(
                nameof(MessageTriage),
                new { status = "Pending" });
        }

        try
        {
            var message = await dbContext.GmailMessages
                .FirstOrDefaultAsync(
                    m => m.Id == id,
                    cancellationToken);

            if (message == null)
            {
                return NotFound();
            }

            message.TriageStatus = status;
            message.DateTriaged = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            TempData["TriageSuccessMessage"] =
                $"Message status successfully changed to {status}.";
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Manual Gmail triage status update failed for record {Id}",
                id);

            TempData["TriageErrorMessage"] =
                "Status update failed. Please check the application logs.";
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(
            nameof(MessageTriage),
            new { status = status });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TriageMessages(
        int maxMessages,
        [FromServices] IGmailMessageTriageProcessingService triageService,
        [FromServices] ILogger<GmailController> logger,
        CancellationToken cancellationToken = default)
    {
        maxMessages = Math.Clamp(maxMessages, 1, 100);

        try
        {
            var result = await triageService.TriageMessagesAsync(
                maxMessages,
                cancellationToken);

            TempData["TriageSuccessMessage"] =
                $"Triage completed. " +
                $"{result.SuccessfullyTriaged} messages successfully triaged " +
                $"out of {result.TotalMessagesFound} found. " +
                $"{result.FailedCount} failed.";

            if (result.Errors.Count > 0)
            {
                logger.LogWarning(
                    "Gmail triage completed with {FailedCount} failures: {Errors}",
                    result.FailedCount,
                    string.Join(" | ", result.Errors));

                TempData["TriageErrorMessage"] =
                    $"{result.FailedCount} messages could not be triaged. " +
                    "Check the application logs for details.";
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Batch Gmail message triage failed.");

            TempData["TriageErrorMessage"] =
                "Batch triage failed. Please check the application logs.";
        }

        return RedirectToAction(
            nameof(MessageTriage),
            new { status = "Pending" });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TriageMessage(
        int id,
        string? returnUrl,
        [FromServices] IGmailMessageTriageProcessingService triageService,
        [FromServices] ILogger<GmailController> logger,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var triaged = await triageService.TriageMessageAsync(
                id,
                cancellationToken);

            TempData["TriageSuccessMessage"] = triaged
                ? "The message was successfully triaged by AI."
                : "This message has already been triaged.";
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Individual Gmail message triage failed for record {Id}",
                id);

            TempData["TriageErrorMessage"] =
                "Individual triage failed. Please check the application logs.";
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(MessageTriage));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessRelevantMessages(
        int maxMessages,
        [FromServices] IGmailMessageProcessingService processingService,
        [FromServices] IJobOpportunityExtractionProcessingService extractionService,
        [FromServices] JobApplicationDbContext dbContext,
        [FromServices] ILogger<GmailController> logger,
        string processingMode = "All",
        [FromForm] List<int>? selectedIds = null,
        CancellationToken cancellationToken = default)
    {
        maxMessages = Math.Clamp(maxMessages, 1, 100);
        processingMode = processingMode == "Selected" ? "Selected" : "All";

        var requestedIds = (selectedIds ?? new List<int>())
            .Where(id => id > 0)
            .Distinct()
            .Take(100)
            .ToList();

        if (processingMode == "Selected" && requestedIds.Count == 0)
        {
            TempData["MessageError"] =
                "Select at least one message before choosing Selected Messages Only.";
            return RedirectToAction(nameof(Messages),
                new { filter = "Relevant", classification = "All" });
        }

        var errors = new List<string>();
        var classificationTotal = 0;
        var classificationSucceeded = 0;
        var classificationFailed = 0;
        var extractionMessagesProcessed = 0;
        var opportunityMessagesFound = 0;
        var noOpportunityMessages = 0;
        var opportunitiesExtracted = 0;
        var opportunitiesSaved = 0;
        var duplicatesSkipped = 0;
        var extractionFailedCount = 0;

        try
        {
            if (processingMode == "All")
            {
                // Existing batch behavior: classify the oldest unprocessed Relevant messages.
                var classificationResult =
                    await processingService.ProcessMessagesAsync(
                        maxMessages,
                        cancellationToken);

                classificationTotal = classificationResult.TotalMessagesFound;
                classificationSucceeded = classificationResult.SuccessfullyProcessed;
                classificationFailed = classificationResult.FailedCount;
                errors.AddRange(classificationResult.Errors);
            }
            else
            {
                // Selected mode: classification is restricted to checked, eligible records.
                var selectedClassificationIds = await dbContext.GmailMessages
                    .AsNoTracking()
                    .Where(message =>
                        requestedIds.Contains(message.Id) &&
                        message.TriageStatus == "Relevant" &&
                        !message.IsProcessed)
                    .OrderBy(message => message.MessageDate)
                    .ThenBy(message => message.Id)
                    .Select(message => message.Id)
                    .Take(maxMessages)
                    .ToListAsync(cancellationToken);

                classificationTotal = selectedClassificationIds.Count;

                foreach (var messageId in selectedClassificationIds)
                {
                    try
                    {
                        var processed = await processingService.ProcessMessageAsync(
                            messageId, cancellationToken);

                        if (processed)
                            classificationSucceeded++;
                    }
                    catch (OperationCanceledException)
                        when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        classificationFailed++;
                        errors.Add($"Message ID {messageId}: {ex.Message}");
                        logger.LogError(
                            ex,
                            "Selected Gmail message classification failed for record {Id}",
                            messageId);
                    }
                }
            }

            // In Selected mode, only checked IDs can enter extraction. In All mode,
            // the query retains its previous database-wide eligible-message behavior.
            var extractionQuery = dbContext.GmailMessages
                .AsNoTracking()
                .Where(message =>
                    message.TriageStatus == "Relevant" &&
                    message.IsProcessed &&
                    (message.MessageCategory == "Job Posting" ||
                     message.MessageCategory == "Recruiter Outreach") &&
                    (message.OpportunityExtractionStatus == "NotProcessed" ||
                     message.OpportunityExtractionStatus == "Failed") &&
                    !dbContext.ExtractedJobOpportunities.Any(opportunity =>
                        opportunity.SourceEmailId == message.GmailMessageId));

            if (processingMode == "Selected")
            {
                extractionQuery = extractionQuery.Where(
                    message => requestedIds.Contains(message.Id));
            }

            var extractionMessageIds = await extractionQuery
                .OrderBy(message => message.MessageDate)
                .ThenBy(message => message.Id)
                .Select(message => message.Id)
                .Take(maxMessages)
                .ToListAsync(cancellationToken);

            foreach (var messageId in extractionMessageIds)
            {
                try
                {
                    var extractionResult =
                        await extractionService.ExtractAndSaveAsync(
                            messageId,
                            cancellationToken);

                    extractionMessagesProcessed++;
                    opportunitiesExtracted += extractionResult.OpportunitiesExtracted;
                    opportunitiesSaved += extractionResult.OpportunitiesSaved;
                    duplicatesSkipped += extractionResult.DuplicatesSkipped;

                    if (extractionResult.OpportunitiesExtracted > 0)
                        opportunityMessagesFound++;
                    else
                        noOpportunityMessages++;
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    extractionFailedCount++;
                    errors.Add($"Message ID {messageId}: {ex.Message}");

                    logger.LogError(
                        ex,
                        "Relevant Gmail message opportunity extraction failed for record {Id}",
                        messageId);
                }
            }

            var modeDescription = processingMode == "Selected"
                ? $"Selected-message processing ({requestedIds.Count} selected): "
                : "All-eligible-message processing: ";

            TempData["MessageSuccess"] =
                modeDescription +
                $"Classification: {classificationSucceeded} of {classificationTotal} " +
                $"eligible messages processed; extraction: {extractionMessagesProcessed} " +
                $"messages processed, {opportunityMessagesFound} with job opportunities " +
                $"and {noOpportunityMessages} with no specific opportunity; " +
                $"{opportunitiesExtracted} opportunities identified, " +
                $"{opportunitiesSaved} saved, and {duplicatesSkipped} duplicates skipped. " +
                "Original Gmail messages were not changed.";

            if (classificationFailed > 0 || extractionFailedCount > 0)
            {
                TempData["MessageError"] =
                    $"{classificationFailed} classification failure(s) and " +
                    $"{extractionFailedCount} extraction failure(s). " +
                    "Failed extraction messages can be retried on a later run. " +
                    "See the application logs for details.";
            }

            if (errors.Count > 0)
            {
                logger.LogWarning(
                    "Relevant Gmail message processing completed with errors: {Errors}",
                    string.Join(" | ", errors));
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Batch processing of Relevant Gmail messages failed.");

            TempData["MessageError"] =
                "Relevant-message processing failed. Please check the application logs.";
        }

        return RedirectToAction(
            nameof(Messages),
            new { filter = "Relevant", classification = "All" });
    }

    [HttpGet]
    public async Task<IActionResult> ClassifyMessages(
        [FromServices] JobApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var classifiedMessages = await dbContext.GmailMessages
            .AsNoTracking()
            .Where(message => message.IsProcessed)
            .OrderByDescending(message => message.DateProcessed)
            .Take(100)
            .Select(message => new GmailClassifiedMessageViewModel
            {
                Id = message.Id,
                Subject = message.Subject,
                From = message.From,
                MessageDate = message.MessageDate,
                MessageCategory = message.MessageCategory,
                ClassificationConfidence =
                    message.ClassificationConfidence,
                ClassificationSummary =
                    message.ClassificationSummary,
                IsRelevant = message.IsRelevant,
                DateProcessed = message.DateProcessed
            })
            .ToListAsync(cancellationToken);

        var viewModel = new GmailClassificationViewModel
        {
            MaxMessages = 5,
            ClassifiedMessages = classifiedMessages
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClassifyMessages(
        int maxMessages,
        [FromServices] IGmailMessageProcessingService processingService,
        [FromServices] JobApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        maxMessages = Math.Clamp(maxMessages, 1, 100);

        var result = await processingService.ProcessMessagesAsync(
            maxMessages,
            cancellationToken);

        var classifiedMessages = await dbContext.GmailMessages
            .AsNoTracking()
            .Where(message => message.IsProcessed)
            .OrderByDescending(message => message.DateProcessed)
            .Take(100)
            .Select(message => new GmailClassifiedMessageViewModel
            {
                Id = message.Id,
                Subject = message.Subject,
                From = message.From,
                MessageDate = message.MessageDate,
                MessageCategory = message.MessageCategory,
                ClassificationConfidence =
                    message.ClassificationConfidence,
                ClassificationSummary =
                    message.ClassificationSummary,
                IsRelevant = message.IsRelevant,
                DateProcessed = message.DateProcessed
            })
            .ToListAsync(cancellationToken);

        var viewModel = new GmailClassificationViewModel
        {
            TotalMessagesFound = result.TotalMessagesFound,
            SuccessfullyProcessed = result.SuccessfullyProcessed,
            FailedCount = result.FailedCount,
            Errors = result.Errors,
            MaxMessages = maxMessages,
            ClassifiedMessages = classifiedMessages
        };

        return View(viewModel);
    }


    private static async Task<GmailJobExtractionViewModel>
        BuildExtractionViewModelAsync(
            JobApplicationDbContext dbContext,
            CancellationToken cancellationToken)
    {
        var messages = await dbContext.GmailMessages
            .AsNoTracking()
            .Where(message =>
                message.IsProcessed &&
                message.TriageStatus == "Relevant" &&
                (message.MessageCategory == "Job Posting" ||
                 message.MessageCategory == "Recruiter Outreach"))
            .OrderByDescending(message => message.MessageDate)
            .Select(message => new
            {
                message.Id,
                message.GmailMessageId,
                message.Subject,
                message.From,
                message.MessageDate,
                message.MessageCategory
            })
            .ToListAsync(cancellationToken);

        var sourceEmailIds = messages
            .Select(message => message.GmailMessageId)
            .ToList();

        var extractedCounts = new Dictionary<string, int>();

        if (sourceEmailIds.Count > 0)
        {
            extractedCounts =
                await dbContext.ExtractedJobOpportunities
                    .AsNoTracking()
                    .Where(opportunity =>
                        sourceEmailIds.Contains(opportunity.SourceEmailId))
                    .GroupBy(opportunity => opportunity.SourceEmailId)
                    .Select(group => new
                    {
                        SourceEmailId = group.Key,
                        Count = group.Count()
                    })
                    .ToDictionaryAsync(
                        item => item.SourceEmailId,
                        item => item.Count,
                        cancellationToken);
        }

        return new GmailJobExtractionViewModel
        {
            EligibleMessages = messages.Select(message =>
                new GmailMessageForExtractionViewModel
                {
                    Id = message.Id,
                    Subject = message.Subject,
                    From = message.From,
                    MessageDate = message.MessageDate,
                    MessageCategory = message.MessageCategory,
                    ExistingExtractedCount =
                        extractedCounts.TryGetValue(
                            message.GmailMessageId,
                            out var count)
                            ? count
                            : 0
                }).ToList()
        };
    }

}
