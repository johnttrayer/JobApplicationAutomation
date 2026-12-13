
namespace JobApplicationAutomation.Web.Models;

public class GmailMessageTriageViewModel
{
    // Status counts
    public int PendingCount { get; set; }

    public int RelevantCount { get; set; }

    public int IrrelevantCount { get; set; }

    public int NeedsReviewCount { get; set; }

    public int IgnoredCount { get; set; }

    // List filtering and batch processing
    public string SelectedStatus { get; set; } = "Pending";

    public int MaxMessages { get; set; } = 25;

    // Batch processing results
    public int TotalMessagesFound { get; set; }

    public int SuccessfullyTriaged { get; set; }

    public int FailedCount { get; set; }

    public List<string> Errors { get; set; } = new();

    // Message list
    public List<GmailMessageTriageItemViewModel> Messages
    { get; set; } = new();
}
