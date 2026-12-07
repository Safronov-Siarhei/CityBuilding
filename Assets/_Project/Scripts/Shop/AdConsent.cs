using System;
using CityBuilder.Core;
using CityBuilder.UI;
using Unity.Services.LevelPlay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityBuilder.Shop
{
    /// <summary>
    /// The consent window «Ваши данные» (the user, 2026-11-28; v2 2026-12-07 -- cards monetization.md, analytics.md).
    /// LevelPlay has no prompt of its own, so this is ours: a player in the EEA, the UK or Switzerland (the country list is
    /// the sheet's #consent_countries) is asked once, in the main menu, BEFORE ads and analytics start. Two switches, both
    /// OFF on the first ask (nothing pre-ticked): «Статистика игры» (Firebase Analytics) and «Персональная реклама»
    /// (Unity Ads; off = ads still shown, not personalised); «Сохранить выбор» / «Принять всё». Crash reports are always
    /// on (said in the text). Outside those countries no window: both allowed until the player switches them off.
    /// Everyone can open it again from Settings → Помощь → «Конфиденциальность».
    ///
    ///   - The answer is a phone key (settings.* never goes to the cloud): consent is this device's.
    ///   - Applied to LevelPlay before its Init (<see cref="RewardedAds"/> waits for the answer where one is needed) and
    ///     again on every change (later ad requests follow it): GDPR consent = the answer, CCPA «do not sell» = its opposite.
    ///   - The country: the SIM's, else the network's, else the phone's language region (Android); the editor uses the
    ///     PC's region, so it normally does not ask.
    /// </summary>
    public static class AdConsent
    {
        public const string AnswerKey = "settings.ads_consent";
        public const string StatsKey = "settings.stats_consent";
        private const string MenuScene = "MainMenu";

        private static bool _menuSeen;
        private static string _country;

        /// <summary>Raised once the player answered (the first time or later).</summary>
        public static event Action Answered;

        /// <summary>The player has answered on this phone.</summary>
        public static bool Decided => PlayerPrefs.HasKey(AnswerKey);

        /// <summary>The answer: personalised ads allowed.</summary>
        public static bool Consent => PlayerPrefs.GetInt(AnswerKey, 0) == 1;

        /// <summary>
        /// Game statistics (Firebase Analytics, and Crashlytics with it in GameAnalytics) may be collected: the player's
        /// answer, or -- not answered yet -- yes where the question is not due.
        /// </summary>
        public static bool StatsAllowed => Decided ? PlayerPrefs.GetInt(StatsKey, 0) == 1 : !Required;

        /// <summary>This phone's country needs the question before any ad.</summary>
        public static bool Required
        {
            get
            {
                var list = Localization.Get("#consent_countries");
                if (string.IsNullOrEmpty(list) || list.StartsWith("#")) return false;
                var country = Country();
                if (country.Length != 2) return false;
                foreach (var code in list.Split(','))
                    if (string.Equals(code.Trim(), country, StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }

        /// <summary>The answer handed to LevelPlay (before its Init, and after every change).</summary>
        public static void Apply()
        {
            if (!Decided) return;
            LevelPlayPrivacySettings.SetGDPRConsent(Consent);
            LevelPlayPrivacySettings.SetCCPA(!Consent);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SettingsPanelController.OpenAdSettings = () => Show(true);
            SceneManager.sceneLoaded += (scene, _) => { if (scene.name == MenuScene) AskOnce(); };
            if (SceneManager.GetActiveScene().name == MenuScene) AskOnce();
        }

        private static void AskOnce()
        {
            if (_menuSeen) return;
            _menuSeen = true;
            if (!Decided && Required) Show(false);
        }

        private static void Answer(bool stats, bool consent)
        {
            PlayerPrefs.SetInt(StatsKey, stats ? 1 : 0);
            PlayerPrefs.SetInt(AnswerKey, consent ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
            Answered?.Invoke();
        }

        private static string Country()
        {
            if (_country != null) return _country;
            _country = "";
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var phone = activity.Call<AndroidJavaObject>("getSystemService", "phone"))
                {
                    if (phone != null) _country = phone.Call<string>("getSimCountryIso") ?? "";
                    if (_country.Length != 2 && phone != null) _country = phone.Call<string>("getNetworkCountryIso") ?? "";
                }
                if (_country.Length != 2)
                    using (var locale = new AndroidJavaClass("java.util.Locale"))
                    using (var current = locale.CallStatic<AndroidJavaObject>("getDefault"))
                        _country = current.Call<string>("getCountry") ?? "";
#else
                _country = System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName;
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning("AdConsent: no country: " + e.Message);
            }
            _country = _country.Trim().ToUpperInvariant();
            Debug.Log("AdConsent: country " + _country);
            return _country;
        }

        // ---- the window ---------------------------------------------------------------------

        /// <summary>
        /// Puts the window up (SimpleDialog.ShowSwitches). <paramref name="fromSettings"/>: opened by the player (a cross
        /// closes it without a change; the switches show the current answer -- not answered: what applies now); the first
        /// question has no cross and both switches off.
        /// </summary>
        public static Canvas Show(bool fromSettings)
        {
            var stats = new SimpleDialog.Switch("#consent_stats", "#consent_stats_body", fromSettings && StatsAllowed);
            var ads = new SimpleDialog.Switch("#consent_ads", "#consent_ads_body",
                fromSettings && (Decided ? Consent : !Required));
            return SimpleDialog.ShowSwitches("#consent_title", "#consent_body", new[] { stats, ads }, "#consent_crash",
                new[]
                {
                    new SimpleDialog.Choice("#consent_save", false, () => Answer(stats.On, ads.On)),
                    new SimpleDialog.Choice("#consent_all", true, () => Answer(true, true)),
                },
                new SimpleDialog.Choice("#settings_privacy", false, () =>
                {
                    var url = Localization.Get("#link_privacy");
                    if (!string.IsNullOrEmpty(url) && url.StartsWith("http")) Application.OpenURL(url);
                }),
                fromSettings ? () => { } : (Action)null);
        }
    }
}
