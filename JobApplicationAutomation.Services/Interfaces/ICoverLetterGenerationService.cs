using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface ICoverLetterGenerationService
{
    Task<CoverLetterDraft> GenerateDraftAsync(
        int jobApplicationId,
        CancellationToken cancellationToken = default);
}
