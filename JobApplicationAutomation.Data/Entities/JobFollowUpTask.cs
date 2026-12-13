namespace JobApplicationAutomation.Data.Entities;

public class JobFollowUpTask
{
    public int Id { get; set; }

    // Related job application
    public int JobApplicationId { get; set; }

    public JobApplication? JobApplication { get; set; }

    // Task details
    public string TaskTitle { get; set; } = string.Empty;

    public string TaskType { get; set; } = "Follow-up";

    public string Description { get; set; } = string.Empty;

    // Scheduling and tracking
    public DateTime? DueDate { get; set; }

    public string Priority { get; set; } = "Normal";

    public string Status { get; set; } = "Pending";

    public string Notes { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedDate { get; set; }

    public DateTime? ModifiedDate { get; set; }
}
