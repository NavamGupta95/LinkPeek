# Progress log (living handoff document)

Rules: read this FIRST every session; update it LAST every session. Keep it short and current. Newest entry on top of the session log.

## Current status
- Current milestone: M2 implemented (awaiting manual desktop verification; build + 71 unit tests passing)
- Open questions blocking work: Q5 (for M3 blocking), Q6 (for M5 reader mode), Q1/Q4/Q8 (for M6).
- Last known good build: `dotnet build -warnaserror` (0 warnings, 0 errors) and `dotnet test --no-build` (71/71 passed) on .NET SDK 10.0.405.

## Next action (exact)
1. User runs the M2 manual smoke-test checklist (tray, single-instance pipe, near-cursor clamping, `Ctrl+W`, `Ctrl+L` + `Esc`, download prompt, `Ctrl+Shift+O` promote, register/unregister default browser).
2. Start M3 (`ARCHITECTURE.md` numbering): `IFilterEngine` + `SimpleFilterEngine`, `WebResourceRequested` interception, cosmetic CSS injection, blocked-count badge, and heavy-page benchmarks.

## Measurements (fill in as you go)
- Published exe size (self-contained, single-file, ReadyToRun): ?
- Cold open time (first link, no running instance): ?
- Warm open time (pre-warmed spare): ?
- Memory per peek window (private working set incl. WebView2 processes): ?

## Dependencies added (with reason)
- `Microsoft.Web.WebView2` (`1.0.4402.50`, `LinkPeek.App`): the WebView2 engine host API.
- `Microsoft.NET.Test.Sdk` (`18.13.0`), `xunit` (`2.9.3`), `xunit.runner.visualstudio` (`4.0.2`) (`LinkPeek.Core.Tests`): pure-logic unit testing.

## Session log
- **2026-12-18 (M2):**
  - Pushed initial repo to GitHub (`https://github.com/NavamGupta95/LinkPeek`) on `main`.
  - Recorded D16–D18 in `docs/DECISIONS.md` (Q2 download prompt, Q3 `Ctrl+W` close / `Esc` only exits fullscreen or unfocuses URL bar, Q7 `900×650` near-cursor clamped to monitor work area).
  - Core: removed `CloseOnEscape`, added `WindowPlacementCalculator`, `BrowserInfo`, `IRegistryStore`, `DefaultBrowserRegistrar` + unit tests (`71/71` passing).
  - Platform: added `WindowsRegistryStore`, `SettingsPageLauncher`, `InstalledBrowserDiscovery`, `MainBrowserLauncher`, `SingleInstanceGuard`, `UrlPipeServer`/`UrlPipeClient` (current-user-only ACL), `TrayIconHost` (`NotifyIcon`), and `MonitorHelper`.
  - App: added `WebViewSession` (pre-warmed spare, stale-session sweep, deny-by-default permissions, `NewWindowRequested`, `DownloadStarting` cancel+prompt, `ProcessFailed` recovery, `ClearBrowsingDataAsync` + `BrowserProcessExited` + folder wipe), `PeekViewModel`, `PeekWindow` (toolbar, shortcuts, clamped near-cursor placement), and `App.xaml.cs` pipeline (`UrlValidator -> TrackingParamStripper -> RuleMatcher -> OpenInMainBrowser | OpenInPeek`).
  - Verified `dotnet build -warnaserror` (0 warnings, 0 errors) and `dotnet test --no-build` (71/71 passed).
- **2026-12-18 (M1):**
  - Implemented pure Core logic in `LinkPeek.Core`:
    - `UrlValidator` (`src/LinkPeek.Core/Urls/UrlValidator.cs`): `http`/`https` only, 8192-char cap, pre-trim control-character rejection, userinfo (`http://good.com@evil.com/`) rejection, unicode/IDN host support, normalization.
    - `TrackingParamStripper` (`src/LinkPeek.Core/Urls/TrackingParamStripper.cs`): `FrozenSet` + `utm_*` stripping with `ReadOnlySpan<char>` parsing, preserving functional parameters (`id`, `v`, `t`, `ref`, `code`, `state`, `q`, `source`, `feature`, etc.) and fragments.
    - `RoutingRule` & `RuleMatcher` (`src/LinkPeek.Core/Routing/RoutingRule.cs`, `RuleMatcher.cs`): exact host, `.suffix`, `*.subdomain`, and wildcard matching; first-match wins; disabled rules skipped.
    - `AppSettings`, `ISettingsStore`, `JsonSettingsStore` (`src/LinkPeek.Core/Settings/`): immutable defaults (`SmartScreenEnabled = false` per D11), defensive loading (corrupt/empty/null JSON falls back to defaults), input sanitization, atomic temp-file replacement.
  - Wired `UrlValidator.TryValidate` into `MainWindow.xaml.cs`.
  - Added unit tests in `tests/LinkPeek.Core.Tests/` (`UrlValidatorTests.cs`, `TrackingParamStripperTests.cs`, `RuleMatcherTests.cs`, `JsonSettingsStoreTests.cs`).
  - Verified `dotnet build -warnaserror` (0 warnings, 0 errors) and `dotnet test --no-build` (66/66 passed).
- **2026-12-18 (M0):**
  - User confirmed M0 manual smoke test: `example.com` opens and `%LOCALAPPDATA%\LinkPeek\sessions\<guid>` is created and deleted on close.
  - Initialized Git repository (`a9c3e17`) and installed `.NET 10 SDK` (`10.0.405`) via Scoop (`versions/dotnet10-sdk`).
  - Created `.gitignore`, `.editorconfig`, `Directory.Build.props`, `README.md`, `LinkPeek.sln`, `LinkPeek.Core` (`SessionPathBuilder`), `LinkPeek.Platform`, `LinkPeek.App` (`MainWindow` hosting InPrivate WebView2 with per-window temp folder and close-time cleanup), and `LinkPeek.Core.Tests` (12 unit tests).
  - Verified WebView2 APIs against `Microsoft.Web.WebView2` `1.0.4402.50` XML docs / Microsoft Learn:
    - `CoreWebView2Environment.GetAvailableBrowserVersionString()`
    - `CoreWebView2Environment.CreateAsync(browserExecutableFolder, userDataFolder, options)` (C++ COM uses `CreateWithOptionsAsync`; .NET uses `CreateAsync`)
    - `CoreWebView2EnvironmentOptions.IsCustomCrashReportingEnabled`
    - `CoreWebView2Environment.CreateCoreWebView2ControllerOptions()` -> `IsInPrivateModeEnabled` + `WebView2.EnsureCoreWebView2Async(env, controllerOptions)`
    - `CoreWebView2Environment.BrowserProcessExited`
    - `CoreWebView2Profile.ClearBrowsingDataAsync`
    - `CoreWebView2Environment.CreateWebResourceResponse`
  - Decision note: Follow `docs/ARCHITECTURE.md` milestone numbering per user instruction.
  - `dotnet build -warnaserror` and `dotnet test` passed (12/12).

## Known issues / not verified
- Interactive GUI launch (`LinkPeek.exe https://example.com`), WebView2 Evergreen Runtime rendering, InPrivate state, and `%LOCALAPPDATA%\LinkPeek\sessions\<guid>` deletion on window close have not been verified headlessly; requires manual desktop test.
- Note on local shell PATH: `C:\Program Files\dotnet\` (runtime-only) precedes Scoop's `dotnet10-sdk` in `PATH`, so CLI builds in this environment invoked `C:\Scoop\apps\dotnet10-sdk\current\dotnet.exe` directly without altering persistent PATH.
