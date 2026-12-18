# How to use this pack

1. Create an empty folder for the project and open it in Antigravity (the repo root is the workspace root).
2. Copy the contents of this pack into the folder root so you have:
   ```
   AGENTS.md
   docs/            (PRODUCT, DECISIONS, ARCHITECTURE, ROADMAP, PROGRESS)
   .agents/rules/   (privacy-and-security.md, dotnet-wpf-webview2.md)
   .agents/workflows/ (next-milestone.md, verify.md, privacy-audit.md)
   ```
   `git init` and commit this as the first commit so you can see what the agent changes.
3. Paste the FIRST PROMPT below into a new agent conversation.
4. For every later session, start a new conversation and run the workflow `/next-milestone` (or paste the CONTINUE PROMPT).
5. Before a release, run `/privacy-audit`. After any meaningful change, run `/verify`.

Notes
- Antigravity loads `AGENTS.md` and `.agents/rules/*.md` automatically. Rules are capped at about 12,000 characters each, which is why detail lives in `docs/`. The legacy `.agent/` folder name also works if your version expects it.
- If your Antigravity version does not pick up the rule frontmatter (`trigger: always_on`), open the Rules panel and set those two rules to "Always On" manually.
- Answer the open questions (Q1-Q8) in `docs/DECISIONS.md` whenever you like; the agent is told to ask before depending on them.

---

# FIRST PROMPT (paste this)

You are building "LinkPeek" (working title), a Windows-only privacy-first link-peek tool in C# / .NET 10 / WPF with WebView2. This workspace already contains the full project brief. Do not start coding yet.

1. Read, in this order: `AGENTS.md`, `docs/PRODUCT.md`, `docs/DECISIONS.md`, `docs/ARCHITECTURE.md`, `docs/ROADMAP.md`, `docs/PROGRESS.md`, and the two files in `.agents/rules/`.
2. Reply with:
   a. a 10-line summary in your own words of what we are building, the final stack, and the hard rules, so I can confirm you understood;
   b. any contradictions, risks or missing information you found in the docs;
   c. the open questions (Q1-Q8) that will block you and when, with your proposed answers;
   d. an implementation plan for milestone M0 only (files you will create, packages you will add and exact versions you verified, tests, manual test steps).
3. Stop and wait for my approval. Do not write code, add packages, or create the solution until I approve the M0 plan.

Ground rules for the whole project: never invent WebView2 or Win32 APIs (verify against Microsoft Learn and the installed package); never claim something works unless you ran it, and say what you could not verify; never change a final decision in `docs/DECISIONS.md` without asking; update `docs/PROGRESS.md` at the end of every session.

---

# CONTINUE PROMPT (for later sessions)

Run `/next-milestone`. If the workflow is not available, do this: read `docs/PROGRESS.md`, `docs/DECISIONS.md` and the current milestone in `docs/ROADMAP.md`; state the exact next action; plan, then implement in small steps with `dotnet build -warnaserror` and `dotnet test` after each; check against the acceptance criteria, listing what you verified by running it and what you could not; update `docs/PROGRESS.md`; report what needs my manual testing.
