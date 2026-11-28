using System;
using CityBuilder.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>
    /// A small parchment window built in code over everything (canvas order 5000): a title, a text, an optional link
    /// button, a row of answer buttons, an optional cross. The ad consent (Shop/AdConsent) and the «not signed in»
    /// warning after a purchase (Core/CloudNudge) use it. One at a time: a new one replaces the old.
    /// </summary>
    public static class SimpleDialog
    {
        public struct Choice
        {
            public string key;
            public bool gold;
            public Action tap;

            public Choice(string key, bool gold, Action tap)
            {
                this.key = key;
                this.gold = gold;
                this.tap = tap;
            }
        }

        private static GameObject _window;

        public static bool IsOpen => _window != null;

        /// <summary>
        /// Puts the window up. A choice's tap runs after the window is closed. <paramref name="link"/>: an optional
        /// small button above the answers (its window stays open). <paramref name="onCross"/> null = no cross.
        /// </summary>
        public static Canvas Show(string titleKey, string bodyKey, Choice[] choices, Choice? link = null, Action onCross = null, float height = 700f)
        {
            Close();
            _window = new GameObject("SimpleDialog", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(_window);
            var canvas = _window.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = _window.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var dim = Child(_window.transform, "Dim", Vector2.zero, Vector2.zero);
            var dimRect = (RectTransform)dim.transform;
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dim.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            var card = Child(_window.transform, "Card", Vector2.zero, new Vector2(1160f, height));
            var cardImage = card.AddComponent<Image>();
            cardImage.sprite = Skin("panel");
            cardImage.type = Image.Type.Sliced;
            cardImage.color = UiTheme.Parchment;
            var top = height * 0.5f;

            var title = MakeText(card.transform, "Title", titleKey, 44, UiTheme.Heavy, new Vector2(0f, top - 70f), new Vector2(1000f, 70f));
            title.color = UiTheme.Wood;
            var bodyTop = top - 120f;
            var bodyBottom = -top + (link != null ? 230f : 150f);
            var body = MakeText(card.transform, "Body", bodyKey, 27, UiTheme.Regular,
                new Vector2(0f, (bodyTop + bodyBottom) * 0.5f), new Vector2(1000f, bodyTop - bodyBottom));
            body.alignment = TextAnchor.UpperLeft;

            if (link != null)
            {
                var l = link.Value;
                var linkButton = MakeButton(card.transform, "Link", l.key, new Vector2(0f, -top + 200f), new Vector2(520f, 64f), UiTheme.TabIdle, 24);
                linkButton.onClick.AddListener(() => l.tap?.Invoke());
            }

            // the answers: one size, side by side
            const float width = 440f, gap = 60f;
            for (var i = 0; i < choices.Length; i++)
            {
                var c = choices[i];
                var x = (i - (choices.Length - 1) * 0.5f) * (width + gap);
                var button = MakeButton(card.transform, "Choice_" + i, c.key, new Vector2(x, -top + 90f), new Vector2(width, 92f),
                    c.gold ? UiTheme.Gold : UiTheme.Parchment, 32);
                button.onClick.AddListener(() =>
                {
                    Close();
                    c.tap?.Invoke();
                });
            }

            if (onCross != null)
            {
                var cross = Child(card.transform, "Close", new Vector2(-24f, -24f), new Vector2(84f, 84f));
                var crossRect = (RectTransform)cross.transform;
                crossRect.anchorMin = crossRect.anchorMax = new Vector2(1f, 1f);
                var crossImage = cross.AddComponent<Image>();
                crossImage.sprite = Skin("round");
                crossImage.color = UiTheme.Danger;
                var crossButton = cross.AddComponent<Button>();
                crossButton.targetGraphic = crossImage;
                crossButton.onClick.AddListener(() =>
                {
                    Close();
                    onCross();
                });
                var x = MakeText(cross.transform, "X", null, 44, UiTheme.Heavy, Vector2.zero, new Vector2(84f, 84f));
                x.text = "×";
                x.color = UiTheme.Parchment;
            }
            if (Application.isPlaying) ModalGate.SetBlocked(true);
            return canvas;
        }

        public static void Close()
        {
            if (_window == null) return;
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(_window);
                ModalGate.SetBlocked(false);
            }
            else UnityEngine.Object.DestroyImmediate(_window);
            _window = null;
        }

        private static Sprite Skin(string role) =>
            UnityEngine.Resources.Load<Sprite>($"MenuSkins/{HudSkin.Classic}/{role}");

        private static GameObject Child(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return go;
        }

        private static Text MakeText(Transform parent, string name, string key, int size, Font font, Vector2 at, Vector2 box)
        {
            var go = Child(parent, name, at, box);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = UiTheme.Ink;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            if (key != null) text.text = Localization.Get(key);
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string key, Vector2 at, Vector2 size, Color colour, int fontSize)
        {
            var go = Child(parent, name, at, size);
            var image = go.AddComponent<Image>();
            image.sprite = Skin("button");
            image.type = Image.Type.Sliced;
            image.color = colour;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            MakeText(go.transform, "Label", key, fontSize, UiTheme.Bold, Vector2.zero, size - new Vector2(24f, 12f));
            return button;
        }
    }
}
