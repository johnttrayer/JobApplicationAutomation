using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface ICoverLetterGenerationService
{
    Task<CoverLetterDraft> GenerateDraftAsync(
        int jobApplicationId,
        bool includeAccommodationRequest = false,
        CancellationToken cancellationToken = default);
}
