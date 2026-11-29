using System;
using System.Globalization;
using System.IO;
using System.Text;
using ElderTree.Enemies;
using ElderTree.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElderTree.Dev
{
    /// <summary>
    /// F3 overlay → F4: a problem report. Each one is a screenshot (with the hitbox overlay on it) plus a text file
    /// holding the player's note and a snapshot of the game: scene, clock, the player, every spawned boss and the
    /// attack volumes live at that moment. A line is appended to reports.log (the index) and the whole report goes to
    /// the Unity log too (Player.log in a build, Editor.log in the editor), so it can be read back for fixes.
    /// Editor: &lt;project&gt;/BugReports. Build: &lt;persistentDataPath&gt;/BugReports.
    /// </summary>
    public static class BugReport
    {
        public static string Folder => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "BugReports"))
            : Path.Combine(Application.persistentDataPath, "BugReports");

        /// <summary>Writes the report; returns the text file's path.</summary>
        public static string Save(string note, Texture2D shot)
        {
            string dir = Folder;
            Directory.CreateDirectory(dir);
            string scene = SceneManager.GetActiveScene().name;
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            string name = $"{stamp}_{scene}";
            for (int n = 2; File.Exists(Path.Combine(dir, name + ".txt")); n++) name = $"{stamp}_{scene}_{n}";

            string png = null;
            if (shot != null)
            {
                png = name + ".png";
                File.WriteAllBytes(Path.Combine(dir, png), shot.EncodeToPNG());
            }
            string body = Describe(note, png);
            string txt = Path.Combine(dir, name + ".txt");
            File.WriteAllText(txt, body);
            File.AppendAllText(Path.Combine(dir, "reports.log"), $"{stamp} | {scene} | {FirstLine(note)} | {name}.txt\n");
            Debug.Log($"[BugReport] {txt}\n{body}");
            return txt;
        }

        static string FirstLine(string note)
        {
            if (string.IsNullOrWhiteSpace(note)) return "(no description)";
            string l = note.Split('\n')[0].Trim();
            return l.Length > 90 ? l.Substring(0, 90) + "…" : l;
        }

        static string V(Vector3 v) => FormattableString.Invariant($"({v.x:F2}, {v.y:F2}, {v.z:F2})");
        static string F(float f, string fmt = "F1") => f.ToString(fmt, CultureInfo.InvariantCulture);

        static string Describe(string note, string png)
        {
            var sb = new StringBuilder();
            sb.AppendLine("ELDER TREE: PROBLEM REPORT");
            sb.AppendLine($"When:       {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"Scene:      {SceneManager.GetActiveScene().name}");
            sb.AppendLine($"Screenshot: {png ?? "(none)"}");
            sb.AppendLine();
            sb.AppendLine("WHAT WENT WRONG");
            sb.AppendLine(string.IsNullOrWhiteSpace(note) ? "(no description)" : note.Trim());
            sb.AppendLine();

            sb.AppendLine("CLOCK");
            sb.AppendLine($"  game time {F(Time.time, "F2")} s, frame {Time.frameCount}, timeScale {F(Time.timeScale, "F2")}, " +
                          $"debug {(TimeDirector.DebugFrozen ? "PAUSED" : "running")} at {F(TimeDirector.DebugSpeed, "0.##")}x");
            sb.AppendLine($"  online: co-op {Coop.Active} (in stage {Coop.InStage}, host {Coop.IsHost}), PvP {Pvp.Active}");
            sb.AppendLine();

            sb.AppendLine("PLAYER");
            foreach (var pc in PlayerController.All)
            {
                if (pc == null) continue;
                var st = pc.stats;
                sb.Append($"  {(pc.IsRemote ? "remote" : "local")} {pc.name}: state {pc.State}, pos {V(pc.transform.position)}, yaw {F(pc.transform.eulerAngles.y, "F0")}");
                if (!pc.IsRemote && st != null)
                    sb.Append($", HP {F(st.Health, "F0")}/{F(st.maxHealth, "F0")}, stamina {F(st.Stamina, "F0")}, FP {F(st.Mana, "F0")}, potions {st.Potions}");
                sb.Append($", form {(pc.CurrentForm != null ? pc.CurrentForm.name : "-")}");
                if (!pc.IsRemote)
                {
                    sb.Append($", grounded {pc.motor.Grounded}, invulnerable {pc.Invulnerable}, dead {pc.IsDead}");
                    sb.Append($", attack {(pc.CurrentAttack != null ? pc.CurrentAttack.id : "-")}, lock {(pc.lockOn != null && pc.lockOn.Current != null ? pc.lockOn.Current.name : "-")}");
                }
                sb.AppendLine();
            }
            var mask = Masks.MaskSystem.Instance;
            if (mask != null) sb.AppendLine($"  mask worn: {(mask.Worn != null ? mask.Worn.displayName : "none")}");
            sb.AppendLine();

            sb.AppendLine("BOSSES");
            var enc = BossEncounter.Instance;
            var me = PlayerController.Instance;
            bool any = false;
            if (enc != null)
            {
                foreach (var b in enc.bosses)
                {
                    if (!BossEncounter.IsSpawned(b)) continue;
                    any = true;
                    sb.Append($"  {b.DisplayName}: move {b.CurrentMove}, state {b.StateLabel}, HP {F(b.Health, "F0")}/{F(b.MaxHealth, "F0")}, poise {F(b.Poise, "F0")}");
                    sb.Append($", phase {(b.PhaseTwo ? 2 : 1)}, staggered {b.IsStaggered}, dead {b.IsDead}, pos {V(b.transform.position)}, yaw {F(b.transform.eulerAngles.y, "F0")}");
                    if (me != null) sb.Append($", {F(Vector3.Distance(me.transform.position, b.transform.position))} m from you");
                    if (b.Mirror != null) sb.Append(" (mirrored from the host)");
                    sb.AppendLine();
                }
            }
            if (!any) sb.AppendLine("  none spawned");
            sb.AppendLine();

            sb.AppendLine("ATTACK VOLUMES (F3 overlay)");
            float now = Time.time;
            int shapes = 0;
            foreach (var s in HitDebug.Shapes())
            {
                shapes++;
                float age = now - s.seen;
                string when = age <= HitDebug.Hold ? "live" : $"ended {F(age, "F2")} s ago";
                string hit = now - s.struck < HitDebug.StruckTime ? ", LANDED" : "";
                sb.AppendLine($"  {s.label} ({s.kind}{(s.primary ? "" : ", part")}): {when}{hit}");
            }
            if (shapes == 0) sb.AppendLine(HitDebug.On ? "  none" : "  (overlay off)");
            sb.AppendLine();

            sb.AppendLine("BUILD");
            sb.AppendLine($"  version {Application.version}, Unity {Application.unityVersion}, {Application.platform}{(Application.isEditor ? " (editor)" : "")}, " +
                          $"{Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}");
            return sb.ToString();
        }
    }
}
