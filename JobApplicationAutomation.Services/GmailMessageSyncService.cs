
using Google.Apis.Auth.OAuth2;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Gmail.Services;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace JobApplicationAutomation.Services;

public class GmailMessageSyncService : IGmailMessageSyncService
{
    private readonly JobApplicationDbContext _dbContext;
    private readonly IGmailMessageService _gmailMessageService;

    public GmailMessageSyncService(
        JobApplicationDbContext dbContext,
        IGmailMessageService gmailMessageService)
    {
        _dbContext = dbContext;
        _gmailMessageService = gmailMessageService;
    }

    public async Task<GmailMessageSyncResult> SyncMessagesAsync(
        GoogleCredential credential,
        int maxResults = 100,
        CancellationToken cancellationToken = default)
    {
        maxResults = Math.Clamp(maxResults, 1, 500);

        var result = new GmailMessageSyncResult();

        // Retrieve selected Gmail labels.
        var selectedLabels = await _dbContext.MonitoredGmailLabels
            .Where(label => label.IsSelected)
            .ToListAsync(cancellationToken);

        result.SelectedLabelsCount = selectedLabels.Count;

        if (selectedLabels.Count == 0)
            return result;

        var labelIds = selectedLabels
            .Select(label => label.GmailLabelId)
            .ToList();

        // Retrieve Gmail messages.
        var messages = await _gmailMessageService.GetMessagesAsync(
            credential,
            labelIds,
            maxResults,
            cancellationToken);

        result.RetrievedCount = messages.Count;

        // Identify messages already stored in SQL Server.
        var messageIds = messages
            .Select(message => message.Id)
            .Distinct()
            .ToList();

        var existingIds = await _dbContext.GmailMessages
            .Where(message =>
                messageIds.Contains(message.GmailMessageId))
            .Select(message => message.GmailMessageId)
            .ToHashSetAsync(cancellationToken);

        // Insert only previously unseen messages.
        foreach (var message in messages)
        {
            if (existingIds.Contains(message.Id))
            {
                result.DuplicateCount++;
                continue;
            }

            var entity = new GmailMessage
            {
                GmailMessageId = message.Id,
                ThreadId = message.ThreadId,
                Subject = message.Subject,
                From = message.From,
                To = message.To,
                Snippet = message.Snippet,
                Body = message.Body,
                MessageDate = message.Date,
                LabelIds = string.Join(",", message.LabelIds),
                IsProcessed = false,
                DateRetrieved = DateTime.UtcNow
            };

            _dbContext.GmailMessages.Add(entity);

            // Prevent duplicates within this batch.
            existingIds.Add(message.Id);

            result.NewMessagesCount++;
        }

        if (result.NewMessagesCount > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return result;
    }
}
