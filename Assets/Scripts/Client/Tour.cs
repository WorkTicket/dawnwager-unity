using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>
    /// Press F9 to save a screenshot of every main screen plus a layout report, so a person (or Claude) can review the build
    /// from pictures instead of descriptions. Output: persistentDataPath/tour-BUILD/NN-name.png and report.txt.
    /// The report lists text that does not fit its box, UI that leaves the 1920x1080 stage, and overlapping text boxes.
    /// </summary>
    public sealed partial class Game
    {
        private bool touring;

        private void TourKeys(Keyboard keyboard)
        {
            if (keyboard.f9Key.wasPressedThisFrame && !touring) StartCoroutine(ScreenTour());
        }

        private IEnumerator ScreenTour()
        {
            touring = true;
            string dir = Path.Combine(Application.persistentDataPath, "tour-" + BuildStamp);
            Directory.CreateDirectory(dir);
            var report = new StringBuilder("Layout report, build " + BuildStamp + "\n");
            int n = 0;
            var steps = new List<(string name, System.Action open, float wait)>
            {
                ("home", () => Go(Page.Home), 1.4f),
                ("play", () => Go(Page.Play), 1.2f),
                ("collection", () => Go(Page.Collection), 1.4f),
                ("story", () => Go(Page.Story), 1.2f),
                ("career", () => Go(Page.Career), 1.2f),
                ("skills", () => Go(Page.Skills), 1.2f),
                ("battle-opening", StartTutorial, 2.5f),
                ("battle-after-5s", () => { }, 5f),
                ("battle-after-12s", () => { }, 7f),
            };
            foreach (var step in steps)
            {
                step.open();
                for (float t = 0; t < step.wait; t += Time.unscaledDeltaTime) yield return null;
                yield return new WaitForEndOfFrame();
                string file = (++n).ToString("00") + "-" + step.name + ".png";
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, file));
                report.AppendLine("\n== " + file);
                foreach (var line in LayoutProblems()) report.AppendLine(line);
                yield return null;
            }
            report.AppendLine("\n== Rendering").AppendLine(RenderReport());
            File.WriteAllText(Path.Combine(dir, "report.txt"), report.ToString());
            Debug.Log("Screen tour saved to " + dir);
            touring = false;
        }

        private List<string> LayoutProblems()
        {
            var found = new List<string>();
            if (!root) return found;
            var stageCorners = new Vector3[4];
            root.GetWorldCorners(stageCorners);
            Rect Bounds(RectTransform r)
            {
                var c = new Vector3[4];
                r.GetWorldCorners(c);
                return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
            }
            var screen = new Rect(stageCorners[0].x, stageCorners[0].y, stageCorners[2].x - stageCorners[0].x, stageCorners[2].y - stageCorners[0].y);
            var texts = root.GetComponentsInChildren<Text>(false).Where(t => t.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(t.text)).ToList();
            foreach (var t in texts)
            {
                var r = t.rectTransform;
                var b = Bounds(r);
                if (b.xMin < screen.xMin - 2 || b.xMax > screen.xMax + 2 || b.yMin < screen.yMin - 2 || b.yMax > screen.yMax + 2)
                    found.Add("OFF-STAGE   \"" + Short(t.text) + "\"");
                if (!t.resizeTextForBestFit && t.preferredHeight > r.rect.height + 2f)
                    found.Add("TOO TALL    \"" + Short(t.text) + "\" needs " + Mathf.RoundToInt(t.preferredHeight) + " but box is " + Mathf.RoundToInt(r.rect.height));
                if (t.horizontalOverflow == HorizontalWrapMode.Overflow && t.preferredWidth > r.rect.width + 2f)
                    found.Add("TOO WIDE    \"" + Short(t.text) + "\" needs " + Mathf.RoundToInt(t.preferredWidth) + " but box is " + Mathf.RoundToInt(r.rect.width));
            }
            // Overlapping text: compare the space each string actually uses, not its whole box.
            var used = texts.Select(t =>
            {
                var b = Bounds(t.rectTransform);
                return (t, rect: new Rect(b.x, b.y, Mathf.Max(1f, b.width), Mathf.Max(1f, b.height)));
            }).ToList();
            for (int i = 0; i < used.Count; i++)
                for (int j = i + 1; j < used.Count; j++)
                {
                    var a = used[i]; var b = used[j];
                    if (a.t.transform.IsChildOf(b.t.transform) || b.t.transform.IsChildOf(a.t.transform)) continue;
                    // Outlined text is drawn as a stack of copies of the same string; those are not overlaps.
                    if (a.t.text == b.t.text) continue;
                    var overlap = Rect.MinMaxRect(Mathf.Max(a.rect.xMin, b.rect.xMin), Mathf.Max(a.rect.yMin, b.rect.yMin),
                        Mathf.Min(a.rect.xMax, b.rect.xMax), Mathf.Min(a.rect.yMax, b.rect.yMax));
                    if (overlap.width > 6f && overlap.height > 6f)
                        found.Add("OVERLAP     \"" + Short(a.t.text) + "\" with \"" + Short(b.t.text) + "\"");
                }
            if (found.Count == 0) found.Add("(no problems found)");
            return found.Take(80).ToList();
        }

        private static string Short(string s) => (s.Replace("\n", " ").Length > 40 ? s.Replace("\n", " ").Substring(0, 40) + "…" : s.Replace("\n", " "));
    }
}
