
namespace JobApplicationAutomation.Data.Entities;

public class GmailMessage
{
    public int Id { get; set; }

    // Gmail identification
    public string GmailMessageId { get; set; } = string.Empty;
    public string ThreadId { get; set; } = string.Empty;

    // Message headers
    public string Subject { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;

    // Message content
    public string Snippet { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    // Message date
    public DateTime? MessageDate { get; set; }

    // Gmail label associations
    public string LabelIds { get; set; } = string.Empty;

    // Processing status
    public bool IsProcessed { get; set; } = false;
    public DateTime DateRetrieved { get; set; } = DateTime.UtcNow;

    // AI classification
    public string MessageCategory { get; set; } = string.Empty;

    public int? ClassificationConfidence { get; set; }

    public string ClassificationSummary { get; set; } = string.Empty;

    public bool? IsRelevant { get; set; }

    public DateTime? DateProcessed { get; set; }

    public string AiEvaluation { get; set; } = string.Empty;

    // AI Message Triage
    public string TriageStatus { get; set; } = "Pending";

    public int? TriageConfidence { get; set; }

    public string TriageSummary { get; set; } = string.Empty;

    public DateTime? DateTriaged { get; set; }

    // AI job-opportunity extraction
    public string OpportunityExtractionStatus { get; set; } = "NotProcessed";

    public string OpportunityExtractionSummary { get; set; } = string.Empty;

    public DateTime? DateOpportunityExtractionProcessed { get; set; }
}
