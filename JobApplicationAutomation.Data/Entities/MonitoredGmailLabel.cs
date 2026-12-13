namespace JobApplicationAutomation.Data.Entities;

public class MonitoredGmailLabel
{
    public int Id { get; set; }

    // Gmail identification
    public string GmailLabelId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    // Monitoring selection
    public bool IsSelected { get; set; } = false;

    // Synchronization tracking
    public DateTime DateAdded { get; set; } = DateTime.UtcNow;

    public DateTime? LastSynced { get; set; }
}