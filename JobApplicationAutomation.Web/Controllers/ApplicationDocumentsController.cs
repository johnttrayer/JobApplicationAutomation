using JobApplicationAutomation.Data.Context;
using JobApplicationAutomation.Data.Entities;
using JobApplicationAutomation.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationAutomation.Web.Controllers;

[Route("ApplicationDocuments")]
public class ApplicationDocumentsController : Controller
{
    private readonly JobApplicationDbContext _context;
    private readonly ApplicationFolderService _folders;

    private const long MaxUploadBytes = 25 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".doc", ".docx", ".rtf", ".txt", ".odt",
            ".jpg", ".jpeg", ".png"
        };

    private static readonly string[] AllowedDocumentTypes =
    {
        "Resume", "Cover Letter", "Correspondence", "Reference",
        "Job Description", "Research", "Miscellaneous"
    };

    public ApplicationDocumentsController(
        JobApplicationDbContext context,
        ApplicationFolderService folders)
    {
        _context = context;
        _folders = folders;
    }

    [HttpGet("{jobApplicationId:int}")]
    public async Task<IActionResult> Index(int jobApplicationId)
    {
        var application = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == jobApplicationId);

        if (application == null)
            return NotFound();

        var documents = await _context.JobApplicationDocuments
            .Where(d => d.JobApplicationId == jobApplicationId)
            .OrderByDescending(d => d.CreatedDate)
            .AsNoTracking()
            .ToListAsync();

        string? relativeFolder = string.IsNullOrWhiteSpace(application.ApplicationFolderPath)
            ? null
            : application.ApplicationFolderPath;

        bool folderExists = false;
        if (!string.IsNullOrWhiteSpace(relativeFolder))
        {
            var fullPath = _folders.ResolveUnderRoot(relativeFolder);
            folderExists = Directory.Exists(fullPath);
        }

        ViewBag.Application = application;
        ViewBag.RootPath = _folders.RootPath;
        ViewBag.RelativeFolder = relativeFolder;
        ViewBag.FolderExists = folderExists;

        return View("Index", documents);
    }

    // The application folder is intentionally not initialized separately.
    // It is created by Upload when the first document is added.

    [HttpPost("{jobApplicationId:int}/upload")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxUploadBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(
        int jobApplicationId,
        IFormFile? file,
        string? documentType,
        string? description,
        CancellationToken cancellationToken)
    {
        var application = await _context.JobApplications
            .Include(a => a.JobOpportunity)
            .FirstOrDefaultAsync(a => a.Id == jobApplicationId, cancellationToken);

        if (application == null)
            return NotFound();

        if (file == null || file.Length <= 0 || file.Length > MaxUploadBytes)
        {
            TempData["ErrorMessage"] =
                "Choose a file greater than 0 bytes and no larger than 25 MB.";
            return RedirectToAction(nameof(Index), new { jobApplicationId });
        }

        string selectedType = AllowedDocumentTypes.Contains(
            documentType ?? string.Empty,
            StringComparer.Ordinal)
                ? documentType!
                : "Miscellaneous";

        string extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            TempData["ErrorMessage"] =
                "This file type is not supported. Allowed types: PDF, Word, RTF, TXT, ODT, JPG, JPEG, and PNG.";
            return RedirectToAction(nameof(Index), new { jobApplicationId });
        }

        string safeOriginalName = ApplicationFolderService.SanitizeFileName(file.FileName);
        string originalStem = Path.GetFileNameWithoutExtension(safeOriginalName);
        if (originalStem.Length > 180)
            originalStem = originalStem[..180].TrimEnd('_', '.');
        string safeExtension = extension.ToLowerInvariant();
        string typePrefix = GetDocumentTypePrefix(selectedType);
        string baseName = $"{typePrefix}__{originalStem}";

        // Version each document type/original filename combination independently.
        // Stored names use a predictable __vN suffix so later uploads can find
        // prior versions without adding another database column.
        var priorDocuments = await _context.JobApplicationDocuments
            .Where(d => d.JobApplicationId == jobApplicationId &&
                        d.DocumentType == selectedType)
            .Select(d => new { d.FileName, d.Version, d.IsCurrent })
            .ToListAsync(cancellationToken);

        int version = priorDocuments
            .Where(d => GetVersionBaseName(d.FileName)
                .Equals(baseName, StringComparison.OrdinalIgnoreCase))
            .Select(d => d.Version)
            .DefaultIfEmpty(0)
            .Max() + 1;

        string storedName = BuildStoredFileName(baseName, version, safeExtension);
        bool folderAlreadyAssigned = !string.IsNullOrWhiteSpace(application.ApplicationFolderPath);
        string relativeFolder;

        try
        {
            relativeFolder = _folders.EnsureApplicationFolder(application);
        }
        catch (Exception ex) when (ex is IOException ||
                                   ex is UnauthorizedAccessException ||
                                   ex is InvalidOperationException ||
                                   ex is NotSupportedException)
        {
            TempData["ErrorMessage"] = $"The application folder could not be created: {ex.Message}";
            return RedirectToAction(nameof(Index), new { jobApplicationId });
        }

        string relativePath = Path.Combine(relativeFolder, storedName);
        string fullPath = _folders.ResolveUnderRoot(relativePath);
        bool fileCreated = false;

        try
        {
            await using (var output = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                await file.CopyToAsync(output, cancellationToken);
            }

            fileCreated = true;

            // Only one version of this same document is current.
            var priorCurrentVersions = await _context.JobApplicationDocuments
                .Where(d => d.JobApplicationId == jobApplicationId &&
                            d.DocumentType == selectedType &&
                            d.IsCurrent)
                .ToListAsync(cancellationToken);

            foreach (var prior in priorCurrentVersions)
            {
                if (GetVersionBaseName(prior.FileName)
                    .Equals(baseName, StringComparison.OrdinalIgnoreCase))
                {
                    prior.IsCurrent = false;
                }
            }

            application.ApplicationFolderPath = relativeFolder;
            application.ModifiedDate = DateTime.UtcNow;

            _context.JobApplicationDocuments.Add(new JobApplicationDocument
            {
                JobApplicationId = jobApplicationId,
                DocumentType = selectedType,
                FileName = storedName,
                RelativePath = relativePath,
                ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                    ? "application/octet-stream"
                    : file.ContentType,
                FileSizeBytes = file.Length,
                Version = version,
                IsCurrent = true,
                Description = (description ?? string.Empty).Trim(),
                CreatedDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(cancellationToken);

            TempData["SuccessMessage"] =
                "Document uploaded and added to the application document catalog.";
        }
        catch (Exception ex) when (ex is IOException ||
                                   ex is UnauthorizedAccessException ||
                                   ex is DbUpdateException ||
                                   ex is InvalidOperationException ||
                                   ex is OperationCanceledException)
        {
            if (fileCreated && System.IO.File.Exists(fullPath))
            {
                try { System.IO.File.Delete(fullPath); }
                catch { /* Preserve the original upload/database error. */ }
            }

            // If this was the first document and the folder is now empty,
            // remove it so an unsuccessful upload does not leave a misleading folder.
            if (!folderAlreadyAssigned &&
                Directory.Exists(_folders.ResolveUnderRoot(relativeFolder)))
            {
                try
                {
                    var folderPath = _folders.ResolveUnderRoot(relativeFolder);
                    if (!Directory.EnumerateFileSystemEntries(folderPath).Any())
                        Directory.Delete(folderPath);
                }
                catch { /* Cleanup is best-effort. */ }
            }

            TempData["ErrorMessage"] = $"The document could not be saved: {ex.Message}";
        }

        return RedirectToAction(nameof(Index), new { jobApplicationId });
    }

    [HttpGet("{jobApplicationId:int}/open-folder")]
    public async Task<IActionResult> OpenFolder(int jobApplicationId)
    {
        var application = await _context.JobApplications
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == jobApplicationId);

        if (application == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(application.ApplicationFolderPath))
        {
            TempData["ErrorMessage"] =
                "This application does not have a document folder because no documents have been uploaded.";
            return RedirectToAction(nameof(Index), new { jobApplicationId });
        }

        string fullPath = _folders.ResolveUnderRoot(application.ApplicationFolderPath);
        if (!Directory.Exists(fullPath))
        {
            TempData["ErrorMessage"] = "The application document folder does not exist on disk.";
            return RedirectToAction(nameof(Index), new { jobApplicationId });
        }

        try
        {
            _folders.OpenInExplorer(application.ApplicationFolderPath);
        }
        catch (Exception ex) when (ex is IOException ||
                                   ex is UnauthorizedAccessException ||
                                   ex is PlatformNotSupportedException ||
                                   ex is InvalidOperationException)
        {
            TempData["ErrorMessage"] = $"The folder could not be opened: {ex.Message}";
        }

        return RedirectToAction(nameof(Index), new { jobApplicationId });
    }

    [HttpGet("document/{id:int}/download")]
    public async Task<IActionResult> Download(int id)
    {
        var document = await _context.JobApplicationDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id);

        if (document == null)
            return NotFound();

        string fullPath = _folders.ResolveUnderRoot(document.RelativePath);
        if (!System.IO.File.Exists(fullPath))
            return NotFound("The document file is missing from the configured root folder.");

        return PhysicalFile(fullPath, document.ContentType, document.FileName);
    }

    [HttpPost("document/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var document = await _context.JobApplicationDocuments
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (document == null)
            return NotFound();

        int jobApplicationId = document.JobApplicationId;
        string fullPath = _folders.ResolveUnderRoot(document.RelativePath);

        try
        {
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);

            if (document.IsCurrent)
            {
                string documentBaseName = GetVersionBaseName(document.FileName);
                var previousVersion = await _context.JobApplicationDocuments
                    .Where(d => d.JobApplicationId == jobApplicationId &&
                                d.DocumentType == document.DocumentType &&
                                d.Id != document.Id)
                    .ToListAsync(cancellationToken);

                var replacementCurrent = previousVersion
                    .Where(d => GetVersionBaseName(d.FileName)
                        .Equals(documentBaseName, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(d => d.Version)
                    .FirstOrDefault();

                if (replacementCurrent != null)
                    replacementCurrent.IsCurrent = true;
            }

            _context.JobApplicationDocuments.Remove(document);
            await _context.SaveChangesAsync(cancellationToken);

            TempData["SuccessMessage"] = "The document was deleted.";
        }
        catch (Exception ex) when (ex is IOException ||
                                   ex is UnauthorizedAccessException ||
                                   ex is DbUpdateException ||
                                   ex is InvalidOperationException)
        {
            TempData["ErrorMessage"] = $"The document could not be deleted: {ex.Message}";
        }

        return RedirectToAction(nameof(Index), new { jobApplicationId });
    }

    private static string GetDocumentTypePrefix(string documentType) =>
        documentType.Replace(" ", string.Empty);

    private static string GetVersionBaseName(string storedFileName)
    {
        string stem = Path.GetFileNameWithoutExtension(storedFileName);
        int marker = stem.LastIndexOf("__v", StringComparison.OrdinalIgnoreCase);

        if (marker >= 0 &&
            int.TryParse(stem[(marker + 3)..], out _))
        {
            return stem[..marker];
        }

        return stem;
    }

    private static string BuildStoredFileName(string baseName, int version, string extension)
    {
        string suffix = $"__v{version}";
        int maxStemLength = 250 - suffix.Length - extension.Length;
        string shortenedBase = baseName.Length <= maxStemLength
            ? baseName
            : baseName[..maxStemLength].TrimEnd('_', '.');

        return $"{shortenedBase}{suffix}{extension}";
    }
}
