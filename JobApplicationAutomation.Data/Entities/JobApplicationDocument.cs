namespace JobApplicationAutomation.Data.Entities;

public class JobApplicationDocument
{
    public int Id { get; set; }
    public int JobApplicationId { get; set; }
    public JobApplication? JobApplication { get; set; }

    public string DocumentType { get; set; } = "Miscellaneous";
    public string FileName { get; set; } = string.Empty;
    // Stored relative to ApplicationDocuments:RootPath, never as an absolute path.
    public string RelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long FileSizeBytes { get; set; }
    public int Version { get; set; } = 1;
    public bool IsCurrent { get; set; } = true;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
