using System.IO;
using CityBuilder.MiniGames;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// Mini-game 4 «Найди пару» (the user, 2026-12-11; card daily-minigames.md): its scene -- a camera, the EventSystem, the
    /// settings card and PairsGame, which builds the cards and the HUD as UI at run time. The faces are the sandbox's
    /// level-1 building icons (UI/Icons, already in the install) on a colour by the building's kind; the back «Корона», the
    /// face's rim and tint layer and the oak table are Tools/minigame/pairs_assets.py's (UI/MiniGame/Pairs_*, ~75 KB).
    /// </summary>
    public static partial class SetupProject
    {
        public const string PairsScenePath = ScenesFolder + "/Pairs.unity";

        // homes rose (not red: the back is red velvet), food green, crafts ochre, army steel blue, faith/culture purple,
        // storage brown, the rest teal
        private static readonly Color PairsHome = new Color(0.84f, 0.43f, 0.59f), PairsFood = new Color(0.41f, 0.66f, 0.27f),
            PairsCraft = new Color(0.84f, 0.63f, 0.24f), PairsArmy = new Color(0.34f, 0.49f, 0.70f), PairsCulture = new Color(0.57f, 0.38f, 0.77f),
            PairsStore = new Color(0.59f, 0.41f, 0.26f), PairsOther = new Color(0.24f, 0.63f, 0.67f);

        private static readonly (string id, Color colour)[] PairsFaces =
        {
            ("Cottage", PairsHome), ("Manor", PairsHome), ("Hovel", PairsHome),
            ("Farm", PairsFood), ("Windmill", PairsFood), ("Baker", PairsFood), ("Orchard", PairsFood), ("FisherHut", PairsFood), ("PigFarm", PairsFood),
            ("Sawmill", PairsCraft), ("Smelter", PairsCraft), ("Quarry", PairsCraft), ("Workshop", PairsCraft),
            ("Barracks", PairsArmy), ("Tower", PairsArmy), ("Castle", PairsArmy), ("Stable", PairsArmy),
            ("Church", PairsCulture), ("Tavern", PairsCulture), ("Theater", PairsCulture), ("Colosseum", PairsCulture),
            ("Warehouse", PairsStore), ("Granary", PairsStore), ("Treasury", PairsStore),
            ("Lighthouse", PairsOther), ("Well", PairsOther), ("Laboratory", PairsOther),
        };

        private static void BuildPairsScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGO = new GameObject("Main Camera", typeof(Camera));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.23f, 0.13f);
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

            var game = new GameObject("Pairs").AddComponent<PairsGame>();
            var so = new SerializedObject(game);
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            var faces = so.FindProperty("faces");
            var colours = so.FindProperty("faceColours");
            faces.arraySize = colours.arraySize = PairsFaces.Length;
            for (var i = 0; i < PairsFaces.Length; i++)
            {
                var path = $"Assets/_Project/UI/Icons/{PairsFaces[i].id}.png";
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s == null) Debug.LogError($"[Pairs] building icon {path} is missing");
                faces.GetArrayElementAtIndex(i).objectReferenceValue = s;
                colours.GetArrayElementAtIndex(i).colorValue = PairsFaces[i].colour;
            }
            var folder = UiTextureImport.MiniGameFolder;
            so.FindProperty("back").objectReferenceValue = MiniSprite(folder + "/Pairs_Back.png");
            so.FindProperty("inner").objectReferenceValue = MiniSprite(folder + "/Pairs_Inner.png");
            so.FindProperty("frame").objectReferenceValue = MiniSprite(folder + "/Pairs_Frame.png");
            so.FindProperty("background").objectReferenceValue = MiniSprite(folder + "/Pairs_Table.jpg");
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(ScenesFolder);
            DeleteIfExists(PairsScenePath);
            EditorSceneManager.SaveScene(scene, PairsScenePath);
        }
    }
}
