using System;
using System.Collections;
using ElderTree.Combat;
using ElderTree.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElderTree.Net
{
    /// <summary>
    /// Plays a PvP match by itself (started with <c>-pvpTest host|join</c>, same flags as the co-op test plus
    /// <c>-pvpMode 0|1|2</c> (Team Fight, Free for All, Duel) and <c>-pvpGoal 0|1|2</c> (Best of 3, Best of 5, First to 10)):
    /// <code>
    /// ElderTree.exe -pvpTest host -coopProfile p1 -coopPlayers 2 -coopStage 0 -pvpMode 2 -pvpGoal 0 -coopShots D:\shots
    /// ElderTree.exe -pvpTest join -coopProfile p2 -coopShots D:\shots
    /// </code>
    /// The host opens a PvP lobby, sets the match up and starts it once the others are ready; the joiner marks ready.
    /// In the stage each tree strikes its nearest enemy through that enemy's <see cref="PvpTarget"/> (the same path a
    /// sword or an arrow takes), the host faster, so the host should take the match. After the results everyone should be
    /// back in the lobby. Progress goes to the log as "[CoopTest]".
    /// </summary>
    public partial class CoopAutoTest
    {
        IEnumerator PvpRun()
        {
            int.TryParse(Arg("-pvpMode") ?? "2", out int mode);
            int.TryParse(Arg("-pvpGoal") ?? "0", out int goal);
            Log($"PVP role={role} players={players} stage={stage} mode={(PvpMode)mode} goal={(PvpGoal)goal}");
            var s = CoopSession.Ensure();
            FindAnyObjectByType<UI.MainMenuScreen>()?.OpenPvp();
            s.Changed += () => Log($"changed: working={s.Working} err={s.Error} phase={s.CurrentPhase} party={Coop.Party.Count} pvp={Pvp.Active} code={s.Code}");

            if (role == "host")
            {
                s.Host(true);
                while (!s.Connected) { if (!string.IsNullOrEmpty(s.Error)) { Log("FAILED " + s.Error); yield break; } yield return null; }
                Log("hosting pvp, code " + s.Code);
                while (Coop.Party.Count < players) yield return null;
                yield return new WaitForSeconds(1f);
                s.PvpSetup((PvpMode)mode, (PvpGoal)goal, stage);
                yield return new WaitForSeconds(1f);
                Shot("lobby_set");
            }
            else
            {
                while (!s.Connected)
                {
                    var found = s.Browse(true);
                    while (!found.IsCompleted) yield return null;
                    if (found.Result.Count > 0)
                    {
                        Log("joining " + found.Result[0].Name);
                        s.JoinById(found.Result[0].Id);
                        float t = 0f;
                        while (!s.Connected && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
                    }
                    else yield return new WaitForSeconds(3f);
                }
                Log("joined pvp lobby, party of " + Coop.Party.Count + " pvp=" + Pvp.Active);
            }

            for (int match = 0; match < 2; match++)
            {
                while (s.CurrentPhase != CoopSession.Phase.Lobby || SceneManager.GetActiveScene().name != SceneFlow.MainMenu) yield return null;
                yield return new WaitForSeconds(2f);
                FindAnyObjectByType<UI.MainMenuScreen>()?.OpenPvp();
                if (role == "host")
                {
                    if (match == 0)
                    {
                        // names: rename yourself and the lobby inside it; the joiner should see both
                        s.SetPlayerName("Oakheart");
                        s.SetLobbyName("The Rotting Pit");
                        yield return new WaitForSeconds(2f);
                        Log($"host renamed: lobby='{s.SessionName}' party=[{Names()}]");
                        Shot("lobby_renamed");
                    }
                    // a second match: change the rules (first to 5 kills) and wait for the ready marks again
                    if (match == 1) { s.PvpSetup(Pvp.Mode, PvpGoal.FirstToKills, stage, 5); yield return new WaitForSeconds(1f); }
                    string why = null;
                    float w = 0f;
                    while (!Pvp.CanStartNow(out why) && w < 60f) { w += Time.unscaledDeltaTime; yield return null; }
                    Log($"lobby: mode={Pvp.Mode} goal={Pvp.Goal} kills={Pvp.KillTarget} arena={Pvp.Arena} canStart={why == null} ({why}) party=[{Names()}]");
                    Shot($"lobby_ready{match}");
                    s.PvpStart();
                    Log("host starts the match");
                }
                else
                {
                    // wait for the host's rules, then mark ready (a rules change clears it: mark again)
                    float w = 0f;
                    while (w < 60f && s.CurrentPhase == CoopSession.Phase.Lobby)
                    {
                        var me = Coop.Local;
                        if (me != null && !me.ready)
                        {
                            yield return new WaitForSeconds(1.5f);
                            if (match == 0) yield return new WaitForSeconds(3f);         // let the host's renames arrive
                            s.PvpSetReady(true);
                            Log($"ready: lobby='{s.SessionName}' party=[{Names()}] kills={Pvp.KillTarget}");
                        }
                        w += 0.5f;
                        yield return new WaitForSeconds(0.5f);
                    }
                }
                while (!Coop.InStage || PvpStage.Instance == null) yield return null;
                Log("in pvp stage " + SceneManager.GetActiveScene().name);
                yield return PvpFight(match);
            }
            // leave this machine's saved names as they were
            PlayerPrefs.DeleteKey("eldertree.online.name");
            PlayerPrefs.DeleteKey("eldertree.online.lobby");
            Log("DONE pvp");
        }

        static string Names()
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var m in Coop.Party) parts.Add(m.name);
            return string.Join(", ", parts);
        }

        IEnumerator PvpFight(int match)
        {
            var me = PlayerController.Instance;
            float t = 0f;
            while (Pvp.Phase != PvpPhase.Countdown && t < 40f) { t += Time.deltaTime; yield return null; }
            Log($"countdown round {Pvp.Round} at {me.transform.position} gameplay={PlayerInputReader_Enabled()}");
            yield return new WaitForSeconds(1.2f);
            Shot($"m{match}_countdown");
            while (Pvp.Phase == PvpPhase.Countdown) yield return null;
            Log($"phase {Pvp.Phase} gameplay={PlayerInputReader_Enabled()}");
            Shot($"m{match}_fight");

            // the remote tree must have a hurtbox that a weapon's overlap finds
            foreach (var m in Coop.Party)
            {
                if (m.isLocal || m.avatar == null) continue;
                var cols = Physics.OverlapSphere(m.avatar.transform.position + Vector3.up, 0.6f, 1 << Explosions.HurtboxLayer, QueryTriggerInteraction.Collide);
                bool found = false;
                foreach (var c in cols) { var hb = c.GetComponent<Hurtbox>(); if (hb != null && hb.Owner is PvpTarget) found = true; }
                Log($"remote {m.name}: hurtbox found={found} target={(m.avatar.GetComponent<Targetable>() != null)} alive={m.avatar.GetComponent<PvpTarget>()?.IsAlive}");
            }

            float strikeEvery = role == "host" ? 0.6f : 1.7f;
            var weight = match == 1 && role == "host" ? ImpactWeight.Slam : ImpactWeight.Heavy;
            int downedHits = 0;
            System.Action<DamageInfo> onHurt = _ => { if (me.Downed || me.PvpUntouchable) { downedHits++; Log("BUG: struck while downed/protected"); } };
            me.Hurt += onHurt;
            int tries = 0, landedN = 0;
            float last = 0f, shotRound = -1, logAt = 0f;
            int lastPhaseRound = -1;
            PvpPhase lastPhase = Pvp.Phase;
            while (Pvp.Phase != PvpPhase.MatchOver && Coop.InStage)
            {
                if (Pvp.Phase != lastPhase || Pvp.Round != lastPhaseRound)
                {
                    Log($"phase {lastPhase} -> {Pvp.Phase} round {Pvp.Round} winner {Pvp.Winner} teamWins {Pvp.TeamWins[0]}-{Pvp.TeamWins[1]} me hp={me.stats.Health:F0} dead={me.IsDead}");
                    if (Pvp.Phase == PvpPhase.RoundOver && shotRound != Pvp.Round) { shotRound = Pvp.Round; Shot($"m{match}_round{Pvp.Round}_over"); }
                    lastPhase = Pvp.Phase;
                    lastPhaseRound = Pvp.Round;
                }
                if (Pvp.DamageOpen && !me.IsDead && Time.time - last > strikeEvery)
                {
                    last = Time.time;
                    var target = NearestEnemy(me);
                    if (target != null)
                    {
                        var p = target.transform.position + Vector3.up * 1.2f;
                        bool landed = target.ReceiveHit(new DamageInfo { damage = 240f, poiseDamage = 20f, point = p,
                            direction = (target.transform.position - me.transform.position).normalized, weight = weight, source = me.gameObject });
                        tries++; if (landed) landedN++;
                        if (Time.time - logAt > 2f) { logAt = Time.time; Log($"strike {target.Player.name} landed={landed} (landed {landedN}/{tries}, remote invuln={target.Player.Invulnerable})"); }
                    }
                }
                yield return null;
            }
            me.Hurt -= onHurt;
            Log($"match over: winner={Pvp.Winner} teamWins {Pvp.TeamWins[0]}-{Pvp.TeamWins[1]} strikes landed {landedN}/{tries} downedHits={downedHits}");
            foreach (var m in Coop.Party) Log($"  {m.name} team={m.team} kills={m.kills} deaths={m.deaths} rounds={m.roundWins}");
            yield return new WaitForSeconds(1.5f);
            Shot($"m{match}_results");
            float w = 0f;
            while (Coop.InStage && w < 30f) { w += Time.deltaTime; yield return null; }
            Log("left the stage, phase " + CoopSession.Instance?.CurrentPhase);
            yield return new WaitForSeconds(3f);
            Shot($"m{match}_lobby_after");
        }

        static bool PlayerInputReader_Enabled() => InputHandling.PlayerInputReader.Instance != null && InputHandling.PlayerInputReader.Instance.GameplayEnabled;

        static PvpTarget NearestEnemy(PlayerController me)
        {
            PvpTarget best = null;
            float bd = float.MaxValue;
            foreach (var pc in PlayerController.All)
            {
                if (pc == null || pc == me) continue;
                var t = pc.GetComponent<PvpTarget>();
                if (t == null || !t.IsAlive) continue;
                float d = (pc.transform.position - me.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }
    }
}
