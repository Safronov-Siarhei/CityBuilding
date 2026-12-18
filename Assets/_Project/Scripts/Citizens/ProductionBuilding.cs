using CityBuilder.Core;
using System;
using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.Maps;
using CityBuilder.Resources;
using UnityEngine;

namespace CityBuilder.Citizens
{
    /// <summary>
    /// Attached to placed buildings that have worker slots (BuildingData.maxWorkers > 0).
    /// Ticks resource production while workers are assigned to it.
    /// </summary>
    public class ProductionBuilding : MonoBehaviour
    {
        // Above BuildingInstance.DecayPenaltyThreshold, output falls linearly from 100% down to
        // this floor at full (1.0) decay -- a decrepit building still limps along instead of
        // dropping straight to zero the moment it crosses the threshold.
        // From the balance sheet (min_decay_production_multiplier).

        private BuildingData _data;
        private BuildingInstance _buildingInstance;
        private float _timer;

        public int AssignedWorkers { get; private set; }

        /// <summary>Every workplace, in the order they were made -- the order the free people go to them (CitizenManager.RefillWantedJobs).</summary>
        public static readonly List<ProductionBuilding> All = new List<ProductionBuilding>();

        /// <summary>
        /// How many should work here. A worker lost without the player's say (killed, or laid off
        /// because the town ran short of people) leaves AssignedWorkers below it, and the next idle
        /// person steps back in (CitizenManager.RefillWantedJobs; the user, 2026-10-25: the healer's
        /// house stayed empty after its man was killed).
        ///
        /// A production or food building is staffed by itself (the user, 2026-11-02): it wants every
        /// place it has, the oldest building first, until the player takes someone off by hand --
        /// from then on it wants what the player left it (WorkersCapped), until it is filled again.
        /// Any other workplace (the Laboratory, the healer) wants what the player gave it.
        /// </summary>
        public int WantedWorkers => AutoStaffed && !WorkersCapped ? MaxWorkers
            : IsLaboratory && !_scientistsSetByHand ? Mathf.Max(1, _wanted) : _wanted;

        private int _wanted;

        /// <summary>
        /// The Laboratory is never staffed by itself, not even in the sandbox (the user, 2026-11-17: built at the
        /// start it took all five citizens as scientists and still showed «no workers» -- it has 10 places). It
        /// wants ONE scientist until the player sets the count with -/+; scientists are research slots.
        /// </summary>
        private bool IsLaboratory => Data != null && Data.buildingName == Research.ResearchManager.LaboratoryBuildingId;
        private bool _scientistsSetByHand;

        /// <summary>The player took a worker off this self-staffing building: it is no longer filled by itself.</summary>
        public bool WorkersCapped { get; private set; }

        /// <summary>Production and food buildings fill themselves (not in an Invasion run, which keeps its own rules).</summary>
        /// In the sandbox EVERY workplace does (the user, 2026-11-13: «общее автоназначение»), the
        /// player's own count first: lowered by hand it is filled only up to that, set to 0 never.
        /// In an Invasion run EVERY workplace fills itself too (the user, 2026-11-17: «если игрок ставит какое-то
        /// здание, то туда должны автоматически назначаться жители на работу»).
        public bool AutoStaffed =>
            Data != null && !IsLaboratory
            && (Invasion.InvasionMode.IsActive || Data.category == BuildingCategory.Production
                || Data.category == BuildingCategory.Food || Infirmary.Active);

        /// <summary>Wanting hands it does not have: the worker-shortage mark goes up over it (WorkerShortageMarks).</summary>
        /// A self-staffing building the player emptied by hand keeps the mark too (the user, 2026-11-13:
        /// «над зданием висит иконка нет рабочих»), though nobody is sent to it.
        public bool ShortOfWorkers => Instance != null && Instance.IsOperational && !EmptyReach
            && (AssignedWorkers < WantedWorkers || (AutoStaffed && WorkersCapped && AssignedWorkers == 0 && MaxWorkers > 0));

        private int? _island;

        /// <summary>The archipelago island it stands on (-1 off the archipelago) -- it takes workers only from there (HousePeople.IdleOn).</summary>
        public int Island => _island ??= HousePeople.IslandOf(transform.position);

        // the «no one free on this island» notice is said once per building (the user, 2026-11-12)
        private bool _toldNoneOnIsland;

        public BuildingInstance Instance => _buildingInstance != null ? _buildingInstance : (_buildingInstance = GetComponent<BuildingInstance>());

        public int Level => CurrentLevel;

        /// <summary>Fired whenever AssignedWorkers changes, so CitizenVisualsManager can keep visible workers in sync.</summary>
        public event Action OnAssignedWorkersChanged;

        // BuildingInstance.Initialize() runs a line after Instantiate() returns, which is after
        // this component's own Awake() already ran — so BuildingData isn't available yet at
        // Awake time. Resolving it lazily on first access sidesteps that ordering entirely.
        private BuildingData Data => _data != null ? _data : (_data = (_buildingInstance = GetComponent<BuildingInstance>())?.Data);

        /// <summary>Worker slots at this building's current upgrade level -- an upgraded workshop can take on more hands the moment it finishes.</summary>
        public int MaxWorkers => Data != null ? Data.LevelStats(CurrentLevel).maxWorkers : 0;

        /// <summary>
        /// The building's work is done: it has no worker places at its level, or at least one worker. The Tax House,
        /// the Diplomacy Hall and the Cemetery need their ONE worker (max_workers 1 on the sandbox sheet) or they do
        /// nothing (the user, 2026-11-18).
        /// </summary>
        public static bool Manned(BuildingInstance building)
        {
            var work = building != null ? building.GetComponent<ProductionBuilding>() : null;
            return work == null || work.MaxWorkers <= 0 || work.AssignedWorkers > 0;
        }

        private int CurrentLevel => _buildingInstance != null ? _buildingInstance.Level : 1;
        public string DisplayName => Data != null ? Data.LocalizedName : "?";

        /// <summary>The sheet/save id of the building these workers are at -- how a caller tells one workplace from another without matching on a translated name.</summary>
        public string BuildingId => Data != null ? Data.buildingName : string.Empty;

        /// <summary>Everything this building knows how to make. One entry for almost everything; the Плавильня is why this is a list.</summary>
        public IReadOnlyList<BuildingRecipe> Recipes => Data != null ? Data.recipes : EmptyRecipes;

        /// <summary>Which of them it is working on. Clamped on read so a building whose recipes changed under it (a rebuilt project, a loaded save) can never point past the end of the list.</summary>
        public int SelectedRecipeIndex
        {
            get => Recipes.Count == 0 ? 0 : Mathf.Clamp(_selectedRecipeIndex, 0, Recipes.Count - 1);
            private set => _selectedRecipeIndex = value;
        }

        public BuildingRecipe SelectedRecipe => Recipes.Count == 0 ? null : Recipes[SelectedRecipeIndex];

        /// <summary>Whether the player is offered a choice at all -- one recipe is not a decision, and a card with a single button on it is just noise.</summary>
        public bool HasRecipeChoice => Recipes.Count > 1;

        /// <summary>Seconds a production tick takes now: the selected recipe's own `seconds`, else the building's interval.</summary>
        public float IntervalSeconds
        {
            get
            {
                var recipe = SelectedRecipe;
                var own = recipe != null ? recipe.SecondsAt(CurrentLevel) : 0f;
                if (own > 0f) return own;
                if (Data == null) return 0f;
                // the level's own cycle (mines, the user 2026-11-13), else the building's single interval
                var level = Data.LevelStats(CurrentLevel).intervalSeconds;
                return level > 0f ? level : Data.productionIntervalSeconds;
            }
        }

        /// <summary>
        /// What the selected recipe makes. Wood or Stone here is what sends a worker walking out to
        /// a tree or a rock rather than staying on the plot (see CitizenVisualsManager) -- it is
        /// the one place the resource itself still steers behaviour.
        /// </summary>
        public ResourceType ProducesResource => SelectedRecipe != null ? SelectedRecipe.output : ResourceType.Wood;

        /// <summary>Whether this building produces anything at all -- the Пристань and the Водяная мельница deliberately do not.</summary>
        public bool ProducesAnything => Recipes.Count > 0;

        /// <summary>
        /// Whether this building's output is carried in by its workers instead of ticked out on a
        /// timer. True for the Sawmill and the Quarry and nothing else.
        ///
        /// For these two the walk IS the production: a worker goes to a tree or a boulder, spends
        /// harvest_seconds on it, takes a slice out of the node's own stock and carries it home
        /// (see CitizenVisualsManager). Which means a Quarry with no boulders left inside its
        /// radius really does earn nothing, rather than quietly conjuring stone off a timer while
        /// the ground around it lies bare.
        ///
        /// ProducesAnything is checked FIRST and not as a formality: a building with no recipe at
        /// all reports Wood (there is no "nothing" in ResourceType), so without this the
        /// Laboratory's scientists would set off across the map to fell trees.
        /// </summary>
        public bool GathersFromNodes
        {
            get
            {
                if (!ProducesAnything) return false;

                var resourceType = ProducesResource;
                return resourceType == ResourceType.Wood || resourceType == ResourceType.Stone;
            }
        }

        /// <summary>
        /// A gatherer standing where there is nothing left to gather -- the failure that looks
        /// exactly like success. The workers stay on the plot, the animation runs, and the only
        /// thing missing is the resource, so this is asked wherever the player is looking at the
        /// building: its card and the workforce panel.
        ///
        /// False for everything that is not a gatherer. A workshop with no input has its own
        /// (differently worded, differently fixed) complaint -- see #log_no_input.
        ///
        /// Not cached, and asked only when something is redrawn: the answer changes as the forest
        /// regrows and as boulders are worked out, and a stale "move me" is worse than none.
        /// </summary>
        public bool NothingLeftInReach
        {
            get
            {
                if (!GathersFromNodes) return false;

                var grid = GridManager.Instance;
                var instance = _buildingInstance != null ? _buildingInstance : GetComponent<BuildingInstance>();
                if (grid == null || instance == null) return false;

                var centre = grid.GetFootprintCenterWorld(instance.OriginCell, instance.RotatedFootprint());
                return !ResourceNode.AnyHarvestableWithin(centre, ProducesResource, HarvestRadius);
            }
        }

        /// <summary>How far this building's workers may roam for a node, in metres, at its current level. Zero everywhere except the Sawmill and the Quarry, and it grows with every upgrade.</summary>
        public int HarvestRadius => Data != null ? Data.LevelStats(CurrentLevel).harvestRadius : 0;

        /// <summary>Batches of the selected recipe one worker gets through per tick, at this building's current level.</summary>
        public int BatchesPerWorkerPerTick => Data != null ? Data.LevelStats(CurrentLevel).batchesPerWorkerPerTick : 0;

        /// <summary>Raised when the player switches what this building is making, so the cards showing it can catch up.</summary>
        public event Action OnRecipeChanged;

        private int _selectedRecipeIndex;
        private static readonly BuildingRecipe[] EmptyRecipes = new BuildingRecipe[0];

        /// <summary>
        /// Switches what this building makes. The part-finished tick is dropped rather than carried
        /// over: it was measured in the old recipe's batches, and paying it out in the new one's
        /// output would be a free ingot for anyone who kept toggling.
        /// </summary>
        public void SelectRecipe(int index)
        {
            if (Recipes.Count == 0 || index < 0 || index >= Recipes.Count) return;
            if (index == SelectedRecipeIndex) return;

            SelectedRecipeIndex = index;
            _timer = 0f;
            _reportedMissingInput = false;
            _reportedOverflow = false;
            OnRecipeChanged?.Invoke();
        }

        /// <summary>Used by save/load to restore the chosen recipe by its stable id -- an index would silently mean a different metal the moment the sheet's row order changed.</summary>
        public void SelectRecipeById(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return;

            for (var i = 0; i < Recipes.Count; i++)
            {
                if (Recipes[i] != null && Recipes[i].id == recipeId)
                {
                    SelectedRecipeIndex = i;
                    return;
                }
            }
        }

        private void Awake() => All.Add(this);

        private void Start()
        {
            CitizenVisualsManager.Instance?.RegisterProductionBuilding(this);
        }

        private void OnDestroy()
        {
            if (_smeltBar != null) Destroy(_smeltBar.gameObject);
            All.Remove(this);
            CitizenVisualsManager.Instance?.UnregisterProductionBuilding(this);

            // The crew goes back into the idle pool. Until this existed they did not: a farm lost
            // to orcs, fire, neglect or the demolish button took its three workers off the board
            // for good -- CitizenManager kept counting them as employed at a building that no
            // longer exists, so the settlement quietly lost three pairs of hands it could never
            // hire again. (Demolish's own comment already claimed workers unwound through
            // OnDestroy "exactly as they do when orcs burn the place down"; storage and housing
            // did, workers never had.)
            //
            // Deliberately NOT TryUnassignWorker in a loop: that raises OnAssignedWorkersChanged
            // per worker, and the listeners are UI panels reading a building that is halfway
            // through being destroyed.
            var citizens = CitizenManager.Instance;
            if (AssignedWorkers > 0 && citizens != null)
            {
                for (var i = 0; i < AssignedWorkers; i++) citizens.NotifyWorkerUnassigned();
                AssignedWorkers = 0;
            }
        }

        private void Update()
        {
            var data = Data;
            // the food rework: so much a day, one by one; a Bakery or Smokehouse makes nothing itself
            if (data != null && FoodOutput.IsFood(data.buildingName))
            {
                if (FoodOutput.IsProducer(data.buildingName)) TickFood();
                return;
            }
            // a sawmill or quarry with nothing left in reach keeps nobody (the user, 2026-12-18: it still held 2 workers --
            // the one-time report in CitizenVisualsManager could miss it); EmptyReach rescans at most every 2 s
            if (GathersFromNodes && AssignedWorkers > 0 && EmptyReach) StandDownForEmptyRadius();
            var working = data != null && AssignedWorkers > 0 && IntervalSeconds > 0f
                && (_buildingInstance == null || _buildingInstance.IsOperational);   // not while built or upgraded (ConstructionSite)
            if (!working)
            {
                _starved = _storeFull = false;
                ShowSmeltBar(false, data);
                return;
            }

            // A gatherer earns nothing here. Its wood and stone arrive on a worker's back, and
            // ticking as well would pay it twice -- and would keep paying after the last boulder
            // in reach was gone, which is exactly the thing depletion is supposed to mean.
            if (GathersFromNodes) return;

            var recipe = SelectedRecipe;
            if (recipe == null) return;
            var resources = ResourceManager.Instance;

            // Waiting, the clock stopped (the user, 2026-11-13): a mine whose store is full stands
            // instead of digging into nothing; a furnace short of ore or coal waits and goes on the
            // moment they come -- the resource-shortage mark over it meanwhile (WorkerShortageMarks).
            _storeFull = resources != null && resources.GetAmount(recipe.output) >= resources.GetCapacity(recipe.output);
            _starved = recipe.HasInputs && AffordableBatches(1, recipe.inputs, StocksFor(recipe, resources)) <= 0;
            ShowSmeltBar(true, data);
            if (_storeFull || _starved) return;

            _timer += Time.deltaTime;
            var interval = IntervalSeconds;
            if (_timer < interval) return;
            _timer -= interval;

            var wanted = AssignedWorkers * data.LevelStats(CurrentLevel).batchesPerWorkerPerTick;
            if (wanted <= 0) return;

            // A workshop runs as many batches as it has material for: a mill with three hands and
            // grain for two mills two sacks' worth this tick, not none.
            var batches = AffordableBatches(wanted, recipe.inputs, StocksFor(recipe, resources));

            if (recipe.HasInputs && !ReportMissingInput(recipe, batches <= 0)) return;

            var site = SiteMultiplier();
            var amount = Mathf.RoundToInt(batches * recipe.outputAmount * DecayProductionMultiplier() * site);
            if (amount <= 0) return;
            // a Fisher's Hut's catch beyond its own share comes out of the shoal it fishes
            if (site > 1f && data.buildingName == Ships.ShipManager.FisherHutId)
                Ships.ShipManager.Instance?.TakeFish(transform.position, amount - Mathf.RoundToInt(amount / site));

            // Nothing is smelted into a store that cannot hold it. A gatherer may waste its output
            // -- there is nothing to lose but the tick -- but a converter would be burning ore to
            // make metal that falls on the floor, which is a bug the player could never see.
            if (recipe.HasInputs && resources != null && resources.GetAmount(recipe.output) >= resources.GetCapacity(recipe.output))
            {
                ReportOverflow(data, amount);
                return;
            }

            if (resources != null)
            {
                foreach (var input in recipe.inputs)
                {
                    resources.Add(input.type, -(batches * input.amount));
                }
            }

            var stored = resources != null ? resources.AddProduced(recipe.output, amount, transform.position) : amount;
            ReportOverflow(data, amount - stored);
            // «+N» over the building after each cycle (the user, 2026-11-13)
            if (stored > 0) UI.ResourceGainPopups.Instance?.Show(transform.position + Vector3.up * PopupHeight(), stored, recipe.output);
        }

        private bool _storeFull;

        /// <summary>
        /// At work but waiting for an input it has none of (the Плавильня with no ore or coal): the
        /// resource-shortage mark goes up over it (WorkerShortageMarks; the user, 2026-11-13).
        /// </summary>
        public bool ShortOfResources => _starved && AssignedWorkers > 0 && Instance != null && Instance.IsOperational;

        /// <summary>At work but its output store is full, so it stands (a mine, a furnace).</summary>
        public bool StoreFull => _storeFull && AssignedWorkers > 0;

        private int _shoalShare;

        // ---------------------------------------------------------------- the smelt's bar (the user, 2026-11-12)

        private HarvestProgressBar _smeltBar;
        private ResourceType _smeltBarFor;
        private bool _starved;

        /// <summary>
        /// Over a converter at work (the Плавильня): a bar like a sawmill's over its tree, filling
        /// towards the next batch, with the icon of what comes out -- a new metal picked gets a new
        /// bar. Hidden while nobody works there, while it is being built, or while an input is short
        /// (the last tick could not run a batch).
        /// </summary>
        private void ShowSmeltBar(bool on, BuildingData data)
        {
            var recipe = SelectedRecipe;
            if (!on || recipe == null || data == null || IntervalSeconds <= 0f)
            {
                if (_smeltBar != null) _smeltBar.Hide();
                return;
            }
            if (_smeltBar == null || _smeltBarFor != recipe.output)
            {
                if (_smeltBar != null) Destroy(_smeltBar.gameObject);
                _smeltBar = HarvestProgressBar.CreateFor(transform, recipe.output);
                _smeltBarFor = recipe.output;
            }
            _smeltBar.Report(_timer / IntervalSeconds);
        }

        /// <summary>
        /// A food producer at work: its day's food comes in ones, evenly over the day -- five a day is
        /// a «+1» every fifth of a day (the user, 2026-11-02: whole numbers, seen arriving).
        /// </summary>
        private void TickFood()
        {
            if (!FoodOutput.Working(this)) return;
            var perDay = FoodOutput.PerDay(this);
            var config = BalanceConfig.Instance;
            if (perDay <= 0 || config == null) return;
            var interval = config.DayLengthSeconds / perDay;
            _timer = Mathf.Min(_timer + Time.deltaTime, interval * 2f);
            if (_timer < interval) return;
            _timer -= interval;

            var resources = ResourceManager.Instance;
            var stored = resources != null ? resources.AddProduced(ResourceType.Food, 1, transform.position) : 1;
            if (stored <= 0)
            {
                ReportOverflow(Data, 1);
                return;
            }
            UI.ResourceGainPopups.Instance?.Show(transform.position + Vector3.up * PopupHeight(), 1, ResourceType.Food);
            // a hut by a shoal: every other fish comes out of the shoal (it doubles the catch)
            if (BuildingId == Ships.ShipManager.FisherHutId && SiteMultiplier() > 1f && (++_shoalShare & 1) == 0)
                Ships.ShipManager.Instance?.TakeFish(transform.position, 1);
        }

        // «+N» over the roof, not at one height for every building: over a low mine it hung far up in the air
        // (the user, 2026-12-09: «над шахтами показатель добычи руды слишком высоко»). Measured once per level.
        private float _popupHeight = -1f;
        private int _popupLevel;

        private float PopupHeight()
        {
            if (_popupHeight < 0f || _popupLevel != CurrentLevel)
            {
                _popupLevel = CurrentLevel;
                _popupHeight = Mathf.Min(2.2f, Maps.HarvestProgressBar.MeasuredHeightOf(transform) + 0.3f);
            }
            return _popupHeight;
        }

        /// <summary>What the settlement holds of each of this recipe's inputs, in the recipe's own order -- the shape AffordableBatches wants.</summary>
        private static int[] StocksFor(BuildingRecipe recipe, ResourceManager resources)
        {
            var stocks = new int[recipe.inputs.Count];
            for (var i = 0; i < stocks.Length; i++)
            {
                stocks[i] = resources != null ? resources.GetAmount(recipe.inputs[i].type) : 0;
            }
            return stocks;
        }

        /// <summary>
        /// How many batches there is material for, out of the batches the workers could manage.
        /// Every ingredient limits it, so the scarcest one decides -- a furnace with ore for ten
        /// ingots and coal for two smelts two.
        ///
        /// Pure so an EditMode test can pin it down without a scene: "all of them", "some of them"
        /// and "none" are the interesting answers, and the middle one is the easy one to get wrong.
        /// </summary>
        public static int AffordableBatches(int wantedBatches, IReadOnlyList<ResourceAmount> inputs, IReadOnlyList<int> stocks)
        {
            if (wantedBatches <= 0) return 0;
            // A gatherer names no ingredients and is limited only by its workers.
            if (inputs == null || inputs.Count == 0) return wantedBatches;

            var affordable = wantedBatches;
            for (var i = 0; i < inputs.Count && i < stocks.Count; i++)
            {
                if (inputs[i].amount <= 0) continue;
                affordable = Mathf.Min(affordable, stocks[i] / inputs[i].amount);
            }

            return Mathf.Max(0, affordable);
        }

        /// <summary>
        /// Says once that a converter is standing idle for want of raw material, and stays quiet
        /// until it runs again -- same latch as ReportOverflow, and for the same reason: a bakery
        /// with no flour ticks every few seconds forever. Returns whether the building may work.
        /// </summary>
        private bool ReportMissingInput(BuildingRecipe recipe, bool starved)
        {
            if (!starved)
            {
                _reportedMissingInput = false;
                return true;
            }

            if (!_reportedMissingInput)
            {
                _reportedMissingInput = true;
                EventLogManager.Instance?.Post(GameEvent.About(GetComponent<BuildingInstance>(), Localization.Format("#log_no_input", DisplayName, DescribeInputs(recipe)), EventSeverity.Warning, EventGlyph.Alert));
            }
            return false;
        }

        private bool _reportedMissingInput;

        /// <summary>Just the ingredient names, for the log line -- the amounts belong on the building's card, not in a running commentary.</summary>
        private static string DescribeInputs(BuildingRecipe recipe)
        {
            var names = new System.Text.StringBuilder();
            foreach (var input in recipe.inputs)
            {
                if (names.Length > 0) names.Append(", ");
                names.Append(ResourceNames.Of(input.type));
            }
            return names.ToString();
        }

        /// <summary>
        /// Says once that this building's output is going to waste for want of storage, and stays
        /// quiet until it has somewhere to put things again. Without the latch a full granary would
        /// write a line to the event log every few seconds for every farm in the settlement.
        /// </summary>
        private void ReportOverflow(BuildingData data, int wasted)
        {
            if (wasted <= 0)
            {
                _reportedOverflow = false;
                return;
            }

            if (_reportedOverflow) return;
            _reportedOverflow = true;
            EventLogManager.Instance?.Post(GameEvent.About(GetComponent<BuildingInstance>(), Localization.Format("#log_no_storage", data.LocalizedName), EventSeverity.Warning, EventGlyph.Alert));
        }

        private bool _reportedOverflow;

        /// <summary>
        /// What the place adds (the archipelago, the user 2026-10-28): a Farm on fertile soil yields
        /// fertile_farm_bonus more with its whole plot fertile, in proportion to the share that is;
        /// a Fisher's Hut by a shoal, fish_shoal_bonus more. 1 everywhere else.
        /// </summary>
        public float SiteMultiplier()
        {
            var data = Data;
            var applier = MeshMapApplier.Instance;
            if (data == null || _buildingInstance == null) return 1f;
            // a Fisher's Hut by a shoal of fish (the archipelago)
            if (data.buildingName == Ships.ShipManager.FisherHutId)
                return Ships.ShipManager.Instance != null && Ships.ShipManager.Instance.HasSea ? Ships.ShipManager.Instance.FishMultiplier(transform.position) : 1f;
            if (applier == null || data.buildingName != FarmId) return 1f;
            return 1f + FertileShare(_buildingInstance, applier) * BalanceConfig.Instance.FertileFarmBonus;
        }

        public const string FarmId = "Farm";

        /// <summary>The share of a building's plot that is fertile soil, 0..1.</summary>
        public static float FertileShare(BuildingInstance building, MeshMapApplier applier)
        {
            var size = building.RotatedFootprint();
            var fertile = 0;
            for (var x = 0; x < size.x; x++)
            for (var z = 0; z < size.y; z++)
                if (applier.IsFertileCell(building.OriginCell + new Vector2Int(x, z))) fertile++;
            return fertile / (float)Mathf.Max(1, size.x * size.y);
        }

        /// <summary>1 below BuildingInstance.DecayPenaltyThreshold, falling linearly to MinDecayProductionMultiplier at full decay -- a neglected building still produces something, just less, right up until it's destroyed outright.</summary>
        private float DecayProductionMultiplier()
        {
            var decay = _buildingInstance != null ? _buildingInstance.Decay : 0f;
            return ComputeDecayProductionMultiplier(decay);
        }

        /// <summary>Pure formula extracted from DecayProductionMultiplier so it's covered by an EditMode test without needing a live BuildingInstance.</summary>
        public static float ComputeDecayProductionMultiplier(float decay)
        {
            if (decay <= BuildingInstance.DecayPenaltyThreshold) return 1f;

            var t = (decay - BuildingInstance.DecayPenaltyThreshold) / (1f - BuildingInstance.DecayPenaltyThreshold);
            return Mathf.Lerp(1f, BalanceConfig.Instance.MinDecayProductionMultiplier, t);
        }

        /// <summary>
        /// NothingLeftInReach, looked at no more than every 2 s (it scans the nodes; RefillWantedJobs asks often).
        /// A gatherer with nothing in reach takes nobody (the user, 2026-12-13: a sawmill with no trees kept 2 workers);
        /// its wanted count stays, so the people come back by themselves once the forest has grown back.
        /// </summary>
        public bool EmptyReach
        {
            get
            {
                if (!GathersFromNodes) return false;
                if (Time.time >= _emptyCheckAt)
                {
                    _emptyCheckAt = Time.time + 2f;
                    _emptyCached = NothingLeftInReach;
                }
                return _emptyCached;
            }
        }

        private float _emptyCheckAt = -1f;
        private bool _emptyCached;

        /// <summary>
        /// The card's «+» (the user, 2026-12-13): one more WANTED worker, whether or not anyone is free now --
        /// the next free person comes here by himself (CitizenManager.RefillWantedJobs). Takes one at once if it can.
        /// </summary>
        public void RaiseWanted()
        {
            SetWantedByHand(Mathf.Min(MaxWorkers, WantedWorkers + 1));
            var homes = HousePeople.Instance;
            if (AssignedWorkers < WantedWorkers && !EmptyReach && (homes == null || homes.IdleOn(Island) > 0)) TryAssignWorker();
        }

        /// <summary>The card's «−»: one fewer wanted; a worker over that goes back to the town.</summary>
        public void LowerWanted()
        {
            SetWantedByHand(Mathf.Max(0, WantedWorkers - 1));
            while (AssignedWorkers > WantedWorkers && LayOffWorker()) { }
        }

        /// <summary>Save/load: the wanted count as it was (the people come back by RefillWantedJobs).</summary>
        public void RestoreWanted(int count)
        {
            _wanted = Mathf.Clamp(count, 0, MaxWorkers);
            _scientistsSetByHand = true;
        }

        private void SetWantedByHand(int count)
        {
            _wanted = Mathf.Clamp(count, 0, MaxWorkers);
            _scientistsSetByHand = true;
            if (AutoStaffed) WorkersCapped = _wanted < MaxWorkers;
        }

        public bool TryAssignWorker()
        {
            if (AssignedWorkers >= MaxWorkers) return false;
            if (EmptyReach) return false;
            // only the residents of its own island work here (the user, 2026-11-12)
            var homes = HousePeople.Instance;
            if (homes != null && homes.IdleOn(Island) <= 0)
            {
                _wanted = Mathf.Max(_wanted, AssignedWorkers + 1);   // wanting a hand: the shortage mark goes up
                if (!_toldNoneOnIsland && CitizenManager.Instance != null && CitizenManager.Instance.IdlePopulation > 0)
                {
                    _toldNoneOnIsland = true;
                    EventLogManager.Instance?.Post(GameEvent.About(Instance, Localization.Format("#log_no_people_on_island", DisplayName),
                        EventSeverity.Warning, EventGlyph.Alert));
                }
                return false;
            }
            if (CitizenManager.Instance == null || !CitizenManager.Instance.NotifyWorkerAssigned()) return false;
            AssignedWorkers++;
            _wanted = Mathf.Max(_wanted, AssignedWorkers);
            // filled to the top again (by the player's «+»): it staffs itself once more
            if (AssignedWorkers >= MaxWorkers) WorkersCapped = false;
            OnAssignedWorkersChanged?.Invoke();
            return true;
        }

        /// <summary>The player takes a worker off: this building wants one fewer, and no longer fills itself.</summary>
        public bool TryUnassignWorker()
        {
            if (!LayOffWorker()) return false;
            _wanted = AssignedWorkers;
            _scientistsSetByHand = true;
            if (AutoStaffed) WorkersCapped = true;
            return true;
        }

        /// <summary>
        /// A Sawmill or Quarry with nothing left in its radius (the user, 2026-11-19): every worker goes back to the
        /// town, and it no longer staffs itself -- the player puts people back with «+» once it is moved or the forest
        /// has grown back.
        /// </summary>
        public void StandDownForEmptyRadius()
        {
            // the wanted count stays (the user, 2026-12-13): nobody comes while the radius is bare (EmptyReach),
            // and they come back by themselves once something grows there again
            _emptyCheckAt = -1f;
            while (LayOffWorker()) { }
        }

        /// <summary>A worker taken off without the player's say (the town ran short of people): the place stays wanted.</summary>
        public bool LayOffWorker()
        {
            if (AssignedWorkers <= 0) return false;
            AssignedWorkers--;
            CitizenManager.Instance?.NotifyWorkerUnassigned();
            OnAssignedWorkersChanged?.Invoke();
            return true;
        }

        /// <summary>Used by save/load to restore a worker count directly (already-valid state).</summary>
        public void SetAssignedWorkers(int count, bool capped = false)
        {
            AssignedWorkers = Mathf.Clamp(count, 0, MaxWorkers);
            _wanted = AssignedWorkers;
            _scientistsSetByHand = true;   // a saved count is the player's
            WorkersCapped = capped;
            CitizenManager.Instance?.NotifyWorkersAssignedBulk(AssignedWorkers);
            OnAssignedWorkersChanged?.Invoke();
        }
    }
}
