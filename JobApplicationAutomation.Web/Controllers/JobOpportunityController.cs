
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

public class JobOpportunityController : Controller
{
    private readonly JobApplicationDbContext _context;

    public JobOpportunityController(JobApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var opportunities = await _context.JobOpportunities
            .OrderByDescending(j => j.DateDiscovered)
            .ToListAsync();

        return View(opportunities);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(JobOpportunity opportunity)
    {
        if (!ModelState.IsValid)
            return View(opportunity);

        opportunity.DateDiscovered = DateTime.UtcNow;
        opportunity.CreatedDate = DateTime.UtcNow;

        _context.JobOpportunities.Add(opportunity);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var opportunity = await _context.JobOpportunities
            .FirstOrDefaultAsync(j => j.Id == id);

        if (opportunity == null)
            return NotFound();

        return View(opportunity);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var opportunity = await _context.JobOpportunities
            .FindAsync(id);

        if (opportunity == null)
            return NotFound();

        return View(opportunity);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, JobOpportunity opportunity)
    {
        if (id != opportunity.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(opportunity);

        var existing = await _context.JobOpportunities.FindAsync(id);

        if (existing == null)
            return NotFound();

        existing.JobTitle = opportunity.JobTitle;
        existing.CompanyName = opportunity.CompanyName;
        existing.Location = opportunity.Location;
        existing.EmploymentType = opportunity.EmploymentType;
        existing.WorkArrangement = opportunity.WorkArrangement;
        existing.SalaryRange = opportunity.SalaryRange;
        existing.JobDescription = opportunity.JobDescription;
        existing.PostingUrl = opportunity.PostingUrl;
        existing.Status = opportunity.Status;
        existing.DatePosted = opportunity.DatePosted;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var opportunity = await _context.JobOpportunities
            .FirstOrDefaultAsync(j => j.Id == id);

        if (opportunity == null)
            return NotFound();

        bool hasApplications = await _context.JobApplications
            .AnyAsync(a => a.JobOpportunityId == id);

        ViewBag.HasApplications = hasApplications;

        return View(opportunity);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var opportunity = await _context.JobOpportunities
            .FirstOrDefaultAsync(j => j.Id == id);

        if (opportunity == null)
            return NotFound();

        bool hasApplications = await _context.JobApplications
            .AnyAsync(a => a.JobOpportunityId == id);

        if (hasApplications)
        {
            TempData["ErrorMessage"] =
                "This opportunity cannot be deleted because applications are associated with it.";

            return RedirectToAction(nameof(Index));
        }

        _context.JobOpportunities.Remove(opportunity);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Job opportunity successfully deleted.";

        return RedirectToAction(nameof(Index));
    }

}
