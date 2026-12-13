using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IGmailMessageProcessingService
{
    Task<GmailMessageProcessingResult> ProcessMessagesAsync(
        int maxMessages = 25,
        CancellationToken cancellationToken = default);

    Task<bool> ProcessMessageAsync(
        int gmailMessageRecordId,
        CancellationToken cancellationToken = default);

    Task<bool> ReclassifyMessageAsync(
        int gmailMessageRecordId,
        CancellationToken cancellationToken = default);
}
