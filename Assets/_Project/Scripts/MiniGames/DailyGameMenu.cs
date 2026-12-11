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

        // ---------------------------------------------------------------- the game of the day (the user, 2026-12-11, picker А)

        /// <summary>The mini-games in turn order; the banner plays today's one, they change at local midnight.</summary>
        private static readonly (string scene, string nameKey, string id)[] Games =
        {
            (SceneName, "#td_name", "td"),
            (Match3Game.SceneName, "#match_name", "m3"),
            (SeaRunGame.SceneName, "#searun_name", "sea"),
            (PairsGame.SceneName, "#pairs_name", "pairs"),
        };

        private static int TodayIndex
        {
            get
            {
#if !CB_RELEASE
                var forced = TestPick;
                if (forced >= 0 && forced < Games.Length) return forced;
#endif
                return DayIndex;
            }
        }

        private static int DayIndex => (int)(System.DateTime.Now.Date.Ticks / System.TimeSpan.TicksPerDay % Games.Length);

#if !CB_RELEASE
        // TEMPORARY test switch (the user, 2026-12-11): the modes screen's «ТЕСТ» button forces a game over the day's
        // rotation; -1 = by the day. Compiled out of a release (-release defines CB_RELEASE).
        private const string TestPickKey = "minigame.test_pick";
        public static int TestPick
        {
            get => PlayerPrefs.GetInt(TestPickKey, -1);
            set { PlayerPrefs.SetInt(TestPickKey, value); PlayerPrefs.Save(); }
        }

        /// <summary>The test switch's next state: by the day, then each game in turn.</summary>
        public static void CycleTestPick() => TestPick = TestPick + 1 >= Games.Length ? -1 : TestPick + 1;

        public static string TestPickLabel => TestPick < 0
            ? "ТЕСТ: по дню (" + Localization.Get(Games[DayIndex].nameKey) + ")"
            : "ТЕСТ: " + Localization.Get(Games[TestPick].nameKey);
#endif

        /// <summary>Today's game's name, for the banner's «Сегодня: …».</summary>
        public static string TodayName => Localization.Get(Games[TodayIndex].nameKey);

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
            var game = Games[TodayIndex];
            // a game's first run (its tutorial) costs no energy (the user, 2026-12-11)
            if (MiniTutorial.Done(game.id) && !TdEnergy.Spend())
            {
                OpenNoEnergy();
                return;
            }
            GameAnalytics.Log("minigame_start", "game", game.id);
            CloseWindow();
            LoadingScreen.Load(game.scene, true, TdRules.LoadingSeconds);
        }

        private void OpenNoEnergy()
        {
            // small (the user, 2026-12-11): the energy as «0/3» + a bright bolt, the timer, one green «Смотреть и играть»,
            // and an underlined «Подождать» under it instead of a close cross
            CloseWindow();
            var art = TdArt.Instance;
            var layer = Layer();
            var panel = TdUi.Window(layer, Localization.Get("#td_no_energy"), new Vector2(380f, 340f), out _);  // room under «Подождать» like the rate-us banner (the user, 2026-12-11)
            _window = layer.root.gameObject;
            // «0/3» ends left of the bolt (they overlapped)
            TdUi.Label(panel, $"0/{TdEnergy.Max}", 40, TdUi.Ink, new Vector2(-52f, 76f), new Vector2(120f, 50f), TextAnchor.MiddleRight, true);
            var bolt = TdUi.Pic(panel, art != null ? art.bolt : null, new Vector2(40f, 76f), new Vector2(56f, 56f));
            bolt.color = Color.white;
            var glow = bolt.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(1f, 0.85f, 0.2f, 0.9f);
            glow.effectDistance = new Vector2(2f, -2f);
            TdUi.Label(panel, Localization.Get("#td_next_energy"), 18, TdUi.Ink, new Vector2(0f, 30f), new Vector2(340f, 26f), TextAnchor.MiddleCenter, false);
            _noEnergyTimer = TdUi.Label(panel, "", 30, TdUi.Ink, new Vector2(0f, 0f), new Vector2(200f, 40f), TextAnchor.MiddleCenter, true);
            Button ad = null;
            // «Смотреть и играть» (the user, 2026-12-11, format Б): after the ad the run starts at once, no going back to the modes
            ad = TdUi.Green(panel, Localization.Get("#td_watch_and_play"), new Vector2(0f, -60f), new Vector2(320f, 70f), 24, () =>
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
            var label = ad.transform.Find("Label").GetComponent<Text>();
            label.rectTransform.anchoredPosition = new Vector2(20f, 3f);
            TdUi.Pic(ad.transform, art != null ? art.play : null, new Vector2(-126f, 3f), new Vector2(40f, 40f));
            ad.interactable = RewardedAds.IsReady;
            // «Подождать»: underlined text, closes the window
            var wait = TdUi.Label(panel, Localization.Get("#td_wait"), 20, new Color(0.47f, 0.31f, 0.16f), new Vector2(0f, -114f), new Vector2(200f, 30f), TextAnchor.MiddleCenter, true);
            wait.raycastTarget = true;
            var line = TdUi.Box(wait.transform, "Underline", new Vector2(0.5f, 0.5f), new Vector2(0f, -13f), new Vector2(Mathf.Max(60f, wait.preferredWidth), 2f));
            line.gameObject.AddComponent<Image>().color = wait.color;
            line.GetComponent<Image>().raycastTarget = false;
            wait.gameObject.AddComponent<Button>().onClick.AddListener(CloseWindow);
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
