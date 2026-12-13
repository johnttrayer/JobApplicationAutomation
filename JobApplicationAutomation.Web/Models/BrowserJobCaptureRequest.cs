
using System.ComponentModel.DataAnnotations;

namespace JobApplicationAutomation.Web.Models;

public class BrowserJobCaptureRequest
{
    [Required]
    public string JobTitle { get; set; } = string.Empty;

    public string CompanyName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string WorkArrangement { get; set; } = string.Empty;

    public string SalaryRange { get; set; } = string.Empty;

    public string EmploymentType { get; set; } = string.Empty;

    public string JobDescription { get; set; } = string.Empty;

    [Required]
    public string PostingUrl { get; set; } = string.Empty;

    public string ApplyUrl { get; set; } = string.Empty;

    public DateTime? CapturedAt { get; set; }
}
