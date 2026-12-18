using System.Collections.Concurrent;
using System.IO;
using LinkPeek.Core.Sessions;
using LinkPeek.Core.Settings;
using LinkPeek.Core.Urls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace LinkPeek.App.Peek;

/// <summary>
/// Owns a single InPrivate WebView2 environment, its unique temp user-data folder, and its wipe-on-close lifecycle.
/// </summary>
public sealed class WebViewSession : IAsyncDisposable
{
    private static readonly ConcurrentDictionary<string, byte> ActiveFolders = new(StringComparer.OrdinalIgnoreCase);

    private readonly TaskCompletionSource _browserExitedTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private CoreWebView2Environment? _environment;
    private WebView2? _webView;
    private bool _disposed;

    public string SessionFolder { get; }

    public event EventHandler? DownloadBlocked;
    public event EventHandler? BrowserProcessFailed;

    private WebViewSession(string sessionFolder)
    {
        SessionFolder = sessionFolder;
        ActiveFolders.TryAdd(sessionFolder, 0);
    }

    /// <summary>
    /// Creates and pre-warms a <see cref="WebViewSession"/> environment in its own temp folder.
    /// </summary>
    public static async Task<WebViewSession> CreatePrewarmedAsync(string localAppDataPath)
    {
        string folder = SessionPathBuilder.CreateSessionFolderPath(localAppDataPath);
        Directory.CreateDirectory(folder);

        WebViewSession session = new(folder);
        CoreWebView2EnvironmentOptions envOptions = new()
        {
            IsCustomCrashReportingEnabled = true
        };

        CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: folder,
            options: envOptions);

        env.BrowserProcessExited += session.OnBrowserProcessExited;
        session._environment = env;
        return session;
    }

    /// <summary>
    /// Deletes any leftover session folders under <c>LinkPeek\sessions</c> that are not currently active.
    /// </summary>
    public static void SweepStaleSessions(string localAppDataPath)
    {
        string root = SessionPathBuilder.GetSessionsRoot(localAppDataPath);
        if (!Directory.Exists(root))
        {
            return;
        }

        foreach (string dir in Directory.EnumerateDirectories(root))
        {
            if (ActiveFolders.ContainsKey(dir))
            {
                continue;
            }

            try
            {
                Directory.Delete(dir, recursive: true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// Attaches this session's pre-warmed environment to <paramref name="webView"/> with InPrivate enabled.
    /// </summary>
    public async Task AttachAsync(WebView2 webView, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(webView);
        ArgumentNullException.ThrowIfNull(settings);

        if (_environment is null)
        {
            throw new InvalidOperationException("WebView2 environment has not been initialized.");
        }

        _webView = webView;

        CoreWebView2ControllerOptions controllerOptions = _environment.CreateCoreWebView2ControllerOptions();
        controllerOptions.IsInPrivateModeEnabled = true;

        await webView.EnsureCoreWebView2Async(_environment, controllerOptions);

        CoreWebView2 core = webView.CoreWebView2
            ?? throw new InvalidOperationException("CoreWebView2 was null after initialization.");

        CoreWebView2Settings webSettings = core.Settings;
        webSettings.IsGeneralAutofillEnabled = false;
        webSettings.IsPasswordAutosaveEnabled = false;
        webSettings.IsReputationCheckingRequired = settings.SmartScreenEnabled;
        webSettings.AreDevToolsEnabled = settings.DevToolsEnabled;

        core.PermissionRequested += OnPermissionRequested;
        core.NewWindowRequested += OnNewWindowRequested;
        core.DownloadStarting += OnDownloadStarting;
        core.ProcessFailed += OnProcessFailed;
    }

    private void OnPermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        e.State = CoreWebView2PermissionState.Deny;
        e.Handled = true;
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (_webView?.CoreWebView2 is { } core &&
            UrlValidator.TryValidate(e.Uri, out Uri? target) &&
            target is not null)
        {
            core.Navigate(target.AbsoluteUri);
        }
    }

    private void OnDownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        e.Cancel = true;
        e.Handled = true;
        DownloadBlocked?.Invoke(this, EventArgs.Empty);
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        BrowserProcessFailed?.Invoke(this, EventArgs.Empty);
    }

    private void OnBrowserProcessExited(object? sender, CoreWebView2BrowserProcessExitedEventArgs e)
    {
        _browserExitedTcs.TrySetResult();
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_webView?.CoreWebView2 is { } core)
        {
            core.PermissionRequested -= OnPermissionRequested;
            core.NewWindowRequested -= OnNewWindowRequested;
            core.DownloadStarting -= OnDownloadStarting;
            core.ProcessFailed -= OnProcessFailed;

            try
            {
                Task clearTask = core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllProfile);
                await Task.WhenAny(clearTask, Task.Delay(TimeSpan.FromSeconds(1)));
            }
            catch (Exception)
            {
            }
        }

        bool hadWebView = _webView is not null;
        _webView?.Dispose();
        _webView = null;

        if (hadWebView)
        {
            await Task.WhenAny(_browserExitedTcs.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        }

        if (_environment is not null)
        {
            _environment.BrowserProcessExited -= OnBrowserProcessExited;
            _environment = null;
        }

        ActiveFolders.TryRemove(SessionFolder, out _);

        await Task.Run(() => DeleteDirectoryWithRetry(SessionFolder));
    }

    private static void DeleteDirectoryWithRetry(string path)
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }

                return;
            }
            catch (IOException) when (attempt < 4)
            {
                Thread.Sleep(150 * (attempt + 1));
            }
            catch (UnauthorizedAccessException) when (attempt < 4)
            {
                Thread.Sleep(150 * (attempt + 1));
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }
    }
}
