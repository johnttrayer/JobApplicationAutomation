using System.Text.Json;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Services.Services;

public class JobOpportunityEvaluationProcessingService
    : IJobOpportunityEvaluationProcessingService
{
    private readonly JobApplicationDbContext _dbContext;
    private readonly IJobOpportunityEvaluationService _evaluationService;

    public JobOpportunityEvaluationProcessingService(
        JobApplicationDbContext dbContext,
        IJobOpportunityEvaluationService evaluationService)
    {
        _dbContext = dbContext;
        _evaluationService = evaluationService;
    }

    public async Task<JobOpportunityEvaluationProcessingResult>
        EvaluateOpportunityAsync(
            int extractedOpportunityId,
            CancellationToken cancellationToken = default)
    {
        var processingResult =
            new JobOpportunityEvaluationProcessingResult
            {
                ExtractedOpportunityId = extractedOpportunityId
            };

        try
        {
            // Verify that the extracted opportunity exists.
            var opportunity = await _dbContext.ExtractedJobOpportunities
                .FirstOrDefaultAsync(
                    x => x.Id == extractedOpportunityId,
                    cancellationToken);

            if (opportunity is null)
            {
                throw new KeyNotFoundException(
                    "The extracted job opportunity could not be found.");
            }

            // Generate the AI evaluation.
            var evaluation =
                await _evaluationService.EvaluateOpportunityAsync(
                    extractedOpportunityId,
                    cancellationToken);

            // Persist the standardized application decision fields.
            opportunity.ApplicationDecision =
                evaluation.ApplicationDecision;

            opportunity.RecommendedNextAction =
                evaluation.RecommendedNextAction;

            opportunity.DecisionRationale =
                evaluation.DecisionRationale;

            opportunity.DateDecisionMade =
                evaluation.DateDecisionMade;

            // Serialize the complete evaluation result.
            var jsonOptions = new JsonSerializerOptions(
                JsonSerializerDefaults.Web)
            {
                WriteIndented = true
            };

            opportunity.AiEvaluation =
                JsonSerializer.Serialize(evaluation, jsonOptions);

            // Persist the evaluation and decision fields.
            await _dbContext.SaveChangesAsync(cancellationToken);

            processingResult.Success = true;
            processingResult.Message =
                "Job opportunity evaluation completed successfully.";

            processingResult.Evaluation = evaluation;
        }
        catch (Exception ex)
        {
            processingResult.Success = false;
            processingResult.Message = ex.Message;
        }

        return processingResult;
    }
}