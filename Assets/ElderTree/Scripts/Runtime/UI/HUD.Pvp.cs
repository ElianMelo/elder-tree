using System.Collections.Generic;
using ElderTree.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElderTree.UI
{
    /// <summary>
    /// PvP on the HUD (hidden outside a match):
    /// <list type="bullet">
    /// <item>The score, top centre: GROVE 2 · 1 THORN for a Team Fight; a chip per player (sorted by score) otherwise;
    /// with the round and what the match is played to.</item>
    /// <item>The call, centre screen: ROUND N, the 3-2-1 countdown, FIGHT, who took the round.</item>
    /// <item>The kill feed, top right; "you felled …" when your blow takes a tree down.</item>
    /// <item>Your own state, bottom centre: standing up in N (First to 10), who you're watching (rounds), spawn protection.</item>
    /// <item>The results at the end of the match: the winner, then every player's kills, deaths and score.</item>
    /// </list>
    /// </summary>
    public partial class HUD
    {
        VisualElement pvpRoot, pvpScore, pvpFeed, pvpResults, pvpResultsTable;
        Label pvpCall, pvpCallSub, pvpStatus, pvpFelled, pvpResultsTitle, pvpResultsSub;
        float pvpCallPop, pvpFelledT = -1f, pvpFightT = -1f;
        string pvpCallShown;
        int pvpCountShown = -1;
        PvpPhase pvpPhaseShown;
        string pvpScoreKey;
        readonly List<(Label line, float born)> pvpFeedLines = new();

        void BuildPvp()
        {
            pvpRoot = El("pvp", root);
            pvpScore = El("pvp-score", pvpRoot);
            pvpFeed = El("pvp-feed", pvpRoot);

            var call = El("pvp-call", pvpRoot);
            pvpCall = Lbl("", "pvp-call__text", call);
            ApplySerif(pvpCall);
            pvpCallSub = Lbl("", "pvp-call__sub", call);
            pvpFelled = Lbl("", "pvp-felled", pvpRoot);
            ApplySerif(pvpFelled);
            pvpStatus = Lbl("", "pvp-status", pvpRoot);
            ApplySerif(pvpStatus);

            pvpResults = El("pvp-results", pvpRoot);
            var col = El("pvp-results__col", pvpResults);
            pvpResultsTitle = Lbl("", "pvp-results__title", col);
            ApplySerif(pvpResultsTitle);
            pvpResultsSub = Lbl("", "pvp-results__sub", col);
            El("pvp-results__rule", col);
            pvpResultsTable = El("pvp-results__table", col);
            pvpResults.style.display = DisplayStyle.None;

            pvpRoot.style.display = DisplayStyle.None;
            Pvp.Killed += OnPvpKilled;
        }

        void TickPvp(float dt)
        {
            bool on = Pvp.InMatch;
            pvpRoot.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) return;
            dt = Time.unscaledDeltaTime;
            TickPvpScore();
            TickPvpCall(dt);
            TickPvpFeed();
            TickPvpStatus(dt);
            TickPvpResults();
        }

        // ================================================================== score
        static string Upper(Coop.Member m) => m != null && !string.IsNullOrEmpty(m.name) ? m.name.ToUpperInvariant() : "TREE";

        string ScoreRule() => Pvp.Rounds ? $"ROUND {Mathf.Max(1, Pvp.Round)}   ·   FIRST TO {Pvp.RoundsToWin} ROUNDS" : $"FIRST TO {Pvp.KillTarget} KILLS";

        void TickPvpScore()
        {
            // rebuilt only when something on it changes
            var sb = new System.Text.StringBuilder();
            sb.Append((int)Pvp.Mode).Append('|').Append(Pvp.Round).Append('|').Append(Pvp.TeamWins[0]).Append(',').Append(Pvp.TeamWins[1]);
            foreach (var m in Coop.Party) sb.Append('|').Append(m.id).Append(':').Append(m.kills).Append(':').Append(m.roundWins).Append(':').Append(m.team).Append(':').Append(m.alive);
            string key = sb.ToString();
            if (key == pvpScoreKey) return;
            pvpScoreKey = key;
            pvpScore.Clear();
            var me = Coop.Local;
            if (Pvp.Mode == PvpMode.Teams)
            {
                var row = El("pvp-score__row", pvpScore);
                for (int t = 0; t < Pvp.MaxTeams; t++)
                {
                    if (t == 1) Lbl("·", "pvp-score__dot", row);
                    var side = El("pvp-score__team" + (me != null && me.team == t ? " pvp-score__team--mine" : ""), row);
                    if (t == 1) side.style.flexDirection = FlexDirection.RowReverse;
                    var name = Lbl(Pvp.TeamName(t), "pvp-score__teamname", side);
                    name.style.color = Pvp.TeamColor(t);
                    ApplySerif(name);
                    var num = Lbl(Pvp.TeamScore(t).ToString(), "pvp-score__num", side);
                    ApplySerif(num);
                    // who's still up on that side (rounds)
                    var pips = El("pvp-score__pips", side);
                    foreach (var m in Coop.Party)
                    {
                        if (m.team != t) continue;
                        var pip = El("pvp-score__pip", pips);
                        pip.style.backgroundColor = Pvp.TeamColor(t) * (m.alive || !Pvp.Rounds ? 1f : 0.35f);
                    }
                }
            }
            else
            {
                var list = new List<Coop.Member>(Coop.Party);
                list.Sort((a, b) => Pvp.Score(b) != Pvp.Score(a) ? Pvp.Score(b).CompareTo(Pvp.Score(a)) : a.slot.CompareTo(b.slot));
                var row = El("pvp-score__row", pvpScore);
                foreach (var m in list)
                {
                    var chip = El("pvp-chip" + (m.isLocal ? " pvp-chip--mine" : "") + (Pvp.Rounds && !m.alive ? " pvp-chip--down" : ""), row);
                    El("pvp-chip__gem", chip).style.backgroundColor = Pvp.ColorOf(m);
                    Lbl(Upper(m), "pvp-chip__name", chip);
                    var num = Lbl(Pvp.Score(m).ToString(), "pvp-chip__num", chip);
                    ApplySerif(num);
                }
            }
            Lbl(ScoreRule(), "pvp-score__rule", pvpScore);
        }

        // ================================================================== the call
        string RoundWinnerText()
        {
            int w = Pvp.Winner;
            if (w < 0) return "NO TREE STANDS";
            if (Pvp.Mode == PvpMode.Teams)
            {
                var me = Coop.Local;
                return me != null && me.team == w ? "YOUR TEAM TAKES THE ROUND" : $"{Pvp.TeamName(w)} TAKES THE ROUND";
            }
            var m = Coop.Find(w);
            return m != null && m.isLocal ? "YOU TAKE THE ROUND" : $"{Upper(m)} TAKES THE ROUND";
        }

        string ScoreLine()
        {
            if (Pvp.Mode == PvpMode.Teams) return $"{Pvp.TeamName(0)}  {Pvp.TeamScore(0)}   ·   {Pvp.TeamScore(1)}  {Pvp.TeamName(1)}";
            var parts = new List<string>();
            foreach (var m in Coop.Party) parts.Add($"{Upper(m)} {Pvp.Score(m)}");
            return string.Join("    ", parts);
        }

        void TickPvpCall(float dt)
        {
            var ph = Pvp.Phase;
            if (ph != pvpPhaseShown)
            {
                if (ph == PvpPhase.Fight && pvpPhaseShown == PvpPhase.Countdown) pvpFightT = 0f;
                pvpPhaseShown = ph;
            }
            string text = "", sub = "";
            switch (ph)
            {
                case PvpPhase.Waiting:
                    text = "";
                    sub = "THE OTHERS ARE ON THEIR WAY";
                    break;
                case PvpPhase.Countdown:
                {
                    float rem = Pvp.PhaseRemaining;
                    if (rem > Pvp.CountdownSeconds)
                    {
                        text = Pvp.Rounds ? (Pvp.Round > 1 && IsMatchPoint() ? "MATCH POINT" : $"ROUND {Pvp.Round}") : Pvp.ModeName(Pvp.Mode).ToUpperInvariant();
                        sub = Pvp.Rounds ? (Pvp.Round > 1 ? ScoreLine() : Pvp.GoalName(Pvp.Goal).ToUpperInvariant()) : Pvp.GoalName(Pvp.Goal).ToUpperInvariant();
                        pvpCountShown = -1;
                    }
                    else
                    {
                        int n = Mathf.Clamp(Mathf.CeilToInt(rem), 1, 9);
                        text = n.ToString();
                        if (n != pvpCountShown) { pvpCountShown = n; pvpCallPop = 1f; AudioManager.Play2D(Sfx.UIMove, 0.9f, 0.8f); }
                    }
                    break;
                }
                case PvpPhase.Fight:
                    if (pvpFightT >= 0f)
                    {
                        pvpFightT += dt;
                        if (pvpFightT < 1.1f) text = "FIGHT";
                        else pvpFightT = -1f;
                    }
                    break;
                case PvpPhase.RoundOver:
                    text = RoundWinnerText();
                    sub = ScoreLine();
                    break;
            }
            if (text != pvpCallShown)
            {
                if (!string.IsNullOrEmpty(text) && text.Length > 1) pvpCallPop = 1f;
                pvpCallShown = text;
            }
            pvpCall.text = text;
            pvpCallSub.text = sub;
            pvpCall.EnableInClassList("pvp-call__text--big", text.Length <= 5);
            pvpCall.EnableInClassList("pvp-call__text--long", text.Length > 22);      // long player names
            pvpCallPop = Mathf.MoveTowards(pvpCallPop, 0f, dt * 2.4f);
            pvpCall.style.scale = new Scale(Vector3.one * (1f + Ease.OutCubic(pvpCallPop) * 0.25f));
            pvpCall.style.opacity = string.IsNullOrEmpty(text) ? 0f : 1f;
            pvpCallSub.style.opacity = string.IsNullOrEmpty(sub) ? 0f : 0.85f;
        }

        bool IsMatchPoint()
        {
            int need = Pvp.RoundsToWin - 1;
            if (Pvp.Mode == PvpMode.Teams) return Pvp.TeamWins[0] == need || Pvp.TeamWins[1] == need;
            foreach (var m in Coop.Party) if (m.roundWins == need) return true;
            return false;
        }

        // ================================================================== kill feed
        void OnPvpKilled(int killer, int victim)
        {
            if (pvpFeed == null) return;
            var k = Coop.Find(killer);
            var v = Coop.Find(victim);
            var line = new Label { enableRichText = true };
            line.AddToClassList("pvp-feed__line");
            line.pickingMode = PickingMode.Ignore;
            string vName = Tint(Upper(v), Pvp.ColorOf(v));
            line.text = k != null ? $"{Tint(Upper(k), Pvp.ColorOf(k))}   felled   {vName}" : $"{vName}   fell";
            pvpFeed.Add(line);
            pvpFeedLines.Add((line, Time.unscaledTime));
            while (pvpFeedLines.Count > 5) { pvpFeedLines[0].line.RemoveFromHierarchy(); pvpFeedLines.RemoveAt(0); }

            if (k != null && k.isLocal && v != null)
            {
                pvpFelled.text = $"YOU FELLED {Upper(v)}";
                pvpFelledT = 0f;
                AudioManager.Play2D(Sfx.Felled, 0.7f, 1.1f);
            }
            else if (v != null && v.isLocal)
            {
                pvpFelled.text = k != null ? $"FELLED BY {Upper(k)}" : "";
                pvpFelledT = k != null ? 0f : -1f;
            }
        }

        static string Tint(string text, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{text}</color>";

        void TickPvpFeed()
        {
            float now = Time.unscaledTime;
            for (int i = pvpFeedLines.Count - 1; i >= 0; i--)
            {
                float age = now - pvpFeedLines[i].born;
                if (age > 7f) { pvpFeedLines[i].line.RemoveFromHierarchy(); pvpFeedLines.RemoveAt(i); continue; }
                pvpFeedLines[i].line.style.opacity = age < 6f ? 1f : 1f - (age - 6f);
            }
        }

        // ================================================================== your own state
        void TickPvpStatus(float dt)
        {
            string s = "";
            if (Pvp.RespawnAt > 0f) s = $"STANDING UP IN {Mathf.CeilToInt(Mathf.Max(0f, Pvp.RespawnAt - Time.realtimeSinceStartup))}";
            else if (!string.IsNullOrEmpty(Pvp.Spectating)) s = $"WATCHING {Pvp.Spectating.ToUpperInvariant()}";
            else if (player != null && player.IsDead && Pvp.Rounds && Pvp.Phase == PvpPhase.Fight) s = "DOWN UNTIL THE NEXT ROUND";
            else if (player != null && Time.time < player.ProtectedUntil) s = "PROTECTED";
            pvpStatus.text = s;
            pvpStatus.style.opacity = string.IsNullOrEmpty(s) ? 0f : 1f;

            if (pvpFelledT >= 0f)
            {
                pvpFelledT += dt;
                float a = pvpFelledT < 0.25f ? pvpFelledT / 0.25f : pvpFelledT < 2.2f ? 1f : 1f - (pvpFelledT - 2.2f) / 0.6f;
                pvpFelled.style.opacity = Mathf.Clamp01(a);
                pvpFelled.style.scale = new Scale(Vector3.one * (1f + Mathf.Clamp01(1f - pvpFelledT * 4f) * 0.15f));
                if (pvpFelledT > 2.8f) pvpFelledT = -1f;
            }
            else pvpFelled.style.opacity = 0f;
        }

        // ================================================================== results
        bool pvpResultsBuilt;

        void TickPvpResults()
        {
            bool show = Pvp.Phase == PvpPhase.MatchOver;
            pvpResults.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) { pvpResultsBuilt = false; return; }
            float rem = Pvp.PhaseRemaining;
            pvpResultsSub.text = rem >= 0f ? $"BACK TO THE LOBBY IN {Mathf.CeilToInt(rem)}" : "";
            if (pvpResultsBuilt) return;
            pvpResultsBuilt = true;

            var me = Coop.Local;
            int w = Pvp.Winner;
            bool won = me != null && w >= 0 && (Pvp.Mode == PvpMode.Teams ? me.team == w : me.id == w);
            if (w < 0) pvpResultsTitle.text = "A DRAW";
            else if (won) pvpResultsTitle.text = "VICTORY";
            else if (Pvp.Mode == PvpMode.Teams) pvpResultsTitle.text = $"{Pvp.TeamName(w)} PREVAILS";
            else pvpResultsTitle.text = $"{Upper(Coop.Find(w))} PREVAILS";
            pvpResultsTitle.EnableInClassList("pvp-results__title--won", won);
            pvpResultsTitle.EnableInClassList("pvp-results__title--lost", !won && w >= 0);

            pvpResultsTable.Clear();
            var head = El("pvp-results__row pvp-results__row--head", pvpResultsTable);
            Lbl("", "pvp-results__gem", head);
            Lbl("PLAYER", "pvp-results__name", head);
            Lbl("KILLS", "pvp-results__cell", head);
            Lbl("DEATHS", "pvp-results__cell", head);
            Lbl(Pvp.Rounds ? "ROUNDS" : "SCORE", "pvp-results__cell", head);
            var list = new List<Coop.Member>(Coop.Party);
            list.Sort((a, b) =>
            {
                if (Pvp.Mode == PvpMode.Teams && a.team != b.team) return Pvp.TeamScore(b.team).CompareTo(Pvp.TeamScore(a.team));
                if (Pvp.Score(a) != Pvp.Score(b)) return Pvp.Score(b).CompareTo(Pvp.Score(a));
                if (a.kills != b.kills) return b.kills.CompareTo(a.kills);
                return a.deaths.CompareTo(b.deaths);
            });
            foreach (var m in list)
            {
                var row = El("pvp-results__row" + (m.isLocal ? " pvp-results__row--mine" : ""), pvpResultsTable);
                El("pvp-results__gem", row).style.backgroundColor = Pvp.ColorOf(m);
                Lbl(Upper(m) + (Pvp.Mode == PvpMode.Teams ? "   " + Pvp.TeamName(m.team) : ""), "pvp-results__name", row);
                Lbl(m.kills.ToString(), "pvp-results__cell", row);
                Lbl(m.deaths.ToString(), "pvp-results__cell", row);
                Lbl(Pvp.Score(m).ToString(), "pvp-results__cell", row);
            }
        }
    }
}
