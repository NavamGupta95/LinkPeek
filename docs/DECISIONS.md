# Decisions

FINAL decisions are settled; do not reopen them unless you find a concrete technical blocker (then stop and ask). OPEN questions must be answered by the user before the dependent work starts.

## Final decisions
| # | Decision | Why |
|---|---|---|
| D1 | Windows-only. Engine = WebView2 Evergreen Runtime (not bundled). | It is Chromium (Edge's engine) already on the machine, patched by Windows/Edge Update. |
| D2 | C# + .NET 10 LTS + WPF + official Microsoft.Web.WebView2 SDK. | Every WebView2 feature we need is a first-class documented API; best docs, samples and agent-assist coverage. Tauri/wry rejected: multi-webview is still behind Tauri's `unstable` flag and WebView2 features need raw COM. |
| D3 | .NET 8 and 9 are out of support (ended 10 Nov 2026). Target .NET 10 LTS (supported to Nov 2028). Do not use .NET 11 yet. | Same end date as 11, more mature. |
| D4 | Self-contained single-file publish, ReadyToRun, no trimming. Expect roughly 60-70 MB; measure and record it. Optional later: a small framework-dependent build as a second download. | Owner accepts a bundled runtime for a usable app. |
| D5 | v1 is incognito-only. No persistence of browsing data. Persistent profile mode is out of scope. | Keeps scope small; peek mode is the differentiator. |
| D6 | Product concept: a link-peek utility (default-browser handler + tray daemon), not "yet another browser". | Link routers already exist on Windows (Browser Tamer, BrowseRouter, etc.); the peek window plus ephemeral, blocked, wipe-on-close is the gap. |
| D7 | Blocking: `WebResourceRequested` interception. M3 uses a simple built-in engine (domain set + basic URL patterns) behind `IFilterEngine`. M6 may swap in adblock-rust via a Rust cdylib + P/Invoke. | WebView2 raises this event on the host UI thread, so matching must be very fast and allocation-light. |
| D8 | Cosmetic hiding via `AddScriptToExecuteOnDocumentCreatedAsync` (CSS injection). | Same idea as a user-script manager. |
| D9 | Each peek window gets its own `CoreWebView2Environment` with its own temp user data folder, plus InPrivate. One spare environment is pre-warmed for instant open. Revisit if RAM/startup cost is bad (measure in M2). | Simple, robust "wipe" = dispose then delete the folder. |
| D10 | InPrivate on, password autosave off, general autofill off, extensions off, permission requests denied by default, DevTools on (F12). | Matches the incognito concept. |
| D11 | SmartScreen reputation checking OFF by default, with a visible toggle and README disclosure (owner's preference). | Privacy choice. Known risk: no phishing/malware warnings for links from untrusted sources. Re-evaluate before public release. |
| D12 | Promote-to-main-browser launches the chosen browser executable directly (never via the http handler). Browsers auto-detected from the registry (`HKLM`/`HKCU` `SOFTWARE\Clients\StartMenuInternet`), excluding ourselves; user can pick or browse for an exe. | Avoids infinite recursion; works for Chrome, Brave, Firefox, Edge, etc. |
| D13 | Single instance via a named mutex; URL forwarding via a per-user named pipe restricted to the current user; URL validated on both ends. | Handler invocations are separate processes. |
| D14 | Tray icon via `System.Windows.Forms.NotifyIcon` (no third-party package). | Fewer dependencies. |
| D15 | Tracking-parameter stripping is a data-driven list in Core with unit tests, including tricky cases (functional params must not be stripped). Do NOT bother stripping `X-Client-Data` (that is a Google Chrome header, not sent by Edge's WebView2). | Correctness. |
| D16 | Downloads in peek windows are cancelled (`DownloadStarting`) and the user is prompted to open the URL in their main browser. | User decision (Q2). |
| D17 | `Ctrl+W` closes the peek window. `Esc` never closes the window; `Esc` only exits fullscreen or unfocuses the URL box. | User decision (Q3). |
| D18 | Peek window default size is 900×650 (remembered in `settings.json`), placed near the cursor and clamped to the monitor's work area so it is never cropped off-screen. | User decision (Q7). |

## Open questions (ask the user; propose a default but do not assume)
| # | Question | Proposed default |
|---|---|---|
| Q1 | Final app name, icon, licence (MIT / GPL / other) | Keep "LinkPeek" placeholder until told; MIT |
| Q4 | x64 only, or also arm64? | x64 first |
| Q5 | Filter lists: EasyList/EasyPrivacy have licence terms (check before bundling). Bundle a snapshot, download on demand, or write our own small list? | Own small list in M3, evaluate lists in M6 |
| Q6 | Include reader mode (Mozilla Readability, Apache-2.0) in v1? | Yes if licence check passes |
| Q8 | Distribution: portable zip only, or also an installer? | Portable zip |

## Corrections to remember (an earlier AI conversation got these wrong)
- Min browser is Electron-based, not a system-WebView browser. Do not cite it as precedent.
- WebView2 CAN load unpacked extensions (`AreBrowserExtensionsEnabled`, `Profile.AddBrowserExtensionAsync`), but extension UI (popups, toolbar icons) has no host. We do not use extensions in v1.
- `IsInPrivateModeEnabled` is a controller/profile creation option (`CoreWebView2ControllerOptions` / creation properties), not a general environment setting. VERIFY the exact WPF-control route.
- WebView2 does accept Chromium command-line switches via `AdditionalBrowserArguments`; use sparingly and only if justified.
- `WebResourceRequested` needs at least one `AddWebResourceRequestedFilter`. Be careful with service-worker/shared-worker filters (add them on one CoreWebView2 only).
- Windows will not let an app set itself as the default browser; we register capabilities and send the user to Settings.
- Microsoft's WebView2Browser sample exists (multi-WebView browser using IndexedDB for history); useful as reference, not a base to copy blindly.
