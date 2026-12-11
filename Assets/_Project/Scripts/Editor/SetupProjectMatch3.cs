using System.IO;
using CityBuilder.MiniGames;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// Mini-game 2 «Три в ряд» (the user, 2026-12-11; card daily-minigames.md): its scene -- a camera, the EventSystem, the
    /// settings card and Match3Game, which builds the whole board and HUD as UI at run time. The six approved pieces and the
    /// mine wall are Tools/minigame/m3_assets.py's (UI/MiniGame/M3_*), about 90 KB, in the install.
    /// </summary>
    public static partial class SetupProject
    {
        public const string Match3ScenePath = ScenesFolder + "/Match3.unity";

        private static readonly string[] Match3Pieces = { "Stone", "Coal", "Copper", "Iron", "Gold", "Crystal" };

        private static void BuildMatch3Scene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGO = new GameObject("Main Camera", typeof(Camera));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.18f, 0.14f, 0.12f);
            cam.cullingMask = 0;
            camGO.AddComponent<AudioListener>();
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            var settingsCanvas = new GameObject("SettingsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var settingsC = settingsCanvas.GetComponent<Canvas>();
            settingsC.renderMode = RenderMode.ScreenSpaceOverlay;
            settingsC.sortingOrder = 20;
            ConfigureScaler(settingsCanvas.GetComponent<CanvasScaler>());
            var settingsPanel = BuildSettingsPanel(settingsCanvas.transform, CreatePanelSprite(), null);
            ApplyTheme(settingsCanvas.transform);

            var game = new GameObject("Match3").AddComponent<Match3Game>();
            var so = new SerializedObject(game);
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            var folder = UiTextureImport.MiniGameFolder;
            var list = so.FindProperty("pieces");
            list.arraySize = Match3Pieces.Length;
            for (var i = 0; i < Match3Pieces.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = MiniSprite($"{folder}/M3_{Match3Pieces[i]}.png");
            so.FindProperty("background").objectReferenceValue = MiniSprite(folder + "/M3_Mine.jpg");
            // the crystal scale as a glass tube (Tools/minigame/m3_tube.py)
            foreach (var (field, file) in new[] { ("tubeBack", "M3_TubeBack"), ("tubeLiquid", "M3_TubeLiquid"), ("tubeFront", "M3_TubeFront"),
                         ("tubeSurface", "M3_TubeSurface"), ("bubble", "M3_Bubble") })
                so.FindProperty(field).objectReferenceValue = MiniSprite($"{folder}/{file}.png");
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(ScenesFolder);
            DeleteIfExists(Match3ScenePath);
            EditorSceneManager.SaveScene(scene, Match3ScenePath);
        }
    }
}
