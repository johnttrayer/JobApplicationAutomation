using System.Collections.Generic;


namespace JobApplicationAutomation.Data.Entities;

public class JobApplication
{
    public int Id { get; set; }

    // Related job opportunity
    public int JobOpportunityId { get; set; }

    public JobOpportunity? JobOpportunity { get; set; }

    // Application details
    public DateTime? DateApplied { get; set; }

    public string ApplicationStatus { get; set; } = "Not Applied";

    public string ApplicationMethod { get; set; } = string.Empty;

    public string ApplicationUrl { get; set; } = string.Empty;

    // Customized application documents
    public string ResumeVersion { get; set; } = string.Empty;

    public string CoverLetter { get; set; } = string.Empty;

    // Employer and recruiter contacts
    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    // Interview tracking
    public DateTime? InterviewDate { get; set; }

    public string InterviewNotes { get; set; } = string.Empty;

    // Follow-up and outcome
    public DateTime? FollowUpDate { get; set; }

    public string Notes { get; set; } = string.Empty;

    public string Outcome { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? ModifiedDate { get; set; }

    // Follow-up tasks associated with this application
    public ICollection<JobFollowUpTask> FollowUpTasks { get; set; } =
        new List<JobFollowUpTask>();
    public string ApplicationFolderPath { get; set; } = string.Empty;
    public ICollection<JobApplicationDocument> Documents { get; set; } = new List<JobApplicationDocument>();

}
