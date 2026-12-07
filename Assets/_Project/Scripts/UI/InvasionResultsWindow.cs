using System.Globalization;
using CityBuilder.Core;
using CityBuilder.Invasion;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>
    /// «Награда дня!» / «Награда недели!»: the Invasion rating's results window (the user approved the first concept C
    /// of Tools/ui/invasion_results_concepts.py, 2026-11-28; card invasion-mode.md). In the main menu, at the first calm
    /// moment after a period with a prize is over (<see cref="InvasionPrizes.Pending"/>): the chest, a wax seal with the
    /// share («лучшие 5%») or the place («место 2»), «Ты 37-й из 2 140 защитников», the points, «+30» and ONE «Забрать».
    /// The day's first, then the week's. Built by SetupProject.BuildInvasionResultsWindow.
    /// </summary>
    public class InvasionResultsWindow : MonoBehaviour
    {
        private const float CalmSeconds = 1f;

        [SerializeField] private GameObject root;
        [SerializeField] private Text title;
        [SerializeField] private Text sealTop;
        [SerializeField] private Text sealBig;
        [SerializeField] private Text line1;
        [SerializeField] private Text line2;
        [SerializeField] private Text reward;

        public static bool IsOpen { get; private set; }

        private InvasionPrizes.Result _shown;
        private float _calm;

        private void Awake()
        {
            if (root != null) root.SetActive(false);
            IsOpen = false;
        }

        private void OnDestroy()
        {
            if (IsOpen) ModalGate.SetBlocked(false);
            IsOpen = false;
        }

        private void Update()
        {
            if (IsOpen || root == null) return;
            _calm = Calm() ? _calm + Time.unscaledDeltaTime : 0f;
            if (_calm < CalmSeconds) return;
            _calm = 0f;
            if (InvasionPrizes.Pending(out var result)) Show(result);
        }

        /// <summary>Nothing else up: no other window, no loading, no dialog.</summary>
        private static bool Calm() =>
            !LoadingScreen.Busy && !ModalGate.IsBlocked && !SimpleDialog.IsOpen && !RateUsWindow.IsOpen && !DailyBonusWindow.IsOpen;

        public void Show(InvasionPrizes.Result result)
        {
            _shown = result;
            var week = result.period == InvasionRecords.Period.Week;
            GameAnalytics.Log("inv_results_shown", ("week", week ? 1 : 0), ("rank", result.rank), ("prize", result.prize));
            Set(title, Localization.Get(week ? "#results_title_week" : "#results_title_day"));
            var pct = InvasionRating.TierPercent(result.period, result.rank, result.total);
            if (pct > 0f)
            {
                Set(sealTop, Localization.Get("#results_seal_best"));
                Set(sealBig, string.Format(Localization.Get("#results_seal_pct"), pct.ToString("0.#", CultureInfo.InvariantCulture)));
            }
            else
            {
                Set(sealTop, Localization.Get("#results_seal_place"));
                Set(sealBig, result.rank.ToString(CultureInfo.InvariantCulture));
            }
            Set(line1, result.total > 0
                ? string.Format(Localization.Get("#results_place_of"), result.rank, result.total.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' '))
                : string.Format(Localization.Get("#results_place"), result.rank));
            Set(line2, string.Format(Localization.Get(week ? "#results_points_week" : "#results_points_day"),
                result.score.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ')));
            Set(reward, string.Format(Localization.Get("#results_reward"), result.prize));
            root.SetActive(true);
            transform.SetAsLastSibling();
            if (!IsOpen && Application.isPlaying) ModalGate.SetBlocked(true);
            IsOpen = true;
        }

        /// <summary>«Забрать»: the crystals go to the wallet; the next period's results (if any) follow.</summary>
        public void Claim()
        {
            InvasionPrizes.Claim(_shown);
            GameAnalytics.Log("inv_prize_claimed", ("week", _shown.period == InvasionRecords.Period.Week ? 1 : 0), ("rank", _shown.rank), ("prize", _shown.prize));
            root.SetActive(false);
            if (IsOpen && Application.isPlaying) ModalGate.SetBlocked(false);
            IsOpen = false;
        }

        private static void Set(Text text, string value)
        {
            if (text != null) text.text = value;
        }
    }
}
