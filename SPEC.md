# SPEC — Milestone 0: Project setup

**Status:** steps 1–4 done; MCP server running and Claude can list actors (step 7 check passes). Remaining: step 5 (Third Person pack), step 6 (L_TestRange + Maps & Modes), step 8 (commit + push).
**Engine:** UE 5.9 (decided 2026-12-13)
**Goal:** an empty-but-correct C++ project that builds from the command line, opens in the editor, plays in PIE, is under Git + LFS, and that Claude can inspect through Unreal MCP. No gameplay code yet.

## Steps

| # | Who | Step | Done when |
|---|---|---|---|
| 1 | Charlie | Install Visual Studio Community with "Game development with C++" (version per UE 5.9 release notes), Epic Games Launcher, UE 5.9 | UE 5.9 launches |
| 2 | Charlie | `git lfs install`, then clone this repo to `C:\Dev\SuperheroGame` | folder has CLAUDE.md, SPEC.md |
| 3 | Charlie | `git pull` in `C:\Dev\SuperheroGame` (project skeleton was written by Claude: .uproject, Config, Source). Right-click `SuperheroGame.uproject` → **Generate Visual Studio project files**. Then double-click `SuperheroGame.uproject`; when asked to rebuild missing modules, click **Yes** | editor opens |
| 4 | Charlie | If a "plugin could not be found" box appears for any plugin, click to disable it and tell Claude which one. Plugins already listed: GameplayAbilities, EnhancedInput, GeometryCollectionPlugin, ChaosCaching, Fracture, ModelingToolsEditorMode, ModelContextProtocol, AllToolsets | editor opens without plugin errors |
| 5 | Charlie | In the editor: **Add (+) → Add Feature or Content Pack → Third Person → Add to Project** (mannequin, animations, sample map) | `Content/ThirdPerson` exists |
| 6 | Charlie | **File → New Level → Basic**, save as `Content/_Game/Maps/L_TestRange`. Edit → Project Settings → Maps & Modes: set Editor Startup Map and Game Default Map to `L_TestRange`, Default GameMode to the Third Person game mode Blueprint | PIE (Play) starts in L_TestRange with the mannequin |
| 7 | Charlie + Claude | Start MCP server (`ModelContextProtocol.StartServer`), run `ModelContextProtocol.GenerateClientConfig ClaudeCode`, install Unreal Engine Skills plugin | Claude lists actors in L_TestRange |
| 8 | Charlie | Commit + push | first project commit on GitHub |

## Acceptance criteria
- Project builds from the command line (Build.bat command in CLAUDE.md).
- Editor opens; PIE runs in `L_TestRange` with the mannequin.
- Claude can list actors through Unreal MCP.
- First commit pushed; `.uasset`/`.umap` stored via LFS (`git lfs ls-files` shows them).
