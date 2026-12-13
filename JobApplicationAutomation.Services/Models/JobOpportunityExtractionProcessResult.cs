namespace JobApplicationAutomation.Services.Models;

public class JobOpportunityExtractionProcessResult
{
    public int GmailMessageRecordId { get; set; }

    public string SourceEmailId { get; set; } = string.Empty;

    public string EmailSubject { get; set; } = string.Empty;

    public int OpportunitiesExtracted { get; set; }

    public int OpportunitiesSaved { get; set; }

    public int DuplicatesSkipped { get; set; }

    public string ExtractionStatus { get; set; } = "NotProcessed";

    public string ExtractionSummary { get; set; } = string.Empty;
}
