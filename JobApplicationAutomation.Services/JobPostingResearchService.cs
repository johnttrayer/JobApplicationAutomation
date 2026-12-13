
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Models;
using HtmlAgilityPack;


namespace JobApplicationAutomation.Services;

public class JobPostingResearchService : IJobPostingResearchService
{
    private readonly HttpClient _httpClient;

    private const int MaxResponseBytes = 5 * 1024 * 1024;

    public JobPostingResearchService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<JobPostingResearchResult> ResearchPostingAsync(
        string postingUrl,
        CancellationToken cancellationToken = default)
    {
        var result = new JobPostingResearchResult
        {
            OriginalPostingUrl = postingUrl ?? string.Empty,
            ResearchStatus = "PendingResearch"
        };
        
        if (!Uri.TryCreate(postingUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            result.ResearchStatus = "Failed";
            result.ResearchNotes = "Invalid or unsupported posting URL.";
            return result;
        }

        try
        {
            var download = await DownloadPageAsync(uri, cancellationToken);
            var html = download.Html;

            result.FinalPostingUrl = download.FinalUrl;

            if (string.IsNullOrWhiteSpace(html))
            {
                var document = new HtmlDocument();
                document.LoadHtml(html);

                var finalUri = new Uri(download.FinalUrl);

                // Extract job description
                result.FullJobDescription =
                    ExtractJobDescription(document);

                // Extract employer application URL
                result.ApplyUrl =
                    ExtractApplyUrl(document, finalUri);

                var pageText = HtmlEntity.DeEntitize(
                    document.DocumentNode.InnerText);

                result.Location = ExtractLocation(document);

                result.EmploymentType = ExtractEmploymentType(pageText);

                result.SalaryRange = ExtractSalary(pageText);

                result.WorkArrangement =
                    ExtractWorkArrangement(pageText);

                // Record research completion time
                result.DateResearched = DateTime.UtcNow;

                if (result.FullJobDescription.Length >= 300)
                {
                    result.ResearchStatus = "Completed";

                    result.ResearchNotes =
                        "Job description successfully retrieved.";

                    if (string.IsNullOrWhiteSpace(result.ApplyUrl))
                    {
                        result.ResearchNotes +=
                            " No application link was identified.";
                    }
                }
                else
                {
                    result.ResearchStatus = "ManualReviewRequired";

                    result.ResearchNotes =
                        "The page was retrieved, but a complete job description " +
                        "could not be reliably identified. Manual review is required.";
                }

                return result;
            }

            result.ResearchStatus = "Partial";
            result.ResearchNotes =
                "HTML retrieved successfully. Content extraction is pending.";

            return result;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result.ResearchStatus = "Failed";
            result.ResearchNotes =
                $"Unable to retrieve posting: {ex.Message}";

            return result;
        }
    }

    private async Task<(string Html, string FinalUrl)> DownloadPageAsync(
        Uri initialUri,
        CancellationToken cancellationToken)
    {
        const int maxRedirects = 5;

        var currentUri = initialUri;

        for (int redirectCount = 0;
             redirectCount <= maxRedirects;
             redirectCount++)
        {
            await ValidatePublicUrlAsync(
                currentUri, cancellationToken);

            using var request = new HttpRequestMessage(
                HttpMethod.Get, currentUri);

            request.Headers.UserAgent.ParseAdd(
                "Mozilla/5.0 (compatible; JobResearchBot/1.0)");

            request.Headers.Accept.ParseAdd(
                "text/html,application/xhtml+xml");

            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (IsRedirect(response.StatusCode))
            {
                if (redirectCount == maxRedirects)
                    throw new HttpRequestException(
                        "Maximum redirect count exceeded.");

                var location = response.Headers.Location;

                if (location == null)
                    throw new HttpRequestException(
                        "Redirect did not provide a destination.");

                currentUri = location.IsAbsoluteUri
                    ? location
                    : new Uri(currentUri, location);

                continue;
            }

            response.EnsureSuccessStatusCode();

            if (response.Content.Headers.ContentLength
                > MaxResponseBytes)
            {
                throw new HttpRequestException(
                    "Posting exceeds the maximum allowed response size.");
            }

            var mediaType =
                response.Content.Headers.ContentType?.MediaType;

            if (mediaType != null &&
                !mediaType.Contains("html",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new HttpRequestException(
                    "The posting URL did not return HTML content.");
            }

            await using var stream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            using var memoryStream = new MemoryStream();

            var buffer = new byte[81920];
            int bytesRead;
            int totalBytes = 0;

            while ((bytesRead = await stream.ReadAsync(
                       buffer.AsMemory(0, buffer.Length),
                       cancellationToken)) > 0)
            {
                totalBytes += bytesRead;

                if (totalBytes > MaxResponseBytes)
                {
                    throw new HttpRequestException(
                        "Posting exceeds the maximum allowed response size.");
                }

                await memoryStream.WriteAsync(
                    buffer.AsMemory(0, bytesRead),
                    cancellationToken);
            }

            var encoding = response.Content.Headers.ContentType?
                .CharSet;

            var textEncoding = string.IsNullOrWhiteSpace(encoding)
                ? System.Text.Encoding.UTF8
                : System.Text.Encoding.GetEncoding(
                    encoding.Trim('"'));

            return (
                textEncoding.GetString(memoryStream.ToArray()),
                currentUri.ToString()
            );
        }

        throw new HttpRequestException(
            "Unable to retrieve posting.");
    }

    private static bool IsRedirect(HttpStatusCode statusCode)
    {
        return statusCode is
            HttpStatusCode.MovedPermanently or
            HttpStatusCode.Redirect or
            HttpStatusCode.SeeOther or
            HttpStatusCode.TemporaryRedirect or
            HttpStatusCode.PermanentRedirect;
    }

    private static async Task ValidatePublicUrlAsync(
        Uri uri,
        CancellationToken cancellationToken)
    {
        if (uri.Scheme != Uri.UriSchemeHttp &&
            uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new HttpRequestException(
                "Only HTTP and HTTPS URLs are permitted.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new HttpRequestException(
                "URLs containing embedded credentials are not permitted.");
        }

        if (uri.IsLoopback)
        {
            throw new HttpRequestException(
                "Loopback addresses are not permitted.");
        }

        if (IPAddress.TryParse(uri.Host, out var literalAddress))
        {
            if (IsPrivateOrReserved(literalAddress))
            {
                throw new HttpRequestException(
                    "Private or reserved IP addresses are not permitted.");
            }

            return;
        }

        var addresses = await Dns.GetHostAddressesAsync(
            uri.DnsSafeHost, cancellationToken);

        if (addresses.Length == 0 ||
            addresses.Any(IsPrivateOrReserved))
        {
            throw new HttpRequestException(
                "The hostname resolves to a private or reserved address.");
        }
    }

    private static bool IsPrivateOrReserved(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
            return true;

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();

            return bytes[0] == 0 ||
                   bytes[0] == 10 ||
                   bytes[0] == 127 ||
                   (bytes[0] == 169 && bytes[1] == 254) ||
                   (bytes[0] == 172 &&
                    bytes[1] >= 16 && bytes[1] <= 31) ||
                   (bytes[0] == 192 && bytes[1] == 168) ||
                   (bytes[0] == 100 &&
                    bytes[1] >= 64 && bytes[1] <= 127) ||
                   bytes[0] >= 224;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6LinkLocal ||
                   address.IsIPv6SiteLocal ||
                   address.IsIPv6Multicast ||
                   address.IsIPv6UniqueLocal ||
                   address.Equals(IPAddress.IPv6Loopback);
        }

        return true;
    }

    private static string ExtractJobDescription(
        HtmlDocument document)
    {
        var xpath =
            "//*[contains(translate(@class," +
            "'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz')," +
            "'jobdescription') or " +
            "contains(translate(@id," +
            "'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz')," +
            "'jobdescription') or " +
            "contains(translate(@class," +
            "'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz')," +
            "'job-description') or " +
            "contains(translate(@id," +
            "'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz')," +
            "'job-description')]";

        var candidates = document.DocumentNode
            .SelectNodes(xpath);

        if (candidates == null)
            return string.Empty;

        var descriptions = candidates
            .Select(node =>
            {
                var clone = node.CloneNode(true);

                var unwanted = clone.SelectNodes(
                    ".//script | .//style | .//nav | " +
                    ".//footer | .//button | .//form");

                if (unwanted != null)
                {
                    foreach (var item in unwanted)
                        item.Remove();
                }

                return HtmlEntity.DeEntitize(clone.InnerText)
                    .Trim();
            })
            .Where(text => text.Length >= 300)
            .OrderByDescending(text => text.Length);

        return descriptions.FirstOrDefault() ?? string.Empty;
    }

    private static string ExtractApplyUrl(
        HtmlDocument document,
        Uri finalUri)
    {
        var links = document.DocumentNode.SelectNodes("//a[@href]");

        if (links == null)
            return string.Empty;

        foreach (var link in links)
        {
            var linkText = HtmlEntity.DeEntitize(
                link.InnerText).Trim();

            var href = link.GetAttributeValue(
                "href", string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(href))
                continue;

            bool isApplyLink =
                linkText.Contains("apply",
                    StringComparison.OrdinalIgnoreCase) ||
                linkText.Contains("submit application",
                    StringComparison.OrdinalIgnoreCase) ||
                href.Contains("/apply",
                    StringComparison.OrdinalIgnoreCase);

            if (!isApplyLink)
                continue;

            if (!Uri.TryCreate(finalUri, href, out var applyUri))
                continue;

            if (applyUri.Scheme != Uri.UriSchemeHttp &&
                applyUri.Scheme != Uri.UriSchemeHttps)
                continue;

            return applyUri.ToString();
        }

        return string.Empty;
    }


    private static string ExtractLocation(HtmlDocument document)
    {
        var selectors = new[]
        {
        "//*[contains(translate(@class,'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'location')]",
        "//*[contains(translate(@id,'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'location')]"
    };

        foreach (var selector in selectors)
        {
            var nodes = document.DocumentNode.SelectNodes(selector);

            if (nodes == null)
                continue;

            foreach (var node in nodes)
            {
                var value = HtmlEntity.DeEntitize(node.InnerText).Trim();

                if (value.Length > 2 && value.Length < 200)
                    return value;
            }
        }

        return string.Empty;
    }

    private static string ExtractEmploymentType(string text)
    {
        var types = new[]
        {
        "Full-time",
        "Part-time",
        "Contract",
        "Temporary",
        "Internship",
        "Freelance"
    };

        foreach (var type in types)
        {
            if (text.Contains(type, StringComparison.OrdinalIgnoreCase))
                return type;
        }

        return string.Empty;
    }

    private static string ExtractSalary(string text)
    {
        var patterns = new[]
        {
        @"\$[\d,]+(?:\.\d{2})?\s*(?:-|to)\s*\$?[\d,]+(?:\.\d{2})?\s*(?:per year|annually|/year|/yr|per hour|/hour|/hr)?",
        @"\$[\d,]+(?:\.\d{2})?\s*(?:per year|annually|/year|/yr|per hour|/hour|/hr)"
    };

        foreach (var pattern in patterns)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                text,
                pattern,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            if (match.Success)
                return match.Value.Trim();
        }

        return string.Empty;
    }

    private static string ExtractWorkArrangement(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "Unknown";

        bool remote =
            text.Contains("fully remote", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("remote position", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("remote work", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("work from home", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("telecommute", StringComparison.OrdinalIgnoreCase);

        bool hybrid =
            text.Contains("hybrid", StringComparison.OrdinalIgnoreCase);

        bool onsite =
            text.Contains("on-site", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("onsite", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("in-person", StringComparison.OrdinalIgnoreCase);

        // Conflicting indicators require further investigation.
        int indicators = (remote ? 1 : 0) +
                         (hybrid ? 1 : 0) +
                         (onsite ? 1 : 0);

        if (indicators > 1)
            return "Unclear";

        if (remote)
            return "Remote";

        if (hybrid)
            return "Hybrid";

        if (onsite)
            return "On-site";

        return "Unknown";
    }
}
