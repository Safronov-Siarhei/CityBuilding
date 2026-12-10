using CityBuilder.Core;
using CityBuilder.Shop;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The daily mini-game in the main menu (approved concept screens TD_C/TD_D/TD_G, 2026-12-10): the «Игра дня» button
    /// at the left under the settings with the energy under it (a red dot when it is full), the window before a run
    /// (the rules, the record, «Играть» for td_run_cost energy) and the «Нет энергии» window (the timer, +td_energy_ad
    /// for an ad). Only the tower defence exists so far (the user, 2026-12-10: the other six are not made for now), so
    /// the week strip of the concept is left out until there is a week of games.
    /// </summary>
    public class DailyGameMenu : MonoBehaviour
    {
        public const string SceneName = "TowerDefense";

        private Text _energy;
        private Image _dot;
        private Transform _screen;
        private GameObject _window;
        private Text _windowEnergy, _noEnergyTimer;

        /// <summary>The button on the menu's main screen (MainMenuController.Start).</summary>
        public static DailyGameMenu Create(Transform screen)
        {
            var art = TdArt.Instance;
            // the menu's canvas is 1920x1080 (the mini-game's pieces are drawn for 720 tall): a holder scaled 1.5
            var holder = TdUi.Box(screen, "DailyGameHolder", new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(200f, 280f));
            holder.pivot = new Vector2(0f, 1f);
            holder.anchoredPosition = new Vector2(36f, -36f);
            holder.localScale = Vector3.one * 1.5f;
            var tl = new Vector2(0.5f, 1f);
            var root = TdUi.Box(holder, "DailyGame", tl, new Vector2(0f, -105f), new Vector2(180f, 210f));
            screen = holder;
            var img = root.gameObject.AddComponent<Image>();
            img.sprite = art != null ? art.card : null;
            if (img.sprite == null) img.color = new Color(0.96f, 0.86f, 0.6f);
            var b = root.gameObject.AddComponent<Button>();
            var menu = root.gameObject.AddComponent<DailyGameMenu>();
            menu._screen = screen;
            _live = menu;
            b.onClick.AddListener(() =>
            {
                MainMenuController.LogTap("daily_game");
                menu.OpenStart();
            });
            TdUi.Label(root, Localization.Get("#td_daily_title"), 22, TdUi.Cream, new Vector2(0f, 80f), new Vector2(180f, 30f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            TdUi.Pic(root, art != null ? art.Tower(TdTower.Mage) : null, new Vector2(0f, 8f), new Vector2(104f, 104f));
            TdUi.Label(root, Localization.Get("#td_name"), 15, TdUi.Cream, new Vector2(0f, -62f), new Vector2(176f, 24f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            TdUi.Pic(root, art != null ? art.crystal : null, new Vector2(-14f, -88f), new Vector2(28f, 28f));
            TdUi.Label(root, "+?", 18, TdUi.Cream, new Vector2(16f, -88f), new Vector2(40f, 26f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            // the energy under the card
            TdUi.Pill(screen, new Vector2(0f, -240f), new Vector2(170f, 44f), tl);
            TdUi.Pic(screen, art != null ? art.bolt : null, new Vector2(-60f, -240f), new Vector2(34f, 34f), tl);
            menu._energy = TdUi.Label(screen, "", 22, TdUi.Cream, new Vector2(10f, -240f), new Vector2(120f, 34f), TextAnchor.MiddleCenter, true, TdUi.Ink, tl);
            var dot = TdUi.Box(root, "Dot", new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(30f, 30f));
            menu._dot = dot.gameObject.AddComponent<Image>();
            menu._dot.sprite = MiniGamesSprites.Circle;
            menu._dot.color = new Color(0.86f, 0.16f, 0.12f);
            TdUi.Label(dot, "!", 20, Color.white, Vector2.zero, new Vector2(30f, 30f), TextAnchor.MiddleCenter, true);
            return menu;
        }

        private void Update()
        {
            var e = TdEnergy.Current;
            var full = e >= TdEnergy.Max;
            if (_energy != null) _energy.text = $"{e}/{TdEnergy.Max}";
            if (_dot != null) _dot.gameObject.SetActive(full);
            if (_windowEnergy != null)
                _windowEnergy.text = full ? $"{e}/{TdEnergy.Max}  {Localization.Get("#td_energy_full")}"
                    : $"{e}/{TdEnergy.Max}  {string.Format(Localization.Get("#td_energy_next"), TdEnergy.Clock(TdEnergy.SecondsToNext))}";
            if (_noEnergyTimer != null) _noEnergyTimer.text = TdEnergy.Clock(TdEnergy.SecondsToNext);
        }

        private void CloseWindow()
        {
            if (_window != null) Destroy(_window);
            _window = null;
            _windowEnergy = _noEnergyTimer = null;
        }

        private Transform Layer()
        {
            // the windows go on a canvas of their own above the menu
            var safe = TdUi.Canvas(null, "DailyGameWindow", 50);
            return safe;
        }

        private void OpenStart()
        {
            CloseWindow();
            var art = TdArt.Instance;
            var layer = Layer();
            var panel = TdUi.Window(layer, Localization.Get("#td_name"), new Vector2(720f, 540f), out var dim);
            _window = layer.root.gameObject;
            TdUi.Close(panel, CloseWindow);
            var rules = new[] { "#td_rules_1", "#td_rules_2", "#td_rules_3" };
            for (var i = 0; i < rules.Length; i++)
            {
                var text = string.Format(Localization.Get(rules[i]), TdRules.ChiefEvery);
                TdUi.Label(panel, "•  " + text, 21, TdUi.Ink, new Vector2(0f, 150f - i * 44f), new Vector2(640f, 34f), TextAnchor.MiddleLeft, true);
            }
            TdUi.Pic(panel, art != null ? art.trophy : null, new Vector2(-250f, 0f), new Vector2(44f, 44f));
            TdUi.Label(panel, string.Format(Localization.Get("#td_record"), TdStats.Record), 24, TdUi.Ink, new Vector2(-120f, 0f), new Vector2(220f, 36f), TextAnchor.MiddleLeft, true);
            TdUi.Pic(panel, art != null ? art.crystal : null, new Vector2(110f, 0f), new Vector2(44f, 44f));
            TdUi.Label(panel, string.Format(Localization.Get("#td_total"), TdStats.Total), 24, TdUi.Ink, new Vector2(220f, 0f), new Vector2(200f, 36f), TextAnchor.MiddleLeft, true);
            var play = TdUi.Green(panel, Localization.Get("#td_play"), new Vector2(0f, -110f), new Vector2(420f, 96f), 38, Play);
            play.transform.Find("Label").GetComponent<RectTransform>().anchoredPosition = new Vector2(-30f, 3f);
            TdUi.Pic(play.transform, art != null ? art.bolt : null, new Vector2(110f, 3f), new Vector2(46f, 46f));
            TdUi.Label(play.transform, TdEnergy.RunCost.ToString(), 34, Color.white, new Vector2(146f, 3f), new Vector2(40f, 40f), TextAnchor.MiddleCenter, true, TdUi.GreenInk);
            TdUi.Pill(panel, new Vector2(0f, -205f), new Vector2(380f, 48f));
            TdUi.Pic(panel, art != null ? art.bolt : null, new Vector2(-160f, -205f), new Vector2(36f, 36f));
            _windowEnergy = TdUi.Label(panel, "", 21, TdUi.Cream, new Vector2(15f, -205f), new Vector2(330f, 40f), TextAnchor.MiddleCenter, true, TdUi.Ink);
        }

        private static DailyGameMenu _live;

        /// <summary>
        /// The modes screen's «Мини-игры» banner, «Играть» (the user, 2026-12-10: straight to the loading screen and the game,
        /// no windows between): the run's energy, then the loading screen; without energy the «Нет энергии» window.
        /// </summary>
        public static void PlayFromModes()
        {
            if (_live != null) _live.Play();
            else if (TdEnergy.Spend()) LoadingScreen.Load(SceneName, true, TdRules.LoadingSeconds);
        }

        private void Play()
        {
            if (!TdEnergy.Spend())
            {
                OpenNoEnergy();
                return;
            }
            GameAnalytics.Log("minigame_start", "game", "td");
            CloseWindow();
            LoadingScreen.Load(SceneName, true, TdRules.LoadingSeconds);
        }

        private void OpenNoEnergy()
        {
            CloseWindow();
            var art = TdArt.Instance;
            var layer = Layer();
            var panel = TdUi.Window(layer, Localization.Get("#td_no_energy"), new Vector2(560f, 480f), out _);
            _window = layer.root.gameObject;
            TdUi.Close(panel, CloseWindow);
            var bolt = TdUi.Pic(panel, art != null ? art.bolt : null, new Vector2(0f, 105f), new Vector2(120f, 120f));
            bolt.color = new Color(0.75f, 0.72f, 0.66f);
            TdUi.Label(panel, $"0/{TdEnergy.Max}", 34, TdUi.Cream, new Vector2(0f, 105f), new Vector2(160f, 50f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            TdUi.Label(panel, Localization.Get("#td_next_energy"), 24, TdUi.Ink, new Vector2(0f, 10f), new Vector2(500f, 34f), TextAnchor.MiddleCenter, true);
            _noEnergyTimer = TdUi.Label(panel, "", 42, TdUi.Ink, new Vector2(0f, -36f), new Vector2(300f, 50f), TextAnchor.MiddleCenter, true);
            Button ad = null;
            ad = TdUi.Green(panel, string.Format(Localization.Get("#td_ad_energy"), TdEnergy.AdGift), new Vector2(0f, -135f), new Vector2(420f, 90f), 30, () =>
            {
                ad.interactable = false;
                var shown = RewardedAds.Show("td_energy", ok =>
                {
                    if (ok)
                    {
                        TdEnergy.Give(TdEnergy.AdGift);
                        OpenStart();
                    }
                    else if (ad != null) ad.interactable = true;
                });
                if (!shown) ad.interactable = true;
            });
            TdUi.Pic(ad.transform, art != null ? art.play : null, new Vector2(-165f, 3f), new Vector2(46f, 46f));
            ad.interactable = RewardedAds.IsReady;
        }

        private void OnDestroy() => CloseWindow();
    }

    /// <summary>A plain white circle sprite made once in code (the red dot).</summary>
    public static class MiniGamesSprites
    {
        private static Sprite _circle;
        public static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - d)));
                }
                tex.Apply();
                return _circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            }
        }
    }
}
