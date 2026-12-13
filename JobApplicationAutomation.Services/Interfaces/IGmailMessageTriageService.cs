
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IGmailMessageTriageService
{
    Task<GmailMessageTriageResult> TriageMessageAsync(
        string subject,
        string from,
        string body,
        CancellationToken cancellationToken = default);
}
