using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using LinkPeek.Core.Placement;
using LinkPeek.Core.Settings;
using LinkPeek.Core.Urls;
using LinkPeek.Platform.Windowing;
using Microsoft.Web.WebView2.Core;

namespace LinkPeek.App.Peek;

/// <summary>
/// Compact InPrivate peek window with toolbar, keyboard shortcuts, and wipe-on-close session management.
/// </summary>
public sealed partial class PeekWindow : Window
{
    private readonly PeekViewModel _vm = new();
    private readonly Uri? _initialUri;
    private readonly AppSettings _settings;
    private readonly Func<Task<WebViewSession>> _acquireSessionAsync;
    private readonly Func<Uri, bool> _promoteToMainBrowser;
    private readonly Action<int, int>? _onSizeChangedSave;

    private WebViewSession? _session;
    private Uri? _currentUri;
    private bool _isFullscreen;
    private bool _isClosingCompleted;
    private bool _isCleaningUp;

    public PeekWindow(
        Uri? initialUri,
        AppSettings settings,
        Func<Task<WebViewSession>> acquireSessionAsync,
        Func<Uri, bool> promoteToMainBrowser,
        Action<int, int>? onSizeChangedSave = null)
    {
        _initialUri = initialUri;
        _currentUri = initialUri;
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _acquireSessionAsync = acquireSessionAsync ?? throw new ArgumentNullException(nameof(acquireSessionAsync));
        _promoteToMainBrowser = promoteToMainBrowser ?? throw new ArgumentNullException(nameof(promoteToMainBrowser));
        _onSizeChangedSave = onSizeChangedSave;

        InitializeComponent();
        DataContext = _vm;

        if (_initialUri is not null)
        {
            _vm.UrlText = _initialUri.AbsoluteUri;
        }

        ApplyNearCursorPlacement();

        Loaded += PeekWindow_Loaded;
        Closing += PeekWindow_Closing;
    }

    private void ApplyNearCursorPlacement()
    {
        (double cursorX, double cursorY, RectD workArea) = MonitorHelper.GetCursorAndWorkAreaDips();
        RectD bounds = WindowPlacementCalculator.ComputeNearCursor(
            cursorX,
            cursorY,
            _settings.WindowWidth,
            _settings.WindowHeight,
            workArea);

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;
    }

    private async void PeekWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            string version = CoreWebView2Environment.GetAvailableBrowserVersionString();
            if (string.IsNullOrWhiteSpace(version))
            {
                ShowError("Microsoft Edge WebView2 Runtime was not found on this PC.");
                return;
            }
        }
        catch (WebView2RuntimeNotFoundException)
        {
            ShowError("Microsoft Edge WebView2 Runtime is not installed. Please install the WebView2 Evergreen Runtime from Microsoft, or open this link in your main browser.");
            return;
        }

        try
        {
            _session = await _acquireSessionAsync();
            _session.DownloadBlocked += Session_DownloadBlocked;
            _session.BrowserProcessFailed += Session_BrowserProcessFailed;

            await _session.AttachAsync(BrowserView, _settings);

            CoreWebView2? core = BrowserView.CoreWebView2;
            if (core is null)
            {
                ShowError("Unable to initialize the private browser view.");
                return;
            }

            core.NavigationStarting += Core_NavigationStarting;
            core.NavigationCompleted += Core_NavigationCompleted;
            core.DocumentTitleChanged += Core_DocumentTitleChanged;
            core.HistoryChanged += Core_HistoryChanged;
            core.ContainsFullScreenElementChanged += Core_ContainsFullScreenElementChanged;

            if (_initialUri is not null)
            {
                core.Navigate(_initialUri.AbsoluteUri);
            }
            else
            {
                _vm.IsLoading = false;
                core.NavigateToString("""
                    <!doctype html>
                    <html>
                    <head>
                      <meta charset="utf-8">
                      <meta name="color-scheme" content="light dark">
                      <style>
                        body { font-family: system-ui, sans-serif; margin: 40px; line-height: 1.5; }
                        code { padding: 2px 6px; border-radius: 4px; background: rgba(128,128,128,0.2); }
                      </style>
                    </head>
                    <body>
                      <h2>LinkPeek — InPrivate Ready</h2>
                      <p>No URL was passed. Enter an HTTP/HTTPS address above (<code>Ctrl+L</code>) or click a test link:</p>
                      <p><a href="https://example.com">https://example.com</a></p>
                    </body>
                    </html>
                    """);
            }
        }
        catch (Exception)
        {
            ShowError("Unable to initialize the private browser view.");
        }
    }

    private void Core_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        _vm.IsLoading = true;
        _vm.ShowProcessRecovery = false;
        if (UrlValidator.TryValidate(e.Uri, out Uri? parsed) && parsed is not null)
        {
            _currentUri = parsed;
            if (!UrlTextBox.IsKeyboardFocusWithin)
            {
                _vm.UrlText = parsed.AbsoluteUri;
            }
        }
    }

    private void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        _vm.IsLoading = false;
    }

    private void Core_DocumentTitleChanged(object? sender, object e)
    {
        string? title = BrowserView.CoreWebView2?.DocumentTitle;
        _vm.WindowTitle = string.IsNullOrWhiteSpace(title) ? "LinkPeek" : $"{title} — LinkPeek";
    }

    private void Core_HistoryChanged(object? sender, object e)
    {
        if (BrowserView.CoreWebView2 is { } core)
        {
            _vm.CanGoBack = core.CanGoBack;
            _vm.CanGoForward = core.CanGoForward;
        }
    }

    private void Core_ContainsFullScreenElementChanged(object? sender, object e)
    {
        if (BrowserView.CoreWebView2 is { } core)
        {
            _isFullscreen = core.ContainsFullScreenElement;
            WindowStyle = _isFullscreen ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            WindowState = _isFullscreen ? WindowState.Maximized : WindowState.Normal;
        }
    }

    private void Session_DownloadBlocked(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() => _vm.ShowDownloadBanner = true);
    }

    private void Session_BrowserProcessFailed(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            _vm.IsLoading = false;
            _vm.ShowProcessRecovery = true;
        });
    }

    private void PeekWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.W && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            Close();
            return;
        }

        if (e.Key == Key.O && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            e.Handled = true;
            PromoteCurrentUrl();
            return;
        }

        if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            UrlTextBox.Focus();
            UrlTextBox.SelectAll();
            return;
        }

        if (e.Key == Key.F5 && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            BrowserView.CoreWebView2?.Reload();
            return;
        }

        if (e.Key == Key.F12 && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            if (_settings.DevToolsEnabled)
            {
                BrowserView.CoreWebView2?.OpenDevToolsWindow();
            }

            return;
        }

        if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            e.Handled = true;
            if (BrowserView.CoreWebView2?.CanGoBack == true)
            {
                BrowserView.CoreWebView2.GoBack();
            }

            return;
        }

        if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            e.Handled = true;
            if (BrowserView.CoreWebView2?.CanGoForward == true)
            {
                BrowserView.CoreWebView2.GoForward();
            }

            return;
        }

        // D17: Esc only exits fullscreen or unfocuses URL box; never closes the window.
        if (e.Key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None)
        {
            if (_isFullscreen)
            {
                e.Handled = true;
                BrowserView.CoreWebView2?.ExecuteScriptAsync("document.exitFullscreen().catch(() => {});");
                return;
            }

            if (UrlTextBox.IsKeyboardFocusWithin)
            {
                e.Handled = true;
                _vm.UrlText = _currentUri?.AbsoluteUri ?? string.Empty;
                BrowserView.Focus();
            }
        }
    }

    private void UrlTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            if (UrlValidator.TryValidate(_vm.UrlText, out Uri? target) && target is not null)
            {
                Uri cleaned = TrackingParamStripper.Strip(target);
                _currentUri = cleaned;
                _vm.UrlText = cleaned.AbsoluteUri;
                BrowserView.CoreWebView2?.Navigate(cleaned.AbsoluteUri);
                BrowserView.Focus();
            }
        }
    }

    private void UrlTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_currentUri is not null)
        {
            _vm.UrlText = _currentUri.AbsoluteUri;
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (BrowserView.CoreWebView2?.CanGoBack == true)
        {
            BrowserView.CoreWebView2.GoBack();
        }
    }

    private void ForwardButton_Click(object sender, RoutedEventArgs e)
    {
        if (BrowserView.CoreWebView2?.CanGoForward == true)
        {
            BrowserView.CoreWebView2.GoForward();
        }
    }

    private void ReloadButton_Click(object sender, RoutedEventArgs e)
    {
        _vm.ShowProcessRecovery = false;
        BrowserView.CoreWebView2?.Reload();
    }

    private void PromoteButton_Click(object sender, RoutedEventArgs e) => PromoteCurrentUrl();

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void DismissDownloadBanner_Click(object sender, RoutedEventArgs e) => _vm.ShowDownloadBanner = false;

    private void PromoteCurrentUrl()
    {
        Uri? target = _currentUri;
        if (target is null && UrlValidator.TryValidate(_vm.UrlText, out Uri? parsed))
        {
            target = parsed;
        }

        if (target is null)
        {
            return;
        }

        if (_promoteToMainBrowser(target))
        {
            Close();
        }
        else
        {
            MessageBox.Show(
                this,
                "No main browser is configured or available. Configure a browser or check installed browsers.",
                "LinkPeek",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private void ShowError(string message)
    {
        _vm.IsLoading = false;
        _vm.HasError = true;
        _vm.ErrorMessage = message;
    }

    private async void PeekWindow_Closing(object? sender, CancelEventArgs e)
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

        if (_settings.RememberWindowSize && WindowState == WindowState.Normal)
        {
            _onSizeChangedSave?.Invoke((int)Math.Round(Width), (int)Math.Round(Height));
        }

        if (BrowserView.CoreWebView2 is { } core)
        {
            core.NavigationStarting -= Core_NavigationStarting;
            core.NavigationCompleted -= Core_NavigationCompleted;
            core.DocumentTitleChanged -= Core_DocumentTitleChanged;
            core.HistoryChanged -= Core_HistoryChanged;
            core.ContainsFullScreenElementChanged -= Core_ContainsFullScreenElementChanged;
        }

        if (_session is not null)
        {
            _session.DownloadBlocked -= Session_DownloadBlocked;
            _session.BrowserProcessFailed -= Session_BrowserProcessFailed;
            await _session.DisposeAsync();
            _session = null;
        }

        _isClosingCompleted = true;
        Close();
    }
}
