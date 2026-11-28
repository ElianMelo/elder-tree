using System.Collections.Generic;
using FishNet.Transporting;
using UnityEngine;

namespace ElderTree.Net
{
    /// <summary>
    /// PvP on top of the co-op session. The party room becomes a match lobby: the host picks the mode (Team Fight,
    /// Free for All, Duel), the goal (Best of 3, Best of 5, First to 10 kills) and the arena; players pick a team
    /// (Team Fight) and mark themselves ready; the host starts the match once everyone else is ready.
    /// <para>In the stage the host's server half keeps the score: Waiting (until everyone has loaded), Countdown
    /// (everyone at their start), Fight, RoundOver (a breath, then the next round), MatchOver (the results, then back
    /// to the lobby). Each player reports their own fall and who struck them last (<see cref="Msg.PvpDied"/>); the
    /// server credits the kill, decides rounds, and tells everyone (<see cref="Msg.PvpMatch"/>, <see cref="Msg.PvpKill"/>).</para>
    /// </summary>
    public partial class CoopSession
    {
        public const string PvpSessionType = "eldertree-pvp";
        /// <summary>Session property that tells PvP lobbies from co-op parties when browsing.</summary>
        const string ModeKey = "mode", ModePvp = "pvp", ModeCoop = "coop";

        const float LoadedGrace = 2.5f, RoundOverSeconds = 4f, MatchOverSeconds = 10f;

        // ================================================================== client: actions
        /// <summary>Host: change the match settings (everyone else's ready mark is cleared: they agree to the new terms).</summary>
        public void PvpSetup(PvpMode mode, PvpGoal goal, int arena, int killTarget = -1)
        {
            if (!IsHost) return;
            if (killTarget <= 0) killTarget = Pvp.KillTarget;
            w.Reset();
            w.Byte((byte)mode);
            w.Byte((byte)goal);
            w.Byte((byte)Mathf.Clamp(arena, 0, 255));
            w.Byte((byte)Mathf.Clamp(killTarget, 1, 255));
            SendToServer(Msg.PvpSetup, w.ToArray(), Channel.Reliable);
        }

        public void PvpSetReady(bool ready)
        {
            w.Reset();
            w.Bool(ready);
            SendToServer(Msg.PvpReady, w.ToArray(), Channel.Reliable);
        }

        public void PvpSetTeam(int team)
        {
            w.Reset();
            w.Byte((byte)Mathf.Clamp(team, 0, Pvp.MaxTeams - 1));
            SendToServer(Msg.PvpTeam, w.ToArray(), Channel.Reliable);
        }

        /// <summary>Host: begin the match (the server checks the teams and the ready marks again).</summary>
        public void PvpStart() { if (IsHost) SendToServer(Msg.PvpStart, null, Channel.Reliable); }

        /// <summary>My tree fell; <paramref name="killer"/> struck it last (-1: nobody).</summary>
        internal void PvpReportDeath(int killer)
        {
            w.Reset();
            w.Int(killer);
            SendToServer(Msg.PvpDied, w.ToArray(), Channel.Reliable);
        }

        // ================================================================== client: what the server says
        void ReadPvpLobby(ref NetReader r)
        {
            Pvp.Active = true;
            Pvp.Mode = (PvpMode)r.Byte();
            Pvp.Goal = (PvpGoal)r.Byte();
            Pvp.Arena = r.Byte();
            Pvp.KillTarget = Mathf.Max(1, (int)r.Byte());
            int n = r.Byte();
            for (int i = 0; i < n; i++)
            {
                int id = r.Int();
                int team = r.Byte();
                bool ready = r.Bool();
                var m = Coop.Find(id);
                if (m == null) continue;
                m.team = team;
                m.ready = ready;
            }
            Pvp.RaiseChanged();
            Coop.RaisePartyChanged();
            Notify();
        }

        void ReadPvpMatch(ref NetReader r)
        {
            Pvp.Phase = (PvpPhase)r.Byte();
            Pvp.Round = r.Byte();
            float remaining = r.Float();
            Pvp.PhaseEnds = remaining < 0f ? -1f : Time.realtimeSinceStartup + remaining;
            Pvp.Winner = r.Int();
            for (int t = 0; t < Pvp.MaxTeams; t++) Pvp.TeamWins[t] = r.Byte();
            int n = r.Byte();
            for (int i = 0; i < n; i++)
            {
                int id = r.Int();
                int kills = r.Byte(), deaths = r.Byte(), wins = r.Byte();
                bool alive = r.Bool();
                var m = Coop.Find(id);
                if (m == null) continue;
                m.kills = kills;
                m.deaths = deaths;
                m.roundWins = wins;
                m.alive = alive;
            }
            Pvp.RaiseChanged();
            Notify();
        }

        void ReadPvpKill(ref NetReader r)
        {
            int killer = r.Int(), victim = r.Int();
            Pvp.RaiseKilled(killer, victim);
        }

        // ================================================================== server: lobby
        bool svPvp;
        PvpMode svMode = PvpMode.FreeForAll;
        PvpGoal svGoal = PvpGoal.BestOf3;
        int svArena = Pvp.ArenaRandom;
        int svKillTarget = Pvp.DefaultKillTarget;
        readonly Dictionary<int, int> svTeam = new();
        readonly HashSet<int> svReady = new();

        class Tally { public int kills, deaths, wins; public bool alive = true; }
        readonly Dictionary<int, Tally> svTally = new();
        PvpPhase svMatch;
        int svRound, svWinner = -1;
        float svMatchEnds = -1f, svLoadedAt = -1f;
        bool svDecided;
        readonly int[] svTeamWins = new int[Pvp.MaxTeams];

        bool SvRounds => svGoal != PvpGoal.FirstToKills;
        int SvRoundsToWin => svGoal == PvpGoal.BestOf5 ? 3 : 2;

        void ResetPvpServer()
        {
            svPvp = false;
            svMode = PvpMode.FreeForAll;
            svGoal = PvpGoal.BestOf3;
            svArena = Pvp.ArenaRandom;
            svKillTarget = Pvp.DefaultKillTarget;
            svTeam.Clear();
            svReady.Clear();
            svTally.Clear();
            svMatch = PvpPhase.None;
            svRound = 0;
            svWinner = -1;
            svMatchEnds = svLoadedAt = -1f;
            svDecided = false;
        }

        int TeamOf(int id) => svTeam.TryGetValue(id, out int t) ? t : 0;

        /// <summary>A newcomer goes to the smaller team.</summary>
        void ServerPvpJoined(int id)
        {
            if (!svPvp) return;
            int a = 0, b = 0;
            foreach (var e in roster) if (e.id != id) { if (TeamOf(e.id) == 1) b++; else a++; }
            svTeam[id] = b < a ? 1 : 0;
            ServerBroadcastPvpLobby();
            if (svMatch != PvpPhase.None) ServerBroadcastPvpMatch();
        }

        void ServerPvpLeft(int id)
        {
            if (!svPvp) return;
            svTeam.Remove(id);
            svReady.Remove(id);
            svTally.Remove(id);
            ServerBroadcastPvpLobby();
            if (svPhase != Phase.Stage || svMatch == PvpPhase.MatchOver || svMatch == PvpPhase.None) return;
            // the match goes on while there is still someone to fight
            if (!ServerPvpStillContested(out int lastSide)) { ServerPvpEnd(lastSide); return; }
            if (svMatch == PvpPhase.Fight) ServerPvpEvaluateRound();
            ServerBroadcastPvpMatch();
        }

        /// <summary>Are there still two sides in the match? If not, <paramref name="lastSide"/> is who is left (-1 nobody).</summary>
        bool ServerPvpStillContested(out int lastSide)
        {
            lastSide = -1;
            if (svMode == PvpMode.Teams)
            {
                int a = 0, b = 0;
                foreach (var e in roster) if (TeamOf(e.id) == 1) b++; else a++;
                if (a > 0 && b > 0) return true;
                lastSide = a > 0 ? 0 : b > 0 ? 1 : -1;
                return false;
            }
            if (roster.Count >= 2) return true;
            lastSide = roster.Count == 1 ? roster[0].id : -1;
            return false;
        }

        /// <summary>The PvP messages; false for anything else.</summary>
        bool ServerPvpPacket(int from, Msg kind, ref NetReader r)
        {
            switch (kind)
            {
                case Msg.PvpSetup:
                    if (!svPvp || from != HostConnId || svPhase != Phase.Lobby) return true;
                    {
                        var mode = (PvpMode)r.Byte();
                        var goal = (PvpGoal)r.Byte();
                        int arena = r.Byte();
                        int kills = r.Byte();
                        if (System.Array.IndexOf(Pvp.KillTargets, kills) < 0) kills = svKillTarget;
                        if ((byte)mode > (byte)PvpMode.Duel || (byte)goal > (byte)PvpGoal.FirstToKills) return true;
                        if (arena != Pvp.ArenaRandom && (arena < 0 || arena >= Stages.Count)) arena = Pvp.ArenaRandom;
                        if (mode != svMode || goal != svGoal || arena != svArena || kills != svKillTarget) svReady.Clear();
                        svKillTarget = kills;
                        svMode = mode;
                        svGoal = goal;
                        svArena = arena;
                    }
                    ServerBroadcastPvpLobby();
                    return true;
                case Msg.PvpReady:
                    if (!svPvp || svPhase != Phase.Lobby || !roster.Exists(e => e.id == from)) return true;
                    if (r.Bool()) svReady.Add(from); else svReady.Remove(from);
                    ServerBroadcastPvpLobby();
                    return true;
                case Msg.PvpTeam:
                    if (!svPvp || svPhase != Phase.Lobby || !roster.Exists(e => e.id == from)) return true;
                    svTeam[from] = Mathf.Clamp(r.Byte(), 0, Pvp.MaxTeams - 1);
                    ServerBroadcastPvpLobby();
                    return true;
                case Msg.PvpStart:
                    if (!svPvp || from != HostConnId || svPhase != Phase.Lobby) return true;
                    {
                        int t0 = 0, t1 = 0, notReady = 0;
                        foreach (var e in roster)
                        {
                            if (TeamOf(e.id) == 1) t1++; else t0++;
                            if (e.id != HostConnId && !svReady.Contains(e.id)) notReady++;
                        }
                        if (!Pvp.CanStart(svMode, roster.Count, t0, t1, notReady, out _)) return true;
                        int stage = svArena == Pvp.ArenaRandom || svArena >= Stages.Count
                            ? (Stages.Count > 0 ? Random.Range(0, Stages.Count) : 0) : svArena;
                        ServerSetPhase(Phase.Stage, stage);
                    }
                    return true;
                case Msg.PvpDied:
                    if (svPvp && svPhase == Phase.Stage) ServerPvpDied(from, r.Int());
                    return true;
            }
            return false;
        }

        void ServerBroadcastPvpLobby()
        {
            if (!svPvp) return;
            w.Reset();
            w.Byte((byte)svMode);
            w.Byte((byte)svGoal);
            w.Byte((byte)svArena);
            w.Byte((byte)svKillTarget);
            w.Byte((byte)roster.Count);
            foreach (var e in roster)
            {
                w.Int(e.id);
                w.Byte((byte)TeamOf(e.id));
                w.Bool(svReady.Contains(e.id));
            }
            nm.ServerManager.Broadcast(Packet(Msg.PvpLobby, w.ToArray()), false, Channel.Reliable);
        }

        /// <summary>The party set out (Stage) or came back (Lobby).</summary>
        void ServerPvpPhase(Phase ph)
        {
            if (!svPvp) return;
            if (ph == Phase.Stage)
            {
                svTally.Clear();
                foreach (var e in roster) svTally[e.id] = new Tally();
                for (int i = 0; i < svTeamWins.Length; i++) svTeamWins[i] = 0;
                svRound = 0;
                svWinner = -1;
                svDecided = false;
                svLoadedAt = -1f;
                svMatch = PvpPhase.Waiting;
                svMatchEnds = -1f;
                ServerBroadcastPvpMatch();
            }
            else
            {
                svMatch = PvpPhase.None;
                svReady.Clear();
                ServerBroadcastPvpLobby();
            }
        }

        // ================================================================== server: the match
        void ServerPvpTick(float now)
        {
            switch (svMatch)
            {
                case PvpPhase.Waiting:
                    if (!ServerEveryoneLoaded) return;
                    if (svLoadedAt < 0f) svLoadedAt = now;
                    if (now - svLoadedAt >= LoadedGrace) ServerPvpStartRound(now);
                    break;
                case PvpPhase.Countdown:
                    if (now < svMatchEnds) return;
                    svMatch = PvpPhase.Fight;
                    svMatchEnds = -1f;
                    ServerPvpEvaluateRound();       // someone fell off the map during the countdown
                    ServerBroadcastPvpMatch();
                    break;
                case PvpPhase.RoundOver:
                    if (now < svMatchEnds) return;
                    if (svDecided) ServerPvpEnd(ServerPvpLeader());
                    else ServerPvpStartRound(now);
                    break;
                case PvpPhase.MatchOver:
                    if (now >= svMatchEnds) ServerSetPhase(Phase.Lobby);
                    break;
            }
        }

        void ServerPvpStartRound(float now)
        {
            svRound++;
            foreach (var e in roster)
            {
                if (!svTally.TryGetValue(e.id, out var t)) svTally[e.id] = t = new Tally();
                t.alive = true;
            }
            svWinner = -1;
            svMatch = PvpPhase.Countdown;
            svMatchEnds = now + Pvp.CountdownSeconds + 0.8f;    // "ROUND N", then 3, 2, 1
            ServerBroadcastPvpMatch();
        }

        void ServerPvpDied(int victim, int killer)
        {
            if (svMatch != PvpPhase.Countdown && svMatch != PvpPhase.Fight && svMatch != PvpPhase.RoundOver) return;
            if (!svTally.TryGetValue(victim, out var v)) return;
            bool roundOpen = svMatch == PvpPhase.Countdown || svMatch == PvpPhase.Fight;
            if (SvRounds && !v.alive) return;                       // already down this round
            if (roundOpen) v.alive = false;
            v.deaths++;
            // credit: another player, still here, and (Team Fight) on the other team
            if (killer == victim || !svTally.TryGetValue(killer, out var k) || (svMode == PvpMode.Teams && TeamOf(killer) == TeamOf(victim)))
                killer = -1;
            else k.kills++;
            w.Reset();
            w.Int(killer);
            w.Int(victim);
            nm.ServerManager.Broadcast(Packet(Msg.PvpKill, w.ToArray()), false, Channel.Reliable);

            if (!SvRounds)
            {
                // First to N: respawns; the match ends when a side reaches the target
                if (svMatch == PvpPhase.Fight)
                {
                    int lead = ServerPvpLeader();
                    if (lead >= 0 && ServerPvpScore(lead) >= svKillTarget) { ServerPvpEnd(lead); return; }
                }
            }
            else if (svMatch == PvpPhase.Fight) ServerPvpEvaluateRound();
            ServerBroadcastPvpMatch();
        }

        /// <summary>Rounds: is one side the last standing? Then the round goes to it (or to nobody, if nobody stands).</summary>
        void ServerPvpEvaluateRound()
        {
            if (!SvRounds || svMatch != PvpPhase.Fight) return;
            int winner;
            if (svMode == PvpMode.Teams)
            {
                int a = 0, b = 0;
                foreach (var e in roster)
                    if (svTally.TryGetValue(e.id, out var t) && t.alive) { if (TeamOf(e.id) == 1) b++; else a++; }
                if (a > 0 && b > 0) return;
                winner = a > 0 ? 0 : b > 0 ? 1 : -1;
                if (winner >= 0)
                {
                    svTeamWins[winner]++;
                    foreach (var e in roster) if (TeamOf(e.id) == winner && svTally.TryGetValue(e.id, out var t)) t.wins++;
                    svDecided = svTeamWins[winner] >= SvRoundsToWin;
                }
            }
            else
            {
                int standing = 0, last = -1;
                foreach (var e in roster)
                    if (svTally.TryGetValue(e.id, out var t) && t.alive) { standing++; last = e.id; }
                if (standing > 1) return;
                winner = standing == 1 ? last : -1;
                if (winner >= 0 && svTally.TryGetValue(winner, out var wt))
                {
                    wt.wins++;
                    svDecided = wt.wins >= SvRoundsToWin;
                }
            }
            svWinner = winner;
            svMatch = PvpPhase.RoundOver;
            svMatchEnds = Time.realtimeSinceStartup + RoundOverSeconds;
        }

        /// <summary>A side's score: rounds won, or kills in First to N (side: a team index in Team Fight, a player id otherwise).</summary>
        int ServerPvpScore(int side)
        {
            if (svMode == PvpMode.Teams)
            {
                if (SvRounds) return side >= 0 && side < svTeamWins.Length ? svTeamWins[side] : 0;
                int k = 0;
                foreach (var kv in svTally) if (TeamOf(kv.Key) == side) k += kv.Value.kills;
                return k;
            }
            return svTally.TryGetValue(side, out var t) ? (SvRounds ? t.wins : t.kills) : 0;
        }

        /// <summary>The side with the best score (-1 when tied at the top).</summary>
        int ServerPvpLeader()
        {
            var sides = new List<int>();
            if (svMode == PvpMode.Teams) { sides.Add(0); sides.Add(1); }
            else foreach (var e in roster) sides.Add(e.id);
            int best = -1, bestScore = -1;
            bool tie = false;
            foreach (var s in sides)
            {
                int sc = ServerPvpScore(s);
                if (sc > bestScore) { bestScore = sc; best = s; tie = false; }
                else if (sc == bestScore) tie = true;
            }
            return tie ? -1 : best;
        }

        void ServerPvpEnd(int winner)
        {
            svWinner = winner;
            svMatch = PvpPhase.MatchOver;
            svMatchEnds = Time.realtimeSinceStartup + MatchOverSeconds;
            ServerBroadcastPvpMatch();
        }

        void ServerBroadcastPvpMatch()
        {
            if (!svPvp) return;
            w.Reset();
            w.Byte((byte)svMatch);
            w.Byte((byte)Mathf.Clamp(svRound, 0, 255));
            w.Float(svMatchEnds < 0f ? -1f : Mathf.Max(0f, svMatchEnds - Time.realtimeSinceStartup));
            w.Int(svWinner);
            for (int t = 0; t < svTeamWins.Length; t++) w.Byte((byte)Mathf.Clamp(svTeamWins[t], 0, 255));
            int n = 0;
            foreach (var e in roster) if (svTally.ContainsKey(e.id)) n++;
            w.Byte((byte)n);
            foreach (var e in roster)
            {
                if (!svTally.TryGetValue(e.id, out var t)) continue;
                w.Int(e.id);
                w.Byte((byte)Mathf.Clamp(t.kills, 0, 255));
                w.Byte((byte)Mathf.Clamp(t.deaths, 0, 255));
                w.Byte((byte)Mathf.Clamp(t.wins, 0, 255));
                w.Bool(t.alive);
            }
            nm.ServerManager.Broadcast(Packet(Msg.PvpMatch, w.ToArray()), false, Channel.Reliable);
        }
    }
}
