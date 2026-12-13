namespace JobApplicationAutomation.Data.Entities;

/// <summary>
/// Durable audit record for a user-supplied job posting analysis and decision.
/// The original opportunity is not changed until the user explicitly applies a decision.
/// </summary>
public class ManualJobPostingReview
{
    public int Id { get; set; }
    public int ExtractedJobOpportunityId { get; set; }
    public ExtractedJobOpportunity? ExtractedJobOpportunity { get; set; }

    public string SourceUrl { get; set; } = string.Empty;
    public string RawPostingContent { get; set; } = string.Empty;
    public string ExtractedDataJson { get; set; } = string.Empty;
    public string ComparisonJson { get; set; } = string.Empty;

    public string OriginalJobTitle { get; set; } = string.Empty;
    public string OriginalCompanyName { get; set; } = string.Empty;
    public string ExtractedJobTitle { get; set; } = string.Empty;
    public string ExtractedCompanyName { get; set; } = string.Empty;
    public string MatchStatus { get; set; } = "Different";

    // Pending, Supplemented, Replaced, Cancelled
    public string Decision { get; set; } = "Pending";
    public string AppliedValuesJson { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedUtc { get; set; }
}
