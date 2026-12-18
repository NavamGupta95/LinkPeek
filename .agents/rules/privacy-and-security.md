---
trigger: always_on
---

# Privacy and security rules (LinkPeek)

These apply to every change. If a task seems to require breaking one, stop and ask.

## Data on disk
- Browsing data (history, cookies, cache, storage, downloads metadata, form data) must never be persisted. Each peek window uses its own temp WebView2 user data folder under `%LOCALAPPDATA%\LinkPeek\sessions\<guid>`, deleted on close, with a sweep of stale folders on startup.
- The only persistent file is `%LOCALAPPDATA%\LinkPeek\settings.json`. It must not contain URLs, titles, or anything derived from pages the user visited. Routing rules the user typed (domain patterns) are settings, not history.
- Do not write crash dumps containing page content anywhere persistent.

## Logging
- Release builds: no URLs, page titles or page content in any log, exception message, trace, or UI error text that can be copied elsewhere. Log event types and error codes only.
- Debug builds may log to the debugger/console only, never to a file.

## Input handling
- URLs from the command line or the pipe are untrusted. Accept only absolute http/https. Reject all other schemes, over-long input (>8192 chars), control characters, and malformed URIs. Watch for host-spoofing tricks such as `http://good.com@evil.com/`.
- The named pipe must be restricted to the current user. Validate on both client and server. Never trust a pipe message to launch arbitrary executables or pass arguments.

## Process launching
- Use `ProcessStartInfo` with `UseShellExecute = false`, an explicit executable path and `ArgumentList` entries. Never concatenate user data into a command line. Never invoke `cmd.exe` or PowerShell with URL content.
- Promote-to-main-browser starts the chosen browser executable directly. Never open a URL via the OS default handler (it is us, and would loop).

## Network
- No telemetry, analytics, update checks, or crash upload from our code. The only network traffic we originate is what the user's pages cause, and filter-list downloads only when the user explicitly triggers them.
- Do not add a network call without it being listed in docs/PRODUCT.md and approved by the user.

## Registry and system changes
- Only write under HKCU, only what the registrar documents, and make Unregister remove exactly that. Never touch the UserChoice key or try to forge its hash. Never require admin rights.

## Honesty in text
- Never claim "zero telemetry", "anonymous" or "unblockable". Use the privacy statement in docs/PRODUCT.md.
- SmartScreen is off by default (decision D11): keep the toggle visible and disclose the trade-off.

## WebView2 defaults every session must set
InPrivate on; password autosave off; general autofill off; extensions off; permission requests denied by default; downloads handled per decision Q2; `NewWindowRequested` handled so no unmanaged windows appear.
