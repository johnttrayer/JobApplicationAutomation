
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IJobOpportunityExtractionService
{
    Task<JobOpportunityExtractionResult> ExtractOpportunitiesAsync(
        string subject,
        string from,
        string body,
        CancellationToken cancellationToken = default,
        int? gmailMessageRecordId = null);
}
