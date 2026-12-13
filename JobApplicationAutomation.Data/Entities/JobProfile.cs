
namespace JobApplicationAutomation.Data.Entities;

public class JobProfile
{
    public int Id { get; set; }

    public string ProfileName { get; set; } = "Primary Profile";

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string ProfessionalSummary { get; set; } = string.Empty;

    public string TechnicalSkills { get; set; } = string.Empty;

    public string WorkHistory { get; set; } = string.Empty;

    public string Education { get; set; } = string.Empty;

    public string Certifications { get; set; } = string.Empty;

    // Employment Preferences

    public string PreferredJobTitles { get; set; } = string.Empty;

    public string PreferredIndustries { get; set; } = string.Empty;

    public string EmploymentTypes { get; set; } = string.Empty;

    public string WorkArrangementRequirement { get; set; } = "RemoteOnly";

    public bool ConsiderHybridWithException { get; set; } = true;

    public string GeographicRestrictions { get; set; } = string.Empty;

    public string CompensationExpectations { get; set; } = string.Empty;

    public string AdditionalEmploymentPreferences { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? ModifiedDate { get; set; }
    public ICollection<ProfessionalExperience> ProfessionalExperiences
    { get; set; } = new List<ProfessionalExperience>();
    public ICollection<ProfessionalSkill> ProfessionalSkills
    { get; set; } = new List<ProfessionalSkill>();
    public ICollection<ProfessionalProject> ProfessionalProjects
    { get; set; } = new List<ProfessionalProject>();
}
