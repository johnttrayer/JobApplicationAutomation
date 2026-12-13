namespace JobApplicationAutomation.Services.Models;

public class JobOpportunityExtractionResult
{
    public List<ExtractedJobOpportunityResult> Opportunities
    { get; set; } = [];

    public string NoOpportunityReason { get; set; } = string.Empty;
}

public class ExtractedJobOpportunityResult
{
    public string JobTitle { get; set; } = string.Empty;

    public string CompanyName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string EmploymentType { get; set; } = string.Empty;

    public string WorkArrangement { get; set; } = string.Empty;

    public string SalaryRange { get; set; } = string.Empty;

    public string JobDescription { get; set; } = string.Empty;

    public string PostingUrl { get; set; } = string.Empty;

    public int ExtractionConfidence { get; set; }

    public string AiEvaluation { get; set; } = string.Empty;
}
