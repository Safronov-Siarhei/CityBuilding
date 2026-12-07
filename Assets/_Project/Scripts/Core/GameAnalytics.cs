using System.Collections.Generic;
using UnityEngine;

namespace CityBuilder.Core
{
    /// <summary>
    /// The game's analytics (Firebase Analytics + Crashlytics; card Design/features/analytics.md). Every event goes
    /// through here: `GameAnalytics.Log("main_shop")`, `GameAnalytics.Log("mode_card_view", "mode", "invasion")`.
    ///
    /// Only on an Android phone: in the Editor and on Windows the call does nothing (the packages carry no desktop
    /// library, the user's pick 2026-12-06). Events before Firebase is ready wait in a short queue.
    /// Nothing is collected until allowed: AdConsent.StatsAllowed -- where the consent question is due (AdConsent.Required),
    /// only once «Статистика игры» is switched on; elsewhere from the start until the player switches it off. The build starts with collection OFF (FirebaseSetup's manifest flags).
    /// </summary>
    public static class GameAnalytics
    {
        private struct Pending { public string Name; public string Key; public string Text; public long Number; public bool IsNumber; public string Key2; public long Number2; public (string key, long value)[] Numbers; }

        private const int QueueLimit = 64;
        private static readonly List<Pending> Queue = new List<Pending>();
        private static bool _ready;
        private static bool _failed;

        /// <summary>Firebase is up on this device (Android, dependencies fine).</summary>
        public static bool Ready => _ready;

        private static bool Device => !Application.isEditor && Application.platform == RuntimePlatform.Android;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!Device) return;
            Shop.AdConsent.Answered += ApplyConsent;
            FirebaseBridge.Start(ok =>
            {
                _ready = ok;
                _failed = !ok;
                if (!ok) { Queue.Clear(); return; }
                ApplyConsent();
                // the user properties (stage 1): every event is counted under the language and the phone's class
                SetProperty("lang", Localization.Language);
                SetProperty("gfx_tier", GraphicsQuality.Detect().ToString().ToLowerInvariant());
                Localization.OnLanguageChanged += () => SetProperty("lang", Localization.Language);
                foreach (var e in Queue) Send(e);
                Queue.Clear();
            });
        }

        /// <summary>Collection on or off by the consent (called at start and whenever the answer changes).</summary>
        public static void ApplyConsent()
        {
            if (!_ready) return;
            FirebaseBridge.Collect(Shop.AdConsent.StatsAllowed);
        }

        public static void Log(string name) => Add(new Pending { Name = name });

        public static void Log(string name, string key, string value) => Add(new Pending { Name = name, Key = key, Text = value });

        public static void Log(string name, string key, long value) => Add(new Pending { Name = name, Key = key, Number = value, IsNumber = true });

        /// <summary>Two numbers (a tutorial step: its seconds and its taps).</summary>
        public static void Log(string name, string key, long value, string key2, long value2) =>
            Add(new Pending { Name = name, Key = key, Number = value, IsNumber = true, Key2 = key2, Number2 = value2 });

        /// <summary>Several numbers: `Log("inv_wave_done", ("wave", 7), ("sec", 412))`.</summary>
        public static void Log(string name, params (string key, long value)[] numbers) => Add(new Pending { Name = name, Numbers = numbers });

        /// <summary>One text and several numbers in one event (the sandbox's start: the map and the world settings).</summary>
        public static void Log(string name, string key, string text, params (string key, long value)[] numbers) =>
            Add(new Pending { Name = name, Key = key, Text = text, Numbers = numbers });

        /// <summary>A user property (lang, gfx_tier): every later event is counted under it.</summary>
        public static void SetProperty(string name, string value)
        {
            if (_ready) FirebaseBridge.Property(name, value);
        }

        private static void Add(Pending e)
        {
            if (!Device || _failed || string.IsNullOrEmpty(e.Name)) return;
            if (_ready) { Send(e); return; }
            if (Queue.Count < QueueLimit) Queue.Add(e);
        }

        private static void Send(Pending e)
        {
            if (e.Numbers != null && e.Numbers.Length > 0) FirebaseBridge.Event(e.Name, e.Numbers, e.Key, e.Text);
            else if (e.Key == null) FirebaseBridge.Event(e.Name);
            else if (e.Key2 != null) FirebaseBridge.Event(e.Name, e.Key, e.Number, e.Key2, e.Number2);
            else if (e.IsNumber) FirebaseBridge.Event(e.Name, e.Key, e.Number);
            else FirebaseBridge.Event(e.Name, e.Key, e.Text ?? "");
        }

        /// <summary>
        /// The only place that touches Firebase types: kept apart so the Editor never loads them (no desktop library
        /// is shipped; a method that names them is compiled only when first called, and that is on a phone).
        /// </summary>
        private static class FirebaseBridge
        {
            public static void Start(System.Action<bool> done)
            {
                Firebase.Extensions.TaskExtension.ContinueWithOnMainThread(Firebase.FirebaseApp.CheckAndFixDependenciesAsync(), task =>
                {
                    var ok = task.Result == Firebase.DependencyStatus.Available;
                    if (ok)
                    {
                        _ = Firebase.FirebaseApp.DefaultInstance;
                        // C# exceptions that nobody caught: reported as crashes
                        Firebase.Crashlytics.Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                    }
                    else Debug.LogWarning("GameAnalytics: Firebase unavailable: " + task.Result);
                    done(ok);
                });
            }

            public static void Collect(bool on)
            {
                Firebase.Analytics.FirebaseAnalytics.SetAnalyticsCollectionEnabled(on);
                Firebase.Crashlytics.Crashlytics.IsCrashlyticsCollectionEnabled = on;
            }

            public static void Event(string name) => Firebase.Analytics.FirebaseAnalytics.LogEvent(name);

            public static void Event(string name, string key, string value) => Firebase.Analytics.FirebaseAnalytics.LogEvent(name, key, value);

            public static void Event(string name, string key, long value) => Firebase.Analytics.FirebaseAnalytics.LogEvent(name, key, value);

            public static void Event(string name, string key, long value, string key2, long value2) =>
                Firebase.Analytics.FirebaseAnalytics.LogEvent(name, new Firebase.Analytics.Parameter(key, value), new Firebase.Analytics.Parameter(key2, value2));

            public static void Event(string name, (string key, long value)[] numbers, string textKey, string text)
            {
                var withText = textKey != null && text != null;
                var parameters = new Firebase.Analytics.Parameter[numbers.Length + (withText ? 1 : 0)];
                for (var i = 0; i < numbers.Length; i++) parameters[i] = new Firebase.Analytics.Parameter(numbers[i].key, numbers[i].value);
                if (withText) parameters[numbers.Length] = new Firebase.Analytics.Parameter(textKey, text);
                Firebase.Analytics.FirebaseAnalytics.LogEvent(name, parameters);
            }

            public static void Property(string name, string value) => Firebase.Analytics.FirebaseAnalytics.SetUserProperty(name, value);
        }
    }
}
