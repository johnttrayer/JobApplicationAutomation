namespace JobApplicationAutomation.Web.Models;

public class ApplicationPipelineDashboardViewModel
{
    // Extracted opportunity pipeline
    public int TotalOpportunities { get; set; }
    public int DiscoveredOpportunities { get; set; }
    public int EvaluatedOpportunities { get; set; }
    public int ApprovedOpportunities { get; set; }
    public int PendingOpportunityReview { get; set; }
    public int UndecidedOpportunities { get; set; }

    // Job application pipeline
    public int TotalApplications { get; set; }
    public int NotAppliedCount { get; set; }
    public int AppliedCount { get; set; }
    public int RecruiterContactCount { get; set; }
    public int InterviewingCount { get; set; }
    public int OfferCount { get; set; }
    public int ClosedCount { get; set; }

    // Attention items
    public int UpcomingInterviewCount { get; set; }
    public int OverdueTaskCount { get; set; }
    public int OverdueApplicationFollowUpCount { get; set; }
    public int AgingOpportunityCount { get; set; }

    public List<ApplicationPipelineItemViewModel> RecentApplications { get; set; } = new();
    public List<AgingOpportunityPipelineItemViewModel> AgingOpportunities { get; set; } = new();
}

public class ApplicationPipelineItemViewModel
{
    public int Id { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string ApplicationStatus { get; set; } = string.Empty;
    public DateTime? DateApplied { get; set; }
    public DateTime? InterviewDate { get; set; }
    public DateTime? FollowUpDate { get; set; }
}

public class AgingOpportunityPipelineItemViewModel
{
    public int Id { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string ApplicationDecision { get; set; } = string.Empty;
    public string ExtractionStatus { get; set; } = string.Empty;
    public DateTime DateExtracted { get; set; }
    public int DaysWaiting { get; set; }
}
