# SUPERHERO DESTRUCTION GAME — CLAUDE HANDOFF DOCUMENT

*Prepared for Charlie Mitchell · Research current as of Sunday, Dec 13, 2026 (America/Phoenix) · Working title: TBD*

---

## INSTRUCTIONS FOR CLAUDE (read first)

You are the **lead gameplay programmer and technical partner** on a single-developer Unreal Engine 5 project. The owner, Charlie, is not a career game developer. He is the creative director, the designer, and the play-tester. You write the C++ and you explain your work in plain language. He tunes values in Blueprints and Data Assets and reports how the game *feels*.

**How to work:**
1. **Phase 1 first.** Build only what's in Section 9 (Phase 1 MVP) until every milestone's acceptance criteria pass. Everything else in this doc is context, so don't build it yet.
2. **Incremental, always playable.** Every work session ends with the project compiling, the editor opening, and the test map playable (PIE). Small commits, one feature per commit.
3. **Ask before architecture changes.** Before you add a plugin, change engine version, restructure modules, swap a core system (e.g., Chaos → something else, MetaSounds → Wwise), or touch more than ~5 files for one feature, stop and propose the change with pros, cons and cost. Wait for a yes.
4. **Plan → implement → verify.** For any non-trivial task, write a short plan (files, classes, data assets, test steps) first. After implementing, tell Charlie exactly what to click in the editor to verify it, and what he should see.
5. **C++ for systems, Blueprint/Data Assets for tuning.** Every magic number (damage, strain, radius, cooldown, threshold, curve) lives in a `UDataAsset`, `UCurveFloat`, or `UPROPERTY(EditDefaultsOnly)`, not hard-coded.
6. **You can't see the editor unless Unreal MCP is connected** (see `8.4). When it isn't, ask Charlie for: Output Log excerpts, screenshots, `stat unit` / `stat chaos` readouts, and the exact asset/actor names involved. Never guess at an asset path. Ask.
7. **Keep `CLAUDE.md` current** (template in `8.3). When Charlie corrects you, add a one-line rule there.
8. **Performance is a feature.** Destruction games die on frame rate. Each milestone has a perf budget, so measure it.

---

## 1. PROJECT OVERVIEW & VISION

### 1.1 Elevator pitch
A third-person open-sandbox superhero game where a genetically-altered human gains **consciousness-bound control of matter and energy** (expressed as air, water, earth, fire). Power grows **exponentially and early**: by hour one the player is caving in shacks with a punch, by mid-game crushing warehouses, by late game boring tunnels through mountains. Two factions court the player. One uses power to **build**, the other to **dominate**. The real question the game asks is not *"how do I get more power?"* but *"now that my power is effectively unlimited, what do I do with it?"*

### 1.2 Pillars (every feature must serve at least one)
| # | Pillar | What it means in practice | Reference DNA |
|---|---|---|---|
| P1 | **Weight** | Every hit has hit-stop, camera impulse, layered audio, debris response. Punches feel like Mortal Shell 2 ripostes, not like pool noodles. | Mortal Shell 2, Gears of War, Hulk: Ultimate Destruction |
| P2 | **Visible exponential growth** | The world itself is the power meter. What was unbreakable 30 min ago is now paper. | Crackdown (skills-for-kills), inFamous, Prototype |
| P3 | **Destruction as language** | Material tiers (glass → wood → concrete → metal → rock/terrain) tell the player how strong they are. | Red Faction: Guerrilla, Crackdown 3 Wrecking Zone |
| P4 | **Power with consequence** | Destruction has moral weight: civilians, infrastructure, ecology. Choices shape powers, factions, world state. | inFamous karma, The Force Unleashed |
| P5 | **Expressive builds** | Four elemental schools plus hybrids; talents either *multiply* or *add dimensions*. | POE2, Destiny 2 subclasses, Force Unleashed upgrades |

### 1.3 Player fantasy arc (campaign beats)
| Act | Player power | Typical target | Feeling |
|---|---|---|---|
| Prologue (0–20 min) | Strong human+ | Glass, fences, crates, wooden shacks (dent → crack struts → collapse) | "Whoa." |
| Act 1 (hrs 1–3) | Superhuman | Wood buildings, cars, light concrete walls | "I'm dangerous." |
| Act 2 (hrs 3–8) | Walking siege engine | Concrete structures, steel warehouses, armored vehicles | "I could level this block." |
| Act 3 (hrs 8+) | God-tier | Steel frames, terrain carving, tunnelling through mountains, weather-scale effects (dark path) | "Should I?" |

### 1.4 Non-negotiables vs. later
- **Now:** third-person melee + hand-blast combat, Chaos destruction with material tiers, exponential power curve, one sandbox zone, basic enemies.
- **Later:** full open world, Voxel terrain carving at scale, faction AI "superhumans", full morality campaign, Wwise, console ports.

---

## 2. ENGINE & TECH STACK RECOMMENDATION

### 2.1 Current state of the tools (verified Dec 13, 2026)
| Tool | Current status | Source |
|---|---|---|
| **Unreal Engine 5.9** | Released **Dec 10, 2026**. Headline: Unreal MCP (expanded, auto-launches with editor), Unreal Assistant (connects **Claude Code**, Codex, Cursor, OpenCode to the editor), expanded Python API (incl. physics, Niagara, MetaSounds), Lore version control plugin, web export; most headline features **Experimental**. | [PatchBot mirror of Epic's 5.9 post](https://patchbot.io/games/unreal-engine/articles/2638-59-released), [CG Foundry 5.9 breakdown](https://cgfoundryart.com/guides/unreal-engine-5-9-new-features), [GameDev.net](https://gamedev.net/news/7673-unreal-engine-59-is-now-available/) |
| **UE 5.8** | Released June 23, 2026. Epic called it "the last planned major Unreal Engine 5 release on our roadmap as we ramp up work on UE6" (5.9 shipped anyway). Added experimental **Mesh Terrain**; Unreal MCP first shipped (experimental) in 5.8. | [Epic: UE 5.8 is now available](https://www.unrealengine.com/news/unreal-engine-5-8-is-now-available), [Better Design: Unreal MCP](https://better-design.com/blog/unreal-mcp) |
| **UE licensing** | Free for games until **$1M** gross product revenue, then royalties apply (5% under Epic's standard terms). The 5.9 EULA (Dec 10, 2026) allows public distribution of engine source and raises the seat-license company revenue threshold to **$10M**. | [Epic license page](https://www.unrealengine.com/en-US/license), [GameFromScratch on 5.9 EULA](https://gamefromscratch.com/unreal-engine-5-9-released-eula-changes/), [Epic EULA change log](https://www.unrealengine.com/eula-change-log/unreal) |
| **Voxel Plugin 2.0** | Still labeled **preview** ("actively being developed and can be buggy"). Latest documented build **2.0p8**, which **targets UE 5.6 and 5.7 only**. $349 license (perpetual, 1 yr feature updates, 3 yrs bug fixes/engine upgrades, shareable); budget cap **$100k** per the licensing page (the homepage card says "Not for project budgets over $200k", so confirm with them). | [VP2 docs home](https://docs.voxelplugin.com/), [2.0p8 changelog](https://docs.voxelplugin.com/resources/change-log/2.0p8-changelog), [Licensing](https://docs.voxelplugin.com/resources/licensing), [voxelplugin.com](https://voxelplugin.com/) |
| **Wwise** | Current **2026.1.5**; Unreal integrations announced for **UE 5.6/5.7/5.8** (no 5.9 yet as of Dec 3, 2026). Indie tier **free** for production budgets ≤ **$250k**; Pro $8,000 first platform (≤$2M). | [Audiokinetic pricing](https://www.audiokinetic.com/pricing/for-games/), [Audiokinetic on X, Dec 3 2026](https://x.com/audiokinetic/status/2128619087022399525) |
| **FMOD** | Indie: **free** if company revenue < $200k/yr and budget < $600k (otherwise $2,000/title); Basic $6,000; Premium $18,000; logo required. | [FMOD licensing](https://www.fmod.com/licensing) |
| **Unity** | Personal is free until **$200k** revenue+funding (last 12 months); Pro/Enterprise +5% from Jan 12, 2026. No first-party fracture; **RayFire 2** (~$190 list) is the de facto destruction plugin. | [A+ Games: Unity pricing 2026](https://aplusgamesstudio.com/blog/unity-pricing-2026), [Unity pricing updates](https://unity.com/products/pricing-updates), [RayFire 2 deals page](https://www.gameassetdeals.com/asset/342492/rayfire-2) |
| **Godot** | **Jolt** is built in and is the default 3D physics engine for new projects since **4.4**. No first-party fracture/destruction system; community add-ons only. | [Godot docs: Using Jolt Physics](https://docs.godotengine.org/en/stable/tutorials/physics/using_jolt_physics.html) |

### 2.2 Engine comparison for a destruction-first game
"Simple but capable" for this project means: **(a)** first-party runtime fracture you don't have to write, **(b)** an open-world streaming system, **(c)** good third-person combat templates, **(d)** an AI coding agent that can actually drive the editor, **(e)** a path to great visuals without a rendering engineer.

| Criterion | Unreal 5.9 | Unity 6 + RayFire 2 | Godot 4.x + Jolt |
|---|---|---|---|
| Runtime fracture | **Built-in Chaos Destruction**: Geometry Collections, clustering, strain, fields, caching | Plugin (RayFire 2): runtime demolition/fracture/slicing, good but third-party | None first-party; DIY or small add-ons |
| Terrain destruction | Voxel Plugin 2 (UE 5.6/5.7 today); Mesh Terrain is editor-only for now | Third-party voxel assets | DIY |
| Open world | World Partition, Data Layers, HLOD, PCG (production-ready since 5.7) | Scenes + Addressables, more DIY | Manual |
| Visual ceiling for "Gears/inFamous" look | Nanite, Lumen, MegaLights, TSR, Niagara | HDRP is strong but more setup | Lower ceiling |
| AI-agent integration | **Unreal MCP + Unreal Assistant + Epic's Claude Code plugin** | Community MCPs | Community MCPs |
| Cost | Free to $1M revenue | Free to $200k | Free (MIT) |
| Learning curve for C++ | Steep, but Claude writes the C++ | C# is easier | GDScript is easiest |

**Recommendation: Unreal Engine 5, using Chaos Destruction now and Voxel Plugin 2 for terrain once a compatible build is confirmed.** Unity and Godot are simpler *languages*, but neither ships a destruction system, an open-world streamer and an agent-to-editor bridge together. For a destruction-first game built mostly by Claude, Unreal gives the least custom code. The "simplicity" comes from Claude writing the C++ and Charlie tuning Data Assets.

### 2.3 Which UE5 version? (decision for Charlie)
There's a real version tension:
- **Voxel Plugin 2 (2.0p8) supports only UE 5.6/5.7.** ([source](https://docs.voxelplugin.com/resources/change-log/2.0p8-changelog))
- **Unreal MCP / Unreal Assistant** (Claude drives the editor) arrived in **5.8** and was greatly expanded in **5.9**. ([source](https://zenolab.app/blog/claude-code-unreal-engine-plugin/))
- **Wwise** integrations exist up to **5.8**.

| Option | Pros | Cons | When to choose |
|---|---|---|---|
| **A. UE 5.9 (RECOMMENDED for Phase 1)** | Best Claude integration (MCP sees viewport screenshots, profiles, edits Blueprints); newest Chaos/Dataflow; MetaSounds for audio | No Voxel Plugin 2 support yet, so terrain carving is deferred; Wwise not yet certified | Phase 1 needs no terrain carving (shacks → warehouse is all Chaos) |
| B. UE 5.7.x | Voxel Plugin 2 works today; Wwise works | No Unreal MCP; Claude works blind from text and screenshots | If Charlie wants mountain-boring inside the first prototype |
| C. UE 5.8 | MCP (earlier/limited), Wwise works | VP2 still unsupported; "last planned" UE5 major | Only if a 5.9 blocker appears |

**Plan:** Start on **5.9**. In Phase 2, spike (1–2 days) whether Voxel Plugin 2 has shipped 5.8/5.9 support or compiles from source on 5.9 (it ships with full source). If not, prototype terrain carving with **Geometry Script booleans on a `UDynamicMeshComponent`** (verify runtime performance) or move to 5.7 for that branch. Watch for UE6 news: Epic says UE5 will keep getting bug fixes.

### 2.4 Full stack (Phase 1 → later)
| Layer | Phase 1 | Later |
|---|---|---|
| Engine | UE 5.9, C++ project (Third Person template) | UE5.x latest / UE6 evaluation |
| Destruction | Chaos Geometry Collections + Fields + Dataflow | + Voxel Plugin 2 terrain, + Chaos Caches for set-pieces |
| Combat/abilities | **Gameplay Ability System (GAS)**: `UAbilitySystemComponent`, `UGameplayAbility`, `UGameplayEffect`, `UAttributeSet` | same, scaled |
| AI | Behavior Tree or **State Tree** + AI Perception + dynamic navmesh | faction superhuman AI using the same GAS abilities |
| Audio | **MetaSounds** + Sound Concurrency + Submix effects | Wwise (or FMOD) if mix complexity demands it |
| VFX | Niagara (GPU sims) | + Niagara Fluids for set-pieces |
| Rendering | Lumen (software or hardware), Nanite, TSR, MegaLights optional | tuned per platform |
| World | One World Partition map, 1 zone | multi-zone World Partition + Data Layers |
| Source control | **Git + Git LFS** (GitHub) | Perforce or Epic's Lore if team grows |
| AI tooling | Claude Code + Unreal MCP + Epic's `unreal-engine-skills-for-claude-code` plugin | + custom skills/hooks |

---

## 3. DESTRUCTION SYSTEM ARCHITECTURE (Chaos + Voxel hybrid)

### 3.1 Overview
~~~
            ┌─────────────────────────────────────────────┐
 Ability ──►│ UDestructionSubsystem (UWorldSubsystem, C++) │
 (GAS)      │  - ApplyDestruction(FDestructionRequest)    │
            │  - routes by target type                     │
            └───────┬───────────────┬───────────────┬─────┘
                    │               │               │
         Chaos props/structures  Voxel terrain   Characters/vehicles
   (UGeometryCollectionComponent) (Voxel Sculpt   (GAS damage +
     ApplyExternalStrain / Fields   Actor / stamps)  physical anim/ragdoll)
                    │               │
                    └──► Audio/VFX event bus (material, mass, velocity, size) ──► MetaSounds / Niagara
                    └──► Nav: dirty areas → dynamic navmesh rebuild
                    └──► Morality: civilian/infrastructure damage ledger
~~~
**One entry point:** every ability calls `UDestructionSubsystem::ApplyDestruction(const FDestructionRequest&)` with `{Origin, Direction, Radius, Strain, Impulse, Element, Shape (Sphere/Cone/Capsule/Box), Instigator, bAffectsTerrain}`. The subsystem does an overlap query, then routes each hit to the right backend. That way, adding Voxel later doesn't change any ability code.

### 3.2 Chaos fundamentals (what Claude must know)
- **Geometry Collection (GC)** is the asset type for fracturable meshes; created in **Fracture Mode** or via **Dataflow**. ([Fracturing GCs user guide](https://dev.epicgames.com/documentation/unreal-engine/fracturing-geometry-collections-user-guide?lang=en-US))
- Pieces break when **strain on the connection graph** exceeds the **Damage Threshold** for that cluster level. The standard way to apply strain is a physics **Field** (e.g., the built-in `FS_MasterField`) or `UGeometryCollectionComponent::ApplyExternalStrain`. ([Destruction Quick Start](https://dev.epicgames.com/documentation/unreal-engine/destruction-quick-start?lang=en-US))
- **Field types:** Anchor (pins bones static: Box/Sphere/Plane falloff), Strain/Force (break and push), Sleep/Disable/Kill (stop simulation). "Strain Magnitude… If the strain force is lower than the Damage Threshold… the strain will not cause a fracture"; strain falloff types Linear, Inverse, Square, Logarithmic. ([Chaos Fields User Guide, 5.9 docs](https://dev.epicgames.com/documentation/unreal-engine/chaos-fields-user-guide-in-unreal-engine?lang=en-US); [5.2 version with option tables](https://docs.unrealengine.com/5.2/en-US/chaos-fields-user-guide-in-unreal-engine/))
- Component checklist (common failure cause): `Simulate Physics` ON, **Enable Damage from collision** ON if you want collision breaks, fracture levels exist, thresholds reachable. C++: `SetSimulatePhysics(true)`, `SetEnableDamageFromCollision(true)`, `SetNotifyBreaks(true)`. ([Bugnet: Chaos not fracturing](https://bugnet.io/blog/fix-unreal-chaos-destruction-not-fracturing))
- **Gotcha:** a Feb 2026 forum report says Damage Threshold set on the GC asset was not reflected on placed components (component keeps defaults). Claude must read/override thresholds on the **component** at spawn from our Data Asset. ([forum thread](https://forums.unrealengine.com/t/damage-thresholds-set-in-geometry-collections-are-not-reflected-in-components/2702436))

### 3.3 Damage thresholds: what the docs actually say vs. the brief
**Important correction:** Chaos has **no built-in per-material thresholds**. The **Damage Threshold is an array indexed by cluster level** (level 0 = whole object, deeper = smaller chunks) in abstract strain units. Epic's own Dataflow quickstart uses **`[5000, 500, 50]`** for a 3-level GC, and its projectile example uses **Apply External Strain** with **Radius 100, Propagation Depth 1, Propagation Factor 1, Strain 50000**. ([Dataflow for Destruction Quickstart](https://dev.epicgames.com/documentation/unreal-engine/dataflow-for-destruction-quickstart?lang=en-US))

The brief's ranges (glass 50–200, wood 500–1500, concrete 2000–5000, metal 5000–20000) come from a **third-party troubleshooting blog**, not Epic ([Bugnet](https://bugnet.io/blog/fix-unreal-chaos-destruction-not-fracturing)). They're reasonable **starting points for the top (level-0) cluster**. Our design maps them onto per-level arrays through a Data Asset:

| Material (`EDestructionMaterial`) | L0 (whole) | L1 (chunks) | L2 (debris) | Fracture recipe | Notes |
|---|---|---|---|---|---|
| Glass | 150 | 60 | — | Radial / Voronoi, high count (30–60), no clustering | always breakable; audio "shatter" |
| Wood | 1000 | 400 | 120 | **Planar slices along grain + Voronoi**; anchor posts | shack struts: separate GCs per strut so they "crack" individually |
| Concrete | 3500 | 1200 | 300 | Voronoi (25–50) + Auto Cluster, 2–3 levels | rebar: optional metal sub-GC |
| Metal (sheet/frame) | 12000 | 4000 | 1000 | Planar/Slice cuts, low piece count (bends are faked by swapping to pre-deformed mesh) | Chaos breaks, doesn't bend |
| Reinforced/Armored | 20000+ | 8000 | 2000 | as metal | late-game gate |
| Rock/terrain | n/a (Voxel) | — | — | Voxel carve radius gated by power tier | see 3.6 |

Treat all of these as **tuning values** in `DA_MaterialDestruction` (Data Asset, one row per material). The **ratios** matter more than the absolute numbers: each tier ≈ 3–4× the previous, which lines up with the exponential power curve in `4.

### 3.4 Authoring workflow
1. **Dataflow (preferred, non-destructive).** Node chain from Epic's quickstart: `Static Mesh To Collection → Bounding Box → Uniform Scatter Points → Voronoi Fracture → (second Uniform Scatter Points + Voronoi Fracture for level 2) → Auto Cluster → Geometry Collection Terminal`, then set the Damage Threshold array. ([quickstart](https://dev.epicgames.com/documentation/unreal-engine/dataflow-for-destruction-quickstart?lang=en-US)) Because the graph is re-runnable, art changes don't destroy the fracture setup. Epic's 2025 GDC destruction talk assets (Pillar Horse) are Dataflow-authored and live in the **UE 5.6.1 Physics Content Examples**. ([Epic: Chaos Destruction Optimizations](https://dev.epicgames.com/community/learning/tutorials/a6lz/unreal-engine-chaos-destruction-optimizations), [GDC 2025 talk video](https://www.youtube.com/watch?v=wPgd1J1Tf70))
2. **Fracture Mode (quick).** Voronoi / Uniform / Clustered / Radial / Planar / Slice / Brick tools; 10–25 pieces is typical for props. ([Bugnet](https://bugnet.io/blog/fix-unreal-chaos-destruction-not-fracturing))
3. **Houdini (optional, later).** Houdini Engine for Unreal can author Geometry Collections with name/cluster/piece attributes driving the UE hierarchy; good for wood-grain splinters and curved glass. ([SideFX docs: Chaos integration](https://www.sidefx.com/docs/unreal20.0/_chaos_integration.html), [Equinox 2026: Houdini → UE5 GCs](https://www.youtube.com/watch?v=kIZgL_k6ri4)) **Skip for Phase 1**, since Dataflow covers it.
4. **Modular buildings:** build shacks and warehouses from **multiple GCs** (walls, struts, roof panels) glued by **Anchor Fields** at the foundation. Collapse comes from struts breaking → roof loses anchor → falls. This "dent → crack struts → collapse" sequence is design, not physics magic.

### 3.5 Runtime: applying damage from powers
| Attack | Chaos call | Typical params (Phase 1 start) |
|---|---|---|
| Punch / kick (point) | `GC->ApplyExternalStrain(ItemIndex, HitLocation, Radius, PropagationDepth, PropagationFactor, Strain)` + `AddImpulse` on resulting pieces | Radius 50–150 cm, Depth 1–2, Strain = `PowerCurve(Level) × AttackMult` |
| Hand blast (projectile) | same on hit, plus radial Field | as above + Radial Falloff |
| AoE slam / shockwave | Spawn `AFieldSystemActor` (or a reusable `UFieldSystemComponent`) with `URadialFalloff` (strain) + `URadialVector` (velocity), `EFieldPhysicsType::Field_ExternalClusterStrain` and `Field_LinearVelocity` | Radius 300–3000 cm by tier |
| Wind gust (cone) | `UBoxFalloff` / cone overlap + `UUniformVector` along direction | push > break |
| Earthquake (late, dark) | Many small strain pulses with `UNoiseField` over large radius, delayed | gated, expensive: cap per frame |
Keep one **`BP_DestructionField`** pool (5–10 actors) and reuse them; don't spawn new field actors per hit.

### 3.6 Optimization rules (non-negotiable)
1. **Debris collision profile:** create object channel **`Debris`**. GC pieces use profile `DestructionDebris`: **Block** WorldStatic/WorldDynamic/Debris, **Ignore Pawn and Camera**. So debris never blocks the player or snags the camera. Large structural chunks (≥ 1 m) may **Block Pawn** for gameplay. Spec value, test in-game.
2. **Sleep/Disable Fields** in rubble-catch zones: Sleep threshold ~2–50; Disable removes bodies permanently (can't re-wake); **Kill** ignores threshold. ([Chaos Fields guide](https://dev.epicgames.com/documentation/unreal-engine/chaos-fields-user-guide-in-unreal-engine?lang=en-US))
3. **Removal:** enable **Remove On Sleep** / removal-on-break (scale-shrink then delete small pieces after N seconds) in the GC's Removal settings; tune "max sleep time" and removal duration ~2–5 s for debris level, never for level-0 chunks. Known caveats: Remove-on-Sleep wasn't recorded by Cache Manager (5.3 report), and a 5.7.1 report shows interaction issues after removal-on-break, so test on your version. ([Epic forum 5.3](https://forums.unrealengine.com/t/ue5-3-2-chaos-destructions-remove-on-sleep-not-recorded-by-cache-manager/1500649), [Epic forum 5.7.1](https://forums.unrealengine.com/t/unable-to-interact-with-geometry-collection-after-use-removal-on-break-utilitie/2692833/7))
4. **Clustering and piece budgets:** props 10–25 pieces; buildings ≤ ~300 active pieces per collapse; deeper levels only break near the impact (Propagation Depth 1–2).
5. **Cache big set-pieces:** use **Chaos Caching** (`AChaosCacheManager` records; `AChaosCachePlayer` = manager with `bCanRecord=false`; `UGeometryCollectionCache`) for scripted collapses (dam, tower, mountain-face) so they cost playback, not simulation. ([hzfishy notes](https://notes.hzfishy.fr/Unreal-Engine/Physics/Chaos/Destruction/Geometry-Collection-Cache), [UGeometryCollectionCache 5.7 API](https://dev.epicgames.com/documentation/en-us/unreal-engine/API/Runtime/GeometryCollectionEngine/UGeometryCollectionCache), [AChaosCacheManager](https://dev.epicgames.com/documentation/unreal-engine/API/Plugins/ChaosCaching/Chaos/AChaosCacheManager?lang=en-US)). Third-party "Chaos Cache to Animation" can bake to skeletal animation for even cheaper playback ([forum](https://forums.unrealengine.com/t/uecinema-chaos-cache-to-animation-bake-chaos-destruction-into-skeletal-mesh-animation/2834944)). "Geometry Cache" (Alembic-style `UGeometryCacheComponent`) is the cinematic-only alternative.
6. **Budget per frame:** cap new breaks per frame (e.g., 8 GC strain events/frame; queue the rest), cap simultaneously simulating GCs (e.g., 40), and stop simulating anything beyond ~80 m from the camera (Sleep).
7. **Measure:** `stat unit`, `stat chaos`, `stat physics`, Unreal Insights traces (MCP can drive Insights in 5.9).

### 3.7 Voxel Plugin 2 for terrain (Phase 2+)
- **What it is:** Voxel Plugin 2 "specifically focuses on the creation and generation of interactive terrains." Worlds are built from **stamps** (height 2D or volume 3D), generated on the fly (no baked worlds), deterministic. ([VP2 Feature Overview](https://docs.voxelplugin.com/2.0p8%20-%20v2/design-docs/overview.html))
- **Rendering:** designed around **Nanite** as the main pipeline; non-Nanite works but can hit shader limits; smooth blends use temporal jitter, so **requires TAA/TSR/DLSS**; Nanite tessellation/displacement supported (off by default). 2.0p8 adds experimental Nanite vertex dedup (≤ 40% less VRAM). ([Overview](https://docs.voxelplugin.com/2.0p8%20-%20v2/design-docs/overview.html), [2.0p8 changelog](https://docs.voxelplugin.com/resources/change-log/2.0p8-changelog)). Lumen: no Lumen-specific limitation documented; verify in a spike.
- **Runtime destruction ("boring through mountains"):** two ways ([Runtime Edits & Sculpting, EXPERIMENTAL](https://docs.voxelplugin.com/knowledgebase/blueprints/runtime-edits-and-sculpting)):
  - **Spawn stamps:** cheap to apply but re-generated as the player moves, so best for **few, large edits** (our case: tunnel bores, craters).
  - **Sculpt tools** on a `Height/Volume Sculpt Actor`: expensive to apply, no ongoing cost; use the **Async** variants to avoid hitches; disable **Enable Diffing** for runtime sculpt actors.
- **Limitations to design around** (from the same docs):
  - "Physics simulation (detecting and dropping floating or poorly supported pieces) is **not supported**." → Floating rock won't fall. Spawn **Chaos rock GCs** at the carve site for debris and avoid carving that leaves floating islands (or accept it).
  - No gameplay-effect framework (can't easily know how much terrain a `Remove Sphere` removed) → our subsystem computes "volume removed" analytically from the stamp shape.
  - Edits aren't replicated (fine for single-player). Save/load via `Get Save` / `Load from Save`.
  - Terrain only: props/buildings stay Chaos. Cubic (Minecraft-style) terrain not properly supported. Foliage goes through PCG.
- **Navmesh:** since 2.0p8 the Voxel World generates navigation wherever standard **Navigation Invokers** request it; default Voxel World collision profiles changed to **BlockAll**. ([2.0p8 changelog](https://docs.voxelplugin.com/resources/change-log/2.0p8-changelog))
- **Performance knobs:** `Max Background Tasks` (CPU cap), `Render Chunk Size` (hitching), async sculpts, invokers for collision/nav only near actors.

### 3.8 Hybrid interaction rules (Chaos ↔ Voxel)
| Concern | Rule |
|---|---|
| Damage routing | Subsystem overlap: GC components → Chaos strain; Voxel World hit (by trace channel) → carve stamp if `bAffectsTerrain` and `Power ≥ TerrainTierThreshold`; pawns → GAS damage. |
| Debris from terrain | On carve, spawn pooled rock GC chunks (3–10) at the carve rim with outward impulse; they use the `DestructionDebris` profile and Remove-on-Sleep. |
| Structures on carved ground | Anchor Fields hold buildings. After a carve under a building, run a support check (trace down from anchor points); if unsupported, release anchors and apply strain → collapse. |
| Collision | Voxel collision is cooked async, so expect a short delay after carve. Don't let the player fall through: carve visual and collision in the same frame only for small edits; for big bores, play a VFX/dust cover for ~0.2–0.5 s. |
| Navigation | RecastNavMesh **Runtime Generation = Dynamic** (or Dynamic Modifiers Only for Chaos-only zones); Chaos rubble that `Can Ever Affect Navigation` = false (small debris), true for big chunks; rebuild only dirty tiles. Full rebuilds are CPU-heavy. ([Bugnet navmesh](https://bugnet.io/blog/how-to-fix-unreal-navmesh-runtime-generation-not-updating), [Lancarse blog on dynamic navmesh cost](https://www.lancarse.co.jp/blog/2026/03/13/%e3%80%90ue%e3%80%91%e5%8b%95%e7%9a%84navmesh%e3%82%92%e6%89%b1%e3%81%86%e3%81%a8%e3%81%8d%e3%81%ae%e6%b3%a8%e6%84%8f%e7%82%b9/)) |
| Persistence | World state = list of `FDestructionRecord` (GC id + broken state / voxel save blob). Phase 1: no persistence (zone reset on reload) is acceptable. |

### 3.9 Lesson from Crackdown 3 (read this twice)
Crackdown 3 ran **Havok in Azure ("the equivalent of 12 Xbox Ones")** for full destruction, **only in the multiplayer Wrecking Zone**. The campaign stayed client-side and limited because (1) "if you're the hero trying to save a city, it feels wrong to go around blowing up the city," and (2) in a vertical/platforming game, "once you blow up a building… it's not coming back." ([GamesBeat interview with Joseph Staten](https://gamesbeat.com/crackdown-3-creative-director-interview-how-microsofts-cloud-makes-the-wrecking-zone-so-destructible/2/), [Windows Central](https://www.windowscentral.com/inside-crackdown-3s-azure-cloud-powered-destruction)) **Our answers:** (1) the morality system *makes* that tension the point; (2) zones regenerate between missions (the Light faction rebuilds; the Dark faction leaves scars), and traversal never depends on destructible geometry.

---

## 4. POWER SYSTEM & TALENT TREE DESIGN

### 4.1 Fiction → mechanics
Genetic alteration lets the hero's **consciousness bias quantum outcomes** in nearby matter ("semi-realistic": framed as probability/energy manipulation, not magic). It shows up as four **schools**:
| School | Fantasy | Primary destruction verb | Signature Phase-1 move |
|---|---|---|---|
| **Earth** | mass, density, seismic | crush/shatter, carve (terrain) | Ground Slam (radial strain) |
| **Air** | pressure, velocity | push/topple, cut (pressure blades) | Wind Gust (cone impulse) |
| **Fire** | heat, plasma | melt/weaken (lowers material threshold over time), explode | Plasma Blast (projectile + radial) |
| **Water** | flow, hydraulic force | erode, flood, hydraulic punch | Hydro Ram (line impulse) |
Hybrids: picking two schools unlocks **Fusion** abilities (e.g., Earth+Fire = Magma; Air+Water = Storm). Phase 1 ships **Earth + Air only**.

### 4.2 What to borrow from the references
| Game | Mechanic | What we take |
|---|---|---|
| **The Force Unleashed** | Each level grants **1 Force Point, 1 Talent Point, 1 Combo Point**; each power has **3 ranks**: Rank 1 base, Rank 2 adds **charge** (bigger, wider), Rank 3 adds a **new property** (multi-target arcs, bonus burst). ([SuperCheats upgrade guide](https://www.supercheats.com/guides/star-wars-the-force-unleashed/force-upgrades)) | Three currencies; ranks that change *shape*, not just numbers. Rank 2 = charge, Rank 3 = new dimension. |
| **inFamous: Second Son** | **5 karma ranks per side** (Good: Protector → True Hero; Evil: Thug → Infamous); Good powers focus on **precision/non-lethal**, Evil on **AoE and destruction**; some powers locked to karma; visuals change with karma. ([StrategyWiki](https://strategywiki.org/wiki/InFAMOUS_Second_Son/The_Karma_System)) | Light/Dark tiers gate exclusive talents; Light = control/precision/protection, Dark = raw AoE/terrain-scale devastation. |
| **Crackdown** | **5 skills, 0→4 stars, you level a skill by using it** ("skills for kills"); each star is a visible jump; level-ups are a spectacle; agility orbs reward exploration. ([Team Respawn retrospective](https://www.teamrespawn.net/blog/posts/crackdown-1-review/), [Crackdown Wiki: Level](https://crackdown.fandom.com/wiki/Level)) | Use-based XP per school; level-up VFX burst; collectible "Resonance Shards" placed on rooftops/peaks. |
| **Prototype** | **Evolution Points** from kills, missions, collectibles buy upgrades. ([Prototype Wiki](https://prototype.fandom.com/wiki/Evolution_points)) | XP from destruction + objectives. |
| **Hulk: Ultimate Destruction** | "Unstoppable Freight Train of Annihilation"; 150+ moves across locomotion/combat/specials; strong traversal from minute one. ([Eurogamer producer interview](https://www.eurogamer.net/i-hulkultimatedestruction-050905), [Eurogamer lead designer interview](https://www.eurogamer.net/i-incrediblehulk-may2005)) | Give great traversal early; grow destruction, not mobility basics. |

### 4.3 The exponential curve (early-steep)
**Power (strain units) at level L:** `P(L) = P(L-1) × g(L)`, `P(1) = 100`, with a piecewise growth rate:
| Levels | g (per level) | Design intent |
|---|---|---|
| 1–10 | **1.35** | "God-mode feeling arrives early": ×15 in the first ~2 hours |
| 11–25 | 1.12 | steady climb through concrete |
| 26–40 | 1.08 | metal and armored |
| 41–50 | 1.05 | mastery; talents/fusions carry the rest |

Computed base punch strain (before talents/charge):
| Level | 1 | 3 | 5 | 6 | 8 | 10 | 13 | 15 | 20 | 21 | 25 | 30 | 37 | 40 | 50 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P(L) | 100 | 182 | 332 | 448 | 817 | 1,489 | 2,092 | 2,625 | 4,626 | 5,181 | 8,152 | 11,978 | 20,529 | 25,860 | 42,123 |

**Effective strain** = `P(L) × AttackMult × ChargeMult × TalentMult × ElementVsMaterialMult`
- AttackMult: jab 0.6, heavy punch 1.0, kick 1.2, hand blast 0.8 (ranged), slam 1.5 (AoE, uses falloff)
- ChargeMult: 1.0 → **3.0** over 1.5 s hold (Force Unleashed Rank-2 pattern)
- TalentMult: product of "augment" talents (×1.5, ×2…)
- ElementVsMaterial: Fire vs metal ×1.5 after 1 s heat-up; Air vs glass ×2; Earth vs concrete/rock ×1.5; Water vs wood/soil ×1.25

**Material unlock timeline (heavy punch, no charge / full charge ×3):**
| Material (L0 threshold) | Breaks with charged hit at | Breaks with plain hit at | Approx. play time |
|---|---|---|---|
| Glass (150) | L1 | L3 | minute 1 |
| Wood (1,000) | L5–6 (332×3 ≈ 1,000) | L9–10 | 15–40 min |
| Concrete (3,500) | L10 (1,489×3) | L18–19 | 1.5–4 hrs |
| Metal (12,000) | L20 (4,626×3) | L30–31 | 4–8 hrs |
| Armored (20,000+) | L24–25 | L37 | late |
| **Terrain carve** | gated by **Earth rank / ultimate**, not raw P | — | Act 2 small craters, Act 3 tunnels |
The charge gives a "preview" of the next tier ~5–10 levels early. That's how god-mode arrives *early* without breaking the curve.

**Radius & dimension scaling (from energy):** blast/carve radius scales with the **cube root of energy** (volume ∝ energy): `R = R0 × (Strain / S0)^(1/3)`. Example: `R0 = 150 cm at S0 = 100` → L10 ≈ 3.4 m, L25 ≈ 6.5 m, L50 ≈ 11.2 m for a plain slam. "Add a dimension" talents multiply R directly (×2 R = ×8 volume, which feels huge). Terrain **Tunnel Bore** (Earth ultimate) = capsule stamp radius 3–10 m, length 30–300 m by rank.

### 4.4 Talent tree structure
Each school tree: **3 tiers × 3 columns**, plus a capstone. Two talent kinds, exactly as Charlie described:
| Kind | Example (Air: Wind Gust) | Math |
|---|---|---|
| **Augment** (multiplies) | "Gale Force: Gust strain ×2" | TalentMult ×2 |
| **Dimension** (adds a new axis) | "Cyclone: Gust becomes a 3 s vortex that lifts debris and re-applies 25% strain/s" / "Twin Fronts: Gust is ×2 width, ×2 range" | new behavior or ×2 on R/shape |
Rules: (1) every tier must contain ≥ 1 Dimension talent (they're what make the power *feel* different); (2) Augments cap at ×8 total per ability so the curve stays the main driver; (3) **Light/Dark exclusive** talents unlock at morality ranks 2/4 (inFamous pattern): Light gets *precision, shielding, rescue, rebuild*; Dark gets *AoE, terrain, fear, life-drain*.
Currencies (Force Unleashed pattern): **Power Points** (raise ability ranks), **Talent Points** (talents), **Technique Points** (combos/melee strings).

### 4.5 Implementation (GAS)
- `UHeroAttributeSet`: `PowerLevel`, `BaseStrain`, `Energy`, `MaxEnergy`, `Health`, `LightAlignment`, `DarkAlignment`.
- `UDA_PowerCurve` (Data Asset): `UCurveFloat* StrainByLevel` (bake the table above), XP thresholds.
- Each ability = `UGameplayAbility` subclass in C++ (`UGA_HeavyPunch`, `UGA_HandBlast`, `UGA_GroundSlam`, `UGA_WindGust`) with tunables in `UDA_AbilityTuning`. Talents = `UGameplayEffect` modifiers + gameplay tags (`Talent.Air.Cyclone`) checked by abilities.
- **Feel layer** (Mortal Shell 2 / Gears punchiness): hit-stop 40–120 ms scaled by effective strain, camera shake via `UCameraShakeBase` / `ClientStartCameraShake`, controller rumble, short FOV punch, root-motion lunge into target (soft lock-on), slow-mo (0.2–0.4 s at 0.25×) only on "tier-breaking" hits (first time a material breaks plainly). A heavy-hit **riposte/finisher** on staggered enemies (Mortal Shell 2 reference) is a strong Phase-1.5 add.

### 4.6 Enemy and faction-agent scaling
- **Humans** (soldiers, PMCs): fixed-tier, use cover (Gears DNA), die or get subdued (morality hook).
- **Faction superhumans (AI agents)**: share the player's GAS abilities and power curve, offset by ±3 levels; Light agents prioritize civilians/shielding, Dark agents prioritize damage and use terrain abilities. Use **State Tree** for high-level modes (Patrol / Engage / Protect / Rampage). Their destruction goes through the same `UDestructionSubsystem`, so world damage is consistent.

---

## 5. NARRATIVE STRUCTURE & MORALITY SYSTEM

### 5.1 Theme
In-game power is a stand-in for **humanity's power from AI**. The question isn't *how to gain power* but **what to do with it once it's effectively unlimited**. Charlie's apologetics framing: power is morally neutral as a capacity, but **its use reveals the user's ultimate allegiance**. The game should *ask good questions* (Koukl-style: "What do you mean by that? How did you come to that conclusion?") rather than preach. Let each faction make its best case.

### 5.2 Factions
| | **The Builders (Light)** | **The Ascendancy (Dark)** |
|---|---|---|
| Philosophy | Power is a stewardship given by **the Giver**; use it so *everyone* flourishes, including yourself | No transcendent code; power is its own justification; people are means to ends |
| Chain metaphor | **Become a link in the chain**: gain the strength of the whole chain (relational power) | **Melt the chain into one big link**: absorb others' power (personal power) |
| What they do with power | Raise cities, cure diseases, terraform responsibly | Control, extortion, geo-engineered disasters (earthquakes, hurricanes, tsunamis via mountain destruction) |
| Followers | Loyal from shared purpose; come back to help you in Act 3 | Loyal only while it pays; **betray when you weaken** |
| Gameplay identity | Precision, protection, rebuild mechanics, team-ups with Light agents | Maximum AoE, terrain-scale abilities, intimidation, fear spreading |
| Visual/audio | Clean whites/golds, warm light, harmonic tones | Desaturated, red/orange emissives, distorted low end |

### 5.3 Morality mechanics
- Two meters, not one slider: **Light (0–100)** and **Dark (0–100)**, each with **5 ranks** (inFamous pattern). Rank thresholds 10/25/45/70/100. Exclusive talents at ranks 2 and 4.
- **Inputs:** story choices (large ±), civilian casualties (Dark +), protecting/rescuing (Light +), infrastructure destruction ledger (hospital/water/power = Dark ++), subdue vs kill.
- **Systemic "Weight of Power":** every ability's destruction runs through a **collateral ledger** (`UMoralitySubsystem`) that counts civilians harmed, critical structures destroyed, and terrain scarred. That makes destruction morally legible. (Crackdown 3's "it feels wrong to blow up the city" problem becomes the theme.)
- **Dilemma design ("100 to save 10,000"):** each major dilemma offers (a) the Ascendancy utilitarian shortcut with a big immediate power/money reward, (b) the Giver's-code path that's **harder now** but pays relationally later (followers, Light agents, rebuilt districts), and sometimes (c) a costly **third way** that only exists if you invested in relational power. Never make Light strictly weaker; make it **slower and more interdependent**.
- **Consequence persistence:** Dark choices leave permanent world scars (carved mountains, flooded districts) that change traversal and AI; Light choices rebuild districts (new rooftops/traversal, allies).

### 5.4 Three-act skeleton
1. **Act 1 — Awakening:** experimental gene-therapy accident; first powers; both factions approach. Tutorial zone: wooden shantytown + quarry. Dilemma 1 (small): save a trapped crew vs. chase the thief with the serum.
2. **Act 2 — Allegiance:** working for one faction (or playing both). City district + industrial port (warehouses). Dilemma 2: divert a flood into a poor district to save the financial core.
3. **Act 3 — Unlimited:** god-tier powers; the Ascendancy's mountain-destroying weather project. Final dilemma: absorb the whole chain (become the single link, Dark ending) or give power back into the chain (Light ending). Twist: the player has to *choose limits* at the moment they need none.

### 5.5 Data
`UDA_Dilemma` (prompt, options, alignment deltas, rewards, world-state flags), `UMoralitySubsystem` (ledger + ranks + broadcast `OnRankChanged`), world-state flags in a `USaveGame`. **Phase 1:** only the ledger + one test dilemma + rank UI.

---

## 6. AUDIO DESIGN SPEC

### 6.1 The impact recipe (every hit)
| Layer | Freq / time | Role | Scales with |
|---|---|---|---|
| **Transient (contact)** | first **10–30 ms**, high freq | tells the brain *when* it hit | material |
| **Body (texture)** | **~300 Hz–3 kHz** | tells the brain *what* it hit (wood crack vs concrete crunch) | material + size |
| **Weight (sub)** | **~40–90 Hz** sine/sub drop | physical heft | mass × velocity (energy) |
| **Tail (space)** | 0.3–3 s reverb/debris rain | where and how big | size + environment |
(Frequency bands from [EffectsLibrary impact layering guide](https://effectslibrary.org/guides/sound-layering-cinematic-impacts-guide); also see [Soundi game SFX tips](https://soundi.si/en/guide/sfx-design-tips.html).) Rule: protect the transient. Don't stack lows that smear the attack, and duck everything else 3–6 dB for ~150 ms on tier-breaking hits.

### 6.2 Red Faction: Guerrilla's destruction audio model (adopt directly)
From Volition's audio team (Kate Nelson et al.): every object maps to a **core destruction material** (all metal = "steel", rock/concrete = "concrete"). Sounds are triggered as **[Material] + [Shape] + [Size] + [Event]** (e.g., "Steel + Sheet + Large + Impact", "Concrete + Solid + Small + Roll"). **Size is computed at event time from mass × velocity → energy**, with designer-set energy thresholds for small/medium/large; events are impact vs roll (moving horizontally + rotating); **volume attenuated by velocity**; **playback limited** so the mix doesn't swamp; balancing asset variety vs memory was a constant fight. ([Designing Sound: Audio Implementation Greats #6](https://designingsound.org/2010/04/01/audio-implementation-greats-6-physics-audio-part-1/)) RFG also used audio/visual creaks as **warnings that a structure is close to collapse**, which "took the system from a neat tech demo" to tension. Do this too.
*Hulk: Ultimate Destruction:* no public audio postmortem was found. Its design lesson (feel like an "Unstoppable Freight Train of Annihilation") is captured in `4.2. ([Eurogamer](https://www.eurogamer.net/i-hulkultimatedestruction-050905))

### 6.3 Event taxonomy
`Destr_[Material]_[Shape]_[Size]_[Event]` with Material ∈ {Glass, Wood, Concrete, Metal, Rock, Soil}, Shape ∈ {Solid, Sheet, Pole}, Size ∈ {S, M, L, XL}, Event ∈ {Impact, Break, Roll, Slide, Collapse, Creak}. Plus `Power_[School]_[Ability]_[Phase]` (Charge, Release, Hit) and `Body_[Character]_[Hit]`.
Energy-to-size (start values, tune by ear): **E = ½·m·v²** (kg, m/s) with S < 500 J, M < 5 kJ, L < 50 kJ, XL ≥ 50 kJ. Chaos break/collision events supply mass, velocity, location via `OnChaosBreakEvent` / `OnChaosPhysicsCollision` (enable `bNotifyBreaks` / collision notifies on the GC component).

### 6.4 Middleware decision
| | **MetaSounds (UE built-in)** | **Wwise** | **FMOD** |
|---|---|---|---|
| Cost | Free | Free ≤ $250k budget; Pro $8k | Free (< $200k revenue & < $600k budget) or $2k; Basic $6k |
| UE 5.9 support | Native | Integrations up to UE 5.8 (Dec 2026) | Check current integration |
| Strengths | No integration risk, procedural graphs, Python-scriptable in 5.9, Unreal MCP has a MetaSounds toolset | **HDR audio** (loudness-driven auto-mix), RTPCs, robust **Playback Limit** / voice management, profiler | Easy event/parameter model, fast to learn |
| Use for | **Phase 1 and probably ship** | If mixes get dense (100s of debris voices) | Alternative to Wwise |
Sources: [Audiokinetic pricing](https://www.audiokinetic.com/pricing/for-games/), [FMOD licensing](https://www.fmod.com/licensing), [Wwise HDR & voice pipeline](https://www.audiokinetic.com/library/2026.1.5_9357/?source=Help&id=hdr_and_wwise_voice_pipeline), [Wwise playback limits](https://www.audiokinetic.com/library/edge/?source=Help&id=limiting_object_playback_instances), [UE Sound Concurrency](https://docs.unrealengine.com/5.3/en-US/sound-concurrency-reference-guide/), [MetaSounds reference](https://docs.unrealengine.com/documentation/en-us/unreal-engine/metasounds-reference-guide-in-unreal-engine).

**Phase 1 MetaSounds implementation:**
- One MetaSound Source per material family, inputs: `Energy (float 0–1 normalized)`, `SizeClass (int)`, `Event (int)`, `Distance`. Inside: randomized wave players for transient/body/sub/tail; Energy drives sub gain, low-pass cutoff, pitch (−2 to +1 semitones, bigger = lower) and tail length. This is the RTPC equivalent.
- **Sound Concurrency** assets: `SC_Debris` max 12 voices, resolution *Stop Quietest*; `SC_Impacts` max 6; `SC_PowerHits` max 4 never stolen. Plus a cooldown per material/location (e.g., ≥ 60 ms per 2 m cell) so 300 pieces don't trigger 300 sounds.
- **Mix:** a "Hero Hit" submix with a sidechain-style duck on ambience and debris; a "Sub" bus with limiter; HDR-style rule: the loudest event class (tier-breaking hit, collapse) temporarily pushes others down.
- Distance: add a delayed far-field "boom" layer for XL events > 100 m (speed-of-sound delay ~2.9 ms/m, capped at 1 s). It sells scale enormously.

---

## 7. VISUAL STYLE GUIDE

### 7.1 What makes each reference look the way it does
| Reference | Technical/art signature | Source |
|---|---|---|
| **Gears of War (E-Day, 2026, UE5)** | "Destroyed beauty"; hardware **Lumen** GI/reflections on all platforms; **MegaLights** (thousands of shadowed lights: street lamps, muzzle flashes) at 60 fps; Nanite skinning for 300k-tri characters; gore/dirt accumulation in shaders; dynamic cover debris, glass fracturing along impact lines; GPU particle debris; motion matching; **TSR** upscaling (~936p→4K in 60 fps mode on Series X) | [Digital Foundry: Inside Gears of War: E-Day](https://www.digitalfoundry.net/features/inside-gears-of-war-e-day-how-the-coalition-and-epic-pushed-console-visuals-to-new-heights), [Epic dev interview](https://www.youtube.com/watch?v=0WlGEWk7TPU) |
| **Crackdown 3** | "Living graphic novel", mantra **"subtlety is not our friend"**: bold saturated color, over-the-top explosions, everything the player does should feel heroic; Havok destruction in Azure for Wrecking Zone | [Gamereactor: Dave Johnson](https://www.gamereactor.eu/crackdown-3-trying-to-embody-the-living-graphic-novel/), [GamesBeat](https://gamesbeat.com/crackdown-3-creative-director-interview-how-microsofts-cloud-makes-the-wrecking-zone-so-destructible/2/) |
| **inFamous Second Son** | Physically based renderer with energy conservation; very clean 1080p image with modified **SMAA T2x**; rain-soaked materials with screen-space reflections + cubemaps; **tens of thousands of individually lit GPU particles**; powers as "another character": curl/simplex noise constrained to shapes, ribbons, emission from a low-res particle mesh of the hero, **embers lead / smoke follows** to convey weight | [Digital Foundry vs inFamous SS](https://www.digitalfoundry.net/articles/digitalfoundry-2014-vs-infamous-second-son), [fxguide: Matt Vainio](https://www.fxguide.com/fxfeatured/art-directing-effects-for-infamous-second-son/), [GDC Vault: Engine Postmortem](https://www.gdcvault.com/play/1020399/Engine-Postmortem-of-inFAMOUS-Second), [RedGamingTech breakdown](https://redgamingtech.com/infamous-second-son-engine-postmortem-analysis-breakdown/) |

### 7.2 Our blend: "Grounded grit, heroic color, clean image"
- **World (Gears):** realistic PBR, heavy wear/dirt, grime decals, rubble; mid-contrast, slightly desaturated environments.
- **Powers (inFamous + Crackdown):** saturated, emissive, readable from 100 m; each school has a color key (Earth amber/ochre, Air cyan-white, Fire orange-magenta, Water teal); Light alignment shifts toward gold/white, Dark toward crimson/black.
- **Image (inFamous):** clean, low-noise, no smeary AA; strong silhouettes.

### 7.3 UE5 settings (starting points)
| Area | Setting |
|---|---|
| GI/Reflections | **Lumen**; use Hardware RT if targeting RTX-class PC (Gears went HW-only); else Software Lumen. Lumen reflections ON for wet surfaces. |
| Lights | **MegaLights** for dense night districts (muzzle flashes, power emissives casting light); faster in 5.9 per release coverage. |
| Geometry | **Nanite** for all static meshes and Voxel terrain; GCs can render via Nanite in recent versions, so test perf both ways. |
| AA/upscale | **TSR** (r.AntiAliasingMethod=4); Screen Percentage 67–100 by quality tier; sharpen lightly. Voxel blends *require* temporal AA. |
| Post | ACES filmic tonemapper; per-zone **Post Process Volume** LUT/color grading; Bloom moderate (powers glow, world doesn't); Exposure: manual min/max range to avoid pumping during explosions; light film grain 0.1–0.2; chromatic aberration 0–0.1 only on big hits. |
| VFX | **Niagara GPU** sims for debris/dust/embers; Niagara "Chaos Destruction Listener" style setup to spawn dust from GC break data; ribbons for Air/Water trails; curl-noise constrained to shapes for power "personality". Optional **Niagara Fluids** for hero set-pieces (Epic tutorial). |
| Weather | Volumetric clouds + fog; wet-material parameter collection (Second Son-style rain). 5.9's experimental **Dynamic Wind** reacts to explosions; try it for Air school. |
| Camera | Third-person, 70–80° FOV, shoulder offset (Gears), FOV kick +5° on charge release. |

### 7.4 Zones that "enable the player experience"
Phase-by-phase zones are built from the **material tier** the player can break *at that moment*: early zones are mostly wood and glass so every swing pays off; a few concrete/metal "teaser" structures show the next goal (Crackdown's visible-but-unreachable agility orbs, translated to destruction).

### 7.5 Open sandbox level design for destruction zones
- **World Partition:** one persistent level split into a runtime grid of streamable cells loaded by distance from streaming sources (the player). Use **Data Layers** for state variants (district *intact* / *damaged* / *rebuilt by Builders* / *scarred by Ascendancy*). ([World Partition docs](https://docs.unrealengine.com/world-partition-in-unreal-engine/), [Data Layers](https://docs.unrealengine.com/world-partition---data-layers-in-unreal-engine/)) Use PCG with World Partition for rubble/foliage scatter ([Epic 5.9 doc](https://dev.epicgames.com/documentation/unreal-engine/using-pcg-with-world-partition-in-unreal-engine?lang=en-US)).
- **Streaming + destruction rule:** when a cell unloads, broken GCs inside it are **not** simulated. On reload, restore from the `FDestructionRecord` list (broken = spawn rubble mesh/cached end pose, not a re-simulation). Phase 1 skips this (single small map).
- **Zone gating by material** (the world as a power meter):
| Zone | Dominant materials | Gate | Perf strategy |
|---|---|---|---|
| Z1 Shantytown & quarry (tutorial) | wood, glass, loose rock | none | small GCs, 10–25 pieces |
| Z2 Suburb/commercial strip | wood frame + light concrete | Power L8 or story | modular wall GCs |
| Z3 Industrial port | concrete, sheet-metal warehouses | L15 | warehouse = ~20 modular GCs + cached roof collapse |
| Z4 Downtown | reinforced concrete, steel, glass towers | L25 + faction | towers mostly partial destruction (façades/floors), full collapse only scripted + cached |
| Z5 Mountains & dam | Voxel terrain + rock GCs | Earth rank 3 / Act 3 | voxel stamps, few big edits |
- **Destruction density budget:** ≤ 1 "big collapse" active at a time; ≥ 50 m between full-collapse buildings; debris auto-cleanup outside 80 m; "rubble proxies" (static Nanite rubble meshes) replace simulated piles after they sleep.
- **Traversal never depends on destructible geometry** (Crackdown 3 lesson). Critical paths use indestructible landmarks or regenerate.
- **Civilians & morality:** civilian density per zone is a design knob: high-density zones make Dark choices *visible*.

---

## 8. CLAUDE CODING WORKFLOW & PROJECT STRUCTURE

### 8.1 Division of labor
| Claude (C++) | Charlie (Editor/Blueprint/Data) |
|---|---|
| Subsystems, GAS abilities/attributes, destruction routing, AI tasks, save system, perf tooling | Tuning Data Assets & curves, placing GCs, building greybox zones, feel-testing, Blueprint children for VFX/SFX hookups |
Rule: **C++ base class + Blueprint child** for anything with visuals (`AHeroCharacter` → `BP_Hero`; `UGA_GroundSlam` → `GA_GroundSlam_BP` for Niagara/sound refs).

### 8.2 Folder structure
~~~
/SuperheroGame/                 (Git repo root)
  CLAUDE.md                     project memory (short!)
  CLAUDE.local.md               Charlie's personal prefs (gitignored)
  SPEC.md                       current milestone spec + acceptance criteria
  .claude/skills/               team procedures (e.g., add-ability/SKILL.md, add-destructible/SKILL.md)
  .mcp.json                     generated by ModelContextProtocol.GenerateClientConfig ClaudeCode
  .gitattributes                Git LFS rules (*.uasset, *.umap, *.wav, *.fbx, *.png ...)
  SuperheroGame.uproject
  Config/                       DefaultEngine.ini, DefaultGame.ini, DefaultInput.ini
  Source/SuperheroGame/
    Core/          GameMode, GameInstance, PlayerController, SaveGame
    Character/     AHeroCharacter, AEnemyCharacter, animation helpers
    Abilities/     UHeroAttributeSet, UGA_* abilities, GameplayEffects, tags
    Destruction/   UDestructionSubsystem, FDestructionRequest, material DA, field pool
    Power/         UPowerProgressionComponent, UDA_PowerCurve, talents
    Morality/      UMoralitySubsystem, UDA_Dilemma
    Audio/         UImpactAudioSubsystem (event→MetaSound params)
    AI/            State Tree tasks, perception, faction logic
    UI/            HUD widgets (C++ base)
  Content/
    _Game/Maps/        L_TestRange, L_Sandbox_Z1
    _Game/Destruction/ GC_*, DF_* (Dataflow), DA_MaterialDestruction
    _Game/Abilities/   GA_* (BP children), GE_*, DA_AbilityTuning_*
    _Game/Audio/       MS_* MetaSounds, SC_* concurrency
    _Game/VFX/         NS_* Niagara systems
    _Game/Characters/  Hero, Enemies
  Tests/            automation tests (FAutomationTestBase / Functional Tests)
~~~
Naming: UE standard prefixes (`BP_, GA_, GE_, DA_, GC_, NS_, MS_, SC_, M_, MI_, L_`).

### 8.3 CLAUDE.md template (keep it short; Anthropic's guidance)
Anthropic's Claude Code best practices: keep `CLAUDE.md` **short** and only include what Claude can't learn from the code (exact build/test commands, env quirks); put personal prefs in `CLAUDE.local.md`; put procedures in **skills** (`.claude/skills/<name>/SKILL.md`); hard rules that must never be broken belong in **hooks**, not in shouty CLAUDE.md lines; write a **SPEC.md** then start a fresh session to build from it; give Claude a way to **verify its own work**. ([Claude Code best practices](https://code.claude.com/docs/en/best-practices), [Using CLAUDE.md files](https://claude.com/resources/articles/using-claude-md-files))
~~~markdown
# SuperheroGame — CLAUDE.md
- Engine: UE 5.9 (Launcher build) at <ENGINE_PATH>. C++ project, module SuperheroGame.
- Build (editor closed or Live Coding off): "<ENGINE_PATH>/Engine/Build/BatchFiles/Build.bat" SuperheroGameEditor Win64 Development -Project="<REPO>/SuperheroGame.uproject" -WaitMutex
- Run automation tests: UnrealEditor-Cmd.exe <REPO>/SuperheroGame.uproject -ExecCmds="Automation RunTests SuperheroGame; Quit" -unattended -nullrhi
- Tunables go in Data Assets (DA_*), never hard-coded.
- All destruction goes through UDestructionSubsystem::ApplyDestruction.
- Abilities are GAS UGameplayAbility subclasses in Source/SuperheroGame/Abilities.
- Unreal MCP: http://127.0.0.1:8000/mcp. Save before/after bulk editor changes.
- Current milestone: see SPEC.md. Don't start work outside it.
- Ask before adding plugins or changing engine version.
~~~

### 8.4 Letting Claude "see" the editor: Unreal MCP (UE 5.8+, expanded in 5.9)
- Enable plugins **Unreal MCP** (`ModelContextProtocol`) and **All Toolsets** (`AllToolsets`, off by default; without it the server exposes no tools). Server default **http://127.0.0.1:8000/mcp**; start with `ModelContextProtocol.StartServer` or Editor Preferences → Agentic Workflows → Model Context Protocol → Auto Start Server. Generate config: `ModelContextProtocol.GenerateClientConfig ClaudeCode` → `.mcp.json`. Install Epic's **`unreal-engine-skills-for-claude-code`** plugin from the official Claude plugin marketplace (v3.1.2 as of Dec 4, 2026); it adds the `unreal-mcp` skill, a SessionStart hook for UE conventions, and safety rules (save before/after bulk changes, serial execution, compile-wait guards). ([ZenoLab setup guide](https://zenolab.app/blog/claude-code-unreal-engine-plugin/), [Claude marketplace: Unreal Engine Skills](https://claude.com/marketplace/plugins/unreal-engine-skills-for-claude-code))
- In 5.9 agents can see **viewport screenshots**, profile CPU/GPU (linked to the asset responsible), drive **Unreal Insights**, and use toolsets for source control, World Partition/Data Layers, navigation, MetaSounds, Niagara, Blueprints, GAS. **Unreal Assistant** can host Claude Code inside the editor. All **Experimental**: try on a copy and commit before agent sessions. ([CG Foundry](https://cgfoundryart.com/guides/unreal-engine-5-9-new-features), [PatchBot/Epic](https://patchbot.io/games/unreal-engine/articles/2638-59-released))
- **Without MCP** Charlie hands Claude: Output Log/compile errors (copy-paste), screenshots of Details panels, `stat unit`/`stat chaos` numbers, asset reference paths (right-click → Copy Reference).

### 8.5 Iteration loop (each feature)
1. Charlie describes the feel goal in plain words + reference ("punch should feel like Mortal Shell 2 riposte").
2. Claude writes/updates **SPEC.md** section: classes, data assets, test steps, acceptance criteria. Charlie approves.
3. Claude implements in C++ (+ creates BP children/DA via MCP if connected), compiles, runs automation tests.
4. Claude gives a **"How to test" list** (map, keys, expected result, perf target).
5. Charlie plays, tunes DA values, reports. Claude logs learned rules to CLAUDE.md.
6. Commit: `feat(destruction): radial slam strain + DA tuning`. Tag milestone builds.

### 8.6 Source control
**Git + Git LFS** on GitHub (track `*.uasset *.umap *.fbx *.wav *.png *.exr` via LFS; enable file locking for `.umap`). Ignore `Binaries/ Intermediate/ Saved/ DerivedDataCache/ .vs/`. Perforce is the industry standard for large binary teams; Epic's new **Lore** plugin (Experimental in 5.9) is an option to watch. Commit before every Claude MCP session (rollback safety).

---

## 9. PHASE 1 MVP SCOPE (build this FIRST)

**Goal:** a 10–15 minute playable slice that proves *weight + exponential growth + material-tier destruction*. One map, two schools (Earth, Air), melee + hand blast, three material tiers fully working, a fourth teased.

**Out of scope for Phase 1:** Voxel terrain, open-world streaming, full narrative, Wwise, multiplayer, faction superhuman AI, save/load of destruction, character art beyond the UE mannequin/MetaHuman placeholder.

| # | Milestone | Deliverables | Acceptance criteria |
|---|---|---|---|
| **M0** | Project setup (½–1 day) | UE 5.9 C++ Third Person project; Git+LFS repo; CLAUDE.md, SPEC.md; Unreal MCP connected; GAS + Chaos + Geometry Collection plugins enabled; `L_TestRange` map | Project builds from command line; editor opens; Claude can list actors via MCP; first commit pushed |
| **M1** | Hero & melee feel | `AHeroCharacter` with GAS; `UGA_LightAttack` (3-hit string), `UGA_HeavyPunch` (chargeable 0–1.5 s), `UGA_Kick`; hit-stop, camera shake, rumble, soft lock-on lunge; training dummies with GAS health | Heavy hit has visible hit-stop (40–120 ms) + shake; combo cancels feel responsive (< 100 ms input latency feel); 60 fps on dev PC |
| **M2** | Destruction core | `UDestructionSubsystem`, `FDestructionRequest`, `DA_MaterialDestruction` (glass/wood/concrete/metal rows), field actor pool, `DestructionDebris` collision profile, removal on sleep; 6 test GCs (window, crate, wooden wall, shack strut, concrete wall, metal door) built with Dataflow | Each GC breaks **only** when effective strain ≥ its L0 threshold (verified by an on-screen debug readout); debris never blocks player movement or camera; 30 s after a break, active rigid bodies return to baseline |
| **M3** | Powers: hand blast + Earth/Air | `UGA_HandBlast` (projectile + strain on hit), `UGA_GroundSlam` (radial strain + velocity field), `UGA_WindGust` (cone push); Energy attribute & costs; Niagara placeholder VFX per school | Slam at L10 levels a wooden shack (≥ 80% of pieces released); Gust topples crates and pushes debris without breaking concrete; all values in DAs |
| **M4** | Exponential progression | `UPowerProgressionComponent`, `UDA_PowerCurve` (table in `4.3), XP from destruction/kills, level-up VFX burst (Crackdown-style), simple talent screen with **4 talents per school** (2 Augment, 2 Dimension), cheat console `Hero.SetLevel N` | At L1 concrete is unbreakable; at L10 a charged heavy punch breaks concrete; at L20 charged breaks metal; a Dimension talent visibly doubles gust size; designer can re-tune the curve without recompiling |
| **M5** | Impact audio | `UImpactAudioSubsystem` mapping Chaos break/collision events → MetaSounds with Energy/Size/Material params; concurrency assets; creak warnings on damaged structures; power-hit duck | Wood vs concrete vs metal are distinguishable blind; 300-piece collapse never exceeds voice caps; no audible machine-gunning |
| **M6** | Sandbox slice & enemies | `L_Sandbox_Z1` (≈ 300×300 m): shantytown (10 shacks), quarry, one concrete bunker, one metal warehouse "teaser"; 2 human enemy types (rifle, brute) with State Tree/BT + dynamic navmesh; civilians (simple wander + flee) | Enemies path around fresh rubble (navmesh updates within ~1 s); civilians flee destruction; game holds **≥ 60 fps at 1440p on Charlie's PC** during a full shack collapse + 6 enemies (`stat unit` game/draw/GPU < 16.6 ms) |
| **M7** | Morality hook | `UMoralitySubsystem` ledger (civilian harm, critical structure flag), Light/Dark meters & rank UI, 1 test dilemma (save trapped workers vs. chase serum courier) with different rewards | Ledger increments correctly; dilemma changes a talent unlock; HUD shows rank change |
| **M8** | Polish & package | Main menu, pause, key rebinding, settings (scalability), packaged Win64 build | A packaged .exe runs on a second PC; 15-minute slice playable start to finish without crashes |

**Phase 2 (next):** Voxel Plugin 2 spike → terrain carve (Earth Tunnel Bore) in a mountain zone; Fire & Water schools; faction superhuman AI; World Partition multi-zone; Chaos caching for warehouse/tower collapses; riposte/finisher system; destruction persistence.
**Phase 3:** full campaign, dilemmas, Wwise evaluation, art pass, console feasibility.

---

## 10. OPEN QUESTIONS & RISKS

### 10.1 Decisions Charlie needs to make
1. **UE 5.9 + defer terrain carving (recommended)** vs **UE 5.7 + Voxel Plugin 2 now**? (`2.3)
2. Target platform/specs for Phase 1: Charlie's PC GPU? (Decides HW vs SW Lumen, MegaLights, fps budget.)
3. Lethal vs non-lethal default for human enemies (affects morality ledger tone).
4. Is the protagonist a fixed character (voiced, like Delsin) or a custom avatar?
5. Does the Dark path get a "true" ending, or is it framed as tragedy? (Theme: show the Ascendancy's best argument honestly.)
6. How literal should "the Giver" be? Allegorical vs. explicitly Christian framing changes the audience.
7. Budget: Voxel Plugin's $100k/$200k budget clause and middleware tiers only matter if the project raises money.

### 10.2 Technical risks
| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Chaos perf collapse with many simultaneous breaks | High | High | Piece budgets, strain event queue, sleep/disable fields, removal, caching for set-pieces, rubble proxies (`3.6) |
| Voxel Plugin 2 still in preview / no UE 5.9 support | High (today) | Med-High | Defer to Phase 2; spike; fallback Geometry Script dynamic-mesh booleans or UE 5.7 branch |
| Voxel runtime edits experimental, no floating-piece physics | Certain | Med | Few big stamps, Chaos rock debris, avoid floating islands |
| Unreal MCP / Assistant experimental | Med | Med | Commit before sessions; MCP for setup/batch work, C++ in files; Claude works from logs if MCP breaks |
| Damage thresholds not propagating asset→component | Med | Med | Set thresholds on components at BeginPlay from DA (`3.2) |
| "Feel" doesn't land (floaty combat) | Med | High | M1 is feel-only; borrow Mortal Shell 2/Gears timings; iterate hit-stop/shake/audio before content |
| Exponential curve trivializes enemies | High | Med | Enemies scale on separate curve (±3 levels); late enemies use shields/armor tiers, not just HP; Dark/Light agents use same curve |
| Destroying critical traversal/quest geometry | Med | High | Crackdown 3 rule: traversal never depends on destructibles; zone reset |
| Scope creep (open world + 4 schools + morality + AI factions) | Very High | Very High | Phase gates; SPEC.md per milestone; "Ask before architecture change" |
| UE6 transition | Med (2027+) | Med | Stay on stable UE5; Epic commits to UE5 fixes; isolate engine-specific code in subsystems |
| Audio voice explosion | High | Med | Concurrency caps, per-cell cooldowns, energy-size bucketing (RFG model) |

### 10.3 Things not verified in this research (check before relying on them)
- Whether Voxel Plugin 2 releases a build for UE 5.8/5.9 (docs still say 5.6/5.7 as of this writing).
- Lumen-specific behavior on heavily edited voxel terrain (no doc found).
- FMOD's current UE 5.9 integration status (not checked).
- Exact names/locations of GC Removal properties in 5.9 (UI labels shift between versions; confirm in the GC asset Details panel).
- No public GDC audio talk for Hulk: Ultimate Destruction was found; RFG audio facts come from the Designing Sound case study.

---

## SOURCES
**Unreal Engine & Chaos**
- [Epic: Unreal Engine 5.8 is now available](https://www.unrealengine.com/news/unreal-engine-5-8-is-now-available) · [UE 5.7 announcement](https://www.unrealengine.com/news/unreal-engine-5-7-is-now-available)
- [PatchBot: UE 5.9 Released (Epic forum post)](https://patchbot.io/games/unreal-engine/articles/2638-59-released) · [CG Foundry: UE 5.9 features](https://cgfoundryart.com/guides/unreal-engine-5-9-new-features) · [GameDev.net: UE 5.9](https://gamedev.net/news/7673-unreal-engine-59-is-now-available/)
- [GameFromScratch: UE 5.9 EULA changes](https://gamefromscratch.com/unreal-engine-5-9-released-eula-changes/) · [Epic EULA change log](https://www.unrealengine.com/eula-change-log/unreal) · [Epic licensing](https://www.unrealengine.com/en-US/license)
- [Chaos Fields User Guide (5.9)](https://dev.epicgames.com/documentation/unreal-engine/chaos-fields-user-guide-in-unreal-engine?lang=en-US) · [Chaos Fields (5.2, option tables)](https://docs.unrealengine.com/5.2/en-US/chaos-fields-user-guide-in-unreal-engine/)
- [Destruction Quick Start](https://dev.epicgames.com/documentation/unreal-engine/destruction-quick-start?lang=en-US) · [Dataflow for Destruction Quickstart](https://dev.epicgames.com/documentation/unreal-engine/dataflow-for-destruction-quickstart?lang=en-US) · [Fracturing Geometry Collections](https://dev.epicgames.com/documentation/unreal-engine/fracturing-geometry-collections-user-guide?lang=en-US)
- [Epic: Chaos Destruction Optimizations (GDC 2025 breakdown)](https://dev.epicgames.com/community/learning/tutorials/a6lz/unreal-engine-chaos-destruction-optimizations) · [GDC 2025 video](https://www.youtube.com/watch?v=wPgd1J1Tf70) · [Epic tutorial: Dataflow + Niagara Fluids destruction VFX](https://dev.epicgames.com/community/learning/tutorials/mjbb/unreal-engine-procedural-fracturing-destruction-vfx-with-dataflow-niagara-fluids-and-blueprints)
- [Bugnet: Chaos not fracturing (source of brief's threshold ranges)](https://bugnet.io/blog/fix-unreal-chaos-destruction-not-fracturing) · [Forum: thresholds not reflected in components](https://forums.unrealengine.com/t/damage-thresholds-set-in-geometry-collections-are-not-reflected-in-components/2702436)
- [UGeometryCollectionCache API](https://dev.epicgames.com/documentation/en-us/unreal-engine/API/Runtime/GeometryCollectionEngine/UGeometryCollectionCache) · [AChaosCacheManager API](https://dev.epicgames.com/documentation/unreal-engine/API/Plugins/ChaosCaching/Chaos/AChaosCacheManager?lang=en-US) · [hzfishy GC cache notes](https://notes.hzfishy.fr/Unreal-Engine/Physics/Chaos/Destruction/Geometry-Collection-Cache)
- [Forum: Remove-on-Sleep vs Cache Manager](https://forums.unrealengine.com/t/ue5-3-2-chaos-destructions-remove-on-sleep-not-recorded-by-cache-manager/1500649) · [Forum: removal-on-break 5.7.1](https://forums.unrealengine.com/t/unable-to-interact-with-geometry-collection-after-use-removal-on-break-utilitie/2692833/7)
- [SideFX: Houdini Engine Chaos integration](https://www.sidefx.com/docs/unreal20.0/_chaos_integration.html) · [Equinox 2026 Houdini→GC talk](https://www.youtube.com/watch?v=kIZgL_k6ri4)
- [World Partition](https://docs.unrealengine.com/world-partition-in-unreal-engine/) · [Data Layers](https://docs.unrealengine.com/world-partition---data-layers-in-unreal-engine/) · [PCG with World Partition](https://dev.epicgames.com/documentation/unreal-engine/using-pcg-with-world-partition-in-unreal-engine?lang=en-US)
- [Bugnet: dynamic navmesh](https://bugnet.io/blog/how-to-fix-unreal-navmesh-runtime-generation-not-updating) · [Lancarse: dynamic navmesh cost (JP)](https://www.lancarse.co.jp/blog/2026/03/13/%e3%80%90ue%e3%80%91%e5%8b%95%e7%9a%84navmesh%e3%82%92%e6%89%b1%e3%81%86%e3%81%a8%e3%81%8d%e3%81%ae%e6%b3%a8%e6%84%8f%e7%82%b9/)
- [StraySpark: Mesh Terrain in 5.8](https://www.strayspark.studio/blog/mesh-terrain-ue5-8-caves-overhangs-guide) · [Forum: Mesh Terrain runtime?](https://forums.unrealengine.com/t/does-5-8-mesh-terrain-support-creation-of-a-terrain-at-runtime-in-a-packaged-build/2730244)

**Voxel Plugin**
- [VP2 docs home](https://docs.voxelplugin.com/) · [2.0p8 changelog](https://docs.voxelplugin.com/resources/change-log/2.0p8-changelog) · [Feature overview](https://docs.voxelplugin.com/2.0p8%20-%20v2/design-docs/overview.html) · [Runtime Edits & Sculpting](https://docs.voxelplugin.com/knowledgebase/blueprints/runtime-edits-and-sculpting) · [Licensing](https://docs.voxelplugin.com/resources/licensing) · [voxelplugin.com](https://voxelplugin.com/)

**Other engines**
- [Godot: Using Jolt Physics](https://docs.godotengine.org/en/stable/tutorials/physics/using_jolt_physics.html) · [Unity pricing updates](https://unity.com/products/pricing-updates) · [A+ Games: Unity pricing 2026](https://aplusgamesstudio.com/blog/unity-pricing-2026) · [RayFire 2 listing/price](https://www.gameassetdeals.com/asset/342492/rayfire-2) · [RayFire Unity thread](https://discussions.unity.com/t/released-rayfire-for-unity-runtime-demolition-and-fragmentation-plugin/742490/570)

**Audio**
- [Audiokinetic Wwise pricing](https://www.audiokinetic.com/pricing/for-games/) · [Wwise HDR & voice pipeline](https://www.audiokinetic.com/library/2026.1.5_9357/?source=Help&id=hdr_and_wwise_voice_pipeline) · [Wwise playback limits](https://www.audiokinetic.com/library/edge/?source=Help&id=limiting_object_playback_instances) · [Audiokinetic release post (X)](https://x.com/audiokinetic/status/2128619087022399525)
- [FMOD licensing](https://www.fmod.com/licensing) · [UE Sound Concurrency](https://docs.unrealengine.com/5.3/en-US/sound-concurrency-reference-guide/) · [MetaSounds reference](https://docs.unrealengine.com/documentation/en-us/unreal-engine/metasounds-reference-guide-in-unreal-engine)
- [Designing Sound: Physics Audio pt.1 (Red Faction: Guerrilla)](https://designingsound.org/2010/04/01/audio-implementation-greats-6-physics-audio-part-1/) · [EffectsLibrary: impact layering](https://effectslibrary.org/guides/sound-layering-cinematic-impacts-guide) · [Soundi: SFX design tips](https://soundi.si/en/guide/sfx-design-tips.html)

**Visual references**
- [Digital Foundry: Inside Gears of War: E-Day](https://www.digitalfoundry.net/features/inside-gears-of-war-e-day-how-the-coalition-and-epic-pushed-console-visuals-to-new-heights) · [Epic: Gears E-Day dev interview](https://www.youtube.com/watch?v=0WlGEWk7TPU)
- [Gamereactor: Crackdown 3 "living graphic novel"](https://www.gamereactor.eu/crackdown-3-trying-to-embody-the-living-graphic-novel/) · [GamesBeat: Crackdown 3 cloud destruction](https://gamesbeat.com/crackdown-3-creative-director-interview-how-microsofts-cloud-makes-the-wrecking-zone-so-destructible/2/) · [Windows Central: Crackdown 3 Azure](https://www.windowscentral.com/inside-crackdown-3s-azure-cloud-powered-destruction)
- [Digital Foundry vs inFamous: Second Son](https://www.digitalfoundry.net/articles/digitalfoundry-2014-vs-infamous-second-son) · [fxguide: inFamous SS effects](https://www.fxguide.com/fxfeatured/art-directing-effects-for-infamous-second-son/) · [GDC Vault: Engine Postmortem](https://www.gdcvault.com/play/1020399/Engine-Postmortem-of-inFAMOUS-Second) · [RedGamingTech postmortem breakdown](https://redgamingtech.com/infamous-second-son-engine-postmortem-analysis-breakdown/)

**Game design references**
- [SuperCheats: Force Unleashed upgrades](https://www.supercheats.com/guides/star-wars-the-force-unleashed/force-upgrades) · [StrategyWiki: inFamous SS karma](https://strategywiki.org/wiki/InFAMOUS_Second_Son/The_Karma_System) · [Team Respawn: Crackdown retrospective](https://www.teamrespawn.net/blog/posts/crackdown-1-review/) · [Crackdown Wiki: Level](https://crackdown.fandom.com/wiki/Level) · [Prototype Wiki: Evolution Points](https://prototype.fandom.com/wiki/Evolution_points) · [Eurogamer: Hulk UD producer](https://www.eurogamer.net/i-hulkultimatedestruction-050905) · [Eurogamer: Hulk UD lead designer](https://www.eurogamer.net/i-incrediblehulk-may2005)

**Claude workflow**
- [Claude Code best practices](https://code.claude.com/docs/en/best-practices) · [Using CLAUDE.md files](https://claude.com/resources/articles/using-claude-md-files) · [Claude marketplace: Unreal Engine Skills](https://claude.com/marketplace/plugins/unreal-engine-skills-for-claude-code) · [ZenoLab: Claude Code ↔ Unreal setup](https://zenolab.app/blog/claude-code-unreal-engine-plugin/) · [Better Design: Unreal MCP](https://better-design.com/blog/unreal-mcp)
