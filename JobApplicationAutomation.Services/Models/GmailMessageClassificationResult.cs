
namespace JobApplicationAutomation.Services.Models;

public class GmailMessageClassificationResult
{
    public string MessageCategory { get; set; } = "Other";

    // Confidence score from 0 to 100.
    public int ClassificationConfidence { get; set; }

    // Brief explanation of the classification.
    public string ClassificationSummary { get; set; } = string.Empty;

    // Whether the message is relevant to the user's job search.
    public bool IsRelevant { get; set; }

    // Detailed AI analysis, including extracted job details
    // and any relevant employment restrictions.
    public string AiEvaluation { get; set; } = string.Empty;
}
