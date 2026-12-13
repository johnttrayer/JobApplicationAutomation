
namespace JobApplicationAutomation.Services.Models;

public class JobPostingResearchResult
{
    public string OriginalPostingUrl { get; set; } = string.Empty;

    public string FinalPostingUrl { get; set; } = string.Empty;

    public string ApplyUrl { get; set; } = string.Empty;

    public string FullJobDescription { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string WorkArrangement { get; set; } = string.Empty;

    public string EmploymentType { get; set; } = string.Empty;

    public string SalaryRange { get; set; } = string.Empty;

    public string ResearchStatus { get; set; } = "PendingResearch";

    public string ResearchNotes { get; set; } = string.Empty;

    public DateTime? DateResearched { get; set; }
}
