using System.Collections;
using System.Collections.Generic;
using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.Enemies;
using ElderTree.Player;
using ElderTree.UI;
using UnityEngine;

namespace ElderTree.World
{
    /// <summary>
    /// Runs a Monster Hunter style hunt on a region map (<see cref="HuntMap"/>). The quarry starts somewhere you are not
    /// (any region that allows it, never the camp), waiting. Walk into its region and get close (or strike it from
    /// afar) and the bout begins; the first meeting plays its intro cinematic. Past each health threshold it breaks off
    /// and flies to another region (one next to where it was, away from you when it can), and you chase it there. A
    /// fall sends you back to camp; the quarry keeps the wounds you gave it and waits where it was. The kill ends the
    /// hunt as usual (mask, then home: BossArena in hunt mode).
    /// Co-op: the host runs the hunt; everyone sees which area they are in.
    /// </summary>
    public class HuntDirector : MonoBehaviour
    {
        public HuntMap map;
        public BossEncounter encounter;
        public PlayerController player;
        public HUD hud;
        [Tooltip("The quarry (part of its name in the encounter's roster).")]
        public string bossName = "Fairy";
        public string quarryTitle = "The Fairy";
        [Tooltip("How the notes speak of the quarry (\"She flew toward area 3\").")]
        public string quarryPronoun = "She";
        [Tooltip("Where the opening note says it stirs (\"The Fairy stirs somewhere in the hollows\").")]
        public string whereNote = "in the hollows";
        [Tooltip("The region it waits in at the start (0: any allowed region away from the camp). A quarry whose first-meeting " +
                 "cinematic needs a particular place (the Crocodile's airstrip) starts there.")]
        public int firstRegion;
        [Tooltip("Health fractions at which the quarry breaks off and flies to another region.")]
        public float[] fleeAt = { 0.72f, 0.42f };
        [Tooltip("How close (with a clear line) you must come before it notices you.")]
        public float engageRange = 24f;
        [Tooltip("It always notices you this close.")]
        public float closeRange = 11f;
        public float startDelay = 1.5f;

        public static HuntDirector Instance { get; private set; }
        public enum Phase { Waiting, Roaming, Engaged, Travelling, Over }
        public Phase State { get; private set; } = Phase.Waiting;
        public int BossRegion { get; private set; }
        public int PlayerRegion { get; private set; }
        /// <summary>Thresholds already used (the quarry flees once per threshold).</summary>
        public int FleesUsed { get; private set; }

        BossBase boss;
        IHuntBoss hunt;
        bool everFought;
        int shownRegion = -1, lastAnnounced = -1;
        float regionSince;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        bool Host => !(Coop.InStage && Coop.IsClient);

        IEnumerator Start()
        {
            if (map == null) map = GetComponent<HuntMap>() ?? FindAnyObjectByType<HuntMap>();
            if (Pvp.Active || map == null || encounter == null) yield break;
            yield return null;
            yield return null;                                        // the encounter has registered and parked its roster
            boss = encounter.Find(bossName);
            hunt = boss as IHuntBoss;
            if (hunt == null) { Debug.LogWarning($"[Hunt] no huntable boss named {bossName}"); yield break; }
            boss.Damaged += OnBossDamaged;
            boss.Felled += _ => { State = Phase.Over; };
            encounter.HuntDefeat += OnPartyFell;
            if (!Host) yield break;
            while (hud != null && hud.TitleShowing) yield return null;
            yield return new WaitForSeconds(startDelay);
            int start = player != null ? map.NearestRegion(player.transform.position) : map.campRegion;
            int r = firstRegion > 0 && map.Get(firstRegion) != null ? firstRegion : PickRegion(start, -1, adjacentOnly: false);
            PlaceQuarry(r);
            hud?.ShowHuntNote($"{quarryTitle} stirs somewhere {whereNote}");
            Debug.Log($"[Hunt] quarry waits in area {r} ({map.Get(r)?.name})");
        }

        // ================================================================== regions
        /// <summary>A region the quarry may go to: allowed, not <paramref name="avoid"/>, not where the hunter is if it can help it;
        /// next to <paramref name="from"/> when asked.</summary>
        int PickRegion(int avoid, int from, bool adjacentOnly)
        {
            var hunters = new HashSet<int>();
            foreach (var pc in PlayerController.All) if (pc != null && !pc.IsDead) hunters.Add(map.NearestRegion(pc.transform.position));
            var pool = new List<int>();
            var cands = adjacentOnly && from > 0 ? new List<int>(map.Neighbours(from)) : map.regions.ConvertAll(x => x.id);
            foreach (int id in cands)
            {
                var r = map.Get(id);
                if (r == null || !r.bossOk || id == avoid || id == from || pool.Contains(id)) continue;
                pool.Add(id);
            }
            var away = pool.FindAll(id => !hunters.Contains(id));
            if (away.Count > 0) pool = away;
            if (pool.Count == 0)
            {
                // nowhere next door: any allowed region that isn't this one
                foreach (var r in map.regions) if (r.bossOk && r.id != from && r.id != avoid) pool.Add(r.id);
            }
            return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : from;
        }

        void PlaceQuarry(int region)
        {
            var r = map.Get(region);
            if (r == null) return;
            BossRegion = region;
            hunt.HuntRoam(r.rest, r.fightRadius);
            State = Phase.Roaming;
        }

        void Update()
        {
            if (map == null || player == null) return;
            int here = map.RegionAt(player.transform.position);
            if (here != PlayerRegion)
            {
                PlayerRegion = here;
                regionSince = Time.time;
            }
            // the area label follows you; the title card rises the first time you step into an area each visit
            if (here != shownRegion && (here > 0 || shownRegion > 0) && Time.time - regionSince > 0.25f)
            {
                shownRegion = here;
                var r = map.Get(here);
                bool announce = here > 0 && here != lastAnnounced;
                if (announce) lastAnnounced = here;
                hud?.SetHuntArea(here, r != null ? r.name : "", announce);
            }
            if (!Host || hunt == null) return;
            if (State == Phase.Roaming && hunt.HuntRoaming && ShouldEngage()) Engage(byHit: false);
        }

        bool ShouldEngage()
        {
            if (player.IsDead || (hud != null && hud.TitleShowing)) return false;
            Vector3 b = boss.transform.position + Vector3.up * 1.4f;
            foreach (var pc in PlayerController.All)
            {
                if (pc == null || pc.IsDead) continue;
                Vector3 eye = pc.transform.position + Vector3.up * 1.6f;
                float d = Vector3.Distance(eye, b);
                if (d < closeRange) return true;
                if (d > engageRange || map.NearestRegion(pc.transform.position) != BossRegion) continue;
                if (!Physics.Linecast(eye, b, 1, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        void OnBossDamaged(BossBase b, DamageInfo info, bool broke)
        {
            if (!Host) return;
            if (State == Phase.Roaming && hunt.HuntRoaming) Engage(byHit: true);
        }

        void Engage(bool byHit)
        {
            State = Phase.Engaged;
            bool fresh = !everFought;
            everFought = true;
            if (fresh && !byHit && BossCinematic.ShouldPlay(boss) && player != null) { StartCoroutine(FirstMeeting()); return; }
            encounter.Engage(boss, fresh);
            AudioManager.Play2D(Sfx.SpellGather, 0.4f, 0.8f);
        }

        IEnumerator FirstMeeting()
        {
            var cine = GetComponent<BossCinematic>();
            if (cine == null) cine = gameObject.AddComponent<BossCinematic>();
            yield return cine.Run(boss, player, hud);
            if (State != Phase.Over) encounter.Spawn(boss, afterIntro: true);
        }

        // ================================================================== flight (called by the quarry)
        /// <summary>Is a threshold crossed that the quarry hasn't fled for yet?</summary>
        public bool FleeDue(float health01)
        {
            if (State != Phase.Engaged || fleeAt == null || FleesUsed >= fleeAt.Length) return false;
            return health01 <= fleeAt[FleesUsed];
        }

        /// <summary>The quarry breaks off: where it goes and the line it flies (empty: nowhere to go, fight on).</summary>
        public List<Vector3> PlanFlight(Vector3 from, out int dest)
        {
            FleesUsed++;
            int cur = map.NearestRegion(from);
            dest = PickRegion(-1, cur, adjacentOnly: true);
            var path = dest != cur ? map.FlightPath(from, cur, dest) : new List<Vector3>();
            if (path.Count == 0) { dest = cur; return path; }
            BossRegion = dest;
            State = Phase.Travelling;
            var r = map.Get(dest);
            hud?.ShowBanner($"{quarryTitle.ToUpperInvariant()} FLED");
            hud?.ShowHuntNote($"{quarryPronoun} flew toward area {dest} · {r?.name}");
            Debug.Log($"[Hunt] quarry flees {cur} -> {dest} ({path.Count} points)");
            return path;
        }

        /// <summary>The quarry has landed in its new region: the bout is over until you catch up.</summary>
        public void Arrived(int region)
        {
            if (State == Phase.Over) return;
            BossRegion = region;
            State = Phase.Roaming;
            encounter.EndFight(keepWreck: true);
        }

        void OnPartyFell()
        {
            // the hunters are carried back to camp; the quarry stays (wounds and all) and settles where it was
            if (State == Phase.Over || hunt == null) return;
            int r = map.NearestRegion(boss.transform.position);
            var reg = map.Get(r);
            if (reg == null || !reg.bossOk) { r = BossRegion; reg = map.Get(r); }
            if (reg == null) return;
            BossRegion = r;
            boss.ClearProjectiles();
            hunt.HuntRoam(reg.rest, reg.fightRadius);
            State = Phase.Roaming;
        }

        /// <summary>Debug / autopilot: put the quarry in a region now.</summary>
        public void ForceRegion(int region)
        {
            if (hunt == null) return;
            if (encounter.Active) encounter.EndFight(keepWreck: true);
            PlaceQuarry(region);
        }

        /// <summary>Debug / autopilot: start the bout wherever the quarry is.</summary>
        public void ForceEngage(bool skipCinematic = true)
        {
            if (hunt == null || State == Phase.Over) return;
            if (skipCinematic) everFought |= false;
            State = Phase.Engaged;
            bool fresh = !everFought;
            everFought = true;
            encounter.Engage(boss, fresh);
        }
    }
}
