using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Wolfsun
{
    /// <summary>
    /// F8 anywhere in the game saves a screenshot plus a copy of the error log into a feedback folder, so a tester can attach
    /// both to a report in one keypress. Nothing is sent over the network.
    /// </summary>
    public sealed partial class Game
    {
        private bool feedbackBusy;

        private void FeedbackKeys(Keyboard keyboard)
        {
            if (keyboard.f8Key.wasPressedThisFrame && !feedbackBusy) StartCoroutine(CaptureFeedback());
            if (keyboard.f9Key.wasPressedThisFrame) OpenFeedbackFolder();
        }

        private IEnumerator CaptureFeedback()
        {
            feedbackBusy = true;
            string folder = null, stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            try
            {
                folder = Path.Combine(Application.persistentDataPath, "feedback", stamp);
                Directory.CreateDirectory(folder);
                UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(folder, "screen.png"));
                if (!string.IsNullOrEmpty(logPath) && File.Exists(logPath)) File.Copy(logPath, Path.Combine(folder, "dawnwager-log.txt"), true);
                File.WriteAllText(Path.Combine(folder, "info.txt"),
                    "Dawnwager v" + Application.version + " " + BuildStamp + "\nPage: " + page + "\nUnity " + Application.unityVersion + "\n" +
                    SystemInfo.operatingSystem + "\n" + SystemInfo.graphicsDeviceName + "\n");
            }
            catch (Exception) { folder = null; }
            yield return new WaitForSecondsRealtime(.4f);
            Toast(folder != null ? "Feedback saved" : "Feedback failed", folder != null ? "Screenshot and log saved. Press F9 to open the folder." : "Could not write the feedback folder.", folder != null ? AllySage : EnemyCopper);
            feedbackBusy = false;
        }

        private static void OpenFeedbackFolder()
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "feedback");
                Directory.CreateDirectory(folder);
                Application.OpenURL(folder);
            }
            catch (Exception) { }
        }
    }
}
