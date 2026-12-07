using CityBuilder.Core;
using CityBuilder.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>
    /// Full-screen end-of-map panel, shown once GameOverManager reports the map won or lost --
    /// freezes gameplay via Time.timeScale (simpler and more complete than threading ModalGate
    /// through every new Combat script) and offers the only action available: back to the menu.
    /// One panel serves both outcomes, re-titled on the spot, since neither offers any choice
    /// beyond leaving.
    /// </summary>
    public class GameOverController : MonoBehaviour
    {
        private static readonly Color DefeatColor = UiTheme.Danger;
        private static readonly Color VictoryColor = UiTheme.Good;

        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text reasonLabel;
        // Shown only on a win: the user's free mode, keep playing the map after it is won.
        [SerializeField] private GameObject continueButton;
        // the tutorial's reward, shown as the crystal and its number (the user, 2026-11-06)
        [SerializeField] private Sprite crystalIcon;
        // the invasion's own defeat window (the user approved its concept 2026-11-17; built by BuildRunEndWindow)
        [SerializeField] private GameObject runEndRoot;
        [SerializeField] private Text runPoints;
        [SerializeField] private Text[] runRowValues = new Text[0];   // waves, the giant, the camps
        [SerializeField] private Text runToday;
        [SerializeField] private Image[] runSeals = new Image[0];
        [SerializeField] private Sprite sealOn;
        [SerializeField] private Sprite sealOff;
        // the same window for the SANDBOX's defeat (the user, 2026-11-19: «по аналогии с нашествием»): its words and row
        // pictures swapped, the seals and «Новый забег» hidden, «В главное меню» in the middle
        [SerializeField] private LocalizedText runTitle;
        [SerializeField] private LocalizedText runCaption;
        [SerializeField] private LocalizedText[] runRowLabels = new LocalizedText[0];
        [SerializeField] private Image[] runRowIcons = new Image[0];
        [SerializeField] private Sprite[] sandboxRowGlyphs = new Sprite[0];
        [SerializeField] private GameObject runNewRunButton;
        [SerializeField] private RectTransform runMenuButton;

        private void Start()
        {
            if (GameOverManager.Instance != null) GameOverManager.Instance.OnGameEnded += Show;
        }

        private void Show(bool victory)
        {
            if (Invasion.InvasionMode.IsActive)
            {
                ShowRunEnd();
                return;
            }
            if (!victory && Shop.OfferShop.Allowed && runEndRoot != null)
            {
                ShowSandboxEnd();
                return;
            }
            if (titleLabel != null)
            {
                titleLabel.text = Localization.Get(victory ? "#over_victory" : "#over_defeat");
                titleLabel.color = victory ? VictoryColor : DefeatColor;
            }
            if (reasonLabel != null)
            {
                var won = victory && GameOverManager.Instance != null && GameOverManager.Instance.WonByMainPortal
                    ? "#over_victory_reason_main"
                    : "#over_victory_reason";
                var lost = GameOverManager.Instance != null && GameOverManager.Instance.LostByEmptyTown ? "#over_defeat_reason_empty" : "#over_defeat_reason";
                reasonLabel.text = Localization.Get(victory ? won : lost);
            }
            if (continueButton != null) continueButton.SetActive(victory && !Tutorial.TutorialMode.IsActive);
            if (victory && Tutorial.TutorialMode.IsActive) ShowTutorialReward();

            if (panelRoot != null) panelRoot.SetActive(true);
            ModalGate.SetBlocked(true);
            HideTheRest();
            Time.timeScale = 0f;
        }

        /// <summary>
        /// The tutorial won (the user's playtest, 2026-11-06: the panel was dull): no sentence, the crystal and
        /// its number in the middle, the one button «В главное меню» centred under them.
        /// </summary>
        private void ShowTutorialReward()
        {
            if (reasonLabel == null) return;
            reasonLabel.text = BalanceConfig.Instance.TutorialRewardCrystals.ToString();
            reasonLabel.font = UiTheme.Heavy;
            reasonLabel.fontSize = 64;
            reasonLabel.alignment = TextAnchor.MiddleLeft;
            reasonLabel.color = UiTheme.Ink;
            var label = reasonLabel.rectTransform;
            var centre = label.anchoredPosition;
            const float icon = 96f;
            const float gap = 14f;
            // the pair measured and centred as one (the user, 2026-11-06: it sat off the middle); the
            // number LEFT, the crystal RIGHT (the user, 2026-11-11: the rule for the whole game)
            var textWidth = reasonLabel.preferredWidth;
            var left = centre.x - (icon + gap + textWidth) * 0.5f;
            label.sizeDelta = new Vector2(textWidth + 4f, label.sizeDelta.y);
            label.anchoredPosition = new Vector2(left + label.sizeDelta.x * 0.5f, centre.y);
            if (crystalIcon != null && label.parent.Find("TutorialCrystal") == null)
            {
                var go = new GameObject("TutorialCrystal", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(label.parent, false);
                var image = go.GetComponent<Image>();
                image.sprite = crystalIcon;
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = label.anchorMin;
                image.rectTransform.sizeDelta = new Vector2(icon, icon);
                image.rectTransform.anchoredPosition = new Vector2(left + textWidth + gap + icon * 0.5f, centre.y);
            }
            var menu = panelRoot != null ? panelRoot.transform.Find("Card/GameOverMenuButton") as RectTransform : null;
            if (menu != null) menu.anchoredPosition = new Vector2(0f, menu.anchoredPosition.y);
            // launched from the sandbox's banner: «Вернуться в мой город» instead of the menu (the user, 2026-11-17)
            if (menu != null && Tutorial.TutorialOffer.HasReturn)
            {
                var words = menu.GetComponentInChildren<LocalizedText>(true);
                if (words != null) words.SetKey("#tutorial_return");
            }
        }

        /// <summary>
        /// The end of an Invasion run (it only ends with the castle): the waves held, the run's
        /// points and what they come from, and where today's points stand now that it is written down.
        /// </summary>
        private void ShowRunEnd()
        {
            var score = Invasion.InvasionMode.Instance.Score;
            if (runEndRoot != null && score != null)
            {
                score.Finish();
                var perDay = BalanceConfig.Instance.InvasionRunsCountedPerDay;
                var days = Invasion.InvasionRecords.LoadDays();
                var now = System.DateTime.Now;
                var counted = Invasion.InvasionRecords.RunsCounted(days, now, perDay);
                if (runPoints != null) runPoints.text = score.Total.ToString();
                var values = new[] { score.WavesSurvived, score.BossPoints, score.CampPoints };
                for (var i = 0; i < runRowValues.Length && i < values.Length; i++)
                    if (runRowValues[i] != null) runRowValues[i].text = values[i].ToString();
                if (runToday != null)
                    runToday.text = Localization.Format("#over_inv_today_short", Invasion.InvasionRecords.DayPoints(days, now, perDay));
                for (var i = 0; i < runSeals.Length; i++)
                {
                    if (runSeals[i] == null) continue;
                    runSeals[i].gameObject.SetActive(i < perDay);
                    runSeals[i].sprite = i < counted ? sealOn : sealOff;
                }
                runEndRoot.SetActive(true);
                ModalGate.SetBlocked(true);
                HideTheRest();
                Time.timeScale = 0f;
                return;
            }
            if (titleLabel != null)
            {
                titleLabel.text = Localization.Get("#over_inv_defeat");
                titleLabel.color = DefeatColor;
            }
            if (reasonLabel != null && score != null)
            {
                score.Finish();
                var counted = BalanceConfig.Instance.InvasionRunsCountedPerDay;
                var days = Invasion.InvasionRecords.LoadDays();
                var today = System.DateTime.Now;
                reasonLabel.text = Localization.Format("#over_inv_waves", score.WavesSurvived) + "\n"
                    + Localization.Format("#over_inv_points", score.Total, score.WavePoints, score.BossPoints, score.CampPoints) + "\n"
                    + Localization.Format("#over_inv_today", Invasion.InvasionRecords.DayPoints(days, today, counted),
                        Invasion.InvasionRecords.RunsCounted(days, today, counted), counted);
            }
            if (continueButton != null) continueButton.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(true);
            ModalGate.SetBlocked(true);
            HideTheRest();
            Time.timeScale = 0f;
        }

        /// <summary>
        /// The end window stands alone (the user, 2026-11-19): the HUD round it goes -- the minimap and the event feed by it
        /// too, whose queued notices used to play out one after another over the defeat (EventFeedController drops them).
        /// </summary>
        private void HideTheRest() => HudHider.Instance?.Hide(this);

        /// <summary>
        /// The sandbox lost (the user, 2026-11-19): the run's window -- «Город пал», the days the town stood as the big
        /// number, its buildings, its most people and its strength, why it fell on the foot line; one button, the menu.
        /// </summary>
        private void ShowSandboxEnd()
        {
            var over = GameOverManager.Instance;
            if (runTitle != null) runTitle.SetKey("#over_sb_defeat");
            if (runCaption != null) runCaption.SetKey("#over_sb_days_caption");
            var keys = new[] { "#over_sb_row_buildings", "#over_sb_row_people", "#over_sb_row_power" };
            for (var i = 0; i < runRowLabels.Length && i < keys.Length; i++)
                if (runRowLabels[i] != null) runRowLabels[i].SetKey(keys[i]);
            for (var i = 0; i < runRowIcons.Length && i < sandboxRowGlyphs.Length; i++)
                if (runRowIcons[i] != null && sandboxRowGlyphs[i] != null) runRowIcons[i].sprite = sandboxRowGlyphs[i];

            var buildings = 0;
            foreach (var b in Buildings.BuildingInstance.All)
                if (b != null && !b.IsBot && b.CurrentHealth > 0) buildings++;
            var people = Citizens.CitizenManager.Instance != null ? Citizens.CitizenManager.Instance.TotalPopulation : 0;
            var values = new[] { buildings, Mathf.Max(people, over != null ? over.PeakPopulation : 0), Combat.PlayerProgression.Score() };
            for (var i = 0; i < runRowValues.Length && i < values.Length; i++)
                if (runRowValues[i] != null) runRowValues[i].text = values[i].ToString();
            if (runPoints != null) runPoints.text = (GameCalendar.Instance != null ? GameCalendar.Instance.CurrentDay : 1).ToString();
            if (runToday != null)
                runToday.text = Localization.Get(over != null && over.LostByEmptyTown ? "#over_defeat_reason_empty" : "#over_defeat_reason");
            foreach (var seal in runSeals) if (seal != null) seal.gameObject.SetActive(false);
            if (runNewRunButton != null) runNewRunButton.SetActive(false);
            if (runMenuButton != null) runMenuButton.anchoredPosition = new Vector2(0f, runMenuButton.anchoredPosition.y);
            runEndRoot.SetActive(true);
            ModalGate.SetBlocked(true);
            HideTheRest();
            Time.timeScale = 0f;
        }

        /// <summary>Closes the victory panel and lets the map run on as a sandbox.</summary>
        public void ContinuePlaying()
        {
            GameOverManager.Instance?.ContinueInFreeMode();
            if (panelRoot != null) panelRoot.SetActive(false);
            HudHider.Instance?.Show(this);
            ModalGate.SetBlocked(false);
            Time.timeScale = 1f;
        }

        /// <summary>«Новый забег»: the same theme's run again, straight from the defeat window (the user, 2026-11-17).</summary>
        public void NewRun()
        {
            GameAnalytics.Log("inv_new_run");
            Time.timeScale = 1f;
            GameSessionIntent.SaveNameToLoad = null;
            GameSessionIntent.NewGameMapId = Invasion.InvasionMode.RunMapId;
            GameSessionIntent.NewGameSeason = MapThemes.SeasonOf(GameSettings.InvasionTheme);
            GameSessionIntent.NewGameIsInvasion = true;
            LoadingScreen.IntoGame(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMenu()
        {
            // Must run before the scene unloads -- MainMenu would otherwise inherit a frozen
            // timescale and its own flythrough camera/UI would never animate.
            Time.timeScale = 1f;
            Tutorial.TutorialDirector.LeftToMenu();
            if (Invasion.InvasionMode.IsActive) GameAnalytics.Log("inv_end_to_menu");
            if (Tutorial.TutorialMode.IsActive && Tutorial.TutorialOffer.HasReturn)
            {
                Tutorial.TutorialOffer.GoBack();
                return;
            }
            LoadingScreen.OutToMenu(mainMenuSceneName);
        }
    }
}
