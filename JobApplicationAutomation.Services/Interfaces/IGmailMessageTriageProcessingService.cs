
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IGmailMessageTriageProcessingService
{
    Task<GmailMessageTriageProcessingResult> TriageMessagesAsync(
        int maxMessages = 50,
        CancellationToken cancellationToken = default);

    Task<bool> TriageMessageAsync(
        int gmailMessageRecordId,
        CancellationToken cancellationToken = default);
}
