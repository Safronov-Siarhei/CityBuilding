using System;
using System.Collections.Generic;
using CityBuilder.Campaign;
using CityBuilder.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The mini-games' first-run tutorial (the user, 2026-12-11): the game WAITS for the action, a dim with a gold-rimmed
    /// soft hole over the thing to use, the approved 3D glove showing the gesture (a tap or a swipe) and a parchment plaque
    /// with one short line. Shown in a game's first run (that run is free) and again from the «?» in the game's menu.
    /// The overlay never takes taps itself (the game below reads them) unless a step is «tap to continue».
    /// Coordinates are the safe rect's local ones (its centre is 0,0): <see cref="FromScreen"/>, <see cref="FromRect"/>.
    /// </summary>
    public class MiniTutorial : MonoBehaviour
    {
        public enum Gesture { None, Tap, Swipe }

        private const string DoneKey = "minigame_tut_done_";
        private static readonly Color Dim = new Color(0.04f, 0.025f, 0.01f, 0.75f);   // linear colour space: 0.75 reads as about half as bright

        /// <summary>Whether the game's tutorial was finished once (the game id of DailyGameMenu: td, m3, sea).</summary>
        public static bool Done(string game) => PlayerPrefs.GetInt(DoneKey + game, 0) == 1;

        public static void MarkDone(string game)
        {
            Prefs.SetInt(DoneKey + game, 1);
            PlayerPrefs.Save();
        }

        /// <summary>The game menu's «?» entry: a round button (made with no glyph) gets a big «?» instead.</summary>
        public static void MarkHelp(Button b, float size, Color ink)
        {
            foreach (var img in b.GetComponentsInChildren<Image>())
                if (img.gameObject != b.gameObject) Destroy(img.gameObject);
            TdUi.Label(b.transform, "?", Mathf.RoundToInt(size * 0.55f), ink, new Vector2(0f, 2f), new Vector2(size, size));
        }

        private static Sprite _white;
        /// <summary>A plain white sprite for the dim's sides (a sprite-less Image did not draw here).</summary>
        private static Sprite White => _white != null ? _white
            : _white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

        private RectTransform _safe, _root, _hand, _ring;
        private readonly List<RectTransform> _dims = new List<RectTransform>();
        private RectTransform _hole;
        private Text _text, _step;
        private RectTransform _plaque;
        private Button _catcher;
        private Action _onTap;
        private Gesture _gesture;
        private Vector2 _focus, _swipeTo, _swipeFrom, _size;
        private bool _hasFrom, _rect;
        private float _clock;
        private readonly List<Image> _dots = new List<Image>();

        /// <summary>The overlay on top of `safe` (hidden until the first <see cref="Step"/>).</summary>
        public static MiniTutorial Create(RectTransform safe)
        {
            var root = TdUi.Fill(safe, "Tutorial");
            root.SetAsLastSibling();
            var t = root.gameObject.AddComponent<MiniTutorial>();
            t._safe = safe;
            t._root = root;
            t.Build();
            root.gameObject.SetActive(false);
            return t;
        }

        public Vector2 FromScreen(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_safe, screen, null, out var local);
            return local - _safe.rect.center;
        }

        public Vector2 FromRect(RectTransform r) => FromScreen(RectTransformUtility.WorldToScreenPoint(null, r.position));

        public bool Showing => _root != null && _root.gameObject.activeSelf;

        private void Build()
        {
            var art = TdArt.Instance;
            // the dim: four plain sides round the hole's square, and the soft hole sprite in it
            for (var i = 0; i < 4; i++)
            {
                var r = TdUi.Box(_root, "Dim", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one);
                var img = r.gameObject.AddComponent<Image>();
                img.sprite = White;
                img.color = Dim;
                img.raycastTarget = false;
                _dims.Add(r);
            }
            var hole = TdUi.Pic(_root, art != null ? art.tutHole : null, Vector2.zero, Vector2.one);
            hole.color = Dim;
            hole.preserveAspect = false;
            _hole = hole.rectTransform;
            var ring = TdUi.Pic(_root, art != null ? art.tutRing : null, Vector2.zero, Vector2.one);
            ring.preserveAspect = false;
            _ring = ring.rectTransform;
            for (var i = 0; i < 7; i++)
            {
                var dot = TdUi.Pic(_root, MiniGamesSprites.Circle, Vector2.zero, new Vector2(14f, 14f));
                dot.color = new Color(1f, 1f, 1f, 0f);
                _dots.Add(dot);
            }
            var hand = TdUi.Pic(_root, art != null ? art.tutHand : null, Vector2.zero, new Vector2(116f, 179f));
            // the fingertip is the picture's top, 16 % in from its left (Tools/minigame/tutorial_sprites.py)
            hand.rectTransform.pivot = new Vector2(0.16f, 0.97f);
            _hand = hand.rectTransform;
            // the plaque at the bottom
            _plaque = MissionSkin.Image(_root, "Plaque", "panel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(900f, 96f)).rectTransform;
            _text = TdUi.Label(_plaque, "", 30, TdUi.Ink, new Vector2(0f, -4f), new Vector2(860f, 70f), TextAnchor.MiddleCenter, true);
            _step = TdUi.Label(_plaque, "", 16, new Color(0.5f, 0.36f, 0.22f), new Vector2(-24f, -18f), new Vector2(260f, 22f),
                TextAnchor.UpperRight, false, null, new Vector2(1f, 1f));
            _step.rectTransform.pivot = new Vector2(1f, 1f);
            // the «tap to continue» catcher (off unless a step asks for it)
            var c = TdUi.Fill(_root, "TapCatcher");
            var ci = c.gameObject.AddComponent<Image>();
            ci.color = new Color(0f, 0f, 0f, 0f);
            _catcher = c.gameObject.AddComponent<Button>();
            _catcher.transition = Selectable.Transition.None;
            _catcher.onClick.AddListener(() =>
            {
                var a = _onTap;
                _onTap = null;
                a?.Invoke();
            });
            foreach (var g in _root.GetComponentsInChildren<Graphic>()) g.raycastTarget = g == ci;
        }

        /// <summary>
        /// One step: the hole of `size` at `focus` (safe-local), the glove's gesture (a swipe ends at `swipeTo`), the line and
        /// the step mark. With `onTap` the whole screen takes one tap and calls it; without, the game below gets the taps and
        /// the game ends the step itself (<see cref="Hide"/> or the next Step).
        /// </summary>
        public void Step(string text, string step, Vector2 focus, Vector2 size, Gesture gesture, Vector2 swipeTo = default, Action onTap = null, bool rect = false)
        {
            // a rounded rectangle (the match-3 pair) or the round hole; 9-sliced when rectangular
            var art = TdArt.Instance;
            var holeImg = _hole.GetComponent<Image>();
            var ringImg = _ring.GetComponent<Image>();
            if (art != null)
            {
                holeImg.sprite = rect ? art.tutHoleRect : art.tutHole;
                ringImg.sprite = rect ? art.tutRingRect : art.tutRing;
            }
            holeImg.type = ringImg.type = rect ? Image.Type.Sliced : Image.Type.Simple;
            _rect = rect;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            _focus = focus;
            _size = size;
            _gesture = gesture;
            _swipeTo = swipeTo;
            _hasFrom = false;
            _clock = 0f;
            _onTap = onTap;
            _catcher.gameObject.SetActive(onTap != null);
            _text.text = onTap != null ? text + "\n<size=20>" + Localization.Get("#mtut_tap") + "</size>" : text;
            _step.text = "";   // no «шаг N из M»: the glove says enough (the user, 2026-12-11)
            // the plaque fits its line
            _plaque.sizeDelta = new Vector2(Mathf.Clamp(_text.preferredWidth + 90f, 420f, 1100f), onTap != null ? 122f : 96f);
            _text.rectTransform.sizeDelta = new Vector2(_plaque.sizeDelta.x - 40f, _plaque.sizeDelta.y - 10f);
            // the plaque right by the hole: under it when there is room, else over it
            _plaque.anchorMin = _plaque.anchorMax = new Vector2(0.5f, 0.5f);
            var half = _plaque.sizeDelta.y / 2f;
            var under = focus.y - size.y / 2f - 24f - half;
            var y = under - half > -_safe.rect.height / 2f + 12f ? under : focus.y + size.y / 2f + 24f + half;
            _plaque.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, -_safe.rect.height / 2f + half + 8f, _safe.rect.height / 2f - half - 8f));
            // no words: the glove says it all (the user, 2026-12-11); the texts stay in the sheet
            _plaque.gameObject.SetActive(false);
            Layout();
            _hand.gameObject.SetActive(gesture != Gesture.None);
            Tick();
        }

        /// <summary>The swipe's start and end when they are not the hole's centre (a swap: from one piece onto the other).</summary>
        public void SetSwipe(Vector2 from, Vector2 to)
        {
            _swipeFrom = from;
            _swipeTo = to;
            _hasFrom = true;
        }

        /// <summary>Makes the shown step «tap to continue» (the replay from «?»).</summary>
        public void SetTap(Action onTap)
        {
            _onTap = onTap;
            _catcher.gameObject.SetActive(true);
            _plaque.gameObject.SetActive(false);
            _plaque.sizeDelta = new Vector2(_plaque.sizeDelta.x, 122f);
            _text.rectTransform.sizeDelta = new Vector2(_plaque.sizeDelta.x - 40f, 112f);
        }

        /// <summary>Keeps the hole on a thing that moves on screen (a 3D ruin under a camera that refits to the screen).</summary>
        public void Move(Vector2 focus)
        {
            if (!Showing || (focus - _focus).sqrMagnitude < 0.25f) return;
            var d = focus - _focus;
            _focus = focus;
            _swipeTo += d;
            _swipeFrom += d;
            Layout();
        }

        public void Hide()
        {
            _onTap = null;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void Layout()
        {
            var w = _safe.rect.width + 2000f;
            var h = _safe.rect.height + 2000f;
            var x0 = _focus.x - _size.x / 2f;
            var x1 = _focus.x + _size.x / 2f;
            var y0 = _focus.y - _size.y / 2f;
            var y1 = _focus.y + _size.y / 2f;
            Side(_dims[0], new Vector2(-w / 2f, y1), new Vector2(w / 2f, h / 2f));   // above
            Side(_dims[1], new Vector2(-w / 2f, -h / 2f), new Vector2(w / 2f, y0));  // below
            Side(_dims[2], new Vector2(-w / 2f, y0), new Vector2(x0, y1));           // left
            Side(_dims[3], new Vector2(x1, y0), new Vector2(w / 2f, y1));            // right
            _hole.anchoredPosition = _focus;
            _hole.sizeDelta = _size;
            _ring.anchoredPosition = _focus;
            _ring.sizeDelta = _size * 0.98f;
        }

        private static void Side(RectTransform r, Vector2 min, Vector2 max)
        {
            r.anchoredPosition = (min + max) / 2f;
            r.sizeDelta = new Vector2(Mathf.Max(0f, max.x - min.x), Mathf.Max(0f, max.y - min.y));
        }

        private void Update()
        {
            if (!Showing) return;
            _clock += Time.unscaledDeltaTime;
            Tick();
        }

        private void Tick()
        {
            var pulse = 1f + Mathf.Sin(_clock * 5f) * 0.03f;
            _ring.sizeDelta = _rect ? _size + Vector2.one * (Mathf.Sin(_clock * 5f) * 6f) : _size * 0.98f * pulse;
            foreach (var d in _dots) d.color = new Color(1f, 1f, 1f, 0f);
            if (_gesture == Gesture.Tap)
            {
                // the glove presses down every 1.1 s
                var t = _clock % 1.1f;
                var press = t < 0.25f ? Mathf.Sin(t / 0.25f * Mathf.PI) : 0f;
                _hand.anchoredPosition = _focus + new Vector2(10f, -14f) + new Vector2(0f, 1f) * (18f * (1f - press));
                _hand.localScale = Vector3.one * (1f - 0.08f * press);
            }
            else if (_gesture == Gesture.Swipe)
            {
                // from the focus to swipeTo in 0.8 s, a short rest, again; dots left behind
                var t = _clock % 1.4f;
                var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.15f) / 0.8f));
                var from = _hasFrom ? _swipeFrom : _focus;
                _hand.anchoredPosition = Vector2.Lerp(from, _swipeTo, k) + new Vector2(6f, -8f);
                _hand.localScale = Vector3.one;
                for (var i = 0; i < _dots.Count; i++)
                {
                    var f = (i + 1f) / (_dots.Count + 1f);
                    if (f > k) continue;
                    _dots[i].rectTransform.anchoredPosition = Vector2.Lerp(from, _swipeTo, f);
                    _dots[i].color = new Color(1f, 1f, 1f, 0.35f + 0.6f * f);
                }
            }
        }
    }
}
