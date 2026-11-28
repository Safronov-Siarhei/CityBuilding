using System.Collections.Generic;
using System.IO;
using CityBuilder.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.EditorTools
{
    public static partial class SetupProject
    {
        /// <summary>
        /// The Invasion rating's results window «Награда дня!» (the user approved the first concept C, 2026-11-28): the
        /// pieces of Tools/ui/invasion_results_concepts.py game (Window, Band, Seal, Plaque, RewardPlaque, ClaimButton) and
        /// layout.json; every word and number is the game's (#results_*). Lives on the main menu's canvas and opens itself.
        /// </summary>
        private static InvasionResultsWindow BuildInvasionResultsWindow(Transform canvas)
        {
            var folder = UiTextureImport.InvasionResultsFolder;
            var layoutPath = $"{folder}/layout.json";
            if (!File.Exists(layoutPath))
            {
                Debug.LogWarning("BuildInvasionResultsWindow: no layout.json -- run python Tools/ui/invasion_results_concepts.py game.");
                return null;
            }
            var layout = JsonUtility.FromJson<RateUsLayout>(File.ReadAllText(layoutPath));
            foreach (var piece in layout.pieces)
            {
                var path = $"{folder}/{piece.name}.png";
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var refW = layout.reference[0];
            var refH = layout.reference[1];

            var holder = new GameObject("InvasionResultsWindow", typeof(RectTransform));
            holder.transform.SetParent(canvas, false);
            StretchFull(holder.GetComponent<RectTransform>());
            var root = new GameObject("Window", typeof(RectTransform));
            root.transform.SetParent(holder.transform, false);
            StretchFull(root.GetComponent<RectTransform>());
            var backdrop = CreateImage(root.transform, "Backdrop", new Color(0.02f, 0.03f, 0.06f, 0.8f));
            StretchBleed(backdrop.GetComponent<RectTransform>());
            var window = new GameObject("Frame", typeof(RectTransform)).GetComponent<RectTransform>();
            window.SetParent(root.transform, false);
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(refW, refH);
            window.localScale = Vector3.one * BannerScale;

            void Place(RectTransform rect, float[] r)
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2((r[0] + r[2]) / 2f - refW / 2f, refH / 2f - (r[1] + r[3]) / 2f);
                rect.sizeDelta = new Vector2(r[2] - r[0], r[3] - r[1]);
            }

            float[] TextRect(string name) => System.Array.Find(layout.texts, t => t.name == name).rect;

            var images = new Dictionary<string, Image>();
            foreach (var piece in layout.pieces)
            {
                var image = CreateImage(window, piece.name, Color.white);
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{piece.name}.png");
                image.raycastTarget = piece.name == "Window" || piece.name.EndsWith("Button");
                Place(image.rectTransform, piece.rect);
                images[piece.name] = image;
            }

            Text Line(string name, int size, Font font, Color colour)
            {
                var text = Words(window, name, null, size, font, colour);
                UnityEngine.Object.DestroyImmediate(text.GetComponent<LocalizedText>());   // filled at Show
                Place(text.rectTransform, TextRect(name));
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = Mathf.Max(14, size / 2);
                text.resizeTextMaxSize = size;
                return text;
            }

            var title = Line("Title", 78, UiTheme.Heavy, new Color(1f, 0.96f, 0.84f));
            Rim(title, UiTheme.Rgb(0x460e08), 4f);
            var sealTop = Line("SealTop", 26, UiTheme.Bold, UiTheme.Rgb(0xffe6d2));
            var sealBig = Line("SealBig", 52, UiTheme.Heavy, UiTheme.Rgb(0xfff6e6));
            Rim(sealBig, UiTheme.Rgb(0x5a0e10), 2f);
            var line1 = Line("Line1", 34, UiTheme.Heavy, UiTheme.Rgb(0x3c3418));
            var line2 = Line("Line2", 26, UiTheme.Regular, UiTheme.Rgb(0x6e5028));
            var reward = Line("Reward", 56, UiTheme.Heavy, UiTheme.Rgb(0x46301a));
            reward.alignment = TextAnchor.MiddleRight;
            var gem = CreateImage(window, "RewardIcon", Color.white);
            gem.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/Res_UpgradeCrystal.png");
            gem.preserveAspect = true;
            gem.raycastTarget = false;
            Place(gem.rectTransform, TextRect("RewardIcon"));

            var claimImage = images["ClaimButton"];
            var claim = claimImage.gameObject.AddComponent<Button>();
            claim.targetGraphic = claimImage;
            var claimLabel = Words(claimImage.transform, "ClaimLabel", "#results_claim", 50, UiTheme.Heavy, Color.white);
            Place(claimLabel.rectTransform, TextRect("ClaimLabel"));
            claimLabel.rectTransform.anchoredPosition -= claimImage.rectTransform.anchoredPosition;
            Rim(claimLabel, UiTheme.Rgb(0x1c5412), 4f);
            claimLabel.resizeTextForBestFit = true;
            claimLabel.resizeTextMinSize = 24;
            claimLabel.resizeTextMaxSize = 50;

            var results = holder.AddComponent<InvasionResultsWindow>();
            var so = new SerializedObject(results);
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("sealTop").objectReferenceValue = sealTop;
            so.FindProperty("sealBig").objectReferenceValue = sealBig;
            so.FindProperty("line1").objectReferenceValue = line1;
            so.FindProperty("line2").objectReferenceValue = line2;
            so.FindProperty("reward").objectReferenceValue = reward;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(claim.onClick, results.Claim);
            root.SetActive(false);
            return results;
        }
    }
}
