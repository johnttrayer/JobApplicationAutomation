using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Interfaces;

public interface IManualJobPostingExtractionService
{
    Task<ManualJobPostingExtractionResult> ExtractAsync(
        string rawPostingContent,
        string? sourceUrl,
        string currentJobTitle,
        string currentCompanyName,
        CancellationToken cancellationToken = default);
}
