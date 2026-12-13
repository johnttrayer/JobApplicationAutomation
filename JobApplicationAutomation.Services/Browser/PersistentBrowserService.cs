
using Microsoft.Playwright;

namespace JobApplicationAutomation.Services.Browser;

public sealed class PersistentBrowserService : IAsyncDisposable
{
    private readonly SemaphoreSlim _initializationLock = new(1, 1);

    private IPlaywright? _playwright;
    private IBrowserContext? _browserContext;

    private readonly string _profileDirectory =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "JobApplicationAutomation",
            "Playwright",
            "IndeedProfile");

    public string ProfileDirectory => _profileDirectory;

    /// <summary>
    /// Opens Indeed in a persistent Chromium browser.
    /// The user can sign in manually if necessary.
    /// </summary>
    public async Task OpenIndeedAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await GetBrowserContextAsync();

        var page = await context.NewPageAsync();

        await page.GotoAsync(
            "https://www.indeed.com/",
            new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 60000
            });

        // Leave the browser open for manual sign-in.
    }

    /// <summary>
    /// Retrieves rendered HTML from an Indeed job posting.
    /// </summary>
    public async Task<(string Html, string FinalUrl)>
        GetIndeedPostingHtmlAsync(
            string postingUrl,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!Uri.TryCreate(
                postingUrl,
                UriKind.Absolute,
                out var uri))
        {
            throw new ArgumentException(
                "The job posting URL is invalid.",
                nameof(postingUrl));
        }

        if (uri.Scheme != Uri.UriSchemeHttp &&
            uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException(
                "Only HTTP and HTTPS URLs are permitted.",
                nameof(postingUrl));
        }

        // Initially restrict browser navigation to Indeed.
        // This prevents arbitrary URLs from being opened
        // through the automated browser.
        if (!uri.Host.Equals(
                "indeed.com",
                StringComparison.OrdinalIgnoreCase) &&
            !uri.Host.EndsWith(
                ".indeed.com",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Browser research currently supports Indeed URLs only.",
                nameof(postingUrl));
        }

        var context = await GetBrowserContextAsync();

        var page = await context.NewPageAsync();

        try
        {
            await page.GotoAsync(
                uri.ToString(),
                new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 60000
                });

            // Allow dynamically rendered content to settle.
            await page.WaitForTimeoutAsync(1500);

            var html = await page.ContentAsync();

            return (html, page.Url);
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    private async Task<IBrowserContext> GetBrowserContextAsync()
    {
        await _initializationLock.WaitAsync();

        try
        {
            if (_browserContext != null)
                return _browserContext;

            Directory.CreateDirectory(_profileDirectory);

            _playwright = await Playwright.CreateAsync();

            _browserContext =
                await _playwright.Chromium.LaunchPersistentContextAsync(
                    _profileDirectory,
                    new BrowserTypeLaunchPersistentContextOptions
                    {
                        Headless = false,
                        Args = new[]
                        {
                            "--start-maximized"
                        }
                    });

            return _browserContext;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_browserContext != null)
        {
            await _browserContext.CloseAsync();
            _browserContext = null;
        }

        _playwright?.Dispose();
        _playwright = null;

        _initializationLock.Dispose();
    }
}
