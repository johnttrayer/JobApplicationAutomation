namespace JobApplicationAutomation.Services.Models;

public sealed class CoverLetterDraft
{
    public int JobApplicationId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string CoverLetterText { get; set; } = string.Empty;
}
