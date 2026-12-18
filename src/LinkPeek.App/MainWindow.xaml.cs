using System.ComponentModel;
using System.IO;
using System.Windows;
using LinkPeek.Core.Sessions;
using LinkPeek.Core.Urls;
using Microsoft.Web.WebView2.Core;

namespace LinkPeek.App;

/// <summary>
/// Minimal M0 peek window hosting an InPrivate WebView2 session.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly string? _rawInitialUrl;
    private string? _sessionFolder;
    private CoreWebView2Environment? _environment;
    private TaskCompletionSource? _browserExitedTcs;
    private bool _isClosingCompleted;
    private bool _isCleaningUp;

    /// <summary>
    /// Initializes a new instance of <see cref="MainWindow"/>.
    /// </summary>
    /// <param name="initialUrl">Optional command-line URL to load.</param>
    public MainWindow(string? initialUrl)
    {
        _rawInitialUrl = initialUrl;
        InitializeComponent();

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            string version = CoreWebView2Environment.GetAvailableBrowserVersionString();
            if (string.IsNullOrWhiteSpace(version))
            {
                ShowStatus("Microsoft Edge WebView2 Runtime was not found on this PC.");
                return;
            }
        }
        catch (WebView2RuntimeNotFoundException)
        {
            ShowStatus("Microsoft Edge WebView2 Runtime is not installed. Please install the WebView2 Evergreen Runtime from Microsoft to view links.");
            return;
        }

        try
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _sessionFolder = SessionPathBuilder.CreateSessionFolderPath(localAppData);
            Directory.CreateDirectory(_sessionFolder);

            CoreWebView2EnvironmentOptions envOptions = new()
            {
                IsCustomCrashReportingEnabled = true
            };

            _environment = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: _sessionFolder,
                options: envOptions);

            _browserExitedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _environment.BrowserProcessExited += Environment_BrowserProcessExited;

            CoreWebView2ControllerOptions controllerOptions = _environment.CreateCoreWebView2ControllerOptions();
            controllerOptions.IsInPrivateModeEnabled = true;

            BrowserView.CoreWebView2InitializationCompleted += BrowserView_CoreWebView2InitializationCompleted;
            await BrowserView.EnsureCoreWebView2Async(_environment, controllerOptions);

            if (BrowserView.CoreWebView2 is null)
            {
                ShowStatus("Unable to start the private browser view.");
                return;
            }

            CoreWebView2Settings settings = BrowserView.CoreWebView2.Settings;
            settings.IsGeneralAutofillEnabled = false;
            settings.IsPasswordAutosaveEnabled = false;
            settings.IsReputationCheckingRequired = false;
            settings.AreDevToolsEnabled = true;

            if (UrlValidator.TryValidate(_rawInitialUrl, out Uri? targetUri) && targetUri is not null)
            {
                BrowserView.CoreWebView2.Navigate(targetUri.AbsoluteUri);
            }
            else if (string.IsNullOrWhiteSpace(_rawInitialUrl))
            {
                BrowserView.CoreWebView2.NavigateToString("""
                    <!doctype html>
                    <html>
                    <head>
                      <meta charset="utf-8">
                      <meta name="color-scheme" content="light dark">
                      <style>
                        body { font-family: system-ui, sans-serif; margin: 48px; line-height: 1.5; }
                        code { padding: 2px 6px; border-radius: 4px; background: rgba(128,128,128,0.2); }
                      </style>
                    </head>
                    <body>
                      <h2>LinkPeek (M0) — InPrivate Ready</h2>
                      <p>No URL was passed on the command line.</p>
                      <p>Run from a terminal with a link, for example:<br>
                      <code>.\LinkPeek.exe https://example.com</code></p>
                      <p>Or click here to test WebView2 navigation: <a href="https://example.com">https://example.com</a></p>
                    </body>
                    </html>
                    """);
            }
            else
            {
                ShowStatus("The provided link is not a valid HTTP or HTTPS address.");
            }
        }
        catch (Exception)
        {
            ShowStatus("Unable to initialize the private browser view.");
        }
    }

    private void BrowserView_CoreWebView2InitializationCompleted(object? sender, CoreWebView2InitializationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            ShowStatus("The private browser view failed to initialize.");
        }
    }

    private void Environment_BrowserProcessExited(object? sender, CoreWebView2BrowserProcessExitedEventArgs e)
    {
        _browserExitedTcs?.TrySetResult();
    }

    private async void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_isClosingCompleted)
        {
            return;
        }

        e.Cancel = true;

        if (_isCleaningUp)
        {
            return;
        }

        _isCleaningUp = true;
        await CleanupSessionAsync();
        _isClosingCompleted = true;
        Close();
    }

    private async Task CleanupSessionAsync()
    {
        BrowserView.CoreWebView2InitializationCompleted -= BrowserView_CoreWebView2InitializationCompleted;
        BrowserView.Dispose();

        if (_browserExitedTcs is not null)
        {
            Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(5));
            await Task.WhenAny(_browserExitedTcs.Task, timeoutTask);
        }

        if (_environment is not null)
        {
            _environment.BrowserProcessExited -= Environment_BrowserProcessExited;
            _environment = null;
        }

        string? folderToDelete = _sessionFolder;
        _sessionFolder = null;

        if (!string.IsNullOrWhiteSpace(folderToDelete))
        {
            await Task.Run(() => DeleteDirectoryWithRetry(folderToDelete));
        }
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

    private void ShowStatus(string message)
    {
        StatusMessageText.Text = message;
        StatusOverlay.Visibility = Visibility.Visible;
    }
}
