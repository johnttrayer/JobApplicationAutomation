
namespace JobApplicationAutomation.Data.Entities;

public class ProfessionalProject
{
    public int Id { get; set; }

    public int JobProfileId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Responsibilities { get; set; } = string.Empty;

    public string Accomplishments { get; set; } = string.Empty;

    public string TechnologiesUsed { get; set; } = string.Empty;

    public string ProjectUrl { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    // Navigation property
    public JobProfile? JobProfile { get; set; }
}
