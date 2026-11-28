using System;
using CityBuilder.Core;
using CityBuilder.UI;
using Unity.Services.LevelPlay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        private static GameObject _window;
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
            Close();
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
        /// Puts the window up. <paramref name="fromSettings"/>: opened by the player (a cross closes it without a change);
        /// the first question has none -- one of the two answers is needed.
        /// </summary>
        public static Canvas Show(bool fromSettings)
        {
            Close();
            _window = new GameObject("AdConsent", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(_window);
            var canvas = _window.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = _window.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var dim = Child(_window.transform, "Dim", Vector2.zero, Vector2.zero);
            var dimRect = (RectTransform)dim.transform;
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dim.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            var card = Child(_window.transform, "Card", Vector2.zero, new Vector2(1160f, 700f));
            var cardImage = card.AddComponent<Image>();
            cardImage.sprite = Skin("panel");
            cardImage.type = Image.Type.Sliced;
            cardImage.color = UiTheme.Parchment;

            var title = MakeText(card.transform, "Title", "#consent_title", 44, UiTheme.Heavy, new Vector2(0f, 280f), new Vector2(1000f, 70f));
            title.color = UiTheme.Wood;
            var body = MakeText(card.transform, "Body", "#consent_body", 27, UiTheme.Regular, new Vector2(0f, 60f), new Vector2(1000f, 340f));
            body.alignment = TextAnchor.UpperLeft;

            var policy = MakeButton(card.transform, "Policy", "#settings_privacy", new Vector2(0f, -150f), new Vector2(520f, 64f), UiTheme.TabIdle, 24);
            policy.onClick.AddListener(() =>
            {
                var url = Localization.Get("#link_privacy");
                if (!string.IsNullOrEmpty(url) && url.StartsWith("http")) Application.OpenURL(url);
            });

            // the two answers, the same size and weight: neither is the «easy» one
            var chosen = Decided ? (Consent ? 1 : 0) : -1;
            var yes = MakeButton(card.transform, "Yes", "#consent_yes", new Vector2(-250f, -260f), new Vector2(440f, 92f), chosen == 1 ? UiTheme.Gold : UiTheme.Parchment, 32);
            yes.onClick.AddListener(() => Answer(true));
            var no = MakeButton(card.transform, "No", "#consent_no", new Vector2(250f, -260f), new Vector2(440f, 92f), chosen == 0 ? UiTheme.Gold : UiTheme.Parchment, 32);
            no.onClick.AddListener(() => Answer(false));

            if (fromSettings)
            {
                var cross = Child(card.transform, "Close", new Vector2(-24f, -24f), new Vector2(84f, 84f));
                var crossRect = (RectTransform)cross.transform;
                crossRect.anchorMin = crossRect.anchorMax = new Vector2(1f, 1f);
                var crossImage = cross.AddComponent<Image>();
                crossImage.sprite = Skin("round");
                crossImage.color = UiTheme.Danger;
                var crossButton = cross.AddComponent<UnityEngine.UI.Button>();
                crossButton.targetGraphic = crossImage;
                crossButton.onClick.AddListener(Close);
                var x = new GameObject("X", typeof(RectTransform), typeof(Text));
                x.transform.SetParent(cross.transform, false);
                ((RectTransform)x.transform).sizeDelta = new Vector2(84f, 84f);
                var xText = x.GetComponent<Text>();
                xText.font = UiTheme.Heavy;
                xText.fontSize = 44;
                xText.text = "×";
                xText.alignment = TextAnchor.MiddleCenter;
                xText.color = UiTheme.Parchment;
            }
            if (Application.isPlaying) ModalGate.SetBlocked(true);
            return canvas;
        }

        private static void Close()
        {
            if (_window == null) return;
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(_window);
                ModalGate.SetBlocked(false);
            }
            else UnityEngine.Object.DestroyImmediate(_window);
            _window = null;
        }

        private static Sprite Skin(string role) =>
            UnityEngine.Resources.Load<Sprite>($"MenuSkins/{HudSkin.Classic}/{role}");

        private static GameObject Child(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return go;
        }

        private static Text MakeText(Transform parent, string name, string key, int size, Font font, Vector2 at, Vector2 box)
        {
            var go = Child(parent, name, at, box);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = UiTheme.Ink;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = Localization.Get(key);
            return text;
        }

        private static UnityEngine.UI.Button MakeButton(Transform parent, string name, string key, Vector2 at, Vector2 size, Color colour, int fontSize)
        {
            var go = Child(parent, name, at, size);
            var image = go.AddComponent<Image>();
            image.sprite = Skin("button");
            image.type = Image.Type.Sliced;
            image.color = colour;
            var button = go.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var label = MakeText(go.transform, "Label", key, fontSize, UiTheme.Bold, Vector2.zero, size - new Vector2(24f, 12f));
            label.color = UiTheme.Ink;
            return button;
        }
    }
}
