
namespace JobApplicationAutomation.Web.Models;

public class DashboardViewModel
{
    public int TotalOpportunities { get; set; }
    public int NewOpportunities { get; set; }

    public int TotalApplications { get; set; }
    public int ApplicationsSubmitted { get; set; }

    public int InterviewsScheduled { get; set; }
    public int FollowUpsDue { get; set; }

    public int OffersReceived { get; set; }
}
