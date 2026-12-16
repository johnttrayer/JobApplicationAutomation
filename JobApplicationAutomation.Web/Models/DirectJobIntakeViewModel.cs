using System.ComponentModel.DataAnnotations;

namespace JobApplicationAutomation.Web.Models;

public class DirectJobIntakeViewModel
{
    [Required(ErrorMessage = "Paste the job description before continuing.")]
    [StringLength(100000, MinimumLength = 100, ErrorMessage = "The job description must contain between 100 and 100,000 characters.")]
    [Display(Name = "Job description")]
    public string RawJobDescription { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Job posting URL (optional)")]
    public string? PostingUrl { get; set; }
}
