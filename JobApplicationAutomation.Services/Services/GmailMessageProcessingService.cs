
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Services.Services;

public class GmailMessageProcessingService
    : IGmailMessageProcessingService
{
    private readonly JobApplicationDbContext _dbContext;
    private readonly IGmailMessageClassificationService _classificationService;

    public GmailMessageProcessingService(
        JobApplicationDbContext dbContext,
        IGmailMessageClassificationService classificationService)
    {
        _dbContext = dbContext;
        _classificationService = classificationService;
    }

    public async Task<GmailMessageProcessingResult> ProcessMessagesAsync(
        int maxMessages = 25,
        CancellationToken cancellationToken = default)
    {
        maxMessages = Math.Clamp(maxMessages, 1, 100);

        var result = new GmailMessageProcessingResult();

        var messages = await _dbContext.GmailMessages
            .Where(m => m.TriageStatus == "Relevant" && !m.IsProcessed)
            .OrderBy(m => m.MessageDate)
            .ThenBy(m => m.Id)
            .Take(maxMessages)
            .ToListAsync(cancellationToken);

        result.TotalMessagesFound = messages.Count;

        foreach (var message in messages)
        {
            try
            {
                var classification =
                    await _classificationService.ClassifyMessageAsync(
                        message.Subject,
                        message.From,
                        message.Body,
                        cancellationToken);

                message.MessageCategory =
                    classification.MessageCategory;

                message.ClassificationConfidence =
                    classification.ClassificationConfidence;

                message.ClassificationSummary =
                    classification.ClassificationSummary;

                message.IsRelevant =
                    classification.IsRelevant;

                message.AiEvaluation =
                    classification.AiEvaluation;

                message.DateProcessed = DateTime.UtcNow;

                message.IsProcessed = true;

                await _dbContext.SaveChangesAsync(cancellationToken);

                result.SuccessfullyProcessed++;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                result.FailedCount++;

                result.Errors.Add(
                    $"Message ID {message.Id}: {ex.Message}");
            }
        }

        return result;
    }

    public async Task<bool> ProcessMessageAsync(
        int gmailMessageRecordId,
        CancellationToken cancellationToken = default)
    {
        var message = await _dbContext.GmailMessages
            .FirstOrDefaultAsync(
                m => m.Id == gmailMessageRecordId,
                cancellationToken);

        if (message == null)
        {
            throw new KeyNotFoundException(
                $"Gmail message record {gmailMessageRecordId} was not found.");
        }

        if (message.TriageStatus != "Relevant")
        {
            throw new InvalidOperationException(
                "Only Gmail messages marked Relevant can be classified. " +
                $"Current triage status: {message.TriageStatus}.");
        }

        if (message.IsProcessed)
        {
            return false;
        }

        var classification =
            await _classificationService.ClassifyMessageAsync(
                message.Subject,
                message.From,
                message.Body,
                cancellationToken);

        message.MessageCategory =
            classification.MessageCategory;

        message.ClassificationConfidence =
            classification.ClassificationConfidence;

        message.ClassificationSummary =
            classification.ClassificationSummary;

        message.IsRelevant =
            classification.IsRelevant;

        message.AiEvaluation =
            classification.AiEvaluation;

        message.DateProcessed = DateTime.UtcNow;

        message.IsProcessed = true;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ReclassifyMessageAsync(
        int gmailMessageRecordId,
        CancellationToken cancellationToken = default)
    {
        var message = await _dbContext.GmailMessages
            .FirstOrDefaultAsync(
                m => m.Id == gmailMessageRecordId,
                cancellationToken);

        if (message == null)
        {
            throw new KeyNotFoundException(
                $"Gmail message record {gmailMessageRecordId} was not found.");
        }

        var classification =
            await _classificationService.ClassifyMessageAsync(
                message.Subject,
                message.From,
                message.Body,
                cancellationToken);

        message.MessageCategory =
            classification.MessageCategory;

        message.ClassificationConfidence =
            classification.ClassificationConfidence;

        message.ClassificationSummary =
            classification.ClassificationSummary;

        message.IsRelevant =
            classification.IsRelevant;

        message.AiEvaluation =
            classification.AiEvaluation;

        message.DateProcessed = DateTime.UtcNow;

        message.IsProcessed = true;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }
}
