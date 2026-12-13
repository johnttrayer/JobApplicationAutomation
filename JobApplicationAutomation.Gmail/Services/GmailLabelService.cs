using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Services;
using JobApplicationAutomation.Gmail.Models;

namespace JobApplicationAutomation.Gmail.Services;

public class GmailLabelService : IGmailLabelService
{
    public async Task<IReadOnlyList<GmailLabelInfo>> GetLabelsAsync(
        GoogleCredential credential,
        CancellationToken cancellationToken = default)
    {
        var gmailService = new GmailService(
            new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "JobApplicationAutomation"
            });

        var response = await gmailService.Users.Labels
            .List("me")
            .ExecuteAsync(cancellationToken);

        var labels = response.Labels?
            .Select(label => new GmailLabelInfo
            {
                Id = label.Id,
                Name = label.Name,
                Type = label.Type
            })
            .OrderBy(label => label.Type)
            .ThenBy(label => label.Name)
            .ToList();

        return labels ?? new List<GmailLabelInfo>();
    }
}