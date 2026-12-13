
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

public class ProfessionalExperienceController : Controller
{
    private readonly JobApplicationDbContext _context;

    public ProfessionalExperienceController(
        JobApplicationDbContext context)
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

        var experiences = await _context.ProfessionalExperiences
            .AsNoTracking()
            .Where(e => e.JobProfileId == jobProfileId)
            .OrderBy(e => e.DisplayOrder)
            .ThenByDescending(e => e.StartDate)
            .ToListAsync();

        ViewBag.JobProfileId = jobProfileId;
        ViewBag.ProfileName = profile.ProfileName;

        return View(experiences);
    }

    public async Task<IActionResult> Create(int jobProfileId)
    {
        var profileExists = await _context.JobProfiles
            .AnyAsync(p => p.Id == jobProfileId);

        if (!profileExists)
            return NotFound();

        return View(new ProfessionalExperience
        {
            JobProfileId = jobProfileId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ProfessionalExperience experience)
    {
        if (!await _context.JobProfiles
            .AnyAsync(p => p.Id == experience.JobProfileId))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
            return View(experience);

        _context.ProfessionalExperiences.Add(experience);

        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId = experience.JobProfileId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var experience = await _context.ProfessionalExperiences
            .FindAsync(id);

        if (experience == null)
            return NotFound();

        return View(experience);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        ProfessionalExperience experience)
    {
        if (id != experience.Id)
            return BadRequest();

        var existing = await _context.ProfessionalExperiences
            .FindAsync(id);

        if (existing == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(experience);

        existing.Employer = experience.Employer;
        existing.JobTitle = experience.JobTitle;
        existing.Location = experience.Location;
        existing.StartDate = experience.StartDate;
        existing.EndDate = experience.EndDate;
        existing.IsCurrentPosition = experience.IsCurrentPosition;
        existing.EmploymentType = experience.EmploymentType;
        existing.Responsibilities = experience.Responsibilities;
        existing.Accomplishments = experience.Accomplishments;
        existing.TechnologiesUsed = experience.TechnologiesUsed;
        existing.DisplayOrder = experience.DisplayOrder;

        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId = existing.JobProfileId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var experience = await _context.ProfessionalExperiences
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (experience == null)
            return NotFound();

        return View(experience);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var experience = await _context.ProfessionalExperiences
            .FindAsync(id);

        if (experience == null)
            return NotFound();

        int jobProfileId = experience.JobProfileId;

        _context.ProfessionalExperiences.Remove(experience);

        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId });
    }
}
