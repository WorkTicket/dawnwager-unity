using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun.Editor
{
    /// <summary>
    /// Drives the current campaign UI: Campaign, Begin Skirmish, Keep Hand, a card when one is affordable, then End Turn.
    /// Menu: Dawnwager/Check Campaign in Play Mode.
    /// Batch: -executeMethod Wolfsun.Editor.WolfsunCampaignSmoke.RunBatch (exits 1 on failure, 0 on success).
    /// </summary>
    public static class WolfsunCampaignSmoke
    {
        private const string Scene = "Assets/Scenes/TheLastDawn.unity";
        private const string RunKey = "Dawnwager.CampaignSmoke";
        private const string BatchKey = "Dawnwager.CampaignSmoke.Batch";

        private enum Phase { Boot, OpenCampaign, BeginBattle, KeepHand, WaitForPlayer, TryCard, Lane, EndTurn, WaitResolve, Done }

        private static Phase phase;
        private static double deadline;
        private static double overallDeadline;
        private static bool armed;
        private static bool watching;
        private static bool playedCard;
        private static int handTries;
        private static int handAtClick;
        private static string before = "";
        private static readonly List<string> errors = new List<string>();

        [MenuItem("Dawnwager/Check Campaign in Play Mode")]
        public static void RunFromMenu() => Start(false);

        /// <summary>Batchmode entry. Unity stays in the player loop until this calls EditorApplication.Exit.</summary>
        public static void RunBatch() => Start(true);

        private static void Start(bool batch)
        {
            SessionState.SetBool(RunKey, true);
            SessionState.SetBool(BatchKey, batch);
            if (EditorApplication.isPlaying)
            {
                HookLog();
                Watch();
                Arm();
                return;
            }
            EditorSceneManager.OpenScene(Scene);
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
            Watch();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void ResumeAfterDomainReload()
        {
            if (!SessionState.GetBool(RunKey, false)) return;
            HookLog();
            // During the Play Mode domain reload isPlaying is still false, so delayCall never runs.
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (EditorApplication.isPlaying) Arm();
            Watch();
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) Arm();
        }

        private static void Watch()
        {
            if (watching) return;
            watching = true;
            overallDeadline = EditorApplication.timeSinceStartup + 120;
            EditorApplication.update -= OverallTick;
            EditorApplication.update += OverallTick;
        }

        private static void OverallTick()
        {
            if (!SessionState.GetBool(RunKey, false))
            {
                EditorApplication.update -= OverallTick;
                watching = false;
                return;
            }
            if (EditorApplication.timeSinceStartup <= overallDeadline) return;
            Fail("Overall timeout before the campaign check finished.");
        }

        private static void HookLog()
        {
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        private static void OnLog(string condition, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (condition != null && condition.StartsWith("Dawnwager campaign smoke failed", StringComparison.Ordinal)) return;
            string trace = stack ?? "";
            if (trace.Contains("UnityEditor.Search.") || trace.Contains("SearchDatabase.cs")) return;
            // Editor startup noise (Quick Search and similar) is not a game failure.
            if (!trace.Replace('\\', '/').Contains("Assets/")) return;
            errors.Add(condition ?? type.ToString());
        }

        private static void Arm()
        {
            if (armed) return;
            armed = true;
            phase = Phase.Boot;
            playedCard = false;
            handTries = 0;
            before = "";
            deadline = EditorApplication.timeSinceStartup + 25;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(RunKey, false)) { Stop(); return; }
            if (!EditorApplication.isPlaying) return;
            if (EditorApplication.timeSinceStartup > deadline) { Fail("Timed out during " + phase + "."); return; }
            switch (phase)
            {
                case Phase.Boot:
                    if (FindLabel("Campaign") != null) Go(Phase.OpenCampaign, 15);
                    else if (FindCampaignBattle() != null) Go(Phase.BeginBattle, 15);
                    break;
                case Phase.OpenCampaign:
                    if (!Press(FindLabel("Campaign"))) return;
                    Go(Phase.BeginBattle, 15);
                    break;
                case Phase.BeginBattle:
                    var begin = FindCampaignBattle();
                    if (begin == null) return;
                    if (!Press(begin)) return;
                    Go(Phase.KeepHand, 20);
                    break;
                case Phase.KeepHand:
                    var keep = FindLabel("Keep Hand") ?? FindLabelStarting("Replace");
                    if (keep == null) return;
                    if (!Press(keep)) return;
                    Go(Phase.WaitForPlayer, 40);
                    break;
                case Phase.WaitForPlayer:
                    if (!PlayerCanAct()) return;
                    before = Signature();
                    Go(Phase.TryCard, 20);
                    break;
                case Phase.TryCard:
                    if (TryPlayOneCard()) return;
                    Go(Phase.EndTurn, 15);
                    break;
                case Phase.Lane:
                    var lane = FindLabelContaining("Play in") ?? FindLabel("Play without target") ?? FindLabelContaining("Invoke");
                    if (lane != null)
                    {
                        if (!Press(lane)) return;
                        playedCard = true;
                        Go(Phase.EndTurn, 20);
                        break;
                    }
                    // An untargeted play commits on the card click and the hand shrinks. An illegal card does not.
                    if (HandCards().Count() < handAtClick) { playedCard = true; Go(Phase.EndTurn, 20); }
                    else Go(Phase.TryCard, 15);
                    break;
                case Phase.EndTurn:
                    if (!PlayerCanAct()) return;
                    var end = FindEndTurn();
                    if (end == null) return;
                    string label = ButtonText(end);
                    if (!Press(end)) return;
                    if (label == "Confirm End" || (FindLabel("Confirm End") == null && !PlayerCanAct()))
                        Go(Phase.WaitResolve, 90);
                    else
                        Go(Phase.EndTurn, 15);
                    break;
                case Phase.WaitResolve:
                    if (!PlayerCanAct() && FindLabel("Finished") == null) return;
                    Check();
                    break;
            }
        }

        private static void Go(Phase next, double seconds)
        {
            phase = next;
            deadline = EditorApplication.timeSinceStartup + seconds;
        }

        private static bool TryPlayOneCard()
        {
            if (playedCard || handTries > 8) return false;
            var cards = HandCards().ToArray();
            if (handTries >= cards.Length) return false;
            handAtClick = cards.Length;
            if (!Press(cards[handTries])) return true;
            handTries++;
            // Untargeted plays commit immediately. Targeted plays open a lane button on the next tick.
            phase = Phase.Lane;
            deadline = EditorApplication.timeSinceStartup + 10;
            return true;
        }

        private static void Check()
        {
            if (errors.Count > 0) { Fail("Console errors:\n" + string.Join("\n", errors.Distinct())); return; }
            string after = Signature();
            if (string.IsNullOrEmpty(before) || after == before)
            {
                Fail("Board and seal readout did not change after the turn.");
                return;
            }
            Debug.Log("Dawnwager campaign smoke passed: campaign battle, keep hand, "
                + (playedCard ? "played a card, " : "no affordable card, ")
                + "end turn, no errors, board state changed.");
            Finish(0);
        }

        private static void Fail(string message)
        {
            Debug.LogError("Dawnwager campaign smoke failed: " + message);
            Finish(1);
        }

        private static void Finish(int code)
        {
            Stop();
            SessionState.SetBool(RunKey, false);
            if (SessionState.GetBool(BatchKey, false) || Application.isBatchMode)
                EditorApplication.Exit(code);
        }

        private static void Stop()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update -= OverallTick;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            Application.logMessageReceived -= OnLog;
            armed = false;
            watching = false;
            phase = Phase.Done;
        }

        private static bool PlayerCanAct()
        {
            var end = FindEndTurn();
            if (end == null || !end.interactable) return false;
            string label = ButtonText(end);
            return label == "End Turn" || label == "Pass" || label == "End Round" || label == "Confirm End";
        }

        private static Button FindCampaignBattle() =>
            FindLabel("Begin Skirmish") ?? FindLabel("Challenge Boss") ?? FindLabel("Replay Boss");

        private static Button FindEndTurn()
        {
            return FindLabel("End Turn") ?? FindLabel("Pass") ?? FindLabel("End Round")
                ?? FindLabel("Confirm End") ?? FindLabel("Enemy Turn") ?? FindLabel("Finished");
        }

        private static IEnumerable<Button> HandCards()
        {
            return UnityEngine.Object.FindObjectsByType<Button>()
                .Where(button => button.gameObject.activeInHierarchy && button.interactable)
                .Select(button => (button, rt: button.transform as RectTransform))
                .Where(pair => pair.rt != null && pair.rt.rect.height > 180f && pair.rt.anchoredPosition.y < -650f)
                .Select(pair => pair.button);
        }

        private static Button FindLabel(string label) =>
            Buttons().FirstOrDefault(button => ButtonText(button) == label && button.interactable);

        private static Button FindLabelStarting(string prefix) =>
            Buttons().FirstOrDefault(button => ButtonText(button).StartsWith(prefix, StringComparison.Ordinal) && button.interactable);

        private static Button FindLabelContaining(string fragment) =>
            Buttons().FirstOrDefault(button => ButtonText(button).Contains(fragment) && button.interactable);

        private static IEnumerable<Button> Buttons() =>
            UnityEngine.Object.FindObjectsByType<Button>().Where(button => button.gameObject.activeInHierarchy);

        private static string ButtonText(Button button)
        {
            var text = button.GetComponent<Text>() ?? button.GetComponentInChildren<Text>();
            return text != null ? text.text : button.name;
        }

        private static bool Press(Button button)
        {
            if (button == null || !button.interactable)
            {
                Fail("A required button is missing or disabled during " + phase + ".");
                return false;
            }
            button.onClick.Invoke();
            return phase != Phase.Done;
        }

        private static string Signature()
        {
            var builder = new StringBuilder();
            foreach (var text in UnityEngine.Object.FindObjectsByType<Text>()
                .Where(label => label.gameObject.activeInHierarchy)
                .OrderBy(label => label.text, StringComparer.Ordinal))
                builder.Append(text.text).Append('\n');
            return builder.ToString();
        }
    }
}
