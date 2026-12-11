using CityBuilder.Core;
using CityBuilder.Shop;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The mini-games' way in from the menu: the modes screen's «Мини-игры» banner calls PlayFromModes -- the energy, then
    /// the loading screen and the game; without energy the «Нет энергии» window (the timer, +td_energy_ad for an ad).
    /// The main screen's «Игра дня» card and the rules window before a run were removed (the user, 2026-12-10).
    /// Only the tower defence exists so far.
    /// </summary>
    public class DailyGameMenu : MonoBehaviour
    {
        public const string SceneName = "TowerDefense";

        private GameObject _window;
        private Text _noEnergyTimer;

        private void Update()
        {
            if (_noEnergyTimer != null) _noEnergyTimer.text = TdEnergy.Clock(TdEnergy.SecondsToNext);
        }

        private void CloseWindow()
        {
            if (_window != null) Destroy(_window);
            _window = null;
            _noEnergyTimer = null;
        }

        private Transform Layer()
        {
            // the windows go on a canvas of their own above the menu
            var safe = TdUi.Canvas(null, "DailyGameWindow", 50);
            return safe;
        }

        private static DailyGameMenu _live;

        /// <summary>
        /// The modes screen's «Мини-игры» banner, «Играть» (the user, 2026-12-10: straight to the loading screen and the game,
        /// no windows between): the run's energy, then the loading screen; without energy the «Нет энергии» window.
        /// </summary>
        public static void PlayFromModes()
        {
            if (_live == null) _live = new GameObject("MiniGamesMenu").AddComponent<DailyGameMenu>();
            _live.Play();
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
            // «Смотреть и играть» (the user, 2026-12-11, format Б): after the ad the run starts at once, no going back to the modes
            ad = TdUi.Green(panel, Localization.Get("#td_watch_and_play"), new Vector2(0f, -135f), new Vector2(420f, 90f), 30, () =>
            {
                ad.interactable = false;
                var shown = RewardedAds.Show("td_energy", ok =>
                {
                    if (ok)
                    {
                        TdEnergy.Give(TdEnergy.AdGift);
                        Play();  // spends the energy just given and goes straight to the loading screen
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
