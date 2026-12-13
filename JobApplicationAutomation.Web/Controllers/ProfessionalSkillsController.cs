
using JobApplicationAutomation.Data;
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

public class ProfessionalSkillsController : Controller
{
    private readonly JobApplicationDbContext _context;

    public ProfessionalSkillsController(JobApplicationDbContext context)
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

        var skills = await _context.ProfessionalSkills
            .AsNoTracking()
            .Where(s => s.JobProfileId == jobProfileId)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.SkillName)
            .ToListAsync();

        ViewBag.ProfileName = profile.ProfileName;
        ViewBag.JobProfileId = jobProfileId;

        return View(skills);
    }

    public async Task<IActionResult> Create(int jobProfileId)
    {
        var profileExists = await _context.JobProfiles
            .AnyAsync(p => p.Id == jobProfileId);

        if (!profileExists)
            return NotFound();

        return View(new ProfessionalSkill
        {
            JobProfileId = jobProfileId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProfessionalSkill skill)
    {
        var profileExists = await _context.JobProfiles
            .AnyAsync(p => p.Id == skill.JobProfileId);

        if (!profileExists)
            return NotFound();

        if (!ModelState.IsValid)
            return View(skill);

        _context.ProfessionalSkills.Add(skill);
        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId = skill.JobProfileId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var skill = await _context.ProfessionalSkills
            .FindAsync(id);

        if (skill == null)
            return NotFound();

        return View(skill);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, ProfessionalSkill postedSkill)
    {
        if (id != postedSkill.Id)
            return BadRequest();

        var skill = await _context.ProfessionalSkills
            .FirstOrDefaultAsync(s => s.Id == id);

        if (skill == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(postedSkill);

        skill.SkillName = postedSkill.SkillName;
        skill.Category = postedSkill.Category;
        skill.ProficiencyLevel = postedSkill.ProficiencyLevel;
        skill.YearsOfExperience = postedSkill.YearsOfExperience;
        skill.LastUsed = postedSkill.LastUsed;
        skill.Description = postedSkill.Description;
        skill.DisplayOrder = postedSkill.DisplayOrder;

        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId = skill.JobProfileId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var skill = await _context.ProfessionalSkills
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (skill == null)
            return NotFound();

        return View(skill);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var skill = await _context.ProfessionalSkills
            .FindAsync(id);

        if (skill == null)
            return NotFound();

        int jobProfileId = skill.JobProfileId;

        _context.ProfessionalSkills.Remove(skill);
        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new { jobProfileId });
    }
}
