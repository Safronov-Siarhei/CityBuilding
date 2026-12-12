using System.IO;
using CityBuilder.MiniGames;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// The daily mini-game «Оборона башнями» (the user, 2026-12-10; card daily-minigames.md): its scene (a camera, the
    /// sun, the EventSystem and TowerDefenseGame, which lays one of the five boards out from TdBoard1..5.json at run time) and
    /// the art asset the menu's button and the game's HUD share (Resources/MiniGameArt). The models are
    /// Tools/blender/td_export.py's (Models/MiniGame), the tower icons td_icons.py's (UI/MiniGame). In the install: small.
    /// </summary>
    public static partial class SetupProject
    {
        public const string TowerDefenseScenePath = ScenesFolder + "/TowerDefense.unity";
        private const string MiniGameModels = "Assets/_Project/Models/MiniGame";
        private const string MiniGameArtPath = "Assets/_Project/Resources/MiniGameArt.asset";

        private static GameObject MiniModel(string path)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) Debug.LogError($"[TowerDefense] model {path} is missing -- run Tools/blender/td_export.py");
            return model;
        }

        /// <summary>Which way a top's weapon points in its model: towards its farthest vertex (the muzzle, the bolt's tip).</summary>
        /// <summary>The top's farthest vertex from its axis (the muzzle, the bolt's tip), in the model's space.</summary>
        private static Vector3 Muzzle(GameObject model, out float yaw)
        {
            var tip = Vector3.zero;
            var best = Vector3.zero;
            yaw = 0f;
            foreach (var f in model.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null) continue;
                var m = model.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                foreach (var v in f.sharedMesh.vertices)
                {
                    var p = m.MultiplyPoint3x4(v);
                    var flat = new Vector3(p.x, 0f, p.z);
                    if (flat.sqrMagnitude > best.sqrMagnitude) { best = flat; tip = p; }
                }
            }
            yaw = best.sqrMagnitude > 1e-6f ? Mathf.Atan2(best.x, best.z) * Mathf.Rad2Deg : 0f;
            return tip;
        }

        /// <summary>
        /// The Town Hall's model stands on its own square of grass (castle1.py's plot box, 0.02 high on a 4.6 square), which
        /// drew a green square on the board (the user, 2026-12-10): a prefab of the model whose meshes lose the triangles
        /// lying wholly in the bottom 0.03 of a model 4.6 wide. Done here: meshes are not readable in the game.
        /// </summary>
        private static GameObject HallWithoutLawn(GameObject model)
        {
            if (model == null) return null;
            const string folder = "Assets/_Project/MiniGame";
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var n = 0;
            foreach (var f in go.GetComponentsInChildren<MeshFilter>())
            {
                var src = f.sharedMesh;
                if (src == null) continue;
                var b = src.bounds;
                var floor = b.min.y + 0.03f * Mathf.Max(b.size.x, b.size.z) / 4.6f;
                var v = src.vertices;
                var mesh = Object.Instantiate(src);
                mesh.name = src.name + "_NoLawn";
                for (var s = 0; s < src.subMeshCount; s++)
                {
                    var tris = src.GetTriangles(s);
                    var kept = new System.Collections.Generic.List<int>(tris.Length);
                    for (var i = 0; i < tris.Length; i += 3)
                    {
                        if (v[tris[i]].y <= floor && v[tris[i + 1]].y <= floor && v[tris[i + 2]].y <= floor) continue;
                        kept.Add(tris[i]);
                        kept.Add(tris[i + 1]);
                        kept.Add(tris[i + 2]);
                    }
                    mesh.SetTriangles(kept, s);
                }
                var meshPath = $"{folder}/TdHallMesh{n++}.asset";
                DeleteIfExists(meshPath);
                AssetDatabase.CreateAsset(mesh, meshPath);
                f.sharedMesh = mesh;
            }
            var path = $"{folder}/TdHall.prefab";
            DeleteIfExists(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Sprite MiniSprite(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogError($"[TowerDefense] sprite {path} is missing");
            return s;
        }

        private static void BuildMiniGameArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<TdArt>(MiniGameArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<TdArt>();
                AssetDatabase.CreateAsset(art, MiniGameArtPath);
            }
            var icons = UiTextureImport.IconsFolder;
            var glyphs = UiTextureImport.GlyphsFolder;
            var mini = UiTextureImport.MiniGameFolder;
            art.coin = MiniSprite(icons + "/Res_Coins.png");
            art.crystal = MiniSprite(icons + "/Res_UpgradeCrystal.png");
            art.hall = MiniSprite(icons + "/Castle.png");
            art.bolt = MiniSprite(mini + "/Bolt.png");
            art.play = MiniSprite(UiTextureImport.ShopFolder + "/Play.png");
            art.lockGlyph = MiniSprite(glyphs + "/Hud_Lock.png");
            art.trophy = MiniSprite(glyphs + "/Hud_Trophy.png");
            art.upgrade = MiniSprite(glyphs + "/Upgrade.png");
            art.trash = MiniSprite(glyphs + "/Hud_Trash.png");
            art.cancel = MiniSprite(glyphs + "/Hud_Cancel.png");
            art.back = MiniSprite(glyphs + "/Hud_Back.png");
            art.band = MiniSprite(UiTextureImport.PlagueFolder + "/Band.png");
            art.greenButton = MiniSprite(UiTextureImport.DevGiftFolder + "/ClaimButton.png");
            art.card = MiniSprite(UiTextureImport.DailyBonusFolder + "/Card_big_today.png");
            // the HUD as in the sandbox (the user, 2026-12-11): its menu, settings, home and heart glyphs
            art.menuGlyph = MiniSprite(glyphs + "/Hud_Menu.png");
            art.settingsGlyph = MiniSprite(glyphs + "/Hud_Settings.png");
            art.homeGlyph = MiniSprite(glyphs + "/Hud_Home.png");
            art.tutHand = MiniSprite(mini + "/Tut_Hand.png");
            art.tutHole = MiniSprite(mini + "/Tut_Hole.png");
            art.tutRing = MiniSprite(mini + "/Tut_Ring.png");
            art.tutHoleRect = MiniSprite(mini + "/Tut_HoleRect.png");
            art.tutRingRect = MiniSprite(mini + "/Tut_RingRect.png");
            art.heart = MiniSprite(glyphs + "/Hud_Heart.png");
            art.towers = new[]
            {
                MiniSprite(mini + "/Tower_Archer.png"), MiniSprite(mini + "/Tower_Cannon.png"),
                MiniSprite(mini + "/Tower_Mage.png"), MiniSprite(mini + "/Tower_Ballista.png"),
            };
            // the mini-games picker's cards (Tools/minigame/picker_cards.py, the user 2026-12-12)
            art.gameCards = new[]
            {
                MiniSprite(mini + "/Card_td.jpg"), MiniSprite(mini + "/Card_m3.jpg"),
                MiniSprite(mini + "/Card_sea.jpg"), MiniSprite(mini + "/Card_pairs.jpg"),
            };
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
        }

        private static Material TransparentMaterial(string name, Color color)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            Directory.CreateDirectory(MaterialsFolder);
            DeleteIfExists(path);
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void BuildTowerDefenseScene()
        {
            BuildMiniGameArt();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGO = new GameObject("Main Camera", typeof(Camera));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.95f);
            camGO.AddComponent<AudioListener>();
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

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

            // the game's settings card (the HUD menu's «Настройки», the user 2026-12-11), on its own canvas over the HUD
            var settingsCanvas = new GameObject("SettingsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var settingsC = settingsCanvas.GetComponent<Canvas>();
            settingsC.renderMode = RenderMode.ScreenSpaceOverlay;
            settingsC.sortingOrder = 20;
            ConfigureScaler(settingsCanvas.GetComponent<CanvasScaler>());
            var settingsPanel = BuildSettingsPanel(settingsCanvas.transform, CreatePanelSprite(), null);
            ApplyTheme(settingsCanvas.transform);

            var game = new GameObject("TowerDefense").AddComponent<TowerDefenseGame>();
            var so = new SerializedObject(game);
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            // the five boards, one picked at random each run (Tools/minigame/td_board.py)
            var boardList = so.FindProperty("boards");
            boardList.arraySize = 5;
            for (var b = 0; b < 5; b++)
                boardList.GetArrayElementAtIndex(b).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/_Project/MiniGame/TdBoard{b + 1}.json");
            void Models(string field, string[] files)
            {
                var p = so.FindProperty(field);
                p.arraySize = files.Length;
                for (var i = 0; i < files.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = MiniModel(files[i]);
            }
            Models("ruinModels", new[] { $"{MiniGameModels}/TdRuin-1.fbx", $"{MiniGameModels}/TdRuin-2.fbx", $"{MiniGameModels}/TdRuin-3.fbx" });
            var towers = new string[12];
            var kinds = new[] { "Archer", "Cannon", "Mage", "Ballista" };
            for (var k = 0; k < 4; k++)
                for (var l = 1; l <= 3; l++) towers[k * 3 + l - 1] = $"{MiniGameModels}/Td{kinds[k]}-lvl{l}.fbx";
            Models("towerModels", towers);
            // the cannon's and the ballista's turning tops (td_export.py), the other kinds have none
            var tops = so.FindProperty("towerTops");
            tops.arraySize = 12;
            var topYaw = so.FindProperty("towerTopYaw");
            topYaw.arraySize = 12;
            var muzzle = so.FindProperty("towerMuzzle");
            muzzle.arraySize = 12;
            for (var k = 0; k < 4; k++)
                for (var l = 1; l <= 3; l++)
                {
                    var top = k == 1 || k == 3 ? MiniModel($"{MiniGameModels}/Td{kinds[k]}Top-lvl{l}.fbx") : null;
                    tops.GetArrayElementAtIndex(k * 3 + l - 1).objectReferenceValue = top;
                    var yaw = 0f;
                    var tip = top != null ? Muzzle(top, out yaw) : Vector3.zero;
                    topYaw.GetArrayElementAtIndex(k * 3 + l - 1).floatValue = top != null ? yaw : 0f;
                    muzzle.GetArrayElementAtIndex(k * 3 + l - 1).vector3Value = tip;
                }
            Models("mountainModels", new[] { $"{MiniGameModels}/TdMountain-1.fbx", $"{MiniGameModels}/TdMountain-2.fbx", $"{MiniGameModels}/TdMountain-3.fbx" });
            so.FindProperty("firModel").objectReferenceValue = MiniModel($"{MiniGameModels}/TdFir.fbx");
            so.FindProperty("leafyModel").objectReferenceValue = MiniModel($"{MiniGameModels}/TdLeafy.fbx");
            so.FindProperty("bushModel").objectReferenceValue = MiniModel($"{MiniGameModels}/TdBush.fbx");
            // the portal's life: the sandbox's own materials (made by SetupProjectOrcs, which runs earlier)
            so.FindProperty("portalVortexMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PortalVortex.mat");
            so.FindProperty("portalRunesMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PortalRunes.mat");
            so.FindProperty("portalHaloMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PortalHalo.mat");
            so.FindProperty("portalModel").objectReferenceValue = MiniModel("Assets/_Project/Models/Orcs/OrcPortal1-lvl1.fbx");
            so.FindProperty("hallModel").objectReferenceValue = HallWithoutLawn(MiniModel("Assets/_Project/Models/Buildings/Castle1-lvl1.fbx"));
            Models("orcModels", new[]
            {
                "Assets/_Project/Models/Orcs/OrcGrunt.fbx", "Assets/_Project/Models/Orcs/OrcThrower.fbx",
                "Assets/_Project/Models/Orcs/OrcBrute.fbx", "Assets/_Project/Models/Orcs/OrcChief.fbx",
            });
            so.FindProperty("groundMaterial").objectReferenceValue = CreateLitMaterial("TdGround", new Color(0.36f, 0.6f, 0.2f));
            so.FindProperty("roadMaterial").objectReferenceValue = CreateLitMaterial("TdRoad", new Color(0.8f, 0.66f, 0.44f));
            // the sandbox's living water and the maps' terrain palette (the user, 2026-12-10: water and ground as in the sandbox)
            so.FindProperty("waterMaterial").objectReferenceValue = CrystalMaterial("TdWaterLiving", "CityBuilder/MoatWater", null);
            so.FindProperty("terrainMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ModelImportDefaults.TerrainPaletteMaterialPath);
            so.FindProperty("roadEdgeMaterial").objectReferenceValue = CreateLitMaterial("TdRoadEdge", new Color(0.58f, 0.44f, 0.27f));
            so.FindProperty("lightningMaterial").objectReferenceValue = TransparentMaterial("TdLightning", new Color(0.45f, 0.85f, 1f, 1f));
            so.FindProperty("rangeMaterial").objectReferenceValue = TransparentMaterial("TdRange", new Color(1f, 1f, 1f, 0.22f));
            var shots = so.FindProperty("shotMaterials");
            shots.arraySize = 4;
            shots.GetArrayElementAtIndex(0).objectReferenceValue = CreateLitMaterial("TdShotArrow", new Color(0.45f, 0.28f, 0.14f));
            shots.GetArrayElementAtIndex(1).objectReferenceValue = CreateLitMaterial("TdShotBall", new Color(0.1f, 0.1f, 0.13f));
            var magic = CreateLitMaterial("TdShotMagic", new Color(0.4f, 0.85f, 1f));
            magic.EnableKeyword("_EMISSION");
            magic.SetColor("_EmissionColor", new Color(0.3f, 0.75f, 1f) * 2f);
            EditorUtility.SetDirty(magic);
            shots.GetArrayElementAtIndex(2).objectReferenceValue = magic;
            shots.GetArrayElementAtIndex(3).objectReferenceValue = CreateLitMaterial("TdShotBolt", new Color(0.62f, 0.42f, 0.22f));
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(ScenesFolder);
            DeleteIfExists(TowerDefenseScenePath);
            EditorSceneManager.SaveScene(scene, TowerDefenseScenePath);
        }
    }
}
