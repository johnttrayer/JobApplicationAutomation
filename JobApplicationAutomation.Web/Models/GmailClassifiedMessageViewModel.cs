
namespace JobApplicationAutomation.Web.Models;

public class GmailClassifiedMessageViewModel
{
    public int Id { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public DateTime? MessageDate { get; set; }

    public string MessageCategory { get; set; } = string.Empty;

    public int? ClassificationConfidence { get; set; }

    public string ClassificationSummary { get; set; } = string.Empty;

    public bool? IsRelevant { get; set; }

    public DateTime? DateProcessed { get; set; }
}
