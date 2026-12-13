
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IJobOpportunityExtractionProcessingService
{
    Task<JobOpportunityExtractionProcessResult> ExtractAndSaveAsync(
        int gmailMessageRecordId,
        CancellationToken cancellationToken = default);
}
