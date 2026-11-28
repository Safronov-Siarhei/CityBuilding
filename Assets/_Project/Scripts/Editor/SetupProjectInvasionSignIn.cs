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
        /// «Доска славы» in front of the Invasion when the player is not signed in to Google Play (the user picked concept
        /// A, 2026-11-28: «Войти» centred, an underlined «Позже» under it). Tools/ui/invasion_signin_concepts.py's pieces
        /// (Window, Parchment, Band, SignInButton) and layout.json; the words are the sheet's (#invasion_signin_*).
        /// </summary>
        private static InvasionSignInBanner BuildInvasionSignInBanner(Transform canvas)
        {
            var folder = UiTextureImport.InvasionSignInFolder;
            var layoutPath = $"{folder}/layout.json";
            if (!File.Exists(layoutPath))
            {
                Debug.LogWarning("BuildInvasionSignInBanner: no layout.json -- run Tools/ui/invasion_signin_concepts.py.");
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

            var holder = new GameObject("InvasionSignInBanner", typeof(RectTransform));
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

            var ink = UiTheme.Rgb(0x3c3418);
            var title = Words(window, "Title", "#invasion_signin_title", 72, UiTheme.Heavy, new Color(1f, 0.96f, 0.84f));
            Place(title.rectTransform, TextRect("Title"));
            Rim(title, UiTheme.Rgb(0x2c0c40), 4f);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 36;
            title.resizeTextMaxSize = 72;
            var body = Words(window, "Text", "#invasion_signin_body", 36, UiTheme.Regular, ink);
            Place(body.rectTransform, TextRect("Body"));
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 22;
            body.resizeTextMaxSize = 36;
            for (var i = 0; i < 3; i++)
            {
                var perk = Words(window, "Perk" + i, "#invasion_signin_perk" + i, 33, UiTheme.Bold, ink);
                Place(perk.rectTransform, TextRect("Perk" + i));
                perk.alignment = TextAnchor.MiddleLeft;
                perk.resizeTextForBestFit = true;
                perk.resizeTextMinSize = 20;
                perk.resizeTextMaxSize = 33;
            }

            var signInImage = images["SignInButton"];
            var signIn = signInImage.gameObject.AddComponent<Button>();
            signIn.targetGraphic = signInImage;
            var signInLabel = Words(signInImage.transform, "SignInLabel", "#invasion_signin_go", 50, UiTheme.Heavy, Color.white);
            Place(signInLabel.rectTransform, TextRect("SignInLabel"));
            signInLabel.rectTransform.anchoredPosition -= signInImage.rectTransform.anchoredPosition;
            Rim(signInLabel, UiTheme.Rgb(0x1c5412), 4f);
            signInLabel.resizeTextForBestFit = true;
            signInLabel.resizeTextMinSize = 24;
            signInLabel.resizeTextMaxSize = 50;

            // «Позже»: plain words with a line under them (the line's width follows the words, set at Show)
            var laterColour = UiTheme.Rgb(0x786a3a);
            var laterText = Words(window, "Later", "#invasion_signin_later", 40, UiTheme.Bold, laterColour);
            Place(laterText.rectTransform, TextRect("Later"));
            laterText.raycastTarget = true;
            var later = laterText.gameObject.AddComponent<Button>();
            later.targetGraphic = laterText;
            var underline = CreateImage(laterText.transform, "Underline", laterColour);
            underline.raycastTarget = false;
            var line = underline.rectTransform;
            line.anchorMin = line.anchorMax = line.pivot = new Vector2(0.5f, 0.5f);
            line.anchoredPosition = new Vector2(0f, -26f);
            line.sizeDelta = new Vector2(120f, 4f);

            var banner = holder.AddComponent<InvasionSignInBanner>();
            var so = new SerializedObject(banner);
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("laterText").objectReferenceValue = laterText;
            so.FindProperty("underline").objectReferenceValue = line;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(signIn.onClick, banner.SignIn);
            UnityEventTools.AddPersistentListener(later.onClick, banner.Later);
            root.SetActive(false);
            return banner;
        }
    }
}
