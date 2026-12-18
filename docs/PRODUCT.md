# Product: LinkPeek (working title)

## One-line pitch
Click a link anywhere on Windows, glance at it in a tiny ad-blocked, InPrivate window, then close it (wiped) or send it to your real browser. No accounts, no history.

## Who it is for
- Privacy and debloat enthusiasts, developers and QA people who want clean, cache-free, throwaway windows, and anyone who opens many links from chat or email and does not want 40 abandoned tabs in their main browser.
- It is a secondary tool. It does not try to replace the user's main browser.

## Core flow
1. User sets LinkPeek as the default browser (Windows requires the user to confirm this in Settings; an app cannot silently set itself as default).
2. User clicks a link in any app. Windows launches `LinkPeek.exe <url>`.
3. If an instance is already running (tray), the URL is forwarded to it over a named pipe and the new process exits. Otherwise this process becomes the tray instance.
4. The URL is validated, tracking parameters are stripped, routing rules are applied:
   - rule says "always main browser" -> launch the main browser directly, no peek window.
   - otherwise -> open the peek window.
5. Peek window opens near the cursor, InPrivate, ad/tracker blocking on. Page loads.
6. User reads, then: Esc / close = wipe and gone; Ctrl+Shift+O = open this URL in the main browser and close the peek window.

## v1 feature list (in scope)
- Tray daemon, single instance, instant open (pre-warmed).
- Default-browser registration and unregistration (registry entries, then open the Windows default apps settings page).
- Peek window: compact, toolbar (back, forward, reload, read-only URL display with edit on Ctrl+L, blocked-count badge, reader-mode toggle, "Open in main browser", close), DevTools on F12, dark/light follows system.
- InPrivate with a per-window temp user data folder, deleted on close and swept on startup.
- Request blocking via WebResourceRequested (simple built-in engine first), cosmetic hiding via injected CSS.
- Tracking-parameter stripping (utm_*, fbclid, gclid, msclkid, etc.) before navigation.
- Routing rules (domain -> main browser), stored in settings.json.
- Settings window: main browser choice (auto-detected list), routing rules, blocking toggle, SmartScreen toggle, DevTools toggle.
- Reader mode using an embedded Readability script (check licence before embedding).
- Portable single-file exe.

## Non-goals (do NOT build in v1, even if easy)
- Accounts, sync, bookmarks, history, saved passwords, autofill, PWAs, extensions.
- Persistent profiles. (A persistent mode may come much later; it is a separate project phase, not v1.)
- Multi-tab browsing (v1 peek is one page per window; links that open new windows navigate in the same window).
- Cross-platform builds. Windows 10 and 11 only.
- Detecting which app a link came from. Windows does not tell a default-browser handler that.
- Our own update checker, analytics or crash reporting.

## Honest privacy statement (use this wording; do not oversell)
- LinkPeek stores no browsing data: no history, cookies or cache survive closing a window.
- LinkPeek sends no telemetry of its own.
- It runs on Microsoft's WebView2 runtime, which is part of Windows. WebView2 can still send Microsoft required diagnostic data (runtime version, crash and performance data, update checks) according to the Windows diagnostic data setting. The app cannot turn required data off. Users can set Windows "Optional diagnostic data" to off in Settings > Privacy & security > Diagnostics & feedback.
- SmartScreen (URL reputation checks sent to Microsoft) is off by default in LinkPeek per the owner's preference, which also means no phishing or malware reputation warnings. This is a user-visible toggle and must be disclosed in the README.
- InPrivate and blocking reduce tracking; they do not make the user anonymous (the user's IP address is still visible to sites).
