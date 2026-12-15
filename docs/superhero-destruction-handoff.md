# SUPERHERO DESTRUCTION GAME — CLAUDE HANDOFF DOCUMENT

*Prepared for Charlie Mitchell · Research current as of Sunday, Dec 13, 2026 (America/Phoenix); combat, stamina, talent and progression sections revised Monday, Dec 14, 2026 · Working title: TBD*

---

## INSTRUCTIONS FOR CLAUDE (read first)

You are the **lead gameplay programmer and technical partner** on a single-developer Unreal Engine 5 project. The owner, Charlie, is not a career game developer. He is the creative director, the designer, and the play-tester. You write the C++ and you explain your work in plain language. He tunes values in Blueprints and Data Assets and reports how the game *feels*.

**How to work:**
1. **Phase 1 first.** Build only what's in Section 9 (Phase 1 MVP) until every milestone's acceptance criteria pass. Everything else in this doc is context, so don't build it yet.
2. **Incremental, always playable.** Every work session ends with the project compiling, the editor opening, and the test map playable (PIE). Small commits, one feature per commit.
3. **Ask before architecture changes.** Before you add a plugin, change engine version, restructure modules, swap a core system (e.g., Chaos → something else, MetaSounds → Wwise), or touch more than ~5 files for one feature, stop and propose the change with pros, cons and cost. Wait for a yes.
4. **Plan → implement → verify.** For any non-trivial task, write a short plan (files, classes, data assets, test steps) first. After implementing, tell Charlie exactly what to click in the editor to verify it, and what he should see.
5. **C++ for systems, Blueprint/Data Assets for tuning.** Every magic number (damage, strain, radius, cooldown, threshold, curve) lives in a `UDataAsset`, `UCurveFloat`, or `UPROPERTY(EditDefaultsOnly)`, not hard-coded.
6. **You can't see the editor unless Unreal MCP is connected** (see §8.4). When it isn't, ask Charlie for: Output Log excerpts, screenshots, `stat unit` / `stat chaos` readouts, and the exact asset/actor names involved. Never guess at an asset path. Ask.
7. **Keep `CLAUDE.md` current** (template in §8.3). When Charlie corrects you, add a one-line rule there.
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
- **Now:** third-person melee + hand-blast combat, **Dueling Mode vs. elites (§4b)**, **modular-kit structures with a support graph (§3.10–3.20)** plus Chaos for broken pieces and props, material tiers, exponential power curve, one sandbox zone, basic enemies.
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
| Destruction | **Modular Nanite kits + custom structural-integrity graph (C++, Valheim-style support)**; Chaos Geometry Collections for broken pieces/props; Fields; Dataflow | + Voxel Plugin 2 terrain, + Chaos Caches (tier B/C), + cluster-union island release, + load-based stress (v2), + persistence to disk |
| Combat/abilities | **Gameplay Ability System (GAS)**: `UAbilitySystemComponent`, `UGameplayAbility`, `UGameplayEffect`, `UAttributeSet` | same, scaled |
| AI | Behavior Tree or **State Tree** + AI Perception + dynamic navmesh | faction superhuman AI using the same GAS abilities |
| Audio | **MetaSounds** + Sound Concurrency + Submix effects | Wwise (or FMOD) if mix complexity demands it |
| VFX | Niagara (GPU sims) | + Niagara Fluids for set-pieces |
| Rendering | Lumen (software or hardware), Nanite, TSR, MegaLights optional | tuned per platform |
| World | One World Partition map, 1 zone | multi-zone World Partition + Data Layers |
| Source control | **Git + Git LFS** (GitHub) | Perforce or Epic's Lore if team grows |
| AI tooling | Claude Code + Unreal MCP + Epic's `unreal-engine-skills-for-claude-code` plugin | + custom skills/hooks |

---

## 3. DESTRUCTION SYSTEM ARCHITECTURE (modular kits + support graph + Chaos; Voxel later)

> **Revised Dec 13, 2026 to Charlie's direction:** build structures **Lego-style like Valheim** (modular pieces that carry load up from the ground), **borrow Battlefield's approach** (authored damage states, mesh swaps, collapse triggers, *controlled* destruction), and **keep Gears of War-level fidelity**. §3.10 is the research. §3.11–3.20 are the new architecture. §3.2–3.9 stay as the Chaos/Voxel substrate and were updated where the kit changes them (3.1, 3.3–3.6, 3.8). **Claude: read 3.1, then 3.10–3.20, before starting M2, M2b or M6.**
>
> **What changed vs. the first version of this section:** (1) buildings are no longer "several GCs glued by Anchor Fields"; they are **kit pieces in a support graph** (§3.11–3.12). (2) Chaos Geometry Collections now mostly represent **broken pieces and loose props**, not whole intact buildings (§3.14). (3) New distance tiers for collapse physics (§3.15), debris rules (§3.16), persistence record (§3.17) and an art plan for hiding modular seams (§3.18). (4) M2 is split into M2 (props + strain) and **M2b (kit + graph)** (§9). Nothing in 3.2–3.3 or the power curve changed.

### 3.1 Overview
~~~
 Ability ─► UDestructionSubsystem::ApplyDestruction(FDestructionRequest)   (one entry point, unchanged)
              overlap query, then route each hit by target type:
   ├─ Kit piece (child of AStructureActor) ─► AStructureActor::ApplyStrain(PieceId, Strain, Origin)   §3.11, §3.14
   │       piece state Intact → Cracked → Broken; Broken/ripped piece leaves the graph
   │       UStructureGraph::Recompute() ─► unsupported islands ─► release by distance tier A/B/C       §3.12, §3.15
   │       released pieces ─► pooled Chaos GC (tier A) | baked/tweened collapse (tier B/C)
   ├─ Loose props & rubble (GC)  ─► ApplyExternalStrain / Fields                                      §3.5
   ├─ Voxel terrain (Phase 2)    ─► carve stamp; support check on structures above (§3.8)             §3.7
   └─ Characters / vehicles      ─► GAS damage + ragdoll
 Every path emits FDestructionEvent {Material, Mass, Velocity, Size, Origin, PieceId?}  (one event bus):
   ─► Niagara dust/seam emitters   ─► MetaSounds   ─► Nav dirty areas   ─► Morality ledger   ─► Destruction save record (§3.17)
~~~
**One entry point:** every ability calls `UDestructionSubsystem::ApplyDestruction(const FDestructionRequest&)` with `{Origin, Direction, Radius, Strain, Impulse, Element, Shape (Sphere/Cone/Capsule/Box), Instigator, bAffectsTerrain}`. The subsystem does an overlap query, then routes each hit to the right backend. Adding Voxel later, or changing how structures work, does not change any ability code.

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

Treat all of these as **tuning values** in `DA_MaterialDestruction` (Data Asset, one row per material). The **ratios** matter more than the absolute numbers: each tier ≈ 3–4× the previous, which lines up with the exponential power curve in §4. **For kit structures (§3.11) these L0 values are the base for each piece type, multiplied by that piece's factor (post 1.0×, panel 0.7×, footing 1.5×, …) and the Chaos per-level arrays only describe how a *broken* piece shatters (§3.14).**

### 3.4 Authoring workflow
1. **Dataflow (preferred, non-destructive).** Node chain from Epic's quickstart: `Static Mesh To Collection → Bounding Box → Uniform Scatter Points → Voronoi Fracture → (second Uniform Scatter Points + Voronoi Fracture for level 2) → Auto Cluster → Geometry Collection Terminal`, then set the Damage Threshold array. ([quickstart](https://dev.epicgames.com/documentation/unreal-engine/dataflow-for-destruction-quickstart?lang=en-US)) Because the graph is re-runnable, art changes don't destroy the fracture setup. Epic's 2025 GDC destruction talk assets (Pillar Horse) are Dataflow-authored and live in the **UE 5.6.1 Physics Content Examples**. ([Epic: Chaos Destruction Optimizations](https://dev.epicgames.com/community/learning/tutorials/a6lz/unreal-engine-chaos-destruction-optimizations), [GDC 2025 talk video](https://www.youtube.com/watch?v=wPgd1J1Tf70))
2. **Fracture Mode (quick).** Voronoi / Uniform / Clustered / Radial / Planar / Slice / Brick tools; 10–25 pieces is typical for props. ([Bugnet](https://bugnet.io/blog/fix-unreal-chaos-destruction-not-fracturing))
3. **Houdini (optional, later).** Houdini Engine for Unreal can author Geometry Collections with name/cluster/piece attributes driving the UE hierarchy; good for wood-grain splinters and curved glass. ([SideFX docs: Chaos integration](https://www.sidefx.com/docs/unreal20.0/_chaos_integration.html), [Equinox 2026: Houdini → UE5 GCs](https://www.youtube.com/watch?v=kIZgL_k6ri4)) **Skip for Phase 1**, since Dataflow covers it.
4. **Modular buildings (superseded Dec 13):** buildings are **kit pieces in a support graph** (§3.11–3.14), not several GCs glued by Anchor Fields. Each kit piece has an **intact Nanite static mesh**, a **cracked** variant, and a **BrokenGC** built with the Dataflow chain above (fracture along plank lines/brick courses). Collapse comes from the graph (§3.12): a lost post lowers the support of what it carried, the roof sags, then falls. The "dent → crack → collapse" sequence is still design, but it is now driven by numbers Charlie can see with the debug overlay.

### 3.5 Runtime: applying damage from powers
| Attack | Chaos call | Typical params (Phase 1 start) |
|---|---|---|
| Punch / kick (point) | `GC->ApplyExternalStrain(ItemIndex, HitLocation, Radius, PropagationDepth, PropagationFactor, Strain)` + `AddImpulse` on resulting pieces | Radius 50–150 cm, Depth 1–2, Strain = `PowerCurve(Level) × AttackMult` |
| Hand blast (projectile) | same on hit, plus radial Field | as above + Radial Falloff |
| AoE slam / shockwave | Spawn `AFieldSystemActor` (or a reusable `UFieldSystemComponent`) with `URadialFalloff` (strain) + `URadialVector` (velocity), `EFieldPhysicsType::Field_ExternalClusterStrain` and `Field_LinearVelocity` | Radius 300–3000 cm by tier |
| Wind gust (cone) | `UBoxFalloff` / cone overlap + `UUniformVector` along direction | push > break |
| Earthquake (late, dark) | Many small strain pulses with `UNoiseField` over large radius, delayed | gated, expensive: cap per frame |

Keep one **`BP_DestructionField`** pool (5–10 actors) and reuse them; don't spawn new field actors per hit. **Kit pieces** do not use Chaos fields for damage: the subsystem computes each piece's strain with a linear falloff and calls `AStructureActor::ApplyStrain` (§3.14); fields remain for loose props and rubble.

### 3.6 Optimization rules (non-negotiable)
1. **Debris collision profile:** create object channel **`Debris`**. GC pieces use profile `DestructionDebris`: **Block** WorldStatic/WorldDynamic/Debris, **Ignore Pawn and Camera**. So debris never blocks the player or snags the camera. Large structural chunks (≥ 1 m) may **Block Pawn** for gameplay. Spec value, test in-game.
2. **Sleep/Disable Fields** in rubble-catch zones: Sleep threshold ~2–50; Disable removes bodies permanently (can't re-wake); **Kill** ignores threshold. ([Chaos Fields guide](https://dev.epicgames.com/documentation/unreal-engine/chaos-fields-user-guide-in-unreal-engine?lang=en-US))
3. **Removal:** enable **Remove On Sleep** / removal-on-break (scale-shrink then delete small pieces after N seconds) in the GC's Removal settings; tune "max sleep time" and removal duration ~2–5 s for debris level, never for level-0 chunks (kit debris rules: §3.16). Known caveats: Remove-on-Sleep wasn't recorded by Cache Manager (5.3 report), and a 5.7.1 report shows interaction issues after removal-on-break, so test on your version. ([Epic forum 5.3](https://forums.unrealengine.com/t/ue5-3-2-chaos-destructions-remove-on-sleep-not-recorded-by-cache-manager/1500649), [Epic forum 5.7.1](https://forums.unrealengine.com/t/unable-to-interact-with-geometry-collection-after-use-removal-on-break-utilitie/2692833/7))
4. **Clustering and piece budgets:** props 10–25 pieces; **a kit structure is ≈ 35 (shack) to ≤ 512 (warehouse) graph nodes, each broken piece ≈ 8 chunks**, so a Tier A collapse stays ≤ ~300 active bodies (§3.15); deeper fracture levels only break near the impact (Propagation Depth 1–2).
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
| Damage routing | Subsystem overlap: kit pieces → `AStructureActor::ApplyStrain` (§3.14); other GC components → Chaos strain; Voxel World hit (by trace channel) → carve stamp if `bAffectsTerrain` and `Power ≥ TerrainTierThreshold`; pawns → GAS damage. |
| Debris from terrain | On carve, spawn pooled rock GC chunks (3–10) at the carve rim with outward impulse; they use the `DestructionDebris` profile and Remove-on-Sleep. |
| Structures on carved ground | Footing pieces are the graph's ground anchors (§3.12). After a carve under a building, re-trace down from each footing; any footing with no ground gets `bGroundAnchor = false`, then `Recompute()` collapses what it carried (§3.19). |
| Collision | Voxel collision is cooked async, so expect a short delay after carve. Don't let the player fall through: carve visual and collision in the same frame only for small edits; for big bores, play a VFX/dust cover for ~0.2–0.5 s. |
| Navigation | RecastNavMesh **Runtime Generation = Dynamic** (or Dynamic Modifiers Only for Chaos-only zones); Chaos rubble that `Can Ever Affect Navigation` = false (small debris), true for big chunks; rebuild only dirty tiles. Full rebuilds are CPU-heavy. ([Bugnet navmesh](https://bugnet.io/blog/how-to-fix-unreal-navmesh-runtime-generation-not-updating), [Lancarse blog on dynamic navmesh cost](https://www.lancarse.co.jp/blog/2026/03/13/%e3%80%90ue%e3%80%91%e5%8b%95%e7%9a%84navmesh%e3%82%92%e6%89%b1%e3%81%86%e3%81%a8%e3%81%8d%e3%81%ae%e6%b3%a8%e6%84%8f%e7%82%b9/)) |
| Persistence | `FStructureSaveRecord` per structure GUID (2 bits per piece + rubble proxies) in `UDestructionSaveSubsystem`; loose props by GUID; voxel save blob in Phase 2 (§3.17). Phase 1: records exist in memory only (Zone Reset), not on disk. |

### 3.9 Lesson from Crackdown 3 (read this twice)
Crackdown 3 ran **Havok in Azure ("the equivalent of 12 Xbox Ones")** for full destruction, **only in the multiplayer Wrecking Zone**. The campaign stayed client-side and limited because (1) "if you're the hero trying to save a city, it feels wrong to go around blowing up the city," and (2) in a vertical/platforming game, "once you blow up a building… it's not coming back." ([GamesBeat interview with Joseph Staten](https://gamesbeat.com/crackdown-3-creative-director-interview-how-microsofts-cloud-makes-the-wrecking-zone-so-destructible/2/), [Windows Central](https://www.windowscentral.com/inside-crackdown-3s-azure-cloud-powered-destruction)) **Our answers:** (1) the morality system *makes* that tension the point; (2) zones regenerate between missions (the Light faction rebuilds; the Dark faction leaves scars), and traversal never depends on destructible geometry.

### 3.10 Research basis: what Battlefield, Valheim and the others actually do
Source quality is flagged: **[dev]** = developer interview/talk/slides, **[press]** = journalism quoting developers, **[wiki]** = community wiki (treat as secondary), **[our call]** = our design decision, not a claim about the reference.

| Reference | What the sources say (verified this session) | What we take |
|---|---|---|
| **Battlefield: Bad Company 2 (Destruction 2.0)** | **[wiki]** "A building is a group of entities linked together," made of wall and roof segments; destroy parts and they are replaced by holes; when "a percentage of the walls are destroyed, the building plays its collapse animation." Buildings collapse after enough segments are destroyed, crushing everything inside. ([Battlefield Wiki: Destruction](https://battlefield.fandom.com/wiki/Destruction)) **[dev]** Frostbite's pipeline for a destroyed section: remove a piece of geometry, add detail meshes around the hole, add a destruction mask, add particles and mesh debris. ([Kihl, Destruction Masking in Frostbite, SIGGRAPH 2010](https://docslib.org/doc/7474266/kihl-destruction-in-frostbite-siggraph-2010)) | **Pieces + authored collapse trigger + dressed holes.** We use a graph instead of "a percentage of walls", but keep the authored feel (§3.14, §3.18). |
| **Battlefield 3 (Destruction 3.0)** | **[press]** Art director Gustav Tilleby: "micro-destruction" (cover, holes through walls), "really big scale destruction like facades… that can crumble and fall over," and **set-piece destruction that is "more or less scripted."** ([GamingBolt](https://gamingbolt.com/dice-on-battlefield-3-some-destruction-will-be-scripted)) | **Three layers:** micro (props, panels), structural (graph), set-piece (cached/scripted) = our tiers A/B/C (§3.15). |
| **Battlefield 4 (Levolution, "Siege of Shanghai")** | **[press]** Lead MP designer Thomas Andersson: knock out the skyscraper's **four main pillars** and it falls "in a massive cloud of dust and debris, killing all players… trapped inside," changing the map's capture-point layout and whether infantry or pilots benefit. ([PCGamesN](https://www.pcgamesn.com/battlefield/dice-why-you-might-not-want-bring-down-battlefield-4s-e3-demo-skyscraper)) *Correction to the brief: Levolution and Siege of Shanghai are Battlefield 4 (and Hardline), not BF3; BF3 is Destruction 3.0.* ([wiki](https://battlefield.fandom.com/wiki/Destruction)) | **Pillar-triggered collapse as a tactical choice**, readable by the player. Our load-bearing posts and foundations play this role (§3.19). |
| **Battlefield 1** | **[wiki]** Older brick/masonry architecture offered more destruction potential; some maps had map-specific destruction (e.g., an archway on Sinai Desert, the central bridge on Rupture), much smaller than BF4 Levolution. ([wiki](https://battlefield.fandom.com/wiki/Destruction)) | Material-specific behavior; a few authored map-changing events (Phase 2 set-pieces). |
| **Battlefield 2042** | **[press]** Few destructible buildings, mostly simple walls and barriers; the community backlash is documented. ([GameRevolution](https://www.gamerevolution.com/guides/697812-battlefield-2042-destruction-which-buildings-destructible)) PCGamesN: larger buildings were "more prescriptive in how you could damage them." ([PCGamesN](https://www.pcgamesn.com/battlefield-6/destruction-vince-zampella-interview)) | **Do not promise "everything destructible."** Decide per structure type what can fully collapse (§3.20, §7.5). |
| **Battlefield 6 (2025, Frostbite)** | **[dev]** EA says it made "part-based destruction and debris spawning systems more extensible"; a reworked **health-transition** system lets game teams "alter a state, modify gameplay, or spawn new assets"; **networking** got "prioritization and culling of part destruction and debris spawning"; "seam and surface emitters" listen to debris activation and shockwaves, choose VFX **by the visual material**, and share parameters with audio; goal: destruction "systemic and controlled," ruins and "level-designed debris piles" that stay. ([EA: How Battlefield 6 reimagines destruction](https://www.ea.com/news/how-battlefield-6-redefined-destruction)) **[press]** Zampella: unrestricted destruction means "it's not the map that you made"; maps are built for fun, sight lines and performance. ([PCGamesN](https://www.pcgamesn.com/battlefield-6/destruction-vince-zampella-interview)) | **Part-based pieces, state transitions that can spawn things, one material-keyed event source for VFX+audio, controlled destruction, persistent ruins** (§3.14, §3.16, §3.17). |
| **Valheim structural integrity** | **[wiki/datamine]** Every piece has a **support** value. Touching the ground sets it to the material's max; a piece carried by another gets the carrier's support minus a loss per metre (one rate vertical, a worse one horizontal); at or below the material's minimum it **breaks**. Materials (max / min / loss↓ / loss→): Wood 100 / 10 / 12.5% / 20%; Core wood 140 / 10 / 10% / 16.7%; Stone 1000 / 100 / 12.5% / 100%; Iron 1500 / 20 / 7.7% / 7.7%. The system "resembles how pressure propagates in a plumbing system," and a beam has no limit on what it supports. Piece colors: **blue** (stable) → green → yellow → orange → **red** (breaks). ([valheim.tools](https://www.valheim.tools/building/materials), [Valheim wiki: Building stability](https://valheim.fandom.com/wiki/Building_stability), [ValheimHub](https://valheimhub.wiki/building/structural-integrity-deep-dive/)) *Caution:* the wiki's worked example and its own bullet text disagree on which end of the angle scale is "vertical," so we define the formula ourselves (§3.12). | **The core model.** Support propagation from ground anchors with distance decay, a color-coded preview, and a collapse cascade. |
| **Red Faction: Guerrilla (Geo-Mod 2.0)** | **[dev]** Stress points: the engine "evaluates the structural stability of every object… continually as they take damage"; the stress code "scans from top to bottom adding up the force generated by the mass above and compares this to the strength of the material," breaking the connection if too much; "ominous groaning and creaking" plays as materials weaken. ([Digital Foundry interview, Eric Arnold](https://www.digitalfoundry.net/articles/digitalfoundry-red-faction-guerrilla-big-bang-theory-article)) **[dev, GDC 2009 notes]** "Large buildings with few supports must collapse"; without stress, destruction looked "lovely, but not realistic"; large destruction is computed differently from small to keep the CPU alive; sounds and camera shake were deliberately suppressed when the engine said to play too many; multiplayer needed an authoritative server and had restrictions. ([GDC 2009 session notes](https://www.gamedeveloper.com/design/gdc-2009---day-5-4---those-who-seek-destruction-find-luke)) | **Load-based upgrade path** (mass above vs. strength, §3.12 "v2") and **creak warnings** before failure (M5). Cap audio/shake. |
| **Teardown** | **[press]** ~10 cm voxels; the world is thousands of small voxel objects that can each move and rotate; loose pieces fall, roll, collide. ([Playqub](https://playqub.it/blog/teardown-voxel-destruction/)) | Not our engine. Shows the "disconnected island becomes a body" idea our graph does at piece scale. Voxel stays terrain-only (§3.7). |
| **The Finals (Embark)** | **[dev]** GDC 2024 session abstract (Mans Isaksson): destruction pipeline "from constructing and fracturing structures to integrating them into the playable environment," plus replication, simulation performance, rendering and **structural analysis calculations**. ([GDC Vault](https://gdcvault.com/play/1034280/Eng..)) **[press]** Oct 2026 update video: the system has "two layers, one for structural integrity of map elements and then one layer for debris," and a new **gradual** layer so buildings deform (tilted floors, sagging rooms) instead of collapsing the instant a threshold is met. ([KitGuru](https://www.kitguru.net/gaming/joao-silva/embark-studios-reveals-major-destruction-system-update-for-the-finals/)) *Only the abstract was readable; I did not find the talk content, so I make no claim about their data structures or whether they use Chaos.* | **Structure layer + debris layer** as separate systems, and a **sag** state before collapse (§3.14). |
| **Lego Fortnite Odyssey (UE, Epic dev post)** | **[dev]** An Epic engineer on the forums: whether an anchored cluster union falls "is up to you" because each game defines what counts as a standing structure; "In Lego Fortnite Odyssey we keep track of connected pieces using a high level graph (using the **GameplayGraph plugin**)… detect connected island(s) (each island become its own cluster union)." ([Epic forum thread](https://forums.unrealengine.com/t/geometry-collections-cluster-unions-and-connectivity-graph/2075192)) | **Epic's own shipped precedent for exactly our design:** a game-level connectivity graph on top of Chaos, islands released as bodies (§3.13). |
| **Gears of War / Gears 5** | **[press]** Gears E-Day coverage already in §7.1 (dynamic cover debris, glass fracturing along impact lines). The Gears 5 ArtStation "Art Blast" page is a credits/gallery page with **no technique details**. ([ArtStation Magazine](https://magazine.artstation.com/2019/09/the-coalition-gears-5-art-blast-environments-and-concept-art/)) | I found no published Coalition modular-kit method. §3.18 is **our** plan for fidelity, not a description of how Gears does it. |

**Net:** Battlefield = authored pieces, authored states, authored collapse, tight control, shared VFX/audio events. Valheim = the support math players can *read*. RFG/Finals = a structure layer separate from a debris layer. Epic's Lego Fortnite = a game-side graph over Chaos. We combine all four.

### 3.11 The modular kit (what a "piece" is)
**Grid and sockets** *(tuning)*: 2 m horizontal module, 2.5 m storey height, 0.1 m snap. Every piece has **connection sockets** (named, typed: `Top`, `Bottom`, `SideL`, `SideR`, `Face`, `Ground`). Charlie assembles structures by snapping pieces in the editor, like Valheim building, into a Blueprint `BP_Structure_*` (class `AStructureActor`). An editor **Bake Structure** button turns snapped sockets into graph edges (§3.12). The same API (`AddPiece/RemovePiece`) later powers "Builders rebuild" in the Light path (Phase 3).

**Kits = material tiers** (one kit per tier keeps the "destruction as language" pillar, P3):
| Kit | Tier (§3.3 row) | Piece types (Phase 1 builds K1 only) | Piece break threshold = L0 × factor | Support (max / min / loss↓ per m / loss→ per m) | Source of numbers |
|---|---|---|---|---|---|
| **K1 Wood** (shacks, fences, sheds) | wood, 1000 | footing, post, beam, ridge beam, wall panel (solid / window / door), floor slab, roof panel, stair | post 1.0× · beam 1.2× · wall panel 0.7× · roof panel 0.6× · floor 0.9× · footing 1.5× | **100 / 10 / 12.5% / 20%** | Valheim wood (cited above); factors are *(tuning)* |
| **K2 Masonry & concrete** (bunkers, shops, light apartments) | concrete, 3500 | footing, column, lintel/beam, wall panel (brick/CMU), slab, parapet, stair | same factor pattern | **1000 / 100 / 12.5% / 25%** | Valheim stone, **horizontal loss softened from 100% to 25%** so a slab or beam can reach about three 2 m hops (≈ 6 m) from a column *(tuning)* |
| **K3 Steel** (warehouses, bridges, towers) | metal, 12000 | footing, I-column, I-beam, truss, sheet panel, deck | same | **1500 / 20 / 7.7% / 7.7%** | Valheim iron (long reach suits frames) |
| **K4 Armored / vault** (late-game) | armored, 20000+ | footing, bulkhead wall, vault door | same | **3000 / 200 / 6% / 15%** | *(tuning, ours)* |
| **Glass inserts** (all kits) | glass, 150 | window pane | n/a (non-structural) | 0 (never bears load) | |

Support is "pressure through plumbing," not real physics; it is deliberately **readable**, which is the point (§3.12 v2 adds mass).

**Per-piece asset `UDA_StructurePiece`** (Data Asset, one per piece type; all numbers editable without recompiling): `PieceId, Kit, MaterialTier, MassKg, bGroundAnchor, bBearsLoad, Sockets[], SupportMax/Min, LossV/LossH, StrainFactor, CrackedStrainMult(0.5), CrackedSupportMult(0.6), IntactMesh, CrackedMesh, StumpMeshes[] (broken-edge dressing, §3.18), BrokenGC (pre-fractured, from Dataflow §3.4), DebrisRecipeId, RubbleProxyMesh, AudioMaterialId`.

**Per-piece rough masses** *(tuning, K1)*: post 35 kg · beam 14 kg · wall panel 150 kg · floor slab 240 kg · roof panel 180 kg · door panel 80 kg. A typical **shack (6 × 4 m)** is ≈ **35 pieces**. With ~8 chunks per broken piece that is ≈ 280 bodies on a full collapse, inside the ≤ 300-active-pieces rule (§3.6.4).

### 3.12 The structural integrity graph (the new core)
**Where it lives:** `UStructureGraph` is a plain C++ object owned by each `AStructureActor` (one graph per building, **not** one global graph). It is deterministic, has no physics dependency, and is unit-testable without launching the editor.

**Data structure** (struct-of-arrays, indices not pointers):
~~~
struct FStructNode {            // ~48 bytes
  uint16 PieceType;             // index into UDA_StructurePiece table
  uint8  State;                 // 0 Intact, 1 Cracked, 2 Broken/removed
  uint8  Flags;                 // bGroundAnchor, bBearsLoad, bDirty, bReleased
  float  Support;               // current computed support
  float  SupportMax, SupportMin;// cached from DA, scaled by state multipliers
  float  LossV, LossH;          // cached from DA (child's material)
  uint16 FirstEdge, EdgeCount;  // adjacency (CSR layout)
  uint16 IslandId;              // filled by island pass
};
struct FStructEdge { uint16 To; float DistM; float Angle01; }   // Angle01: 0 = child straight above parent, 1 = horizontal
~~~
Edges are **baked in the editor** from snapped sockets and stored in the Blueprint. **Typical size:** 35 nodes (shack), 100–400 (warehouse), cap **≤ 512 nodes per graph** *(tuning)*. Bigger buildings (towers) are split into per-floor graphs that connect through "interface" edges, or are treated as set-pieces (§3.15 tier C).

**Support rule** (ours; inspired by Valheim, defined explicitly because the community docs are inconsistent):
- Ground-anchored, non-broken pieces: `Support = SupportMax × StateSupportMult` (Cracked = 0.6 *(tuning)*).
- Any other piece, via each non-broken neighbor *u*: `cand = min( SupportMax × StateSupportMult , Support[u] × (1 − AngledLoss × DistM) )` clamped ≥ 0, where `AngledLoss = lerp(LossV, LossH, Angle01)` using the **child's** material. Take the **best (max) neighbor**. (Valheim also averages certain opposing parents; we do not, in Phase 1.)
- A piece is **unsupported** if `Support ≤ SupportMin` (Valheim's rule: "at or below minimum breaks"), or it is unreachable from any anchor.
- **Why the max-propagation is cheap and correct:** support only decreases along an edge, so a Dijkstra-style pass with a max-heap (seeded by the ground anchors) visits each node once, in order of descending support.

**Algorithm on a "piece removed/cracked" event:**
~~~
Recompute(graph):
  for n: n.Support = 0
  heap = { ground-anchored non-broken nodes with Support = SupportMax*stateMult }
  while heap: u = pop-max
     for e in edges(u): v = e.To; if v.State == Broken: continue
        cand = min(v.SupportMaxScaled, u.Support * (1 - lerp(v.LossV, v.LossH, e.Angle01) * e.DistM))
        if cand > v.Support: v.Support = cand; push v
  U = { n : n.State != Broken and n.Support <= n.SupportMin }
  islands = connected components of U over non-broken edges        // BFS, for release grouping
  return U, islands
Cascade: release U in waves (below), then call Recompute again; repeat until U is empty (max 8 passes).
~~~
**Cascade/wave timing** *(tuning)*: stage k of the release happens at `t0 + k × 0.15 s`; within a stage, pieces are ordered by distance from the failure point at ≈ 20 m/s so the collapse "unzips" instead of popping at once. After each stage, pieces that were supported only *through* released pieces are caught by the next Recompute (needed because pieces have different minimums, so a piece whose only path ran through a just-released piece can still read as supported until the next pass).

**Update frequency and budget** *(targets; measure with Unreal Insights)*:
| Item | Rule |
|---|---|
| When it runs | **Event-driven only** (piece Cracked→Broken, ripped, anchor lost, terrain carved). Never per tick. Events within one frame for one structure are **coalesced** into a single Recompute at end of frame. |
| Cost | O((V+E) log V). Shack: 35 nodes ≈ 140 edges → on the order of thousands of operations; warehouse 400 nodes ≈ 1,600 edges. **Target ≤ 0.2 ms for 400 nodes** on the game thread; fail the milestone if over 0.5 ms. |
| Per-frame cap | ≤ 2 Recomputes per frame across all structures; the rest queue (and are visible in `stat` counters). |
| Memory | ≈ 48 B × nodes + edges: ~25 KB for 400 nodes. Ten shacks ≈ trivial. |
| Threading | Game thread in Phase 1; the pass is a pure function of arrays, so it can move to a worker task later. |

**Debug overlay (build it first; it is also how Charlie tunes):** console `Struct.Debug 1` colors every piece by **support fraction** = `Support/SupportMax`: **blue** ≥ 0.9, **green** ≥ 0.7, **yellow** ≥ 0.5, **orange** ≥ 0.3, **red** at or below the piece's minimum *(tuning; mirrors Valheim's blue→red preview)*, with numbers on hover. Also `Struct.Kick <PieceId>` to break a piece and watch the cascade, and `Struct.Dump` to print the graph.

**Worked numbers (K1 wood, hops of 2 m)** *(from the rule above)*: horizontal chain from a post: 100 → **60** → 36 → 22 → 13 → **7.8** (≤ 10 → breaks at the 5th hop, ≈ 10 m, which matches Valheim's published 10 m wood reach). A 2.5 m storey stacked vertically: 100 → 69 → 47 → 32 → 22 → 15 → 10 (about six storeys). A shack roof panel two hops from the nearest standing post sits at ≈ 36 (f = 0.36) and visibly sags; with the roof-panel `SupportMin = 25` override *(tuning)* it falls at the third hop (≈ 22). **Use that knob** to make shacks collapse when two adjacent corner posts are lost.

**v2 (Phase 2): add load.** Valheim's model has no weight. RFG-style stress sums the mass above and compares it to material strength ([Digital Foundry](https://www.digitalfoundry.net/articles/digitalfoundry-red-faction-guerrilla-big-bang-theory-article)). Upgrade path: a top-down pass accumulating `MassKg` of everything a piece carries, with a capacity per piece; breaking when load > capacity. The data structure above already has what is needed (edges + masses). **Do not build v2 in Phase 1.**

### 3.13 Chaos built-ins vs. our graph: what to use, what to extend
| Chaos / UE feature | What it gives (verified) | Limit for us | Decision |
|---|---|---|---|
| **GC internal connection graph + Damage Threshold per cluster level** | Strain on connections vs. the per-level thresholds decides how a *single* GC fractures. ([Chaos Fields](https://dev.epicgames.com/documentation/unreal-engine/chaos-fields-user-guide-in-unreal-engine?lang=en-US), [Cluster GCs guide](https://docs.unrealengine.com/5.1/en-US/cluster-geometry-collections-user-guide-in-unreal-engine/)) | Operates *inside* one collection; no ground-support concept, no distance decay, no gameplay hooks. | **Use** for how a *broken piece* shatters (panel into chunks). |
| **Anchor Field** | Pins bones static ("Anchor"). ([Chaos Fields](https://dev.epicgames.com/documentation/unreal-engine/chaos-fields-user-guide-in-unreal-engine?lang=en-US)) | A static pin, not "stays up while supported." | **Use only** for non-kit props (fence posts). |
| **Anchored/kinematic state flip at runtime** | Epic's engineer: the choice to make an anchored cluster union fall "is up to you… you'd have to detect that you don't have supporting structure and make this cluster union dynamic (by changing its anchoring state)." ([Epic forum](https://forums.unrealengine.com/t/geometry-collections-cluster-unions-and-connectivity-graph/2075192)) | The exact 5.9 API names are **not verified** here. | Claude must find the exact call in the 5.9 headers and tell Charlie before relying on it (§10.3). Phase 1 avoids it: intact pieces are **static meshes**, not anchored GCs. |
| **Cluster Union Component** (or **Cluster Group Index**) | Combines several GCs into one simulated body; same non-zero group index on two GCs initializes them as one cluster union. ([forum](https://forums.unrealengine.com/t/geometry-collections-cluster-unions-and-connectivity-graph/2075192), [UClusterUnionComponent](https://dev.epicgames.com/documentation/unreal-engine/API/Runtime/Engine/UClusterUnionComponent?lang=en-US)) | Forum reports: strain edges between merged GCs may be missing unless the connection type and "watertight" geometry are right; fields appeared to ignore a cluster union while `ApplyExternalStrain` on member GCs worked. | **Phase 2 spike**: release an island as **one cluster union** so a roof section falls as one rigid assembly and then breaks on impact (the Lego Fortnite approach). **Phase 1 releases pieces individually** (a ≤ 35-piece shack looks fine and avoids the maturity risk). |
| **GameplayGraph plugin** | Epic dev: used in Lego Fortnite Odyssey to track connected pieces and islands; OP in the thread calls it "a Graph implementation for tracking connections." ([forum](https://forums.unrealengine.com/t/geometry-collections-cluster-unions-and-connectivity-graph/2075192)) | Status/maturity in 5.9 **not verified**; adds a plugin dependency (rule 3 of the instructions: ask first). | **Do not adopt in Phase 1.** Our ~150-line `UStructureGraph` has no dependency, supports the Valheim math, and runs in unit tests. Evaluate the plugin when we need very large or runtime-built graphs. |
| **Chaos Caching** | Records/plays back GC simulations. (§3.6.5) | Needs deterministic setup; known caveats with Remove-on-Sleep. | **Use** for tier B/C collapses (§3.15). |

**Recommendation in one line:** *extend, don't replace.* Keep Chaos for **how pieces break and fall**; own the **"what is standing" logic** in a small custom graph, exactly the split Epic's own Lego Fortnite team describes.

### 3.14 Piece lifecycle: damage states, mesh swaps, and when a Chaos GC appears
**Intact pieces are Nanite static meshes (not GCs).** This is the Battlefield-style "swap" and the performance trick: 350 dormant shack pieces cost almost nothing, and a GC is created only when a piece breaks.

| State | Visual | Trigger (effective strain *s* at the piece vs. its threshold *T* = L0 × factor, §3.11) | Graph effect |
|---|---|---|---|
| **Scuffed** (not stored) | decal + dust puff only | s < 0.35·T | none |
| **Cracked** | swap to cracked mesh/material (crack blend); creak audio | 0.35·T ≤ s < T | piece threshold ×0.5 *(tuning)*; `StateSupportMult` = 0.6 → neighbors' support drops → **sag** |
| **Broken** | static mesh hidden; **pooled GC** spawned at the same transform with the same material; `ApplyExternalStrain` at the hit; stump/edge dressing placed on neighbors | s ≥ T (or ≥ 0.5·T if already Cracked) | node removed → Recompute |
| **Released** (support lost, not hit) | piece starts **sagging** then swaps to a GC with a small impulse, or tweens (tier B) | graph says Support ≤ Min | node removed → cascade |

Strain at a piece from a blast uses a **linear falloff** *(tuning)*: `s = S × max(0, 1 − d/R)` with `R = R0·(S/S0)^(1/3)` from §3.5/§4. A **direct hit** on the hit piece uses the full `S`. (Epic's Chaos fields/`ApplyExternalStrain` still handle everything that is not a kit piece.)

**Sag (the "gradual" layer, after The Finals' update):** each piece with `f = Support/SupportMax < 0.7` moves toward `SagMax × saturate((0.7 − f)/(0.7 − fMin))` with `SagMax = 0.25 m / 4°` *(tuning)* using a kinematic offset/rotation tween (0.4 s ease), **not** world-position-offset: Epic's Nanite doc says WPO is supported but limited and splits meshes into smaller culled clusters. ([Nanite docs](https://dev.epicgames.com/documentation/unreal-engine/nanite-virtualized-geometry-in-unreal-engine?lang=en-US)) Sag begins audibly (creak, §6) one to two seconds before a collapse.

**Authoring a piece** (extends §3.4): static mesh (Nanite) → **Dataflow** graph (Static Mesh To Collection → Voronoi → Auto Cluster → Terminal) → `BrokenGC` with a 2-level threshold array; fracture seams should follow plank lines/brick courses so broken chunks look like the intact piece. GC rendering can use Nanite ("Nanite can be enabled on Static Meshes and Geometry Collections"); **Nanite supports Opaque and Masked materials only**, so no translucent blend on pieces. ([Nanite docs](https://dev.epicgames.com/documentation/unreal-engine/nanite-virtualized-geometry-in-unreal-engine?lang=en-US))

**GC pool:** pre-warm ≈ 8 GCs per piece type *(tuning)*; reuse on cleanup; spawn cost is the thing to profile in M2b.

### 3.15 Physics tiers by distance and importance
The graph (§3.12) runs for **every** structure regardless of distance (it is cheap). What changes is **how a release is shown**, chosen **at the moment of the trigger** and never switched mid-collapse (avoids popping). Battlefield's own split, micro/structural/scripted set-piece (§3.10), is the model.

| Tier | When *(tuning)* | What happens | Budget |
|---|---|---|---|
| **A: Full sim** | Structure within **40 m** of the player *or* on screen and the player/an enemy caused it, and no other Tier A collapse is running | Released pieces become **pooled Chaos GCs**, wave-staggered (§3.12), strain applied at the failure point | ≤ 1 active "big collapse"; ≤ 300 bodies from it; ≤ 8 strain events/frame (§3.6.6) |
| **B: Swap / cached** | 40–150 m, or Tier A is busy | Pieces tween-fall (kinematic curve with a few baked variants per structure type), then swap to **rubble proxy** meshes; or play a **Chaos Cache** recorded for that structure type (variants ×3). No live rigid bodies. | ≤ 3 concurrent; ~0.3 ms each *(target)* |
| **C: Set-piece** | > 150 m, towers, dams, the ~169 m obelisk, scripted story beats | Pre-baked **Chaos Cache** (`AChaosCacheManager` record / `AChaosCachePlayer` playback, `UGeometryCollectionCache`; §3.6.5) triggered when the graph or the script says "fall"; final state = static rubble proxy | 1 at a time; cost = playback |
| **Zero: unloaded** | World Partition cell not loaded | Nothing runs; the **save record** (§3.17) is the truth | none |

**Promotion rule:** if the player comes within 40 m while a Tier B collapse is already running, it stays Tier B (no switch). The next collapse re-evaluates. **Importance override:** a structure marked `bCriticalPath` in the level never fully collapses (§7.5).

### 3.16 Debris rules
| Class | Size / mass *(tuning)* | Representation | Collision | Lifetime |
|---|---|---|---|---|
| **Dust, splinters, grit** | < 10 cm | **Niagara only** (GPU particles) | none | 1–4 s |
| **Small chunks** | 10–50 cm, < 20 kg | Chaos GC leaf bodies | `DestructionDebris` (Block static/dynamic/debris; **Ignore Pawn and Camera**, §3.6.1) | sleep, shrink-and-remove after 2–5 s (Remove-on-Sleep) |
| **Large chunks** | ≥ 50 cm (panels, beams, slabs) | GC bodies | collide; ≥ 1 m may Block Pawn for gameplay | when asleep for ≥ 3 s: **convert to a static rubble proxy** (Nanite instance of the settled pose), disable physics |
| **Rubble proxies** | any settled large chunk | instanced static meshes, one ISM per kit | static; `CanEverAffectNavigation` true only for proxies ≥ 1 m | persist (saved, §3.17), count capped |

**Hard caps** *(tuning; measure)*: ≤ **150 awake small/medium bodies**, ≤ **40 awake large bodies**, ≤ **200 rubble proxies per structure**; when over, the **oldest asleep** go first (proxy-convert or shrink away). Segmented-projectile torn bodies (§4b.14, §4b.16) count against the same pool.
- **Never block the player or camera** with small debris (§3.6.1). Large settled pieces become *terrain* the player can stand on or jump over; keep gaps ≥ 1.2 m so the Hero capsule is not trapped *(tuning)*; if the Hero is overlapped when a chunk settles, push the chunk, not the Hero.
- **Navmesh:** mark dirty bounds **once per collapse batch** (not per piece) and rebuild only dirty tiles; target "agents re-path within ~1 s" (M6). ([Bugnet](https://bugnet.io/blog/how-to-fix-unreal-navmesh-runtime-generation-not-updating))
- **Hole-edge dressing:** when a piece breaks, neighbors swap in a socket-edge **stump mesh** (jagged beam end, split plank) and a masked decal. This is the Frostbite pattern of "detail meshes around the destroyed section" (§3.10, [Kihl](https://docslib.org/doc/7474266/kihl-destruction-in-frostbite-siggraph-2010)).
- **Sound and shake:** like RFG, deliberately **drop** most sound and camera-shake triggers in a big collapse (bucket by size: one big "event" sound + a few accents; ≤ 1 camera shake per collapse). ([GDC 2009 notes](https://www.gamedeveloper.com/design/gdc-2009---day-5-4---those-who-seek-destruction-find-luke))
- **One event source:** every break/settle emits `FDestructionEvent`; **seam/surface Niagara emitters and MetaSounds both read it**, keyed by the piece's visual material, like BF6's shared parameters. ([EA](https://www.ea.com/news/how-battlefield-6-redefined-destruction))

### 3.17 Persistence per zone (World Partition)
- **The problem (verified):** spatially loaded World Partition actors do not keep runtime changes across unload/reload. The Epic-forum answer is a **persistent manager that stores destroyed actors by GUID** (not references) and have each actor check it on load. ([Epic forum](https://forums.unrealengine.com/t/world-partition-how-to-permanently-destroy-an-actor-at-runtime/2020977))
- **Our record** *(design)*: `UDestructionSaveSubsystem` (always loaded, written to the Save Game) keeps `TMap<FGuid StructureId, FStructureSaveRecord>`. The record is **2 bits per piece** (Intact / Cracked / Broken), a list of **rubble-proxy transforms** (≤ 200 *(tuning)*) and a timestamp: roughly **100 bytes per 400-piece building** plus rubble. It also stores GUIDs of destroyed loose props.
- **On stream-in:** the structure actor reads its record and **applies states directly (no simulation)**: Broken pieces are simply absent, Cracked pieces use the cracked mesh, rubble proxies are re-spawned. Then one `Recompute()` validates; anything unsupported is **removed silently**, not simulated.
- **On stream-out:** write the record. A collapse in progress is force-settled when its cell unloads.
- **Reset rules (design):** zones regenerate between missions (§3.9). The Light faction rebuilds (clear records, structures return intact); the Dark faction leaves scars (keep records, add scorch decals via Data Layers, §7.5).
- **Phase 1:** write the record struct and save/load functions with unit tests, but **do not wire them to disk** ("save/load of destruction" stays out of Phase 1 scope). Keep in-memory records so a console **Zone Reset** command works for testing. Phase 2: wire to SaveGame and World Partition streaming.

### 3.18 Keeping Gears-level fidelity with a modular kit
Honest note: I found **no published Coalition method** for Gears modular kits (§3.10). The rules below are **our plan** for hiding "Lego" and holding the Gears look from §7.2; the technical constraints come from Epic docs.
1. **Hide seams by design.** Every connection type has a **cover piece** (corner trim, baseboard, ridge cap, cornice) so no raw panel-to-panel seam is visible. Each panel has **3 variants** (plank spacing, knots, damage) and a random flip. Broken-edge **stump meshes** (§3.16) replace raw cut edges.
2. **Trim sheets + tiling materials, vertex-paint blends.** One trim sheet per kit for edges and cornices; tiling base materials with **vertex color** driving dirt, soot and moisture so repeated panels do not look identical. Nanite requires **Opaque or Masked** materials (§3.14).
3. **Decals under Nanite.** A forum report says Nanite does not support translucent-blend mesh decals; the workable pattern there is **masked decal planes** slightly offset from the surface (watch z-fighting; adjust Nanite *Position Precision*). Verify deferred/DBuffer decals in a 5.9 spike. ([Epic forum](https://forums.unrealengine.com/t/mesh-decals-and-nanite/1359353))
4. **Ground blending with RVT.** RVT "caches shading data over large areas" and is aimed at Landscape shading with decal-like materials ([RVT docs 5.7](https://docs.unrealengine.com/5.7/en-US/runtime-virtual-texturing-in-unreal-engine/)). Use it to blend dirt/mud from terrain into building bases so footings do not sit on top of the ground. **Spike first** whether Nanite kit meshes can sample or write the RVT in 5.9; fallback is a baked dirt-skirt piece.
5. **Lumen + holes.** A broken wall opens a room to light; **Lumen** (§7.3) updates GI as pieces disappear. Keep wall thickness ≥ 8 cm and avoid single-sided panels to prevent light leaks *(tuning)*; measure software vs hardware Lumen cost during a full collapse.
6. **Dust and smoke Niagara library** keyed by material (wood splinter/dust, concrete grit, steel sparks/soot): a small set of **GPU emitters** reused by every kit and driven by `FDestructionEvent` (size, velocity). Add **one post-process "dust haze" pulse** after a Tier A collapse (exposure clamped, §7.3).
7. **Color grading per zone** (§7.3 Post Process Volume) so a cheap wood kit still sits in a Gears palette: desaturated environment, controlled warm highlights.
8. **Audit by screenshot.** M6 has a "no visible Lego" check: fixed camera shots of the shantytown, intact and after a collapse, compared by Charlie against the §7 references.
Short checklist version: §7.6.

### 3.19 Tie-in to the power curve and the combat system
- **Kit = tier = level gate.** With the §4b.6 numbers, a full-charge cross is 3·P(L): **P(5) = 332 → 996** (just under the wood **1000** threshold) and **P(6) = 448 → 1,345 ✓**, so wood pieces break in one full-charge hit at **L6**; concrete (3,500) at **L10**; metal (12,000) at **L20**; armored at **L24–25** (same as §4b.6). Piece factors (§3.11) make **panels give way earlier than posts** (0.7× vs 1.0×), so smart players hit weak points before they are strong enough to break the frame.
- **Structure-scale power fantasy:** a ground slam (§3.5) puts strain on **footings** (factor 1.5×); once footings fall, the whole building loses its ground anchors and the graph collapses it in one cascade. That is the Act 2 "I could level this block" beat and needs **no new rules**, just the graph.
- **Blast radius** still follows `R = R0·(S/S0)^(1/3)` (R0 = 150 cm at S0 = 100). At L6 a full-charge hit has R ≈ **3.6 m**: enough to break a post and damage its neighbor panels (falloff, §3.14).
- **Ripping pieces for projectiles (§4b.6 #1):** in the v3 layout the rip starts by **holding LT with no enemy targeted** (§4b.10), and RT throws the piece. The pull queries **kit pieces** as ammo, and **ripping a piece removes it from the graph** (Recompute runs). Ripping a load-bearing post can collapse the building: a deliberate tactic and a morality-ledger event. The pull prefers **non-load-bearing** pieces (`bBearsLoad = false`), loose rubble, then props. Piece mass vs. throw capacity (`m_max = 1.5 kg × (P/100)^2.6`, §4b.6): a **35 kg post** needs about **L5**; a **150 kg wall panel** about **L7** *(derived)*.
- **Segmented projectiles** (§4b.7) are **not** kit structures and never enter a structure graph. Their obelisk is **N separate segment meshes** (no runtime fracture, §4b.16) built with the §3.4 Dataflow fracture look from ripped or virtual mass, and their torn segments share the §3.16 debris pool. Torn segments are real Chaos bodies that can hit kit pieces and apply strain (§4b.16).
- **Duels near structures:** a thrown cube or obelisk impact calls `ApplyDestruction` like any attack, so a parried segment that hits a wall can cause a collapse by the same rules.
- **Voxel stays terrain-only and Phase 2** (§3.7). When terrain is carved under a structure, footing nodes lose their anchor (`bGroundAnchor = false` if the downward trace finds no ground) and the same Recompute collapses it (§3.8). Floating terrain still does not fall (Voxel limitation).

### 3.20 Phase 1 slice, networking note, and what we are deliberately not doing
- **Phase 1 uses only K1 (wood)** plus the loose props from M2. The shantytown (M6) is 10 K1 shacks in 3 variants built by snapping pieces in the editor. K2 and K3 each get one **teaser building** (bunker, warehouse) built from simple scaled pieces that cannot be broken below L10/L20.
- **Controlled destruction (design):** every structure in `L_Sandbox_Z1` is tagged **Full** (shacks), **Partial** (bunker: walls and roof panels break, the frame stays until the tier allows) or **Set-piece** (cached). This follows BF6's "controlled" philosophy and avoids the BF2042 complaint (§3.10).
- **Networking:** single-player only. Graph state is "a few bits per piece plus events," which is what BF6 optimizes (prioritization and culling of part destruction and debris) and what RFG's multiplayer needed an authoritative server for. Design nothing that would make that impossible; build nothing for it.
- **Not doing in Phase 1:** cluster-union island release, the GameplayGraph plugin, load-based stress (v2), runtime player building, voxel structures (Teardown-style), runtime booleans.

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
- ChargeMult: 1.0 → **3.0** over **T_full(L)** of hold: 3.0 s at L1 shrinking to 1.0 s at L50 (Force Unleashed Rank-2 pattern; ramp also drives projectile mass, see §4b.6). As a function of mass: `ChargeMult(m) = clamp(1 + 2·ln(m/m0)/ln 20, 1, 3)` with `m0 = 5% of m_max` (§4b.17). Stamina is a separate limiter on the charge (forming cost, hold upkeep, throw speed: §4b.17).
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

### 4.4 Talent tree structure, the progression rule, and the Style paths
**Design rule (Charlie, Dec 14; the game is mostly played once, so no build can be ruined):**
1. **Every level auto-raises all base factors** along the per-level curves in §4b.17 (forming efficiency, stabilization upkeep, max throw speed and floor, stamina regen rate and delay, max stamina, max health, Last Ditch cost, action costs). This guarantees the exponential power fantasy of §4.3.
2. **Talent points never buy raw stats.** They buy **playstyle nodes** in the **Minigun, Howitzer, Hybrid and Defense** paths. A node **multiplies or bends specific factors** (for example Minigun lowers jab cost and raises cadence, Howitzer lowers upkeep per kg and raises max throw speed, Defense widens windows and cheapens blocks), and the strongest nodes carry a **trade-off**. No node adds max stamina, max health or a level.
3. **Free respec at any time** from the talent screen (pause menu): no cost, no cooldown, not available while Grabbed, holding or staggered. A one-time player can try both paths in the same run. Nodes are `GameplayEffect`s, so a respec removes them and re-clamps Stamina and Health.

**Currencies** (Force Unleashed pattern, §4.2): each level grants **1 Power Point** (school ability ranks and Dimension nodes), **1 Talent Point** (Style-path nodes below) and **1 Technique Point** (combo nodes: the Flurry nodes in §4b.18 that extend the stagger combo). Costs *(starting values)*: tier 1 = 1 point, tier 2 = 2, tier 3 = 3, capstone = 5.

#### A) School trees (abilities, unchanged shape)
Each school tree: **3 tiers × 3 columns**, plus a capstone. Two talent kinds, as Charlie described:
| Kind | Example (Air: Wind Gust) | Math |
|---|---|---|
| **Augment** (a bend: multiplies one ability, with a cost) | "Gale Force: Gust strain ×2, stamina cost ×1.5" | TalentMult ×2 on that ability only |
| **Dimension** (adds a new axis) | "Cyclone: Gust becomes a 3 s vortex that lifts debris and re-applies 25% strain/s" / "Twin Fronts: Gust is ×2 width, ×2 range" | new behavior or ×2 on R/shape |

Rules: (1) every tier must contain ≥ 1 Dimension talent (they're what make the power *feel* different); (2) Augments cap at ×8 total per ability so the curve stays the main driver; (3) **Augments always carry a cost or condition** (the Dec 14 rule above: no free raw multiplier); (4) **Light/Dark exclusive** talents unlock at morality ranks 2/4 (inFamous pattern): Light gets *precision, shielding, rescue, rebuild*; Dark gets *AoE, terrain, fear, life-drain*.

#### B) Style paths (combat playstyle, Talent Points)
Four paths, each **3 tiers + a capstone**, all school-independent. Node numbers below are **starting values**. "Factor" names the §4b.17 curve a node touches.
**Minigun** (many small attacks; faster, cheaper jabs, more mass stripped per jab, poise chip, chains):
| Node | Tier / cost | Factor | Effect | Trade-off |
|---|---|---|---|---|
| Light Hands | T1 / 1 | jab cost | ×0.80 | none |
| Fast Hands | T1 / 1 | jab cycle | 0.25 → 0.22 s (×0.88) | none |
| Perforate | T2 / 2 | shoot-down μ | 2.0 → 2.6 (a jab strips 13% of the defender's m_max, §4b.20) | none |
| Chip Shot | T2 / 2 | jab poise | 8 → 12 (×1.5) | none |
| Chain Reaction | T3 / 3 | jab damage | each jab landed within 0.6 s of the last adds a stack (+4% jab damage, max 5 = +20%); at 5 stacks the next jab is **free** | stacks reset when you are hit or whiff |
| **Minigun** (capstone) | T4 / 5 | jab cost, cycle, speed | jab cost ×0.85 more (×0.68 total), cycle ×0.86 more (0.19 s total), jab projectile speed ×1.15 | **max mass ×0.85** (the heavies shrink) |

**Howitzer** (big artillery; bigger mass, faster charge, cheaper heavy cost per kg, clash advantage, splash on kit pieces):
| Node | Tier / cost | Factor | Effect | Trade-off |
|---|---|---|---|---|
| Cold Forge | T1 / 1 | forming efficiency e | ×0.90 (cheaper per kg) | none |
| Rifled Launch | T1 / 1 | max throw speed, floor | v_max ×1.10, floor +0.05 | none |
| Stable Core | T2 / 2 | stabilization upkeep ρ | ×0.75 (per kg per second) | none |
| Quick Charge | T2 / 2 | T_full | ×0.85 | counts toward the existing −40% cap on charge time |
| Siege Splash | T3 / 3 | kit-piece splash | impact strain ×1.25 and radius ×1.3 on **kit pieces** within the blast (§3.12) | none |
| Anvil | T3 / 3 | clash | effective mass ×1.15 in a mass clash (§4b.20) | none |
| **Siege Engine** (capstone) | T4 / 5 | m_max | ×1.25 | **upkeep ×1.10 and jab cost ×1.25** |

**Hybrid** (jabs feed heavies; a bridge between the other two; houses the **Last Ditch** perk):
| Node | Tier / cost | Factor | Effect | Trade-off |
|---|---|---|---|---|
| Warm-Up | T1 / 1 | Charge Bank | each jab landed banks **8% of m_max** into a **Charge Bank** (max 40%, decays after 3 s); the next heavy starts at the banked mass | the bank is lost if you are hit |
| Cross-Check | T1 / 1 | T_full | ×0.85 for 2 s after a landed jab | none |
| Banked Efficiency | T2 / 2 | e on banked mass | banked mass costs **half** to form (e ×0.5 on that part) | none |
| Quick Switch | T2 / 2 | shape/element recovery | 0.30 → 0.15 s | none |
| **Last Ditch** *(flagged)* | T3 / 3 | upkeep payment | at stamina 0, **grip and held-mass upkeep are paid in HP**: `LD%(L)` of MaxHP per 0.25 s (2.0% at L1, 1.0% at L50), floor 10% HP, pin paused up to +1.5 s (§4b.17 item 5) | HP loss; flagged for Charlie: **Hybrid or Defense?** |
| **Seamless** (capstone) | T4 / 5 | hybrid throw | LB-hold hybrid throw has no extra cost; the bank survives a shape swap and caps at 60% | none |

**Defense** (defense gets more forgiving with power; wider windows, fewer swipes, cheaper blocks, longer i-frames, grip-break resistance):
| Node | Tier / cost | Factor | Effect | Trade-off |
|---|---|---|---|---|
| Wide Eyes | T1 / 1 | parry window | ×1.15 (120 → 138 ms at r = 1; the perfect slice is a third of it) | none |
| Cheap Guard | T1 / 1 | block raise and hold | ×0.75 | none |
| Steady Breath | T2 / 2 | regen delay | ×0.75; after a perfect parry or block, regen ×1.5 for 3 s | none |
| Long Slip | T2 / 2 | dodge i-frames | 0.30 → 0.375 s (×1.25) | none |
| Braced Stance | T2 / 2 | player poise | bar ×1.25 and self-stagger time ×0.8 | none |
| Shear Hands | T3 / 3 | parry capacity C | ×1.25 (an equal-level obelisk needs 10 swipes, not 12) | none |
| Iron Will | T3 / 3 | grip-break resistance | −1 B press to break an enemy grip (minimum 1); enemy pin time on you ×0.85 | none |
| Scar Tissue | T3 / 3 | Last Ditch cost | `LD%` ×0.75 (requires Last Ditch) | none |
| **Unmoved** (capstone) | T4 / 5 | block, perfect window, drain | block shatters at q ≥ 1.3 (not 1.0), perfect slice ⅓ → 0.42 of the window, `D(r)` cap 3.0 → 2.0 | none |

**Technique Points (combo nodes):** **Flurry I** (1) and **Flurry II** (2) each add **one hit** to the stagger combo, 3 → 5 hits (§4b.18).

**How nodes modify the baselines.** `Factor_final(L) = Base(L) × Π(node multipliers)`, with additive terms only for the floor and i-frames. Each product is clamped to **[0.5, 2.0]** except charge time (existing −40% cap). The base is **always the §4b.17 level curve**, so a respec cannot lose levels. **Worked example at L25** (a full Style path each; tiers 1-4 for Minigun and Howitzer, tiers 1-3 for Defense):
| L25 factor | Baseline (level only) | Minigun build | Howitzer build | Defense build |
|---|---|---|---|---|
| Jab cost, % of pool | 1.93 | 1.31 | 2.41 | 1.93 |
| Jab cycle, s | 0.25 | 0.19 | 0.25 | 0.25 |
| Jab poise chip | 8 | 12 | 8 | 8 |
| Mass shot off an incoming heavy per jab, % of the defender's m_max | 10% | 13% | 10% | 10% |
| Max mass m_max | 140 t | 119 t | 175 t | 140 t |
| Forming efficiency e, stamina per tonne | 4.28 | 4.28 | 3.85 | 4.28 |
| Upkeep u, stamina per tonne per second | 1.97 | 1.97 | 1.46 | 1.97 |
| Full-mass forming cost, % of pool | 17.7 | 15.0 | 19.9 | 17.7 |
| Full-mass hold, % of pool per second | 8.2 | 6.9 | 7.6 | 8.2 |
| Charge time T_full, s | 2.00 | 2.00 | 1.70 | 2.00 |
| Max throw speed, m/s | 31.8 | 31.8 | 35.0 | 31.8 |
| Speed floor | 0.36 | 0.36 | 0.41 | 0.36 |
| Regen delay, s | 0.65 | 0.65 | 0.65 | 0.49 |
| Parry window at r = 1, ms | 120 | 120 | 120 | 138 |
| Swipes to tear an equal-level obelisk | 12 | 12 | 12 | 10 |
| Dodge i-frames, s | 0.30 | 0.30 | 0.30 | 0.38 |
| Last Ditch tick, % MaxHP (if the perk is equipped) | 1.21 | 1.21 | 1.21 | 0.90 |

*Reading it:* Minigun halves the cost of spamming and strips 30% more mass per jab but pays with a smaller maximum heavy; Howitzer holds and throws bigger and faster but every jab is dearer; Defense changes no offense but widens every window and refunds stamina. All three are **bends**, which is why a one-time player can respec between them freely.

**Interaction with elements and hybrids** *(Phase 1 = Earth and Air; Fire and Water are Phase 2)*. Element riders multiply the same factors the paths touch, never the base curves:
| Element | Minigun | Howitzer | Hybrid | Defense |
|---|---|---|---|---|
| **Earth** | Stone-shard jabs strip **+20%** mass from obelisk segments (μ ×1.2) | Ripped rubble is already in the world: its mass forms at **e ×0.8**; Siege Splash is best against masonry (§3.3) | The Charge Bank is visible orbiting rubble | Slab block ×1.5 (existing); perfect parry sheers segments for one extra chunk |
| **Air** | Pressure jabs: cycle **−8%** and each jab slows an inbound projectile **3%** | Air heavies: v_max **+5%** | Air jabs bank **10%** instead of 8% | Parry window **+8%** |
| **Fire** *(Phase 2)* | Heat stacks: 3 stacks on a target add +15% jab damage | Fire mass lowers kit thresholds in the splash (§4.1) | Banked charge as heat adds poise on release | Fire block reflects +10% poise |
| **Water** *(Phase 2)* | Water jabs add +1 poise per hit | Water heavy gets +10% range | The bank decays after 4.5 s instead of 3 s | A perfect parry refunds +1% stamina |

**Hybrid (two-element) throws** (LB hold, §4b.15 #1) cost **×1.25 forming and upkeep** unless the Hybrid capstone is owned; they can use any path's modifiers except Minigun's jab nodes (jabs stay single-element).

**Fusion / school hybrids** (§4.1) stay a separate system: picking two schools unlocks Fusion *abilities*; the Style paths above are about *how* you fight, not *which* school.

**Phase gating.** Phase 1 (M4) ships the **per-level curves, free respec and 2 nodes each in Minigun, Howitzer and Defense** (Light Hands, Fast Hands, Cold Forge, Rifled Launch, Wide Eyes, Cheap Guard). **Phase 2** adds the rest of the node sets, the **Hybrid path including Last Ditch**, the Flurry nodes, the element riders and the mass clash.

### 4.5 Implementation (GAS)
- `UHeroAttributeSet`: `PowerLevel`, `BaseStrain`, `Energy`, `MaxEnergy`, `Health`, `MaxHealth`, `LightAlignment`, `DarkAlignment`, plus the **per-level curve attributes** of §4b.17 (`FormEfficiency`, `UpkeepPerKgSec`, `MaxThrowSpeed`, `ThrowSpeedFloor`, `StaminaRegenPct`, `StaminaRegenDelay`, `ActionCostMult`, `LastDitchTickPct`). Each is set from a curve by `PowerLevel` (**every level auto-raises every base factor**) and multiplied only by **Style-node** `GameplayEffect`s (§4.4); talents never add raw stats and a respec is free.
- `UDA_PowerCurve` (Data Asset): `UCurveFloat* StrainByLevel` (bake the table above), XP thresholds.
- Each ability = `UGameplayAbility` subclass in C++ (`UGA_HeavyPunch`, `UGA_HandBlast`, `UGA_GroundSlam`, `UGA_WindGust`) with tunables in `UDA_AbilityTuning`. Talents = `UGameplayEffect` modifiers + gameplay tags (`Talent.Air.Cyclone`) checked by abilities.
- **Feel layer** (Mortal Shell 2 / Gears punchiness): hit-stop 40–120 ms scaled by effective strain, camera shake via `UCameraShakeBase` / `ClientStartCameraShake`, controller rumble, short FOV punch, root-motion lunge into target (soft lock-on), slow-mo (0.2–0.4 s at 0.25×) only on "tier-breaking" hits (first time a material breaks plainly). A **stagger finisher** (Mortal Shell 2 reference) is built in **§4b.18** (poise break → 2.5 s window → dash and 3–5 hit combo ending in a launch or slam) and lands in M3b-ii.
- **Dueling Mode (lock-on boxing-style combat, universal stamina with a three-factor charge model (form, hold upkeep, throw speed), v3 layout with no modes: LT tap jab / LT hold grip and pin, RT heavy throw and smash, X block/parry (perfect parry → detonating riposte), B dodge and hold-break, RB shape cycle, LB element cycle, segmented mass projectiles, pull-apart parry, poise stagger and combo, offensive answers to heavies):** full spec in **§4b**. Combat-facing names: Energy attribute = **Stamina**.

### 4.6 Enemy and faction-agent scaling
- **Humans** (soldiers, PMCs): fixed-tier, use cover (Gears DNA), die or get subdued (morality hook).
- **Faction superhumans (AI agents)**: share the player's GAS abilities and power curve, offset by ±3 levels; Light agents prioritize civilians/shielding, Dark agents prioritize damage and use terrain abilities. Use **State Tree** for high-level modes (Patrol / Engage / Protect / Rampage). Their destruction goes through the same `UDestructionSubsystem`, so world damage is consistent.

---

---

## 4b. COMBAT SYSTEM — DUELING MODE

> **Status:** design proposal from Charlie's brief + review feedback, **revised Dec 14, 2026 to Charlie's v3 control scheme** (no Defense Mode, no modes at all: attacks on triggers and bumpers, defense and movement on face buttons) **plus the "Pull-apart parry" spec** (§4b.16) **plus the Dec 14 round-2 systems:** the three-factor stamina and charge model with per-level curves (§4b.17), hold-and-smash, poise stagger and the detonating riposte (§4b.18), rock-paper-scissors archetypes (§4b.19), and offensive answers to incoming heavies (§4b.20). Superseded mechanics are listed in §4b.0. The layout is labeled **"Recommended v3 layout (Charlie to confirm)"**. Every number marked *(tuning)* is a **starting value** in a Data Asset, not a fact. Everything under "Research basis" cites a source; everything else is design. Builds directly on the power curve in §4.3 (`P(L)`: 1.35× L1–10, 1.12× L11–25, 1.08× L26–40, 1.05× L41–50), the material break tiers in §3.3, the kit/support-graph destruction in §3.10–3.20, and the Energy attribute in §4.5, which **in combat is called Stamina** (same attribute: rename the UI label, keep `Energy` in code or rename once, with approval).

### 4b.0 What changed in the v3 control scheme
| Superseded (Dec 13 defense redesign) | Replaced by (v3) | Note |
|---|---|---|
| **LB tap = toggle Defense Mode**, with a 4 s auto-exit and the `IMC_Duel_Defense` input context | **No modes.** LB tap = cycle element; LB hold while throwing = hybrid throw | Defense is direct-mapped on face buttons, so nothing has to be toggled first |
| Defense Mode made LT/RT into **parry swipes** | **X** = block (hold) and parry (tap at impact); parry swipes against segmented throws are **X taps** | LT/RT go back to being purely offensive |
| **Shield** = hold LT+RT in Defense Mode | **Block** = hold **X**; it inherits the old shield strength, coverage and stamina rules (§4b.8) | Settles old open question "where does the shield go" |
| **Break a hold** = press LT+RT at the same time | **Mash B** while Grabbed, same `clamp(ceil(3/√r), 1, 6)` formula, then a 0.6 s dodge window (§4b.9) | LT+RT are heavy attacks now, so they are no longer free |
| **LT hold = Grip** (started on press); **RT tap = jab** | **LT tap (< 160 ms) = jab, fired on release; LT held past 160 ms = Grip**; **RT = heavy throw only** (hold to charge, release to throw) | The tap/hold split on LT returns, but the jab fires on release, so it never waits on a hold check |
| **RB hold = shape menu** (time slow) | **RB tap = cycle shape** Orb → Lance (obelisk) → Slab (cube) → Ring; the time-slow menu is **optional on hold RB** | Faster mid-combo; menu kept as an option (§4b.13) |
| **R3 = lock-on**, **RS flick = switch target** | **Y = lock-on** (fires on the first press); RS flick still switches target while locked | Lock-on auto-frames the camera, so the right thumb is free for face buttons |
| **Y = riposte / finisher** | **RT within 1.0 s after a successful parry = riposte/counter** | Y is lock-on now |
| **X = close-range melee string**, **A = jump** | Melee jab moves to **LT tap**; **A = jump/flight** | The M1 3-hit string is driven by LT taps |
| **D-pad ←/→ = cycle school** | **D-pad = special and morality powers**; element cycling is on LB | |
| **L3 = sprint**, R3 = lock-on | **L3 = sprint/boost**, **R3 = recenter camera** | |
| Segmented throws were "sheared" clusters of a pre-fractured GC | **Pull-apart parry** (§4b.16): the obelisk is N separate segment meshes; each X-tap tears one off as a physics chunk | Presentation and destruction upgrade; mass, swipe-count and damage formulas in §4b.7 are unchanged |

**Round 2 (Dec 14): what the stamina, charge, stagger and clash additions replace**
| Superseded | Replaced by | Where |
|---|---|---|
| Throw cost `0.30 × S_max × (m/m_max)^0.5` ("a full throw costs 30% at every level", jab ≈ 6.7%) | **Three-factor charge model**: forming cost per kg (efficiency), stabilization upkeep per kg per second, and a throw speed set at release by remaining stamina. A full-mass throw costs **30% at L1 and about 15% at L50** (not a constant 30%); a jab is a flat **3% S_max × Ea(L)** | §4b.17 |
| "Stamina caps mass" at `(s/0.30)²` | Mass keeps growing while the pool can pay; running dry freezes the mass, and a mass thrown on empty flies at the **speed floor** (about 25% at L1) | §4b.17 |
| Flat stamina regen 6% S_max/s | Regen rate **and** regen delay are per-level curves (6%/s and 1.2 s at L1, about 9.7%/s and 0.5 s at L50) | §4b.17 |
| Flight speed by mass tier (60–90 m/s down to 25–35 m/s) | **Max throw speed curve** `v_max(L)` with a size multiplier, plus the speed floor | §4b.17, §4b.14 |
| Grip drain 6% S_max/s, max hold `2.0 s × clamp(√ratio, 0.5, 4)` | Grip pins **1–2 s** (scales with power ratio), drains **15% S_max/s**, enemy breaks it by mashing B | §4b.18 |
| Perfect parry = first 40% of the window, "send it back" | Perfect parry = **first third** of the window; RT then **detonates** the projectile (50% of its mass becomes a counter-hit) | §4b.8, §4b.18 |
| Enemy staggered = 1.5 s riposte window | **2.5 s stagger window**: RT dashes up to 15 m into a 3–5 hit combo ending in a launch or slam; **6 s** stagger immunity afterwards | §4b.18 |
| Block chip `−10% S_max × q` | Per-hit block cost scaled by **`D(r)` = clamp(1/r, 0.1, 3)** (stronger attackers drain more) | §4b.8, §4b.17 |
| Out of stamina = block shatter only | **Winded** state: guard break, half-speed regen, no new heavies, one slow dodge always allowed | §4b.17 |

> **Dec 13 destruction sync (still valid):** the mass "rip from the world" source is **kit pieces in a structure graph** (§4b.6 #1, §3.11–3.12, §3.19); in v3 the rip is started by **holding LT on a kit piece with no enemy targeted**. Debris and removal rules for torn segments point to **§3.16**, and the full-size obelisk set piece is a **§3.15 Tier C** cached event.

### 4b.1 Design summary (the one-paragraph version)
Locking onto an **elite or faction AI agent** (Y) enters **Dueling Mode**: an MMA-like exchange, weighty but fluid, "boxing with magic". **Attacks live on the triggers and bumpers; defense and movement live on the face buttons; there are no modes.** **RT** is the heavy hand: hold to charge a throw, release to throw; projectiles grow in mass and size with level (paperback book → car → house → mansion) and with charge, and **stamina** pays for every throw. **LT** is the lead hand and the control hand: a quick tap is a **jab**, a longer hold **grips** the target in place while RT lands hits, and with no enemy targeted a hold on a kit piece **rips it loose** to throw. **RB** cycles the throw's **shape** (Orb, Lance/obelisk, Slab/cube, Ring), which changes its mass and how the opponent must answer it; **LB** cycles the **element**. **X** blocks when held and parries when tapped at impact; parrying a big obelisk **pulls it apart** segment by segment (§4b.16). **B** dodges, and mashing B breaks an enemy hold. Heavy throws come as **segmented forms of mass** (a long **obelisk**, a dense **cube**). Enemies telegraph with **color-coded flashes** that tell you *what* is coming. **Stamina is the universal resource** (§4b.17): every jab, heavy (by mass formed, held and launched), grip second, block hit, parry swipe, dodge, dash and flight second draws from one pool; leveling auto-raises efficiency, pool size, regen speed and throw speed, and **stronger opponents drain you faster** (scaled by 1/ratio), which matters less as you grow. Offense and defense each have a **big-damage route** (§4b.18): jab → grip → smash → stagger → combo, or perfect parry → detonate → stagger → combo. Against lighter enemies, **strike beats grab, grab beats block, block or parry beats strike** (§4b.19), and a defender can answer a heavy **offensively** by shooting it down with jabs or by throwing a bigger mass into it (§4b.20). **Crowds and city destruction stay free-aim** (no lock-on duel).


### 4b.2 Research basis (what the references actually do)
| Reference | Verified mechanic | What we take |
|---|---|---|
| **Mortal Shell 2: Harden** | Press and hold LB to Harden; lasts until hit or while held; an enemy that hits you while hardened is staggered; a **Harden bar** must recharge before reuse; hitting it right before impact is a **Perfect Harden** that deals break damage. **Red-flash attacks are unblockable attacks/grabs** that Harden doesn't stop. ([Rock Paper Shotgun](https://www.rockpapershotgun.com/mortal-shell-2-how-to-harden)) | LB-area defensive identity; color-coded telegraphs that tell you which response applies; a resource bar gating the defensive tool; **red = grab = special answer**. In the v3 layout (§4b.4) defense is direct-mapped on face buttons (X block/parry, B dodge), so LB is free for element cycling. |
| **Mortal Shell 2: Seals** | Block takes **break damage proportional to the blow**; a full break bar stuns you; **perfect block** (just before impact) negates break damage and inflicts break damage on the enemy; filling the enemy's bar allows a riposte; ranged attacks incl. thrown boulders can be parried but don't build break damage on the thrower. ([IGN wiki](https://www.ign.com/wikis/mortal-shell-2/Seals_Explained_-_Block,_Parry,_and_Harden)) | Poise/break meter model; riposte on break; the fact that big thrown objects can be parried. |
| **Sekiro** | **Deflect** = tap guard just as the blow lands; the **Posture** gauge fills when you block/get hit and fills the enemy's when you deflect; full posture = stunned / deathblow window; a mistimed deflect leaves a **fraction of a second** where you can't deflect again (anti-mash); **grab attacks can't be blocked or deflected, only dodged**. ([Eurogamer](https://www.eurogamer.net/sekiro-combat-system-explained-posture-perilous-attacks-how-to-deflect-dodge-counter-frame-data-6009)) | Parry-on-press with a short fail-lockout; posture/poise meter; **grab can't be parried**, matching Charlie's "break the hold, then dodge". |
| **Force Unleashed** | Default controls: **LT = Force Grip** (move gripped objects/enemies with the stick), **RB = Lock On**, plus Force Push/Lightning on face buttons; Grip ranks add multi-target. ([SuperCheats controls](https://www.supercheats.com/guides/star-wars-the-force-unleashed/getting-started), [upgrades](https://www.supercheats.com/guides/star-wars-the-force-unleashed/force-upgrades)) | LT as the "grip" hand (hold past 160 ms); a trigger-held telekinetic hold is a proven, readable verb. |
| **Control: Launch** | Telekinetically picks up objects and throws them, **consuming energy**; upgrades add damage, bigger objects ("Launch Strength"), launching **grenades/rockets back at enemies**, and holding up to 3 objects. ([Control Wiki](https://control.fandom.com/wiki/Launch)) | Throw-the-environment as the core verb; energy-gated; **sending a parried segment back** as the parry reward; object size gated by progression. |
| **inFamous: Second Son** | Good karma powers emphasize **precision / non-lethal**; evil powers emphasize **area-of-effect and destruction**. ([StrategyWiki](https://strategywiki.org/wiki/InFAMOUS_Second_Son/The_Karma_System)) | Light/Dark flavor of shapes and talents (§4b.11): Light shapes lean control, Dark shapes lean area. |
| **Unreal Enhanced Input** | Trigger states: **Started** (evaluation begins, e.g., first press), **Ongoing**, **Triggered**, **Completed**, **Canceled**; **Hold** trigger fires after `HoldTimeThreshold`; chorded-action triggers exist (`UInputTriggerChordAction`). ([Epic docs](https://docs.unrealengine.com/en-US/enhanced-input-in-unreal-engine/), [chord API](https://dev.epicgames.com/documentation/unreal-engine/API/Plugins/EnhancedInput/UInputTriggerChordAction?lang=en-US)) | Arm every parry on **Started** (instant). The v3 tap/hold splits on LT and X are resolved on release or by a 160 ms timer, and the fast action never waits on the press path (§4b.3). |

*Prototype* was not researched for this doc; nothing here depends on it.


### 4b.3 Input design: timing rules (no modes)
**Design rule:** **attacks live on the triggers and bumpers; defense and movement live on the face buttons; there are no modes.** Every button keeps one job in every situation, except where a deliberate tap-vs-hold split is listed below, and those splits are resolved so the fast action never waits.

1. **LT tap vs hold (the one deliberate split).** LT down starts a timer.
   - Released **before 160 ms** *(tuning)* → **jab**, fired **on release**. Added latency = the tap length itself (about 80–130 ms for a normal tap), never a wait for a hold check.
   - Still held **at 160 ms** → **Grip** starts (targeted enemy) or **rip** starts (no enemy targeted, a kit piece or loose object under the reticle). **No jab** is fired afterwards, on release or otherwise.
   - A 160 ms threshold is short enough that a grip feels immediate and long enough that ordinary taps do not turn into grips. Expose it in settings (120–220 ms).
2. **RT.** Press starts the **charge**; release throws. There is no RT tap attack: light attacks are LT taps. **RT within 1.0 s** *(tuning)* after a **successful parry** is a **riposte/counter** (×2 strain, auto-assembled mass, §4b.11). After a **perfect parry** against a projectile, RT is instead the **detonating riposte** (0.4 s window, §4b.18). RT during an enemy **stagger** is the **dash + combo** (§4b.18).
3. **X tap vs hold (parry vs block).** X down **arms a parry immediately** (bind **Started**), so parry timing is never delayed.
   - If an attack arrives inside the parry window (§4b.8) → **parry**.
   - If X is still held **160 ms** *(tuning)* after the press and no parry happened → **block** raises (the old shield rules). Releasing X drops the block.
   - A tap released before 160 ms that parried nothing is a **whiffed parry** (150 ms lockout, item 6).
   - Against a segmented obelisk, **each X tap is one swipe** (§4b.7, §4b.16). Holding X does not swipe, except the auto-tear at power ratio ≥ 3 (§4b.16).
4. **RB.** Each **tap** cycles the shape; taps within **0.25 s** *(tuning)* of the previous one are ignored (lockout). Works **mid-charge**. **Hold RB ≥ 0.30 s** *(tuning)* opens the optional time-slow shape menu (§4b.13) if that option is enabled.
5. **LB.** Each **tap** cycles the element. **Holding LB while releasing RT** makes the throw a **hybrid throw** (§4b.4; behavior is an open question, §4b.15).
6. **Fail lockout (Sekiro-style):** a parry whose window expires with no hit applies a **150 ms** *(tuning)* lockout to further parries (anti-mash). It does not apply to swipes against a segmented throw that is still in flight.
7. **Input buffer:** 120 ms buffer for parries, swipes, dodges, B break-mash presses and releases, so inputs pressed a hair early during recovery still fire. X presses during a swipe's 0.18 s recovery are buffered (§4b.16).
8. **B.** Tap = dodge. **While Grabbed**, each B press counts toward breaking the hold (§4b.9). B during an RT charge = **feint** (cancel, refund 50% of the stamina spent forming; upkeep is not refunded).
9. **Y.** Lock-on fires on the **first press** (no double-tap wait). Right-stick flick switches target while locked on. Pressing Y while locked on releases lock-on.
10. **Grip release:** releasing LT ends the grip. A grip also ends when its **pin time** runs out (§4b.18) or when stamina hits 0 (unless the **Last Ditch** perk pays in HP, §4b.17). Starting a block or dodge does not cancel a grip; being Grabbed does.

### 4b.4 Controller mapping — Recommended v3 layout (Charlie to confirm)
Xbox / PlayStation names. The same layout is used in Dueling Mode and in free-aim.
| Xbox | PlayStation | Action | Notes |
|---|---|---|---|
| **RT** (hold → release) | **R2** | **Heavy throw.** Hold to charge, release to throw (shape decides the form) | Within **1.0 s** after a successful parry: **riposte/counter**; after a perfect parry: **detonate**; in an enemy stagger: **dash + combo** |
| **LT** tap (< 160 ms) | **L2** | **Jab**: light melee or ranged elemental attack, fired on release | 5% mass, KindMult 0.6 (§4b.6) |
| **LT** hold (> 160 ms) | **L2** | **Grip/hold** the targeted enemy; with **no enemy targeted**, hold on a kit piece to **rip it loose** (§3.19), then RT throws it | Grip drains 15% S_max/s × D(r) × Ea(L) and pins for 1–2 s (§4b.10, §4b.18) |
| **RB** tap | **R1** | **Cycle throw shape**: Orb → Lance (obelisk) → Slab (cube) → Ring → Orb | 0.25 s lockout between taps; works mid-charge; HUD icon; 0.3 s shape-change recovery |
| **RB** hold (≥ 0.30 s) | **R1** | **Optional** time-slow shape menu (§4b.13) | Off by default until Charlie decides (§4b.15) |
| **LB** tap | **L1** | **Cycle element** (Earth ↔ Air in Phase 1; Fire/Water later) | |
| **LB** hold + throw | **L1** | **Hybrid throw** | Behavior open (§4b.15) |
| **X** hold | **Square** | **Block** (inherits old shield strength, coverage and stamina rules) | |
| **X** tap at impact | **Square** | **Parry** (existing window formula); against segmented throws each tap is a **swipe** | |
| **A** | **Cross** | **Jump / flight** | |
| **B** | **Circle** | **Dodge**; **mash B** to break a hold (then 0.6 s dodge window); feint during an RT charge | |
| **Y** | **Triangle** | **Lock-on** (fires on first press; press again to release) | Enters Dueling Mode for `Duelist` targets |
| **RS flick** | **RS flick** | **Switch target** while locked on; otherwise camera | |
| **R3** | **R3** | **Recenter camera** | |
| **L3** | **L3** | **Sprint / boost** | |
| **LS** | **LS** | Move | |
| **D-pad** | **D-pad** | **Special and morality powers** | Assignments open (§4b.15) |

Base costs *(starting values; the full table, the per-level action multiplier `Ea(L)` and the opponent multiplier `D(r)` are in §4b.17)*: jab 3% S_max, dodge 4%, each parry/swipe 1.5% (always, so swiping is not free), block 5% up-front + 2%/s + 6% per absorbed hit, boost-dash 8%, flight 3%/s inside a duel.
**Free-aim (not locked on: crowds, city, grunts):** same layout. RT = heavy throw at the reticle; LT tap = jab toward the reticle; LT hold on a world object or kit piece = grip/rip (Force Unleashed pattern: hold, move with the stick); X block/parry works against incoming projectiles. Area attacks and city destruction use the **Ring/Slab** shapes.
**Accessibility:** the LT and X tap thresholds (160 ms), RB lockout (0.25 s) and riposte window (1.0 s) are exposed in settings; optional assist "auto-parry light attacks" (off by default). A toggle for the optional RB-hold menu is in settings.


### 4b.5 Dueling state machine
**Scope:** a Duel is active only while **locked on (Y) to an entity with the `Duelist` gameplay tag** (elites, bosses, faction superhuman agents). Locking a normal enemy gives camera lock only. Crowd fights and city smashing use free-aim; the same abilities exist there, without the duel layer.
**There are no stances or modes.** Blocking and parrying are actions available from Neutral, not a mode.
~~~
                 ┌──────── ShapeMenuOpen (optional overlay; hold RB; world at ~15%) ────────┐
                 │                                                                          │
   ┌──────► NEUTRAL ──RT press──► ATTACKING (Charge | Hold | Release | Recovery) ──► NEUTRAL │
   │           │  ▲                  LT tap (<160 ms, release) ──► JAB ──► NEUTRAL            │
   │           │  │                  stamina 0 while Attacking ──► forced release in 0.5 s    │
   │  LT hold  │  │                  (floor speed; Last Ditch pays upkeep in HP instead)      │
   │ (>160 ms) ▼  │
   │       HOLDING (grip pins 1–2 s; RT smash allowed; drain 15% S_max/s × D(r))
   │           │ pin timer ends / enemy mashes B free / LT release ──► NEUTRAL
   │           │ stamina 0 ──► LAST DITCH (perk: HP pays, floor 10% HP) ──► else WINDED
   │           ▼
   │    smash / detonation lands ──► enemy poise full ──► ENEMY STAGGERED (2.5 s)
   │                                         └─ RT ──► dash (≤15 m) ──► 3–5 hit combo ──► launch/slam ──► 6 s immunity
   │
   │    BLOCKING (X held ≥160 ms) | PARRY (X tap in window) ── success ──► riposte window (RT, 1.0 s)
   │           │                                  └─ perfect (first ⅓ of window) ──► DETONATE window (RT, 0.4 s)
   │           │ block shatter / stamina 0 ──► GUARD BREAK ──► PLAYER STAGGERED (0.8 s) + WINDED
   │
   └── dodge (B) ◄── GRABBED (enemy hold; B presses fill Break meter) ──meter full──► dodge window (0.6 s)
                          └── windup completes first ──► heavy hit lands ──► PLAYER STAGGERED
~~~
| State | Enter when | Allowed inputs | Exit when | Key rules |
|---|---|---|---|---|
| **Neutral** | Lock-on acquired; any state completes | everything | any transition below | Stamina regen after the regen delay (`regen%(L)` of S_max per second, §4b.17); paused while any drain is active |
| **Attacking** | RT pressed | LT tap (a jab; the charge keeps growing and the jab pays its own cost), LT hold (Grip), RB tap (shape), LB, dodge, feint (B), X | release + recovery done | Mass grows over `T_full(L)`, paid per kg formed; **holding a formed mass drains upkeep** per kg per second; release speed set by remaining stamina (§4b.17); stamina 0 forces release after 0.5 s; cross recovery 0.5–0.8 s scaled by mass tier; **feint** = cancel the charge with B, refunds 50% of the stamina spent forming (upkeep is not refunded) |
| **Jab** | LT tap released before 160 ms | buffered follow-ups | recovery done | Jab recovery 0.25 s |
| **Holding** | LT held past 160 ms, target in grip range (30 m *(tuning)*), target not Unholdable | RT attacks (the **smash**), RB tap, move (slow strafe) | LT released; **pin timer** ends (1–2 s); enemy mashes B free; stamina ≤ 0 (unless **Last Ditch**) | Enemy cannot start attacks or dodge; RT strain ×1.5 ("pinned"), heavy landed during the grip = **smash** (≈85% damage and 2× poise damage at equal level, §4b.18); drain **15% S_max/s** × D(r) × Ea(L) |
| **Last Ditch** *(perk, flagged)* | Holding or Attacking with stamina at 0 and the perk equipped | RT release, LT release | HP reaches the 10% floor, LT released, throw released, pin ends | Grip and formed-mass upkeep are paid in **HP**: `LD%(L)` of MaxHealth per 0.25 s tick (2.0% at L1); never below 10% HP (§4b.17) |
| **Winded** | Stamina reaches 0 (no Last Ditch), or a guard break | move, dodge (one slow dodge always allowed, half i-frames), release a formed mass | stamina back to 20% S_max | No new heavy charge, no grip, no block, no parry swipes; regen ×0.5 and regen delay ×1.5; formed mass auto-releases at the speed floor (§4b.17) |
| **Detonate window** | **Perfect parry** (first ⅓ of the window) against a projectile | RT (punch through and detonate), otherwise the normal parry result | 0.4 s *(tuning)* elapses | The caught projectile hangs in the hands (60 ms hit-stop, then held); RT turns 50% of its remaining mass into a counter-hit on the thrower (§4b.18) |
| **Blocking** | X held ≥ 160 ms and no parry occurred | release X, dodge | X released; block shattered; Grabbed | Block visual on hands (§4b.8); move at slow strafe |
| **Grabbed** | Enemy heavy *Grab* telegraph connects | **B presses only**; no attacks, parries or block | meter full (→ dodge window) or windup completes (hit lands) | B presses while *not* grabbed are dodges |
| **Staggered (self)** | Poise full, block shatter, heavy hit | none (mash-free 0.8–1.2 s) | timer | Enemy gets a free hit window; god-mode scaling shortens it |
| **Staggered (enemy)** | Enemy poise bar full (jab chip, smash, detonation or 4 clean deflects) | RT = **dash (≤ 15 m, motion warp) into a 3–5 hit combo** ending in a launch or slam | **2.5 s** *(tuning)*, then **6 s stagger immunity** | Combo hits at 1.5–2× damage; the old riposte cross is still available if RT is pressed within 1.0 s of a parry that did not stagger (§4b.18) |

**Telegraph colors** (proposal; also give each a distinct audio cue and an icon glyph for color-blind players, and don't reuse the Light/Dark faction palette). **Obelisk and cube now have distinct flashes and sounds** so the player knows whether to tear or dodge:
| Flash | Meaning | Correct response | Sound cue | MS2/Sekiro analogue |
|---|---|---|---|---|
| **White/cyan** | Light attack (energy bolt, weapon swing) | X tap at impact = parry (or hold X = block) | short high tick | Parry/deflect |
| **Violet, banded** *(split)* | **Obelisk / Lance** segmented throw: visible seams/bands along its length | **X-tap swipes** tear segments off (§4b.16) | rising hum with a rhythmic pulse per segment | — |
| **Deep indigo, solid** *(split)* | **Cube / Slab** dense throw: no seams, single mass | **Dodge** (or block); X only catches and slips (§4b.16) | low grinding drone | — |
| **Amber** | Heavy *area* attack (wide blast, wave) | Dodge out of the area, or block | wide low swell | Sekiro "perilous" area |
| **Red** | **Grab/hold** heavy attack | Mash **B** to break, then dodge; can't be parried or blocked | sharp alarm sting | MS2 red flash = unblockable/grab; Sekiro grab = dodge-only |


### 4b.6 Projectiles: mass, size, charge, stamina
**Formulas** *(all tuning)* with `P(L)` from §4.3:
- **Max projectile mass:** `m_max(L) = 1.5 kg × (P(L)/100)^2.6` → the paperback-book-at-L1 start (1.5 kg).
- **Bounding diameter** (assembled rubble, effective density 300 kg/m³): `d = ( 6·(m/300) / π )^(1/3)`. Elemental constructs reuse the same size for hit volume.
- **Stamina pool:** `S_max(L) = 100 × (P(L)/100)^0.8`.
- **Stamina cost of a throw (replaced, Dec 14):** a heavy now has **three stamina factors**, formed in §4b.17: **(1) forming efficiency** (stamina per kg of mass formed, `e(L)`), **(2) stabilization upkeep** (stamina per kg per second while a formed mass is held, `u(L) = ρ(L)·e(L)`) and **(3) throw speed** set at release by the stamina left over versus the mass thrown. A full-mass cross **forms** for **30% of the pool at L1 improving to 14.5% at L50** (column below); holding it and launching it cost more. The old `0.30 × S_max × (m/m_max)^0.5` rule and the "a 5%-mass jab costs ≈6.7%" figure are gone: a jab is a flat **3% S_max × Ea(L)** action (§4b.17).
- **Stamina and mass (replaced, Dec 14):** the old "affordable mass = `(s/0.30)²`" cap is gone. Mass keeps growing during the charge while the pool can pay for it; if the pool empties the mass freezes and, unless Last Ditch pays, is forced out 0.5 s later **at the speed floor**. So "more stamina allows more mass" is still felt, but as a **size-versus-speed-versus-stamina trade** at release (§4b.17), not a hard cap.
- **Charge:** mass grows exponentially from the jab floor (5% of `m_max`) to the cap over **`T_full(L) = max(1.0, 3.0 − 0.04·L)` s** (unchanged: this is the *growth timer*; stamina is a separate limiter, §4b.17) (2.96 s at L1 → 1.0 s at L50). *This replaces the 1.5 s in §4.3's ChargeMult: ChargeMult 1.0→3.0 now ramps over `T_full(L)` in lockstep with mass.* "As you grow stronger you charge faster" is therefore built in; talents can subtract up to 40% more.
- **Strain on impact (ties to §3.3 tiers):** `Strain = P(L) × KindMult × ChargeMult × ShapeStrainMult × TalentMult × ElementVsMaterial`. KindMult: jab 0.6, cross 1.0, riposte cross 2.0. A full-charge cross is **3×P(L)**. **ChargeMult follows the mass** (§4b.17): `ChargeMult(m) = clamp(1 + 2·ln(m/m0)/ln 20, 1, 3)` with `m0 = 5% of m_max`, so a half-mass throw is ×2.6, not ×2.
- **Blast radius** reuses §4.3: `R = R0 × (Strain/S0)^(1/3)`; the projectile's physical footprint adds its own radius (`d/2`).

| L | P(L) | Max mass (full charge) | Bounding size | "Looks like" | S_max | Form cost of a full-mass throw (stamina, % of pool) | Full-charge time | Full-charge strain (3×P) |
|---|---|---|---|---|---|---|---|---|
| 1 | 100 | 1.5 kg | 0.21 m | paperback book | 100 | 30 (30.0%) | 2.96 s | 300 |
| 3 | 182 | 7.1 kg | 0.36 m | stack of books / toolbox | 162 | 45 (27.9%) | 2.88 s | 547 |
| 5 | 332 | 34 kg | 0.60 m | cinder-block / small crate | 261 | 68 (26.0%) | 2.80 s | 996 |
| 8 | 817 | 353 kg | 1.3 m | barrel / washing machine | 537 | 125 (23.3%) | 2.68 s | 2,452 |
| 10 | 1,489 | 1.7 t | 2.2 m | compact car | 868 | 188 (21.7%) | 2.60 s | 4,468 |
| 15 | 2,625 | 7.3 t | 3.6 m | van / delivery truck | 1,365 | 277 (20.3%) | 2.40 s | 7,874 |
| 20 | 4,626 | 32 t | 5.9 m | city bus / small shed | 2,149 | 407 (18.9%) | 2.20 s | 13,877 |
| 25 | 8,152 | 140 t | 9.6 m | shipping container (loaded) | 3,381 | 598 (17.7%) | 2.00 s | 24,457 |
| 30 | 11,978 | 380 t | 13.4 m | **house** | 4,600 | 777 (16.9%) | 1.80 s | 35,935 |
| 35 | 17,600 | 1,034 t | 18.7 m | large house | 6,258 | 1,009 (16.1%) | 1.60 s | 52,800 |
| 40 | 25,860 | 2,811 t | 26.2 m | warehouse-section | 8,513 | 1,311 (15.4%) | 1.40 s | 77,580 |
| 45 | 33,005 | 5,301 t | 32.3 m | apartment block chunk | 10,348 | 1,548 (15.0%) | 1.20 s | 99,014 |
| 50 | 42,123 | 9,997 t | 39.9 m | **mansion / estate** | 12,578 | 1,827 (14.5%) | 1.00 s | 126,370 |

**Reading the table against the break tiers (§3.3, L0 thresholds):** wood 1,000 breaks at a full-charge cross from **L5–6**; concrete 3,500 at **L10** (4,468 > 3,500 ✓, and the "car" at L10 is the visual); metal 12,000 at **L20** (13,877); armored 20,000+ at **L24–25**. The projectile *getting visibly bigger* at the same levels the material tier falls is the intended "I'm getting stronger" read. **House-sized arrives at L30 and mansion-sized at L50**; if that feels too late in playtests, raise the exponent 2.6 → 2.9 (house at ~L25, mansion at L45) rather than changing `P(L)`.
**Where the mass comes from (assembly):**
1. **Rip from the world** (preferred, "environment as ammo", Control Launch lineage): pull nearby loose Chaos pieces/props/rubble, and **kit pieces** (§3.11: posts, wall panels, roof panels, beams) started by **holding LT with no enemy targeted** (§4b.10), within a pull radius of 10 m (L1) growing to 60 m (L50) *(tuning)*. **Ripping a kit piece removes it from its structure graph and triggers a `Recompute` (§3.12)**, so ripping a load-bearing post can collapse the building (§3.19); the pull prefers loose rubble, then non-load-bearing pieces, then load-bearing ones last. Piece mass counts toward the throw (a 35 kg post ≈ L5, a 150 kg wall panel ≈ L7, *(derived)*). Source pieces visibly leave the world and orbit the hand during the charge.
2. **Conjure** when the world has too little loose mass: use **virtual mass** (Niagara + element mesh) so mass/size/strain are identical but nothing physical was consumed. The school flavors it: Earth = rock accretion, Air = compressed pressure sphere with debris swirling, Fire = plasma core, Water = water mass.
3. **At mansion scale never simulate hundreds of bodies:** assemble as **one proxy actor** (Nanite/instanced rubble cluster + convex/sphere collision proxy) and on impact swap to a **pooled pre-fractured GC** (one per size tier) with strain applied. See §4b.14.


### 4b.7 Segmented mass projectiles: long obelisk vs dense cube
**Idea (Charlie):** heavier attacks are **long forms of mass**, e.g. an obelisk shaped like the Washington Monument (at a smaller scale). The defender **parries off pieces of the mass one swipe at a time**. *(Tuning values throughout.)*

**Forms** (tied to the shape cycle on RB, §4b.13):
| Form | Shape it comes from | Build | Defense answer | Attack intent |
|---|---|---|---|---|
| **Obelisk (long)** | **Lance** (charged Lance becomes the obelisk) | Many **light segments** stacked along its length | **Parry swipes**, one segment (or part) at a time | Keep the opponent busy and chip at them |
| **Cube (dense)** | **Slab** (charged Slab becomes the cube) | **2 dense segments** (halves), each far above an equal-level defender's per-swipe capacity | **Dodge** (or block); parry only works at a big power advantage; an X press catches it, strains 0.3 s and slips off (§4b.16) | Overwhelm the defense: dodge or take the full damage |
| Orb | Orb | 1 segment (light) | one swipe | Neutral jab/cross |
| Ring | Ring | Area wave, not a mass projectile | dodge / block | City and crowd clearing |

Rule of thumb: a **charged** throw (ChargeMult ≥ 2.0, i.e. held past ~half of `T_full`) takes the segmented form of its shape; jabs and light throws stay single-segment.

**Geometry of the obelisk** *(tuning)*: proportions follow the Washington Monument's roughly 169 m height to ~17 m base (about 10:1). Size from mass at an effective density of 2,600 kg/m³ (stone): **L1 ≈ 0.46 m tall, L10 ≈ 4.8 m, L30 ≈ 29 m, L50 ≈ 87 m**. A **full-size (~169 m) obelisk** is allowed only as a **pre-fractured, cached late-game set piece** (Chaos cache / baked collapse, §3.6) if performance allows, never as a live simulated throw.

**Segment count** *(tuning)*: `N_seg(L) = min(18, 6 + round(L/4))` → L1: 6, L10: 9, L30: 14, L50: 18. **Cap segments at 15–20 per throw** (18 chosen) for performance and readability; segment mass = `M / N_seg`.

**Per-swipe parry capacity** *(tuning)*: `C(L_def) = m_max(L_def) / 12`, so capacity scales with the defender's power on the same curve as mass (×(P/100)^2.6). At equal level a full-charge obelisk therefore needs **12 swipes**.

**Swipes needed** = `clamp( ceil(M_projectile / C(L_def)) , 1, 30 )`.
- Equal level: **12**. Weaker defender: climbs to the **30** cap (the "10–30 swipes" weak-player case). Stronger defender: falls to **1**, and **one swipe flings the whole thing aside** once `C ≥ M`, i.e. when the defender's max mass is ≥ 12× the projectile's mass, a power ratio of about **2.6×** (≈ 3 levels early-game, more later).
- **Segment rule:** one swipe removes up to `C` of mass from the segment nearest the defender. If a segment's mass ≤ C, one swipe removes the whole segment (and any leftover capacity carries into the next segment). If a segment is heavier than C, it takes `ceil(m_seg / C)` swipes and visibly cracks between them.
- **Swipe cadence:** a swipe occupies **0.18 s** *(tuning)*, so 12 swipes ≈ 2.2 s and 30 ≈ 5.4 s. Set obelisk flight time so an equal-level defender can finish 12 swipes but a weaker one can't. **Segmented forms fly at 0.35 × the ordinary throw speed** *(tuning)* `v = 0.35 · v_form · speedRatio` (§4b.17), which makes the flight time **≈ 2.6 s at a 28 m duel range for an L10 thrower** (2.3–3.1 s across L1–L50) and scales as **1 / speedRatio**: an obelisk thrown on a drained pool crawls at the speed floor and gives the defender up to 4× the swipe time (it is also trivial to dodge). Leftover segments hit.
- **Partial parry:** damage is reduced **in proportion to the mass deflected**: `Damage = Damage_full × (1 − M_deflected / M_total)`. Example, 12-swipe obelisk: 3 segments' worth deflected → 75% damage; half → 50%; all → 0%.
- **Chip:** each segment that is *not* deflected and reaches the defender deals its share; a fully undefended obelisk deals `Damage_full` (§4b.12 formula). Obelisk strain multiplier 1.6 (Lance), cube 0.7 (Slab) as in §4b.11.
- **Swipe reward:** each sheared segment flies off as debris (§4b.14). If the defender's swipe lands in the **perfect** part of the window (the **first third**, ≈33% *(tuning)*; was 40% before Dec 14), the segment is **sent back** at the thrower (Control's Launch lineage) as a chip hit worth `10%` of one segment's share *(tuning)*, **and the whole remaining projectile can be detonated with RT** (§4b.18).

**Worked examples: LONG obelisk (full charge)**
| Thrower L | Mass M | Obelisk size (H × base) | Segments | Segment mass | Defender capacity at equal level | Swipes needed, equal level | Swipes, big gap (defender much stronger) | Swipes, defender much weaker |
|---|---|---|---|---|---|---|---|---|
| 1 | 1.50 kg | 0.46 m × 0.05 m | 6 | 0.25 kg | 0.13 kg | 12 | 1 (defender L6) | — (no weaker level) |
| 10 | 1.68 t | 4.78 m × 0.48 m | 9 | 186.9 kg | 140.2 kg | 12 | 1 (defender L20) | 30 (defender L5) |
| 30 | 380 t | 29 m × 2.91 m | 14 | 27.15 t | 31.68 t | 12 | 2 (defender L40) | 30 (defender L20) |
| 50 | 9997 t | 87 m × 8.66 m | 18 | 555 t | 833 t | 12 | 1 (defender stronger) | 30 (defender L40) |

**Worked examples: DENSE cube (full charge, 2 segments)** — "segment mass ÷ defender capacity"; above 1.0 the segment can't be sheared by one swipe and needs more swipes than there is time for, so it's an overwhelm.
| Thrower L | Mass M | Cube side | Segments | Segment mass | Equal level | Big gap (defender much stronger) | Defender much weaker |
|---|---|---|---|---|---|---|---|
| 1 | 1.50 kg | 0.08 m | 2 | 0.75 kg | 6.0 | 0.12 (defender L6) | — |
| 10 | 1.68 t | 0.86 m | 2 | 841.1 kg | 6.0 | 0.32 (defender L20) | 296.8 (defender L5) |
| 30 | 380 t | 5.27 m | 2 | 190 t | 6.0 | 0.81 (defender L40) | 71.2 (defender L20) |
| 50 | 9997 t | 15.67 m | 2 | 4998 t | 6.0 | — | 21.3 (defender L40) |

**Note (Dec 14):** the two worked-example tables were empty placeholders in the previous revision; they are filled here from the §4b.6/§4b.7 formulas, with the defender levels shown in each cell.

**Reading the tables:** at equal level the obelisk is a 12-swipe parry test and the cube is a dodge test. A defender far stronger than the thrower flings either aside in one swipe (god-mode read). A defender far weaker faces up to 30 swipes against an obelisk and an unparryable cube. At L50 vs a L40 defender the obelisk is already at the 30-swipe cap.

**Rock-paper-scissors with dodge** *(proposal)*:
| | **Obelisk (long)** | **Cube (dense)** | **Grab (red)** |
|---|---|---|---|
| **Parry swipes** | **Wins**: shear segments; perfect swipes chip the thrower | **Loses** at equal level (overwhelm) | Can't parry |
| **Dodge** | Works, but gives up the chip and the poise reward | **Wins**: clean avoidance | Only after breaking the hold |
| **Block** (hold X) | Absorbs; drains stamina per segment impact | Absorbs if strong enough, else shatters | Can't block a grab |
| **Counter-throw** | Throw a cube at a parry-happy opponent | Throw an obelisk at a dodge-happy opponent | — |

So: obelisk beats turtling, cube beats parrying, dodge beats cube, grab beats blocking. AI duelists pick forms to punish the player's habits (§4b.14). Two more triangles extend this: **strike / grab / block** against lighter enemies (§4b.19) and **shape versus shape when two masses collide** (§4b.20).

**Same rules for enemies and AI agents throwing at the player**, and for the player throwing at them: capacity, swipes, segment shearing and partial-parry damage use the same formulas with attacker/defender swapped. AI defenders swipe with a reaction delay of **0.25–0.35 s** *(tuning)* and a per-swipe success chance by difficulty (e.g., 70/85/95%), so a long obelisk reliably keeps a weaker AI busy.


### 4b.8 Block and parry on X: rules, visuals and audio
Let `I` = attack impact = `P(L_att) × AttackKindMult` with **Light 0.6, Area 1.0, Heavy-grab 2.0** *(tuning)*; `R` = defender's resist = `P(L_def) × ResistMult` (default 1.0). **Power ratio `r = R / I`** (higher = defender stronger). Use the *level-based* `P` so the ratio tracks the same curve that gates the world.

**1) Parry (X tap at impact).**
- Window = `120 ms × clamp(√r, 0.5, 4)` measured against the impact frame (early presses within the window succeed, as with "just before the attack connects" in MS2/Sekiro). The parry is armed on press (Started), so it is never delayed by the block check (§4b.3 item 3).
- Examples (`r` for a light attack from the listed level against an L10 player): L10 → r=1.67 → **155 ms**; L5 → r=7.5 → **329 ms**; L1 → r=24.8 → **480 ms** (clamped at ×4); an L20 attacker → r=0.54 → **88 ms**.
- **God-mode auto-deflect (unchanged):** if `r ≥ 8`, light attacks are deflected automatically with no input (e.g., an L10 player auto-deflects light attacks from enemies ≤ L4; an L30 player auto-deflects light attacks from ≤ L14). Segmented throws use the swipe-capacity rule in §4b.7 instead. Show a small deflect spark so it reads as power. Area/heavy/grab attacks never auto-deflect.
- **Success (light attack):** attack nullified; attacker takes **Poise damage** `= 25 × clamp(√r, 0.5, 2)` of a 100-point poise bar (elites 150) *(tuning)*; 4 clean deflects ≈ stagger at equal power. **Poise** recovers 15/s after 1.5 s without being hit (Sekiro posture / MS2 break bar model). Opens the **1.0 s riposte window** (RT).
- **Segmented throw:** each X tap is a swipe that tears mass per §4b.7 and §4b.16. A swipe outside any window is a whiff (150 ms lockout).
- **Perfect parry:** within the **first third** of the window (≈33% *(tuning)*; the window is `120 ms × clamp(√r, 0.5, 4)`, so the perfect slice is 40 ms at r = 1, 20–160 ms across the clamp) → sends the attack/segment back (chip), adds +50% poise damage, and against a **projectile** opens the **detonate window**: RT within 0.4 s punches through and detonates it, turning 50% of its remaining mass into a counter-hit on the thrower (§4b.18).
- **Failure:** you take the hit (damage per §4b.12), plus the 150 ms lockout.
- **Cost:** 1.5% S_max per parry/swipe × `Ea(L)` × `D(r)` *(starting values, §4b.17)*: parrying a stronger attacker costs more (`D(r) = clamp(1/r, 0.1, 3)`), parrying a much weaker one is almost free. A perfect parry refunds half the cost.

**2) Block (hold X).** Inherits the old shield rules unchanged except for the input.
- Raise: X held ≥ 160 ms with no parry (§4b.3). Release X to drop it.
- **Strength:** `S_sh = P(L) × ShieldMult(shape) × (0.5 + 1.5·h)` where `h` = fraction of the **0.4 s** raise-time held. Shape multipliers *(tuning)*: **Slab/cube 1.5** (front only), **Orb 1.0**, **Ring 0.8** (all-around), **Lance/obelisk 0.6** (weak, but **spikes back**: reflects 30% of absorbed impact as strain).
- **Coverage:** Slab 0.85 (frontal 120°), Orb 0.6 (frontal dome), Ring 1.0 (360°), Lance 0.3.
- **Cost** *(starting values, §4b.17)*: 5% S_max up-front + 2% S_max/s while held (both × `Ea(L)`), **plus 6% S_max × `Ea(L) × D(r)` per absorbed hit** (a perfect block pays 25% of that). A block that runs the pool to 0 is a **guard break** (§4b.17).
- **Resolution** with `q = I / S_sh` (covered part; the uncovered leak, `c_leak = max(0, c − coverage)`, takes damage per §4b.12):

| q | Outcome | Stamina effect |
|---|---|---|
| ≤ 0.25 | Absorbed, a **perfect-block** spark; reflects a small poise hit | 25% of the per-hit cost |
| 0.25–1.0 | Absorbed | per-hit cost above (replaces the old −10% S_max × q chip) |
| ≥ 1.0 | **Shatters**; excess impact (`I − S_sh`) goes through as damage; staggered 0.8 s | **−min(S_current, 35% S_max × q)** |

- Against a segmented throw the block absorbs **segment by segment**: each segment impact is its own `q` using that segment's share of `I`.
- Blocking answers **amber area attacks** and **dense cubes** when you can't get clear; at big power gaps it holds trivially (q ≪ 1) without removing the stamina drain. A grab (red) can't be blocked.

**3) Visual cue: energy around the hands, distinct for block and parry (Charlie's earlier request, re-homed).**
- **Attach:** one Niagara system component per hand, attached to the hand sockets (`hand_l`, `hand_r`) of the hero skeleton; follows the hands through animations. Optional forearm ribbon between wrist and elbow.
- **Block look per element** *(proposal)*: a **held shell/field** in front of the body. **Earth** = orbiting stone shards + dust, amber glow; **Air** = cyan-white swirling ribbons/pressure rings; **Fire** = orange-magenta flame wisps and embers; **Water** = teal flowing sheets and droplets. Drive the tint from an **element parameter collection** so element switches recolor instantly.
- **Parry look per element** *(proposal)*: a **short, sharp flash/arc** on the striking hand, clearly different from the held block shell. **Earth** = a stone-crack burst; **Air** = a snapping pressure ring; **Fire** = a flare-up and ember spray; **Water** = a splash sheet. Successful parry = flash + spark burst at the contact point; perfect parry = brighter flash; swipe = a quick arc/trail on the swiping hand, alternating sides (§4b.16).
- **Intensity tied to capacity:** a Niagara/material scalar `DefenseCharge` = `min(1, Stamina / S_max)` blended with parry capacity headroom (`C(L_def)` relative to the incoming mass). Full stamina = bright, dense energy; low stamina = thin, dim.
- **Overload warning:** as a held block approaches shatter (`q` rising toward 1) or stamina drops below 20%, add **cracks** (material crack mask driven by `q`) and **flicker**. On shatter: burst + shards, then a 0.5 s fade.
- **Budget:** GPU particles, ≤ 2 hand systems active, ≤ ~2,000 particles total *(tuning)*; disable off-screen; no lights beyond one cheap point light per hand (or emissive only).

**4) Audio cues (block and parry distinct).**
- `Duel_Block_Raise` / `Duel_Block_Drop`: elemental swell up/down. `Duel_Block_Hit`, `Duel_Block_Shatter`, `Duel_Block_Crack_Warn` (loop that intensifies with `q`).
- `Duel_Parry_Swing` whoosh; `Duel_Parry_Success` clang/crack, with a per-element layer; `Duel_Swipe_L` / `Duel_Swipe_R`; `Duel_Segment_Tear` per torn segment (material/element-based, §6.3 taxonomy, §4b.16).
- Route through the hero-hit duck rules in §6.4; cap swipe/tear voices with Sound Concurrency (e.g., 6).

### 4b.9 Break-hold (red grab): mash B
An enemy's heavy attack first **holds** you (state *Grabbed*), then winds up for `T_wind = 1.6 s` *(tuning; bosses up to 2.4 s)*. **Mash B** to break the hold; the hold breaking opens a **0.6 s dodge window**.
- **Presses needed** *(tuning)*, scaling with the power gap: `N = clamp( ceil( 3 / √r_h ) , 1, 6 )` where `r_h = P(L_def) / P(L_att)`. Unchanged formula.

| Situation | r_h | B presses needed |
|---|---|---|
| Equal level | 1.0 | **3** |
| Defender +5 levels early (L10 vs L5 attacker) | 4.5 | 2 |
| Defender +9 levels (L10 vs L1) | 14.9 | **1** |
| Defender −2 levels (L8 vs L10) | 0.55 | 5 |
| Defender −5 levels (L5 vs L10) | 0.22 | 6 (cap) |

- **Anti-spam rule** *(tuning, proposal)*: a B press counts only if it comes at least **80 ms** after the previous counted press, so holding or rattling the button can't beat the timing budget.
- **Time budget:** 3 presses at ~0.35 s each ≈ 1.05 s, inside the 1.6 s windup, so an equal-level player who reacts promptly breaks free; 6 presses ≈ 2.1 s, so a much weaker player usually eats the hit. *Tuning goal: equal level ≈ break free ~70% of the time with prompt input; much weaker ≈ rarely.*
- **When the presses are done:** the hold breaks; you get a **0.6 s dodge window**. A further **B** press inside it = full-i-frame sidestep, the heavy attack whiffs and the enemy is left open (free cross). Because B is both the mash and the dodge, the press that completes the break does **not** count as the dodge; the next B press does. A B press buffered (120 ms) during the break fires as the dodge the moment the hold breaks. Not dodging = the attack still lands at **50%** damage.
- **Power immunity:** if `P(L_def) ≥ 4 × P(L_att)` the grab cannot hold you ("slips off"). Boss tags may override.
- **If the windup finishes first:** full heavy hit and you're staggered.
- No stamina cost for breaking free in Phase 1. **Enemy grips use the same rule in reverse:** an AI gripping you pins for `T_pin` (§4b.18) and you break it with the same B presses, with `r_h = P(L_def)/P(L_att)` taken from the gripper's side. The **Iron Will** defense node (§4.4) cuts the presses by 1 (minimum 1).

### 4b.10 Offense: holding the enemy and ripping the world (left hand = control)
- **Grip** (LT held past 160 ms, enemy targeted; replaced Dec 14, full rules in §4b.18): the grip **pins** the target for `T_pin = clamp(1.0 s × √r_g, 1.0, 2.0)` with `r_g = P(L_player)/P(L_enemy)` (1.0 s at equal level or weaker, 2.0 s from a 4× power gap). While pinned the enemy can't start attacks or dodge, your RT hits get **×1.5 strain**, and the grip **drains 15% S_max/s** × `D(r_g)` × `Ea(L)` *(starting values)*. It shuts down the enemy's telegraphs, so it is control, not defense.
- **Break-out:** the target breaks the grip early by **mashing B**, using the same press count as the player's own hold-break (`N = clamp(ceil(3/√r_h), 1, 6)`, `r_h = 1/r_g`, 0.35 s per press for AI), so at equal level the pin simply runs its ~1 s and a much stronger enemy slips out in about 0.7 s and takes no stagger. Elites flagged Unholdable can only be *slowed* (move speed ×0.5). **Grip drain stops when the pin ends or the grip breaks.**
- **Hold + hit** is the signature combo (§4b.11): LT clinches, RT lands the **smash** (§4b.18). Because a heavy needs `T_full(L)` (about 2.6 s at L10) to charge and a pin lasts 1–2 s, the rhythm is **start the RT charge during the jabs, press and hold LT at about 60% charge, release RT while pinned**. Grip drain and charge upkeep both run during that overlap (§4b.17).
- **Rip (no enemy targeted):** hold LT on a kit piece or loose object under the reticle; at 160 ms the rip starts and the object lifts free. **Ripping a kit piece removes it from its structure graph** and triggers a `Recompute` (§3.12, §3.19), so ripping a load-bearing post can collapse the building. **RT throws** the held piece (or assembled mass). Releasing LT without throwing drops it. Pull radius and preference order are in §4b.6 #1.


### 4b.11 "Almost like boxing": rhythm and combos
*Proposals, tune by feel. Goal feel: MMA-like, weighty but fluid, heavier-hitting.*
| Technique | Input | Effect | Cost | Role |
|---|---|---|---|---|
| **Jab** | LT tap (< 160 ms) | Fast, 5% mass, KindMult 0.6; 0.25 s cycle; chips poise (8) and, aimed at a projectile, shoots it down (§4b.20) | 3% S_max × Ea(L) | Range-keeping, builds Tempo |
| **Cross** | RT hold → release | Charged throw; mass/size per §4b.6; charged Lance/Slab becomes obelisk/cube (§4b.7); speed set by remaining stamina (§4b.17) | form + upkeep + launch (§4b.17); 30% of the pool to form full mass at L1, 14.5% at L50 | The big finisher / tier-breaker |
| **Clinch + Smash** | LT hold (pin 1–2 s) + RT heavy released while pinned | ×1.5 strain, enemy can't dodge, **×1.1 damage and 2× poise damage**: ≈85% damage to an equal-level target at full charge (§4b.18) | 15%/s × D(r) + throw | Control-hand/right-hand signature, the offense route's payoff |
| **Detonating riposte** | Perfect parry (first ⅓ of the window) → RT within 0.4 s | Punch through the projectile and detonate it: 50% of its remaining mass becomes a counter-hit; breaks poise (§4b.18) | 3% × D(r) | The defense route's payoff |
| **Stagger combo** | Enemy staggered → RT | Dash up to 15 m (motion warp) into a 3–5 hit combo at 1.5–2× damage, ending in a launch or slam | dash 8% × Ea(L) | The big-damage finisher for both routes |
| **Shoot-down** | LT taps with a projectile targeted | Each jab strips mass off an incoming heavy (§4b.20) | 3% per jab | Answer a heavy at range |
| **Counter-throw (mass clash)** | RT heavy thrown into an incoming heavy | Larger mass eats the smaller, the remainder flies back (§4b.20) | form + upkeep + launch | Highest-risk, highest-reward answer |
| **Slip** | B tap | Dodge i-frames; if it dodges an *amber* attack or a cube: **counter window** (next RT = ×1.3 strain) | 4% | Defensive tempo |
| **Block** | X hold | Absorb per §4b.8 | 5% + 2%/s | Read the telegraph, hold the line |
| **Parry** | X tap at impact | Deflect a light attack; opens 1.0 s riposte window | 1.5% | Timing skill |
| **Swipe combo** | Repeated X taps against an obelisk | Tear segments off in rhythm (§4b.16) | 1.5% each | The "pull-apart" flurry |
| **Parry-riposte** | Successful parry (not perfect) → RT within 1.0 s | Free ×2 cross (auto-assembled mass; no forming cost) | free | Reward for reading telegraphs |
| **Feint** | Start RT charge, then B | Cancel the throw, refund 50% stamina; baits the AI's defense | net −50% | Mind games vs. AI agents |
| **Counter-swipe** | Perfect parry/swipe | Send the attack/segment back | included | Highest-skill defense |
| **Shape switch** | RB tap | Change throw form mid-combo or mid-charge | 0.3 s recovery | Punish habits |

**Tempo meter (proposal):** each clean hit within 1.2 s of the last adds +1 Tempo (max 3); each Tempo gives **−8% charge time** and **+5% stamina regen** (a multiplier on the §4b.17 regen rate, and the regen-delay timer is not shortened); getting hit or whiffing resets it. A 1-1-2 (jab-jab-cross) or jab-clinch-cross rhythm is the "boxing" loop; **AI duelists** use telegraph-and-recover cycles of 1.2–2.0 s so the rhythm is learnable.
**Flow check** *(tuning targets)*: a jab (LT tap) into a heavy (RT hold) should be possible with no forced pause beyond the jab's 0.25 s cycle; the jab's release-fire adds only the tap length. Watch that a jab followed by LT hold (clinch) needs a re-press of LT.


### 4b.12 Damage taken: area and strength
Two things matter, as Charlie put it: **how strong** and **how big** the attack is.
- **Strength:** `I = P(L_att) × AttackKindMult × (ChargeMult if a charged throw) × ShapeStrainMult`.
- **Area coverage `c` (0.1–1.0):** fraction of the **player's cross-section** inside the attack's footprint at impact (use a capsule-vs-shape overlap estimate: full ring/wave = 1.0, a narrow bolt ≈ 0.3, a wide blast ≈ 0.6–1.0). Footprint area follows the projectile's size from §4b.6, so **a mansion-sized throw is nearly un-dodgeable (c≈1) unless you leave its footprint or block**.
- **Damage (as % of MaxHealth):**
~~~
  Damage% = 25% × clamp(c, 0.1, 1.0) × min( (I / R)^0.75 , 4.0 )          // R = P(L_def) × ResistMult
  Floor: if I/R < 0.1 → 0 (negligible); Heavy-grab unmitigated hit adds +10% flat
~~~
- **Sanity checks** *(tuning)*: equal-level light bolt (I/R = 0.6, c = 0.3) → **~5%** HP; equal-level amber blast (1.0, c = 0.6) → **15%**; equal-level unbroken heavy grab (2.0, c = 1.0) → 25% × 1.68 + 10% = **~52%**; a boss 10 levels higher at early levels (I/R ≈ 20) is capped at **100%** (one-shot): that's the *intended* gate that tells the player "you can't win this yet".
- **Mitigation order:** parry swipes (nullify or shear segments, §4b.7) → block (absorb/leak) → dodge (avoid) → armor/Resist talents. Apply **min-1-frame i-frames** after any hit to prevent multi-hit stacking from area pulses.
- The same formula applies to **enemies** (and to civilians, who die at I/R ≥ 0.05 within an area), and each hit feeds the §5.3 collateral ledger.



### 4b.13 Shape selection: RB tap cycle (default) and optional RB-hold menu
**Default: RB tap cycles the shape** in the fixed order **Orb → Lance (obelisk) → Slab (cube) → Ring → Orb**. Taps within **0.25 s** *(tuning)* of the previous tap are ignored. Cycling **works mid-charge**: the charge keeps building and the assembled mass morphs to the new shape. A **HUD icon** always shows the current shape (and the segmented form it becomes when charged). **Shape-change recovery is 0.3 s** of game time so switching isn't free. The chosen shape persists until changed, and shapes apply to *both* offense (what you throw) and defense (block geometry and hand-energy look), and to free-aim city attacks.

**Optional: hold RB = time-slow shape menu** (off by default until Charlie decides, §4b.15). Hold **RB/R1 ≥ 0.30 s** → world time eases to **15%** *(tuning, 10–20%)* over 0.12 s of real time; **right stick** picks one of 4 radial slots; **release** confirms, **B** cancels; stamina drains **2% S_max per real second** while open *(tuning)*; auto-confirms/closes after 4 s real. The UI, camera and input remain on real time. While open you can *move at ≤30%* and *dodge*, but **not attack**. Because tapping RB cycles, a hold is only recognized after 0.30 s, so the tap cycle fires on release if RB was released earlier. If the menu stays off, holding RB does nothing extra.

**The 4 shapes (proposal; one geometry set shared by all schools, restyled per element). Charged Lance and Slab throws become the segmented forms of §4b.7:**
| Slot | Shape | Role | Segmented form when charged | Strain × | Area × | Speed × | Cost × | Block × / coverage | Light/Dark lean |
|---|---|---|---|---|---|---|---|---|---|
| 1 | **Orb** (sphere) | Balanced throw; default | single segment | 1.0 | 1.0 | 1.0 | 1.0 | 1.0 / 0.6 | neutral |
| 2 | **Lance** (cone/pyramid) | Pierce: +1 propagation depth, punches through armor & walls | **Long obelisk** (many light segments) | 1.6 | 0.4 | 1.5 | 0.9 | 0.6 / 0.3 (spikes back) | Light: precision |
| 3 | **Slab** (cuboid/wall) | Wide crush & best shield; slow | **Dense cube** (2 heavy segments) | 0.7 | 2.0 | 0.7 | 1.1 | 1.5 / 0.85 | Light: protection |
| 4 | **Ring** (torus/disc) | Expanding AoE shockwave; city/crowd clearing, all-round shield | area wave (not segmented) | 0.5 | 3.0 | 0.8 | 1.2 | 0.8 / 1.0 | Dark: area |


The first column is the cycle order for RB taps (the old radial-slot directions apply only to the optional menu).
Alternative (open question #6): keep the four shapes as they are and add **Obelisk** and **Cube** as *variants* selected by holding charge past a threshold, or as extra cycle entries.
**Per-element skin of each shape (proposal):**
| Shape | **Earth** | **Air** | **Fire** | **Water** |
|---|---|---|---|---|
| Orb | boulder (rubble sphere) | pressure sphere | plasma ball | hydro orb |
| Lance / obelisk | **stone obelisk** | vacuum lance / air spear | flame lance | ice spire / pressure jet |
| Slab / cube | **stone cube** / monolith | wind wall | fire wall | water wall/tidal slab |
| Ring | seismic ring | cyclone ring | fire ring | tsunami ring |


Rules: **Shape × Strain** multiplies the §4.3 strain; **Area ×** multiplies the footprint (and thus the §4b.12 coverage *and* the destruction radius), so Ring is the "attack the city" shape and Lance is the "punch a hole in this wall" shape; shape-switch mid-duel is legal (and encouraged: Slab to turtle, Lance to punish a stagger). **Phase 1 ships Earth + Air** (Orb/Lance/Slab/Ring all functional as data rows, with obelisk and cube forms for charged Lance/Slab).


### 4b.14 Unreal Engine 5 implementation notes
**Input (Enhanced Input).** Two mapping contexts only: `IMC_FreeAim` and `IMC_Duel` (added while locked on to a `Duelist`). **`IMC_Duel_Defense` is removed**; there is no stance flag. Actions:
- `IA_HeavyThrow` (RT: *Started* begins charge, *Completed* releases/throws; if a riposte window is open, the press becomes the riposte).
- `IA_JabOrGrip` (LT): record press time on *Started*; on *Completed*, if held < 160 ms → jab; a timer at 160 ms while still held → Grip or Rip. Do **not** use a Tap trigger that delays the press path; the jab fires on release by design.
- `IA_BlockParry` (X): *Started* arms the parry and starts the 160 ms hold check; *Completed* releases block.
- `IA_ShapeCycle` (RB tap, release before 0.30 s, 0.25 s lockout) and `IA_ShapeMenu` (RB hold ≥ 0.30 s, optional).
- `IA_ElementCycle` (LB tap) and `IA_HybridHold` (LB hold).
- `IA_Dodge` (B; routed to break-hold while Grabbed, to feint during an RT charge), `IA_Jump` (A), `IA_LockOn` (Y, *Started*), `IA_TargetSwitch` (RS flick), `IA_Sprint` (L3), `IA_RecenterCamera` (R3), `IA_Special1..4` (D-pad).
- A small C++ `UDuelInputBuffer` holds the 120 ms input buffer, the LT and X press timestamps, the RB tap lockout, the B mash counter and anti-spam timer, and the riposte window timer. The old simultaneous LT+RT detection is removed. ([Enhanced Input docs](https://docs.unrealengine.com/en-US/enhanced-input-in-unreal-engine/))

**Ability system: GAS (recommended), with a duel layer.**
- Abilities: `UGA_Jab`, `UGA_ChargeThrow` (**`UAbilityTask`-driven charge**; mass/ChargeMult curves from `UDA_Projectile`; spawns the segmented form for charged Lance/Slab), `UGA_Riposte`, `UGA_Parry`, `UGA_Block`, `UGA_Grip`, `UGA_Rip`, `UGA_BreakHold` (counts B presses while Grabbed), `UGA_ShapeCycle`, `UGA_ShapeMenu` (optional), `UGA_ElementCycle`, `UGA_HybridThrow` (open), `UGA_LockOn`; round 2: `UGA_Smash` (the grip heavy: applies ×1.1 damage and 2× poise), `UGA_DetonateRiposte`, `UGA_StaggerCombo` (dash with motion warping, 3–5 hit montage, launch/slam finisher), `UGA_ShootDown` (a jab with a projectile as the target), `UGA_MassClash` (a system routine, not a player input), `UGA_LastDitch` (passive, flagged).
- **Attributes:** `Stamina` (= Energy) / `MaxStamina`, `Poise` / `MaxPoise`, `BreakPresses` (remaining B presses), `BlockStrength` (was `ShieldStrength`), `ParryCapacity` (`C(L)`). **Round-2 attributes (§4b.17), one per level curve so a talent node can multiply exactly one factor:** `FormEfficiency` (stamina per kg), `UpkeepPerKgSec`, `LaunchPerKg`, `MaxThrowSpeed`, `ThrowSpeedFloor`, `StaminaRegenPct`, `StaminaRegenDelay`, `ActionCostMult` (`Ea`), `MaxHealth`, `LastDitchTickPct`, plus `StaggerImmuneUntil` on every Duelist. Each is set from a `UCurveFloat` in **`UDA_StaminaCurves`** by `PowerLevel` and then multiplied by the `GameplayEffect` modifiers granted by the equipped **Style nodes** (§4.4); a free respec removes the effects and re-clamps Stamina and Health.
- **Gameplay tags:** `Duel.State.Neutral/Attacking/Holding/Blocking/Grabbed/Staggered/Winded`, `Duel.LastDitch`, `Duel.DetonateWindow`, `Duel.StaggerImmune`, `Duel.Block`, `Duel.RiposteWindow`, enemy telegraphs `Telegraph.Light/Mass.Obelisk/Mass.Cube/Area/Grab` (set by enemy abilities through a **GameplayCue** that also plays flash + audio), `Duelist`, `Unholdable`, `ShapeMenuOpen`. The stance tags `Duel.Stance.Offense/Defense` are removed.
- **State owner:** `UDuelComponent` on the player (and on AI agents) holds state, target, meters, shape, element and timers (riposte window, RB lockout). GAS abilities request transitions through it. All *(tuning)* numbers live in `UDA_DuelTuning`; segment/form data in `UDA_MassForm`; the per-level stamina and charge curves in `UDA_StaminaCurves` (§4b.17).
- Custom-vs-GAS verdict: unchanged; GAS handles costs, cooldowns, tags and reuse by enemies. Bespoke parts: `UDuelComponent`, `UDuelInputBuffer`, `USegmentedMassProjectile`.

**Block/parry presentation.** Hand Niagara components (§4b.8 (item 3)) driven by `UDuelComponent`: block shell while X is held, parry flash on a successful X tap; drive `DefenseCharge` from the stamina attribute change delegate; drive crack/flicker from the block's current `q`. Audio via the `UImpactAudioSubsystem` event map (§4b.8 (item 4)).

**Segmented mass projectiles.**
- `USegmentedMassProjectile` is **one actor** while flying. For the **obelisk it holds `N_seg` separate segment meshes** (stacked slices with the pyramidion tip), attached in a row; this replaces the earlier design of one mesh mapped to clusters of a pre-fractured Geometry Collection, and **no runtime fracture is used** (§4b.16). The cube is one solid mesh with no seams. One convex or box collision proxy for flight.
- **Authoring:** build the segment meshes as separate static meshes (Nanite) sharing the `Dataflow` fracture look of §3.4 (these are projectiles, **not kit structures**, and never enter a structure graph, §3.19). Store one set per size tier (T1 ≤ 50 kg, T2 ≤ 2 t, T3 ≤ 100 t, T4 > 100 t) and scale to the throw's mass. Each torn segment becomes a **pooled physics chunk**: a simple convex-collision rigid body, or a small pooled GC if it should crumble on impact.
- **On a parry swipe (X tap):** detach the next segment, enable physics on it, apply an impulse along the swipe direction (left swipe → left, right → right; perfect swipe → back at the thrower), and shrink the projectile's remaining mass, segment count and damage share. Each torn piece is a **real Chaos body**, uses the `DestructionDebris` collision profile (§3.6.1 and §3.16: ignores Pawn/Camera), follows Remove-on-Sleep, and counts against the §3.16 awake-body caps. Whether torn chunks damage world geometry is specified in §4b.16.
- **On impact (remaining mass):** route through `UDestructionSubsystem::ApplyDestruction` with `{Origin, Direction, Radius, Strain × remaining-mass fraction, Impulse = m_remaining·v, Shape}`, then break the remaining segments apart.
- **Pooling:** pre-warm pools per size tier: e.g., 4 obelisks and 4 cubes per tier, and a chunk pool of ~60 *(tuning)*. Recycle instead of spawning; reset on return.
- **Performance caps** *(tuning; measure with `stat chaos` / Insights)*: **≤ 18 segments per throw**; ≤ 1 **T4** throw in flight; ≤ 4 segmented throws live in total (player + enemies); ≤ 24 live torn segment bodies at once (older ones force-sleep and convert to Niagara dust / instanced non-colliding rubble); ≤ 8 strain events per frame (shared with §3.6 and §3.15); ≤ 150 pulled pieces per assembly (rest virtual mass); enemy assembly pull budget is half the player's. Torn pieces beyond ~60 m from the camera are culled.
- **Full-size (~169 m) obelisk set piece:** pre-fractured, driven by a **Chaos cache** (`AChaosCacheManager` record, `AChaosCachePlayer` playback) and triggered as a scripted late-game event (a §3.15 **Tier C** set-piece), only if profiling allows.
- **Enemy/AI duelists** use the same throw and defense code with their own stats and the reaction delay/success chance in §4b.7; faction agents scale via the ±3 level rule (§4.6). AI defends with the same block/parry rules; give its hands the block/parry visuals so the player can read what it is doing.

**Time dilation (optional shape menu only).** Use **global** dilation for the world and **per-actor** dilation to exempt the player: `UGameplayStatics::SetGlobalTimeDilation(0.15)` and on the hero `AActor::CustomTimeDilation = 1.0 / 0.15` (custom dilation multiplies the global value, so the product is 1). ([`CustomTimeDilation` API entry](https://dev.epicgames.com/documentation/unreal-engine/API/Runtime/Engine/GameFramework/AActor/CustomTimeDilation?lang=en-US), [forum thread](https://forums.unrealengine.com/t/player-pawn-time-dilation-vs-global-time-dilation/2688799/6).) *I could not open the full text of these pages, so verify in-engine:* (a) Chaos physics and Niagara honor global dilation, (b) world-settings min/max global dilation clamps, (c) audio pitch behavior (use a low-pass + sub swell instead of a pitch drop), (d) timers, GAS cooldowns and anim montages use the right clock. Use *unscaled/real* time for the menu ease-in, UI and stamina drain. Gate movement (≤30% speed) and attacks while open. Never go to 0 (pause); keep 10–20%.
**Hit-stop** (§4.5 feel layer) should use *local* dilation on attacker and victim only, so it doesn't fight the shape-menu global dilation: store and restore, never assume the previous value. Per-tear hit-stop is in §4b.16.

**Projectile assembly (see §4b.6).**
- `UProjectileAssemblyComponent` does a **budgeted** overlap query, sorts by mass-per-distance, and collects up to the requested mass; collected pieces are handed to a Niagara/ISM "orbit" visual and their physics bodies disabled/removed (reuse the §3.6 / §3.16 removal rules; ripped kit pieces leave their structure graph, §3.12). If supply is short, fill with **virtual mass**. For segmented forms the assembled mass is arranged into the obelisk/cube layout. A piece ripped by **LT hold** (§4b.10) is held until RT throws it.
- **Flight speed (replaced Dec 14):** `v = v_max(L) × sizeMult(m) × shapeSpeedMult × speedRatio` with `sizeMult = min(2.5, (m_max/m)^0.3)` (jabs about 60 m/s at L1, a full-mass mansion about 35 m/s at L50) and `speedRatio` from the stamina left at release (§4b.17). **Segmented obelisk and cube forms use 0.35 × that speed** so swipes can be chained (§4b.7: about 2.6 s of flight at a 28 m duel range for an L10 thrower), and they slow further with each tear (§4b.16).

**Audio/VFX hooks (for §6):** each tier of the §4b.6 table needs a size class for the impact audio taxonomy (S/M/L/XL by energy, §6.3); duel events are listed in §4b.8 (item 4), plus `Duel_Grip_Loop`, `Duel_BreakHold_Press`, `Duel_BreakHold_Success`, `Duel_Riposte`, `Duel_Shape_Cycle`, `Duel_Element_Cycle`, round 2: `Duel_Charge_Hold_Strain` (a rising stabilization-upkeep tone that thins as stamina drops), `Duel_Winded` (breath and a dull thud), `Duel_Grip_Pin`, `Duel_Smash`, `Duel_Stagger_Break` (poise crack), `Duel_Detonate`, `Duel_Stagger_Dash`, `Duel_Combo_Hit_1..5`, `Duel_Clash_Eat` and `Duel_Clash_Annihilate`, `Duel_Shoot_Down_Chip`, `Duel_LastDitch_Heartbeat` (a low pulse while HP pays), and the tear layers in §4b.16.


### 4b.15 Open questions for Charlie
**Settled by the v3 layout (kept for the record):**
- ~~Where does the shield go?~~ **Settled:** block = hold **X** (inherits the shield rules).
- ~~Auto-exit Defense Mode?~~ **Settled:** there is no Defense Mode, so no auto-exit.
- ~~Defense Mode availability in free-aim?~~ **Settled:** no modes; the same layout is used everywhere.
- ~~Break-hold scaling: number of presses, simultaneity window, or both?~~ **Settled:** mash **B**, scale the **number of presses** with `clamp(ceil(3/√r),1,6)`; the old simultaneity window is gone.
- ~~School cycling on D-pad?~~ **Settled:** LB tap cycles the element; D-pad is special and morality powers.
- ~~Swipe sides?~~ **Settled by the pull-apart spec:** swipe animations **alternate left and right** automatically; the side sets the direction the torn chunk flies.

**Still open:**
1. **Hybrid throw on LB hold:** what does it do? Proposal: combines the current element with the next one in the cycle (Earth+Air in Phase 1), with its own cost and a strain/area blend. Needs a decision on cost, unlock (talent? Light/Dark?) and visuals.
2. **Optional RB-hold time-slow menu:** keep it as an option, ship it on or off by default, or drop it entirely?
3. **X tap vs hold:** is 160 ms the right split between parry tap and block hold? Should a block raised in advance still allow a parry if an attack lands right after the press? (Proposal: yes, the parry is armed on every X press.)
4. **LT tap threshold:** 160 ms OK? Should the jab be melee at close range and ranged elemental at distance, chosen automatically?
5. **Riposte window:** 1.0 s after a successful parry OK? Settled by round 2: a **staggered** enemy gives the 2.5 s dash-and-combo (§4b.18), while a plain (non-perfect) parry still gives the ×2 cross riposte.
6. **Segmented forms:** charged Lance → obelisk and charged Slab → cube (proposal), or add obelisk/cube as separate shape variants?
7. **Segment cap and swipe cap:** 18 segments and 30 swipes max OK? Should swipes ever exceed segments (multi-swipe segments) or should each segment always be one swipe? The pull-apart spec says each swipe detaches the next segment; see §4b.16 for how the two rules meet.
8. **Which attacks are parryable:** all light attacks and obelisk throws; none of the amber/red; cubes can't be torn. OK?
9. **House-size timing:** L30 (~mid-campaign) as tuned, or sooner (exponent 2.9 → ~L25)?
10. **Are enemy duelists allowed to hold the *player* at any level gap?** (Proposal: not when the player is ≥4× stronger.)
11. **Shape menu:** if kept, movement allowed at 30% while open, or fully frozen?
12. **D-pad assignments:** which special and morality powers go on which direction?
13. **Controller feel:** PS5 adaptive-trigger resistance and per-state rumble as a stretch goal.
14. **Fiction check:** "stamina" or **Resolve/Focus**?
15. **Lethality & morality:** should a *held* enemy be spareable (Light) or finishable (Dark), feeding the §5.3 ledger?
16. **Pull-apart tuning:** slow-down per swipe (5–8%), auto-tear threshold (power ratio ≥ 3, every 0.12 s), hit-stop per tear (40–60 ms), and whether torn chunks may damage kit pieces and enemies at full strength (§4b.16).
17. **B double duty:** B is dodge, hold-break mash and feint. OK, or should feint move?
18. **Confirm the v3 layout itself** ("Recommended v3 layout (Charlie to confirm)", §4b.4).

**Round 2 (Dec 14): decisions for Charlie** (stamina, charge, stagger, clash, perks):
19. **Last Ditch (perk) placement and numbers** (§4b.17 item 5): proposed in the **Hybrid** path, tier 3 (it blends offense and defense); the alternative is the **Defense** path. Starting values: HP pays grip and mass-hold upkeep at **2.0% MaxHP per 0.25 s** at L1 (falling to 1.0% at L50), never below **10% HP**, pin paused up to +1.5 s. Does it also work while Winded without a mass or a grip? Should it be Dark-aligned (a "life-drain" talent) or neutral? Can healing and rescue (Light) offset it?
20. **"About 85% damage":** I read it as **85% of a normal health bar for an equal-level, full-charge smash** (derived from §4b.12 with ×1.5 pinned and a ×1.1 smash bonus). **Duelist elites carry `HealthMult` 2.0** so the offense route does not delete a duel (a full smash is about 42% of an elite). Confirm both.
21. **Charge model:** efficiency `p^0.12` (full throw 30% → 14.5%), upkeep `ρ = 0.6/s × p^−0.06` (holding a full mass costs 18% of the pool per second at L1, 6% at L50), launch commitment `k = 0.5·e`, speed floor 0.25 → 0.40, forced release 0.5 s after the pool empties. Is the holding pressure too punishing at low levels? The first knob to turn is `ρ`.
22. **Per-level curves:** regen 6% → 9.7%/s and delay 1.2 → 0.5 s, max HP `500·p^0.35`, action-cost multiplier `p^−0.10`. Are these exponents the right spread against `P(L)`?
23. **Stronger opponents drain you:** `D(r) = clamp(1/r, 0.1, 3)` on block hits, parries, swipes, detonation and grip. Should it also apply to dodge (currently flat)?
24. **Stagger and combo numbers:** window 2.5 s, immunity 6 s counted from the stagger start, dash 15 m, combo 3 hits (up to 5 with the Flurry I/II Technique nodes), damage ×1.5 hits and ×2.0 finisher, launch about 20 m. Is 6 s counted from the start or the end of the stagger?
25. **Detonation:** 50% mass, 0.4 s window, first third of the parry window as "perfect" (40 ms at r = 1, very tight). Should a **perfect catch of a cube** also detonate (proposed yes)? Should the perfect slice widen with a Defense node (proposed: Wide Eyes, Unmoved)?
26. **Winded** at 0: guard break, regen ×0.5, no heavies, one slow dodge always allowed, exit at 20%. Confirm, or should a heavy at 0 be allowed once at the floor speed?
27. **Mass clash triangle:** **Orb beats Obelisk, Obelisk beats Cube, Cube beats Orb** (×1.20 / ×0.85), Ring 0.5, annihilation within 5% of effective mass, remainder velocity scaled by remaining/original. Charlie suggested "obelisk pierces the cube": confirm, or change which shape wins.
28. **Shoot-down:** `μ = 2.0` (a jab strips 10% of the defender's m_max), cube ×0.5, targeting by right-stick flick. Should LT taps auto-target an inbound projectile without the flick?
29. **LT taps while RT is held:** legal and paid separately (needed for jab → charge → smash). OK, or should a jab interrupt the charge?
30. **Flight cost:** 3% S_max/s inside a duel only, free for traversal (§4.2). OK?
31. **Talent economy** (§4.4): Talent Points buy only Style-path nodes (no raw stats); school-tree Augments are reframed as trade-off bends; Technique Points buy the Flurry combo nodes; respec is free from the pause menu at any time, not mid-grab or mid-stagger. Confirm.
32. **Shield Guard and Caster** archetypes ship in Phase 2; Phase 1 has the Rusher and Brute only (§4b.19).


### 4b.16 Pull-apart parry (parrying a large attack tears it apart mid-air)
**Fantasy:** parrying a big attack should look like **literally pulling the opponent's attack apart** in mid-air, one piece at a time. *(All numbers tuning.)*

**1) Structure.** The **obelisk/Lance** is a **segmented actor made of `N_seg` separate meshes**, using the existing formula `N_seg(L) = min(18, 6 + round(L/4))` (§4b.7). It is **not** a runtime fracture: segments exist from spawn, with visible seams so the player sees where it will tear. The **cube** is one solid mesh with **no seams**.

**2) One swipe = one tear.**
- Each **X tap** detaches the **next segment** (the one nearest the defender) into a **pooled physics chunk**, with an **impulse in the swipe direction** (left or right, alternating; a perfect parry sends it back at the thrower).
- **Mass rule reconciliation:** §4b.7 says a swipe removes up to `C` of mass, and one segment may need several swipes if it is heavier than `C`. Keep that rule for **mass and damage**: a swipe removes up to `C` of mass. A segment **detaches** when the mass removed from it reaches its own mass; before that it **cracks** in place. At equal level the two rules agree closely for most levels (e.g., L30: 14 segments, 12 swipes); where swipes needed exceed `N_seg`, some swipes crack rather than detach. *(Open question #7.)*
- **Remaining mass drops** with each swipe, and the projectile **slows 5–8% per swipe** *(tuning; default 6%)*, so a heavily torn obelisk crawls in and gives the defender more time. Damage follows the §4b.7 partial-parry rule: proportional to mass deflected.
- **Final swipe:** the last tear **splits the core into two halves that pass either shoulder** of the defender, so the finish reads as a clean split rather than a last chip.

**3) Torn chunks are real and cause destruction.**
- Torn chunks are **real Chaos bodies**. They can **hit kit pieces and enemies**.
- A chunk hitting a **kit piece** applies strain through `UDestructionSubsystem::ApplyDestruction` using the chunk's mass and speed, and a broken kit piece leaves its structure graph, which can cause a support-graph collapse (§3.12, §3.14). So **parrying causes destruction**, and it feeds the §5.3 collateral ledger.
- Proposed chunk strain *(tuning, proposal)*: `Strain_chunk = k × m_chunk × v_chunk`, with `k` chosen so a chunk from an equal-level L10 obelisk cracks but does not break a wood panel; tune in M3b-iii. Chunks keep the `DestructionDebris` profile for pawns and camera (§3.16) but must still register hits on kit pieces and enemies.
- Chunks against **enemies**: chip damage scaled by chunk mass, and they can stagger small enemies *(tuning)*.

**4) Tether and tear VFX.**
- A **Niagara tether ribbon** runs from the hand to the targeted segment, **stretches for about 80 ms**, then **snaps** as the segment tears free.
- **Per-element tear VFX:** **Earth** shears (stone split, grit); **Water** rips to spray; **Fire** tears into embers; **Air** shreds into a pressure ripple.
- Seam glow on the next segment to tear, so the rhythm is readable.

**5) Impact feel.**
- **40–60 ms hit-stop on both actors** (defender and projectile) per tear.
- **Camera kick in the swipe direction**, and a **rumble pulse** per tear.

**6) Audio (MetaSounds layering).** Each tear layers **an element tear/crack**, **a low thud**, and **a whoosh**. **Pitch drops as the projectile shrinks**, so the **last tear is the heaviest**. Voice caps per §4b.8 (item 4).

**7) Animation.** **Alternating left and right swipe animations**, with **motion warping** onto the segment being torn so the hand meets the piece.

**8) Input and cadence.**
- **X presses are buffered** (120 ms), and swipes are **0.18 s apart** (unchanged cadence, §4b.7): 12 swipes ≈ 2.2 s.
- **Auto-tear:** at a **power ratio of 3 or more** (`r ≥ 3`, §4b.8), **holding X auto-tears every 0.12 s**. Below that ratio, holding X is a block.
- **Auto-deflect at `r ≥ 8` is unchanged** (§4b.8).

**9) Cube.** The cube has **no seams and can't be torn**: on an X press the hands **catch it, strain for 0.3 s, and slip off** with a **grinding sound**. This teaches the player to **dodge** it (or block). At a big power advantage the existing §4b.7 rule still applies (a much stronger defender can fling it aside).

**10) Readability.**
- **Obelisk and cube get distinct telegraph flashes and sounds** (§4b.5 table): banded violet + pulsing hum for the obelisk; solid deep indigo + grinding drone for the cube.
- **Block and parry get distinct per-element hand VFX and audio** (§4b.8 items 3–4).

**11) Prototype order (Phase 1, inside M3b as sub-step M3b-iii):**
1. **Gray-box segment detach on X**: obelisk of N separate meshes; each X tap detaches the next segment.
2. **Hit-stop and impulse**: 40–60 ms hit-stop, swipe-direction impulse, 5–8% slow-down, final split.
3. **VFX/SFX**: tether ribbon, per-element tear VFX, MetaSounds layers and pitch drop, camera kick, rumble, alternating animations with motion warping.
4. **Chunks hitting kit pieces**: torn chunks damage kit pieces and enemies through the §3 support graph.


### 4b.17 Stamina: the universal resource and the three-factor charge model (Dec 14)
*(Every number is a **starting value** in `UDA_StaminaCurves` or `UDA_DuelTuning`. All curves hang off the existing power curve `P(L)` in §4.3 and `p = P(L)/100`. This section replaces the old throw-cost, stamina-cap and flat-regen rules; §4b.0 lists them.)*

**Principle.** Stamina is the one resource that every combat verb draws from: jabs, heavies (by mass formed, held and launched), grip per second, block per hit, parry swipes, dodge, dash and flight. In a duel there is no mana, cooldown or ammo beside it. The player is always trading **size against speed against stamina**.

> **Design rule: leveling, talents and respec (Charlie, Dec 14; the player base is a one-time player, so a build can never be "ruined").**
> 1. **Every level automatically raises every base factor** below (efficiency, upkeep, throw speed and floor, regen rate, regen delay, max stamina, max health, Last Ditch cost) along the curves in this section. This guarantees the exponential power fantasy of §4.3.
> 2. **Talent points never buy raw stats.** They buy **playstyle nodes** in the **Minigun, Howitzer, Hybrid and Defense** paths (§4.4). A node **multiplies or bends specific factors** (for example Minigun lowers jab cost and raises cadence, Howitzer lowers upkeep per kg and raises max throw speed, Defense widens windows and cheapens blocks), usually with a trade-off. No node adds max stamina, max health or a flat level.
> 3. **Free respec at any time** (talent screen, no cost, no cooldown, pause-menu only), so a one-time player can try both paths in the same run.

#### 1) Formulas and per-level curves
Let `p = P(L)/100` and `f_full(L)` = the share of the pool needed to **form** a full-mass throw (30% at L1).
| Quantity | Formula *(starting values)* | Meaning |
|---|---|---|
| Max stamina | `S_max = 100·p^0.8` (existing) | Pool size |
| Form efficiency multiplier | `E(L) = p^0.12`, so `f_full = 0.30 / E(L)` | A full-mass throw forms for 30% of the pool at L1 and about 14.5% at L50 |
| **(1) Forming efficiency** `e(L)` (stamina per kg) | `e = f_full·S_max / m_max = 20 · p^−1.92` (20 stamina/kg at L1, expressed per **tonne** in the table below) | Cost of forming mass: `cost_form = e·(m − m0)` as the mass grows |
| **(2) Stabilization upkeep** `u(L)` (stamina per kg per second) | `u = ρ(L)·e(L)`, `ρ(L) = 0.6 · p^−0.06` per second | Holding a formed mass drains `u·m` per second: **more mass costs more per second** and the efficiency curve scales it |
| **(3) Throw speed** at release | `speedRatio = clamp( √( S_commit / (m·k) ), floor(L), 1 )` with `k(L) = 0.5·e(L)` and `v = v_max(L) × sizeMult(m) × shapeMult × speedRatio` | `S_commit` = **the stamina still in the pool at release** (it is spent by the launch: `min(S_commit, m·k)`). `m·k` is the launch stamina a full-speed throw wants (half of its forming cost) |
| Max throw speed | `v_max = 25 · p^0.055` m/s (full mass); `sizeMult = min(2.5, (m_max/m)^0.3)` | Jab ≈ 60 m/s at L1; mansion-sized ≈ 35 m/s at L50 |
| **Speed floor** | `floor(L) = 0.25 + 0.15 · ln p / ln p(50)` | The slowest a throw can be: 0.25 at L1, 0.40 at L50 |
| **Regen rate** | `6% · p^0.08` of S_max per second | Starts after the regen delay; paused while anything drains |
| **Regen delay** | `1.2 s · p^−0.14` | Time after the last spend before regen resumes |
| Action-cost multiplier `Ea(L)` | `p^−0.10` | Multiplies every non-mass action cost (jab, grip, block, parry, dodge, dash, flight) |
| **Max health** | `MaxHP = 500 · p^0.35` | Auto-raised; only used by Last Ditch and the HUD (damage is a % of MaxHealth, §4b.12) |
| **Last Ditch cost** | `LD%(L) = 2.0% · p^−0.115` of MaxHP per 0.25 s tick | Only if the perk is equipped (§4b.17 item 5) |
| Charge time | `T_full(L) = max(1.0, 3.0 − 0.04·L)` (existing) | The mass **growth timer**, unchanged |
| ChargeMult | `ChargeMult(m) = clamp(1 + 2·ln(m/m0)/ln 20, 1, 3)`, `m0 = 0.05·m_max` | Keeps §4.3's 1.0 → 3.0 ramp in lockstep with mass |

**Level progression (all values come from the formulas above; talents then multiply them, §4.4):**
| Factor (per-level curve) | L1 | L10 | L25 | L40 | L50 |
|---|---|---|---|---|---|
| Power P(L) (existing) | 100 | 1,489 | 8,152 | 25,860 | 42,123 |
| **Max stamina** S_max = 100·p^0.8 | 100 | 868 | 3,381 | 8,513 | 12,578 |
| **Max health** MaxHP = 500·p^0.35 | 500 | 1,287 | 2,333 | 3,495 | 4,145 |
| Max mass m_max (existing) | 1.5 kg | 1.7 t | 140 t | 2,811 t | 9,997 t |
| **(1) Forming efficiency** e(L), stamina per tonne formed | 20,000 | 112 | 4.28 | 0.466 | 0.183 |
|   full-mass forming cost, % of pool = f_full | 30.0% | 21.7% | 17.7% | 15.4% | 14.5% |
| **(2) Stabilization upkeep** u(L), stamina per tonne per second | 12,000 | 57.10 | 1.97 | 0.201 | 0.076 |
|   upkeep of a full-mass hold, % of pool per second | 18.0%/s | 11.1%/s | 8.2%/s | 6.6%/s | 6.1%/s |
|   launch commitment of a full-mass throw, % of pool (k·m_max) | 15.0% | 10.8% | 8.8% | 7.7% | 7.3% |
| **(3) Max throw speed** v_max (full mass, m/s) | 25.0 | 29.0 | 31.8 | 33.9 | 34.9 |
|   **speed floor** (fraction of v) | 0.25 | 0.32 | 0.36 | 0.39 | 0.40 |
| **Regen rate**, % of S_max per second | 6.0%/s | 7.4%/s | 8.5%/s | 9.4%/s | 9.7%/s |
| **Regen delay** after the last spend | 1.20 s | 0.82 s | 0.65 s | 0.55 s | 0.51 s |
| Action-cost multiplier Ea(L) (jab, dodge, block, parry, dash, flight, grip) | 1.00 | 0.76 | 0.64 | 0.57 | 0.55 |
| Jab cost (3% × Ea), % of pool | 3.00% | 2.29% | 1.93% | 1.72% | 1.64% |
| **Last Ditch** HP cost per 0.25 s tick, % MaxHP | 2.00% | 1.47% | 1.21% | 1.06% | 1.00% |
|   Last Ditch HP per tick (per second ×4) | 10 | 19 | 28 | 37 | 41 |
| Charge time T_full(L) (existing) | 2.96 s | 2.60 s | 2.00 s | 1.40 s | 1.00 s |

*Reading the table:* efficiency improves ×**1.4 by L10 and ×2.1 by L50** on top of the pool growing, so the same throw takes a smaller bite of a larger pool; holding a full-mass charge costs **18% of the pool per second at L1 but 6% at L50**; the speed floor rises from 25% to 40%, so even a drained throw is harder to dodge late; regen rises 6.0 → 9.7%/s while its delay falls 1.2 → 0.5 s. Strength still comes mostly from `P(L)` itself; these curves make the *resource* feel like it is growing with it.

#### 2) Base action costs (before Ea and D)
| Action | Base cost *(starting value)* | Scaled by |
|---|---|---|
| **Jab** | 3% S_max | Ea(L) |
| **Heavy throw** | form `e·m` + upkeep `u·m` per second held + launch `min(S_commit, k·m)` | efficiency curves above (not Ea) |
| **Grip** | 15% S_max per second while pinned | Ea(L) × D(r_g) |
| **Block** | 5% raise + 2%/s held + 6% per absorbed hit (a perfect block pays 25% of the hit cost) | Ea(L); the per-hit part × D(r) |
| **Parry / swipe** | 1.5% each (a perfect parry refunds half) | Ea(L) × D(r) |
| **Detonate (RT after a perfect parry)** | 3% | Ea(L) × D(r) |
| **Dodge** | 4% | Ea(L) |
| **Boost-dash / stagger dash** | 8% | Ea(L) |
| **Flight** | 3% per second **inside a duel only** (free for traversal, §4.2) | Ea(L) |
| **Feint** (B during an RT charge) | refunds 50% of the stamina spent forming (upkeep is not refunded) | |

#### 3) Stronger opponents drain you faster: `D(r)`
`D(r) = clamp(1/r, 0.1, 3)` with `r` as in §4b.8 (defender resist ÷ attack impact; for a grip, `r_g = P(L_player)/P(L_enemy)`). It multiplies the **opponent-driven** costs: block per hit, parry/swipe, detonate and grip.
| r | 0.33 or less | 0.5 | 1 | 2 | 3 | 8 or more |
|---|---|---|---|---|---|---|
| D(r) | 3.0 (cap) | 2.0 | 1.0 | 0.5 | 0.33 | 0.1 (floor; plus auto-deflect, §4b.8) |

This is what forces the player to find the **most stamina-efficient answer**: at r = 0.5 a 12-swipe parry flurry costs twice as much per swipe and cannot even finish (§4b.7 cap 30), so a 4% dodge is the efficient answer; at r = 3 one swipe handles the same obelisk for under 1%. The more the player levels, the less it matters.

#### 4) The three-factor charge, step by step
1. **Form (efficiency).** From RT press the mass grows from `m0 = 5% m_max` to `m_max` over `T_full(L)`. Each kg formed costs `e(L)`. The HUD ring shows the mass and a **speed marker**: the mass beyond which the stamina left would drop `speedRatio` under 1.
2. **Hold (stabilization upkeep).** While a formed mass exists (growing or waiting), the pool drains `u(L)·m` per second. Holding is therefore a cost that grows with the mass and that talents can shrink (Howitzer's *Stable Core*, §4.4). Hybrid's banked charge shortens **how long** you need to hold.
3. **Release (throw speed).** At release the stamina still in the pool is **committed**. If it covers `m·k` the throw flies at full speed (`speedRatio = 1`). Below that, speed falls with the square root of what is left, down to the **floor**. A drained throw **still lands its full mass** but at the floor speed (6.3 m/s at L1; 9.2 m/s for a full-mass L10 orb), which is very easy to dodge, gives defenders more time to swipe, shoot or clash it (§4b.20), and gives a segmented form up to 4× the flight time (§4b.7).
4. **Empty during a charge.** If the pool reaches 0 while growing, the **mass freezes**. After a 0.5 s grace the mass is **forced out** at the floor speed (so the player cannot hold a free infinite charge). With **Last Ditch** equipped, HP pays the upkeep instead and the throw can be held for the rest of the pin (§4b.17 item 5).
5. **Segmented forms** use the same `speedRatio` but fly at 0.35 × the speed (§4b.7).

**Worked example: L10 versus L30, both starting a charge at 50% of the pool (mid-fight), full-mass target, no talents.**
| | **L10** | **L30** |
|---|---|---|
| Max stamina / max mass | 868 / 1,682 kg | 4,600 / 380 t |
| (1) Forming a full mass, `e·m_max` | 188 stamina (21.7% of the pool) | 777 (16.9%) |
| Ramp upkeep while the mass grows over `T_full` (2.60 s / 1.80 s) | 69 (8.0%) | 161 (3.5%) |
| (2) Upkeep of holding the full mass, `u·m_max` | 96/s (11.1%/s) | 350/s (7.6%/s) |
| (3) Launch commitment `k·m_max` for full speed | 94 (10.8%) | 389 (8.4%) |
| Max speed / floor | 29.0 m/s / 0.32 (9.2 m/s) | 32.5 m/s / 0.37 (12.0 m/s) |
| **Release the instant the mass is full** | pool left 20.3% (176) ≥ 10.8% needed → **speedRatio 1.00, 29.0 m/s**; 20 m in 0.69 s | pool left 29.6% (1,361) → **1.00, 32.5 m/s** |
| **Hesitate: hold the full mass 2 s** | the pool hits 0 after 1.8 s, the mass is forced out 0.5 s later: **speedRatio 0.32, 9.2 m/s**, 20 m in 2.2 s (easy dodge, easy clash) | pool left 14.3% (660), still ≥ 8.4%: **speedRatio 1.00, 32.5 m/s** |
| **Overcharge: hold until dry** | same as above (a forced release at the floor) | dry after 3.9 s; **speedRatio 0.37, 12.0 m/s** |
| **Stop at 60% mass** (1,009 kg / 228 t) | pool left 32.8%, **speedRatio 1.00, 33.8 m/s** (sizeMult 1.16) | pool left 38.2%, **1.00, 37.9 m/s** |
| Largest mass that still flies at full speed, starting from 25% of the pool | **63%** of m_max | **87%** of m_max |

So at L10 a mid-fight player has **about 0.85 s** of grace at full mass before speed starts to fall, and a smaller, faster throw is often better; the same player at L30 has **about 2.8 s** and rarely has to compromise. That is the "efficiency matters less as you get stronger" curve. **Talents bend it:** Howitzer's *Stable Core* (upkeep ×0.75) and *Rifled Launch* (speed ×1.10, floor +0.05) widen the grace window and raise the floor (§4.4).

#### 5) Stamina-out: the Winded state, and the Last Ditch perk
**Winded** (stamina reaches 0, or a guard break) *(starting values)*:
- **Guard break:** a held block drops, you take the shatter stagger (0.8 s, existing rule), and Winded starts.
- **Slower recovery:** regen rate **×0.5** and regen delay **×1.5** until stamina is back to **20% S_max** (about 5–9 s from empty depending on level).
- **No heavies:** you cannot start a new charge. A mass already formed is **forced out within 0.5 s at the floor speed**.
- **No grip, no block, no parry swipes** (X taps whiff). **Never a hard lock:** movement stays free, and **one slow dodge** (half i-frames) is always allowed even at 0.
- The HUD bar turns grey with a breath sound; Niagara hands dim (the §4b.8 `DefenseCharge` scalar already does this).

**Perk: Last Ditch** *(flagged; placement is a decision for Charlie, §4b.15; proposed in the **Hybrid** path, tier 3, §4.4)*. When stamina is 0, **grip and formed-mass hold upkeep are paid in HP instead of stamina**, so the foe stays pinned until the attack lands.
- **Cost:** every **0.25 s tick** costs `LD%(L)` of MaxHealth (**2.0% at L1**, 1.47% at L10, 1.21% at L25, 1.06% at L40, **1.0% at L50**; per second ×4, so 8%/s at L1 and 4%/s at L50), one tick total no matter how many things it is paying for. In HP: L1 10 per tick, L10 19, L25 28, L50 41.
- **No floor protection beyond 10% MaxHP:** the perk cannot take HP below **10% MaxHealth**. At the floor the grip releases and the mass is forced out; you are Winded. Enemy damage is not affected by the floor.
- **Pin extension:** while Last Ditch is paying, the **pin timer is paused** (up to +1.5 s *(starting value)*), so a floor-speed smash thrown at a pinned target still lands.
- Stamina regen is paused while Last Ditch is paying; the HUD shows a red heartbeat bar over the stamina bar. The **Defense** node *Scar Tissue* (`LD%` ×0.75, §4.4) lowers the cost.
- Open question: do healing and the Light/Dark morality system interact with it (a Dark-leaning perk?), §4b.15.

#### 6) Stamina budget: one sample 20 s duel exchange at L10 (868 pool, Ea = 0.76, regen 7.4%/s) against enemies of different power
The exchange (identical each column): 6 jabs; one grip with a **full pin**; one **smash** with a 60% mass heavy (cost includes forming, ramp upkeep, a 0.5 s hold and the launch); the stagger dash plus 2 s of flight; 3 light attacks parried; one full-charge **obelisk** answered with parry swipes (equal-level segments); one **area blast blocked**; and 2 dodges. Regen is credited for about 5 s of the 20 s (regen only runs after the delay and while nothing drains). Enemy level is approximate.
| Power ratio r (player ÷ enemy) | **0.5** (≈L16) | **1** (L10) | **3** (≈L6) | **8** (≈L3) |
|---|---|---|---|---|
| D(r) = clamp(1/r, 0.1, 3) | 2.00 | 1.00 | 0.33 | 0.13 |
| Pin time T_pin (s) / grip drain (% of pool per s) | 1.0 / 22.9 | 1.0 / 11.4 | 1.7 / 3.8 | 2.0 / 1.4 |
| 6 jabs (3% × Ea each) | 13.7% | 13.7% | 13.7% | 13.7% |
| Grip, full pin | 22.9% | 11.4% | 6.6% | 2.9% |
| Smash: 60% mass heavy, whole cost (form + ramp upkeep + launch) | 27.0% | 27.0% | 27.0% | 27.0% |
| Stagger dash 8% + 2 s of flight at 3%/s (× Ea) | 10.7% | 10.7% | 10.7% | 10.7% |
| 3 light attacks parried (1.5% × D(r/0.6) × Ea each) | 4.1% | 2.1% | 0.7% | 0.3% |
| 1 full obelisk answered by swipes | 30 needed, 14 fit in flight: 32.1% | 12 swipes: 13.7% | 1 swipe: 0.4% | 1 swipe: 0.1% |
| 1 area blast blocked (5% + 2 s × 2%/s + 6% × D(r), all × Ea) | 16.0% | 11.4% | 8.4% | 7.4% |
| 2 dodges (4% × Ea each) | 6.1% | 6.1% | 6.1% | 6.1% |
| **Total, "parry everything" route** | **133%** | **96%** | **74%** | **68%** |
| Regen earned (about 5 s of regen at 7.4%/s) | −37% | −37% | −37% | −37% |
| **Pool left at the end (started full)** | **≈5%, one hit from Winded** | **41%** | **64%** | **69%** |
| Total, **stamina-efficient route** (dodge a light or the obelisk when dodging is cheaper) | 104% | 86% | 74% | 68% |
| Pool left, efficient route | 34% | 52% | 64% | 69% |

*What it shows:* the **offense** costs (jabs, smash, dash) are constant, but the **opponent-driven** costs (grip, block, swipes) double at r = 0.5 and nearly vanish at r = 8. At r = 0.5 parrying everything ends at about 5% and a single extra hit would Wind the player; the **stamina-efficient route** (dodge the obelisk instead of swiping) leaves 34%. At r = 3 and above the route barely matters: this is the "the stronger I am the less it matters" feel.

#### 7) Prototype order and tuning (Phase 1, inside M3b)
1. **M3b-i:** stamina attributes and `UDA_StaminaCurves` curves, costs, regen and delay, jab and block and parry costs, the `D(r)` scaling, Winded, a debug HUD showing every factor and the speed marker.
2. **M3b-i:** the three-factor charge (form, upkeep, speed at release, forced release at 0) on the orb only, with a debug panel for L10 and L30.
3. **M3b-ii:** grip drain; segmented forms use `speedRatio` and the 0.35 factor.
4. **Phase 2:** Last Ditch, the Style-path talent modifiers beyond the Phase 1 slice (§9 M4), the Hybrid path.
**Tuning knobs, in order of how much they change the feel:** `ρ` (hold pressure), `κ` (the 0.5 in `k`, launch commitment), the 15% grip drain, `D` clamps, regen rate and delay, the floor curve.

### 4b.18 Hold and smash, poise stagger, and the detonating riposte (Dec 14; Charlie approved)
*(Starting values throughout. Numbers use the §4b.12 damage formula and the §4b.17 stamina model. "Normal bar" = a non-elite target; **Duelist elites carry `HealthMult` 2.0** *(new starting value, flagged in §4b.15)* so the big routes below hurt but do not delete a duel.)*

**Two routes to big damage.**
| Route | Sequence | Typical total at equal level (normal bar) |
|---|---|---|
| **Offense** | jab (chip poise) → **grip** (pin) → **smash** (heavy during the grip) → **stagger** → **combo** | smash ≈ 85% + combo 45–61% |
| **Defense** | **perfect parry** → **detonate** (RT) → **stagger** → **combo** | detonation ≈ 50% + combo 45–61% (§4b.20 has the worked exchange) |

#### 1) Grip and pin (LT hold)
- **Lock-on to a pin:** LT held past 160 ms starts the grip; it **locks 0.2 s later** *(starting value)* and pulls the target to within **6 m** over 0.3 s so the smash is short-range. A hit that lands on you during that 0.2 s lock **interrupts** the grip unless `r ≥ 3` (super-armor), refunding half the stamina (§4b.19 "strike beats grab").
- **Pin time:** `T_pin = clamp(1.0 s × √r_g, 1.0, 2.0)` with `r_g = P(L_player)/P(L_enemy)`: **1.0 s** at equal level or weaker, **1.5 s** at r_g = 2.25, **2.0 s** from a 4× gap.
- **Drain:** **15% S_max/s** × `D(r_g)` × `Ea(L)` while pinned (11.4%/s at L10 vs equal level; 22.9%/s vs a 2× stronger foe; 1.4%/s vs a much weaker foe).
- **Break-out:** the pinned target mashes **B**: presses `N = clamp(ceil(3/√r_h), 1, 6)` with `r_h = 1/r_g`, one press per 0.35 s for AI. A **weaker or equal** target usually stays pinned the whole time; a 4× stronger target (N = 2) escapes at about 0.7 s. The pin also ends when the **pin timer** ends, LT is released, or stamina reaches 0 (unless **Last Ditch**, §4b.17).
- **While pinned:** the target cannot attack or dodge; its telegraphs shut off; RT strain ×1.5 (existing "pinned" rule). **Unholdable** elites resist the pin and are only slowed (×0.5 move speed).

#### 2) The smash: a heavy landed during the grip
- **Damage** *(derived)*: `Strain = P(L) × ChargeMult(m) × 1.5 (pinned)`, run through §4b.12 with coverage `c = 1.0` (a pinned target can't leave the footprint) and a **smash bonus ×1.1**. At equal level a **full-charge smash deals ≈ 85%** of a normal bar (`25% × (3 × 1.5)^0.75 × 1.1 = 85.0%`). That is Charlie's "about 85%".
| r_g (player ÷ enemy) | 0.25 | 0.5 | 1.0 | 2.0 or more |
|---|---|---|---|---|
| Full-mass smash, % of a normal bar | 30% | 50% | **85%** | 100% (capped) |
| 60%-mass smash | 27% | 46% | 78% | 100% |

- **Stagger damage ×2:** a smash applies **twice** the heavy's poise damage (§4b.18 item 3).
- **Rhythm and cost:** RT charge needs `T_full(L)` (2.6 s at L10) and a pin lasts 1–2 s, so start the charge **during the jabs**, press LT at about 50–60% mass, and release RT while pinned. LT taps are legal **while RT is held** (each jab pays its own cost). Grip drain and charge upkeep overlap, so a smash is the most stamina-hungry thing in the game (about 36% of the L10 pool for a 0.89-mass heavy, plus 11% for a 1 s pin).

#### 3) Poise (separate from HP) and stagger
- **Bar:** 100 for normal enemies, **150 for elites** (existing); regen **15/s after 1.5 s** without being hit (existing). The player has the same bar.
- **Power factor** `f_p = clamp(√(P_att / P_def), 0.5, 2)` (so a stronger attacker chips more).
| Source | Poise damage *(starting value)* | Notes |
|---|---|---|
| **Jab** (LT tap) | **8** × f_p | Six jabs ≈ 48 at equal level |
| **Heavy throw** | **55 × √(m/m_max) × f_p** | A full-mass hit is 55; it does not break a bar by itself |
| **Smash (grip heavy)** | **2×** the heavy: up to **110 × f_p** | Breaks a normal 100 bar alone; an elite 150 bar needs about 40 of jab chip first |
| **Counter-detonation** | **150 × f_p** | Breaks even an elite bar at equal level (§4b.18 item 4) |
| Light parry deflect | 25 × clamp(√r, 0.5, 2) (existing); perfect +50% | Four clean deflects ≈ stagger at equal power (existing) |

- **Stagger:** a full bar opens a **2.5 s window** *(starting value)*. The bar then greys out: **the target cannot be staggered again for 6 s** *(starting value; counted from the stagger start, so 3.5 s of real immunity after the window closes)*. Damage still lands during immunity; only poise stops filling.
- **Stagger dash:** while the target is staggered, **RT dashes in up to 15 m** (about 40 m/s, motion-warped onto the target; cost 8% × Ea(L)), then starts the combo.
- **Combo:** **3 hits** by default (0.3 s apart) ending in a **launch or slam**; the **Flurry I / II** nodes (Technique Points, §4.4) add up to **5 hits**. Hit damage uses the §4b.12 formula with `KindMult 0.6` and coverage `c = 0.3` (a narrow strike) at **×1.5**, and the finisher uses `KindMult 1.0`, `c = 0.6` at **×2.0** (the 1.5–2× range). At equal level: **3 hits ≈ 45%** (7.7% + 7.7% + 30%), **5 hits ≈ 61%**. The finisher launches the target about 20 m (or slams it into the nearest surface); the launched body is a **projectile**: on the first kit piece it hits it calls `ApplyDestruction` with the finisher's strain (`P(L) × 1.0 × 2.0`), so a slam can break a wall and trigger a support-graph collapse (§3.12, §3.19).
- **Timing check:** dash ≤ 0.4 s, 3 hits ≈ 0.9 s, launch 0.5 s: **1.8 s** for 3 hits, **2.4 s** for 5 hits, both inside the 2.5 s window.
- **Self stagger** (the existing player stagger) uses the same bar; the **Defense** path widens the bar and shortens the window (§4.4).

#### 4) The detonating riposte
- **Perfect parry** = X tap in the **first third** of the parry window (`120 ms × clamp(√r, 0.5, 4)` → 40 ms at r = 1, up to 160 ms at r ≥ 16). The **defense** path (§4.4) widens it.
- **Against a projectile** (a throw or a torn obelisk): the caught mass hangs in the hands for a 60 ms hit-stop, then the **detonate window** stays open for **0.4 s**. **RT** punches through it and detonates: the **counter-hit** has **50% of the projectile's remaining mass** (`M_c = min(0.5 × M_remaining, m_max(L_def))`), `KindMult 2.0` (the riposte value, §4b.11), `ChargeMult(M_c)` and Orb strain 1.0; it travels back along the projectile's path at 60 m/s and strikes the thrower (coverage `c = 0.6`, no forming cost, cost 3% × Ea(L) × D(r)). Poise damage **150 × f_p**.
- **If you do not press RT**, the perfect parry has its normal result (sends the segment back, +50% poise, §4b.8). A normal (non-perfect) parry only tears or deflects: **no detonation**.
- **Remaining mass matters:** detonate *early*; every swipe already taken removes mass from the counter-hit. **Equal-level worked numbers:** an L10 full obelisk (1,682 kg) is perfectly parried on the first swipe: remaining 1,542 kg → counter-hit **771 kg** (46% of the L10 max), `ChargeMult = 2.48`, strain `1,489 × 2.0 × 2.48 = 7,383`, `I/R = 4.96` → **≈50% damage** and a poise break (150 ≥ the elite's 150 at f_p = 1).
- **Cubes:** a cube cannot be torn, but a **perfect catch** (X in the first third) also opens the detonate window; the counter-hit is 50% of 1,682 kg = 841 kg. At equal level the perfect slice is only **40 ms**, so a cube remains mostly a dodge test; stronger defenders get a longer slice *(flagged, §4b.15)*.
- **Light attacks** cannot be detonated (they have no mass); they feed the 1.0 s riposte.

#### 5) Enemy use, build order and risks
- **AI duelists** use the same grip, poise and stagger rules (their grip pins you for `T_pin` with the roles swapped, §4b.9), so the player can be pinned, smashed and staggered by an equal-level elite; a Duelist uses its own stamina with the same curves, which makes grip and mass formation costly for it too.
- **Phase 1 build order (M3b-ii):** (1) poise bar and stagger state with a gray-box combo, (2) grip pin timer and drain, (3) smash multipliers, (4) perfect-parry window and detonate window with a debug counter-hit, (5) stagger dash and combo montage with the launch/slam hitting a K1 wall.
- **Risks:** one-hit-smash feel (tune `HealthMult` and the ×1.1 before touching 85%), combo length vs. window, and AI exploiting the pin (AIs get the same 6 s stagger immunity).

### 4b.19 Rock-paper-scissors against lighter enemies (Dec 14; Charlie approved)
*(Starting values. "Lighter enemies" = grunts and mid-tier archetypes, not the Duelist elite. `r` here is the player's power ÷ the enemy's power.)*

**The triangle.** **Strike beats grab** (a hit interrupts the windup), **grab beats block** (a red grab or your grip ignores a raised guard), **block or parry beats strike**. It is the §4b.7 obelisk/cube/dodge triangle one level down, for ordinary enemy attacks.
| Rule | Detail |
|---|---|
| **Strike interrupts a grab** | Any landed hit (damage > 0 or at least 8 poise) during a grab windup cancels it: an enemy red grab has a **0.5 s** windup, your own grip has its **160 ms hold check + 0.2 s lock** (§4b.18). An interrupted grip refunds half its stamina. A target with `r ≥ 3` in its favor has super-armor and cannot be interrupted. |
| **Grab beats block** | Gripping a blocking or shielded target is legal and bypasses the block; an enemy grab on a blocking player ignores the block (existing rule: red attacks can't be blocked or parried). |
| **Block or parry beats strike** | A parry nullifies the hit and builds poise damage; a block absorbs it at the §4b.17 per-hit cost. |

**Archetypes** (each carries a gameplay tag `Archetype.<Name>` and a telegraph set from §4b.5):
| Archetype | What it does | Right answer | Wrong answer and its base cost (r ≤ 1) |
|---|---|---|---|
| **Shield Guard** | Raises a shield (60 kg of "mass", flagged ripable) that stops strikes | **Grip it** (LT hold), then **rip the shield** (keep the grip 0.5 s: the pin is converted into a rip) and **throw it back** with RT; the Guard is shield-less for 8 s | **Hitting the shield:** the strike deals **≈25%** damage, the attack's full stamina is paid anyway, plus **3% S_max recoil**. A heavy thrown at the shield loses up to 60 kg of mass to it and keeps going (it uses the §4b.20 clash rules) |
| **Rusher** | Fast white/cyan strikes with 0.3 s windups, closes the distance, flanks | **Parry** (X tap): each success builds poise and opens a riposte | **Grabbing:** the grip is interrupted by the strike (lose 0.36 s, half the grip cost, take the light hit, ≈5% HP). Dodging works but forfeits the riposte; blocking costs 6% per hit |
| **Caster** | Hangs back at 15 m+, fires amber bolts, wears a violet **barrier** (absorbs 120 kg *(starting value)* of mass, recharges in 4 s) | **Throw an obelisk through the barrier** (Lance pierces +1 depth, §4b.13) **or dash in** (boost 8%, 15 m) and grip it | **Orbs, jabs or cubes into the barrier:** the mass is absorbed and wasted (its forming cost is paid). Standing and blocking bolts costs 4% per hit and the Caster keeps firing |
| **Brute** | Slow heavy blows (1.0 s windup), red grabs, high poise (150) | **Dodge, then punish** (the whiff leaves a ×1.3 counter window, §4b.11) | **Blocking a red grab = being grabbed:** mash B (N presses, §4b.9) and eat the 50% hit if you are late. Trying to parry an amber/red attack fails (not parryable, §4b.7) |

**Mixed groups: the order matters.** Take out the **Caster first** (its barrier and ranged pressure make everything else harder), then **Rushers** (they interrupt grips and chain your parries), then **Shield Guards** (rip a shield to get ammo and open them), and the **Brute last** (slow, so it is the easiest to dodge while you work). The enemy AI deliberately places casters behind a Guard or Brute so the order is a real decision.

**The wrong answer never hard-locks you.** Each wrong answer costs **stamina, HP or time** (never a stun-lock, never "no options"): you always have the dodge. The cost scales with the power ratio:
`W(r) = 1` for `r ≤ 1`; `W(r) = r^−1.25` for `1 < r < 8`; `W(r) = 0` for `r ≥ 8`.
| r | ≤ 1 | 2 | 3 | 5 | 8 or more |
|---|---|---|---|---|---|
| W(r) (multiplies the wrong-answer costs above) | **1.00** (matters fully) | 0.42 | **0.25** (minor) | 0.13 | **0** (irrelevant, god mode) |

**Phase gating.** **Phase 1** ships the **Rusher** and **Brute** (the M6 enemy set) and the triangle rules; **Phase 2** adds the **Shield Guard** (shield rip), the **Caster** (barrier) and mixed-group AI.

### 4b.20 Offensive answers to an incoming heavy (Charlie's new idea, Dec 14)
When a heavy comes at you, **defense is not the only option**: you can strip it down with jabs, or **throw your own mass into it**. Both use the formulas you already have. *(Starting values; build order and phase gating at the end.)*

#### 1) Shoot it down (jabs)
- **Targeting:** while a mass projectile is inbound, a right-stick flick switches the target pip from the thrower to the **projectile** (and back when it dies). LT taps then fire **at the projectile**.
- **Mass stripped per jab:** `m_removed = μ × m_jab` with `m_jab = 5% × m_max(L_def)` (the jab mass, §4b.6) and `μ = 2.0` *(starting value)*, so a jab removes **10% of the defender's m_max** (a little more than one parry swipe's capacity, `C = m_max/12 = 8.3%`). Against a **cube** ×0.5 (dense); against an Orb ×1.0.
- **Segments fragment** from the end nearest the defender with the pull-apart VFX (§4b.16): each stripped segment becomes a torn chunk (same pool and caps). When the remaining mass reaches 0 the projectile bursts and **cannot hit**.
- **Jabs needed** `= ceil( (m_att/m_max(L_def)) / (μ × 0.05) )` with the mass ratio `r^−2.6` at a full-charge throw:
| r (defender ÷ attacker) | 0.5 | 0.75 | 1.0 | 1.5 | 2.0 | 3.0 or more |
|---|---|---|---|---|---|---|
| Jabs to destroy an obelisk (μ 2.0) | 61 (not viable) | 22 | **10** | 4 | 2 | **1** |
| with the Minigun path (μ 2.6) | 47 | 17 | **8** | 3 | 2 | 1 |
| Jabs to destroy a cube (×0.5) | 122 | 43 | 20 | 7 | 4 | 2 |

- **Time and cost:** an obelisk can only be shot after it **launches**; 10 jabs take 2.5 s at the 0.25 s cadence against a 2.6 s flight: **just in time at equal level, one missed jab and a 168 kg chunk gets through**. At L10 the 10 jabs cost **22.9% of the pool** (2.29% each), versus **13.7%** for 12 parry swipes: **parrying is cheaper per kg, shooting works at range and while you have no parry window**. Minigun nodes (cheaper, faster jabs, bigger μ) make this the Minigun player's signature answer (§4.4).

#### 2) Mass clash: throw your own heavy into theirs
- **Setup:** target the projectile as above, charge a heavy (§4b.17), release it so it **meets the incoming mass** (the throw auto-leads the intercept). It costs the normal forming, upkeep and launch stamina.
- **Rule:** compare **effective masses** `m_eff = m × W_shape(vs the other shape)` (table below). The larger **eats** the smaller; the loser is gone. The **remaining mass** is `(m_eff_win − m_eff_lose) / W_win`, which keeps flying toward **the thrower of the smaller mass** and hits them for the remainder.
- **Reduced velocity:** `v_rem = v_win × clamp(m_rem / m_win, floor(L), 1)`. A tiny remainder is slow and dodgeable; a large one is not.
- **Equal masses** (`|m_eff_win − m_eff_lose| ≤ 5% of m_eff_win`) **annihilate in a big explosion**: strain `P(L) × ChargeMult(average mass) × 0.5` with the Ring footprint area (×3, §4b.13) applied through `ApplyDestruction` at the meeting point, so it **can damage kit pieces** and structures around it (§3.12). Both masses are consumed and no damage reaches either thrower.
- **Shape interactions** *(starting values, flagged)*: **Obelisk pierces the cube, the cube is dense and crushes the loose Orb, the Orb's roundness turns aside the obelisk's point.**
| Attacker shape ↓ vs other → | Orb | Obelisk (Lance) | Cube (Slab) | Ring |
|---|---|---|---|---|
| **Orb** | 1.00 | **1.20** | 0.85 | 1.00 |
| **Obelisk** | 0.85 | 1.00 | **1.20** | 1.00 |
| **Cube** | **1.20** | 0.85 | 1.00 | 1.00 |
| **Ring** (an area wave) | 0.50 | 0.50 | 0.50 | 1.00 |

- **Remainders keep their shape.** A remaining obelisk keeps proportionally fewer segments `(N_seg × m_rem / M)` and can still be parried or shot; a remaining cube is still a dodge.
- **Worked clash, L10 versus an equal-level elite:** the elite's obelisk is 1,682 kg; the player throws a full-mass **Orb** (1,682 kg). The Orb has `W = 1.20` against the obelisk: `m_eff = 2,018` vs `1,682`. The Orb wins; remaining `(2,018 − 1,682)/1.2 = 280 kg` (17% of the original). It flies back at `29 × max(0.32, 0.17) = 9.2 m/s` (~2.3 s to the elite, who can sidestep it) and would deal ≈23% to a normal bar. With a **Howitzer** build (m_max ×1.25, Heavy Ordnance) the remainder is **701 kg** (`(2,523 − 1,682)/1.2`) and the throw is faster. **Same-shape clash (Obelisk vs Obelisk, equal mass)** annihilates in an explosion.
- **Stamina honesty:** the counter-throw costs 40% of an L10 pool (≈ 351 stamina to form and launch from a 70% pool), versus 3.4% for a perfect parry and detonation. Clash is the highest-risk, highest-reward answer, and it is the **Howitzer** player's.

#### 3) Full defensive menu while held (worked exchange, L10 vs an equal-level elite)
After a break you can **dodge, block, perfect-parry riposte (detonate), shoot it down, or counter-throw**. While **Grabbed** the only input is B (§4b.9).
**Setup:** the elite grips the player from 28 m (red flash, telekinetic hold) and forms a full-charge obelisk. Player: L10, **70% of the pool** (607 stamina), Ea 0.76. Obelisk: `M = 1,682 kg`, 9 segments, flies at `0.35 × 29 = 10.2 m/s`, launches at 1.6 s and arrives **2.6 s later**.
| Time | Event |
|---|---|
| 0.00 s | Red flash; the hold connects. State **Grabbed**. |
| 0.30, 0.65, 0.95 s | B presses (80 ms anti-spam respected). **N = 3** at equal level, so the hold **breaks at 0.95 s**. For a point-blank grab this would open the 0.6 s dodge window; for a ranged mass-grab the obelisk has not launched, so the break instead buys **3.25 s** to answer |
| 1.60 s | The elite releases the obelisk |
| 4.20 s | The obelisk arrives |

The answers available from 0.95 s (stamina at Ea 0.76; percentages are of the 868 pool):

| **Option** | **Timing** | **Stamina** | **Result** |
|---|---|---|---|
| **A. Dodge** | B tap at about 4.1 s | **3.1%** (26) | Clean avoidance; no poise chip, no reward |
| **B. Block** (hold X) | from 4.0 s | **≈ 48%** (417): 5% raise, 2 s × 2%/s, plus **9 segment hits × 6% × D(1)**, all × Ea | Absorbed (each segment q ≈ 0.27); no reward. If the pool is under 48% the block **guard-breaks** |
| **C. Parry swipes** | 12 swipes from 1.8 s to 3.96 s | **13.7%** (119) | Obelisk fully torn; chunks hit scenery; perfect swipes chip the thrower |
| **D. Perfect parry → detonate** | one swipe in the **first third (40 ms)** at about 1.8 s, then RT within 0.4 s | **3.4%** (≈ 26) | Counter-hit **771 kg → ≈ 50% damage**, poise **150** breaks the elite, **stagger** → dash + 3-hit combo ≈ **45%**: **≈ 95% of a normal bar, ≈ 48% of an elite** |
| **E. Shoot it down** | 10 jabs from 1.7 s to 4.2 s | **22.9%** (199) | Destroyed just before it hits; one missed jab lets 168 kg through (≈ 10% damage) |
| **F. Counter-throw (Orb, full mass)** | RT from 0.95 s, full at 3.55 s, release; clash at **about 3.7 s, 5 m in front of the player** | **≈ 40%** (351) | Orb wins (`W 1.20`); a 280 kg remainder flies back at 9.2 m/s |

**Reading it:** the cheapest answers (**A, D**) cost 3%, but **D** needs a 40 ms timing window; **C** is the reliable 14% answer; **E** and **F** cost 23–40% but work at range. **Stamina decides which options remain:** at 30% of the pool the player cannot afford B or F, and at 10% only A and D are open. At r = 0.5 the same attack is **61 jabs**, **30 swipes**, a block costing 2× per hit and a clash that loses, so the answer is **dodge** (§4b.17 budget table). The stronger the player, the more of the menu is cheap, which is the "defense becomes more forgiving with power" curve.

#### 4) Build order and gating
**Phase 1 (M3b-ii):** shoot-down (jabs on a projectile target, mass stripped, fragments) with the debug jab counter. **Phase 2:** the **mass clash** (shape triangle, remainder, annihilation explosion) after M3b-iii's chunks and the §3 explosion strain are proven; the clash needs tuning with the **Howitzer** path and audio, so it ships with the full talent paths (§9).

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
*Hulk: Ultimate Destruction:* no public audio postmortem was found. Its design lesson (feel like an "Unstoppable Freight Train of Annihilation") is captured in §4.2. ([Eurogamer](https://www.eurogamer.net/i-hulkultimatedestruction-050905))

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
| Geometry | **Nanite** for all kit pieces, static meshes and Voxel terrain. Epic's docs say Nanite can be enabled on **Geometry Collections**, supports **Opaque and Masked** materials only, and limits WPO, so test GC perf both ways and avoid translucent kit materials ([Nanite docs](https://dev.epicgames.com/documentation/unreal-engine/nanite-virtualized-geometry-in-unreal-engine?lang=en-US)). |
| AA/upscale | **TSR** (r.AntiAliasingMethod=4); Screen Percentage 67–100 by quality tier; sharpen lightly. Voxel blends *require* temporal AA. |
| Post | ACES filmic tonemapper; per-zone **Post Process Volume** LUT/color grading; Bloom moderate (powers glow, world doesn't); Exposure: manual min/max range to avoid pumping during explosions; light film grain 0.1–0.2; chromatic aberration 0–0.1 only on big hits. |
| VFX | **Niagara GPU** sims for debris/dust/embers; a **material-keyed dust/smoke/seam-emitter library** driven by `FDestructionEvent` (§3.16, §3.18); Niagara "Chaos Destruction Listener" style setup to spawn dust from GC break data; ribbons for Air/Water trails; curl-noise constrained to shapes for power "personality". Optional **Niagara Fluids** for hero set-pieces (Epic tutorial). |
| Weather | Volumetric clouds + fog; wet-material parameter collection (Second Son-style rain). 5.9's experimental **Dynamic Wind** reacts to explosions; try it for Air school. |
| Camera | Third-person, 70–80° FOV, shoulder offset (Gears), FOV kick +5° on charge release. |

### 7.4 Zones that "enable the player experience"
Phase-by-phase zones are built from the **material tier** the player can break *at that moment*: early zones are mostly wood and glass so every swing pays off; a few concrete/metal "teaser" structures show the next goal (Crackdown's visible-but-unreachable agility orbs, translated to destruction).

### 7.5 Open sandbox level design for destruction zones
- **World Partition:** one persistent level split into a runtime grid of streamable cells loaded by distance from streaming sources (the player). Use **Data Layers** for state variants (district *intact* / *damaged* / *rebuilt by Builders* / *scarred by Ascendancy*). ([World Partition docs](https://docs.unrealengine.com/world-partition-in-unreal-engine/), [Data Layers](https://docs.unrealengine.com/world-partition---data-layers-in-unreal-engine/)) Use PCG with World Partition for rubble/foliage scatter ([Epic 5.9 doc](https://dev.epicgames.com/documentation/unreal-engine/using-pcg-with-world-partition-in-unreal-engine?lang=en-US)).
- **Streaming + destruction rule:** when a cell unloads, nothing inside it simulates and a collapse in progress is force-settled. On reload, each structure restores from its `FStructureSaveRecord` (broken pieces absent, cracked pieces swapped, rubble proxies re-spawned, **no re-simulation**, §3.17). Phase 1 keeps records in memory only (single small map).
- **Zone gating by material** (the world as a power meter):
| Zone | Dominant materials | Gate | Perf strategy |
|---|---|---|---|
| Z1 Shantytown & quarry (tutorial) | **K1 wood kit**, glass inserts, loose rock | none | 10 shacks × ≈ 35 pieces, one graph each, Tier A near / Tier B far (§3.15) |
| Z2 Suburb/commercial strip | K1 wood frame + K2 light masonry | Power L8 or story | graphs ≤ 100 nodes; Tier B beyond 40 m |
| Z3 Industrial port | K2 concrete, K3 steel warehouses | L15 | warehouse ≈ 40–200 nodes (cap 512) + cached roof collapse (Tier B/C) |
| Z4 Downtown | K2 heavy masonry + K3 steel frames, glass towers | L25 + faction | towers = per-floor graphs; partial destruction (façades/floors); full collapse only as a Tier C cached set-piece |
| Z5 Mountains & dam | Voxel terrain + rock GCs | Earth rank 3 / Act 3 | voxel stamps, few big edits |

- **Destruction density budget:** ≤ 1 "big collapse" (Tier A) active at a time; ≥ 50 m between full-collapse buildings; debris auto-cleanup outside 80 m; **rubble proxies** (static Nanite rubble meshes) replace simulated piles after ≥ 3 s asleep (§3.16).
- **Controlled destruction (Battlefield 6's philosophy, §3.10):** tag every structure **Full / Partial / Set-piece** (§3.20) and every critical-path structure `bCriticalPath` so it never fully collapses. Design *intended ruins*: leave room around collapsible buildings for rubble (≥ 1.2 m gaps, §3.16) so a collapse reshapes the space without blocking the street. Players should feel "I did that," not "the map is gone."
- **Traversal never depends on destructible geometry** (Crackdown 3 lesson). Critical paths use indestructible landmarks or regenerate.
- **Civilians & morality:** civilian density per zone is a design knob: high-density zones make Dark choices *visible*.

### 7.6 Modular-kit art rules (checklist; reasons in §3.18)
- Every connection type has a **cover/trim piece**; no raw panel seams. 3 variants per panel + random flip.
- One **trim sheet** per kit; tiling materials with **vertex-color dirt/soot/moisture**; **Opaque/Masked only** (Nanite).
- **Masked decal planes**, not translucent mesh decals; verify DBuffer decals in a 5.9 spike.
- **RVT or dirt-skirt pieces** to blend footings into terrain (spike first).
- **Stump/edge meshes** on neighbors of every broken piece; broken fracture seams follow plank lines/brick courses.
- **Dust/smoke library** by material, one dust-haze post pulse after a Tier A collapse, exposure clamped.
- **Acceptance (M6):** fixed-camera screenshots of the shantytown intact and after collapse look like the §7.2 target ("grounded grit, heroic color, clean image"), with **no visible repeated-panel pattern at 30 m** and **no raw seam at 5 m** *(tuning, Charlie's call)*.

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
  .claude/skills/               team procedures (e.g., add-ability/SKILL.md, add-destructible/SKILL.md, add-kit-piece/SKILL.md)
  .mcp.json                     generated by ModelContextProtocol.GenerateClientConfig ClaudeCode
  .gitattributes                Git LFS rules (*.uasset, *.umap, *.wav, *.fbx, *.png ...)
  SuperheroGame.uproject
  Config/                       DefaultEngine.ini, DefaultGame.ini, DefaultInput.ini
  Source/SuperheroGame/
    Core/          GameMode, GameInstance, PlayerController, SaveGame
    Character/     AHeroCharacter, AEnemyCharacter, animation helpers
    Abilities/     UHeroAttributeSet, UGA_* abilities, GameplayEffects, tags
    Combat/        UDuelComponent (state machine), UDuelInputBuffer, UGA_Block, UGA_Parry, UGA_BreakHold, UProjectileAssemblyComponent, USegmentedMassProjectile, UDA_DuelTuning, UDA_MassForm, UDA_Projectile (§4b)
    Destruction/   UDestructionSubsystem, FDestructionRequest, FDestructionEvent, material DA, field pool, GC pool
    Structures/    AStructureActor, UStructureGraph (FStructNode/FStructEdge), UStructurePieceComponent, UDA_StructurePiece, UDA_Kit, FStructureSaveRecord, UDestructionSaveSubsystem, editor Bake Structure utility (§3.11–3.17)
    Power/         UPowerProgressionComponent, UDA_PowerCurve, talents
    Morality/      UMoralitySubsystem, UDA_Dilemma
    Audio/         UImpactAudioSubsystem (event→MetaSound params)
    AI/            State Tree tasks, perception, faction logic
    UI/            HUD widgets (C++ base)
  Content/
    _Game/Maps/        L_TestRange, L_Sandbox_Z1
    _Game/Destruction/ GC_*, DF_* (Dataflow), DA_MaterialDestruction
    _Game/Destruction/Kits/K1_Wood/  SM_* (intact/cracked/stump), GC_* (BrokenGC), DA_Piece_*, DA_Kit_K1, BP_Structure_Shack_A/B/C
    _Game/Destruction/Debris/        NS_Dust_*, NS_Seam_*, rubble proxy meshes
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

**Out of scope for Phase 1:** Fire/Water shape skins, PS5 adaptive-trigger haptics, faction-agent duels (use the one Duelist elite), the mass clash, the Shield Guard and Caster archetypes, the Hybrid path and Last Ditch, Voxel terrain, open-world streaming, full narrative, Wwise, multiplayer, faction superhuman AI, save/load of destruction **to disk** (in-memory records and Zone Reset only), K2–K4 kits beyond one teaser building each, cluster-union islands, load-based stress, runtime player building, character art beyond the UE mannequin/MetaHuman placeholder.

| # | Milestone | Deliverables | Acceptance criteria |
|---|---|---|---|
| **M0** | Project setup (½–1 day) | UE 5.9 C++ Third Person project; Git+LFS repo; CLAUDE.md, SPEC.md; Unreal MCP connected; GAS + Chaos + Geometry Collection plugins enabled; `L_TestRange` map | Project builds from command line; editor opens; Claude can list actors via MCP; first commit pushed |
| **M1** | Hero & melee feel | `AHeroCharacter` with GAS; `UGA_LightAttack` (3-hit string), `UGA_HeavyPunch` (chargeable 0–1.5 s), `UGA_Kick`; hit-stop, camera shake, rumble, soft lock-on lunge; **Y lock-on toggle (fires on first press) that enters Dueling Mode only for `Duelist`-tagged targets (§4b.5)**; LT tap = light attack (3-hit string), A = jump; training dummies with GAS health | Heavy hit has visible hit-stop (40–120 ms) + shake; combo cancels feel responsive (< 100 ms input latency feel); 60 fps on dev PC |
| **M2** | Destruction core (props) | `UDestructionSubsystem`, `FDestructionRequest`, `FDestructionEvent`, `DA_MaterialDestruction` (glass/wood/concrete/metal rows), field actor pool, GC pool, `DestructionDebris` collision profile, removal on sleep; **4** test prop GCs (window, crate, concrete wall, metal door) built with Dataflow (the wooden wall and shack strut moved into the kit, M2b) | Each GC breaks **only** when effective strain ≥ its L0 threshold (verified by an on-screen debug readout); debris never blocks player movement or camera; 30 s after a break, active rigid bodies return to baseline |
| **M2b** | **Kit + structure graph** (the largest destruction milestone; do **M2b-i** then **M2b-ii**; greybox boxes first, art later) | **M2b-i (pure logic, no art):** `UStructureGraph` + `FStructNode`/`FStructEdge` (§3.12), `UDA_StructurePiece` / `UDA_Kit` with K1 Wood numbers (§3.11), editor **Bake Structure** (sockets → edges, ground-contact traces), console `Struct.Debug` (blue→red support colors), `Struct.Kick <id>`, `Struct.Dump`; automation tests. **M2b-ii:** `AStructureActor` + `UStructurePieceComponent` (intact Nanite mesh → cracked mesh → BrokenGC from the pool, §3.14), `ApplyStrain` routing from `UDestructionSubsystem`, sag tween, wave-staggered Tier A release (§3.12, §3.15), stump meshes, rubble-proxy conversion (§3.16), `FStructureSaveRecord` + in-memory **Zone Reset** (§3.17), 3 test structures in `L_KitTest`: a 6×4 m shack, a 2-storey frame, and a long-span roof with a center post | **Graph tests (M2b-i, run headless):** (a) a grounded post has `Support = SupportMax`; (b) a 5-hop horizontal wood chain of 2 m pieces reads 60 / 36 / 21.6 / 13 / 7.8 within 1% and the 5th is unsupported; (c) removing the only post under a beam flags the beam and everything on it; (d) island detection returns the right groups; (e) `Recompute` on a 400-node graph takes **≤ 0.2 ms** (fail > 0.5 ms) in a packaged-like build; (f) a Cracked piece multiplies support by 0.6. **In-editor (M2b-ii):** `Struct.Debug` colors match the numbers; strain < 0.35·T only scuffs, 0.35·T–T cracks, ≥ T breaks, and a cracked piece breaks at ≥ 0.5·T; breaking one shack corner post makes the roof corner **sag ≥ 10 cm** with no collapse; breaking two adjacent corner posts (with roof-panel `SupportMin` 25) makes that side's roof **collapse within 3 s** *(tuning dials in §3.12)*; breaking all four collapses the roof; **a full 35-piece shack collapse stays ≥ 60 fps with ≤ 300 awake bodies and settles to rubble proxies within ~15 s**; Zone Reset restores all pieces; destroyed/rebuilt state round-trips through `FStructureSaveRecord` in a unit test |
| **M3** | Powers: hand blast + Earth/Air | `UGA_HandBlast` (projectile + strain on hit; mass/size/stamina cost per §4b.6, two mass tiers are enough here), `UGA_GroundSlam` (radial strain + velocity field), `UGA_WindGust` (cone push); Energy attribute & costs; Niagara placeholder VFX per school | Slam at L10 levels a wooden shack (footings break → graph cascade; ≥ 80% of pieces released); Gust topples crates and pushes debris without breaking concrete; all values in DAs |
| **M3b** | **Dueling core** (largest milestone: do it as M3b-i, M3b-ii, then **M3b-iii pull-apart parry**) | **M3b-i:** `UDuelComponent` state machine (no stance flag), `UDuelInputBuffer`, Enhanced Input contexts `IMC_FreeAim`/`IMC_Duel` (no `IMC_Duel_Defense`), **v3 layout (§4b.4)**: RT hold/release heavy throw, LT tap (< 160 ms) jab on release / LT hold grip, LT hold on a kit piece with no enemy targeted = rip, RB tap shape cycle (0.25 s lockout, HUD icon), LB tap element cycle, X hold block / X tap parry, A jump, B dodge, Y lock-on, RS flick target switch; telegraph flashes, poise + riposte (RT within 1.0 s after a successful parry); **stamina core (§4b.17):** `UDA_StaminaCurves` per-level curves (efficiency, upkeep, throw speed and floor, regen and delay, max stamina, max health), universal action costs with `Ea(L)` and `D(r)`, the **three-factor charge** (form, hold upkeep, speed at release, forced release at 0) on the orb, and the **Winded** state; **M3b-ii:** block on X (old shield strength/stamina rules; shatter → stamina drain), grab + **mash B** break-hold + 0.6 s dodge window, **grip pin timer and 15% drain, the smash, the poise bar and stagger (2.5 s window, RT dash ≤ 15 m into a 3-hit combo ending in a launch or slam into a K1 wall, 6 s immunity), the perfect-parry window (first third) and the detonating riposte (§4b.18), shoot-down jabs at a projectile target (§4b.20), the Rusher and Brute strike/grab/block rules (§4b.19)**, **segmented mass projectiles** (charged Lance → long obelisk, charged Slab → dense cube; X-tap swipes; partial-parry damage), optional RB-hold shape menu (time dilation ~15%, player exempt, 4 shape data rows); one **Duelist** test enemy with Light (white/cyan), Obelisk (banded violet), Cube (solid indigo), Area (amber) and Grab (red) attacks; all numbers in `UDA_DuelTuning` / `UDA_MassForm`; the pull queries **kit pieces** and ripping one removes it from its structure graph (§4b.6 #1, needs M2b); **M3b-iii (pull-apart parry, §4b.16), in order:** (1) gray-box segment detach on X, (2) hit-stop and impulse, (3) VFX/SFX, (4) torn chunks hitting kit pieces and enemies | LT tap released under 160 ms fires a jab on release and never grips; LT held past 160 ms grips with no jab; RT charges on hold and throws on release; X tap in the parry window parries on press (≤ 1 frame after press) and X held ≥ 160 ms raises the block; RB taps cycle Orb → Lance → Slab → Ring, ignore taps within 0.25 s, and work mid-charge; LB taps cycle the element; Y locks on at the first press; mash B while Grabbed counts presses: 3 at equal level, 1 when far stronger, up to 6 when far weaker, then a 0.6 s dodge window; equal-level full-charge obelisk needs 12 swipes, a much weaker defender hits the 30 cap, a much stronger defender flings it aside in 1; equal-level dense cube can't be torn (hands catch, strain 0.3 s, slip off with a grinding sound) and must be dodged or blocked; partial parry reduces damage in proportion to mass deflected (half deflected → half damage); each torn segment becomes a live Chaos chunk within the ≤ 18 segments / ≤ 24 live torn bodies caps; block at q ≥ 1 shatters and drains ≥ 35% S_max·q; at r ≥ 8 light attacks auto-deflect; at r ≥ 3 holding X auto-tears every 0.12 s; each tear shows 40–60 ms hit-stop, the tether snap and swipe-direction camera kick; the optional shape menu slows the world to 10–20% (not 0), real-time UI, player cannot attack while open; a full-charge cross at L10 is a ≈1.7 t, ≈2.2 m projectile that breaks concrete; ≤ 4 live projectiles and ≥ 60 fps during a T3 impact; ripping the only post under a K1 roof triggers `Recompute` and the roof sags or collapses, and the pull skips load-bearing pieces while loose rubble or non-load-bearing pieces are available; **stamina and charge (§4b.17):** at L10 a full-mass orb forms for 21.7% of the pool (188 of 868), holding it costs 11.1% of the pool per second, and a throw released with at least 10.8% left flies at 29 m/s while the same throw held 2 s from a 50% pool is forced out at the 0.32 floor (9.2 m/s); the L30 figures match the §4b.17 worked example; every curve spot-checks at L1/10/25/40/50 against the §4b.17 table; at 0 stamina the state is **Winded** (no new heavy, no grip or block, one slow dodge allowed, regen ×0.5, exit at 20%); block, swipe and grip costs double at r = 0.5 and shrink to ≈ 10% at r ≥ 8 (`D(r)`); **hold, smash and stagger (§4b.18):** a grip pins 1.0 s at equal level and drains 11.4% of the pool per second at L10, a full-charge smash on an equal-level normal-bar target deals ≈ 85% (≈ 42% on a Duelist), six jabs plus a full smash break a 150 poise bar, a full bar opens a 2.5 s stagger, RT dashes ≤ 15 m into the combo (3 hits ≈ 45% at equal level), and the target cannot be staggered again for 6 s; a perfect parry (the 40 ms slice at r = 1) followed by RT within 0.4 s detonates 50% of the projectile's remaining mass (771 kg counter-hit from the L10 full obelisk, ≈ 50% damage and a poise break); an equal-level full obelisk is destroyed by 10 jabs (**§4b.20**); **M3b-iii:** a torn chunk that hits a K1 wood kit piece applies strain to it and can crack or break it, and the support graph reacts |
| **M4** | Exponential progression | `UPowerProgressionComponent`, `UDA_PowerCurve` (table in §4.3), XP from destruction/kills, level-up VFX burst (Crackdown-style), simple talent screen with **4 talents per school** (2 Augment, 2 Dimension) **plus a Style-path slice (§4.4): 2 nodes each in Minigun (Light Hands, Fast Hands), Howitzer (Cold Forge, Rifled Launch) and Defense (Wide Eyes, Cheap Guard), implemented as `GameplayEffect` multipliers on single factors; free respec from the pause menu**, cheat console `Hero.SetLevel N` | At L1 concrete is unbreakable; at L10 a charged heavy punch breaks concrete; at L20 charged breaks metal; a Dimension talent visibly doubles gust size; **S_max, T_full, m_max follow the §4b.6 table (spot-check L1/L10/L30/L50) and every factor curve follows the §4b.17 progression table (spot-check L1/L10/L25/L40/L50)**; each Style node changes exactly the one factor it names in the debug HUD, **no node changes S_max or MaxHealth**, and a respec restores the baseline for free; designer can re-tune the curve without recompiling |
| **M5** | Impact audio | `UImpactAudioSubsystem` mapping Chaos break/collision events → MetaSounds with Energy/Size/Material params; concurrency assets; creak warnings on damaged structures; power-hit duck; **duel events (block raise/drop/hit/shatter/crack warning, parry swing/success, swipes, segment tear layers: element tear/crack + low thud + whoosh with pitch dropping as the projectile shrinks, cube catch/slip grind, distinct obelisk and cube telegraph sounds, grip loop, break-hold press/success, riposte, shape cycle, element cycle, charge-hold strain loop that thins as stamina drops, winded breath, grip pin, smash, poise break, detonate, stagger dash, combo hits 1–5, shoot-down chip)** | Wood vs concrete vs metal are distinguishable blind; 300-piece collapse never exceeds voice caps; no audible machine-gunning |
| **M6** | Sandbox slice & enemies | `L_Sandbox_Z1` (≈ 300×300 m): shantytown (**10 K1 wood-kit shacks in 3 variants, built from the M2b kit; each tagged Full**), quarry, one concrete bunker (**K2 teaser, tagged Partial**), one metal warehouse (**K3 teaser**); every structure carries a Full / Partial / Set-piece tag and critical-path flag (§3.20); 2 human enemy types (rifle, brute) **plus a melee Rusher variant (§4b.19)** with State Tree/BT + dynamic navmesh; **the brute doubles as the Duelist elite (Light/Mass/Area/Grab telegraphs per §4b.5; throws obelisks and cubes per §4b.7)**; civilians (simple wander + flee) | Enemies path around fresh rubble (navmesh updates within ~1 s); civilians flee destruction; game holds **≥ 60 fps at 1440p on Charlie's PC** during a full shack collapse + 6 enemies (`stat unit` game/draw/GPU < 16.6 ms); **kicking out one corner post of any shanty makes its roof sag or collapse (per the M2b numbers), and two adjacent corner posts collapse that side of the roof within 3 s, while neighboring shacks stay untouched**; the per-collapse `Recompute` cost stays < 0.5 ms; the **"no visible Lego" screenshot check (§7.6)** passes by Charlie's eye; Zone Reset restores the shantytown |
| **M7** | Morality hook | `UMoralitySubsystem` ledger (civilian harm, critical structure flag), Light/Dark meters & rank UI, 1 test dilemma (save trapped workers vs. chase serum courier) with different rewards | Ledger increments correctly; dilemma changes a talent unlock; HUD shows rank change |
| **M8** | Polish & package | Main menu, pause, key rebinding, settings (scalability), packaged Win64 build | A packaged .exe runs on a second PC; 15-minute slice playable start to finish without crashes |

**Phase 2 (next):** Voxel Plugin 2 spike → terrain carve (Earth Tunnel Bore) in a mountain zone; Fire & Water schools; faction superhuman AI; World Partition multi-zone; Chaos caching for warehouse/tower collapses (Tier B/C, §3.15); K2–K4 kits; cluster-union island release spike (§3.13); load-based stress v2 (§3.12); **mass clash with the shape triangle (§4b.20), Shield Guard and Caster archetypes with mixed-group AI (§4b.19), the Hybrid Style path with Last Ditch, the full Style-path node sets, the Flurry combo nodes and the element riders (§4.4)**; destruction persistence to disk (§3.17).
**Phase 3:** full campaign, dilemmas, Wwise evaluation, art pass, console feasibility.

---

## 10. OPEN QUESTIONS & RISKS

### 10.1 Decisions Charlie needs to make
1. **UE 5.9 + defer terrain carving (recommended)** vs **UE 5.7 + Voxel Plugin 2 now**? (§2.3)
2. Target platform/specs for Phase 1: Charlie's PC GPU? (Decides HW vs SW Lumen, MegaLights, fps budget.)
3. Lethal vs non-lethal default for human enemies (affects morality ledger tone).
4. Is the protagonist a fixed character (voiced, like Delsin) or a custom avatar?
5. Does the Dark path get a "true" ending, or is it framed as tragedy? (Theme: show the Ascendancy's best argument honestly.)
6. How literal should "the Giver" be? Allegorical vs. explicitly Christian framing changes the audience.
7. Budget: Voxel Plugin's $100k/$200k budget clause and middleware tiers only matter if the project raises money.
8. **Destruction architecture (§3.10–3.20):** (a) release pieces individually in Phase 1 and try **cluster-union islands** in Phase 2 (recommended), or go straight to cluster unions? (b) Which structure types are **Full / Partial / Set-piece**? (c) Should the support-color overlay be **dev-only** (recommended) or a player-facing Builder-rank feature later? (d) Is Valheim-style **player/Builder construction** a real Phase 3 goal? The graph supports it, but it changes UI and save scope. (e) Keep K1 greybox art until M2b-ii passes, then art-pass the kit?
9. **Combat (Dueling Mode):** open questions in **§4b.15**. Settled by the v3 layout: shield/block binding (hold X), Defense Mode auto-exit (no modes), break-hold input (mash B), D-pad school switch (LB cycles element), swipe sides (alternate automatically). Still open (the Dec 14 stamina, stagger, clash and perk decisions are items 19–32 of §4b.15, including the Last Ditch placement): hybrid throw on LB hold, optional RB-hold time-slow menu, X and LT tap thresholds, riposte window, segment/swipe caps, parryable-attack list, house-size timing, D-pad assignments, label "Stamina" vs "Resolve", spare-vs-finish, pull-apart tuning, and confirmation of the v3 layout itself.

### 10.2 Technical risks
| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Chaos perf collapse with many simultaneous breaks | High | High | Intact pieces are static meshes (GC only on break), GC pool, ≤ 1 Tier A collapse, awake-body caps, strain event queue, sleep/disable fields, removal, Tier B/C caching, rubble proxies (§3.6, §3.15, §3.16) |
| Structure graph bugs (floating pieces, wrong anchors, collapses that look random) | Med | High | Pure-logic graph with headless tests (M2b-i), `Struct.Debug` color overlay, `Struct.Dump`, bake-time validation that every node reaches an anchor (§3.12) |
| Collapses feel wrong: Valheim-style support is "plumbing," not real load | Med | Med | Readability is the goal; tune `SupportMin` per piece (§3.12 worked numbers), add sag + creak before failure, v2 load model in Phase 2 |
| Modular kit looks like Lego, losing Gears-level fidelity | Med | High | §3.18/§7.6 rules (cover pieces, variants, trim sheets, stump meshes, dust library), M6 screenshot gate, art spike before kit art is mass-produced |
| GC spawn hitching when a piece breaks | Med | Med | Pre-warmed GC pool per piece type; profile in M2b-ii; fall back to Tier B tween for far or busy collapses |
| Anchored-to-dynamic GC API or cluster-union behavior differs from forum reports | Med | Med | Phase 1 avoids both (static intact meshes, per-piece release); Claude must verify exact 5.9 calls before the Phase 2 spike (§3.13, §10.3) |
| Players expect "everything destructible" (BF2042 backlash) | Med | Med | Explicit Full/Partial/Set-piece tags and tier gating; communicate in-game with teaser structures (§3.20) |
| Voxel Plugin 2 still in preview / no UE 5.9 support | High (today) | Med-High | Defer to Phase 2; spike; fallback Geometry Script dynamic-mesh booleans or UE 5.7 branch |
| Voxel runtime edits experimental, no floating-piece physics | Certain | Med | Few big stamps, Chaos rock debris, avoid floating islands |
| Unreal MCP / Assistant experimental | Med | Med | Commit before sessions; MCP for setup/batch work, C++ in files; Claude works from logs if MCP breaks |
| Damage thresholds not propagating asset→component | Med | Med | Set thresholds on components at BeginPlay from DA (§3.2) |
| "Feel" doesn't land (floaty combat) | Med | High | M1 is feel-only; borrow Mortal Shell 2/Gears timings; iterate hit-stop/shake/audio before content |
| Exponential curve trivializes enemies | High | Med | Enemies scale on separate curve (±3 levels); late enemies use shields/armor tiers, not just HP; Dark/Light agents use same curve |
| Destroying critical traversal/quest geometry | Med | High | Crackdown 3 rule: traversal never depends on destructibles; zone reset |
| LT and X each carry a tap/hold split, which can feel ambiguous or add latency | Med | High | Jab fires on LT release (< 160 ms) and never waits; the X parry is armed on press; thresholds exposed in settings (120–220 ms); playtest the flow of jab → grip (§4b.3) |
| B does three jobs (dodge, hold-break mash, feint), so a mash could leak into an unwanted dodge or feint | Med | Med | Grabbed routes B to the break only; the press that completes the break doesn't count as the dodge; 80 ms anti-spam; feint only during an RT charge (§4b.3, §4b.9) |
| 30-swipe parry flurries feel like button mashing, or overwhelm players | Med | High | Cap swipes at 30 and segments at 18; flight time tuned so equal level = 12 swipes; playtest early (§4b.7) |
| Sheared Chaos segments spike physics cost | Med | High | Pooled GC segments, ≤ 24 live sheared bodies, debris profile, Remove-on-Sleep, distance culling (§4b.14) |
| Pull-apart parry adds torn chunks that damage kit pieces, raising physics and support-graph load | Med | Med | Pooled chunks, ≤ 24 live torn bodies, shared awake-body caps and strain-event queue (§3.16, §4b.14, §4b.16); build it last in M3b-iii |
| Duel layer + segmented throws + shape menu balloons Phase 1 | High | High | M3b split into -i/-ii/-iii; one Duelist enemy; all numbers in `UDA_DuelTuning` / `UDA_MassForm` / `UDA_StaminaCurves`; clash, Shield Guard, Caster and Last Ditch moved to Phase 2 |
| Charge model feels like bookkeeping (hold upkeep punishes hesitation, speed floor feels arbitrary) | Med | High | HUD ring with a speed marker; all three factors independently tunable (`ρ`, `κ`, floor curve); upkeep is the first knob; a debug panel for L10 and L30 in M3b-i (§4b.17) |
| Smash and detonation trivialize duels (≈ 85% hits, stagger, combo) | Med | High | Duelist `HealthMult` 2.0, the 6 s stagger immunity, 40 ms perfect slice at r = 1, tune the ×1.1 and poise numbers before 85% (§4b.18) |
| Stamina drain by stronger enemies makes early fights feel like a chore | Med | Med | `D(r)` clamped at 3, dodge always affordable, Winded never hard-locks, budget table in §4b.17 as the acceptance check |
| Mass-clash shape triangle exploited or produces huge explosions near structures | Low | Med | Phase 2 only; annihilation uses the shared strain queue and awake-body caps (§3.16, §4b.20) |

| Global time dilation conflicts with hit-stop/Chaos/audio/cooldowns | Med | Med | Verify list in §4b.12; local dilation for hit-stop; real-time UI; never < 10% |
| Mansion-scale projectiles tank frame rate | High | High | One proxy actor + pooled GC swap, T4 cap = 1, piece caps (§4b.12) |
| Telegraph colors unreadable / clash with Light-Dark palette | Med | Med | Add audio cue + icon glyph per telegraph; separate palette (§4b.5) |
| Scope creep (open world + 4 schools + morality + AI factions) | Very High | Very High | Phase gates; SPEC.md per milestone; "Ask before architecture change" |
| UE6 transition | Med (2027+) | Med | Stay on stable UE5; Epic commits to UE5 fixes; isolate engine-specific code in subsystems |
| Audio voice explosion | High | Med | Concurrency caps, per-cell cooldowns, energy-size bucketing (RFG model) |

### 10.3 Things not verified in this research (check before relying on them)
- Whether Voxel Plugin 2 releases a build for UE 5.8/5.9 (docs still say 5.6/5.7 as of this writing).
- Lumen-specific behavior on heavily edited voxel terrain (no doc found).
- FMOD's current UE 5.9 integration status (not checked).
- Exact names/locations of GC Removal properties in 5.9 (UI labels shift between versions; confirm in the GC asset Details panel).
- **Destruction research limits:** Battlefield internals (BC2 collapse logic, BF4 pillars, BF6) are known from press, EA's high-level article, one SIGGRAPH slide set on *destruction masking*, and the community wiki; no DICE source for the exact collapse algorithm was found. Valheim's numbers come from community wiki/datamine sites, not Iron Gate documentation, and those pages disagree on angle handling. The Finals: only the GDC 2024 abstract and a news summary were readable. No Gears 5 modular-kit technique source was found. The GameplayGraph plugin's maturity in 5.9, the exact API to flip a GC from anchored to dynamic, Nanite-mesh RVT sampling, and DBuffer decals on Nanite are **unverified** (spike them).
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

**Destruction architecture (Dec 13 revision)**
- Battlefield: [Battlefield Wiki: Destruction (community)](https://battlefield.fandom.com/wiki/Destruction) · [EA: How Battlefield 6 reimagines destruction](https://www.ea.com/news/how-battlefield-6-redefined-destruction) · [PCGamesN: BF6 destruction, Zampella](https://www.pcgamesn.com/battlefield-6/destruction-vince-zampella-interview) · [PCGamesN: BF4 Siege of Shanghai skyscraper](https://www.pcgamesn.com/battlefield/dice-why-you-might-not-want-bring-down-battlefield-4s-e3-demo-skyscraper) · [GamingBolt: BF3 "some destruction will be scripted"](https://gamingbolt.com/dice-on-battlefield-3-some-destruction-will-be-scripted) · [GameRevolution: BF2042 destruction](https://www.gamerevolution.com/guides/697812-battlefield-2042-destruction-which-buildings-destructible) · [Kihl: Destruction Masking in Frostbite (SIGGRAPH 2010)](https://docslib.org/doc/7474266/kihl-destruction-in-frostbite-siggraph-2010) · [Frostbite 2 volume distance fields slides](https://www.slideserve.com/holt/destruction-masking-in-frostbite-2-using-volume-distance-fields)
- Valheim: [valheim.tools: building stability](https://www.valheim.tools/building/materials) · [Valheim wiki: Building stability](https://valheim.fandom.com/wiki/Building_stability) · [ValheimHub: structural integrity](https://valheimhub.wiki/building/structural-integrity-deep-dive/)
- Others: [Digital Foundry: Red Faction Guerrilla](https://www.digitalfoundry.net/articles/digitalfoundry-red-faction-guerrilla-big-bang-theory-article) · [GDC 2009 session notes (Volition)](https://www.gamedeveloper.com/design/gdc-2009---day-5-4---those-who-seek-destruction-find-luke) · [Playqub: Teardown voxel destruction](https://playqub.it/blog/teardown-voxel-destruction/) · [GDC Vault: The Finals destruction (abstract)](https://gdcvault.com/play/1034280/Eng..) · [KitGuru: The Finals destruction update](https://www.kitguru.net/gaming/joao-silva/embark-studios-reveals-major-destruction-system-update-for-the-finals/) · [ArtStation: Gears 5 Art Blast (credits only)](https://magazine.artstation.com/2019/09/the-coalition-gears-5-art-blast-environments-and-concept-art/)
- Unreal: [Forum: Cluster Unions & Connectivity Graph (Lego Fortnite GameplayGraph note)](https://forums.unrealengine.com/t/geometry-collections-cluster-unions-and-connectivity-graph/2075192) · [Cluster GCs guide (5.1)](https://docs.unrealengine.com/5.1/en-US/cluster-geometry-collections-user-guide-in-unreal-engine/) · [Geometry Collections guide (5.3)](https://docs.unrealengine.com/5.3/en-US/geometry-collections-user-guide/) · [UClusterUnionComponent](https://dev.epicgames.com/documentation/unreal-engine/API/Runtime/Engine/UClusterUnionComponent?lang=en-US) · [Nanite docs (5.9)](https://dev.epicgames.com/documentation/unreal-engine/nanite-virtualized-geometry-in-unreal-engine?lang=en-US) · [Forum: mesh decals and Nanite](https://forums.unrealengine.com/t/mesh-decals-and-nanite/1359353) · [RVT docs (5.7)](https://docs.unrealengine.com/5.7/en-US/runtime-virtual-texturing-in-unreal-engine/) · [Forum: World Partition permanent destroy](https://forums.unrealengine.com/t/world-partition-how-to-permanently-destroy-an-actor-at-runtime/2020977)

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

**Combat references**
- [Rock Paper Shotgun: Mortal Shell 2 Harden](https://www.rockpapershotgun.com/mortal-shell-2-how-to-harden) · [IGN: MS2 Seals (block/parry/harden)](https://www.ign.com/wikis/mortal-shell-2/Seals_Explained_-_Block,_Parry,_and_Harden) · [Eurogamer: Sekiro combat (posture, deflect, grabs)](https://www.eurogamer.net/sekiro-combat-system-explained-posture-perilous-attacks-how-to-deflect-dodge-counter-frame-data-6009) · [Control Wiki: Launch](https://control.fandom.com/wiki/Launch) · [SuperCheats: Force Unleashed controls](https://www.supercheats.com/guides/star-wars-the-force-unleashed/getting-started) · [Enhanced Input (Epic)](https://docs.unrealengine.com/en-US/enhanced-input-in-unreal-engine/) · [UInputTriggerChordAction](https://dev.epicgames.com/documentation/unreal-engine/API/Plugins/EnhancedInput/UInputTriggerChordAction?lang=en-US) · [AActor::CustomTimeDilation](https://dev.epicgames.com/documentation/unreal-engine/API/Runtime/Engine/GameFramework/AActor/CustomTimeDilation?lang=en-US) · [Forum: pawn vs global time dilation](https://forums.unrealengine.com/t/player-pawn-time-dilation-vs-global-time-dilation/2688799/6)

**Claude workflow**
- [Claude Code best practices](https://code.claude.com/docs/en/best-practices) · [Using CLAUDE.md files](https://claude.com/resources/articles/using-claude-md-files) · [Claude marketplace: Unreal Engine Skills](https://claude.com/marketplace/plugins/unreal-engine-skills-for-claude-code) · [ZenoLab: Claude Code ↔ Unreal setup](https://zenolab.app/blog/claude-code-unreal-engine-plugin/) · [Better Design: Unreal MCP](https://better-design.com/blog/unreal-mcp)
