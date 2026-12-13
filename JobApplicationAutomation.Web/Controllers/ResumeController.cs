using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Services;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using JobApplicationAutomation.Services.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

[Route("Resume")]
public sealed class ResumeController : Controller
{
    private const string WordContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private readonly JobApplicationDbContext _context;
    private readonly IResumeGenerationService _resumeService;
    private readonly ApplicationFolderService _folders;

    public ResumeController(
        JobApplicationDbContext context,
        IResumeGenerationService resumeService,
        ApplicationFolderService folders)
    {
        _context = context;
        _resumeService = resumeService;
        _folders = folders;
    }

    [HttpGet("Generate/{jobApplicationId:int}")]
    public async Task<IActionResult> Generate(int jobApplicationId, CancellationToken cancellationToken)
    {
        try
        {
            ResumeDraft draft = await _resumeService.GenerateDraftAsync(jobApplicationId, cancellationToken);
            return View("Review", draft);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is HttpRequestException || ex is System.Text.Json.JsonException)
        {
            TempData["ErrorMessage"] = $"Resume generation failed: {ex.Message}";
            return RedirectToAction("Details", "JobApplication", new { id = jobApplicationId });
        }
    }

    [HttpPost("Save")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(512 * 1024)]
    public async Task<IActionResult> Save(ResumeDraft draft, CancellationToken cancellationToken)
    {
        if (draft.JobApplicationId <= 0 || string.IsNullOrWhiteSpace(draft.ResumeText))
        {
            ModelState.AddModelError(nameof(draft.ResumeText), "Resume content is required.");
            return View("Review", draft);
        }
        if (draft.TargetPageCount is < 2 or > 4)
        {
            ModelState.AddModelError(nameof(draft.TargetPageCount), "The target resume length must be between 2 and 4 pages.");
            return View("Review", draft);
        }
        if (draft.ResumeText.Length > 100_000)
        {
            ModelState.AddModelError(nameof(draft.ResumeText), "Resume content exceeds the 100,000 character limit.");
            return View("Review", draft);
        }

        var application = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .FirstOrDefaultAsync(a => a.Id == draft.JobApplicationId, cancellationToken);
        if (application == null) return NotFound();

        string baseName = "Resume__TailoredResume";
        var prior = await _context.JobApplicationDocuments
            .Where(d => d.JobApplicationId == application.Id && d.DocumentType == "Resume")
            .Select(d => new { d.FileName, d.Version })
            .ToListAsync(cancellationToken);
        int version = prior
            .Where(d => GetVersionBaseName(d.FileName).Equals(baseName, StringComparison.OrdinalIgnoreCase))
            .Select(d => d.Version)
            .DefaultIfEmpty(0)
            .Max() + 1;

        string fileName = $"{baseName}__v{version}.docx";
        bool folderWasAlreadyAssigned = !string.IsNullOrWhiteSpace(application.ApplicationFolderPath);
        string relativeFolder;
        try
        {
            relativeFolder = _folders.EnsureApplicationFolder(application);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is NotSupportedException)
        {
            TempData["ErrorMessage"] = $"The application folder could not be created: {ex.Message}";
            return View("Review", draft);
        }

        string relativePath = Path.Combine(relativeFolder, fileName);
        string fullPath = _folders.ResolveUnderRoot(relativePath);
        bool fileCreated = false;
        try
        {
            byte[] fileBytes = WordResumeDocumentBuilder.Build(draft.ResumeText);
            await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                await output.WriteAsync(fileBytes, cancellationToken);
            fileCreated = true;

            var previousCurrent = await _context.JobApplicationDocuments
                .Where(d => d.JobApplicationId == application.Id && d.DocumentType == "Resume" && d.IsCurrent)
                .ToListAsync(cancellationToken);
            foreach (var document in previousCurrent)
            {
                if (GetVersionBaseName(document.FileName).Equals(baseName, StringComparison.OrdinalIgnoreCase))
                    document.IsCurrent = false;
            }

            application.ApplicationFolderPath = relativeFolder;
            application.ResumeVersion = $"TailoredResume v{version}";
            application.ModifiedDate = DateTime.UtcNow;
            _context.JobApplicationDocuments.Add(new JobApplicationDocument
            {
                JobApplicationId = application.Id,
                DocumentType = "Resume",
                FileName = fileName,
                RelativePath = relativePath,
                ContentType = WordContentType,
                FileSizeBytes = fileBytes.LongLength,
                Version = version,
                IsCurrent = true,
                Description = $"AI-generated {draft.TargetPageCount}-page target resume tailored for {application.JobOpportunity?.JobTitle} at {application.JobOpportunity?.CompanyName}; reviewed and saved by user.",
                CreatedDate = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);

            TempData["SuccessMessage"] = $"Tailored resume saved as {fileName}.";
            return RedirectToAction("Index", "ApplicationDocuments", new { jobApplicationId = application.Id });
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is DbUpdateException || ex is InvalidOperationException || ex is OperationCanceledException)
        {
            if (fileCreated && System.IO.File.Exists(fullPath))
            {
                try { System.IO.File.Delete(fullPath); } catch { /* Best-effort cleanup. */ }
            }
            if (!folderWasAlreadyAssigned)
            {
                try
                {
                    string folderPath = _folders.ResolveUnderRoot(relativeFolder);
                    if (Directory.Exists(folderPath) && !Directory.EnumerateFileSystemEntries(folderPath).Any())
                        Directory.Delete(folderPath);
                }
                catch { /* Best-effort cleanup of an empty first-use folder. */ }
            }
            TempData["ErrorMessage"] = $"The resume could not be saved: {ex.Message}";
            return View("Review", draft);
        }
    }

    private static string GetVersionBaseName(string fileName)
    {
        string stem = Path.GetFileNameWithoutExtension(fileName);
        int marker = stem.LastIndexOf("__v", StringComparison.OrdinalIgnoreCase);
        return marker > 0 && int.TryParse(stem[(marker + 3)..], out _)
            ? stem[..marker]
            : stem;
    }
}
