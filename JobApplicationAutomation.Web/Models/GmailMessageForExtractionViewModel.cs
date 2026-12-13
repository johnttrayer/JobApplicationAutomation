
namespace JobApplicationAutomation.Web.Models;

public class GmailMessageForExtractionViewModel
{
    public int Id { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public DateTime? MessageDate { get; set; }

    public string MessageCategory { get; set; } = string.Empty;

    public int ExistingExtractedCount { get; set; }
}
