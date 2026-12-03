# Handoff — Elder Tree soulslike slice

## 45. Hunt map for the Crocodile: "Drowned Marches"

Your brief: "Following the same setup for the fairy map, create hunt map for the swamp, add layers, verticality, places to climb, enemies to defeat, new areas, regions, assets". Built with the method in `Docs/HUNT_MAPS.md` (§15 there covers open-air maps and flying bosses). Everything was play-tested by autopilot; **nothing is committed**.

**Feedback round (same day).** You said: "those walls dont make sense with swamp map". The first version cut the areas into forested uplands, with root walls, an 8 m cliff, a 12 m bluff and a cave. A real swamp is nearly flat. Its height comes from the water table and from what stands out of it: levees, shell mounds, tree islands (hammocks), floating peat, giant trees, and whatever people built. So the terrain was rebuilt that way, and the walls are gone:
- **Flat backswamp**: black water at 0, with a soft bed 2.4 m down between the areas. You can't wade into the deep water: an invisible edge follows the line where the ground drops 0.7 m under the surface.
- **Areas are islands of firm ground** 0.2–2.4 m above the water, joined by **levee trails** (raised banks). The mire–garrison trail is a **plank boardwalk** across the deep water.
- **Height comes from landforms**: a shell-midden knoll at camp, a levee and a runway fill at the airstrip, a peat bank and tree islands in the mire, a banyan island and stepping stones at the causeway, and a hammock at the rookery.
- **Climbing** goes up the **giant trees** to plank **stands** in their crowns. The only cut faces are **the garrison's concrete**: a rampart and a bunker, with ladders and a cargo net.
- The bluff became the **Heron Rookery**: a hammock under the great banyan, with nests on its stand.

**The map** (`Scenes/Hunt_Swamp.unity`, level select → Crocodile → "Drowned Marches"; the old one-room `Swamp` arena is kept but no longer listed). It's open air: a moonlit marsh, cypress standing in black water between six islands. Six trails make two loops (1-2-3-4-1 and 1-5-2):

| # | Area | Ground | What's there |
|---|---|---|---|
| 1 | **Sentry Camp** (camp) | +2.4 | Spawn on a shell-midden knoll (4.4 m), with tents, sandbags, a radio mast and a watchtower whose searchlight sweeps. The boss never settles here. |
| 2 | **Flooded Airstrip** | +0.35 | The Crocodile's home: a runway fill (0.95) of steel mats, a hangar, fuel drums and floodlights. A levee runs along its north side, with a **strangler fig** on it (climb to a stand at 9.6 m) and a bog-bloat bounce up to the same stand. |
| 3 | **Cypress Mire** | +0.2 | Pools under dead cypresses, a **peat bank** (2.3) with a bounce, two tree islands, three stilt decks stepping up (2.1, 4.2, 6.3), and a **broken cypress** to climb (7.2 m). |
| 4 | **Garrison Ruins** | +1.4 | A concrete **rampart** (6 m, a ladder and a cargo net, plus an earth ramp) with a searchlight, a **bunker** (4.6 m, a ladder), broken walls, hedgehogs, sandbags and a bounce onto the rampart. |
| 5 | **Sunken Causeway** | +0.3 | A crashed plane wreck in a lagoon, the old road on a low bank, stepping stones, and a **banyan island**: the small banyan has a stand at 7.9 m, with a bounce up to it. |
| 6 | **Heron Rookery** | +0.6 | A hammock (3.6) under the **great banyan** (stand at 12.4 m, heron nests on it). The boss doesn't settle here. |

- Every height can be reached without the climb: by ramp, by levee or by bounce.
- Lanterns hang at the top of every climb so you can find the routes at night. The bog-bloat bounces (`BounceCap`) throw you 5–9 m up onto the stand or ledge they serve.
- **Data-driven** as before:
  - `Tools/Blender/hunt_swamp_layout.json` is read by `build_hunt_swamp.py` and `build_hunt_swamp_props.py`.
  - `build_hunt_swamp.py` builds the terrain as a heightfield: `HuntMarsh.fbx`, with one collider piece per area plus the invisible edge.
  - `build_hunt_swamp_props.py` builds the creatures and the props: the climbing trees with their stands, the ladder, the cargo net, boardwalk spans, bloats, decks, the hangar, runway mats, the wreck, ruins, dead trees, nests and drums.
  - The Unity builder is `ElderTreeBuilder.HuntSwamp.cs`. **Elder Tree/9p** builds the art: 10 PSX textures and 21 new materials, with nothing existing overwritten. **9q** builds the scene, with its own post profile `Settings/HuntSwampPostProfile.asset`.

**Creatures** (`Enemies/Creatures/`, on the shared `Creature` base): 14 hostile, 14 neutral.
- **Mudskipper** (10, hostile): a dog-sized bog-fish that crutches about on its fins. It has a lunge bite (16) and a mud spit (10) at your legs. Aggro range 7 m.
- **Bloodfly** (4, hostile): an arm-long swamp dragonfly that darts around you. It stops dead in the air (the tell) and spears at your chest (14). Knock its stance and it drops into the mud. Aggro range 9 m.
- **Reedhog** (7, neutral): a bristle-backed marsh boar rooting in the mud. It stares at you, then bolts. Strike it and it may gore you once (18) before it runs.
- **Stiltwader** (7, neutral, one more in the rookery): a tall grey heron wading the shallows. Disturbed, it runs three strides and flaps off to land elsewhere on its patch.

**The Crocodile on a hunt map** (`Enemies/Crocodile/CrocodileBoss.Hunt.cs`, implements `IHuntBoss`)
- It starts asleep beside its plane on the airstrip (area 2, `HuntDirector.firstRegion`). The **first meeting plays the full airstrip departure cinematic** there: wake, engine, taxi, takeoff, climbing spiral, moon dive. If you meet it anywhere else, it scrambles: a climbing turn straight into the fight.
- **Flees at 72% and 42%** health. It climbs above the canopy (34 m), flies to another area, circles down, lands and sleeps there until you find it.
- **Tighter flying**: on hunt maps it orbits an 11 m circle at 13 m. In the arena this circle was over 30 m.
  - It turns twice as fast, and every straight run bends back onto the orbit once it passes the edge.
  - Its aim is clamped inside the circle.
  - Nothing in the clearing reaches into its flight path, because the builder keeps trees 25 m and snags 15 m from each resting spot.
- **Ground moves** (roll, charge, landing) follow the uneven floor.

**Also new or changed**
- `HuntDirector` has three new fields so the hunt text fits a boss that isn't the Fairy: `quarryPronoun` ("It"), `whereNote` ("in the marches") and `firstRegion`.
- A light on the camera (`ViewFill`) so the player stays visible in the dark marsh.
- The water uses its own material, `M_MarshWater`: the swamp water without the light glint. Under the camera light, the glint turned the pools into a pale sheet.
- A fix in `CrocodileBoss.cs`: its sideways slide added the arena's height every frame, so in a low area it sank through the ground (to −210 m). The bug only shows on maps whose floor isn't at 0, so the old arena was never affected.
- The level select's description of the map now reads "Six islands of firm ground in a drowned war-swamp…".

**Tested by autopilot on the rebuilt map** (0 errors, 0 warnings at the end):
- Traversal:
  - **every climb**, up and over onto its top:
    - strangler fig to 9.6 m
    - broken cypress to 7.2 m
    - small banyan to 7.9 m
    - great banyan to 12.4 m
    - rampart ladder and cargo net to 6.0 m
    - bunker ladder to 4.6 m
  - all four bounces land on their stand or ledge: the fig stand, the peat bank, the rampart and the banyan stand
  - the boardwalk carries you across (its rail stops a sideways step)
  - the edge stops you at the deep water. Rays from every area in 16 directions all hit it, and walking out west and south stops at the edge.
- The boss:
  - the first-meeting cinematic and the fight on the airstrip
  - bouts in the mire, the garrison and the causeway: 0 clips, never more than 18 m from the area's centre
  - both flees, each ending in a landing and a sleep
  - the kill: the hunt ends, and the game returns to the level select
- Found and fixed while testing:
  - The invisible edge was one-sided in places, and you could walk out west of the peat bank and fall off the map. It is now two sheets.
  - The mire's biggest pool sat on the boss's resting spot, so it slept in 0.7 m of water. The pool moved 12 m north.

**Open questions**
1. Does the swamp read right now? Look for levees, mounds and tree stands instead of walls. If you want more height, the next landforms to add are a second hammock, a tall shell mound, and a collapsed water tower at the garrison.
2. The marsh is dark by design (moonlight and fog). Is it too dark? The camera light and the fog density (0.012) are the knobs.
3. Between bouts the Crocodile sleeps on the ground. Should it circle high over its new area instead, so you can see from afar where it went?
4. Delete the old one-room `Swamp` arena, or keep it as a quick fight? (The same question as for the Fairy's `Cave_Fairy`.)
5. Which boss gets the next hunt map: the Shark (beach, open air) or the Druid (forest)?

## 44. Hunt maps (Monster Hunter style), starting with the Fairy: "Starlit Hollows"

The method, decisions and tools behind this map, written as the model for the next hunt maps: **`Docs/HUNT_MAPS.md`**.

**Update (your feedback, same map kept):** the terrain and scenery are unchanged (a rebuild reproduces all 1881 scenery objects in the same places); only the creatures were rebalanced.
- **Health bars over creatures**: a small bar floats over a creature's head while it's hunting you, for 5 s after you hit it, while locked on, or when it's hurt and within 12 m. It hides behind walls and shrinks with distance. Hostiles have red bars; neutral creatures have pale ones. Code: `UI/HUD.CreatureBars.cs`.
- **Area label** now sits under the special-charge row (it's part of the status column, so it follows the bars).
- **Vines**: left/right fixed (the stick now moves you to your own right). The climb is twice as fast (up 3.1, down 4.0, across 2.6 m/s), and **holding Dodge sprints** on the vines (×1.6, drains stamina like running). The hand/foot cycle was lengthened so the faster climb doesn't flail.
- **Aggro**: you have to come closer (Sporeling 5.5 m, was 9; Gloomwing 8 m, was 13), and they give up more readily. They drop you past 10 m (Sporeling) or 13 m (Gloomwing), or after 2.2 s without sight of you (`forgetAfter`; within 3 m they always sense you), then wander home. Leashes were shortened as well (Sporeling 10 m, Gloomwing 12 m). Tested: standing 9 m off, nothing; stepping in to 4 m, engaged; sprinting off, they gave up within about 3 s.
- **Neutral vs aggressive balance**: the map now has 13 hostile (9 Sporelings, 4 Gloomwings) and 13 neutral creatures (4 Mossbacks, 9 Glimmerhares).
  - **Glimmerhare** (new): a small dark cave hare with glowing ear tips and tail. It nibbles and hops about, sits up to watch you, and bolts in zig-zag bounds if you come within 4.5 m, sprint toward it within 10 m, or hit it. It never fights back. 40 HP. Model `Glimmerhare.fbx` (build_hunt_props.py), code `Enemies/Creatures/Glimmerhare.cs`.
  - **Mossbacks** now also lumber away if you walk right up to them (2.6 m) or sprint near them (7 m), not only when struck.
  - **Lock-on**: neutral creatures can be hit but not locked on to, so lock-on stays on threats.
- **Local avoidance**: creatures no longer stack inside each other. Each has a personal radius (from its model's size, or `bodyRadius`), and overlapping neighbours at about the same height ease apart every frame. Walkers step through the same wall/ledge-aware walk they move with; Gloomwings drift apart in the air. It's soft, so a pack still crowds you, but side by side (tested: two Sporelings on the player held 1.2–1.3 m apart, their combined radii). `Creature.Separate`.

Your brief: instead of starting straight in the boss fight, a level is a set of interconnected regions with creatures (some aggressive, some friendly), and **verticality** matters (climbing, jumping, ramps, less flat maps). The boss spawns in any region other than the player's, flees to another region past health thresholds, and you chase it. Start with the Fairy. Everything below was built and play-tested by autopilot; **nothing is committed**.

**The map** (`Scenes/Hunt_Fairy.unity`, level select → Fairy → "Starlit Hollows"; the old one-room `Cave_Fairy` scene is kept but no longer listed). There are five areas joined by six tunnels, which make a loop, so a chase never dead-ends:

| # | Area | What's there |
|---|---|---|
| 1 | **Gnome Hollow** (camp) | Spawn, two gnome mushroom houses and gnomes. The boss never settles here. |
| 2 | **Starlit Grotto** | The moon hole and its moonbeam, mirror pools, a vine wall up to an 8 m terrace, mushroom-cap stepping platforms up a pillar, and a bounce cap. |
| 3 | **Cap Terraces** | Stacked terraces, a 16 m vine climb to the top shelf, an upper tunnel back into the grotto, and a bounce cap. |
| 4 | **Glowworm Chasm** | Drops to −4 m, has a bridge, hanging glow threads, a bounce cap back up and platforms. |
| 5 | **Mirror Pools** | Low flooded basin with grazing Mossbacks. |

- The HUD shows **AREA N · Name** under the bars. On entering an area a title card shows, and notes appear ("The Fairy stirs somewhere in the hollows", "She flew toward area 3 · Cap Terraces", "THE FAIRY FLED").
- **Data-driven**: the layout lives in `Tools/Blender/hunt_fairy_layout.json`, which holds regions, tunnels, rocks/vines, bounce caps, platforms, pools, creatures and the camp. Blender (`build_hunt_fairy.py` for the cave shell, `build_hunt_props.py` for the creatures and props) and the Unity builder (`ElderTreeBuilder.HuntFairy.cs`: **Elder Tree/9n** builds the art, **9o** the scene) both read it. Edit the JSON and rebuild.

**Traversal (new player moves)** — `Player/PlayerController.Climb.cs`, `Player/ClimbRig.cs`, `World/Hunt/Climbable.cs`, `World/Hunt/BounceCap.cs`
- **Vine climbing**: walk into a vine face (or touch it in the air) to grab on. Move up, down and sideways with the stick. At the top you pull yourself over. **Jump** kicks off backwards; **Dodge** or down+jump lets go.
- **Ledge grab and mantle**: jump at a ledge up to about 2 m above your hands and you catch it and climb onto it.
- **Bounce caps**: land on a big springy cap and it throws you up (5.5–8.6 m) and toward the ledge it serves.
- **Climbing animation**: there are no climbing clips in the Kevin Iglesias pack, so the climb holds a frozen "Fall" pose. Procedural hand/foot IK on the vine gives the reach and step cycle, and the hands plant on the lip during a mantle. If you have (or want) real climb clips, they'd replace the frozen pose.

**Creatures** — `Enemies/Creatures/` (shared base `Creature.cs`: health, poise, stagger, a hit flash that spares glowing eyes, leash home, respawn after 45 s once nobody is near). The counts and ranges below are from the first version; see the update above for the current ones.
- **Sporeling** (12, hostile): a walking mushroom. It aggroes at 9 m with line of sight. It has a slap lunge (0.5 s tell, 14 damage, which can't be interrupted by ordinary hits once committed) and a spore puff (cap swells for 0.75 s, then 11 damage in 2.4 m; any hit cancels the swell). 90 HP.
- **Gloomwing** (5, hostile): a great cave moth. It circles you about 3.4 m up, rears back (the tell), and dives at your chest for 15 damage. Break its stance and it drops to the ground for a moment.
- **Mossback** (4, skittish, the friendly kind): a grazing beast that watches you when you're near. Hit it and it bolts for about 5 s. 220 HP.
- Frogs and gnomes are scenery, as in the old grotto.

**The hunt** — `World/Hunt/HuntDirector.cs`, `HuntMap.cs`, `Enemies/IHuntBoss.cs`, `Enemies/Fairy/FairyBoss.Hunt.cs`
- **Placement**: the Fairy starts resting in a random area, never the camp and never one a hunter stands in. She drifts in slow circles, twirls now and then, and turns to watch you.
- **Engaging**: she engages when you see her within 24 m in her area (line of sight), come within 11 m, or hit her. The first meeting plays her ballet cinematic at her resting spot (checked: the framing works inside the cave). After that she startles and blooms, with no descent.
- **Fleeing**: at **72%** and **42%** health she breaks off. She cries out and rises with her arms flung wide, the fight music and bar stop, and she flies fast through the tunnels to a neighbouring area with no hunter in it, where she settles again. You can still hit her as she goes, and her wounds carry over. After the second flight she fights to the end, and the mask drops as before.
- **If you fall**: you wake at camp. She keeps her wounds and settles where she was.
- **Tuning**: `fleeAt`, `engageRange`, `closeRange` on `HuntDirector`; `huntFlightSpeed` on the Fairy; per-area `fightRadius` and the rest spot in the JSON.

**Fixed along the way**
- `Blast.Floor` could return the top of a cave roof (one mesh collider reports only one hit per ray). Near the moon hole that made the Fairy shoot up to 28 m mid-flight. It now also casts from just above the point; the result can only be lower than before, so other arenas are unchanged.
- The Fairy now glides over big floor steps (terrace edges, the chasm) instead of popping several metres in one frame.
- `PlayerMotor.Jump` clears `LandedThisFrame`, so a launch from a cap isn't braked as a landing on the next frame.
- AutoPilot gained `tp x y z yaw`, `tpnear Name d` (stand next to a creature), `selfhurt N`, `huntregion N` and `huntengage`.

**Verified in play** (autopilot runs, screenshots checked): vine climb and pull-over, ledge grab onto a platform, the 16 m climb, a bounce cap landing on the terrace, Sporeling packs and Gloomwing dives landing (and dying to the club), the Mossback fleeing, both flights through the tunnels (height stayed ≤ 4 m over the floor), the kill, and death → camp with the boss keeping 836 HP. 0 errors / 0 warnings in the console.

**Known limits / open questions**
1. **Co-op**: the hunt runs on the host (the boss is host-run, as before), but **creatures aren't synced** yet, so each player sees their own. Remote players see a climber in the frozen fall pose. Multiplayer hasn't been tested on this map.
2. **Climb animation**: is the IK-on-a-held-pose acceptable, or should we source climb clips? (The pack rule says player animations only come from Kevin Iglesias.)
3. **Faints**: there's no limit (Monster Hunter fails a quest after 3). Want a faint limit?
4. **Should the old `Cave_Fairy` one-room arena be deleted**, or kept as a "quick fight" option?
5. Are two flights (72% / 42%) the right number? Should she also fly off when the fight drags on (MH-style "moves areas on its own")?
6. Next maps: Crocodile, Shark and Druid can follow the same pattern (JSON layout, `IHuntBoss` on the boss, builder). Which one next?
7. Building 9o also rewrites `M_CaveSky.mat` (the moon direction now matches the new map's moon hole) and `CavePostProfile.asset`. Both are shared with the old grotto, so its sky moon moved slightly.

## 43. F3 debug overlay: hitboxes and a debug clock

**F3** toggles it in any stage (it survives a stage reload; closing it resets the clock).
- **Shown**: boss hurtboxes (cyan, the `Hurtbox` colliders), solid boss body colliders (grey), the player's body capsule plus the two points boss tests read (green: a cross at the feet for boxes and rings, a smaller one 0.9 m up for limb/tail capsules), and **while a boss attacks, the exact volume that blow tests** (orange, with the move name). It turns **red with "HIT"** when it lands, and fades out over ~0.5 s so one-frame blows (landings, blasts, stomps) stay readable. Lines are drawn through bodies, at screen resolution above the PSX render.
- **Opacity follows distance**: about 50% at fighting range (12 m), up to 85% up close (3 m), down to 15% far away (45 m+) (`HUD.DistanceAlpha`). Labels stay at least 55% so they remain readable.
- **F4 = pause + report a problem**: the game freezes, the screen is grabbed as it is (hitboxes included), and a panel opens with the shot and a text box. **Enter** saves (Shift+Enter is a new line), **Esc** closes the panel but stays paused, **F4** resumes without saving. A save writes `<stamp>_<scene>.png` + `.txt` (your note, then clock, online state, every player, every spawned boss with move / HP / poise / phase / distance, the live attack volumes and whether they landed, build info) and appends a line to `reports.log`, all in **`BugReports/`** at the project root in the editor (gitignored) or `<persistentDataPath>/BugReports` in a build. The whole report is also written to the Unity log (`[BugReport]` in Player.log / Editor.log). Online, F4 only opens the report (no pause). Code: `Dev/BugReport.cs`, `UI/HUD.Report.cs`.
- **Clock** (only while the overlay is on): **F4** (or Pause) pause + report / resume, **F5** slower, **F6** faster (0.05× to 4×), **F7** back to 1×, **F8** one frame while paused. The panel (top right) shows the state, `timeScale`, each spawned boss's move, HP, poise and phase, and how many attack volumes are live.
- **Covered**: Crocodile (charge / roll / takeoff run-over box, bite, wing sweep, tail slam, propeller spin, hop slam, every bomb blast), Shark (sprint, lunge, bite, tail whip and spin capsules, tail slam, spin leap, erupt, surfacing), Druid (stomp + jumpable shockwave ring, kick leg, grab palms), Fairy (wing gust, swoop, motes and mines, Moonfall columns).
- **Code**: `Dev/HitDebug.cs` (recorder: attacks call `HitDebug.Box / Cylinder / Sphere / Capsule` right before their test; no-op while off), `UI/HUD.Overlay.cs` (Painter2D drawing, panel, keys), debug clock in `Core/TimeDirector.cs` (still the only `timeScale` writer). "Landed" comes from one hook in `PlayerController.TakeHit` (`info.source`). **A new boss attack needs its own `HitDebug` call** next to its hit test to appear.
- **Online**: the clock is disabled (one shared world clock), and attack volumes only show on the host, which runs the bosses.
- Also fixed: `TimeDirector` now captures the base physics step once, so reloading a stage during slow motion no longer keeps a shortened `fixedDeltaTime`.

## 42. PvP: Team Fight, Free for All and Duel, in rounds or first to 10

**Update (same day, your feedback):**
- **Names**: the CO-OP and PVP pages have **YOUR NAME** and **LOBBY NAME** fields. Select a row to type, Enter or leaving the field keeps it, Esc puts the old name back. Both are saved between runs (`eldertree.online.name` / `eldertree.online.lobby`). Left empty, they fall back to your online-services name and to "‹name›'s grove/arena". You can rename yourself in the browser, a party, a lobby, or between matches, and everyone sees it at once. The host can rename a running lobby: players inside see it at once, and the browser shows it on its next refresh. Names are plain text (no `<` `>`), up to 16 characters for a player and 32 for a lobby. Code: `Net/CoopSession.Names.cs`, `Net/CoopMenu.Names.cs`; messages `LobbyName` (7), `Rename` (41), `SetLobbyName` (42).
- **Rounds have no time limit** (as decided).
- **First to N is selectable**: with that goal chosen, the lobby shows **KILLS TO WIN** (5 / 10 / 15 / 20 / 30, default 10). `PvpGoal.FirstTo10` was renamed `FirstToKills` (same wire value 2).
- **No blows on a downed tree (soulslike rule)**: a player who has been knocked off their roots (a Slam-weight blow) can't be struck while lying on the ground, while standing up, or for 0.4 s after they're back on their feet (`Pvp.WakeUpGrace`). The same goes for a fresh spawn. Blows pass through like roll i-frames, so no feedback and no damage. The owner's own machine enforces it (`PlayerController.PvpUntouchable`), and it's shared as an i-frame flag so attackers' swings pass through on their side too. Ordinary flinches are not protected, so trades and follow-ups after a light or heavy hit still work, but the 0.4 s hurt grace still applies after each blow.

 (below CO-OP). It works like CO-OP: host a match, join by code, or pick an open lobby from the list. PvP lobbies and co-op parties are listed separately. Inside the **match lobby**:
- **Match settings** (only the host can change them; everyone else sees them): **Mode** (Team Fight / Free for All / Duel 1 v 1), **Goal** (Best of 3 / Best of 5 / First to 10 kills), **Arena** (Random or any stage). Change a setting with left/right or Select.
- **Team** (Team Fight only): Grove or Thorn. A new player joins the smaller team.
- **Ready**: each non-host player marks themselves ready. **Changing a setting clears everyone's ready mark**, so nobody ends up in a match they didn't agree to.
- **Start Match** (host): opens once everyone else is ready and the line-up is valid (at least 2 players, exactly 2 for a Duel, both teams filled for a Team Fight). Otherwise the row says what's missing.

**In the arena** there are no bosses: the stage is only the battlefield. The host keeps the score; the phases are Waiting (until everyone has loaded) → Countdown ("ROUND N", then 3-2-1; everyone frozen at their start) → Fight → Round over → … → **Results** (VICTORY / "X PREVAILS", plus a kills / deaths / score table) → everyone back to the lobby after 10 s.
- **Rounds (Bo3 / Bo5)**: no respawns. The last tree or team standing takes the round. If you fall, you see YOU DIED and then watch a living player (teammates first). Everyone stands up healed at the next countdown, and teams swap sides each round.
- **First to N kills** (5 / 10 / 15 / 20 / 30): you stand up 3.5 s after falling, at the start point farthest from your enemies, with 2 s of spawn protection. The first player (or team, counting all its kills) to reach the target wins.
- **Kill credit**: the last player who struck you within 10 s gets the kill, so a fall or hazard after a blow still counts.
- **Damage**: player blows are tuned against bosses, so in PvP they deal **80%**, and **no single hit takes more than 40% of a tree's health** (specials and blasts can't one-shot). There's no friendly fire in a Team Fight, and teammates can't be locked on to. Hits on players also charge your special. Masks work as usual.
- **HUD**: the score is at the top centre ("GROVE 2 · 1 THORN" with a pip per player still standing, or one chip per player sorted by score). The round call is in the centre, the kill feed is at the top right, "You felled X" / "Felled by X" appears mid-screen, and "Standing up in N" / "Watching X" / "Protected" at the bottom. Nameplates use team colours. The ally panel shows only teammates.
- **Pause**: the host gets **End Match** (everyone back to the lobby; F2 does the same). Everyone gets **Leave Match**. Boss summons and the yard reset are hidden.

**How it works.** It runs on the co-op session (same FishNet + Relay transport, same `NetStage` avatars):
- `Core/Pvp.cs` is the game-side facade: modes, goals, phases, tuning constants, and the `CanStart` rule shared by the lobby and the server. `Coop.Member` gained `team / ready / kills / deaths / roundWins / alive`.
- `Player/PvpTarget.cs`: in PvP, each remote tree gets a trigger-capsule `Hurtbox` (layer 9), a `Targetable` and an `IDamageable`. Swings, arrows, chakram, orbs, slam waves and explosions therefore find other players exactly the way they find a boss. A landed blow is scaled and goes to the tree's owner (`TakeHit` → `HitPlayer`), and the owner judges it against their own i-frames and guard.
- `Net/CoopSession.Pvp.cs`: the lobby (settings, teams, ready, start) and the match referee on the host's server half. Deaths are reported by the victim (`PvpDied` + last attacker). New messages: `PvpLobby/PvpMatch/PvpKill` (4–6), `PvpSetup/Ready/Team/Start` (16–19), `PvpDied` (40). Sessions carry a `mode` property (String1 index) for the browser filter.
- `Net/PvpStage.cs`: the match on each machine. It handles starting spots (teams line up across the arena; FFA spreads around a ring; every spot is checked against the floor so nobody spawns in the sea), the countdown freeze, death reports, respawns and spectating. The arena is the stage's boss arena centre, with the grace as the axis.
- `Net/CoopMenu.Pvp.cs` (the PvP page is a second `CoopMenu` built with `pvp: true`) + styles in `Resources/CoopMenu.uss`. `UI/HUD.Pvp.cs` + styles at the end of `UI/ElderTreeHUD.uss`.
- Hooks: `BossArena`/`BossEncounter` stay out of PvP. `TakeHit` honours `ProtectedUntil`. The co-op party HUD and pause menu are PvP-aware.

**Tested** with two development builds through Relay (`CoopAutoTest.Pvp.cs`). In each test, both players struck each other through `PvpTarget`, the same path a weapon takes:
- **Duel, Best of 3** on Bleached Atoll: the host won 2–0, kills were credited, both players were revived and placed for round 2, the results screen appeared, and both returned to the lobby.
- **Duel, First to 10**, right after it: the rules change cleared the joiner's ready mark and the joiner re-readied. Respawns worked; the host won 10–5; both returned to the lobby.
- No exceptions in either log. Starts on the dock were about 10 m apart, facing each other.
- **Team Fight** (Drowned Garrison), Best of 3 then First to 10: team wins 2–0, then 10–5 on team kills; the GROVE · THORN score and the team-coloured calls showed correctly.

Command line: `ElderTree.exe -pvpTest host -coopProfile p1 -coopPlayers 2 -coopStage N -pvpMode 0|1|2 -pvpGoal 0|1|2 -coopShots <dir>` and `ElderTree.exe -pvpTest join -coopProfile p2 -coopShots <dir>`.

**Known limits / open questions**
- Other players' projectiles still aren't drawn in flight (inherited from co-op). You see the impact and hear it, but not the arrow, chakram or orb on its way. In PvP this matters more than in co-op: it's the first thing worth adding.
- Hits are judged with the attacker's view of the victim (the victim's i-frames arrive by network), so at high ping a dodge can look late.
- The Druid form's grab and boss-only mechanics don't apply to players.
- Not tested with real hands on a controller yet (the tests strike through code), nor with 3–4 players. Free for All and the 4-player team split are untested.
- Questions: are 80% damage and the 40% per-hit cap right? Should masks be allowed, or should there be a "no masks" rule? (Answered: no round time limit; First to N is selectable; downed players can't be struck.)

## 41. Mask pickups: the right mask, a bigger drop, and nobody leaves without it

**The bug.** Every boss dropped a pickup showing the **Crocodile** mask: `MaskPickup.prefab` had `CrocMask.fbx` baked in. The prefab now has an empty `Model/Mesh` slot and `MaskPickup.Setup` puts the dropped mask's own `MaskData.maskModel` there.

**New masks (Majora's Mask as the reference).** All four are rebuilt on one shared plate, `Tools/Blender/mask_shell.py`: a thick heart/shield-shaped face plate (~0.38 x 0.44 m, was 0.2-0.32 m) that covers the whole face and wraps past the cheeks, painted outside, **bare carved wood inside and around the rim** (`M_MaskWood`: honey-brown grain running up the mask, knife gouges, worn patina), with two side straps. Each keeps its identity on top: croc snout + teeth + osteoderm spikes round the rim; shark snout + toothy grin + gills + dorsal and cheek fins; druid bark with the drooping nose, leaf rim and antler twigs; fairy porcelain with almond eyes, tear marks, ears, fringe, gem and temple wings. ~850-900 tris each. The form scripts (`build_*_form.py`) import the shell; set `TS_ONLY=CrocMask.fbx` (etc.) to export only the mask without rewriting the rest of the set.

**Fit on each body.** The face sockets moved in front of each body's brow / snout so the bigger masks don't clip in the first-pickup cinematic, and the cinematic now honours the socket's scale (it ignored it before): Elder +0.11 m forward / +0.03 up x1.3, Croc +0.34 / +0.04 x1.1 (past the long snout), Shark +0.13 x1.05, Druid +0.09, Fairy +0.015 x0.95. Constants in the builders (`ElderFacePos`, `CrocFacePos`, `SharkFacePos`, `DruidFacePos`, `FairyFacePos` + scales); `Player.prefab` was patched to match.

**The drop** (`MaskPickup`): a column of light in the mask's colour (`MaskData.vortexA`, brightened) strikes down wide and white-hot, the mask drifts down the beam spinning (1.4 s from 7.5 m) and lands in a flash, dust, a camera nudge and the received chime. Then it hovers over a glowing ground ring that sends out a pulse ring every 1.8 s, with the slim beam rising from just above it (it fades in ~0.45 m over the mask's centre and never crosses the mask, `beamGap`; 14 m, visible across the arena) and motes in its colour. Its point light sits 0.8 m above the mask: inside the bigger plate it burned the mask white. Materials `M_FX_MaskBeam` / `M_FX_MaskRing`, tinted per mask by property block.

**HUD marker** (`HUD.MaskMarks.cs`, styles `.maskmark*`): over each waiting mask, its name, the distance and an arrowhead in its colour bobbing down at it. Off screen or behind you it clings to the screen edge (just the distance and the arrow, turned toward it). The last 5 s it counts down ("COMES TO YOU IN 3"), then "COMING TO YOU".

**Nobody leaves without their mask.** 15 s after it lands (`MaskPickup.autoCollectAfter`) the mask flies to its player: a climb, then an accelerating curve into the chest; if the player is mid-swing or rolling it circles their head until they're free, then the normal pickup / cinematic runs. Until then:
- Solo and co-op: F2 and the pause menu's Level Select / Return to Vote are refused with "CLAIM THE MASK" while a mask is waiting or its cinematic plays (`BossArena.ReturnHeld`). `BossArena.AfterVictory` no longer gives up after 90 s (the mask always comes).
- Co-op: after the win no one can send the party back by hand ("THE PARTY IS STILL CLAIMING THEIR MASKS"); the party returns to the vote only when every player's `StageDone` is in. The host's server also refuses `BackToVote` while some players are done and others aren't. The server's existing 120 s fallback (from the first `StageDone`) is kept as a safety net for a hung client; with the 15 s auto-collect it should never be reached.

**Menu vistas** (main menu and level select backgrounds, `Elder Tree/9k`): re-shot at the same angles at **1920x1080**, with no player in them and no filters (no PSX low-res, dither or vertex snap, no film grain / vignette), antialiased and bilinear. Each stage's own lighting, fog, bloom and colour grade stay. The menus still lay their dark UI grade over them for legibility (`.mm-vista` / `.ls-vista` tint in the USS).

**Drowned Garrison vista** re-shot from inside the garrison: the watch tower framed by the white moon, lit tents and sandbags below (`Vista` "crocodile": pos (-6, 2.6, 4) looking at (0, 8.5, 30), fov 58).

**Player freeze fix (2026-11-28).** Report: the tree stopped responding after a hit, with stamina drained. Two states take the body away *and* pause stamina regeneration, which matches the report: being **held** (Druid grab) and a **knockdown**. Neither had an exit of its own:
- The Druid reached the tree in its fist through its current aggro target. In co-op the hunt may switch once it is 8 s overdue, even mid-move, and then the squeezes, the throw and the drop went to the other player while yours stayed held for good. It now keeps the tree it caught (`DruidBoss.heldTree`) for the whole hold.
- Safety nets on the player: a hold that no hand has posed for 1 s drops the tree (`PlayerController.Grab`, `HeldOrphanTime`). A flinch or knockdown still airborne 1.5 s past its time hands over to the normal Air state, which lands and takes input again (`UpdateHitReaction`).
- Checked: 90 hits (light / heavy / slam at drained stamina) across the swamp arena; a 2.5-min automated Alligator-vs-Crocodile fight with 24 hits taken, several while exhausted; a real Druid grab-squeeze-throw; an orphaned hold (drops after 1 s); an airborne flinch. No freeze reproduced *before* the fix in solo, so if it happens again, note the boss, the form and what the tree was doing.

**Rebuild:** `Elder Tree/8e. Mask Models + Pickup` (also in BuildAll after the four mask sets) builds the wood, remaps it onto the four mask FBXs, re-renders the four mask icons and rebuilds the pickup prefab.

**Tested** in the training yard in Play mode: Fairy Mask drop (beam, fall, landing, ring, marker, countdown), left alone it flew to the Elder Tree at 15 s and the cinematic played with the new mask; Druid Mask walked into normally (cinematic on the Fairy body); off-screen marker at the edge; F2 refused while unclaimed. **Not re-run:** the two-build co-op test (`CoopAutoTest`) with the new hold.

**Open questions**
- 15 s before the mask flies to you: right? (`autoCollectAfter` on the prefab.)
- The croc body's mask now floats ~0.34 m in front of its eyes to clear the snout; the alternative is a mask pushed up onto the brow.
- Should the beam stay this tall, or shorten once you're close?

## 40. Online co-op (up to 4 players): FishNet over Unity Relay

**What you get.** Main menu → **CO-OP**: host a party, join by code, or pick an open party from the list. In the party room the host presses **Begin the Vote**; everyone lands on the vote screen (every stage + Random + Leave). The first vote starts a **15 s** countdown; everyone voting the same thing goes at once (all Random → a random boss stage); at zero the most-voted option wins, ties and Random are drawn. A travel card plays and everyone loads in together. After a victory each player collects their own mask; once everyone is done the party returns to the vote.

**Saves and masks** stay per player (each machine's own PlayerPrefs). A felled boss drops its mask for every player who doesn't own it yet; pickups and the mask cinematic are local only.

**Bosses in co-op** (`BossBase`):
- **+70% health per extra player** and **+16% aggression per extra player** (rests between moves divided by `Aggression`). Tunables: `Coop.HealthPerExtraPlayer` / `AggressionPerExtraPlayer`.
- **Aggro**: the boss hunts one player (`BossBase.Aggro`; each boss's `Player` now reads it) and switches every 7–13 s (`aggroHold`), only between moves ("-", Stalk, Drift, Grounded; or 8 s overdue). The pick is weighted by recent damage dealt, distance, and against repeating the current quarry. HUD shows "‹Boss› hunts ‹name›" / "hunts you" under the boss bar.
- **Bystanders get hit**: every melee check runs per player through `BossBase.HitEach` (21 call sites converted); blasts, motes, light columns and walkers hit any tree.

**Death**: a fallen player sees YOU DIED then spectates the nearest living ally. A **wipe** (everyone down) fades everyone back to the grace and the boss returns for a rematch. A victory revives the fallen for the spoils. In co-op the pause menu doesn't freeze time, there's no slow-mo, intro cinematics are skipped, and the title card dismisses itself.

**Architecture** (`Assets/ElderTree/Scripts/Net`, asmdef `ElderTree.Net`; the game assembly only knows the `Coop` facade in `Core/Coop.cs`):
- `RelayTransport`: FishNet transport on Unity Transport 2.7 + Relay (DTLS); the host's own client is a loopback. `CoopNetworkHandler` plugs it into Multiplayer Services 2.5 sessions. Note: a client's Relay data arrives in `NetworkConfiguration.RelayServerData`, not `RelayClientData`.
- `CoopSession`: sign-in (anonymous; per-editor profile, `-coopProfile` for builds), create/join/browse/leave, and FishNet **broadcasts** (one `CoopPacket`, no NetworkObjects or networked scenes). Its server half (host) keeps roster/phase/votes and only routes gameplay messages. `Resources/CoopNetworkManager.prefab` is the FishNet setup.
- `NetStage` (created per stage): your tree's transform/state/bones at 20 Hz; others' trees are stripped clones of yours in "remote" mode (`PlayerController.Remote.cs`). The host runs bosses; clients get a **mirror** (`BossBase.BeginMirror`, stats from the host) posed by `PoseStream`. Boss hazards (croc bombs/walkers, fairy motes/pillars) are mirrored as ghosts under the same pool root. Hits: client → host for bosses/walkers, host → owner for players (the owner judges i-frames/guard). FX and positional SFX are echoed (`Coop.LocalOnly()` keeps things local).
- `PoseStream`: generic hierarchy sync by path hash (local pose + active/renderer/particles/light/collider/audio), delta + 1.1 s refresh, chunked under the 1100-byte MTU.
- `CoopMenu` + `Resources/CoopMenu.uss`: the CO-OP page (browser, party room, vote). `HUD.Coop.cs`: ally health, nameplates, the hunt line.

**Tested** with two development builds on one PC through Relay (`CoopAutoTest`, below): join, vote, load, the joiner's blows lowering the host's boss, boss hits reaching the joiner, aggro switching, per-player mask drops and pickup, back to the vote, a second round, a wipe + rematch, and masks/forms seen on the other side. Bosses covered: Crocodile, Shark, Druid, Fairy. No network warnings in the logs.

**Test it on one PC**: build, then run two copies:
`ElderTree.exe -coopTest host -coopProfile p1 -coopPlayers 2 -coopStage 1 -coopShots <dir>` and `ElderTree.exe -coopTest join -coopProfile p2 -coopStage 1 -coopShots <dir>` (add `-coopWipe` to test a wipe; `-coopUdp` skips DTLS). Two copies on one PC share PlayerPrefs, so "own save" only really shows on separate machines.

**Known limits / open questions**
- **Restart the Unity Editor once**: Burst was installed with Multiplayer Services while the editor was open, so in this editor session Unity Transport can't compile its Burst function pointers and hosting fails in Play mode. Builds are fine.
- Not synced: other players' projectiles in flight (arrows, chakram, orbs, moon: their impacts and sounds are), weapon trails/slash arcs, hit-flash emission, cut vines/breakables (local per player), training dummies (local).
- Hits on players are judged with the host's view of them, so a dodge can feel slightly late at high ping. The Druid can't carry a remote player; its grab lands as a crushing blow.
- Lobby closes while the party is in a stage; joining is allowed in the party room and during the vote. No host migration: the host leaving ends the party.
- Questions: are +70% health / +16% aggression right? Should the dead respawn mid-fight (e.g. after 30 s) instead of spectating? Should the vote also offer training-yard "warm up"?

## 39. The Shark's intro cinematic: in from the open sea, two breaches, onto the dock

Same system as the other three: it plays once per save, the first time you reach `Beach_Shark`. Skip and replay work the same way (see the Fairy's section). All four bosses now have one.

**The scene (~18 s, `Enemies/Shark/SharkBoss.Intro.cs`), your brief: it comes from the ocean making waves with its fin showing, jumps twice, then reaches the dock:**
1. **Out at sea.** A wide shot from above your left shoulder, over the south rail. The sea is calm and a low drone comes in. Then the camera pushes in to a telephoto: ~100 m out, a fin breaks the surface with a ring of foam, and the shark's shape shows just under the water.
2. **The fin.** A low camera rides beside it on the sun side, with the atoll behind. You see the dorsal fin and the tip of the tail cutting the water, spray off the fin's leading edge, and a foam wake spreading into a V behind it. The water's own contact foam rims the fin.
3. **First breach.** The fin slips under, then it bursts out side-on to the dock, about 3.4 m clear of the water, with half a twist. It crashes back in. Each breach has spray where it leaves the water, water streaming off its tail, a bigger splash and a foam ring where its nose goes in, then a smaller slap when the tail goes in.
4. **Second breach.** It curves round toward a camera on the water, slips under again, and does a **spinning leap** (two turns, jaws open, ~5 m up) that flies right past the lens. There's a beat of slow motion at the top (0.35× for 0.55 s) and a deep whoosh as it passes. The cinematic's music starts here.
5. **The dock.** Over your shoulder: the fin charges in east of the short pier, a reverse whoosh builds, and it bursts out of the water, over the south-east rail, jaws open, and crashes onto the planks ~8.5 m to your right in splinters and sea water.
6. **The roar.** It skids, whips round to face you, rears up and roars. The name card shows: **SHARK: Tide Reaver of the Bleached Atoll** (in pale sea-green). The fight starts from there.

**Fixed along the way: on the Bleached Atoll the Shark fought *under* the planks.** It measured its floor with `Blast.Floor`, which returns the lowest surface: under the dock that's the seabed (−2.44), so only its fins poked through the deck. It now uses the first surface down at the arena's centre (`SharkBoss.ArenaFloorY`, via `Blast.Ground`), so it swims above the deck. In the training yard it should be unchanged, since nothing stands on the arena's centre there, but I didn't re-run the yard.

**The sea lane (`Enemies/Shark/SharkSeaLane.cs`, in the scene under `--- Actors ---/SharkSeaLane`).** It's the route, and nothing in it is visible:
- `Rise`: where the fin breaks the surface. It sits straight out from your spawn, between the two piers, so the opening shot sees past the pilings.
- `Breach1` and `Breach2`: where each leap leaves the water, with +Z the leap's direction. `breach*Length` / `breach*Apex` / `breach2Spins` shape them.
- `Launch` and `Land`: the leap onto the dock (`launchApex`).
- `cruiseSpeed`, `chargeSpeed`, and `finShow` (how much fin shows, 0.85 m).

Gizmos draw the swim curves (blue), the leaps (orange) and the landing footprint. Move the markers to re-plan the route. Positions are at the top of `ElderTreeBuilder.SharkIntro.cs`.

**New pieces:**
- **`World/OceanSurface`:** the sea's height on the CPU. It uses the same four Gerstner swells as `Ocean.shader`, read from `M_Ocean`, so the fin, the camera and the foam ride the swell you see. Anything else that floats could use it.
- **`FX/SeaFoam`:** foam drawn on the swell. Wakes spread into a V and fade, and rings spread from splashes. It's one world-space mesh rebuilt each frame, created on first use.
  - Texture: `T_FX_SeaFoam`, a cutout lace band.
  - Material: `M_FX_SeaFoam`.
- **`SharkBoss`:** now partial. It gains `Mode.Cinematic`, and it can't be hit while that's on.

**Builder:**
- `Elder Tree/7b2` patches the prefab's sounds and foam material, plus the beach scene's sea lane.
- `7b` (the Shark prefab) and `9f` (the beach scene) include it.

**Sound (Gamemaster, none of it heard by ear):**
- Approach: `cinematic_LowDrone1` (it swells, then dies away over ~9 s). The stage music fades out first.
- Music from the second breach: `music_cinematic_reveal`. I picked it from its loudness curve: it builds for ~7 s and peaks on the landing.
- Into the dock leap: `cinematic_buildup_reverse_whoosh_01` (it peaks at its end, timed to the landing).
- Past the camera: `cinematic_deep_bass_pass_whoosh_04`.
- Name card: `cinematic_deep_low_whoosh_impact_03`.
- The splashes, slaps, crash, snap and roar reuse existing cues (`WaterSplash`, `Slam`, `JawSnap`, `SharkRoar`, `Skid`, `WhooshHeavy`).

**Verified (play mode, Beach_Shark, five runs with frames at every beat):**
- **The full sequence runs, with 0 errors and 0 warnings.** The fight starts on the planks and its first moves follow (Bite, Spin, Leap).
- **Clearance:** a per-frame overlap check along its whole path finds nothing in its way except the arena's invisible ring walls. On the first run, before the floor fix, the dock leap clipped a barrel and a crate.
- **Skip** (pressed during the fin shot): it cuts to the fight with the Shark on the planks, facing you.
- **Second visit:** no cinematic. Its usual entrance (fin, erupt, belly flop, roar) plays on top of the deck.
- **Shots:** `Docs/Screenshots/77`–`81`.

**Not verified / your call:**
- **By ear:** none of the sounds above.
- **The wake:** it's a lacy foam band, readable from the low camera but faint in the far telephoto. Tune it with the threshold in `BuildSeaFoamArt`, or `StartWake` / `BeginTrail` (width, spread, life).
- **The shape under the water:** close to the surface, its body shows pale through the shallow-alpha water. I kept that ("a shape under the surface"). Lower `finShow` to sink it.
- **Landing spot:** it lands ~8.5 m from your spawn, so the fight starts close. If you'd rather it land further off, move `Land` and re-run `7b2`. Keep it clear of the holes at (6, −14) and (5, −2).
- **The slow motion** at the top of the spinner uses `TimeDirector.SlowMo`, so it affects everything, including the sounds' timing.
- **In the fight:** a spin leap knocked the AutoPilot's idle player into the hole at (−10, −6) a few seconds in. That's the existing hole mechanic. It's more likely now that the Shark fights on top of the deck.

## 38. The Crocodile's intro cinematic: an aircraft's departure

Same system as the Fairy's and the Druid's: it plays once per save, the first time you reach `Swamp_Crocodile`. Skip and replay work the same way (see the Fairy's section).

**The scene (~26 s, `Enemies/Crocodile/CrocodileBoss.Intro.cs`), paced like a plane's departure:**
1. **Asleep.** From beside you: the bomber is parked on the west side of the garrison, nose sagging into the mud, prop still, snoring. Each breath puffs from its nostrils, and the camera pushes in.
2. **Wake.** Close on the head: a snort, a huge yawn that shows every tooth, the jaws snap shut, and it shakes the sleep off.
3. **Engine start.** From up behind the tail: the prop is cranked twice. Each time it lurches round, coughs smoke and runs down. The third time it catches with a bang and a gout of smoke, the engine drone comes in, and the body shudders. Then it runs the engine up, blowing dust (or spray over the pools) back off the ground.
4. **Taxi.** It rolls out in a right turn onto the runway along the north side, bumping over the ground and kicking up dust or spray at the wheels. The garrison's two **searchlights swing onto it** and stay on it until the fight starts.
5. **Run-up against the brakes.** From down the runway, telephoto: prop screaming, nose dipped, jaws open, a storm of dust behind.
6. **Takeoff run.** Brakes off: it charges the camera, rotates nose-up and lifts off, then banks hard right past the camera with a deep pass whoosh.
7. **High chase.** A camera above and behind follows its climbing spiral over the lit garrison. The name card shows: **CROCODILE: Bomber Ace of the Drowned Garrison** (in brass).
8. **The dive.** From where you stand: it comes round the far side, **crosses the moon**, and roars low over your head. The fight starts with it already in the air on its usual orbit.

**Its eyes are open now (your feedback).** The glowing eyeballs used to sit buried inside the hide bumps on its head, so it always read as eyes-shut. `Tools/Blender/build_crocodile.py` now builds each eye:
- out in front of its bump, looking forward and out, with a heavy hide lid hooding the top third (a glare, not a cartoon stare);
- with a near-black vertical slit pupil (`M_BombIron`).

`Crocodile.fbx` was re-exported. Only `Bomber_Head` changed (476 → 856 tris). The prefab picked it up by itself, with its materials remapped by name, so there was no rebuild. The boss-select portrait still shows the old eyes until `Elder Tree/9c` re-renders it.

**The airstrip (`Enemies/Crocodile/CrocodileAirstrip.cs`, in the scene under `--- Actors ---/CrocodileAirstrip`).** It's the flight plan, and nothing in it is visible:
- `Park`: where it sleeps, nose along +Z.
- `LineUp`: where the takeoff run starts, +Z down the runway.
- `rollDistance` (9 m) and `liftOffSpeed` (14 m/s): the takeoff run.
- `firstTurnRadius` (8.5 m): its first turn after lift-off. Over one lap the turn widens and its centre drifts onto the arena's, so the spiral ends on the fight's orbit (12.5 m).
- `climbAltitude` (22 m) and `passAltitude` (8 m): the top of the climb and the height of the pass over you.
- `turnRight`.

Gizmos show the parked plane, the runway and the first turn. Move the markers to re-plan it.

**Builder:**
- `Elder Tree/7a` patches the prefab's sounds and the swamp scene's airstrip.
- `7` (the Crocodile prefab) and `9b` (the swamp scene) include it.
- Layout constants are at the top of `ElderTreeBuilder.CrocodileIntro.cs`.
- **Torches moved:** the arena's torches stood in every route the plane could taxi. The builder moves any torch in the plane's ground footprint, with its light, to the nearest clear spot (dry ground, inside the ring, away from the other torches and your start). This time it moved `Torch3` (3.8 m north), `Torch4` (1.5 m) and `Torch5` (7.5 m, toward the middle). Everything else in the scene is unchanged.

**Code changes:**
- **Crocodile boss:**
  - `CrocodileBoss` is now partial and gains `Mode.Cinematic`. It can't be hit while that's on.
  - The engine drone has a level multiplier, so it stays silent while it sleeps.
  - On the ground the cinematic uses the boss's own pose and attitude code (`Pose`, `ApplyAttitude`). The climb and dive are a scripted spiral that hands its speed and heading straight to the fight's `Steer`.
- **Searchlights:** `Searchlight.Spot` is a static override that makes every searchlight hunt a transform.
- **Cinematic fill light and shake:** a soft moonlit fill light (no fog scatter) and the cinematic's own camera shake, as on the Druid.
- **Camera spots:** cameras are nudged at least 4 m from torches and lanterns. Up close, their fog halo washed whole frames out.

**Sound (Gamemaster, none of it heard by ear):**
- Music: `music_epic_fallen_empire`. I picked it from its loudness curve: it stays low for ~24 s, then swells, which lands on the climb and the name card.
- Snore: `cat_purr_deep_01` at half pitch.
- Takeoff and overhead passes: `cinematic_deep_bass_pass_whoosh_02`.
- Under the name card: `cinematic_deep_boom_impact_01`.
- The coughs, catch, clunks, yawn and roars reuse existing cues (`BombPop`, `Knock`, `Slam`, `CrocRoar`, `JawSnap`, `Skid`).

**Verified (play mode, Swamp_Crocodile, five runs with frames at every beat):**
- **The full sequence runs, with 0 errors and 0 warnings.** The fight starts with it flying and its first moves follow (Carpet, Strike).
- **Clearance:** a per-frame overlap check along the whole path finds nothing in the plane's way. The only contacts left come from my deliberately oversized test boxes, 1–2 m off a torch and the east floodlight at lift-off.
- **Skip:** an early test run skipped during the engine start. It cut to the fight with it in the air.
- **Shots:** `Docs/Screenshots/73`–`76`.

**Not verified / your call:**
- **By ear:** none of the sounds above.
- **Second visit:** not re-run. Its entrance (`Intro()`) is untouched.
- **Engine-start frames:** seen from up behind the tail, the box-cell wing fills a lot of the frame. The prop and smoke read, but small.
- **The torch moves:** if you'd rather keep the old torch spots, move `Park` / `LineUp` instead and re-run `7a`.

## 37. The Druid's intro cinematic: out of the forest, through the trees, and a roar

Same system as the Fairy's: it plays once per save, the first time you reach `Forest_Druid`. The skip and replay controls are the same as hers (see below).

**The scene (~22 s, `Enemies/Druid/DruidBoss.Intro.cs`):**
1. **Something in the trees.** You see it from beside you, past the stones on the shaded north-west side, left of the great kapok:
   - leaves start raining from the canopy;
   - the trees there shiver, with low rumbles and a far footfall;
   - the camera pushes in, and two green eyes open in the shade.
2. **Hands on two trees.** It steps out of the brush and lays a hand on a tree either side of it.
3. **The shove.** It pushes both trees aside. They lean about 30° away from its path, creak, thrash leaves, then spring back to about 24°.
4. It steps through between them, shedding leaves, to a third, bigger tree at the edge of the clearing.
5. **The rip:**
   - it grips that tree with one fist low and one high;
   - it wrenches it off its stump (crack, splinters, dust);
   - it tears it in two (a second crack and a burst of leaves);
   - it flings the halves into the undergrowth either side, where they crash down.
6. **The stride.** It walks into the clearing toward you, its steps shaking the camera.
7. **The roar.** It plants its roots, rears up and roars, arms up, shedding leaves. The name card shows: **DRUID: Walking Grove of the Verdant Cathedral** (in leaf green). Then the fight starts from there.

**The lair (`Enemies/Druid/DruidLair.cs`, in the scene under `--- Actors ---/DruidLair`).** It holds:
- the hiding spot and the entry point;
- the two trees it shoves (whole `MidTree_A` / `MidTree_C`, movable, no colliders);
- the tree it tears: `MidTree_B` at 1.35×, pre-cut into a stump, a middle and a crown, with a splintered cap at each break (`Art/Models/Forest/DruidRipTree_*.asset`);
- where the halves land (the builder picks the clearest spots on each side, outside the fight ring);
- a falling-leaf emitter.

On later visits it starts as the Druid left it: trees leaning, a stump, the halves lying in the brush.

**Builder:**
- `Elder Tree/7c2` patches the prefab's sounds and the forest scene's lair.
- `9h` (the forest scene) and `7c` (the Druid prefab) include it.
- The lair clears a lane through the undergrowth from the hiding spot to the stones. The brush right round the hiding spot and the big emergents behind it stay, so it still looks hidden.
- Tuning: `DruidLairAngle` (124°) and the radii are at the top of `ElderTreeBuilder.DruidIntro.cs`. `pushAngle` / `settleAngle` are on the lair. `introEpithet`, `introNameColor`, `introMusicVolume` and `introRoar*` are on the prefab.

**Code changes:**
- **Druid boss:**
  - `DruidBoss` is now partial and gains `Mode.Cinematic`.
  - While it's out in the forest (`freeRoam`), it ignores the arena limit and stands on the forest floor.
  - The torn halves ride in its fists, turned by the choreography rather than by its wrists.
  - A soft fill light follows it during the cinematic only, or the shade leaves it a silhouette.
  - The cinematic camera has its own shake.
- **HUD:** `HUD.ShowBossIntro` takes an optional colour.

**Sound (Gamemaster, none of it heard by ear):**
- Music: `music_cinematic_darkness_falls`.
- Under the name card: `cinematic_deep_low_whoosh_impact_04`.
- Roar: `bear_roar_03` at 0.55 pitch, under its usual wood groan and rumble.
- The cracks, creaks, rustles and crashes reuse the existing cues (`RootSnap`, `WoodGroan`, `VineRustle`, `Slam`, `DeepRumble`).

**Verified (play mode, Forest_Druid, AutoPilot shots synced to each beat):**
- **The full sequence runs, with 0 errors and 0 warnings:**
  - the eyes open;
  - both trees are shoved and settle leaning;
  - the third tree is lifted off its stump, torn in two, and the halves land outside the ring;
  - it walks in and roars, the name card shows, and the fight starts.
- **Skip:** it stands at the entry, the lair is torn open, and the fight starts.
- **Second visit:** no cinematic, the usual uproot-and-roar entrance, and the lair stays torn open.

**Not verified / your call:**
- **Framing:** the forest is dense. Fern fronds still drift through the edge of a few shots. The rip reads best from the front of the tree but is still busy; the halves are dark bark against dark foliage.
- **Roar sound:** the bear roar layer may sound too "animal". If so, drop `introRoarClip`, and the groan and rumble remain.
- **First shot:** it is hazy, because the clearing's god-ray haze sits between you and the lair. Only the eyes and the face read.
- **Rebuild churn:** `9h` rebuilt the forest scene from scratch, which re-serialises `Forest_Druid.unity` and `ForestPostProfile.asset`. The diff is huge but the content is the same, apart from the lair and the cleared lane.

## 36. Boss intro cinematics (first meeting only), starting with the Fairy's ballet

**When it plays:** the first time you reach a boss's stage, after the title card. It plays **once per save** (`Progress.IntroSeen`, PlayerPrefs key `ElderTree.Bosses.IntroSeen`) and is marked as seen as soon as it starts. Retries after a death and later visits skip it and the boss makes its usual entrance. Summoning from the pause / F1 menu never plays it. **Skip:** A / Enter or B / Esc after 1.2 s (a quick dip to black). **Replay:** F1 → World → "Boss intro cinematics → Forget", or the AutoPilot command `forgetintros`, then reload the stage.

**System (reusable for the other bosses):**
- `Enemies/BossCinematic.cs` is the director. It takes the camera from Cinemachine, letterboxes the HUD, freezes the player (invulnerable, turned to watch) and handles the skip. `Shot(pos, lookAt, fov, roll)` moves the camera.
- `BossBase` hooks: `HasIntroCinematic`, `IntroCinematic(director)`, `SkipIntroCinematic()`, `BeginFightAfterIntro()`.
- `BossArena` plays it, then calls `BossEncounter.Spawn(boss, afterIntro: true)`.
- `AudioManager.PlayCinematicMusic` / `PlayClip2D` play a cutscene's own track and stings.
- `HUD.ShowBossIntro(name, epithet)` shows the name card.

**The Fairy's ballet** (`Enemies/Fairy/FairyBoss.Intro.cs`, ~24 s). **There are no ballet clips in the project.** The pack's 18 female dance loops and 7 pose holds are club/pop steps, none of them spin, and she is a procedural rigid rig anyway. So the ballet is choreographed on her own rig, which gained leg turnout, upper-arm roll (rounded arms), head tilt and spotting, and toes kept on the floor for pointe work:
1. She drifts down the grotto's moonbeam (shot over the player's shoulder).
2. On her toes: port de bras (bras bas → first → fifth en haut → second) while the wings open.
3. Arabesque, turned slowly on one pointe until her back and wings face you.
4. A turn back through passé, then a développé to the side.
5. Preparation in fourth, a double pirouette spotting you, then a long accelerating spin (5 turns, arms pulled up) that lifts her off the floor in a spiral of dust.
6. She stops dead facing you, arms and wings open, and **a pale moon fades in on her back** (`T_FX_MoonDisc` / `M_FX_FairyIntroMoon`, additive, with a rim light). Then the name card: **FAIRY: Moon Dancer of the Starlit Grotto**.
7. The fight starts. She eases into her hover and the moon fades away.

**Pack dance steps woven in (your pick: HumanF@Dance05, 09, 12, 17).** She has no skeleton, so `FairyBoss.Dance.cs` keeps a **hidden copy of the pack's female model** (`HumanF_Model.fbx`). It plays the clip through a manual PlayableGraph, and every frame each of her parts takes the direction of its bone (bone axis plus a side vector), blended over the procedural pose with a cross-fade:
- **Matched by direction,** so her arms-down rest and the pack's T-pose line up.
- **Feet stay pointed:** they follow the shins, and the toe contact turns the clip's knee bends into dips. The hips' sideways sway carries over.
- **Where each clip plays:**
  - Dance09: the landing sway.
  - Dance05: after the port de bras.
  - Dance17, then Dance12: the build-up into the pirouettes.
- **Length:** about 33 s in total (each step is 2.2–2.6 s).
- **Reuse:** `StartDance(i)` / `StopDance()` / `danceClips` work for any humanoid clip.

Music: `music_harp_peaceful_loop` (the cutscene's own track). Moon sting: `cinematic_deep_low_whoosh_impact_02`. Builder: `Elder Tree/7d2` patches the prefab (also part of 7d). Tuning lives on the prefab: `introEpithet`, `introMoonColor`, `introMoonSize`, `introMusicVolume`.

**Verified (play mode, Cave_Fairy):**
- The full sequence runs, with 0 errors and 0 warnings.
- The poses read: arabesque, passé, développé, pirouettes.
- The moon and the name card show, and the fight starts after the cinematic.
- A second meeting skips the cinematic.

**Not verified / your call:**
- **Framing:** widened after the first pass cropped her head, and checked again with the dance steps in: full body in every shot, and a softer moon.
- **Not heard by ear:** the harp track and the sting.
- **Accidental skips:** skip shares A with dismissing the title card. If you skip by accident, raise `BossCinematic.skipAfter` (MaskCinematic uses 2.5 s).

## 35. The Fairy's arena: "Starlit Grotto"

Based on your three reference paintings (the tall tiered mushrooms under a starry sky, the mushroom houses with lit windows, the spotted caps along a glowing path). The **Fairy** now has her own stage: `Scenes/Cave_Fairy.unity`, built by `Elder Tree/9j` (art: `9i`, props: `Tools/Blender/build_cave.py`). The boss select sends her there instead of the training yard, owning the Fairy Mask now counts as having felled her (`maskId = "fairy"`), and her portrait was re-shot in the grotto.

**Layout.** A great cavern about 62 m across. The fight ring is 20.2 m, the same as the other arenas.
- **Fairy ring:** 96 small glowing mushrooms run right round the edge of the fight, just inside the invisible wall, so you can see where the edge is.
- **Mushrooms (blue and violet, as you asked):**
  - 6 giants (an 11 m umbrella like reference 1, and a pagoda of stacked caps).
  - 12 tall, 34 medium, 90 clusters and 64 bracket fungi climbing the walls.
  - Every cap has pale spots and glowing gills underneath. Half the instances swap blue and violet, so the two colours mix everywhere.
- **Gnome houses:** two fat mushroom houses (reference 2), each with a round-topped door, two warm windows, a lantern on a post and a stone chimney.
- **Stone:**
  - 80 stalactites from the roof. Over the fight they're kept above 13.5 m so the Fairy has air.
  - 22 stalagmites, 4 floor-to-roof columns and 20 mossy boulders.
- **Plants:** 320 clumps of glowing flowers (bluebells, five-petalled star blossoms, bell spikes), many of them round the puddles. There are also the forest's ferns and tufts, re-tinted blue-teal.

**The ceiling of stars** (`Art/Shaders/CaveStars.shader`): an additive layer drawn over the rock dome.
- **Stars:** two layers of twinkling points (a few big glow-worm stars and many faint pinpricks) gather in a band like a milky way. A faint violet nebula drifts behind them, and the stars fade out down the walls.
- **Glow threads:** 150 clusters of glow-worm threads hang from the roof, silk lines beaded with blue light, so the stars have depth from below.
- **Moon-hole:** one hole in the roof leads up a short rock chimney to a real night sky with the moon. A shaft of moonlight comes through the violet haze onto the middle of the fight, with dust turning in it. The roof casts two-sided shadows, so the moon lights only the beam.

**Reflective puddles** (`FX/PlanarReflection.cs` + `Art/Shaders/Puddle.shader`).
- **The mirror:** 20 still puddles (11 in the fight, 9 among the mushrooms) are true mirrors. Once a frame a hidden camera renders the cave from under the water into a low-res, point-filtered texture, so the glowing caps, the stars and the Fairy all reflect.
- **The water:** drip rings start up at random spots and spread. The floor dips under each puddle, and the rim fades into it.
- **One water level:** all the puddles share one height, so a single mirror serves them all.

**Brighter pass (your feedback: purple too strong, cavern too dark, player hard to see).** The design is unchanged; only the light and grade moved:
- **Ambient light:** about 1.5x brighter and greyer-lavender instead of deep violet (sky 0.52/0.46/0.66, sides 0.46/0.40/0.58, below 0.34/0.28/0.44). The rock, the floor and the player all pick it up.
- **Grade:**
  - Exposure 0.85 → 1.2, contrast 16 → 10, saturation 4 → 0.
  - Colour filter close to neutral, split toning softened to near-grey, magenta tint 22 → 8, a slight lift in the shadows.
  - Lighter vignette, and the bloom is nearly white instead of lavender.
- **Haze:** a little thinner and paler (density 0.011 → 0.009), and the Unity fog is a soft grey-violet instead of near-black purple.
- **The player reads now:** a soft lavender fill light rides on the main camera (`ViewFill`, 6 intensity, 9 m range), so the Elder Tree's bark shows instead of a black cut-out. It also lights whatever is just in front of you, so the Fairy is easier to read too.
- **Also updated:** the Fairy's portrait (re-shot in the brighter grotto) and new shots `Docs/Screenshots/71`–`72`. Shots `61`–`70` show the first, darker pass.

**Purple post-processing** (`Settings/CavePostProfile.asset`).
- **Grade:** violet colour filter, split toning (violet shadows, lavender highlights), magenta white-balance tint, and a lavender bloom off every glow.
- **Haze and mist:** violet volumetric haze and a low violet mist (GroundFog, play mode only).

**Light.** The only light comes from things in the cave:
- **Mushrooms:** a breathing light under every big cap (`FX/GlowPulse.cs`). Lit shelf fungi wash patches of the walls.
- **Warm glows:** amber from the house windows and lanterns.
- **The moon,** through the hole.
- **Fill:** soft bounce lights (moonbeam off the floor, glow on the walls and up into the roof) so the rock reads as a cave around the fight.

**Life.**
- **13 gnomes** (`World/Gnome.cs`; three models in `build_cave.py`: a lantern carrier, a miner with a pick over his shoulder, a sitter with a glowing pipe).
  - Their heads follow you, or the boss when she's nearer.
  - Standing ones waddle about near home and scurry away when you or the boss come within ~3.6 m.
  - Sitters on the ring's edge watch the fight and duck and shiver instead.
  - Each has its own hat and coat colour, and a soft fill light walks with each one, so they read away from the lit spots.
- **16 frogs** by the puddles: the forest's frogs and `Frog.cs`, with a new violet skin with glowing cyan spots, plus the blue dart frogs.
- **Spores:** blue and violet spores rise slowly all over the cave.
- **Ambience:** the Gamemaster `cave_ambience_loop_02`, at the wind's level (`SoundPicks.CaveAmbience`).

**Assets.**
- **Props:** `build_cave.py -- <abs Art/Models/Cave>` exports 36 PSX props (12–1,048 tris): giant, tall, medium, twin and cluster mushrooms, shelf fungi, two houses, stalactites, stalagmites, a column, boulders, four flower clumps, two glow-thread clusters and three gnomes.
- **Cave shell:** the floor, the dome with its hole and the puddle discs are built as meshes in Unity (`CaveGround/CaveShell/CavePuddles.asset`).
- **Textures:** new 15-bit dithered textures for the cave rock, moss, floor, floor moss and mud; the mushroom cap (spots), cap glow, gills and stalk; the flower atlas and its glow map; gnome wool, beard, skin and wood; and the cave frog and its glow map.

**Gotchas found.**
- **URP point lights fall off with distance squared.** A light needs about 15–20 intensity to show on a wall 5 m away, which is why the fill lights look high in the builder.
- **Floating glows:** cap lights first sat at the bounds' centre, which floats beside the cap on a bent mushroom. They now sit at the vertex centre at the cap's height.
- **Portraits:** `CaptureBossPortraits` re-renders all of them. The croc, shark, druid and Elder Tree PNGs were reverted, so only the Fairy's changed.
- **AutoPilot on the boss select:** stick navigation over-shoots the grid. To test a stage, call `SceneFlow.Load(entry.scene, entry.bossArg)` the way the select screen does.

**Verified.**
- **Flow (play mode):** the Fairy's select entry → `Cave_Fairy` → "Lair of the Fairy / STARLIT / GROTTO" → she spawns and fights (Volley and Moonfall seen there).
- **Puddles:** they reflect live in play mode.
- **Gnomes and frogs** are placed and animated. Gnome close-ups were checked after adding their fill lights.
- **Health:** 0 errors, 0 warnings, ~95–100 fps in the editor.
- **Shots:** `Docs/Screenshots/61`–`70`.

**Not verified / your call.**
- **The haze is now a lavender veil in the middle distance.** If it looks milky, lower `vf.ambient` in `BuildCavePostProfile`.
- **The far walls fade into violet haze** rather than showing clear rock. The stalactites and stars sell the roof. Lower `vf.density` / `RenderSettings.fogDensity` if you want more cave wall.
- **Colour vs. ART_DIRECTION:** saturated blue and violet glows are, by the rules, accents. Here they light the whole stage, as you asked; the surfaces under them stay dark.
- **Cost of the mirror:** it re-renders the scene (with shadows) once a frame at 35% of the screen size. If that's too much on your target, lower `PlanarReflection.resolution` or turn off its `shadows`.
- **Unheard:** the cave ambience, by ear. There are no drip one-shots yet.
- **Not seen in motion:** the gnomes fleeing, the frogs hopping, the drip rings. Only stills were checked.
- **Victory → select** wasn't re-run for this stage (same `BossArena` code as the other arenas).

## 34. Fairy Mask (Fairy reward)

**Reward:** felling the Fairy drops the **Fairy Mask** (`FairyBoss.rewardMask`, set by `PlaceFairyMaskSet`). The first pickup plays the usual cinematic, here in pale blue and rose pink, then the **FAIRY MASK** card with the controls. Afterwards it lives in **slot 4 / D-pad ←**, the last free slot.

| Fairy form | What it does |
|---|---|
| Body | `FairyForm.fbx` uses the same skeleton as the Elder Tree, so all pack clips work. It's a human-sized echo of the boss: pale skin, a dusky blue dress to the knee with a torn hem, long white hair (crown and front locks on the head, the long fall on the chest so it follows the body), pointed ears, cold blue eyes, a pale gem, bare feet. 1,726 tris plus 280 in wings. **Four wings flutter** (`FX/FairyWings.cs`): a slow beat at rest, faster when running, fast and wide in the air or during the special, folded back during a roll or a hit, and swept back while aiming so they don't block the over-the-shoulder view. Handling: 8% faster, 12% longer roll, takes 10% more damage. |
| **Twin Fae Daggers** (your call: two small white daggers) | A bone-white leaf-shaped blade with a crescent-moon guard and a pale blue wrapped grip, **one in each hand**. Grips come from the pack's own dual-wield props (`B-handProp.R/.L` on the DW parry pose). **Light:** right, left, right, left (1H _R / _L clips), then a both-blades strike (`AttackDW01`). Quick and cheap: 10 stamina, 24–38 damage. **Heavy:** a crossing double cut you can hold to charge (`AttackDW02`, two strikes, either can land), a big left sweep (`Attack1H05_L`), then a lunging two-blade strike. **Run attack:** a long lunging stab. **Roll attack:** a left-hand cut. Guard uses the pack's dual-wield parry (`ElderTree_Fairy.overrideController`). Each attack says which blade is live (`AttackData.hand`: Main / Off / Both), and a blow that lands with both blades counts once. Hit windows were **measured**: hand speed per clip on the fairy rig (`AnalyzeFairyClip`), windows round the peak. White slashes with a pale blue edge, and they cut vines. |
| **Moon Chakram** (your call: a pink circle thrown like a boomerang) | A **pink crescent blade** after your three references: sharp outer and inner edges, a darker engraved band of runes in the middle, a wrapped grip on the inner edge where the hand holds it (like your second photo). It rides across the small of the back. **LT** raises it (the pack's `ThrowBoomerang01_R - Hold`, the right dagger goes to the hip), **RT** throws it (`ThrowBoomerang01_R`, released at the measured hand-speed peak). It spins flat at 1,500°/s, flies out along a slight curve to the crosshair (up to 17 m), slows into the turn or **rebounds off a wall**, then homes back to the hand, speeding up, and is caught (`- Catch` clip). It **cuts everything it passes, once on the way out and once on the way back** (46 per pass), and cuts vines. Pink trail and light. 10 mana per throw. **One chakram:** it must come back before the next throw (about 2.2 s round trip at a target 6 m away with a wall behind it). The daggers work while it's out. |
| **Special: Moonfall** (reworked on your feedback: one huge moon instead of many rays, a bigger area) | **RB + RT:** she rises 0.8 m on her wings and raises a hand to the sky (`MagicAttackCall1H01_R`). A **huge moon** (3.6 m radius, a crater-pocked pale face that glows by its own light) falls out of the night onto the target: the lock target, else 8 m ahead. It comes in on a long slant from high up beyond the target, so the camera behind her sees it drop, accelerating over 1.7 s and shedding motes, while a **ring 15 m across** opens on the ground and its light grows over the field. **Impact:** everything within **7.5 m** takes 210 damage and 120 poise (dummies stagger). There is a flash, a ring of light racing out across the ground, dust all round the rim, shards and a slow-motion beat. The moon settles into the ground as a glowing dome, then sinks and crumbles away. 1 special charge, hyper armour (`Combat/MoonDrop.cs`, prefab `MoonDrop.prefab`). |

**Tuning** (created once, your edits survive rebuilds): `Data/Equipment/Melee_FairyDaggers`, `Chakram_Moon` (range, out / return speed, curve, spin, radius, damage, mana), `Special_Moonfall` (rise, moon size, drop height / distance, fall time, impact radius / damage / poise, camera), `Data/Forms/Form_Fairy`, `Data/Masks/Mask_Fairy`, `Data/FairyDaggerMoveset` (timings; `FairyMovesetVersion` rewrites it on upgrade).

**Code map:**
- New: `Player/PlayerController.Fairy.cs` (dual blades, chakram aim / throw / catch, Moonfall), `Combat/Chakram.cs` (the thrown crescent), `Combat/MoonDrop.cs` (the falling moon; texture `T_FX_Moon`, mesh `MoonSphere.asset`), `FX/FairyWings.cs`, `Equipment/ChakramData.cs`, `Equipment/MoonfallData.cs`.
- Changed: `RangedKind.Chakram` and `FormData.chakram`; `AttackData.hand` (`WeaponHand`); `FormRig` gained the off-hand blade (`offWeapon`, `offTrail`, `offSlash`) and the chakram sockets; `WeaponHitbox.ClearHits()`; `FairyPillar` gained a friendly mode; HUD shows the chakram icon / name / mana cost and its hits flash the crosshair.
- Builder: `Editor/ElderTreeBuilder.FairyMask.cs` (menu **8d**, in `BuildAll()` after the Druid set). 16 new animator states (`Fairy_*`), all from the Human Mega pack.
- Model: `Tools/Blender/build_fairy_form.py -- <abs Art/Models/FairyMask>` (body, wings, dagger, chakram, mask). New textures: `T_FairyBlade`, `T_FairyGrip`, `T_FairyChakram` (rune band, honed edges).
- **Sound:** no new cues. Blade whoosh / hit for the daggers and chakram, `MetalHit` + `BladeRing` for the catch and wall rebounds, the magic set for Moonfall. **None of it heard by ear.**

**Verified in play mode (AutoPilot):**
- **Form:** worn, with daggers in both hands, wings and the chakram on the back. The HUD shows Twin Fae Daggers and Moon Chakram ◆10.
- **Daggers:** the light chain reached the both-blades finisher (112 on a dummy) and a charged heavy hit for 78.
- **Chakram:** thrown, hit going out (48) and coming back (45), rebounded off the cracked wall, was caught, and a second throw after the catch hit twice again.
- **Moonfall (falling moon):** rise → call → the moon drops in from above the target → impact. It hit all three dummies for 210 / 163 / 164 and staggered them, then crumbled away. Checked frame by frame through the impact. A full-strength impact shake had knocked the camera into a thicket behind her for one frame, so the shake and the camera pull-back were reduced.
- **Reward path:** forget masks → pickup → cinematic → card → fairy worn, slot 4 owned.
- **Health:** `BuildAll()` and play mode, 0 errors, 0 warnings.
- **Shots:** `Docs/Screenshots/55`–`60`.

**Fixed during the test:**
- The chakram came back too slowly to throw again in a fight. It now accelerates harder.
- The wings blocked much of the aiming view. They now fold back while aiming.
- A throw pressed during the catch animation was dropped. A throw now cuts the catch short.

**Not verified / your call:**
- **Feel on a pad:** dagger speed, how long the chakram round trip should be, and whether one chakram at a time is right or you'd rather it can be thrown again mid-flight.
- **Close-ups of the grips** (the dagger and chakram in the hand during swings and the throw) were only seen at gameplay distance.
- **The mask pickup still shows the Crocodile's mask model** while it hovers. This is the same for every mask (the pickup prefab has one model), so it isn't new.
- **AutoPilot note:** `wear fairy` right after the title card was undone by the start-up sequence. It works a moment later.
- **Question:** should the chakram be throwable again before it returns (recalling it)?

## 33. Boss: Fairy (hovering fae, ranged, flees when you close in)

**Start it:** pause menu → **Summon Fairy** (under Summon Druid), F1 → row 4, or the boss select's **bottom** slot. She fights in the training yard via `SceneFlow.PendingBoss` until she gets a stage of her own. She drifts down out of the sky some way in front of you, then opens her arms and wings.

She comes from your reference painting, done in the PSX dark-fantasy style:
- A tall pale fae (~2.6 m) in a **blue dress**: dusky, with a ragged hem and torn tatters.
- Long **white hair**: a fall down the back and two locks framing the face.
- Pointed ears, cold pale-blue glowing eyes and a pale gem on the breast.
- **Four white veined wings**: a see-through membrane with solid white veins and rim.

She **hovers** about 0.6 m off the ground with her toes pointed, rather than flying about. She has her own cold light and sheds fairy dust from her wings.

| Move | Tell → attack | Counterplay / punish |
|---|---|---|
| Volley | A hand rises and gathers light (sparkles drawn into the palm), then flicks a fan of motes (3, **5 in phase 2**) that home in on you for ~0.75 s. 2 volleys (3 in phase 2), alternating hands. | Roll through them late, or sidestep once the homing runs out. 55 each. |
| Halo | Arms spread; motes bloom one by one in a ring behind her head (6, **8 in phase 2**), then fire one after another at where you're going. | A rhythm of rolls (0.22 s apart, 0.15 s in phase 2). 60 each. |
| Moonfall | Rises with both arms up. A pale ring opens under you (motes rising out of it), and 1 s later a column of light slams down. 3 rings (**5 in phase 2**), chasing you. | Keep moving. 120 in the ring. **Spent** for 1.5 s after: she sinks low and won't flee. |
| Swoop (far away) | Draws back, arms swept behind her, then skims at you low and fast with her arms out. | Roll sideways through her. 110. **Spent** 0.9 s after. |
| Spiral (phase 2) | Arms out level, then she spins on the spot shedding a spiral of motes outward and slightly down. | Find the gaps. 45 each. **Dizzy** 1.6 s after. |
| **Flee** | Stay within ~3.8 m of her and she startles. She holds almost still for **1.5 s (1 s in phase 2)**, then takes off backwards in an arc to a spot ~11 m from you on the far side. In phase 2 she first **shoves you with a wing gust** (50, knockback). She also leaves **3 motes hanging in the air** behind her, which arm and burst when you walk into them (70). | That brief moment is an opening: 2 club hits landed in the test. Spent and Dizzy are the real punish windows. Bring the bow: arrows reach her anywhere. |
| Phase 2 (≤50%) | Curls up, rising, then flings her arms and wings wide: a **nova** of 14 motes bursts out all round her. 20% faster, more motes, a shorter flee fuse. | |
| **Stance break** | Her wings fold and she drops out of the air onto her knees, head bowed, for 3.6 s. | Criticals. She rises with a beat of her wings. |

Stats on the prefab: 2,200 HP, poise 90 (arrows break it well), arena radius 15 m. When she dies she falls onto her back and her light dims. Then she comes apart into motes and is gone. Felling her drops the **Fairy Mask** (see the section above).

**How it's built**
- **Model** (`Tools/Blender/build_fairy.py -- <abs Art/Models/Fairy>`): rigid PS1 segments with origins on the joints.
  - Parts: pelvis, skirt, torso, head, hair, upper arm / forearm / hand ×2, thigh / shin / foot ×2, and upper and lower wing ×2.
  - **1,606 tris**, within the 2,500 budget.
  - The wings are flat fanned cards with polar UVs (u across the fan, v root → rim), so one vein texture fits every wing shape.
- **Textures** (`TextureForge`, 128 px, PSX dithered):
  - `T_FairyDress`: muted cornflower blue, long folds, weave, faded patches.
  - `T_FairySkin`.
  - `T_FairyHair`: bone-white strands, grey between them.
  - `T_FairyWing`: the veins, cross-veins and rim are solid. The membrane is 16–36% alpha with a blue→lilac sheen.
  - `T_FX_FairyBeam`.
  - The wings are **unlit alpha-blended** (`M_FairyWing`, Particles/Unlit), so they glow faintly at night. The eyes and gem are cold blue `Glow` materials.
- **Animation** (`Enemies/Fairy/FairyBoss.cs`) is procedural, like the other bosses.
  - Pose targets are smoothed in `LateUpdate`: lean, bank, lift, arm elevation/azimuth/elbow, hips/knees, and wing open/amplitude/frequency/droop.
  - The wings flutter round their roots (7 Hz idle, 13 Hz fleeing).
  - She bobs and sways, her legs paddle slowly and her head tracks you. The **skirt and hair drag** behind her motion.
- **Projectiles:**
  - `FairyMote` is pooled. It can be held, fired (optionally homing) or left hanging as a mine. A roll's i-frames let it pass through you, and it bursts on the ground and walls.
  - `FairyPillar` is the ring → column.
  - Both are prefabs built by the builder (`FairyMote.prefab`, `FairyPillar.prefab`, core mesh `FairyMoteCore.asset`).
- **Flee logic:** a close-timer fills while you're within `closeRange`, plus a little on every hit, and drains when you back off.
  - Spells can be interrupted while she's gathering; anything she's holding fizzles.
  - The recover windows (Spent, Dizzy) and the swoop dash can't be interrupted, so she only flees after them.
- **Hurtboxes:** torso, head, skirt, arms, shins and the **upper wings**. One fat capsule (`Hurt_Legs`) covers the legs and hem, so low swings still connect with a hovering target.
- **Builder:** `Editor/ElderTreeBuilder.Fairy.cs` → `BuildFairyBoss()` (menu **7d**, in `BuildAll()` after the Druid).
  - Scene placement: roster index 3 in every arena (`PlaceFairyBoss`, called from `PlaceBoss`).
  - Boss select: cell 7. The portrait is shot with her hovering in the training yard (`Portrait_fairy.png`, `Silhouette_fairy.png`).
  - She was added to the four existing scenes with a one-off script instead of a full rebuild, so nothing else in those scenes changed.
- **Sound:** no new cues. She reuses the magic set pitched up:
  - `SpellGather` for gathers and rings, `OrbCharge` for the halo and nova, `OrbFire` for motes, `OrbImpact` for bursts and columns.
  - `WhooshLight` / `WhooshHeavy` for wing beats and the swoop, plus `Land` and `Stagger`.
  - She has no voice, per the no-human-voices rule. **None of it has been heard by ear.**

**Verified in play mode (AutoPilot):**
- **Moves:** the descent intro, Volley (tell, fan, homing), Halo (bloom, then firing in sequence), Moonfall (rings, columns, a hit on the player, Spent), Flee (triggered by standing close; landed ~13 m away).
- **Phase 2:** the nova at 50%, Spiral, the gust and hanging mines, Swoop.
- **Stance break and death:** stance break → kneel → rise, and death → fall → dissolve.
- **Hits:** real club hits land in the brief close window (2 before she fled) and while she's spent.
- **Health:** 0 errors, 0 warnings.
- **Shots:** `Docs/Screenshots/50`–`54`.

**Not verified / your call.**
- **Feel with a human on a pad:** whether the 1.5 s close window is generous enough for a club user, the homing strength, Moonfall pacing, and how often she swoops.
- **The colours are a step brighter than ART_DIRECTION**, because you asked for a clearly blue dress and white wings. The dress texture is dusky, but it reads vivid under her own light at night. If that's too much, lower the `bodyLight` intensity (1.1) or darken `T_FairyDress`.
- **The sounds are reused and unheard.** A wing-flutter loop and a proper chime would help if the magic set doesn't fit her.
- **Like the other bosses, she passes through props** (no body collider). Motes do burst on walls and props.
- **When she lies dead, her folded wings dip a little into the ground.**
- **Questions:** (1) Should she drop a mask (a fairy form with hover and mote casting)? (2) Does she get her own stage next, like the other three?

## 32. The Druid's arena: "Verdant Cathedral"

Based on your six references (the samaúma trunks, the canopy from above, the buttressed kapok, the treehouse at sunrise, the tree ferns). **Druid** now has its own stage: `Scenes/Forest_Druid.unity`, built by `Elder Tree/9h` (art: `9g`, props: `Tools/Blender/build_forest.py`). The boss select sends the Druid there instead of the training yard, and its portrait was re-shot in the new arena (sunlit face against the forest).

**Layout.** An Amazonian clearing (fight ring 20.2 m, same size as the other arenas) on a floor of leaf litter, moss and roots snaking across it.
- **The druid circle:** 12 mossy standing stones with carved spirals ring the clearing just behind the invisible wall (two have fallen). A gap faces north toward a root-swallowed **dolmen**.
- **The great kapok (Kapok_Mother)** stands north of the clearing: 56 m tall, eight plank buttresses up to 9 m high, an umbrella crown 38 m across, and three low limbs at 17–21 m that reach out over the clearing, hung with lianas.
- **Around it:** 15 more giant kapoks, 30 tall pale emergents, 70 understorey trees, 34 açaí palms, 34 tree ferns, 440 broad-leaf thickets, 400 ferns, 380 floor tufts, liana curtains, fallen mossy logs with shelf fungus, mossy rocks. The thickets are densest right behind the stones, so the edge reads as a wall of growth. The ground rises away from the ring so the forest closes in.

**Early morning with god rays.**
- **Sun:** low (41°) in the north-east, warm. It comes in half behind the great kapok, so its crown cuts the haze into shafts and throws dappled sun on the floor.
- **Haze:** the volumetric fog (sun-lit through the canopy's shadow map) plus thin morning mist lying in the clearing (GroundFog shells, play mode only).
- **Shadow range:** the shafts need canopy shadows further out than the 40 m the other stages use. A new `FX/ShadowRange` raises the shadow distance to 60 m while this scene plays and puts it back after (play mode only, so the shared pipeline asset isn't saved with it).
- **Grade:** deep green shade, gold highlights, bloom for the sun and fireflies (`Settings/ForestPostProfile.asset`).
- The crowns sway slowly (`PalmSway`), so the shafts drift a little.

**Denser forest (your feedback: empty background).** Everything above stays exactly where it was; a "deep forest" pass adds on top:
- **12 more giant kapoks** (38–68 m out), **190 more trees** (emergents, açaí palms, understorey trees) and **480 more thickets**, including a new 4–6 m `Thicket_Tall`.
- **94 canopy walls** (`CanopyWall_A/B`, new in `build_forest.py`): deep bands of overlapping leaf cards from floor to canopy, with trunks and lianas. They stand in four rings at 46, 60, 76 and 94 m, facing the clearing, so every gap between trunks shows more forest instead of sky or empty haze.
- **The god rays are protected:** nothing tall was added in the sun's corridor (north-east, ±38° out to 75 m; ±62° for the new kapoks), and the canopy walls cast no shadows. The light in the clearing is the same as before; the shafts just read stronger against the darker backdrop.
- **Cost:** ~119 → ~110 fps in the editor, 0 errors/warnings. Shots: `Docs/Screenshots/44` (updated) and `49`.

**Life.**
- **Yellow fireflies:** 8 particle swarms that drift and blink in the shade around the edge, plus 14 brighter ones that carry a real light and glow in the haze (`FX/Firefly.cs` + `FogLight`).
- **18 frogs** (`World/Frog.cs`; green ones, and a dark-blue poison-dart kind): they puff their throats, hop about in short arcs with the back legs kicking out, and flee in a chain of longer hops when you or the boss come within ~3 m.
- **16 toucans** (`World/ForestBird.cs`): perched on bare low branches, with sharp head-turns, tail bobs and wing ruffles. When you come within ~7.5 m (or a boss within ~12 m), or every 25–70 s anyway, one swings its wings out and flies in an arc to another free perch (142 perches on the understorey trees and the great kapok's low limbs).
- **5 black vultures** wheel high over the gap (`SeaBird`).
- **Ambience:** the Gamemaster `birds_tropical_forrest_ambience_loop`, at the same quiet level as the wind (`SoundPicks.ForestAmbience`).

**Assets.** `build_forest.py -- <abs Art/Models/Forest>` exports 36 PSX props, 16–2,414 tris: three kapoks, three emergents, three understorey trees, two açaí palms, two tree ferns, three thickets, two ferns, two tufts, two liana curtains, two logs, two surface roots, three menhirs, the dolmen, two mossy rocks, two frogs, the toucan and the vulture. The new 15-bit dithered textures are kapok bark, jungle bark, two cutout atlases (canopy leaves lit/shadowed, broad leaves, liana; fern, açaí frond, tuft, hanging roots), moss, carved stone, leaf litter (overlapping pointed leaves), floor moss, mud and the two frog skins.

**Gotchas found.**
- `M_FX_Firefly` already exists (the yard's green wisps and the mask motes use it). The forest's yellow fireflies use their own `M_FX_ForestFirefly`.
- `CaptureBossPortraits` (9c) re-renders all four portraits. The croc, shark and Elder Tree PNGs were reverted, so only the Druid's changed.
- AutoPilot on the boss select: there's no title card there, so a first `tap A` picks the Elder Tree.

**Verified.**
- **Full flow (play mode):** select → Druid (new portrait) → "Lair of the Druid / VERDANT / CATHEDRAL" → the fight starts by itself.
- **Fight:** lock-on and the Druid's moves in the clearing.
- **Critters:** a toucan took off when the player came close, and a frog hopped away.
- **Health:** 0 errors, 0 warnings, ~119 fps in the editor.
- **Shots:** `Docs/Screenshots/44`–`48`.

**Not verified / your call.**
- **Looking straight into the sun (north, which is also where you spawn facing) is a bright golden wall**, and the Druid is backlit against it. That's deliberate drama, but if it hurts readability, tune it with `vf.mainLightScatter` / `anisotropy` in `BuildForestPostProfile` or turn the sun (`sunRot`).
- **Daylight vs. ART_DIRECTION.** Like the beach, this is a deliberate exception you asked for: early morning, lush green, kept dim in the shade.
- **The forest ambience is unheard.** No frog croaks or bird calls were added.
- **Not checked by eye in motion:** the toucan's wing fold/spread, the frog's leg kick, the firefly blink. They were only seen in stills.
- **The Druid can walk a few metres past the stones** when you stand at the wall (its limit follows you, as in the yard). Bushes have no colliders, so it wades through them.
- **Victory → select** wasn't re-run for this stage (same `BossArena` code as the other arenas).

## 31. Holes in the Shark's dock

Six **rotten holes** are broken through the Bleached Atoll deck. Step into one and you drop into the sea: a splash (sound: Gamemaster `water_splash_object_body`, new `Sfx.WaterSplash` appended to the enum), the screen dips to black for a moment, and you're put back on the **last solid spot you stood on**, facing away from the hole, minus **90 HP** (~15%) with a light flinch. A fall can kill you if you're that low.
- **Rolling doesn't save you:** it goes through the new `PlayerController.TakeHazardDamage`, which ignores i-frames and the guard.
- **Brushing the edge is safe:** you only fall once your feet are 18 cm inside the opening (`DockHoles.margin`).
- **Safe spots:** sampled every 0.15 s while you're grounded, at least 1.1 m clear of any hole (`safeClearance`).
- **The holes:** two module variants from `build_beach.py` (`DockSection_HoleA` 2.0 × 1.2 m, `DockSection_HoleB` 1.4 × 2.0 m).
  - **Look:** a jagged outline of splintered board ends and slivers, a broken board hanging toward the water, and the joist under each hole rotted through.
  - **Mesh:** the slab is one mesh with the hole left out, so the PSX snap can't crack it.
  - **Colliders:** four boxes ring each opening.
- **Placement:** kept off the spawn, the arena centre (the shark measures its floor there) and the rail. They're at (-10,-6), (6,-2), (6,-14), (-6,-14), (14,2) and (-10,6) in cell centres. Edit `holeCells` in `BuildBeachScene` to move or add them.
- **Water in shade:** the sea under the deck's shadow is darker now (`Ocean.shader`), so the holes read as dark water instead of bright blue.
- **Crabs** never spawn in or walk into a hole. The Shark ignores them (it swims).
- **Verified (play mode):** standing on the lip leaves you at 620 HP. Dropping into a hole → 530 HP, back on the last safe spot. 0 errors, 0 warnings. Shot: `Docs/Screenshots/43_beach_dock_holes.png`.
- **Your call:**
  - **Damage:** 90 HP is a guess. Tune it on the `DockHoles` object.
  - **Holding forward after a respawn walks you back in:** you respawn facing away from the hole, but movement follows the camera. Freezing movement for a moment after the respawn would prevent it.
  - **The Shark doesn't use the holes yet.** It could, for example, erupt out of them.

## 30. The Shark's arena: "Bleached Atoll"

Based on your five references (the ipe boardwalk, the rope-railed pier, the lake docks, the palm beach and the dune path). **Shark** now has its own stage: `Scenes/Beach_Shark.unity`, built by `Elder Tree/9f` (art: `9e`, props: `Tools/Blender/build_beach.py`). The boss select sends Shark there instead of the training yard, and its portrait was re-shot in the new arena.

**Layout.** A crescent island (an atoll) wraps a turquoise lagoon. The open sea is only to the south.
- **The fight is on the dock:** 4 m deck modules standing on piles over the lagoon cover the south of the 19.6 m ring. Their north edge runs straight onto a broad **sandbar** at deck height, so roughly a third of the floor is sand.
- **Around the deck:** a rope railing (posts, top rail, two sagging ropes, like reference 2), mooring pilings, and black pennants that flap in the wind. Crates, barrels, crab pots, rope coils and bollards sit along the rail, so the middle stays open.
- **Past the rail:** three piers run out to sea, with a fisherman's shack at the end of the east one and two moored rowboats that bob on the swell.
- **The island:** 64 **coconut palms** line the beaches and lean out over the water. Five of them frame the sandbar and lean over the arena. Their crowns sway in the wind. There are dunes with grass, rocks along the tide line, driftwood, net racks, and **47 coconuts** (fallen under the palms, piled on the sandbar, and four floating in the shallows).
- **Dark-fantasy pieces in daylight:**
  - a **leviathan skeleton** half-buried on the west strand, with gulls circling it like vultures;
  - a **wrecked galleon** heeled over on the reef, trailing a black sail;
  - craggy reef spires out to sea.

**Wildlife.**
- **22 crabs** (`World/Crab.cs`), 6 of them on the planks. They idle, scuttle **sideways** to a new spot, and wave their claws. The player or the boss coming within ~3 m sends them skittering away. They never walk into the sea.
- **18 gulls** (`World/SeaBird.cs`): a few wingbeats, then a long glide, banked into the turn. Most circle the bones, some the wreck, and a few circle high over the arena.

**Sea** (`Ocean.shader` + a generated polar grid out to the horizon):
- **Waves:** four Gerstner swells roll in from the south. They calm down in the lagoon (the shallows are baked into the vertex colour).
- **Colour:** murky turquoise over the sand, deep navy offshore.
- **Foam:** it rims every pile and rock, surf bands wash up the beach, and whitecaps form out at sea.
- **Light:** a hard sun glint, and the deck's shadow darkens the water under it.

**Day, but still dark.** Cold sun from the south-south-west (38°), a heavy grey cloud deck drifting across a deep-blue sky (`NightSky` shader with day colours), thin sea haze (the volumetric fog, lit by the sun), blue-crushed shadows, desaturated grade, vignette and grain (`Settings/BeachPostProfile.asset`). The ambience bed is a calm surf loop (`SoundPicks.BeachAmbience`, same quiet level as the wind).

**The Shark on a dock.** When it burrows under the planks, its fin cuts through the deck and it erupts in **sea spray and wood splinters** instead of dirt. On the sand it still throws dust. This works through a new `World/GroundSurface` tag (the deck is Wood, the terrain is Sand) checked by `SharkBoss.BurrowFX`, plus a new `FXType.Splash` (appended at the end of the enum, because the values are serialized).

**Assets.** `build_beach.py -- <abs Art/Models/Beach>` exports 30 PSX props, 12–1,196 tris: four palms, coconuts, crab, gull, dock slab, edge, piling, rail, bollard, rope coil, crab pot, net rack, shack, rowboat, pennant, rocks, reef spire, dune grass, driftwood, whale bones and shipwreck. The new textures (15-bit dithered, point filtered) are palm bark, the flora atlas (green frond, dead frond, dune grass, net), coconut, bone, dock planks, piles, sea rock, driftwood, sail, crab shell, sand, wet sand and seabed.

**Gotchas found.**
- Blender → Unity axes: Blender X arrives as Unity −X and Blender +Y as Unity −Z.
- `join()` used to keep the first part's rotation on the object, and `BP` overwrites the root rotation, so the whale stood on end. `join()` now bakes the rotation into the mesh.
- Separate plank boxes crack open under the PSX vertex snap. Each deck module is now one slab with the boards painted into the texture, and neighbouring slabs share edges, so they snap together.
- Fronds are faced up and the atlas uses coverage-preserving nearest mips, so palms stay solid at a distance instead of breaking into dots.

**Verified (play mode, AutoPilot).**
- The full flow: select → Shark (new portrait) → intro band → "Lair of the Shark / BLEACHED / ATOLL" → the fight starts by itself.
- A forced Burrow: the fin travels through the deck, then dive, eruption and recovery.
- Crabs flee from the player; gulls circle.
- **0 errors, 0 warnings, ~121–124 fps** in the editor.
- Shots: `Docs/Screenshots/37`–`42`.

**Not verified / your call.**
- **Daylight vs. ART_DIRECTION.** That doc is written for night. This stage is a deliberate exception you asked for: blue and readable, but kept cold and heavy. Tune it in `BuildBeachPostProfile` and the sky colours in `BuildBeachArt`.
- **The surf ambience is unheard.** No gull calls were added (the audio rules say keep it quiet).
- **How the swell and foam look in motion** was only seen in stills. The knobs are on `M_Ocean` (`_WaveAmp`, `_WaveLength`, `_CapAmount`, `_FoamWidth`).
- **The Shark can swim up to ~2.5 m past the rail** over the water when you stand at the edge (its arena limit follows you, as in the yard). The player can't cross the rail.
- **Victory → select** wasn't re-run for this stage (same `BossArena` code as the swamp).
- **Not checked by eye:** the crab gait and the gull wingbeat close up.

## 29. Swamp lights: dimmer, spread out, lanterns in the trees

- **Dimmer:** torches 12 → 8 (range 10), burn barrels 9 → 6, floodlights 48 → 34, searchlights 90 → 70.
- **Spread:** the 10 torches now alternate between the ring (r ≈ 15.5) and the middle of the clearing (r ≈ 11–12.5) instead of sitting in one ring, and none lands in a pool.
- **Lanterns** (new `Lantern` / `TreeLantern` in `build_swamp.py`: tin base, glowing globe, wire guard, bail; the tree version hangs off an iron bracket):
  - **In the trees:** 15 on cypress trunks, 2.6–3.8 m up, facing the clearing: up to 14 on the inner ring (r < 34, spaced ≥ 19°) plus up to 8 deeper in (r 34–46), dimmer, for depth between the trunks. The builder turns each bracket away from its trunk.
  - **By the kit:** 9 standing lanterns at the three tent doors, the two gun nests, the pillbox roof, the two AA guns and the watchtower deck.
  - Intensity 3–4, range 6.5–8, gentle flicker; all light the fog.
- Play mode: ~113 fps in the editor, 0 errors. Shots: `Docs/Screenshots/35_swamp_lanterns_play.png`, `36_swamp_lanterns_views.png`.
- **Debug: F2** in any arena (also while paused or with the F1 menu open) fades straight to the boss select screen (`HUD.Debug.cs`). The F1 menu footer lists it.

## 28. Swamp feedback: steady puddles, a closed-in forest, clouds

- **Flickering puddles:** three causes, all fixed. The lily pads floated only 1 cm above the water plane, so they z-fought; they're now 4.5 cm up. The water quad was PSX vertex-snapped, while the ground snaps differently, so the shoreline swam; the water no longer snaps. The shore grazed the water level; `SwampHeight` now keeps the ground at least 9 cm above or below the water (`WaterLevel` = -0.14). On top of that, the lowest ground-fog shell sits above the dry mud (0.06 m) with a wider soft fade, and the duckweed no longer thins out right at the pool edge.
- **View beyond the swamp:** a second, denser treeline (150 cypresses in total, r 36–64 m, scaled 1.15–1.7). There are also **190 underbrush thickets** (`SwampBush_A/B`, new in `build_swamp.py`: leaf clumps at eye height plus reeds) filling the gaps between trunks, and the far banks now rise 4.5 m. The north stays low (short cypresses only) so the moon still shows over the camp. Unity fog went up slightly (0.017). Play mode: ~123 fps in the editor, 0 errors.
- **Clouds:** `NightSky.shader` has a new **cloud deck** (`_CloudLayer`, `_CloudCover`, `_CloudScale`, `_CloudSpeed`, `_CloudLitColor`) over the whole dome. It drifts slowly, is ragged at the edges, crosses in front of the moon, and the edges facing the moon get a silver lining. Elsewhere the clouds show as dark masses against a slightly lifted green zenith. It's off by default, so the training yard's sky is unchanged.
- Shots: `Docs/Screenshots/33_swamp_closed_treeline.png`, `34_swamp_clouds.png`.

## 27. Boss select (Megaman style) + the Crocodile's arena: "Drowned Garrison"

**Flow.** The game now starts on **BossSelect** (build index 0). It's a 3×3 grid: the Elder Tree sits in the middle and leads to the training yard. Crocodile is top, Shark left, Druid right, and the five other slots are **SEALED** for future bosses. A boss you haven't felled shows only its **silhouette** (black with a sickly-green rim) and "? ? ?". Once it's felled, it shows its **in-game portrait** with a red FELLED tag. Choosing a boss plays a stage-intro band: the portrait slides in, the name types out, the epithet appears, then the screen fades into the arena. Controls are D-pad / stick / arrows / WASD to move (one step per push, repeats when held), A / Start / Enter / Space to confirm, or hover and click with the mouse.
- **Crocodile** → `Swamp_Crocodile` (its own arena). **Shark / Druid** → the training yard `Arena`, with the boss summoned on arrival (`SceneFlow.PendingBoss`), until they get arenas of their own.
- In a boss arena, `BossArena` summons the boss 2.2 s after the title card. Dying respawns you and the boss comes back. Felling it, picking up its mask (and watching the cinematic), then waiting 3.5 s fades you back to the select screen. The pause menu has a new **Boss Select** item (Quit moved down to index 8).
- Progress: `Progress.MarkFelled` (PlayerPrefs `ElderTree.Bosses.Felled`) is written by `BossEncounter` whenever a boss falls. Owning a boss's mask also counts as felled, so **your current save already shows all three revealed**.
- **Portraits are in-game renders** (`Elder Tree/9c`): each boss stands in its arena, faces the moon, and is shot through the game camera with lighting, fog, post-processing, vertex snap and dither, at 144 px so the pixels stay chunky. Each one is framed on its head bone. A second render of the boss alone gives the mask that the silhouette is built from. The files are `UI/Portraits/Portrait_*.png` and `Silhouette_*.png`. Shot: `Docs/Screenshots/31_boss_portraits.png`.

**The arena** (`Scenes/Swamp_Crocodile.unity`, built by `Elder Tree/9b`). It's a night swamp holding a WWII-era garrison, based on your six references.
- **Clearing:** firm mud with a few black pools kept off the middle, ringed at 18.6 m by **sandbag walls** with gaps. In those gaps sit a hexagonal concrete **pillbox** half-sunk in an earth berm, two **sandbag gun nests** with tripod MGs, and an open stretch to the water. Outside the ring are a curve of **concertina wire**, **Czech hedgehogs**, **cheval-de-frise spike barriers** and two **AA field guns** pointing at the sky.
- **Camp:** north, on dry land: three olive **tents**, supply piles, duckboards, a **watchtower** and a 16 m **radio mast** with a red beacon. An invisible ring wall at 22.6 m keeps the fight inside.
- **Swamp:** 48 huge **bald cypresses** (fluted buttress feet, drooping limbs, feathery clumps, **Spanish moss** curtains) close off the view, with knees, stumps, fallen logs, lily rafts with white water lilies, reeds and ferns. The trees are short and sparse in the north, so the moon clears them above the camp.
- **Sky / light:** a sickly **green sky**, a big **white moon** (NNE, 31°) that is also the key light (hard shadows), and a green-black post grade. Warm light spots come from **8 spare torches** inside the ring (real fire particles, flicker) and **4 burn barrels**. **Military lighting:** three **floodlights** aimed into the clearing (two cast shadows), plus two **searchlights** (watchtower + south-west wall) that sweep the clearing and, during the fight, the watchtower one hunts the player.
- **Water** (`SwampWater.shader`): black, murky over the mud, drifting **duckweed** rafts (reference 3), a fresnel sky reflection, a hard moon glint and glints from every lamp.

**Fog: three layers** (research notes below).
1. **Unity fog:** exponential², dark green, for distance.
2. **Volumetric haze** (`FX/VolumetricFog.cs` volume override + `VolumetricFogFeature` renderer feature on `PC_Renderer` / `Mobile_Renderer`, `VolumetricFog.shader`). It's a ray march (28 jittered steps) through an exponential height fog with drifting noise, lit by the moon **through its shadow map** (light shafts between the trees) and by every `FogLight` (torch halos, searchlight beams). It's idle in any scene whose profile doesn't enable it, so the training yard is unchanged.
3. **Ground fog** (`FX/GroundFog.cs` + `GroundFog.shader`): the OoT-remake piece. It's 14 shader shells that fake a volume, hugging the ground (a baked ray-cast height map, so it pools in hollows). A 96×96 CPU fluid field holds "cleared" + flow. **Bodies push it** (player, bosses when low, walking cannonballs) and leave eddies, the flow drags the noise, and it **slowly flows back**. **Explosions, slams and landings blow it out in a ring** (hooked in `FXManager.Spawn`). It's lit by the moon's shadow map and the fog lights. The field is shared with the volumetric haze, which also parts near the ground.

**Research (Ocarina of Time remake fog).** Nintendo hasn't published how the Switch 2 remake's fog works. Reviews describe "soft global lighting, volumetric fog". Players on ResetEra compare it to UE5's global volumetric fog, applied everywhere (heavy in Kokiri Forest and Hyrule Field). The closest technical source is AtSaturn's CC0 Godot recreation of the remake's *ground* fog. It is "a mesh with a shader faking it" that ray-casts the ground to follow terrain. Bodies clear it and "it slowly flows back", leaving "little eddies", and impacts go "poof in a ring". That's exactly the structure built here (haze = layer 2, ground fog = layer 3). Sources: [80.lv](https://80.lv/articles/free-ocarina-of-time-remake-style-ground-fog-in-godot), [itch.io page](https://oddpotatodev.itch.io/godot-cheap-ground-fog), [ResetEra thread](https://www.resetera.com/threads/does-it-bother-anyone-else-how-much-haze-fog-effect-is-in-ocarina-of-time-remake.1630975/).

**Assets.** `Tools/Blender/build_swamp.py -- <abs Art/Models/Swamp>` (headless) exports 25 PSX props, 16–1,244 tris (the cypresses are 507–573). New textures (`TextureForge`-style, 15-bit dithered, point filtered): swamp bark, flora atlas (moss / foliage / lily pad / reeds, cutout), sandbag burlap, olive canvas, olive paint, concrete, swamp mud, duckweed. `FX_TorchFire` = flame + embers + smoke. The terrain is a generated mesh (`Models/Swamp/SwampGround.asset`, 144 m, mounds under every tree).

**Builder:** `Elder Tree/9. Build Boss Select + Arenas (all)` = 9a art → 9b arena → (9e / 9f beach, added later) → 9c portraits → 9d select scene. It runs as part of `BuildAll()`, right after the training yard. `BuildScene` was split into shared helpers (`SetupPsxPipeline`, `BuildCommon` for player / camera / HUD / bosses, `RegisterBuildScenes`); the yard builds the same as before, plus a `BossArena`. The HUD title card is now per scene (`HUD.titleKicker / titleMain / titleSub`); the swamp reads "Lair of the Crocodile / DROWNED / GARRISON".

**Gotcha found:** `Lit()` turns on "smoothness from albedo alpha" whenever it is given a texture, and Simple Lit then forces alpha to 1. Cutout materials must pass `smoothFromAlbedo: false` (the flora atlas rendered as solid slabs until this was fixed).

**Verified (AutoPilot, play mode):** select → cursor → Crocodile intro band → swamp → title → the fight starts by itself (cannonballs, explosions lit orange, torches). Shark picked → yard → Shark summoned. The ground-fog field was live (≈1,100 cells cleared by bombs and the player), with 16 fog lights uploaded. `BuildBossStages()` and play: **0 errors, 0 warnings**. Your PlayerPrefs were backed up, set to "only Shark owned" to see the silhouettes, and restored. Shots: `Docs/Screenshots/28`–`32`.

**Not verified / your call:**
- The **victory → return to select** path: the timing is coded, but a full kill wasn't run.
- How the ground-fog push **looks in motion** (screenshots can't show it well). Tune it on `M_GroundFog` (`_Density` 0.09 per shell, `_Height`, `_MoonScatter`) and on `GroundFog` (`refill`, `pushStrength`).
- **Performance** on your GPU: the haze is 28 steps at the 0.4 render scale.
- Whether the croc's flight path clips the tallest canopies (trees start at r = 22.5 m).
- The arena has **no ambience of its own yet** (it uses the shared wind bed and music). Frogs and insects would need new `SoundPicks` (Gamemaster has swamp beds), but the rules say crickets were distracting, so I left it alone.
- **Questions:** (1) Should felled bosses stay re-fightable from the select screen (they are now)? (2) Do you want the Shark and Druid to get their own arenas next, built the same way?

## 26. F1 menu tabs, Druid sinks away when felled

- **F1 menu** (`HUD.Debug.cs`) now has tabs **Boss / Mask / World / Consumable**, switched with Q / E, LB / RB or Left / Right (`PlayerInputReader.TabLeftPressed / TabRightPressed`, the UI map's existing TabLeft / TabRight). 1-9 runs a row of the current tab; 0 = Despawn all on the Boss tab. Consumable has **Restore potion flasks** (`PlayerStats.RefillPotions`). The menu calls `BringToFront()` when it opens, so it draws above the mask bar, letterbox and every other HUD layer.
- **Druid** (`DruidBoss.DeathRoutine`): after lying still for 3 s it sinks 9 m into the earth over 3.2 s (dust, falling leaves, deep rumble), then `ResetBoss()` takes it out of the arena. `sinkDepth` lowers both `Place` and the hull's keep-off-ground floor. Crocodile and Shark still leave their wrecks until the fight is reset.

## 25. Longer dodge i-frames + health potions

- **I-frames:** roll 0.02–0.62 s (was 0.03–0.46, ~18 frames @30 fps instead of 13), backstep 0.02–0.36 s (was 0.02–0.26). `PlayerController.rollIFrames / backstepIFrames`, also on `Player.prefab`.
- **Health potions** (`PlayerController.Potion.cs`, `PlayerStats.maxPotions = 5`, `potionHeal = 260` ≈ 42% of 620 HP). X / R (the existing `UseItem` action). Elden Ring flask rules: the potion is spent on the press, you keep walking at 60% walk speed, the heal lands at the gulp (`drinkHealAt` 0.5 of the clip). A hit before the gulp wastes it. A roll can cut in from 0.72, any action from 0.86. Death / revive refills (`RestoreAll`). Pressing with none left plays a dull knock and shakes the HUD slot.
- **Animation:** pack `HumanM@Drink01_L` on a new last animator layer `Drink` (mask `M_DrinkUpper`: spine, head, left arm, so the right arm keeps the weapon pose), speed param `DrinkSpeed`. Added to the existing controller with `Elder Tree/Dev/Add Drink Layer To Animator`, and `BuildAnimator` now creates it too. A 6-sided low-poly crimson flask is built in code and rides the left hand during the drink (`flaskLocalPos/Euler/Scale`).
- **HUD:** the down slot of the equipment cross (the quick item) shows a flask drawn with Painter2D and the count; it pulses on use and goes dark at 0. Controls list has "X / R: Drink health potion".
- **Audio:** new cue `Sfx.PotionDrink` = `Magic_Spells/potion_heal_flask_spell_01/02`, volume 0.6. **Not heard by ear yet.**
- Tested with AutoPilot (tree and Shark forms): heal +260, walking 1.1 m/s while drinking, roll-cancel after the gulp, empty press. AutoPilot's log now prints `pot=`.

## 24. Druid Mask (Druid reward) + a lighter, leafier Druid

**Boss look (your call: light wood, more and lighter leaves, dark leaves as shadow).** This deliberately breaks ART_DIRECTION's "dark bark" rule for the Druid set only.
- **Wood:** `T_DruidBark` is now pale, weathered ash/honey wood with brown furrows instead of black ones, a little moss and lichen. `T_DruidRoot` is a shade warmer.
- **Leaves:** **184 clumps** (was 101), about 1.4× bigger. Each clump's back card, lying against the bark, is a **dark leaf** (the shadow layer). The two fanned cards are **light leaves**, except on undersides and in about 14% of clumps, which stay dark all through. That gives the cover depth. `T_DruidLeaf` is one 2×2 atlas: the bottom row holds light greens, the top row dark greens.
- **Budget:** 3,664 tris (1,104 of them leaf cards). The root feet are left bare on purpose: they're the weak point.
- Shot: `Docs/Screenshots/26_druid_boss_light_wood.png`.

**Reward:** felling the Druid drops the **Druid Mask** (`DruidBoss.rewardMask`, set by `PlaceDruidSet`). The first pickup plays the usual cinematic in forest greens, and the received card lists the controls. Afterwards it lives in **slot 3 / D-pad ↓**.

| Druid form | What it does |
|---|---|
| Body | `DruidForm.fbx` uses the same skeleton as the Elder Tree, so all pack clips work. It's a small cousin of the boss: pale wood, the drooping Patapim nose, a scowling brow, green eyes, an antler crown, twig fingers, root feet, a root belt with glowing seed charms and a seed necklace. **124 leaf clumps** cover about 80% of it like a robe: mantle, chest, back, a skirt to the knees, arms, crown and hood. The leaves never stop moving (`FX/LeafSway.cs`). Each clump sways on its own and stirs harder when the druid walks, casts or throws. Its tint drifts lighter and darker with the sway, so the cover shimmers between the two greens. 2,416 body tris plus 744 in leaf cards. |
| Staff | A gnarled pale-wood staff, held upright in the right fist (grip calibrated on the 1H idle). Three branches twist into a crook that cradles a glowing seed. Spells leave from its `Focus`. |
| **Magic** (replaces melee): **Vine Seeker** | **RB:** Elden Ring rules. The druid slows to a walk (1.1 m/s) while the spell gathers for 0.55 s: green motes and leaves spiral into the seed, the seed light swells and the leaves stir. It then releases (`MagicAttackDirect1H01_R` Load → Cast). **FP is spent on release**, so a roll during the wind-up cancels it at no cost. A bundle of **3 leafy vines** leaves the staff. They bow apart mid-flight, writhing, then curl back in onto the target (lock-on target, else the nearest foe within 32° of the aim), so the spell reads even from behind. Homing ramps from 210 to 420°/s. **On hit:** a leaf explosion, then **vines burst out of the struck spot**. They stick to it (they ride a moving boss), arch out, coil in and **squeeze** once more (a second hit in 1.6 m), then wither. Light: 72 + 22 squeeze, 14 FP. Casts chain if you press again in the follow-through. |
| **Charged Vine Seeker** | **RT, hold:** a longer gather (`MagicAttackDirect2H01`) that keeps charging while held, for up to 1.1 s. 4–5 thicker vines, up to ×1.9 damage, a bigger burst, 20–26 FP. |
| **Ranged: Verdant Orb** | **LT** raises both hands (`MagicAttackDirect2H02`) and a ball of green energy gathers between them, growing as it readies. **RT** throws it. It's **slow** (17 m/s, versus 34–88 for arrows and bolts) and **slower to cycle** (1.25 s), flies straight with no homing, and is **big and glowing**: a faceted core, two spinning leafy vine rings, a green light that lights the ground it passes, and a trail of motes. **On impact:** a big green flash and burst, 96 direct + 44 splash in 2.6 m. 18 FP. |
| **Special: Wrath of the Grove** | **RB + RT:** the druid roars (`Angry01`) and **swells to 2.2× its size** over 0.65 s, with a little overshoot, leaves thrashing and the camera pulling back. It then **stomps twice**, right foot then left. Each stomp is the kick's knee-up chamber (`AttackKick02_R/_L`, held at 30%) cut into the heavy landing. Every stomp sends a **ring of vines rising out of the ground from the foot**. The ring spreads to 7.5 m at 6 m/s. Wherever its front passes, vines shoot up, writhe and sink back, so you see a rolling band of vines, and the second stomp's ring follows the first like a ripple. Everything the front reaches on the ground is struck once per ring: 72, then ×1.35 on the last stomp (169 total on a dummy). Then the druid shrinks back. 1 special charge, hyper armour throughout. A hit that does land, or a form swap, ends it and the druid eases back to normal size. |

**Tuning** (created once, your edits survive rebuilds): `Data/Equipment/Spell_VineSeeker` (cast time, walk speed, charge, homing, fan, damage, burst), `Data/Equipment/Orb_Verdant`, `Data/Equipment/Special_WrathOfTheGrove` (size, stomps, raise time, ring radius / speed, vine height / life, damage, camera), `Data/Forms/Form_Druid`, `Data/Masks/Mask_Druid`. Fan shape and strand look are on the `VineSeeker` prefab (`fanShare`, `points`, `width`).

**Code map:** `Player/PlayerController.Druid.cs` (new `PlayerState.Cast`, cast / charge / release, target pick, orb aim and throw). Casters get no melee, run, jump or roll attacks: those inputs cast instead or do nothing. `Combat/VineSeeker.cs`, `Combat/VineBurst.cs`, `Combat/DruidOrb.cs`, `Combat/VineRing.cs` (the stomp ring), `FX/LeafSway.cs`. New data types: `SpellData`, `OrbData`, `GrowthStompData` (a `SpecialData`; the special's size is applied as a scale on the player's Visual, `PlayerController.GrowScale`). The druid's leaf puffs use their own `FX_LeafFall` (real leaves) instead of the Shark set's chip squares. `FormData` gained `magic` and `orb`, and `RangedKind.Orb` was added. `FormRig` gained `spellFocus`, `spellGather`, `focusLight` and `leafSway`. `Explosions.Blast` gained `silent` (damage without the fire FX). Builder: `Editor/ElderTreeBuilder.DruidMask.cs` (menu **8c**, part of `BuildAll()` after the Shark set). Model: `Tools/Blender/build_druid_form.py -- <abs Art/Models/DruidMask>` (body, leaves, staff, orb, mask). New FX: `LeafExplosion`, `OrbBurst`, and `FX_SpellGather` (on the staff). New SFX, appended: `SpellGather`, `VineCast`, `VineBurst` (the package's nature-spell vine clips), `OrbCharge`, `OrbFire`, `OrbImpact` (energy blasts, since you asked for an energy ball). **None heard by ear yet.**

**Verified in play mode (AutoPilot):**
- **Light cast:** gather → release → vines fan out and curl into a training dummy (93 = 72 + 22 squeeze).
- **Charged cast:** 5 vines, 151–153 damage, vines burst out of the dummy.
- **Roll during the wind-up:** cast cancelled, FP unchanged (120 → 120).
- **Two chained casts:** 28 FP, 166 damage.
- **Orbs:** thrown, flying and bursting, with the ball re-gathering between the hands.
- **Mask:** pickup → cinematic → card → druid worn in slot 3.
- **Console:** `BuildAll()` and play mode, 0 errors (the one warning is the old `BossEncounter.primaryFelled`).
- **Special:** grow → stomp → ring → stomp → second ring → shrink. Both rings hit the dummy (72 + 97).
- **Shots:** `22`–`27` in `Docs/Screenshots` (`27` is the two vine rings).

**Not verified:** feel on a pad (cast time, walk speed while casting, orb speed), the sounds, walking while casting (the legs layer is wired like the cannon's but wasn't watched), and the full kill → drop path (the debug spawn uses the same pickup).

**Questions:**
1. The control hints panel still says "Light attack / Heavy attack" in every form. Should the hints follow the form?

## 23. Boss: Druid (giant dryad, root feet, topple to hit the face)

**Start it:** pause menu → **Summon Druid** (under Summon Shark), or F1 → row 3. It stands still at the arena edge like a tree with its arms raised, its eyes light up, it tears each root foot out of the dirt, then roars.

Inspired by the "Brr Brr Patapim" meme and the three dryad references, in the PSX dark-fantasy style. It's a giant, about 11 m to the antler tips. The face is bark with Patapim's long, drooping, bulbous nose, a scowling brow, sunken sickly-green eyes and a mouth slit. It has long gnarled arms with twig fingers and two trunk legs. The feet are **splayed roots** (a big toe-root forward, a fan to each side, heel roots behind) instead of big human feet. The whole body is covered in **101 leaf clumps that never stop moving**. They sway on their own, harder while it walks and much harder when it stomps, gets hit or falls, and leaves tear loose on big moments.

| Move | Tell → attack | Counterplay / punish |
|---|---|---|
| Stomp | A root foot rises high over you (it tracks you for ~70% of the tell, weight shifts to the other leg, arms spread), then slams down. 1 stomp, sometimes 2; **3 alternating in phase 2**. | Under the foot: 170, knockdown. Shockwave to 5.4 m: 70, but **only if you're on the ground** (jump it). **Planted** for 0.6 s after. |
| Kick | Draws the near leg back, leaning in over it, then punts through you. 1 kick (2 in phase 2). | A hit (140) **launches you across the arena**. Roll through or step aside. **Off balance** 0.7 s after. |
| Crouch & grab | Sinks low, leans in, both arms rise wide with the fingers spread (0.9 s), then both hands sweep in and down onto you, with a short lunge if you're far. | Roll through it (i-frames make the grab fail). **A miss:** hands thump into the dirt and it's **Stuck** for 1.35 s with its head low, so the face is in reach. **Caught:** it lifts you to its face, crushes you twice (40 each, 3× in phase 2), then hurls you into the dirt (110, knockdown). |
| **Footing → Topple** | Hits on the **root feet** wear its footing down (about 8 clean light hits, fewer with heavies or charged hits). The roots crack and glow ember, the struck knee buckles, and past half it groans and **sways**. Footing regenerates after 4 s without a foot hit. | At zero it wobbles, the feet slide out and it **falls on its back like a felled tree**, face to the sky, for 5.5 s. **Face hits are criticals ×2.6, then ×1.6 on top** (light hits went from ~35 to 150–210 in the test). It pushes itself back up after that. |
| Phase 2 (≤50%) | Sheds leaves and roars. 20% faster, more stomps, kicks and squeezes, brighter eyes, and its footing needs +20 more. | |

Stats on the prefab: 3,200 HP, footing 100, arena radius 15 m. Root hits deal 85% damage because they're tough, but they're how you win. Felling it drops nothing (no `rewardMask` is set yet).

**How it's built**
- **Model** (`Tools/Blender/build_druid.py -- <abs dir>`, exports `Art/Models/Druid/Druid.fbx`): rigid PS1 segments with origins on the joints (pelvis, torso, head, upper arm / forearm / hand ×2, thigh / shin / root foot ×2), plus `Druid_Leaf_<Part>_<n>` clumps (3 cutout cards each, hanging like shingles) whose origin is where they grow. **3,166 tris** (2,560 body + 606 leaf cards). That's over the 2,500 character budget in ART_DIRECTION. It's a giant, and the root feet (338 each) and twig hands (214 each) are where the extra polygons went. Cut the root `sides` or the toe count if it matters.
- **Textures** (`TextureForge`, 128 px, point filtered, no mips): `T_DruidBark` (long vertical plates, black furrows, moss, lichen), `T_DruidRoot` (warmer, knotty, dirt caked), `T_DruidLeaf` (2×2 atlas of hanging leaf sprays, a few dying ones, alpha cutout). Eyes are a dim sickly green (`M_DruidEye`), to tell them apart from the Elder Tree's amber eyes.
- **Animation** (`Enemies/Druid/DruidBoss.cs`) is procedural: feet are **planted in the world and step one at a time** (a step fires when the hip has drifted from its foot, a footfall thuds), and **3D two-bone IK** drives the legs (knees forward) and the arms (elbows back and out). Moves take a foot over (stomp, kick) or set wrist targets. The hips shift over the standing foot, bob with steps, buckle on foot hits and sway once footing is low. The head tracks you. Lying down, a hull of extreme points keeps the body on the dirt.
- **Hit routing:** the root feet and the face (with the nose) have their own hurtboxes with a `DruidPart` (`Enemies/Druid/DruidPart.cs`). It's the nearest `IDamageable`, so `Hurtbox` routes the hit to it and it forwards to the boss with the part. The face reports `IsStaggered` while toppled, so the weapon applies its critical. One blow counts once even if it passes through several hurtboxes (same source within 0.12 s). While toppled, a hit that lands within 1.9 m of the head counts as a face hit even when the shoulder caught the swing first.
- **Grab (player side):** new `PlayerState.Held` (`Player/PlayerController.Grab.cs`). `TryGrab()` fails during roll i-frames. While held, the CharacterController is off and the motor doesn't tick, the boss places the body in its palm every frame, `HeldSqueeze` costs HP (it can kill), and `ReleaseHeld(hit, launch)` throws you as a Slam hit with a launch velocity. `DropHeld()` runs if the boss topples, dies or is sent away mid-hold. Mask swaps are already blocked outside locomotion/aim, so you can't transform in the fist.
- **Builder:** `Editor/ElderTreeBuilder.Druid.cs` → `BuildDruidBoss()` (menu **7c**, part of `BuildAll()` after the Shark). It builds textures, materials, import, the prefab (hierarchy, leaves parented by name, left/right resolved by world position because the FBX conversion mirrors `_L/_R`, palms, hurtboxes, solid shin colliders, hull, lock point) and the scene placement (roster index 2).
- **Sound** (new cues appended to `Sfx`): `WoodGroan` (long door creaks pitched to ~0.55: its roar and strain, no voice), `RootSnap` (cracks pitched down: roots splintering, squeezes), `DeepRumble` (cinematic bass rumble: roar, stomps, the fall). Stomps and footfalls reuse `Slam` / `Footstep` pitched low. **Not heard by ear:** volumes are guesses (0.7–0.8), not loudness-matched like the rest of SoundPicks.
- **AutoPilot** additions: `boss Druid`, `bossmove Stomp/Kick/Grab/Roar/Topple` (Topple knocks it down at once), plus three new general commands: `waitmove X [timeout]`, `viewcam yaw dist height [lookY]` / `viewcam off` (a review camera that follows the focus boss), and `tpboss d` (stand d m in front of the focus boss, negative = behind).

**Verified in play mode (AutoPilot):** intro (dormant, uproot, roar), stalking and stepping, stomp (raise, slam, ring), kick (draw back, punt, launch), crouch-grab both ways (a miss leaves it stuck; a catch goes Held → lift → 2 squeezes → throw → knockdown), real club hits on the root feet draining footing (~12–15 per light hit, shin hits only cost HP), topple onto its back, face crits (~4× body damage), rise, phase 2 roar at 50%, death on its back with the eyes fading. With damage on: stomp −170, squeeze −40, throw −110, kick −140. `BuildAll()` and play mode: **0 errors, 0 warnings**. Shots: `Docs/Screenshots/20_druid_toppled.png`, `21_druid_roar.png`.

**Not verified:** feel with a human on a pad (tell lengths, whether ~8 foot hits is the right count while dodging stomps), the sounds by ear, footing regen pacing, and walking over long distances (it's a slow giant: 2.4 m/s). **Known limits:** like the other bosses it walks through arena props. The grabbed player is a small dark shape inside a big dark fist at night, so it reads mostly through the camera and the squeeze shakes. The pause-menu text for **Shark** still says "three sneakered legs" from before its rework; I didn't touch it.

## 22. Shark boss is a regular shark now (no legs, no sneakers)

- **Model** (`build_shark_boss.py`): the three legs and the sneakers are gone. It's a regular great shark: body, jaw, tail stock and caudal fin, flatter swept pectoral fins, and new small pelvic fins under the rear belly. 1,130 tris. The body was lowered 0.85 m (`DROP`), so it **swims through the air just above the dirt**: the body centre sits at 1.25 m and the belly floats about 0.4 m up. Its bites now land at the player's chest height.
- **Prefab:** `SharkPivotHeight` 2.1 → 1.25, lock point lowered with it, leg hurtboxes removed, `burrowDepth` 3.15 → 2.3 (the fin breaks the surface by the same amount as before). The sneaker textures and materials are still built because the **Shark form** (player mask) still wears its blue running shoes.
- **Animation** (`SharkBoss.cs`): the leg IK and gait are gone. The tail swims all the time, the head sways against the tail, and the body swells slowly up and down. A new `thrash` value lashes the tail hard (stagger, death, roar). A **hull** of extreme mesh points (`SharkBoss.hull`, built by the editor; the pectoral fins are left out) keeps the lowest point on or above the ground. So a raised head plants the tail, a tail slam props the body up, and a flop rests on the flank. This is off while it dives, erupts and belly-flops.
- **Moves reworded for a legless shark:** the sprint warning is two tail slaps in the dirt (thump and dust) instead of the sneaker scuff. The roar rears up onto its tail. The tornado coil grinds its belly (skid) instead of squealing. "Stranded" and "Landed" lie on the dirt. The stagger and death thrash the tail instead of pedalling. The boss no longer plays `SneakerSqueak` (the Shark form's tornado still does).

**Verified in play mode (AutoPilot, god mode):** the intro (fin, eruption, flop, roar), hovering stalk, bite, tail slam, leap and landing, stagger on its side and death lying flat all look right in screenshots. `BuildAll()` and play mode: 0 errors, 0 warnings. **Not verified:** the sprint and tornado on camera, and how the new hit heights feel on a pad.

## 21. Audio layers, music, footsteps in every form

- **Layers and a mixer:** `AudioManager` mixes in layers (Music, Ambience, SFX, UI, Footsteps). Each has a volume, a group in the new `Assets/ElderTree/Audio/ElderTree.mixer` (made once by `Editor/GameMixer.cs`, then yours to edit in the Audio Mixer window) and a voice priority. The boss engine and dig loops route to SFX.
- **Sounds stack instead of cutting each other off:**
  - The old pool took the next voice round-robin, so a burst of footsteps and swings could cut a roar, an explosion or a sting mid-play.
  - It's now 40 voices that take a free voice first. They respect caps (6 per cue, 4 footsteps, 6 UI) and otherwise steal the voice with the least left to play: footsteps first, then SFX, then UI.
  - The project's real-voice limit went from 32 to 64. In a 160-play flood test, YOU DIED and an explosion both kept ringing.
- **Music:** the explore track (`music_misty_woods_calling`) plays in the arena and crossfades to the boss track (`music_epic_fallen_empire`) when a fight starts. It falls silent under GREAT ENEMY FELLED, then returns. Loops crossfade before each track's fade-out tail. The pause menu has new **Music volume** and **Effects volume** settings.
- **Footsteps after transforming:** `FootstepFX` now follows whichever animator the controller drives every frame and re-finds the foot bones if the rig changed or was hidden. Tested through the real slot keys: the tree, alligator, shark and back to the tree all play about 9 steps per 2.7 s of walking.
- **Footsteps 30% quieter:** cue volume 0.69 → 0.48.
- `AudioManager.Played` (event per one-shot) and `ActiveVoices` are there for debugging.

**Verified in play mode:** the above, music crossfades both ways, 0 errors. **Not verified by ear:** the music choice and level, and the overall mix.

## 20. Audio feedback 2: dark UI, physical specials, footsteps that actually fire

- **UI sounds match the game:** the bright app-style UI clips are gone. Menus (F1 debug, pause, title flow) move with a dry switch click, open/confirm with a door latch and close with the latch shutting. Out-of-mana is a locked door rattling, and lock-on is a small metal clink.
- **Shark special (Shark Tornado) and spirit:** new `Sfx.BladeRing` (a blade being drawn) replaces the magic charge on spirit spend, spirit level-up (plus a blade whoosh) and the Tornado wind-up. The spin's turns use `BladeWhoosh` and the weapon-spin whoosh, and the old fan whoosh is gone. The Tornado wind-up's "squeak" (`SneakerSqueak`, shared with Shark) is now a rubber-sole scuff, not a squeaky toy.
- **Alligator special (Sky Bombardment):** new `Sfx.GroundGrind` (stone grinding) on the crouch. The thrown hammer and Crocodile's falling bombs (`BombWhistle`) are a deep incoming flyby instead of a slide whistle. The impact adds `RockBreak` on top of the slam and the explosion.
- **Charged heavy** (all forms): the charge is a leather grip tightening, and the release is a deep whoosh, replacing the magic charge and energy blast.
- **Footsteps fixed:** `FootstepFX` used a fixed 0.105 m foot height and the Elder Tree's planted ankle sits at ~0.11–0.13 m, so steps almost never played. It now learns the planted height per rig (re-learned on mask swaps) and plays a bit louder.
- `Sfx` gained `BladeRing` and `GroundGrind` (appended, so serialized cue ids are unchanged). The `Comedy_Cartoon` and `User_Interface_Menu` folders are no longer used; their clips' import settings were reverted.

**Verified in play mode (AutoPilot):** footsteps fire continuously while walking; F1 opens and closes with the latch sounds; Sky Bombardment plays GroundGrind → flyby → Explosion + Slam + RockBreak; Tornado plays BladeRing → scuff → spin whooshes + blade hits; 0 errors. **Not verified by ear.**

## 19. Audio feedback: quieter bed, no human voices, original cutscene sounds back

- **Ambience:** the night-crickets bed was loud and distracting. It is now a soft low wind (`wind_general_soft_low_loop_02`) at 0.3, about 9 dB under the previous bed (`SoundPicks.AmbienceVolume`).
- **No human voices:** everything from `Voice/*` and the human-performed `Animal_Impersonations` is gone. PlayerHurt is a hollow wooden thud (`Doors/door_old_wooden_close_thud`), JawSnap a lid snapping shut (`Doors/small_box_close`; the comedy bite clips were mouth noises).
- **Transformation cutscene uses the original sounds again:** MaskReceived, MaskOn, MaskScream, Transform and the form roars (CrocRoar, SharkRoar, which the cutscene plays) use the synthesized clips restored to `Assets/ElderTree/Audio` (same GUIDs and import settings, old volumes). The bosses use the same roar cues, so their roars are the originals again too. `SoundPicks.Own(...)` loads them.
- Package clips that are no longer used had their import settings reverted to the package defaults.

**Verified:** 0 errors; in play mode all 55 cues resolve (112 package clips + 8 own) and the wind bed plays at 0.3. **Not verified by ear.**

## 18. Real audio: everything now comes from the Gamemaster Audio package

- **Placeholders gone:** `SfxForge.cs` and all 95 synthesized clips in `Assets/ElderTree/Audio` are deleted. Every one of the 55 `Sfx` cues, the night ambience bed and both boss loops (Crocodile engine, Shark dig) now play clips from `Assets/Gamemaster Audio - Pro Sound Collection` (123 one-shot clips + 3 loops).
- **Sound design lives in one table:** `Editor/SoundPicks.cs` maps each cue to its package clips, volume, pitch range, spatial blend and min interval. Change a line there and run **Elder Tree/5. Build Audio** (also part of `BuildAll()`).
- **Package map:** `Editor/GamemasterAudio.cs` has folder constants, `Load`, `Family` (every variation of a family) and the import settings for used clips (mono, Normalize off, Vorbis 0.7). `Docs/AUDIO.md` has the cue table, the catalog by category with a shortlist for upcoming work, and `Docs/audio_package_families.csv` lists all 1,349 families with variation numbers and lengths.
- **Mix carried over:** cue volumes were set from measured loudness against the old mix (every cue within 3 dB). Ambience bed 0.32 → 0.5, Crocodile engine 0.85 → 1, Shark dig 0.8 → 1, since those package loops are quieter.

**Verified:** 0 compile errors; in play mode all 55 cues resolve (no empty or missing clips), firing every cue starts voices, the ambience loop plays; no asset references the old clips. **Not verified by ear:** the picks were chosen by name, length and loudness. First to audition: Knock (a woody impact thunk; the pure wood-block knocks are ~8 dB quieter), CrocRoar (bear roar), SharkRoar (walrus bark), LockOn, Title.

## 17. Long sword pass 2: new left-to-right light, a real iai, blade roll

- **Light 2 (left-to-right)** is now **Light 1 mirrored**: the same Attack2H01 kesa on a humanoid-mirrored animator state (`Sword_L2`, `mirror = true`), so it answers Light 1 stroke for stroke (Light 1 ends low left, Light 2 low right, same heights, same off-hand IK gap of 0.35 m). The mirrored hand turns the blade over, so it uses `bladeRoll` 120° (edge lead 0.56; unrolled it was −0.28). Moveset v5. Chain: kesa right→left, mirrored kesa left→right, thrust, rising right→left. (The dual-wield backhand and the TreeChopping02 cut tried before are gone.)
- **Iai rebuilt** as a **stance + draw**. The hand settles on the hilt at the left hip with the blade sheathed along the leg (UnsheatheHips01_R held at 0.5). A tap holds it for 0.2 s; holding heavy keeps the stance and charges it (up to ×1.8, with a squash and rumble), and roll cancels it. On release the blade is drawn straight up over the shoulder (a 0.07 s cross-fade) into AttackPolearm02's cut down across with a 2.2 m lunge. The old draw was the pack's everyday unsheathe: upright, arm only, with the blade travelling flat-side first so its curve bent sideways (edge lead 0.13).
- **Heavy chain:** Iai → **Helm-splitter** (Attack2H02, straight overhead cleave) → Kesa from the upper right → Spirit Roundslash.
- **Blade roll per swing:** `AttackData.bladeRoll` turns the sword about its own axis during that swing (blended in over the wind-up) so the edge leads the cut. Values were measured on the rig by sweeping the roll: mirrored Light 2 +120° (0.56), helm-splitter 180° (0.99; that slam swings spine-first), upper-right kesa +10° (0.89), the iai cut and run attack 0° (0.99).
- New AttackData fields: `bladeRoll`, and the stance block `stanceState`, `stanceNorm`, `stanceTime`, `drawFade` (any attack can use them). `SharkSwordMoveset` is v3. `PreviewRenderer.RenderFormSheet` gains `weaponRoll`.

**Verified:** front renders on the shark rig with the rolls applied; in play mode the heavy chain ran Iai (held, CHARGED 125) → Helm → Kesa R → Roundslash and the light chain ran 1 → 2 → 3 → 4. 0 errors after `BuildAll()`. **Not verified by hand:** the feel of the stance timing and the charge on a pad.

## 16. Shark Mask adjustments: head, sword edge, katana moveset, spin variety, lock-on while aiming

- **Head rebuilt** (`build_shark_form.py`): one tapered great-white head that flows out of the neck (no neck step), a closed conical snout, slate on top and pale underneath (the old countershading ran side to side), an underslung jaw hanging about 10° open with a dark mouth, two rows of big triangular teeth (larger toward the front), small flush eyes, nostril slits. The horn-like brow spikes are gone. Body is 2,042 tris.
- **Sword:** the cutting edge (pale steel) now faces out and leads every cut. Measured on the shark rig inside each hit window, edge-vs-motion is 0.89 to 0.98 for the kesa, backhand, rising slash, right kesa, roundslash and run attack (the thrust leads with the point). The dorsal-fin hook near the tip is removed. The spine teeth are 10% bigger.
- **Light combo alternates direction:** kesa right→left (Attack2H01), **backhand left→right** (AttackDW02, one-handed), thrust (AttackPolearm01), rising right→left (Attack2H03), then loop.
- **Heavy combo is katana work, with no hammer clips:**
  1. **Iai draw-cut** (UnsheatheHips01_R): the hand drops to the hilt with the blade sheathed back along the left hip, then the sword is drawn low and out to the right while lunging in. **Hold heavy to stay in the stance and charge** (up to ×1.8). One-handed: the off hand stays at the hip.
  2. **Kesa from the upper left** (TreeChopping02).
  3. **Kesa from the upper right** (TreeChopping01): the two cuts cross in an X.
  4. **Spirit Roundslash** (AttackPolearm04): a crouched wheel of the blade while the body turns 360° clockwise with the cut. A spirited hit raises the gauge level.
  `SharkSwordMoveset` is now v2 (the builder upgrades older assets once; later edits survive). New `AttackData.oneHanded` lets the off hand leave the grip for a swing.
- **Shark Tornado varies through the spin:** turn 1 low (blade at the knees), turn 2 rising (blade at the waist, body lifts 14 cm), turn 3 airborne (blade overhead, 50 cm off the ground, leaning in), turn 4 crashes down (landing dust and squash) into the wide finisher. Each turn leaves its own ring of slash at its height. Tune it in `PlayerController.spinTurns` (pose state, frame, lift, lean per turn).
- **Lock-on while aiming:** raising any ranged weapon (bow, cannon, crossbow) drops the lock so you aim freely with the crosshair. Lowering it re-locks the same target if it's still valid and in range. Pressing lock-on while aiming cancels the re-lock.
- Tools: `PreviewRenderer.RenderFormSheet(file, clip, modelPath, weaponPath, …)` renders any form with its weapon and the two-hand IK (`SpawnForm`). The alligator's `RenderCrocSheet` / `SpawnCroc` now call it.

**Verified:** close renders of the head and of each new move on the shark rig; in play mode the heavy chain runs Iai → Kesa L → Kesa R → Roundslash → Iai (the roundslash raised the spirit level), the light chain runs Light1 → backhand → thrust, the spin changes pose, height and lean per turn, and the lock goes off when LT is raised and comes back on release. Console: 0 errors. **Not verified:** how the iai charge and the crossing kesa cuts feel on a pad. The iai draw and the upper-left kesa travel partly flat-side first (edge-vs-motion 0.13 and 0.57), as the pack clips swing them.

## 15. Shark Mask (Shark reward)

**Reward:** felling Shark drops the **Shark Mask** beside the wreck (only if you don't own it yet). The first pickup plays the same Majora's Mask cinematic as the Alligator Mask, with deep-sea vortex colours and the Shark's "tra-la-la" roar, then the **SHARK MASK** card. Afterwards it's **slot 2 / D-pad →**. Rewards are now per boss: `BossBase.rewardMask` (Shark = Shark Mask; Crocodile still uses `BossEncounter.rewardMask`). If several bosses fall in one fight, each drops its own mask.

| Shark form | What it does |
|---|---|
| Body | `SharkForm.fbx`, humanoid shark, 1,960 tris, **same skeleton as the Elder Tree** (all pack clips work). Countershaded slate hide and pale belly, tall swept dorsal fin, gill slits, blunt head with an underslung grin of serrated teeth, pectoral fins sweeping off the forearms, crescent caudal fin, a shark-jaw pauldron, and the Shark's worn blue running shoes (plain stripe, no brand). 4% faster, 5% longer roll, no damage reduction. |
| **Shark Long Sword** (Monster Hunter long sword) | Two-handed nodachi: rayskin grip, jaw-bone guard ringed with teeth, tooth pommel, curved blade with a saw of shark teeth on the spine. Long reach (hitbox to 1.58 m). Every swing leaves a **crescent slash** that hangs in the air and drifts out as it fades (`FX/SlashArc.cs`), and hits throw cut streaks. **Light:** overhead slash → thrust → rising slash (loops). **Heavy:** Spirit Blade I → II → III → **Spirit Roundslash** (the body turns a full 360°). **Run attack:** lunging thrust. **Roll attack:** fade slash (cuts while stepping back). |
| **Spirit gauge** | Shown under stamina when the sword is out. Hits fill it. Heavy (spirit) attacks spend 22 for ×1.25 damage and a red-tinted slash. A **spirited roundslash that lands raises the gauge level** (white ×1.05 → yellow ×1.1 → red ×1.2, shown by the pips and the bar colour). Each level lasts 45 s, then drops one. The gauge drains if you stop hitting for 3 s. |
| **Cuts vines** | Blade hits carry `cutPower`. Vines (`World/Cuttable.cs`) are cut at the height the blade meets them: the free part drops and tumbles, hanging stubs snap back up, leaves burst. Once 55-60% of the strands are gone the blocking collider opens. Club, hammer, arrows, bolts and explosions only rustle them. |
| **Shark Crossbow** | Crescent tail-fin prod, hide-wrapped stock, a shark jaw around the bolt exit, side crank, fin sight. Hangs on the right thigh (the dorsal fin owns the back) and the sword goes to the left hip while aiming. LT raises it (Rifle aim clip), RT fires **at once** (no draw), then the string is cranked back with the Rifle reload clip: **1.45 s per bolt** (the bow cycles in about 0.6 s). Bolts: 88 m/s, flat flight, **92 damage / 32 poise every shot** (the bow tops out at 50 at full draw), 12 mana. The loaded bolt is visible in the groove only once it's cranked in. |
| **Shark Tornado** (RB + RT) | Coil, then 4 turns in 1.25 s with the blade held level, drifting with the stick or toward the lock target. Each turn cuts everything within 3.3 m once (36 dmg) and leaves a ring of slash. The last turn is a 4.1 m finishing cut (95 dmg, short slow-mo). It also clears vines. 40 mana, hyper armour. |

**Vines in the arena:** a **vine curtain** hangs from a mossy lintel in the second gap of the wall ring (the one opposite the cracked wall), and three **bramble thickets** grow in the yard. F1 → "Restore breakables + vines" regrows them.

**All tuning is in ScriptableObjects** (created only when missing, so your edits survive rebuilds): `Forms/Form_Shark`, `Equipment/Melee_SharkLongSword` (slash colours, cut width, spirit gauge numbers), `Equipment/Crossbow_Shark`, `Equipment/Special_SharkTornado`, `Masks/Mask_Shark`, `SharkSwordMoveset` (attack timings, `spinDegrees`, `levelsSpirit`). New data types: `CrossbowData`, `SpinSlashData`, and `SpecialData` (shared base of the specials, `SpecialAttackData` now derives from it). `FormData` gained `crossbow`, `roar` / `roarPitch`.

**Debug:** F1 lists a pickup row for each boss's mask (Alligator, Shark). Autopilot: `wear shark|alligator|none` (instant form swap), `spirit <level>` (fills the gauge).

**Code map:** `Player/PlayerController.Shark.cs` (spirit gauge, slash colours, crossbow fire/reload, spin special), `PlayerController.Form.cs` (shouldered ranged path now serves cannon and crossbow; special dispatch by type), `FX/SlashArc.cs`, `World/Cuttable.cs`, `CannonRig` (optional `loadedRound`, eases off the aim lock while reloading), `Editor/ElderTreeBuilder.Shark.cs` (menu **8b**, part of `BuildAll()` right after the Alligator set). Models: `Tools/Blender/build_shark_form.py -- <abs Art/Models/Shark dir>` (body, sword, crossbow with LoadedBolt + Muzzle, bolt, mask, vine segments, lintel, root mound). New animator states (all Human Mega pack): `Sword_L1-3`, `Sword_H1-4`, `Sword_Run`, `Sword_Dodge`, `Sword_Spin` (2H / Polearm clips), `CrossbowAim/Shoot/Reload` (Rifle clips). New SFX: blade whoosh / hit, vine cut / rustle, crossbow fire / crank, spin whirl. New FX: `SlashHit`, `LeafBurst`.

**Verified in play mode** (autopilot, god mode): sword light chain (135 dmg on a dummy) and spirit chain into the roundslash (518 dmg, gauge reached level 1), crescents visible on every swing, spin special (246 dmg on one dummy, level horizontal rings), two crossbow bolts (186 dmg) with the reload animation between them; light slash + heavy + spin cut all 25 strands of the curtain and the shark walked out through the gap; Shark killed → Shark Mask rose by the wreck → full cinematic → shark form worn, slot 2 owned; spirit HUD bar and pips. Console after `BuildAll()`: 0 errors, 0 warnings.

**Not verified:** feel on a real pad (timings, crossbow reload length, spin drift), the keyboard path, the thickets (only the curtain was cut in the test), and close-up hand placement on the crossbow during the reload clip. Sword hit windows reuse the alligator's measured 2H / Polearm windows (same clips, same skeleton), not a fresh `AnalyzeCrocSwing` pass on the sword.

**Questions:**
1. The spirit gauge levels up only on a spirited roundslash that lands (as in Monster Hunter). Do you want a Foresight Slash (counter) too?
2. The vortex in the cinematic still goes magenta at its peak (the hue-shift effect runs over the mask's colours). Do you want it to stay in the deep-sea blues for the shark?

## 14. Boss: Shark

**Start it:** pause menu → **Summon Shark** (new entry under Summon Crocodile), or F1 → row 2. It arrives underground: the dorsal fin circles you once, it erupts, belly-flops and screams on its back sneaker.

A scarred slate shark on three legs in worn, mud-caked blue sneakers (no brand marks: a plain side stripe and a pale toe cap). It's a ground boss. Every attack is announced by the body, with no ground markers.

| Move | Tell → attack | Counterplay / punish |
|---|---|---|
| Sprint (run through the arena and bite) | Scuffs its back sneaker twice (squeak, dust), crouches, then sprints at you with limited homing; jaws open as it closes, then a lunge bite. Runs through, skids round, goes again. 2 passes (3 in phase 2). Body contact also hurts. | Roll through the lunge. **Winded** for 1.4 s at the end. |
| Bite combo | Rears its head, jaws wide, then snaps forward. 2 bites (3 in phase 2). | Roll sideways. |
| Tail whip | You're on its flank or behind it: it turns away with the tail cocked, then whips round 215°. | Back off or roll toward the head. |
| Tail slam | You're behind it: the nose dips, the back leg lifts, the tail rises high and crashes down (ring + debris). | Leave the line behind it. |
| Shark tornado | You hug it or keep hitting it (pressure builds): it coils with the sneakers squealing, then spins 3.5 turns (5 in phase 2) while drifting at you. Multi-hit. | Run. **Dizzy** for 1.5 s after. |
| Spin leap | Mid range: a deep crouch, then a spinning leap that belly-slams where you were heading. | Roll out. **Landed** for 0.85 s. |
| Burrow | Rears up and dives nose first. Only the fin cuts through the dirt (dust trail, dig rumble), circling you, then it cuts in. The fin slips under and **the ground boils** where it will come up (0.78 s, 0.62 in phase 2). It erupts jaws first, nose to the sky, then belly-flops. Twice in phase 2. Can't be hit while underground. | Move off the boiling spot. **Stranded** for 1.5 s after the flop. |
| Stance break | Flops onto its side with the sneakers pedalling: 3.4 s critical window. | |
| Phase 2 (≤50%) | Rears up and screams; 20% faster, more passes, bites, spins and eruptions. | |

Stats on the prefab: 2,600 HP, 130 poise, arena radius 15 m. The walls have gaps, so the boss's limit stretches to follow a player who slips outside (up to 2.5× the radius). Otherwise it couldn't reach you and you could wait it out. Felling Shark alone doesn't drop the Alligator Mask (that stays Crocodile's reward); it drops the Shark Mask (§15).

**Animation is procedural** (PS1-style rigid segments, no skeleton): a three-beat gait drives **two-bone IK** on each leg (pivot space, knee forward), so the sneakers stay on the ground at any body height; feet stay flat and lift their toes in the swing. The tail swims side to side with speed. Jaw, tail pitch and yaw, body pitch, roll, lift and burrow sink are pose targets that each move sets, smoothed in `LateUpdate`.

**Shared boss base:** `Enemies/BossBase.cs` is what the encounter, boss bar, F1 roster and autopilot use (`DisplayName`, `MaxHealth`, `StateLabel`, `Damaged` / `Felled`…). `CrocodileBoss` now derives from it (its fields are unchanged), and `BossEncounter.bosses` is a `List<BossBase>`. To add a boss: derive from `BossBase` and add it to the list (`PlaceBoss` → `PlaceSharkBoss` shows how). `HUD.SummonBossRequested` is now `Action<int>` (roster index).

| Piece | Where |
|---|---|
| Model (1,928 tris: body 682, jaw, 2 tail segments, thigh/shin/sneaker × 3) | `Tools/Blender/build_shark_boss.py -- <abs dir>` (exports straight into `Art/Models/SharkBoss`) |
| AI, gait + IK | `Enemies/Shark/SharkBoss.cs` |
| Textures (scarred hide, pale dirty belly, mesh-weave sneaker, tread sole), materials, prefab, hurtboxes on every bone, scene | `Editor/ElderTreeBuilder.SharkBoss.cs` → `BuildSharkBoss()` (menu **7b**, part of `BuildAll()` right after `BuildBoss`) |
| SFX: "tra-la-la" three-syllable gargled roar, sneaker squeak, burrow burst, seamless dig loop | `SfxForge` (Shark section), cues `SharkRoar`, `SneakerSqueak`, `Burrow` |
| Autopilot | `boss Shark` spawns it and makes it the focus of `bossmove Sprint/Bite/TailWhip/TailSlam/Spin/Leap/Burrow`, `bosshp`, `lockboss`, `bossaway` and `log` |

Verified in play mode with the autopilot: intro, every move (forced and natural), bite, lunge, spin and eruption hits landing, stance break, phase 2, death, pause-menu summon, the F1 roster, no mask drop on a solo kill. Console: 0 errors, 0 warnings. Shot: `Docs/Screenshots/19_shark_stranded.png`.

**Not verified:** how fair it feels with a human on the pad (roll timing against the lunge and the eruption tell). All tells and windows are fields or constants at the top of each move, so they're easy to tune. **Known limits:** like Crocodile, it runs through arena props. The legs don't splay sideways (IK is in the sagittal plane only), and with three legs the turn-in-place step is a scurry, not a pivot.

## 13. Adjustments: grounded roll, two-handed hammer, heavy chain, special camera

- **Roll** now plays the pack's **Roll01** (the in-place version). It used to play Dodge01, a sidestep, while the whole model spun 360° around a pivot 1 m above the ground, which is why it floated. The procedural spin is gone. The character's travel follows the clip's own root motion (`Roll01 [RM]` RootT.z, as a table in `PlayerController.Dodge.cs`): a fast push-off, then the travel stops once the feet are back under the hips. Roll length is 0.8 s and plays the clip from 2% to 80% (`rollClipRange`). I-frames are unchanged. The backstep keeps Dodge01. This applies to both forms.
- **Two hands on the hammer, always.** The alligator now has its own override controller (`Animation/ElderTree_Croc.overrideController`): the idle is **CombatIdle2H01** and the guard is **Parry2H01**. A new arms-only layer (`TwoHandArms`, mask `M_Arms`) keeps the 2H hold on the arms during walk, run and jumps. The hammer is gripped like the pack's own 2H weapons. The builder reads HumanM's `B-handProp.R` prop bone on the same CombatIdle2H01 frame and transfers that grip to the alligator's hand (`CalibrateHammerGrip`). **`TwoHandGrip`** (new) then pins the left fist to the shaft after the animator, with two-bone IK on both arms. The alligator's wider shoulders leave its left fist about 35 cm off the handle, so the right hand also pulls the hammer in, by at most 18 cm. Each clip keeps its own hold: the 2H clips stack the hands, while the Polearm and Mining clips slide the left hand up the shaft. Measured after IK: the fist stays within 1 cm of the shaft in every hammer clip (7 cm for one instant of the leaping finisher). The grip lets go during rolls, hits, the cannon, the throw and transformations.
- **Hammer moveset v2** (`CrocHammerMoveset`, all pack clips, with windows measured on the alligator by `PreviewRenderer.AnalyzeCrocSwing`):

| | Clip | Notes |
|---|---|---|
| Light 1 | Attack2H03 | low sweep; the hit window opens **0.16 s** after the press (was ~0.73 s) |
| Light 2 / 3 | Attack2H01 / Attack2H02 | diagonal / wind-round ground slam |
| **Heavy 1** | Mining01 (overhead) | chargeable at the top, ground slam |
| **Heavy 2** | AttackPolearm03 | chargeable, deep crash down |
| **Heavy 3** | Attack2H04 | leaping finisher (not chargeable), 3 m slam |
| Run / Roll attack | AttackPolearm02 / AttackPolearm01 | two-handed lunge / thrust |

  The v1 heavies reused the club's heavy states, which the lights also played, so the hammer had no heavy chain of its own. `Moveset.version` is new: the builder rewrites the combos only when the asset is older than `CrocMovesetVersion` (2). Your future edits to the asset still survive rebuilds.
- **No weapon glow:** charged heavies and the Sky Bombardment hang no longer light the weapon (emission and the tip flash are removed). A charge now reads through the charge sound, the FOV punch and a rumble on release.
- **Sky Bombardment camera:** at the top of the leap the camera takes over (`CameraDirector.FocusOn`). It pulls back 2.6 m, rises to 24°, and turns to frame the impact point between you and the blast. Look input is ignored while it holds. It lets go 0.9 s after the blast (`ReleaseFocus`) and eases back, and the stick works again right away. Tune it in `Special_SkyBombardment` (Camera section). If the special is interrupted, the camera returns after 0.35 s.

**Verified** (play mode, autopilot, god mode, alligator forced on): idle, walk and run with both hands on the shaft (grip gap ≈ 0); L1 → L2 → L3 and H1 → H2 → H3 chain; ground blasts on the heavies; roll on both forms (no spin, 3.8 m of travel, front-loaded); the special's camera pulls back to 7.2 m, rises to 24°, holds on the blast (all three dummies hit), releases, and then the right stick turns the view again. Console: 0 errors, 0 warnings. **Not verified by hand:** how the timings feel on a real pad, and the guard pose with the 2H parry. The preview renders are too low-res to judge the finger wrap closely.

## 12. Alligator Mask (Crocodile reward) + feedback pass

**Reward:** felling Crocodile drops the **Alligator Mask** beside the wreck (only if you don't own it yet). Walk into it to pick it up. The first time, a Majora's Mask–style cinematic plays: the mask is raised to the face and clamps on, then the world drops away into a churning vortex (only the body is drawn) while the body screams and flickers faster and faster between Elder Tree and alligator in hard camera cuts (face, low spin, overhead, profile), with bone-scale body horror, chromatic aberration, lens warp and hue shift. A white-out follows, the alligator roars, and an **ALLIGATOR MASK** card shows the controls. Skippable after 2.5 s (B / Esc / A). Ownership is saved in PlayerPrefs (`ElderTree.Masks.Owned`).

**Masks:** slots on **1-4 / D-pad ↑ → ↓ ←** (alligator = slot 1 / ↑). Press a slot to put the mask on (a quick 0.6 s hand-to-face transformation, invulnerable), press it again to return to the Elder Tree. Empty or unowned slots shake in the HUD's mask strip (above the equipment cross).

| Alligator form | What it does |
|---|---|
| Body | `CrocForm.fbx`, humanoid alligator, 2,548 tris, **same skeleton as the Elder Tree** (all pack clips and sockets work), PS1 rigid skinning. Croc hide, pale belly scutes, toxic eyes, leather aviator cap and goggles, riveted bomber-metal pauldron, bomb bandolier, tail with a scute crest. Takes 15% less damage and ignores light flinches; 6% slower, shorter roll. |
| Crocodile Hammer | Drop-bomb head with a toothed croc nose. 3-hit light chain + 2 chargeable heavies on the pack's 2H clips. **Every swing that connects explodes once**, whether it hits an enemy, an obstacle, or the ground (overheads and slams). Breaks obstacles. |
| Crocodile Cannon | Engine-nacelle cannon with croc jaws. LT raises it (Bazooka clips; the spine pitches to the aim and the barrel is aimed at the crosshair every frame), RT fires a shell that explodes. 1.5 s reload (the crosshair closes as it reloads, gold when ready), 62 m/s, 140 m range, 95 direct + 60 blast. 22 mana. |
| Sky Bombardment (RB + RT) | Crouch, leap 5.5 m, hang, hurl the hammer down at the lock target (or 6 m ahead): 6.5 m blast (260 dmg), secondary pops, slow-mo, then the hammer flies back. 1 special charge. Hyper armour while it runs. |

**All tuning is in ScriptableObjects** (`Assets/ElderTree/Data`). The builder only *creates* them when they are missing, so your edits survive rebuilds:
`Forms/Form_ElderTree`, `Forms/Form_Alligator` (loadout + body handling), `Equipment/Melee_ElderClub`, `Melee_CrocodileHammer` (explosion radius / damage, break power), `Bow_Elder` (mana per arrow, draw, flight, damage, lead), `Cannon_Crocodile`, `Special_SkyBombardment`, `Masks/Mask_Alligator` (cinematic colours, card text), `CrocHammerMoveset` (attack timings; clip lengths are refreshed on build). Note: `ElderTreeMoveset.asset` is still rewritten by `BuildMoveset()` as before.

**Breakables:** a cracked wall plugs one gap in the arena ring and three boulders sit around the yard (`World/Breakable.cs`, prefabs in `Prefabs/Breakables`). Only blows with `breakPower ≥ requiredPower` shatter them into tumbling chunks: the hammer, cannon shells and Sky Bombardment. The club and arrows clank off with sparks.

**Debug (F1, now "BOSSES & TESTS"):** besides the boss roster, **Alligator Mask (pickup)** spawns the pickup 3 m ahead (it plays the cinematic if the mask isn't owned), **Forget all masks** resets ownership and returns you to the Elder Tree, and **Restore breakables** puts the obstacles back.

**Feedback addressed:**
- **Bow precision:** an unreachable aim point (open sky, or too far for a weak draw) used to fall back to a **45° lob** over the crosshair. Now the arrow flies straight at the point, and open sky aims 60 m down the view ray. While locked on, arrows **lead moving targets** (velocity tracked, iterated on flight time) unless you steer the lead offset yourself. A shot that enters a hurtbox always lands, even when it misses the mesh-ellipsoid test that decides where it sticks (it used to pass through wings and thin parts). Arrow speed went from 22-60 to 34-72 m/s.
- **Boss too easy:** the red ground rings are gone. **Bombs cast a shadow**: a dark soft blob under the falling bomb that tightens and darkens as it comes down. That and the whistle are the only warning. Precision strikes lead you harder and, in phase 2, drop a second bomb where you stand. **On the ground** the croc now fights with body-language telegraphs, not markers: a bite combo (rears up with jaws gaping, then lunges; 2 bites, 3 in phase 2), a wing sweep at a flank (turns away, cocks the wing, whips round), a tail slam behind (the nose dips so the tail rises, then it crashes down), a propeller spin when you hug or spam it (crouches as the props scream up, whirls 1.5 turns, then stays dizzy as a punish window), a hop slam at mid range (bounces onto you and shakes bombs loose), and a bomb belch at range (rears back and lobs a spread). The grounded window is 9 s.
- **Special = light + heavy together** (RB + RT within 75 ms on a pad; single presses wait that long before they count). Y no longer does anything. Keyboard keeps Shift + RMB.
- **Block on LB:** guard was already bound to LB on the pad (Left Alt on keyboard) and nothing changed. See question 1.
- **Mana instead of ammo:** FP became **mana** (blue bar). It regenerates over time, and every spend stops regeneration for **2 s** before it resumes. Arrows (7) and cannon shells (22) cost mana. When you don't have enough, you hear a dry click and the bar blinks. (Specials no longer use mana: see **Special charges**.) The equipment cross shows the cost per shot (◆ 7 / ◆ 22).

**Code map:** `Runtime/Equipment/*` (SO types), `Runtime/Masks/` (`MaskSystem`, `MaskPickup`, `MaskCinematic`, `FormRig`), `Player/PlayerController.Form.cs` (form swap, hammer blasts, cannon, Sky Bombardment, quick transform, cinematic hold), `Player/CannonRig.cs`, `Combat/Explosions.cs`, `Combat/CannonShell.cs`, `World/Breakable.cs`, `UI/HUD.Masks.cs`, `Editor/ElderTreeBuilder.Masks.cs` (menu **8. Build Alligator Mask set**, part of `BuildAll()`; note the new order: Boss → Mask set → Prefabs), boss AI in `CrocodileBoss.cs` (grounded melee section). Models: `Tools/Blender/build_croc_form.py -- <abs out dir>`, then copy the 7 FBX into `Art/Models/Croc`. New SFX in `SfxForge` (deflect, rock break, cannon, mask on, scream, transform swap, mana empty, mask fanfare). New animator states, all from the Human Mega pack: SpecialHold/Throw (ThrowBigRock01), CannonAim/Shoot (Bazooka_Aim01), MaskDon (Drink01_R), MaskScream (Pain01), MaskRoar (Angry01).

**Verified in play mode** (autopilot, god mode): pickup → full cinematic → alligator; the hammer combo and charged heavy explode on the dummies; the cannon fires, explodes and costs 22 mana; Sky Bombardment rises to 5 m and its blast hits all three dummies; mana resumes after the 2 s pause; D-pad ↑ swaps back to the Elder Tree; the club clanks off a boulder and the hammer shatters it; the grounded croc chains bites with the rear-up telegraph; bomb shadows show on the ground. Console: 0 errors, 0 warnings. **Not verified:** the full kill → drop-at-the-wreck path (the debug spawn uses the same pickup), every grounded move in turn (only bites were captured), the keyboard chord, and how the difficulty feels by hand.

**Questions:**
1. **Block on LB:** it was already LB on the pad. Did something else feel wrong (for example guard not working while locked on or right after aiming), or did you mean the keyboard (currently Left Alt)?
2. On keyboard, should the special also be LMB + RMB? It's still Shift + RMB, because RMB alone raises the bow.
3. Mask ownership persists between sessions (PlayerPrefs). Is that what you want, or should it reset each run until there's a save system?

## 11. Animation: Human Mega Animations Pack is the source of truth

All player motion now comes from **Kevin Iglesias / Human Mega Animations Pack** (`Assets/Kevin Iglesias/Human Animations/Animations/Male`). Don't mix in other packs: the ExplosiveLLC jump/fall/land were the last outside clips and are gone.

**Rig retargeted onto the pack's HumanM skeleton** (`Tools/Blender/build_elder_tree.py`, 2,264 tris, 51 bones):
- Joint heights and segment ratios follow `HumanM_Model` × 0.95: hips 0.93, spine 1.01, chest 1.20, neck 1.455, head 1.525, shoulders raised from 1.25 to **1.38** (they used to sit inside the trunk, so pack poses with raised arms buried them). Shoulders stay wider than HumanM (0.30 vs 0.19) so the arms clear the trunk.
- Same chain as the pack: **no UpperChest** (shoulders parent to Chest).
- **5-finger hands, 30 finger bones**, laid out like HumanM's hand. The twig fingers are modelled straight; the pack's clips curl them (fist on the club, closed bow hand). The old pre-curled right fist is gone.
- Unity import (`ConfigureCharacterImport`): fingers are mapped (Blender bone = HumanTrait name without spaces), **default muscle limits** like the pack's own avatar (the old damped spine/neck ranges muted the torso twist), and the skeleton description is rebuilt from the file each time (a stale one invalidates the avatar).
- Check tool: `PreviewRenderer.RenderCompareSheet(file, clip)` draws the pack's HumanM (top) and the Elder Tree (bottom) on the same frames; `RenderBoneCloseup` zooms on one bone. Shot: `Docs/Screenshots/17_pack_retarget_compare.png`.

**Clip map** (`ElderTreeBuilder.Animation.cs`):

| State | Pack clip |
|---|---|
| Locomotion | CombatIdle1H01 + Walk01 / Run01 (8 directions) + Sprint01 |
| JumpStart / Fall / Land | Jump01 - Begin / Fall01 / Jump01 - Land |
| Light 1-4, DodgeAttack | Attack1H02/04/05/03/01_R |
| Heavy 1-2, RunAttack, JumpAttack, Skill | Attack2H02/01/03/02/04 |
| Dodge, Backstep | Dodge01 (the pack has no backstep) |
| HitLight / HitHeavy / Stagger / Death | CombatDamage01 / 02 / Stun01 / CombatDeath01 |
| **KnockdownFall → Ground → StandUp** (new: Slam hits) | Knockdown01 - Fall / Ground / StandUp |
| Guard layer | Parry1H01_R - Loop / Hit |
| **BowDraw** (new) | BowShot01 - Load, scrubbed by the gameplay draw (`BowDrawTime`) |
| **BowHold** (new) | BowShot01_Down / level / _Up - Hold, blended by aim pitch (-50 / -5 / +40 deg, measured) |
| **BowRelease** (new) | BowShot01 - Release |
| **BowLegs layer** (new, legs-only mask) | Walk01 (8 directions) around a BowShot01 - Hold centre, steered in the hips frame |

**Bow now plays the pack's archer clips.** These clips keep the root facing the target and turn the hips about 85° inside the animation, so `stanceYaw` dropped from 85° to 6° (the clips aim 6° left of the root). The BowRig IK anchor (0.21, 1.38, 0) and reach/draw (0.56 / 0.68) sit where BowShot01 - Hold puts the hands, so IK only trims the pack pose onto the aim line. Shot: `Docs/Screenshots/18_pack_archer_stance.png`.

Verified: animator and prefabs rebuilt, attack hit windows still contain each swing's peak (`AnalyzeSwing`), and play mode was checked with the autopilot (idle, run, light, heavy, bow draw / full / strafe / release / renock, jump, slam knockdown). Console: 0 errors, 0 warnings.

**Not used yet, good next picks from the pack:** Turn01 (turn in place), UnsheatheBack/SheatheBack (bow ↔ club swap; the 0.2 s raise is too short for them today), BowDamage/BowDeath (hits currently drop the bow first), CombatDeath02-06 variants, Idle breaks out of combat.

## 10. Boss: Crocodile

**Start it:** pause menu → **Summon Crocodile**. The training dummies leave the field, and the boss flies in low over the arena, roars, and climbs into its orbit. **Reset Training** ends the fight.

**Debug: F1** opens a boss roster listing every boss in `BossEncounter.bosses` (the primary `boss` is added automatically). ↑/↓ + Enter or 1-9 spawns / despawns one, 0 despawns all; the game pauses while it's open. Several bosses can be up at once: the bar follows the next living one, and victory waits until all are down. To add a boss, put its `CrocodileBoss` in the list.

| Move | What it does | Counterplay |
|---|---|---|
| Carpet bombing | Plans a run across your position (best of 16 headings, then a Hermite curve onto the line) and lays 7 bombs (10 in phase 2). A red ring appears on each impact point first and fills as its bomb falls. | Leave the corridor sideways. |
| Precision strike | 3 to 4 single bombs aimed where you are heading. | Keep moving or roll. |
| Living bombs | Low pass that drops 3 to 4 walking croc-bombs. They chase you, plant their feet within 1.7 m, blink red twice (beep, beep), then blow. | Kill them first (45 HP): they only pop, and the pop damages the boss if it's near. Or roll out after the second blink. |
| Ground charge | Lands across the arena from you, roars and turns to face you, then runs you over in a straight line (Slam, launches you). Twice in phase 2. | Sprint or roll sideways. The outer wings pass overhead. |
| Grounded window | Sits on the field for 6.5 s and snaps its jaws at anything in front (bite with a 0.55 s telegraph). Flanks and tail are safe. | Melee window. |
| Stance break | Arrows and clubs wear its poise down (150). Broken in the air, it crash-lands; broken on the ground, it slumps nose-first. Either way you get a 3.4 s critical window (×2.6). | Shoot it in the air, then club it. |
| Phase 2 (≤50%) | Smoking outer engines, 18% faster, more bombs, double charge. | |

Death: **YOU DIED**, fade, respawn at the spawn point; the boss is dismissed and the dummies return. Victory: crash, chain explosions, **GREAT ENEMY FELLED**; the wreck stays until the next summon or reset.

**Player damage (new, the player could not be hurt before):** `PlayerController.Damage.cs`. Roll i-frames dodge everything; a guard facing the blow absorbs 72% for stamina (guard break when stamina runs out); flinch by impact weight (Slam knocks you off your roots); 0.4 s grace after a hit so one blow can't multi-hit. `TakeHit(DamageInfo)` is the API for any future enemy.

**Bow vs flying targets:** while locked on and aiming, the crosshair now stays stuck to the target, and look input becomes a lead offset (±14°, `CameraDirector.maxAimLead`). Before this change it snapped only for 0.3 s when the bow was raised.

| Piece | Where |
|---|---|
| Model (4,116 tris; Santos-Dumont 14-bis fused with the croc: its hide is the fuselage, stretched over dark ash longerons and hoops, forelegs clutch the canard, hind legs grip the gear, tail curls under; hide webbing closes the canard around the head and fills the wing cells; Antoinette V8, one two-paddle pusher prop, separate jaw), aerial cannonball (200), living cannonball (578). Built live through the Blender MCP socket or headless | `Tools/Blender/build_crocodile.py`: run headless with `-- <abs out dir>`, then copy the 3 FBX to `Art/Models/Boss` |
| AI: flight (banked steering, Hermite paths), moves, stance, phases | `Enemies/Crocodile/CrocodileBoss.cs` (all tuning is on the prefab) |
| Bombs, markers, walkers, blasts | `AerialBomb.cs`, `LivingBomb.cs`, `Blast.cs` |
| Fight flow (summon, dummies, death and victory) | `BossEncounter.cs` (on GameSystems) |
| HUD: bottom boss bar with chip and damage number, YOU DIED, screen fade, menu entry | `UI/HUD.Boss.cs`, `ElderTreeHUD.uss` |
| Textures (riveted rusty aluminium, croc scutes, teeth, flesh, marker), materials, FX (explosion with light flash, bomb pop, smoke), prefabs | `Editor/ElderTreeBuilder.Boss.cs` → `BuildBoss()` (part of `BuildAll()`) |
| SFX: explosion, bomb whistle, beep, croc roar, jaw snap, metal hit, player hurt, skid, YOU DIED, GREAT ENEMY FELLED, a seamless four-engine drone loop | `SfxForge` (Crocodile section) |
| Autopilot commands | `key F1` (tap any keyboard key), `boss`, `bossmove Carpet/Strike/Living/Charge`, `bosshp <dmg> [poise]`, `lockboss`, `god 0/1` |

Verified in play mode with the autopilot: every move, hits landing on the player, melee and arrows damaging the boss, stance break → crash/stagger → criticals, phase 2, death with the banner, and player death → respawn. Console: 0 errors, 0 warnings. Shots: `Docs/Screenshots/16_crocodile_fight.png`.

**Known limits:** the arena props (lamps, crates, hut) don't block the boss; it taxis through them, and a living bomb can land on a lamp top. The plane has no skeleton (procedural jaw and props only). There is no boss music yet; the engine drone carries the mood. `TextureForge.BuildIron` (and a few older textures) use `Mathf.SmoothStep` as if it were a threshold, but it interpolates between its first two arguments. The boss textures use a proper smoothstep; the older ones were left alone.

## 9. Character v3: Elder Tree (PSX dark fantasy)

- **Art direction** now lives in `Docs/ART_DIRECTION.md` (from the 91 images in `Assets/References`, the 4 treant images and PS1 research). Check every new model against it.
- `Tools/Blender/build_elder_tree.py` builds the player as a low-poly treant: **2,222 tris**. 12-sided fluted trunk with a carved face (angry V brow, deep ember-lit sockets, long drooping nose), moss-strand beard cards, 8-branch antler crown with sparse dead-leaf cards, shoulder burls and spurs, root skirt over the thighs, gnarled 6-sided arms with twig fingers (now finger-rigged, see §11), and root-toe feet.
- Skeleton: superseded by the pack retarget (§11). It used to be the old log's 22-bone humanoid.
- **Textures**: `T_ElderBark.png` (256², point filtered, no mips, uncompressed) is painted per texel: bark fibres, fissures, plates, cross cracks, knots, lichen, moss on up-facing surfaces, ground grime, ember glow around the eyes. All of it is multiplied by baked AO and a soft top light, then quantised to 15-bit with a 4×4 Bayer dither. `T_ElderMoss.png` (256², alpha cutout) holds the moss strands, leaves and hanging roots.
- **Materials** (`BuildElderMaterials()`): `M_ElderBark` (smoothness 0.04, no specular or reflections), `M_ElderMoss` (alpha clip, double sided), `M_ElderEye` (dim amber emission).
- `ElderTreeBuilder.ModelPath` → `ElderTree.fbx`. The old log is kept at `LogModelPath`.
- Rebuild: `blender -b --factory-startup --python Tools/Blender/build_elder_tree.py -- Tools/Blender/export --bake Assets/ElderTree/Art/Textures`, copy `ElderTree.fbx` into `Assets/ElderTree/Art/Models`, then `ElderTreeBuilder.BuildAll()`. The bake takes about 5 s. Live look-dev: run the builder with `TS_EXPORT=False`, then `preview_elder_tree.py` (`ET_Cam*` cameras).
- Shots: `Docs/Screenshots/11_elder_tree_ingame.png`, `12_elder_tree_blender.png`, `13_elder_tree_atlases.png`. Play mode console: 0 errors, 0 warnings.
- **World pass (PSX dark fantasy)**: every lit material now uses `ElderTree/PSXLit` (vertex snap + 15-bit dither), the game renders at 0.4 scale with point upscaling, the world textures are 64–256 px dithered and point filtered, and the props, trees, club, bow, arrow and quiver were rebuilt low-poly. The sky, fog, lights and grade are now indigo/violet. Details in `Docs/ART_DIRECTION.md` §4, shots in `Docs/Screenshots/14_psx_world_sheet.png` and `15_psx_world_full.png`. Play mode console: 0 errors, 0 warnings.
- Rebuild the world: `blender -b --factory-startup --python Tools/Blender/build_props.py -- Assets/ElderTree/Art/Models/Props`, `... build_psx_weapons.py -- Tools/Blender/export` (copy `ElderClub.fbx` to Models), `... build_bow.py -- Tools/Blender/export --icon Assets/ElderTree/UI/Icon_Bow.png` (copy the three FBX), then `ElderTreeBuilder.BuildAll()`.
- Unused after the pass (safe to delete when you review): the `T_*_Normal.png` world normal maps, `T_LogClub_*`, and the old `LegacyLog_Club.fbx` (kept at `LogClubPath`).

## 8. Character v2 (reference-matched model)

- `Tools/Blender/build_legacy_log.py` now sculpts the face as a height field on a dense lathe (carved brows, socketed wide-open eyes with lids, bulbous nose, apple cheeks, smirking grin, nasolabial folds), chunkier log (r 0.27), thicker legs, big feet, gripping right fist, plain-wood bat.
- Textures are **baked** (`--bake <Assets/ElderTree/Art/Textures>`): `T_LogBody_Albedo/Normal` (4K, albedo x local AO, seam-free cylindrical face UVs), `T_LogClub_*`, and a generated `T_LogEye_Sculpt` (dark-brown iris, black pupil). `BuildArt()` uses them when present, else falls back to the procedural tileables.
- Look-dev in live Blender via MCP: run the builder with `TS_EXPORT=False`, then `Tools/Blender/preview_legacy_log.py` (pose, warm lamp lights, `CamBody/CamFace/CamFeet/CamHand`).
- Rebuild: `blender -b --factory-startup --python Tools/Blender/build_legacy_log.py -- Tools/Blender/export --bake Assets/ElderTree/Art/Textures`, copy the two FBX into `Assets/ElderTree/Art/Models`, then `ElderTreeBuilder.BuildAll()`.
- Comparison: `Docs/Screenshots/10_reference_vs_model.png`.

## 1. What was built

| Request | Status | Notes |
|---|---|---|
| 3D model of Elder Tree from the image, in Blender | ✅ | Built by a Python script run in **headless Blender 5.3** (see §3). Log body, carved brows/nose/smile, bulging eyes with heavy lids, thin limbs, fists, bare feet with toes, and a separate baseball-bat club. Source `.blend` + previews in `Tools/Blender/export/`. |
| Unity Humanoid rig | ✅ | 22-bone armature named to Unity's HumanTrait names, explicit humanoid mapping, computed skin weights. Avatar imports **valid / humanoid**. Spine/neck muscle ranges are narrowed so the log stays rigid instead of bending like rubber. |
| Retarget the imported animation packs | ✅ | Kevin Iglesias (locomotion 8-way, 1H/2H attacks, dodge, hits, guard), ExplosiveLLC 2-Handed Warrior (jump/fall/land). Vendor import settings untouched (a looping copy of *Fall* lives in our folder). |
| Attacks that sell the club's movement, strength, weight | ✅ | Clips chosen by contact-sheet review; hit windows **measured from the club-tip speed curve** of each clip. Per-phase playback speed (slow wind-up → fast snap → heavy follow-through), lunges, hit-stop, impulse shake, FOV punch, rumble, wood-knock audio, splinters. |
| Cinemachine third-person camera | ✅ | Cinemachine 3: OrbitalFollow + RotationComposer + Deoccluder + ImpulseListener, driven by `CameraDirector`. |
| Light + heavy attacks | ✅ | 4-hit light chain, 2-hit heavy chain with **hold-to-charge**, running attack, roll attack, jump (plunging) attack, special "Elder Slam" (1 charge) with ground shockwave. |
| Strafe, movement, run, jump | ✅ | Walk/run/sprint, 8-way lock-on strafing, jump with momentum, coyote time, hard-landing recovery, roll (a literal log tumble) / backstep with i-frames, guard (upper-body layer). |
| Full controller support, souls schema | ✅ | Elden Ring button layout on gamepad and KBM, buffered inputs, dodge-on-release / hold-to-sprint, device-adaptive hints, rumble, menus fully navigable with a pad. |
| Dummy: damage, lock-on, strafe | ✅ | 3 straw dummies: spring wobble, hit flash, squash, poise/stance break → stagger window → **critical** (×2.6), regeneration, "FELLED" topple and rise. |
| Polish / UI | ✅ | Night art direction (palette in `Palette.cs`), procedural sky, lanterns with flicker, fireflies, post stack, UI Toolkit HUD (bars with chip damage, equipment cross, reticle, enemy bar with accumulating damage, title card, felled banner, pause/settings). |

Verified in Play mode with an automated virtual-gamepad playtest (`Dev/AutoPilot.cs`): combo chaining, charged heavy (114 dmg), skill slam, roll, sprint, jump attack, lock-on, guard, stance break → critical, felled banner, pause/settings navigation. **Console: 0 errors, 0 warnings.**

## 2. Elden Ring research → how it maps to the code

| ER mechanic | Reference value | Here |
|---|---|---|
| Roll i-frames (medium load) | 13 i-frames + 8 recovery @30fps ≈ 0.43 s + 0.27 s ([wiki.gg](https://eldenring.wiki.gg/wiki/Invincibility_Frames), [Equip Load](https://eldenring.wiki.gg/wiki/Equipment_Load)) | `rollIFrames = (0.03, 0.46)`, `rollDuration = 0.66` |
| Roll vs backstep | Direction held → roll, none → backstep | `TryDodgeDirect()` |
| Stamina regen | ~45/s base, delayed after spending ([Fextralife Stamina](https://eldenring.wiki.fextralife.com/Stamina)) | `staminaRegen = 45`, `staminaRegenDelay = 0.55`, slower while guarding |
| Act with any stamina left | Actions start if stamina > 0, may go negative | `PlayerStats.TrySpendStamina` |
| Dodge on release, hold to dash | Same button | `PlayerInputReader` tap-vs-hold |
| Input buffering / animation commitment | Inputs queue during an attack, executed at the combo window; recovery is committed except via dodge after a cancel point ([forum discussion](https://forum.norestforthewicked.com/t/input-buffering-combat-queueing-feels-too-unresponsive-in-dynamic-situations/16313)) | `Queued` in `PlayerController.Combat` with `comboOpen` / `cancelOpen` per attack |
| Charged heavies, stance (poise) damage | Charged heavies & jump attacks deal the most stance damage; stance break → critical ([Stance](https://eldenring.wiki.gg/wiki/Stance), [Windows Central](https://www.windowscentral.com/elden-ring-melee-combat-guide)) | `poiseDamage`, `chargeDamageMultiplier`, dummy `staggerWindow` + critical |
| Hit-stop | Must freeze attacker *and* target or it reads as a hiccup ([UE5 game-feel notes](https://uhiyama-lab.com/en/notes/ue/game-feel-hit-feedback/), [PC Gamer on MH Wilds](https://www.pcgamer.com/games/rpg/capcom-if-youre-listening-monster-hunter-wilds-needs-its-hitstop-back)) | Global `TimeDirector.HitStop` (whole world freezes), longer for heavies/charged/criticals |
| Early tracking | You can steer the first frames of a swing; lock-on snaps facing | `trackUntil`, `trackTurnSpeed` |
| Lock-on camera | Behind the player, aim drifts toward target, switch by stick flick | `CameraDirector` lock branch + shoulder offset, `LockOnSystem.Switch` |
| Enemy HP bar | Floating bar + accumulating damage number during a combo | `HUD.Panels.cs` enemy bars |

Exact frame data varies by source and patch (the wikis disagree on light vs medium i-frames), so values are starting points, all exposed on the prefab / `ElderTreeMoveset.asset`.

## 3. Deviations & things you should know

- **No Blender MCP server was connected to this session**, and the open Blender instance had no MCP socket. I ran Blender **headless from its Steam install** (`E:\Steam\steamapps\common\Blender\blender.exe`) with Python scripts instead. The scripts are MCP-compatible if you want to drive them that way later.
- **Installed `com.unity.pipeline`** (Unity's CLI bridge) so I could drive your open editor; it's in `Packages/manifest.json`. Remove it if you don't want it.
- **Fixed a compile error in a vendor file**: `ExplosiveLLC/.../SuperCharacterController.cs` had `[SerializeField]` on a struct (CS0592), which kept the project in a broken compile state. Changed to `[System.Serializable]`.
- URP `PC_RPAsset`: MSAA 4×, shadow distance 55, 4K main shadow map, 2K additional shadows. Tag Manager: layers **Player (8), Hurtbox (9), Enemy (10)**. Build settings: `Arena.unity` is the only scene.
- Unity auto-created `Assets/UI Toolkit/UnityThemes` (default runtime theme). `QualitySettings.asset` diff is Unity's own serialization upgrade.
- **Nothing is committed** — all changes are in the working tree for you to review.
- `Dev/AutoPilot.cs` (virtual gamepad test driver) and `WeaponHitbox.DebugLog` are dev tools; they're inert unless invoked.

## 4. Known limitations

1. **No true roll animation in the packs.** The roll is the Kevin Iglesias *Dodge* pose plus a procedural 360° forward tumble of the whole log (on-brand, but a dedicated roll clip would be cleaner).
2. **No fingers/grip pose** — the Elder Tree's hands are sculpted fists; the club is parented to the right hand. Two-handed heavies show the left hand near, not on, the handle.
3. Arms can clip the log during wide swings (a log is wider than a human torso).
4. Hut sign uses a legacy `TextMesh`; fine at distance, soft up close.
5. The dummies don't attack, so guard/hit-reaction states exist but only matter once an enemy fights back.
6. Audio is fully synthesized — good for feel, but placeholder next to real foley.

## 5. Questions for you

1. **Combat identity:** should the club feel *heavier* (Great Hammer: slower, more stance damage, fewer hits) or *snappier* (current: Hammer class)? This decides the light-combo speed curve.
2. **Enemies next?** Do you want a sparring enemy that attacks back (parry/guard/dodge become meaningful), or a boss (a giant *kentongan* drum? a rival "Ballerina Cappuccina"-style brainrot character)?
3. **Art direction:** keep the moonlit stylized-PBR look, or go toward the reference's warmer, photoreal-ish lamp lighting?
4. **Roll:** keep the comedic full log-tumble, or a grounded side-roll? Can I pull a roll animation from Mixamo or another pack?
5. **Character proportions:** happy with the model? Changes like a thicker log, longer legs or bigger eyes are one-number tweaks in `build_legacy_log.py`.
6. **Keyboard layout:** ER-faithful (Shift+LMB heavy, RMB guard) or the common action layout (LMB light / RMB heavy)?
7. **Audio:** keep synthesized SFX, or should I wire a slot for real recorded kentongan hits and a voice bark?
8. **Target platform & performance budget** (PC only? Steam Deck? consoles)? That decides shadow/post quality tiers.
9. Do you want the **Blender MCP** set up so future model edits happen live in your Blender session?

## 6. Suggestions (ranked)

1. **An enemy that fights back**: reuse the humanoid pipeline with the DoubleL *Enemy_Attack* / *Hit* clips; add a player hurtbox, guard/parry and posture, and the existing `Hit` state comes alive.
2. **Riposte / critical animation**: a dedicated finisher ("THWACK!" overhead with a camera cut) instead of a damage multiplier.
3. **Weapon arts and two-handing (Y+RB)** switching to the 2H idle and a 2H moveset, so the club gets an ER-style stance toggle.
4. **Dawn-themed objective**: wake the village before dawn (hit kentongan drums in order, a timer to sunrise, lighting goes from night to dawn), a natural "first level".
5. **Flask of Crimson Tears** equivalent ("Kolak bowl"?) on X with a drink animation and HP UI.
6. **Real roll and hit-reaction clips** plus finger bones for proper grips.
7. **Audio pass**: kentongan samples, footsteps per surface, a reactive drum music layer that intensifies when locked on.
8. **Performance pass**: baked lighting for the static yard, GPU-instanced trees, LODs.
9. **Save/settings persistence** is already in PlayerPrefs; next: key rebinding UI via the Input System rebinding API.
10. Commit with **Git LFS** for `.fbx/.png/.wav/.blend` before the repo grows.

## 7. Bow & arrow

**Controls:** hold **LT / RMB** to raise and draw, **RT / LMB** (or RB) to loose. Arrows are infinite. Firing before the minimum draw (30%) is buffered and looses as soon as the string is far enough back. A full draw chimes, turns the reticle gold, and hits harder (marked as *charged*). Remapped to make room: **Guard is Left Alt** on keyboard (still LB), **Skill is Y** on pad (still Shift+RMB).

| Piece | Where |
|---|---|
| Models (recurve bow with `Draw` shape key and string/arrow-rest empties, bamboo arrow, quiver) and the HUD icon | `Tools/Blender/build_bow.py` (live via MCP or headless; `--icon` renders `UI/Icon_Bow.png`) |
| Gameplay: Aim state, raise → draw → release → re-nock, buffered fire, stamina per shot, ballistic solve onto the crosshair point | `PlayerController.Bow.cs` (all tuning on the Player prefab) |
| Presentation: side-on stance, humanoid IK puts both hands on the aim line, bow swings from the back slot to the fist (club goes to the back), blend-shape limbs measured from the string hand, 3-point string with release buzz, reach to the quiver | `BowRig.cs` (on the model, IK pass on base layer) |
| Projectile: raycast-stepped flight, damage via hurtboxes but sticks only where it meets the visible body (ellipsoid test), rides along with the dummy, wobble, oldest-first recycling (40) | `Combat/ArrowProjectile.cs`, `Prefabs/Arrow.prefab` |
| Camera: shoulder offset, zoom (radius + FOV, tighter at full draw), finer look, pad aim friction on targets, closed-loop snap onto the lock target when raising | `CameraDirector` (Bow aim section) |
| HUD: crosshair whose ticks close with the draw, gold pulse at full draw, warm dot over targets, hit marker; bow slot + ∞ in the equipment cross; lock reticle fades while aiming | `UI/HUD.Bow.cs`, `ElderTreeHUD.uss` |
| SFX: draw creak, release twang, nock click, arrow thunk, full-draw chime | `SfxForge` bow section |
| Build | `ElderTreeBuilder.Bow.cs` (`BuildBowAssets`, `AttachBow`), included in `BuildAll()` |

Verified in play mode with the autopilot (raise, draw, full-draw hit, rapid fire, aim from a run, dodge out of aim, lower). Console: 0 errors.

Also removed the ExplosiveLLC `Editor/SetupInputLayers.cs` popup ("Warrior Animation Mecaim…"), which reopened after every asset import.

**Known limits / next ideas:** no dedicated upper-body bow clip (the pose is IK-driven; the DoubleL `Bow_Attack_*` clips don't suit the Elder Tree's log body); no arrow pickup or ammo types yet (infinite by design); the arena is small, so a far archery target would show the arc better.

## Special charges (2026-11-20)

Specials (RB + RT: Elder Slam, Sky Bombardment, Shark Tornado, Wrath of the Grove) cost **one special charge** instead of mana. Mana still pays for ranged shots and the druid's spells.
- **Gain:** only from hits on a boss or a training dummy. Light hit +0.05, heavy hit +0.10, Vine Seeker hit +0.10, charged Vine Seeker hit +0.15. Ranged shots, specials and props give nothing. Measured with the Elder Club: 8 lights (393 dmg) gave 0.40 and 5 heavies (493 dmg) gave 0.50. That is about **1,000 damage per charge** for either button, roughly 30% of a 3,200 HP boss.
- **Limits:** up to 2 charges banked. A boss fight (`BossEncounter.Spawn`) starts at 0 and allows at most `specialsPerBoss` = 2 specials. After that, hits stop filling until the fight ends (win, death or dismiss). Outside fights the bank simply caps at 2.
- **HUD:** two gold slots under the stamina bar (`UI/HUD.Charges.cs`). They flash when a slot fills, shake when a special is refused, and go dark once spent in a boss fight.
- **Tuning:** `PlayerStats` (`chargePerLightHit`, `chargePerHeavyHit`, `chargePerSpellHit`, `chargePerChargedSpellHit`, `maxSpecialCharges`, `specialsPerBoss`). AutoPilot: `charge N` sets the charge, and the log prints `charge=`.
