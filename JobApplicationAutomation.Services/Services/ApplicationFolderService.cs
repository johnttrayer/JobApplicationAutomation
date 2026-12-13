using System.Diagnostics;
using System.Text.RegularExpressions;
using JobApplicationAutomation.Data.Entities;
using Microsoft.Extensions.Configuration;

namespace JobApplicationAutomation.Services;

public class ApplicationFolderService
{
    private readonly string _rootPath;

    public ApplicationFolderService(IConfiguration configuration)
    {
        var configuredRoot = configuration["ApplicationDocuments:RootPath"];
        _rootPath = Path.GetFullPath(string.IsNullOrWhiteSpace(configuredRoot)
            ? @"C:\JobSearch"
            : Environment.ExpandEnvironmentVariables(configuredRoot));
    }

    public string RootPath => _rootPath;

    /// <summary>
    /// Creates only the single application folder. It does not create
    /// document-type subfolders. Call this when the first document is saved.
    /// </summary>
    public string EnsureApplicationFolder(JobApplication application)
    {
        var opportunity = application.JobOpportunity
            ?? throw new InvalidOperationException("The application must include its JobOpportunity.");

        string relative;
        if (!string.IsNullOrWhiteSpace(application.ApplicationFolderPath))
        {
            relative = application.ApplicationFolderPath;
        }
        else
        {
            var created = application.CreatedDate == default
                ? DateTime.Today
                : application.CreatedDate.Date;

            string year = created.Year.ToString();
            string folderName = BuildFolderName(
                created,
                opportunity.CompanyName,
                opportunity.JobTitle);

            relative = Path.Combine(year, folderName);
        }

        string fullPath = ResolveUnderRoot(relative);
        Directory.CreateDirectory(fullPath);

        return relative;
    }

    public string ResolveUnderRoot(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
            throw new InvalidOperationException("A valid relative application folder path is required.");

        string fullPath = Path.GetFullPath(Path.Combine(_rootPath, relativePath));
        string rootWithSeparator = _rootPath.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(fullPath, _rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The requested path is outside the configured JobSearch root.");
        }

        return fullPath;
    }

    public static string BuildFolderName(DateTime date, string? company, string? title)
    {
        string companyPart = SanitizeSegment(company, 45, "UnknownCompany");
        string titlePart = SanitizeSegment(title, 65, "UnknownPosition");
        return $"{date:yyyy-MM-dd}_{companyPart}_{titlePart}";
    }

    public void OpenInExplorer(string relativePath)
    {
        string path = ResolveUnderRoot(relativePath);

        if (!Directory.Exists(path))
            throw new DirectoryNotFoundException("The application document folder does not exist.");

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "Opening File Explorer is supported when the application runs on Windows.");
        }

        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"")
        {
            UseShellExecute = true
        });
    }

    public static string SanitizeFileName(string fileName)
    {
        string name = Path.GetFileName(fileName);

        foreach (char invalid in Path.GetInvalidFileNameChars())
            name = name.Replace(invalid, '_');

        name = Regex.Replace(name, @"\s+", "_").Trim('.', ' ');

        return string.IsNullOrWhiteSpace(name)
            ? "uploaded_document"
            : name;
    }

    private static string SanitizeSegment(string? value, int maxLength, string fallback)
    {
        string result = (value ?? string.Empty).Trim();

        foreach (char invalid in Path.GetInvalidFileNameChars())
            result = result.Replace(invalid, ' ');

        result = Regex.Replace(result, @"\s+", "_");
        result = Regex.Replace(result, @"_+", "_").Trim('_', '.', ' ');

        if (string.IsNullOrWhiteSpace(result))
            result = fallback;

        return result.Length <= maxLength
            ? result
            : result[..maxLength].TrimEnd('_', '.');
    }
}
