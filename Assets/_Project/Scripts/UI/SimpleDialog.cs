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

        /// <summary>A switch card of <see cref="ShowSwitches"/>: its title, its text, and whether it is on (the taps change On).</summary>
        public class Switch
        {
            public string titleKey;
            public string bodyKey;
            public bool On;

            public Switch(string titleKey, string bodyKey, bool on)
            {
                this.titleKey = titleKey;
                this.bodyKey = bodyKey;
                On = on;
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

            var card = Child(_window.transform, "Card", Vector2.zero, new Vector2(bodyKey == null ? 1240f : 1160f, height));
            var cardImage = card.AddComponent<Image>();
            cardImage.sprite = Skin("panel");
            cardImage.type = Image.Type.Sliced;
            cardImage.color = UiTheme.Parchment;
            var top = height * 0.5f;

            var title = MakeText(card.transform, "Title", titleKey, 44, UiTheme.Heavy, new Vector2(0f, top - 70f), new Vector2(1000f, 70f));
            title.color = UiTheme.Wood;
            var bodyTop = top - 120f;
            var bodyBottom = -top + (link != null ? 230f : 150f);
            if (bodyKey != null)
            {
                var body = MakeText(card.transform, "Body", bodyKey, 27, UiTheme.Regular,
                    new Vector2(0f, (bodyTop + bodyBottom) * 0.5f), new Vector2(1000f, bodyTop - bodyBottom));
                body.alignment = TextAnchor.UpperLeft;
            }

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

        /// <summary>
        /// The window with switch cards (the consent v2, the user 2026-12-07): a title, a short text, one card per switch
        /// (title, text, a «Вкл / Выкл» switch on the right), a grey note, the link and the answers. The answers read
        /// the switches' On after the window is closed. Built on the empty <see cref="Show"/> window.
        /// </summary>
        public static Canvas ShowSwitches(string titleKey, string introKey, Switch[] switches, string noteKey, Choice[] choices,
            Choice? link = null, Action onCross = null, string onKey = null, string offKey = null)
        {
            const float height = 900f, cardH = 170f, cardGap = 18f;
            var canvas = Show(titleKey, null, choices, link, onCross, height);
            var card = _window.transform.Find("Card");
            var top = height * 0.5f;
            card.Find("Title").GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, top - 66f);
            var intro = MakeText(card, "Intro", introKey, 26, UiTheme.Regular, new Vector2(0f, top - 150f), new Vector2(1100f, 84f));
            intro.alignment = TextAnchor.UpperLeft;
            var y = top - 200f - cardH * 0.5f;
            for (var i = 0; i < switches.Length; i++)
            {
                MakeSwitchCard(card, switches[i], y, cardH, onKey, offKey);
                y -= cardH + cardGap;
            }
            if (noteKey != null)
            {
                var note = MakeText(card, "Note", noteKey, 23, UiTheme.Regular, new Vector2(0f, y + cardH * 0.5f - 34f), new Vector2(1100f, 64f));
                note.alignment = TextAnchor.UpperLeft;
                note.color = UiTheme.InkSoft;
            }
            return canvas;
        }

        private static void MakeSwitchCard(Transform parent, Switch s, float y, float h, string onKey, string offKey)
        {
            var go = Child(parent, "Switch_" + s.titleKey, new Vector2(0f, y), new Vector2(1140f, h));
            var image = go.AddComponent<Image>();
            image.sprite = Skin("panel");
            image.type = Image.Type.Sliced;
            image.color = UiTheme.RowHeader;
            var title = MakeText(go.transform, "Title", s.titleKey, 34, UiTheme.Heavy, new Vector2(-110f, h * 0.5f - 36f), new Vector2(880f, 46f));
            title.alignment = TextAnchor.MiddleLeft;
            title.color = UiTheme.Wood;
            var text = MakeText(go.transform, "Text", s.bodyKey, 24, UiTheme.Regular, new Vector2(-110f, -22f), new Vector2(880f, h - 76f));
            text.alignment = TextAnchor.UpperLeft;

            // the switch: a track green (on) or grey-brown (off), the knob at its end, «Вкл»/«Выкл» on the other side
            var track = Child(go.transform, "Track", new Vector2(460f, 0f), new Vector2(160f, 66f));
            var trackImage = track.AddComponent<Image>();
            trackImage.sprite = Skin("button");
            trackImage.type = Image.Type.Sliced;
            var button = track.AddComponent<Button>();
            button.targetGraphic = trackImage;
            var knob = Child(track.transform, "Knob", Vector2.zero, new Vector2(54f, 54f));
            var knobImage = knob.AddComponent<Image>();
            knobImage.sprite = Skin("round");
            knobImage.color = UiTheme.Parchment;
            knobImage.raycastTarget = false;
            var label = MakeText(track.transform, "Label", null, 24, UiTheme.Bold, Vector2.zero, new Vector2(80f, 50f));
            label.color = UiTheme.OnWood;
            void Paint()
            {
                trackImage.color = s.On ? UiTheme.Good : UiTheme.TabIdle * new Color(0.78f, 0.72f, 0.62f, 1f);
                ((RectTransform)knob.transform).anchoredPosition = new Vector2(s.On ? 47f : -47f, 0f);
                ((RectTransform)label.transform).anchoredPosition = new Vector2(s.On ? -30f : 30f, 0f);
                label.text = Localization.Get(s.On ? onKey ?? "#consent_on" : offKey ?? "#consent_off");
            }
            button.onClick.AddListener(() =>
            {
                s.On = !s.On;
                Paint();
            });
            Paint();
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
