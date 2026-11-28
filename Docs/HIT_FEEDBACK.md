# Hit feedback (ranged first)

How a shot should feel, what the research says, and where each piece lives in the code. Built 2026-11-28; the
elemental pass (section 2b) and the boss contrast pass followed the same day, after the user's charged-shot reference video.

## 1. What makes a hit feel like a hit

A blow is a short story in five beats. Each beat gets its own feedback, and every channel (eye, ear, hands, time) agrees
with the others:

| Beat | Question it answers | Channels |
|---|---|---|
| **Warmup** (anticipation) | "Is my shot ready, and how strong is it?" | draw zoom, tension buzz, crosshair closing, ready glint + chime |
| **Release** (action) | "Did it fire?" | release puff / glint, sound, recoil shake, FOV kick, crosshair kick, rumble |
| **Flight** | "Where is it going?" | trail, spin, whoosh |
| **Impact** (reaction) | "Did it hit, where, how hard, from which way?" | contact flash, directional spray in the body's material, material sound, hit-stop, hit marker, 2D confirm tick, rumble |
| **Follow-through** | "What did it do to them?" | the boss flinches away from the blow, lingering mist / glitter / leaves, stuck arrow quivers, damage on the bar |

What the sources agree on:

- **Hit-stop, coherent sound and camera** are the features that most change how strongly a hit is felt (Lin et al.,
  *What Features Influence Impact Feel?*, 2022). Hit-stop is the brief freeze on contact; Monster Hunter's long history
  with it (and the backlash when Wilds' beta cut it) shows how much players notice it. Tune it per weapon (Obsidian
  tuned it per weapon for Avowed).
- **Layer the juice** (Jonasson & Purho, *Juice it or Lose it*, GDC 2012; Vlambeer's screenshake talk): flash, shake,
  particles and sound together, each small, beat a single big effect.
- **Ranged needs its own confirmation.** The hit happens 10–40 m away: the 3D impact sound has faded and the sparks
  are a few pixels. Shooters confirm the hit again at the shooter with a hit marker, a 2D tick and rumble.
  *A Second Shot: Improving Ranged Combat in The Last of Us Part II* (GDC 2024) treats weapon feel as that whole bundle
  (VFX, sound, camera shake, vibration, fire rate).
- **Enemy reaction is half the hit.** A procedural, additive flinch layered over the animation, driven by hit
  location, direction and strength and settling on a spring, reads as "that hurt" without interrupting the AI.
  Light hits get a twitch; heavy hits get more.
- **Direction sells it.** Debris should keep travelling the way the blow went (the exit spray) with a smaller splash
  back toward the shooter, so the player can read where the shot came from and how hard it was.

## 2. What the game does now

### Shooter side (`Player/PlayerController.RangedFeel.cs`)
- **Warmup:** a tension buzz on the pad rises with the bow draw and trembles at full draw (`DrawTensionRumble`).
  The weapon's element gathers into the tip as it charges, and blooms softly when the shot is ready (section 2b).
  The white glint is gone. The draw zoom and full-draw chime already existed.
- **Release:** `RangedReleaseFeel` spawns a puff of air plus white streaks (bow, crossbow), plus a small bloom of the
  element. It also raises `RangedFired`, which kicks the HUD crosshair open and up. Recoil shake, FOV kick and rumble
  already existed.
- **Confirm** (`ConfirmRangedHit`, only for this player's own shots):
  - a **2D tick** (`Sfx.HitConfirm`), louder the further away the hit landed;
  - a ringing second tick on a critical (`HitConfirmCrit`);
  - **hit-stop** by weapon: arrow 22 ms, full draw 45 ms, crossbow 55 ms, shell 60 ms, chakram 35 ms (orb and seeker
    keep their own); a critical gets at least 70 ms plus a 0.28 s beat of slow motion (at most once every 0.8 s);
  - a camera nudge along the shot that fades with distance;
  - a rumble pulse scaled by weapon.
- **Criticals for arrows and bolts:** a staggered target, or the toppled Druid's face, takes ×1.6 damage, the same as
  the chakram (`ArrowProjectile.CriticalMultiplier`). Before this change, arrows never crit.
- **HUD** (`UI/HUD.Bow.cs`): the hit marker pops in large and snaps to size. It is bigger for heavy or charged hits
  and red, larger and rotating for criticals. Cannon shells now show the marker too. The crosshair kicks on every
  shot.

### 2b. Elemental ranged (after the user's reference video)
The reference is a montage of charged bow shots in an anime action game. Each one follows the same arc:
- element-coloured motes spiral into the arrowhead and a core of the element swells as the shot charges;
- at full charge a soft ring of the element blooms (nothing white pops);
- the arrow flies trailing its element and bursts in it where it lands.

Each mask's ranged weapon now carries an element (`PlayerController.CurrentElement`, `FX/RangedElement.cs`):

| Form | Weapon | Element | Charge (on the tip) | Flight | Landing |
|---|---|---|---|---|---|
| Elder Tree | bow | Wood, amber | amber motes | amber motes | amber ring, sparks, wood chips |
| Shark mask | crossbow | **Water** | blue motes + droplets spiralling in | droplets falling + mist | blue ring, splash of droplets, mist |
| Druid mask | orb / Vine Seeker | **Nature** | green motes + small leaves | (the orb and seeker keep their own) | (orb burst / leaf explosion) |
| Fairy mask | chakram | **Fae pink** | pink motes + star sparkles | pink stars | pink ring, star burst (on every cut) |
| Crocodile mask | cannon | **Fire** | embers boiling off the muzzle + smoke | smoke | the shell's own explosion |

- **Charge aura:** `UpdateChargeAura` (in `LateUpdate`) keeps one looping aura on the tip: the arrowhead, the muzzle,
  the chakram in hand, the held orb, or the staff focus while a spell charges. It scales its emission and size with
  the charge (draw, reload readiness, raise, spell charge), so it swells rather than pops.
- **Ready bloom** (`FX_Ready*`): a soft core and two rings in the element's colour, facing the camera, with a few
  motes. It also plays small at the release point.
- **Infusion** (`InfusionTrail`): the element's trail rides the arrow, bolt, shell or chakram. Arrows and bolts call
  `Land()` on impact, which spawns the element's burst (`FX_Burst*`) there, hit or miss.

### Impact point (`FX/ImpactFX.cs`)
Every landed blow on a boss, melee included, now spawns an effect in that boss's own material, oriented by
`DamageInfo.travel` (the projectile's real 3D direction) and `DamageInfo.normal`:

| Boss | `ImpactSurface` | Effect | Sound |
|---|---|---|---|
| Shark | Flesh | contact flash, exit spray of blood along the shot, gobbets, a back-splash, dark red mist, drips | `ImpactFlesh` (bullet flesh hits) |
| Fairy | Fae | a gold star flash, gold-to-magenta sparks glancing off, violet shards, glowing violet ichor drops, gold and violet rings, glitter | `ImpactCrystal` (bullet/ice hits) |
| Crocodile | Scale | contact flash, pale sun-bleached and belly scales (lighter than the hide) ricocheting off, grit, a pale mud puff, a warm ring, embers | `ImpactScale` (bullet/rock hits) + the old metal hit, quieter |
| Druid | Bark | contact flash, glowing amber sap and dark bark chunks (they read against the light wood), pale splinters along the blow, an amber ring, a thick leaf shower | `ImpactLeaves` (bullet/grass hits) + the old wood knock |

**Contrast pass** (the user: only the Shark's blood read, because dark red on a pale body contrasts). Every body now
gets an effect whose colour is the opposite of its own:
- the pale-blue Fairy gets gold and magenta, and her body flash is now warm instead of pale blue;
- the dark olive Crocodile gets pale scales and mud;
- the light-wood, leafy Druid gets amber sap and dark bark.

A soft impact ring was also added to all three.

Size scales with `ImpactFX.Strength` (light, heavy, charged, critical) and the boss's `impactScale`: Shark 1.25,
Crocodile 1.2, Druid 1.5. The effects are deliberately few and chunky, with point-filtered sprites, so they survive
the 0.4 render scale (ART_DIRECTION).

### Boss reaction (`Enemies/HitReaction.cs` + each boss's `LocalReceiveHit`)
- **Flinch spring:** each hit twists the body about the axis given by the hit's lever arm, so a head shot snaps the
  head back and a flank shot turns the body. Most bodies are also pushed along the blow. A short, high-frequency
  jitter on unscaled time makes the body shudder through the hit-stop freeze. The spring is clamped and settles in
  about 0.25 s. It runs after the boss poses itself and removes last frame's offset wherever the boss left the
  transform alone, so the offset never accumulates. It is off on co-op mirrors, because the host's pose already
  carries it.
  - Shark: on the pivot (twist 6°, push 0.14 m). Fairy: on the pivot (11°, 0.3 m). Crocodile: on the pivot (8°, 0.2 m).
  - Druid: on the **torso only, no push** (4°, at most 9°), plus a head jerk and a leaf shiver (agitation). Its feet are IK-planted, and moving the pivot would make them slide.
- **Per-boss extras:**
  - Shark: the jaw gapes, the tail lashes away from the wound, the body rolls.
  - Fairy: she leans and banks away, her head turns, her wings beat hard, her glow flares.
  - Crocodile: the jaw snaps, the wings rock, the nose dips, the engine revs.
  - Druid: the head jerks off the blow and the torso rolls. The face takes the full flash.
- **Hit flash:** scaled by strength (`BossBase.HitFlash`) instead of always full, so a stream of light arrows no
  longer washes the whole body out. A critical or a face hit still flashes fully.
- Flinches are softened while a boss is staggered or toppled, and on Druid foot hits (the footing system has its own
  buckle).

## 3. Assets and how to rebuild

- `Elder Tree/4b. Build Impact FX` (also part of `BuildAll`) writes:
  - the textures `T_FX_Blob`, `T_FX_Scale` and `T_FX_Star`;
  - the materials `M_FX_Blood`, `M_FX_Mist`, `M_FX_ScaleChip`, `M_FX_Splinter`, `M_FX_Star` and `M_FX_Flash`;
  - the impact and release prefabs in `Prefabs/FX`, plus per element `FX_Charge*`, `FX_Ready*`, `FX_Trail*` and
    `FX_Burst*` (`Editor/ElderTreeBuilder.ElementFX.cs`);
  - `Resources/ImpactKit.asset`.
- **No stage rebuild is needed.** `FXManager` and `AudioManager` merge the kit's effects and cues at load, on top of
  whatever the scene was built with. The new `FXType` and `Sfx` values were appended at the end, because co-op sends
  them as numbers.
- `DamageInfo` gained `travel`, `normal` and `ranged`. They are serialized for co-op in `NetStage.WriteHit/ReadHit`.
- Sounds are in `SoundPicks.ImpactCues()`. **None has been heard by ear yet**, so judge the 2D tick and the four
  material sounds in game.

## 4. Tuning knobs

| What | Where |
|---|---|
| hit-stop / shake / rumble per weapon | `PlayerController.RangedFeel.cs` (`OnArrowLanded`... `ConfirmRangedHit`) |
| effect size per hit | `ImpactFX.Strength`; per boss `BossBase.impactScale` |
| flinch amount and spring | `SetupHitReaction(...)` in each boss's `Awake`; `HitReaction.stiffness/damping/jitter` |
| particle look | `Editor/ElderTreeBuilder.ImpactFX.cs` (boss materials), `ElderTreeBuilder.ElementFX.cs` (elements), then menu 4b |
| element colours | `ElderTreeBuilder.Elements` |
| boss impact particle count (×1.3) | `ElderTreeBuilder.BossParticles` |
| ring opacity / size (boss hits and element bursts; the user wanted them quiet) | `ElderTreeBuilder.RingOpacity` (0.45), `RingScale` (0.5); the ready bloom's rings are set in `BuildElementReady` |
| which form has which element | `PlayerController.CurrentElement` |
| sound picks and volumes | `SoundPicks.ImpactCues()`, then menu 4b |

## 5. Ideas not done yet

- Weak-point hits (the Shark's gills, the Crocodile's eyes, the Fairy's wings) with their own marker and multiplier.
- Wounds that stay: blood decals on the Shark, cracked scales on the Crocodile, bark scars on the Druid.
- A kill-confirm marker and sting for the blow that fells a boss at range.
- Hit-stop that freezes only the struck boss, which would suit co-op (the world clock is shared there).

## Sources
- [Lin et al., What Features Influence Impact Feel? A Study of Impact Feedback in Action Games (arXiv 2208.06155)](https://arxiv.org/abs/2208.06155)
- [Mattson, A Second Shot: Improving Ranged Combat in The Last of Us Part II (GDC 2024 notes)](https://media.gdcvault.com/gdc2024/Slides/GDC+slide+presentations/Mattson_Derek_ASecondShot_Notes.pdf)
- [Juice it or Lose it / game-feel layering (summary)](https://eastondev.com/blog/en/posts/dev/20260521-game-feedback-feel/)
- [Unity hit feedback primer: hit stop, flash, shake, sound](https://uhiyama-lab.com/en/notes/unity/unity-game-feel-hit-feedback/)
- [Avowed's per-weapon hitstop (PC Gamer)](https://pcgamer.com/games/rpg/if-youve-been-worried-about-avowed-not-looking-punchy-enough-obsidians-combat-designer-has-a-hitstop-animation-superpower-that-might-reassure-you)
- [Monster Hunter Wilds hitstop feedback (GamesRadar)](https://gamesradar.com/games/monster-hunter/putting-beta-feedback-into-action-monster-hunter-wilds-devs-show-off-improved-hitstop-and-reworked-weapons-that-feel-how-you-remember-them)
- [Procedural hit reactions: spring recovery, location-aware (Unreal forum)](https://forums.unrealengine.com/t/kettunen-easy-procedural-hit-reactions/2741781)
- [The role of animations in hit effects (Game Developer)](https://gamedeveloper.com/programming/the-role-of-animations-in-hit-effects)
- [Your shooter deserves better feedback (Kotaku)](https://kotaku.com/your-shooter-deserves-better-feedback-1786202370)
