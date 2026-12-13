namespace JobApplicationAutomation.Services.Models;

public class JobOpportunityEvaluationProcessingResult
{
    public int ExtractedOpportunityId { get; set; }

    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public JobOpportunityEvaluationResult? Evaluation { get; set; }
}