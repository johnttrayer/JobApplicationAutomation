namespace JobApplicationAutomation.Web.Models;

public class OpportunityDecisionDashboardViewModel
{
    public int TotalCount { get; set; }
    public int UndecidedCount { get; set; }
    public int ApplyCount { get; set; }
    public int ConditionalMatchCount { get; set; }
    public int ContactRecruiterCount { get; set; }
    public int DeprioritizeCount { get; set; }
    public int PassCount { get; set; }

    public string SelectedDecision { get; set; } = string.Empty;
    public string Search { get; set; } = string.Empty;
    public int FilteredCount { get; set; }

    public List<OpportunityDecisionDashboardItemViewModel> Opportunities { get; set; } = new();
}

public class OpportunityDecisionDashboardItemViewModel
{
    public int Id { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string WorkArrangement { get; set; } = string.Empty;
    public string ApplicationDecision { get; set; } = string.Empty;
    public string DecisionRationale { get; set; } = string.Empty;
    public string RecommendedNextAction { get; set; } = string.Empty;
    public DateTime? DateDecisionMade { get; set; }
    public DateTime DateExtracted { get; set; }
    public string ExtractionStatus { get; set; } = string.Empty;
    public int? ProfessionalMatchScore { get; set; }
    public int? EmploymentFeasibilityScore { get; set; }
}
