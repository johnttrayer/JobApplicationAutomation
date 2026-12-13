
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Services.Services;

public class GmailMessageTriageProcessingService
    : IGmailMessageTriageProcessingService
{
    private readonly JobApplicationDbContext _dbContext;
    private readonly IGmailMessageTriageService _triageService;

    public GmailMessageTriageProcessingService(
        JobApplicationDbContext dbContext,
        IGmailMessageTriageService triageService)
    {
        _dbContext = dbContext;
        _triageService = triageService;
    }

    public async Task<GmailMessageTriageProcessingResult>
        TriageMessagesAsync(
            int maxMessages = 50,
            CancellationToken cancellationToken = default)
    {
        maxMessages = Math.Clamp(maxMessages, 1, 100);

        var result = new GmailMessageTriageProcessingResult();

        var messages = await _dbContext.GmailMessages
            .Where(m => m.TriageStatus == "Pending")
            .OrderBy(m => m.MessageDate)
            .ThenBy(m => m.Id)
            .Take(maxMessages)
            .ToListAsync(cancellationToken);

        result.TotalMessagesFound = messages.Count;

        foreach (var message in messages)
        {
            try
            {
                var triage = await _triageService.TriageMessageAsync(
                    message.Subject,
                    message.From,
                    message.Body,
                    cancellationToken);

                message.TriageStatus = triage.TriageStatus;
                message.TriageConfidence = triage.TriageConfidence;
                message.TriageSummary = triage.TriageSummary;
                message.DateTriaged = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                result.SuccessfullyTriaged++;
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

    public async Task<bool> TriageMessageAsync(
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

        if (message.TriageStatus != "Pending")
        {
            return false;
        }

        var triage = await _triageService.TriageMessageAsync(
            message.Subject,
            message.From,
            message.Body,
            cancellationToken);

        message.TriageStatus = triage.TriageStatus;
        message.TriageConfidence = triage.TriageConfidence;
        message.TriageSummary = triage.TriageSummary;
        message.DateTriaged = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }
}
