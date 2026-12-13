
using Google.Apis.Auth.OAuth2;
using JobApplicationAutomation.Gmail.Models;

namespace JobApplicationAutomation.Gmail.Services;

public interface IGmailMessageService
{
    Task<IReadOnlyList<GmailMessageInfo>> GetMessagesAsync(
        GoogleCredential credential,
        IEnumerable<string> labelIds,
        int maxResults = 100,
        CancellationToken cancellationToken = default);
}
