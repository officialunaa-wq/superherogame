# SuperheroGame — CLAUDE.md

- Engine: UE 5.9 (Launcher build) at `C:\Program Files\Epic Games\UE_5.9`. C++ project, module `SuperheroGame`.
- Repo root on Charlie's PC: `C:\Dev\SuperheroGame` (not inside OneDrive).
- Build (editor closed, or Live Coding off):
  `"C:\Program Files\Epic Games\UE_5.9\Engine\Build\BatchFiles\Build.bat" SuperheroGameEditor Win64 Development -Project="C:\Dev\SuperheroGame\SuperheroGame.uproject" -WaitMutex`
- Run automation tests:
  `"C:\Program Files\Epic Games\UE_5.9\Engine\Binaries\Win64\UnrealEditor-Cmd.exe" "C:\Dev\SuperheroGame\SuperheroGame.uproject" -ExecCmds="Automation RunTests SuperheroGame; Quit" -unattended -nullrhi`
- Full design: `docs/superhero-destruction-handoff.md`. Decisions: `docs/DECISIONS.md`.
- Current milestone: see `SPEC.md`. Don't start work outside it.
- Tunables go in Data Assets (`DA_*`), curves or `EditDefaultsOnly` properties, never hard-coded.
- All destruction goes through `UDestructionSubsystem::ApplyDestruction`.
- Abilities are GAS `UGameplayAbility` subclasses in `Source/SuperheroGame/Abilities`.
- C++ base class + Blueprint child for anything with visuals.
- Unreal MCP: http://127.0.0.1:8000/mcp. Commit before an MCP session; save before/after bulk editor changes.
- Ask before adding plugins, changing engine version, restructuring modules, or touching > ~5 files for one feature.
- Perf target (M6): >= 60 fps at 1440p, full shack collapse + 6 enemies, `stat unit` < 16.6 ms. Dev PC: RTX 4050 Laptop 6 GB, i7-13620H, 16 GB RAM.
- Charlie is creative director / designer / playtester, not a programmer: explain plainly, give exact editor clicks to verify.
