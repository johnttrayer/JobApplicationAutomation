
namespace JobApplicationAutomation.Data.Entities;

public class ProfessionalExperience
{
    public int Id { get; set; }

    public int JobProfileId { get; set; }

    public string Employer { get; set; } = string.Empty;

    public string JobTitle { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public bool IsCurrentPosition { get; set; }

    public string EmploymentType { get; set; } = string.Empty;

    public string Responsibilities { get; set; } = string.Empty;

    public string Accomplishments { get; set; } = string.Empty;

    public string TechnologiesUsed { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    // Navigation property
    public JobProfile? JobProfile { get; set; }
}
