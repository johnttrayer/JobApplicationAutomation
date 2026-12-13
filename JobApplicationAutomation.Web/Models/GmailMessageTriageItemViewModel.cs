
namespace JobApplicationAutomation.Web.Models;

public class GmailMessageTriageItemViewModel
{
    public int Id { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public DateTime? MessageDate { get; set; }

    public string TriageStatus { get; set; } = "Pending";

    public int? TriageConfidence { get; set; }

    public string TriageSummary { get; set; } = string.Empty;

    public DateTime? DateTriaged { get; set; }
}
