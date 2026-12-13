
using JobApplicationAutomation.Data.Entities;
using Microsoft.EntityFrameworkCore;



namespace JobApplicationAutomation.Data.Context;

public class JobApplicationDbContext : DbContext
{
    public JobApplicationDbContext(
        DbContextOptions<JobApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<JobProfile> JobProfiles => Set<JobProfile>();

    public DbSet<ProfessionalExperience> ProfessionalExperiences =>
        Set<ProfessionalExperience>();
    public DbSet<ProfessionalSkill> ProfessionalSkills =>
    Set<ProfessionalSkill>();

    public DbSet<JobOpportunity> JobOpportunities =>
        Set<JobOpportunity>();

    public DbSet<JobApplication> JobApplications =>
        Set<JobApplication>();

    public DbSet<JobApplicationDocument> JobApplicationDocuments => Set<JobApplicationDocument>();

    public DbSet<JobFollowUpTask> JobFollowUpTasks =>
        Set<JobFollowUpTask>();

    public DbSet<MonitoredGmailLabel> MonitoredGmailLabels =>
        Set<MonitoredGmailLabel>();

    public DbSet<GmailMessage> GmailMessages =>
        Set<GmailMessage>();

    public DbSet<ExtractedJobOpportunity> ExtractedJobOpportunities =>
        Set<ExtractedJobOpportunity>();

    public DbSet<ManualJobPostingReview> ManualJobPostingReviews =>
        Set<ManualJobPostingReview>();

    public DbSet<ProfessionalProject> ProfessionalProjects =>
        Set<ProfessionalProject>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // JobProfile configuration
        modelBuilder.Entity<JobProfile>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ProfileName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(e => e.FullName)
                .HasMaxLength(200);

            entity.Property(e => e.Email)
                .HasMaxLength(255);
            entity.Property(e => e.PreferredJobTitles)
                .HasMaxLength(1000);

            entity.Property(e => e.PreferredIndustries)
                .HasMaxLength(1000);

            entity.Property(e => e.EmploymentTypes)
                .HasMaxLength(250);

            entity.Property(e => e.WorkArrangementRequirement)
                .HasMaxLength(50)
                .HasDefaultValue("RemoteOnly");

            entity.Property(e => e.GeographicRestrictions)
                .HasMaxLength(1000);

            entity.Property(e => e.CompensationExpectations)
                .HasMaxLength(500);

            entity.Property(e => e.AdditionalEmploymentPreferences)
                .HasMaxLength(2000);
        });

        // Professional Experience configuration
        modelBuilder.Entity<ProfessionalExperience>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Employer)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.JobTitle)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Location)
                .HasMaxLength(250);

            entity.Property(e => e.EmploymentType)
                .HasMaxLength(100);

            entity.Property(e => e.Responsibilities)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.Accomplishments)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.TechnologiesUsed)
                .HasColumnType("nvarchar(max)");

            entity.HasOne(e => e.JobProfile)
                .WithMany(p => p.ProfessionalExperiences)
                .HasForeignKey(e => e.JobProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.JobProfileId);
        });

        modelBuilder.Entity<ProfessionalSkill>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.SkillName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Category)
                .HasMaxLength(100);

            entity.Property(e => e.ProficiencyLevel)
                .HasMaxLength(50);

            entity.Property(e => e.YearsOfExperience)
                .HasPrecision(5, 2);

            entity.Property(e => e.Description)
                .HasColumnType("nvarchar(max)");

            entity.HasOne(e => e.JobProfile)
                .WithMany(p => p.ProfessionalSkills)
                .HasForeignKey(e => e.JobProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.JobProfileId);
        });

        modelBuilder.Entity<ProfessionalProject>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ProjectName)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(e => e.Role)
                .HasMaxLength(200);

            entity.Property(e => e.Description)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.Responsibilities)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.Accomplishments)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.TechnologiesUsed)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.ProjectUrl)
                .HasMaxLength(2000);

            entity.HasOne(e => e.JobProfile)
                .WithMany(p => p.ProfessionalProjects)
                .HasForeignKey(e => e.JobProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.JobProfileId);
        });

        // JobOpportunity configuration
        modelBuilder.Entity<JobOpportunity>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.JobTitle)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(e => e.CompanyName)
                .HasMaxLength(200);

            entity.Property(e => e.WorkArrangement)
                .HasMaxLength(50);

            entity.Property(e => e.Status)
                .HasMaxLength(50);

            entity.HasIndex(e => e.SourceEmailId);
        });

        // JobApplication configuration
        modelBuilder.Entity<JobApplication>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ApplicationStatus)
                .HasMaxLength(50);

            entity.Property(e => e.RecruiterEmail)
                .HasMaxLength(255);

            entity.HasOne(e => e.JobOpportunity)
                .WithMany()
                .HasForeignKey(e => e.JobOpportunityId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<JobApplicationDocument>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DocumentType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.FileName).HasMaxLength(260).IsRequired();
            entity.Property(e => e.RelativePath).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.ContentType).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.HasOne(e => e.JobApplication)
                .WithMany(a => a.Documents)
                .HasForeignKey(e => e.JobApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.JobApplicationId);
            entity.HasIndex(e => new { e.JobApplicationId, e.DocumentType, e.FileName, e.Version });
        });

        // Job follow-up task configuration
        modelBuilder.Entity<JobFollowUpTask>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.TaskTitle)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(e => e.TaskType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.Description)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.Priority)
                .HasMaxLength(20)
                .IsRequired()
                .HasDefaultValue("Normal");

            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue("Pending");

            entity.Property(e => e.Notes)
                .HasColumnType("nvarchar(max)");

            entity.HasOne(e => e.JobApplication)
                .WithMany(a => a.FollowUpTasks)
                .HasForeignKey(e => e.JobApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.JobApplicationId);
            entity.HasIndex(e => e.DueDate);
            entity.HasIndex(e => e.Status);
        });

        // Monitored Gmail Label configuration
        modelBuilder.Entity<MonitoredGmailLabel>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.GmailLabelId)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(e => e.Type)
                .HasMaxLength(50);

            entity.Property(e => e.IsSelected)
                .HasDefaultValue(false);

            entity.HasIndex(e => e.GmailLabelId)
                .IsUnique();
        });

        // Gmail Message configuration
        modelBuilder.Entity<GmailMessage>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.GmailMessageId)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.ThreadId)
                .HasMaxLength(200);

            entity.Property(e => e.Subject)
                .HasMaxLength(1000);

            entity.Property(e => e.From)
                .HasMaxLength(500);

            entity.Property(e => e.To)
                .HasMaxLength(500);

            entity.Property(e => e.Snippet)
                .HasMaxLength(2000);

            entity.Property(e => e.Body)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.LabelIds)
                .HasMaxLength(2000);

            entity.HasIndex(e => e.GmailMessageId)
                .IsUnique();

            entity.Property(e => e.MessageCategory)
                .HasMaxLength(100);

            entity.Property(e => e.ClassificationSummary)
                .HasMaxLength(2000);

            entity.Property(e => e.AiEvaluation)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.TriageStatus)
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue("Pending");

            entity.Property(e => e.TriageSummary)
                .HasMaxLength(2000);

            entity.Property(e => e.OpportunityExtractionStatus)
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue("NotProcessed");

            entity.Property(e => e.OpportunityExtractionSummary)
                .HasMaxLength(2000)
                .IsRequired()
                .HasDefaultValue("");

        });

        // Manual pasted job posting review audit trail
        modelBuilder.Entity<ManualJobPostingReview>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.SourceUrl).HasMaxLength(2048);
            entity.Property(e => e.RawPostingContent).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(e => e.ExtractedDataJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(e => e.ComparisonJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(e => e.AppliedValuesJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(e => e.OriginalJobTitle).HasMaxLength(250);
            entity.Property(e => e.OriginalCompanyName).HasMaxLength(200);
            entity.Property(e => e.ExtractedJobTitle).HasMaxLength(250);
            entity.Property(e => e.ExtractedCompanyName).HasMaxLength(200);
            entity.Property(e => e.MatchStatus).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Decision).HasMaxLength(30).IsRequired();

            entity.HasOne(e => e.ExtractedJobOpportunity)
                .WithMany()
                .HasForeignKey(e => e.ExtractedJobOpportunityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.ExtractedJobOpportunityId);
            entity.HasIndex(e => e.Decision);
        });

        // Extracted Job Opportunity configuration
        modelBuilder.Entity<ExtractedJobOpportunity>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.JobTitle)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(e => e.CompanyName)
                .HasMaxLength(200);

            entity.Property(e => e.Location)
                .HasMaxLength(250);

            entity.Property(e => e.EmploymentType)
                .HasMaxLength(100);

            entity.Property(e => e.WorkArrangement)
                .HasMaxLength(50);

            entity.Property(e => e.SalaryRange)
                .HasMaxLength(150);

            entity.Property(e => e.JobDescription)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.PostingUrl)
                .HasMaxLength(2000);

            entity.Property(e => e.Source)
                .HasMaxLength(100);

            entity.Property(e => e.SourceEmailId)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.AiEvaluation)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.ExtractionStatus)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.ReviewNotes)
                .HasMaxLength(2000);

            entity.HasIndex(e => e.SourceEmailId);

            entity.Property(e => e.FinalPostingUrl)
                .HasMaxLength(2000);

            entity.Property(e => e.ApplyUrl)
                .HasMaxLength(2000);

            entity.Property(e => e.FullJobDescription)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.ResearchStatus)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.ResearchNotes)
                .HasColumnType("nvarchar(max)");

            // Application decision configuration
            entity.Property(e => e.ApplicationDecision)
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue("");

            entity.Property(e => e.RecommendedNextAction)
                .HasMaxLength(2000)
                .IsRequired()
                .HasDefaultValue("");

            entity.Property(e => e.DecisionRationale)
                .HasMaxLength(2000)
                .IsRequired()
                .HasDefaultValue("");
        });
    }
}
