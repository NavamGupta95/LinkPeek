---
trigger: always_on
---

# C#, WPF and WebView2 coding rules (LinkPeek)

## Language and project settings
- .NET 10, C# latest, nullable enabled, warnings as errors, implicit usings on, file-scoped namespaces.
- Public API of Core is small and documented with XML comments; keep types `internal` unless the App or tests need them.
- Prefer records and immutable types for data; `sealed` classes by default.
- Use `Span`/`ReadOnlySpan` and avoid per-request allocations in the blocking hot path. No LINQ and no regex construction in per-request code.
- Do not use `async void` except for UI event handlers. Pass `CancellationToken` where work can be abandoned.

## Threading
- WebView2 and WPF objects are UI-thread only. Anything slow (disk, registry, process launch) goes off the UI thread and marshals back.
- `WebResourceRequested` handlers run on the UI thread and block navigation: keep them tiny. If a decision needs more time, you are doing it wrong.
- Never `.Result` or `.Wait()` on the UI thread.

## WebView2 usage
- Never invent API names. Check Microsoft Learn or the installed package's XML docs. API names marked VERIFY in docs/ARCHITECTURE.md must be confirmed before use and the confirmed form recorded in PROGRESS.md.
- Create the environment before the controller; keep one environment per `WebViewSession`; dispose in the documented order (see ARCHITECTURE.md) and wait for the browser process to exit before deleting the folder.
- Handle `CoreWebView2InitializationCompleted` failures and `WebView2RuntimeNotFoundException` explicitly with user-visible, non-technical messages.
- Do not enable features we decided against: extensions, persistent profiles, autofill, password autosave.
- Do not add `AdditionalBrowserArguments` without a written reason in PROGRESS.md.

## WPF
- Keep code-behind thin; use a small view model per window. No heavy MVVM framework (no new dependency without asking).
- Follow system light/dark mode. Make every action reachable by keyboard. Set `AutomationProperties.Name` on toolbar buttons.
- Window placement: monitor under the cursor, clamped to the work area, DPI-aware.

## Testing
- Pure logic in Core gets xUnit tests, written alongside the code. Include hostile and edge-case inputs.
- UI, WebView2 and registry behaviour: write a numbered manual test script in the PR/session notes and state what you could not run.
- Never mark a milestone done on the basis of "it should work".

## Dependencies
- Allowed now: Microsoft.Web.WebView2, xUnit (+ its standard packages). Anything else requires asking the user first.
