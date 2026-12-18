using System.Collections.Generic;
using System.IO;
using CityBuilder.Buildings;
using CityBuilder.CameraControl;
using CityBuilder.Cheats;
using CityBuilder.Citizens;
using CityBuilder.Combat;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Maps;
using CityBuilder.Resources;
using CityBuilder.Saving;
using CityBuilder.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// The main-menu scene: its root, the settings card and its rows. The menu screens themselves
    /// (mode cards, panels) are in SetupProjectMainMenu.
    /// </summary>
    public static partial class SetupProject
    {
        private static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Created after the scene switch above (see the NewScene() comment in BuildCityScene
            // for why) and used only within this method, before this scene is saved.
            var panelSprite = CreatePanelSprite();

            var cameraGO = new GameObject("Menu Camera", typeof(Camera));
            var menuCamera = cameraGO.GetComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.Skybox;
            menuCamera.cullingMask = ~0;
            menuCamera.orthographic = false;
            menuCamera.nearClipPlane = 0.25f;               // the village's flat ground layers far off
            menuCamera.farClipPlane = 400f;
            menuCamera.fieldOfView = 40f;
            cameraGO.transform.SetPositionAndRotation(new Vector3(2.8f, 2.3f, -9.5f), Quaternion.LookRotation(new Vector3(-6f, -0.9f, 11f)));
            BuildMenuVillage(menuCamera);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Expand, not match-height: a tablet or a 4:3 window is narrower than 16:9 and would
            // push the menu's sides off the screen (see SetupProjectLayout).
            ConfigureScaler(canvasGO.GetComponent<CanvasScaler>());

            // The menu after the user's sketch (2026-10-20), in the look picked in the settings --
            // see SetupProjectMainMenu.
            BuildMainMenu(canvasGO.transform, panelSprite);
            ApplyTheme(canvasGO.transform);

            Directory.CreateDirectory(ScenesFolder);
            DeleteIfExists($"{ScenesFolder}/MainMenu.unity");
            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/MainMenu.unity");
        }

        /// <summary>
        /// Main menu concept 1 «День в деревне Ардана» (the user, 2026-11-17: the menu «красивее и сочнее»,
        /// the empty scene was its fault): the campaign's opening village behind the menu, by day, alive --
        /// the folk strolling and chatting, the market's trade, the kids on the stones, chimney smoke,
        /// Ардан walking through once a loop. The film's own village, folk, effects and director play
        /// Campaign/MenuVillage.json, a script that loops (OpeningDirector.loopFrom). Replaces the
        /// four random work scenes (MainMenuBackground, 2026-10-20).
        /// </summary>
        private static void BuildMenuVillage(Camera cam)
        {
            // a day sun, higher and whiter than the film's morning
            var sunGO = new GameObject("Sun", typeof(Light));
            var sun = sunGO.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sunGO.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = CampaignSky();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.64f, 0.74f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.64f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.42f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.84f, 0.92f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 140f;

            var clips = BakeCastClips();
            var (village, life) = CreateOpeningVillage(clips);
            // what it costs a phone (stage 3): one draw a figure, no back twins; on Low no figure shadows,
            // fewer folk; the far plane and the haze from the sheet
            var quality = village.gameObject.AddComponent<CityBuilder.Campaign.MenuVillageQuality>();
            var qso = new SerializedObject(quality);
            qso.FindProperty("cam").objectReferenceValue = cam;
            qso.FindProperty("life").objectReferenceValue = life;
            qso.ApplyModifiedPropertiesWithoutUndo();
            // the house going up (stage 2, approved 2026-11-17): the site, its two builders on their loops
            var site = village.gameObject.AddComponent<CityBuilder.Campaign.MenuBuildSite>();
            var sso = new SerializedObject(site);
            sso.FindProperty("village").objectReferenceValue = village;
            sso.FindProperty("siteFile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(MenuVillagePath);
            sso.FindProperty("layoutFile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/MenuBuilders.json");
            var workers = new[] { "CineCarpenter", "CineLabourer" };
            var castProp = sso.FindProperty("cast");
            castProp.arraySize = workers.Length;
            for (var i = 0; i < workers.Length; i++)
            {
                var e = castProp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("id").stringValue = workers[i];
                e.FindPropertyRelative("model").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelImportDefaults.CinematicCastFolder}{workers[i]}.fbx");
                e.FindPropertyRelative("clips").objectReferenceValue = clips.TryGetValue(workers[i], out var c) ? c : null;
                if (!clips.ContainsKey(workers[i])) Debug.LogError($"[MainMenu] builder {workers[i]} has no clips");
            }
            sso.ApplyModifiedPropertiesWithoutUndo();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volume = new GameObject("MenuVolume", typeof(UnityEngine.Rendering.Volume)).GetComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = OpeningVolume();
            var fx = CreateOpeningFx(village, MenuVillagePath, volume, null);
            // no storm over the menu's day, ever
            var fso = new SerializedObject(fx);
            fso.FindProperty("stormMaterial").objectReferenceValue = null;
            fso.ApplyModifiedPropertiesWithoutUndo();
            CreateOpeningDirector(village, life, MenuVillagePath, cam, null, fx, null);
        }

        private const string MenuVillagePath = "Assets/_Project/Campaign/MenuVillage.json";

        /// <summary>
        /// The settings card, on the main menu. The language buttons inside are built at play time
        /// from whatever columns the localization sheet has -- see SettingsPanelController -- so a
        /// third language never needs this method touched.
        /// </summary>
        /// <summary>A settings line «caption ——●——»: the caption left, a slider 0..1 right (the volumes).</summary>
        private static Slider CreateVolumeSlider(Transform rows, string name, string key)
        {
            var line = new GameObject(name, typeof(RectTransform));
            line.transform.SetParent(rows, false);
            ((RectTransform)line.transform).sizeDelta = new Vector2(1140f, 84f);
            var caption = CreateText(line.transform, "Label", string.Empty, 30, new Vector2(-400f, 0f), new Vector2(320f, 60f), new Color(1f, 1f, 1f, 0.85f));
            Localize(caption, key);
            caption.alignment = TextAnchor.MiddleLeft;
            caption.font = UiTheme.Bold;

            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(line.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(170f, 0f);
            rect.sizeDelta = new Vector2(700f, 40f);
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var back = CreateImage(go.transform, "Background", new Color(0.12f, 0.08f, 0.05f, 0.9f));
            StretchFull(back.rectTransform);
            back.rectTransform.offsetMin = new Vector2(0f, 10f);
            back.rectTransform.offsetMax = new Vector2(0f, -10f);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRect = (RectTransform)fillArea.transform;
            StretchFull(fillAreaRect);
            fillAreaRect.offsetMin = new Vector2(4f, 13f);
            fillAreaRect.offsetMax = new Vector2(-4f, -13f);
            var fill = CreateImage(fillArea.transform, "Fill", new Color(0.86f, 0.66f, 0.26f));
            StretchFull(fill.rectTransform);
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            var handleAreaRect = (RectTransform)handleArea.transform;
            StretchFull(handleAreaRect);
            handleAreaRect.offsetMin = new Vector2(20f, 0f);
            handleAreaRect.offsetMax = new Vector2(-20f, 0f);
            var handle = CreateImage(handleArea.transform, "Handle", new Color(0.96f, 0.88f, 0.66f));
            handle.sprite = knob;
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(44f, 4f);
            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static SettingsPanelController BuildSettingsPanel(Transform canvasParent, Sprite panelSprite, Button openButton)
        {
            var panelRoot = new GameObject("SettingsPanel", typeof(RectTransform));
            panelRoot.transform.SetParent(canvasParent, false);
            StretchFull(panelRoot.GetComponent<RectTransform>());

            var backdrop = CreateImage(panelRoot.transform, "Backdrop", new Color(0f, 0f, 0f, 0.7f));
            StretchBleed(backdrop.GetComponent<RectTransform>());

            // the bookmark tabs (the user, 2026-11-28, concept A: Design/ui/Settings_A*.png): «Игра», «Аккаунт»,
            // «Помощь», sticking out of the card's left edge -- made before the card so its edge lies over them
            var tabKeys = new[] { "#settings_tab_game", "#settings_tab_account", "#settings_tab_help" };
            var tabGlyphs = new[] { "Settings", "Save", "Info" };
            var tabs = new Image[tabKeys.Length];
            for (var i = 0; i < tabKeys.Length; i++)
            {
                var tab = CreateImage(panelRoot.transform, "Tab_" + i, UiTheme.TabIdle);
                tab.sprite = SkinSprite("card") ?? panelSprite;
                tab.type = Image.Type.Sliced;
                var tabRect = tab.rectTransform;
                tabRect.anchorMin = tabRect.anchorMax = new Vector2(0.5f, 0.5f);
                tabRect.sizeDelta = new Vector2(190f, 150f);
                tabRect.anchoredPosition = new Vector2(-700f, 230f - i * 170f);
                tab.gameObject.AddComponent<Button>().targetGraphic = tab;
                var glyph = CreateImage(tab.transform, "Glyph", UiTheme.Wood);
                glyph.sprite = HudGlyph(tabGlyphs[i]);
                glyph.preserveAspect = true;
                glyph.rectTransform.anchoredPosition = new Vector2(-14f, 22f);
                glyph.rectTransform.sizeDelta = new Vector2(64f, 64f);
                var tabLabel = Localize(CreateText(tab.transform, "Label", string.Empty, 24, new Vector2(-14f, -42f), new Vector2(160f, 40f), UiTheme.Ink), tabKeys[i]);
                tabLabel.font = UiTheme.Bold;
                tabs[i] = tab;
            }

            var card = CreateImage(panelRoot.transform, "Card", new Color(0.16f, 0.18f, 0.15f, 0.98f));
            card.sprite = panelSprite;
            card.type = Image.Type.Sliced;
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            // The language, the fog's look, the HUD's look (the season and the Invasion's map left for
            // the menu's theme buttons, the user 2026-10-25).
            // + the graphics tier (the user, 2026-11-09), Auto/Manual with details (2026-11-10)
            cardRect.sizeDelta = new Vector2(1260f, 800f);   // the concept's width (the user, 2026-11-28: «на концептах окна были шире»)
            cardRect.anchoredPosition = Vector2.zero;

            Localize(CreateText(card.transform, "Title", string.Empty, 40, new Vector2(0f, 345f), new Vector2(680f, 70f)), "#settings_title");

            // the rows scroll between the title and the Back button (the user, 2026-11-10: the manual
            // graphics settings open under the graphics row and make the card taller than the screen)
            var scroll = new GameObject("Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
            scroll.transform.SetParent(card.transform, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            scrollRect.anchorMin = scrollRect.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRect.anchoredPosition = new Vector2(0f, -35f);
            scrollRect.sizeDelta = new Vector2(1180f, 680f);
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(scroll.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroller = scroll.GetComponent<ScrollRect>();
            scroller.viewport = scrollRect;
            scroller.content = contentRect;
            scroller.horizontal = false;
            scroller.movementType = ScrollRect.MovementType.Clamped;
            scroller.scrollSensitivity = 30f;
            var rows = content.transform;

            // the loudness of the music and of the sounds, first (the user, 2026-11-17)
            var musicSlider = CreateVolumeSlider(rows, "MusicVolume", "#settings_music");
            var sfxSlider = CreateVolumeSlider(rows, "SfxVolume", "#settings_sfx");
            // how fast the map flies under the finger (the user, 2026-12-18)
            var cameraSlider = CreateVolumeSlider(rows, "CameraSpeed", "#settings_camera");

            // concept A: the caption on the left, its buttons to the right on the same line
            var languageRowRect = SettingsLine(rows, "Language", "#settings_language", out _);
            var fogRowRect = SettingsLine(rows, "Fog", "#settings_fog", out _);
            var hudRowRect = SettingsLine(rows, "Hud", "#settings_hud", out _);
            var graphicsRowRect = SettingsLine(rows, "Graphics", "#settings_graphics", out var graphicsLabel);

            // Auto: one line of what the device got; Manual: the level and the details (built at play time)
            var details = new GameObject("GraphicsDetails", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            details.transform.SetParent(rows, false);
            var detailsRect = details.GetComponent<RectTransform>();
            detailsRect.sizeDelta = new Vector2(1140f, 0f);
            var detailsLayout = details.GetComponent<VerticalLayoutGroup>();
            detailsLayout.childAlignment = TextAnchor.UpperCenter;
            detailsLayout.spacing = 6f;
            detailsLayout.childControlWidth = detailsLayout.childControlHeight = false;
            detailsLayout.childForceExpandWidth = detailsLayout.childForceExpandHeight = false;
            details.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // the other two tabs' pages, filled by the controller at play time (they change with the sign-in)
            var pages = new RectTransform[3];
            pages[0] = scrollRect;
            for (var i = 1; i < 3; i++)
            {
                var page = new GameObject(i == 1 ? "PageAccount" : "PageHelp", typeof(RectTransform));
                page.transform.SetParent(card.transform, false);
                var pageRect = (RectTransform)page.transform;
                pageRect.anchorMin = pageRect.anchorMax = new Vector2(0.5f, 0.5f);
                pageRect.anchoredPosition = scrollRect.anchoredPosition;
                pageRect.sizeDelta = scrollRect.sizeDelta;
                pages[i] = pageRect;
                page.SetActive(false);
            }

            // a red round cross on the card's top right corner instead of «Назад»
            var closeImage = CreateImage(card.transform, "SettingsCloseButton", UiTheme.Danger);
            closeImage.sprite = SkinSprite("circle_mask");
            var closeRect = closeImage.rectTransform;
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-18f, -18f);
            closeRect.sizeDelta = new Vector2(86f, 86f);
            var backButton = closeImage.gameObject.AddComponent<Button>();
            backButton.targetGraphic = closeImage;
            var cross = CreateImage(closeImage.transform, "Glyph", UiTheme.Parchment);
            cross.sprite = HudGlyph("Cancel");
            cross.preserveAspect = true;
            cross.rectTransform.sizeDelta = new Vector2(46f, 46f);

            var controller = panelRoot.AddComponent<SettingsPanelController>();
            var controllerSO = new SerializedObject(controller);
            controllerSO.FindProperty("panelRoot").objectReferenceValue = panelRoot;
            controllerSO.FindProperty("languageRow").objectReferenceValue = languageRowRect;
            controllerSO.FindProperty("fogRow").objectReferenceValue = fogRowRect;
            controllerSO.FindProperty("hudRow").objectReferenceValue = hudRowRect;
            controllerSO.FindProperty("graphicsRow").objectReferenceValue = graphicsRowRect;
            controllerSO.FindProperty("graphicsDetails").objectReferenceValue = detailsRect;
            controllerSO.FindProperty("labelTemplate").objectReferenceValue = graphicsLabel;
            controllerSO.FindProperty("cardImage").objectReferenceValue = card;
            controllerSO.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            controllerSO.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
            controllerSO.FindProperty("cameraSlider").objectReferenceValue = cameraSlider;
            controllerSO.FindProperty("buttonSprite").objectReferenceValue = SkinSprite("pill_parchment") ?? panelSprite;
            var tabsProp = controllerSO.FindProperty("tabs");
            var pagesProp = controllerSO.FindProperty("pages");
            tabsProp.arraySize = pagesProp.arraySize = tabs.Length;
            for (var i = 0; i < tabs.Length; i++)
            {
                tabsProp.GetArrayElementAtIndex(i).objectReferenceValue = tabs[i];
                pagesProp.GetArrayElementAtIndex(i).objectReferenceValue = pages[i];
            }
            controllerSO.FindProperty("roundSprite").objectReferenceValue = SkinSprite("circle_mask");
            controllerSO.FindProperty("discordGlyph").objectReferenceValue = HudGlyph("Discord");
            controllerSO.FindProperty("youTubeGlyph").objectReferenceValue = HudGlyph("YouTube");
            controllerSO.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(backButton.onClick, controller.ClosePanel);
            UnityEventTools.AddPersistentListener(musicSlider.onValueChanged, controller.SetMusicVolume);
            UnityEventTools.AddPersistentListener(sfxSlider.onValueChanged, controller.SetSfxVolume);
            UnityEventTools.AddPersistentListener(cameraSlider.onValueChanged, controller.SetCameraSpeed);
            if (openButton != null) UnityEventTools.AddPersistentListener(openButton.onClick, controller.OpenPanel);

            panelRoot.SetActive(false);
            return controller;
        }

        /// <summary>A settings line: the caption on the left, an empty row right of it that the panel fills with buttons at play time.</summary>
        private static RectTransform SettingsLine(Transform rows, string name, string key, out Text caption)
        {
            var line = new GameObject(name + "Line", typeof(RectTransform));
            line.transform.SetParent(rows, false);
            ((RectTransform)line.transform).sizeDelta = new Vector2(1140f, 90f);
            caption = CreateText(line.transform, name + "Label", string.Empty, 30, new Vector2(-400f, 0f), new Vector2(320f, 70f), new Color(1f, 1f, 1f, 0.85f));
            Localize(caption, key);
            caption.alignment = TextAnchor.MiddleLeft;
            caption.font = UiTheme.Bold;
            var row = CreateSettingsRow(line.transform, name + "Row", 0f);
            row.anchoredPosition = new Vector2(170f, 0f);
            row.sizeDelta = new Vector2(780f, 72f);
            return row;
        }

        /// <summary>An empty row the settings panel fills with buttons at play time.</summary>
        private static RectTransform CreateSettingsRow(Transform card, string name, float y)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(card, false);
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(700f, 72f);
            return rect;
        }
    }
}
