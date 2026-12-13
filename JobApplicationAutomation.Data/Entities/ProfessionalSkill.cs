
namespace JobApplicationAutomation.Data.Entities;

public class ProfessionalSkill
{
    public int Id { get; set; }

    public int JobProfileId { get; set; }

    public string SkillName { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string ProficiencyLevel { get; set; } = string.Empty;

    public decimal? YearsOfExperience { get; set; }

    public DateTime? LastUsed { get; set; }

    public string Description { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    // Navigation property
    public JobProfile? JobProfile { get; set; }
}
