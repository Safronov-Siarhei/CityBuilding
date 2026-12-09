using System;
using System.Collections.Generic;
using CityBuilder.Citizens;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Maps;
using CityBuilder.Resources;
using UnityEngine;
using UnityEngine.AI;

namespace CityBuilder.Buildings
{
    public class BuildingInstance : MonoBehaviour
    {
        public const int MaxLevel = 5;

        // Above this fraction, ProductionBuilding scales output down (see its
        // DecayProductionMultiplier) -- exposed here since decay itself is owned by this class.
        public static float DecayPenaltyThreshold => BalanceConfig.Instance.DecayPenaltyThreshold;

        // First-pass pace, tunable: divided by Level, so a level-3 building decays a third as
        // fast as the same building fresh at level 1 -- upgrading doubles as upkeep investment,
        // not just a stat/production bump.
        // Both from the balance sheet's economy tab (decay_per_day_at_level1 / repair_cost_fraction).
        private const float DecayMarkerHeight = 3f;

        // How far above the roof the level disc floats, and how wide it is at each level. Measured
        // from the building rather than pinned to a fixed height like the markers above: a disc
        // sunk into the roof of the Ратуша and one hanging three metres over a Лачуга are the same
        // bug, and buildings here range from a fence post to a castle.
        private const float LevelMarkerClearance = 0.5f;
        private const float LevelMarkerRadius = 0.28f;
        private const float TopLevelMarkerRadius = 0.36f;

        private static readonly Color LevelTwoColor = new Color(0.86f, 0.88f, 0.92f);
        private static readonly Color TopLevelColor = new Color(1f, 0.79f, 0.25f);

        // One material per level for the whole settlement, not one per building: a fully upgraded
        // town is a hundred of these, and a material each would be a hundred draw calls that no
        // batcher can merge.
        private static Material _levelTwoMarkerMaterial;
        private static Material _topLevelMarkerMaterial;

        public BuildingData Data { get; private set; }
        public Vector2Int OriginCell { get; private set; }
        public int Level { get; private set; } = 1;

        /// <summary>0-3, each a 90-degree step around Y -- set at placement (BuildingPlacer.RotateSelection) and restored on load.</summary>
        public int RotationSteps { get; private set; }

        /// <summary>Current hit points; starts at this building's maximum for its level. Reduced by TryDamage (see CityBuilder.Combat.OrcUnit) -- no other damage source exists yet.</summary>
        public int CurrentHealth { get; private set; }

        /// <summary>Hit points at full repair, for the level this building currently stands at.</summary>
        public int MaxHealth => _healthOverride > 0 ? _healthOverride : HealthAt(Level);

        private int _healthOverride;

        /// <summary>A mode's own health for this building, full again (campaign level 2's gates: m2_*_gate_health); 0 = the sheet's.</summary>
        public void OverrideMaxHealth(int health)
        {
            _healthOverride = Mathf.Max(0, health);
            CurrentHealth = MaxHealth;
        }

        /// <summary>Metres over its feet for its health bar; 0 = over the model's top (a gatehouse's flag poles lifted it off the screen, 2026-11-13).</summary>
        public float HealthBarHeight { get; set; }

        /// <summary>No bar over it: its health is shown elsewhere (mission 2's gates, a bar under the goal, 2026-11-13).</summary>
        public bool HideHealthBar { get; set; }

        /// <summary>Its construction or upgrade under way (both modes since 2026-10-25), or null.</summary>
        public ConstructionSite Site { get; internal set; }

        /// <summary>A building going up for the first time keeps its storage room back until it stands (BuildOnTimer).</summary>
        private bool _storageHeld;

        /// <summary>Its storage room counts (not still going up): what a sandbox store may hold (Resources.StoreLedger).</summary>
        public bool StorageReady => !_storageHeld;

        /// <summary>The bot kingdom's building, not the town's (the user, 2026-11-03): none of the town's sums, cards or orders reach it.</summary>
        public bool IsBot { get; private set; }

        /// <summary>Works: not being built or upgraded (ConstructionSite). A tower shoots, a yard gathers, a barracks hires only then.</summary>
        public bool IsOperational => Site == null;

        /// <summary>The sheet's health for that level (a run's sturdier walls are in the invasion tab).</summary>
        private int HealthAt(int level) => Data != null ? Data.LevelStats(level).maxHealth : 0;

        /// <summary>Attack damage against nearby raiders (DefensiveBuilding) and the settlement's defence score (HappinessManager), at the current level.</summary>
        public int Defense => Data != null ? Data.LevelStats(Level).defense : 0;

        /// <summary>How far this building serves, at the level it stands at -- see BuildingLevelStats.serviceRadius. Zero for everything that serves nothing, and while it is being built or upgraded.</summary>
        public int ServiceRadius => Data != null && IsOperational ? Data.LevelStats(Level).serviceRadius : 0;

        /// <summary>What this building adds to the settlement's mood, at the level it stands at. Zero for everything that is not entertainment, and while it is being built or upgraded.</summary>
        public int Happiness => Data != null && IsOperational ? Data.LevelStats(Level).happiness : 0;

        /// <summary>How far this building's workers may roam for a tree or a boulder at the level it currently stands at. Zero for anything that does not gather.</summary>
        public int HarvestRadius => Data != null ? Data.LevelStats(Level).harvestRadius : 0;

        /// <summary>How many people this building houses at the level it currently stands at -- handed to CitizenManager as room, not as people.</summary>
        public int HousingCapacity => Data != null ? Data.LevelStats(Level).housingCapacity : 0;

        /// <summary>
        /// 0 (new) to 1 (fully dilapidated). Accrues one step per GameCalendar day (see
        /// HandleDayPassed) for every building except roads/bridges (not really "buildings") and
        /// the Town Hall (its destruction is a defeat condition on its own -- decay auto-removing
        /// it here would be a jarring, half-implemented "game over" with no actual game-over
        /// screen behind it yet). Above DecayPenaltyThreshold, ProductionBuilding's output drops;
        /// at 1 the building is destroyed outright (see HandleFullyDecayed) and must be rebuilt.
        /// </summary>
        public float Decay { get; private set; }

        private GameObject _decayWarningMarker;
        private BuildingHealthBar _healthBar;
        private BuildingLevelAppearance _levelAppearance;
        private FenceAppearance _fenceAppearance;
        private GameObject _levelMarker;

        // Self-registering count-by-name registry (same pattern as ResourceNode.All) so
        // BuildingPlacer can answer "does at least one X exist yet" for the requiredBuilding
        // check without a FindObjectsByType scan on every placement/ghost update.
        private static readonly Dictionary<string, int> _countByName = new Dictionary<string, int>();

        public static bool HasAny(string buildingName) => CountOf(buildingName) > 0;

        /// <summary>The Town Hall standing (a run's castle), or null -- where heroes are bought and come back to.</summary>
        public static BuildingInstance TownHall { get; private set; }

        private static readonly List<BuildingInstance> _houses = new List<BuildingInstance>();

        /// <summary>Every standing house -- whatever holds people, the Town Hall aside (Citizens.HousePeople's houses).</summary>
        public static IReadOnlyList<BuildingInstance> Houses => _houses;

        private static readonly List<BuildingInstance> _all = new List<BuildingInstance>();
        /// <summary>Every building standing (enabled), the player's and the others' -- for the boosters' streams (Shop/BoosterAuras), no scene search.</summary>
        public static IReadOnlyList<BuildingInstance> All => _all;

        private void OnEnable()
        {
            if (!_all.Contains(this)) _all.Add(this);
        }

        private void OnDisable() => _all.Remove(this);

        /// <summary>A building whose people come from it (the user, 2026-10-25: the houses, not the Town Hall).</summary>
        public static bool IsHouse(BuildingData data) =>
            data != null && data.buildingName != BuildingIds.TownHall
                         && (data.LevelStats(1).housingCapacity > 0 || data.LevelStats(MaxLevel).housingCapacity > 0);

        public static int CountOf(string buildingName)
        {
            return !string.IsNullOrEmpty(buildingName) && _countByName.TryGetValue(buildingName, out var count) ? count : 0;
        }

        /// <summary>Fired for every building lost to combat damage (see TryDamage), including the Town Hall -- CityBuilder.Core.GameOverManager listens for that specific case to trigger defeat. Not fired for decay destruction (HandleFullyDecayed), which the Town Hall is exempt from anyway.</summary>
        public static event Action<BuildingInstance> OnDestroyedInCombat;

        public void Initialize(BuildingData data, Vector2Int originCell, int rotationSteps = 0)
        {
            Data = data;
            OriginCell = originCell;
            _levelAppearance = GetComponent<BuildingLevelAppearance>();
            _fenceAppearance = GetComponent<FenceAppearance>();
            RotationSteps = ((rotationSteps % 4) + 4) % 4;
            CurrentHealth = HealthAt(Level);
            Decay = 0f;

            // The single hook point for every building instantiation (fresh placement AND
            // save/load), so permanent fog reveal always matches the buildings actually present
            // without needing any separate persistence of its own.
            if (data != null)
            {
                // The ROTATED footprint, or a building placed sideways reveals the fog around a
                // point off to one side of itself -- invisible on a square footprint, half a
                // building out on a 4x2 one.
                var footprint = RotatedFootprint();
                var centerCell = originCell + new Vector2Int(footprint.x / 2, footprint.y / 2);
                FogOfWarManager.Instance?.RevealPermanent(centerCell, RevealRadius());
                // the archipelago's start island in view whole -- on a load too (the return from a
                // dungeon showed it fogged, 2026-11-02): the Town Hall's island, whenever it stands
                if (data.buildingName == BuildingIds.TownHall) Maps.MeshMapApplier.Instance?.RevealStartIsland(centerCell);
                // a stone footing where the plot falls away below it (a sloping shore)
                BuildingFooting.Add(this);
                if (WallWalk.Concerns(data.buildingName)) WallWalk.MarkDirty();

                SetupNavMeshObstacle(data);
                // The mirror image of the obstacle above: a Bridge doesn't carve the NavMesh, it
                // ADDS to it, which is the only way water ever becomes crossable (see
                // MeshMapApplier.RegisterWalkableSurface).
                if (data.providesWalkableSurface) MeshMapApplier.Instance?.RegisterWalkableSurface(this);
                if (data.connectsToFences) RegisterFenceCells();
                if (data.isGate && !GatesStanding.Contains(this)) GatesStanding.Add(this);
                if (data.isMoat) Moat.Add(this);
                if (data.isCrossing) Moat.Span(this, true);
                // A mine stands on its vein, which gives way to it (and comes back when it goes).
                if (OreDeposit.KindForBuilding(data.buildingName).HasValue) OreDeposit.At(originCell)?.Attach(this);
                StoreLedger.Register(this);
                ChangeStoredCapacity(Data.LevelStats(Level).storageCapacity);
                ChangeHousingCapacity(Data.LevelStats(Level).housingCapacity);
                ChangeCount(data.buildingName, 1);
                if (IsHouse(data) && !_houses.Contains(this)) _houses.Add(this);
                if (data.buildingName == BuildingIds.TownHall) TownHall = this;

                // Level 1's model is the one already active in the prefab, so this changes nothing
                // on a fresh placement -- it is here for the click box, which Apply sizes to
                // whatever model is on screen, and for the load path, where SetLevel follows.
                _levelAppearance?.Apply(Level);
                _fenceAppearance?.SetLevel(Level);
                UpdateLevelMarker();
                // the plot's lawn in the map's season, every level's model at once
                SeasonStyle.DressBuilding(gameObject);
            }
        }

        /// <summary>
        /// The bot kingdom's building (Bot.BotKingdom, the user 2026-11-03), standing whole at `level`:
        /// it walls, shoots, spans and slows like the town's own -- fence joins, walk walls, gates,
        /// moat, crossings, NavMesh -- and touches none of the town's sums: no count, storage,
        /// housing, house list, Town Hall, fog reveal, nor workers (its ProductionBuilding goes).
        /// </summary>
        public void InitializeAsBot(BuildingData data, Vector2Int originCell, int rotationSteps, int level)
        {
            IsBot = true;
            // the bot's town is not drawn under the fog (the user, 2026-11-10)
            if (data != null) Maps.FogCulling.Cull(gameObject, Mathf.Max(data.footprintSize.x, data.footprintSize.y) / 2 + 1);
            Data = data;
            OriginCell = originCell;
            _levelAppearance = GetComponent<BuildingLevelAppearance>();
            _fenceAppearance = GetComponent<FenceAppearance>();
            RotationSteps = ((rotationSteps % 4) + 4) % 4;
            Level = Mathf.Clamp(level, 1, MaxLevel);
            CurrentHealth = HealthAt(Level);
            Decay = 0f;
            var production = GetComponent<ProductionBuilding>();
            if (production != null)
            {
                production.enabled = false;
                Destroy(production);
            }
            if (data == null) return;
            if (WallWalk.Concerns(data.buildingName)) WallWalk.MarkDirty();
            SetupNavMeshObstacle(data);
            if (data.providesWalkableSurface) MeshMapApplier.Instance?.RegisterWalkableSurface(this);
            if (data.connectsToFences) RegisterFenceCells();
            if (data.isGate && !GatesStanding.Contains(this)) GatesStanding.Add(this);
            if (data.isMoat) Moat.Add(this);
            if (data.isCrossing) Moat.Span(this, true);
            _levelAppearance?.Apply(Level);
            _fenceAppearance?.SetLevel(Level);
        }

        /// <summary>
        /// Every cell this building covers joins the fence line, so a two-cell gate connects on
        /// both of its tiles rather than only where its origin happens to sit. Registering the
        /// segment's own FenceAppearance (null for anything that just connects) is what lets
        /// FenceNetwork re-shape it when a neighbour appears or is destroyed.
        /// </summary>
        private void RegisterFenceCells()
        {
            var network = FenceNetwork.Instance;
            if (network == null) return;

            var appearance = GetComponent<FenceAppearance>();
            foreach (var cell in OccupiedCells()) network.Register(cell, appearance);
            var arms = GetComponent<GateArms>();
            if (arms != null)
            {
                network.RegisterArms(arms.EndCell(0), arms);
                network.RegisterArms(arms.EndCell(1), arms);
            }
        }

        /// <summary>The cells this building sits on (rotated as placed).</summary>
        public IEnumerable<Vector2Int> Cells() => OccupiedCells();

        /// <summary>The cells this building sits on, with the footprint turned to match its placement rotation -- the same swap BuildingPlacer applies before it reserves them.</summary>
        private IEnumerable<Vector2Int> OccupiedCells()
        {
            var footprint = Data.footprintSize;
            if (RotationSteps % 2 != 0) footprint = new Vector2Int(footprint.y, footprint.x);

            for (var x = 0; x < footprint.x; x++)
            {
                for (var z = 0; z < footprint.y; z++)
                {
                    yield return OriginCell + new Vector2Int(x, z);
                }
            }
        }

        private void Start()
        {
            if (GameCalendar.Instance != null) GameCalendar.Instance.OnDayPassed += HandleDayPassed;
        }

        private void OnDestroy()
        {
            if (GameCalendar.Instance != null) GameCalendar.Instance.OnDayPassed -= HandleDayPassed;
            if (Data != null)
            {
                // First, before anything that reaches into other objects: when a scene unloads
                // those may already be gone, and an exception further down used to leave this
                // building counted -- the next game then believed its Town Hall already stood.
                if (!IsBot) ChangeCount(Data.buildingName, -1);
                if (WallWalk.Concerns(Data.buildingName)) WallWalk.MarkDirty();
                _houses.Remove(this);
                if (TownHall == this) TownHall = null;
                if (Data.isGate) GatesStanding.Remove(this);
                if (OreDeposit.KindForBuilding(Data.buildingName).HasValue) OreDeposit.At(OriginCell)?.Detach(this);
                if (Data.providesWalkableSurface || Data.isGate || Data.isMoat) MeshMapApplier.Instance?.UnregisterWalkableSurface(this);
                if (Data.isMoat) Moat.Remove(this);
                if (Data.isCrossing) Moat.Span(this, false);
                if (!_storageHeld && !IsBot) ChangeStoredCapacity(-Data.LevelStats(Level).storageCapacity);
                if (!IsBot) StoreLedger.Unregister(this);
                if (!IsBot) ChangeHousingCapacity(-Data.LevelStats(Level).housingCapacity);
                if (Data.connectsToFences && FenceNetwork.Instance != null)
                {
                    // Leaves a real gap: the segments either side re-shape into dead ends, which is
                    // the whole point of a fence an enemy can break through.
                    foreach (var cell in OccupiedCells()) FenceNetwork.Instance.Unregister(cell);
                }
            }
        }

        /// <summary>
        /// Hands this building's storage room to the settlement, or takes it back. Paired with the
        /// registration in Initialize and the release in OnDestroy so the ceiling always matches the
        /// storehouses actually standing -- burning down a granary really does spill the surplus.
        /// </summary>
        private void ChangeStoredCapacity(int delta)
        {
            // a sandbox store's caps go by its level and whether it stands done (StoreLedger), whatever the old column says
            if (!IsBot) StoreLedger.MarkCapacityDirty();
            // the bot kingdom's stores are not the town's (a bot building rising again under scaffolding)
            if (delta == 0 || IsBot || Data == null || Data.storageGroup == ResourceStorageGroup.None) return;
            ResourceManager.Instance?.AddCapacity(Data.storageGroup, delta);
        }

        /// <summary>
        /// Hands this building's housing to the settlement, or takes it back -- the exact mirror of
        /// ChangeStoredCapacity above, paired the same way with Initialize, OnDestroy, SetLevel and
        /// TryUpgrade. Room only: whether anyone comes to live in it is MigrationManager's business,
        /// and losing the house does not evict the people already counted.
        /// </summary>
        private void ChangeHousingCapacity(int delta)
        {
            if (delta == 0) return;
            CitizenManager.Instance?.ChangeCapacity(delta);
        }

        private static void ChangeCount(string buildingName, int delta)
        {
            _countByName.TryGetValue(buildingName, out var count);
            _countByName[buildingName] = Mathf.Max(0, count + delta);
        }

        /// <summary>Also read by HappinessManager to decide which instances count toward the settlement's decay-based happiness score -- roads/Town Hall never decay, so including them would just dilute the average with artificial zeros.</summary>
        public bool DecaysOverTime => Data != null && !Data.IsGroundWork && Data.buildingName != BuildingIds.TownHall;

        /// <summary>Whether buildings age at all: not since 2026-10-25 (the user: no decay in the sandbox either; mending is for damage).</summary>
        public static readonly bool DecayEnabled = false;

        private void HandleDayPassed()
        {
            if (!DecayEnabled || !DecaysOverTime || Invasion.InvasionRules.Active) return;

            Decay = ComputeNextDecay(Decay, Level);
            UpdateDecayWarningMarker();

            if (Decay >= 1f) HandleFullyDecayed();
        }

        /// <summary>Pure formula extracted from HandleDayPassed so it's covered by an EditMode test without needing a live scene/GameCalendar.</summary>
        public static float ComputeNextDecay(float currentDecay, int level)
        {
            return Mathf.Clamp01(currentDecay + BalanceConfig.Instance.DecayPerDayAtLevel1 / Mathf.Max(1, level));
        }

        /// <summary>Grid occupancy, NavMesh obstacle carving, and worker release (via ProductionBuilding.OnDestroy -> CitizenVisualsManager) are all cleaned up automatically by destroying the GameObject -- nothing here needs to touch those systems directly.</summary>
        private void HandleFullyDecayed()
        {
            EventLogManager.Instance?.Post(GameEvent.About(this, Localization.Format("#log_destroyed_decay", Data.LocalizedName), EventSeverity.Warning, EventGlyph.Ruin));
            Collapse();   // every building that goes, goes down (the user, 2026-11-06)
            FreeCellsAndDestroy();
        }

        /// <summary>
        /// Damage from combat (see CityBuilder.Combat.OrcUnit) -- unlike decay, this applies to
        /// every building including the Town Hall, since its loss is the game's defeat condition
        /// (see CityBuilder.Core.GameOverManager, which listens for OnDestroyedInCombat).
        /// </summary>
        private float _shieldedUntil = -1f;

        /// <summary>Takes no damage for now (the Captain's Спасение over the castle).</summary>
        public bool IsShielded => Time.time < _shieldedUntil;

        public float ShieldLeft => Mathf.Max(0f, _shieldedUntil - Time.time);

        public void Shield(float seconds) => _shieldedUntil = Mathf.Max(_shieldedUntil, Time.time + Mathf.Max(0f, seconds));

        private int _stoneLevel = -1;
        private bool _stone;

        /// <summary>Built of stone, not wood (its blows sound so: Combat.CombatSound): what it cost to raise to its
        /// level, build and upgrades, holds at least as much stone as wood. Worked out once per level.</summary>
        public bool IsStoneBuilt
        {
            get
            {
                if (_stoneLevel == Level) return _stone;
                _stoneLevel = Level;
                var stone = 0;
                var wood = 0;
                if (Data != null)
                {
                    Count(Data.cost, ref stone, ref wood);
                    for (var l = 2; l <= Level; l++) Count(Data.UpgradeCostTo(l), ref stone, ref wood);
                }
                _stone = stone > 0 && stone >= wood;
                return _stone;
            }
        }

        private static void Count(List<Resources.ResourceAmount> cost, ref int stone, ref int wood)
        {
            if (cost == null) return;
            foreach (var c in cost)
            {
                if (c == null) continue;
                if (c.type == Resources.ResourceType.Stone) stone += c.amount;
                else if (c.type == Resources.ResourceType.Wood) wood += c.amount;
            }
        }

        // the last «under attack» notice, real seconds (one for the whole town: attack_notice_sec)
        private static float _lastAttackNotice = -999f;

        /// <summary>
        /// An enemy (an orc, a bot soldier, a predator, an orc ship's shot) hits this building of the player's: in the
        /// sandbox a notice «Враги атакуют: <здание>» that takes the camera there, at most once per attack_notice_sec
        /// for the whole town (the user, 2026-12-09: «вообще не вижу уведомлений об атаках на остров»). The landing
        /// notice alone came only for a landing on an island the player had built on.
        /// </summary>
        public void ReportAttacked()
        {
            if (IsBot || Data == null || CurrentHealth <= 0 || !StoreLedger.Sandbox) return;
            var now = Time.unscaledTime;
            var wait = BalanceConfig.Instance != null ? BalanceConfig.Instance.AttackNoticeSeconds : 30f;
            if (now - _lastAttackNotice < wait) return;
            _lastAttackNotice = now;
            EventLogManager.Instance?.Post(GameEvent.About(this, Localization.Format("#log_under_attack", Data.LocalizedName), EventSeverity.Danger, EventGlyph.Swords));
        }

        /// <summary>Game time (Time.time) before which it cannot catch fire (FireRules.Burns): a restored ruin's grace.</summary>
        public float NoFireUntil { get; set; }

        public void TryDamage(int amount)
        {
            if (amount <= 0 || CurrentHealth <= 0) return;
            // the King's Blessing: nothing of the player's takes damage while it lasts; the Captain's Спасение: this one
            if (!IsBot && (Combat.HeroBlessing.Active || IsShielded)) return;
            // Стойкость: the player's buildings take less of a blow (the user, 2026-11-12)
            if (!IsBot) amount = Mathf.Max(1, Mathf.RoundToInt(amount * Shop.Boosters.BuildingDamageFactor));

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            ShowHealthBar();
            if (CurrentHealth > 0) return;

            // (the bot kingdom's losses are not the town's news)
            if (!IsBot) EventLogManager.Instance?.Post(GameEvent.About(this, Localization.Format("#log_destroyed_combat", Data.LocalizedName), EventSeverity.Danger, EventGlyph.Ruin));
            OnDestroyedInCombat?.Invoke(this);
            // a sandbox store burns with what lay in it; its ruin keeps half for the restore (the user, 2026-11-17)
            var kept = IsBot ? null : StoreLedger.OnStoreLost(this);
            Collapse();
            // the sandbox keeps a burnt shell where it stood (BuildingRuin; the user, 2026-11-05)
            if (BuildingRuin.LeavesRuin(this))
            {
                var held = new List<Vector2Int>();
                foreach (var cell in OccupiedCells())
                {
                    if (!SharesCellWithAnother(cell)) held.Add(cell);
                }
                if (Data.isRoad && RoadNetwork.Instance != null)
                {
                    foreach (var cell in held) RoadNetwork.Instance.UnregisterRoad(cell);
                }
                FreeCellsAndDestroy();
                var ruin = BuildingRuin.LeaveOf(this, held);
                if (ruin != null) ruin.IsBot = IsBot;
                if (ruin != null && kept != null) ruin.HeldStock = kept;
                return;
            }
            FreeCellsAndDestroy();
        }

        /// <summary>Falling down (BuildFinishEffect.PlayCollapse; the user, 2026-11-06): it just turned into its ruin before.</summary>
        private void Collapse()
        {
            // a road or a fence piece is not a building to fall: nothing to see but dust on the ground
            if (Data == null || Data.isRoad) return;
            var grid = GridManager.Instance;
            var cell = grid != null ? grid.CellSize : 1f;
            var footprint = RotatedFootprint();
            var top = transform.position.y + 1f;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
                if (r != null && r.enabled) top = Mathf.Max(top, r.bounds.max.y);
            BuildFinishEffect.PlayCollapse(transform, new Vector2(footprint.x, footprint.y) * cell, top - transform.position.y);
        }

        /// <summary>Created on first damage rather than up front -- most buildings are never attacked at all, and this way they carry no extra objects or per-frame work for a bar nobody will see.</summary>
        private void ShowHealthBar()
        {
            if (Data == null || MaxHealth <= 0 || HideHealthBar) return;

            if (_healthBar == null) _healthBar = BuildingHealthBar.CreateFor(transform, HealthBarHeight);
            _healthBar.Report(CurrentHealth / (float)MaxHealth);
        }

        /// <summary>Keeps the health bar up while the building is selected (BuildingFocus), and lets it go after.</summary>
        public void PinHealthBar(bool pinned)
        {
            if (Data == null || MaxHealth <= 0) return;
            if (_healthBar == null)
            {
                if (!pinned) return;
                _healthBar = BuildingHealthBar.CreateFor(transform, HealthBarHeight);
            }
            _healthBar.Pin(pinned, CurrentHealth / (float)MaxHealth);
        }

        private void FreeCellsAndDestroy()
        {
            var grid = GridManager.Instance;
            if (grid != null)
            {
                // A gate and the road under it share their cells: whichever goes first leaves the
                // cell taken by the other.
                foreach (var cell in OccupiedCells())
                {
                    if (SharesCellWithAnother(cell)) continue;
                    grid.SetAreaOccupied(cell, Vector2Int.one, false);
                }
            }
            Destroy(gameObject);
        }

        private bool SharesCellWithAnother(Vector2Int cell)
        {
            if (Data == null) return false;
            // a crossing over a moat leaves the moat; a moat under a crossing leaves the crossing
            if (Data.isCrossing) return Moat.Has(cell);
            if (Data.isMoat) return Moat.IsSpanned(cell);
            if (Data.isGate) return RoadNetwork.Instance != null && RoadNetwork.Instance.IsRoad(cell);
            // a mine goes, its vein stays
            if (OreDeposit.KindForBuilding(Data.buildingName).HasValue && OreDeposit.At(cell) != null) return true;
            return Data.isRoad && GateStandsOn(cell);
        }

        /// <summary>Whether a gate stands on this cell -- a road under one is not free for another.</summary>
        public static bool GateStandsOn(Vector2Int cell)
        {
            foreach (var gate in GatesStanding)
            {
                if (gate == null) continue;
                foreach (var gateCell in gate.OccupiedCells())
                {
                    if (gateCell == cell) return true;
                }
            }
            return false;
        }

        /// <summary>The gates standing -- few enough to look through when a road is knocked out from under one.</summary>
        internal static readonly List<BuildingInstance> GatesStanding = new List<BuildingInstance>();

        /// <summary>
        /// This building's footprint as it actually lies on the grid, with X and Z swapped when it
        /// was placed on its side. Anything that asks the grid where this building IS -- its cells,
        /// its centre, the point a worker walks to -- has to use this and not Data.footprintSize:
        /// the two are the same number only for a square building, and a 4x2 turned 90 degrees ends
        /// up a whole building away from where the unrotated one says it is.
        /// </summary>
        public Vector2Int RotatedFootprint()
        {
            var footprint = Data.footprintSize;
            return RotationSteps % 2 == 0 ? footprint : new Vector2Int(footprint.y, footprint.x);
        }

        /// <summary>
        /// Mending what the orcs (or a fire) broke, in both modes (the user, 2026-10-25: as in a run;
        /// nothing decays any more): null while the building is whole. Priced by RepairCostOf.
        /// </summary>
        public List<ResourceAmount> GetRepairCost() =>
            Data == null || CurrentHealth >= MaxHealth ? null
                : RepairCostOf(Data, Level, 1f - CurrentHealth / (float)Mathf.Max(1, MaxHealth));

        /// <summary>
        /// What mending costs (the user, 2026-10-25): what the building is worth at `level` -- its
        /// price and every upgrade to that level, as the mode prices them (BuildingPlacer.CostOf,
        /// UpgradePriceOf), every material but money -- times repair_cost_fraction (a repair from
        /// nothing: the sandbox tab's, a run's own) times `missing`, the share of its health it has
        /// lost. Rounded up, so a scratch costs 1. In a run that is wood and stone, never gold.
        /// </summary>
        public static List<ResourceAmount> RepairCostOf(BuildingData data, int level, float missing)
        {
            var cost = new List<ResourceAmount>(2);
            if (data == null || missing <= 0f) return cost;
            void Add(List<ResourceAmount> amounts)
            {
                if (amounts == null) return;
                foreach (var amount in amounts)
                {
                    if (amount.amount <= 0 || amount.type == ResourceType.Coins) continue;
                    var known = cost.Find(c => c.type == amount.type);
                    if (known != null) known.amount += amount.amount;
                    else cost.Add(new ResourceAmount { type = amount.type, amount = amount.amount });
                }
            }
            Add(BuildingPlacer.CostOf(data));
            // a run's castle is given for nothing, so its own price would make mending it free: it is
            // worth the sheet's inv_castle_worth_* instead (the user, 2026-12-09)
            if (Invasion.InvasionRules.Active && data.buildingName == BuildingIds.TownHall)
            {
                var config = BalanceConfig.Instance;
                Add(new List<ResourceAmount>
                {
                    new ResourceAmount { type = ResourceType.Wood, amount = config.InvasionCastleWorthWood },
                    new ResourceAmount { type = ResourceType.Stone, amount = config.InvasionCastleWorthStone },
                });
            }
            for (var l = 2; l <= level; l++) Add(UpgradePriceOf(data.UpgradeCostTo(l)));
            var share = BalanceConfig.Instance.RepairCostFraction * Mathf.Clamp01(missing);
            foreach (var amount in cost) amount.amount = Mathf.Max(1, Mathf.CeilToInt(amount.amount * share));
            return cost;
        }

        /// <summary>Ремонт (the booster): mended to full for nothing -- the player's standing, damaged buildings only.</summary>
        public void RepairFree()
        {
            if (IsBot || Data == null || CurrentHealth <= 0 || CurrentHealth >= MaxHealth || (Site != null && !Site.IsUpgrade)) return;
            Decay = 0f;
            UpdateDecayWarningMarker();
            CurrentHealth = MaxHealth;
            if (_healthBar != null) _healthBar.Report(1f);
        }

        /// <summary>
        /// A builder's free mending (Buildings.Builders; the user, 2026-12-09): `amount` health back, never past full.
        /// True when that made it whole -- the piggy bank counts it as a repair, like the button's.
        /// </summary>
        public bool MendBy(int amount)
        {
            if (IsBot || Data == null || amount <= 0 || CurrentHealth <= 0 || CurrentHealth >= MaxHealth || (Site != null && !Site.IsUpgrade)) return false;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            ShowHealthBar();
            if (CurrentHealth < MaxHealth) return false;
            Core.PiggyTasks.Report(Core.PiggyTasks.Repair);
            return true;
        }

        public bool TryRepair()
        {
            var cost = GetRepairCost();
            if (cost == null || ResourceManager.Instance == null || !ResourceManager.Instance.TrySpend(cost)) return false;

            Decay = 0f;
            UpdateDecayWarningMarker();
            CurrentHealth = MaxHealth;
            if (_healthBar != null) _healthBar.Report(1f);
            if (!IsBot) Core.PiggyTasks.Report(Core.PiggyTasks.Repair);
            return true;
        }

        /// <summary>
        /// Everything the Town Hall is not. Demolishing it would end the game (its loss is the
        /// defeat condition), so the card simply does not offer the button.
        /// </summary>
        public bool CanDemolish => Data != null && Data.buildingName != BuildingIds.TownHall
                                   // a run's houses are where its people come from, and none are ever built again
                                   && !(Invasion.InvasionRules.Active && Data.buildingName == Invasion.InvasionRules.House);

        /// <summary>
        /// What comes back: a share of everything ever sunk into this building -- its build cost
        /// plus every upgrade actually paid for. Counting the upgrades matters, or demolishing a
        /// level-3 workshop would refund the price of a level-1 one and quietly burn the rest.
        /// </summary>
        public List<ResourceAmount> GetDemolishRefund()
        {
            if (Data == null) return null;

            var totals = new Dictionary<ResourceType, int>();
            AccumulateCost(totals, Data.cost);
            for (var level = 2; level <= Level; level++) AccumulateCost(totals, Data.UpgradeCostTo(level));

            var fraction = BalanceConfig.Instance.DemolishRefundFraction;
            var refund = new List<ResourceAmount>();
            foreach (var pair in totals)
            {
                var amount = Mathf.FloorToInt(pair.Value * fraction);
                if (amount > 0) refund.Add(new ResourceAmount { type = pair.Key, amount = amount });
            }
            return refund;
        }

        private static void AccumulateCost(Dictionary<ResourceType, int> totals, List<ResourceAmount> cost)
        {
            if (cost == null) return;
            foreach (var amount in cost)
            {
                totals.TryGetValue(amount.type, out var running);
                totals[amount.type] = running + amount.amount;
            }
        }

        /// <summary>
        /// Takes the building down on purpose, which until now the game had no way to do at all --
        /// a misplaced building was permanent, and so was a fence drawn crooked.
        ///
        /// Workers, storage room, housing, fence shape and the NavMesh obstacle all unwind through
        /// OnDestroy exactly as they do when orcs burn the place down; the road registry is the one
        /// thing that does not, because roads have never been removed before.
        /// </summary>
        public void Demolish()
        {
            if (!CanDemolish) return;
            // a sandbox store's goods move into the other stores where they fit; the rest is lost (the user,
            // 2026-11-17) -- before the refund, so the refund lands only where there is room without this store
            if (!IsBot) StoreLedger.OnStoreDemolished(this);

            var refund = GetDemolishRefund();
            if (refund != null && ResourceManager.Instance != null)
            {
                // Add, not AddProduced: giving materials back is not production, and counting it
                // as such would let a player inflate the score raids are sized against by building
                // and demolishing the same hut all day.
                foreach (var amount in refund) ResourceManager.Instance.Add(amount.type, amount.amount);
            }

            if (Data.isRoad && RoadNetwork.Instance != null)
            {
                foreach (var cell in OccupiedCells()) RoadNetwork.Instance.UnregisterRoad(cell);
            }

            EventLogManager.Instance?.Log(Localization.Format("#log_demolished", Data.LocalizedName));
            Collapse();
            FreeCellsAndDestroy();
        }

        /// <summary>Small floating marker above the building while its decay is in the production-penalty band (see DecayPenaltyThreshold) -- a HUD-less, at-a-glance "this needs attention" cue without having to open every building's info panel.</summary>
        private void UpdateDecayWarningMarker()
        {
            var shouldShow = Decay > DecayPenaltyThreshold && Decay < 1f;

            if (shouldShow && _decayWarningMarker == null)
            {
                _decayWarningMarker = CreateDecayWarningMarker();
            }
            if (_decayWarningMarker != null) _decayWarningMarker.SetActive(shouldShow);
        }

        private GameObject CreateDecayWarningMarker()
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "DecayWarningMarker";
            marker.AddComponent<WorldIndicator>();
            DisownCollider(marker);
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = new Vector3(0f, DecayMarkerHeight, 0f);
            marker.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            marker.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            marker.GetComponent<Renderer>().sharedMaterial = new Material(RuntimeShaders.Lit)
            {
                color = new Color(0.95f, 0.4f, 0.1f)
            };
            return marker;
        }

        /// <summary>
        /// A small disc over an upgraded building that has no model of its own for its level --
        /// silver below the top level, gold at it, nothing at all at level 1.
        ///
        /// Since 2026-10-15 every roster building has a model for each of its five levels, and the
        /// model IS the feedback, so the disc stays off over them. It remains for the few that do
        /// not (the water buildings, the fence), where an upgrade would otherwise read as resources
        /// vanishing -- the number on the card changes and the town looks exactly as it did.
        ///
        /// One renderer per upgraded building, on a material shared by every building at that
        /// level, and nothing of it runs per frame.
        /// </summary>
        private void UpdateLevelMarker()
        {
            // Roads are laid by the dozen; a disc floating over every tile of a road network would
            // bury the town it is supposed to describe.
            var shouldShow = Level > 1 && Data != null && !Data.IsGroundWork
                             && (_levelAppearance == null || !_levelAppearance.HasOwnModel(Level))
                             && (_fenceAppearance == null || !_fenceAppearance.HasOwnModel(Level));

            if (shouldShow && _levelMarker == null) _levelMarker = CreateLevelMarker();
            if (_levelMarker == null) return;

            _levelMarker.SetActive(shouldShow);
            if (!shouldShow) return;

            var isTopLevel = Level >= MaxLevel;
            var radius = isTopLevel ? TopLevelMarkerRadius : LevelMarkerRadius;

            // A cylinder primitive is 1 unit across and 2 tall, so this is a disc of `radius`,
            // roughly a hand's width thick.
            _levelMarker.transform.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);
            _levelMarker.transform.localPosition = new Vector3(0f, RoofHeight() + LevelMarkerClearance, 0f);
            _levelMarker.GetComponent<Renderer>().sharedMaterial = LevelMarkerMaterial(isTopLevel);
        }

        /// <summary>
        /// How tall this building stands, taken from the click box -- which is measured from the
        /// model at project setup and re-measured on every upgrade (see
        /// BuildingLevelAppearance.Apply), so it is the one number that already tracks the model on
        /// screen. Falls back to the fixed height the decay marker uses if a building somehow has
        /// no collider at all.
        /// </summary>
        private float RoofHeight()
        {
            var box = GetComponent<BoxCollider>();
            return box != null && box.size.y > 0.01f ? box.size.y : DecayMarkerHeight;
        }

        private static Material LevelMarkerMaterial(bool isTopLevel)
        {
            if (isTopLevel)
            {
                if (_topLevelMarkerMaterial == null) _topLevelMarkerMaterial = new Material(RuntimeShaders.Lit) { color = TopLevelColor };
                return _topLevelMarkerMaterial;
            }

            if (_levelTwoMarkerMaterial == null) _levelTwoMarkerMaterial = new Material(RuntimeShaders.Lit) { color = LevelTwoColor };
            return _levelTwoMarkerMaterial;
        }

        /// <summary>
        /// Takes the collider off a marker built from a primitive. Both markers float over the
        /// roof, where a collider would swallow the taps meant for the building underneath.
        ///
        /// Disabled AND destroyed, in that order, because Destroy is deferred to the end of the
        /// frame: the marker would otherwise spend the frame it was born in catching the very taps
        /// it must never catch, and on the frame a building is upgraded the player's finger is
        /// already on it.
        /// </summary>
        private static void DisownCollider(GameObject marker)
        {
            var collider = marker.GetComponent<Collider>();
            if (collider == null) return;

            collider.enabled = false;
            Destroy(collider);
        }

        private GameObject CreateLevelMarker()
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "LevelMarker";
            marker.AddComponent<WorldIndicator>();
            DisownCollider(marker);
            marker.transform.SetParent(transform, false);
            return marker;
        }

        /// <summary>
        /// Carves this building's footprint out of the baked NavMesh (see
        /// MeshMapApplier.BuildNavMesh) so CitizenAgent's pathfinding routes around it instead of
        /// walking straight through -- no re-bake needed, NavMeshObstacle carving is dynamic.
        /// Roads/bridges are excluded: they're walkable ground, not an obstacle, even though they
        /// (like every other building) still occupy their cell in GridManager.
        ///
        /// Wrapped in try/catch: this runs from Initialize, which is itself called from
        /// BuildingPlacer.TryPlace *before* it fires OnBuildingPlaced -- an unhandled exception
        /// here would abort TryPlace mid-way and silently skip that event entirely, which is what
        /// grants a placed Town Hall/House's citizens. NavMesh carving is an enhancement, not
        /// something placement correctness should ever depend on.
        /// </summary>
        private void SetupNavMeshObstacle(BuildingData data)
        {
            if (data.isRoad)
            {
                // a Bridge's model carries a solid box: walkers must cross it, not bump into it
                if (data.isCrossing) foreach (var box in GetComponents<BoxCollider>()) box.isTrigger = true;
                return;
            }
            if (data.isMoat)
            {
                // water to wade, not a hole: the Moat area (dearer to path over, NavAreas), and
                // a collider that answers taps but stops nobody
                foreach (var box in GetComponents<BoxCollider>()) box.isTrigger = true;
                MeshMapApplier.Instance?.RegisterMoat(this);
                return;
            }
            if (data.isGate)
            {
                // Not carved: marked as the Gate area, which citizens walk through and orcs treat
                // as a wall (NavAreas). Its collider stops blocking bodies for the same reason --
                // clicks still find it, since a trigger answers raycasts.
                foreach (var box in GetComponents<BoxCollider>()) box.isTrigger = true;
                MeshMapApplier.Instance?.RegisterGate(this);
                // the Drawbridge is passage end to end: no walls to carve
                if (!data.isCrossing) CarveTheGateWalls(data);
                return;
            }

            try
            {
                var obstacle = GetComponent<NavMeshObstacle>();
                if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();

                var cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;
                obstacle.shape = NavMeshObstacleShape.Box;
                // Local box, unrotated -- the transform this component sits on already carries
                // the building's placement rotation, so the box rotates along with it automatically.
                obstacle.size = new Vector3(data.footprintSize.x * cellSize, 2f, data.footprintSize.y * cellSize);
                obstacle.center = new Vector3(0f, 1f, 0f);
                obstacle.carving = true;
            }
            catch (Exception e)
            {
                Debug.LogError($"BuildingInstance.SetupNavMeshObstacle failed for '{data.buildingName}' -- citizens may walk through it instead of around it. {e}");
            }
        }

        /// <summary>
        /// A gate longer than its passage (the 1x3 fortified gate) is wall on either side of the
        /// middle cell: those cells carve themselves out like any building, one small obstacle
        /// each, while the middle one is left as the Gate area.
        /// </summary>
        private void CarveTheGateWalls(BuildingData data)
        {
            var size = data.footprintSize;
            if (size.x * size.y <= 1) return;

            var cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;
            var middle = new Vector2(size.x * 0.5f - 0.5f, size.y * 0.5f - 0.5f);
            for (var x = 0; x < size.x; x++)
            {
                for (var z = 0; z < size.y; z++)
                {
                    if (x == size.x / 2 && z == size.y / 2) continue;
                    var wall = new GameObject("GateWall");
                    wall.transform.SetParent(transform, false);
                    wall.transform.localPosition = new Vector3((x - middle.x) * cellSize, 0f, (z - middle.y) * cellSize);
                    var obstacle = wall.AddComponent<NavMeshObstacle>();
                    obstacle.shape = NavMeshObstacleShape.Box;
                    obstacle.size = new Vector3(cellSize, 2f, cellSize);
                    obstacle.center = new Vector3(0f, 1f, 0f);
                    obstacle.carving = true;
                }
            }
        }

        /// <summary>
        /// How far round itself the building clears the fog for good: the sheet's fog_reveal_radius,
        /// but the lighthouse's own light by its level (the user, 2026-11-02: a medium island's
        /// worth at level 1, a large island's at the top -- lighthouse_light_cells_1..5).
        /// </summary>
        private int RevealRadius() =>
            Data != null && Data.buildingName == Ships.LighthouseAim.BuildingId && BalanceConfig.Instance != null
                ? BalanceConfig.Instance.LighthouseLightCells(Level)
                : Data != null ? Data.fogRevealRadius : 0;

        /// <summary>Clears this building's own circle of fog again (the cheat that puts the fog back).</summary>
        public void RevealOwnFog()
        {
            if (Data == null) return;
            var footprint = RotatedFootprint();
            FogOfWarManager.Instance?.RevealPermanent(OriginCell + new Vector2Int(footprint.x / 2, footprint.y / 2), RevealRadius());
        }

        /// <summary>A lighthouse raised (or loaded) at a higher level lights its wider circle.</summary>
        private void RevealAtLevel()
        {
            if (Data == null || Data.buildingName != Ships.LighthouseAim.BuildingId) return;
            var footprint = RotatedFootprint();
            FogOfWarManager.Instance?.RevealPermanent(OriginCell + new Vector2Int(footprint.x / 2, footprint.y / 2), RevealRadius());
        }

        /// <summary>Used by save/load to restore an already-valid level directly, bypassing the resource-spend check.</summary>
        public void SetLevel(int level)
        {
            // Initialize already handed over level 1's storage room, so a building restored at a
            // higher level owes the settlement the difference -- otherwise a loaded save would
            // quietly hold less than the same town did before it was saved.
            var before = Data != null ? Data.LevelStats(Level).storageCapacity : 0;
            var housedBefore = Data != null ? Data.LevelStats(Level).housingCapacity : 0;
            Level = Mathf.Clamp(level, 1, MaxLevel);
            if (Data != null)
            {
                ChangeStoredCapacity(Data.LevelStats(Level).storageCapacity - before);
                ChangeHousingCapacity(Data.LevelStats(Level).housingCapacity - housedBefore);
            }

            // A loaded building has to look its level straight away -- nothing else will tell it to,
            // since it was never upgraded during this session.
            RevealAtLevel();
            _levelAppearance?.Apply(Level);
            _fenceAppearance?.SetLevel(Level);
            UpdateLevelMarker();
            if (Data != null && WallWalk.Concerns(Data.buildingName)) WallWalk.MarkDirty();
        }

        /// <summary>Used by save/load to restore already-valid runtime condition directly. A save's decay is left behind: nothing ages any more (DecayEnabled).</summary>
        public void SetCondition(int health, float decay)
        {
            CurrentHealth = Data != null ? Mathf.Clamp(health, 0, MaxHealth) : health;
            Decay = DecayEnabled ? Mathf.Clamp01(decay) : 0f;
            UpdateDecayWarningMarker();
        }

        /// <summary>
        /// Put up on a timer (the user, 2026-10-25: both modes, as a run had it): it does nothing
        /// until the time is up -- its storehouse room comes only then -- and a hammer counts it
        /// down. `total` is the whole time, for a building a save puts back half built.
        /// </summary>
        /// <summary>
        /// «Перенести здание» (the user, 2026-11-17): the building stands at `cell` now, turned `rotationSteps`, its
        /// centre at `centre` (the caller frees the old cells and takes the new ones). Its stone footing is laid
        /// again for the new ground and the fog opens round it as on a placement.
        /// </summary>
        public void MoveTo(Vector2Int cell, int rotationSteps, Vector3 centre)
        {
            OriginCell = cell;
            RotationSteps = ((rotationSteps % 4) + 4) % 4;
            transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, RotationSteps * 90f, 0f));
            var footing = transform.Find("Footing");
            if (footing != null) Destroy(footing.gameObject);
            if (Data == null) return;
            BuildingFooting.Add(this);
            var footprint = RotatedFootprint();
            FogOfWarManager.Instance?.RevealPermanent(cell + new Vector2Int(footprint.x / 2, footprint.y / 2), RevealRadius());
        }

        public void BuildOnTimer(float seconds, float total = 0f)
        {
            if (Data == null || seconds <= 0f || Site != null) return;
            var room = Data.LevelStats(Level).storageCapacity;
            _storageHeld = true;
            ChangeStoredCapacity(-room);
            ConstructionSite.Begin(this, seconds, upgrade: false, () =>
            {
                _storageHeld = false;
                ChangeStoredCapacity(room);
            }, total);
        }

        /// <summary>An upgrade under way again from a save: paid already, its level comes when the time is up.</summary>
        public void ResumeUpgrade(float seconds, float total)
        {
            if (Data == null || Level >= MaxLevel || Site != null) return;
            ConstructionSite.Begin(this, Mathf.Max(0.01f, seconds), upgrade: true, ApplyNextLevel, total);
        }

        /// <summary>An upgrade's price as the mode asks it: the sheet's, or a run's (wood, stone and the rest in gold).</summary>
        public static List<ResourceAmount> UpgradePriceOf(List<ResourceAmount> cost) =>
            Invasion.InvasionRules.Active ? Invasion.InvasionRules.UpgradeCost(cost) : cost;

        /// <summary>Null once already at MaxLevel.</summary>
        public List<ResourceAmount> GetUpgradeCost()
        {
            if (Data == null || Level >= MaxLevel) return null;
            return UpgradePriceOf(Data.UpgradeCostTo(Level + 1));
        }

        /// <summary>
        /// Whether the Laboratory has permitted the next level yet. True at max level as well --
        /// there is nothing left to gate there, and "is there a next level at all" is what
        /// GetUpgradeCost answers. True with no ResearchManager in the scene, so a scene assembled
        /// without one (an EditMode fixture) is not silently un-upgradeable.
        /// </summary>
        public bool NextLevelResearched
        {
            get
            {
                if (Data == null || Level >= MaxLevel) return true;
                if (Invasion.InvasionRules.Active) return true;   // a run has no Laboratory

                var research = Research.ResearchManager.Instance;
                return research == null || research.IsBuildingLevelResearched(Data.buildingName, Level + 1);
            }
        }

        public bool TryUpgrade()
        {
            // Before the cost, so a player who cannot upgrade yet is never charged for finding out.
            if (!NextLevelResearched || !IsOperational) return false;

            var cost = GetUpgradeCost();
            if (cost == null || ResourceManager.Instance == null || !ResourceManager.Instance.TrySpend(cost)) return false;

            // An upgrade takes time, and the building rests meanwhile (the user, 2026-10-22 for a
            // run, 2026-10-25 for the sandbox too); 0 seconds is at once.
            ConstructionSite.Begin(this, Data.BuildSeconds(Level + 1), upgrade: true, ApplyNextLevel);
            return true;
        }

        private void ApplyNextLevel()
        {
            if (Data == null) return;
            var before = Data.LevelStats(Level);
            var healthBefore = HealthAt(Level);
            Level++;
            // happy moments for the rate-us window (the user, 2026-11-11)
            if (!IsBot)
            {
                if (Data.buildingName == BuildingIds.TownHall) UI.RateUsDirector.Note("town_hall_level");
                else if (Data.buildingName == Research.ResearchManager.LaboratoryBuildingId) UI.RateUsDirector.Note("lab_level");
                else if (Level >= 3) UI.RateUsDirector.Note("building_l3");
            }
            var after = Data.LevelStats(Level);
            var healthAfter = HealthAt(Level);

            // Carry damage across rather than healing the building for free: a wall upgraded while
            // a raid chews on it gains the extra hit points, it doesn't forget the fight.
            CurrentHealth = Mathf.Clamp(CurrentHealth + (healthAfter - healthBefore), 1, healthAfter);
            if (_healthBar != null) _healthBar.Report(CurrentHealth / (float)healthAfter);

            // A roomier house is room, not people: the settlement can now hold more, and whether
            // anyone comes to fill it is migration's business (see MigrationManager).
            ChangeHousingCapacity(after.housingCapacity - before.housingCapacity);

            ChangeStoredCapacity(after.storageCapacity - before.storageCapacity);

            RevealAtLevel();
            _levelAppearance?.Apply(Level);
            _fenceAppearance?.SetLevel(Level);
            UpdateLevelMarker();
            if (WallWalk.Concerns(Data.buildingName)) WallWalk.MarkDirty();
            EventLogManager.Instance?.Post(GameEvent.About(this, Localization.Format("#log_upgraded", Data.LocalizedName, Level), EventSeverity.Good, EventGlyph.Upgrade));
        }
    }
}
