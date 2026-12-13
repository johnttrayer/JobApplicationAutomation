
namespace JobApplicationAutomation.Web.Models;

public class GmailClassificationViewModel
{
    public List<GmailClassifiedMessageViewModel> ClassifiedMessages
    { get; set; } = [];
    public int TotalMessagesFound { get; set; }

    public int SuccessfullyProcessed { get; set; }

    public int FailedCount { get; set; }

    public List<string> Errors { get; set; } = [];

    public int MaxMessages { get; set; } = 5;
}
