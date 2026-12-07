using System;
using System.Collections.Generic;
using System.Text;
using CityBuilder.CameraControl;
using CityBuilder.Core;
using CityBuilder.Grid;
using CityBuilder.InputControl;
using CityBuilder.Maps;
using CityBuilder.Resources;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CityBuilder.Buildings
{
    /// <summary>
    /// Placement, in two flavours that exist because a finger and a mouse are not the same tool.
    ///
    /// **Mouse** keeps the flow it always had: the ghost follows the cursor, a click puts the
    /// building down. That works because a mouse HOVERS -- the player can see the preview before
    /// committing to anything.
    ///
    /// **Touch has no hover at all**, and the old code pretended otherwise: it placed on
    /// <c>press.wasPressedThisFrame</c>, so the building went down at the first pixel the finger
    /// touched, sight unseen, with the resources already spent. There was no way to aim. The phone
    /// flow instead pins the ghost to an AIM POINT fixed on screen (up in the clear area above the
    /// hotbar, where a finger cannot cover it) and lets the player drag the world underneath it
    /// until the right cell is under the ghost, then confirm. The aim point never moves: the
    /// building travels WITH the camera, so the only way to aim is to move the world, and there is
    /// no gesture that can throw the ghost somewhere the player did not mean.
    ///
    /// Roads and fences (anything <see cref="BuildingData.keepSelectedAfterPlacement"/>) get a
    /// third mode on top: the finger DRAWS a line of them, and the camera moves on two fingers for
    /// as long as that mode is open. A road follows the finger freely; a fence snaps to a straight
    /// axis, because a fence is nearly always a perimeter and a hand-drawn wobble in one cannot be
    /// taken back a section at a time.
    /// </summary>
    public class BuildingPlacer : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private RTSCameraController cameraController;
        [SerializeField] private LayerMask groundLayerMask = ~0;
        [SerializeField] private List<BuildingData> availableBuildings = new List<BuildingData>();
        [SerializeField] private BuildingData mandatoryFirstBuilding;
        /// <summary>The stone of a footing under a building on falling ground (BuildingFooting).</summary>
        [SerializeField] private Material footingStone;
        // the steps between walk walls of different levels (WallSteps-3-4, -3-5, -4-5; WallWalk)
        [SerializeField] private GameObject[] wallSteps = new GameObject[0];

        /// <summary>Height of the aim point as a fraction of the screen, measured from the bottom. Above the hotbar and the confirm row, and high enough that the hand holding the phone is not over it.</summary>
        // the screen's centre (the user, 2026-11-09: a dot in the middle, the building's centre on it)
        [SerializeField] private float aimScreenHeightFraction = 0.5f;

        private BuildingData _selectedBuilding;
        private GameObject _ghostInstance;
        private readonly List<Renderer> _ghostRenderers = new List<Renderer>();
        // The ghost's look: an ink drawing over a pen sketch of its plot (see PlacementPreview).
        private PlacementPreview _preview;
        // The phone's look instead (the user, 2026-11-09, variant A): the building in its own colours
        // over coloured cells, its centre on the screen's dot. PC keeps the ink drawing above.
        private PlacementTilePreview _tiles;
        // Asked per cell of the footprint every frame the ghost is up; made once, not per frame.
        private Func<Vector2Int, bool> _cellInTheWay;

        /// <summary>Tests only: the origin cell the ghost stands on, if any.</summary>
        public Vector2Int? GhostOriginForTests => _hasCurrentCell ? _currentCell : (Vector2Int?)null;

        /// <summary>Tests only: holds the ghost on this origin cell instead of following the aim point.</summary>
        public Vector2Int? PinnedOriginForTests;
        private bool _mandatoryBuildingPlaced;

        // 0-3, each a 90-degree step around Y. Reset to 0 on every new SelectBuilding so rotation
        // never carries over from whatever the player was placing before.
        private int _rotationSteps;

        private Vector2Int _currentCell;
        private bool _hasCurrentCell;

        // ---- roads and fences, one piece at a time (the user's call, 2026-10-20) ----
        // After a piece goes down the next is offered right after it, carrying on the way the
        // last two went. On a touch screen the camera glides one piece along so the aim point
        // lands on it; with a mouse the offer holds until the mouse moves.
        private bool _hasLastPiece;
        private Vector2Int _lastPiece;
        private Vector2Int _pieceStep;
        private Vector2Int? _offeredOrigin;
        private Vector2 _offeredAtMouse;
        private readonly StringBuilder _costText = new StringBuilder();

        public bool IsPlacingMandatoryBuilding => IsPlacingTownHall || _chainLink != null;

        /// <summary>The Town Hall still to be put down -- the first of the two mandatory buildings.</summary>
        public bool IsPlacingTownHall => mandatoryFirstBuilding != null && !_mandatoryBuildingPlaced;

        /// <summary>
        /// The lighthouse in hand as the second mandatory building, right after the Town Hall (the
        /// user, 2026-11-02, the archipelago only): free, standing at once, and it opens the island
        /// round it (BuildingInstance.RevealRadius).
        /// </summary>
        public bool IsPlacingLighthouse => _chainLink != null && IsLighthouse(_chainLink);

        /// <summary>
        /// The start chain (the user, 2026-11-17; card resources-and-storage.md), the sandbox only: after the Town Hall
        /// the Lighthouse (the archipelago), the Склад, the Кладовая, the Сокровищница and the Crystal Mine (when
        /// bought) come into the hand one after another -- free, standing at once, each with a line on what it is
        /// for (BuildingPlacerUIVisibility). Once the last stands, the stores get chain_reward_* (wood, stone,
        /// food, coins). A link the town already has is skipped (a loaded game gets the ones it lacks, free).
        /// </summary>
        private static readonly string[] ChainIds =
        {
            BuildingIds.Lighthouse, BuildingIds.Warehouse, BuildingIds.Granary, BuildingIds.Treasury, BuildingIds.CrystalMine,
        };

        /// <summary>The start chain's links in order (SandboxAnalytics logs each as it stands).</summary>
        public static IReadOnlyList<string> StartChain => ChainIds;

        /// <summary>
        /// The Invasion's chain (the user, 2026-11-29): every run opens with the Sawmill, then the Quarry in the hand -- free,
        /// standing at once, each with its line (`#chain_hint_<id>`) -- so the player sees from the start that wood and stone
        /// carry the run. The wave clock is not held for it (the user's choice). Begun by InvasionMode.BeginRun once the
        /// castle stands (`BeginRunChain`), not by the one-second check.
        /// </summary>
        private static readonly string[] RunChainIds = { BuildingIds.Sawmill, BuildingIds.Quarry };

        /// <summary>The start chain's building in hand now, or null.</summary>
        public BuildingData ChainLink => _chainLink;

        // the chain's link owed now; checked once the map and a loaded town stand
        private BuildingData _chainLink;
        private bool _chainChecked;
        // the chain began with this Town Hall (a new game): its end lays the reward in
        private bool _chainFresh;
        private static readonly List<ResourceAmount> Free = new List<ResourceAmount>();
        // the building being put down for nothing (a link of the start chain)
        private static BuildingData _freeNow;
        public bool IsSelecting => _selectedBuilding != null;

        // «Перенести здание» (the user, 2026-11-17; Design/features/building-relocation.md): the building picked up
        private static BuildingInstance _movingNow;
        private bool _moveCellsFreed;

        /// <summary>The building being carried to a new spot, or null.</summary>
        public BuildingInstance Moving => _movingNow;

        public static int MovePrice => BalanceConfig.Instance != null ? BalanceConfig.Instance.MoveBuildingCrystals : 1;

        /// <summary>
        /// Whether this building may be moved: the sandbox only; the player's own, standing and finished; never the
        /// Town Hall, nor anything laid piece by piece or tied to its ground -- roads, fences, walls, gates, the moat,
        /// bridges, water buildings, the Shipyard, mines on their veins (the user, 2026-11-17).
        /// </summary>
        public static bool CanBeMoved(BuildingInstance b)
        {
            if (b == null || b.Data == null || b.IsBot || b.Site != null || b.CurrentHealth <= 0) return false;
            if (!StoreLedger.Sandbox || Tutorial.TutorialMode.IsActive) return false;
            var d = b.Data;
            if (d.buildingName == BuildingIds.TownHall || d.isRoad || d.keepSelectedAfterPlacement || d.connectsToFences || d.isGate
                || d.isMoat || d.isCrossing || d.providesWalkableSurface || d.isWaterCategory) return false;
            if (d.buildingName == Ships.ShipManager.ShipyardId || WallWalk.Concerns(d.buildingName)) return false;
            return !OreDeposit.KindForBuilding(d.buildingName).HasValue;
        }

        /// <summary>The «Перенести» button: the building's placement again, ✕ leaves it where it was, ✓ pays and rebuilds it.</summary>
        public void BeginMove(BuildingInstance building)
        {
            if (!CanBeMoved(building) || IsPlacingMandatoryBuilding) return;
            ClearSelection();
            _movingNow = building;
            SelectBuilding(building.Data);
            if (_selectedBuilding != building.Data)
            {
                _movingNow = null;
                return;
            }
            _rotationSteps = building.RotationSteps;
            // its own cells are free while it is carried: it may land overlapping where it stood
            GridManager.Instance.SetAreaOccupied(building.OriginCell, building.RotatedFootprint(), false);
            _moveCellsFreed = true;
            RefreshTargetCell();
        }

        private void FinishMove(Vector2Int cell)
        {
            var building = _movingNow;
            if (building == null) return;
            var price = MovePrice;
            if (Wallet.UpgradeCrystals < price)
            {
                Shop.OfferShopWindow.Show();
                return;
            }
            Wallet.UpgradeCrystals -= price;
            SandboxAnalytics.Log("sb_relocate", "building", building.Data.buildingName);
            var footprint = RotatedFootprint(building.Data.footprintSize);
            var centre = GridManager.Instance.GetFootprintCenterWorld(cell, footprint);
            _moveCellsFreed = false;   // the old cells stay free: it has left them
            _movingNow = null;
            building.MoveTo(cell, _rotationSteps, centre);
            GridManager.Instance.SetAreaOccupied(cell, footprint, true);
            // rebuilt in its CURRENT level's time; meanwhile it does not work (a store keeps its goods)
            ConstructionSite.Begin(building, building.Data.BuildSeconds(building.Level), false, null, 0f, move: true);
            BuildSound.Placed();
            var size = GridManager.Instance.CellSize;
            DustPuff.Spawn(centre, new Vector2(footprint.x * size, footprint.y * size));
            EventLogManager.Instance?.Log(Localization.Format("#log_moved", building.Data.LocalizedName));
            ClearSelection();
        }
        /// <summary>When (Time.unscaledTime) the building in hand was last shown blocked for its cost -- the tutorial offer's
        /// «short of wood or stone» (UI/TutorialOfferBanner).</summary>
        public float ShortOfMaterialsAt { get; private set; } = -1000f;
        public IReadOnlyList<BuildingData> AvailableBuildings => availableBuildings;

        /// <summary>Roads and fences: placed one piece at a time like any building, but the next piece is offered straight after.</summary>
        public bool IsChainMode => _selectedBuilding != null && _selectedBuilding.keepSelectedAfterPlacement;

        /// <summary>Whether the player is on a touchscreen, which decides between the aim-and-confirm flow and the mouse's hover-and-click one.</summary>
        public bool UsesTouchAiming => TouchInputRouter.Instance != null && TouchInputRouter.Instance.LastGestureWasTouch;

        /// <summary>Where the ghost is being previewed, in screen pixels -- the HUD puts its crosshair here.</summary>
        public Vector2 AimScreenPosition => CurrentAimScreenPosition;

        /// <summary>Whether the confirm button should be live. Also what tints the ghost.</summary>
        public bool CanConfirm { get; private set; }

        /// <summary>Why the confirm button is dark, in the player's language. Empty when there is nothing to say.</summary>
        public string StatusText { get; private set; } = string.Empty;

        /// <summary>The building the player has to put down before anything else (the Town Hall). Deliberately not in AvailableBuildings -- it never appears in the hotbar -- which makes this the only way to reach it from outside.</summary>
        public BuildingData MandatoryFirstBuilding => mandatoryFirstBuilding;

        /// <summary>What putting a building down costs: the sheet's price, or an Invasion run's (wood, stone and gold).</summary>
        public static List<ResourceAmount> CostOf(BuildingData data) =>
            data != null && (data == _freeNow || (_movingNow != null && data == _movingNow.Data)) ? Free
            : Invasion.InvasionRules.Active ? Invasion.InvasionRules.BuildCost(data) : data.cost;
        public event Action<BuildingData> OnBuildingPlaced;

        /// <summary>
        /// Swaps every building the placer offers -- and the Town Hall -- for `replace`'s answer.
        /// An Invasion run does it in its Awake, before anything reads the list, so the run's own
        /// numbers (the sheet's invasion tab) are what gets built and shown.
        /// </summary>
        public void ReplaceCatalog(Func<BuildingData, BuildingData> replace)
        {
            _replaced = new Dictionary<BuildingData, BuildingData>();
            for (var i = 0; i < availableBuildings.Count; i++)
            {
                var original = availableBuildings[i];
                if (original == null) continue;
                availableBuildings[i] = replace(original);
                _replaced[original] = availableBuildings[i];
            }
            if (mandatoryFirstBuilding != null)
            {
                var original = mandatoryFirstBuilding;
                mandatoryFirstBuilding = replace(original);
                _replaced[original] = mandatoryFirstBuilding;
            }
        }

        private Dictionary<BuildingData, BuildingData> _replaced;

        /// <summary>The building in hand, or null.</summary>
        public BuildingData SelectedBuilding => _selectedBuilding;

        /// <summary>The middle of the cells the building in hand would stand on, if it is aimed anywhere.</summary>
        public bool TryGetGhostCentre(out Vector3 centre)
        {
            centre = default;
            if (_selectedBuilding == null || !_hasCurrentCell || GridManager.Instance == null) return false;
            centre = GridManager.Instance.GetFootprintCenterWorld(_currentCell, RotatedFootprint(_selectedBuilding.footprintSize));
            return true;
        }

        /// <summary>
        /// What the game uses for this building now -- its replacement after ReplaceCatalog, else
        /// itself. Anything wired to a BuildingData ASSET (the build menu's cards) asks here: a card
        /// that handed the placer its asset placed the sandbox's building in a run, with no limit
        /// and at the sandbox's price (the user, 2026-10-23: a third sawmill went down).
        /// </summary>
        public BuildingData Resolve(BuildingData data) =>
            data != null && _replaced != null && _replaced.TryGetValue(data, out var replacement) ? replacement : data;

        // before any Start: a loaded game puts its buildings back from a Start
        private void Awake()
        {
            BuildingFooting.Stone = footingStone;
            WallWalk.StepModels = wallSteps;
        }

        private void Start()
        {
            if (IsPlacingMandatoryBuilding)
            {
                SelectBuilding(mandatoryFirstBuilding);
            }
        }

        /// <summary>
        /// The lighthouse into the player's hand, once, if the map wants one and the town has none
        /// (a game saved before the rule gets its free one too).
        /// </summary>
        private static void GiveStartingParty()
        {
            if (Invasion.InvasionMode.IsActive) return;
            var hall = BuildingInstance.TownHall;
            if (hall == null) return;
            var roster = Combat.HeroRoster.Instance;
            if (roster != null && roster.HeroOf(Combat.SoldierType.King) == null) roster.Spawn(Combat.SoldierType.King);
            // the tutorial: the player builds the Shipyard and hires the ship himself
            if (!Tutorial.TutorialMode.IsActive) Ships.ShipManager.Instance?.GiveStartScout(hall.transform.position);
        }

        /// <summary>
        /// The player's ruin of this building stands: the link was built once and has burnt -- it is restored from the
        /// ruin, never offered again (the user, 2026-11-19: a save with the burnt start stores offered to build them anew).
        /// </summary>
        private static bool HasRuinOf(string id)
        {
            foreach (var ruin in BuildingRuin.All)
                if (ruin != null && !ruin.IsBot && ruin.Data != null && ruin.Data.buildingName == id) return true;
            return false;
        }

        /// <summary>The next link of the start chain into the hand, or -- none left -- the chain's reward (a new game only).</summary>
        private void TryBeginChain()
        {
            _chainChecked = true;
            _chainLink = null;
            _freeNow = null;
            var run = Invasion.InvasionMode.IsActive;
            if ((!run && !StoreLedger.Sandbox) || BuildingInstance.TownHall == null) return;
            var map = Maps.MeshMapApplier.Instance;
            var archipelago = map != null && Maps.Archipelago.ArchipelagoMapId.IsArchipelago(map.CurrentMapId);
            foreach (var id in run ? RunChainIds : ChainIds)
            {
                if (id == BuildingIds.Lighthouse && !archipelago) continue;
                if (id == BuildingIds.CrystalMine && !Wallet.CrystalMineOwned) continue;
                if (BuildingInstance.HasAny(id) || HasRuinOf(id)) continue;
                BuildingData link = null;
                foreach (var data in availableBuildings)
                    if (data != null && data.buildingName == id) { link = Resolve(data); break; }
                if (link == null) continue;
                _chainLink = link;
                _freeNow = link;
                SelectBuilding(link);
                return;
            }
            if (!_chainFresh) return;
            _chainFresh = false;
            var config = BalanceConfig.Instance;
            var resources = ResourceManager.Instance;
            if (config == null || resources == null) return;
            // the world's start goods (WorldSettings, «Свобода песочницы»: few / normal / many)
            var k = Core.WorldSettings.Current.GoodsFactor;
            resources.AddOverCapacity(ResourceType.Wood, Mathf.RoundToInt(config.ChainRewardWood * k));
            resources.AddOverCapacity(ResourceType.Stone, Mathf.RoundToInt(config.ChainRewardStone * k));
            resources.AddOverCapacity(ResourceType.Food, Mathf.RoundToInt(config.ChainRewardFood * k));
            resources.AddOverCapacity(ResourceType.Coins, Mathf.RoundToInt(config.ChainRewardCoins * k));
            EventLogManager.Instance?.Post(GameEvent.Nowhere(Localization.Get("#chain_reward"), EventSeverity.Good, EventGlyph.Star, BuildingIds.Warehouse));
        }

        private void OnDestroy()
        {
            if (_freeNow == _chainLink) _freeNow = null;
        }

        /// <summary>The run's chain (RunChainIds) into the hand -- InvasionMode.BeginRun, once the castle stands.</summary>
        public void BeginRunChain() => TryBeginChain();

        /// <summary>
        /// Called by save/load when restoring a game where the Town Hall was already placed,
        /// so Start() doesn't force-select it again for a fresh mandatory-placement flow.
        /// </summary>
        public void MarkMandatoryBuildingAlreadyPlaced()
        {
            _mandatoryBuildingPlaced = true;
        }

        private void Update()
        {
            if (!_chainChecked && !IsPlacingTownHall && Time.timeSinceLevelLoad > 1f && !Invasion.InvasionMode.IsActive) TryBeginChain();
            if (ModalGate.IsBlocked) return;

            HandleKeyboard();

            if (_selectedBuilding == null) return;

            RefreshTargetCell();
        }

        private void HandleKeyboard()
        {
            var keyboard = Keyboard.current;
            var forcedSelection = IsPlacingMandatoryBuilding;

            if (!forcedSelection)
            {
                if (keyboard != null)
                {
                    for (var i = 0; i < availableBuildings.Count && i < 9; i++)
                    {
                        if (keyboard[Key.Digit1 + i].wasPressedThisFrame) SelectBuilding(availableBuildings[i]);
                    }

                    if (keyboard[Key.Escape].wasPressedThisFrame) ClearSelection();
                }

                if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ClearSelection();
            }

            // Rotation is allowed even while placing the mandatory Town Hall (it's not a
            // cancel/switch action, so it doesn't need the forcedSelection guard above).
            if (_selectedBuilding != null && keyboard != null && keyboard[Key.R].wasPressedThisFrame) RotateSelection();
        }

        /// <summary>
        /// Where the ghost sits: a fixed point on the screen for touch, the cursor for a mouse.
        ///
        /// Recomputed rather than stored, so it stays correct if the surface ever changes size
        /// (split screen, a foldable) instead of pointing at a spot that no longer exists.
        /// </summary>
        private Vector2 CurrentAimScreenPosition
        {
            get
            {
                if (UsesTouchAiming) return FixedAimPoint;

                var mouse = Mouse.current;
                return mouse != null ? mouse.position.ReadValue() : FixedAimPoint;
            }
        }

        /// <summary>The middle of the screen (the user, 2026-11-09), where the HUD draws its dot.</summary>
        private Vector2 FixedAimPoint =>
            new Vector2(Screen.width * 0.5f, Screen.height * Mathf.Clamp01(aimScreenHeightFraction));

        private void RefreshTargetCell()
        {
            if (PinnedOriginForTests.HasValue)
            {
                _hasCurrentCell = true;
                _currentCell = PinnedOriginForTests.Value;
            }
            else if (OfferStillStands())
            {
                _hasCurrentCell = true;
                _currentCell = _offeredOrigin.Value;
            }
            else _hasCurrentCell = TryGetPlacementOrigin(CurrentAimScreenPosition, out _currentCell);
            if (_hasCurrentCell) UpdateGhost(_currentCell);
            else SetStatus(false, string.Empty);
        }

        // ---------------------------------------------------------------- gestures

        /// <summary>
        /// A confirmed tap on the world while something is selected. On touch a tap on the ghost
        /// confirms it; on a mouse it places, which is the click the desktop flow has always had.
        /// </summary>
        public void HandleWorldTap(Vector2 screenPosition)
        {
            if (_selectedBuilding == null) return;

            if (!UsesTouchAiming)
            {
                // Where the ghost stands: the next road or fence piece offered after the last one
                // (OfferNextPiece) while the mouse rests, else the cell under the cursor. Placing
                // at the cursor put a fence's second piece on its first, so nothing happened.
                if (OfferStillStands()) TryPlace(_offeredOrigin.Value);
                else if (TryGetPlacementOrigin(screenPosition, out var mouseCell)) TryPlace(mouseCell);
                return;
            }

            // The aim point does NOT move. Tapping the cell the ghost already stands on confirms
            // -- that makes the ghost a second, much bigger confirm target than the button at the
            // far edge of a one-handed phone -- and a tap anywhere else does nothing at all.
            //
            // It used to re-aim, throwing the ghost to wherever the finger landed. That put the
            // building back under the thumb that was covering it and reintroduced exactly the
            // mis-taps this whole flow exists to remove: the ghost is pinned to the screen so it
            // travels WITH the camera, and the only way to move it is to move the world.
            if (_hasCurrentCell && TryGetGroundCell(screenPosition, out var tappedCell) && CoveredByGhost(tappedCell))
            {
                ConfirmPlacement();
            }
        }

        /// <summary>The confirm button. Puts the building on the cell the ghost has been previewing all along.</summary>
        public void ConfirmPlacement()
        {
            if (_selectedBuilding == null || !_hasCurrentCell) return;
            TryPlace(_currentCell);
        }

        // ---------------------------------------------------------------- selection

        public void SelectBuilding(BuildingData data)
        {
            data = Resolve(data);
            // A building still locked in the Laboratory cannot be picked up at all -- the hotbar
            // already hides it (see BuildingCategoryPanel), so this catches the number keys and
            // anything else reaching in from outside.
            // A run has no Laboratory: its nine buildings are open from the start (InvasionRules).
            if (data != null && data != mandatoryFirstBuilding && !(_chainLink != null && data == _chainLink) && !(_movingNow != null && data == _movingNow.Data)
                && !(Tutorial.TutorialMode.IsActive ? Tutorial.TutorialRules.IsWanted(data)
                     : Invasion.InvasionRules.Active ? Invasion.InvasionRules.Allows(data)
                                                   : Research.ResearchManager.BuildingUnlocked(data.buildingName))) return;

            ClearSelection();
            _selectedBuilding = data;
            _rotationSteps = 0;

            // The camera stops gliding while anything is being placed: inertia after the finger
            // lifts would slide the aim point off the cell the player just lined up.
            if (cameraController != null) cameraController.InertiaEnabled = false;

            var router = TouchInputRouter.Instance;
            if (router != null) router.SingleDragOwner = DragOwner.Camera;

            // too poor for it (sandbox only): «Не хватает ресурсов» with exactly the shortfall, over the
            // placement -- buying closes it and the player goes on placing (the user, 2026-11-11). Not
            // while a building it waits on is missing (a Cottage before a House): the goods would not
            // let it stand, and the player paid for nothing
            if (Shop.OfferShop.Instance != null && HasRequiredBuilding())
                Shop.OfferShopWindow.ShowShortage(Shop.OfferShop.Instance.ShortageFor(CostOf(_selectedBuilding)));

            if (_selectedBuilding.prefab == null) return;

            _ghostInstance = Instantiate(_selectedBuilding.prefab);
            _ghostRenderers.Clear();
            _ghostRenderers.AddRange(_ghostInstance.GetComponentsInChildren<Renderer>());
            foreach (var col in _ghostInstance.GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }

            // the look by PLATFORM, never by the last gesture (the user, 2026-11-09)
            if (Application.isMobilePlatform) _tiles = PlacementTilePreview.Attach(_ghostInstance, _ghostRenderers);
            else _preview = PlacementPreview.Attach(_ghostInstance, _ghostRenderers);

            if (Tutorial.TutorialMode.IsActive) OfferTutorialSpot();
            RefreshTargetCell();
        }

        public void ClearSelection()
        {
            _selectedBuilding = null;
            _hasCurrentCell = false;
            _hasLastPiece = false;
            _offeredOrigin = null;
            SetStatus(false, string.Empty);

            HarvestRadiusOverlay.HideIfShown();
            if (_ghostInstance != null) Destroy(_ghostInstance);
            _ghostInstance = null;
            _preview = null;
            _tiles = null;
            _ghostRenderers.Clear();

            if (cameraController != null) cameraController.InertiaEnabled = true;
            var router = TouchInputRouter.Instance;
            if (router != null) router.SingleDragOwner = DragOwner.Camera;

            // ✕ on a move: the building never left, its cells are taken again, nothing paid
            if (_moveCellsFreed)
            {
                _moveCellsFreed = false;
                if (_movingNow != null) GridManager.Instance.SetAreaOccupied(_movingNow.OriginCell, _movingNow.RotatedFootprint(), true);
                _movingNow = null;
            }
        }

        /// <summary>Rotates the current ghost/pending placement by 90 degrees -- PC 'R' key, or the mobile rotate button.</summary>
        public void RotateSelection()
        {
            if (_selectedBuilding == null) return;
            _rotationSteps = (_rotationSteps + 1) % 4;
            RefreshTargetCell();
        }

        /// <summary>Swaps X/Z for a 90 or 270 degree rotation -- a non-square footprint occupies different grid cells once turned on its side.</summary>
        private Vector2Int RotatedFootprint(Vector2Int footprint)
        {
            return _rotationSteps % 2 == 0 ? footprint : new Vector2Int(footprint.y, footprint.x);
        }

        private bool TryGetGroundCell(Vector2 screenPosition, out Vector2Int cell)
        {
            cell = default;
            if (!TryGetGroundPoint(screenPosition, out var point)) return false;
            cell = GridManager.Instance.WorldToCell(point);
            return true;
        }

        /// <summary>The ground (or, for a water building, the sea's surface) under this screen point.</summary>
        private bool TryGetGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            point = default;
            if (targetCamera == null) return false;

            var ray = targetCamera.ScreenPointToRay(screenPosition);

            // The ground mesh asked directly, when there is one (see MeshMapApplier), instead of
            // a scene-wide ray that reports whatever collider it meets first. Anything standing on
            // the ground -- a tree's click box, a boulder, an authored zone volume -- is hit
            // metres above and beside the ground under the aim point, and the ghost then previews
            // a cell up to a metre off from where the player is pointing.
            var mapApplier = MeshMapApplier.Instance;
            if (mapApplier != null)
            {
                var onGround = mapApplier.TryRaycastGround(ray, out var groundHit);
                // A water building aims at the water's surface (the user, 2026-10-29: the Shipyard
                // would not go onto the water): the archipelago's islands are the only ground
                // there is, so over the open sea the ray met nothing and the ghost stayed stuck on
                // the beach; and a ray through shallow water meets the seabed metres beyond.
                if (_selectedBuilding != null && _selectedBuilding.isWaterCategory && Ships.ShipManager.Instance != null && Ships.ShipManager.Instance.HasSea
                    && (!onGround || groundHit.point.y < Ships.ShipManager.WaterLevel)
                    && new Plane(Vector3.up, new Vector3(0f, Ships.ShipManager.WaterLevel, 0f)).Raycast(ray, out var toSea))
                {
                    point = ray.GetPoint(toSea);
                    return true;
                }
                if (!onGround) return false;
                point = groundHit.point;
                return true;
            }

            // Legacy PNG maps have no ground mesh to query -- fall back to the scene ray, still
            // ignoring triggers so tree/boulder click boxes stay out of it.
            if (!Physics.Raycast(ray, out var hit, 500f, groundLayerMask, QueryTriggerInteraction.Ignore)) return false;

            point = hit.point;
            return true;
        }

        /// <summary>
        /// The ORIGIN cell of a footprint CENTRED on this screen point.
        ///
        /// The raw grid lookup answers "which cell is under this pixel", and placement used that
        /// as the origin -- the footprint's lowest corner -- so a 5x5 Town Hall grew up and to the
        /// right of the crosshair instead of standing on it. The player aims at where the BUILDING
        /// should be, not at where its corner should be.
        /// </summary>
        private bool TryGetPlacementOrigin(Vector2 screenPosition, out Vector2Int origin)
        {
            origin = default;
            if (!TryGetGroundPoint(screenPosition, out var point)) return false;

            // The footprint whose centre lies NEAREST the aim point (2026-11-09): centring on the
            // aimed cell rounded an even footprint half a cell off the dot, always the same way;
            // shifting the point back by (size - 1) / 2 cells first picks the closer of the two.
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);
            var half = GridManager.Instance.CellSize * 0.5f;
            var shifted = point - new Vector3((footprint.x - 1) * half, 0f, (footprint.y - 1) * half);
            origin = SnapMineToVein(GridManager.Instance.WorldToCell(shifted));
            return true;
        }

        /// <summary>
        /// Half the footprint, back from the aimed cell. For an ODD size this puts the aimed cell
        /// exactly in the middle; for an even one the true centre falls on a cell boundary, and
        /// this rounds the building half a cell towards the origin -- there is no cell to centre on.
        ///
        /// Pure and static so it is covered by a test without a scene or a grid.
        /// </summary>
        public static Vector2Int OriginForCentredFootprint(Vector2Int aimCell, Vector2Int footprint)
        {
            return aimCell - new Vector2Int(footprint.x / 2, footprint.y / 2);
        }

        /// <summary>Whether this cell is one of the cells the ghost currently covers -- the confirm tap accepts anywhere on the building, which on a 5x5 is a far easier target than one cell.</summary>
        private bool CoveredByGhost(Vector2Int cell)
        {
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);
            var delta = cell - _currentCell;
            return delta.x >= 0 && delta.y >= 0 && delta.x < footprint.x && delta.y < footprint.y;
        }

        private void UpdateGhost(Vector2Int cell)
        {
            TurnAGateAcrossTheRoad(cell);
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);
            var center = GridManager.Instance.GetFootprintCenterWorld(cell, footprint);

            const bool ghostVisible = true;

            if (_ghostInstance != null)
            {
                if (_ghostInstance.activeSelf != ghostVisible) _ghostInstance.SetActive(ghostVisible);
                if (_preview != null) _preview.SetVisible(ghostVisible);
                else if (_tiles != null) _tiles.SetVisible(ghostVisible);
                else
                {
                    _ghostInstance.transform.position = center;
                    _ghostInstance.transform.rotation = Quaternion.Euler(0f, _rotationSteps * 90f, 0f);
                }
            }

            // What a gatherer or a service (the healer's house) will reach from here, a disc under the ghost.
            // Level 1's radius, because that is what is about to be built -- see
            // HarvestRadiusOverlay for why this is worth showing before the decision rather than
            // after it. Costs nothing for the other 47 buildings: a zero radius hides it.
            if (ghostVisible) HarvestRadiusOverlay.ShowFor(center, HarvestRadiusOverlay.RadiusOf(_selectedBuilding, 1), _selectedBuilding);

            var canPlace = CanPlaceSelectedBuilding(cell, footprint);
            var canAfford = ResourceManager.Instance == null || ResourceManager.Instance.HasEnough(CostOf(_selectedBuilding));
            var hasRequirement = HasRequiredBuilding();
            if (!canAfford) ShortOfMaterialsAt = Time.unscaledTime;
            var ok = canPlace && canAfford && hasRequirement;

            SetStatus(ok, ok ? string.Empty : DescribeBlock(canPlace, canAfford, hasRequirement, cell, footprint));
            // a move: its price in the status line (the ✓ carries it too, PlacementHudController)
            if (_movingNow != null && canPlace) SetStatus(true, Localization.Format("#move_status", MovePrice));

            if (_ghostInstance == null) return;

            _cellInTheWay ??= c => !CanPlaceSelectedBuilding(c, Vector2Int.one, wholeFootprintRules: false);
            if (_tiles != null)
            {
                // the building jumps cell by cell with its cells, like Clash of Clans (the user, 2026-11-09)
                _tiles.Show(center, Quaternion.Euler(0f, _rotationSteps * 90f, 0f), cell, footprint, ok, _cellInTheWay);
                return;
            }
            if (_preview == null) return;
            _preview.Show(GridManager.Instance.GetFootprintCenterWorld(cell, footprint), Quaternion.Euler(0f, _rotationSteps * 90f, 0f),
                cell, footprint, ok, _cellInTheWay);
        }

        /// <summary>
        /// A gate held with its passage over a road turns itself across it: a gate's wall runs along
        /// its own Z at no rotation, so a road running east-west wants none and one running
        /// north-south wants a quarter turn. Off the road the player's own rotation stands. The
        /// passage is the cell under the cursor (the cursor aims a footprint's centre), so turning
        /// keeps it on the road.
        /// </summary>
        private void TurnAGateAcrossTheRoad(Vector2Int cell)
        {
            if (_selectedBuilding != null && _selectedBuilding.isCrossing)
            {
                TurnACrossingOverTheMoat(cell);
                return;
            }
            if (_selectedBuilding == null || !_selectedBuilding.isGate) return;
            var roads = RoadNetwork.Instance;
            if (roads == null) return;
            cell = BuildingData.GatewayCell(cell, RotatedFootprint(_selectedBuilding.footprintSize));
            if (!roads.IsRoad(cell))
            {
                TurnAGateIntoTheFence(cell);
                return;
            }

            var alongX = roads.IsRoad(cell + Vector2Int.left) || roads.IsRoad(cell + Vector2Int.right);
            var alongZ = roads.IsRoad(cell + Vector2Int.down) || roads.IsRoad(cell + Vector2Int.up);
            if (alongX == alongZ) return; // a lone cell or a crossing: no one answer
            var steps = alongX ? 0 : 1;
            if (_rotationSteps % 2 != steps) _rotationSteps = steps;
        }

        /// <summary>
        /// A crossing held over a moat runs across it (the user, 2026-11-02): a moat lying east-west
        /// under the cursor wants the deck north-south (no turn), a moat lying north-south a quarter
        /// turn. A lone moat cell or a crossing of moats leaves the player's own turn.
        /// </summary>
        private void TurnACrossingOverTheMoat(Vector2Int cell)
        {
            if (!Moat.Has(cell)) return;
            var alongX = Moat.Has(cell + Vector2Int.left) || Moat.Has(cell + Vector2Int.right);
            var alongZ = Moat.Has(cell + Vector2Int.down) || Moat.Has(cell + Vector2Int.up);
            if (alongX == alongZ) return;
            var steps = alongX ? 0 : 1;
            if (_rotationSteps % 2 != steps) _rotationSteps = steps;
        }

        /// <summary>
        /// Off the road, a gate held in a fence's line takes the line's way, as a fence piece joins
        /// its neighbours (the user, 2026-10-23): a fence beside it east or west wants the wall
        /// along X (a quarter turn), north or south none. A fortified gate's ends are a cell
        /// further out, so it looks one cell past them.
        /// </summary>
        private void TurnAGateIntoTheFence(Vector2Int gateway)
        {
            var fences = FenceNetwork.Instance;
            if (fences == null) return;
            var steps = GateTurnInAFence(gateway, _selectedBuilding.footprintSize, fences.Connects);
            if (steps.HasValue && _rotationSteps % 2 != steps.Value) _rotationSteps = steps.Value;
        }

        /// <summary>The quarter turns (0 or 1) a gate of this footprint wants with its passage at `gateway`, or null with no fence line to follow (a lone cell, a corner).</summary>
        public static int? GateTurnInAFence(Vector2Int gateway, Vector2Int footprint, Func<Vector2Int, bool> isFence)
        {
            var reach = Mathf.Max(footprint.x, footprint.y) / 2 + 1;
            bool Fence(Vector2Int direction) => isFence(gateway + direction * reach) || (reach > 1 && isFence(gateway + direction));
            var alongX = Fence(Vector2Int.left) || Fence(Vector2Int.right);
            var alongZ = Fence(Vector2Int.down) || Fence(Vector2Int.up);
            if (alongX == alongZ) return null;
            return alongX ? 1 : 0;
        }

        private void SetStatus(bool canConfirm, string status)
        {
            CanConfirm = canConfirm;
            StatusText = status ?? string.Empty;
        }

        /// <summary>
        /// Why this cell is refused, in one short line. The old build had none of this: an
        /// unaffordable building was a red ghost and a log line that scrolled away, and "occupied"
        /// and "you cannot afford it" looked exactly alike.
        /// </summary>
        private string DescribeBlock(bool canPlace, bool canAfford, bool hasRequirement, Vector2Int cell, Vector2Int footprint)
        {
            if (!hasRequirement)
            {
                var required = _selectedBuilding.requiredBuilding;
                return Localization.Format("#place_blocked_requires", required != null ? required.LocalizedName : string.Empty);
            }

            if (!canPlace)
            {
                if (OnlyOneAlreadyStands()) return Localization.Get("#place_blocked_only_one");
                if (OnePerIslandTaken(cell, footprint)) return Localization.Get("#place_blocked_one_per_island");
                if (IsTownHall(_selectedBuilding) && !StartZone.Allows(cell, footprint)) return Localization.Get("#place_blocked_start_zone");
                if (OreDeposit.KindForBuilding(_selectedBuilding.buildingName).HasValue) return Localization.Get("#place_blocked_vein");
                if (!InView(cell, footprint)) return Localization.Get("#place_blocked_fog");
                var mapApplier = MeshMapApplier.Instance;
                if (mapApplier != null && !IslandOpenToBuild(mapApplier, cell, footprint)) return Localization.Get("#place_blocked_no_hero");
                if (mapApplier != null && !FoodSiteAllowed(mapApplier, cell, footprint))
                    return Localization.Get(_selectedBuilding.buildingName == BuildingIds.FisherHut ? "#place_blocked_coast" : "#place_blocked_inland");
                if (IsPlacingLighthouse && IsLighthouse(_selectedBuilding) && !StartZone.Allows(cell, footprint)) return Localization.Get("#place_blocked_start_zone");
                if (_selectedBuilding.isCrossing) return Localization.Get("#place_blocked_crossing");
                if (mapApplier != null && _selectedBuilding.isWaterCategory) return Localization.Get("#place_blocked_water");
                if (mapApplier != null && FootprintTouchesWater(mapApplier, cell, footprint)) return Localization.Get("#place_blocked_land");
                return Localization.Get("#place_blocked_occupied");
            }

            if (!canAfford) return Localization.Format("#place_blocked_cost", MissingResourcesText());

            return string.Empty;
        }

        /// <summary>
        /// Nothing goes up under the fog (the user, 2026-11-22): every cell of the footprint open to view RIGHT NOW --
        /// a building's own clearing, or a villager, hero or ship standing near; when they walk off and the fog closes
        /// again, the place is shut again. The Town Hall and the start chain are exempt; so is a map with no fog on.
        /// </summary>
        private bool InView(Vector2Int cell, Vector2Int footprint)
        {
            var fog = FogOfWarManager.Instance;
            if (fog == null || !fog.IsActive || IsPlacingMandatoryBuilding) return true;
            for (var x = 0; x < footprint.x; x++)
            for (var z = 0; z < footprint.y; z++)
                if (!fog.IsCellRevealed(cell + new Vector2Int(x, z))) return false;
            return true;
        }

        /// <summary>
        /// The archipelago: an island with none of the player's buildings yet takes one only while a
        /// hero stands on it (the user, 2026-11-02: otherwise anything goes up anywhere and the ships
        /// are worth nothing). The Town Hall and its lighthouse are exempt; so is every other map.
        /// </summary>
        private bool IslandOpenToBuild(MeshMapApplier map, Vector2Int cell, Vector2Int footprint)
        {
            if (map.IslandLabels == null || IsPlacingMandatoryBuilding) return true;
            var island = -1;
            for (var x = 0; x < footprint.x && island < 0; x++)
            for (var z = 0; z < footprint.y && island < 0; z++)
                island = map.IslandAt(cell + new Vector2Int(x, z));
            if (island < 0) return true;
            if (Time.unscaledTime >= _islandsCheckedAt + IslandsRecheckSeconds)
            {
                // who stands where and what is built where, at most twice a second while placing
                _islandsCheckedAt = Time.unscaledTime;
                _islandsSettled.Clear();
                _islandsWithHero.Clear();
                var grid = GridManager.Instance;
                foreach (var building in FindObjectsByType<BuildingInstance>(FindObjectsSortMode.None))
                {
                    if (building.IsBot) continue;   // the bot kingdom's, not the town's
                    var at = map.IslandAt(building.OriginCell);
                    if (at >= 0) _islandsSettled.Add(at);
                }
                var roster = Combat.HeroRoster.Instance;
                if (roster != null && grid != null)
                {
                    foreach (var hero in roster.Heroes)
                    {
                        if (hero == null || hero.IsFallen || hero.Unit == null || !hero.Unit.gameObject.activeInHierarchy) continue;
                        var at = map.IslandAt(grid.WorldToCell(hero.Unit.transform.position));
                        if (at >= 0) _islandsWithHero.Add(at);
                    }
                }
            }
            return _islandsSettled.Contains(island) || _islandsWithHero.Contains(island);
        }

        private const float IslandsRecheckSeconds = 0.5f;
        private float _islandsCheckedAt = -1f;
        private readonly HashSet<int> _islandsSettled = new HashSet<int>();
        private readonly HashSet<int> _islandsWithHero = new HashSet<int>();

        /// <summary>
        /// The food rework's sites (the user, 2026-11-02): a Fisher's Hut on the shore -- on land, with
        /// water within fisher_shore_cells of it; a Farm, an Orchard or a Pig Farm off the shore -- no
        /// water within food_inland_cells.
        /// </summary>
        private bool FoodSiteAllowed(MeshMapApplier map, Vector2Int cell, Vector2Int footprint)
        {
            var id = _selectedBuilding != null ? _selectedBuilding.buildingName : null;
            var config = BalanceConfig.Instance;
            if (id == BuildingIds.FisherHut) return WaterWithin(map, cell, footprint, config != null ? config.FisherShoreCells : 2);
            if (id == BuildingIds.Farm || id == BuildingIds.Orchard || id == BuildingIds.PigFarm)
                return !WaterWithin(map, cell, footprint, config != null ? config.FoodInlandCells : 2);
            return true;
        }

        /// <summary>Water within `reach` cells of the footprint's edge.</summary>
        private static bool WaterWithin(MeshMapApplier map, Vector2Int cell, Vector2Int footprint, int reach)
        {
            for (var x = -reach; x < footprint.x + reach; x++)
            for (var z = -reach; z < footprint.y + reach; z++)
                if (map.IsWaterCell(cell + new Vector2Int(x, z))) return true;
            return false;
        }

        private static bool IsTownHall(BuildingData data) => data != null && data.buildingName == BuildingIds.TownHall;

        private static bool IsLighthouse(BuildingData data) => data != null && data.buildingName == Ships.LighthouseAim.BuildingId;

        private static bool FootprintTouchesWater(MeshMapApplier mapApplier, Vector2Int cell, Vector2Int footprint)
        {
            for (var x = 0; x < footprint.x; x++)
            {
                for (var z = 0; z < footprint.y; z++)
                {
                    if (mapApplier.IsWaterCell(cell + new Vector2Int(x, z))) return true;
                }
            }
            return false;
        }

        /// <summary>Only the resources actually short, and by how much -- the full price list is already on the hotbar button.</summary>
        private string MissingResourcesText()
        {
            _costText.Clear();
            var manager = ResourceManager.Instance;

            foreach (var amount in CostOf(_selectedBuilding))
            {
                var have = manager != null ? manager.GetAmount(amount.type) : 0;
                var missing = amount.amount - have;
                if (missing <= 0) continue;

                if (_costText.Length > 0) _costText.Append(", ");
                _costText.Append(ResourceNames.Of(amount.type)).Append(' ').Append(missing);
            }

            return _costText.ToString();
        }

        /// <summary>
        /// GridManager.CanPlace plus a mesh-map-aware exception: a water-category building
        /// (BuildingData.isWaterCategory) may go where a normal building can't (a cell that's
        /// water-blocked), but only within the map's water-placement zone, and its footprint must
        /// be entirely water -- never touching dry Ground. A normal building is the mirror image:
        /// every footprint cell must be dry land. Water itself isn't tracked in GridManager's
        /// occupancy set (see MeshMapApplier), specifically so this exception is possible.
        /// </summary>
        /// <summary>Free ground -- or, for a gate, free ground and road: a gate goes over the road, which stays under it (the user, 2026-10-21).</summary>
        public static bool IsFreeFor(BuildingData data, Vector2Int cell, Vector2Int footprint)
        {
            var grid = GridManager.Instance;
            var ore = data != null ? OreDeposit.KindForBuilding(data.buildingName) : null;
            if (ore.HasValue) return IsFreeVein(ore.Value, cell, footprint);
            if (data != null && data.isCrossing)
            {
                // free ground (water, which the grid does not hold) or a moat no crossing spans yet
                for (var x = 0; x < footprint.x; x++)
                for (var z = 0; z < footprint.y; z++)
                {
                    var c = cell + new Vector2Int(x, z);
                    if (grid.IsAreaFree(c, Vector2Int.one) || (Moat.Has(c) && !Moat.IsSpanned(c))) continue;
                    return false;
                }
                return true;
            }
            if (data != null && data.isRoad)
            {
                // a road may go UNDER a standing gate's way through -- a gate's one cell, a barbican's middle one -- as a
                // gate may go onto a road (the user, 2026-11-19)
                var roadNet = RoadNetwork.Instance;
                for (var x = 0; x < footprint.x; x++)
                for (var z = 0; z < footprint.y; z++)
                {
                    var c = cell + new Vector2Int(x, z);
                    if (grid.IsAreaFree(c, Vector2Int.one)) continue;
                    if (IsGatewayOfStandingGate(c) && (roadNet == null || !roadNet.IsRoad(c))) continue;
                    return false;
                }
                return true;
            }
            if (data == null || !data.isGate) return grid.IsAreaFree(cell, footprint);

            // Only the way through may sit on the road; the walls either side need clear ground.
            var roads = RoadNetwork.Instance;
            var gateway = BuildingData.GatewayCell(cell, footprint);
            for (var x = 0; x < footprint.x; x++)
            {
                for (var z = 0; z < footprint.y; z++)
                {
                    var c = cell + new Vector2Int(x, z);
                    if (grid.IsAreaFree(c, Vector2Int.one)) continue;
                    if (c == gateway && roads != null && roads.IsRoad(c) && !BuildingInstance.GateStandsOn(c)) continue;
                    return false;
                }
            }
            return true;
        }

        /// <summary>A standing gate's (the player's or the bot's) way-through cell.</summary>
        private static bool IsGatewayOfStandingGate(Vector2Int c)
        {
            foreach (var gate in BuildingInstance.GatesStanding)
                if (gate != null && BuildingData.GatewayCell(gate.OriginCell, gate.RotatedFootprint()) == c) return true;
            return false;
        }

        /// <summary>A mine fits only exactly over a vein of its own ore that no mine stands on yet (the user, 2026-10-21).</summary>
        private static bool IsFreeVein(OreKind kind, Vector2Int cell, Vector2Int footprint)
        {
            var vein = OreDeposit.At(cell);
            return vein != null && vein.Kind == kind && vein.Origin == cell && vein.Mine == null && footprint == OreDeposit.Size;
        }

        /// <summary>
        /// A mine in hand is drawn to the nearest free vein of its ore within a few cells of where
        /// the player aims -- landing a 2x2 exactly on a 2x2 patch by finger would be a chore.
        /// </summary>
        private Vector2Int SnapMineToVein(Vector2Int origin)
        {
            var ore = _selectedBuilding != null ? OreDeposit.KindForBuilding(_selectedBuilding.buildingName) : null;
            if (!ore.HasValue) return origin;

            const int snapCells = 4;
            OreDeposit best = null;
            var bestDistance = int.MaxValue;
            foreach (var vein in OreDeposit.All)
            {
                if (vein.Kind != ore.Value || vein.Mine != null) continue;
                var d = vein.Origin - origin;
                var distance = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
                if (distance > snapCells || distance >= bestDistance) continue;
                best = vein;
                bestDistance = distance;
            }
            return best != null ? best.Origin : origin;
        }

        /// <summary>Whether the selected building is one a town has only one of, and it already stands (or is going up).</summary>
        private bool OnlyOneAlreadyStands()
        {
            if (_selectedBuilding == null || !BuildingIds.OnlyOne.Contains(_selectedBuilding.buildingName)) return false;
            if (Time.unscaledTime < _onlyOneCheckedAt + IslandsRecheckSeconds) return _onlyOneStands;
            _onlyOneCheckedAt = Time.unscaledTime;
            _onlyOneStands = false;
            foreach (var building in FindObjectsByType<BuildingInstance>(FindObjectsSortMode.None))
                if (!building.IsBot && building.Data != null && building.Data.buildingName == _selectedBuilding.buildingName) _onlyOneStands = true;
            return _onlyOneStands;
        }

        /// <summary>The selected building is one an island has only one of (BuildingIds.OnePerIsland), and the island under
        /// `cell` already has it (standing or going up).</summary>
        private bool OnePerIslandTaken(Vector2Int cell, Vector2Int footprint)
        {
            if (_selectedBuilding == null || !BuildingIds.OnePerIsland.Contains(_selectedBuilding.buildingName)) return false;
            var island = Citizens.HousePeople.IslandOf(GridManager.Instance.GetFootprintCenterWorld(cell, footprint));
            var all = BuildingInstance.All;
            for (var i = 0; i < all.Count; i++)
            {
                var b = all[i];
                if (b == null || b.IsBot || b.Data == null || b.Data.buildingName != _selectedBuilding.buildingName) continue;
                if (Citizens.HousePeople.IslandOf(b) == island) return true;
            }
            return false;
        }

        private float _onlyOneCheckedAt = -100f;
        private bool _onlyOneStands;

        /// <summary>
        /// Every cell some placing of the held building would cover, its origin within [from, to] at the current
        /// turn -- where it can go (the tutorial outlines the Shipyard's shore, the user 2026-11-06). Costly: once.
        /// </summary>
        public void CellsItCanCover(Vector2Int from, Vector2Int to, HashSet<Vector2Int> into)
        {
            if (_selectedBuilding == null || GridManager.Instance == null) return;
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);
            for (var z = from.y; z <= to.y; z++)
            for (var x = from.x; x <= to.x; x++)
            {
                var origin = new Vector2Int(x, z);
                if (!CanPlaceSelectedBuilding(origin, footprint)) continue;
                for (var dz = 0; dz < footprint.y; dz++)
                for (var dx = 0; dx < footprint.x; dx++) into.Add(new Vector2Int(x + dx, z + dz));
            }
        }

        private bool CanPlaceSelectedBuilding(Vector2Int cell, Vector2Int footprint, bool wholeFootprintRules = true)
        {
            if (!GridManager.Instance.IsWithinBounds(cell, footprint) || !IsFreeFor(_selectedBuilding, cell, footprint)) return false;
            if (_movingNow == null && OnlyOneAlreadyStands()) return false;
            if (_movingNow == null && OnePerIslandTaken(cell, footprint)) return false;
            // a move stays on its own island (its residents and workers are bound to it)
            if (_movingNow != null && !Citizens.HousePeople.Same(Citizens.HousePeople.IslandOf(GridManager.Instance.GetFootprintCenterWorld(cell, footprint)),
                    Citizens.HousePeople.IslandOf(_movingNow))) return false;
            // the start zone is a rule about the whole building, not about any one cell of it
            if (wholeFootprintRules && IsTownHall(_selectedBuilding) && !StartZone.Allows(cell, footprint)) return false;
            // the mandatory lighthouse goes in the same yellow zone, anywhere on its land -- not only
            // at the shore (the user, 2026-11-02)
            if (wholeFootprintRules && IsPlacingLighthouse && IsLighthouse(_selectedBuilding) && !StartZone.Allows(cell, footprint)) return false;

            if (!InView(cell, footprint)) return false;

            var mapApplier = MeshMapApplier.Instance;
            if (mapApplier == null) return true;
            if (wholeFootprintRules && !IslandOpenToBuild(mapApplier, cell, footprint)) return false;
            if (wholeFootprintRules && !FoodSiteAllowed(mapApplier, cell, footprint)) return false;

            var inWater = 0;
            for (var x = 0; x < footprint.x; x++)
            {
                for (var z = 0; z < footprint.y; z++)
                {
                    var c = cell + new Vector2Int(x, z);
                    // The slopes of the map's hills and mountains: scenery, never a building site.
                    if (mapApplier.IsNoBuildCell(c)) return false;
                    var isWater = mapApplier.IsWaterCell(c);

                    // a crossing: over a moat or shallow water (the user, 2026-11-02); a Drawbridge
                    // over a one-cell moat may rest its other leaf on the bank
                    if (_selectedBuilding.isCrossing)
                    {
                        if (Moat.Has(c) || (isWater && mapApplier.IsWaterPlacementZone(c)))
                        {
                            inWater++;
                            continue;
                        }
                        if (!isWater) continue;
                        return false;
                    }

                    if (_selectedBuilding.isWaterCategory)
                    {
                        if (isWater && mapApplier.IsWaterPlacementZone(c))
                        {
                            inWater++;
                            continue;
                        }
                        // a water building may run up onto the shore it stands at (the user,
                        // 2026-10-29: the Shipyard would not go down at the beach)
                        if (!isWater) continue;
                        return false;
                    }

                    if (!isWater) continue;
                    return false;
                }
            }
            // ...as long as at least half of it stands in the water
            // a crossing crosses something: at least one cell over the moat or the water
            if (_selectedBuilding.isCrossing && inWater == 0) return false;
            if (_selectedBuilding.isWaterCategory && !_selectedBuilding.isCrossing && wholeFootprintRules && inWater * 2 < footprint.x * footprint.y) return false;
            return true;
        }

        /// <summary>True if _selectedBuilding.requiredBuilding is unset, or at least one instance of it already exists (see BuildingInstance.HasAny) -- e.g. a Cottage needs a House placed first.</summary>
        private bool HasRequiredBuilding()
        {
            // a run's nine buildings wait on nothing but wood and stone -- and one sawmill, one quarry
            if (Invasion.InvasionRules.Active) return !Invasion.InvasionRules.AtLimit(_selectedBuilding);
            // the tutorial's four, one of each, waiting on nothing
            if (Tutorial.TutorialMode.IsActive) return !Tutorial.TutorialRules.AtLimit(_selectedBuilding);
            var required = _selectedBuilding.requiredBuilding;
            return required == null || BuildingInstance.HasAny(required.buildingName);
        }

        private void TryPlace(Vector2Int cell)
        {
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);
            if (!CanPlaceSelectedBuilding(cell, footprint)) return;
            if (_movingNow != null)
            {
                FinishMove(cell);
                return;
            }
            if (!HasRequiredBuilding()) return;

            var placedData = _selectedBuilding;
            var wasChainLink = _chainLink != null && placedData == _chainLink;
            var placedFootprint = RotatedFootprint(placedData.footprintSize);
            if (!PlaceAt(cell)) return;
            if (Tutorial.TutorialMode.IsActive) _tutorialLast = GridManager.Instance.GetFootprintCenterWorld(cell, placedFootprint);
            // the first of its kind: a happy moment for the rate-us window (the user, 2026-11-11)
            if (BuildingInstance.CountOf(placedData.buildingName) == 1) UI.RateUsDirector.Note("first_building");

            // Roads and fences stay in hand, and the next piece is offered right after this one.
            if (!placedData.keepSelectedAfterPlacement)
            {
                ClearSelection();
                // the Town Hall down: the King steps out before it, a research ship waits at the
                // shore (the user, 2026-11-02), and the lighthouse is next
                if (placedData == mandatoryFirstBuilding)
                {
                    GiveStartingParty();
                    // a new sandbox game opens with nothing: no store holds anything until the chain stands, and the
                    // chain lays its own reward in (the user, 2026-11-17; start_* stay for the other modes)
                    if (StoreLedger.Sandbox && ResourceManager.Instance != null)
                    {
                        ResourceManager.Instance.SetAmount(ResourceType.Wood, 0);
                        ResourceManager.Instance.SetAmount(ResourceType.Stone, 0);
                        ResourceManager.Instance.SetAmount(ResourceType.Food, 0);
                        ResourceManager.Instance.SetAmount(ResourceType.Gold, 0);
                        ResourceManager.Instance.SetAmount(ResourceType.Coins, 0);
                    }
                    _chainFresh = true;
                    TryBeginChain();
                }
                // a link of the start chain down: the next one into the hand (or the reward)
                else if (wasChainLink) TryBeginChain();
            }
            else
            {
                OfferNextPiece(cell);
                RefreshTargetCell();
            }
        }

        /// <summary>
        /// Puts the next road or fence piece right after the one just laid: on in the direction of
        /// the last two, or -- for the first piece -- towards the right of the screen, the way a
        /// line is read. A touch screen glides the camera one piece along so the aim point is on
        /// it; a mouse holds the offer until it moves.
        /// </summary>
        private void OfferNextPiece(Vector2Int placed)
        {
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);
            var delta = placed - _lastPiece;
            if (_hasLastPiece && Mathf.Abs(delta.x) + Mathf.Abs(delta.y) > 0 && (delta.x == 0 || delta.y == 0)
                && Mathf.Abs(delta.x) <= footprint.x && Mathf.Abs(delta.y) <= footprint.y)
            {
                _pieceStep = new Vector2Int(Math.Sign(delta.x) * footprint.x, Math.Sign(delta.y) * footprint.y);
            }
            else
            {
                _pieceStep = ScreenRightStep(footprint);
            }
            _hasLastPiece = true;
            _lastPiece = placed;

            var next = placed + _pieceStep;
            _offeredOrigin = next;
            _offeredAtMouse = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

            if (UsesTouchAiming && cameraController != null)
            {
                var grid = GridManager.Instance;
                var shift = grid.CellToWorld(next) - grid.CellToWorld(placed);
                cameraController.FocusOn(cameraController.transform.position + shift);
            }
        }

        /// <summary>The grid step that runs most nearly to the right across the screen.</summary>
        private Vector2Int ScreenRightStep(Vector2Int footprint)
        {
            var right = targetCamera != null ? targetCamera.transform.right : Vector3.right;
            return Mathf.Abs(right.x) >= Mathf.Abs(right.z)
                ? new Vector2Int(right.x >= 0f ? footprint.x : -footprint.x, 0)
                : new Vector2Int(0, right.z >= 0f ? footprint.y : -footprint.y);
        }

        /// <summary>
        /// Whether the next piece is still where it was offered. On touch: while the camera glides
        /// there, and after that for as long as the aim point rests on it -- a pan of the player's
        /// own takes the ghost back to the aim point. With a mouse: until the mouse moves.
        /// </summary>
        private bool OfferStillStands()
        {
            if (!_offeredOrigin.HasValue) return false;
            if (UsesTouchAiming)
            {
                if (cameraController != null && cameraController.IsFocusing) return true;
                if (TryGetPlacementOrigin(CurrentAimScreenPosition, out var aim) && aim == _offeredOrigin.Value) return true;
            }
            else if (Mouse.current == null || (Mouse.current.position.ReadValue() - _offeredAtMouse).sqrMagnitude < 16f)
            {
                return true;
            }
            _offeredOrigin = null;
            return false;
        }

        // The middle of the last building put down in the tutorial: the next one is offered beside it.
        private Vector3? _tutorialLast;

        // How far from the wanted place the tutorial looks for room, in cells.
        private const int TutorialSearchCells = 12;

        /// <summary>
        /// The tutorial (the user, 2026-12-05): a building taken from the menu stands at once on the nearest free place
        /// beside the last one put down -- the player only presses the tick. The Town Hall goes to the middle of its
        /// yellow zone, the Shipyard to the shore the map marked for it. The camera glides there (as for the next road
        /// piece, OfferNextPiece); a pan of the player's own takes the ghost back to the aim point.
        /// </summary>
        private void OfferTutorialSpot()
        {
            var grid = GridManager.Instance;
            var map = MeshMapApplier.Instance;
            if (grid == null || _selectedBuilding == null) return;
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);

            Vector3 anchor;
            if (_selectedBuilding.buildingName == Ships.ShipManager.ShipyardId && map != null && map.TryTutorialSpot("shipyard", out var shore)) anchor = shore;
            else if (_tutorialLast.HasValue) anchor = _tutorialLast.Value;
            else if (map != null && map.CurrentMap != null && map.CurrentMap.TownHallZone.Length >= 3) anchor = StartZone.Centre(map.CurrentMap.TownHallZone);
            else return;

            // rings outwards from the anchor; on the first ring with room, the place whose middle is nearest it
            var start = grid.WorldToCell(anchor) - new Vector2Int(footprint.x / 2, footprint.y / 2);
            Vector2Int? best = null;
            var bestDistance = float.MaxValue;
            for (var r = 0; r <= TutorialSearchCells && !best.HasValue; r++)
            for (var dy = -r; dy <= r; dy++)
            for (var dx = -r; dx <= r; dx++)
            {
                if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                var cell = start + new Vector2Int(dx, dy);
                if (!CanPlaceSelectedBuilding(cell, footprint)) continue;
                var middle = grid.GetFootprintCenterWorld(cell, footprint);
                var distance = (new Vector2(middle.x, middle.z) - new Vector2(anchor.x, anchor.z)).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = cell;
            }
            if (!best.HasValue) return;

            _offeredOrigin = best.Value;
            _offeredAtMouse = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            if (!UsesTouchAiming || cameraController == null) return;
            // the ghost is pinned to the aim point: the world moves under it until the place is there
            if (TryGetPlacementOrigin(CurrentAimScreenPosition, out var aim))
                cameraController.FocusOn(cameraController.transform.position + (grid.CellToWorld(best.Value) - grid.CellToWorld(aim)));
            else cameraController.FocusOn(grid.GetFootprintCenterWorld(best.Value, footprint));
        }

        /// <summary>
        /// Spends and builds, with no opinion about what happens to the selection afterwards --
        /// roads and fences stay in hand afterwards, everything else is put down.
        /// </summary>
        private bool PlaceAt(Vector2Int cell)
        {
            var footprint = RotatedFootprint(_selectedBuilding.footprintSize);

            if (ResourceManager.Instance != null && !ResourceManager.Instance.TrySpend(CostOf(_selectedBuilding)))
            {
                // The status line above the confirm button already says what is missing; the log
                // line is what a player who tapped without looking at it will find afterwards.
                EventLogManager.Instance?.Log(Localization.Format("#log_build_no_resources", _selectedBuilding.LocalizedName));
                return false;
            }

            var center = GridManager.Instance.GetFootprintCenterWorld(cell, footprint);
            var rotation = Quaternion.Euler(0f, _rotationSteps * 90f, 0f);
            var instance = Instantiate(_selectedBuilding.prefab, center, rotation);

            var buildingInstance = instance.GetComponent<BuildingInstance>();
            if (buildingInstance == null) buildingInstance = instance.AddComponent<BuildingInstance>();
            buildingInstance.Initialize(_selectedBuilding, cell, _rotationSteps);
            // A building takes time to put up and does nothing meanwhile (the user, 2026-10-22 for a
            // run, 2026-10-25 for the sandbox too) -- all but the Town Hall the game starts with.
            if (_selectedBuilding != mandatoryFirstBuilding && _selectedBuilding != _freeNow) buildingInstance.BuildOnTimer(_selectedBuilding.BuildSeconds(1));

            GridManager.Instance.SetAreaOccupied(cell, footprint, true);
            BuildSound.Placed();

            if (_selectedBuilding.isRoad && RoadNetwork.Instance != null)
            {
                for (var x = 0; x < footprint.x; x++)
                {
                    for (var z = 0; z < footprint.y; z++)
                    {
                        RoadNetwork.Instance.RegisterRoad(cell + new Vector2Int(x, z));
                    }
                }
            }

            var placedData = _selectedBuilding;
            // the piggy bank's tasks: a road piece at once; a building once it stands (now, or when its scaffolding comes down)
            if (placedData.isRoad) Core.PiggyTasks.Report(Core.PiggyTasks.Road);
            else if (buildingInstance.Site == null) Core.PiggyTasks.Built(placedData);

            // Roads excluded -- laying a dozen tiles in a row would otherwise flood the log out
            // of usefulness (see EventLogManager).
            if (!placedData.isRoad) EventLogManager.Instance?.Log(Localization.Format("#log_built", placedData.LocalizedName));

            if (_chainLink != null && placedData == _chainLink)
            {
                _chainLink = null;
                _freeNow = null;
            }

            if (placedData == mandatoryFirstBuilding && !_mandatoryBuildingPlaced)
            {
                _mandatoryBuildingPlaced = true;
                // The mandatory Town Hall's own reveal already ran above (Initialize runs before
                // this point) -- fog only starts covering the rest of the map from here.
                FogOfWarManager.Instance?.Activate();
            }

            // A puff of dust as it lands -- not for a road, which is barely more than paint on the ground.
            if (!placedData.isRoad)
            {
                var size = GridManager.Instance.CellSize;
                DustPuff.Spawn(center, new Vector2(footprint.x * size, footprint.y * size));
            }

            OnBuildingPlaced?.Invoke(placedData);
            return true;
        }
    }
}
