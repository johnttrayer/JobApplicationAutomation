
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IGmailMessageClassificationService
{
    Task<GmailMessageClassificationResult> ClassifyMessageAsync(
        string subject,
        string from,
        string body,
        CancellationToken cancellationToken = default);
}
