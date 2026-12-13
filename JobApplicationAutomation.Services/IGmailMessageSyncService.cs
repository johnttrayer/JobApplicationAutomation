
using Google.Apis.Auth.OAuth2;

namespace JobApplicationAutomation.Services;

public interface IGmailMessageSyncService
{
    Task<GmailMessageSyncResult> SyncMessagesAsync(
        GoogleCredential credential,
        int maxResults = 100,
        CancellationToken cancellationToken = default);
}

public class GmailMessageSyncResult
{
    public int RetrievedCount { get; set; }

    public int NewMessagesCount { get; set; }

    public int DuplicateCount { get; set; }

    public int SelectedLabelsCount { get; set; }
}
