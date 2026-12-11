using System;
using CityBuilder.Campaign;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>The mini-game's UI pieces, made in code (as the campaign map and the piggy bank do): a canvas, pictures,
    /// stroked labels, wood pills, round and green buttons, the parchment window under a red band.</summary>
    public static class TdUi
    {
        public static readonly Color Cream = new Color(1f, 0.965f, 0.87f);
        public static readonly Color Ink = new Color(0.235f, 0.14f, 0.063f);
        public static readonly Color GreenInk = new Color(0.16f, 0.35f, 0.08f);
        public static readonly Color RedInk = new Color(0.27f, 0.04f, 0.03f);
        public static readonly Color Wood = new Color(0.48f, 0.29f, 0.14f);
        public static readonly Color WoodDark = new Color(0.27f, 0.16f, 0.07f);

        /// <summary>A screen-space canvas of the game's 1280x720 reference, under `parent` (null: a root).</summary>
        public static RectTransform Canvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1280f, 720f);
            s.matchWidthOrHeight = 1f;
            var safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(go.transform, false);
            var area = Screen.safeArea;
            safe.anchorMin = Screen.width > 0 ? new Vector2(area.xMin / Screen.width, area.yMin / Screen.height) : Vector2.zero;
            safe.anchorMax = Screen.width > 0 ? new Vector2(area.xMax / Screen.width, area.yMax / Screen.height) : Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            return safe;
        }

        public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = at;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Fill(Transform parent, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static Image Pic(Transform parent, Sprite sprite, Vector2 at, Vector2 size, Vector2? anchor = null)
        {
            var r = Box(parent, sprite != null ? sprite.name : "Pic", anchor ?? new Vector2(0.5f, 0.5f), at, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (sprite == null) img.color = new Color(1f, 1f, 1f, 0f);
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color colour, Vector2 at, Vector2 box,
            TextAnchor align = TextAnchor.MiddleCenter, bool heavy = true, Color? stroke = null, Vector2? anchor = null)
        {
            var r = Box(parent, "Text", anchor ?? new Vector2(0.5f, 0.5f), at, box);
            var t = r.gameObject.AddComponent<Text>();
            t.font = heavy ? UiTheme.Heavy : UiTheme.Bold;
            t.fontSize = size;
            t.color = colour;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = text;
            if (stroke.HasValue)
            {
                var o = r.gameObject.AddComponent<Outline>();
                o.effectColor = stroke.Value;
                o.effectDistance = new Vector2(Mathf.Max(1.5f, size / 14f), -Mathf.Max(1.5f, size / 14f));
            }
            return t;
        }

        /// <summary>A rounded wood pill (the HUD's plaque look in wood).</summary>
        public static Image Pill(Transform parent, Vector2 at, Vector2 size, Vector2? anchor = null)
        {
            var img = MissionSkin.Image(parent, "Pill", "plaque", anchor ?? new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, size);
            img.color = img.sprite != null ? new Color(0.62f, 0.4f, 0.2f) : Wood;
            return img;
        }

        public static Button Round(Transform parent, Vector2 anchor, Vector2 at, float size, Color tint, Action onClick)
        {
            var img = MissionSkin.Image(parent, "Round", "round_main", anchor, new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            img.type = Image.Type.Simple;
            img.color = tint;
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>The gift window's green button with a stroked white label.</summary>
        public static Button Green(Transform parent, string text, Vector2 at, Vector2 size, int fontSize, Action onClick, Vector2? anchor = null)
        {
            var art = TdArt.Instance;
            var r = Box(parent, "Green", anchor ?? new Vector2(0.5f, 0.5f), at, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = art != null ? art.greenButton : null;
            if (img.sprite == null) img.color = new Color(0.35f, 0.7f, 0.25f);
            var b = r.gameObject.AddComponent<Button>();
            if (onClick != null) b.onClick.AddListener(() => onClick());
            Label(r, text, fontSize, Color.white, new Vector2(0f, 3f), size, TextAnchor.MiddleCenter, true, GreenInk).name = "Label";
            return b;
        }

        /// <summary>A wood button (a pill that takes the tap).</summary>
        public static Button WoodButton(Transform parent, string text, Vector2 at, Vector2 size, int fontSize, Action onClick)
        {
            var img = Pill(parent, at, size);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            if (onClick != null) b.onClick.AddListener(() => onClick());
            Label(img.transform, text, fontSize, Cream, Vector2.zero, size, TextAnchor.MiddleCenter, true, Ink).name = "Label";
            return b;
        }

        /// <summary>A modal window: a dim over everything, a parchment panel `size` with the red band and its title on
        /// top. Returns the panel; the dim is its parent (destroy that to close).</summary>
        public static RectTransform Window(Transform parent, string title, Vector2 size, out GameObject root, Color? titleColour = null)
        {
            var dim = Fill(parent, "Window");
            root = dim.gameObject;
            var shade = dim.gameObject.AddComponent<Image>();
            shade.color = new Color(0.05f, 0.03f, 0.015f, 0.6f);
            shade.raycastTarget = true;
            var panel = MissionSkin.Image(dim, "Panel", "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), size);
            panel.raycastTarget = true;
            var art = TdArt.Instance;
            var band = Pic(panel.transform, art != null ? art.band : null, new Vector2(0f, size.y / 2f - 6f), new Vector2(size.x + 90f, 110f));
            band.preserveAspect = false;
            Label(band.transform, title, 38, titleColour ?? new Color(1f, 0.94f, 0.78f), new Vector2(0f, 8f), new Vector2(size.x, 60f), TextAnchor.MiddleCenter, true, RedInk);
            return panel.rectTransform;
        }

        /// <summary>A round red close button at the panel's top right.</summary>
        public static void Close(RectTransform panel, Action onClick)
        {
            var b = Round(panel, new Vector2(1f, 1f), new Vector2(-6f, -6f), 64f, new Color(0.85f, 0.3f, 0.22f), onClick);
            var art = TdArt.Instance;
            Pic(b.transform, art != null ? art.cancel : null, Vector2.zero, new Vector2(34f, 34f));
        }

        /// <summary>«1 200» as the game writes numbers.</summary>
        public static string Number(int n) => PiggyUi.Number(n);
    }
}
