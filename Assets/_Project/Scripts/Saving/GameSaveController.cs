using System;
using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Citizens;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Maps;
using CityBuilder.Resources;
using UnityEngine;

namespace CityBuilder.Saving
{
    /// <summary>
    /// The player saves when and under what name they like (see SaveDialogController). Besides
    /// that each MAP has one autosave slot (AutosaveSlot(mapId); the user, 2026-11-17 -- it was one slot for all, and a
    /// game on another map overwrote it) that overwrites itself, and a manual save on that map deletes it (the manual one
    /// is newer). Written every
    /// autosaveIntervalSeconds of real time (4 minutes, the user's choice), and whenever the app
    /// goes to the background or quits -- on a phone, the moment Android may kill the game and take
    /// everything since the last manual save with it. The autosave never becomes the "current"
    /// save, so the save dialog keeps offering the player's own name.
    /// </summary>
    public class GameSaveController : MonoBehaviour
    {
        /// <summary>A save-format conversion, not balance: an old save's bread is worth this much Food (the Пекарня made 2 bread a flour, it makes 3 Food now).</summary>
        public const float BreadToFood = 1.5f;

        [SerializeField] private BuildingPlacer buildingPlacer;
        [SerializeField] private CitizenManager citizenManager;
        [SerializeField] private GameCalendar gameCalendar;
        [SerializeField] private TaxManager taxManager;
        [SerializeField] private Research.ResearchManager researchManager;
        [SerializeField] private MapTerrainGenerator mapTerrainGenerator;
        [SerializeField] private MeshMapApplier meshMapApplier;
        [SerializeField] private List<BuildingData> knownBuildings = new List<BuildingData>();

        private Dictionary<string, BuildingData> _catalog;
        private GameSaveData _pendingLoad;

        public string CurrentSaveName { get; private set; } = string.Empty;

        /// <summary>
        /// The autosave's file name. It starts with '_', which SaveSystem.SanitizeName strips from
        /// anything the player types, so no save the player names can ever collide with it.
        /// </summary>
        public const string AutosaveName = "_autosave";

        /// <summary>The autosave slot of one map: "_autosave_" + its map id (a new game on the same map replaces it).</summary>
        public static string AutosaveSlot(string mapId) =>
            string.IsNullOrEmpty(mapId) ? AutosaveName : AutosaveName + "_" + mapId;

        /// <summary>Whether a slot is an autosave (a map's, or the old shared one).</summary>
        public static bool IsAutosave(string slot) =>
            slot == AutosaveName || (slot != null && slot.StartsWith(AutosaveName + "_"));

        /// <summary>
        /// The one shared autosave of before 2026-11-17 becomes its map's autosave (unless that map already has a newer
        /// one). Called before the saves are listed.
        /// </summary>
        public static void MigrateSharedAutosave()
        {
            if (!SaveSystem.SaveExists(AutosaveName)) return;
            var data = SaveSystem.Load(AutosaveName);
            var slot = AutosaveSlot(data?.mapId);
            if (slot == AutosaveName) return;
            SaveSystem.Replace(AutosaveName, slot);
        }

        /// <summary>The map this game is on.</summary>
        public string CurrentMapId => meshMapApplier != null && !string.IsNullOrEmpty(meshMapApplier.CurrentMapId)
            ? meshMapApplier.CurrentMapId
            : (mapTerrainGenerator != null ? mapTerrainGenerator.CurrentMapId : string.Empty);

        [SerializeField] private float autosaveIntervalSeconds = 240f;
        private float _sinceAutosave;

        /// <summary>Seconds of real time between autosaves (unscaled: a paused game still has a player who can lose it).</summary>
        public float AutosaveIntervalSeconds
        {
            get => autosaveIntervalSeconds;
            set => autosaveIntervalSeconds = Mathf.Max(1f, value);
        }

        /// <summary>Map id carried by the save being loaded this session, resolved in Awake so MapTerrainGenerator's Start() can read it. Empty when starting a fresh game.</summary>
        public string LoadedMapId { get; private set; } = string.Empty;

        /// <summary>The loaded save's season (summer in a save from before seasons were kept); null when no save was loaded.</summary>
        public Core.MapSeason? LoadedSeason { get; private set; }

        private void Awake()
        {
            _catalog = new Dictionary<string, BuildingData>();
            foreach (var data in knownBuildings)
            {
                if (data != null) _catalog[data.buildingName] = data;
            }

            var nameToLoad = GameSessionIntent.SaveNameToLoad;
            GameSessionIntent.SaveNameToLoad = null;
            CityBuilder.Core.SandboxAnalytics.Opened(nameToLoad);
            // a new game, or a dungeon (which reads the town's record from its slot): no bosses slain yet here
            if (string.IsNullOrEmpty(nameToLoad))
            {
                // a new world takes the sandbox screen's settings (the defaults for every other game)
                Core.WorldSettings.Current = GameSessionIntent.NewGameWorld != null ? GameSessionIntent.NewGameWorld.Clone() : new Core.WorldSettings();
                Tutorial.TutorialOffer.Clock = 0f;
                UI.DevGiftBanner.Count = 0;
                UI.DevGiftBanner.Wait = 0f;
                GameSessionIntent.NewGameWorld = null;
                Dungeon.DungeonRecord.Load(null);
                Maps.Archipelago.TideCaches.LoadLooted(null);
                return;
            }

            _pendingLoad = SaveSystem.Load(nameToLoad);
            GameSessionIntent.NewGameWorld = null;
            Core.WorldSettings.Current = _pendingLoad?.worldSettings != null ? _pendingLoad.worldSettings.Clone() : new Core.WorldSettings();
            Tutorial.TutorialOffer.Clock = _pendingLoad != null ? _pendingLoad.tutorialOfferClock : -1f;
            UI.DevGiftBanner.Count = _pendingLoad != null ? _pendingLoad.devGiftCount : 0;
            UI.DevGiftBanner.Wait = _pendingLoad != null ? _pendingLoad.devGiftWait : 0f;
            if (_pendingLoad == null) return;
            Dungeon.DungeonRecord.Load(_pendingLoad.dungeonBossesSlain, _pendingLoad.dungeonCrystalsTaken, _pendingLoad.dungeonHirelings, _pendingLoad.dungeonPotions);
            Maps.Archipelago.TideCaches.LoadLooted(_pendingLoad.tideCachesLooted);

            // Resuming from the autosave gives no name to save back under: the dialog should ask
            // for one, not offer "_autosave".
            CurrentSaveName = IsAutosave(nameToLoad) ? string.Empty : nameToLoad;
            if (GameSessionIntent.SaveNameAfterLoad != null)
            {
                CurrentSaveName = GameSessionIntent.SaveNameAfterLoad;
                GameSessionIntent.SaveNameAfterLoad = null;
            }
            LoadedMapId = _pendingLoad.mapId;
            LoadedSeason = System.Enum.IsDefined(typeof(Core.MapSeason), _pendingLoad.season) ? (Core.MapSeason)_pendingLoad.season : Core.MapSeason.Summer;

            // Marked here (Awake, guaranteed to run before every Start() in the scene,
            // including BuildingPlacer's) so its Start() doesn't force-select the Town Hall
            // again for what is actually a resumed game. Actually instantiating the saved
            // buildings/resources needs GridManager/ResourceManager/CitizenManager's singletons,
            // which are only guaranteed ready once every Awake() has run — so that part waits
            // for Start() below.
            if (_pendingLoad.mandatoryBuildingPlaced && buildingPlacer != null)
            {
                buildingPlacer.MarkMandatoryBuildingAlreadyPlaced();
            }
        }

        private void Start()
        {
            var lookAt = GameSessionIntent.LookAtAfterLoad;
            if (lookAt.HasValue) StartCoroutine(LookAfterLoad(lookAt.Value));
            GameSessionIntent.LookAtAfterLoad = null;
            if (_pendingLoad == null) return;
            ApplyLoadedState(_pendingLoad);
            _pendingLoad = null;
            // a resumed save opens on the Town Hall (the user 2026-11-16: it opened "who knows where")
            if (!lookAt.HasValue) StartCoroutine(LookAtTownHallAfterLoad());
        }

        private System.Collections.IEnumerator LookAtTownHallAfterLoad()
        {
            // the hall may come back only once the map is laid, and the loading screen may still be up: wait for both
            // (the user, 2026-11-17: a sandbox save opened far from the Town Hall -- the look gave up at frame 3)
            var waited = 0f;
            CityBuilder.Buildings.BuildingInstance hall = null;
            while (waited < 20f)
            {
                hall = CityBuilder.Buildings.BuildingInstance.TownHall;
                if (hall != null && !CityBuilder.UI.LoadingScreen.Busy) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (hall == null) yield break;
            var rig = FindAnyObjectByType<CityBuilder.CameraControl.RTSCameraController>();
            var centre = HallCentre(hall);
            if (rig != null) rig.JumpTo(centre);
            // and once more when everything has settled: something else (a map's own start view) may move it after
            yield return new WaitForSecondsRealtime(0.6f);
            if (rig != null && hall != null) rig.JumpTo(HallCentre(hall));
        }

        /// <summary>The middle of the hall's footprint, not its corner.</summary>
        private static Vector3 HallCentre(CityBuilder.Buildings.BuildingInstance hall)
        {
            var grid = CityBuilder.Grid.GridManager.Instance;
            return grid != null ? grid.GetFootprintCenterWorld(hall.OriginCell, hall.RotatedFootprint()) : hall.transform.position;
        }

        /// <summary>The camera to a spot once the loaded game has settled (whatever looked at the Town Hall first).</summary>
        private System.Collections.IEnumerator LookAfterLoad(Vector3 at)
        {
            for (var frame = 0; frame < 3; frame++) yield return null;
            var rig = FindAnyObjectByType<CityBuilder.CameraControl.RTSCameraController>();
            if (rig != null) rig.JumpTo(at);
            // and once more when the loading screen is gone and the land has settled: something
            // still took the view to the Town Hall after a dungeon (the user, 2026-11-02)
            yield return new WaitForSecondsRealtime(0.5f);
            if (rig != null) rig.JumpTo(at);
        }

        private void Update()
        {
            if (!CanAutosave) return;
            _sinceAutosave += Time.unscaledDeltaTime;
            if (_sinceAutosave >= autosaveIntervalSeconds) Autosave();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Autosave();
        }

        private void OnApplicationQuit() => Autosave();

        /// <summary>
        /// Nothing worth keeping before the Town Hall stands -- a new game starts there anyway. And
        /// never an Invasion run: it is ranked, and a run that could be reloaded could be replayed
        /// (the user, 2026-10-20: a dropped run is not resumed).
        /// </summary>
        private bool CanAutosave => (buildingPlacer == null || !buildingPlacer.IsPlacingMandatoryBuilding) && !Invasion.InvasionMode.IsActive
            && !Dungeon.DungeonMode.IsActive && !Tutorial.TutorialMode.IsActive && !Campaign.CityDefenceMode.IsActive;

        /// <summary>Writes the autosave slot now and starts the interval over. Does not touch CurrentSaveName.</summary>
        public void Autosave()
        {
            _sinceAutosave = 0f;
            if (!CanAutosave) return;
            try
            {
                var data = CollectSaveData();
                SaveSystem.Save(AutosaveSlot(data.mapId), data);
            }
            catch (Exception e)
            {
                // A full disk or a revoked folder must not take the running game down with it.
                Debug.LogWarning($"[GameSaveController] Autosave failed: {e.Message}");
            }
        }

        /// <summary>Explicit, player-triggered save under the given (already sanitized) name.</summary>
        public void SaveGame(string saveName)
        {
            // below ground the game is the dungeon, not the town: the town waits in its own slot
            if (string.IsNullOrEmpty(saveName) || Dungeon.DungeonMode.IsActive) return;
            CityBuilder.Core.SandboxAnalytics.Log("sb_save_manual", "day", Core.GameCalendar.Instance != null ? Core.GameCalendar.Instance.CurrentDay : 0);
            CurrentSaveName = saveName;
            var data = CollectSaveData();
            SaveSystem.Save(saveName, data);
            // the manual save is newer than this map's autosave: the autosave goes (the user, 2026-11-17)
            if (!IsAutosave(saveName)) SaveSystem.Delete(AutosaveSlot(data.mapId));
        }

        /// <summary>Writes the game as it stands into this slot, leaving CurrentSaveName alone (the town before its heroes go down).</summary>
        public void WriteSlot(string slot) => SaveSystem.Save(slot, CollectSaveData());

        /// <summary>The town before the tutorial launched from its banner (Tutorial.TutorialOffer): written into this map's
        /// autosave slot, which is returned (null if nothing could be written).</summary>
        public string WriteReturnSlot()
        {
            try
            {
                var data = CollectSaveData();
                var slot = AutosaveSlot(data.mapId);
                SaveSystem.Save(slot, data);
                return slot;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameSaveController] Tutorial return save failed: {e.Message}");
                return null;
            }
        }

        private void ApplyLoadedState(GameSaveData data)
        {
            if (citizenManager != null)
            {
                citizenManager.SetPopulation(data.population);
                // After the headcount, which it is clamped into, and before the buildings, whose
                // restored worker counts were written by a save that already knew who was ill.
                citizenManager.SetSickPopulation(data.sickPopulation);
            }

            if (gameCalendar != null)
            {
                gameCalendar.SetCurrentDay(data.currentDay);
                if (data.botRelationsSaved) Diplomacy.BotRelations.Restore(data.botRelations, data.botStance, data.botWarSeconds, data.botWarRazed, data.botWarsFought);
                if (data.diplomacySaved)
                    Diplomacy.DiplomacyRules.Restore(data.diplomacyDayClock, data.diplomacyDaysSinceHelp, data.diplomacyGiftSent, data.diplomacyEdgeShown,
                        data.diplomacyOffers, data.diplomacyTaken, data.diplomacyDeals, data.diplomacyRefreshLeft);
                if (data.botCastleSaved && Bot.BotKingdom.Instance != null) Bot.BotKingdom.Instance.Restore(data.botHallRazed, data.botMissing, data.botRazedByTown);
            }

            if (taxManager != null)
            {
                taxManager.SetTaxRate(data.taxRatePercent);
            }
            CityBuilder.Combat.ArmyManager.CapPct = data.soldierCapPct;

            var bread = 0;
            foreach (var entry in data.resources)
            {
                if (entry.type == ResourceType.Bread)
                {
                    bread += entry.amount;
                    continue;
                }
                ResourceManager.Instance.SetAmount(entry.type, entry.amount);
            }
            // One food counter since 2026-10-25: an old save's bread is baked into Food at the
            // Пекарня's new rate (a flour made 2 bread then, makes 3 Food now).
            if (bread > 0) ResourceManager.Instance.Add(ResourceType.Food, Mathf.CeilToInt(bread * BreadToFood));

            ResourceManager.Instance.RestoreLifetimeProduced(data.lifetimeProduced);

            // Before the buildings: a restored building asks whether its level is researched the
            // moment it is placed, and a fresh ResearchManager would answer "no".
            if (researchManager != null)
            {
                var underWay = new List<Research.ResearchManager.Running>();
                foreach (var entry in data.runningResearch)
                {
                    underWay.Add(new Research.ResearchManager.Running { Topic = Research.ResearchCatalog.ById(entry.topicId), Elapsed = entry.elapsedSeconds, PaidCoins = entry.paidCoins, PaidCrystals = entry.paidCrystals });
                }
                // a save from before parallel research keeps its one research
                if (data.runningResearch.Count == 0 && !string.IsNullOrEmpty(data.currentResearchId))
                {
                    underWay.Add(new Research.ResearchManager.Running { Topic = Research.ResearchCatalog.ById(data.currentResearchId), Elapsed = data.currentResearchElapsedSeconds, PaidCoins = data.currentResearchPaidCoins });
                }
                researchManager.RestoreFromSave(data.completedResearch, underWay);
            }

            var shipManager = Ships.ShipManager.Instance;
            if (shipManager != null && data.ships != null)
            {
                shipManager.ClearForLoad();
                foreach (var ship in data.ships)
                {
                    var unit = shipManager.Spawn((Ships.ShipKind)ship.kind, new Vector3(ship.x, 0f, ship.z), Quaternion.Euler(0f, ship.yaw, 0f), ship.health);
                    unit.GraceCells = ship.graceCells;
                    if (!unit.IsOrc) continue;
                    unit.OrcRaid = ship.orcRaid;
                    unit.OrcCargo = ship.orcCargo;
                    unit.OrcLevel = Mathf.Max(1, ship.orcLevel);
                    unit.OrcDestination = new Vector3(ship.destX, Ships.ShipManager.WaterLevel, ship.destZ);
                    unit.OrcHomeward = ship.homeward;
                }
                if (data.orcShipyardSaved) shipManager.RestoreOrcShipyard(data.orcShipyardHealth, data.orcShipyardRebuildIn);
                if (data.shoalsSaved && shipManager.HasSea) shipManager.RestoreShoals(data.shoals);
            }

            foreach (var entry in data.buildings)
            {
                if (!_catalog.TryGetValue(entry.buildingName, out var buildingData) || buildingData.prefab == null) continue;

                var cell = new Vector2Int(entry.cellX, entry.cellY);
                // Rotated 90/270 means the footprint's X/Z are swapped for grid-occupancy
                // purposes -- matches BuildingPlacer.RotatedFootprint at placement time.
                var footprint = entry.rotationSteps % 2 == 0
                    ? buildingData.footprintSize
                    : new Vector2Int(buildingData.footprintSize.y, buildingData.footprintSize.x);
                var center = GridManager.Instance.GetFootprintCenterWorld(cell, footprint);
                var rotation = Quaternion.Euler(0f, entry.rotationSteps * 90f, 0f);
                var instance = Instantiate(buildingData.prefab, center, rotation);

                var buildingInstance = instance.GetComponent<BuildingInstance>();
                if (buildingInstance == null) buildingInstance = instance.AddComponent<BuildingInstance>();
                buildingInstance.Initialize(buildingData, cell, entry.rotationSteps);
                buildingInstance.SetLevel(entry.level);
                // entry.currentHealth is 0 for saves made before this field existed (missing JSON
                // field deserializes to the int default) -- treat that as "unknown", not "destroyed".
                var health = entry.currentHealth > 0 ? entry.currentHealth : buildingData.LevelStats(entry.level).maxHealth;
                buildingInstance.SetCondition(health, entry.decay);

                GridManager.Instance.SetAreaOccupied(cell, footprint, true);

                if (buildingData.isRoad && RoadNetwork.Instance != null)
                {
                    for (var x = 0; x < footprint.x; x++)
                    {
                        for (var z = 0; z < footprint.y; z++)
                        {
                            RoadNetwork.Instance.RegisterRoad(cell + new Vector2Int(x, z));
                        }
                    }
                }

                // half built, or halfway up a level: the hammer goes on where it stopped
                if (entry.siteRemaining > 0f)
                {
                    if (entry.siteUpgrade) buildingInstance.ResumeUpgrade(entry.siteRemaining, entry.siteTotal);
                    else buildingInstance.BuildOnTimer(entry.siteRemaining, entry.siteTotal);
                }

                StoreLedger.Load(buildingInstance, entry.stock);

                var production = instance.GetComponent<ProductionBuilding>();
                if (production != null)
                {
                    // Before the workers: the recipe decides what those workers will be making on
                    // the very first tick after the load.
                    production.SelectRecipeById(entry.selectedRecipeId);
                    if (entry.assignedWorkers > 0 || entry.workersCapped) production.SetAssignedWorkers(entry.assignedWorkers, entry.workersCapped);
                    if (entry.wantedWorkers >= 0) production.RestoreWanted(entry.wantedWorkers);
                }
            }

            // the ruins of what the orcs or the bot burnt down (sandbox)
            for (var i = BuildingRuin.All.Count - 1; i >= 0; i--)
            {
                // the bot's ruins are its own: BotKingdom.Restore lays them from the save's missing slots
                if (BuildingRuin.All[i] != null && !BuildingRuin.All[i].IsBot) Destroy(BuildingRuin.All[i].gameObject);
            }
            if (data.ruins != null)
            {
                foreach (var entry in data.ruins)
                {
                    if (!_catalog.TryGetValue(entry.buildingName, out var ruinData)) continue;
                    var ruin = BuildingRuin.Restore(ruinData, new Vector2Int(entry.cellX, entry.cellY), entry.rotationSteps, entry.level, entry.pieces, entry.cells);
                    if (ruin != null && entry.stock != null) ruin.HeldStock = new List<ResourceAmount>(entry.stock);
                }
            }

            // after the buildings: each store's goods as they lay, the overflow, the totals squared up (StoreLedger)
            if (StoreLedger.Active) StoreLedger.Restored(data.storesSaved, data.storeOverflow);

            var restoredGroups = RestoreArmy(data);
            RestoreHeroes(data);
            var restoredOrcs = RestoreRaids(data);
            // Last of the three: an attack order points at the portal or at an orc, and neither of
            // them exists until RestoreRaids above has put them back.
            RestoreArmyOrders(data, restoredGroups, restoredOrcs);

            // After the army: what the settlement has to feed tomorrow counts its soldiers too.
            FoodConsumptionManager.Instance?.RestoreFromSave(data.hungryDaysInARow, data.recentStarvationDeaths);

            // After the buildings, which is the whole point: MigrationManager decides whether a
            // settlement exists by asking whether a Town Hall is standing, and until the loop
            // above ran, none was.
            Citizens.MigrationManager.Instance?.RestoreFromSave(data.migrationTimerSeconds, data.settlingInSecondsRemaining, data.hazardGraceRemaining);

            RestoreRocks(data);
            RestoreFires(data);
            Citizens.SicknessManager.Instance?.RestoreFromSave(data.sicknessUntreatedDays);
            RestorePatients(data);
            RestoreTheDead(data);
            UI.CrystalMines.Instance?.RestoreFromSave(data.crystalMineStored);
        }

        /// <summary>The sandbox's dead, graves and plague (after the buildings).</summary>
        private static void RestoreTheDead(GameSaveData data)
        {
            var graves = new List<KeyValuePair<BuildingInstance, int>>();
            if (data.graves != null)
                foreach (var g in data.graves)
                {
                    var cemetery = FindBuildingAt(new Vector2Int(g.cellX, g.cellY));
                    if (cemetery != null) graves.Add(new KeyValuePair<BuildingInstance, int>(cemetery, g.dead));
                }
            Citizens.Remains.Instance?.RestoreFromSave(data.bodies, graves);
            var outbreaks = new List<Citizens.Plague.Outbreak>();
            if (data.outbreaks != null)
                foreach (var o in data.outbreaks)
                    outbreaks.Add(new Citizens.Plague.Outbreak { Island = o.island, People = o.people, Deaths = o.deaths, Calm = o.calm, BannerShown = o.bannerShown });
            Citizens.Plague.Instance?.RestoreFromSave(outbreaks, data.plagueShield);
            if (Maps.Hunting.Instance != null)
            {
                var herds = new List<Maps.Hunting.SavedHerd>();
                if (data.herds != null)
                    foreach (var h in data.herds)
                        herds.Add(new Maps.Hunting.SavedHerd { Kind = h.kind, Size = h.size, Total = h.total, Alive = h.alive, Island = h.island, X = h.x, Z = h.z, Life = h.life });
                Maps.Hunting.Instance.RestoreFromSave(data.huntClock, herds);
            }
            if (Maps.Predators.Instance != null)
            {
                var caves = new List<Maps.Predators.SavedCave>();
                if (data.predCaves != null)
                    foreach (var c in data.predCaves)
                        caves.Add(new Maps.Predators.SavedCave { Island = c.island, X = c.x, Y = c.y, Z = c.z, Yaw = c.yaw });
                Maps.Predators.Instance.RestoreFromSave(data.predClock, data.predNext > 0f ? data.predNext : -1f, caves);
            }
            if (Maps.IslePortals.Instance != null)
            {
                var portals = new List<Maps.IslePortals.SavedPortal>();
                if (data.islePortals != null)
                    foreach (var p in data.islePortals)
                        portals.Add(new Maps.IslePortals.SavedPortal { Island = p.island, Guard = p.guard, X = p.x, Y = p.y, Z = p.z, Yaw = p.yaw, Closed = p.closed });
                Maps.IslePortals.Instance.RestoreFromSave(portals);
            }
        }

        /// <summary>The sandbox Лечебница's patients, each back in his house and his bed with his clocks (after the buildings).</summary>
        private static void RestorePatients(GameSaveData data)
        {
            var infirmary = Citizens.Infirmary.Instance;
            if (infirmary == null || data.patients == null) return;
            var patients = new List<Citizens.Infirmary.Patient>();
            foreach (var entry in data.patients)
            {
                var home = entry.hasHome ? FindBuildingAt(new Vector2Int(entry.homeX, entry.homeY)) : null;
                var bed = entry.hasBed ? FindBuildingAt(new Vector2Int(entry.bedX, entry.bedY)) : null;
                patients.Add(new Citizens.Infirmary.Patient
                {
                    Home = home,
                    Island = home != null ? Citizens.HousePeople.IslandOf(home) : -1,
                    Bed = Citizens.Infirmary.IsHealer(bed) ? bed : null,
                    Waited = entry.waited,
                    Treated = entry.treated,
                    Order = entry.order,
                    Inside = entry.inside && Citizens.Infirmary.IsHealer(bed),
                });
            }
            infirmary.RestoreFromSave(patients);
        }

        /// <summary>
        /// Sets alight again everything that was burning, as far in as it was.
        ///
        /// After the buildings, obviously -- but also after the ROCKS, for no reason other than
        /// keeping every "put the world back" pass in one place at the end of the load.
        /// </summary>
        private static void RestoreFires(GameSaveData data)
        {
            Buildings.FireManager.Instance?.RestoreShield(data.fireShield);
            if (data.fires == null || data.fires.Count == 0) return;

            foreach (var entry in data.fires)
            {
                var cell = new Vector2Int(entry.cellX, entry.cellY);
                var building = FindBuildingAt(cell);
                if (building == null) continue;

                var fire = Buildings.FireManager.Ignite(building, null, force: true);
                if (fire != null) fire.Restore(entry.elapsedSeconds, entry.strength);
            }
        }

        private static BuildingInstance FindBuildingAt(Vector2Int cell)
        {
            foreach (var instance in FindObjectsByType<BuildingInstance>(FindObjectsSortMode.None))
            {
                if (instance.IsBot) continue;   // the bot kingdom's, not the town's
                if (instance.OriginCell == cell) return instance;
            }
            return null;
        }

        /// <summary>
        /// Puts back the exact boulders the save was made with, each as worked-out as it was.
        /// Runs after the buildings so the cells a restored building sits on are already marked
        /// occupied -- a boulder never shared a cell with a building when the save was written,
        /// and it must not be dropped onto one now.
        /// </summary>
        private static void RestoreRocks(GameSaveData data)
        {
            var spawner = Maps.RockSpawner.Instance;
            if (spawner == null || data.rocks == null || data.rocks.Count == 0) return;

            var rocks = new List<(Vector2Int cell, int remaining)>(data.rocks.Count);
            foreach (var entry in data.rocks)
            {
                rocks.Add((new Vector2Int(entry.cellX, entry.cellY), entry.remaining));
            }

            spawner.RestoreFromSave(rocks);
        }

        /// <summary>
        /// Puts the portals, the raid clock and the orcs already in the field back. Runs here in
        /// Start rather than being left to OrcRaidManager's own Update, which opens the portals on
        /// the first frame it sees a Town Hall -- and the buildings above have just given it one.
        /// </summary>
        private static List<Combat.OrcUnit> RestoreRaids(GameSaveData data)
        {
            // In save order, so a group's attack order can find the orc it was chasing by the
            // position that orc had in the saved list.
            var restored = new List<Combat.OrcUnit>();

            var raids = Combat.OrcRaidManager.Instance;
            if (raids == null) return restored;

            var campBuildings = new List<Combat.OrcRaidManager.CampBuildingRestoreState>();
            if (data.orcCampBuildings != null)
            {
                foreach (var entry in data.orcCampBuildings)
                {
                    campBuildings.Add(new Combat.OrcRaidManager.CampBuildingRestoreState(entry.portalCell,
                        (Combat.OrcCampBuildingKind)entry.kind, entry.cell, entry.yaw, entry.health));
                }
            }
            var camps = new List<Combat.OrcRaidManager.CampRestoreState>();
            if (data.orcCamps != null)
            {
                foreach (var entry in data.orcCamps)
                {
                    camps.Add(new Combat.OrcRaidManager.CampRestoreState(entry.portalCell, entry.level, entry.maxLevel,
                        entry.rank, entry.quarters, entry.cleared));
                }
            }
            // Old camp buildings belong to the old camps' plan; a save without camp states drops them.
            if (camps.Count == 0) campBuildings.Clear();
            raids.RestoreFromSave(data.portalPlaced, ReadSavedPortals(data), data.closedPortalCells, camps, campBuildings,
                data.secondsUntilNextRaid, data.hasMainPortal ? data.mainPortalCell : (Vector2Int?)null);
            // A cheat flag, and saved for exactly that reason: raids that switch themselves back on
            // at the next load arrive in the middle of whatever they were switched off to watch.
            raids.RaidsSuspended = data.raidsSuspended;
            raids.RestoreWaves(data.wavePhase, data.wavesDone, data.waveRaid, data.waveQueue, data.waveSiege, data.waveHelped,
                data.waveHelpNext, data.waveSnapped, data.waveSnap, data.waveSnapBroken, data.waveBeach, data.waveLevel, data.waveTorches);

            if (data.freedPrisoners != null)
            {
                foreach (var prisoner in data.freedPrisoners) Combat.FreedPrisoner.Spawn(prisoner.position, prisoner.health);
            }

            if (data.orcs == null) return restored;
            foreach (var orc in data.orcs)
            {
                var unit = raids.RestoreOrc(orc.position, orc.level, orc.currentHealth, orc.kind);
                if (orc.wave) raids.RestoreWaveOrc(unit, orc.siege, orc.currentHealth);
                restored.Add(unit);
            }

            return restored;
        }

        /// <summary>
        /// The portals the save holds, in save order.
        ///
        /// Falls back to the single-portal fields the save used to carry when the list is empty but
        /// a portal was placed: without this, loading a save written before the map had five
        /// portals would open none at all -- and the flag alone would then leave that map
        /// permanently un-raided and unwinnable.
        /// </summary>
        private static List<Combat.OrcRaidManager.PortalRestoreState> ReadSavedPortals(GameSaveData data)
        {
            var portals = new List<Combat.OrcRaidManager.PortalRestoreState>();

            if (data.portals != null && data.portals.Count > 0)
            {
                foreach (var entry in data.portals)
                {
                    portals.Add(new Combat.OrcRaidManager.PortalRestoreState(entry.cell, entry.health, entry.main));
                }

                return portals;
            }

            // A legacy health of zero is the other meaningful case: the one portal had already been
            // destroyed, and an empty list next to a true flag is exactly how that reads today.
            if (data.portalPlaced && data.portalHealth > 0)
            {
                portals.Add(new Combat.OrcRaidManager.PortalRestoreState(data.portalCell, data.portalHealth));
            }

            return portals;
        }

        /// <summary>
        /// Rebuilds the army the save was written with. Runs after the research above, not before:
        /// a soldier reads its health and damage off the level its type has been researched to, and
        /// a militia restored against a fresh ResearchManager would come back at level 1.
        /// </summary>
        /// <summary>The ship this one sails on, 1-based as the save writes it; 0 on land.</summary>
        private static int AboardShip(Combat.SoldierUnit unit) => Ships.ShipManager.Instance != null ? Ships.ShipManager.Instance.ShipIndexOf(unit) + 1 : 0;

        private static List<Combat.ArmyGroup> RestoreArmy(GameSaveData data)
        {
            // Parallel to data.armyGroups, so the orders pass below can pair the two up by index.
            var restored = new List<Combat.ArmyGroup>();

            var army = Combat.ArmyManager.Instance;
            if (army == null || data.armyGroups == null) return restored;

            foreach (var groupEntry in data.armyGroups)
            {
                var group = RestoreGroupOf(army, groupEntry);
                restored.Add(group);
                if (groupEntry.soldiers == null) continue;

                foreach (var soldier in groupEntry.soldiers)
                {
                    var type = soldier.type >= 0 ? (Combat.SoldierType)soldier.type : groupEntry.type;
                    var into = group;
                    // a save from before the squads: a machine gets a group of its own, a soldier joins the Garrison
                    if (groupEntry.kind == Combat.ArmyGroupKind.Type && Combat.ArmyManager.UsesSquads)
                        into = Combat.SoldierStats.IsMachine(type) ? army.RestoreMachine(type, groupEntry.holdPosition) : army.Garrison;
                    var unit = army.RestoreSoldier(into, soldier.position, soldier.currentHealth, type);
                    if (into.IsGarrison) into.SetPost(unit, soldier.hasPost ? soldier.post : soldier.position);
                    if (soldier.aboardShip > 0) Ships.ShipManager.Instance?.RestoreAboard(soldier.aboardShip - 1, unit);
                }
            }

            return restored;
        }

        /// <summary>The group a saved entry stands for: the Garrison, a squad, a machine, or (in a run, or an older save) a type group.</summary>
        private static Combat.ArmyGroup RestoreGroupOf(Combat.ArmyManager army, ArmyGroupEntry entry)
        {
            switch (entry.kind)
            {
                case Combat.ArmyGroupKind.Garrison:
                    return army.Garrison;
                case Combat.ArmyGroupKind.Squad:
                    var squad = army.RestoreSquad(entry.holdPosition, entry.squadName, entry.crest);
                    squad.SetPriority(entry.priority);
                    squad.AutoRefill = entry.autoRefill;
                    squad.FollowHero = entry.followHero;
                    squad.SetBehaviour(entry.behaviour);
                    squad.SetFormation(entry.formation);
                    if (entry.wanted != null)
                        for (var w = 0; w + 1 < entry.wanted.Count; w += 2) squad.SetWanted((Combat.SoldierType)entry.wanted[w], entry.wanted[w + 1]);
                    return squad;
                case Combat.ArmyGroupKind.Machine:
                    return army.RestoreMachine(entry.type, entry.holdPosition);
                default:
                    // an older save in the sandbox: its soldiers are dealt out above; the group still
                    // stands so the orders pass pairs entries and groups by index
                    if (Combat.ArmyManager.UsesSquads) return army.Garrison;
                    return army.RestoreGroup(entry.type, entry.holdPosition, entry.priority);
            }
        }

        /// <summary>The heroes, as they were: where they stood, their levels, down or not (HeroRoster).</summary>
        private static void RestoreHeroes(GameSaveData data)
        {
            var roster = Combat.HeroRoster.Instance;
            if (roster == null || data.heroes == null) return;
            foreach (var entry in data.heroes)
            {
                roster.Restore(entry.type, entry.position, entry.level, entry.experience, entry.currentHealth, entry.fallen, entry.respawnRemaining);
                if (entry.aboardShip <= 0 || entry.fallen) continue;
                foreach (var hero in roster.Heroes)
                {
                    if (hero != null && hero.Type == entry.type && hero.Unit != null) Ships.ShipManager.Instance?.RestoreAboard(entry.aboardShip - 1, hero.Unit);
                }
            }
        }

        /// <summary>
        /// Re-issues the two things the player chose that the groups cannot work out again for
        /// themselves: what each group was ordered to attack, and which group was selected.
        ///
        /// Separate from RestoreArmy because both answers live outside the army -- an attack target
        /// is a portal or an orc, and neither exists until the raid restore has run.
        /// </summary>
        private static void RestoreArmyOrders(GameSaveData data, List<Combat.ArmyGroup> groups, List<Combat.OrcUnit> orcs)
        {
            var army = Combat.ArmyManager.Instance;
            if (army == null) return;

            for (var i = 0; i < groups.Count && i < data.armyGroups.Count; i++)
            {
                var entry = data.armyGroups[i];
                // the Garrison takes no orders (an older save's type groups all became it)
                if (groups[i].IsGarrison) continue;
                switch (entry.attackTargetKind)
                {
                    case ArmyAttackTargetKind.Portal:
                        // The restore above rebuilds the portals in save order, so the saved index
                        // picks out the same one. Out of range means the portal was destroyed
                        // between the save and this load -- impossible today, but the group simply
                        // holds, which is what it would have done a moment after its target fell.
                        if (entry.attackTargetPortalIndex >= 0 && entry.attackTargetPortalIndex < Combat.OrcPortal.All.Count)
                        {
                            groups[i].RestoreAttackOrder(Combat.OrcPortal.All[entry.attackTargetPortalIndex]);
                        }
                        break;
                    case ArmyAttackTargetKind.Orc:
                        // Out of range means the save predates this field, or the orc list came
                        // back shorter -- either way the group simply holds, which is what it would
                        // have done a moment after its target died anyway.
                        if (entry.attackTargetOrcIndex >= 0 && entry.attackTargetOrcIndex < orcs.Count)
                        {
                            groups[i].RestoreAttackOrder(orcs[entry.attackTargetOrcIndex]);
                        }
                        break;
                }
            }

            // Restored last, and deliberately not folded into the loop above: selection belongs to
            // the player rather than to a group, and the index means nothing until every group is
            // back in place.
            if (data.selectedGroupIndex >= 0 && data.selectedGroupIndex < groups.Count && !groups[data.selectedGroupIndex].IsGarrison)
            {
                army.SelectGroup(groups[data.selectedGroupIndex]);
            }
        }

        /// <summary>
        /// Writes down what a group was ordered to attack, in terms the load can find again.
        ///
        /// A target that has already died is left as None. That is not laziness: the order was over
        /// anyway, and an index pointing at a dead orc would restore an attack on whichever orc
        /// ends up in that slot instead.
        /// </summary>
        private static void WriteAttackOrder(Combat.ArmyGroup group, ArmyGroupEntry entry, Dictionary<Combat.OrcUnit, int> orcIndices)
        {
            var target = group.AttackTarget;
            if (target == null || !target.IsAlive) return;

            if (target is Combat.OrcPortal portal)
            {
                entry.attackTargetKind = ArmyAttackTargetKind.Portal;
                // The saved portal list is written straight out of this same registry, in this same
                // order, so the position in it IS the index the load reads back. A linear scan over
                // at most a handful of portals, once per group, at save time.
                entry.attackTargetPortalIndex = Mathf.Max(0, IndexOfPortal(portal));
                return;
            }

            if (target is Combat.OrcUnit orc && orcIndices.TryGetValue(orc, out var index))
            {
                entry.attackTargetKind = ArmyAttackTargetKind.Orc;
                entry.attackTargetOrcIndex = index;
            }
        }

        /// <summary>Where a portal sits in the registry, or -1 if it is not in it -- which only a portal destroyed on this very frame could manage, and which the caller reads as the first one.</summary>
        private static int IndexOfPortal(Combat.OrcPortal portal)
        {
            var portals = Combat.OrcPortal.All;
            for (var i = 0; i < portals.Count; i++)
            {
                if (portals[i] == portal) return i;
            }

            return -1;
        }

        private GameSaveData CollectSaveData()
        {
            var data = new GameSaveData
            {
                mapId = CurrentMapId,
                worldSettings = Core.WorldSettings.Current.Clone(),
                season = (int)Maps.SeasonStyle.Session,
                mandatoryBuildingPlaced = buildingPlacer == null || !buildingPlacer.IsPlacingTownHall,
                population = citizenManager != null ? citizenManager.TotalPopulation : 0,
                currentDay = gameCalendar != null ? gameCalendar.CurrentDay : 1,
                taxRatePercent = taxManager != null ? taxManager.TaxRatePercent : 10,
                soldierCapPct = CityBuilder.Combat.ArmyManager.CapPct
            };

            var migration = Citizens.MigrationManager.Instance;
            if (migration != null)
            {
                data.migrationTimerSeconds = migration.Timer;
                data.settlingInSecondsRemaining = migration.SettlingInRemaining;
                data.hazardGraceRemaining = migration.HazardGraceRemaining;
            }
            if (Buildings.FireManager.Instance != null) data.fireShield = Buildings.FireManager.Instance.ShieldLeft;
            data.tutorialOfferClock = Tutorial.TutorialOffer.Clock;
            data.devGiftCount = UI.DevGiftBanner.Count;
            data.devGiftWait = UI.DevGiftBanner.Wait;

            var rocks = Maps.RockSpawner.Instance;
            if (rocks != null)
            {
                foreach (var (cell, remaining) in rocks.LiveRocks)
                {
                    data.rocks.Add(new RockEntry { cellX = cell.x, cellY = cell.y, remaining = remaining });
                }
            }

            if (researchManager != null)
            {
                data.completedResearch.AddRange(researchManager.CompletedTopicIds);
                data.dungeonBossesSlain.AddRange(Dungeon.DungeonRecord.BossesSlain);
                data.dungeonCrystalsTaken.AddRange(Dungeon.DungeonRecord.CrystalsTaken);
                data.dungeonHirelings.AddRange(Dungeon.DungeonRecord.Hirelings);
                data.dungeonPotions.AddRange(Dungeon.DungeonRecord.Potions);
                data.tideCachesLooted.AddRange(Maps.Archipelago.TideCaches.Looted);
                foreach (var ship in Ships.ShipManager.Instance != null ? Ships.ShipManager.Instance.Ships : new List<Ships.ShipUnit>())
                {
                    if (ship == null) continue;
                    data.ships.Add(new ShipEntry
                    {
                        kind = (int)ship.Kind, x = ship.transform.position.x, z = ship.transform.position.z, yaw = ship.transform.eulerAngles.y, health = ship.Health,
                        orcRaid = ship.OrcRaid, orcCargo = ship.OrcCargo, orcLevel = ship.OrcLevel,
                        destX = ship.OrcDestination.x, destZ = ship.OrcDestination.z, homeward = ship.OrcHomeward,
                        graceCells = ship.GraceCells,
                    });
                }
                data.botRelationsSaved = true;
                data.botRelations = Diplomacy.BotRelations.Score;
                data.botStance = (int)Diplomacy.BotRelations.Stance;
                data.botWarSeconds = Diplomacy.BotRelations.WarSeconds;
                data.botWarRazed = Diplomacy.BotRelations.WarRazed;
                data.botWarsFought = Diplomacy.BotRelations.WarsFought;
                data.diplomacySaved = true;
                data.diplomacyDayClock = Diplomacy.DiplomacyRules.DayClock;
                data.diplomacyDaysSinceHelp = Diplomacy.DiplomacyRules.DaysSinceHelp;
                data.diplomacyGiftSent = Diplomacy.DiplomacyRules.GiftSentToday;
                data.diplomacyEdgeShown = Diplomacy.DiplomacyRules.EdgeShown;
                data.diplomacyOffers = Diplomacy.DiplomacyRules.SaveOffers();
                data.diplomacyTaken = Diplomacy.DiplomacyRules.SaveTaken();
                data.diplomacyDeals = Diplomacy.DiplomacyRules.DealsDone;
                data.diplomacyRefreshLeft = Diplomacy.DiplomacyRules.RefreshLeft;
                if (Bot.BotKingdom.Instance != null && Bot.BotKingdom.Instance.Placed)
                {
                    data.botCastleSaved = true;
                    Bot.BotKingdom.Instance.Capture(out data.botHallRazed, data.botMissing, data.botRazedByTown);
                }
                var orcShips = Ships.ShipManager.Instance;
                if (orcShips != null)
                {
                    data.orcShipyardSaved = true;
                    data.orcShipyardHealth = orcShips.OrcShipyard != null ? orcShips.OrcShipyard.CurrentHealth : 0;
                    data.orcShipyardRebuildIn = orcShips.OrcShipyardRebuildIn;
                    if (orcShips.HasSea)
                    {
                        data.shoalsSaved = true;
                        foreach (var shoal in orcShips.Shoals) data.shoals.Add(new ShoalEntry { x = shoal.At.x, z = shoal.At.z, stock = shoal.Stock, respawnIn = shoal.RespawnIn });
                    }
                }
                foreach (var run in researchManager.UnderWayForSave)
                {
                    data.runningResearch.Add(new RunningResearchEntry { topicId = run.Topic.Id, elapsedSeconds = run.Elapsed, paidCoins = run.PaidCoins, paidCrystals = run.PaidCrystals });
                }
            }

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                data.resources.Add(new ResourceEntry { type = type, amount = ResourceManager.Instance.GetAmount(type) });
            }

            data.lifetimeProduced = ResourceManager.Instance.LifetimeProduced;

            var raids = Combat.OrcRaidManager.Instance;
            if (raids != null)
            {
                data.portalPlaced = raids.PortalsPlaced;
                // Only the survivors, in registry order -- which is the order the load rebuilds
                // them in, and the order a group's attack order indexes into. An empty list next
                // to a true flag is the player having closed every portal on the map, and is what
                // stops a fresh set opening over the ruins on load.
                foreach (var portal in Combat.OrcPortal.All)
                {
                    data.portals.Add(new PortalEntry { cell = portal.Cell, health = portal.CurrentHealth, main = portal.IsMain });
                }
                data.closedPortalCells.AddRange(raids.ClosedPortalCells);
                data.hasMainPortal = raids.MainPortalCell.HasValue;
                data.mainPortalCell = raids.MainPortalCell ?? Vector2Int.zero;
                // Every camp, and of its buildings only the damaged (their health) and the fallen
                // (0, their ruin): the plan of the camp's level puts the untouched ones back.
                foreach (var camp in Combat.OrcCamp.All)
                {
                    data.orcCamps.Add(new OrcCampStateEntry
                    {
                        portalCell = camp.PortalCell, level = camp.Level, maxLevel = camp.MaxLevel, rank = camp.Rank,
                        quarters = camp.Quarters, cleared = camp.Cleared,
                    });
                    foreach (var building in camp.Buildings)
                    {
                        if (building == null || building.CurrentHealth >= building.MaxHealth) continue;
                        data.orcCampBuildings.Add(new OrcCampEntry
                        {
                            portalCell = camp.PortalCell, kind = (int)building.Kind, cell = building.Cell,
                            yaw = building.transform.eulerAngles.y, health = building.CurrentHealth,
                        });
                    }
                    foreach (var fallen in camp.Fallen)
                    {
                        data.orcCampBuildings.Add(new OrcCampEntry
                        {
                            portalCell = camp.PortalCell, kind = (int)fallen.Kind, cell = fallen.Cell, yaw = fallen.Yaw, health = 0,
                        });
                    }
                }
                data.secondsUntilNextRaid = raids.SecondsUntilNextRaid;
                raids.CaptureWaves(out data.wavePhase, out data.wavesDone, out data.waveRaid, data.waveQueue, data.waveSiege,
                    out data.waveHelped, out data.waveHelpNext, out data.waveSnapped, data.waveSnap, out data.waveSnapBroken,
                    out data.waveBeach, out data.waveLevel, out data.waveTorches);
                data.raidsSuspended = raids.RaidsSuspended;
            }

            // Written BEFORE the army below, not after: a group's attack order on an orc is stored
            // as that orc's position in this list, so the list has to exist to point into.
            foreach (var prisoner in Combat.FreedPrisoner.All)
            {
                if (prisoner == null || prisoner.CurrentHealth <= 0) continue;
                data.freedPrisoners.Add(new PrisonerEntry { position = prisoner.transform.position, health = prisoner.CurrentHealth });
            }

            var orcIndices = new Dictionary<Combat.OrcUnit, int>();
            foreach (var orc in Combat.OrcUnit.All)
            {
                // A camp's guards are not raiders: the tent musters them again on load.
                if (orc == null || orc.IsGuard) continue;
                // nor the sandbox's predators: they go back to their cave, a load starts without them
                if (Combat.OrcUnit.IsPredator(orc.Kind)) continue;
                orcIndices[orc] = data.orcs.Count;
                var raidsNow = Combat.OrcRaidManager.Instance;
                data.orcs.Add(new OrcEntry
                {
                    position = orc.transform.position, level = orc.Level, currentHealth = orc.CurrentHealth, kind = orc.Kind,
                    wave = raidsNow != null && raidsNow.IsWaveOrc(orc), siege = Combat.OrcRaidManager.SiegeOf(orc),
                });
            }

            var army = Combat.ArmyManager.Instance;
            if (army != null)
            {
                for (var i = 0; i < army.Groups.Count; i++)
                {
                    var group = army.Groups[i];
                    // a hero is written down as a hero (data.heroes below); the Queen's summons are gone in a minute anyway
                    if (Combat.SoldierStats.IsHero(group.Type) || group.IsSummoned) continue;
                    // An empty group is still worth writing down: it carries the rally point and
                    // priority the player set, which ArmyManager deliberately keeps when the last
                    // member dies.
                    var entry = new ArmyGroupEntry
                    {
                        type = group.Type, kind = group.Kind, squadName = group.Name, crest = group.Crest,
                        holdPosition = group.HoldPosition, priority = group.Priority,
                    };
                    WriteAttackOrder(group, entry, orcIndices);
                    if (group.IsSquad)
                    {
                        entry.autoRefill = group.AutoRefill;
                        entry.behaviour = group.Behaviour;
                        entry.formation = group.Formation;
                        entry.followHero = group.FollowHero;
                        foreach (Combat.SoldierType type in System.Enum.GetValues(typeof(Combat.SoldierType)))
                        {
                            var want = group.WantedOf(type);
                            if (want <= 0) continue;
                            entry.wanted.Add((int)type);
                            entry.wanted.Add(want);
                        }
                    }
                    foreach (var soldier in group.Members)
                    {
                        if (soldier == null) continue;
                        var hasPost = group.TryGetPost(soldier, out var post);
                        entry.soldiers.Add(new SoldierEntry
                        {
                            position = soldier.transform.position, currentHealth = soldier.CurrentHealth, aboardShip = AboardShip(soldier),
                            type = (int)soldier.Type, hasPost = hasPost, post = post,
                        });
                    }
                    data.armyGroups.Add(entry);

                    if (group == army.SelectedGroup) data.selectedGroupIndex = data.armyGroups.Count - 1;
                }
            }

            var roster = Combat.HeroRoster.Instance;
            if (roster != null)
            {
                foreach (var hero in roster.Heroes)
                {
                    if (hero == null || hero.Unit == null) continue;
                    data.heroes.Add(new HeroEntry
                    {
                        type = hero.Type,
                        position = hero.IsFallen ? hero.Home : hero.transform.position,
                        level = hero.Level,
                        experience = hero.Experience,
                        currentHealth = hero.Unit.CurrentHealth,
                        fallen = hero.IsFallen,
                        respawnRemaining = hero.RespawnRemaining,
                        aboardShip = AboardShip(hero.Unit),
                    });
                }
            }

            var food = FoodConsumptionManager.Instance;
            if (food != null)
            {
                data.hungryDaysInARow = food.HungryDaysInARow;
                data.recentStarvationDeaths.AddRange(food.RecentDeathsPerDay);
            }

            data.sickPopulation = citizenManager != null ? citizenManager.SickPopulation : 0;
            data.sicknessUntreatedDays = Citizens.SicknessManager.Instance != null
                ? Citizens.SicknessManager.Instance.UntreatedDaysInARow
                : 0;
            if (Citizens.Remains.Instance != null)
            {
                foreach (var body in Citizens.Remains.Instance.Bodies) data.bodies.Add(body.At);
                var graves = new List<KeyValuePair<BuildingInstance, int>>();
                Citizens.Remains.Instance.Graves(graves);
                foreach (var pair in graves)
                    data.graves.Add(new GraveEntry { cellX = pair.Key.OriginCell.x, cellY = pair.Key.OriginCell.y, dead = pair.Value });
            }
            if (Citizens.Plague.Instance != null) data.plagueShield = Citizens.Plague.Instance.ShieldLeft;
            if (UI.CrystalMines.Instance != null) data.crystalMineStored = UI.CrystalMines.Instance.Stored;
            if (Maps.Hunting.Instance != null)
            {
                var herds = new List<Maps.Hunting.SavedHerd>();
                Maps.Hunting.Instance.Capture(out data.huntClock, herds);
                foreach (var h in herds)
                    data.herds.Add(new HerdEntry { kind = h.Kind, size = h.Size, total = h.Total, alive = h.Alive, island = h.Island, x = h.X, z = h.Z, life = h.Life });
            }
            if (Maps.Predators.Instance != null)
            {
                var caves = new List<Maps.Predators.SavedCave>();
                Maps.Predators.Instance.Capture(out data.predClock, out data.predNext, caves);
                foreach (var c in caves)
                    data.predCaves.Add(new PredatorCaveEntry { island = c.Island, x = c.X, y = c.Y, z = c.Z, yaw = c.Yaw });
            }
            if (Maps.IslePortals.Instance != null)
            {
                var portals = new List<Maps.IslePortals.SavedPortal>();
                Maps.IslePortals.Instance.Capture(portals);
                foreach (var p in portals)
                    data.islePortals.Add(new IslePortalEntry { island = p.Island, guard = p.Guard, x = p.X, y = p.Y, z = p.Z, yaw = p.Yaw, closed = p.Closed });
            }
            if (Citizens.Plague.Instance != null)
                foreach (var o in Citizens.Plague.Instance.Outbreaks)
                    data.outbreaks.Add(new OutbreakEntry { island = o.Island, people = o.People, deaths = o.Deaths, calm = o.Calm, bannerShown = o.BannerShown });
            if (Citizens.Infirmary.Instance != null)
            {
                foreach (var p in Citizens.Infirmary.Instance.Patients)
                {
                    data.patients.Add(new PatientEntry
                    {
                        hasHome = p.Home != null,
                        homeX = p.Home != null ? p.Home.OriginCell.x : 0,
                        homeY = p.Home != null ? p.Home.OriginCell.y : 0,
                        hasBed = p.Bed != null,
                        bedX = p.Bed != null ? p.Bed.OriginCell.x : 0,
                        bedY = p.Bed != null ? p.Bed.OriginCell.y : 0,
                        waited = p.Waited,
                        treated = p.Treated,
                        order = p.Order,
                        inside = p.Inside,
                    });
                }
            }

            foreach (var instance in FindObjectsByType<BuildingInstance>(FindObjectsSortMode.None))
            {
                if (instance.IsBot) continue;   // the bot kingdom's, not the town's
                if (instance.Data == null) continue;

                var fire = instance.GetComponent<Buildings.BuildingFire>();
                if (fire != null)
                {
                    data.fires.Add(new FireEntry
                    {
                        cellX = instance.OriginCell.x,
                        cellY = instance.OriginCell.y,
                        elapsedSeconds = fire.ElapsedSeconds,
                        strength = fire.Strength
                    });
                }

                var production = instance.GetComponent<ProductionBuilding>();
                data.buildings.Add(new BuildingEntry
                {
                    buildingName = instance.Data.buildingName,
                    cellX = instance.OriginCell.x,
                    cellY = instance.OriginCell.y,
                    assignedWorkers = production != null ? production.AssignedWorkers : 0,
                    workersCapped = production != null && production.WorkersCapped,
                    wantedWorkers = production != null ? production.WantedWorkers : -1,
                    selectedRecipeId = production != null && production.SelectedRecipe != null ? production.SelectedRecipe.id : string.Empty,
                    level = instance.Level,
                    currentHealth = instance.CurrentHealth,
                    decay = instance.Decay,
                    rotationSteps = instance.RotationSteps,
                    siteRemaining = instance.Site != null ? instance.Site.Remaining : 0f,
                    siteTotal = instance.Site != null ? instance.Site.Total : 0f,
                    siteUpgrade = instance.Site != null && instance.Site.IsUpgrade,
                });
                StoreLedger.Save(instance, data.buildings[data.buildings.Count - 1].stock);
            }
            data.storesSaved = true;
            StoreLedger.SaveOverflow(data.storeOverflow);

            foreach (var ruin in BuildingRuin.All)
            {
                if (ruin == null || ruin.Data == null || ruin.IsBot) continue;
                data.ruins.Add(new RuinEntry
                {
                    buildingName = ruin.Data.buildingName,
                    cellX = ruin.OriginCell.x,
                    cellY = ruin.OriginCell.y,
                    rotationSteps = ruin.RotationSteps,
                    level = ruin.Level,
                    pieces = new List<BuildingRuin.Piece>(ruin.Pieces),
                    cells = new List<Vector2Int>(ruin.Cells),
                    stock = ruin.HeldStock != null ? new List<ResourceAmount>(ruin.HeldStock) : new List<ResourceAmount>()
                });
            }

            return data;
        }
    }
}
