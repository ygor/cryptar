using Microsoft.Playwright;
using Xunit;

namespace Cryptar.Frontend.Tests.Integration;

/// <summary>
/// Base class for Playwright UI tests.
/// Handles browser lifecycle and provides common utilities.
/// </summary>
public abstract class PlaywrightTestBase : IAsyncLifetime
{
    protected IPlaywright? Playwright { get; private set; }
    protected IBrowser? Browser { get; private set; }
    protected IBrowserContext? Context { get; private set; }
    protected IPage? Page { get; private set; }

    /// <summary>
    /// Backend URL for API calls and health checks.
    /// Set via CRYPTAR_BACKEND_URL environment variable or defaults to localhost:5000.
    /// </summary>
    protected string BackendUrl => 
        Environment.GetEnvironmentVariable("CRYPTAR_BACKEND_URL") ?? "http://localhost:5000";

    /// <summary>
    /// Frontend URL for UI tests.
    /// Set via CRYPTAR_FRONTEND_URL environment variable or defaults to localhost:5001.
    /// </summary>
    protected string FrontendUrl => 
        Environment.GetEnvironmentVariable("CRYPTAR_FRONTEND_URL") ?? "http://localhost:5001";

    /// <summary>
    /// Whether tests should run in headless mode.
    /// Set CRYPTAR_UI_TESTS_HEADLESS=false to see the browser.
    /// </summary>
    protected bool Headless =>
        Environment.GetEnvironmentVariable("CRYPTAR_UI_TESTS_HEADLESS")?.ToLower() != "false";

    public async Task InitializeAsync()
    {
        try
        {
            // Install Playwright
            Playwright = await Microsoft.Playwright.Playwright.CreateAsync();

            // Launch browser (Chromium for speed, can use Firefox/WebKit too)
            Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = Headless,
                SlowMo = Headless ? 0 : 50, // Slow down slightly for visual debugging
                Args = new[] { "--no-sandbox", "--disable-setuid-sandbox" } // Improve stability
            });

            // Create browser context (isolated session)
            Context = await Browser.NewContextAsync(new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = 1920, Height = 1080 },
                Locale = "en-US",
                TimezoneId = "Europe/Brussels",
                IgnoreHTTPSErrors = true // Ignore SSL errors in dev
            });

            // Create page
            Page = await Context.NewPageAsync();

            // Listen for console messages (helpful for debugging)
            Page.Console += (_, msg) => Console.WriteLine($"[Browser Console] {msg.Type}: {msg.Text}");

            // Listen for page errors
            Page.PageError += (_, error) => Console.WriteLine($"[Browser Error] {error}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Playwright Init Error] {ex.Message}");
            Console.WriteLine($"[Stack Trace] {ex.StackTrace}");
            
            // Cleanup on error
            if (Page != null) await Page.CloseAsync().ConfigureAwait(false);
            if (Context != null) await Context.CloseAsync().ConfigureAwait(false);
            if (Browser != null) await Browser.CloseAsync().ConfigureAwait(false);
            Playwright?.Dispose();
            
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (Page != null) await Page.CloseAsync().ConfigureAwait(false);
        }
        catch { /* Ignore cleanup errors */ }

        try
        {
            if (Context != null) await Context.CloseAsync().ConfigureAwait(false);
        }
        catch { /* Ignore cleanup errors */ }

        try
        {
            if (Browser != null) await Browser.CloseAsync().ConfigureAwait(false);
        }
        catch { /* Ignore cleanup errors */ }

        try
        {
            Playwright?.Dispose();
        }
        catch { /* Ignore cleanup errors */ }
    }

    /// <summary>
    /// Navigate to the main application page.
    /// </summary>
    protected async Task NavigateToAppAsync()
    {
        if (Page == null) throw new InvalidOperationException("Page not initialized");
        await Page.GotoAsync(FrontendUrl, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
    }

    /// <summary>
    /// Wait for SignalR connection to be established.
    /// Looks for connection status indicators in the UI.
    /// </summary>
    protected async Task WaitForSignalRConnectionAsync(int timeoutMs = 5000)
    {
        if (Page == null) throw new InvalidOperationException("Page not initialized");
        
        // Wait for at least one exchange to show "Connected" status
        var locator = Page.Locator("text=/Connected|Reconnecting/i").First;
        await locator.WaitForAsync(new LocatorWaitForOptions { Timeout = timeoutMs });
    }

    /// <summary>
    /// Take a screenshot for debugging (saved to test output).
    /// </summary>
    protected async Task<byte[]> TakeScreenshotAsync(string name)
    {
        if (Page == null) throw new InvalidOperationException("Page not initialized");
        
        var path = Path.Combine("screenshots", $"{name}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.png");
        Directory.CreateDirectory("screenshots");
        
        await Page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
        Console.WriteLine($"Screenshot saved: {path}");
        
        return await File.ReadAllBytesAsync(path);
    }
}

