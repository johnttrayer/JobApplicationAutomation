
namespace JobApplicationAutomation.Gmail.Models;

public class GmailMessageInfo
{
    // Gmail message identification
    public string Id { get; set; } = string.Empty;
    public string ThreadId { get; set; } = string.Empty;

    // Message information
    public string Subject { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public DateTime? Date { get; set; }

    // Message content
    public string Snippet { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    // Gmail label associations
    public List<string> LabelIds { get; set; } = new();
}
