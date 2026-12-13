namespace JobApplicationAutomation.Web.Models;

public class GmailMessageListViewModel
{
    public List<GmailMessageViewModel> Messages { get; set; } = new();

    public int TotalMessages { get; set; }

    public int CurrentPage { get; set; }

    public int PageSize { get; set; }

    public int TotalPages =>
        (int)Math.Ceiling((double)TotalMessages / PageSize);
}

public class GmailMessageViewModel
{
    public int Id { get; set; }

    public string GmailMessageId { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public DateTime? MessageDate { get; set; }

    public string Snippet { get; set; } = string.Empty;

    public bool IsProcessed { get; set; }

    public string MessageCategory { get; set; } = string.Empty;

    public string OpportunityExtractionStatus { get; set; } = "NotProcessed";

    public string OpportunityExtractionSummary { get; set; } = string.Empty;
}
