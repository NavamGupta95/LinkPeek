---
description: Audit the codebase against the privacy and security rules before a release
---

1. Read `.agents/rules/privacy-and-security.md` and the privacy statement in `docs/PRODUCT.md`.
2. Search the code for: file writes, registry writes, `Process.Start`/`ProcessStartInfo`, `HttpClient`/sockets/WebRequest, logging calls, `Debug`/`Trace`/`Console` usage, exception messages that include URLs, `AdditionalBrowserArguments`, `UserChoice`.
3. For each hit, decide if it is allowed. Produce a table: location, what it does, allowed or violation, fix.
4. Confirm the wipe: close a window and verify the session folder is deleted (give the user manual steps if you cannot run it). Confirm the startup sweep removes a planted stale folder.
5. Confirm only http/https URLs are accepted from the command line and pipe, and that the pipe is restricted to the current user.
6. Confirm the README states: no telemetry of our own, what WebView2 may still send to Microsoft, SmartScreen default and its trade-off, and that InPrivate is not anonymity.
7. Write the report to `docs/PROGRESS.md` under "Privacy audit (date)". List open issues by severity. Do not mark the release candidate done while any high-severity item is open.
