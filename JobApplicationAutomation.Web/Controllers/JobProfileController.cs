
using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

public class JobProfileController : Controller
{
    private readonly JobApplicationDbContext _context;

    public JobProfileController(JobApplicationDbContext context)
    {
        _context = context;
    }

    // GET: JobProfile
    public async Task<IActionResult> Index()
    {
        var profiles = await _context.JobProfiles
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.ProfileName)
            .ToListAsync();

        return View(profiles);
    }

    // GET: JobProfile/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var profile = await _context.JobProfiles
            .FirstOrDefaultAsync(p => p.Id == id);

        if (profile == null)
            return NotFound();

        return View(profile);
    }

    // GET: JobProfile/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: JobProfile/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(JobProfile profile)
    {
        if (!ModelState.IsValid)
            return View(profile);

        profile.CreatedDate = DateTime.UtcNow;

        _context.JobProfiles.Add(profile);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // GET: JobProfile/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var profile = await _context.JobProfiles.FindAsync(id);

        if (profile == null)
            return NotFound();

        return View(profile);
    }

    // POST: JobProfile/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, JobProfile profile)
    {
        if (id != profile.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(profile);

        profile.ModifiedDate = DateTime.UtcNow;

        _context.Update(profile);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // GET: JobProfile/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var profile = await _context.JobProfiles
            .FirstOrDefaultAsync(p => p.Id == id);

        if (profile == null)
            return NotFound();

        return View(profile);
    }

    // POST: JobProfile/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var profile = await _context.JobProfiles.FindAsync(id);

        if (profile != null)
        {
            _context.JobProfiles.Remove(profile);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
