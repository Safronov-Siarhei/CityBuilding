using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Citizens;
using CityBuilder.Combat;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Resources;
using CityBuilder.UI;
using UnityEngine;

namespace CityBuilder.Maps
{
    /// <summary>
    /// The sandbox's island portals (the user, 2026-12-09; card Design/features/island-portals.md). Numbers: the tabs
    /// «Песочница: волны порталов» (portalwaves) and «Песочница: охрана порталов» (portalguards), keys isle_portal_*.
    ///
    /// Once the Town Hall stands, one portal goes on each of the islands NEAREST the player's (never the orcs' or the
    /// bot's) -- as many as the guards tab has rows, the n-th portal with the n-th guard: watchtowers in a ring round it
    /// and orcs holding a post by it. The portals are all alike; only the guards differ.
    ///
    /// A portal SLEEPS (the smouldering look) while the player has no building on its island. The first one wakes it
    /// (the burning look, a notice): wave 1 comes `delay_sec` later; each later wave `delay_sec` after the last orc of
    /// the one before died or went home. The waves (portalwaves; past the last row the last repeats) go only for the
    /// player's buildings ON THAT ISLAND, fighting soldiers on the way; with none left they hunt down the soldiers on the
    /// island, then walk back into the portal and are gone. When the island has no building of the player's again, the
    /// portal falls asleep and its count starts over at wave 1. Broken by the army, it is a ruin for good: loot + notice.
    ///
    /// Saved (GameSaveController): the portals' places, guards and which are broken. On a load the guards and towers of a
    /// standing portal come back whole and its wave count starts over.
    /// </summary>
    public class IslePortals : MonoBehaviour
    {
        public static IslePortals Instance { get; private set; }

        /// <summary>The sandbox (its rules are on) on a map with islands.</summary>
        public static bool Active => Instance != null && Infirmary.Active && Hunting.Active;

        internal class Portal
        {
            public int Island, Guard;
            public Vector3 Position;
            public float Yaw;
            public bool Closed, Awake;
            public int Wave;
            public float Clock;
            public OrcCampBuilding Building;
            public GameObject AsleepLook, AwakeLook;
            public readonly List<OrcUnit> WaveOrcs = new List<OrcUnit>();
            public readonly List<OrcUnit> Guards = new List<OrcUnit>();
            public readonly List<OrcCampBuilding> Towers = new List<OrcCampBuilding>();
            /// <summary>Where its orcs step out and go back in: before its arch.</summary>
            public Vector3 Door => Position + Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward * (1.6f * Cell);
        }

        private readonly List<Portal> _portals = new List<Portal>();
        private bool _made;
        private float _retry, _look;

        private const float RetrySeconds = 2f, LookSeconds = 1f;
        private const int SpotTries = 300;
        private static readonly Vector2Int Two = new Vector2Int(2, 2);

        private static BalanceConfig Config => BalanceConfig.Instance;
        internal static float Cell => GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || !Active || Config == null || GridManager.Instance == null || MeshMapApplier.Instance == null
                || OrcRaidManager.Instance == null) return;
            if (!_made)
            {
                if ((_retry -= dt) > 0f) return;
                _retry = RetrySeconds;
                _made = MakePortals();
                return;
            }
            var look = (_look -= dt) <= 0f;
            if (look) _look = LookSeconds;
            foreach (var p in _portals) Tick(p, dt, look);
        }

        private void Tick(Portal p, float dt, bool look)
        {
            if (p.Closed) return;
            if (p.Building == null)
            {
                Close(p);
                return;
            }
            p.WaveOrcs.RemoveAll(o => o == null || o.CurrentHealth <= 0);
            if (look)
            {
                var built = NearestBuildingOn(p.Island, p.Position) != null;
                if (built && !p.Awake) Wake(p);
                else if (!built && p.Awake) Sleep(p);
            }
            if (!p.Awake || p.WaveOrcs.Count > 0) return;
            if ((p.Clock -= dt) > 0f) return;
            SendWave(p);
        }

        // ---------------------------------------------------------------------------------------- waking and sleeping

        private void Wake(Portal p)
        {
            p.Awake = true;
            p.Wave = 1;
            var row = Config.IslePortalWave(1);
            p.Clock = row != null ? row.delay : 60f;
            ShowLook(p);
            EventLogManager.Instance?.Post(GameEvent.At(Localization.Get("#log_isle_portal_awake"), EventSeverity.Danger,
                EventGlyph.Portal, null, p.Position, p.Building.transform));
        }

        private void Sleep(Portal p)
        {
            p.Awake = false;
            p.Wave = 1;
            ShowLook(p);
            EventLogManager.Instance?.Post(GameEvent.At(Localization.Get("#log_isle_portal_asleep"), EventSeverity.Warning,
                EventGlyph.Portal, null, p.Position));
        }

        private static void ShowLook(Portal p)
        {
            if (p.AsleepLook != null) p.AsleepLook.SetActive(!p.Awake);
            if (p.AwakeLook != null) p.AwakeLook.SetActive(p.Awake);
        }

        private void SendWave(Portal p)
        {
            var row = Config.IslePortalWave(p.Wave);
            p.Wave++;
            var next = Config.IslePortalWave(p.Wave);
            p.Clock = next != null ? next.delay : 120f;
            if (row == null) return;
            var raids = OrcRaidManager.Instance;
            var level = Mathf.Max(1, row.level);
            foreach (var (kind, count) in new[] { (OrcKind.Raider, row.raiders), (OrcKind.Thrower, row.throwers), (OrcKind.Brute, row.brutes), (OrcKind.Chief, row.chiefs) })
                for (var i = 0; i < count; i++)
                {
                    var orc = raids.SpawnIsleOrc(p.Door, level, kind);
                    if (orc == null) continue;
                    orc.gameObject.AddComponent<IslePortalErrand>().Portal = p;
                    p.WaveOrcs.Add(orc);
                }
            if (p.WaveOrcs.Count > 0)
                EventLogManager.Instance?.Post(GameEvent.At(Localization.Get("#log_isle_portal_wave"), EventSeverity.Danger,
                    EventGlyph.Swords, null, p.Position, p.WaveOrcs[0].transform));
        }

        private void Close(Portal p)
        {
            p.Closed = true;
            p.Awake = false;
            var c = Config;
            var resources = ResourceManager.Instance;
            var popups = ResourceGainPopups.Instance;
            var at = p.Position + Vector3.up * 2f;
            var lift = 0f;
            int coins = 0, wood = 0, stone = 0;
            if (resources != null)
            {
                coins = resources.Add(ResourceType.Coins, c.IslePortalLootCoins);
                wood = resources.Add(ResourceType.Wood, c.IslePortalLootWood);
                stone = resources.Add(ResourceType.Stone, c.IslePortalLootStone);
                foreach (var (type, amount) in new[] { (ResourceType.Coins, coins), (ResourceType.Wood, wood), (ResourceType.Stone, stone) })
                {
                    if (amount <= 0 || popups == null) continue;
                    popups.Show(at + Vector3.up * lift, amount, type);
                    lift += 0.7f;
                }
            }
            var crystals = Mathf.Max(0, c.IslePortalLootCrystals);
            if (crystals > 0)
            {
                Wallet.UpgradeCrystals += crystals;
                if (popups != null) popups.ShowCrystals(at + Vector3.up * lift, crystals);
            }
            EventLogManager.Instance?.Post(GameEvent.At(Localization.Format("#log_isle_portal_closed", coins, wood, stone, crystals),
                EventSeverity.Good, EventGlyph.Portal, null, p.Position));
        }

        // ---------------------------------------------------------------------------------------- the player's island

        /// <summary>The player's building (not a road or other ground work) on `island` nearest `from`, or null.</summary>
        internal static BuildingInstance NearestBuildingOn(int island, Vector3 from)
        {
            BuildingInstance best = null;
            var bestD = float.MaxValue;
            foreach (var b in BuildingInstance.All)
            {
                if (b == null || b.IsBot || b.CurrentHealth <= 0 || b.Data == null || b.Data.IsGroundWork) continue;
                if (HousePeople.IslandOf(b) != island) continue;
                var d = (b.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        /// <summary>The player's soldier on `island` nearest `from`, or null.</summary>
        internal static SoldierUnit NearestSoldierOn(int island, Vector3 from)
        {
            SoldierUnit best = null;
            var bestD = float.MaxValue;
            foreach (var s in SoldierUnit.All)
            {
                if (s == null || s.CurrentHealth <= 0) continue;
                if (HousePeople.IslandOf(s.transform.position) != island) continue;
                var d = (s.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        // ---------------------------------------------------------------------------------------- setting them up

        /// <summary>Picks the islands and raises a portal on each: false while the map or the Town Hall is not there yet.</summary>
        private bool MakePortals()
        {
            var guards = Config.IslePortalGuards;
            if (guards == null || guards.Count == 0) return true;
            var home = Hunting.PlayerIsland();
            if (home == int.MinValue || Hunting.Instance == null) return false;
            var map = MeshMapApplier.Instance;
            int orc = Hunting.IslandOfCell(map.ArchipelagoOrcCell), bot = Hunting.IslandOfCell(map.ArchipelagoBotCell);
            var homeCentre = Centre(home);
            var islands = new List<(int island, float d)>();
            foreach (var island in Hunting.Instance.LandIslands())
                if (island != home && island != orc && island != bot)
                    islands.Add((island, (Centre(island) - homeCentre).sqrMagnitude));
            islands.Sort((a, b) => a.d.CompareTo(b.d));
            var g = 0;
            foreach (var (island, _) in islands)
            {
                if (g >= guards.Count) break;
                if (!FindSpot(island, out var at)) continue;
                var p = new Portal { Island = island, Guard = g, Position = at, Yaw = Quaternion.LookRotation(TowardCamera()).eulerAngles.y };
                _portals.Add(p);
                Raise(p);
                g++;
            }
            return _portals.Count > 0;
        }

        private Vector3 Centre(int island)
        {
            var cells = Hunting.Instance.CellsOf(island);
            if (cells == null || cells.Count == 0) return Vector3.zero;
            var grid = GridManager.Instance;
            var sum = Vector3.zero;
            foreach (var c in cells) sum += grid.GetFootprintCenterWorld(c, Vector2Int.one);
            return sum / cells.Count;
        }

        /// <summary>A spot whose whole ring (the towers' circle and a cell more) is open flat land, away from buildings, on the NavMesh.</summary>
        private bool FindSpot(int island, out Vector3 at)
        {
            at = Vector3.zero;
            var cells = Hunting.Instance.CellsOf(island);
            if (cells == null || cells.Count == 0) return false;
            var grid = GridManager.Instance;
            var ring = Mathf.CeilToInt(Mathf.Max(1f, Config.IslePortalTowerCells)) + 2;
            for (var t = 0; t < SpotTries; t++)
            {
                var origin = cells[Random.Range(0, cells.Count)];
                if (!grid.IsAreaFree(origin, Two)) continue;
                var p = grid.GetFootprintCenterWorld(origin, Two);
                if (!Hunting.OnLand(p, out var y) || !Hunting.FarFromBuildings(p, (ring + 6) * Cell)) continue;
                if (!UnityEngine.AI.NavMesh.SamplePosition(new Vector3(p.x, y, p.z), out _, Cell, UnityEngine.AI.NavMesh.AllAreas)) continue;
                var open = true;
                for (var dx = -ring; dx <= ring && open; dx++)
                    for (var dz = -ring; dz <= ring && open; dz++)
                    {
                        if (dx * dx + dz * dz > ring * ring) continue;
                        open = Hunting.OnLand(p + new Vector3(dx, 0f, dz) * Cell, out _) && HousePeople.IslandOf(p + new Vector3(dx, 0f, dz) * Cell) == island;
                    }
                if (!open) continue;
                at = new Vector3(p.x, y, p.z);
                return true;
            }
            return false;
        }

        /// <summary>Flat, toward the player's camera (which never turns): where an arch looks.</summary>
        private static Vector3 TowardCamera()
        {
            var cam = Camera.main != null ? Camera.main.transform : null;
            var look = cam != null ? -cam.forward : Vector3.back;
            look.y = 0f;
            return look.sqrMagnitude > 0.01f ? look.normalized : Vector3.back;
        }

        /// <summary>The portal itself, then (unless it is broken) its towers and its guard.</summary>
        private void Raise(Portal p)
        {
            var raids = OrcRaidManager.Instance;
            var grid = GridManager.Instance;
            var origin = grid.WorldToCell(p.Position - new Vector3(0.5f, 0f, 0.5f) * Cell);
            grid.SetAreaOccupied(origin, Two, true);
            if (p.Closed)
            {
                OrcCampBuilding.SpawnRuin(raids.PortalRuinModel, origin, p.Position, Quaternion.Euler(0f, p.Yaw, 0f));
                return;
            }
            p.Building = raids.SpawnIslePortal(p.Position, p.Yaw, out p.AsleepLook, out p.AwakeLook);
            ShowLook(p);
            var guards = Config.IslePortalGuards;
            if (p.Guard < 0 || p.Guard >= guards.Count) return;
            var row = guards[p.Guard];

            // the towers, evenly round it, each turned a step on when its place is not open land
            var radius = Mathf.Max(1f, Config.IslePortalTowerCells) * Cell;
            for (var i = 0; i < row.towers; i++)
            {
                var a0 = p.Yaw + 45f + i * 360f / Mathf.Max(1, row.towers);
                for (var step = 0; step < 12; step++)
                {
                    var dir = Quaternion.Euler(0f, a0 + step * 30f, 0f) * Vector3.forward;
                    var c = grid.WorldToCell(p.Position + dir * radius - new Vector3(0.5f, 0f, 0.5f) * Cell);
                    if (!grid.IsAreaFree(c, Two)) continue;
                    var at = grid.GetFootprintCenterWorld(c, Two);
                    if (!Hunting.OnLand(at, out var y)) continue;
                    var tower = raids.SpawnLooseCampBuilding(OrcCampBuildingKind.Watchtower, row.towerLevel, new Vector3(at.x, y, at.z),
                        Quaternion.LookRotation(-dir).eulerAngles.y, new Vector2(2f, 2f));
                    grid.SetAreaOccupied(c, Two, true);
                    p.Towers.Add(tower);
                    break;
                }
            }

            // the guard, in a loose arc before the arch
            var hold = Mathf.Max(1f, Config.IslePortalGuardCells) * Cell;
            var total = row.raiders + row.throwers + row.brutes + row.chiefs;
            var n = 0;
            foreach (var (kind, count) in new[] { (OrcKind.Raider, row.raiders), (OrcKind.Thrower, row.throwers), (OrcKind.Brute, row.brutes), (OrcKind.Chief, row.chiefs) })
                for (var i = 0; i < count; i++, n++)
                {
                    var ang = p.Yaw + (total > 1 ? -70f + 140f * n / (total - 1) : 0f);
                    var post = p.Position + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * (1.8f * Cell);
                    if (Hunting.OnLand(post, out var y)) post.y = y;
                    else post = p.Door;
                    var orc = raids.SpawnIsleOrc(post, Mathf.Max(1, row.level), kind);
                    if (orc == null) continue;
                    orc.SetGuardPost(null, post, hold);
                    p.Guards.Add(orc);
                }
        }

        // ---------------------------------------------------------------------------------------- save

        public struct SavedPortal
        {
            public int Island, Guard;
            public float X, Y, Z, Yaw;
            public bool Closed;
        }

        public void Capture(List<SavedPortal> into)
        {
            foreach (var p in _portals)
                into.Add(new SavedPortal { Island = p.Island, Guard = p.Guard, X = p.Position.x, Y = p.Position.y, Z = p.Position.z, Yaw = p.Yaw, Closed = p.Closed || p.Building == null });
        }

        public void RestoreFromSave(List<SavedPortal> saved)
        {
            foreach (var p in _portals)
            {
                foreach (var o in p.WaveOrcs) if (o != null) Destroy(o.gameObject);
                foreach (var o in p.Guards) if (o != null) Destroy(o.gameObject);
                foreach (var t in p.Towers) if (t != null) Destroy(t.gameObject);
                if (p.Building != null) Destroy(p.Building.gameObject);
            }
            _portals.Clear();
            // an older save (no portals yet) gets them made fresh
            _made = saved != null && saved.Count > 0;
            if (!_made) return;
            foreach (var s in saved)
            {
                var p = new Portal { Island = s.Island, Guard = s.Guard, Position = new Vector3(s.X, s.Y, s.Z), Yaw = s.Yaw, Closed = s.Closed };
                _portals.Add(p);
                Raise(p);
            }
        }
    }

    /// <summary>
    /// One orc of an island portal's wave (IslePortals): goes for the player's nearest building on the portal's island (the
    /// ordinary orc's fight, held to that one target); with none left, for the island's soldiers; with none of those
    /// either, back into the portal, where it is gone.
    /// </summary>
    public class IslePortalErrand : MonoBehaviour
    {
        internal IslePortals.Portal Portal;

        private OrcUnit _orc;
        private SoldierUnit _soldier;
        private float _look;

        private const float LookSeconds = 1f;

        private void Start() => _orc = GetComponent<OrcUnit>();

        private void Update()
        {
            if (_orc == null || Portal == null || _orc.CurrentHealth <= 0) return;
            if ((_look -= Time.deltaTime) <= 0f)
            {
                _look = LookSeconds;
                var target = IslePortals.NearestBuildingOn(Portal.Island, transform.position);
                _orc.OnlyTarget = target;
                _orc.Steered = target == null;
                _soldier = target == null ? IslePortals.NearestSoldierOn(Portal.Island, transform.position) : null;
            }
            if (!_orc.Steered) return;
            if (_orc.DefendSelf()) return;
            if (_soldier != null && _soldier.CurrentHealth > 0)
            {
                _orc.SteerTo(_soldier.transform.position);
                return;
            }
            if (_orc.SteerTo(Portal.Door)) return;
            Destroy(gameObject);   // into the portal: gone
        }
    }
}
