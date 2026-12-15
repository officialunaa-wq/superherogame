# COMBAT SYSTEM DESIGN — DUELING MODE — CLAUDE HANDOFF

*Companion to SUPERHERO DESTRUCTION GAME — CLAUDE HANDOFF DOCUMENT (same section numbering: this file is §4b of that document). Prepared for Charlie Mitchell · Dec 13, 2026; combat, stamina and progression revised Dec 14, 2026.*

## INSTRUCTIONS FOR CLAUDE
You are the lead gameplay programmer on a single-developer Unreal Engine 5 project (UE 5.9, C++ with Blueprint/Data Asset tuning, Gameplay Ability System). Build this incrementally: start with M3b-i (v3 input layout + state machine against a dummy, plus the **stamina core and three-factor charge of §4b.17**), then M3b-ii (block, mash-B break-hold, segmented throws, **grip pin, smash, poise stagger, detonating riposte and shoot-down: §4b.18–4b.20**), then M3b-iii (pull-apart parry). The mass clash, Shield Guard and Caster archetypes, the Hybrid path and Last Ditch are **Phase 2**. **Progression rule (main handoff §4.4):** every level auto-raises every base factor along the §4b.17 curves; talent points never buy raw stats, only Style-path nodes (Minigun, Howitzer, Hybrid, Defense) that multiply or bend single factors; respec is free at any time. Put the curves in `UDA_StaminaCurves`. **Ask before** adding plugins, changing the engine version, or restructuring modules. Put every *(tuning)* number in `UDA_DuelTuning`. After each step, tell Charlie exactly what to press in the editor and what he should see. You cannot see the editor unless Unreal MCP is connected; otherwise ask for Output Log text, screenshots and `stat unit` numbers.

## DEPENDENCIES RECAP (from the main handoff)
| Item | Value |
|---|---|
| Power curve `P(L)` | P(1)=100; growth/level **1.35** (L1–10), **1.12** (11–25), **1.08** (26–40), **1.05** (41–50); e.g., P(10)=1,489, P(25)=8,152, P(50)=42,123 |
| Effective strain | `P(L) × AttackMult × ChargeMult × TalentMult × ElementVsMaterial` |
| Material break thresholds (L0, starting values) | glass 150 · wood 1,000 · concrete 3,500 · metal 12,000 · armored 20,000+ (Chaos damage threshold is per cluster level, not per material; these are our Data Asset values) |
| Blast radius | `R = R0 × (Strain/S0)^(1/3)`, R0=150 cm at S0=100 |
| Destruction entry point | `UDestructionSubsystem::ApplyDestruction(FDestructionRequest)` |
| Structures (revised Dec 13) | Buildings are **modular kit pieces in a support graph** (`UStructureGraph`, Valheim-style support propagation from ground anchors, §3.10–3.20 of the main doc); intact pieces are Nanite static meshes, broken pieces become pooled Chaos GCs; **ripping a piece for a projectile removes it from the graph** (§4b.6 #1). Debris caps and removal rules: §3.16. |
| Attributes | `Energy`/`MaxEnergy` = **Stamina** in combat; `Health`/`MaxHealth`; the per-level curve attributes of §4b.17 (`FormEfficiency`, `UpkeepPerKgSec`, `MaxThrowSpeed`, `ThrowSpeedFloor`, `StaminaRegenPct`, `StaminaRegenDelay`, `ActionCostMult`, `LastDitchTickPct`); GAS abilities `UGA_*` |
| Progression rule (main §4.4) | Every level auto-raises all base factors (§4b.17 curves). Talent points never buy raw stats: they buy **Style-path nodes** that multiply single factors (summary at the end of this file). Free respec at any time. |
| Phase 1 milestones | M0–M8 in the main doc; this file adds **M3b** and edits M1, M3, M4, M5, M6 (see end). **M2b (kit + structure graph) must exist before the M3b-ii rip behavior can be tested** |

## 4b. COMBAT SYSTEM — DUELING MODE (the spec)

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

---

## PHASE 1 CHANGES CAUSED BY COMBAT (already merged into the main handoff §9) — updated for the v3 control scheme and pull-apart parry
- **M2b (prerequisite, defined in the main doc §9):** kit + structure graph; the rip source in §4b.6 #1 depends on it.
- **M1:** adds the **Y** lock-on toggle (fires on first press; R3 is recenter camera); Dueling Mode only for `Duelist`-tagged targets; LT tap = light attack (3-hit string), A = jump.
- **M3:** hand-blast uses the §4b.6 mass/size/stamina rules (two mass tiers is enough).
- **New M3b — Dueling core** (split M3b-i / M3b-ii / **M3b-iii**).
  - Deliverables: **M3b-i:** `UDuelComponent` state machine (no stance flag), `UDuelInputBuffer`, Enhanced Input contexts `IMC_FreeAim`/`IMC_Duel` (no `IMC_Duel_Defense`), **v3 layout (§4b.4)**: RT hold/release heavy throw, LT tap (< 160 ms) jab on release / LT hold grip, LT hold on a kit piece with no enemy targeted = rip, RB tap shape cycle (0.25 s lockout, HUD icon), LB tap element cycle, X hold block / X tap parry, A jump, B dodge, Y lock-on, RS flick target switch; telegraph flashes, poise + riposte (RT within 1.0 s after a successful parry); **stamina core (§4b.17):** `UDA_StaminaCurves` per-level curves (efficiency, upkeep, throw speed and floor, regen and delay, max stamina, max health), universal action costs with `Ea(L)` and `D(r)`, the **three-factor charge** (form, hold upkeep, speed at release, forced release at 0) on the orb, and the **Winded** state; **M3b-ii:** block on X (old shield strength/stamina rules; shatter → stamina drain), grab + **mash B** break-hold + 0.6 s dodge window, **grip pin timer and 15% drain, the smash, the poise bar and stagger (2.5 s window, RT dash ≤ 15 m into a 3-hit combo ending in a launch or slam into a K1 wall, 6 s immunity), the perfect-parry window (first third) and the detonating riposte (§4b.18), shoot-down jabs at a projectile target (§4b.20), the Rusher and Brute strike/grab/block rules (§4b.19)**, **segmented mass projectiles** (charged Lance → long obelisk, charged Slab → dense cube; X-tap swipes; partial-parry damage), optional RB-hold shape menu (time dilation ~15%, player exempt, 4 shape data rows); one **Duelist** test enemy with Light (white/cyan), Obelisk (banded violet), Cube (solid indigo), Area (amber) and Grab (red) attacks; all numbers in `UDA_DuelTuning` / `UDA_MassForm`; the pull queries **kit pieces** and ripping one removes it from its structure graph (§4b.6 #1, needs M2b); **M3b-iii (pull-apart parry, §4b.16), in order:** (1) gray-box segment detach on X, (2) hit-stop and impulse, (3) VFX/SFX, (4) torn chunks hitting kit pieces and enemies
  - Acceptance: LT tap released under 160 ms fires a jab on release and never grips; LT held past 160 ms grips with no jab; RT charges on hold and throws on release; X tap in the parry window parries on press (≤ 1 frame after press) and X held ≥ 160 ms raises the block; RB taps cycle Orb → Lance → Slab → Ring, ignore taps within 0.25 s, and work mid-charge; LB taps cycle the element; Y locks on at the first press; mash B while Grabbed counts presses: 3 at equal level, 1 when far stronger, up to 6 when far weaker, then a 0.6 s dodge window; equal-level full-charge obelisk needs 12 swipes, a much weaker defender hits the 30 cap, a much stronger defender flings it aside in 1; equal-level dense cube can't be torn (hands catch, strain 0.3 s, slip off with a grinding sound) and must be dodged or blocked; partial parry reduces damage in proportion to mass deflected (half deflected → half damage); each torn segment becomes a live Chaos chunk within the ≤ 18 segments / ≤ 24 live torn bodies caps; block at q ≥ 1 shatters and drains ≥ 35% S_max·q; at r ≥ 8 light attacks auto-deflect; at r ≥ 3 holding X auto-tears every 0.12 s; each tear shows 40–60 ms hit-stop, the tether snap and swipe-direction camera kick; the optional shape menu slows the world to 10–20% (not 0), real-time UI, player cannot attack while open; a full-charge cross at L10 is a ≈1.7 t, ≈2.2 m projectile that breaks concrete; ≤ 4 live projectiles and ≥ 60 fps during a T3 impact; ripping the only post under a K1 roof triggers `Recompute` and the roof sags or collapses, and the pull skips load-bearing pieces while loose rubble or non-load-bearing pieces are available; **stamina and charge (§4b.17):** at L10 a full-mass orb forms for 21.7% of the pool (188 of 868), holding it costs 11.1% of the pool per second, and a throw released with at least 10.8% left flies at 29 m/s while the same throw held 2 s from a 50% pool is forced out at the 0.32 floor (9.2 m/s); the L30 figures match the §4b.17 worked example; every curve spot-checks at L1/10/25/40/50 against the §4b.17 table; at 0 stamina the state is **Winded** (no new heavy, no grip or block, one slow dodge allowed, regen ×0.5, exit at 20%); block, swipe and grip costs double at r = 0.5 and shrink to ≈ 10% at r ≥ 8 (`D(r)`); **hold, smash and stagger (§4b.18):** a grip pins 1.0 s at equal level and drains 11.4% of the pool per second at L10, a full-charge smash on an equal-level normal-bar target deals ≈ 85% (≈ 42% on a Duelist), six jabs plus a full smash break a 150 poise bar, a full bar opens a 2.5 s stagger, RT dashes ≤ 15 m into the combo (3 hits ≈ 45% at equal level), and the target cannot be staggered again for 6 s; a perfect parry (the 40 ms slice at r = 1) followed by RT within 0.4 s detonates 50% of the projectile's remaining mass (771 kg counter-hit from the L10 full obelisk, ≈ 50% damage and a poise break); an equal-level full obelisk is destroyed by 10 jabs (**§4b.20**); **M3b-iii:** a torn chunk that hits a K1 wood kit piece applies strain to it and can crack or break it, and the support graph reacts
- **M4:** S_max, T_full and m_max follow the §4b.6 table; spot-check L1/L10/L30/L50, and every factor curve follows the §4b.17 progression table (L1/L10/L25/L40/L50). Style-path slice: 2 nodes each in Minigun (Light Hands, Fast Hands), Howitzer (Cold Forge, Rifled Launch) and Defense (Wide Eyes, Cheap Guard) as single-factor `GameplayEffect` multipliers, free respec, and no node touches S_max or MaxHealth. Also spot-check parry capacity C(L) and swipe counts from the §4b.7 tables.
- **M5:** duel audio events (block raise/drop/hit/shatter/crack warning, parry swing/success, swipes, segment tear layers: element tear/crack + low thud + whoosh with pitch dropping as the projectile shrinks, cube catch/slip grind, distinct obelisk and cube telegraph sounds, grip loop, break-hold press/success, riposte, shape cycle, element cycle, charge-hold strain loop that thins as stamina drops, winded breath, grip pin, smash, poise break, detonate, stagger dash, combo hits 1–5, shoot-down chip).
- **M6:** the brute doubles as the Duelist elite with Light/Mass/Area/Grab telegraphs and throws obelisks and cubes; add a melee **Rusher** variant (§4b.19).
- **Out of scope for Phase 1:** Fire/Water shape skins, adaptive-trigger haptics, faction-agent duels, the full-size (~169 m) cached obelisk set piece, hybrid throws beyond a stub (behavior open, §4b.15), the **mass clash**, the **Shield Guard and Caster** archetypes, and the **Hybrid path with Last Ditch** (all Phase 2).

---

## TALENT STYLE PATHS (summary of main handoff §4.4 part B; if the two differ, the main handoff wins)
**Design rule:** every level auto-raises all base factors (§4b.17); talent points never buy raw stats, they buy playstyle nodes that multiply or bend single factors; free respec at any time (pause menu; not while Grabbed, holding or staggered). Costs: tier 1 = 1 Talent Point, tier 2 = 2, tier 3 = 3, capstone = 5. Flurry I/II (Technique Points) add combo hits. Phase 1 ships 2 nodes each in Minigun, Howitzer and Defense; the rest and the Hybrid path (with **Last Ditch**) are Phase 2.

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


