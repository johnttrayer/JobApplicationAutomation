using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Services;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using JobApplicationAutomation.Services.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

[Route("CoverLetter")]
public sealed class CoverLetterController : Controller
{
    private const string WordContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private const string BaseName = "CoverLetter__TailoredCoverLetter";
    private readonly JobApplicationDbContext _context;
    private readonly ICoverLetterGenerationService _coverLetterService;
    private readonly ApplicationFolderService _folders;

    public CoverLetterController(
        JobApplicationDbContext context,
        ICoverLetterGenerationService coverLetterService,
        ApplicationFolderService folders)
    {
        _context = context;
        _coverLetterService = coverLetterService;
        _folders = folders;
    }

    [HttpGet("Generate/{jobApplicationId:int}")]
    public Task<IActionResult> Generate(int jobApplicationId, CancellationToken cancellationToken)
        => GenerateDraft(jobApplicationId, includeAccommodationRequest: false, cancellationToken: cancellationToken);

    [HttpPost("Generate/{jobApplicationId:int}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GenerateWithOptions(
        int jobApplicationId,
        bool includeAccommodationRequest,
        CancellationToken cancellationToken)
        => GenerateDraft(jobApplicationId, includeAccommodationRequest, cancellationToken);

    private async Task<IActionResult> GenerateDraft(
        int jobApplicationId,
        bool includeAccommodationRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            CoverLetterDraft draft = await _coverLetterService.GenerateDraftAsync(
                jobApplicationId, includeAccommodationRequest, cancellationToken);
            return View("Review", draft);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is HttpRequestException || ex is System.Text.Json.JsonException)
        {
            TempData["ErrorMessage"] = $"Cover letter generation failed: {ex.Message}";
            return RedirectToAction("Details", "JobApplication", new { id = jobApplicationId });
        }
    }

    [HttpPost("Save")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(512 * 1024)]
    public async Task<IActionResult> Save(CoverLetterDraft draft, CancellationToken cancellationToken)
    {
        if (draft.JobApplicationId <= 0 || string.IsNullOrWhiteSpace(draft.CoverLetterText))
        {
            ModelState.AddModelError(nameof(draft.CoverLetterText), "Cover letter content is required.");
            return View("Review", draft);
        }
        if (draft.CoverLetterText.Length > 50_000)
        {
            ModelState.AddModelError(nameof(draft.CoverLetterText), "Cover letter content exceeds the 50,000 character limit.");
            return View("Review", draft);
        }

        var application = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .FirstOrDefaultAsync(a => a.Id == draft.JobApplicationId, cancellationToken);
        if (application == null) return NotFound();

        var prior = await _context.JobApplicationDocuments
            .Where(d => d.JobApplicationId == application.Id && d.DocumentType == "Cover Letter")
            .Select(d => new { d.FileName, d.Version })
            .ToListAsync(cancellationToken);
        int version = prior
            .Where(d => GetVersionBaseName(d.FileName).Equals(BaseName, StringComparison.OrdinalIgnoreCase))
            .Select(d => d.Version)
            .DefaultIfEmpty(0)
            .Max() + 1;

        string fileName = $"{BaseName}__v{version}.docx";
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
            byte[] fileBytes = WordResumeDocumentBuilder.Build(draft.CoverLetterText);
            await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                await output.WriteAsync(fileBytes, cancellationToken);
            fileCreated = true;

            var previousCurrent = await _context.JobApplicationDocuments
                .Where(d => d.JobApplicationId == application.Id && d.DocumentType == "Cover Letter" && d.IsCurrent)
                .ToListAsync(cancellationToken);
            foreach (var document in previousCurrent)
            {
                if (GetVersionBaseName(document.FileName).Equals(BaseName, StringComparison.OrdinalIgnoreCase))
                    document.IsCurrent = false;
            }

            application.ApplicationFolderPath = relativeFolder;
            application.CoverLetter = draft.CoverLetterText.Trim();
            application.ModifiedDate = DateTime.UtcNow;
            string description = $"AI-generated cover letter tailored for {application.JobOpportunity?.JobTitle} at {application.JobOpportunity?.CompanyName}; reviewed and saved by user.";
            _context.JobApplicationDocuments.Add(new JobApplicationDocument
            {
                JobApplicationId = application.Id,
                DocumentType = "Cover Letter",
                FileName = fileName,
                RelativePath = relativePath,
                ContentType = WordContentType,
                FileSizeBytes = fileBytes.LongLength,
                Version = version,
                IsCurrent = true,
                Description = description.Length > 1000 ? description[..1000] : description,
                CreatedDate = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);

            TempData["SuccessMessage"] = $"Cover letter saved as {fileName}.";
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
            TempData["ErrorMessage"] = $"The cover letter could not be saved: {ex.Message}";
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
