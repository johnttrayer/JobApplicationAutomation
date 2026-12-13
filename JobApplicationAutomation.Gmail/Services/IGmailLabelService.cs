using Google.Apis.Auth.OAuth2;
using JobApplicationAutomation.Gmail.Models;

namespace JobApplicationAutomation.Gmail.Services;

public interface IGmailLabelService
{
    Task<IReadOnlyList<GmailLabelInfo>> GetLabelsAsync(
        GoogleCredential credential,
        CancellationToken cancellationToken = default);
}