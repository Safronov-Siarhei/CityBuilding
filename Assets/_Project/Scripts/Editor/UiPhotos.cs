using System.IO;
using CityBuilder.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// A picture of a game window for the user (run.ps1 -Steps uishot, needs graphics): opens the
    /// game scene unsaved, opens the window and renders the HUD canvas through a camera into
    /// RunLogs/ui/&lt;name&gt;.png. The scene is never saved.
    /// </summary>
    public static class UiPhotos
    {
        public static void Diplomacy()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/CityBuilder.unity");
            DiplomacyWindow window = null;
            foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll<DiplomacyWindow>())
                if (w.gameObject.scene.IsValid()) window = w;
            if (window == null)
            {
                Debug.LogError("[UiPhotos] no DiplomacyWindow in the scene");
                return;
            }
            window.Show(null);
            Shoot(window.GetComponentInParent<Canvas>().rootCanvas, "diplomacy");
        }

        /// <summary>The campaign scroll (run.ps1 -Steps mapshot): levels 1, 2 and the prologue done (in colour), 3a/3b
        /// open (in ink), 3a picked. The Editor's own campaign progress is put back afterwards.</summary>
        public static void CampaignMap()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/CampaignMap.unity");
            var screen = Object.FindObjectOfType<Campaign.CampaignMapScreen>();
            if (screen == null)
            {
                Debug.LogError("[UiPhotos] no CampaignMapScreen in the scene");
                return;
            }
            var ids = new[] { "m1", "m2", "m3p", "m3a", "m3b" };
            var before = new int[ids.Length];
            for (var i = 0; i < ids.Length; i++) before[i] = PlayerPrefs.GetInt("campaign_done_" + ids[i], -1);
            try
            {
                for (var i = 0; i < ids.Length; i++) PlayerPrefs.SetInt("campaign_done_" + ids[i], i < 3 ? 1 : 0);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(Campaign.CampaignMapScreen).GetMethod("Start", flags).Invoke(screen, null);
                typeof(Campaign.CampaignMapScreen).GetMethod("Pick", flags).Invoke(screen, new object[] { 3 });
                Shoot(screen.GetComponentInChildren<Canvas>(), "campaign_scroll");
            }
            finally
            {
                for (var i = 0; i < ids.Length; i++)
                    if (before[i] < 0) PlayerPrefs.DeleteKey("campaign_done_" + ids[i]);
                    else PlayerPrefs.SetInt("campaign_done_" + ids[i], before[i]);
                PlayerPrefs.Save();
            }
        }

        /// <summary>The settings window's three tabs (run.ps1 -Steps settingsshot), over the main menu's canvas.</summary>
        public static void Settings()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SettingsPanelController panel = null;
            foreach (var p in UnityEngine.Resources.FindObjectsOfTypeAll<SettingsPanelController>())
                if (p.gameObject.scene.IsValid()) panel = p;
            if (panel == null)
            {
                Debug.LogError("[UiPhotos] no SettingsPanelController in the scene");
                return;
            }
            panel.OpenPanel();
            var canvas = panel.GetComponentInParent<Canvas>(true).rootCanvas;
            // in the Editor every window of the menu stands as saved; only the settings and the menu under them stay
            foreach (var other in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (other.isRootCanvas && other != canvas) other.gameObject.SetActive(false);
            for (var i = 0; i < canvas.transform.childCount; i++)
            {
                var child = canvas.transform.GetChild(i);
                if (!panel.transform.IsChildOf(child) && child.GetComponentInChildren<Canvas>(true) != null && child.GetComponent<Canvas>() != null)
                    child.gameObject.SetActive(false);
            }
            panel.transform.SetAsLastSibling();
            for (var tab = 0; tab < 3; tab++)
            {
                panel.ShowTab(tab);
                Shoot(canvas, "settings_" + tab);
            }
        }

        /// <summary>The ad consent window (run.ps1 -Steps settingsshot too): the first question and the one from the settings.</summary>
        public static void AdConsent()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            foreach (var other in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (other.isRootCanvas) other.gameObject.SetActive(false);
            Shoot(Shop.AdConsent.Show(false), "consent_first");
            Shoot(Shop.AdConsent.Show(true), "consent_settings");
            Shoot(CloudNudge.Show(), "cloud_nudge");
            InvasionSignIn();
            InvasionResults();
        }

        /// <summary>The rating's «Награда дня!» window with sample numbers: a «best 5%» day and a 2nd place week.</summary>
        public static void InvasionResults()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            InvasionResultsWindow window = null;
            foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll<InvasionResultsWindow>())
                if (w.gameObject.scene.IsValid()) window = w;
            if (window == null)
            {
                Debug.LogError("[UiPhotos] no InvasionResultsWindow in the scene");
                return;
            }
            var canvas = window.GetComponentInParent<Canvas>(true).rootCanvas;
            foreach (var other in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (other.isRootCanvas && other != canvas) other.gameObject.SetActive(false);
            window.Show(new Invasion.InvasionPrizes.Result { period = Invasion.InvasionRecords.Period.Day, rank = 37, total = 2140, score = 12450, prize = 30 });
            Shoot(canvas, "invasion_results_day");
            window.Show(new Invasion.InvasionPrizes.Result { period = Invasion.InvasionRecords.Period.Week, rank = 2, total = 2140, score = 61300, prize = 400 });
            Shoot(canvas, "invasion_results_week");
        }

        /// <summary>The «Доска славы» sign-in banner before the Invasion, over the main menu's canvas.</summary>
        public static void InvasionSignIn()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            InvasionSignInBanner banner = null;
            foreach (var b in UnityEngine.Resources.FindObjectsOfTypeAll<InvasionSignInBanner>())
                if (b.gameObject.scene.IsValid()) banner = b;
            if (banner == null)
            {
                Debug.LogError("[UiPhotos] no InvasionSignInBanner in the scene");
                return;
            }
            var canvas = banner.GetComponentInParent<Canvas>(true).rootCanvas;
            foreach (var other in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (other.isRootCanvas && other != canvas) other.gameObject.SetActive(false);
            banner.Show(null);
            Shoot(canvas, "invasion_signin");
        }

        private static void Shoot(Canvas canvas, string name)
        {
            const int w = 1920, h = 1080;
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "RunLogs", "ui");
            Directory.CreateDirectory(dir);
            var camGo = new GameObject("UiPhotoCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.32f, 0.42f, 0.30f);
            cam.cullingMask = ~0;
            cam.transform.position = new Vector3(0f, -5000f, 0f);   // far below the world: only the canvas in view
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            for (var i = 0; i < 3; i++)
            {
                Canvas.ForceUpdateCanvases();
                cam.Render();
            }
            var rect = (RectTransform)canvas.transform;
            var shown = 0;
            foreach (var g in canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>(false)) shown++;
            Debug.Log($"[UiPhotos] canvas {rect.rect.size} layer {canvas.gameObject.layer} scale {rect.localScale} active graphics {shown}");
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            var path = Path.Combine(dir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[UiPhotos] {path}");
        }
    }
}
