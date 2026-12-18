# Architecture

## Solution layout
```
LinkPeek.sln
src/
  LinkPeek.Core/       net10.0   pure logic, no Windows APIs, fully unit-tested
    Urls/              UrlValidator, TrackingParamStripper
    Routing/           RoutingRule, RuleMatcher
    Blocking/          IFilterEngine, SimpleFilterEngine, CosmeticRules
    Settings/          AppSettings, ISettingsStore (JSON)
  LinkPeek.Platform/   net10.0-windows   Windows-specific, thin
    Registration/      DefaultBrowserRegistrar (registry), SettingsPageLauncher
    Browsers/          InstalledBrowserDiscovery, MainBrowserLauncher
    Ipc/               SingleInstanceGuard (mutex), UrlPipeServer/UrlPipeClient
    Tray/              TrayIconHost (NotifyIcon)
  LinkPeek.App/        net10.0-windows   WPF + WebView2 UI
    App.xaml(.cs)      startup, single-instance, tray, routing pipeline
    Peek/              PeekWindow, PeekViewModel, WebViewSession (owns env + controller + temp folder)
    Settings/          SettingsWindow
    Resources/         icons, embedded scripts (reader mode, cosmetic CSS)
tests/
  LinkPeek.Core.Tests/
docs/ .agents/ AGENTS.md
```
Keep Core free of Windows and UI dependencies so it stays testable. Platform code sits behind interfaces defined in Core where the App needs to fake them.

## Process model
- `LinkPeek.exe` is both the tray daemon and the link handler.
- Start: try to take mutex `Local\LinkPeek.SingleInstance`.
  - Not first: connect to pipe `LinkPeek.Url.<user SID>`, send the URL (if any), exit immediately.
  - First: start tray, start pipe server, pre-warm one spare WebView session, then handle the command-line URL if present.
- Pipe: current-user-only ACL, message mode, small length-capped UTF-8 payload, validate with `UrlValidator` on the server side as well.

## URL handling pipeline
`incoming URL -> UrlValidator (http/https only, length cap) -> TrackingParamStripper -> RuleMatcher -> { OpenInMainBrowser | OpenInPeek }`
- OpenInMainBrowser: `MainBrowserLauncher` starts the configured browser exe with `ArgumentList`, `UseShellExecute=false`.
- OpenInPeek: take the spare pre-warmed `WebViewSession` (or create one), show `PeekWindow`, navigate, then spin up a fresh spare in the background.

## WebViewSession (heart of the app)
One session = one window's worth of browsing.
- Creates a unique temp folder: `%LOCALAPPDATA%\LinkPeek\sessions\<guid>`.
- Creates a `CoreWebView2Environment` pointing at that folder (consider `IsCustomCrashReportingEnabled` so crash dumps stay local: VERIFY).
- Creates the controller/WPF control with InPrivate enabled (VERIFY the exact route for the WPF `WebView2` control, e.g. creation properties vs controller options).
- Applies settings: autofill and password autosave off, SmartScreen per setting, DevTools per setting, default context menus per design, permission handler deny-by-default, `NewWindowRequested` handled (navigate in the same view), download handler per decision Q2.
- Registers the request filter and blocking handler; injects cosmetic CSS.
- Dispose order on close: detach handlers -> close/dispose controller -> dispose environment -> wait for the browser process to exit (`BrowserProcessExited`, VERIFY) -> delete the temp folder with retry/backoff. If deletion fails, leave it for the startup sweep.
- Startup sweep: delete any leftover folders under `...\LinkPeek\sessions\` that no running instance owns.
- As a belt-and-braces step, call `Profile.ClearBrowsingDataAsync` before disposing (VERIFY availability).

## Blocking (M3)
- `IFilterEngine.ShouldBlock(requestUrl, documentUrl, resourceContext) -> bool`, allocation-light, no regex per request on the hot path.
- WebView2 raises `WebResourceRequested` on the UI thread; the engine must be microseconds-fast. Measure on heavy pages.
- Block by returning an empty response (e.g. 204/403) via the environment's response factory (VERIFY signature).
- Only register the filters you need (avoid `*` with all contexts if a narrower set works; measure).
- Blocked-count is kept in memory per session only and shown in the toolbar badge.
- M6: adblock-rust cdylib + P/Invoke behind the same interface (blocking + cosmetic filters + scriptlets only if legally and technically sound).

## Settings (`%LOCALAPPDATA%\LinkPeek\settings.json`)
Main browser path, routing rules, blocking on/off, SmartScreen on/off, DevTools on/off, theme override, window size. No URLs, no history. Load defensively (corrupt file -> defaults, never crash).

## Default-browser registration (M2)
- Per-user (HKCU) registration: ProgId (e.g. `LinkPeekURL`) with `shell\open\command` = `"<exe>" "%1"`; `Software\Clients\StartMenuInternet\LinkPeek\Capabilities` with `URLAssociations` for `http` and `https`; `Software\RegisteredApplications` entry pointing at the Capabilities key.
- After registering, open `ms-settings:defaultapps` and tell the user to pick LinkPeek. Do not attempt to forge the UserChoice hash. Do not write to UserChoice.
- Provide Unregister that removes exactly what Register added. Make the registrar testable by abstracting the registry behind an interface.
- Test checklist is manual: register, set as default in Settings, click a link in another app, confirm launch; unregister, confirm cleanup.

## Peek window UX notes
- Compact window near the cursor (monitor under the cursor, clamped to the work area). Resizable. Keyboard first.
- Keys: Esc close (see Q3), Ctrl+Shift+O promote, Ctrl+L edit URL, Alt+Left/Right back/forward, F5 reload, F12 DevTools, Ctrl+Shift+R reader mode.
- Show the window immediately (spinner) while WebView2 initialises on a cold start.
- If the WebView2 runtime is missing (`GetAvailableBrowserVersionString` throws, VERIFY): show a clear message with the official download link and offer to open the URL in the main browser instead.
- On `ProcessFailed` for the browser process: offer reload or open in main browser; never lose the URL silently.

## WebView2 API map (all names VERIFY against the installed SDK)
| Need | API |
|---|---|
| Missing runtime check | `CoreWebView2Environment.GetAvailableBrowserVersionString` |
| InPrivate | `CoreWebView2ControllerOptions.IsInPrivateModeEnabled`; WPF control: creation properties |
| SmartScreen | `CoreWebView2Settings.IsReputationCheckingRequired` |
| Autofill / passwords | `Settings.IsGeneralAutofillEnabled`, `Settings.IsPasswordAutosaveEnabled` |
| Request interception | `AddWebResourceRequestedFilter` + `WebResourceRequested` |
| Script injection | `AddScriptToExecuteOnDocumentCreatedAsync` |
| New windows | `NewWindowRequested` (set Handled, navigate current view) |
| Downloads | `DownloadStarting` |
| Permissions | `PermissionRequested` |
| DevTools | `Settings.AreDevToolsEnabled`, `OpenDevToolsWindow` |
| Crash handling | `ProcessFailed`; `CoreWebView2EnvironmentOptions.IsCustomCrashReportingEnabled` |
| Wipe | `Profile.ClearBrowsingDataAsync` (extra safety) |
