
namespace JobApplicationAutomation.Services.Models;

public class JobOpportunityEvaluationResult
{
    public int ProfessionalMatchScore { get; set; }

    public int EmploymentFeasibilityScore { get; set; }

    public string ProfessionalMatchAssessment { get; set; }
        = string.Empty;

    public string EmploymentFeasibilityAssessment { get; set; }
        = string.Empty;

    public List<string> MatchingSkills { get; set; } = new();

    public List<string> MatchingExperience { get; set; } = new();

    public List<string> MatchingProjects { get; set; } = new();

    public List<string> SkillGaps { get; set; } = new();

    public List<string> ExperienceGaps { get; set; } = new();

    public string RemoteWorkAssessment { get; set; }
        = string.Empty;

    public string GeographicAssessment { get; set; }
        = string.Empty;

    public string CompensationAssessment { get; set; }
        = string.Empty;

    public string EmploymentTypeAssessment { get; set; }
        = string.Empty;

    public string Recommendation { get; set; }
        = string.Empty;

    public string EvaluationSummary { get; set; }
        = string.Empty;

    public DateTime EvaluatedAt { get; set; } = DateTime.UtcNow;

    public string ApplicationDecision { get; set; } = string.Empty;

    public string RecommendedNextAction { get; set; } = string.Empty;

    public string DecisionRationale { get; set; } = string.Empty;

    public DateTime? DateDecisionMade { get; set; }
}
