
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IJobPostingResearchService
{
    Task<JobPostingResearchResult> ResearchPostingAsync(
        string postingUrl,
        CancellationToken cancellationToken = default);
}
