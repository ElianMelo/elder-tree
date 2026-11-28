using ElderTree.Player;
using UnityEngine;

namespace ElderTree
{
    /// <summary>How the players are split up in a PvP match.</summary>
    public enum PvpMode : byte
    {
        /// <summary>Two teams (Grove and Thorn); no friendly fire.</summary>
        Teams = 0,
        /// <summary>Everyone for themselves.</summary>
        FreeForAll = 1,
        /// <summary>One against one: exactly two players.</summary>
        Duel = 2,
    }

    /// <summary>What wins a PvP match.</summary>
    public enum PvpGoal : byte
    {
        /// <summary>Rounds without respawns: the first side to win two rounds.</summary>
        BestOf3 = 0,
        /// <summary>Rounds without respawns: the first side to win three rounds.</summary>
        BestOf5 = 1,
        /// <summary>Respawns: the first side to <see cref="Pvp.KillTarget"/> kills (the host picks the number).</summary>
        FirstToKills = 2,
    }

    /// <summary>Where a PvP match stands (the host decides; everyone follows).</summary>
    public enum PvpPhase : byte
    {
        None = 0,
        /// <summary>The stage is loading on someone's machine.</summary>
        Waiting = 1,
        /// <summary>Everyone at their start, frozen, counting down.</summary>
        Countdown = 2,
        /// <summary>Blows land.</summary>
        Fight = 3,
        /// <summary>A round was decided: a breath before the next.</summary>
        RoundOver = 4,
        /// <summary>The match was decided: the results, then back to the lobby.</summary>
        MatchOver = 5,
    }

    /// <summary>
    /// What the game needs to know about a PvP match, without knowing how it is networked (the ElderTree.Net assembly
    /// fills it in, like <see cref="Coop"/>). A PvP session is a co-op session whose lobby has match settings and ready
    /// checks instead of a stage vote; in the stage there are no bosses, and other players' trees can be struck
    /// (<see cref="PvpTarget"/>).
    /// <para>Who decides what: the host keeps the score and the phase. Each player's own machine judges the blows that
    /// land on their tree (i-frames, guard) and reports their own death and who dealt the last blow.</para>
    /// </summary>
    public static class Pvp
    {
        // ------------------------------------------------------------------ tuning
        /// <summary>Player weapons are tuned against bosses: this much of a blow's damage reaches another tree.</summary>
        public const float DamageScale = 0.8f;
        /// <summary>No single blow takes more than this share of a tree's health (specials and blasts can't one-shot).</summary>
        public const float MaxHitFraction = 0.4f;
        /// <summary>First to N: the kill targets the host can pick.</summary>
        public static readonly int[] KillTargets = { 5, 10, 15, 20, 30 };
        public const int DefaultKillTarget = 10;
        /// <summary>First to N: seconds between falling and standing up again.</summary>
        public const float RespawnDelay = 3.5f;
        /// <summary>A fresh spawn can't be struck for this long.</summary>
        public const float SpawnProtection = 2f;
        /// <summary>Soulslike wake-up: after a knockdown, the tree can't be struck while it lies on the ground, while it
        /// stands up, and for this long after it is back on its feet (no hits you can't defend against).</summary>
        public const float WakeUpGrace = 0.4f;
        /// <summary>Seconds of countdown before each round (and before a First to N match).</summary>
        public const float CountdownSeconds = 3f;
        /// <summary>The last player to strike you within this many seconds gets the kill (a fall, a hazard).</summary>
        public const float KillCreditSeconds = 10f;
        public const int MaxTeams = 2;

        // ------------------------------------------------------------------ lobby settings (the host's, as last told)
        /// <summary>This session is a PvP lobby / match (set by the network layer).</summary>
        public static bool Active;
        public static PvpMode Mode = PvpMode.FreeForAll;
        public static PvpGoal Goal = PvpGoal.BestOf3;
        /// <summary>Arena: stage catalog index, or <see cref="ArenaRandom"/>.</summary>
        public static int Arena = ArenaRandom;
        public const int ArenaRandom = 200;
        /// <summary>First to N: kills needed (one of <see cref="KillTargets"/>).</summary>
        public static int KillTarget = DefaultKillTarget;

        /// <summary>A match is running in the current stage.</summary>
        public static bool InMatch => Active && Coop.InStage;

        // ------------------------------------------------------------------ match state (the host's, as last told)
        public static PvpPhase Phase;
        public static int Round;
        /// <summary>Realtime (Time.realtimeSinceStartup) when the current phase ends (countdowns, intermissions); negative: open.</summary>
        public static float PhaseEnds = -1f;
        /// <summary>Who won the round (RoundOver) or the match (MatchOver): a team index, a player id, or -1 for a draw / nobody.</summary>
        public static int Winner = -1;
        public static readonly int[] TeamWins = new int[MaxTeams];

        public static bool Rounds => Goal != PvpGoal.FirstToKills;
        public static int RoundsToWin => Goal == PvpGoal.BestOf5 ? 3 : 2;
        /// <summary>Blows only land while the round is being fought.</summary>
        public static bool DamageOpen => InMatch && Phase == PvpPhase.Fight;
        public static float PhaseRemaining => PhaseEnds < 0f ? -1f : Mathf.Max(0f, PhaseEnds - Time.realtimeSinceStartup);

        /// <summary>Raised when the lobby settings, the teams, the ready marks or the match state change.</summary>
        public static event System.Action Changed;
        public static void RaiseChanged() => Changed?.Invoke();

        /// <summary>A tree fell (killer id, or -1 for none; victim id). For the kill feed.</summary>
        public static event System.Action<int, int> Killed;
        public static void RaiseKilled(int killer, int victim) => Killed?.Invoke(killer, victim);

        // ------------------------------------------------------------------ your own tree (set by the network layer)
        /// <summary>First to N: realtime your fallen tree stands up again (negative: not waiting).</summary>
        public static float RespawnAt = -1f;
        /// <summary>Rounds: the player you're watching while you're down (null: nobody).</summary>
        public static string Spectating;

        public static void ResetMatch()
        {
            Phase = PvpPhase.None;
            Round = 0;
            PhaseEnds = -1f;
            Winner = -1;
            RespawnAt = -1f;
            Spectating = null;
            for (int i = 0; i < TeamWins.Length; i++) TeamWins[i] = 0;
            foreach (var m in Coop.Party) { m.kills = m.deaths = m.roundWins = 0; m.alive = true; }
        }

        public static void ResetAll()
        {
            Active = false;
            Mode = PvpMode.FreeForAll;
            Goal = PvpGoal.BestOf3;
            Arena = ArenaRandom;
            KillTarget = DefaultKillTarget;
            ResetMatch();
            RaiseChanged();
        }

        // ------------------------------------------------------------------ who fights whom
        public static bool IsEnemy(Coop.Member a, Coop.Member b) =>
            a != null && b != null && a != b && (Mode != PvpMode.Teams || a.team != b.team);

        /// <summary>Is this tree (another player's) an enemy of yours?</summary>
        public static bool IsEnemy(PlayerController pc)
        {
            if (pc == null || !InMatch) return false;
            return IsEnemy(Coop.Local, Coop.Find(pc.NetId));
        }

        /// <summary>A team's score: rounds won, or kills in First to N.</summary>
        public static int TeamScore(int team)
        {
            if (Rounds) return team >= 0 && team < TeamWins.Length ? TeamWins[team] : 0;
            int k = 0;
            foreach (var m in Coop.Party) if (m.team == team) k += m.kills;
            return k;
        }

        /// <summary>A player's score: rounds won, or kills in First to N.</summary>
        public static int Score(Coop.Member m) => m == null ? 0 : Rounds ? m.roundWins : m.kills;

        /// <summary>What a score is out of (rounds to win, or the kill target).</summary>
        public static int ScoreTarget => Rounds ? RoundsToWin : KillTarget;

        // ------------------------------------------------------------------ names and colours
        public static string ModeName(PvpMode m) => m switch
        {
            PvpMode.Teams => "Team Fight",
            PvpMode.Duel => "Duel (1 v 1)",
            _ => "Free for All",
        };

        public static string ModeHelp(PvpMode m) => m switch
        {
            PvpMode.Teams => "Two teams, Grove against Thorn. Your own team can't be struck.",
            PvpMode.Duel => "One against one. Exactly two players.",
            _ => "Every tree for itself.",
        };

        public static string GoalName(PvpGoal g) => g switch
        {
            PvpGoal.BestOf5 => "Best of 5",
            PvpGoal.FirstToKills => $"First to {KillTarget} kills",
            _ => "Best of 3",
        };

        public static string GoalHelp(PvpGoal g) => g switch
        {
            PvpGoal.BestOf5 => "Rounds, no respawns: the first to win three rounds takes the match.",
            PvpGoal.FirstToKills => $"Fallen trees stand up again after a few seconds. The first to {KillTarget} kills wins.",
            _ => "Rounds, no respawns: the first to win two rounds takes the match.",
        };

        public static string TeamName(int team) => team == 1 ? "THORN" : "GROVE";

        public static Color TeamColor(int team) => team == 1
            ? new Color(0.88f, 0.42f, 0.36f)
            : new Color(0.52f, 0.80f, 0.56f);

        /// <summary>The colour a player is drawn in: their team in a Team Fight, their slot otherwise.</summary>
        public static Color ColorOf(Coop.Member m) => m == null ? Color.white : Mode == PvpMode.Teams ? TeamColor(m.team) : Coop.SlotColor(m.slot);

        /// <summary>
        /// Can the host start the match? <paramref name="team0"/> / <paramref name="team1"/>: team sizes;
        /// <paramref name="notReady"/>: players other than the host who are not ready. Used by the lobby and the server alike.
        /// </summary>
        public static bool CanStart(PvpMode mode, int players, int team0, int team1, int notReady, out string why)
        {
            why = null;
            if (players < 2) why = "Waiting for a second player.";
            else if (mode == PvpMode.Duel && players != 2) why = "A duel is for exactly two players.";
            else if (mode == PvpMode.Teams && (team0 == 0 || team1 == 0)) why = "Each team needs at least one player.";
            else if (notReady > 0) why = notReady == 1 ? "Waiting for one player to be ready." : $"Waiting for {notReady} players to be ready.";
            return why == null;
        }

        /// <summary><see cref="CanStart(PvpMode,int,int,int,int,out string)"/> for the party as it stands.</summary>
        public static bool CanStartNow(out string why)
        {
            int t0 = 0, t1 = 0, notReady = 0;
            foreach (var m in Coop.Party)
            {
                if (m.team == 1) t1++; else t0++;
                if (!m.isHost && !m.ready) notReady++;
            }
            return CanStart(Mode, Coop.Party.Count, t0, t1, notReady, out why);
        }
    }
}
