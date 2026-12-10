using CityBuilder.Core;
using CityBuilder.Saving;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>The ways to play. The campaign is shelved (the user, 2026-10-24) and has no screen.</summary>
    public enum GameMode
    {
        Campaign = 0,
        Sandbox = 1,
        Invasion = 2,
    }

    /// <summary>
    /// The main menu after the user's sketches (2026-10-25), screen by screen:
    ///
    ///   main     a live scene behind; «Продолжить» (to the modes), «Магазин» (MenuShopWindow), the
    ///            settings at the top, Discord and YouTube below;
    ///   modes    «Песочница» and «Нашествие», each with a «!» that says what the mode is; back and
    ///            settings in the top corners, Discord and YouTube in the bottom ones;
    ///   sandbox  the maps in the theme picked, the saves (only here now), «Начать»;
    ///   invasion the hub: the theme's picture, the points, the best runs, «Забег».
    ///
    /// A «!» badge on the shop, Discord and YouTube stays until the player first opens each.
    /// Back (the button, Android's back key, Escape) walks the screens backwards; on the main screen
    /// it asks whether to quit -- there is no quit button (iOS forbids one).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private enum Screen { Main, Modes, Sandbox, Invasion }

        [SerializeField] private string gameplaySceneName = "CityBuilder";

        [Header("Screens")]
        [SerializeField] private CanvasGroup mainScreen;
        [SerializeField] private CanvasGroup modesScreen;
        [SerializeField] private CanvasGroup sandboxScreen;
        [SerializeField] private CanvasGroup invasionScreen;
        [SerializeField] private InvasionHubController invasionHub;

        [Header("Dialogs")]
        [SerializeField] private GameObject exitDialog;
        [SerializeField] private GameObject infoDialog;
        [SerializeField] private Text infoTitle;
        [SerializeField] private Text infoText;
        [SerializeField] private GameObject savesDialog;
        [SerializeField] private InvasionSignInBanner invasionSignIn;
        [Tooltip("The number on the tutorial's crystal tag: its reward (economy tutorial_reward_crystals).")]
        [SerializeField] private Text tutorialReward;
        [SerializeField] private SettingsPanelController settingsPanel;

        [Header("Sandbox")]
        [SerializeField] private SandboxScreenController sandbox;
        [SerializeField] private LoadGamePanelController loadGamePanel;

        [Header("Badges: shown until the place is first opened")]
        [SerializeField] private GameObject[] shopBadges = new GameObject[0];
        [SerializeField] private GameObject[] discordBadges = new GameObject[0];
        [SerializeField] private GameObject[] youTubeBadges = new GameObject[0];

        private const float Ease = 11f;
        private const string SeenKey = "menu.seen.";
        private const string Shop = "shop", Discord = "discord", YouTube = "youtube";

        private Screen _screen = Screen.Main;

        private static MainMenuController _live;

        /// <summary>
        /// A menu button pressed, for the analytics: «<screen>_<button>» (main_shop, modes_back...; the user's stage 1,
        /// one event per button, card analytics.md). Outside the menu: nothing.
        /// </summary>
        public static void LogTap(string button)
        {
            if (_live == null) return;
            GameAnalytics.Log(_live._screen.ToString().ToLowerInvariant() + "_" + button);
        }

        private void OnDestroy()
        {
            if (_live == this) _live = null;
        }

        /// <summary>The mode whose screen is up, if any.</summary>
        public GameMode? ChosenMode => _screen == Screen.Sandbox ? GameMode.Sandbox : _screen == Screen.Invasion ? GameMode.Invasion : (GameMode?)null;

        /// <summary>Open on the choice of mode next time the menu loads (the campaign map's Back, the user, 2026-11-12).</summary>
        public static bool OpenOnModes;

        private void Start()
        {
            _live = this;
            // out of the world: the running world's settings are the defaults again (the piggy's line, the gates)
            WorldSettings.Current = new WorldSettings();
            // back in the menu: a tutorial launched from a sandbox banner no longer leads back (the town is in the saves)
            Tutorial.TutorialOffer.ForgetReturn();
            if (OpenOnModes)
            {
                OpenOnModes = false;
                _screen = Screen.Modes;
            }
            if (tutorialReward != null) tutorialReward.text = "+" + BalanceConfig.Instance.TutorialRewardCrystals;
            // the piggy bank: top right of the main screen, under the settings on the modes screen
            if (mainScreen != null) PiggyButton.Create(mainScreen.transform, new Vector2(1f, 1f), new Vector2(-20f, -20f));
            if (modesScreen != null) PiggyButton.Create(modesScreen.transform, new Vector2(1f, 1f), new Vector2(0f, -180f));
            // the daily mini-game: top left of the main screen (the user, 2026-12-10; card daily-minigames.md)
            if (mainScreen != null) MiniGames.DailyGameMenu.Create(mainScreen.transform);
            RefreshBadges();
            Snap();
            PiggyWindow.OfferInMenu();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Back();
            Animate(1f - Mathf.Exp(-Ease * Time.unscaledDeltaTime));
        }

        // ------------------------------------------------------------ navigation

        /// <summary>«Продолжить»: to the choice of mode.</summary>
        public void OpenModes()
        {
            if (_screen == Screen.Main) LogTap("continue");
            _screen = Screen.Modes;
        }

        public void ChooseMode(int mode)
        {
            if ((GameMode)mode == GameMode.Sandbox)
            {
                // a new player's first visit: no map table, straight into the start map (SandboxHistory)
                if (sandbox != null && !SandboxHistory.PlayedBefore) { sandbox.StartFirstGame(); return; }
                _screen = Screen.Sandbox;
                if (sandbox != null) sandbox.Open();
            }
            else if ((GameMode)mode == GameMode.Invasion)
            {
                // not signed in to Google Play: the rating and its prizes need the account -- the «Доска славы» banner
                // first (the user, 2026-11-28): «Войти» -> sign-in -> the hall; «Позже» -> back to the choice of mode
                if (CloudSave.Available && !CloudSave.Authenticated && invasionSignIn != null)
                {
                    invasionSignIn.Show(() => { if (this != null) EnterInvasion(); });
                    return;
                }
                EnterInvasion();
            }
        }

        /// <summary>
        /// Into the Invasion: a new player's first visit (InvasionHistory, the user 2026-11-29: like the sandbox's) goes
        /// straight into a run on the current theme; a player who played before gets the hall.
        /// </summary>
        private void EnterInvasion()
        {
            if (!InvasionHistory.PlayedBefore)
            {
                GameAnalytics.Log("inv_first_visit");   // straight into a run, no hall
                StartInvasion();
                return;
            }
            _screen = Screen.Invasion;
        }

        public void ShowMain() => _screen = Screen.Main;

        /// <summary>One step back: a dialog, then the settings, then the screens; on the main screen, the question whether to quit.</summary>
        public void Back()
        {
            if (PiggyWindow.IsOpen) { PiggyWindow.BackCurrent(); return; }
            if (MenuShopWindow.IsOpen) { MenuShopWindow.BackCurrent(); return; }
            if (invasionSignIn != null && invasionSignIn.IsOpen) { invasionSignIn.Later(); return; }
            foreach (var dialog in new[] { savesDialog, infoDialog, exitDialog })
            {
                if (dialog != null && dialog.activeSelf) { dialog.SetActive(false); return; }
            }
            if (settingsPanel != null && settingsPanel.gameObject.activeSelf) { settingsPanel.ClosePanel(); return; }

            if (_screen != Screen.Main) LogTap("back");
            switch (_screen)
            {
                case Screen.Sandbox:
                case Screen.Invasion: OpenModes(); break;
                case Screen.Modes: ShowMain(); break;
                default: if (exitDialog != null) exitDialog.SetActive(true); break;
            }
        }

        /// <summary>The way straight to a new sandbox game -- the sandbox's screen.</summary>
        public void StartNewGame()
        {
            ChooseMode((int)GameMode.Sandbox);
            Snap();
        }

        /// <summary>«Обучение»: the tutorial's own map, summer, never saved (see CityBuilder.Tutorial.TutorialMode).</summary>
        public void StartTutorial()
        {
            GameSessionIntent.SaveNameToLoad = null;
            GameSessionIntent.NewGameMapId = Maps.Archipelago.ArchipelagoMapId.TutorialId;
            GameSessionIntent.NewGameSeason = MapSeason.Summer;
            GameSessionIntent.NewGameIsInvasion = false;
            LoadingScreen.IntoGame(gameplaySceneName);
        }

        /// <summary>«Забег»: a new Invasion run on the theme's map, in the theme's season (see CityBuilder.Invasion.InvasionMode).</summary>
        public void StartInvasion()
        {
            if (_screen == Screen.Invasion) LogTap("fight");
            GameSessionIntent.SaveNameToLoad = null;
            GameSessionIntent.NewGameMapId = Invasion.InvasionMode.RunMapId;
            GameSessionIntent.NewGameSeason = MapThemes.SeasonOf(GameSettings.InvasionTheme);
            GameSessionIntent.NewGameIsInvasion = true;
            InvasionHistory.MarkPlayed();
            LoadingScreen.IntoGame(gameplaySceneName);
        }

        /// <summary>«Магазин»: the shop for real money over the blurred scene (the user, 2026-11-15).</summary>
        public void OpenShop()
        {
            LogTap("shop");
            MarkSeen(Shop);
            MenuShopWindow.ShowShop(StartNewGame);
        }
        public void CloseExitDialog() { if (exitDialog != null) exitDialog.SetActive(false); }

        /// <summary>The studio's Discord server (the user, 2026-10-25); the link is the sheet's #link_discord.</summary>
        public void OpenDiscord() => OpenLink(Discord, "#link_discord");

        /// <summary>The studio's YouTube channel; the link is the sheet's #link_youtube.</summary>
        public void OpenYouTube() => OpenLink(YouTube, "#link_youtube");

        private void OpenLink(string place, string key)
        {
            LogTap(place);
            MarkSeen(place);
            var url = Localization.Get(key);
            if (!string.IsNullOrEmpty(url) && url.StartsWith("http")) Application.OpenURL(url);
        }

        /// <summary>The «!» by a mode: a few words about it.</summary>
        public void ShowInfo(int mode)
        {
            if (infoDialog == null) return;
            LogTap("info");
            var id = (GameMode)mode == GameMode.Invasion ? "invasion" : "sandbox";
            if (infoTitle != null) infoTitle.text = Localization.Get($"#mode_{id}");
            if (infoText != null) infoText.text = Localization.Get($"#mode_info_{id}");
            infoDialog.SetActive(true);
        }

        public void CloseInfo() { if (infoDialog != null) infoDialog.SetActive(false); }

        /// <summary>The sandbox's saves: the only way back into a sandbox game (the user, 2026-10-25).</summary>
        public void OpenSaves()
        {
            if (savesDialog == null) return;
            LogTap("saves");
            savesDialog.SetActive(true);
            if (loadGamePanel != null) loadGamePanel.OpenPanel();
        }

        public void CloseSaves() { if (savesDialog != null) savesDialog.SetActive(false); }

        public void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        // ------------------------------------------------------------ badges

        private static bool Seen(string place) => PlayerPrefs.GetInt(SeenKey + place, 0) == 1;

        private void MarkSeen(string place)
        {
            if (!Seen(place))
            {
                CityBuilder.Core.Prefs.SetInt(SeenKey + place, 1);
                PlayerPrefs.Save();
            }
            RefreshBadges();
        }

        private void RefreshBadges()
        {
            Show(shopBadges, !Seen(Shop));
            Show(discordBadges, !Seen(Discord));
            Show(youTubeBadges, !Seen(YouTube));
        }

        private static void Show(GameObject[] badges, bool shown)
        {
            if (badges == null) return;
            foreach (var badge in badges) if (badge != null) badge.SetActive(shown);
        }

        // ------------------------------------------------------------ motion

        private void Snap() => Animate(1f);

        /// <summary>
        /// A window over the screen -- the offers, a mode's «!», the saves -- puts the screen behind
        /// it away (the user, 2026-10-28: the menu showed round the offers, and two «Песочница»
        /// plates stood one over the other under a mode's info); it comes back when the window closes.
        /// </summary>
        private bool Covered => (infoDialog != null && infoDialog.activeSelf)
                                || (savesDialog != null && savesDialog.activeSelf);

        private void Animate(float k)
        {
            var covered = Covered;
            Fade(mainScreen, _screen == Screen.Main && !covered, k);
            Fade(modesScreen, _screen == Screen.Modes && !covered, k);
            Fade(sandboxScreen, _screen == Screen.Sandbox && !covered, k);
            // the Invasion's 3D hall stays behind a window; what stands in front of it hides
            Fade(invasionScreen, _screen == Screen.Invasion, k);
            if (invasionHub != null) invasionHub.SetMenuCovered(covered);
        }

        private static void Fade(CanvasGroup group, bool shown, float k)
        {
            if (group == null) return;
            group.alpha = Mathf.Lerp(group.alpha, shown ? 1f : 0f, k);
            group.blocksRaycasts = shown;
            group.interactable = shown;
        }
    }
}
