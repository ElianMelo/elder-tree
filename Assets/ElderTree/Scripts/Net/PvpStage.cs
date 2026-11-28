using System.Collections;
using System.Collections.Generic;
using ElderTree.Audio;
using ElderTree.CameraSystem;
using ElderTree.Enemies;
using ElderTree.InputHandling;
using ElderTree.Player;
using ElderTree.UI;
using UnityEngine;

namespace ElderTree.Net
{
    /// <summary>
    /// A PvP match on this machine (made beside <see cref="NetStage"/> when a stage loads in a PvP session). The host
    /// decides the phase; this follows it for your own tree:
    /// <list type="bullet">
    /// <item>Countdown: you stand up, healed, at your start (teams face each other across the arena, Free for All
    /// spreads everyone round it) and can't move until the fight begins.</item>
    /// <item>Fight: when your tree falls you tell the host who struck it last. In First to 10 you stand up again after
    /// <see cref="Pvp.RespawnDelay"/> at the start farthest from your enemies, untouchable for a moment; in rounds you
    /// watch a living player until the round ends.</item>
    /// </list>
    /// The arena comes from the stage itself: the boss arena's centre, and the grace as the axis the teams line up on.
    /// </summary>
    public class PvpStage : MonoBehaviour
    {
        public static PvpStage Instance { get; private set; }

        CoopSession cs;
        PlayerController local;
        HUD hud;
        PlayerInputReader input;
        bool ready, frozeInput;
        PvpPhase shownPhase = PvpPhase.None;
        int shownRound = -1;
        int lastHitBy = -1;
        float lastHitAt = -99f;
        Coroutine afterDeath;

        // arena geometry
        Vector3 center, axis = Vector3.forward;
        float radius = 8f;

        public void Init(CoopSession session)
        {
            cs = session;
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (local != null) local.Died -= OnLocalDied;
            if (frozeInput && input != null) input.SetGameplayEnabled(true);
            Pvp.RespawnAt = -1f;
            Pvp.Spectating = null;
        }

        IEnumerator Start()
        {
            yield return null;                    // the stage's own Start()s, then NetStage's
            yield return null;
            local = PlayerController.Instance;
            hud = HUD.Instance;
            input = PlayerInputReader.Instance;
            MeasureArena();
            if (local != null) local.Died += OnLocalDied;
            ready = true;
        }

        // ================================================================== arena
        void MeasureArena()
        {
            var enc = BossEncounter.Instance;
            Transform grace = enc != null ? enc.spawnPoint : null;
            Vector3 g = grace != null ? grace.position : local != null ? local.transform.position : Vector3.zero;
            center = enc != null && enc.boss != null ? enc.boss.ArenaCenter : g;
            if (center.sqrMagnitude < 1e-4f && grace != null) center = g;
            center = GroundAt(center, out _);
            Vector3 a = g - center; a.y = 0f;
            if (a.sqrMagnitude < 4f) { a = grace != null ? -grace.forward : Vector3.forward; a.y = 0f; }
            axis = a.sqrMagnitude > 1e-4f ? a.normalized : Vector3.forward;
            radius = Mathf.Clamp(Vector3.Distance(Flat(g), Flat(center)) * 0.85f, 6f, 10f);
            Debug.Log($"[Pvp] arena center {center} axis {axis} radius {radius:F1}");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static Vector3 GroundAt(Vector3 p, out bool found)
        {
            found = Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out var hit, 14f, 1, QueryTriggerInteraction.Ignore);
            return found ? hit.point : p;
        }

        /// <summary>A start <paramref name="dir"/> from the centre, pulled in until it stands on floor at the arena's height (not the sea, a ledge or a hole).</summary>
        Vector3 SpotToward(Vector3 dir, float dist)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = GroundAt(center + dir * dist, out bool found);
                if (found && Mathf.Abs(p.y - center.y) < 1.4f) return p;
                dist *= 0.72f;
            }
            return center + dir * 1.5f;
        }

        static Vector3 Rotate(Vector3 v, float degrees) => Quaternion.Euler(0f, degrees, 0f) * v;

        /// <summary>Your start this round: teams on two sides (they swap sides each round), everyone else round a ring.</summary>
        void StartSpot(int round, out Vector3 pos, out Quaternion rot)
        {
            var me = Coop.Local;
            var party = new List<Coop.Member>(Coop.Party);
            party.Sort((x, y) => x.slot.CompareTo(y.slot));
            Vector3 dir;
            if (Pvp.Mode == PvpMode.Teams && me != null)
            {
                var mates = party.FindAll(m => m.team == me.team);
                int i = Mathf.Max(0, mates.IndexOf(me));
                bool flip = (me.team == 1) ^ (round % 2 == 0);
                Vector3 side = flip ? -axis : axis;
                Vector3 across = Vector3.Cross(Vector3.up, side);
                // a line of teammates, 2.4 m apart, facing the other team
                float off = (i - (mates.Count - 1) * 0.5f) * 2.4f;
                Vector3 p0 = SpotToward(side, radius);
                pos = GroundAt(p0 + across * off, out bool ok);
                if (!ok || Mathf.Abs(pos.y - center.y) > 1.4f) pos = p0;
            }
            else
            {
                int n = Mathf.Max(2, party.Count);
                int i = me != null ? Mathf.Max(0, party.IndexOf(me)) : 0;
                dir = Rotate(axis, 360f * i / n + round * 37f);
                pos = SpotToward(dir, radius);
            }
            Vector3 face = center - pos; face.y = 0f;
            rot = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : -axis);
        }

        /// <summary>First to N: of a ring of starts, the one farthest from every living enemy.</summary>
        void RespawnSpot(out Vector3 pos, out Quaternion rot)
        {
            float best = -1f;
            pos = center;
            for (int k = 0; k < 12; k++)
            {
                Vector3 dir = Rotate(axis, k * 30f);
                Vector3 p = SpotToward(dir, k % 2 == 0 ? radius : radius * 0.6f);
                float nearest = float.MaxValue;
                foreach (var m in Coop.Party)
                {
                    if (m.isLocal || m.avatar == null || m.avatar.IsDead || !Pvp.IsEnemy(Coop.Local, m)) continue;
                    nearest = Mathf.Min(nearest, (m.avatar.transform.position - p).sqrMagnitude);
                }
                if (nearest > best) { best = nearest; pos = p; }
            }
            Vector3 face = center - pos; face.y = 0f;
            rot = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : -axis);
        }

        // ================================================================== following the host
        void Update()
        {
            if (!ready || local == null) return;
            var ph = Pvp.Phase;
            if (ph != shownPhase || Pvp.Round != shownRound)
            {
                var was = shownPhase;
                int wasRound = shownRound;
                shownPhase = ph;
                shownRound = Pvp.Round;
                OnPhase(was, wasRound, ph);
            }
            // nobody moves before the fight (the title card and the pause menu give the controls back: take them again)
            bool hold = ph == PvpPhase.Waiting || ph == PvpPhase.Countdown;
            if (hold && input != null && input.GameplayEnabled && (hud == null || (!hud.MenuOpen && !hud.TitleShowing)))
            {
                input.SetGameplayEnabled(false);
                frozeInput = true;
            }
            else if (!hold && frozeInput)
            {
                frozeInput = false;
                if (input != null && (hud == null || (!hud.MenuOpen && !hud.TitleShowing))) input.SetGameplayEnabled(true);
            }
        }

        void OnPhase(PvpPhase was, int wasRound, PvpPhase now)
        {
            switch (now)
            {
                case PvpPhase.Countdown:
                    // a new round (or the start of a First to N match): everyone up, at their start
                    if (Pvp.Round != wasRound || was != PvpPhase.Countdown) BeginRound();
                    break;
                case PvpPhase.Fight:
                    if (was == PvpPhase.Countdown) AudioManager.Play2D(Sfx.Title, 0.9f, 1.15f);
                    break;
                case PvpPhase.RoundOver:
                    AudioManager.Play2D(Sfx.Felled, 0.8f);
                    break;
                case PvpPhase.MatchOver:
                    if (afterDeath != null) { StopCoroutine(afterDeath); afterDeath = null; }
                    Pvp.RespawnAt = -1f;
                    bool won = IWon();
                    AudioManager.Play2D(won ? Sfx.GreatEnemyFelled : Sfx.YouDied, 1f);
                    break;
            }
        }

        bool IWon()
        {
            var me = Coop.Local;
            if (me == null || Pvp.Winner < 0) return false;
            return Pvp.Mode == PvpMode.Teams ? me.team == Pvp.Winner : me.id == Pvp.Winner;
        }

        void BeginRound()
        {
            if (afterDeath != null) { StopCoroutine(afterDeath); afterDeath = null; }
            Pvp.RespawnAt = -1f;
            Pvp.Spectating = null;
            lastHitBy = -1;
            StartSpot(Pvp.Round, out var p, out var r);
            local.Revive(p, r);
            local.ProtectedUntil = -1f;
            Follow(local);
            CameraDirector.Instance?.Recenter();
            input?.ClearAll();
        }

        // ================================================================== your fall
        /// <summary>Another player's blow reached your tree (<see cref="NetStage"/>): they get the kill if you fall soon.</summary>
        public void NoteHit(int from)
        {
            lastHitBy = from;
            lastHitAt = Time.time;
        }

        void OnLocalDied()
        {
            int killer = Time.time - lastHitAt <= Pvp.KillCreditSeconds ? lastHitBy : -1;
            lastHitBy = -1;
            cs.PvpReportDeath(killer);
            if (afterDeath != null) StopCoroutine(afterDeath);
            afterDeath = StartCoroutine(Pvp.Rounds ? SpectateRoutine() : RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            // no YOU DIED card here: it outlasts the wait. The HUD counts down to standing up instead.
            Pvp.RespawnAt = Time.realtimeSinceStartup + Pvp.RespawnDelay;
            yield return new WaitForSeconds(0.9f);
            AudioManager.Play2D(Sfx.YouDied, 0.55f);
            while (Time.realtimeSinceStartup < Pvp.RespawnAt) yield return null;
            Pvp.RespawnAt = -1f;
            if (Pvp.Phase == PvpPhase.MatchOver || !local.IsDead) { afterDeath = null; yield break; }
            if (hud != null) yield return hud.FadeScreen(1f, 0.35f);
            RespawnSpot(out var p, out var r);
            local.Revive(p, r);
            local.ProtectedUntil = Time.time + Pvp.SpawnProtection;
            Follow(local);
            CameraDirector.Instance?.Recenter();
            if (hud != null) yield return hud.FadeScreen(0f, 0.5f);
            afterDeath = null;
        }

        IEnumerator SpectateRoutine()
        {
            yield return new WaitForSeconds(1.2f);
            AudioManager.Play2D(Sfx.YouDied, 0.8f);
            hud?.ShowDeath();
            yield return new WaitForSeconds(2.6f);
            while (local.IsDead && (Pvp.Phase == PvpPhase.Fight || Pvp.Phase == PvpPhase.RoundOver))
            {
                var who = Watch();
                Follow(who != null ? who.avatar : local);
                Pvp.Spectating = who != null ? who.name : null;
                yield return new WaitForSeconds(0.5f);
            }
            Pvp.Spectating = null;
            afterDeath = null;
        }

        /// <summary>Who to watch while you're down: a living teammate first, then whoever is closest.</summary>
        Coop.Member Watch()
        {
            Coop.Member best = null;
            float bd = float.MaxValue;
            var me = Coop.Local;
            foreach (var m in Coop.Party)
            {
                if (m.isLocal || m.avatar == null || m.avatar.IsDead) continue;
                float d = (m.avatar.transform.position - local.transform.position).sqrMagnitude;
                if (Pvp.Mode == PvpMode.Teams && me != null && m.team != me.team) d += 1e6f;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        static void Follow(PlayerController pc)
        {
            var cd = CameraDirector.Instance;
            if (cd == null || pc == null) return;
            if (cd.player != pc.transform) cd.player = pc.transform;
        }
    }
}
