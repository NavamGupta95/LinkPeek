# LinkPeek (working title)

Click a link anywhere on Windows, glance at it in a compact, ad-blocked, InPrivate WebView2 window, then close it (wiped) or send it to your main browser. No accounts, no history.

## Current Stage
- **M0 (Scaffold):** Complete — solution layout, `.NET 10` / WPF + `Microsoft.Web.WebView2`, InPrivate per-window session folder (`%LOCALAPPDATA%\LinkPeek\sessions\<guid>`) wiped on close.
- **M1 (Core Logic):** Complete — `UrlValidator`, `TrackingParamStripper`, `RoutingRule` / `RuleMatcher`, `AppSettings` / `JsonSettingsStore`, and unit tests.
- **M2 (Peek Window, Tray & Default Browser):** Implemented (awaiting manual desktop verification) — `WebViewSession` (pre-warmed spare, startup sweep, deny-by-default permissions, download prompt, crash recovery), `PeekWindow` (toolbar, `Ctrl+W`, `Ctrl+L`, `Ctrl+Shift+O`, near-cursor clamped placement), single-instance mutex + per-user named pipe, `NotifyIcon` tray host, HKCU default-browser registrar, and main-browser promote (`71/71` unit tests passing).
- **M3 (Next):** Request blocking (`IFilterEngine` / `SimpleFilterEngine`), cosmetic CSS injection, and blocked-count badge.

## Requirements
- Windows 10 or Windows 11 (x64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (for building from source)
- Microsoft Edge WebView2 Evergreen Runtime (pre-installed on Windows 11 and most Windows 10 machines)

## Build & Test
```powershell
dotnet build -warnaserror
dotnet test
```

## Architecture
- `src/LinkPeek.Core` — Pure C# logic (`net10.0`), zero Windows/UI dependencies, unit-tested.
- `src/LinkPeek.Platform` — Thin Windows integrations (`net10.0-windows`): registry, browser discovery, IPC, tray.
- `src/LinkPeek.App` — WPF + WebView2 UI (`net10.0-windows`).
- `tests/LinkPeek.Core.Tests` — xUnit test suite.

## Privacy & Data Handling
- LinkPeek stores no browsing data: no history, cookies, or cache survive closing a window. Each peek window uses a unique temporary session folder under `%LOCALAPPDATA%\LinkPeek\sessions\<guid>` that is deleted on close.
- LinkPeek sends no telemetry of its own.
- LinkPeek runs on Microsoft's WebView2 runtime, which is part of Windows. WebView2 can still send Microsoft required diagnostic data (runtime version, crash and performance data, update checks) according to the Windows diagnostic data setting. The app cannot turn required data off. Users can set Windows "Optional diagnostic data" to off in **Settings > Privacy & security > Diagnostics & feedback**.
- SmartScreen (URL reputation checks sent to Microsoft) is off by default in LinkPeek, which also means no phishing or malware reputation warnings.
- InPrivate and blocking reduce tracking; they do not make the user anonymous (the user's IP address is still visible to sites).
