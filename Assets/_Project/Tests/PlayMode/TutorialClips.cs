using System.Collections;
using System.IO;
using CityBuilder.Buildings;
using CityBuilder.Combat;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Maps;
using CityBuilder.Maps.Archipelago;
using CityBuilder.Saving;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityBuilder.Tests.PlayMode
{
    /// <summary>
    /// The hard tutorial's short looping clips (the user, 2026-12-19): each a few seconds of the game itself showing
    /// one building's main mechanic, photographed frame by frame into playtest_shots/clips/&lt;name&gt;/f000.png...
    /// (Tools/ui/tutorial_clip.py turns them into a sprite sheet + a GIF preview). Card: Design/features/tutorial.md.
    ///     run.ps1 -Steps playmode -Filter TutorialClips -Graphics
    /// </summary>
    [Explicit("Tutorial clips; run on its own with graphics.")]
    public class TutorialClips
    {
        private const int W = 640, H = 400, Fps = 12;

        /// <summary>The Lighthouse goes up at the start island's shore and its light spreads over the fog to the sea.</summary>
        [UnityTest]
        public IEnumerator Lighthouse()
        {
            Assume.That(PlaytestCapture.Available, "No graphics device: run with -Graphics.");
            var mapId = ArchipelagoMapId.For(1);
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            GameSessionIntent.SaveNameToLoad = null;
            GameSessionIntent.NewGameMapId = mapId;
            SceneManager.LoadScene("CityBuilder", LoadSceneMode.Single);
            yield return PlayModeScene.WaitUntilMapIsPhysicsReady(mapId);
            yield return new WaitForSeconds(1f);
            ModalGate.SetBlocked(false);

            var placer = Object.FindAnyObjectByType<BuildingPlacer>();
            typeof(BuildingPlacer).GetField("_chainChecked", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(placer, true);
            if (OrcRaidManager.Instance != null) OrcRaidManager.Instance.RaidsSuspended = true;
            var world = ArchipelagoGenerator.Generate(1);
            var hallData = PlaytestWorld.Building(BuildingIds.TownHall);
            var hall = PlaytestWorld.Place(hallData, world.StartCell - hallData.footprintSize / 2);
            placer.MarkMandatoryBuildingAlreadyPlaced();

            var lightData = PlaytestWorld.Building(BuildingIds.Lighthouse);
            Assert.IsNotNull(lightData, "No Lighthouse in the placer's lists.");
            var cell = NearSpot(world.StartCell, lightData.footprintSize);
            var hallAt = hall.transform.position;
            var light = PlaytestWorld.Place(lightData, cell);
            light.gameObject.SetActive(false);
            var fog = FogOfWarManager.Instance;
            fog.ConcealAll();
                        yield return new WaitForSeconds(2f);

            var grid = GridManager.Instance;
            var centre = cell + lightData.footprintSize / 2;
            var at = grid.GetFootprintCenterWorld(cell, lightData.footprintSize);
            var full = BalanceConfig.Instance.LighthouseLightCells(1);
            var folder = Path.Combine(PlaytestCapture.OutputFolder, "clips", "lighthouse");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);

            var cameraObject = new GameObject("ClipCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 600f;
            var texture = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = texture;
            var image = new Texture2D(W, H, TextureFormat.RGB24, false);

            Time.captureFramerate = Fps * 2;
            const int frames = Fps * 5;
            const float popAt = 0.7f, spreadFrom = 1.1f, spreadTo = 3.4f;
            var scale = light.transform.localScale;
            for (var f = 0; f < frames; f++)
            {
                var t = f / (float)Fps;
                if (t >= popAt && !light.gameObject.activeSelf) light.gameObject.SetActive(true);
                if (light.gameObject.activeSelf)
                {
                    var pop = Mathf.Clamp01((t - popAt) / 0.3f);
                    light.transform.localScale = scale * (pop < 1f ? Mathf.Sin(pop * Mathf.PI * 0.5f) * 1.08f : 1f);
                }
                var spread = Mathf.Clamp01((t - spreadFrom) / (spreadTo - spreadFrom));
                if (spread > 0f) fog.RevealPermanent(centre, Mathf.Max(4, Mathf.RoundToInt(Mathf.SmoothStep(0f, 1f, spread) * full)));
                // close on the plot, then back as far as the light goes
                var back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.9f) / 2.8f));
                var focus = Vector3.Lerp(Vector3.Lerp(at, hallAt, 0.35f), at, back);
                camera.transform.rotation = Quaternion.Euler(Mathf.Lerp(40f, 58f, back), 30f, 0f);
                camera.transform.position = focus - camera.transform.forward * Mathf.Lerp(15f, 110f, back);
                // two plain frames (WaitForEndOfFrame never fires here: PlaytestCapture), each 1/(2*Fps) s
                yield return null;
                yield return null;
                var previous = RenderTexture.active;
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                image.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(folder, $"f{f:000}.png"), image.EncodeToPNG());
            }
            Time.captureFramerate = 0;
            camera.targetTexture = null;
            texture.Release();
            Object.Destroy(cameraObject);
            Assert.IsNotNull(hall);
        }

        /// <summary>A free dry plot a few cells from the Town Hall, inside the circle it clears (as the start chain puts it).</summary>
        private static Vector2Int NearSpot(Vector2Int start, Vector2Int size)
        {
            var grid = GridManager.Instance;
            var map = MeshMapApplier.Instance;
            for (var ring = 7; ring < 40; ring++)
            {
                for (var step = 0; step < ring * 8; step++)
                {
                    var angle = step / (float)(ring * 8) * Mathf.PI * 2f;
                    var cell = start + new Vector2Int(Mathf.RoundToInt(Mathf.Cos(angle) * ring), Mathf.RoundToInt(Mathf.Sin(angle) * ring));
                    if (!grid.IsWithinBounds(cell, size) || !grid.IsAreaFree(cell, size)) continue;
                    var dry = true;
                    for (var x = 0; x < size.x && dry; x++)
                        for (var z = 0; z < size.y && dry; z++)
                            if (map.IsWaterCell(cell + new Vector2Int(x, z)) || map.IsNoBuildCell(cell + new Vector2Int(x, z))) dry = false;
                    if (!dry) continue;
                    if (grid.IsAreaFree(cell - Vector2Int.one, size + 2 * Vector2Int.one)) return cell;
                }
            }
            return start + new Vector2Int(10, 0);
        }
    }
}
