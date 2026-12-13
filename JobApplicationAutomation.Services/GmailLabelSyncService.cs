
using Google.Apis.Auth.OAuth2;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Gmail.Services;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Services;

public interface IGmailLabelSyncService
{
    Task<IReadOnlyList<MonitoredGmailLabel>> SyncLabelsAsync(
        GoogleCredential credential,
        CancellationToken cancellationToken = default);
}

public class GmailLabelSyncService : IGmailLabelSyncService
{
    private readonly JobApplicationDbContext _dbContext;
    private readonly IGmailLabelService _gmailLabelService;

    public GmailLabelSyncService(
        JobApplicationDbContext dbContext,
        IGmailLabelService gmailLabelService)
    {
        _dbContext = dbContext;
        _gmailLabelService = gmailLabelService;
    }

    public async Task<IReadOnlyList<MonitoredGmailLabel>> SyncLabelsAsync(
        GoogleCredential credential,
        CancellationToken cancellationToken = default)
    {
        // Retrieve the latest labels from Gmail.
        var gmailLabels = await _gmailLabelService.GetLabelsAsync(
            credential,
            cancellationToken);

        // Load existing database records.
        var existingLabels = await _dbContext.MonitoredGmailLabels
            .ToListAsync(cancellationToken);

        var existingByGmailId = existingLabels.ToDictionary(
            label => label.GmailLabelId);

        var syncDate = DateTime.UtcNow;

        foreach (var gmailLabel in gmailLabels)
        {
            if (existingByGmailId.TryGetValue(
                gmailLabel.Id, out var existingLabel))
            {
                // Update Gmail information, preserving IsSelected.
                existingLabel.Name = gmailLabel.Name;
                existingLabel.Type = gmailLabel.Type ?? string.Empty;
                existingLabel.LastSynced = syncDate;
            }
            else
            {
                // Newly discovered labels default to unselected.
                var newLabel = new MonitoredGmailLabel
                {
                    GmailLabelId = gmailLabel.Id,
                    Name = gmailLabel.Name,
                    Type = gmailLabel.Type ?? string.Empty,
                    IsSelected = false,
                    DateAdded = syncDate,
                    LastSynced = syncDate
                };

                _dbContext.MonitoredGmailLabels.Add(newLabel);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await _dbContext.MonitoredGmailLabels
            .OrderBy(label => label.Type)
            .ThenBy(label => label.Name)
            .ToListAsync(cancellationToken);
    }
}
