using System.Text;
using FishNet.Transporting;
using UnityEngine;

namespace ElderTree.Net
{
    /// <summary>
    /// Your name online and the name of the lobby you host, both chosen on the CO-OP / PVP pages and kept between runs.
    /// <para>Your name: what the others see (party list, nameplates, the score, the kill feed). Left empty, the name the
    /// online services gave you is used. Changing it inside a lobby (or mid-match) updates everyone at once.</para>
    /// <para>The lobby name: what the lobby is listed as and the title of its page. Left empty it is "‹your name›'s
    /// grove" (co-op) or "‹your name›'s arena" (PvP). The host can rename a running lobby; the new name reaches the
    /// players inside at once and the browser on its next refresh.</para>
    /// </summary>
    public partial class CoopSession
    {
        public const int MaxNameLength = 16, MaxLobbyNameLength = 32;
        const string NamePref = "eldertree.online.name", LobbyPref = "eldertree.online.lobby";

        string serviceName = "Tree";
        string lobbyName;                 // as the host last said (null: the session's own)

        /// <summary>The name you chose (empty: none, the online services' name is used).</summary>
        public static string CustomName => PlayerPrefs.GetString(NamePref, "");
        /// <summary>The lobby name you chose for hosting (empty: the default).</summary>
        public static string CustomLobbyName => PlayerPrefs.GetString(LobbyPref, "");

        /// <summary>Your name online.</summary>
        public string PlayerName => CustomName.Length > 0 ? CustomName : serviceName;

        /// <summary>The name of the lobby you're in.</summary>
        public string SessionName => !string.IsNullOrEmpty(lobbyName) ? lobbyName : session?.Name ?? "";

        public string DefaultLobbyName(bool pvp) => pvp ? $"{PlayerName}'s arena" : $"{PlayerName}'s grove";
        string LobbyNameFor(bool pvp) => CustomLobbyName.Length > 0 ? CustomLobbyName : DefaultLobbyName(pvp);

        /// <summary>Names are plain text: no control characters, no rich-text brackets, trimmed and capped.</summary>
        public static string CleanName(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (char.IsControl(c) || c == '<' || c == '>') continue;
                sb.Append(c);
            }
            var t = System.Text.RegularExpressions.Regex.Replace(sb.ToString().Trim(), @"\s+", " ");
            return t.Length > max ? t.Substring(0, max).TrimEnd() : t;
        }

        /// <summary>Choose your name (empty: go back to the online services' name). Inside a lobby, everyone sees it at once.</summary>
        public void SetPlayerName(string name)
        {
            name = CleanName(name, MaxNameLength);
            if (name == CustomName) return;
            PlayerPrefs.SetString(NamePref, name);
            PlayerPrefs.Save();
            if (Connected)
            {
                w.Reset();
                w.Str(PlayerName);
                SendToServer(Msg.Rename, w.ToArray(), Channel.Reliable);
            }
            Notify();
        }

        /// <summary>Choose the name your lobbies get (empty: the default). The host of a running lobby renames it.</summary>
        public void SetLobbyName(string name)
        {
            name = CleanName(name, MaxLobbyNameLength);
            PlayerPrefs.SetString(LobbyPref, name);
            PlayerPrefs.Save();
            if (Connected && IsHost)
            {
                w.Reset();
                w.Str(LobbyNameFor(Pvp.Active));
                SendToServer(Msg.SetLobbyName, w.ToArray(), Channel.Reliable);
            }
            Notify();
        }

        void ReadLobbyName(ref NetReader r)
        {
            lobbyName = r.Str();
            Notify();
        }

        // ================================================================== server
        string svLobbyName;

        void ServerRename(int from, string name)
        {
            var e = roster.Find(x => x.id == from);
            if (e == null) return;
            name = CleanName(name, MaxNameLength);
            if (name.Length == 0) name = "Tree";
            if (name == e.name) return;
            e.name = name;
            ServerBroadcastRoster();
        }

        void ServerSetLobbyName(int from, string name)
        {
            if (from != HostConnId) return;
            name = CleanName(name, MaxLobbyNameLength);
            if (name.Length == 0) return;
            svLobbyName = name;
            ServerBroadcastLobbyName(null);
            RenameSession(name);
        }

        /// <summary>The lobby's name to everyone (or one newcomer).</summary>
        void ServerBroadcastLobbyName(FishNet.Connection.NetworkConnection to)
        {
            if (string.IsNullOrEmpty(svLobbyName)) return;
            w.Reset();
            w.Str(svLobbyName);
            var p = Packet(Msg.LobbyName, w.ToArray());
            if (to != null) nm.ServerManager.Broadcast(to, p, false, Channel.Reliable);
            else nm.ServerManager.Broadcast(p, false, Channel.Reliable);
        }

        /// <summary>The name the lobby is listed under.</summary>
        async void RenameSession(string name)
        {
            var host = session?.AsHost();
            if (host == null || host.Name == name) return;
            try
            {
                host.Name = name;
                await host.SavePropertiesAsync();
            }
            catch (System.Exception e) { Debug.LogWarning("[Coop] rename: " + e.Message); }
        }
    }
}
