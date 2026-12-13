
using System.Diagnostics;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

public class HomeController : Controller
{
    private readonly JobApplicationDbContext _context;

    public HomeController(JobApplicationDbContext context)
    {
        _context = context;
    }


    public async Task<IActionResult> Index()
    {
        var today = DateTime.UtcNow.Date;

        var model = new DashboardViewModel
        {
            TotalOpportunities =
                await _context.JobOpportunities.CountAsync(),

            NewOpportunities =
                await _context.JobOpportunities.CountAsync(
                    j => j.Status == "New"),

            TotalApplications =
                await _context.JobApplications.CountAsync(),

            ApplicationsSubmitted =
                await _context.JobApplications.CountAsync(
                    a => a.DateApplied != null),

            InterviewsScheduled =
                await _context.JobApplications.CountAsync(
                    a => a.InterviewDate != null &&
                         a.InterviewDate >= today),

            FollowUpsDue =
                await _context.JobApplications.CountAsync(
                    a => a.FollowUpDate != null &&
                         a.FollowUpDate <= today),

            OffersReceived =
                await _context.JobApplications.CountAsync(
                    a => a.ApplicationStatus == "Offer Received")
        };

        return View(model);
    }


    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ??
                       HttpContext.TraceIdentifier
        });
    }
}
