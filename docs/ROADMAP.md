# Roadmap

Work ONE milestone at a time. A milestone is done only when its acceptance criteria are met (or any gap is written in PROGRESS.md and accepted by the user). Open questions Qn live in DECISIONS.md.

## M0: Scaffold
- Create the solution and projects per ARCHITECTURE.md; EditorConfig; `Directory.Build.props` (nullable, warnings as errors, latest C#); .gitignore; README stub.
- Minimal WPF window hosting WebView2, InPrivate, loads a URL from a command-line argument.
- Acceptance: `dotnet build -warnaserror` and `dotnet test` succeed (a few trivial tests); the app runs and shows a page; closing the window deletes its temp folder; manual test steps written down.

## M1: Core logic (pure, test-first)
- `UrlValidator` (http/https only, length cap, normalisation), `TrackingParamStripper` (data-driven list, tricky cases), `RuleMatcher` (domain suffix, wildcard; first-match wins), `AppSettings` + JSON store with defensive loading.
- Acceptance: unit tests cover happy paths, malformed input, hostile input (javascript:, file:, very long, unicode hosts, userinfo tricks like `http://good.com@evil.com`), functional params preserved.

## M2: Peek window + tray daemon
- `WebViewSession` with the full dispose/wipe sequence and startup sweep.
- Peek window: toolbar, keys, near-cursor placement, blocked-count badge placeholder, DevTools, new-window handling, deny-by-default permissions, runtime-missing and process-failed handling.
- Single instance (mutex) + pipe forwarding; tray icon (Open settings, Register/Unregister default browser, Quit).
- Pre-warmed spare session; measure cold and warm open times and per-window memory; record in PROGRESS.md and revisit D9 if needed.
- Acceptance: running `LinkPeek.exe https://example.com` twice opens one process and two peek windows; Esc/closing wipes the temp folder (verify folder gone); killing the browser process shows the recovery UI; no URLs in logs.

## M3: Default browser + promote
- `DefaultBrowserRegistrar` (register/unregister, abstracted registry, tested with a fake), `ms-settings:defaultapps` launcher.
- `InstalledBrowserDiscovery` (StartMenuInternet, excluding ourselves) + settings UI to choose the main browser.
- Promote button/hotkey: validate, launch the main browser exe directly with `ArgumentList`, close the peek window.
- Acceptance (manual checklist written by the agent, executed by the user): set as default, click links in two other apps, promote to the chosen browser, unregister cleanly. No recursion: promoting never re-opens LinkPeek.

## M4: Blocking and cleanup
- `IFilterEngine` + `SimpleFilterEngine` (own small list: known ad/tracker domains + basic patterns), request interception, cosmetic CSS injection, badge counter.
- Tracking-parameter stripping wired into the pipeline.
- Benchmarks on 3 heavy pages (time-to-load with blocking on/off, handler cost per request). Record numbers.
- Acceptance: blocking measurably reduces requests on a test page; no breakage on a short list of mainstream sites (record results); engine has unit tests including performance sanity.

## M5: Settings, routing, reader mode
- Settings window: main browser, routing rules editor, toggles (blocking, SmartScreen, DevTools), window size.
- Routing rules applied in the pipeline (domain -> main browser).
- Reader mode (embedded Readability script after the licence check; Q6) via toggle button and Ctrl+Shift+R.
- Acceptance: rules persist across restarts and apply to handler invocations; corrupt settings file recovers to defaults.

## M6: Release candidate
- Packaging: self-contained single-file publish (command in AGENTS.md); record the final size; app icon; versioning.
- README: what it is, install, how to set as default, honest privacy statement (PRODUCT.md), known limits.
- Privacy audit (run `/privacy-audit`): no URL logging, no unexpected network calls, temp wipe, no persisted browsing data.
- Smoke test on a clean Windows 10 and a clean Windows 11 machine (or VMs).
- Acceptance: portable zip builds from a clean checkout following the README; audit report has no open high-severity items.

## Later (only if the user asks; do not start)
- adblock-rust via Rust cdylib + P/Invoke behind `IFilterEngine`; URL unshortening; multi-tab browser mode; per-tab isolation; persistent profile mode (history, bookmarks, downloads manager, optional password handling); framework-dependent small build.
