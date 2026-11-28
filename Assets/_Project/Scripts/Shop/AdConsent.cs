using System;
using CityBuilder.Core;
using CityBuilder.UI;
using Unity.Services.LevelPlay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityBuilder.Shop
{
    /// <summary>
    /// The ad consent window (the user, 2026-11-28; card monetization.md). LevelPlay has no prompt of its own, so this is
    /// ours: a player in the EEA, the UK or Switzerland (the country list is the sheet's #consent_countries) is asked once,
    /// in the main menu, BEFORE ads start; «Согласен» = personalised ads, «Не согласен» = ads still shown, not personalised.
    /// Everyone can open it again from Settings → Помощь → «Настройки рекламы».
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
        private const string MenuScene = "MainMenu";

        private static bool _menuSeen;
        private static string _country;

        /// <summary>Raised once the player answered (the first time or later).</summary>
        public static event Action Answered;

        /// <summary>The player has answered on this phone.</summary>
        public static bool Decided => PlayerPrefs.HasKey(AnswerKey);

        /// <summary>The answer: personalised ads allowed.</summary>
        public static bool Consent => PlayerPrefs.GetInt(AnswerKey, 0) == 1;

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

        private static void Answer(bool consent)
        {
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
        /// Puts the window up (SimpleDialog). <paramref name="fromSettings"/>: opened by the player (a cross closes it
        /// without a change); the first question has none -- one of the two answers is needed. The two answers are the
        /// same size; the current one (if any) is gold.
        /// </summary>
        public static Canvas Show(bool fromSettings)
        {
            var chosen = Decided ? (Consent ? 1 : 0) : -1;
            return SimpleDialog.Show("#consent_title", "#consent_body",
                new[]
                {
                    new SimpleDialog.Choice("#consent_yes", chosen == 1, () => Answer(true)),
                    new SimpleDialog.Choice("#consent_no", chosen == 0, () => Answer(false)),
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
