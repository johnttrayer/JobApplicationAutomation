
namespace JobApplicationAutomation.Services.Models;

public class GmailMessageTriageResult
{
    public string TriageStatus { get; set; } = "NeedsReview";

    public int TriageConfidence { get; set; }

    public string TriageSummary { get; set; } = string.Empty;
}
