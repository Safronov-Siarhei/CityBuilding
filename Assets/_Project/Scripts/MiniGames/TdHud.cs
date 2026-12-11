using System.Collections.Generic;
using CityBuilder.Campaign;
using CityBuilder.Core;
using CityBuilder.Shop;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The tower-defence mini-game's HUD and windows, after the approved concept screens (Design/concepts/minigame-td,
    /// 2026-12-10): the wave and the next chief (top left), the hall's health, the coins and the run's crystals (top
    /// centre), pause and x2 (top right), «Волну сейчас» (bottom right); a tap on a ruin opens the wheel of the four
    /// towers with their prices (grey when short), a tap on a tower its range with «Улучшить» / «Продать»; the chief's
    /// banner; the hp bars over the orcs; the pause and the defeat windows.
    /// </summary>
    public class TdHud : MonoBehaviour
    {
        private TowerDefenseGame _game;
        private RectTransform _safe, _popup;
        private Text _wave, _chief, _hp, _coins, _crystals, _callLabel;
        private Button _call;
        private TowerDefenseGame.Slot _open;
        private RectTransform _banner;
        private float _bannerFor;
        private readonly List<(RectTransform bar, Image fill)> _bars = new List<(RectTransform, Image)>();
        private GameObject _window;
        private int _shownCoins = -1;
        private readonly List<(Button b, int price)> _priced = new List<(Button, int)>();

        public void Bind(TowerDefenseGame game)
        {
            _game = game;
            _game.ChiefWaveStarted += OnChiefWave;
            _game.ChiefKilled += OnChiefKilled;
            _game.Defeated += OnDefeated;
            Build();
        }

        private void OnDestroy()
        {
            if (_game == null) return;
            _game.ChiefWaveStarted -= OnChiefWave;
            _game.ChiefKilled -= OnChiefKilled;
            _game.Defeated -= OnDefeated;
        }

        private static string L(string key) => Localization.Get(key);

        // ---------------------------------------------------------------- the first-run tutorial (the user, 2026-12-11)
        // 1 tap the shown ruin (only it answers; the waves wait), 2 the archer in the wheel (only it answers) -- then the
        // waves start and the tutorial is done; 3 later, once the coins pay for it: the game stops, tap the tower, then
        // «Улучшить» (only those answer). No «шаг N из M», no lives step (the user). The «?» runs steps 1-2 again (time
        // stopped) when an archer is affordable, else shows the ruin.

        private MiniTutorial _tutorial;
        /// <summary>0 none, 1 ruin, 2 wheel, 3 waiting for the upgrade's coins, 4 tap the tower, 5 «Улучшить».</summary>
        private int _tutorialStep;
        private RectTransform _livesChip;
        private TowerDefenseGame.Slot _tutorialSlot, _tutorialFocus;
        private Vector2 _tutorialOffset;
        private bool _replay;

        private Vector2 TutorialPoint(Vector3 world) => _tutorial.FromScreen(_game.Cam.WorldToScreenPoint(world));

        private void StartTutorial()
        {
            _tutorial = MiniTutorial.Create(_safe);
            if (MiniTutorial.Done(TowerDefenseGame.GameId)) return;
            _tutorialStep = 1;
            _game.HoldWaves = true;
        }

        /// <summary>The unbuilt ruin nearest to where the orcs come out.</summary>
        private TowerDefenseGame.Slot TutorialRuin()
        {
            TowerDefenseGame.Slot best = null;
            var bestD = float.MaxValue;
            foreach (var s in _game.Slots)
            {
                if (s.Built) continue;
                var d = (s.Position - _game.RoadStart).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>Whether a tap on the board may act now (the tutorial lets only its own target answer).</summary>
        private bool TutorialLets(TowerDefenseGame.Slot tapped)
        {
            switch (_tutorialStep)
            {
                case 1: return tapped != null && tapped == _tutorialFocus;
                case 2: case 5: return false;   // the wheel / the tower's buttons stay open
                case 4: return tapped != null && tapped == _tutorialSlot;
                default: return true;
            }
        }

        /// <summary>The wheel's tower the tutorial wants (others greyed while it runs).</summary>
        private bool TutorialTowerOk(TdTower kind) => !(_tutorialStep == 1 || _tutorialStep == 2) || kind == TdTower.Archer;

        private void FocusOn(TowerDefenseGame.Slot slot, Vector2 offset, string key, Vector2 size)
        {
            _tutorialFocus = slot;
            _tutorialOffset = offset;
            _tutorial.Step(L(key), null, TutorialPoint(slot.Position + Vector3.up * 0.6f) + offset, size, MiniTutorial.Gesture.Tap);
        }

        private void EndTutorialPart(bool done)
        {
            _tutorial.Hide();
            _tutorialFocus = null;
            _game.HoldWaves = false;
            if (_replay)
            {
                _replay = false;
                Time.timeScale = _game.Fast ? 2f : 1f;
                _tutorialStep = 0;
                return;
            }
            if (done) MiniTutorial.MarkDone(TowerDefenseGame.GameId);
        }

        private void TickTutorial()
        {
            if (_tutorial == null || _tutorialStep == 0 || _game.Over || _game.Paused) return;
            // the hole follows its ruin / tower / wheel button as the camera refits to the screen
            if (_tutorial.Showing && _tutorialFocus != null)
                _tutorial.Move(TutorialPoint(_tutorialFocus.Position + Vector3.up * 0.6f) + _tutorialOffset);
            // the stopped steps stay stopped after the menu (its close restores the speed)
            if (_tutorialStep >= 4 || (_replay && _tutorialStep <= 2)) Time.timeScale = 0f;
            switch (_tutorialStep)
            {
                case 1:
                    if (_open != null && !_open.Built)
                    {
                        _tutorialSlot = _open;
                        _tutorialStep = 2;
                        FocusOn(_open, new Vector2(-120f, 0f), "#mtut_td_2", new Vector2(150f, 150f));
                        return;
                    }
                    if (!_tutorial.Showing)
                    {
                        var ruin = TutorialRuin();
                        if (ruin == null) { _tutorialStep = 0; EndTutorialPart(true); return; }
                        FocusOn(ruin, Vector2.zero, "#mtut_td_1", new Vector2(170f, 170f));
                    }
                    return;
                case 2:
                    if (_tutorialSlot != null && _tutorialSlot.Built)
                    {
                        var replay = _replay;
                        EndTutorialPart(true);
                        _tutorialStep = replay ? 0 : 3;
                    }
                    return;
                case 3:
                    if (_tutorialSlot == null || !_tutorialSlot.Built || _tutorialSlot.Level >= TdRules.MaxLevel) { _tutorialStep = 0; return; }
                    if (_open == null && _game.CanAfford(TdRules.Cost(_tutorialSlot.Kind, _tutorialSlot.Level + 1)))
                    {
                        Time.timeScale = 0f;
                        _tutorialStep = 4;
                        FocusOn(_tutorialSlot, Vector2.zero, "#mtut_td_4", new Vector2(170f, 170f));
                    }
                    return;
                case 4:
                    if (_open == _tutorialSlot)
                    {
                        _tutorialStep = 5;
                        FocusOn(_tutorialSlot, new Vector2(-100f, 10f), "#mtut_td_5", new Vector2(140f, 140f));
                    }
                    return;
                case 5:
                    if (_tutorialSlot.Level >= 2 || _open == null)
                    {
                        _tutorialStep = 0;
                        _tutorial.Hide();
                        _tutorialFocus = null;
                        Time.timeScale = _game.Fast ? 2f : 1f;
                    }
                    return;
            }
        }

        /// <summary>The «?» in the menu: steps 1-2 again with the time stopped when an archer is affordable and a ruin is
        /// free; otherwise the ruin shown, one tap closes it.</summary>
        private void ReplayTutorial()
        {
            if (_tutorialStep != 0 && _tutorialStep != 3) return;
            Close();
            var ruin = TutorialRuin();
            if (ruin == null) return;
            if (_game.CanAfford(TdRules.Cost(TdTower.Archer, 1)))
            {
                _replay = true;
                _tutorialStep = 1;
                Time.timeScale = 0f;
                FocusOn(ruin, Vector2.zero, "#mtut_td_1", new Vector2(170f, 170f));
                return;
            }
            Time.timeScale = 0f;
            _tutorial.Step(L("#mtut_td_1"), null, TutorialPoint(ruin.Position + Vector3.up * 0.6f), new Vector2(170f, 170f), MiniTutorial.Gesture.Tap, default, () =>
            {
                _tutorial.Hide();
                Time.timeScale = _game.Fast ? 2f : 1f;
            });
        }

        private void Build()
        {
            var art = TdArt.Instance;
            _safe = TdUi.Canvas(transform, "TdHud", 5);
            // the field: an invisible catcher under everything takes the taps on the board
            var field = TdUi.Fill(_safe, "Field");
            var fi = field.gameObject.AddComponent<Image>();
            fi.color = new Color(0f, 0f, 0f, 0f);
            field.gameObject.AddComponent<TdFieldTap>().Hud = this;
            var bars = TdUi.Fill(_safe, "HpBars");

            // the sandbox HUD's layout at this canvas's scale (1280x720 = 2/3 of the sandbox's 1920x1080; the user, 2026-12-11)
            const float k = 2f / 3f;
            const float round = 108f * k, margin = 28f * k, rowY = -73.6f * k;
            var tl = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var tr = new Vector2(1f, 1f);

            // top left: the menu (pauses the game): settings and the main menu under it
            _menuButton = Glyph(_safe, "MenuButton", "round_main", art != null ? art.menuGlyph : null, tl,
                new Vector2(margin + round / 2f, rowY), round, HudInk.OnMain, ToggleMenu);

            // top centre: the coins and the run's crystals, each on the sandbox's chip
            _coins = Chip(_safe, art != null ? art.coin : null, top, new Vector2(-72f, rowY));
            _crystals = Chip(_safe, art != null ? art.crystal : null, top, new Vector2(72f, rowY));
            // under them the wave and the next chief, on the plaque the sandbox's day sits on
            // the wave as bare text with a stroke and a shadow, no plaque (the user, 2026-12-11)
            _wave = TdUi.Label(_safe, "", 24, TdUi.Cream, new Vector2(0f, rowY - 44f), new Vector2(300f, 32f), TextAnchor.MiddleCenter, true, TdUi.Ink, top);
            Shade(_wave);
            _chief = TdUi.Label(_safe, "", 15, TdUi.Cream, new Vector2(0f, rowY - 70f), new Vector2(300f, 22f), TextAnchor.MiddleCenter, false, TdUi.Ink, top);
            Shade(_chief);

            // top right: the hall's lives, the number and a heart
            // a round button the menu's size: a red heart, the number on it (the user, 2026-12-11)
            var lives = MissionSkin.Image(_safe, "Lives", "round_main", tr, new Vector2(0.5f, 0.5f), new Vector2(-margin - round / 2f, rowY), new Vector2(round, round));
            _livesChip = lives.rectTransform;
            lives.type = Image.Type.Simple;
            lives.raycastTarget = false;
            _hpHeart = TdUi.Pic(lives.transform, art != null ? art.heart : null, new Vector2(0f, 2f), new Vector2(round * 0.7f, round * 0.7f));
            _hpHeart.color = new Color(0.88f, 0.2f, 0.22f);
            _hp = TdUi.Label(lives.transform, "", 24, Color.white, new Vector2(0f, 3f), new Vector2(round, 34f), TextAnchor.MiddleCenter, true, TdUi.RedInk);

            // bottom centre: x1 and x2, the one in use pressed (the sandbox's selected tab)
            // round yellow buttons as the menu's (the user, 2026-12-11)
            var bc = new Vector2(0.5f, 0f);
            _speed1 = Tab(_safe, "×1", bc, new Vector2(-44f, 16f + round / 2f), round, () => { _game.SetFast(false); RedrawFast(); });
            _speed2 = Tab(_safe, "×2", bc, new Vector2(44f, 16f + round / 2f), round, () => { _game.SetFast(true); RedrawFast(); });

            var br = new Vector2(1f, 0f);
            _call = TdUi.Green(_safe, "", new Vector2(-150f, 50f), new Vector2(270f, 70f), 24, () =>
            {
                _game.CallWave();
                Close();
            }, br);
            _callLabel = _call.transform.Find("Label").GetComponent<Text>();
            _callLabel.rectTransform.anchoredPosition = new Vector2(-24f, 3f);
            TdUi.Pic(_call.transform, art != null ? art.coin : null, new Vector2(76f, 2f), new Vector2(30f, 30f));
            TdUi.Label(_call.transform, "+" + TdRules.CallBonus, 20, Color.white, new Vector2(112f, 2f), new Vector2(50f, 30f), TextAnchor.MiddleCenter, true, TdUi.GreenInk);
            _callLabel.text = L("#td_call_wave");

            _banner = TdUi.Box(_safe, "ChiefBanner", new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(640f, 120f));
            var bandImg = TdUi.Pic(_banner, art != null ? art.band : null, Vector2.zero, new Vector2(640f, 100f));
            bandImg.preserveAspect = false;
            TdUi.Label(_banner, L("#td_chief_banner"), 40, new Color(1f, 0.94f, 0.78f), new Vector2(0f, 8f), new Vector2(620f, 50f), TextAnchor.MiddleCenter, true, TdUi.RedInk);
            TdUi.Label(_banner, L("#td_chief_sub"), 20, TdUi.Cream, new Vector2(0f, -58f), new Vector2(620f, 30f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            _banner.gameObject.SetActive(false);

            _barsRoot = bars;
            RedrawFast();
            StartTutorial();
        }

        private RectTransform _barsRoot;

        private void RedrawFast()
        {
            SetTab(_speed1, !_game.Fast);
            SetTab(_speed2, _game.Fast);
        }

        // ------------------------------------------------------------------ the sandbox HUD's pieces

        private Button _menuButton, _speed1, _speed2;
        private Image _hpHeart;
        private GameObject _menu;

        private static Button Glyph(Transform parent, string name, string role, Sprite glyph, Vector2 anchor, Vector2 at, float size, HudInk ink, System.Action onClick)
        {
            var img = MissionSkin.Image(parent, name, role, anchor, new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            img.type = Image.Type.Simple;
            img.raycastTarget = true;
            var icon = TdUi.Pic(img.transform, glyph, new Vector2(0f, 2f), new Vector2(size * 0.56f, size * 0.56f));
            icon.color = HudSkins.Ink(ink);
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>A resource chip as the sandbox's bar draws it: the chip, the icon, the number in the chip's ink.</summary>
        private static Text Chip(Transform parent, Sprite icon, Vector2 anchor, Vector2 at, bool iconRight = false)
        {
            var chip = MissionSkin.Image(parent, "Chip", "chip", anchor, new Vector2(0.5f, 0.5f), at, new Vector2(130f, 44f));
            chip.raycastTarget = false;
            var pic = TdUi.Pic(chip.transform, icon, new Vector2(-22f, 0f), new Vector2(34f, 34f));
            pic.name = "Icon";
            var label = TdUi.Label(chip.transform, "", 22, HudSkins.Ink(HudInk.OnChip), new Vector2(14f, 0f), new Vector2(80f, 34f), TextAnchor.MiddleLeft, true);
            chip.gameObject.AddComponent<TdChipCentre>().Bind(pic.rectTransform, label);
            return label;
        }

        private static Button Tab(Transform parent, string text, Vector2 anchor, Vector2 at, float size, System.Action onClick)
        {
            var img = MissionSkin.Image(parent, "Speed" + text, "round_main", anchor, new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            img.type = Image.Type.Simple;
            img.raycastTarget = true;
            TdUi.Label(img.transform, text, 26, HudSkins.Ink(HudInk.OnMain), new Vector2(0f, 3f), new Vector2(size, 40f), TextAnchor.MiddleCenter, true);
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>The speed in use: the bright yellow button, a little bigger; the other one dimmed and smaller.</summary>
        private static void SetTab(Button b, bool on)
        {
            var img = b.GetComponent<Image>();
            img.color = on ? Color.white : new Color(0.55f, 0.5f, 0.45f);
            ((RectTransform)b.transform).localScale = Vector3.one * (on ? 1.08f : 0.9f);
            var label = b.GetComponentInChildren<Text>();
            if (label != null) label.color = on ? HudSkins.Ink(HudInk.OnMain) : new Color(0.3f, 0.24f, 0.18f);
        }

        /// <summary>A soft drop shadow under a HUD text standing on the field.</summary>
        private static void Shade(Text t)
        {
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(2f, -3f);
        }

        /// <summary>Everything on the HUD but the given layer off (the menu, the end card) or back on.</summary>
        private readonly List<GameObject> _hidden = new List<GameObject>();
        private void HideHud(Transform keep)
        {
            ShowHud();
            foreach (Transform c in _safe)
            {
                if (c == keep || !c.gameObject.activeSelf || c.name == "Field") continue;
                c.gameObject.SetActive(false);
                _hidden.Add(c.gameObject);
            }
            Close();
        }
        private void ShowHud()
        {
            foreach (var g in _hidden) if (g != null) g.SetActive(true);
            _hidden.Clear();
        }

        // ------------------------------------------------------------------ the menu (as the sandbox's: pauses the game)

        private void ToggleMenu()
        {
            if (_menu != null) { CloseMenu(); return; }
            if (_game.Over || _window != null) return;
            Close();
            _game.SetPaused(true);
            var art = TdArt.Instance;
            const float k = 2f / 3f;
            const float round = 108f * k, margin = 28f * k, rowY = -73.6f * k, entry = 96f * k;
            var layer = TdUi.Fill(_safe, "GameMenu");
            _menu = layer.gameObject;
            HideHud(layer);
            var dim = TdUi.Fill(layer, "Backdrop");
            dim.offsetMin = new Vector2(-400f, -400f);
            dim.offsetMax = new Vector2(400f, 400f);
            var dimImg = dim.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.45f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(CloseMenu);
            var tl = new Vector2(0f, 1f);
            Glyph(layer, "MenuClose", "round_main", art != null ? art.menuGlyph : null, tl, new Vector2(margin + round / 2f, rowY), round, HudInk.OnMain, CloseMenu);
            var x = margin + round / 2f;
            var y = rowY - round / 2f - 12f - entry / 2f;
            Glyph(layer, "SettingsEntry", "round_alt", art != null ? art.settingsGlyph : null, tl, new Vector2(x, y), entry, HudInk.OnAlt, () =>
            {
                if (_game.Settings != null) _game.Settings.OpenPanel();
            });
            Glyph(layer, "MainMenuEntry", "round_alt", art != null ? art.homeGlyph : null, tl, new Vector2(x, y - entry - 11f), entry, HudInk.OnAlt, () =>
            {
                CloseMenu();
                _game.QuitToMenu();
            });
            var help = Glyph(layer, "HelpEntry", "round_alt", null, tl, new Vector2(x, y - 2f * (entry + 11f)), entry, HudInk.OnAlt, () =>
            {
                CloseMenu();
                ReplayTutorial();
            });
            MiniTutorial.MarkHelp(help, entry, HudSkins.Ink(HudInk.OnAlt));
        }

        private void CloseMenu()
        {
            if (_menu != null) Destroy(_menu);
            _menu = null;
            ShowHud();
            if (_game != null && !_game.Over) _game.SetPaused(false);
        }

        private void Update()
        {
            if (_game == null) return;
            TickTutorial();
            _wave.text = string.Format(L("#td_wave"), Mathf.Max(1, _game.Wave));
            if (_game.Over && _menuButton.gameObject.activeSelf) _menuButton.gameObject.SetActive(false);
            var toChief = TdRules.WavesToChief(Mathf.Max(1, _game.Wave));
            _chief.text = toChief == 0 ? L("#td_chief_now") : string.Format(L("#td_chief_in"), toChief);
            _hp.text = _game.HallHp.ToString();
            if (_shownCoins != _game.Coins)
            {
                _shownCoins = _game.Coins;
                _coins.text = TdUi.Number(_game.Coins);
                if (_tutorialStep != 1 && _tutorialStep != 2)   // the tutorial's wheel keeps only the archer lit
                    foreach (var (b, price) in _priced) Grey(b, _game.Coins < price);
            }
            _crystals.text = _game.RunCrystals.ToString();
            _call.gameObject.SetActive(_hidden.Count == 0 && !_game.Over && _game.NextWaveIn >= 0f);
            if (_bannerFor > 0f)
            {
                _bannerFor -= Time.unscaledDeltaTime;
                var s = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 8f);
                _banner.localScale = Vector3.one * s;
                if (_bannerFor <= 0f) _banner.gameObject.SetActive(false);
            }
            DrawBars();
        }

        // ------------------------------------------------------------------ the hp bars over the orcs

        private void DrawBars()
        {
            var cam = _game.Cam;
            var used = 0;
            foreach (var o in _game.Orcs)
            {
                if (o.Dead || o.Hp >= o.MaxHp || cam == null) continue;
                var head = o.Root.position + Vector3.up * (o.Kind == TdOrc.Chief ? 2.6f : 2.0f);
                if (used == _bars.Count)
                {
                    var bar = TdUi.Box(_barsRoot, "Bar", Vector2.zero, Vector2.zero, new Vector2(40f, 7f));
                    bar.anchorMin = bar.anchorMax = Vector2.zero;
                    bar.gameObject.AddComponent<Image>().color = TdUi.Ink;
                    var f = TdUi.Box(bar, "Fill", new Vector2(0f, 0.5f), new Vector2(1f, 0f), new Vector2(38f, 5f));
                    f.pivot = new Vector2(0f, 0.5f);
                    var fi = f.gameObject.AddComponent<Image>();
                    fi.color = new Color(0.86f, 0.24f, 0.16f);
                    _bars.Add((bar, fi));
                }
                var (rt, fill) = _bars[used++];
                rt.gameObject.SetActive(true);
                var w = o.Kind == TdOrc.Chief ? 80f : 40f;
                rt.sizeDelta = new Vector2(w, o.Kind == TdOrc.Chief ? 10f : 7f);
                rt.anchoredPosition = CanvasPoint(head);
                fill.rectTransform.sizeDelta = new Vector2((w - 2f) * Mathf.Clamp01(o.Hp / o.MaxHp), rt.sizeDelta.y - 2f);
            }
            for (var i = used; i < _bars.Count; i++) _bars[i].bar.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ taps on the board

        public void Tap(Vector2 screen)
        {
            if (_game.Over || _game.Paused) return;
            var cam = _game.Cam;
            TowerDefenseGame.Slot best = null;
            var bestD = float.MaxValue;
            var scale = _safe.GetComponentInParent<Canvas>().scaleFactor;
            foreach (var s in _game.Slots)
            {
                var p = cam.WorldToScreenPoint(s.Position + Vector3.up * 0.6f);
                var d = Vector2.Distance(screen, p) / scale;
                if (d < bestD) { bestD = d; best = s; }
            }
            if (best != null && bestD > 70f) best = null;
            if (!TutorialLets(best)) return;
            if (best == null || best == _open)
            {
                Close();
                return;
            }
            Open(best);
        }

        private void Close()
        {
            if (_popup != null) Destroy(_popup.gameObject);
            _popup = null;
            _open = null;
            _priced.Clear();
            _game.ShowRange(null);
        }

        private Vector2 CanvasPoint(Vector3 world)
        {
            var scale = _safe.GetComponentInParent<Canvas>().scaleFactor;
            var p = _game.Cam.WorldToScreenPoint(world);
            var corner = _safe.TransformPoint(_safe.rect.min);
            var origin = RectTransformUtility.WorldToScreenPoint(null, corner);
            return new Vector2((p.x - origin.x) / scale, (p.y - origin.y) / scale);
        }

        private void Open(TowerDefenseGame.Slot slot)
        {
            Close();
            _open = slot;
            var art = TdArt.Instance;
            var at = CanvasPoint(slot.Position + Vector3.up * 0.6f);
            _popup = TdUi.Box(_safe, "Popup", Vector2.zero, at, new Vector2(10f, 10f));
            if (!slot.Built)
            {
                // the wheel: archer left, cannon top, mage right, ballista bottom (as on the approved screen)
                var offsets = new[] { new Vector2(-120f, 0f), new Vector2(0f, 110f), new Vector2(120f, 0f), new Vector2(0f, -110f) };
                for (var i = 0; i < 4; i++)
                {
                    var kind = (TdTower)i;
                    var price = TdRules.Cost(kind, 1);
                    var b = TdUi.Round(_popup, new Vector2(0.5f, 0.5f), offsets[i], 92f, new Color(0.96f, 0.9f, 0.76f), () =>
                    {
                        if (!TutorialTowerOk(kind)) return;
                        if (_game.Build(slot, kind)) Close();
                    });
                    TdUi.Pic(b.transform, art != null ? art.Tower(kind) : null, new Vector2(0f, 6f), new Vector2(78f, 78f));
                    TdUi.Label(b.transform, L("#td_tower_" + TdRules.Id(kind)), 17, TdUi.Cream, new Vector2(0f, 58f), new Vector2(140f, 24f), TextAnchor.MiddleCenter, true, TdUi.Ink);
                    PriceTag(b.transform, price, new Vector2(0f, -50f), false);
                    _priced.Add((b, price));
                    Grey(b, !_game.CanAfford(price) || !TutorialTowerOk(kind));
                }
                return;
            }
            _game.ShowRange(slot);
            TdUi.Pill(_popup, new Vector2(0f, 150f), new Vector2(230f, 44f));
            TdUi.Label(_popup, $"{L("#td_tower_" + TdRules.Id(slot.Kind))} · {string.Format(L("#td_level"), slot.Level)}", 20, TdUi.Cream,
                new Vector2(0f, 150f), new Vector2(230f, 40f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            var maxed = slot.Level >= TdRules.MaxLevel;
            var up = TdUi.Round(_popup, new Vector2(0.5f, 0.5f), new Vector2(-100f, 10f), 88f, new Color(0.96f, 0.9f, 0.76f), () =>
            {
                if (_game.Upgrade(slot)) Open(slot);
            });
            TdUi.Pic(up.transform, art != null ? art.upgrade : null, new Vector2(0f, 4f), new Vector2(48f, 48f));
            TdUi.Label(up.transform, L("#td_upgrade"), 17, TdUi.Cream, new Vector2(0f, 58f), new Vector2(140f, 24f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            if (maxed)
            {
                up.interactable = false;
                TdUi.Pill(up.transform, new Vector2(0f, -50f), new Vector2(90f, 32f));
                TdUi.Label(up.transform, L("#td_max"), 17, TdUi.Cream, new Vector2(0f, -50f), new Vector2(90f, 28f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            }
            else
            {
                var price = TdRules.Cost(slot.Kind, slot.Level + 1);
                PriceTag(up.transform, price, new Vector2(0f, -50f), false);
                _priced.Add((up, price));
                Grey(up, !_game.CanAfford(price));
            }
            var sell = TdUi.Round(_popup, new Vector2(0.5f, 0.5f), new Vector2(100f, 10f), 88f, new Color(0.96f, 0.9f, 0.76f), () =>
            {
                if (_tutorialStep >= 4) return;   // the tutorial's upgrade step: only «Улучшить»
                _game.Sell(slot);
                Close();
            });
            TdUi.Pic(sell.transform, art != null ? art.trash : null, new Vector2(0f, 4f), new Vector2(46f, 46f));
            TdUi.Label(sell.transform, L("#td_sell"), 17, TdUi.Cream, new Vector2(0f, 58f), new Vector2(140f, 24f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            PriceTag(sell.transform, TdRules.SellPrice(slot.Kind, slot.Level), new Vector2(0f, -50f), true);
        }

        private void PriceTag(Transform parent, int price, Vector2 at, bool plus)
        {
            var art = TdArt.Instance;
            TdUi.Pill(parent, at, new Vector2(96f, 32f));
            TdUi.Pic(parent, art != null ? art.coin : null, at + new Vector2(-26f, 0f), new Vector2(24f, 24f));
            TdUi.Label(parent, (plus ? "+" : "") + price, 18, TdUi.Cream, at + new Vector2(12f, 0f), new Vector2(60f, 28f), TextAnchor.MiddleCenter, true, TdUi.Ink).name = "Price";
        }

        private static void Grey(Button b, bool grey)
        {
            if (b == null) return;
            b.GetComponent<Image>().color = grey ? new Color(0.62f, 0.58f, 0.5f) : new Color(0.96f, 0.9f, 0.76f);
            var price = b.transform.Find("Price");
            if (price != null) price.GetComponent<Text>().color = grey ? new Color(1f, 0.6f, 0.55f) : TdUi.Cream;
        }

        // ------------------------------------------------------------------ the chief

        private void OnChiefWave(int wave)
        {
            _banner.gameObject.SetActive(true);
            _bannerFor = 2.5f;
            StartCoroutine(Flash());
        }

        private System.Collections.IEnumerator Flash()
        {
            var red = TdUi.Fill(_safe, "RedFlash").gameObject.AddComponent<Image>();
            red.raycastTarget = false;
            red.transform.SetSiblingIndex(1);
            for (var t = 0f; t < 2f; t += Time.unscaledDeltaTime)
            {
                red.color = new Color(0.6f, 0f, 0f, 0.28f * (1f - t / 2f) * (0.6f + 0.4f * Mathf.Sin(t * 12f)));
                yield return null;
            }
            Destroy(red.gameObject);
        }

        private void OnChiefKilled(Vector3 at) => StartCoroutine(CrystalFly(CanvasPoint(at + Vector3.up * 2f)));

        /// <summary>The crystal pops out of the chief with «+1» and flies to the run's count.</summary>
        private System.Collections.IEnumerator CrystalFly(Vector2 from)
        {
            var art = TdArt.Instance;
            var gem = TdUi.Pic(_safe, art != null ? art.crystal : null, from, new Vector2(64f, 64f), Vector2.zero);
            var plus = TdUi.Label(gem.transform, "+" + TdRules.ChiefCrystals, 30, new Color(0.8f, 0.95f, 1f), new Vector2(54f, 4f), new Vector2(60f, 40f), TextAnchor.MiddleCenter, true, new Color(0.08f, 0.16f, 0.35f));
            for (var t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                gem.rectTransform.anchoredPosition = from + Vector2.up * (40f * Mathf.Sin(t / 0.8f * Mathf.PI * 0.5f));
                gem.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(t * 10f) * (1f - t / 0.8f));
                yield return null;
            }
            Destroy(plus.gameObject);
            var to = CanvasPointOf(_crystals.rectTransform);
            var start = gem.rectTransform.anchoredPosition;
            for (var t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                gem.rectTransform.anchoredPosition = Vector2.Lerp(start, to, t / 0.5f);
                gem.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, t / 0.5f);
                yield return null;
            }
            Destroy(gem.gameObject);
        }

        private Vector2 CanvasPointOf(RectTransform r)
        {
            var scale = _safe.GetComponentInParent<Canvas>().scaleFactor;
            var p = RectTransformUtility.WorldToScreenPoint(null, r.position);
            var origin = RectTransformUtility.WorldToScreenPoint(null, _safe.TransformPoint(_safe.rect.min));
            return new Vector2((p.x - origin.x) / scale, (p.y - origin.y) / scale);
        }

        // ------------------------------------------------------------------ defeat

        private void OnDefeated()
        {
            Close();
            if (_window != null) Destroy(_window);
            StartCoroutine(DefeatLater());
        }

        private System.Collections.IEnumerator DefeatLater()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            var previous = TdStats.PreviousRecord > 0 ? string.Format(L("#td_prev_record"), TdStats.PreviousRecord) : null;
            _window = MiniGameEndCard.Show(_safe, L("#td_defeat"), TdStats.LastWasRecord, string.Format(L("#td_wave"), Mathf.Max(1, _game.Wave)),
                previous, _game.RunCrystals, "td_double", _game.Double, _game.BackToMenu);
            HideHud(_window.transform);
        }
    }

    /// <summary>Keeps a chip's icon and number centred together on it as the number grows (the user, 2026-12-11).</summary>
    public class TdChipCentre : MonoBehaviour
    {
        private RectTransform _icon;
        private Text _label;
        private string _shown;

        public void Bind(RectTransform icon, Text label)
        {
            _icon = icon;
            _label = label;
            _label.rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        private void LateUpdate()
        {
            if (_label == null || _label.text == _shown) return;
            _shown = _label.text;
            const float gap = 6f;
            var iconW = _icon.sizeDelta.x;
            var total = iconW + gap + _label.preferredWidth;
            _icon.anchoredPosition = new Vector2(-total / 2f + iconW / 2f, _icon.anchoredPosition.y);
            _label.rectTransform.anchoredPosition = new Vector2(-total / 2f + iconW + gap, _label.rectTransform.anchoredPosition.y);
        }
    }

    /// <summary>The invisible field under the HUD: its taps go to the board.</summary>
    public class TdFieldTap : MonoBehaviour, IPointerClickHandler
    {
        public TdHud Hud;
        public void OnPointerClick(PointerEventData e)
        {
            if (Hud != null) Hud.Tap(e.position);
        }
    }
}
