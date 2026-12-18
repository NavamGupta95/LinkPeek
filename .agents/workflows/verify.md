---
description: Build, test, publish and produce a manual smoke-test script
---

1. Run `dotnet build -warnaserror` and `dotnet test`. Fix any failure before continuing. Report test counts.
2. Run the Release publish command from `AGENTS.md`. Record the output exe size in `docs/PROGRESS.md`.
3. Scan the diff and the code for rule violations: URL or title logging, new network calls, new file writes outside the temp session folder and `settings.json`, string-concatenated process arguments, any new dependency.
4. Produce a numbered manual smoke-test script for what changed. Always include the basics:
   - Run `LinkPeek.exe https://example.com`: peek window opens, page loads, InPrivate indicator is correct.
   - Run it a second time while the first is open: still one tray process, two peek windows.
   - Close a window, then confirm its folder under `%LOCALAPPDATA%\LinkPeek\sessions\` is gone.
   - Press Ctrl+Shift+O: the main browser opens the same URL and the peek window closes; LinkPeek does not reopen.
   - Try rejected input (`javascript:alert(1)`, `file:///C:/Windows/win.ini`): nothing launches and nothing crashes.
5. State clearly what you could not run yourself. Do not mark anything verified that you did not execute.
