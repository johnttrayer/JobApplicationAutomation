namespace JobApplicationAutomation.Web.Models;

public class FollowUpTaskDashboardViewModel
{
    public int TotalCount { get; set; }
    public int PendingCount { get; set; }
    public int InProgressCount { get; set; }
    public int CompletedCount { get; set; }
    public int CancelledCount { get; set; }
    public int OverdueCount { get; set; }
    public int UpcomingCount { get; set; }

    public string Search { get; set; } = string.Empty;
    public string SelectedStatus { get; set; } = string.Empty;
    public string SelectedPriority { get; set; } = string.Empty;
    public string SelectedTaskType { get; set; } = string.Empty;
    public string SortBy { get; set; } = "dueDate";
    public string SortOrder { get; set; } = "asc";

    public List<FollowUpTaskDashboardItemViewModel> Tasks { get; set; } = new();
}

public class FollowUpTaskDashboardItemViewModel
{
    public int Id { get; set; }
    public int JobApplicationId { get; set; }
    public string TaskTitle { get; set; } = string.Empty;
    public string TaskType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public DateTime? CompletedDate { get; set; }
}
