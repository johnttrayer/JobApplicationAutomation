
namespace JobApplicationAutomation.Web.Models;

public class GmailMessageDetailsViewModel
{
    public int Id { get; set; }

    public string GmailMessageId { get; set; } = string.Empty;

    public string ThreadId { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;

    public DateTime? MessageDate { get; set; }

    public string Snippet { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public List<string> LabelIds { get; set; } = new();

    public bool IsProcessed { get; set; }
    
    public string MessageCategory { get; set; } = string.Empty;

    public int? ClassificationConfidence { get; set; }

    public bool? IsRelevant { get; set; }

    public string ClassificationSummary { get; set; } = string.Empty;

    public DateTime DateRetrieved { get; set; }

    // AI Message Triage
    public string TriageStatus { get; set; } = "Pending";

    public int? TriageConfidence { get; set; }

    public string TriageSummary { get; set; } = string.Empty;

    public DateTime? DateTriaged { get; set; }
}
