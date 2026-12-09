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
    /// The game scene: BuildCityScene wires every manager, the map, the camera, the cheats, the ore
    /// veins and the harvest-bar skin.
    /// </summary>
    public static partial class SetupProject
    {
        private static void BuildCityScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Building data/prefab assets are created here, after the scene switch above, so no
            // further NewScene() call happens before they're consumed below. EditorSceneManager.
            // NewScene() unloads objects that aren't rooted in the new scene yet, which silently
            // turns freshly created ScriptableObject asset references stale (Unity "fake null").
            var trimMaterial = CreateLitMaterial("Trim", new Color(0.14f, 0.11f, 0.08f));
            var doorMaterial = CreateLitMaterial("Door", new Color(0.32f, 0.18f, 0.09f));
            var windowMaterial = CreateLitMaterial("Window", new Color(0.88f, 0.78f, 0.48f));

            // Only shape below: every number these buildings are balanced on -- cost, health,
            // production, defence, upgrades, prerequisites -- comes from the balance sheet's
            // buildings tab, looked up by the id in the first argument (see ApplyBalance).
            var houseData = CreateBuildingData(
                "Hovel", new Vector2Int(2, 2), height: 2.4f,
                wallColor: new Color(0.75f, 0.55f, 0.35f), roofColor: new Color(0.25f, 0.45f, 0.65f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                hasChimney: true);

            var cottageData = CreateBuildingData(
                "Cottage", new Vector2Int(2, 2), height: 3f,
                wallColor: new Color(0.62f, 0.42f, 0.55f), roofColor: new Color(0.3f, 0.2f, 0.4f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                hasChimney: true);

            // The third rung of the housing ladder: Лачуга -> Коттедж -> Поместье, told apart by
            // size and height rather than by any ornament -- a manor is a bigger house.
            var manorData = CreateBuildingData(
                "Manor", new Vector2Int(3, 3), height: 3.8f,
                wallColor: new Color(0.78f, 0.72f, 0.6f), roofColor: new Color(0.35f, 0.28f, 0.42f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                hasChimney: true);

            // Decorations, and the town square people gather on. They cost something, they stand
            // somewhere, and (bar the happiness they carry) that is all they do -- but a town of
            // nothing but workshops does not look like a town.
            var townSquareData = CreateBuildingData(
                "TownSquare", new Vector2Int(2, 2), height: 1f,
                wallColor: new Color(0.62f, 0.6f, 0.56f), roofColor: new Color(0.5f, 0.48f, 0.45f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Fountain);

            var flagData = CreateBuildingData(
                "Flag", new Vector2Int(1, 1), height: 2.4f,
                wallColor: new Color(0.6f, 0.58f, 0.54f), roofColor: new Color(0.45f, 0.32f, 0.18f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.FlagPole);

            var decTreeData = CreateBuildingData(
                "DecTree", new Vector2Int(1, 1), height: 2.6f,
                wallColor: new Color(0.42f, 0.5f, 0.34f), roofColor: new Color(0.36f, 0.44f, 0.3f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Tree);

            var decBushData = CreateBuildingData(
                "DecBush", new Vector2Int(1, 1), height: 0.9f,
                wallColor: new Color(0.44f, 0.5f, 0.36f), roofColor: new Color(0.38f, 0.46f, 0.32f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Bush);

            var decGardenData = CreateBuildingData(
                "DecGarden", new Vector2Int(3, 1), height: 0.6f,
                wallColor: new Color(0.5f, 0.55f, 0.4f), roofColor: new Color(0.46f, 0.52f, 0.36f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.GardenBeds);

            // The one building whose loss ends the game, so it is the one silhouette that has to be
            // findable from anywhere on the map: a walled base with a keep and a banner over it.
            var townHallData = CreateBuildingData(
                BuildingIds.TownHall, new Vector2Int(5, 5), height: 4.4f,
                wallColor: new Color(0.5f, 0.48f, 0.44f), roofColor: new Color(0.42f, 0.24f, 0.22f),
                style: BuildingStyle.Fortification, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Keep);

            var fishermanHutData = CreateBuildingData(
                "FisherHut", new Vector2Int(1, 1), height: 2f,
                wallColor: new Color(0.55f, 0.52f, 0.45f), roofColor: new Color(0.2f, 0.5f, 0.55f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.DryingRacks);

            var farmData = CreateBuildingData(
                "Farm", new Vector2Int(1, 1), height: 1.9f,
                wallColor: new Color(0.68f, 0.55f, 0.3f), roofColor: new Color(0.42f, 0.58f, 0.24f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Field);

            var lumberjackData = CreateBuildingData(
                "Sawmill", new Vector2Int(2, 2), height: 2.4f,
                wallColor: new Color(0.45f, 0.3f, 0.18f), roofColor: new Color(0.32f, 0.22f, 0.13f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.LogPile);

            var quarryData = CreateBuildingData(
                "Quarry", new Vector2Int(2, 2), height: 2f,
                wallColor: new Color(0.55f, 0.53f, 0.48f), roofColor: new Color(0.3f, 0.29f, 0.27f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.StoneYard);

            // All four mines share the pit-head frame and are told apart by what comes out of the
            // ground: the ore heap and the walls carry the metal's own colour.
            var mineData = CreateBuildingData(
                "IronMine", new Vector2Int(2, 2), height: 2.2f,
                wallColor: new Color(0.4f, 0.38f, 0.36f), roofColor: new Color(0.5f, 0.5f, 0.56f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Headframe);

            var coalMineData = CreateBuildingData(
                "CoalMine", new Vector2Int(2, 2), height: 2.2f,
                wallColor: new Color(0.3f, 0.28f, 0.27f), roofColor: new Color(0.14f, 0.14f, 0.15f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Headframe);

            var towerData = CreateBuildingData(
                "Tower", new Vector2Int(1, 1), height: 4.2f,
                wallColor: new Color(0.4f, 0.38f, 0.34f), roofColor: new Color(0.42f, 0.24f, 0.22f),
                style: BuildingStyle.Tower, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                connectsToFences: true);

            var barracksData = CreateBuildingData(
                "Barracks", new Vector2Int(3, 3), height: 2.8f,
                wallColor: new Color(0.5f, 0.48f, 0.44f), roofColor: new Color(0.42f, 0.24f, 0.22f),
                style: BuildingStyle.Fortification, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Banner);

            // the Мастерская (the user, 2026-11-05): builds the siege machines; 3x3, model Tools/blender/workshop1*.py
            var workshopData = CreateBuildingData(
                BuildingIds.Workshop, new Vector2Int(3, 3), height: 2.4f,
                wallColor: new Color(0.55f, 0.45f, 0.34f), roofColor: new Color(0.24f, 0.36f, 0.62f),
                style: BuildingStyle.Fortification, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Banner);

            // the Конюшня (the user, 2026-11-05): hires the knights; 3x3 like the Barracks, model Tools/blender/stable1*.py
            var stableData = CreateBuildingData(
                BuildingIds.Stable, new Vector2Int(3, 3), height: 2.2f,
                wallColor: new Color(0.6f, 0.52f, 0.4f), roofColor: new Color(0.24f, 0.36f, 0.62f),
                style: BuildingStyle.Fortification, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Banner);

            // Towers and gates stand IN the fence line rather than beside it: connectsToFences
            // registers their cells with FenceNetwork, so the segments either side shape themselves
            // as if the line ran straight through. A gate is built on the flat shell rather than the
            // fortified one on purpose -- it has to read as something you can walk through.
            var gateData = CreateBuildingData(
                "Gate", new Vector2Int(1, 1), height: 2.2f,
                wallColor: new Color(0.4f, 0.38f, 0.34f), roofColor: new Color(0.34f, 0.32f, 0.3f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                connectsToFences: true, motif: BuildingMotif.Archway);

            // The second tier of the defensive line. Separate buildings, not upgrade levels -- the
            // taxonomy treats them that way, and each still has its own three levels on top.
            var fortifiedTowerData = CreateBuildingData(
                "FortifiedTower", new Vector2Int(2, 2), height: 5f,
                wallColor: new Color(0.46f, 0.45f, 0.42f), roofColor: new Color(0.42f, 0.24f, 0.22f),
                style: BuildingStyle.Tower, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                connectsToFences: true, motif: BuildingMotif.Banner);

            var fortifiedGateData = CreateBuildingData(
                "FortifiedGate", new Vector2Int(1, 3), height: 2.8f,
                wallColor: new Color(0.44f, 0.42f, 0.4f), roofColor: new Color(0.34f, 0.32f, 0.3f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                connectsToFences: true, motif: BuildingMotif.Archway);
            // its end walls turn toward a fence meeting them from the side (the user, 2026-10-25)
            AddGateArms(fortifiedGateData);

            // One storehouse per resource family, so every group has somewhere to go -- what each
            // one holds is the storage_group column, not anything decided here. A store is a wide
            // double door and no windows; a granary is bins; a treasury is a strongbox behind walls.
            var warehouseData = CreateBuildingData(
                "Warehouse", new Vector2Int(2, 2), height: 2.6f,
                wallColor: new Color(0.58f, 0.46f, 0.3f), roofColor: new Color(0.36f, 0.3f, 0.24f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.BarnDoors);

            var barnData = CreateBuildingData(
                "Barn", new Vector2Int(1, 1), height: 2.4f,
                wallColor: new Color(0.7f, 0.5f, 0.28f), roofColor: new Color(0.5f, 0.36f, 0.2f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.BarnDoors);

            var treasuryData = CreateBuildingData(
                "Treasury", new Vector2Int(3, 2), height: 2.4f,
                wallColor: new Color(0.5f, 0.48f, 0.44f), roofColor: new Color(0.72f, 0.6f, 0.24f),
                style: BuildingStyle.Fortification, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Vault);

            // The second tier of each storehouse. Nothing new mechanically -- storage_group and
            // storage_capacity already do all of it -- so what these add is the reason to keep
            // building outward once the first three are full. Each needs its smaller version
            // standing first (the requires column), which is also what keeps them out of the
            // opening minutes of a game.
            var bigWarehouseData = CreateBuildingData(
                "BigWarehouse", new Vector2Int(3, 3), height: 3.2f,
                wallColor: new Color(0.52f, 0.41f, 0.27f), roofColor: new Color(0.3f, 0.25f, 0.2f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.BarnDoors);

            var bigBarnData = CreateBuildingData(
                "BigBarn", new Vector2Int(2, 2), height: 3.4f,
                wallColor: new Color(0.66f, 0.45f, 0.24f), roofColor: new Color(0.45f, 0.31f, 0.17f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.BarnDoors);

            var bigTreasuryData = CreateBuildingData(
                "BigTreasury", new Vector2Int(4, 3), height: 3f,
                wallColor: new Color(0.46f, 0.44f, 0.41f), roofColor: new Color(0.78f, 0.66f, 0.28f),
                style: BuildingStyle.Fortification, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                motif: BuildingMotif.Vault);

            // Two models, one prefab: a fence segment shows the straight run or the corner depending
            // on the neighbours it finds (see FenceShape), and neither is a separate building.
            var fenceData = CreateFenceBuildingData("Fence", trimMaterial);

            // the Moat (Tools/blender/moat.py, the user 2026-11-02): water laid cell by cell like a fence
            var moatData = CreateBuildingData(
                Moat.Id, new Vector2Int(1, 1), height: 0.1f,
                wallColor: new Color(0.3f, 0.55f, 0.75f), roofColor: new Color(0.4f, 0.4f, 0.4f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                keepSelectedAfterPlacement: true);

            var roadData = CreateBuildingData(
                "Road", new Vector2Int(1, 1), height: 0.05f,
                wallColor: new Color(0.32f, 0.32f, 0.34f), roofColor: new Color(0.85f, 0.75f, 0.3f),
                style: BuildingStyle.Road, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                isRoad: true, keepSelectedAfterPlacement: true);

            // the Square (Tools/blender/square.py, the user 2026-11-03): a 2x2 road in the Decorations
            var squareData = CreateBuildingData(
                "Square", new Vector2Int(2, 2), height: 0.05f,
                wallColor: new Color(0.32f, 0.32f, 0.34f), roofColor: new Color(0.85f, 0.75f, 0.3f),
                style: BuildingStyle.Road, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                isRoad: true);

            var bridgeData = CreateBuildingData(
                "Bridge", new Vector2Int(1, 1), height: 0.05f,
                wallColor: new Color(0.5f, 0.35f, 0.2f), roofColor: new Color(0.36f, 0.24f, 0.13f),
                style: BuildingStyle.Road, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                isRoad: true, keepSelectedAfterPlacement: true, isWaterCategory: true,
                // The whole point of a bridge: it's the only building that makes previously
                // uncrossable terrain walkable (see BuildingData.providesWalkableSurface).
                providesWalkableSurface: true);

            // the Drawbridge (Tools/blender/crossings.py, the user 2026-11-02): 1x2 over a moat or
            // shallow water, a gate -- allies through, enemies break it -- its leaves rise at orcs
            var drawbridgeData = CreateBuildingData(
                "Drawbridge", new Vector2Int(1, 2), height: 0.6f,
                wallColor: new Color(0.5f, 0.35f, 0.2f), roofColor: new Color(0.36f, 0.24f, 0.13f),
                style: BuildingStyle.Plot, trimMaterial: trimMaterial, windowMaterial: windowMaterial,
                isWaterCategory: true, providesWalkableSurface: true);

            var waterMillData = CreateWaterBuildingData(
                "WaterMill", new Vector2Int(2, 2),
                deckColor: new Color(0.5f, 0.4f, 0.28f), accentColor: new Color(0.35f, 0.24f, 0.14f),
                addWheel: true);

            var dockData = CreateWaterBuildingData(
                "Dock", new Vector2Int(2, 2),
                deckColor: new Color(0.55f, 0.4f, 0.24f), accentColor: new Color(0.68f, 0.5f, 0.3f),
                addCrates: true);

            // Buildings whose models arrived ahead of their mechanics. They can be placed, they
            // cost what the sheet says and they do nothing whatsoever -- no production, no storage,
            // no defence, no workers. Each is waiting on a system that does not exist yet
            // (processing chains, fire, illness, happiness, soldier upgrades), and the balance row
            // for each says so in its comment. They are in the game because a town that can only
            // build the implemented half of the design does not look like the design.
            var shellBuildings = new List<BuildingData>();
            foreach (var shell in new[]
            {
                ("Granary", new Vector2Int(2, 1), 2.6f, new Color(0.68f, 0.56f, 0.34f), new Color(0.45f, 0.35f, 0.22f), BuildingStyle.Hut, BuildingMotif.Silo),
                ("BigGranary", new Vector2Int(3, 2), 3.2f, new Color(0.64f, 0.52f, 0.3f), new Color(0.4f, 0.31f, 0.2f), BuildingStyle.Hut, BuildingMotif.Silo),
                ("Baker", new Vector2Int(1, 2), 2.4f, new Color(0.8f, 0.66f, 0.46f), new Color(0.5f, 0.3f, 0.2f), BuildingStyle.Hut, BuildingMotif.Stack),
                ("Windmill", new Vector2Int(2, 2), 3.4f, new Color(0.75f, 0.72f, 0.64f), new Color(0.42f, 0.34f, 0.24f), BuildingStyle.Hut, BuildingMotif.Sails),
                ("Smokehouse", new Vector2Int(1, 2), 2.4f, new Color(0.5f, 0.4f, 0.32f), new Color(0.3f, 0.24f, 0.2f), BuildingStyle.Hut, BuildingMotif.Stack),
                ("PigFarm", new Vector2Int(3, 4), 1.9f, new Color(0.72f, 0.6f, 0.5f), new Color(0.45f, 0.36f, 0.26f), BuildingStyle.Hut, BuildingMotif.Pen),
                ("Orchard", new Vector2Int(3, 3), 2.6f, new Color(0.46f, 0.5f, 0.32f), new Color(0.4f, 0.46f, 0.28f), BuildingStyle.Plot, BuildingMotif.Orchard),
                ("Smelter", new Vector2Int(2, 3), 2.8f, new Color(0.42f, 0.4f, 0.38f), new Color(0.28f, 0.26f, 0.25f), BuildingStyle.Hut, BuildingMotif.Stack),
                ("CopperMine", new Vector2Int(2, 2), 2.2f, new Color(0.55f, 0.4f, 0.3f), new Color(0.5f, 0.5f, 0.55f), BuildingStyle.Hut, BuildingMotif.Headframe),
                ("GoldMine", new Vector2Int(2, 2), 2.2f, new Color(0.6f, 0.55f, 0.35f), new Color(0.5f, 0.5f, 0.55f), BuildingStyle.Hut, BuildingMotif.Headframe),
                ("Laboratory", new Vector2Int(4, 4), 3f, new Color(0.55f, 0.5f, 0.6f), new Color(0.3f, 0.28f, 0.4f), BuildingStyle.Hut, BuildingMotif.Dome),
                ("HealerHouse", new Vector2Int(2, 4), 2.6f, new Color(0.86f, 0.84f, 0.8f), new Color(0.6f, 0.25f, 0.22f), BuildingStyle.Hut, BuildingMotif.Cross),
                ("FireBrigade", new Vector2Int(2, 2), 2.6f, new Color(0.7f, 0.3f, 0.24f), new Color(0.35f, 0.3f, 0.28f), BuildingStyle.Hut, BuildingMotif.HoseTower),
                ("Well", new Vector2Int(1, 1), 1.4f, new Color(0.55f, 0.53f, 0.5f), new Color(0.45f, 0.43f, 0.4f), BuildingStyle.Plot, BuildingMotif.WellHead),
                ("Church", new Vector2Int(3, 3), 3.4f, new Color(0.82f, 0.8f, 0.76f), new Color(0.35f, 0.4f, 0.5f), BuildingStyle.Hut, BuildingMotif.Spire),
                ("Tavern", new Vector2Int(2, 1), 2.6f, new Color(0.66f, 0.48f, 0.3f), new Color(0.4f, 0.28f, 0.18f), BuildingStyle.Hut, BuildingMotif.TavernSign),
                ("Theater", new Vector2Int(4, 4), 3.2f, new Color(0.78f, 0.74f, 0.66f), new Color(0.5f, 0.34f, 0.3f), BuildingStyle.Hut, BuildingMotif.Colonnade),
                // the Tax House (Tools/blender/taxhouse.py, the user 2026-11-02): +tax a citizen per level, levels for crystals
                ("TaxHouse", new Vector2Int(2, 2), 3f, new Color(0.8f, 0.74f, 0.6f), new Color(0.75f, 0.3f, 0.24f), BuildingStyle.Hut, BuildingMotif.Vault),
                // the Diplomacy Hall (Tools/blender/diplomacyhall1.py, the user 2026-11-03): relations with the bot
                ("DiplomacyHall", new Vector2Int(4, 4), 2.8f, new Color(0.95f, 0.94f, 0.9f), new Color(0.25f, 0.43f, 0.85f), BuildingStyle.Hut, BuildingMotif.Colonnade),
                // the Кладбище (Tools/blender/cemetery1.py, the user 2026-11-13): takes the island's dead, graves appear on it
                ("Cemetery", new Vector2Int(2, 2), 1f, new Color(0.45f, 0.62f, 0.3f), new Color(0.4f, 0.27f, 0.16f), BuildingStyle.Plot, BuildingMotif.Cross),
                // the paid Рудник кристаллов (Tools/blender/crystalmine1.py, the user 2026-11-14): mines crystals into its store
                ("CrystalMine", new Vector2Int(2, 2), 1.8f, new Color(0.62f, 0.6f, 0.58f), new Color(0.49f, 0.34f, 0.85f), BuildingStyle.Hut, BuildingMotif.Headframe),
                // the Хижина охотника (Tools/blender/hunterhut1.py, the user 2026-11-21): hunters for the herds (Maps.Hunting)
                ("HunterHut", new Vector2Int(1, 1), 2f, new Color(0.55f, 0.4f, 0.26f), new Color(0.78f, 0.66f, 0.36f), BuildingStyle.Hut, BuildingMotif.Stack),
                // the Дом строителя (Tools/blender/builderhouse1.py, the user 2026-12-09): builders mend buildings (Buildings.Builders)
                ("BuilderHouse", new Vector2Int(1, 1), 2f, new Color(0.82f, 0.8f, 0.74f), new Color(0.85f, 0.42f, 0.2f), BuildingStyle.Hut, BuildingMotif.Stack),
                ("Colosseum", new Vector2Int(4, 6), 3.6f, new Color(0.72f, 0.68f, 0.6f), new Color(0.5f, 0.47f, 0.42f), BuildingStyle.Plot, BuildingMotif.Arena),
            })
            {
                shellBuildings.Add(CreateBuildingData(
                    shell.Item1, shell.Item2, height: shell.Item3,
                    wallColor: shell.Item4, roofColor: shell.Item5,
                    style: shell.Item6, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                    motif: shell.Item7));
            }

            // the archipelago's Shipyard (Tools/blender/ships.py): out over the water by a shore
            var shipyardData = CreateBuildingData(
                Ships.ShipManager.ShipyardId, new Vector2Int(3, 4), height: 2.4f,
                wallColor: new Color(0.5f, 0.36f, 0.22f), roofColor: new Color(0.3f, 0.2f, 0.12f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial,
                isWaterCategory: true);

            // the archipelago's lighthouse (Tools/blender/ships.py): a land building, at the shore only
            var lighthouseData = CreateBuildingData(
                Ships.LighthouseAim.BuildingId, new Vector2Int(2, 2), height: 5f,
                wallColor: new Color(0.95f, 0.93f, 0.88f), roofColor: new Color(0.25f, 0.25f, 0.3f),
                style: BuildingStyle.Hut, trimMaterial: trimMaterial, doorMaterial: doorMaterial, windowMaterial: windowMaterial);

            var hotbarBuildingData = new List<BuildingData>
            {
                houseData, cottageData, manorData, fishermanHutData, farmData,
                lumberjackData, quarryData, mineData, coalMineData,
                warehouseData, barnData, treasuryData,
                bigWarehouseData, bigBarnData, bigTreasuryData,
                roadData, fenceData, towerData, barracksData, stableData, workshopData, gateData,
                fortifiedTowerData, fortifiedGateData, moatData, drawbridgeData,
                bridgeData, waterMillData, dockData, shipyardData, lighthouseData,
                townSquareData, flagData, decTreeData, decBushData, decGardenData, squareData
            };
            hotbarBuildingData.AddRange(shellBuildings);
            var allBuildingData = new List<BuildingData>(hotbarBuildingData) { townHallData };
            // the Windmill and the Barns are put away (BuildingIds.Hidden): kept as data, off the menu
            hotbarBuildingData.RemoveAll(b => b != null && BuildingIds.Hidden.Contains(b.buildingName));

            ResolveBuildingRequirements(allBuildingData);

            AssetDatabase.SaveAssets();

            // The buildable area matches GridManager's logical grid exactly, but the visible
            // ground extends further out with a decorative forest border around it (see
            // CreateForestBorder), so the map doesn't just stop at a bare edge.
            var groundMaterial = CreateGroundMaterial();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            var groundCellsX = GridCellsX + ForestMarginCells * 2;
            var groundCellsZ = GridCellsZ + ForestMarginCells * 2;
            var groundWidth = groundCellsX * CellSize;
            var groundDepth = groundCellsZ * CellSize;
            ground.transform.localScale = new Vector3(groundWidth / 10f, 1f, groundDepth / 10f);
            ground.transform.position = Vector3.zero; // GroundOrigin is symmetric around world origin
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            // Also handed to MapTerrainGenerator below, so its Forest/Stone resource-node props
            // (trees/rocks) share the exact same materials as the decorative forest border.
            var treeTrunkMaterial = CreateLitMaterial("TreeTrunk", new Color(0.36f, 0.24f, 0.14f));
            var treeCanopyMaterial = CreateLitMaterial("TreeCanopy", new Color(0.16f, 0.38f, 0.18f));
            var rockMaterial = CreateLitMaterial("Rock", new Color(0.55f, 0.53f, 0.48f));

            CreateForestBorder(GridCellsX * CellSize * 0.5f, GridCellsZ * CellSize * 0.5f, groundWidth * 0.5f, groundDepth * 0.5f, treeTrunkMaterial, treeCanopyMaterial);

            var minimapTexture = CreateMinimapCamera();

            var mainCameraGO = GameObject.Find("Main Camera");
            var camera = mainCameraGO.GetComponent<Camera>();

            var rig = new GameObject("CameraRig");
            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(rig.transform, false);
            pivot.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);

            mainCameraGO.transform.SetParent(pivot.transform, false);
            // The zoom distance the game opens on, and it must sit inside RTSCameraController's
            // min/max or the first zoom input snaps the view somewhere the player did not ask for.
            mainCameraGO.transform.localPosition = new Vector3(0f, 0f, -15f);
            mainCameraGO.transform.localRotation = Quaternion.identity;
            rig.transform.position = Vector3.zero;

            var rtsCamera = rig.AddComponent<RTSCameraController>();
            var rigSO = new SerializedObject(rtsCamera);
            rigSO.FindProperty("pivot").objectReferenceValue = pivot.transform;
            rigSO.FindProperty("cameraTransform").objectReferenceValue = mainCameraGO.transform;
            rigSO.FindProperty("targetCamera").objectReferenceValue = camera;
            var boundsMargin = 6f;
            rigSO.FindProperty("panBoundsMin").vector2Value = new Vector2(GroundOrigin.x + boundsMargin, GroundOrigin.z + boundsMargin);
            rigSO.FindProperty("panBoundsMax").vector2Value = new Vector2(-GroundOrigin.x - boundsMargin, -GroundOrigin.z - boundsMargin);
            rigSO.ApplyModifiedPropertiesWithoutUndo();

            var managers = new GameObject("GameManagers");
            managers.AddComponent<FrameRateController>();

            var gridManager = managers.AddComponent<GridManager>();
            var gridSO = new SerializedObject(gridManager);
            gridSO.FindProperty("cellSize").floatValue = CellSize;
            gridSO.FindProperty("originWorldPosition").vector3Value = GroundOrigin;
            gridSO.FindProperty("gridSize").vector2IntValue = new Vector2Int(GridCellsX, GridCellsZ);
            gridSO.FindProperty("groundHeight").floatValue = GroundHeight;
            gridSO.ApplyModifiedPropertiesWithoutUndo();

            // Every world gesture in the game is recognised here and nowhere else -- added before
            // the camera, the placer and the selectors so its Instance exists when they subscribe.
            managers.AddComponent<CityBuilder.InputControl.TouchInputRouter>();

            managers.AddComponent<ResourceManager>();
            managers.AddComponent<RoadNetwork>();
            managers.AddComponent<FenceNetwork>();
            var gameCalendar = managers.AddComponent<GameCalendar>();
            managers.AddComponent<EventLogManager>();

            var placer = managers.AddComponent<BuildingPlacer>();
            var placerSO = new SerializedObject(placer);
            placerSO.FindProperty("targetCamera").objectReferenceValue = camera;
            placerSO.FindProperty("mandatoryFirstBuilding").objectReferenceValue = townHallData;
            placerSO.FindProperty("footingStone").objectReferenceValue = rockMaterial;
            var steps = placerSO.FindProperty("wallSteps");
            var stepNames = new[] { "WallSteps-3-4", "WallSteps-3-5", "WallSteps-4-5" };
            steps.arraySize = stepNames.Length;
            for (var i = 0; i < stepNames.Length; i++)
                steps.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsBuildingsFolder}/{stepNames[i]}.fbx");
            var availableProp = placerSO.FindProperty("availableBuildings");
            availableProp.arraySize = hotbarBuildingData.Count;
            for (var i = 0; i < hotbarBuildingData.Count; i++)
            {
                availableProp.GetArrayElementAtIndex(i).objectReferenceValue = hotbarBuildingData[i];
            }
            placerSO.ApplyModifiedPropertiesWithoutUndo();

            // The placer switches the camera's inertia off while a building is being aimed: a
            // glide after the finger lifts would slide the aim point off the cell just lined up.
            var placerCameraSO = new SerializedObject(placer);
            placerCameraSO.FindProperty("cameraController").objectReferenceValue = rtsCamera;
            placerCameraSO.ApplyModifiedPropertiesWithoutUndo();

            var citizenManager = managers.AddComponent<CitizenManager>();
            var citizenManagerSO = new SerializedObject(citizenManager);
            citizenManagerSO.FindProperty("buildingPlacer").objectReferenceValue = placer;
            citizenManagerSO.ApplyModifiedPropertiesWithoutUndo();

            var settlementTierManager = managers.AddComponent<SettlementTierManager>();
            var settlementTierManagerSO = new SerializedObject(settlementTierManager);
            settlementTierManagerSO.FindProperty("citizenManager").objectReferenceValue = citizenManager;
            settlementTierManagerSO.ApplyModifiedPropertiesWithoutUndo();

            var taxManager = managers.AddComponent<TaxManager>();
            var taxManagerSO = new SerializedObject(taxManager);
            taxManagerSO.FindProperty("citizenManager").objectReferenceValue = citizenManager;
            taxManagerSO.ApplyModifiedPropertiesWithoutUndo();

            // The settlement's daily meal. HappinessManager reads its numbers for two of the five
            // happiness factors, and GameOverManager ends the map when it starves the town out.
            var foodConsumptionManager = managers.AddComponent<FoodConsumptionManager>();
            var foodConsumptionManagerSO = new SerializedObject(foodConsumptionManager);
            foodConsumptionManagerSO.FindProperty("citizenManager").objectReferenceValue = citizenManager;
            foodConsumptionManagerSO.ApplyModifiedPropertiesWithoutUndo();

            // Illness, on the same daily clock as the meal above and reading it: hunger is half of
            // why people fall ill, and a well being out of reach is the other half.
            var sicknessManager = managers.AddComponent<CityBuilder.Citizens.SicknessManager>();
            var sicknessManagerSO = new SerializedObject(sicknessManager);
            sicknessManagerSO.FindProperty("citizenManager").objectReferenceValue = citizenManager;
            sicknessManagerSO.ApplyModifiedPropertiesWithoutUndo();

            // the bot kingdom's castle on the archipelago's bot island, from the base editor's blueprint (the user, 2026-11-03)
            var botKingdom = managers.AddComponent<Bot.BotKingdom>();
            var botSo = new SerializedObject(botKingdom);
            // four town templates, one per map seed (the user, 2026-11-05: Design/bot_town_a..d.py)
            var botTemplates = botSo.FindProperty("blueprints");
            var templateNames = new[] { "BotTownA", "BotTownB", "BotTownC", "BotTownD" };
            botTemplates.arraySize = templateNames.Length;
            for (var k = 0; k < templateNames.Length; k++)
                botTemplates.GetArrayElementAtIndex(k).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/_Project/Bot/{templateNames[k]}.json");
            botSo.FindProperty("buildingsPalette").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ModelImportDefaults.PaletteMaterialPath);
            botSo.FindProperty("botPalette").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ModelImportDefaults.BotPaletteMaterialPath);
            botSo.FindProperty("figures").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ModelImportDefaults.SeasonPalettesFolder + "Figures.mat");
            botSo.FindProperty("botKingPalette").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ModelImportDefaults.BotKingPaletteMaterialPath);
            botSo.ApplyModifiedPropertiesWithoutUndo();
            // Fires. No wiring: it finds what is standing, what is burning and who can reach it by
            // scanning, once a game day, and every number it needs is in the sheet.
            var fireManager = managers.AddComponent<FireManager>();

            var happinessManager = managers.AddComponent<HappinessManager>();

            // Where the people come from in both modes since 2026-10-25: the houses make them
            // (migration no longer moves anyone); and the heroes, bought in the Town Hall.
            managers.AddComponent<HousePeople>();
            managers.AddComponent<CityBuilder.Combat.HeroRoster>();
            // gift bubbles over houses the decor reaches (the user, 2026-11-12; DecorBonus, sheet decor_*)
            var decorGifts = managers.AddComponent<CityBuilder.UI.DecorGifts>();
            var decorGiftsSO = new SerializedObject(decorGifts);
            decorGiftsSO.FindProperty("coinIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(UiTextureImport.IconsFolder + "/Res_Coins.png");
            decorGiftsSO.FindProperty("crystalIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(UiTextureImport.IconsFolder + "/Res_UpgradeCrystal.png");
            decorGiftsSO.ApplyModifiedPropertiesWithoutUndo();
            // the paid Crystal Mine's store and its crystal to tap (the user, 2026-11-14; sheet crystal_mine_*)
            var crystalMines = managers.AddComponent<CityBuilder.UI.CrystalMines>();
            var crystalMinesSO = new SerializedObject(crystalMines);
            crystalMinesSO.FindProperty("crystalIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(UiTextureImport.IconsFolder + "/Res_UpgradeCrystal.png");
            crystalMinesSO.ApplyModifiedPropertiesWithoutUndo();
            // a bubble over the Laboratory while a research runs (the user, 2026-12-09)
            var labBubble = managers.AddComponent<CityBuilder.UI.LabBubble>();
            var labBubbleSO = new SerializedObject(labBubble);
            labBubbleSO.FindProperty("labIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(UiTextureImport.IconsFolder + "/Laboratory.png");
            labBubbleSO.ApplyModifiedPropertiesWithoutUndo();

            // What contentment is finally FOR: it sets how fast people find their way here, or
            // away. Needs the placer as well as the citizens, because the settling-in grace period
            // starts when the Town Hall is placed rather than when the scene loads.
            var migrationManager = managers.AddComponent<MigrationManager>();
            var migrationManagerSO = new SerializedObject(migrationManager);
            migrationManagerSO.FindProperty("citizenManager").objectReferenceValue = citizenManager;
            migrationManagerSO.FindProperty("buildingPlacer").objectReferenceValue = placer;
            migrationManagerSO.ApplyModifiedPropertiesWithoutUndo();

            managers.AddComponent<GameOverManager>();

            // No wiring: raids are sized and paced against the player's progression score rather
            // than the calendar (see PlayerProgression), so the raid clock stopped needing the day
            // count the moment that changed.
            var raidManager = managers.AddComponent<OrcRaidManager>();
            WireOrcModels(raidManager);

            // The player's side of the war: recruitment, groups and the daily upkeep charge (hence
            // the calendar reference, same as the raid clock's).
            var armyManager = managers.AddComponent<ArmyManager>();
            var armyManagerSO = new SerializedObject(armyManager);
            armyManagerSO.FindProperty("gameCalendar").objectReferenceValue = gameCalendar;
            var kingModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Heroes/HeroKing.fbx");
            if (kingModel == null) Debug.LogWarning("[SetupProject] Models/Heroes/HeroKing.fbx is missing -- run Tools/blender/export_fbx.py. The King falls back to cubes.");
            armyManagerSO.FindProperty("kingModel").objectReferenceValue = kingModel;
            // the heroes bought in an Invasion run's castle (Tools/blender/heroes2.py)
            armyManagerSO.FindProperty("queenModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Heroes/HeroQueen.fbx");
            armyManagerSO.FindProperty("captainModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Heroes/HeroCaptain.fbx");
            // the dungeon's gnome hirelings (Tools/blender/gnomes.py), in SoldierType order
            var gnomes = armyManagerSO.FindProperty("hirelingModels");
            var gnomeFiles = new[] { "GnomeMiner", "GnomeCrossbow", "GnomeGuardian" };
            gnomes.arraySize = gnomeFiles.Length;
            for (var i = 0; i < gnomeFiles.Length; i++)
            {
                var gnome = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Monsters/{gnomeFiles[i]}.fbx");
                if (gnome == null) Debug.LogWarning($"[SetupProject] Models/Monsters/{gnomeFiles[i]}.fbx is missing -- run Tools/blender/export_fbx.py. That gnome falls back to cubes.");
                gnomes.GetArrayElementAtIndex(i).objectReferenceValue = gnome;
            }
            // the army (Tools/blender/soldiers.py), in SoldierType order, a look per researched level
            var soldierModels = armyManagerSO.FindProperty("soldierModels");
            // indexed by SoldierType; the heroes and the gnomes (4-9) have models of their own -- null here.
            // The roster widening's crossbowman, knight, monk (10-12): Tools/blender/soldiers_new_drafts.py
            var soldierNames = new[] { "SoldierMilitia", "SoldierSpearman", "SoldierArcher", "SoldierManAtArms", null, null, null, null, null, null,
                "SoldierCrossbow", "SoldierKnight", "SoldierMonk",
                // the Workshop's machines (13-16), one look for every level: Tools/blender/siege_drafts.py
                "SiegeRam", "SiegeBallista", "SiegeCatapult", "SiegeTower" };
            soldierModels.arraySize = soldierNames.Length * ArmyManager.SoldierLooks;
            for (var i = 0; i < soldierNames.Length; i++)
            for (var level = 1; level <= ArmyManager.SoldierLooks; level++)
            {
                if (soldierNames[i] == null) continue;
                var file = level == 1 ? soldierNames[i] : $"{soldierNames[i]}-lvl{level}";
                soldierModels.GetArrayElementAtIndex(i * ArmyManager.SoldierLooks + level - 1).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Soldiers/{file}.fbx");
            }
            armyManagerSO.ApplyModifiedPropertiesWithoutUndo();

            // The Invasion mode: idle in a sandbox game; in a run started from the menu's «В бой»
            // it switches off what a run does not have -- the sandbox's raids, illness, fires,
            // food, taxes, contentment and migration (its people come from its houses) -- and sets
            // the run up.
            // the background music by mode: tutorial, sandbox, invasion (+ its waves); silent in the campaign
            BuildMusicPlayer(MusicPlayer.Place.Game);
            var invasionMode = managers.AddComponent<CityBuilder.Invasion.InvasionMode>();
            var invasionModeSO = new SerializedObject(invasionMode);
            invasionModeSO.FindProperty("buildingPlacer").objectReferenceValue = placer;
            invasionModeSO.FindProperty("shrineModel").objectReferenceValue = LoadWild("WildShrine");
            // the New Year map's tree, snowman and gift boxes (Tools/blender/newyear.py)
            GameObject LoadNewYear(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Buildings/{name}.fbx");
            invasionModeSO.FindProperty("newYearTreeModel").objectReferenceValue = LoadNewYear("NYTree");
            invasionModeSO.FindProperty("newYearSnowmanModel").objectReferenceValue = LoadNewYear("NYSnowman");
            WriteArray(invasionModeSO.FindProperty("newYearGiftModels"), new Object[] { LoadNewYear("NYGift1"), LoadNewYear("NYGift2"), LoadNewYear("NYGift3") });
            WriteArray(invasionModeSO.FindProperty("notInARun"), new Object[] { raidManager, sicknessManager, fireManager, foodConsumptionManager, taxManager, happinessManager, migrationManager });
            invasionModeSO.ApplyModifiedPropertiesWithoutUndo();

            // Campaign mission 2 «Оборона города» (Campaign/CityDefenceMode): idle unless the campaign
            // map's level 2 started the game; then the town of Campaign/Mission2Town.json stands on the
            // Mission2 map, the waves come down three lanes and the player runs Ардан.
            var cityDefence = managers.AddComponent<CityBuilder.Campaign.CityDefenceMode>();
            var cityDefenceSO = new SerializedObject(cityDefence);
            cityDefenceSO.FindProperty("buildingPlacer").objectReferenceValue = placer;
            cityDefenceSO.FindProperty("town").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/Mission2Town.json");
            // mission 3b «Клетка»: the escort's road, set pieces and capital (Tools/campaign/mission3b_town.py)
            cityDefenceSO.FindProperty("escortPlan").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/Mission3Escort.json");
            var captainModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Soldiers/SoldierCaptain.fbx");
            if (captainModel == null) Debug.LogWarning("[SetupProject] Models/Soldiers/SoldierCaptain.fbx is missing -- run Tools/blender/export_fbx.py.");
            cityDefenceSO.FindProperty("captainModel").objectReferenceValue = captainModel;
            WriteArray(cityDefenceSO.FindProperty("notInAMission"), new Object[] { raidManager, sicknessManager, fireManager, foodConsumptionManager, taxManager, happinessManager, migrationManager });
            var defenceArt = cityDefenceSO.FindProperty("hudArt");
            void DefenceSprite(SerializedProperty into, string path)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) Debug.LogError($"[CityDefence] HUD sprite {path} not found");
                into.objectReferenceValue = sprite;
            }
            DefenceSprite(defenceArt.FindPropertyRelative("disc"), UiTextureImport.SkinFolder + "/event_disc.png");
            DefenceSprite(defenceArt.FindPropertyRelative("rim"), UiTextureImport.SkinFolder + "/event_rim.png");
            DefenceSprite(defenceArt.FindPropertyRelative("mask"), UiTextureImport.SkinFolder + "/circle_mask.png");
            DefenceSprite(defenceArt.FindPropertyRelative("portrait"), UiTextureImport.IconsFolder + "/PortraitArdan.png");
            // the end window's art (the user's eighth playtest: «окно поражения имеет неполноценный вид» -- it was white)
            DefenceSprite(defenceArt.FindPropertyRelative("panel"), UiTextureImport.SkinFolder + "/panel.png");
            DefenceSprite(defenceArt.FindPropertyRelative("pillParchment"), UiTextureImport.SkinFolder + "/pill_parchment.png");
            DefenceSprite(defenceArt.FindPropertyRelative("pillWood"), UiTextureImport.SkinFolder + "/pill_wood.png");
            DefenceSprite(defenceArt.FindPropertyRelative("menuGlyph"), UiTextureImport.GlyphsFolder + "/Hud_Menu.png");
            DefenceSprite(defenceArt.FindPropertyRelative("closeGlyph"), UiTextureImport.GlyphsFolder + "/Hud_Cancel.png");
            DefenceSprite(defenceArt.FindPropertyRelative("playGlyph"), UiTextureImport.GlyphsFolder + "/Hud_Play.png");
            DefenceSprite(defenceArt.FindPropertyRelative("restartGlyph"), UiTextureImport.GlyphsFolder + "/Hud_Rotate.png");
            DefenceSprite(defenceArt.FindPropertyRelative("homeGlyph"), UiTextureImport.GlyphsFolder + "/Hud_Home.png");
            // the goal gate's picture, its health a ring round it (the user's eighth playtest)
            DefenceSprite(cityDefenceSO.FindProperty("gateIcon"), UiTextureImport.IconsFolder + "/FortifiedGate_L3.png");
            // Ардан's four skills (the user, 2026-11-12): cry, whirl, dash, second wind -- the heroes' pictures for now
            var skillGlyphs = cityDefenceSO.FindProperty("skillGlyphs");
            var skillFiles = new[] { "Skill_captain_might", "Skill_king_rage", "Skill_captain_rescue", "Skill_king_heal" };
            skillGlyphs.arraySize = skillFiles.Length;
            for (var i = 0; i < skillFiles.Length; i++)
                DefenceSprite(skillGlyphs.GetArrayElementAtIndex(i), UiTextureImport.GlyphsFolder + "/" + skillFiles[i] + ".png");
            DefenceSprite(cityDefenceSO.FindProperty("lockGlyph"), UiTextureImport.GlyphsFolder + "/Hud_Lock.png");
            // the skill label's stat pictures (concept A, the user 2026-11-14): damage, radius, stun, cooldown, heal, allies
            var statGlyphs = cityDefenceSO.FindProperty("statGlyphs");
            var statFiles = new[] { "Swords", "Hud_Radius", "Star", "Hud_Rotate", "Heal", "Hud_People" };
            statGlyphs.arraySize = statFiles.Length;
            for (var i = 0; i < statFiles.Length; i++)
                DefenceSprite(statGlyphs.GetArrayElementAtIndex(i), UiTextureImport.GlyphsFolder + "/" + statFiles[i] + ".png");
            // the siege's look (the user's second playtest): fires, smoke, the healing sparks, the wheat, the sand roads, props
            var defenceDot = SoftDot();
            cityDefenceSO.FindProperty("fxGlow").objectReferenceValue = ParticleMaterial("DefenceGlow", defenceDot, true);
            cityDefenceSO.FindProperty("fxSmoke").objectReferenceValue = ParticleMaterial("DefenceSmoke", defenceDot, false);
            cityDefenceSO.FindProperty("wheatMaterial").objectReferenceValue = GroundMaterial("DefenceWheat", 5f);
            var ash = GroundMaterial("DefenceAsh", 3f);
            ash.SetVector("_Dir", new Vector4(1f, 0f, 0f, 0f));
            EditorUtility.SetDirty(ash);
            cityDefenceSO.FindProperty("ashMaterial").objectReferenceValue = ash;
            cityDefenceSO.FindProperty("sandMaterial").objectReferenceValue = GroundMaterial("DefenceSand", 2f);
            const string cine = "Assets/_Project/Models/Cinematic/";
            cityDefenceSO.FindProperty("wheatEars").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(cine + "CineWheat.fbx");
            var propNames = new[] { "CineHaystack", "CineHayBales", "CineCartBody" };
            var propList = new System.Collections.Generic.List<Object>();
            foreach (var n in propNames)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(cine + n + ".fbx");
                if (model == null) Debug.LogError($"[CityDefence] prop {n} not found");
                else propList.Add(model);
            }
            WriteArray(cityDefenceSO.FindProperty("props"), propList.ToArray());
            // the orcs' ram and siege tower (approved 2026-11-12)
            cityDefenceSO.FindProperty("orcRamModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Orcs/OrcRam.fbx");
            cityDefenceSO.FindProperty("orcTowerModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Orcs/OrcSiegeTower.fbx");
            // the gate's leaves, portcullis and passage (approved 2026-11-12, Tools/blender/gate_close_drafts.py)
            cityDefenceSO.FindProperty("gateLeafModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Buildings/FortifiedGate1-Leaf.fbx");
            cityDefenceSO.FindProperty("music").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_mission1.ogg");
            cityDefenceSO.FindProperty("roar").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/sfx_roar.ogg");
            cityDefenceSO.FindProperty("gateTowerDoorsModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Buildings/FortifiedGate1-TowerDoors.fbx");
            cityDefenceSO.FindProperty("gateGrilleModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Buildings/FortifiedGate1-Grille.fbx");
            // Ардан with the sword in place of the Латник's look (approved 2026-11-12)
            cityDefenceSO.FindProperty("ardenModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(cine + "Cast/CineArdanSword.fbx");
            cityDefenceSO.FindProperty("ardenClips").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CityBuilder.Campaign.CineClips>("Assets/_Project/Campaign/Cast/CineArdanSwordClips.asset");
            // missions 2-3's film pieces go to the fast-follow pack, not into the scene (CampaignFilmKit; the user,
            // 2026-11-28: the install holds the first cutscene and level 1 only)
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(CityBuilder.Campaign.CampaignFilmKit.Path));
            var filmKit = AssetDatabase.LoadAssetAtPath<CityBuilder.Campaign.CampaignFilmKit>(CityBuilder.Campaign.CampaignFilmKit.Path);
            if (filmKit == null)
            {
                filmKit = ScriptableObject.CreateInstance<CityBuilder.Campaign.CampaignFilmKit>();
                AssetDatabase.CreateAsset(filmKit, CityBuilder.Campaign.CampaignFilmKit.Path);
            }
            var filmKitSO = new SerializedObject(filmKit);
            // the opening scene at the north gate (approved 2026-11-15; Tools/blender/cinematic/export_m2intro.py)
            cityDefenceSO.FindProperty("introAmbient").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_gate.ogg");   // the scene's music: The Old Tower Inn (the user, 2026-11-15)
            cityDefenceSO.FindProperty("introCrowd").objectReferenceValue = null;   // the crowd dropped (the user, 2026-11-15)
            cityDefenceSO.FindProperty("introHorn").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/sfx_horn.ogg");
            filmKitSO.FindProperty("introScript").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/Mission2Intro.json");
            var introTakes = new System.Collections.Generic.List<Object>();
            if (System.IO.Directory.Exists("Assets/_Project/Campaign/M2Intro"))
                foreach (var file in System.IO.Directory.GetFiles("Assets/_Project/Campaign/M2Intro", "*.json"))
                    introTakes.Add(AssetDatabase.LoadAssetAtPath<TextAsset>(file.Replace('\\', '/')));
            WriteArray(filmKitSO.FindProperty("introTakes"), introTakes.ToArray());
            var introFigures = new System.Collections.Generic.List<Object>();
            var introClips = new System.Collections.Generic.List<Object>();
            // the M2 cast, and the film's spear orc for the horde out of the forest (the user, 2026-11-15)
            var castFiles = new System.Collections.Generic.List<string>(System.IO.Directory.GetFiles(cine + "Cast", "M2*.fbx"));
            castFiles.Add(cine + "Cast/CineOrcSpear.fbx");
            foreach (var file in castFiles)
            {
                var name = System.IO.Path.GetFileNameWithoutExtension(file);
                var clips = AssetDatabase.LoadAssetAtPath<CityBuilder.Campaign.CineClips>($"Assets/_Project/Campaign/Cast/{name}Clips.asset");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/'));
                if (model == null || clips == null) { Debug.LogWarning($"[CityDefence] intro figure {name}: model or clips missing (setup twice?)"); continue; }
                introFigures.Add(model);
                introClips.Add(clips);
            }
            WriteArray(filmKitSO.FindProperty("introFigures"), introFigures.ToArray());
            WriteArray(filmKitSO.FindProperty("introClips"), introClips.ToArray());
            var introProps = new System.Collections.Generic.List<Object>();
            foreach (var file in System.IO.Directory.GetFiles(cine, "M2Intro*.fbx"))
                introProps.Add(AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/')));
            WriteArray(filmKitSO.FindProperty("introProps"), introProps.ToArray());
            // the second scene, at the capital when the courier gets there (approved 2026-11-15;
            // Tools/blender/cinematic/export_m2capital.py, CityDefenceMode.Capital.cs)
            filmKitSO.FindProperty("capitalScript").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/Mission2Capital.json");
            // scene 2's music in two parts, neither looped (the user, 2026-11-16: the 23 s mus_village began again
            // mid-scene): the streets The Old Tower Inn whole (50 s), the throne room the war theme
            cityDefenceSO.FindProperty("capitalMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_gate.ogg");
            cityDefenceSO.FindProperty("capitalMusic2").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_attack.ogg");
            var capitalTakes = new System.Collections.Generic.List<Object>();
            if (System.IO.Directory.Exists("Assets/_Project/Campaign/M2Capital"))
                foreach (var file in System.IO.Directory.GetFiles("Assets/_Project/Campaign/M2Capital", "*.json"))
                    capitalTakes.Add(AssetDatabase.LoadAssetAtPath<TextAsset>(file.Replace('\\', '/')));
            WriteArray(filmKitSO.FindProperty("capitalTakes"), capitalTakes.ToArray());
            var capitalFigures = new System.Collections.Generic.List<Object>();
            var capitalClips = new System.Collections.Generic.List<Object>();
            foreach (var file in System.IO.Directory.GetFiles(cine + "Cast", "Cap*.fbx"))
            {
                var name = System.IO.Path.GetFileNameWithoutExtension(file);
                var clips = AssetDatabase.LoadAssetAtPath<CityBuilder.Campaign.CineClips>($"Assets/_Project/Campaign/Cast/{name}Clips.asset");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/'));
                if (model == null || clips == null) { Debug.LogWarning($"[CityDefence] capital figure {name}: model or clips missing (setup twice?)"); continue; }
                capitalFigures.Add(model);
                capitalClips.Add(clips);
            }
            WriteArray(filmKitSO.FindProperty("capitalFigures"), capitalFigures.ToArray());
            WriteArray(filmKitSO.FindProperty("capitalClips"), capitalClips.ToArray());
            var capitalProps = new System.Collections.Generic.List<Object>();
            foreach (var file in System.IO.Directory.GetFiles(cine, "CapProp*.fbx"))
                capitalProps.Add(AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/')));
            WriteArray(filmKitSO.FindProperty("capitalProps"), capitalProps.ToArray());
            WriteArray(filmKitSO.FindProperty("capitalSets"), new Object[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(cine + "M2CapitalSet.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(cine + "M2ThroneSet.fbx"),
            });
            // the last scene «Подкрепление», at the win (approved 2026-11-16; Tools/blender/cinematic/export_m2help.py,
            // CityDefenceMode.Help.cs): its figures and props are among the Cap* above; the fight's music, then the
            // cavalry's from the horn
            filmKitSO.FindProperty("helpScript").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/Mission2Help.json");
            cityDefenceSO.FindProperty("helpMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_attack.ogg");
            cityDefenceSO.FindProperty("helpMusic2").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_gate.ogg");
            var helpTakes = new System.Collections.Generic.List<Object>();
            if (System.IO.Directory.Exists("Assets/_Project/Campaign/M2Help"))
                foreach (var file in System.IO.Directory.GetFiles("Assets/_Project/Campaign/M2Help", "*.json"))
                    helpTakes.Add(AssetDatabase.LoadAssetAtPath<TextAsset>(file.Replace('\\', '/')));
            WriteArray(filmKitSO.FindProperty("helpTakes"), helpTakes.ToArray());
            WriteArray(filmKitSO.FindProperty("helpSets"), new Object[] { AssetDatabase.LoadAssetAtPath<GameObject>(cine + "M2HelpBridgeSet.fbx") });
            // the level-3 prologue «Пленные», right after the last scene (approved 2026-11-22/23;
            // Tools/blender/cinematic/export_prologue.py, CityDefenceMode.Prologue.cs): its figures (CapL3*) and the
            // cart are among the Cap* above; the dead of the last scene lie on
            filmKitSO.FindProperty("prologueScript").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/Level3Prologue.json");
            cityDefenceSO.FindProperty("prologueMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_gate.ogg");
            cityDefenceSO.FindProperty("prologueMusic2").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_portal.ogg");
            var prologueTakes = new System.Collections.Generic.List<Object>();
            if (System.IO.Directory.Exists("Assets/_Project/Campaign/L3Prologue"))
                foreach (var file in System.IO.Directory.GetFiles("Assets/_Project/Campaign/L3Prologue", "*.json"))
                    prologueTakes.Add(AssetDatabase.LoadAssetAtPath<TextAsset>(file.Replace('\\', '/')));
            prologueTakes.Add(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/M2Help/dead.json"));
            WriteArray(filmKitSO.FindProperty("prologueTakes"), prologueTakes.ToArray());
            WriteArray(filmKitSO.FindProperty("prologueSets"), new Object[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(cine + "L3GladeSet.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(cine + "L3GladeOrcSet.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(cine + "L3GladeIsleSet.fbx"),
            });
            // mission 3b «Клетка»'s opening scene (the forest ambush, approved 2026-11-23; export_m3opening.py,
            // mission3b_opening_json.py, CityDefenceMode.Escort.cs): its figures (CapM3*) and props are among the Cap* above
            filmKitSO.FindProperty("openingScript").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Campaign/Mission3Opening.json");
            cityDefenceSO.FindProperty("openingMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_gate.ogg");
            cityDefenceSO.FindProperty("openingMusic2").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Campaign/mus_attack.ogg");
            var openingTakes = new System.Collections.Generic.List<Object>();
            if (System.IO.Directory.Exists("Assets/_Project/Campaign/M3Opening"))
                foreach (var file in System.IO.Directory.GetFiles("Assets/_Project/Campaign/M3Opening", "*.json"))
                    openingTakes.Add(AssetDatabase.LoadAssetAtPath<TextAsset>(file.Replace('\\', '/')));
            WriteArray(filmKitSO.FindProperty("openingTakes"), openingTakes.ToArray());
            WriteArray(filmKitSO.FindProperty("openingSets"), new Object[] { AssetDatabase.LoadAssetAtPath<GameObject>(cine + "M3RoadSet.fbx") });
            filmKitSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(filmKit);
            cityDefenceSO.ApplyModifiedPropertiesWithoutUndo();

            // The dungeon (Dungeon/DungeonMode): idle in a town; when DungeonTravel sent the heroes
            // down, the scene is the dungeon's map and what a town runs is switched off.
            var dungeonMode = managers.AddComponent<CityBuilder.Dungeon.DungeonMode>();
            var dungeonModeSO = new SerializedObject(dungeonMode);
            dungeonModeSO.FindProperty("buildingPlacer").objectReferenceValue = placer;
            WriteArray(dungeonModeSO.FindProperty("notInDungeon"), new Object[] { raidManager, sicknessManager, fireManager, foodConsumptionManager, taxManager, happinessManager, migrationManager });
            dungeonModeSO.ApplyModifiedPropertiesWithoutUndo();

            // The Laboratory's brain. No wiring of its own: it finds the Laboratory through
            // BuildingInstance's registry, because the building comes and goes while it does not.
            var researchManager = managers.AddComponent<CityBuilder.Research.ResearchManager>();

            var citizenVisualsManager = managers.AddComponent<CitizenVisualsManager>();
            var citizenVisualsManagerSO = new SerializedObject(citizenVisualsManager);
            citizenVisualsManagerSO.FindProperty("citizenManager").objectReferenceValue = citizenManager;
            citizenVisualsManagerSO.FindProperty("gridManager").objectReferenceValue = gridManager;
            // the townsfolk (Tools/blender/villagers.py): four kinds, three colourings each
            var villagers = new List<Object>();
            var clothes = citizenVisualsManagerSO.FindProperty("villagerClothes");
            var portraits = new List<Object>();
            clothes.arraySize = 0;
            foreach (var kind in new[] { "Peasant", "Woman", "Craftsman", "Elder" })
            for (var n = 1; n <= 3; n++)
            {
                var villager = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Citizens/Villager{kind}{n}.fbx");
                if (villager == null) continue;
                villagers.Add(villager);
                clothes.arraySize++;
                clothes.GetArrayElementAtIndex(clothes.arraySize - 1).colorValue = MainColourOf(villager);
                portraits.Add(AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/PortraitVillager{kind}{n}.png"));
            }
            WriteArray(citizenVisualsManagerSO.FindProperty("villagerPortraits"), portraits.ToArray());
            WriteArray(citizenVisualsManagerSO.FindProperty("villagerModels"), villagers.ToArray());
            // the work tools, in WorkKind order (Chop, Mine, Fish, Plough, Pick, Feed, Hammer) -- Tools/blender/tools.py
            var tools = new List<Object>();
            foreach (var tool in new[] { "ToolAxe", "ToolPickaxe", "ToolRod", "ToolHoe", "ToolBasket", "ToolBucket", "ToolHammer" })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Citizens/{tool}.fbx");
                if (model == null) Debug.LogWarning($"[SetupProject] Models/Citizens/{tool}.fbx is missing -- run Tools/blender/export_fbx.py.");
                tools.Add(model);
            }
            WriteArray(citizenVisualsManagerSO.FindProperty("toolModels"), tools.ToArray());
            citizenVisualsManagerSO.ApplyModifiedPropertiesWithoutUndo();

            var fogOfWarManager = managers.AddComponent<FogOfWarManager>();
            var fogOfWarManagerSO = new SerializedObject(fogOfWarManager);
            fogOfWarManagerSO.FindProperty("buildingPlacer").objectReferenceValue = placer;
            fogOfWarManagerSO.FindProperty("citizenVisualsManager").objectReferenceValue = citizenVisualsManager;
            fogOfWarManagerSO.FindProperty("cloudMaterial").objectReferenceValue = CreateFogCloudMaterial();
            fogOfWarManagerSO.FindProperty("parchmentMaterial").objectReferenceValue = CreateFogParchmentMaterial();
            fogOfWarManagerSO.ApplyModifiedPropertiesWithoutUndo();

            var saveController = managers.AddComponent<GameSaveController>();
            var saveControllerSO = new SerializedObject(saveController);
            saveControllerSO.FindProperty("buildingPlacer").objectReferenceValue = placer;
            saveControllerSO.FindProperty("citizenManager").objectReferenceValue = citizenManager;
            saveControllerSO.FindProperty("gameCalendar").objectReferenceValue = gameCalendar;
            saveControllerSO.FindProperty("taxManager").objectReferenceValue = taxManager;
            saveControllerSO.FindProperty("researchManager").objectReferenceValue = researchManager;
            var knownBuildingsProp = saveControllerSO.FindProperty("knownBuildings");
            knownBuildingsProp.arraySize = allBuildingData.Count;
            for (var i = 0; i < allBuildingData.Count; i++)
            {
                knownBuildingsProp.GetArrayElementAtIndex(i).objectReferenceValue = allBuildingData[i];
            }
            saveControllerSO.ApplyModifiedPropertiesWithoutUndo();

            // Maps 1 and 2 (the flat first maps) were deleted on 2026-10-20 at the user's word; a
            // save made on one is listed as unloadable (see LoadGamePanelController).
            // Map 3, the summer valley (Tools/blender/map3.py), redrawn on 2026-10-21 to the designed
            // maps' rules: an island, a lake under the northern hills, a river cutting it in two, the
            // town's start meadow and the orcs' spots fixed. Its water keeps its imported (palette)
            // material -- the depth bands are in the mesh.
            CreateMeshMapDefinition("Map3", "Map-3", null);
            // Map 4, the Two Rivers Valley (Tools/blender/map4.py): the first designed map -- an
            // island, rivers and mountains nobody walks through, and the orcs' spots fixed.
            CreateMeshMapDefinition("Map4", "Map-4", null);
            // Map 5, the Caldera (Tools/blender/map5.py): the town on a volcano's floor, a ring of
            // mountains that four gorges cut through, the orcs outside it.
            CreateMeshMapDefinition("Map5", "Map-5", null);
            // The archipelago (the user, 2026-10-29): the sandbox's map from now on, generated in the
            // game from a seed -- only its template is made here.
            CreateArchipelagoDefinition();
            CreateArchipelagoLibrary();
            // The Invasion mode's first map (Tools/blender/invasion1.py): the base island in the
            // middle, three lanes over three bridges to three orc camps, jungles between them. Not
            // in the sandbox's map picker -- only «В бой» plays it.
            CreateMeshMapDefinition(CityBuilder.Invasion.InvasionMode.MapId, "Inv-1", null);
            // The Invasion's New Year map (Tools/blender/invasion2.py): map 1's structure drawn anew,
            // always winter, a fir forest only (the conifers of trees1.py), its own New Year rules.
            CreateMeshMapDefinition(CityBuilder.Invasion.InvasionMode.NewYearMapId, "Inv-2", null,
                MapSeason.Winter, new[] { "Tree2", "Tree5", "Tree6", "Tree9" });
            // Campaign mission 2's town-defence map (Tools/blender/mission2.py, plan v2 approved
            // 2026-11-12): only the campaign map's level 2 plays it (Campaign/CityDefenceMode).
            CreateMeshMapDefinition(CityBuilder.Campaign.CityDefenceMode.MapId, "Map-M2", null);
            // Campaign mission 3b «Клетка»'s escort map (Tools/blender/mission3b.py, plan v1 approved 2026-11-23): the
            // forest road from the ambush clearing to the capital; only the campaign map's «Клетка» plays it.
            CreateMeshMapDefinition(CityBuilder.Campaign.CityDefenceMode.EscortMapId, "Map-M3", null);
            // The level-1 dungeons (Tools/blender/dungeon1.py, the approved plan and variants b-d):
            // the labyrinths the heroes walk while the town waits (Dungeon/DungeonMode). Not in any
            // picker -- a mouth on the map opens one (DungeonTravel.LevelOneFor).
            foreach (var dungeonId in CityBuilder.Dungeon.DungeonTravel.LevelOneIds)
            {
                CreateDungeonDefinition(dungeonId, "Dungeon-1" + dungeonId.Substring("Dungeon1".Length));
            }
            // the level-2 dungeons, the drowned dwarven halls (Tools/blender/dungeon2.py, the
            // approved plan and variants b-d; a map's level-2 mouth picks one, DungeonTravel.LevelTwoFor)
            foreach (var dungeonId in CityBuilder.Dungeon.DungeonTravel.LevelTwoIds)
            {
                CreateDungeonDefinition(dungeonId, "Dungeon-2" + dungeonId.Substring("Dungeon2".Length));
            }
            // the level-3 dungeons, the fire depths (Tools/blender/dungeon3.py, the approved plan and
            // variants b-d; a map's level-3 mouth picks one, DungeonTravel.LevelThreeFor)
            foreach (var dungeonId in CityBuilder.Dungeon.DungeonTravel.LevelThreeIds)
            {
                CreateDungeonDefinition(dungeonId, "Dungeon-3" + dungeonId.Substring("Dungeon3".Length));
            }

            // Added BEFORE MapTerrainGenerator (Unity runs Start() in add-order on the same
            // GameObject) so it consumes GameSessionIntent.NewGameMapId first for a mesh-map new
            // game; MapTerrainGenerator's existing "not found in catalog" no-op then harmlessly
            // skips it, and vice versa for a legacy PNG map id.
            // the archipelago's ships (Tools/blender/ships.py), in ShipKind order
            var shipManager = managers.AddComponent<Ships.ShipManager>();
            var shipSO = new SerializedObject(shipManager);
            WriteArray(shipSO.FindProperty("models"), new Object[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ships/ShipScout.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ships/ShipTransport.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ships/ShipWar.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ships/ShipBattleship.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ships/ShipOrcTransport.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ships/ShipOrcWar.fbx"),
            });
            // a ship's move order shows a buoy on the water (Tools/blender/orderbuoy.py)
            shipSO.FindProperty("orderBuoyModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Buildings/OrderBuoy.fbx");
            shipSO.FindProperty("orcShipyardModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Orcs/OrcShipyard1.fbx");
            shipSO.ApplyModifiedPropertiesWithoutUndo();
            // the worker-shortage mark over a building wanting hands (UI/Icons/NoWorker.png, Shaders/IconBillboard)
            var shortageMarks = managers.AddComponent<WorkerShortageMarks>();
            var shortageSO = new SerializedObject(shortageMarks);
            var shortageMaterialPath = "Assets/_Project/Materials/NoWorkerMark.mat";
            var shortageMaterial = AssetDatabase.LoadAssetAtPath<Material>(shortageMaterialPath);
            var billboard = Shader.Find("CityBuilder/IconBillboard");
            if (shortageMaterial == null && billboard != null)
            {
                shortageMaterial = new Material(billboard) { name = "NoWorkerMark" };
                AssetDatabase.CreateAsset(shortageMaterial, shortageMaterialPath);
            }
            if (shortageMaterial != null)
            {
                shortageMaterial.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/UI/Icons/NoWorker.png"));
                EditorUtility.SetDirty(shortageMaterial);
            }
            else Debug.LogWarning("[SetupProject] Shaders/IconBillboard is missing -- no worker-shortage marks.");
            shortageSO.FindProperty("material").objectReferenceValue = shortageMaterial;
            // its twin for a building short of an input (UI/Icons/NoResource.png, Tools/ui/no_resource_icon.py; the user, 2026-11-13)
            const string noResourcePath = "Assets/_Project/Materials/NoResourceMark.mat";
            var noResource = AssetDatabase.LoadAssetAtPath<Material>(noResourcePath);
            if (noResource == null && billboard != null)
            {
                noResource = new Material(billboard) { name = "NoResourceMark" };
                AssetDatabase.CreateAsset(noResource, noResourcePath);
            }
            if (noResource != null)
            {
                noResource.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/UI/Icons/NoResource.png"));
                EditorUtility.SetDirty(noResource);
            }
            shortageSO.FindProperty("resourceMaterial").objectReferenceValue = noResource;
            shortageSO.ApplyModifiedPropertiesWithoutUndo();

            // the sandbox Лечебница: beds, a queue, the green skull over the sick (the user, 2026-11-13;
            // UI/Icons/SickMark.png from Tools/ui/sick_mark_icon.py, the red ring is the shader's _Ring)
            var infirmary = managers.AddComponent<CityBuilder.Citizens.Infirmary>();
            const string sickMarkPath = "Assets/_Project/Materials/SickMark.mat";
            var sickMark = AssetDatabase.LoadAssetAtPath<Material>(sickMarkPath);
            if (sickMark == null && billboard != null)
            {
                sickMark = new Material(billboard) { name = "SickMark" };
                AssetDatabase.CreateAsset(sickMark, sickMarkPath);
            }
            if (sickMark != null)
            {
                sickMark.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/UI/Icons/SickMark.png"));
                EditorUtility.SetDirty(sickMark);
            }
            var infirmarySO = new SerializedObject(infirmary);
            infirmarySO.FindProperty("markMaterial").objectReferenceValue = sickMark;
            infirmarySO.ApplyModifiedPropertiesWithoutUndo();

            // the dead and the Кладбище (the user, 2026-11-13): skeletons with a skull over them, graves
            // (Tools/blender/cemetery1.py: Remains1, Grave1-*; UI/Icons/SkullMark.png from sick_mark_icon.py)
            var remains = managers.AddComponent<CityBuilder.Citizens.Remains>();
            const string skullMarkPath = "Assets/_Project/Materials/SkullMark.mat";
            var skullMark = AssetDatabase.LoadAssetAtPath<Material>(skullMarkPath);
            if (skullMark == null && billboard != null)
            {
                skullMark = new Material(billboard) { name = "SkullMark" };
                AssetDatabase.CreateAsset(skullMark, skullMarkPath);
            }
            if (skullMark != null)
            {
                skullMark.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/UI/Icons/SkullMark.png"));
                EditorUtility.SetDirty(skullMark);
            }
            var remainsSO = new SerializedObject(remains);
            remainsSO.FindProperty("skullMaterial").objectReferenceValue = skullMark;
            remainsSO.FindProperty("remainsModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Buildings/Remains1.fbx");
            var graveModels = remainsSO.FindProperty("graveModels");
            var graveNames = new[] { "Grave1-stone", "Grave1-light", "Grave1-cross" };
            graveModels.arraySize = graveNames.Length;
            for (var g = 0; g < graveNames.Length; g++)
                graveModels.GetArrayElementAtIndex(g).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Buildings/{graveNames[g]}.fbx");
            remainsSO.ApplyModifiedPropertiesWithoutUndo();

            // the plague: a green haze (the swamp's haze shader, tinted) and crows over the island
            var plague = managers.AddComponent<CityBuilder.Citizens.Plague>();
            const string plagueHazePath = "Assets/_Project/Materials/PlagueHaze.mat";
            var plagueHaze = AssetDatabase.LoadAssetAtPath<Material>(plagueHazePath);
            var hazeShader = Shader.Find("CityBuilder/SwampHaze");
            if (plagueHaze == null && hazeShader != null)
            {
                plagueHaze = new Material(hazeShader) { name = "PlagueHaze" };
                AssetDatabase.CreateAsset(plagueHaze, plagueHazePath);
            }
            if (plagueHaze != null)
            {
                plagueHaze.SetColor("_BaseColor", new Color(0.38f, 0.72f, 0.26f, 0.2f));
                EditorUtility.SetDirty(plagueHaze);
            }
            var plagueSO = new SerializedObject(plague);
            plagueSO.FindProperty("hazeMaterial").objectReferenceValue = plagueHaze;
            plagueSO.ApplyModifiedPropertiesWithoutUndo();

            // the Builder's House's builders (the user, 2026-12-09; card builders-house.md): a craftsman villager
            var builders = managers.AddComponent<CityBuilder.Buildings.Builders>();
            var buildersSO = new SerializedObject(builders);
            buildersSO.FindProperty("builderModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Citizens/VillagerCraftsman1.fbx");
            buildersSO.ApplyModifiedPropertiesWithoutUndo();

            // the sandbox hunt (the user, 2026-11-21; card hunting.md): the herds' animals, the hunter, the
            // signs' pictures (Tools/blender/render_hunt_icons.py) and the yellow of a lit herd
            var hunting = managers.AddComponent<CityBuilder.Maps.Hunting>();
            var huntingSO = new SerializedObject(hunting);
            var herdModels = new[] { "FaunaRabbit", "FaunaDeer", "FaunaBoar" };
            var herdIcons = new[] { "HerdHare", "HerdDeer", "HerdBoar" };
            var herdModelProp = huntingSO.FindProperty("animalModels");
            var herdIconProp = huntingSO.FindProperty("signIcons");
            herdModelProp.arraySize = herdIconProp.arraySize = herdModels.Length;
            for (var i = 0; i < herdModels.Length; i++)
            {
                herdModelProp.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Fauna/{herdModels[i]}.fbx");
                herdIconProp.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/UI/Icons/{herdIcons[i]}.png");
            }
            huntingSO.FindProperty("hunterModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Soldiers/SoldierHunter.fbx");
            const string huntLitPath = "Assets/_Project/Materials/HuntLit.mat";
            var huntLit = AssetDatabase.LoadAssetAtPath<Material>(huntLitPath);
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (huntLit == null && unlit != null)
            {
                huntLit = new Material(unlit) { name = "HuntLit" };
                AssetDatabase.CreateAsset(huntLit, huntLitPath);
            }
            if (huntLit != null)
            {
                huntLit.SetColor("_BaseColor", new Color(1f, 0.86f, 0.18f, 1f));
                EditorUtility.SetDirty(huntLit);
            }
            huntingSO.FindProperty("highlightMaterial").objectReferenceValue = huntLit;
            huntingSO.ApplyModifiedPropertiesWithoutUndo();

            // the sandbox predators (the user, 2026-11-22; card predators.md): the animal cave (Tools/blender/predators.py);
            // the wolf and the bear are OrcRaidManager's (predatorWolfModel / predatorBearModel)
            // the sandbox's island portals (the user, 2026-12-09; card island-portals.md): models from OrcRaidManager
            managers.AddComponent<CityBuilder.Maps.IslePortals>();
            var predators = managers.AddComponent<CityBuilder.Maps.Predators>();
            var predatorsSO = new SerializedObject(predators);
            predatorsSO.FindProperty("caveModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Fauna/FaunaCave.fbx");
            predatorsSO.ApplyModifiedPropertiesWithoutUndo();

            // sandbox fires v2 (the user, 2026-11-14): the opening film's flames and smoke on the roof,
            // a fire mark over it (UI/Icons/FireMark.png, Tools/ui/sick_mark_icon.py), the firefighters'
            // buckets; residents stepping into buildings; the thunderstorm
            const string fireMarkPath = "Assets/_Project/Materials/FireMark.mat";
            var fireMark = AssetDatabase.LoadAssetAtPath<Material>(fireMarkPath);
            if (fireMark == null && billboard != null)
            {
                fireMark = new Material(billboard) { name = "FireMark" };
                AssetDatabase.CreateAsset(fireMark, fireMarkPath);
            }
            if (fireMark != null)
            {
                fireMark.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/UI/Icons/FireMark.png"));
                EditorUtility.SetDirty(fireMark);
            }
            var flameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/CampaignFlame.mat");
            var smokeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/CampaignSmoke.mat");
            var sparkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/CampaignSpark.mat");
            var fireSO = new SerializedObject(fireManager);
            fireSO.FindProperty("flameMaterial").objectReferenceValue = flameMat;
            fireSO.FindProperty("smokeMaterial").objectReferenceValue = smokeMat;
            fireSO.FindProperty("markMaterial").objectReferenceValue = fireMark;
            var fireBucket = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Citizens/ToolFireBucket.fbx");
            if (fireBucket == null) Debug.LogWarning("[SetupProject] Models/Citizens/ToolFireBucket.fbx is missing -- run Tools/blender/export_fbx.py.");
            fireSO.FindProperty("bucketModel").objectReferenceValue = fireBucket;
            fireSO.ApplyModifiedPropertiesWithoutUndo();
            managers.AddComponent<CityBuilder.Citizens.ResidentVisits>();
            var storm = managers.AddComponent<Thunderstorm>();
            var stormSO = new SerializedObject(storm);
            stormSO.FindProperty("cloudMaterial").objectReferenceValue = smokeMat;
            stormSO.FindProperty("rainMaterial").objectReferenceValue = sparkMat;
            stormSO.FindProperty("boltMaterial").objectReferenceValue = sparkMat;
            stormSO.ApplyModifiedPropertiesWithoutUndo();
            // the boosters' violet stream round the buildings they work on (Shaders/BoosterStream; the user, 2026-11-12)
            var auras = managers.AddComponent<Shop.BoosterAuras>();
            const string streamPath = "Assets/_Project/Materials/BoosterStream.mat";
            var stream = AssetDatabase.LoadAssetAtPath<Material>(streamPath);
            var streamShader = Shader.Find("CityBuilder/BoosterStream");
            if (stream == null && streamShader != null)
            {
                stream = new Material(streamShader) { name = "BoosterStream" };
                AssetDatabase.CreateAsset(stream, streamPath);
            }
            if (stream == null) Debug.LogWarning("[SetupProject] Shaders/BoosterStream is missing -- no booster streams.");
            var aurasSO = new SerializedObject(auras);
            aurasSO.FindProperty("material").objectReferenceValue = stream;
            aurasSO.ApplyModifiedPropertiesWithoutUndo();
            var meshMapApplier = managers.AddComponent<MeshMapApplier>();
            var meshMapApplierSO = new SerializedObject(meshMapApplier);
            meshMapApplierSO.FindProperty("saveController").objectReferenceValue = saveController;
            meshMapApplierSO.FindProperty("baseGroundToHide").objectReferenceValue = ground;
            meshMapApplierSO.FindProperty("baseForestBorderToHide").objectReferenceValue = GameObject.Find("Forest");
            // the clouds (the user, 2026-11-02)
            meshMapApplierSO.FindProperty("cloudNoise").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(ShaderTextureImport.ShadersFolder + "/CloudNoise.png");
            meshMapApplierSO.FindProperty("cloudMaterial").objectReferenceValue = CloudLayerMaterial();
            // the wildlife (Tools/blender/fauna.py), in Maps.Wildlife.Kind order
            var fauna = new[] { "FaunaGull", "FaunaBird", "FaunaDeer", "FaunaRabbit", "FaunaFish", "FaunaDolphin", "FaunaWhale" };
            meshMapApplierSO.FindProperty("cacheRuinModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Tide/CacheRuin.fbx");
            meshMapApplierSO.FindProperty("cacheChestModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Tide/CacheChest.fbx");
            var faunaProp = meshMapApplierSO.FindProperty("wildlifeModels");
            faunaProp.arraySize = fauna.Length;
            for (var i = 0; i < fauna.Length; i++)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Fauna/{fauna[i]}.fbx");
                if (model == null) Debug.LogWarning($"[SetupProject] Models/Fauna/{fauna[i]}.fbx is missing -- run Tools/blender/fauna.py and export_fbx.py.");
                faunaProp.GetArrayElementAtIndex(i).objectReferenceValue = model;
            }
            meshMapApplierSO.ApplyModifiedPropertiesWithoutUndo();

            managers.AddComponent<TreesAreaSpawner>();
            managers.AddComponent<RockSpawner>();
            ConfigureOreDeposits(managers.AddComponent<OreDepositSpawner>());

            BuildCheats();

            // Picks up whichever map MainMenuController/MapSelector chose for a new game, or the
            // one stored in a loaded save (see GameSaveController.LoadedMapId), and paints it.
            var mapTerrainGenerator = managers.AddComponent<MapTerrainGenerator>();
            var mapTerrainGeneratorSO = new SerializedObject(mapTerrainGenerator);
            mapTerrainGeneratorSO.FindProperty("saveController").objectReferenceValue = saveController;
            mapTerrainGeneratorSO.FindProperty("treeTrunkMaterial").objectReferenceValue = treeTrunkMaterial;
            mapTerrainGeneratorSO.FindProperty("treeCanopyMaterial").objectReferenceValue = treeCanopyMaterial;
            mapTerrainGeneratorSO.FindProperty("rockMaterial").objectReferenceValue = rockMaterial;
            mapTerrainGeneratorSO.ApplyModifiedPropertiesWithoutUndo();

            var saveControllerMapFieldSO = new SerializedObject(saveController);
            saveControllerMapFieldSO.FindProperty("mapTerrainGenerator").objectReferenceValue = mapTerrainGenerator;
            saveControllerMapFieldSO.FindProperty("meshMapApplier").objectReferenceValue = meshMapApplier;
            saveControllerMapFieldSO.ApplyModifiedPropertiesWithoutUndo();

            BuildGameplayUI(placer, saveController, camera, rtsCamera, settlementTierManager, gameCalendar, hotbarBuildingData, minimapTexture, townHallData);

            Directory.CreateDirectory(ScenesFolder);
            DeleteIfExists($"{ScenesFolder}/CityBuilder.unity");
            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/CityBuilder.unity");
        }

        /// <summary>
        /// Testing-only tools, kept in their own GameCheats branch of the hierarchy rather than
        /// mixed into GameManagers so it's obvious at a glance which objects are the game and
        /// which are scaffolding. Each cheat is its own child so it gets its own Inspector with
        /// its own buttons (see CheatInspectors). Nothing here runs unless the tester acts --
        /// they're event-driven with no Update.
        /// </summary>
        private static Texture2D _paletteForColours;

        /// <summary>
        /// What most of a palette model is, by area: each triangle's UV points at a palette cell, so
        /// summing the areas per cell and reading the biggest cell's colour is the model's main
        /// colour -- a townsman's tunic or dress (the workforce panel's row draws him in it).
        /// </summary>
        private static Color MainColourOf(GameObject model)
        {
            var filter = model.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return Color.grey;
            if (_paletteForColours == null)
            {
                _paletteForColours = new Texture2D(2, 2);
                _paletteForColours.LoadImage(File.ReadAllBytes(ModelImportDefaults.PaletteTexturePath));
            }
            var mesh = filter.sharedMesh;
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            var triangles = mesh.triangles;
            var areas = new Dictionary<Color32, float>();
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var area = Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a).magnitude;
                var at = uv[triangles[i]];
                Color32 colour = _paletteForColours.GetPixelBilinear(at.x, at.y);
                // skin and hair are everyone's; the clothes are what tells them apart
                if (colour.r > 220 && colour.g > 160 && colour.g < 190 && colour.b > 120 && colour.b < 150) continue;
                areas.TryGetValue(colour, out var sum);
                areas[colour] = sum + area;
            }
            var best = Color.grey;
            var most = 0f;
            foreach (var pair in areas)
            {
                if (pair.Value <= most) continue;
                most = pair.Value;
                best = pair.Key;
            }
            return best;
        }

        private static void BuildCheats()
        {
            var root = new GameObject("GameCheats");

            var orcSpawn = new GameObject("OrcSpawn");
            orcSpawn.transform.SetParent(root.transform, false);
            orcSpawn.AddComponent<OrcSpawnCheat>();

            var resources = new GameObject("Resources");
            resources.transform.SetParent(root.transform, false);
            resources.AddComponent<ResourceCheat>();

            // The Laboratory gates thirty-one buildings and every upgrade level, so testing anything
            // late in the game without this would mean playing the whole tech list first.
            var research = new GameObject("Research");
            research.transform.SetParent(root.transform, false);
            research.AddComponent<ResearchCheat>();

            // The one cheat a phone can reach: the cheat window (see CheatsPanel).
            var panel = new GameObject("CheatsPanel");
            panel.transform.SetParent(root.transform, false);
            panel.AddComponent<CheatsPanel>();
        }

        /// <summary>
        /// A dedicated top-down orthographic camera rendering into a RenderTexture for the HUD
        /// minimap (see BuildMinimap) -- a live view of the actual scene rather than a separately
        /// drawn icon map, so buildings/trees/roads the player places show up automatically.
        /// Sized to exactly frame the GridCellsX x GridCellsZ world span.
        /// </summary>
        private static RenderTexture CreateMinimapCamera()
        {
            var rtPath = $"{TexturesFolder}/Minimap_RT.renderTexture";
            Directory.CreateDirectory(TexturesFolder);
            DeleteIfExists(rtPath);
            var renderTexture = new RenderTexture(512, 512, 16) { name = "Minimap_RT" };
            AssetDatabase.CreateAsset(renderTexture, rtPath);

            var cameraGO = new GameObject("MinimapCamera", typeof(Camera));
            cameraGO.transform.position = new Vector3(0f, 150f, 0f);
            cameraGO.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var minimapCamera = cameraGO.GetComponent<Camera>();
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = GridCellsX * CellSize * 0.5f;
            minimapCamera.nearClipPlane = 1f;
            minimapCamera.farClipPlane = 400f;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = new Color(0.08f, 0.14f, 0.22f);
            minimapCamera.targetTexture = renderTexture;
            minimapCamera.cullingMask = ~0;
            // No shadows in a 512x512 top-down minimap: at that scale a building's shadow is a
            // pixel or two, but rendering it means a full shadow map pass on every refresh, over
            // the WHOLE map (this camera frames all of it, so nothing it draws is ever culled).
            minimapCamera.GetUniversalAdditionalCameraData().renderShadows = false;

            var updater = cameraGO.AddComponent<MinimapCameraUpdater>();
            var updaterSO = new SerializedObject(updater);
            updaterSO.FindProperty("minimapCamera").objectReferenceValue = minimapCamera;
            updaterSO.ApplyModifiedPropertiesWithoutUndo();

            return renderTexture;
        }

        /// <summary>
        /// The ore veins' four patch models (Tools/blender/orevein1.py, by OreKind) and the glow
        /// under them (Shaders/OreGlow). A missing model leaves that vein a glow alone.
        /// </summary>
        private static void ConfigureOreDeposits(OreDepositSpawner spawner)
        {
            var models = new GameObject[4];
            var names = new[] { "OreVeinIron", "OreVeinCoal", "OreVeinCopper", "OreVeinGold" };
            for (var i = 0; i < names.Length; i++)
            {
                models[i] = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Buildings/{names[i]}.fbx");
                if (models[i] == null) Debug.LogWarning($"[SetupProject] No {names[i]}.fbx -- that vein shows only its glow.");
            }

            const string glowPath = "Assets/_Project/Materials/OreGlow.mat";
            var glow = AssetDatabase.LoadAssetAtPath<Material>(glowPath);
            if (glow == null)
            {
                var shader = Shader.Find("CityBuilder/OreGlow");
                if (shader != null)
                {
                    glow = new Material(shader) { name = "OreGlow" };
                    AssetDatabase.CreateAsset(glow, glowPath);
                }
                else Debug.LogWarning("[SetupProject] Shader CityBuilder/OreGlow not found -- the veins will not glow.");
            }

            var so = new SerializedObject(spawner);
            var array = so.FindProperty("veinModels");
            array.arraySize = models.Length;
            for (var i = 0; i < models.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = models[i];
            so.FindProperty("glowMaterial").objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The harvest bars' shared material (Shaders/HarvestBar) and their icons, handed to them by a HarvestBarSkin on the scene.</summary>
        private static void BuildHarvestBarSkin(ResourceIconLibrary icons)
        {
            const string path = "Assets/_Project/Materials/HarvestBar.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("CityBuilder/HarvestBar");
                if (shader == null) Debug.LogWarning("[SetupProject] Shader CityBuilder/HarvestBar not found -- harvest bars fall back to a plain quad.");
                else
                {
                    material = new Material(shader) { name = "HarvestBar" };
                    AssetDatabase.CreateAsset(material, path);
                }
            }

            var go = new GameObject("HarvestBarSkin");
            var skin = go.AddComponent<HarvestBarSkin>();
            var so = new SerializedObject(skin);
            so.FindProperty("material").objectReferenceValue = material;
            so.FindProperty("icons").objectReferenceValue = icons;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The clouds' sheet material (Shaders/CloudLayer), made once.</summary>
        private static Material CloudLayerMaterial()
        {
            const string path = "Assets/_Project/Materials/CloudLayer.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("CityBuilder/CloudLayer");
            if (shader == null)
            {
                Debug.LogWarning("[SetupProject] Shader CityBuilder/CloudLayer not found -- no clouds.");
                return null;
            }
            material = new Material(shader) { name = "CloudLayer" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
