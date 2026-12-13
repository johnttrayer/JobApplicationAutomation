
namespace JobApplicationAutomation.Data.Entities;

public class ExtractedJobOpportunity
{
    public int Id { get; set; }

    // Job identification
    public string JobTitle { get; set; } = string.Empty;

    public string CompanyName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    // Employment details
    public string EmploymentType { get; set; } = string.Empty;

    public string WorkArrangement { get; set; } = string.Empty;

    public string SalaryRange { get; set; } = string.Empty;

    // Job posting information
    public string JobDescription { get; set; } = string.Empty;

    public string PostingUrl { get; set; } = string.Empty;

    public string Source { get; set; } = string.Empty;

    // Original Gmail message reference
    public string SourceEmailId { get; set; } = string.Empty;

    // AI extraction information
    public int? ExtractionConfidence { get; set; }

    public string AiEvaluation { get; set; } = string.Empty;

    // Review and approval tracking
    public string ExtractionStatus { get; set; } = "PendingReview";

    public string ReviewNotes { get; set; } = string.Empty;

    public DateTime DateExtracted { get; set; } = DateTime.UtcNow;

    public DateTime? DateReviewed { get; set; }
    // Job Posting Research

    public string FinalPostingUrl { get; set; } = string.Empty;

    public string ApplyUrl { get; set; } = string.Empty;

    public string FullJobDescription { get; set; } = string.Empty;

    public string ResearchStatus { get; set; } = "PendingResearch";

    public string ResearchNotes { get; set; } = string.Empty;

    public DateTime? DateResearched { get; set; }

    public string ApplicationDecision { get; set; } = string.Empty;

    public string RecommendedNextAction { get; set; } = string.Empty;

    public string DecisionRationale { get; set; } = string.Empty;

    public DateTime? DateDecisionMade { get; set; }
}
