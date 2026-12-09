using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityBuilder.Buildings;
using CityBuilder.Combat;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Maps;
using CityBuilder.Resources;
using CityBuilder.Saving;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityBuilder.Tests.PlayMode
{
    /// <summary>
    /// The Google Play screenshots, taken in the game itself (2026-12-09): raw 1920x1080 frames in
    /// playtest_shots/store/, several angles each, with and without the interface; the user picks one,
    /// Tools/store/make_screenshots.py adds the caption. Card: Design/features/store-listing.md.
    ///     run.ps1 -Steps playmode -Filter StoreShots -Graphics
    /// </summary>
    [Explicit("Store screenshots; run on its own with graphics.")]
    public class StoreShots
    {
        private const string GameSceneName = "CityBuilder";
        private const int W = 1920;
        private const int H = 1080;

        private static string Folder => Path.Combine(PlaytestCapture.OutputFolder, "store");

        /// <summary>Shot 1: a grown medieval town round the castle, people on the streets -- in English and Russian.</summary>
        [UnityTest]
        public IEnumerator Shot1_City()
        {
            Assume.That(PlaytestCapture.Available, "No graphics device: run with -Graphics.");
            Directory.CreateDirectory(Folder);
            var keep = Localization.Language;
            try
            {
                foreach (var lang in new[] { "en", "ru" })
                {
                    Localization.SetLanguage(lang);
                    yield return Load("Map3");
                    BuildTown(out var hall);
                    yield return Live();
                    var at = hall.transform.position + new Vector3(0f, 0f, -1f);
                    var angles = new (string name, float dist, float pitch, float yaw)[]
                    {
                        ("a", 26f, 42f, 205f),
                        ("b", 21f, 34f, 160f),
                        ("c", 17f, 26f, 225f),
                        ("d", 30f, 50f, 135f),
                    };
                    foreach (var a in angles)
                    {
                        // the interface's camera is 60 degrees wide, the clean one 45: closer, so both frame the same town
                        yield return PlaytestCapture.ShootWithUiAt($"store/s1_{a.name}_ui_{lang}", W, H, at, a.dist * 0.72f, a.pitch, a.yaw);
                        if (lang == "en") yield return PlaytestCapture.ShootTo(Path.Combine(Folder, $"s1_{a.name}.png"), W, H, at, a.dist, a.pitch, a.yaw, 45f);
                    }
                }
            }
            finally
            {
                Localization.SetLanguage(keep);
            }
        }

        private static void BuildTown(out BuildingInstance hall)
        {
            var resources = ResourceManager.Instance;
            foreach (var type in new[] { ResourceType.Wood, ResourceType.Stone, ResourceType.Iron, ResourceType.Gold, ResourceType.Coins, ResourceType.Food, ResourceType.Coal })
            {
                resources.SetAmount(type, 99999);
            }

            var castle = PlaytestWorld.Building("Castle");
            var placer = Object.FindAnyObjectByType<BuildingPlacer>();
            Assert.IsNotNull(castle, "No Castle in the placer's lists.");
            var castleCell = PlaytestWorld.FindFreeAreaNearTheMiddle(castle.footprintSize + new Vector2Int(22, 22)) + new Vector2Int(11, 11);
            hall = PlaytestWorld.Place(castle, castleCell);
            placer.MarkMandatoryBuildingAlreadyPlaced();
            if (OrcRaidManager.Instance != null) OrcRaidManager.Instance.RaidsSuspended = true;
            if (FogOfWarManager.Instance != null) FogOfWarManager.Instance.RevealPermanent(castleCell, 400);

            // roads out of the castle on four sides, so the town has streets
            var centre = castleCell + castle.footprintSize / 2;
            var road = PlaytestWorld.Building("Road");
            var grid = GridManager.Instance;
            if (road != null)
            {
                var half = (castle.footprintSize.x + 1) / 2;
                foreach (var dir in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    for (var step = half + 1; step < half + 11; step++)
                    {
                        var cell = centre + dir * step;
                        if (!grid.IsWithinBounds(cell, Vector2Int.one) || !grid.IsAreaFree(cell, Vector2Int.one) || !Dry(cell, Vector2Int.one)) break;
                        PlaytestWorld.Place(road, cell);
                    }
                }
            }

            // the stores first (they end the start chain and lift the caps), then the town
            var town = new[]
            {
                "Warehouse", "Granary", "Treasury", "Barn",
                "Manor", "Cottage", "Cottage", "Cottage", "Cottage", "Hovel", "Cottage", "Manor", "TownSquare", "Church",
                "Windmill", "Farm", "Baker", "Well", "Tavern", "Cottage", "Cottage", "Hovel", "Orchard",
                "Sawmill", "Tower", "Tower", "Flag", "Flag", "DecGarden", "Cottage", "Cottage", "Hovel", "Manor",
                "Cottage", "Cottage", "Hovel", "Smokehouse", "HealerHouse", "Cottage", "Cottage",
                "DecTree", "DecTree", "DecTree", "DecTree", "DecTree", "DecBush", "DecBush", "DecTree", "DecTree",
            };
            var rng = new System.Random(5);
            var placed = new List<BuildingInstance>();
            foreach (var id in town)
            {
                var data = PlaytestWorld.Building(id);
                if (data == null) continue;
                var b = PlaceNear(data, centre, rng);
                if (b != null) placed.Add(b);
            }

            // a grown town: the castle and most houses three or four levels up
            for (var i = 0; i < 3; i++) PlaytestWorld.UpgradeNow(hall);
            foreach (var b in placed)
            {
                var ups = b.Data != null && b.Data.buildingName is "Warehouse" or "Granary" or "Treasury" or "Barn" ? 4 : 2 + rng.Next(2);
                for (var i = 0; i < ups; i++) if (!PlaytestWorld.UpgradeNow(b)) break;
            }

            // the start chain asked for the Warehouse before the stores stood: let it look again, find them, and end
            typeof(BuildingPlacer).GetMethod("TryBeginChain", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(placer, null);
            placer.ClearSelection();
            foreach (var preview in Object.FindObjectsByType<PlacementPreview>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                preview.gameObject.SetActive(false);
            }

            var people = Citizens.CitizenManager.Instance;
            if (people != null) people.AddCitizens(Mathf.Max(0, people.Capacity - people.TotalPopulation - 2));

            // believable numbers on the top bar: most of each store full, none over (an over-full count shows red)
            foreach (var (type, part) in new[] { (ResourceType.Wood, 0.86f), (ResourceType.Stone, 0.72f), (ResourceType.Iron, 0.55f), (ResourceType.Gold, 0.4f),
                (ResourceType.Coins, 0.83f), (ResourceType.Food, 0.78f), (ResourceType.Coal, 0.5f) })
            {
                var cap = resources.GetCapacity(type);
                resources.SetAmount(type, cap == int.MaxValue ? 500 : Mathf.RoundToInt(cap * part));
            }
        }

        /// <summary>Lets the town come alive: residents out, smoke from the chimneys.</summary>
        private static IEnumerator Live()
        {
            Time.timeScale = 4f;
            yield return new WaitForSeconds(12f);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator Load(string mapId)
        {
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            GameSessionIntent.SaveNameToLoad = null;
            GameSessionIntent.NewGameMapId = mapId;
            SceneManager.LoadScene(GameSceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return PlayModeScene.WaitUntilMapIsPhysicsReady(mapId);
            yield return new WaitForSeconds(1.5f);
            ModalGate.SetBlocked(false);
        }

        private static BuildingInstance PlaceNear(BuildingData data, Vector2Int centre, System.Random rng)
        {
            var grid = GridManager.Instance;
            var turns = rng.Next(4);
            var size = turns % 2 == 0 ? data.footprintSize : new Vector2Int(data.footprintSize.y, data.footprintSize.x);
            for (var ring = 4; ring < 20; ring++)
            {
                for (var tries = 0; tries < ring * 6; tries++)
                {
                    var angle = rng.NextDouble() * Mathf.PI * 2f;
                    var cell = centre + new Vector2Int(Mathf.RoundToInt(Mathf.Cos((float)angle) * ring), Mathf.RoundToInt(Mathf.Sin((float)angle) * ring)) - size / 2;
                    var padded = cell - Vector2Int.one;
                    if (!grid.IsWithinBounds(padded, size + 2 * Vector2Int.one) || !grid.IsAreaFree(padded, size + 2 * Vector2Int.one)) continue;
                    if (!Dry(cell, size)) continue;
                    return PlaytestWorld.Place(data, cell, turns);
                }
            }
            return null;
        }

        private static bool Dry(Vector2Int origin, Vector2Int size)
        {
            var map = MeshMapApplier.Instance;
            if (map == null) return true;
            for (var x = 0; x < size.x; x++)
            {
                for (var z = 0; z < size.y; z++)
                {
                    var cell = origin + new Vector2Int(x, z);
                    if (map.IsWaterCell(cell) || map.IsNoBuildCell(cell)) return false;
                }
            }
            return true;
        }
    }
}
