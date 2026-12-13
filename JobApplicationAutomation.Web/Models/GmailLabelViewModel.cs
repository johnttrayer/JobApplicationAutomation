namespace JobApplicationAutomation.Web.Models;

public class GmailLabelViewModel
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Type { get; set; }

    public bool IsSelected { get; set; }
}