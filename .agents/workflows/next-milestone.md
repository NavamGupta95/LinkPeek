---
description: Continue the project: pick up where PROGRESS.md left off, plan, implement, verify, hand off
---

1. Read `docs/PROGRESS.md`, `docs/DECISIONS.md`, `docs/ROADMAP.md`, and the architecture section relevant to the next task. State the current milestone and the exact next action you will take.
2. Check `docs/DECISIONS.md` for open questions that block this task. If any do, stop and ask the user, offering the proposed default.
3. Write a short implementation plan (files to add or change, tests to write, manual test steps, risks). If the work touches the registry, default-browser registration, process launching or privacy behaviour, wait for the user to approve the plan before writing code.
4. Implement in small steps. After each step run `dotnet build -warnaserror` and `dotnet test`. Write Core logic test-first.
5. For any WebView2 API marked VERIFY, confirm the exact API against Microsoft Learn or the installed package before using it, and note the confirmed form in PROGRESS.md.
6. When the task is done, check it against the milestone's acceptance criteria in `docs/ROADMAP.md`. List which criteria you verified by running something, and which you could not verify (with numbered manual steps for the user).
7. Update `docs/PROGRESS.md`: current status, what changed this session, decisions made (and add them to `docs/DECISIONS.md` if they are architectural), measurements, known issues, and the exact next action.
8. Report to the user in a few lines: what is done, what needs their manual testing, and any question that needs an answer.
