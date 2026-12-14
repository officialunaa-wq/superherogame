# SPEC — Milestone 0: Project setup

**Status:** waiting on installs (Visual Studio, Epic Launcher, UE 5.9)
**Engine:** UE 5.9 (decided 2026-12-13)
**Goal:** an empty-but-correct C++ project that builds from the command line, opens in the editor, plays in PIE, is under Git + LFS, and that Claude can inspect through Unreal MCP. No gameplay code yet.

## Steps

| # | Who | Step | Done when |
|---|---|---|---|
| 1 | Charlie | Install Visual Studio Community with "Game development with C++" (version per UE 5.9 release notes), Epic Games Launcher, UE 5.9 | UE 5.9 launches |
| 2 | Charlie | `git lfs install`, then clone this repo to `C:\Dev\SuperheroGame` | folder has CLAUDE.md, SPEC.md |
| 3 | Charlie (Claude guides) | In UE 5.9: Games → Third Person → **C++**, name `SuperheroGame`, location `C:\Dev` so the .uproject lands in the repo root | editor opens, PIE runs |
| 4 | Charlie approves, Claude edits | Enable plugins: Gameplay Abilities, Chaos (Geometry Collection, Fracture, Dataflow, Field System), Unreal MCP (`ModelContextProtocol`) + `AllToolsets` | plugins listed in .uproject; editor restarts cleanly |
| 5 | Claude | Add `GameplayAbilities`, `GameplayTags`, `GameplayTasks`, `GeometryCollectionEngine`, `FieldSystemEngine`, `Chaos` to `SuperheroGame.Build.cs` | command-line build succeeds |
| 6 | Charlie | Create empty map `Content/_Game/Maps/L_TestRange` (floor, light, player start); set as editor + game default map | PIE starts in L_TestRange |
| 7 | Charlie + Claude | Start MCP server (`ModelContextProtocol.StartServer`), run `ModelContextProtocol.GenerateClientConfig ClaudeCode`, install Unreal Engine Skills plugin | Claude lists actors in L_TestRange |
| 8 | Charlie | Commit + push | first project commit on GitHub |

## Acceptance criteria
- Project builds from the command line (Build.bat command in CLAUDE.md).
- Editor opens; PIE runs in `L_TestRange` with the mannequin.
- Claude can list actors through Unreal MCP.
- First commit pushed; `.uasset`/`.umap` stored via LFS (`git lfs ls-files` shows them).
