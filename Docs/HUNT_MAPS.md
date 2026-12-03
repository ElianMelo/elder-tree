# Hunt maps: how "Starlit Hollows" was made, and how to make the next one

This is the model for every hunt map. It records what was built for the Fairy, why each choice was made, the tools
used, and the steps to repeat it for the Crocodile, Shark and Druid. A new chat that starts on another map should read
this file first, then `Docs/HANDOFF.md` §44 (the hunt map's handoff and its open questions). The second map, the
Crocodile's open-air "Drowned Marches" (HANDOFF §45), is in section 15: read it for any outdoor map or flying boss.

Built 2026-12-02 and committed as `36c8cd37` on `programming`. The user played it and approved it with "the map
its great, you maintain the current version". Treat the layout and the systems below as the accepted baseline.

---

## 1. The brief, and the decisions that came from it

The user's request: stop starting straight in the boss fight. A level is a set of **interconnected regions**, Monster
Hunter style. Each region has **creatures**, some aggressive and some friendly. **Verticality** matters most (climb,
jump, ramps, maps that are less flat). The **boss spawns in any region except the player's**, and past certain health
thresholds it **flees to another region** and must be chased.

| Decision | What we chose | Why |
|---|---|---|
| Map shape | 5 numbered areas, 6 tunnels, laid out as a **loop** (1-2-4-5-1, plus 2-3 twice) | A chase never dead-ends, and you can cut across to head the boss off. |
| Camp | Area 1 is the camp: the player spawns there, and the boss is never placed or settles there | A safe place to come back to after a faint, as in MH. |
| Source of truth | One **JSON layout** read by Blender (geometry) and by the Unity builder (scene dressing and gameplay) | One edit moves a ledge in the mesh, its collider, its vine and its keep-outs together. No hand-placed scene objects. |
| Cave geometry | A **signed distance field** meshed with surface nets, not modelled by hand | Regions, tunnels and rock shapes are data, so the whole cave can be rebuilt in about a minute after any change, and stays watertight. |
| Verticality | Every area has at least two heights, joined by **ramps** (always walkable) plus **vines, ledge mantles, bounce caps and mushroom platforms** (faster or optional) | Height must never be a wall: a ramp always exists, and the climbing routes are the shortcuts. |
| Boss travel | The boss flies **through the tunnels**, region by region, along the tunnel centre lines | It's visible and followable, and it never clips through rock. |
| Flee thresholds | **72% and 42%** of health; after the second flight it fights to the death | Three bouts in three places. The numbers are data on `HuntDirector.fleeAt`. |
| Faint | You wake at camp; the boss keeps its wounds and settles where it was | MH behaviour, minus the faint limit (an open question). |
| Creature balance | About half hostile, half neutral (neutrals run away) | The user's feedback: "all the enemies are aggressive, it should have a balance". |
| Creature rigs | **Rigid parts** with pivots at the joints, animated procedurally in code | No skinning or clips needed for small fry, and the PSX look hides the seams. |
| Player climbing | The pack has no climb clips, so the body holds a frozen "Fall" pose while **IK** places hands and feet | The rule that player animations only come from the Kevin Iglesias pack. Real clips would replace the pose. |
| Art | PSX dark fantasy: decimated to low density, triplanar UVs, vertex snap, purple haze, glowing fungi | Same rules as every arena (`Docs/ART_DIRECTION.md`). |
| Audio | Only Gamemaster Audio clips via `SoundPicks`/`Sfx` | The project's audio rule (`Docs/AUDIO.md`). |

The first meeting with the boss still plays its intro cinematic (the Fairy's ballet), at its resting place in the cave.
Later bouts start with a short "alert" (she startles and blooms), with no descent.

---

## 2. The pipeline at a glance

```
Tools/Blender/hunt_fairy_layout.json           (regions, tunnels, rocks, vines, pools, caps, platforms, creatures, camp)
   |                                   |
   v                                   v
build_hunt_fairy.py (headless)     ElderTreeBuilder.HuntFairy.cs
   SDF -> surface nets -> decimate     9n "Build Hunt Art"   materials / textures (needs the FBX files)
   -> split per region -> FBX          9o "Build Hunt Map"   the scene, from the JSON + FBX files
build_hunt_props.py (headless)            |
   creatures + vine tiles + caps          v
   -> FBX + preview renders           Scenes/Hunt_Fairy.unity
                                          |
                                          v  at runtime
                     HuntMap (regions, tunnels, routes) + HuntDirector (the hunt loop)
                     IHuntBoss on the boss (FairyBoss.Hunt.cs)
                     BossEncounter / BossArena with huntMode = true
                     Creatures, Climbable, BounceCap, MirrorHop, HUD.Hunt, HUD.CreatureBars
```

| Piece | File |
|---|---|
| Layout data | `Tools/Blender/hunt_fairy_layout.json` |
| Cave mesh | `Tools/Blender/build_hunt_fairy.py` → `Assets/ElderTree/Art/Models/Cave/Hunt/HuntCave.fbx` |
| Creatures and props | `Tools/Blender/build_hunt_props.py` → same folder (`Sporeling.fbx`, `VineWall_A.fbx`, ...) |
| Unity builder | `Assets/ElderTree/Scripts/Editor/ElderTreeBuilder.HuntFairy.cs` (menu **Elder Tree/9n** and **9o**) |
| Scene | `Assets/ElderTree/Scenes/Hunt_Fairy.unity` (`SceneFlow.HuntFairy`) |
| Region map | `Scripts/Runtime/World/Hunt/HuntMap.cs` |
| Hunt loop | `Scripts/Runtime/World/Hunt/HuntDirector.cs` |
| Boss contract | `Scripts/Runtime/Enemies/IHuntBoss.cs`; Fairy side in `Enemies/Fairy/FairyBoss.Hunt.cs` |
| Encounter hooks | `Enemies/Crocodile/BossEncounter.cs` (`huntMode`, `Engage`, `HuntDefeat`), `Enemies/BossArena.cs` (`huntMode`) |
| Traversal | `Player/PlayerController.Climb.cs`, `Player/ClimbRig.cs`, `World/Hunt/Climbable.cs`, `World/Hunt/BounceCap.cs` |
| Water | `World/Hunt/MirrorHop.cs` (moves the one planar mirror to the nearest pool) |
| Creatures | `Enemies/Creatures/Creature.cs` (base) + `Sporeling`, `Gloomwing`, `Mossback`, `Glimmerhare` |
| HUD | `UI/HUD.Hunt.cs` (area label, title card, notes), `UI/HUD.CreatureBars.cs` (bars over creatures) |
| Level select | `ElderTreeBuilder.MainMenu.cs` (the Fairy entry points at `SceneFlow.HuntFairy`) |
| Test commands | `Dev/AutoPilot.cs` (`tp`, `tpnear`, `selfhurt`, `huntregion`, `huntengage`) |

Tools used: **headless Blender 5.3** (Steam install, `--factory-startup`), the **Unity Pipeline CLI**
(`unity command script eval / recompile / editor.playmode / capture`), and **AutoPilot** scripted playtests with
screenshots. Blender MCP was available but headless runs were enough, since the scripts are deterministic.

---

## 3. The layout file

All coordinates are **Unity metres, Y up**. Both the Blender scripts and the Unity builder read the file, so never
convert by hand: the Blender script converts (Unity `(x, y, z)` is Blender `(-x, -z, y)` with the project's FBX
settings).

| Key | Meaning |
|---|---|
| `voxel` | SDF grid size in metres (0.5). Smaller is finer and slower. |
| `bounds` | The box the field is computed in. Everything outside is rock. |
| `regions[]` | `id`, `name` (shown on the HUD), `kind` (dressing tag: `camp`, `grotto`, `terraces`, `chasm`, `pools`), `floor` (base floor height), an ellipsoid (`center`, `radii`) **or** a `capsule` (two points) + `radius`, `bossOk` (may the boss be here), `rest` (where the boss waits, on the floor). |
| `tunnels[]` | `from`, `to` (region ids), `a`, `b` (floor points at the two mouths, `a` in `from`), `r` (radius), `h` (air centre above the floor), `upper` (a second, higher tunnel; flights prefer the ground one). |
| `rocks[]` | Solid shapes carved back into the air: `box` (`min`, `max`), `ramp` (box whose top slopes along `axis`, `low` side `+` or `-`), `cyl` (`center`, `r`, `top`). `noise` roughens the surface. `climb` (`+x`, `-x`, `+z`, `-z`) marks a box face as a **vine wall**, `span` is its extent along that face. `region` is used for dressing and splitting. |
| `pools[]` | Water discs: `region`, `center` (x, z), `r`, `depth`. |
| `bounce[]` | Bounce caps: `pos`, `height` (how high it throws), `launch` (sideways x/z velocity toward the ledge it serves). |
| `platforms[]` | Mushroom platforms: `pos` (top of the cap), `size` `A` or `B`. Stalks are scaled down to the floor. |
| `creatures[]` | `kind` (class name), `region`, `pos` (home). |
| `camp` | `spawn`, `spawnYaw`, and `houses[]` (camp props). |
| `openings[]` | Holes in the roof (the moon hole): `center`, `r`, `bottom`. |

Starlit Hollows as built:

| # | Area | Floor | Kind | What gives it height |
|---|---|---|---|---|
| 1 | Gnome Hollow (camp) | 0 | camp | A shelf with a ramp |
| 2 | Starlit Grotto | 3 | grotto | 8 m terrace (vine + ramp), dais and step, cap platforms up a pillar, bounce cap, the moon hole |
| 3 | Cap Terraces | 3 | terraces | East and west ledges, a 16 m vine wall to the high ledge, an upper tunnel back to area 2, bounce cap, platforms |
| 4 | Glowworm Chasm | −4 | chasm | A stone bridge at +2..4 m over the cut, east shelf (vine + ramp), bounce cap back up, platforms |
| 5 | Mirror Pools | −2 | pools | A flooded basin, an island and stepping stones, an outcrop (vine + ramp) |

Creatures: 9 Sporelings and 4 Gloomwings (hostile), 4 Mossbacks and 9 Glimmerhares (neutral), 26 in all.

---

## 4. The cave mesh (Blender, `build_hunt_fairy.py`)

```
"E:/Steam/steamapps/common/Blender/blender.exe" -b --factory-startup --python Tools/Blender/build_hunt_fairy.py -- "<abs Unity folder>/Assets/ElderTree/Art/Models/Cave/Hunt" "<abs scratch>/preview"
```

Method, in order:

1. **Air field.** Every region (ellipsoid or capsule) and tunnel (capsule) becomes a negative-inside SDF, with its own
   floor plane (`floor_height`, gently noised) cutting it flat. They are **smooth-unioned** (`smin`) so tunnel mouths
   flare into the caves.
2. **Rock carved back in.** Each rock shape is a positive SDF `smax`-ed into the field: ledges, ramps, pillars, the
   bridge. Wall noise (two octaves of value noise) is shared by all shapes so walls read as one stone.
3. **Roof openings** are cut through the outer shell; everything else at the bounds is closed rock.
4. **Surface nets** (numpy) mesh the field into quads, oriented to face **into the air** (the cave is seen from
   inside).
5. **Decimate** (collapse) to PSX density, then **split per region** after decimation so the seams stay welded.
6. **Dress**: material slots by slope and height (floor, moss, mud, rock), triplanar UVs.
7. **CaveStars**: a copy of the high ceiling faces for the star layer (`M_CaveStars` in Unity).
8. Export one FBX (`HuntCave`, children `Cave_R1`..`Cave_R5`, `CaveStars`) and render preview stills.

Why an SDF: a hand-modelled cave can't be re-laid-out cheaply. Here, moving a ledge or widening a tunnel is a JSON
edit and a rebuild, and the mesh is always closed.

---

## 5. Creatures and props (Blender, `build_hunt_props.py`)

```
"E:/Steam/steamapps/common/Blender/blender.exe" -b --factory-startup --python Tools/Blender/build_hunt_props.py -- "<abs Unity folder>/Assets/ElderTree/Art/Models/Cave/Hunt" "<abs scratch>/props"
```

- It reuses the grotto kit: it `exec`s `build_cave.py` up to its "build all" section for the primitives and materials.
  A new map should reuse its own arena's kit the same way (swamp, beach or forest).
- **Rigid-part rigs**: each body part is a child object whose **origin is its joint** (`part(name, pieces, joint,
  parent)`). Unity rotates the parts in code (`Creature.Rot("LegHL", ...)`). Part names are a contract between the
  script and the creature class (listed in each class's summary comment).
- Front is Blender −Y (Unity +Z), up is Z.
- Props: `VineWall_A/B` (2 m vine tiles on the XZ plane, vines toward −Y), `Mush_Bounce` (child `Cap` squashes),
  `Mush_PlatStalk` (1 m, scaled in Unity) and `Mush_PlatCap_A/B`.
- Every run renders preview images (`_creatures.png`, `_hare.png`): look at them before going to Unity.

---

## 6. The Unity builder (`ElderTreeBuilder.HuntFairy.cs`)

- **9n Build Hunt Art** makes the materials and textures (TextureForge, PSX). It needs the FBX files.
- **9o Build Hunt Map** builds the scene from scratch, in this order: night sky and ambient → cave meshes with
  `MeshCollider` + `GroundSurface` → ground probes → **keep-outs** (tunnel mouths, boss rest spots, vine feet, cap
  landings, water) → **vine walls** (tiles plus a `Climbable` on each true face, with glowing leaves on the lip so the
  way up reads from below) → bounce caps and platforms → water discs and one `MirrorHop` → lights (moon shaft, each
  area's glow by `kind`) → dressing (mushrooms, stones, plants, glow threads) → **creatures** → mist and post →
  **the hunt** (`HuntMap` regions and tunnels from the JSON, `HuntDirector`, `BossEncounter.huntMode`,
  `BossArena.huntMode`, player at the camp spawn).
- The scatter is **seeded** (`Random.InitState(5813)`), and creatures are placed after scattering, so a rebuild
  reproduces the same 1,881 scenery objects. Adding creatures doesn't move the scenery.
- `fightRadius` per region is derived: capsule regions use `0.95 × radius` (minimum 10), ellipsoids use
  `0.85 × the smaller horizontal radius` (clamped 10..20).
- Creature stats live in `PlaceCreature` (health, poise, wander, leash, hurt sound and FX, hurtbox capsule, temper).
  Hostiles get a `Targetable` (lock-on); neutrals can be hit but not locked on to.
- Side effect: 9o also rewrites `M_CaveSky.mat` and `CavePostProfile.asset`, shared with the old grotto. Those diffs are
  expected.

Run from the CLI:
```
unity command script eval --timeout 900 --code "return ElderTree.EditorTools.ElderTreeBuilder.BuildHuntArt();"
unity command script eval --timeout 900 --code "return ElderTree.EditorTools.ElderTreeBuilder.BuildHuntFairyScene();"
```
After editing `.cs` files, run `unity command script recompile` and poll `script recompile_status` until it reports
"completed" first, or the eval runs stale code.

---

## 7. The hunt loop (runtime)

`HuntDirector` states: **Waiting → Roaming → Engaged → Travelling → Roaming → ... → Over**.

| Step | Rule |
|---|---|
| Placement | 1.5 s after the title card: a random `bossOk` region, not the camp, not one any hunter is in. Note: "The Fairy stirs somewhere in the hollows". |
| Waiting | The boss idles at the region's `rest` point (`IHuntBoss.HuntRoam`). The Fairy drifts in slow circles, twirls, watches you. |
| Engage | Any hunter within **11 m** (`closeRange`), or within **24 m** (`engageRange`) in the same region with a clear line of sight, or any hit on it. The first engage plays the intro cinematic; later ones call `HuntEngage(fresh: false)`. |
| Flee | `FleeDue(health01)` is true past `fleeAt[FleesUsed]` (72%, then 42%). The boss asks `PlanFlight`, which picks a **neighbouring** `bossOk` region with no hunter in it (falls back to any allowed region) and returns a waypoint line from `HuntMap.FlightPath`: up into the air, in at the near mouth, along the tunnel centre, out the far mouth, down to `rest`. Banner "THE FAIRY FLED", note "She flew toward area N · Name". Fight music and the boss bar stop. |
| Arrive | The boss calls `Arrived(region)`. The encounter ends with `keepWreck: true` (wounds kept), back to Roaming. |
| Faint | `BossEncounter.HuntDefeat` (instead of resetting bosses): the party wakes at camp; the boss settles in its current region (or its last allowed one) with its health kept. |
| Kill | As in an arena: the mask drops; `BossArena` in hunt mode only takes you home afterwards. |

**`IHuntBoss` contract** (what a boss must implement to be hunted):
- `HuntRoam(rest, fightRadius)`: stop everything, appear at `rest`, idle; the first call also resets health.
- `HuntEngage(fresh)`: start or resume fighting where it stands (full reset only when `fresh`).
- `HuntRoaming`, `HuntTravelling`.
- During a fight it checks `HuntDirector.Instance.FleeDue(...)` itself (not while staggered or dead), then runs its
  own retreat: a tell, `PlanFlight`, follow the points, `Arrived(dest)`. It must stay hittable while travelling.
- `arenaCenter` / `arenaRadius` become the rest point and `fightRadius`, so the existing boss brain fights in place.

**For the next bosses**: the Fairy flies, so she follows tunnel air. A **walking** boss (Shark, Druid) should follow
the same route on the floor: the tunnel `a`/`b` mouth points are already floor points, so build the waypoints from
`HuntMap.Route` and those, without the `height` lift. The Crocodile flies an aircraft, so its flight can stay close
to the Fairy's. Text that is still Fairy-specific: `HuntDirector.bossName`, `quarryTitle`, and the "She flew toward"
note (make the pronoun data when the second map arrives).

---

## 8. Traversal (player moves the maps are built for)

| Move | How | Tuning (PlayerController) |
|---|---|---|
| Vine climb | Walk or drift into a `Climbable` face. Stick climbs up, down, sideways; **hold Dodge (B) to sprint** (drains stamina like running). Jump kicks off backward; Dodge tap or down+jump lets go. Pull-over at the top. | `climbUpSpeed` 3.1, `climbDownSpeed` 4.0, `climbSideSpeed` 2.6, `climbSprintMul` 1.6, `mantleTime` 0.62 |
| Ledge mantle | In the air, drift into a wall whose top is about chest height up to a hand above the head: catch and climb over. A jump at a waist-high wall does the same. | `ledgeReach` (0.45, 2.05) m above the feet; `jumpHeight` 1.1 |
| Bounce cap | Land on one: it throws you `height` metres up with `launch` sideways velocity, onto the ledge it serves. | per cap in the JSON (5.5–8.6 m used) |
| Platforms | A jump plus a ledge catch between caps 2.2–2.6 m apart in height. | layout |

Feedback that is now settled: vine **sideways input is not inverted** (stick right moves to the player's right; the
code negates `stick.x` because `Climbable.Right` is the climber's left), vine speed was **doubled** from the first
version, and sprinting on vines is allowed.

Design rules that came out of building it:
- A vine wall's `span` should be 5–9 m wide; the builder tiles 2 m vine squares and lets the top row spill over the lip.
- Every vine and bounce cap must have a **ramp alternative** somewhere in the area.
- A step up must stay within a jump plus a ledge catch (1.1 m jump + up to 2.05 m reach, so keep it ≤ 2.6 m).
- Keep tunnel mouths, rest spots and landing zones clear of scatter (keep-outs), or the boss and the player snag.

---

## 9. Creatures

`Creature` (abstract) gives every critter: health, poise and stagger (open to a critical), a hit flash that spares
glowing eyes, recoil, a home it wanders around and a **leash** that sends it home (healing), death with a topple and
fade, **respawn** after `respawnDelay` once nobody is near, `Walk` that stops at drops and turns off walls, and
`SnapToGround`. A subclass writes `Think(dt)` (the mind) and `Pose(dt)` (rotating the rigid parts).

Shared behaviour added after feedback:
- **Aggro is short and drops often.** Hostiles notice you only up close (`aggroRange`), forget you after
  `forgetAfter` = 2.2 s out of sight or beyond `giveUpRange`, then go home. They always sense you within 3 m.
- **Local avoidance** (`Creature.Separate`): every creature pushes off neighbours inside the sum of their body radii
  (radius worked out from the model's bounds, or `bodyRadius`), only at about the same height (±1.4 m). Walkers step
  aside with `Walk` (walls and ledges respected), flyers (`Flies` = true) drift. It is soft, so packs still crowd you.
- **Bars over heads** (`HUD.CreatureBars`): a 62×5 px bar shows while the creature is hunting you, was hit in the last
  5 s, is locked on, or is hurt and within 12 m. Hidden behind walls, smaller with distance. Red for hostile, pale
  for neutral.

| Creature | Temper | HP / poise | Behaviour | Key numbers |
|---|---|---|---|---|
| Sporeling | Hostile | 90 / 30 | Walking mushroom. Slap lunge (0.5 s tell, can't be interrupted once committed) and, 30% of the time, a spore puff (cap swells 0.75 s; any hit cancels it). | aggro 5.5 m, give up 10 m, slap 14, puff 11 in 2.4 m, leash 10 |
| Gloomwing | Hostile | 60 / 20 | Cave moth circling 3.4 m up; rears back (the tell) and dives at your chest. Stance break drops it to the ground. | aggro 8 m, give up 13 m, dive 15 at 12.5 m/s, leash 12 |
| Mossback | Neutral | 220 / 80 | Grazing beast; watches you; bolts for 3.5 s when you get close or sprint near it, 5.5 s when hit. | watch 4.5 m, spook 2.6 m (7 m sprinting) |
| Glimmerhare | Neutral | 40 / 10 | Small hare with glowing ears; hops and nibbles, sits up to watch, bolts in zig-zag bounds. | alert 9 m, bolt 4.5 m (heard unseen) or 10 m sprinting (seen), respawn 30 s |

**Adding a creature** (checklist):
1. `build_<map>_props.py`: a `build_<name>()` with rigid parts and joint origins; add to the preview render.
2. `Enemies/Creatures/<Name>.cs`: subclass `Creature`, set `temper`, write `Think` and `Pose`. List the part names in
   the summary.
3. Builder `PlaceCreature`: the `AddComponent` case, hurtbox capsule, stats, hurt sound (`Sfx`) and FX; a
   `Targetable` only if hostile.
4. JSON `creatures[]` entries. Keep the hostile/neutral balance roughly even, and leave the camp to neutrals.
5. Playtest with `tpnear <Name> d` (section 11).

Rotation conventions in `Pose` (easy to get backwards): Unity `Euler(+x)` tips a part forward and swings a downward
leg **backward**; ears tipping back are `-x`.

---

## 10. HUD

- **Area label** "AREA N · Name" sits in the status column **under the special charges** (the user asked for it
  below the special bar). `HUD.SetHuntArea(id, name, announce)`.
- **Title card** the first time you step into an area on each visit; **notes** for hunt events
  (`HUD.ShowHuntNote`), and the banner when the boss flees.
- Creature bars: section 9.

---

## 11. How it was tested

All checks were AutoPilot runs in play mode, with screenshots read back and a per-frame watcher logging state.

- AutoPilot script: `ElderTree.Dev.AutoPilot.Ensure().Run("god 1; wait 1; tap A; wait 3.5; ...")`. `tap A` first
  dismisses the title card.
- Hunt commands: `tp x y z yaw`, `tpnear Name d` (stand d m from the nearest living creature of that kind, on open
  floor with a clear line), `selfhurt N`, `huntregion N` (put the boss in an area), `huntengage` (start the bout).
  Plus the usual `stick`, `press`/`release`, `shot name`, `boss`, `bosshp N`.
- Watcher: a script-eval'd `EditorApplication.update` callback that appends to `AutoPilot.Log` every 0.5 s (player
  state, speeds, creature distances, `Engaged` flags) and unhooks itself when play stops.
- Console check after each run: reflection on `UnityEditor.LogEntries.GetCountsByType` (0 errors, 0 warnings at the
  end).

What was verified: vine climb and pull-over, side and sprint speeds, ledge grab onto a platform, the 16 m climb, a
bounce cap landing on its terrace, aggro ranges (no reaction at 9 m, engage around 4 m, drop about 3 s after
sprinting off), Sporeling and Gloomwing attacks landing, Mossback and Glimmerhare fleeing, separation (two Sporelings
held 1.2–1.3 m apart), both Fairy flights through the tunnels staying ≤ 4 m above the floor, the kill and mask,
faint → camp with the boss keeping its HP, and the ballet playing in the cave.

---

## 12. Bugs found on the way (and the rule each one teaches)

| Symptom | Cause | Fix / rule |
|---|---|---|
| The Fairy shot up to 28 m mid-flight near the moon hole | A ray reports **one hit per mesh collider**, so the single cave mesh returned the roof rim, not the floor | `Blast.Floor` also casts from just above the point. In single-mesh caves, never trust one long downward ray. |
| The Fairy popped several metres at terrace edges | Floor height jumped in one frame | `FairyBoss.Place` glides over steps bigger than 4 m. |
| Gloomwings climbed forever and never dived | Their 4.5 m ground probe missed the floor | Long raycast from just above the creature. |
| Sporelings never landed a hit | The puff was re-rolled every frame and any hit cancelled the windup | Roll once per attack; committed slaps can't be interrupted. |
| A bounce launch was braked on the next frame | The jump didn't clear `LandedThisFrame` | `PlayerMotor.Jump` clears it. |
| `tpnear` dropped the player into a wall | Random bearing | Pick a bearing with open floor and a clear line. |
| Area label covered the special bar | It lived in the HUD layer | Moved into the status column. |
| Vine sideways input inverted | `Climbable.Right` is the climber's left | Negate `stick.x`. |
| Tests knocked off the vine | Creatures and the boss attacked the tester | Disable test creatures for traversal checks. |

General gotchas: this machine uses a comma decimal separator, so parse with `CultureInfo.InvariantCulture`; headless
Blender needs absolute output paths; the Blender→Unity axis swap mirrors meshes, so faces must be flipped back.

---

## 13. Making the next map (step by step)

1. **Design on paper first**: 4–6 areas, a camp, a loop of tunnels, a floor height per area that differs by 3–7 m,
   and in each area one climbing route plus one ramp. Pick each area's `rest` spot on open floor away from the mouths.
2. **Copy the layout** to `Tools/Blender/hunt_<boss>_layout.json` and fill it in (section 3). Keep Unity coordinates.
3. **Geometry script**: copy `build_hunt_fairy.py` to `build_hunt_<boss>.py`. The SDF/surface-nets core is generic;
   change `LAYOUT`, the material slots and `dress()` for the biome. For open-air maps (swamp, beach), regions can be
   open-topped: raise `bounds` and drop the roof, or use `openings` widely.
4. **Props and creatures**: copy `build_hunt_props.py`, exec the biome's own arena kit instead of `build_cave.py`,
   and design 2 hostile and 2 neutral creatures that fit the biome. Check the preview renders.
5. **Builder**: a new partial `ElderTreeBuilder.Hunt<Boss>.cs` with its own menu items (next free numbers after 9q),
   following the 9o step order. Use a fixed `Random.InitState` seed.
6. **Scene flow**: a `SceneFlow.Hunt<Boss>` constant and the level-select entry pointed at it
   (`ElderTreeBuilder.MainMenu.cs`), with a region name and description.
7. **Boss**: implement `IHuntBoss` in a `<Boss>.Hunt.cs` partial (roam idle, alert, retreat along `PlanFlight` or a
   floor route, `Arrived`). Set `HuntDirector.bossName` / `quarryTitle`. Make the boss's floor queries safe for
   single-mesh terrain (section 12).
8. **Build and test**: Blender scripts → recompile → 9n → 9o → AutoPilot runs covering every check in section 11.
   Console must end at 0 errors, 0 warnings.
9. **Document**: a new HANDOFF section (next plain number, at the top), and update this file with anything that
   changed in the method.

---

## 14. Open questions (from HANDOFF §44, still unanswered)

1. Co-op: creatures aren't synced (each player sees their own); remote players see the climber in the frozen pose.
   Multiplayer isn't tested on hunt maps.
2. Climbing animation: keep IK on a held pose, or source climb clips?
3. A faint limit (MH fails the quest after 3)?
4. Delete the old one-room `Cave_Fairy` arena, or keep it as a quick fight?
5. Two flights (72% / 42%) right? Should the boss also move areas on its own when a fight drags on?
6. Which boss gets the next hunt map? (Answered once: the Crocodile, section 15. The Shark or the Druid next.)

---

## 15. The second map: "Drowned Marches" (open air, a flying boss)

Built 2026-12-03 for the Crocodile (HANDOFF §45). It follows sections 1–13 step by step. This section records only
what was different, so the Shark (beach) and the Druid (forest) can start from whichever map is closer.

**Files**

| Part | Fairy | Crocodile |
|---|---|---|
| Layout | `hunt_fairy_layout.json` | `hunt_swamp_layout.json` |
| Terrain | `build_hunt_fairy.py` | `build_hunt_swamp.py` → `Art/Models/Swamp/Hunt/HuntMarsh.fbx` (objects `Marsh_R1..R6`) |
| Props and creatures | `build_hunt_props.py` | `build_hunt_swamp_props.py` |
| Builder | `ElderTreeBuilder.HuntFairy.cs` (9n, 9o) | `ElderTreeBuilder.HuntSwamp.cs` (9p, 9q) |
| Boss partial | `FairyBoss.Hunt.cs` | `CrocodileBoss.Hunt.cs` |

The next free menu numbers are 9r and 9s.

**Rule: a swamp gets its height from landforms, not cliffs.** The first version copied the cave's method: regions
cut into forested uplands, with root walls, an 8 m cliff, a 12 m bluff and a cave trail. You rejected it: "those walls
dont make sense with swamp map". Real wetlands are almost flat. Their relief comes from:
- the water table
- natural levees along old channels
- shell middens
- tree islands (hammocks)
- floating peat
- giant trees
- whatever people built

So the terrain was rebuilt as below. Pick the relief from what the biome really has. A beach would get dunes, a
seawall and a pier; a forest would get roots, fallen trunks and rock outcrops. Don't use cave walls on a map that isn't
a cave.

**Swamp terrain (`build_hunt_swamp.py`, a heightfield, not the cave's 3D field)**
- `ground_base`: the backswamp bed sits at `deep` (−2.4) with noise. Each area rises out of it to its `floor` over
  `fall` [k0, k1] times its radius (default [0.82, 1.2]). Pools dig down to their `bottom`.
- Landforms are max-blended on top (`smax`, k 0.5):
  - **trails** become levee ridges (half-width r × 0.75, side slope 0.5). Trails with `"boardwalk": true` are skipped,
    because planks cross the deep water instead.
  - **`ridges`** are long banks: the airstrip levee and runway fill, the garrison's earth ramp, the causeway's old road.
  - **`mounds`** are knolls and islands: the camp midden, the peat bank, tree islands, the banyan island, the
    rookery hammock. `steep` with a `dir` makes one side a cut bank, for the peat bank.
- **Concrete** is the only cut face. `rocks` of type `box` with `"mat": "concrete"` are carved out of the field as
  boxes (`smax(F, −box, 0.12)`) and painted `M_Concrete`.
- The field is still meshed with surface nets (decimate 0.24) and split into `Marsh_R1..R6`.
- **Water table**: one 4 m grid mesh at `water` (0), on layer 4 with `M_MarshWater`. Lilies go where the ground is
  under the water, and reeds along the shores.
- **The edge** (`Marsh_Edge`): a 2D contour of the walkable height at `edge` (−0.7), with the boardwalk corridors
  raised, extruded from −6 to 40 m. In Unity it has no renderer and sits on layer 2 (Ignore Raycast), so the player
  collides with it but `groundMask` and the camera's deoccluder ignore it.
  - **Gotcha:** don't build a two-sided wall as two opposite windings on the same vertices. `mesh.validate()` (or PhysX cooking) drops
    one as a duplicate face, the wall goes one-sided in places, and the player walked out through it. Build two sheets
    0.1 m either side of the contour, one per winding.
  - Check it with rays from each area centre in 16 directions (all must hit layer 2), then walk out of the map.
- `HuntMap` region `radii.y` is 40, so a player on a 12 m tree stand still counts as inside the area.
- Axes: Unity (x, y, z) = Blender (−x, −z, y), as before.

**Climbing kit in a swamp**
- **Climb trees** (`build_climb_tree` in `build_hunt_swamp_props.py`): the strangler fig, two banyans and a broken
  cypress. Each tree has a flat climbing face of roots on one side. A `Climbable` sits on that face, and a plank stand
  (`tree_stand`, 4.6 m deep) at the top. Each is given by three numbers, which **must match in Blender and in the
  builder's `ClimbTrees` table**:
  - `P`: height of the stand
  - `F`: how far the face stands out from the trunk's centre
  - `W`: width of the face

  The `Climbable` is placed at the trunk plus normal × F, at the ground. The stand and trunk get MeshColliders, the
  crown doesn't. The broken cypress has a jagged cap and no stand.
- **Garrison concrete**: a 5 m ladder (0.9 wide) and a 3 × 5 m cargo net, scaled in Y to the face. The builder
  raycasts to the concrete to put them flush.
- **Boardwalk**: 4 × 2.4 m plank spans with a rail, laid along `boardwalk` trails. Their ends sit flush with the
  shore ground, and there's a lantern at each end.
- **Bog-bloat bounces** (`BounceCap` on a glowing sac). `height` is the apex. Set the horizontal launch to about
  **5–7 m/s for every 5–9 m to the target**. All four reach their stand or ledge.
- **Stilt decks** step up in the mire (2.1, 4.2, 6.3), with legs scaled down to the floor.
- A lantern and light hang at the top of every climb so the routes read at night. The searchlights on the watchtower
  and the rampart are the arena's `Searchlight`, re-aimed by `HuntSearch()`.
- Keep pools off the boss's `rest`: the mire's first pool put the sleeping Crocodile in 0.7 m of water.

**A flying boss in a clearing.** The arena Crocodile flew a 30 m circle over open water. In a hunt area that circle
hits trees. What made it fit:
1. **Clearing:** the builder keeps anything tall (trees, towers, wrecks, torches) **25 m** from each boss `rest`, and
   snags 15 m (`TreeClear`, `SnagClear`, `InClearing`). Use the watcher (below) to find what still reaches in.
2. **Orbit:** `huntArenaRadius` is 11 (orbit 10.5) and `huntCruiseAltitude` is 13.
   - `huntTurnBoost` 2 doubles the turn rate. At 13 m/s that is about a 5 m turning radius, against 21 m before.
   - `Held(dir)` bends any straight run back onto the orbit once the plane is past `arenaRadius − 3` and heading out.
   - The aim is clamped to `arenaRadius − 1`.
   - Carpet-bomb entry and exit points are kept within 13 m of the centre.
   - Result: the plane stays within 18 m of the centre (it went 22–34 m out before).
3. **Scramble:** a boss met outside its cinematic spot takes off in a climbing turn onto the orbit, not a straight
   climb (which left the clearing at treetop height).
4. **Heights:** use `Alt(a) = arenaCenter.y + a` everywhere. The arena assumed a floor at 0, and hunt areas don't
   (the first marsh had floors from −4 to +8, the rebuilt one 0.2 to 2.4).
   - **Gotcha:** `SlideBy` rebuilt the position as `arenaCenter + rel + up * np.y`, which added `arenaCenter.y` every
     frame. In the first version's −2 m mire the boss sank to −210 m. Clamp only x and z, and keep `np.y`.
5. **Ground moves** (roll, charge, the ground step) follow `Blast.Floor` while hunting, or the boss floats or digs in
   on uneven ground.
6. **The intro** plays only if the boss is met within 45 m of its `CrocodileAirstrip` markers. The builder places
   them in the start area (`HuntDirector.firstRegion`) with shorter `roll`/`liftOff`/`climb` distances, so the
   departure fits the area.

**Lighting:** an outdoor night map is much darker than the glowing cave.
- A point light on the main camera (`ViewFill`: (0.4, 0.9, 1.4) local, intensity 8, range 10) keeps the player readable.
  At intensity 15 it blew out nearby props.
- Local lights make the swamp water's light glint into a pale sheet, so the marsh uses `M_MarshWater` (glint 0, more
  weed). Never edit the shared `M_SwampWater`.
- Fog density is 0.012, with ground fog per area and a separate post profile, so the arena's profile stays as it is.

**Testing additions**
- `huntregion N` does nothing until the hunt has started. Wait about 4 s after the title card.
- The stage title card eats the first `tap A` if it comes right at the start, and until the card is gone the stick
  does nothing (bounces still fire, so a test can look half right). Tap A twice, 1.5 s apart.
- Climb tests: push into the face for about height / 3 m/s + 1 s, then let go. Pushing longer walks you off the far
  side of a 4.6 m stand.
- `tpboss d` puts you d m in front of the boss at its height. On uneven ground that can be inside the terrain, which
  wakes you at camp. Prefer `tp` to a known open spot.
- A flight watcher (an `EditorApplication.update` hook, like the one in section 11) logged to `AutoPilot.Log`:
  - `CLIP` when the hull came within 2.5 m of a prop's bounds below its top
  - `GROUND` when the ground was within 1.5 m below the boss in flight
  - `SINK` when there was no floor under the boss
  - `MOVE` with the furthest distance from the centre so far

  It finds the boss lazily (`FindObjectsInactive.Include`), because the boss is inactive when the hook is installed.
- A creature watcher logged each nearby creature's `act` (read by reflection), its health and its distance every 0.5 s.
