
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;

namespace JobApplicationAutomation.Services.Testing;

public class TestJobOpportunityExtractionService
    : IJobOpportunityExtractionService
{
    public Task<JobOpportunityExtractionResult> ExtractOpportunitiesAsync(
        string subject,
        string from,
        string body,
        CancellationToken cancellationToken = default,
        int? gmailMessageRecordId = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = new JobOpportunityExtractionResult();

        // Test 1: Two identical opportunities from one extraction.
        if (gmailMessageRecordId == 1201)
        {
            var duplicate = new ExtractedJobOpportunityResult
            {
                JobTitle = "ZZ TEST Software Engineer",
                CompanyName = "ZZ TEST Company",
                Location = "Remote",
                EmploymentType = "Full-time",
                WorkArrangement = "Remote",
                SalaryRange = "$120,000 - $140,000",
                JobDescription = "Controlled duplicate detection test.",
                PostingUrl = "https://test.invalid/jobs/zz-duplicate-001",
                ExtractionConfidence = 100,
                AiEvaluation = "Deterministic duplicate test record."
            };

            result.Opportunities.Add(duplicate);

            // Deliberately return the exact same opportunity a second time.
            result.Opportunities.Add(new ExtractedJobOpportunityResult
            {
                JobTitle = duplicate.JobTitle,
                CompanyName = duplicate.CompanyName,
                Location = duplicate.Location,
                EmploymentType = duplicate.EmploymentType,
                WorkArrangement = duplicate.WorkArrangement,
                SalaryRange = duplicate.SalaryRange,
                JobDescription = duplicate.JobDescription,
                PostingUrl = duplicate.PostingUrl,
                ExtractionConfidence = duplicate.ExtractionConfidence,
                AiEvaluation = duplicate.AiEvaluation
            });
        }
        else if (gmailMessageRecordId == 1202)
        {
            // Test 2: Opportunity already exists in the database.
            result.Opportunities.Add(new ExtractedJobOpportunityResult
            {
                JobTitle = "ZZ TEST Database Duplicate Engineer",
                CompanyName = "ZZ TEST Existing Company",
                Location = "Remote",
                EmploymentType = "Full-time",
                WorkArrangement = "Remote",
                SalaryRange = "$130,000 - $150,000",
                JobDescription = "Controlled existing database duplicate test.",
                PostingUrl = "https://test.invalid/jobs/zz-database-duplicate-002",
                ExtractionConfidence = 100,
                AiEvaluation = "Deterministic database duplicate test record."
            });
        }

        return Task.FromResult(result);
    }
}
