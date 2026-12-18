using System.Windows;
using LinkPeek.App.Peek;
using LinkPeek.Core.Browsers;
using LinkPeek.Core.Registration;
using LinkPeek.Core.Routing;
using LinkPeek.Core.Settings;
using LinkPeek.Core.Urls;
using LinkPeek.Platform.Browsers;
using LinkPeek.Platform.Ipc;
using LinkPeek.Platform.Registration;
using LinkPeek.Platform.Tray;

namespace LinkPeek.App;

/// <summary>
/// Application entry point, single-instance coordinator, tray host, and URL routing pipeline.
/// </summary>
public partial class App : Application
{
    private SingleInstanceGuard? _singleInstance;
    private UrlPipeServer? _pipeServer;
    private TrayIconHost? _trayIcon;
    private JsonSettingsStore? _settingsStore;
    private AppSettings _settings = AppSettings.Default;
    private DefaultBrowserRegistrar? _registrar;
    private string _localAppData = string.Empty;
    private Task<WebViewSession>? _spareSessionTask;

    /// <inheritdoc />
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new SingleInstanceGuard();
        if (!_singleInstance.IsPrimaryInstance)
        {
            if (e.Args.Length > 0)
            {
                await UrlPipeClient.TrySendUrlAsync(e.Args[0]);
            }

            _singleInstance.Dispose();
            _singleInstance = null;
            Shutdown();
            return;
        }

        _localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _settingsStore = new JsonSettingsStore(JsonSettingsStore.GetDefaultSettingsPath(_localAppData));
        _settings = await _settingsStore.LoadAsync();

        WebViewSession.SweepStaleSessions(_localAppData);
        _spareSessionTask = WebViewSession.CreatePrewarmedAsync(_localAppData);

        _registrar = new DefaultBrowserRegistrar(new WindowsRegistryStore());

        _pipeServer = new UrlPipeServer(uri => Dispatcher.Invoke(() => HandleIncomingUri(uri)));
        _pipeServer.Start();

        _trayIcon = new TrayIconHost(
            isRegistered: () => _registrar.IsRegistered(),
            onToggleRegistration: ToggleRegistration,
            onOpenDefaultApps: SettingsPageLauncher.OpenDefaultAppsSettings,
            onQuit: () => Shutdown());

        if (e.Args.Length > 0)
        {
            if (UrlValidator.TryValidate(e.Args[0], out Uri? uri) && uri is not null)
            {
                HandleIncomingUri(uri);
            }
        }
        else
        {
            OpenPeekWindow(initialUri: null);
        }
    }

    private void HandleIncomingUri(Uri validatedUri)
    {
        Uri cleaned = TrackingParamStripper.Strip(validatedUri);
        RoutingAction action = RuleMatcher.Match(cleaned, _settings.RoutingRules);

        if (action == RoutingAction.OpenInMainBrowser && TryPromoteToMainBrowser(cleaned))
        {
            return;
        }

        OpenPeekWindow(cleaned);
    }

    private void OpenPeekWindow(Uri? initialUri)
    {
        PeekWindow window = new(
            initialUri,
            _settings,
            AcquireSessionAsync,
            TryPromoteToMainBrowser,
            SaveWindowSize);

        window.Show();
        window.Activate();
    }

    private async Task<WebViewSession> AcquireSessionAsync()
    {
        Task<WebViewSession>? pending = _spareSessionTask;
        _spareSessionTask = WebViewSession.CreatePrewarmedAsync(_localAppData);

        if (pending is not null)
        {
            try
            {
                return await pending;
            }
            catch (Exception)
            {
            }
        }

        return await WebViewSession.CreatePrewarmedAsync(_localAppData);
    }

    private bool TryPromoteToMainBrowser(Uri uri)
    {
        string? targetExe = _settings.MainBrowserPath;
        if (string.IsNullOrWhiteSpace(targetExe))
        {
            IReadOnlyList<BrowserInfo> browsers = InstalledBrowserDiscovery.Discover();
            if (browsers.Count > 0)
            {
                targetExe = browsers[0].ExecutablePath;
            }
        }

        return !string.IsNullOrWhiteSpace(targetExe) && MainBrowserLauncher.TryLaunch(targetExe, uri);
    }

    private void SaveWindowSize(int width, int height)
    {
        if (_settingsStore is null)
        {
            return;
        }

        _settings = _settings with { WindowWidth = width, WindowHeight = height };
        AppSettings snapshot = _settings;
        _ = Task.Run(() => _settingsStore.SaveAsync(snapshot));
    }

    private void ToggleRegistration()
    {
        if (_registrar is null)
        {
            return;
        }

        if (_registrar.IsRegistered())
        {
            _registrar.Unregister();
            _trayIcon?.ShowBalloon("LinkPeek", "Unregistered from Windows default browser candidates.");
        }
        else if (!string.IsNullOrWhiteSpace(Environment.ProcessPath))
        {
            _registrar.Register(Environment.ProcessPath);
            _trayIcon?.ShowBalloon("LinkPeek", "Registered! Choose LinkPeek in Windows Default Apps.");
        }
    }

    /// <inheritdoc />
    protected override async void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _trayIcon = null;

        if (_pipeServer is not null)
        {
            await _pipeServer.DisposeAsync();
            _pipeServer = null;
        }

        if (_spareSessionTask is not null)
        {
            try
            {
                WebViewSession unused = await _spareSessionTask;
                await unused.DisposeAsync();
            }
            catch (Exception)
            {
            }

            _spareSessionTask = null;
        }

        _singleInstance?.Dispose();
        _singleInstance = null;

        base.OnExit(e);
    }
}
