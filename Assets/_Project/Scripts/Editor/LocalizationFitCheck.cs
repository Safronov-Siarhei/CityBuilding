using System.Collections.Generic;
using System.IO;
using System.Text;
using CityBuilder.Core;
using CityBuilder.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// Pre-release check (the user, 2026-12-13): does every language's text fit its box?
    ///
    /// Opens every scene in Assets/_Project/Scenes and every prefab under Assets/_Project, finds each
    /// Text carrying a LocalizedText key, and lays the key's text out in every sheet language with the
    /// label's own font, size, wrap and best-fit settings against its own rect. A text that does not
    /// fit (cut off, or spilling past the box by more than a few pixels) goes into RunLogs/locfit.tsv.
    ///
    /// Covers only the fixed captions SetupProject builds; texts code writes at run time (counters,
    /// windows built from code) are not seen here. Run through Tools/research/run.ps1 -Steps locfit.
    /// </summary>
    public static class LocalizationFitCheck
    {
        private const float Slack = 4f;

        public static void Run()
        {
            var config = UnityEngine.Resources.Load<LocalizationConfig>(LocalizationConfig.ResourcePath);
            var report = new StringBuilder("where\tobject\tkey\tlang\tproblem\tbox\tneeds\ttext\n");
            int labels = 0, problems = 0;
            var seen = new HashSet<string>();

            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var root in scene.GetRootGameObjects())
                    Check(root, Path.GetFileNameWithoutExtension(path), config, report, seen, ref labels, ref problems);
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    // a prefab root has no canvas above it: give the layout a pass so rects have their sizes
                    Canvas.ForceUpdateCanvases();
                    Check(root, Path.GetFileNameWithoutExtension(path), config, report, seen, ref labels, ref problems);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            Directory.CreateDirectory("RunLogs");
            File.WriteAllText("RunLogs/locfit.tsv", report.ToString(), new UTF8Encoding(false));
            Debug.Log($"[LocFit] {labels} labels checked, {problems} problems -> RunLogs/locfit.tsv");
        }

        private static void Check(GameObject root, string where, LocalizationConfig config, StringBuilder report,
            HashSet<string> seen, ref int labels, ref int problems)
        {
            foreach (var loc in root.GetComponentsInChildren<LocalizedText>(true))
            {
                var text = loc.GetComponent<Text>();
                if (text == null || string.IsNullOrEmpty(loc.Key) || text.font == null) continue;
                var rt = text.rectTransform;
                var size = rt.rect.size;
                if (size.x < 1f || size.y < 1f) continue;
                labels++;
                var name = PathOf(loc.transform);

                for (int li = 0; li < config.Languages.Count; li++)
                {
                    var lang = config.Languages[li];
                    var s = config.Find(loc.Key, li);
                    if (string.IsNullOrEmpty(s)) continue;
                    s = s.Replace("\\n", "\n");
                    var problem = Measure(text, s, size, out var needs);
                    if (problem == null) continue;
                    var id = where + "|" + name + "|" + lang;
                    if (!seen.Add(id)) continue;
                    problems++;
                    report.Append(where).Append('\t').Append(name).Append('\t').Append(loc.Key).Append('\t')
                        .Append(lang).Append('\t').Append(problem).Append('\t')
                        .Append($"{size.x:0}x{size.y:0}").Append('\t').Append(needs).Append('\t')
                        .Append(s.Replace("\n", "\\n").Replace("\t", " ")).Append('\n');
                }
            }
        }

        /// <summary>Null when the text fits; otherwise what goes wrong.</summary>
        private static string Measure(Text text, string s, Vector2 size, out string needs)
        {
            needs = string.Empty;
            var gen = new TextGenerator();
            var settings = text.GetGenerationSettings(size);
            float ppu = text.pixelsPerUnit;

            if (text.resizeTextForBestFit)
            {
                // best fit shrinks the font until the text fits; at the minimum size it cuts it off
                settings.horizontalOverflow = text.horizontalOverflow;
                settings.verticalOverflow = VerticalWrapMode.Truncate;
                gen.Populate(s, settings);
                int visible = gen.characterCountVisible;
                var free = settings;
                free.verticalOverflow = VerticalWrapMode.Overflow;
                var genFree = new TextGenerator();
                genFree.Populate(s, free);
                int wanted = genFree.characterCountVisible;
                if (visible < wanted)
                {
                    needs = $"{visible}/{wanted} chars at min size {text.resizeTextMinSize}";
                    return "cut (best fit at minimum)";
                }
                return null;
            }

            settings.resizeTextForBestFit = false;
            if (text.horizontalOverflow == HorizontalWrapMode.Overflow)
            {
                float w = gen.GetPreferredWidth(s, settings) / ppu;
                if (w > size.x + Slack)
                {
                    needs = $"{w:0}";
                    return "too wide";
                }
            }
            float h = gen.GetPreferredHeight(s, settings) / ppu;
            if (h > size.y + Slack)
            {
                needs = $"{h:0}";
                return text.verticalOverflow == VerticalWrapMode.Truncate ? "cut (too tall)" : "too tall";
            }
            return null;
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (var x = t; x != null && parts.Count < 4; x = x.parent) parts.Add(x.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
