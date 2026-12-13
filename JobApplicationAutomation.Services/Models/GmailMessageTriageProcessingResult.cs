
namespace JobApplicationAutomation.Services.Models;

public class GmailMessageTriageProcessingResult
{
    public int TotalMessagesFound { get; set; }

    public int SuccessfullyTriaged { get; set; }

    public int FailedCount { get; set; }

    public List<string> Errors { get; set; } = new();
}
