using System;
using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Saving;
using UnityEngine;
using UnityEngine.AI;

namespace CityBuilder.Maps
{
    /// <summary>
    /// Applies a hand-authored MeshMapDefinition (Blender-modeled Ground/Water/water-placement-
    /// zone/trees-area) for this session, resolved the same way MapTerrainGenerator resolves a
    /// PNG map (new game pick via GameSessionIntent, or a loaded save's stored id). Added to
    /// GameManagers BEFORE MapTerrainGenerator so it consumes GameSessionIntent.NewGameMapId
    /// first -- MapTerrainGenerator's existing "not found in catalog" no-op then handles a mesh
    /// map id harmlessly with zero changes there.
    ///
    /// Water is tracked separately from GridManager's building-occupancy set (not via
    /// SetAreaOccupied) specifically so water-category buildings can still be placed inside the
    /// water-placement zone -- see IsWaterCell/IsWaterPlacementZone and BuildingPlacer.
    /// </summary>
    public class MeshMapApplier : MonoBehaviour
    {
        public static MeshMapApplier Instance { get; private set; }

        [SerializeField] private GameSaveController saveController;
        [SerializeField] private GameObject baseGroundToHide;
        [SerializeField] private GameObject baseForestBorderToHide;
        // the clouds over the land (CloudLayer): the fog's seamless noise and the sheet's material
        [SerializeField] private Texture2D cloudNoise;
        [SerializeField] private Material cloudMaterial;
        // the wildlife's models in Wildlife.Kind order (Tools/blender/fauna.py)
        [SerializeField] private GameObject[] wildlifeModels;
        // the archipelago's guarded caches: the ruin and the chest (Tools/blender/treasures.py)
        [SerializeField] private GameObject cacheRuinModel;
        [SerializeField] private GameObject cacheChestModel;

        /// <summary>The caches' chest (Tools/blender/treasures.py): the dungeon's dead-end chests use it too.</summary>
        public GameObject CacheChestModel => cacheChestModel;

        // Sized for a citizen, not Unity's default humanoid navmesh agent -- CitizenAgent's
        // CharacterController is radius 0.15/height 0.72 (see CitizenVisualsManager.SpawnAgent).
        // agentSlope deliberately excludes Map-1-Ground.fbx's decorative relief (hills/cliffs
        // outside the flat playable field, see GroundHeightTolerance below) from the walkable
        // surface, so a path never routes across it even if IsGroundAt somehow let a point there
        // through.
        private static readonly NavMeshBuildSettings CitizenNavMeshSettings = new NavMeshBuildSettings
        {
            agentTypeID = 0,
            agentRadius = 0.22f,
            agentHeight = 0.8f,
            agentSlope = 40f,
            agentClimb = 0.3f,
            minRegionArea = 0.5f,
        };

        // A dungeon's NavMesh, coarser (the user, 2026-11-04, Dungeon 2: «нельзя пройти в левый
        // угол»): a 132-cell labyrinth of noisy rock edges baked at the town's fine voxel made
        // ~12k triangles, and NavMesh.CalculatePath's search ran out of nodes on a long detour --
        // a PARTIAL path, the hero stopping short. A 1.5x voxel cuts that to ~8k (0.2 closed narrow
        // passages); the rest of the long ways go over Maps.DungeonWaypoints. The town keeps its
        // fine bake (a citizen squeezes between buildings).
        private static readonly NavMeshBuildSettings DungeonNavMeshSettings = new NavMeshBuildSettings
        {
            agentTypeID = 0,
            agentRadius = 0.22f,
            agentHeight = 0.8f,
            agentSlope = 40f,
            agentClimb = 0.3f,
            minRegionArea = 0.5f,
            overrideVoxelSize = true,
            voxelSize = 0.11f,
        };

        private NavMeshBuildSettings NavSettings => CurrentMap != null && CurrentMap.IsDungeon ? DungeonNavMeshSettings : CitizenNavMeshSettings;

        // Vertical size of the box a walkable-surface building (a Bridge) contributes to the
        // NavMesh. Thin, and centred on the building's own origin, so its walkable top face lands
        // within agentClimb of the surrounding ground and the two connect into one region.
        private const float WalkableSurfaceThickness = 0.2f;
        // How far below the building's origin the walkable top face sits. A shore on the faceted
        // maps dips 0.4 m to meet the water, so a deck level with the plain met the bank in a
        // 0.5 m step -- more than agentClimb -- and a built bridge joined nothing (found on Map 4,
        // 2026-10-20). At -0.2 it is within reach of a bank anywhere from -0.45 to 0.
        private const float WalkableSurfaceDrop = 0.2f;
        // Longer than the tile -- 0.3 m over each edge -- so the deck reaches the bank wherever
        // the shore mesh happens to stop inside the next cell; at 0.075 m a bridge across a bend
        // still met no ground (Map 4, 2026-10-20). Where it runs under higher ground it is simply
        // buried: the ground above it is what gets walked.
        private const float WalkableSurfaceOverlap = 1.6f;
        // Bridges are keepSelectedAfterPlacement -- players lay a run of tiles in quick
        // succession, and rebuilding the whole map's NavMesh per tile would hitch on every click.
        // Coalesces a burst of placements into a single rebuild shortly after the last one.
        private const float NavMeshRebuildDebounceSeconds = 0.4f;

        private readonly HashSet<Vector2Int> _waterCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _waterPlacementZoneCells = new HashSet<Vector2Int>();
        // Every grid cell inside the map's TreesArea zone, resolved once at load so the zone's
        // own geometry can be thrown away immediately afterwards (see Apply) instead of staying
        // in the scene as an invisible obstacle. A list, not a set: TreesAreaSpawner picks random
        // cells from it, which wants indexing.
        private readonly List<Vector2Int> _treesZoneCells = new List<Vector2Int>();
        private Collider[] _groundColliders = new Collider[0];
        // A map's hills and mountains when it carries them as their own mesh (Map 3): land for the
        // water test, the camera ray and IsGroundAt's height check, but never a NavMesh source --
        // citizens are pinned to the plain's height, so a path over a hill would walk them
        // through it.
        private Collider[] _reliefColliders = new Collider[0];

        // The ground and relief as instantiated, kept for TerrainMeshes.
        private GameObject _groundInstance;
        private GameObject _reliefInstance;
        private readonly List<Vector2Int> _rocksZoneCells = new List<Vector2Int>();
        private readonly HashSet<Vector2Int> _noBuildCells = new HashSet<Vector2Int>();
        // the archipelago's fertile soil (Archipelago.FertileLand): a Farm on it yields more
        private HashSet<Vector2Int> _fertileCells = new HashSet<Vector2Int>();

        /// <summary>Fertile soil under this cell (the archipelago only): a Farm standing on it yields more.</summary>
        public bool IsFertileCell(Vector2Int cell) => _fertileCells.Contains(cell);

        /// <summary>The whole patch of fertile soil this cell is in (empty when it is not fertile).</summary>
        public HashSet<Vector2Int> FertilePatchAt(Vector2Int cell) => Archipelago.FertileLand.PatchAt(_fertileCells, cell);
        private NavMeshDataInstance _navMeshDataInstance;

        // Kept past the initial bake so walkable-surface buildings can be folded in later without
        // re-deriving the (unchanging) ground geometry every time.
        private NavMeshData _navMeshData;
        private Bounds _navMeshBounds;
        private readonly List<NavMeshBuildSource> _groundSources = new List<NavMeshBuildSource>();
        // keyed by the building, and by its transform for a second source of the same building (a
        // Drawbridge over water: the surface to walk on AND its Gate mark)
        private readonly Dictionary<UnityEngine.Object, NavMeshBuildSource> _walkableSurfaces = new Dictionary<UnityEngine.Object, NavMeshBuildSource>();
        private readonly List<NavMeshBuildSource> _rebuildSources = new List<NavMeshBuildSource>();
        private float _rebuildTimer = -1f;

        public string CurrentMapId { get; private set; } = string.Empty;

        /// <summary>The mesh map in play, or null on a legacy map.</summary>
        public MeshMapDefinition CurrentMap { get; private set; }

        /// <summary>The archipelago's island under each cell (index into IslandRichesOf, -1 the sea), null on any other map.</summary>
        public int[] IslandLabels { get; private set; }
        private Vector2Int _archipelagoStart;

        /// <summary>The archipelago's bot island spot, where the bot kingdom's castle stands (Bot.BotKingdom); null on any other map.</summary>
        public Vector2Int? ArchipelagoBotCell { get; private set; }

        /// <summary>The archipelago's orc main base cell (its island takes no herds, Maps/Hunting); null on any other map.</summary>
        public Vector2Int? ArchipelagoOrcCell { get; private set; }

        private Archipelago.Island _tutorialIsland;
        private Vector3 _tutorialOrigin;

        /// <summary>A spot of the tutorial's frame (its -Spots.csv: hovel, shipyard, orc_landing, portal...) in the world, on the ground plane; false outside the tutorial or for a name it lacks.</summary>
        public bool TryTutorialSpot(string name, out Vector3 world)
        {
            world = Vector3.zero;
            if (_tutorialIsland == null || _tutorialIsland.Asset == null || !_tutorialIsland.Asset.TryGetSpot(name, out var at)) return false;
            var half = _tutorialIsland.Frame / 2f;
            world = new Vector3(_tutorialOrigin.x + _tutorialIsland.OffsetX + half + at.x, 0f, _tutorialOrigin.z + _tutorialIsland.OffsetY + half + at.y);
            return true;
        }

        /// <summary>The archipelago's seed (its map id's), for what a map picks by it: the bot's town template.</summary>
        public int ArchipelagoSeed { get; private set; }

        /// <summary>What each archipelago island is rich in (Archipelago.IslandRiches), null on any other map.</summary>
        public Archipelago.IslandRiches.Riches[] IslandRichesOf { get; private set; }

        /// <summary>The archipelago island's riches under `cell`; None off the archipelago or at sea.</summary>
        /// <summary>
        /// The start island's land for its extra boulders (the user, 2026-11-02: too little stone to
        /// grow on): its own cells, away from the Town Hall's spot. Empty off
        /// the archipelago.
        /// </summary>
        private List<Vector2Int> StartIslandRockCells()
        {
            var cells = new List<Vector2Int>();
            var grid = GridManager.Instance;
            if (IslandLabels == null || IslandRichesOf == null || grid == null) return cells;
            var n = grid.GridSize.x;
            var keep = Archipelago.ArchipelagoGenerator.StartZoneRadiusMeters + 4;
            for (var i = 0; i < IslandLabels.Length; i++)
            {
                var k = IslandLabels[i];
                if (k < 0 || k >= IslandRichesOf.Length || IslandRichesOf[k] != Archipelago.IslandRiches.Riches.Start) continue;
                var cell = new Vector2Int(i % n, i / n);
                if ((cell - _archipelagoStart).sqrMagnitude < keep * keep) continue;
                cells.Add(cell);
            }
            return cells;
        }

        /// <summary>The archipelago's island under a cell (index into IslandRichesOf), -1 for the sea or any other map.</summary>
        public int IslandAt(Vector2Int cell)
        {
            if (IslandLabels == null || GridManager.Instance == null) return -1;
            var n = GridManager.Instance.GridSize.x;
            var i = cell.y * n + cell.x;
            return cell.x < 0 || cell.y < 0 || cell.x >= n || i >= IslandLabels.Length ? -1 : IslandLabels[i];
        }

        /// <summary>
        /// Whether a walker can get from `a` to `b` on foot: always off the archipelago; there, both on
        /// the same island (the user, 2026-11-02: the King was sent to another island across the sea).
        /// A point on no island (a beach's edge) is let through.
        /// </summary>
        public bool SameIsland(Vector3 a, Vector3 b)
        {
            var grid = GridManager.Instance;
            if (IslandLabels == null || grid == null) return true;
            int from = IslandAt(grid.WorldToCell(a)), to = IslandAt(grid.WorldToCell(b));
            return from < 0 || to < 0 || from == to;
        }

        public Archipelago.IslandRiches.Riches RichesAt(Vector2Int cell)
        {
            if (IslandLabels == null || GridManager.Instance == null) return Archipelago.IslandRiches.Riches.None;
            var n = GridManager.Instance.GridSize.x;
            var i = cell.y * n + cell.x;
            if (cell.x < 0 || cell.y < 0 || cell.x >= n || i >= IslandLabels.Length || IslandLabels[i] < 0) return Archipelago.IslandRiches.Riches.None;
            return IslandRichesOf[IslandLabels[i]];
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // before any system's Start asks whether this game is the tutorial
            Tutorial.TutorialMode.DecideFor(Archipelago.ArchipelagoMapId.Pending());
        }

        private void Start()
        {
            var mapId = saveController != null && !string.IsNullOrEmpty(saveController.LoadedMapId)
                ? saveController.LoadedMapId
                : GameSessionIntent.NewGameMapId;
            GameSessionIntent.NewGameMapId = null;
            // the game's season: the save's, or the theme picked in the menu for a new game
            SeasonStyle.Session = saveController != null && saveController.LoadedSeason.HasValue
                ? saveController.LoadedSeason.Value
                : GameSessionIntent.NewGameSeason ?? Core.MapSeason.Summer;
            GameSessionIntent.NewGameSeason = null;

            if (string.IsNullOrEmpty(mapId)) return;

            var map = MeshMapCatalog.GetById(mapId);
            if (map == null) return; // not a mesh map id -- leave it for MapTerrainGenerator (legacy PNG saves)

            CurrentMapId = mapId;
            if (map.IsGenerated)
            {
                // a copy: the spots it gets are this seed's, and the template asset must not keep them
                CurrentMap = Instantiate(map);
                ApplyGenerated(CurrentMap, mapId);
            }
            else
            {
                CurrentMap = map;
                Apply(map);
            }
            map = CurrentMap;
            // clouds drifting over the land, their shadows under them (not below ground)
            if (!map.IsDungeon) CloudLayer.Begin(transform, cloudNoise, cloudMaterial);
            // deer, hares, gulls, songbirds, fish, dolphins, a whale (the user, 2026-11-02)
            if (!map.IsDungeon && !CityBuilder.Invasion.InvasionRules.Active) Wildlife.Begin(transform, wildlifeModels);
            // the start island in view once the Town Hall stands -- a loaded game may put the hall
            // back before this map was built, and its own reveal then found no island (the user,
            // 2026-11-02: fogged again after a dungeon)
            if (map.IsGenerated) StartCoroutine(RevealStartIslandOnceTheHallStands());
            // the map's season over every prop the spawners put down (rocks, ore, dungeon mouths, trees, decor):
            // now, and again once the late spawners have run (the user, 2026-11-17)
            if (SeasonStyle.Current != Core.MapSeason.Summer) StartCoroutine(DressSceneSoon());
            // A designed map shows where the Town Hall may go until it stands (see StartZone).
            if (map.TownHallZone.Length >= 3 && !CityBuilder.Buildings.BuildingInstance.HasAny(CityBuilder.Buildings.BuildingIds.TownHall))
            {
                StartZoneOverlay.Create(transform, map.TownHallZone);
                // and the game opens looking at it, so the Town Hall in hand starts out somewhere it
                // may stand -- "only in the start zone" is then news only to a player who scrolls
                // away (the user, 2026-10-20)
                var rig = FindAnyObjectByType<CityBuilder.CameraControl.RTSCameraController>();
                if (rig != null) rig.JumpTo(StartZone.Centre(map.TownHallZone));
            }
        }

        private System.Collections.IEnumerator DressSceneSoon()
        {
            yield return null;
            SeasonStyle.DressScene();
            yield return new WaitForSecondsRealtime(1.5f);
            SeasonStyle.DressScene();
        }

        public bool IsWaterCell(Vector2Int cell) => _waterCells.Contains(cell);

        /// <summary>The map's drawn water (a designed map's or a dungeon's lake), null on the archipelago.</summary>
        public GameObject WaterInstance { get; private set; }

        /// <summary>
        /// Whether the straight line from `a` to `b` crosses water: a walker's straight-line
        /// fallback must not (the user, 2026-11-02: a hero, then a woodcutter, sent to another
        /// island walked over the sea). Checked every half cell.
        /// </summary>
        public static bool LineCrossesWater(Vector3 a, Vector3 b)
        {
            var land = Instance;
            var grid = GridManager.Instance;
            if (land == null || grid == null || land._waterCells.Count == 0) return false;
            var flat = new Vector3(b.x - a.x, 0f, b.z - a.z);
            var steps = Mathf.CeilToInt(flat.magnitude / (grid.CellSize * 0.5f));
            for (var i = 1; i <= steps; i++)
            {
                if (land._waterCells.Contains(grid.WorldToCell(a + flat * (i / (float)steps)))) return true;
            }
            return false;
        }

        private System.Collections.IEnumerator RevealStartIslandOnceTheHallStands()
        {
            // a few seconds at most: a new game has no hall until the player puts it down (and
            // BuildingPlacer reveals then)
            for (var frame = 0; frame < 300; frame++)
            {
                var hall = CityBuilder.Buildings.BuildingInstance.TownHall;
                if (hall != null && GridManager.Instance != null)
                {
                    RevealStartIsland(GridManager.Instance.WorldToCell(hall.transform.position));
                    yield break;
                }
                yield return null;
            }
        }

        private HashSet<Vector2Int> _startIsland;

        /// <summary>The archipelago's Town Hall island's land (RevealStartIsland); false on any other map.</summary>
        public bool OnStartIsland(Vector2Int cell) => _startIsland != null && _startIsland.Contains(cell);

        /// <summary>
        /// Notes the archipelago's start island: every land cell joined to `from` (the Town Hall's),
        /// for OnStartIsland. Other maps are one island already -- nothing to do.
        /// </summary>
        public void RevealStartIsland(Vector2Int from)
        {
            var fog = FogOfWarManager.Instance;
            var grid = GridManager.Instance;
            if (fog == null || grid == null || !Archipelago.ArchipelagoMapId.IsArchipelago(CurrentMapId) || _waterCells.Contains(from)) return;
            var size = grid.GridSize;
            var seen = new HashSet<Vector2Int> { from };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            var steps = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in steps)
                {
                    var n = c + d;
                    if (n.x < 0 || n.y < 0 || n.x >= size.x || n.y >= size.y || _waterCells.Contains(n) || !seen.Add(n)) continue;
                    queue.Enqueue(n);
                }
            }
            _startIsland = seen;
            // the island is NOT revealed any more: it stays fogged until the lighthouse stands, and the
            // lighthouse clears its own circle (the user, 2026-11-02, reversing 2026-11-01)
        }
        public bool IsWaterPlacementZone(Vector2Int cell) => _waterPlacementZoneCells.Contains(cell);

        /// <summary>A cell on the slope or at the foot of the map's relief: nothing is built there.</summary>
        public bool IsNoBuildCell(Vector2Int cell) => _noBuildCells.Contains(cell);

        /// <summary>The map's stony clearings, where the boulders go -- empty when the map has none (they then go anywhere).</summary>
        public IReadOnlyList<Vector2Int> RocksZoneCells => _rocksZoneCells;

        // Map-1-Ground.fbx isn't one flat plane -- it also carries decorative relief (rises/dips
        // outside the flat playable field) as part of the same mesh/collider set. Citizens are
        // pinned to one fixed flat height every frame (see CitizenAgent.PinToGroundHeight), so a
        // destination that's real ground but at the wrong height is still physically unreachable
        // at that pinned height -- the agent walks into the relief's actual geometry and gets
        // stuck forever instead of arriving. Same tolerance CitizenAgent.TryFindWalkablePoint
        // already uses to vet ambient wander targets, applied here too.
        private const float GroundHeightTolerance = 0.5f;

        /// <summary>
        /// Used by CitizenSelector to validate a click-to-move destination. Deliberately ignores
        /// whatever the click's own raycast actually hit first (a building roof, a tree canopy)
        /// -- a click that's visually on top of one of those still reads as a valid destination
        /// on the ground beneath it, exactly like clicking bare ground next to it would. The
        /// citizen still has to physically get there: CitizenAgent has no pathfinding around
        /// obstacles, so if the target is genuinely behind a building's solid collider it'll walk
        /// into it and get stuck (see CitizenAgent's StuckTimeoutSeconds retry) same as any other
        /// unreachable point. Also rejects real ground that's off the flat playable height (see
        /// GroundHeightTolerance above) -- without this a click on a decorative slope/cliff piece
        /// of the same Ground mesh would read OK! but never actually be reachable.
        /// </summary>
        public bool IsGroundAt(Vector3 worldPos)
        {
            if (!TryRaycastGround(worldPos, out var hit)) return false;

            var grid = GridManager.Instance;
            if (grid == null) return true;

            return Mathf.Abs(hit.point.y - grid.GroundHeight) <= GroundHeightTolerance;
        }

        /// <summary>
        /// The height of the land's surface straight below worldPos -- plain or hill, whatever is
        /// drawn there. For things laid on the ground that must neither sink into a slope nor
        /// float over a dip (the move order's flag and trail, see MoveOrderMarker). False over
        /// water and off the map.
        /// </summary>
        public bool TryGetGroundHeight(Vector3 worldPos, out float height)
        {
            if (TryRaycastGround(worldPos, out var hit))
            {
                height = hit.point.y;
                return true;
            }
            height = 0f;
            return false;
        }

        /// <summary>
        /// Live downward raycast against the real Ground mesh collider(s) directly beneath
        /// worldPos, used internally to classify each grid cell as land or water (see
        /// ComputeWaterAndZoneCells / IsWaterCell). Ground can be several disconnected mesh
        /// pieces (see AddMeshCollidersToAll), so every one of them is checked, not just the first.
        /// </summary>
        private bool TryRaycastGround(Vector3 worldPos, out RaycastHit hit)
        {
            const float rayStartHeight = 500f;
            const float rayLength = 1000f;
            var ray = new Ray(new Vector3(worldPos.x, rayStartHeight, worldPos.z), Vector3.down);

            foreach (var collider in _groundColliders)
            {
                if (collider != null && collider.Raycast(ray, out hit, rayLength)) return true;
            }
            foreach (var collider in _reliefColliders)
            {
                if (collider != null && collider.Raycast(ray, out hit, rayLength)) return true;
            }
            hit = default;
            return false;
        }

        /// <summary>
        /// Where an arbitrary ray (in practice: the camera ray under the cursor) meets the map's
        /// real ground surface -- the nearest hit across every ground mesh piece.
        ///
        /// Asked of the ground colliders BY NAME rather than via a Physics.Raycast that takes
        /// whatever it meets first, which is the only way a click can mean "this spot on the
        /// ground" reliably: a scene-wide ray reports the first collider along it, and over a
        /// forest that is a tree's canopy box, a boulder, a building roof -- each of them metres
        /// above and beside the ground the player is pointing at. Callers that want the thing
        /// that was clicked (a citizen, a tree) still scan all hits themselves; this answers the
        /// separate question of where on the map that click landed.
        /// </summary>
        /// <summary>
        /// The meshes the land is drawn with -- the plain and, where the map has them, its hills and
        /// mountains -- for anything that has to follow the land's shape without a physics query
        /// per point (the fog's cloud layer, see FogOfWarManager). Empty before the map is applied.
        /// </summary>
        public void CollectTerrainMeshes(List<MeshFilter> into)
        {
            foreach (var instance in new[] { _groundInstance, _reliefInstance })
            {
                if (instance != null) into.AddRange(instance.GetComponentsInChildren<MeshFilter>());
            }
        }

        /// <summary>
        /// The GROUND's height straight under `worldPos` -- never the relief's, a deck's included
        /// (a dungeon's bridge deck is ground): one physics ray on the terrain layer, its hits
        /// filtered to the ground's own colliders (DungeonFloor samples the whole dungeon at load).
        /// </summary>
        public bool TryGetFloorHeight(Vector3 worldPos, out float height)
        {
            height = 0f;
            if (_groundColliders == null) return false;
            if (_groundSet == null)
            {
                _groundSet = new HashSet<Collider>();
                foreach (var c in _groundColliders) if (c != null) _groundSet.Add(c);
            }
            var ray = new Ray(new Vector3(worldPos.x, 500f, worldPos.z), Vector3.down);
            var count = Physics.RaycastNonAlloc(ray, _floorHits, 1000f, 1 << TerrainPhysicsLayer.Layer, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                if (!_groundSet.Contains(_floorHits[i].collider) || _floorHits[i].distance >= best) continue;
                best = _floorHits[i].distance;
                height = _floorHits[i].point.y;
            }
            return best < float.MaxValue;
        }

        private HashSet<Collider> _groundSet;
        private readonly RaycastHit[] _floorHits = new RaycastHit[8];

        public bool TryRaycastGround(Ray ray, out RaycastHit hit)
        {
            const float rayLength = 1000f;

            hit = default;
            var found = false;
            foreach (var colliders in new[] { _groundColliders, _reliefColliders })
            {
                foreach (var collider in colliders)
                {
                    if (collider == null || !collider.Raycast(ray, out var candidate, rayLength)) continue;
                    if (found && candidate.distance >= hit.distance) continue;
                    hit = candidate;
                    found = true;
                }
            }
            return found;
        }

        private void Apply(MeshMapDefinition map)
        {
            var grid = GridManager.Instance;
            if (grid == null) return;

            if (baseGroundToHide != null) baseGroundToHide.SetActive(false);
            if (baseForestBorderToHide != null) baseForestBorderToHide.SetActive(false);

            // Before any of the map's colliders exist, so nothing is ever swept against even once:
            // half the cost of a walking citizen was the capsule hitting this geometry, and none of
            // it was ever holding an agent up. See TerrainPhysicsLayer for the measurement.
            TerrainPhysicsLayer.ExcludeFromCollisions();

            // the season the player picked (SeasonStyle): its snow and sun now, its palettes on
            // the ground, trees and decor as each is laid out below
            SeasonStyle.MapForced = map.ForcedSeason;
            SeasonStyle.ApplyToScene();

            // These FBX assets carry a corrective root rotation from Blender's Z-up authoring
            // (visible in the Inspector, e.g. ~90 degrees on X) that must NOT be overridden with
            // Quaternion.identity -- doing so would leave the mesh (and its collider, used below
            // for the land/water raycast split) rotated out of alignment with the world. Passing
            // each prefab's own transform.rotation preserves whatever correction it needs.
            if (map.GroundPrefab != null)
            {
                var groundInstance = Instantiate(map.GroundPrefab, Vector3.zero, map.GroundPrefab.transform.rotation, transform);
                _groundInstance = groundInstance;
                SeasonStyle.DressTerrain(groundInstance);
                // Every sub-mesh gets its own collider, not just the first -- Map-1-Ground.fbx is
                // authored as several separate mesh pieces, and a single collider derived from
                // only the first one found left the rest of the terrain with nothing to raycast
                // against (silently misclassified as water / unreachable ground).
                AddMeshCollidersToAll(groundInstance);
                TerrainPhysicsLayer.Assign(groundInstance);
                // The floor casts into nothing but still RECEIVES, so buildings keep their shadows
                // on it. Worth 35 728 triangles a frame on this map -- see SceneryShadows.
                SceneryShadows.DisableCasting(groundInstance);
                _groundColliders = groundInstance.GetComponentsInChildren<Collider>();
                DressOwnPalette(groundInstance, map);
                AddBridgeDecks(map);
                BuildNavMesh();
            }

            if (map.ReliefPrefab != null)
            {
                var reliefInstance = Instantiate(map.ReliefPrefab, Vector3.zero, map.ReliefPrefab.transform.rotation, transform);
                _reliefInstance = reliefInstance;
                SeasonStyle.DressTerrain(reliefInstance);
                DressOwnPalette(reliefInstance, map);
                AddMeshCollidersToAll(reliefInstance);
                TerrainPhysicsLayer.Assign(reliefInstance);
                SceneryShadows.DisableCasting(reliefInstance);
                _reliefColliders = reliefInstance.GetComponentsInChildren<Collider>();
                // below, the floor's low bumps are floor too (the user, 2026-11-01: «герой идёт
                // искать несуществующие маршруты»): a ridge a hand high across a tunnel cut the
                // NavMesh in two and sent the heroes round the long way
                if (map.IsDungeon)
                {
                    AddLowRelief(reliefInstance);
                    BuildNavMesh();
                }
            }

            if (map.WaterPrefab != null)
            {
                // Y is pinned to -90 regardless of whatever the FBX bake produces for it --
                // X/Z are kept from the source prefab since those carry the Blender Z-up
                // correction (see the comment above on GroundPrefab).
                var sourceEuler = map.WaterPrefab.transform.rotation.eulerAngles;
                var waterRotation = map.KeepWaterRotation
                    ? map.WaterPrefab.transform.rotation
                    : Quaternion.Euler(sourceEuler.x, -90f, sourceEuler.z);
                var waterInstance = Instantiate(map.WaterPrefab, Vector3.zero, waterRotation, transform);
                WaterInstance = waterInstance;
                DressOwnPalette(waterInstance, map);
                TerrainPhysicsLayer.Assign(waterInstance);
                SceneryShadows.DisableCasting(waterInstance);
                if (map.WaterMaterial != null)
                {
                    foreach (var renderer in waterInstance.GetComponentsInChildren<Renderer>())
                    {
                        renderer.sharedMaterial = map.WaterMaterial;
                    }
                }
            }

            Collider[] waterZoneColliders = new Collider[0];
            if (map.WaterPlacementZonePrefab != null)
            {
                var waterZoneInstance = Instantiate(map.WaterPlacementZonePrefab, Vector3.zero, map.WaterPlacementZonePrefab.transform.rotation, transform);
                SetRenderersEnabled(waterZoneInstance, false);
                AddMeshCollidersToAll(waterZoneInstance);
                TerrainPhysicsLayer.Assign(waterZoneInstance);
                waterZoneColliders = waterZoneInstance.GetComponentsInChildren<Collider>();
            }

            GameObject treesAreaInstance = null;
            Collider[] treesZoneColliders = new Collider[0];
            if (map.TreesAreaPrefab != null)
            {
                treesAreaInstance = Instantiate(map.TreesAreaPrefab, Vector3.zero, map.TreesAreaPrefab.transform.rotation, transform);
                SetRenderersEnabled(treesAreaInstance, false);
                // Every sub-mesh gets its own collider (not just the first, unlike AddMeshCollider
                // above) -- a hand-authored TreesArea zone can be several disconnected forest
                // patches, and deriving a single collider from just the first one found would
                // silently make the rest of the zone read as outside the zone below.
                AddMeshCollidersToAll(treesAreaInstance);
                TerrainPhysicsLayer.Assign(treesAreaInstance);
                treesZoneColliders = treesAreaInstance.GetComponentsInChildren<Collider>();
            }

            var rocksZone = InstantiateZone(map.RocksAreaPrefab);
            var noBuildZone = InstantiateZone(map.NoBuildAreaPrefab);

            ComputeWaterAndZoneCells(grid, waterZoneColliders, treesZoneColliders,
                rocksZone != null ? rocksZone.GetComponentsInChildren<Collider>() : new Collider[0],
                noBuildZone != null ? noBuildZone.GetComponentsInChildren<Collider>() : new Collider[0]);

            foreach (var zone in new[] { rocksZone, noBuildZone })
            {
                if (zone == null) continue;
                zone.SetActive(false);
                Destroy(zone);
            }

            // The zone is spawn DATA, and now that it's been read into cells it must stop being
            // physics. Map-1-TreesArea.fbx is not a flat marker plane: it's an extruded volume a
            // full metre tall sitting directly ON the walkable ground (y 0..1), invisible,
            // covering the whole forest. Every physics query over the forest hit its top face
            // first instead of what the player was actually pointing at:
            //
            // - Click-to-move took the destination from that face, a metre above the ground and,
            //   at the camera's angle, about a metre off horizontally -- the "clicks land next to
            //   where I clicked" report.
            // - A boulder (0.6m) sits entirely inside the slab, and a tree's lower half does too,
            //   so a click meant to order a chop/quarry never reached the ResourceNode underneath
            //   -- it became a move order, or a flat NO! where the shifted point had no NavMesh.
            // - BuildingPlacer's ghost read the same shifted cell, and CitizenAgent's ground probe
            //   (TryFindWalkablePoint) rejected every forest point as "wrong height".
            // - Its side walls are solid geometry standing in the citizens' walking layer.
            //
            // Deactivated before Destroy: Destroy only takes effect at end of frame, and the
            // colliders must be out of the physics scene for the tree spawning right below.
            if (treesAreaInstance != null)
            {
                treesAreaInstance.SetActive(false);
                Destroy(treesAreaInstance);
            }

            FillTheLand(map);
            if (map.IsDungeon) DressDungeon(map);
        }

        /// <summary>
        /// A camp building stood on its own spot ("HireCamp" on "hirecamp"): its FBX carries the
        /// spot as an offset in BUILD units, which the 0.44 scale never touched, and that put the
        /// hire camp out in the lake hall (the user, 2026-11-01: «лагерь наёмников стоит в озере»).
        /// The model's middle is moved onto the spot the generator wrote down, which is scaled.
        /// </summary>
        private static void StandOnSpot(GameObject placed, MeshMapDefinition map)
        {
            var name = placed.name.Replace("(Clone)", string.Empty);
            var dash = name.LastIndexOf('-');
            var kind = (dash >= 0 ? name.Substring(dash + 1) : name).ToLowerInvariant();
            var spots = map.SpotsOf(kind);
            if (spots.Count == 0) return;
            var renderers = placed.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            var spot = spots[0].position;
            placed.transform.position += new Vector3(spot.x - bounds.center.x, 0f, spot.y - bounds.center.z);
        }

        /// <summary>
        /// A map drawn with a palette of its own (Dungeon 3's fire palette: the shared terrain
        /// palette's slots recoloured, dungeon3.py FIRE_PALETTE): every renderer still on the
        /// shared terrain palette takes the map's DecorMaterial instead. A no-op for every map
        /// whose DecorMaterial is the shared one.
        /// </summary>
        private static void DressOwnPalette(GameObject root, MeshMapDefinition map)
        {
            var own = map.DecorMaterial;
            if (root == null || own == null || !map.IsDungeon || own.name == SharedTerrainPalette) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (material != null && material.name.StartsWith(SharedTerrainPalette)) renderer.sharedMaterial = own;
            }
        }

        private const string SharedTerrainPalette = "TerrainPalette";

        /// <summary>Dungeon 3's lava tide skin and crumbling bridges, as placed (null on other maps).</summary>
        public GameObject DungeonTideInstance { get; private set; }
        public GameObject DungeonBridgesInstance { get; private set; }

        /// <summary>
        /// Dungeon 3's crumbling bridges (dungeon3.py): their stones and their decks, whose
        /// `-deck` meshes are walkable -- ground for the NavMesh like the Ground's own. They fall and
        /// re-form in the game (Dungeon/DungeonBridges). The lava tide's skin comes in here too
        /// (Dungeon/DungeonTide raises it).
        /// </summary>
        private void AddBridgeDecks(MeshMapDefinition map)
        {
            DungeonTideInstance = null;
            DungeonBridgesInstance = null;
            if (map.TidePrefab != null)
            {
                var tide = Instantiate(map.TidePrefab, Vector3.zero, map.TidePrefab.transform.rotation, transform);
                tide.name = "Tide";
                DressOwnPalette(tide, map);
                SceneryShadows.DisableCasting(tide);
                DungeonTideInstance = tide;
            }
            if (map.BridgesPrefab == null) return;
            var bridges = Instantiate(map.BridgesPrefab, Vector3.zero, map.BridgesPrefab.transform.rotation, transform);
            bridges.name = "Bridges";
            DungeonBridgesInstance = bridges;
            DressOwnPalette(bridges, map);
            SceneryShadows.DisableCasting(bridges);
            var decks = new List<Collider>(_groundColliders);
            foreach (var filter in bridges.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.EndsWith("-deck")) continue;
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                decks.Add(collider);
            }
            TerrainPhysicsLayer.Assign(bridges);
            _groundColliders = decks.ToArray();
        }

        /// <summary>
        /// A dungeon's own meshes on top of its land -- the props (in the same squares as the
        /// ground) and the camp's buildings -- and the streamer that draws only the squares near
        /// the camera (DungeonChunkStreamer).
        /// </summary>
        private void DressDungeon(MeshMapDefinition map)
        {
            if (map.PropsPrefab != null) Instantiate(map.PropsPrefab, Vector3.zero, map.PropsPrefab.transform.rotation, transform);
            foreach (var building in map.BuildingPrefabs)
            {
                if (building == null) continue;
                var placed = Instantiate(building, Vector3.zero, building.transform.rotation, transform);
                StandOnSpot(placed, map);
            }
            // the squares: the ground comes cut 8 x 8 (dungeon1.py CHUNKS)
            var square = 11f;
            if (_groundInstance != null)
            {
                var renderers = _groundInstance.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    square = Mathf.Max(bounds.size.x, bounds.size.z) / 8f;
                }
            }
            var rig = FindAnyObjectByType<CityBuilder.CameraControl.RTSCameraController>();
            var streamer = gameObject.AddComponent<DungeonChunkStreamer>();
            streamer.Initialize(new[] { gameObject }, square, rig != null ? rig.transform : null);
        }

        /// <summary>
        /// The archipelago (the user, 2026-10-29): its islands generated from the seed in the map's id
        /// (ArchipelagoGenerator), built as meshes here (ArchipelagoMeshes) and handed the same way
        /// as a Blender map's: the plain is the NavMesh and the land test, the relief is not. The
        /// cells come straight from the generator rather than from a raycast per cell -- a 500 m
        /// world is a quarter of a million of them.
        /// </summary>
        private void ApplyGenerated(MeshMapDefinition map, string mapId)
        {
            var grid = GridManager.Instance;
            if (grid == null) return;
            Archipelago.ArchipelagoMapId.TryParse(mapId, out var seed, out var version);
            var tutorial = Archipelago.ArchipelagoMapId.IsTutorial(mapId);
            var world = (tutorial ? Archipelago.ArchipelagoGenerator.Tutorial() : null)
                        ?? Archipelago.ArchipelagoGenerator.Generate(seed, version > 0 ? version : Archipelago.ArchipelagoGenerator.Version);
            if (tutorial && world.Islands.Count == 1) _tutorialIsland = world.Islands[0];
            if (tutorial && world.Islands.Count != 1) Debug.LogError("MeshMapApplier: the library has no tutorial island (Isl-tutorial1) -- a random archipelago instead.");
            // every island its riches, before the veins and the soil are dealt (the user, 2026-11-02)
            IslandLabels = Archipelago.IslandRiches.Label(world);
            IslandRichesOf = Archipelago.IslandRiches.Assign(world);
            _archipelagoStart = world.StartCell;
            ArchipelagoBotCell = tutorial ? (Vector2Int?)null : world.BotCell;
            ArchipelagoOrcCell = tutorial ? (Vector2Int?)null : world.OrcBaseCell;
            ArchipelagoSeed = seed;
            var n = world.Size;
            var origin = grid.CellToWorld(Vector2Int.zero);
            _tutorialOrigin = origin;
            Vector2 At(Vector2Int cell) => new Vector2(origin.x + cell.x + 0.5f, origin.z + cell.y + 0.5f);

            // the start zone an octagon round the start island's spot; the orcs' main base on theirs;
            // no camps (the user, 2026-10-29: only the main island for now); the bot's spot kept
            var zone = new Vector2[8];
            var start = At(world.StartCell);
            var fromLibrary = world.StartZone != null;
            var r = Archipelago.ArchipelagoGenerator.StartZoneRadiusMeters;
            for (var k = 0; k < 8; k++)
            {
                var a = Mathf.PI / 8f + k * Mathf.PI / 4f;
                zone[k] = start + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            // a library start island brings its own zone
            if (fromLibrary)
            {
                zone = new Vector2[world.StartZone.Length];
                for (var k = 0; k < zone.Length; k++) zone[k] = new Vector2(origin.x + world.StartZone[k].x, origin.z + world.StartZone[k].y);
            }
            // the tutorial: no orc main base and no bot (its orcs are the script's own)
            if (tutorial) map.EditorInitializeSpots(null, new Vector2[0], new int[0], zone, new MapSpot[0]);
            else map.EditorInitializeSpots(At(world.OrcBaseCell), new Vector2[0], new int[0], zone,
                new[] { new MapSpot { kind = "bot", position = At(world.BotCell), level = 1 } });
            map.MainBaseVariant = tutorial ? 0 : world.MainBaseVariant;

            if (baseGroundToHide != null) baseGroundToHide.SetActive(false);
            if (baseForestBorderToHide != null) baseForestBorderToHide.SetActive(false);
            TerrainPhysicsLayer.ExcludeFromCollisions();
            SeasonStyle.MapForced = map.ForcedSeason;
            SeasonStyle.ApplyToScene();

            GameObject ground, relief;
            if (fromLibrary) (ground, relief) = PlaceLibraryIslands(world, origin);
            else (ground, relief) = Archipelago.ArchipelagoMeshes.Build(world, origin, map.TerrainMaterial, transform);
            _groundInstance = ground;
            SeasonStyle.DressTerrain(ground);
            AddMeshCollidersToAll(ground);
            TerrainPhysicsLayer.Assign(ground);
            SceneryShadows.DisableCasting(ground);
            _groundColliders = ground.GetComponentsInChildren<Collider>();
            BuildNavMesh();

            _reliefInstance = relief;
            SeasonStyle.DressTerrain(relief);
            AddMeshCollidersToAll(relief);
            TerrainPhysicsLayer.Assign(relief);
            SceneryShadows.DisableCasting(relief);
            _reliefColliders = relief.GetComponentsInChildren<Collider>();

            // under the library islands' own coastal water, the deep sea and the storm alone
            var sea = Archipelago.ArchipelagoMeshes.Sea(world, origin, map.TerrainMaterial, transform, bands: !fromLibrary);
            SeasonStyle.DressTerrain(sea);
            TerrainPhysicsLayer.Assign(sea);
            SceneryShadows.DisableCasting(sea);
            // the edge: a ragged line of surf, the dark storm sea and its rocks beyond
            Archipelago.StormEdge.Build(world, origin, map.TerrainMaterial, transform);
            // the surf running up every beach and back (the user, 2026-11-02)
            var surf = Combat.OrcRaidManager.Instance != null ? Combat.OrcRaidManager.Instance.ShoreSurfMaterial : null;
            Archipelago.ShoreSurf.Build(world, origin, surf, transform);

            // the cells: water where there is no plain; boats may stand within four metres of a
            // shore; the forest, the stony clearings; nothing built on the relief or a cliff
            const int dockReach = 4;
            for (var z = 0; z < n; z++)
            for (var x = 0; x < n; x++)
            {
                var i = z * n + x;
                var cell = new Vector2Int(x, z);
                if (!world.Land[i])
                {
                    _waterCells.Add(cell);
                    // six metres out from any shore: room for the Shipyard's slipway (3 x 4)
                    if (LandWithin(world, x, z, fromLibrary ? 6 : dockReach)) _waterPlacementZoneCells.Add(cell);
                    continue;
                }
                if (world.IsRelief(i))
                {
                    // relief is land to the land test but no cell of the plain
                    _noBuildCells.Add(cell);
                    continue;
                }
                if (world.Cliff[i]) _noBuildCells.Add(cell);
                if (world.Forest[i]) _treesZoneCells.Add(cell);
                if (world.Stony[i]) _rocksZoneCells.Add(cell);
            }

            // the camera and the minimap's frame reach over the whole archipelago
            var half = n * grid.CellSize * 0.5f;
            var rig = FindAnyObjectByType<CityBuilder.CameraControl.RTSCameraController>();
            // the tutorial: the camera over its own round sea only (the frame sits in the middle)
            var reach = tutorial ? world.Islands[0].Frame * grid.CellSize * 0.5f - 8f : half - 10f;
            if (rig != null) rig.SetPanBounds(new Vector2(-reach, -reach), new Vector2(reach, reach));
            var indicator = FindAnyObjectByType<CityBuilder.UI.MinimapCameraIndicator>();
            if (indicator != null) indicator.MapHalfExtent = half;

            // trees and boulders drawn only near the camera: registered as they are made
            var streamer = GetComponent<SceneryStreamer>();
            if (streamer == null) streamer = gameObject.AddComponent<SceneryStreamer>();
            streamer.Initialize(rig != null ? rig.transform : null);
            // the dungeons' mouths before the forest, so no tree grows in one
            if (fromLibrary && !tutorial) Archipelago.DungeonEntrances.Place(world, this, map.DungeonEntrancePrefab, _noBuildCells);
            // a cache guarded by Стражи Глубин on every ordinary island, clear of the dungeons (the user, 2026-11-02)
            if (fromLibrary && !tutorial) Archipelago.TideCaches.Place(world, this, IslandLabels, IslandRichesOf, cacheRuinModel, cacheChestModel, _noBuildCells);
            FillTheLand(map);
            if (fromLibrary) DecorateLibraryIslands(world, origin, map);
            _fertileCells = tutorial ? new HashSet<Vector2Int>() : Archipelago.FertileLand.Compute(world, IslandLabels, IslandRichesOf);
            Archipelago.FertileLand.KeepGrass(_fertileCells, this);
            Archipelago.FertileLand.Build(_fertileCells, transform, this, map.TerrainMaterial);
            Ships.ShipManager.Instance?.BuildSea(world, origin);
        }

        /// <summary>
        /// The library's islands as they were made in Blender: each one's plain, relief and coastal
        /// water put where the layout put its frame, turned its quarter -- the same turn the layout
        /// gave its cells (IslandShape.FromAsset).
        /// </summary>
        private (GameObject ground, GameObject relief) PlaceLibraryIslands(Archipelago.ArchipelagoMap world, Vector3 origin)
        {
            var ground = new GameObject("ArchipelagoGround");
            ground.transform.SetParent(transform, false);
            var relief = new GameObject("ArchipelagoRelief");
            relief.transform.SetParent(transform, false);
            var water = new GameObject("ArchipelagoCoasts");
            water.transform.SetParent(transform, false);
            var swampFrames = new List<Rect>();
            foreach (var island in world.Islands)
            {
                if (island.Asset == null) continue;
                var at = origin + new Vector3(island.OffsetX + island.Frame * 0.5f, 0f, island.OffsetY + island.Frame * 0.5f);
                var turn = Quaternion.Euler(0f, 90f * island.Turns, 0f);
                var own = island.Asset.Palette;
                void Put(GameObject prefab, Transform parent)
                {
                    if (prefab == null) return;
                    var instance = Instantiate(prefab, at, turn * prefab.transform.rotation, parent);
                    instance.name = $"{island.Asset.IslandName}-{prefab.name}";
                    // an island in its own palette (the orcs' gloomy swamp, the user 2026-11-06)
                    if (own != null)
                        foreach (var r in instance.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = own;
                }
                Put(island.Asset.Ground, ground.transform);
                Put(island.Asset.Relief, relief.transform);
                Put(island.Asset.Water, water.transform);
                if (own != null) DressSwampIsland(island, origin, swampFrames);
            }
            // the swamp islands grow dead trees (the user, 2026-11-06)
            var deadTrees = Combat.OrcRaidManager.Instance != null ? Combat.OrcRaidManager.Instance.DeadTreeModels : null;
            if (TreesAreaSpawner.Instance != null)
            {
                var grid = GridManager.Instance;
                TreesAreaSpawner.Instance.PrefabsAt = swampFrames.Count == 0 || deadTrees == null || deadTrees.Length == 0 || grid == null ? null : cell =>
                {
                    var w = grid.CellToWorld(cell);
                    foreach (var frame in swampFrames)
                        if (frame.Contains(new Vector2(w.x, w.z))) return deadTrees;
                    return null;
                };
            }
            // the blue band lightened: light water = where a water building may stand
            var lightened = new Dictionary<Mesh, Mesh>();
            foreach (var filter in water.GetComponentsInChildren<MeshFilter>())
            {
                var shared = filter.sharedMesh;
                if (shared == null) continue;
                if (!lightened.TryGetValue(shared, out var light)) lightened[shared] = light = Archipelago.ArchipelagoMeshes.LightenCoast(shared);
                filter.sharedMesh = light;
            }
            SeasonStyle.DressTerrain(water);
            TerrainPhysicsLayer.Assign(water);
            SceneryShadows.DisableCasting(water);
            return (ground, relief);
        }

        /// <summary>
        /// The orcs' swamp island's dress (the user's concept, 2026-11-06): a ship's wreck on each of
        /// its landing beaches and a thin low haze lying over its land, away from the main base. A
        /// dozen flat patches, alpha-blended (SwampHaze.shader) -- what a phone carries.
        /// </summary>
        private void DressSwampIsland(Archipelago.Island island, Vector3 origin, List<Rect> frames)
        {
            var asset = island.Asset;
            var half = asset.Frame * 0.5f;
            Vector3 World(Vector2 local)
            {
                var p = Archipelago.IslandShape.Turn(local, island.Turns);
                return origin + new Vector3(p.x + half + island.OffsetX, 0f, p.y + half + island.OffsetY);
            }
            frames.Add(new Rect(origin.x + island.OffsetX, origin.z + island.OffsetY, asset.Frame, asset.Frame));
            var orcs = Combat.OrcRaidManager.Instance;
            if (orcs == null) return;
            var root = new GameObject($"{asset.IslandName}-SwampDress");
            root.transform.SetParent(transform, false);
            var random = new System.Random(asset.IslandName.GetHashCode() ^ island.OffsetX * 31 ^ island.OffsetY);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

            if (orcs.WreckModel != null)
            {
                foreach (var beach in asset.Beaches)
                {
                    // a little inland of the coast point, along the line from the island's middle
                    var inward = beach.sqrMagnitude > 1f ? -beach.normalized * 2.5f : Vector2.zero;
                    var at = World(beach + inward + new Vector2(Range(-3f, 3f), Range(-3f, 3f)));
                    at.y = TryGetGroundHeight(at, out var h) ? h - 0.15f : -0.3f;
                    var wreck = Instantiate(orcs.WreckModel, at, Quaternion.Euler(Range(-6f, 6f), Range(0f, 360f), Range(-8f, 8f)), root.transform);
                    wreck.name = "Wreck";
                }
            }

            var haze = orcs.SwampHazeMaterial;
            if (haze != null)
            {
                var quad = HazeQuad();
                var main = asset.HasMainBase ? asset.MainBase : new Vector2(1e5f, 1e5f);
                var placed = 0;
                for (var attempt = 0; attempt < 400 && placed < 12; attempt++)
                {
                    var i = random.Next(asset.Frame);
                    var j = random.Next(asset.Frame);
                    if ((asset.Cell(i, j) & Archipelago.IslandAsset.Land) == 0) continue;
                    var local = new Vector2(i - half + 0.5f, j - half + 0.5f);
                    if (Vector2.Distance(local, main) < 30f) continue;
                    var at = World(local);
                    at.y = (TryGetGroundHeight(at, out var h) ? h : 0f) + Range(0.35f, 0.9f);
                    var patch = new GameObject("SwampHaze", typeof(MeshFilter), typeof(MeshRenderer));
                    patch.transform.SetParent(root.transform, false);
                    patch.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Range(0f, 360f), 0f));
                    var size = Range(12f, 22f);
                    patch.transform.localScale = new Vector3(size, 1f, size * Range(0.6f, 0.9f));
                    patch.GetComponent<MeshFilter>().sharedMesh = quad;
                    var renderer = patch.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = haze;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    placed++;
                }
            }
        }

        private static Mesh _hazeQuad;

        /// <summary>A flat unit square on XZ, uv 0..1 -- the haze patch, scaled per patch.</summary>
        private static Mesh HazeQuad()
        {
            if (_hazeQuad != null) return _hazeQuad;
            _hazeQuad = new Mesh { name = "SwampHazeQuad" };
            _hazeQuad.SetVertices(new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f) });
            _hazeQuad.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            _hazeQuad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            _hazeQuad.RecalculateBounds();
            return _hazeQuad;
        }

        /// <summary>Every library island's props in one set, each turned and moved with its island.</summary>
        private void DecorateLibraryIslands(Archipelago.ArchipelagoMap world, Vector3 origin, MeshMapDefinition map)
        {
            var parts = new List<(MapDecorData data, Vector3 at, Quaternion turn)>();
            // the islands in a palette of their own: their props in it too, as a set of their own
            var ownParts = new Dictionary<Material, List<(MapDecorData data, Vector3 at, Quaternion turn)>>();
            foreach (var island in world.Islands)
            {
                if (island.Asset == null || island.Asset.Decor == null) continue;
                var at = origin + new Vector3(island.OffsetX + island.Frame * 0.5f, 0f, island.OffsetY + island.Frame * 0.5f);
                var part = (island.Asset.Decor, at, Quaternion.Euler(0f, 90f * island.Turns, 0f));
                if (island.Asset.Palette == null) parts.Add(part);
                else
                {
                    if (!ownParts.TryGetValue(island.Asset.Palette, out var list)) ownParts[island.Asset.Palette] = list = new List<(MapDecorData, Vector3, Quaternion)>();
                    list.Add(part);
                }
            }
            foreach (var pair in ownParts)
            {
                var holder = new GameObject("IslandPropsOwnPalette");
                holder.transform.SetParent(transform, false);
                holder.AddComponent<MapDecorRenderer>().Initialize(MapDecorData.Combine(pair.Value), pair.Key);
            }
            if (parts.Count == 0 || map.TerrainMaterial == null) return;
            var decor = GetComponent<MapDecorRenderer>();
            if (decor == null) decor = gameObject.AddComponent<MapDecorRenderer>();
            decor.Initialize(MapDecorData.Combine(parts), SeasonStyle.DecorWind(map.TerrainMaterial) ?? SeasonStyle.TerrainMaterial(map.TerrainMaterial));
        }

        private static bool LandWithin(Archipelago.ArchipelagoMap world, int x, int z, int reach)
        {
            var n = world.Size;
            for (var dz = -reach; dz <= reach; dz++)
            for (var dx = -reach; dx <= reach; dx++)
            {
                int xx = x + dx, zz = z + dz;
                if (xx >= 0 && zz >= 0 && xx < n && zz < n && world.Land[zz * n + xx]) return true;
            }
            return false;
        }

        /// <summary>What every map grows once its cells are known: the ore veins, the forest, the boulders, the props.</summary>
        private void FillTheLand(MeshMapDefinition map)
        {
            // The ore veins first of all: they are dealt from the map's id alone, so they have to
            // take their ground before the forest and the boulders (dealt by unseeded Random)
            // take theirs -- or the same map would deal different veins on every load.
            // a dungeon has none of the land's riches: no veins, no forest, no boulders
            if (!map.IsDungeon) OreDepositSpawner.Instance?.Initialize(map, new HashSet<Vector2Int>(_treesZoneCells));

            // Called even when the zone resolved to nothing, so TreesAreaSpawner gets to report a
            // forest that silently failed to materialise rather than staying quiet about it.
            if ((map.TreesAreaPrefab != null || map.IsGenerated) && TreesAreaSpawner.Instance != null)
            {
                // a generated map's forest: a tree to every archipelago_forest_cells_per_tree forest
                // cells, within what a phone carries -- drawn only near the camera (SceneryStreamer)
                var balance = BalanceConfig.Instance;
                var count = map.IsGenerated && balance != null
                    ? Mathf.Clamp(Mathf.RoundToInt(_treesZoneCells.Count / Mathf.Max(1f, balance.ForestCellsPerTree)), balance.ArchipelagoTreesMin, balance.ArchipelagoTreesMax)
                    : 0;
                TreesAreaSpawner.Instance.Initialize(_treesZoneCells.ToArray(), map.TreePrefabs, count);
            }

            // After the forest, so boulders can't land on a cell a tree already took (they share
            // GridManager occupancy), and after ComputeWaterAndZoneCells so they stay out of the
            // water.
            if (!map.IsDungeon)
            {
                var balance = BalanceConfig.Instance;
                if (map.IsGenerated && balance != null)
                {
                    var rocks = Mathf.Clamp(Mathf.RoundToInt(_rocksZoneCells.Count / Mathf.Max(1f, balance.StonyCellsPerRock)), balance.ArchipelagoRocksMin, balance.ArchipelagoRocksMax);
                    // the tutorial: every boulder on its stony patch -- one scattered over open land could take the
                    // Town Hall's spot (the user, 2026-12-05)
                    var scattered = Tutorial.TutorialMode.IsActive ? 0f : balance.RocksScatteredShare;
                    RockSpawner.Instance?.Initialize(map.RockPrefabs, rocks, scattered, StartIslandRockCells(), balance.IslandStartRocks);
                }
                else RockSpawner.Instance?.Initialize(map.RockPrefabs);
            }

            // Last, so the props start out hidden under every tree and boulder just placed.
            if (map.DecorData != null && map.DecorMaterial != null)
            {
                var decor = GetComponent<MapDecorRenderer>();
                if (decor == null) decor = gameObject.AddComponent<MapDecorRenderer>();
                // the wind sways the land's grass, not a dungeon's
                var still = SeasonStyle.TerrainMaterial(map.DecorMaterial);
                decor.Initialize(map.DecorData, map.IsDungeon ? still : SeasonStyle.DecorWind(map.DecorMaterial) ?? still);
            }
        }

        /// <summary>A zone mesh read only for its cells: invisible, raycastable until ComputeWaterAndZoneCells has run, then destroyed.</summary>
        private GameObject InstantiateZone(GameObject prefab)
        {
            if (prefab == null) return null;
            var instance = Instantiate(prefab, Vector3.zero, prefab.transform.rotation, transform);
            SetRenderersEnabled(instance, false);
            AddMeshCollidersToAll(instance);
            TerrainPhysicsLayer.Assign(instance);
            return instance;
        }

        /// <summary>
        /// Bakes a walkable NavMesh from the Ground mesh's own colliders (water and the
        /// decorative forest border have none, so both are automatically excluded -- no manual
        /// carving needed for those). Buildings and trees aren't part of this bake at all: they
        /// carve themselves out dynamically at runtime via their own NavMeshObstacle component
        /// (see BuildingInstance.Initialize / TreesAreaSpawner.SpawnOneTree), so placing/removing
        /// one never needs a re-bake here. RemoveAllNavMeshData first since this can re-run if a
        /// map is ever reapplied within the same play session (nothing else in this project adds
        /// NavMesh data, so this is safe to own outright).
        /// </summary>
        // the relief's triangles lying wholly below this height (world metres over the floor) are
        // walked over: a dungeon's bumps and shoulders, never its walls
        private const float LowReliefHeight = 0.3f;
        private readonly List<NavMeshBuildSource> _lowReliefSources = new List<NavMeshBuildSource>();

        /// <summary>
        /// The relief's low triangles (all three corners under LowReliefHeight) as one extra
        /// walkable mesh for the NavMesh: the bumps that read as floor to the eye stop splitting it.
        /// </summary>
        private void AddLowRelief(GameObject relief)
        {
            _lowReliefSources.Clear();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var filter in relief.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var matrix = filter.transform.localToWorldMatrix;
                var source = mesh.vertices;
                var world = new Vector3[source.Length];
                for (var i = 0; i < source.Length; i++) world[i] = matrix.MultiplyPoint3x4(source[i]);
                var indices = mesh.triangles;
                for (var t = 0; t + 2 < indices.Length; t += 3)
                {
                    var a = world[indices[t]];
                    var b = world[indices[t + 1]];
                    var c = world[indices[t + 2]];
                    if (a.y > LowReliefHeight || b.y > LowReliefHeight || c.y > LowReliefHeight) continue;
                    triangles.Add(vertices.Count);
                    vertices.Add(a);
                    triangles.Add(vertices.Count);
                    vertices.Add(b);
                    triangles.Add(vertices.Count);
                    vertices.Add(c);
                }
            }
            if (triangles.Count == 0) return;
            var low = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            low.SetVertices(vertices);
            low.SetTriangles(triangles, 0);
            low.RecalculateBounds();
            _lowReliefSources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Mesh,
                sourceObject = low,
                transform = Matrix4x4.identity,
                area = 0,
            });
        }

        private void BuildNavMesh()
        {
            // NavMesh is an enhancement (CitizenAgent falls back to a direct line when no path is
            // found -- see BuildRoute), never a requirement -- a failure here (e.g. a mesh with a
            // bad import setting, an unexpected geometry edge case) must never take down the rest
            // of Apply() with it, since everything after this call (water, the water-placement
            // zone, TreesArea/tree spawning) -- and every later gameplay action that depends on
            // this method having run to completion, like population grants firing when the Town
            // Hall is placed -- would otherwise silently stop working too.
            try
            {
                NavMesh.RemoveAllNavMeshData();

                _groundSources.Clear();
                foreach (var collider in _groundColliders)
                {
                    if (collider is MeshCollider meshCollider && meshCollider.sharedMesh != null)
                    {
                        _groundSources.Add(new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.Mesh,
                            sourceObject = meshCollider.sharedMesh,
                            transform = meshCollider.transform.localToWorldMatrix,
                            area = 0
                        });
                    }
                }
                _groundSources.AddRange(_lowReliefSources);
                var sources = _groundSources;
                if (sources.Count == 0)
                {
                    // Previously a silent no-op -- left citizens permanently on the direct-line
                    // fallback (see CitizenAgent.BuildRoute) with zero trace of why in the
                    // Console, which made "citizens aren't moving right" reports impossible to
                    // diagnose remotely. _groundColliders came from AddMeshCollidersToAll just
                    // above in Apply() -- an empty result here means either the Ground prefab had
                    // no MeshFilters, or none of them got a MeshCollider (e.g. an unreadable mesh).
                    Debug.LogWarning($"MeshMapApplier.BuildNavMesh: 0 usable MeshCollider sources out of {_groundColliders.Length} ground collider(s) -- NavMesh was NOT built. Citizens will fall back to walking in a straight line toward every destination, ignoring obstacles.");
                    return;
                }

                var grid = GridManager.Instance;
                var worldWidth = grid != null ? grid.GridSize.x * grid.CellSize : 200f;
                var worldDepth = grid != null ? grid.GridSize.y * grid.CellSize : 200f;
                _navMeshBounds = new Bounds(Vector3.zero, new Vector3(worldWidth + 20f, 40f, worldDepth + 20f));

                _navMeshData = NavMeshBuilder.BuildNavMeshData(NavSettings, sources, _navMeshBounds, Vector3.zero, Quaternion.identity);
                _navMeshDataInstance = NavMesh.AddNavMeshData(_navMeshData);
                Debug.Log($"MeshMapApplier.BuildNavMesh: baked NavMesh from {sources.Count} ground source(s).");

                // A loaded save instantiates its buildings from GameSaveController.Start(), which
                // Unity may run before this one -- any bridge that already registered itself would
                // have just been baked away by the ground-only build above, so fold them back in.
                if (_walkableSurfaces.Count > 0) ScheduleNavMeshRebuild();
            }
            catch (Exception e)
            {
                Debug.LogError($"MeshMapApplier.BuildNavMesh failed -- citizens will fall back to direct-line movement instead of pathfinding around obstacles. {e}");
            }
        }

        /// <summary>
        /// Adds this building's footprint to the NavMesh as walkable ground -- see
        /// BuildingData.providesWalkableSurface, currently only the Bridge. Called from
        /// BuildingInstance.Initialize, so it covers both fresh placement and save/load restore
        /// through the same single hook the fog reveal already uses.
        ///
        /// A Box source built from the footprint rather than the prefab's collider: the road/
        /// bridge collider is a trigger sized for clicking, and driving navigation off it would
        /// tie two unrelated things together. The building's own transform carries its placement
        /// rotation, so the unrotated footprint is correct here for the same reason it is in
        /// BuildingInstance.SetupNavMeshObstacle.
        /// </summary>
        public void RegisterWalkableSurface(BuildingInstance instance)
        {
            if (instance == null || instance.Data == null) return;

            var cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;
            var footprint = instance.Data.footprintSize;

            _walkableSurfaces[instance] = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(footprint.x * cellSize * WalkableSurfaceOverlap, WalkableSurfaceThickness,
                    footprint.y * cellSize * WalkableSurfaceOverlap),
                transform = Matrix4x4.TRS(instance.transform.position + Vector3.down * (WalkableSurfaceDrop + WalkableSurfaceThickness * 0.5f),
                    instance.transform.rotation, Vector3.one),
                area = 0
            };

            ScheduleNavMeshRebuild();
        }

        /// <summary>
        /// Marks a gate's footprint as the Gate area (NavAreas) -- a modifier over the ground, not a
        /// hole in it: open to whoever paths over every area, closed to orcs. Kept with the bridges'
        /// surfaces, since both are extra sources on the same rebuild, and dropped by the same
        /// UnregisterWalkableSurface.
        /// </summary>
        public void RegisterGate(BuildingInstance instance)
        {
            if (instance == null || instance.Data == null) return;

            // Only the passage: the middle cell, which is where an odd footprint's centre lies --
            // the whole of a Drawbridge, which is passage end to end
            var cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;
            var span = instance.Data.isCrossing ? instance.Data.footprintSize : Vector2Int.one;
            _walkableSurfaces[instance.Data.isCrossing ? (UnityEngine.Object)instance.transform : instance] = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                size = new Vector3(span.x * cellSize, 4f, span.y * cellSize),
                transform = Matrix4x4.TRS(instance.transform.position, instance.transform.rotation, Vector3.one),
                area = NavAreas.Gate
            };

            ScheduleNavMeshRebuild();
        }

        /// <summary>
        /// Marks a moat cell as the Moat area (NavAreas): walkable for everyone, at the cost the
        /// sheet gives it, so routes keep to the dry land and the roads while they can.
        /// </summary>
        public void RegisterMoat(BuildingInstance instance)
        {
            if (instance == null || instance.Data == null) return;
            if (BalanceConfig.Instance != null) NavMesh.SetAreaCost(NavAreas.Moat, BalanceConfig.Instance.MoatPathCost);
            // a crossing over it: dry going, no Moat area
            if (Moat.IsSpanned(instance))
            {
                if (_walkableSurfaces.Remove(instance)) ScheduleNavMeshRebuild();
                return;
            }
            var cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;
            _walkableSurfaces[instance] = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                size = new Vector3(cellSize, 4f, cellSize),
                transform = Matrix4x4.TRS(instance.transform.position, instance.transform.rotation, Vector3.one),
                area = NavAreas.Moat
            };
            ScheduleNavMeshRebuild();
        }

        /// <summary>Drops a destroyed bridge's contribution (decay, combat damage) so the water underneath goes back to being uncrossable.</summary>
        public void UnregisterWalkableSurface(BuildingInstance instance)
        {
            if (instance == null) return;
            var gone = _walkableSurfaces.Remove(instance);
            gone |= _walkableSurfaces.Remove(instance.transform);
            if (gone) ScheduleNavMeshRebuild();
        }

        private void ScheduleNavMeshRebuild()
        {
            _rebuildTimer = NavMeshRebuildDebounceSeconds;
        }

        private void Update()
        {
            if (_rebuildTimer < 0f) return;

            _rebuildTimer -= Time.deltaTime;
            if (_rebuildTimer > 0f) return;

            _rebuildTimer = -1f;
            RebuildNavMeshWithWalkableSurfaces();
        }

        /// <summary>
        /// Re-bakes the map's NavMesh from the (cached) ground geometry plus every registered
        /// walkable surface. Updates the existing NavMeshData in place and asynchronously, so the
        /// current one stays live and usable while it runs -- citizens mid-route keep walking
        /// rather than freezing for the duration of a full-map bake.
        /// </summary>
        private void RebuildNavMeshWithWalkableSurfaces()
        {
            if (_navMeshData == null || _groundSources.Count == 0) return;

            try
            {
                _rebuildSources.Clear();
                _rebuildSources.AddRange(_groundSources);
                foreach (var surface in _walkableSurfaces.Values)
                {
                    _rebuildSources.Add(surface);
                }

                NavMeshBuilder.UpdateNavMeshDataAsync(_navMeshData, NavSettings, _rebuildSources, _navMeshBounds);
            }
            catch (Exception e)
            {
                Debug.LogError($"MeshMapApplier.RebuildNavMeshWithWalkableSurfaces failed -- bridges placed this session won't be walkable. {e}");
            }
        }

        /// <summary>
        /// One downward probe per grid cell that resolves, in a single pass, which cells are
        /// water (no ground mesh beneath them) and which fall inside each of the map's authored
        /// zones. Runs once at map load; afterwards the zone geometry itself is disposable (see
        /// Apply) and every later query is a plain set/list lookup.
        /// </summary>
        private void ComputeWaterAndZoneCells(GridManager grid, Collider[] waterZoneColliders, Collider[] treesZoneColliders,
            Collider[] rocksZoneColliders, Collider[] noBuildColliders)
        {
            const float rayStartHeight = 500f;
            const float rayLength = 1000f;

            for (var x = 0; x < grid.GridSize.x; x++)
            {
                for (var z = 0; z < grid.GridSize.y; z++)
                {
                    var cell = new Vector2Int(x, z);
                    var center = grid.GetFootprintCenterWorld(cell, Vector2Int.one);
                    var ray = new Ray(new Vector3(center.x, rayStartHeight, center.z), Vector3.down);

                    var isLand = TryRaycastGround(new Vector3(center.x, 0f, center.z), out _);
                    if (!isLand)
                    {
                        _waterCells.Add(cell);
                    }

                    var isWaterZone = false;
                    foreach (var waterZoneCollider in waterZoneColliders)
                    {
                        if (waterZoneCollider != null && waterZoneCollider.Raycast(ray, out _, rayLength))
                        {
                            isWaterZone = true;
                            break;
                        }
                    }
                    if (isWaterZone)
                    {
                        _waterPlacementZoneCells.Add(cell);
                    }

                    foreach (var treesZoneCollider in treesZoneColliders)
                    {
                        if (treesZoneCollider == null || !treesZoneCollider.Raycast(ray, out _, rayLength)) continue;
                        _treesZoneCells.Add(cell);
                        break;
                    }

                    if (HitsAny(rocksZoneColliders, ray, rayLength)) _rocksZoneCells.Add(cell);
                    if (HitsAny(noBuildColliders, ray, rayLength)) _noBuildCells.Add(cell);
                }
            }
        }

        /// <summary>
        /// Adds a MeshCollider to every MeshFilter found under root (root itself or any nested
        /// child -- FBX hierarchy isn't guaranteed), each wired to its own mesh. Imported FBX
        /// assets have no collider by default (addColliders: 0), and a MeshCollider only reads
        /// from a MeshFilter on its own GameObject, not a parent/child's -- a hand-authored map
        /// mesh (Ground, the water-placement zone, TreesArea) can be several disconnected pieces,
        /// so every one of them needs its own collider rather than just the first found.
        /// </summary>
        private static void AddMeshCollidersToAll(GameObject root)
        {
            foreach (var meshFilter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (meshFilter.GetComponent<Collider>() != null) continue;
                var collider = meshFilter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = meshFilter.sharedMesh;
            }
        }

        private static bool HitsAny(Collider[] colliders, Ray ray, float length)
        {
            foreach (var collider in colliders)
            {
                if (collider != null && collider.Raycast(ray, out _, length)) return true;
            }
            return false;
        }

        private static void SetRenderersEnabled(GameObject root, bool enabled)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.enabled = enabled;
            }
        }
    }
}
