using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IResumeGenerationService
{
    Task<ResumeDraft> GenerateDraftAsync(
        int jobApplicationId,
        CancellationToken cancellationToken = default);
}
