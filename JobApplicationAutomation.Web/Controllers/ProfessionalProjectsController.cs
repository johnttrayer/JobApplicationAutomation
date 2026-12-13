
using JobApplicationAutomation.Data;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

public class ProfessionalProjectsController : Controller
{
    private readonly JobApplicationDbContext _context;

    public ProfessionalProjectsController(JobApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int jobProfileId)
    {
        var profile = await _context.JobProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == jobProfileId);

        if (profile == null)
            return NotFound();

        var projects = await _context.ProfessionalProjects
            .AsNoTracking()
            .Where(p => p.JobProfileId == jobProfileId)
            .OrderBy(p => p.DisplayOrder)
            .ThenByDescending(p => p.StartDate)
            .ToListAsync();

        ViewBag.ProfileName = profile.ProfileName;
        ViewBag.JobProfileId = jobProfileId;

        return View(projects);
    }

    public async Task<IActionResult> Create(int jobProfileId)
    {
        var profileExists = await _context.JobProfiles
            .AnyAsync(p => p.Id == jobProfileId);

        if (!profileExists)
            return NotFound();

        return View(new ProfessionalProject
        {
            JobProfileId = jobProfileId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProfessionalProject project)
    {
        var profileExists = await _context.JobProfiles
            .AnyAsync(p => p.Id == project.JobProfileId);

        if (!profileExists)
            return NotFound();

        if (!ModelState.IsValid)
            return View(project);

        _context.ProfessionalProjects.Add(project);
        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId = project.JobProfileId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var project = await _context.ProfessionalProjects
            .FindAsync(id);

        if (project == null)
            return NotFound();

        return View(project);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, ProfessionalProject postedProject)
    {
        if (id != postedProject.Id)
            return BadRequest();

        var project = await _context.ProfessionalProjects
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(postedProject);

        project.ProjectName = postedProject.ProjectName;
        project.Role = postedProject.Role;
        project.StartDate = postedProject.StartDate;
        project.EndDate = postedProject.EndDate;
        project.Description = postedProject.Description;
        project.Responsibilities = postedProject.Responsibilities;
        project.Accomplishments = postedProject.Accomplishments;
        project.TechnologiesUsed = postedProject.TechnologiesUsed;
        project.ProjectUrl = postedProject.ProjectUrl;
        project.DisplayOrder = postedProject.DisplayOrder;

        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId = project.JobProfileId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var project = await _context.ProfessionalProjects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return NotFound();

        return View(project);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var project = await _context.ProfessionalProjects
            .FindAsync(id);

        if (project == null)
            return NotFound();

        int jobProfileId = project.JobProfileId;

        _context.ProfessionalProjects.Remove(project);
        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId });
    }
}
