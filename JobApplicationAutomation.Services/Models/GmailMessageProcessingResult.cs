
namespace JobApplicationAutomation.Services.Models;

public class GmailMessageProcessingResult
{
    public int TotalMessagesFound { get; set; }

    public int SuccessfullyProcessed { get; set; }

    public int FailedCount { get; set; }

    public List<string> Errors { get; set; } = [];
}
