
using JobApplicationAutomation.Data;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Services;

public class JobPostingResearchProcessingService
{
    private readonly JobApplicationDbContext _context;
    private readonly IJobPostingResearchService _researchService;

    public JobPostingResearchProcessingService(
        JobApplicationDbContext context,
        IJobPostingResearchService researchService)
    {
        _context = context;
        _researchService = researchService;
    }

    public async Task<bool> ResearchOpportunityAsync(
        int opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _context.ExtractedJobOpportunities
            .FirstOrDefaultAsync(
                x => x.Id == opportunityId,
                cancellationToken);

        if (opportunity == null)
            throw new KeyNotFoundException(
                $"Extracted opportunity {opportunityId} was not found.");

        // Verify that the original Gmail message exists.
        if (string.IsNullOrWhiteSpace(opportunity.SourceEmailId))
        {
            throw new InvalidOperationException(
                "Research cannot proceed because this opportunity " +
                "does not have an associated source email.");
        }

        var sourceMessage = await _context.GmailMessages
            .FirstOrDefaultAsync(
                message => message.GmailMessageId == opportunity.SourceEmailId,
                cancellationToken);

        if (sourceMessage == null)
        {
            throw new InvalidOperationException(
                "Research cannot proceed because the original Gmail message " +
                "could not be found.");
        }

        // Require successful AI classification.
        if (!sourceMessage.IsProcessed ||
            sourceMessage.MessageCategory is not ("Job Posting" or "Recruiter Outreach"))
        {
            throw new InvalidOperationException(
                "Research requires an email classified as Job Posting " +
                "or Recruiter Outreach.");
        }

        // Require positive AI triage or explicit manual approval.
        if (sourceMessage.TriageStatus != "Relevant")
        {
            throw new InvalidOperationException(
                $"Research is blocked because the original email has a triage " +
                $"status of '{sourceMessage.TriageStatus}'. " +
                "The email must be marked Relevant before research can proceed.");
        }

        if (string.IsNullOrWhiteSpace(opportunity.PostingUrl))
        {
            opportunity.ResearchStatus = "ManualReviewRequired";
            opportunity.ResearchNotes =
                "No job posting URL is available for research.";

            await _context.SaveChangesAsync(cancellationToken);
            return false;
        }

        opportunity.ResearchStatus = "Researching";
        opportunity.ResearchNotes = string.Empty;

        await _context.SaveChangesAsync(cancellationToken);

        var result = await _researchService.ResearchPostingAsync(
            opportunity.PostingUrl,
            cancellationToken);

        opportunity.FinalPostingUrl = result.FinalPostingUrl;
        opportunity.ApplyUrl = result.ApplyUrl;
        opportunity.FullJobDescription = result.FullJobDescription;
        opportunity.ResearchStatus = result.ResearchStatus;
        opportunity.ResearchNotes = result.ResearchNotes;
        opportunity.DateResearched = result.DateResearched;

        // Update extracted fields only when the research
        // provides a meaningful value.
        if (!string.IsNullOrWhiteSpace(result.Location))
            opportunity.Location = result.Location;

        if (!string.IsNullOrWhiteSpace(result.WorkArrangement))
            opportunity.WorkArrangement = result.WorkArrangement;

        if (!string.IsNullOrWhiteSpace(result.EmploymentType))
            opportunity.EmploymentType = result.EmploymentType;

        if (!string.IsNullOrWhiteSpace(result.SalaryRange))
            opportunity.SalaryRange = result.SalaryRange;

        await _context.SaveChangesAsync(cancellationToken);

        return result.ResearchStatus == "Completed";
    }
}
