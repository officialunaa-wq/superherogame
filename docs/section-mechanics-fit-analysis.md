# SECTION — MECHANICS FIT ANALYSIS, ELEMENTS DEEP DIVE, AND TRAINING-MISSION DRIP
*(Standalone section for the SUPERHERO DESTRUCTION GAME comprehensive handoff. Written Monday, Dec 14, 2026 (America/Phoenix). It is written as §11 so it can be pasted after §10 and before SOURCES; change the number if the parent doc uses it elsewhere. It reads the design state of `superhero-destruction-handoff.md` and `combat-system-design.md` as of the Dec 14 round-2 update. Nothing in those two files was changed. Every number here is a **starting value** unless it is quoted from those docs; anything new that Charlie has not seen is marked **(new, confirm)**.)*

> **For Claude (coding agent):** this section is **analysis and proposal**, not build instructions. Where it says "recommend", do not change code, milestones or the control layout until Charlie confirms. Where it disagrees with §4b or §4.4, the existing section wins until Charlie decides, and you flag the conflict.
> **Lore note:** the story details in this section (John, the Kingdom, the Council, the Elect, the Giver's final act) come from this session's brief. §5 of the main handoff still describes the earlier "Builders / Ascendancy" framing and a gene-therapy awakening (§5.4). This section does not reconcile them; see open item 10 in §11.5.

## 11.1 Verdict at a glance
Judged against five lenses: **(a) power fantasy** (inFamous, Crackdown), **(b) souls-like punch** (Mortal Shell 2, which Charlie loves), **(c) one-playthrough players**, **(d) controller complexity**, **(e) scope for a small team using AI coding**.

| # | Mechanic | Verdict | One-line reason | Main risk |
|---|---|---|---|---|
| 1 | Attack shapes (Orb / Lance-obelisk / Slab-cube / Ring) + shape triangle | **Yes** (triangle part: Yes-with-changes) | The biggest depth-per-button in the design; RB tap is cheap and readable | Four shapes × four meanings (throw form, block geometry, clash triangle, destruction footprint) is a lot to hold in the head |
| 2 | Elements (LB cycle, hybrid throws) | **Questionable** | Cosmetic and material-match-up value, but no lore anchor and a whole bumper for it | Dilutes "one gift", adds VFX/audio cost, hybrid behavior still undefined |
| 3 | Stamina three-factor charge + D(r) + Winded | **Yes-with-changes** | Size vs speed vs stamina is a real skill; auto-scaling efficiency sells growth | Nine curves and three factors can read as bookkeeping; low-level hold pressure (18%/s at L1) |
| 4 | Pull-apart parry | **Yes** | Signature spectacle; parrying causes destruction; pure power fantasy | 12-swipe flurries at equal level; physics load |
| 5 | Perfect parry + detonating riposte | **Yes-with-changes** | Defense becomes offense, Mortal Shell 2 feel | 40 ms perfect slice at r = 1 is very tight |
| 6 | Hold/grip and smash | **Yes-with-changes** | The MMA "clinch and land the right hand" core; heavy-hitting | Timing tension: charge 2.6 s vs pin 1.0 s; smash ≈ 85% can shorten fights |
| 7 | Mortal Shell 2 style stagger | **Yes** | The payoff for both damage routes; slam into kit pieces ties to destruction | Two damage routes deal 95–140% of a normal bar; elites need the 2.0 HealthMult |
| 8 | RPS archetypes (Shield Guard, Rusher, Caster, Brute) + r-scaling | **Yes** | Readable decisions for crowds; wrong answers cost, never lock | Four archetypes + mixed groups is Phase 2 work; Guard/Caster not built yet |
| 9 | Shoot-down and mass clash | **Yes-with-changes** (clash: Phase 2) | Charlie's idea; defender becomes attacker; supports Minigun/Howitzer identity | Shoot-down needs a flick to retarget; clash is expensive (40% of pool) and hard to read |
| 10 | Talent paths, auto-scaling, style-only talents, free respec | **Yes** | Exactly right for a one-playthrough player | Node count (~30) and element riders add scope |
| 11 | Last Ditch | **Yes-with-changes** | Dramatic "hold on" moment; fits the theme of paying a price | HP-for-stamina can feel Dark or feel unfair; placement undecided |
| 12 | Zone-boss progression loop | **Yes-with-changes** | Crackdown-style take-the-city loop | Needs zone state, boss fights and persistence |
| 13 | Criminal-uprising counter-faction flip | **Questionable as scoped** (Yes-with-changes with caps) | Strong theme: power vacuums fill | Open-ended retakes can drag; scope and pacing risk |

**Bottom line:** the combat core (shapes, pull-apart, stagger, grip/smash, stamina) fits. The items to trim or defer are **elements**, **mass clash**, **archetype variety beyond two**, and **open-ended zone retakes**. Elements are the only component whose *existence* is in question, and §11.3 recommends cutting them from the MVP.

## 11.2 Component-by-component analysis

### 11.2.1 Attack shapes (Orb / Lance-obelisk / Slab-cube / Ring) and the shape triangle
**Verdict: Yes** for the four shapes; **Yes-with-changes** for the clash triangle.
- **Why it fits:** shapes change *what the opponent must do* (tear the obelisk, dodge the cube, block the Ring) without adding buttons; one RB tap cycles them (0.25 s lockout, HUD icon, 0.3 s recovery, §4b.13). It gives the souls-like "read the attack, choose the answer" loop and gives free-aim city destruction a lever (Ring = area, Lance = pierce). Charged Lance → obelisk and charged Slab → cube make the segmented forms legible.
- **Why it might not:** a shape now means four things at once: throw form, block geometry, destruction footprint, and (Phase 2) clash weight. The clash triangle (Orb > Obelisk > Cube > Orb, ×1.20/×0.85) adds a second layer that only matters when two masses meet. The Ring is an area wave, not a mass, so it sits outside the triangle (0.50). The optional RB-hold time-slow menu (§4b.15 #2) adds a second RB meaning.
- **Risks:** players never switch shapes and just use Orb; the triangle is misremembered; shape-change recovery 0.3 s feels like a tax mid-combo.
- **Recommendation:** ship all four shapes; teach them one per mission (§11.4). Show the shape's *answer* on the HUD icon (a small "tear / dodge / block" glyph on enemy telegraphs, §4b.5). Drop the optional RB-hold menu unless playtests ask for it. Keep the clash triangle Phase 2 and print it on the loading screens of the clash mission.
- **Numbers to confirm:** lockout 0.25 s, recovery 0.3 s (existing); clash weights 1.20/0.85 (existing, flagged §4b.15 #27).

### 11.2.2 Elements (LB cycle, hybrid throws)
**Verdict: Questionable.** Full analysis in §11.3.
- **Why it fits:** per-element VFX give variety (block and parry hand VFX, tear VFX, §4b.8, §4b.16); material match-ups (ElementVsMaterial: Fire vs metal ×1.5, Air vs glass ×2, Earth vs concrete ×1.5, Water vs wood ×1.25, §4.3) give a reason to switch; hybrids are a natural late-game "add a dimension".
- **Why it might not:** the fiction now says the Elect receive **one gift** from the Giver (§11.3). Four schools need four VFX/SFX sets per shape (16 skins, §4b.13), four block and four parry looks, and four tear effects. Hybrid throws on LB hold are still undefined (§4b.15 #1). In Phase 1 only Earth and Air exist, so LB is a two-item toggle.
- **Risks:** a one-playthrough player ignores LB; the element is chosen for the color, not for a decision; scope.
- **Recommendation:** cut elements from the MVP and re-theme the gift as **one energy with varied expressions** (§11.3.6). Keep element code as data rows so it can return in Phase 2 as relics or corrupted expressions.

### 11.2.3 Stamina: the three-factor charge, D(r) opponent drain, and Winded
**Verdict: Yes-with-changes.**
- **Why it fits:** stamina as the one resource makes every choice cost something, which is what makes souls-like combat tense. The three factors (forming efficiency, hold upkeep per kg per second, release speed) create a size-vs-speed-vs-stamina trade that rewards timing. Because every level auto-raises efficiency (full-mass forming cost 30% of the pool at L1 → 14.5% at L50) and the pool grows (100 → 12,578), the resource itself shows the power curve (§4b.17). D(r) makes stronger enemies drain you faster and matters less as you grow, which is the Crackdown curve of "enemies that were scary are now nothing".
- **Why it might not:** it is nine curves plus Ea(L). A player can be drained by **holding** a charge (hold upkeep of a full mass: 18%/s of the pool at L1, 11.1%/s at L10, 6.1%/s at L50), which punishes hesitation; at L10 a mid-fight player has about 0.85 s of grace at full mass. A drained throw still lands but at the speed floor (0.25 at L1, 0.40 at L50), which is easy to dodge. Winded (no heavies, half regen, one slow dodge) can feel like a punishment spiral if it happens often.
- **Risks:** players never notice the speed trade and think "my throw was weak"; HUD clutter; tuning many exponents.
- **Recommendation:** keep the model, but make the speed trade **visible**: a speed marker on the charge ring and a visible slow throw. Expose the upkeep to the player as a rising tone (§4b.14 audio hook) rather than as numbers. First playtest knob is ρ (§4b.15 #21). Consider lowering L1 hold pressure from 18%/s to about 12%/s if early players run dry **(new, confirm)**. Ship Winded with the "one slow dodge always allowed" rule so it never hard-locks.
- **Numbers to confirm:** ρ = 0.6/s × p^−0.06, k = 0.5·e, floor curve, D(r) clamps 0.1–3 (existing, flagged §4b.15 #21–23).

### 11.2.4 Pull-apart parry
**Verdict: Yes.**
- **Why it fits:** "literally pulling the opponent's attack apart" is the most distinctive image in the design and the best fit for the power fantasy. Torn chunks are real Chaos bodies that can damage kit pieces (§4b.16), so defense feeds destruction. Hit-stop 40–60 ms, alternating swipes, pitch dropping on the last tear give Mortal Shell 2 punch.
- **Why it might not:** at equal level a full obelisk needs **12 swipes** (about 2.2 s) and a weaker defender hits the **30** cap. That is a lot of button presses for one attack, and it can feel like mashing.
- **Risks:** swipe flurries overwhelm; ≤ 24 live torn bodies; the mass rule (a swipe removes up to C) and the detach rule (one segment per swipe) can disagree (§4b.16 item 2, open question #7).
- **Recommendation:** keep it and build it last in M3b-iii as planned. Add the auto-tear (hold X at r ≥ 3, every 0.12 s) early so stronger players never mash. Consider making each swipe detach a segment regardless of C so the visual always matches the press **(new, confirm)**. Resolve the swipes-vs-segments question before M3b-iii.

### 11.2.5 Perfect parry and the detonating riposte
**Verdict: Yes-with-changes.**
- **Why it fits:** it turns defense into offense, which is the Mortal Shell 2 "perfect block deals break damage" idea (§4b.2). The defense route (perfect parry → detonate → stagger → combo) gives a skilled player a fast kill without spamming.
- **Why it might not:** the perfect slice is the **first third** of a window of 120 ms × clamp(√r, 0.5, 4), so **40 ms at r = 1**. That is about 2–3 frames at 60 fps. Souls veterans can do this; one-playthrough players mostly cannot, so the defense route may be invisible to them.
- **Risks:** the route is never discovered; the 0.4 s detonate window is easy but the entry is not; cubes need a perfect catch in the same 40 ms.
- **Recommendation:** widen the perfect slice to **50% of the window** at r = 1 (60 ms) and let the Defense path widen it further **(new, confirm)**, or keep 1/3 and add a **timing assist** option (off by default). Show a bright "detonate now" cue during the 0.4 s window. Keep 50% mass and the 0.4 s window.

### 11.2.6 Hold/grip and smash
**Verdict: Yes-with-changes.**
- **Why it fits:** LT hold to clinch, RT to land the heavy is the MMA core ("boxing with magic"). The smash is the payoff: about 85% of a normal bar at equal level, 2× poise damage (§4b.18). It is heavy and readable.
- **Why it might not:** there is a **timing tension**. A heavy needs T_full(L) to charge (2.6 s at L10) but a pin lasts only **1.0 s** at equal level. So the charge must start during the jabs and LT must be pressed at about 50–60% charge. That is elegant if players find it, and invisible if they do not. The smash plus combo deals 85% + 45–61% of a normal bar, so most lighter enemies die to one route.
- **Risks:** grip drain (15% S_max/s, doubled against stronger foes by D(r)) plus charge upkeep make the smash the most expensive action (about 36% of the L10 pool for a 0.89-mass heavy plus 11% for a 1 s pin); Rushers interrupt grips.
- **Recommendation:** keep it; teach the pre-charge rhythm in its own mission (§11.4, T9). Add a HUD hint ("charge first, then grip") the first time a grip ends before the heavy is ready. Confirm that LT taps during an RT hold are legal (§4b.15 #29), because the rhythm depends on it.

### 11.2.7 Mortal Shell 2 style stagger
**Verdict: Yes.**
- **Why it fits:** it is the payoff that Charlie's favorite game uses: break the bar, then a cinematic punish. The 2.5 s window, RT dash up to 15 m, 3–5 hit combo ending in a launch or slam into kit pieces ties the souls-like finisher to destruction (§4b.18). The 6 s immunity stops stunlock loops.
- **Why it might not:** the two routes deal 95–140% of a normal bar at equal level, so the stagger is often a kill confirm on lighter enemies and a real duel mechanic only on elites (HealthMult 2.0). The 5-hit combo takes 2.4 s of the 2.5 s window, leaving little margin.
- **Risks:** combo animations and motion warping are art and feel work; AI exploiting the pin.
- **Recommendation:** keep as specified. Ship 3 hits in Phase 1; Flurry nodes (4–5 hits) in Phase 2. Make the slam-into-kit-piece result obvious with a wall-break camera beat.

### 11.2.8 Rock-paper-scissors archetypes (Shield Guard, Rusher, Caster, Brute) with r-scaling
**Verdict: Yes.**
- **Why it fits:** it gives crowd fights decisions without duels: strike beats grab, grab beats block, block/parry beats strike. Each archetype has one right answer and a readable wrong-answer cost. The wrong-answer cost scales with W(r): 1.00 at r ≤ 1, 0.25 at r = 3, 0 at r ≥ 8, so the tactics matter early and fade as the player becomes god-like, which is the power fantasy.
- **Why it might not:** four archetypes plus mixed-group ordering (caster first) is a lot of enemy AI. Phase 1 has only the Rusher and Brute (§4b.19). The triangle must be taught, or players will mash.
- **Risks:** wrong answers feel arbitrary if the telegraph is unclear; mixed groups overwhelm.
- **Recommendation:** keep. Teach each archetype in its own mission (§11.4). Put the Shield Guard and Caster in Phase 2 as planned, but design their telegraphs now (shield glint, barrier shimmer).

### 11.2.9 Shoot-down and the mass clash
**Verdict: Yes-with-changes** for shoot-down; **Yes-with-changes, Phase 2** for the mass clash.
- **Why it fits:** Charlie's idea that a defender can go on offense against a heavy. It gives the Minigun path (shoot-down) and the Howitzer path (clash) their signatures, and it gives the held player a full menu of answers (§4b.20).
- **Why it might not:** shoot-down needs a **right-stick flick** to retarget the projectile, which is easy to miss; 10 jabs take 2.5 s against a 2.6 s flight at equal level, so one missed jab lets 168 kg through. It costs 22.9% of the pool versus 13.7% for 12 parry swipes. The clash costs about 40% of an L10 pool versus 3.4% for a perfect parry and detonation, so it is a spectacle rather than an efficient answer.
- **Risks:** the counter-throw needs an intercept lead and two-projectile physics; annihilation explosions near structures.
- **Recommendation:** keep shoot-down in Phase 1 (M3b-ii) and let LT taps **auto-target an inbound projectile** when one is within 25 m **(new, confirm; §4b.15 #28)**. Keep the clash in Phase 2. Make the clash cheap to *see* (a slow-motion 0.2 s beat on contact) so the player understands who won.

### 11.2.10 Talent paths (Minigun / Howitzer / Hybrid / Defense), auto-scaling, style-only talents, free respec
**Verdict: Yes.**
- **Why it fits:** every level auto-raises all base factors, so no one-playthrough player can ruin a build; talents buy playstyle only; respec is free (§4.4). This matches Charlie's rule and the "mostly played once" audience. Paths bend factors (Minigun jab cost ×0.68 and cycle 0.19 s at the capstone; Howitzer m_max ×1.25) with trade-offs, which is expressive without power creep.
- **Why it might not:** about 30 nodes across four paths plus the Flurry nodes, plus element riders, plus school trees (three currencies). A one-playthrough player may never open the screen.
- **Risks:** node text overload; Hybrid path and Last Ditch are Phase 2; overlapping effects are hard to balance.
- **Recommendation:** keep the rule exactly. Ship the Phase 1 slice (2 nodes each in Minigun, Howitzer, Defense). Show a one-line "what this changes" in the debug HUD. Drop the element riders if elements are cut (§11.3.6). Consider auto-suggesting a path after mission T13 based on what the player actually used **(new, confirm)**.

### 11.2.11 Last Ditch
**Verdict: Yes-with-changes.**
- **Why it fits:** paying HP to keep the foe pinned so the attack lands is a dramatic "spend yourself" moment, and it fits the theme that power has a price (§5.1).
- **Why it might not:** it converts a resource problem into an HP problem, which can feel punishing or feel like a Dark "life-drain". Placement (Hybrid tier 3 or Defense) is undecided (§4b.15 #19). It is Phase 2.
- **Risks:** players trigger it by accident; the 10% HP floor can still leave them one hit from death.
- **Recommendation:** keep in Phase 2. Make it a **held choice**: it pays only while LT (grip) or RT (held mass) is still held, so it is never automatic. Place it in **Hybrid** as proposed. Keep 2.0% MaxHP per 0.25 s at L1 falling to 1.0% at L50, and the 10% floor.

### 11.2.12 Zone-boss progression loop (beat a city's boss to take the zone)
**Verdict: Yes-with-changes.**
- **Why it fits:** Crackdown's "take the city" loop and visible growth. A zone boss is a Duelist, so all the duel mechanics get a showcase. Levels and zones gate by material tier (§7.5).
- **Why it might not:** it needs zone state, boss arenas, and persistence of destroyed state; Phase 1 has one sandbox map and no disk persistence (§3.17).
- **Risks:** bosses that are damage sponges; a zone that is "taken" but looks the same.
- **Recommendation:** keep. Each zone boss is the duel exam for the mechanic taught in that zone. Show the zone changing (flags, banners, rebuilt or scarred districts via Data Layers, §7.5) when taken. Build the loop in Phase 2/3 with disk persistence.

### 11.2.13 Criminal-uprising counter-faction flip
**Verdict: Questionable as scoped; Yes-with-changes with caps.**
- **Why it fits:** the story idea that a power vacuum fills is strong, and it gives the world consequence (Pillar P4). It also gives John's story a reason to return to places.
- **Why it might not:** if unchecked uprisings flip zones and the player must retake them, the loop can become chores, especially for a one-playthrough player who wants to finish the story. It needs timers, zone state and a counter-faction.
- **Risks:** pacing drag; scope; frustration if a zone flips while the player is elsewhere.
- **Recommendation:** cap it. Allow **at most 1 flipped zone at a time** and **at most 2 retakes in the whole campaign** **(new, confirm)**. Give a warning (a radio or mentor message) with a grace period of about 1 mission before a flip. Make each retake a short mission (10–15 min) with a story beat, not a repeat of the boss. Script the first uprising so it is guaranteed and teaches the loop (mission T17).

## 11.3 Elements deep dive

### 11.3.1 The new lore
- The **Elect** manipulate energy as a gift from **the Giver**.
- The Giver's final act (giving his life, then resurrecting; he is the ancient Elect the king hunts) made the power **widespread**. Before the Giver, Elect were **extremely rare**.
- Charlie wants **Tolkien-style thematic resonance** (applicability, like the music of the Ainur in the *Silmarillion*), **not** Narnia-style one-to-one allegory, with Christian illustration.
- If elements are kept, they must tie to the gift and not feel arbitrary.
- Current docs: §4.1 frames powers as "genetic alteration" and four schools; §1.1 says "expressed as air, water, earth, fire". Both need updating whichever way Charlie decides (§11.5 item 10).

### 11.3.2 Does mapping elements to the gift work theologically and narratively?
**Resonance idea: "many gifts, one source."** 1 Corinthians 12:4–6 speaks of varieties of gifts, service and activities, but the same Spirit, Lord and God. Used as **resonance, not allegory**: the Elect differ in *how* the one gift shows itself, and the source is one. The Silmarillion's Ainur sing the world's themes into being, and the music is one music with many voices; that is the tonal model Charlie named (applicability, not one-to-one).
- **For mapping elements to the gift:** it gives each Elect an identity, and it explains variety ("some are given this, some that"). It also supports the Light/Dark theme: a gift received is meant to be shared (Builders' chain, §5.2), and a gift seized is corrupted.
- **Against:** the lore says **one gift**. Four elements imply four sources or four kinds, which can read as arbitrary "elemental magic", the thing Charlie wants to avoid. Elements also carry genre baggage (Avatar, Pokémon-style matchups). If the gift is energy, the natural variety is **how the energy is shaped**, which the game already expresses through the four shapes.
- **Verdict:** elements can resonate with the gift only if they are framed as **expressions or vessels**, not as separate powers. The cleanest resonance is: **one gift, many expressions**, and *expression* is carried by shape, density and velocity. That keeps "one source" intact.

### 11.3.3 Do elements dilute the power fantasy?
- **Yes, somewhat.** A power fantasy is about *more* of one thing (Crackdown's stars, inFamous's bigger bolts). Switching between four elements spreads attention. The mass and size growth (§4b.6: book → car → house → mansion) is already the power meter.
- **No, if** elements are cosmetic or story rewards rather than a decision layer.
- The material match-ups (§4.3) are a small optimization, not a fantasy.

### 11.3.4 Do elements dilute the readable controls?
- **Somewhat.** LB tap cycles the element and LB hold makes a hybrid throw (§4b.3). LB is not needed for anything else now that Defense Mode is gone, so it is free real estate, but it is also a button a one-playthrough player may never press. Hybrid on LB hold is undefined.
- Elements also multiply the *visual language*: block and parry looks per element, tear VFX per element, shape skins per element. Readability of telegraphs (§4b.5) depends on colors; four element palettes plus five telegraph colors plus Light/Dark palettes is crowded.

### 11.3.5 Alternatives
Scope cost is relative to the current plan (S = days, M = 1–2 weeks, L = more), for a small team using AI coding.

| Alternative | Pros | Cons | Scope cost |
|---|---|---|---|
| **A. Single energy, varied expressions** (shape / density / velocity) | Fits "one gift"; shapes already exist; frees LB; cuts VFX sets from 16 skins to 4; readable | Loses element variety and material match-ups; needs a new use for LB | **S** (remove cycle, keep one VFX set; LB reassigned or left unused) |
| **B. Elements as rare pre-Giver artifacts or relics** | Ties to lore (before the Giver, Elect were rare; relics are old things); story rewards; optional, so no control cost | Needs relic items, UI and story beats; can feel like gear | **M** |
| **C. Elements as faction-corrupted expressions** (the Kingdom's "taken" power vs the gift freely given), tied to light/dark morality | Strong theme: gift vs taken; enemies look different by faction; morality shows on screen | Needs faction VFX variants; risks making "elements" a moral label | **M** |
| **D. Affinity unlocked by story or morality** | Progression reward; ties to choices | Adds a choice that can "ruin" a build unless respeccable; overlaps Style paths | **M** |
| **E. Elements cut from the MVP, saved for Phase 2** | Protects Phase 1 scope; keeps options open | Rework later if Phase 2 adds them | **S** (defer) |

### 11.3.6 Recommendation
**Adopt A + E now, keep B and C as Phase 2 options.**
1. **MVP:** one energy, the Giver's gift. Variety comes from **shape** (Orb, Lance, Slab, Ring), **density** (cube vs obelisk) and **velocity** (the release-speed model, §4b.17). One VFX palette for the gift (a warm white-gold "given light"), with the Kingdom's taken power shown as a **colder, harsher variant** (that is C, used only as enemy/faction styling, cheap).
2. **Phase 2:** if Charlie wants elements, introduce them as **rare pre-Giver relics** (B) that tint the gift and add one material rider each, never as a required cycle. Relics are found, not chosen, so no build can be ruined.
3. **Do not** make elements a morality affinity (D): it conflicts with style-only talents and free respec.

**What it changes:**
- **Controls (LB):** LB tap becomes **unassigned** or a **stance-free utility** (proposal: LB tap = **quick scan / focus** highlighting ripable kit pieces and weak points, **(new, confirm)**). LB hold no longer makes a hybrid throw; hybrid throws are dropped or become a relic effect in Phase 2. The design rule "attacks on triggers and bumpers" still holds if LB gets an offensive-support job.
- **Talents:** drop the element riders (§4.4) and the Hybrid capstone's "LB-hold hybrid throw has no extra cost" (replace with "Charge Bank cap 60%" only). School trees (§4.4 A) become **expression trees** (shape and density nodes) or are folded into the Style paths. Power Points then buy Dimension nodes for shapes.
- **Milestones:** M3 "Powers: hand blast + Earth/Air" becomes "hand blast"; M3b-i drops "LB tap element cycle"; M5 drops "element cycle" audio and per-element layers (keep one set); Phase 2 "Fire & Water schools" becomes "relics (optional)". Acceptance "LB taps cycle the element" is removed.
- **Docs to update later (not done here):** §1.1, §4.1, §4.3 ElementVsMaterial, §4b.3/.4/.8/.13/.16, §5.4, §7.2 color keys.

## 11.4 Training-mission drip design
**Rules:** each mission introduces **exactly one new feature**; easy to play, hard to master; 20–30 min each; cutscenes between missions; much of the storytelling in-game. About 20 missions ≈ 7–10 h of play plus cutscenes. Missions T1–T8 can be built from the Phase 1 slice; later missions need Phase 2 systems. Assumes elements are cut (§11.3.6); if kept, LB element cycling slots into T6 as a second half **(new, confirm)**.
**Pass condition** = what completes the mission. **Mastery** = optional challenge, tracked as a medal (bronze/silver/gold) **(new, confirm)**.

| # | Mission | Feature introduced | Objective | Pass condition | Mastery / optional | Story tie |
|---|---|---|---|---|---|---|
| T1 | First Spark | Movement, jump (A), sprint (L3), jab (LT tap) | Cross the shantytown; break crates and fences with jabs | Reach the exit; break 10 props | Break 25 props; finish under 4 min | John discovers the gift; the world reacts |
| T2 | Weight | Heavy throw (RT hold/release), three-factor charge basics | Charge and throw at targets; learn to release when full | Hit 8 of 10 targets with charged throws | 8 hits with full-speed throws (speed marker full) | Mentor shows that size, speed and stamina trade |
| T3 | Kick the Post | Destruction and the support graph | Kick out corner posts; watch roofs sag and collapse | Collapse 3 shacks by removing supports | Collapse a shack with one post; no civilian harm | First taste of consequence (collateral ledger) |
| T4 | Guard Up | Block (X hold), dodge (B), lock-on (Y) | Survive rifle and Rusher attacks | Defeat 6 enemies using block or dodge | Take no damage | Kingdom patrol; John is hunted |
| T5 | Read the Flash | Parry (X tap) and telegraphs | Parry white/cyan light attacks | Land 6 parries | 3 parries in a row; land a riposte | Mentor teaches reading intent |
| T6 | Shapes | RB shape cycle (Orb → Lance → Slab → Ring) | Use each shape on the target it suits | Hit each of 4 marked targets with its intended shape | Clear all 4 in one cycle order without misses | Shapes as expressions of one gift |
| T7 | Tear It Apart | Pull-apart parry (X swipes vs obelisk); cube = dodge | Tear incoming obelisks; dodge cubes | Tear 3 obelisks fully; dodge 3 cubes | Tear an obelisk with no leftover segments; chunks break a wall | Elite shows the segmented throw |
| T8 | Break the Hold | Mash B to break a grab; then dodge | Escape grabs | Break 3 holds | Break all within 1.0 s; dodge the follow-up | Brute encounter |
| T9 | Clinch | Grip (LT hold) and smash; pre-charge rhythm | Pin and smash | Land 3 smashes | Land a smash with a full-charge heavy | Mentor: control first, then strike |
| T10 | Break the Guard | Poise, stagger, dash + combo | Stagger enemies and finish with the combo | Stagger 3 enemies and land the combo | Finish with a slam that breaks a wall | Kingdom elite |
| T11 | Turn It Back | Perfect parry + detonating riposte | Detonate incoming projectiles | Land 2 detonations | 4 detonations; detonation breaks a wall behind the thrower | Mentor's lesson on turning force back |
| T12 | Right Answer | RPS archetypes: Rusher and Brute | Beat each with its right answer | Defeat 4 Rushers by parry and 3 Brutes by dodge-punish | No wrong-answer hits taken | Street uprising begins |
| T13 | Find Your Style | Talent paths, free respec | Spend Talent Points; try two paths | Equip a Style node; respec once | Clear the arena with each of two paths | Mentor: the gift is expressed differently by each person |
| T14 | Running on Empty | Stamina management, D(r), Winded | Win a fight against a stronger foe by efficient choices | Win without being Winded more than once | Win with ≥ 30% stamina left | First stronger opponent |
| T15 | Take the Zone | Zone-boss loop; Shield Guard | Beat the zone boss | Defeat the boss; zone taken | Boss under 5 min; no civilian harm | John's father memory: the kidnapping rescue (cutscene/flashback) |
| T16 | Shoot It Down | Shoot-down (jabs at projectile); Caster | Destroy incoming heavies with jabs | Destroy 4 heavies | Destroy 2 with the Minigun cadence; caster first in a mixed group | Criminal uprising |
| T17 | The Flip | Uprising and counter-faction flip; mixed groups | Stop an uprising before the zone flips | Clear the uprising in time | Clear with no collateral | Zone flips if ignored; retake |
| T18 | Council | Mass clash (Phase 2); liberation | Clash heavies; liberate the Council | Win 2 clashes; free the Council | Clash win with a remainder that hits the thrower | John sees his father's face among the dead Kingdom soldiers |
| T19 | What He Had | Morality choices; Last Ditch (optional) | Make the allegiance choice | Complete the choice | Spare/finish decisions reflect path | Mentor draws out that his father had good in him |
| T20 | The Twelve | Final exam: all systems | Final battle | Defeat the final boss(es) | Gold: no Winded, no civilian deaths | Dark path: the 12-elect Council unites against John; Light path: a different final confrontation **(new, confirm)** |

**Notes:**
- T15–T20 depend on Phase 2 systems (zone loop, clash, Guard/Caster). If the campaign ships earlier, merge T16 into T12 and T18 into T17.
- Each mission's mastery challenge should reuse the feature at a higher r or with a stricter limit, not add a new feature.
- Cutscenes between missions carry the story beats marked above; in-mission barks and environmental storytelling carry the rest.
- Mission length target 20–30 min; T1–T3 can be 15–20 min.

## 11.5 Decisions for Charlie (new in this section)
1. Elements: adopt **single energy, varied expressions** for the MVP and defer elements to Phase 2 as relics? (§11.3.6)
2. LB's new job if elements are cut: unassigned, or quick scan/focus?
3. Perfect slice widened from 1/3 to 1/2 of the window at r = 1?
4. Auto-target inbound projectiles for shoot-down within 25 m?
5. Lower L1 hold upkeep from 18%/s to about 12%/s?
6. Pull-apart: one segment per swipe regardless of C?
7. Zone flip caps: at most 1 flipped zone at a time and 2 retakes per campaign?
8. Medal tiers for mastery challenges?
9. Light-path final confrontation in T20 (not specified in the brief).
10. Reconcile §5 (Builders/Ascendancy, gene-therapy awakening) with the new lore (Kingdom, Council, Elect, Giver).
