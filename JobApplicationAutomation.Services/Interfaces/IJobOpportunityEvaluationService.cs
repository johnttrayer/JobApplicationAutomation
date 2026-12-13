using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IJobOpportunityEvaluationService
{
    Task<JobOpportunityEvaluationResult> EvaluateOpportunityAsync(
        int extractedOpportunityId,
        CancellationToken cancellationToken = default);
}