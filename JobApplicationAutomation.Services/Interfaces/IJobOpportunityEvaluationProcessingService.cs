using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IJobOpportunityEvaluationProcessingService
{
    Task<JobOpportunityEvaluationProcessingResult> EvaluateOpportunityAsync(
        int extractedOpportunityId,
        CancellationToken cancellationToken = default);
}