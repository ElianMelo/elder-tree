using System.Collections.Generic;
using ElderTree.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElderTree.Net
{
    /// <summary>
    /// The PvP side of the page: the PvP browser (host a match, join by code, open lobbies) and the match lobby.
    /// <para>The lobby: who is in (team, ready mark), the match settings (mode, goal, arena: the host changes them
    /// with left / right or Select; everyone else sees them), your team in a Team Fight, your ready mark, and for the
    /// host START MATCH, which opens once everyone else is ready and the teams make sense. Changing a setting clears
    /// the others' ready marks, so nobody is taken into a match they didn't agree to.</para>
    /// </summary>
    public partial class CoopMenu
    {
        static readonly PvpMode[] Modes = { PvpMode.Teams, PvpMode.FreeForAll, PvpMode.Duel };
        static readonly PvpGoal[] Goals = { PvpGoal.BestOf3, PvpGoal.BestOf5, PvpGoal.FirstToKills };

        void BuildPvpBrowser(CoopSession s)
        {
            kicker.text = "FIGHT EACH OTHER";
            title.text = "PVP";
            codeLbl.style.display = DisplayStyle.None;
            timerLbl.text = "";
            AddRow("HOST A MATCH", "Open a lobby for up to four players: choose the mode, the goal and the arena.", () => S.Host(true));
            var join = AddRow("JOIN BY CODE", "Type the code your host shares, then press Enter.", FocusCode, "co-row--code");
            join.el.Add(codeField);
            AddNameRows(true);
            AddRow("REFRESH", "Look again for open lobbies.", Browse);
            AddHeader(found.Count == 0 ? "NO OPEN LOBBIES FOUND" : "OPEN LOBBIES");
            foreach (var f in found)
            {
                var id = f.Id;
                int inside = f.MaxPlayers - f.AvailableSlots;
                AddRow(f.Name.ToUpperInvariant(), $"{inside} / {f.MaxPlayers} players", () => S.JoinById(id));
            }
            ShowInfo(null, "ONLINE", "Tree against tree", "",
                "Team Fight, Free for All or a Duel; best of three, best of five, or first to ten kills. " +
                "Every player brings the masks they own. Bosses stay out of it: the stage is only the battlefield.");
        }

        void BuildPvpMembers()
        {
            foreach (var m in Coop.Party)
            {
                var row = El("co-member" + (m.ready || m.isHost ? " co-member--ready" : ""), partyBox);
                var gem = El("co-member__gem", row);
                gem.style.backgroundColor = Pvp.ColorOf(m);
                Lbl(m.name.ToUpperInvariant(), "co-member__name", row, true);
                var tags = new List<string>();
                if (Pvp.Mode == PvpMode.Teams) tags.Add(Pvp.TeamName(m.team));
                if (m.isHost) tags.Add("HOST");
                if (m.isLocal) tags.Add("YOU");
                Lbl(string.Join("  ·  ", tags), "co-member__tag", row);
                var mark = Lbl(m.isHost ? "LEADS" : m.ready ? "READY" : "NOT READY", "co-member__ready", row);
                mark.EnableInClassList("co-member__ready--on", m.ready || m.isHost);
            }
        }

        string ArenaName(int arena) =>
            arena >= 0 && arena < stages.Count ? stages[arena].region.ToUpperInvariant() : "RANDOM";

        void BuildLobby(CoopSession s)
        {
            bool hostMe = s.IsHost;
            var me = Coop.Local;
            kicker.text = "THE ARENA";
            title.text = s.SessionName.ToUpperInvariant();
            codeLbl.style.display = DisplayStyle.Flex;
            codeLbl.text = "CODE   " + s.Code;
            timerLbl.text = "";
            BuildMembers();

            AddHeader(hostMe ? "MATCH SETTINGS" : "MATCH SETTINGS  ·  CHOSEN BY THE HOST");
            var mode = SettingRow("MODE", Pvp.ModeName(Pvp.Mode).ToUpperInvariant(), Pvp.ModeHelp(Pvp.Mode), hostMe);
            if (hostMe) mode.cycle = d => S.PvpSetup(Step(Modes, Pvp.Mode, d), Pvp.Goal, Pvp.Arena);
            var goal = SettingRow("GOAL", Pvp.GoalName(Pvp.Goal).ToUpperInvariant(), Pvp.GoalHelp(Pvp.Goal), hostMe);
            if (hostMe) goal.cycle = d => S.PvpSetup(Pvp.Mode, Step(Goals, Pvp.Goal, d), Pvp.Arena);
            var arena = SettingRow("ARENA", ArenaName(Pvp.Arena),
                Pvp.Arena >= 0 && Pvp.Arena < stages.Count ? stages[Pvp.Arena].epithet : "A battlefield drawn by lot when the match starts.", hostMe);
            arena.stage = Pvp.Arena;
            if (hostMe) arena.cycle = d => S.PvpSetup(Pvp.Mode, Pvp.Goal, StepArena(Pvp.Arena, d));
            if (Pvp.Goal == PvpGoal.FirstToKills)
            {
                var kills = SettingRow("KILLS TO WIN", Pvp.KillTarget.ToString(), "How many kills take the match. Fewer for a quick bout, more for a long brawl.", hostMe);
                if (hostMe) kills.cycle = d => S.PvpSetup(Pvp.Mode, Pvp.Goal, Pvp.Arena, Step(Pvp.KillTargets, Pvp.KillTarget, d));
            }

            AddHeader("YOU");
            if (Pvp.Mode == PvpMode.Teams && me != null)
            {
                var team = SettingRow("TEAM", Pvp.TeamName(me.team), "Choose your side. Your own team can't strike you.", true);
                team.value.style.color = Pvp.TeamColor(me.team);
                team.cycle = _ => S.PvpSetTeam(1 - me.team);
            }
            if (hostMe)
            {
                bool can = Pvp.CanStartNow(out string why);
                AddRow("START MATCH", can ? "Everyone is ready. Into the arena." : why,
                    can ? () => S.PvpStart() : (System.Action)null, can ? "co-row--go" : "co-row--idle");
            }
            else if (me != null)
            {
                bool on = me.ready;
                AddRow(on ? "READY" : "MARK READY", on ? "Waiting for the host to start the match. Select to take it back." : "Tell the host you're set to fight.",
                    () => S.PvpSetReady(!me.ready), on ? "co-row--mine" : null);
            }
            AddNameRows(hostMe);
            AddRow("LEAVE LOBBY", hostMe ? "Close the lobby for everyone." : "Return to the main menu alone.", LeaveAct);
        }

        Row SettingRow(string label, string value, string help, bool editable)
        {
            var r = AddRow(label, help, null, editable ? "co-row--setting" : "co-row--setting co-row--idle");
            r.value = Lbl(editable ? $"‹  {value}  ›" : value, "co-value", r.chips, true);
            return r;
        }

        void Cycle(Row r, int dir)
        {
            if (r.cycle == null) return;
            AudioManager.Play2D(Sfx.UIMove, 0.55f, dir > 0 ? 1.05f : 0.95f);
            r.cycle(dir);
        }

        static T Step<T>(T[] options, T now, int dir)
        {
            int i = System.Array.IndexOf(options, now);
            if (i < 0) i = 0;
            return options[((i + dir) % options.Length + options.Length) % options.Length];
        }

        /// <summary>Random, then every stage in catalog order.</summary>
        int StepArena(int now, int dir)
        {
            int n = stages.Count + 1;
            int i = now >= 0 && now < stages.Count ? now + 1 : 0;
            i = ((i + dir) % n + n) % n;
            return i == 0 ? Pvp.ArenaRandom : i - 1;
        }

        /// <summary>The info panel shows the arena the match will be fought in (and the vista behind the page follows it).</summary>
        void ShowLobbyInfo(Row r)
        {
            int a = Pvp.Arena;
            string rules = $"{Pvp.ModeName(Pvp.Mode)}, {Pvp.GoalName(Pvp.Goal).ToLowerInvariant()}. {Pvp.ModeHelp(Pvp.Mode)} {Pvp.GoalHelp(Pvp.Goal)}";
            if (a >= 0 && a < stages.Count)
            {
                var st = stages[a];
                ShowInfo(st.portrait, "THE BATTLEFIELD", st.region, st.epithet, rules);
                ShowVista(st.vista);
            }
            else ShowInfo(null, "THE BATTLEFIELD", "Random", "Fate decides", rules);
            chips.Clear();
            Chip(Pvp.ModeName(Pvp.Mode).ToUpperInvariant(), true);
            Chip(Pvp.GoalName(Pvp.Goal).ToUpperInvariant(), true);
            int ready = 0, others = 0;
            foreach (var m in Coop.Party) if (!m.isHost) { others++; if (m.ready) ready++; }
            if (others > 0) Chip($"{ready} / {others} READY", ready == others);
        }
    }
}
