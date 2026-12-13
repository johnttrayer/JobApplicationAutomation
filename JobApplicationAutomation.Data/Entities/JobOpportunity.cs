
namespace JobApplicationAutomation.Data.Entities;

public class JobOpportunity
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

    public string SourceEmailId { get; set; } = string.Empty;

    // AI evaluation
    public int? MatchScore { get; set; }

    public string AiEvaluation { get; set; } = string.Empty;

    // Tracking
    public string Status { get; set; } = "New";

    public DateTime? DatePosted { get; set; }

    public DateTime DateDiscovered { get; set; } = DateTime.UtcNow;

    public DateTime? DateReviewed { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
