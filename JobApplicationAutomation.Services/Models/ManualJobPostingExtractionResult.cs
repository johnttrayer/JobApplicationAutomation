namespace JobApplicationAutomation.Services.Models;

/// <summary>
/// Structured information extracted from a user-supplied job posting.
/// Empty strings mean the source did not provide the information.
/// </summary>
public class ManualJobPostingExtractionResult
{
    public string JobTitle { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string WorkArrangement { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty;
    public string SalaryRange { get; set; } = string.Empty;
    public string FullJobDescription { get; set; } = string.Empty;
    public string Responsibilities { get; set; } = string.Empty;
    public string RequiredQualifications { get; set; } = string.Empty;
    public string PreferredQualifications { get; set; } = string.Empty;
    public string RequiredSkills { get; set; } = string.Empty;
    public string EducationAndCertifications { get; set; } = string.Empty;
    public string Benefits { get; set; } = string.Empty;
    public string ResidencyRequirements { get; set; } = string.Empty;
    public string WorkAuthorizationRequirements { get; set; } = string.Empty;
    public string OtherEmploymentConditions { get; set; } = string.Empty;
    public string PostingUrl { get; set; } = string.Empty;
    public string ApplyUrl { get; set; } = string.Empty;
    public string AdditionalDetails { get; set; } = string.Empty;
    public string ExtractionNotes { get; set; } = string.Empty;
    public int ExtractionConfidence { get; set; }
}
