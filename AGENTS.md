# Repository Guidelines

<!-- vibe-workspace:common:start -->
## Shared engineering rules

- Use English for source, documentation and Git history. Reply in the owner's preferred language. Keep changes focused and preserve unrelated work.
- Keep `main` and `dev` as the permanent branches. Use a temporary branch for changes to `dev` and squash it after review. Promote `dev` to `main` through a pull request that preserves ancestry. Remove temporary branches after verifying integration. Preserve work already on either permanent branch.
- Require a pull request for `main` where GitHub supports it. Use zero required reviewer approvals and retain the owner's administrator bypass. Protect `main` and `dev` from force pushes and deletion. Respect required checks and unresolved conversations. Obtain explicit owner authorization for Git delivery.
- Start or rerun remote CI/CD only when the owner explicitly requests that run. Use `workflow_dispatch` as the only entry event. Reusable workflows may run as part of an explicitly dispatched workflow. Pushes, pull requests, tags, releases, schedules, and ordinary project scripts must never launch CI/CD.
- Use the smallest requested build scope. Select the project, platform, architecture, and configuration where applicable. Use Debug for local development by default. All-target builds, release publication, and Store packaging require an explicit request.
- Run builds and tests only with explicit owner authorization, and report what was actually verified. Safe local policy and syntax inspection may verify configuration changes without building or running workflows.
- Keep artifact retention scoped to the relevant channel and target. Preserve the previous successful set until the replacement is complete. Keep package provenance and checksums where applicable. Published release assets require separate authorization to remove.
- Keep private business notes, credentials, machine paths, logs and generated output out of Git. Keep temporary output in the project's ignored artifacts directory and remove task-owned intermediates when done.
- Keep open work in `.github/tasks/todo.md`, reusable lessons in `lessons.md`, durable technical decisions in `memory.md`, and the latest completed activity in `done.md`. Keep records concise and link to their source instead of duplicating it.
- Use one public launcher under `scripts/` for the interactive menu and direct commands. Preserve existing automation and keep support files internal.
- Use the solution root's ignored `artifacts/` for all generated builds, packages, logs and intermediates. Scope temporary files to `artifacts/tmp/` and clean each run's scratch data on success and failure. Keep project scratch out of AppData, home directories and system temp.
- Prefer the newest compatible shared tools and package caches. Use WiX 5 for Windows installers. Recreate missing inputs after cleanup from trusted sources, validating downloads and keeping build-only copies under `artifacts/`.
- Keep only the latest successful development set per product, platform, architecture and required channel. Stage replacements separately and retain the previous set until success. Preserve published assets and unrelated files.
<!-- vibe-workspace:common:end -->

## Project Structure & Module Organization

- `src/MarkVibe.Core/`: Markdown model, navigation, catalog and ink state.
- `src/MarkVibe.Native/`: contained files, atomic sidecars and session persistence.
- `src/MarkVibe.Windows/`: WinUI 3 shell, Win2D map, WebView2 reader and native pickers.
- `client/`: WebView2 sanitization, Monaco, Mermaid and rendering.
- `shared/`: project-contained diagnostics and memory-protection sources.
- `packaging/windows/` and `scripts/`: versioned MSIX, MSI and portable packaging.
- `tests/`, `schemas/`, `docs/`: checks, ink contract and architecture.

C# owns state and parsing. Never edit generated bundles, `bin/` or `obj/`.

## Build, Test, and Development Commands

Use the stable .NET 10 SDK selected by `global.json`, Node 26 and execution authorization:

A requested local desktop MSIX delivery uses **Release, x64 only**, followed by
launching the newly installed desktop app. This delivery profile is separate
from remote Windows packaging, which defaults to a Debug x64 archive. A request
for a real MSI also includes the Windows Installer artifact; do not call MSIX an
MSI or silently replace an installed distribution with a second installer type. The owner
confirmed x64 rather than 32-bit x86 and retired the installed Debug version.
Do not install Debug or deliver ARM64 or x86 packages unless explicitly requested.
Ask for explicit authorization before installing or reinstalling software or changing
certificate trust. Preserve source documents, application data, unrelated software
and certificates. Publication requires separate explicit authorization.
Run tests only when explicitly requested for the current task.

```powershell
npm ci --ignore-scripts --no-audit --no-fund
npm run bundle
dotnet restore MarkVibe.slnx --locked-mode
dotnet build MarkVibe.slnx --no-restore -c Release
dotnet run --project src/MarkVibe.Windows --no-build -c Release
./scripts/package-windows.ps1
# Explicit wider distribution only:
./scripts/package-windows.ps1 -Configuration Release -Architectures x64,arm64
```

`MarkVibe.sln` is the Visual Studio entry point; keep its project list aligned
with `.slnx`. Build compiles the check projects but never executes them. Visual
Studio prepares stale client assets before the existing bundle guard; preserve
design-time and command-line behavior. See `docs/visual-studio.md`.

Packaging defaults to x64 Release, increments the package version and creates MSIX, a bundle, MSI installers and portable ZIPs for the selected architectures. It runs no tests and does not launch the app itself. Outputs and temporary packaging files stay in repository `artifacts/`; retain prior deliverables until their replacements are ready.

## VibeWare identity and publication

Follow the VibeWare `templates/APP-PUBLICATION.md`, `README-FOOTER.md` and
`SOURCE-CODE-HEADER.md` in the initiative's repository. MarkVibe participates in
the initiative; its creator and copyright holder is **Umberto Giacobbi**.

- Preserve the approved, unmodified `images/vibeware-logo.png`, its transparent
  canvas and aspect ratio. The header badge links to the manifesto and is
  keyboard accessible; it does not replace the application or taskbar icon.
- Use the exact tagline **Human intent, AI execution, and plenty of tokens** and
  canonical manifesto `https://umbertogiacobbi.biz/vibeware/manifesto`.
- Keep **About MarkVibe · Terms · Privacy** and **This is VibeWare · Manifesto**
  available without clipped links. Preserve footer space, show links for 30 seconds,
  then fade over 3 seconds; reveal on pointer/focus and keep visible while used.
- About identifies the installed version and actual purpose, uses the first-person
  AI-assistance responsibility statement, and retains links to MarkVibe on GitHub,
  VibeWare on GitHub, the personal site, Terms and Privacy plus an accessible Close.
- Keep VibeWare artwork free of recoloring, glow or other added effects. The brand
  does not establish performance, security, test results or third-party rights.
- Product data handling belongs in this repository. Shared Terms/Privacy pages,
  code licenses, local signing and Microsoft Store identity remain distinct.
- Sign local Windows builds and installers with the owner's official personal
  Certum certificate, including Debug builds.
  The local MSIX publisher must match that certificate's subject; if the certificate
  or private key is unavailable, report the blocker without changing trust.
- Partner Center identity is not yet available. Current MSIX delivery is local
  Release x64. A Store package requires its real Name, Publisher and display name,
  an explicitly requested Store configuration/version and separate publication
  authorization; see `docs/windows-store.md`.

## Coding Style & Naming Conventions

Use English, four-space C#, two-space JavaScript and existing XAML indentation. Use PascalCase C# members, `_camelCase` fields and camelCase wire properties. Preserve nullable annotations, ES modules and LF. No formatter/linter is configured. Icons are local SVG symbols; retain accessible button labels.

Apply these readability rules to all new or changed code, including future work
and existing code touched during maintenance. Code must be understandable to human
readers; minimizing line count is not a goal.

- Document every class/type and method/function with a useful comment explaining its
  purpose and relevant contract. Use XML documentation for C# type and member
  declarations and appropriate documentation comments in JavaScript or PowerShell.
- Add comments inside methods when the logic is not straightforward. Explain
  assumptions, ordering, invariants and the reason for a decision rather than restating
  each statement.
- Use descriptive variable and parameter names; avoid unclear abbreviations and
  single-letter names when their meaning is not immediately obvious.
- Separate logical phases with blank lines. Put distinct statements on separate lines,
  expand control-flow bodies and wrap long conditions, argument lists and initializers
  across readable, indented lines.
- Prefer straightforward control flow and small, cohesive methods. Use intermediate
  variables when their names clarify a complex expression; avoid redundant temporaries,
  dense ternaries and chains that obscure intent.
- Preserve behavior and public contracts during readability-only cleanup. Review
  comments, names, spacing and control flow together, and preserve concurrent changes
  from other contributors.
- Support only current application-owned schemas and bridge commands. Do not add
  migrations, obsolete aliases, old decoders or speculative compatibility layers
  unless the owner explicitly requests them. Remove unused historical paths when
  changing both ends of an internal contract. Keep malformed-input validation,
  cancellation, security boundaries and genuine platform capabilities: these are
  not backward compatibility. Never delete user files to retire a format.
- Preserve a VibeWare header on maintained project source, script and markup files,
  using the exact `VBWR B` / `VBWR E` markers and the file format's comment syntax.
  Record only supported AI contributions and human guidance; use **MIT** for project
  code and retain the copyright holder from `LICENSE`.
- Keep generated output, vendored libraries and third-party theme assets under their
  existing notices. JSON and lockfiles remain valid data without comment headers. Keep
  the README footer and `AI-DEVELOPMENT-DISCLOSURE.md` aligned with the available
  evidence.

## Testing Guidelines

**Run tests only when the user explicitly requests them for the current task.** Earlier approvals do not override this. Relevant options include core/native executable checks and client or Windows checks. Use descriptive behavior names and synthetic fixtures. Installation requires explicit authorization and does not establish functional acceptance.

The owner performs GUI acceptance. Do not drive the mouse or keyboard, focus,
maximize or move windows, capture the desktop, or run interactive app checks
unless explicitly requested. Requested Release delivery still includes its authorized
build, installation and final launch; it does not authorize interactive validation.

## Commit & Pull Request Guidelines

Keep documentation short and easy to read. Use plain words, short sentences and
one or two concrete examples. Explain the result first; link to code for details.
Avoid repeating the same explanation across documents. Describe current behavior
and instructions, not the sequence of past changes. Keep only the latest delivery
summary, replacing the previous one. Do not create historical validation reports,
CI/PR ledgers or cumulative contribution logs.

Use focused imperative subjects. Describe the problem, result and actual validation; link issues and UI screenshots when available. Update dependency locks. Record when tests were not requested.

Documentation and code use the shared branch and pull request rules above.
No independent reviewer or formal approval is required. The owner/admin can
merge their own pull request when authorized and other branch rules are met.
GitHub's formal self-review restriction is distinct from permission to merge;
record owner authorization rather than claiming an approval GitHub rejected.
Keep each pull request reviewable and scoped to its authorized change.

## Agent Workflow

Reuse owner authorization within its scope before creating branches or worktrees.
Follow the shared task file rules above. Keep product-specific lessons actionable
and require separate publication or SDK installation authorization.

## Local build layout

Run `pwsh -NoProfile -File ./scripts/MarkVibe.ps1` from this checkout for the menu. Use direct commands for automation.
