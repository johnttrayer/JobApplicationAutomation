using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Web.Models;

/// <summary>Supplies the review record, current opportunity, and full extraction to ReviewPosting.cshtml.</summary>
public class ManualJobPostingReviewViewModel
{
    public required ManualJobPostingReview Review { get; init; }
    public required ExtractedJobOpportunity Opportunity { get; init; }
    public required ManualJobPostingExtractionResult Extraction { get; init; }
}
