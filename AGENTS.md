# LinkPeek: agent instructions (always on)

"LinkPeek" is a working title; rename later (ask the user first). Windows only.

## What this is
A tray app that registers as the Windows default web browser. When the user clicks a link in any app (Discord, Slack, email...), a small, ad-blocked, InPrivate WebView2 window opens instantly. The user can read the page, then either close it (everything is wiped) or press one key to send the URL to their real browser. v1 is incognito-only: no accounts, no sync, no history, no bookmarks, no passwords.

## Read before non-trivial work
- docs/PROGRESS.md: living handoff log. READ FIRST every session, UPDATE LAST.
- docs/DECISIONS.md: finalised decisions (do not relitigate) and OPEN questions (ask the user, never guess).
- docs/PRODUCT.md: scope, non-goals, honest privacy statement.
- docs/ARCHITECTURE.md: projects, process model, flows, WebView2 API map.
- docs/ROADMAP.md: milestones M0..M6 with acceptance criteria. Work on ONE milestone at a time.

## Final stack (change only after asking the user)
- C#, .NET 10 (LTS), WPF. Nullable enabled, warnings as errors, file-scoped namespaces.
- Microsoft.Web.WebView2 NuGet; WebView2 Evergreen Runtime is NOT bundled (it ships with Windows 11 and is installed on most Windows 10 machines; handle "runtime missing" gracefully).
- Publish: self-contained, single-file, win-x64, ReadyToRun, compression on. No IL trimming (WPF does not support it).
- Tests: xUnit, for pure logic only (URL cleaning, routing rules, filter matching, settings).
- Later only (M6): adblock-rust in a small Rust cdylib behind the `IFilterEngine` interface via P/Invoke. Do not start it earlier.
- Rejected, do not suggest again: Tauri, Electron, WinUI 3, .NET Framework 4.8, bundling Chromium.

## Hard rules (never violate)
1. Browsing data never touches disk outside a per-window temp WebView2 folder that is deleted on close. The only persistent file is `settings.json` (no URLs, no history).
2. No telemetry, analytics, crash upload or update pings from our own code. Our network traffic = the pages the user opens, plus filter-list updates only when the user triggers them (M3+).
3. Never log URLs, page titles or page content in Release builds. Debug logging goes to the debugger/console only.
4. Accept only absolute http/https URLs from outside the process (command line, pipe). Reject everything else (file:, javascript:, ms-settings:, custom schemes). Cap length at 8192 chars.
5. Launch other programs with `ProcessStartInfo` + `ArgumentList`, `UseShellExecute = false`, and an explicit executable path. Never build a command string by concatenation. Never open the URL through the http handler (that would recurse into ourselves).
6. Never claim "zero telemetry". The honest statement is in docs/PRODUCT.md.
7. Never invent WebView2, WPF or Win32 APIs. If unsure, check Microsoft Learn or the package metadata first. API names marked VERIFY in docs must be confirmed against the installed SDK version before use.
8. No new NuGet dependency without asking; justify any addition in PROGRESS.md.
9. Do not build out-of-scope features (see PRODUCT.md non-goals), even if they seem easy.

## Working agreement
- Session start: read PROGRESS.md, DECISIONS.md and the current ROADMAP milestone. State which milestone and task you are on.
- Plan first. Produce an implementation plan before coding. For anything touching the registry, default-browser registration, privacy behaviour or process launching, wait for the user to approve the plan.
- Small, reviewable steps. Build and test after each step. Prefer small commits with clear messages.
- Definition of done for a task: it builds with zero warnings, unit tests pass, acceptance criteria in ROADMAP are met or the gap is stated, and PROGRESS.md is updated.
- You cannot fully verify UI, WebView2 behaviour or Windows default-app behaviour headlessly. Provide numbered manual test steps and say clearly what you did NOT verify. Never claim something works unless you ran it.
- If you hit an OPEN question in DECISIONS.md, or find a decision that looks wrong, stop and ask. Do not silently choose.
- Session end: update PROGRESS.md (done, decisions made, blockers, exact next action). This is how the next session continues.

## Conventions
- Projects: `LinkPeek.Core` (pure logic, no Windows APIs), `LinkPeek.Platform` (registry, tray, pipe, browser discovery), `LinkPeek.App` (WPF UI + WebView2), tests in `tests/`.
- Async all the way; no `async void` except UI event handlers; never block the UI thread; only touch WebView2 and WPF objects on the UI thread.
- Dispose everything that holds native resources (WebView2 controllers, environments, pipes, mutex).
- Put anything testable in Core behind small interfaces. Keep UI code thin.

## Commands
- Build: `dotnet build -warnaserror`
- Test: `dotnet test`
- Publish: `dotnet publish src/LinkPeek.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:PublishReadyToRun=true -p:EnableCompressionInSingleFile=true`

Keep this file under 12,000 characters (Antigravity rule size limit). Put detail in docs/ instead.
