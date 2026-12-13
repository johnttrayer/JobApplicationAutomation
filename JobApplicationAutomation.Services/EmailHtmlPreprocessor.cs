using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace JobApplicationAutomation.Services.Services;

/// <summary>
/// Converts HTML email bodies into readable text and, when possible,
/// identifies individual job cards in The Ladders alert templates.
/// This class does not call OpenAI and does not modify the source email.
/// </summary>
public static class EmailHtmlPreprocessor
{
    private static readonly Regex SalaryRangeRegex = new(
        @"\$\s*\d[\d,]*(?:\.\d+)?\s*[KkMm]?\s*-\s*\$\s*\d[\d,]*(?:\.\d+)?\s*[KkMm]?\*?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex GenericLaddersCardRegex = new(
        @"^(?<title>.+?)\s+(?<salary>\$\s*\d[\d,]*(?:\.\d+)?\s*[KkMm]?\s*-\s*\$\s*\d[\d,]*(?:\.\d+)?\s*[KkMm]?\*?)\s+(?<company>.+?)(?:\s*\|\s*(?<location>.+))?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static EmailPreprocessingResult Process(string? body)
    {
        body ??= string.Empty;

        if (string.IsNullOrWhiteSpace(body))
        {
            return new EmailPreprocessingResult(
                WasHtml: false,
                IsLaddersEmail: false,
                OriginalCharacterCount: body.Length,
                CleanedCharacterCount: 0,
                CleanText: string.Empty,
                ExtractionText: string.Empty,
                JobListings: Array.Empty<EmailJobListing>());
        }

        var wasHtml = LooksLikeHtml(body);
        if (!wasHtml)
        {
            var plainText = NormalizeText(body);
            return new EmailPreprocessingResult(
                WasHtml: false,
                IsLaddersEmail: false,
                OriginalCharacterCount: body.Length,
                CleanedCharacterCount: plainText.Length,
                CleanText: plainText,
                ExtractionText: plainText,
                JobListings: Array.Empty<EmailJobListing>());
        }

        var document = new HtmlDocument
        {
            OptionFixNestedTags = true,
            OptionAutoCloseOnEnd = true
        };
        document.LoadHtml(body);

        var laddersLinkExists = document.DocumentNode
            .SelectNodes("//a[@href]")?
            .Any(a => IsLaddersTrackingUrl(a.GetAttributeValue("href", string.Empty)))
            ?? false;

        RemoveUnneededNodes(document);

        var listings = ExtractClassBasedListings(document);
        if (listings.Count == 0 && laddersLinkExists)
        {
            listings = ExtractGenericLaddersListings(document);
        }

        var cleanText = NormalizeText(
            HtmlEntity.DeEntitize(document.DocumentNode.InnerText));

        var isLaddersEmail = laddersLinkExists;

        // Ladders alert cards contain the useful job facts in a compact,
        // repeatable structure. Use those structured facts for extraction
        // rather than sending the full marketing-email layout to the model.
        var extractionText = listings.Count > 0 && isLaddersEmail
            ? BuildListingText(listings)
            : cleanText;

        return new EmailPreprocessingResult(
            WasHtml: true,
            IsLaddersEmail: isLaddersEmail,
            OriginalCharacterCount: body.Length,
            CleanedCharacterCount: cleanText.Length,
            CleanText: cleanText,
            ExtractionText: extractionText,
            JobListings: listings);
    }

    private static bool LooksLikeHtml(string value)
    {
        return Regex.IsMatch(
            value,
            @"<\s*(?:!doctype|html|body|table|div|p|a|style|head)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static void RemoveUnneededNodes(HtmlDocument document)
    {
        var nodesToRemove = document.DocumentNode.SelectNodes(
            "//script|//style|//noscript|//head|//svg|//iframe|//object|//embed");

        if (nodesToRemove is not null)
        {
            foreach (var node in nodesToRemove.ToList())
                node.Remove();
        }

        // Remove HTML comments, including Outlook conditional comments.
        var comments = document.DocumentNode.SelectNodes("//comment()");
        if (comments is not null)
        {
            foreach (var comment in comments.ToList())
                comment.Remove();
        }

        // Remove explicitly hidden content. This also avoids extracting
        // desktop-only duplicate buttons and hidden responsive markup.
        var hiddenNodes = document.DocumentNode.SelectNodes(
            "//*[@hidden or @aria-hidden='true' or " +
            "contains(translate(@style,'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'display:none') or " +
            "contains(translate(@style,'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'visibility:hidden')]");

        if (hiddenNodes is not null)
        {
            foreach (var node in hiddenNodes.ToList())
                node.Remove();
        }
    }

    private static List<EmailJobListing> ExtractClassBasedListings(
        HtmlDocument document)
    {
        var results = new List<EmailJobListing>();
        var titleLinks = document.DocumentNode.SelectNodes(
            "//a[contains(concat(' ', normalize-space(@class), ' '), ' jobTitle ')]");

        if (titleLinks is null)
            return results;

        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var titleLink in titleLinks)
        {
            var title = NormalizeText(titleLink.InnerText);
            var href = titleLink.GetAttributeValue("href", string.Empty);

            if (string.IsNullOrWhiteSpace(title))
                continue;

            var cardCell = FindJobCardCell(titleLink);
            if (cardCell is null)
                continue;

            var salary = FindClassText(cardCell, "jobSalary");
            var companyAndLocation = FindClassText(
                cardCell, "jobCompanyAndLocation");

            if (!seenUrls.Add(href))
                continue;

            var (company, location) = SplitCompanyAndLocation(
                companyAndLocation);

            results.Add(new EmailJobListing(
                Title: title,
                Company: company,
                Location: location,
                Salary: salary,
                PostingUrl: href,
                WorkArrangement: InferWorkArrangement(title, location)));
        }

        return results;
    }

    private static HtmlNode? FindJobCardCell(HtmlNode node)
    {
        for (var current = node.ParentNode;
             current is not null;
             current = current.ParentNode)
        {
            if (!string.Equals(current.Name, "td",
                    StringComparison.OrdinalIgnoreCase))
                continue;

            var hasSalary = current.SelectNodes(
                ".//span[contains(concat(' ', normalize-space(@class), ' '), ' jobSalary ')]")
                is not null;

            var hasCompany = current.SelectNodes(
                ".//span[contains(concat(' ', normalize-space(@class), ' '), ' jobCompanyAndLocation ')]")
                is not null;

            if (hasSalary || hasCompany)
                return current;
        }

        return null;
    }

    private static string FindClassText(HtmlNode node, string className)
    {
        var matches = node.SelectNodes(
            ".//*[contains(concat(' ', normalize-space(@class), ' '), ' " +
            className + " ')]");

        return matches is null
            ? string.Empty
            : NormalizeText(string.Join(" ", matches.Select(x => x.InnerText)));
    }

    private static List<EmailJobListing> ExtractGenericLaddersListings(
        HtmlDocument document)
    {
        var results = new List<EmailJobListing>();
        var links = document.DocumentNode.SelectNodes("//a[@href]");
        if (links is null)
            return results;

        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var link in links)
        {
            var href = link.GetAttributeValue("href", string.Empty);
            if (!IsLaddersTrackingUrl(href))
                continue;

            var text = NormalizeText(HtmlEntity.DeEntitize(link.InnerText));
            if (text.Length == 0 || !SalaryRangeRegex.IsMatch(text))
                continue;

            var match = GenericLaddersCardRegex.Match(text);
            if (!match.Success)
                continue;

            var title = NormalizeText(match.Groups["title"].Value);
            var salary = NormalizeText(match.Groups["salary"].Value);
            var company = NormalizeText(match.Groups["company"].Value);
            var location = NormalizeText(match.Groups["location"].Value);

            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(company) ||
                !seenUrls.Add(href))
                continue;

            var isRemote = title.StartsWith(
                "Remote ", StringComparison.OrdinalIgnoreCase);

            if (isRemote)
                title = title["Remote ".Length..].Trim();

            results.Add(new EmailJobListing(
                Title: title,
                Company: company,
                Location: location,
                Salary: salary,
                PostingUrl: href,
                WorkArrangement: isRemote ||
                    location.Contains("Virtual", StringComparison.OrdinalIgnoreCase)
                    ? "Remote"
                    : "Unknown"));
        }

        return results;
    }

    private static bool IsLaddersTrackingUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               uri.Host.Equals("t.ladders.co",
                   StringComparison.OrdinalIgnoreCase) &&
               uri.AbsolutePath.StartsWith("/f/a/",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static (string Company, string Location)
        SplitCompanyAndLocation(string value)
    {
        var parts = value.Trim().Trim('|').Split(
            '|',
            StringSplitOptions.TrimEntries |
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
            return (string.Empty, string.Empty);

        return parts.Length == 1
            ? (parts[0], string.Empty)
            : (parts[0], string.Join(" | ", parts.Skip(1)));
    }

    private static string InferWorkArrangement(
        string title,
        string location)
    {
        if (title.Contains("remote", StringComparison.OrdinalIgnoreCase) ||
            location.Contains("remote", StringComparison.OrdinalIgnoreCase) ||
            location.Contains("virtual", StringComparison.OrdinalIgnoreCase))
            return "Remote";

        return "Unknown";
    }

    private static string BuildListingText(
        IReadOnlyList<EmailJobListing> listings)
    {
        var builder = new StringBuilder();
        builder.AppendLine("JOB LISTINGS FROM THE EMAIL:");
        builder.AppendLine(
            "The following fields were extracted directly from the email. " +
            "Do not invent missing job-description details.");

        for (var i = 0; i < listings.Count; i++)
        {
            var listing = listings[i];
            builder.AppendLine();
            builder.AppendLine($"JOB {i + 1}:");
            builder.AppendLine($"Title: {listing.Title}");
            builder.AppendLine($"Employer: {listing.Company}");
            builder.AppendLine($"Location: {listing.Location}");
            builder.AppendLine($"Salary: {listing.Salary}");
            builder.AppendLine(
                $"Work arrangement: {listing.WorkArrangement}");
            builder.AppendLine($"Posting link: {listing.PostingUrl}");
        }

        return builder.ToString().Trim();
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var decoded = HtmlEntity.DeEntitize(value)
            .Replace('\u00A0', ' ')
            .Replace('\u200B', ' ');

        return Regex.Replace(decoded, @"\s+", " ").Trim();
    }
}

public sealed record EmailPreprocessingResult(
    bool WasHtml,
    bool IsLaddersEmail,
    int OriginalCharacterCount,
    int CleanedCharacterCount,
    string CleanText,
    string ExtractionText,
    IReadOnlyList<EmailJobListing> JobListings);

public sealed record EmailJobListing(
    string Title,
    string Company,
    string Location,
    string Salary,
    string PostingUrl,
    string WorkArrangement);
