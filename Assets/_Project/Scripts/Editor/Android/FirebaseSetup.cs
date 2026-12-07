using System;
using System.IO;
using System.Security;
using UnityEditor.Android;
using UnityEngine;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// Firebase (Analytics + Crashlytics) for the Android build WITHOUT the dependency manager and without Firebase's
    /// Editor tools (both need EDM4U; the user's pick 2026-12-06, card Design/features/analytics.md). What those did
    /// is done here, into the generated unityLibrary module:
    ///   - the Firebase Android libraries the packages' Dependencies.xml named (14.2.0) -- the Unity bridge AARs
    ///     themselves sit in Assets/Plugins/Android/Firebase (arm64 only) and Unity adds them;
    ///   - res/values from Assets/google-services.json (what generate_xml_from_google_services_json did);
    ///   - the Crashlytics strings its Editor DLL wrote: a build id (new per build) and the Unity version.
    /// No google-services.json = no Firebase at all (no libraries, no resources): GameAnalytics stays silent.
    /// When the packages are updated, take the versions from their Firebase/Editor/*Dependencies.xml.
    /// </summary>
    public sealed class FirebaseSetup : IPostGenerateGradleAndroidProject
    {
        public const string ConfigFile = "Assets/google-services.json";

        public static readonly string[] Libraries =
        {
            "com.google.firebase:firebase-common:23.0.0",
            "com.google.firebase:firebase-analytics:24.0.0",
            "com.google.android.gms:play-services-base:18.11.1",
            "com.google.firebase:firebase-crashlytics-ndk:21.1.0",
        };

        private const string Mark = "// Firebase (CityBuilder FirebaseSetup)";

        public int callbackOrder => 4;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!File.Exists(ConfigFile))
            {
                Debug.LogWarning("FirebaseSetup: no " + ConfigFile + " -- the build carries no Firebase");
                return;
            }
            var gradle = Path.Combine(path, "build.gradle");
            if (!File.Exists(gradle)) { Debug.LogError("FirebaseSetup: no " + gradle); return; }
            var text = File.ReadAllText(gradle);
            if (!text.Contains(Mark))
            {
                var block = "\n" + Mark + "\ndependencies {\n";
                foreach (var lib in Libraries) block += "    implementation '" + lib + "'\n";
                File.AppendAllText(gradle, block + "}\n");
            }
            var values = Path.Combine(path, "src", "main", "res", "values");
            Directory.CreateDirectory(values);
            File.WriteAllText(Path.Combine(values, "firebase_citybuilder.xml"), Resources(File.ReadAllText(ConfigFile)));
            CollectionOffAtStart(Path.Combine(path, "src", "main", "AndroidManifest.xml"));
        }

        /// <summary>
        /// Nothing is collected until the game says so (GameAnalytics: after the consent where it is due) -- without
        /// these Firebase starts collecting (first_open) before any of our code runs.
        /// </summary>
        private static void CollectionOffAtStart(string manifest)
        {
            const string tag = "firebase_analytics_collection_enabled";
            if (!File.Exists(manifest)) { Debug.LogError("FirebaseSetup: no " + manifest); return; }
            var text = File.ReadAllText(manifest);
            if (text.Contains(tag)) return;
            var at = text.LastIndexOf("</application>", StringComparison.Ordinal);
            if (at < 0) { Debug.LogError("FirebaseSetup: no </application> in " + manifest + " -- collection is ON at start"); return; }
            var meta = "    <meta-data android:name=\"" + tag + "\" android:value=\"false\" />\n"
                     + "    <meta-data android:name=\"firebase_crashlytics_collection_enabled\" android:value=\"false\" />\n  ";
            File.WriteAllText(manifest, text.Insert(at, meta));
        }

        /// <summary>The values resource file: google-services strings + the Crashlytics ones.</summary>
        public static string Resources(string json)
        {
            var config = JsonUtility.FromJson<Config>(json);
            var client = config.client != null && config.client.Length > 0 ? config.client[0] : null;
            if (client == null) throw new InvalidDataException("FirebaseSetup: no client in " + ConfigFile);
            var key = client.api_key != null && client.api_key.Length > 0 ? client.api_key[0].current_key : "";
            var s = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n";
            void Add(string name, string value)
            {
                if (!string.IsNullOrEmpty(value)) s += "  <string name=\"" + name + "\" translatable=\"false\">" + SecurityElement.Escape(value) + "</string>\n";
            }
            Add("gcm_defaultSenderId", config.project_info.project_number);
            Add("google_app_id", client.client_info.mobilesdk_app_id);
            Add("google_api_key", key);
            Add("google_crash_reporting_api_key", key);
            Add("google_storage_bucket", config.project_info.storage_bucket);
            Add("project_id", config.project_info.project_id);
            Add("com.crashlytics.android.build_id", Guid.NewGuid().ToString("N"));
            Add("com.google.firebase.crashlytics.unity_version", Application.unityVersion);
            return s + "</resources>\n";
        }

#pragma warning disable 0649
        [Serializable] private class Config { public ProjectInfo project_info; public Client[] client; }
        [Serializable] private class ProjectInfo { public string project_number; public string project_id; public string storage_bucket; }
        [Serializable] private class Client { public ClientInfo client_info; public ApiKey[] api_key; }
        [Serializable] private class ClientInfo { public string mobilesdk_app_id; }
        [Serializable] private class ApiKey { public string current_key; }
#pragma warning restore 0649
    }
}
