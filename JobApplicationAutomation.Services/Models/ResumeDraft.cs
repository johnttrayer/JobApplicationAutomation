namespace JobApplicationAutomation.Services.Models;

public sealed class ResumeDraft
{
    public int JobApplicationId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public int TargetPageCount { get; set; } = 3;
    public string MatchSummary { get; set; } = string.Empty;
    public string QualityNotes { get; set; } = string.Empty;
    public int EstimatedWordCount { get; set; }
    public string ResumeText { get; set; } = string.Empty;
}
