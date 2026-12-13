
namespace JobApplicationAutomation.Web.Models;

public class GmailJobExtractionViewModel
{
    public int SelectedMessageId { get; set; }

    public List<GmailMessageForExtractionViewModel> EligibleMessages
    { get; set; } = [];

    public int OpportunitiesExtracted { get; set; }

    public int OpportunitiesSaved { get; set; }

    public int DuplicatesSkipped { get; set; }

    public string EmailSubject { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }
}
