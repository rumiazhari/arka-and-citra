# Arka and Citra — development contract
- Read README.md and docs/FOUNDATION.md before editing; docs/LORE.md governs story and has replaced the story in the approved GDD, which still governs mechanics.
- For story or world work, also read docs/LORE.md and docs/STORY-GUIDELINE.md. Items marked Decided there win where they conflict with the GDD; ask the owner about Proposed and Open items.
- Use Godot 4.8 stable .NET, C#/.NET 10, Forward+, modular 3D geometry and painterly 2.5D presentation.
- Inspect git status and original files; preserve user changes. Never delete files, rewrite history, force-push, disclose private machine paths or credentials, or change repository visibility without explicit permission.
- Run dotnet build and scripts/verify.ps1 against pinned Godot .NET; extend actual automated tests for new mechanics. Report real results and blockers.
- Every completed development task must end with a descriptive Git commit and push to the authorized private GitHub repository. Verify remote HEAD and CI results. Do not claim PASS if checks fail.
- Track large art/audio binaries with Git LFS; exclude generated caches, builds and secrets.
- Do not alter approved gameplay, art direction or characterization without approval.
