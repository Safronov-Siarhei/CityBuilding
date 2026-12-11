using CityBuilder.MiniGames;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// Mini-game 3 «Морской забег» (the user, 2026-12-11; card daily-minigames.md): its scene -- the camera (placed by the
    /// game at the sandbox's angle), the sandbox's sun and ambient, the EventSystem and SeaRunGame with its models: our
    /// ShipWar, the decor rocks, the tower defence's two trees, the install's library islands (left
    /// Isl-start4 + Isl-bot1, right Isl-bot1 + Isl-start4, turned for straight shores) -- nothing new to download.
    /// </summary>
    public static partial class SetupProject
    {
        public const string SeaRunScenePath = ScenesFolder + "/SeaRun.unity";
        private const string IslandsFolder = "Assets/_Project/ScriptableObjects/Islands";

        private static void BuildSeaRunScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGO = new GameObject("Main Camera", typeof(Camera));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.62f, 0.8f);
            cam.fieldOfView = 60f;
            cam.farClipPlane = 400f;
            camGO.AddComponent<AudioListener>();
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            var settingsCanvas = new GameObject("SettingsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var settingsC = settingsCanvas.GetComponent<Canvas>();
            settingsC.renderMode = RenderMode.ScreenSpaceOverlay;
            settingsC.sortingOrder = 20;
            ConfigureScaler(settingsCanvas.GetComponent<CanvasScaler>());
            var settingsPanel = BuildSettingsPanel(settingsCanvas.transform, CreatePanelSprite(), null);
            ApplyTheme(settingsCanvas.transform);

            var sunGO = new GameObject("Sun", typeof(Light));
            var sun = sunGO.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sunGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.74f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.64f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.42f, 0.32f);
            RenderSettings.fog = false;

            var game = new GameObject("SeaRun").AddComponent<SeaRunGame>();
            var so = new SerializedObject(game);
            // the pairs and quarter turns with the straightest shores, found by a search over the library (2026-12-11)
            SeaRunIslands(so.FindProperty("leftIslands"), so.FindProperty("leftTurns"), ("Isl-start4", 0), ("Isl-bot1", 2));
            SeaRunIslands(so.FindProperty("rightIslands"), so.FindProperty("rightTurns"), ("Isl-bot1", 0), ("Isl-start4", 2));
            so.FindProperty("terrain").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ModelImportDefaults.TerrainPaletteMaterialPath);
            so.FindProperty("shipModel").objectReferenceValue = SeaRunModel("Assets/_Project/Models/Ships/ShipWar.fbx");
            so.FindProperty("rockModel").objectReferenceValue = SeaRunModel("Assets/_Project/Models/Decor/DecorRocks.fbx");
            so.FindProperty("firModel").objectReferenceValue = MiniModel($"{MiniGameModels}/TdFir.fbx");
            so.FindProperty("leafyModel").objectReferenceValue = MiniModel($"{MiniGameModels}/TdLeafy.fbx");
            so.FindProperty("crystalMaterial").objectReferenceValue = SeaRunMaterial("SeaRunCrystal", "Universal Render Pipeline/Lit",
                new Color(0.66f, 0.4f, 1f), new Color(0.6f, 0.3f, 1f) * 2.4f);
            so.FindProperty("foamMaterial").objectReferenceValue = SeaRunMaterial("SeaRunFoam", "Universal Render Pipeline/Unlit",
                new Color(0.95f, 0.99f, 1f), null);
            // the kraken's arm (procedural in SeaRunGame): a deep plum skin, pale pink suckers
            so.FindProperty("tentacleMaterial").objectReferenceValue = SeaRunMaterial("SeaRunTentacle", "Universal Render Pipeline/Lit",
                new Color(0.52f, 0.2f, 0.36f), null);
            so.FindProperty("suckerMaterial").objectReferenceValue = SeaRunMaterial("SeaRunSucker", "Universal Render Pipeline/Lit",
                new Color(0.96f, 0.76f, 0.72f), null);
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            // effects: crystal sparkles and the glow under a crystal (additive), splashes and rock dust (soft)
            var dot = SoftDot();
            so.FindProperty("sparkMaterial").objectReferenceValue = ParticleMaterial("SeaRunSpark", dot, true);
            so.FindProperty("splashMaterial").objectReferenceValue = ParticleMaterial("SeaRunSplash", dot, false);
            so.FindProperty("dustMaterial").objectReferenceValue = ParticleMaterial("SeaRunDust", dot, false);
            var glow = ParticleMaterial("SeaRunGlow", dot, true);
            glow.SetColor("_BaseColor", new Color(0.65f, 0.35f, 1f, 0.9f));
            EditorUtility.SetDirty(glow);
            so.FindProperty("glowMaterial").objectReferenceValue = glow;
            so.FindProperty("rippleMaterial").objectReferenceValue = ParticleMaterial("SeaRunRipple", dot, false);
            so.ApplyModifiedPropertiesWithoutUndo();

            DeleteIfExists(SeaRunScenePath);
            EditorSceneManager.SaveScene(scene, SeaRunScenePath);
        }

        private static void SeaRunIslands(SerializedProperty list, SerializedProperty turns, params (string name, int turn)[] islands)
        {
            list.arraySize = islands.Length;
            turns.arraySize = islands.Length;
            for (var k = 0; k < islands.Length; k++)
            {
                list.GetArrayElementAtIndex(k).objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{IslandsFolder}/{islands[k].name}.asset");
                turns.GetArrayElementAtIndex(k).intValue = islands[k].turn;
            }
        }

        private static GameObject SeaRunModel(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogError($"[SeaRun] model {path} is missing");
            return go;
        }

        private static Material SeaRunMaterial(string name, string shader, Color colour, Color? emission)
        {
            var path = $"Assets/_Project/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", colour);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
