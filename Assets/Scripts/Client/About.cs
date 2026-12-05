using System.IO;
using System.Linq;
using UnityEngine;

namespace Wolfsun
{
    /// <summary>About, credits, privacy and support tools. Also writes an error log so players can attach it to a bug report.</summary>
    public sealed partial class Game
    {
        private bool showAbout;
        private static string logPath;
        private static int loggedLines;

        /// <summary>Starts capturing errors and exceptions to a log file in the player data folder.</summary>
        private static void StartErrorLog()
        {
            try
            {
                logPath = Path.Combine(Application.persistentDataPath, "dawnwager-log.txt");
                if (File.Exists(logPath) && new FileInfo(logPath).Length > 512 * 1024) File.Delete(logPath);
                File.AppendAllText(logPath, "\n--- session " + System.DateTime.Now.ToString("u") + " v" + Application.version + " ---\n");
                Application.logMessageReceived += (message, stack, type) =>
                {
                    if (type == LogType.Log || type == LogType.Warning || loggedLines > 400) return;
                    loggedLines++;
                    try { File.AppendAllText(logPath, type + ": " + message + "\n" + stack + "\n"); } catch (IOException) { }
                };
            }
            catch (System.Exception) { logPath = null; }
        }

        private void AboutOverlay()
        {
            ViewportShade("About shade", new Color(0, 0, 0, .78f));
            ChromeModal(root, "About", 400, 70, 1120, 940);
            OutlinedText(root, "Dawnwager", 400, 90, 1120, 70, 54, Gold, true, TextAnchor.MiddleCenter, 30);
            SafeText(root, "Version " + Application.version + " · Early Access · build " + BuildStamp, 400, 160, 1120, 30, 20, Muted, false, TextAnchor.MiddleCenter, 12);

            var scroll = ScrollPanel(root, 470, 210, 980, 560, 900);
            float y = 0;
            void Section(string title, string body, float height)
            {
                Label(scroll, title, 0, y, 960, 40, 28, Gold, true);
                SafeText(scroll, body, 0, y + 42, 960, height, 20, White, false, TextAnchor.UpperLeft, 13);
                y += 52 + height;
            }
            Section("Early Access", "Dawnwager is in active development. The campaign (7 chapters and 5 optional encounters), practice skirmishes and the ranked ladder are playable now. Ranked and Casual duels are played against computer-controlled rivals. Online multiplayer is planned but not yet available.", 120);
            Section("Your data", "Progress is saved on this device only. The game does not collect personal data or connect to the internet.", 70);
            Section("Credits", "Design, code and art direction: WOLFSUN.\nVFX sprite sheets: vinish.dev (https://vinish.dev/free-vfx), licensed CC BY 4.0.\nBased on the Norse myths of Ragnarök.", 130);
            Section("Support", "If something breaks, use \"Open log folder\" and send us dawnwager-log.txt. \"Copy save data\" puts your progress on the clipboard so you can keep a backup.", 100);

            TableButton("Open log folder", 470, 790, 300, 52, () => Application.OpenURL(Application.persistentDataPath));
            TableButton("Copy save data", 790, 790, 300, 52, () =>
            {
                GUIUtility.systemCopyBuffer = "DWSAVE1:" + System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(profile)));
                status = "Save data copied to the clipboard.";
                UiSound("click");
                Render();
            });
            TableButton("Restore save", 1110, 790, 340, 52, () =>
            {
                string text = (GUIUtility.systemCopyBuffer ?? "").Trim();
                Profile restored = null;
                if (text.StartsWith("DWSAVE1:"))
                    try { restored = TryParseProfile(System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(text.Substring(8)))); }
                    catch (System.FormatException) { }
                if (restored == null) { status = "Clipboard does not hold save data. Copy it first."; UiSound("deny"); Render(); return; }
                profile = restored;
                profile.progress = Mathf.Clamp(profile.progress, 0, Campaign.Chapters.Length);
                LoadOwned();
                build = profile.deck.ToList();
                Save();
                status = "Save restored.";
                Render();
            });
            if (!string.IsNullOrEmpty(status))
                SafeText(root, status, 470, 852, 980, 30, 20, Gold, false, TextAnchor.MiddleCenter, 12);
            TableButton("Close", 760, 920, 400, 60, () => { showAbout = false; UiSound("close"); Render(); }, true, true);
        }
    }
}
