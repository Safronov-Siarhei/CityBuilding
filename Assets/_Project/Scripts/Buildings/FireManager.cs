using System.Collections.Generic;
using CityBuilder.Citizens;
using CityBuilder.Core;
using CityBuilder.Resources;
using UnityEngine;

namespace CityBuilder.Buildings
{
    /// <summary>
    /// Sandbox fires v2 (the user, 2026-11-14; the rules in Design/features/hazards-fire-sickness.md).
    /// The old fires (chance = decay) died with decay (OFF since 2026-10-25); these are the sandbox's only.
    ///
    /// - Once a game day every burnable building (FireRules.Burns) may catch: fire_chance_per_day,
    ///   x fire_dry_mult with no water within fire_water_cells, x fire_prevent_mult on an island whose
    ///   Пожарная бригада is level fire_prevent_level. Not in the first hazard_grace_sec of a town,
    ///   nor while the banner's shield lasts.
    /// - Other fires: a touching neighbour (BuildingFire), an orc torchbearer (Combat.TorchErrand),
    ///   lightning (Thunderstorm).
    /// - The CREWS: a Пожарная бригада's workers answer every fire on their island (no radius): each
    ///   runs to the nearest water (a well, the sea, a river), fills his bucket (fire_fill_sec), runs to
    ///   the fire and pours (fire_bucket; fire_bucket_big from its level 2), and again until it is out.
    ///   Level 3: a barrel at the station (the first trip is already full); level 4: they run
    ///   fire_fast_mult faster. No brigade on the island: nobody puts it out.
    /// - The BANNER: fire destroyed fire_banner_share of the player's buildings within
    ///   fire_banner_window_sec -> the game pauses and FireBanner offers to put every fire out (an ad
    ///   or fire_end_crystals), which also shields the town for fire_shield_sec.
    /// </summary>
    public class FireManager : MonoBehaviour
    {
        public static FireManager Instance { get; private set; }

        public const string BrigadeId = "FireBrigade";
        private const float DispatchSeconds = 0.5f;
        private const float NoticeEverySeconds = 30f;
        private const float ArriveMeters = 0.7f;

        [SerializeField] private Material flameMaterial;
        [SerializeField] private Material smokeMaterial;
        [SerializeField] private Material markMaterial;
        [SerializeField] private GameObject bucketModel;    // ToolFireBucket (Tools/blender/tools.py), approved 2026-11-14

        public Material FlameMaterial => flameMaterial;
        public Material SmokeMaterial => smokeMaterial;
        public Material MarkMaterial => markMaterial;

        /// <summary>Seconds left of the banner's shield: no fire starts meanwhile.</summary>
        public float ShieldLeft { get; private set; }

        private enum Leg { ToWater, Filling, ToFire }

        private class Crew
        {
            public CitizenAgent Agent;
            public BuildingInstance Brigade;
            public BuildingFire Fire;
            public Leg Leg;
            public float Timer;
            public Vector3 Goal;
            public bool Full;
            public GameObject Bucket;
            public GameObject Water;   // the bucket's "Water" child: shown while it is full
            public float Stuck;        // seconds stood still short of the goal (Arrived)
        }

        private readonly List<Crew> _crews = new List<Crew>();
        private readonly List<BuildingFire> _fires = new List<BuildingFire>();

        /// <summary>Fires burning now (the rate-us window waits while any burns).</summary>
        public int Burning
        {
            get
            {
                var n = 0;
                foreach (var f in _fires) if (f != null) n++;
                return n;
            }
        }
        private readonly List<CitizenAgent> _workers = new List<CitizenAgent>();
        private readonly List<float> _burnt = new List<float>();
        // this fire's losses (the user, 2026-11-19): every building it took down, each within fire_banner_window_sec of the
        // one before -- the fire banner pays fire_comp_share of their restore price on top of putting it out
        private readonly List<(float at, BuildingData data, int level)> _episode = new List<(float, BuildingData, int)>();

        /// <summary>What the fire banner gives back now (fire_comp_share of the restore price of what this fire took down).</summary>
        public List<ResourceAmount> Compensation()
        {
            var total = new List<ResourceAmount>();
            var share = BalanceConfig.Instance != null ? BalanceConfig.Instance.FireCompShare : 0.5f;
            if (share <= 0f) return total;
            foreach (var lost in _episode)
            {
                foreach (var a in BuildingRuin.RestoreCostOf(lost.data, lost.level))
                {
                    var known = total.Find(c => c.type == a.type);
                    if (known != null) known.amount += a.amount;
                    else total.Add(new ResourceAmount { type = a.type, amount = a.amount });
                }
            }
            foreach (var a in total) a.amount = Mathf.CeilToInt(a.amount * share);
            total.RemoveAll(a => a.amount <= 0);
            return total;
        }
        private readonly Dictionary<int, float> _told = new Dictionary<int, float>();
        private float _dispatchIn;
        private static Mesh _markQuad;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (GameCalendar.Instance != null) GameCalendar.Instance.OnDayPassed += PassDay;
        }

        private void OnDestroy()
        {
            if (GameCalendar.Instance != null) GameCalendar.Instance.OnDayPassed -= PassDay;
            if (Instance == this) Instance = null;
        }

        /// <summary>The first minutes of a town: neither fires nor illness (hazard_grace_sec, MigrationManager).</summary>
        public static bool InGrace => MigrationManager.Instance != null && MigrationManager.Instance.HazardGraceRemaining > 0f;

        // the world's «Пожары: Выкл» (WorldSettings): no fire starts, the burning ones burn out
        private static bool CanStart => FireRules.Active && Core.WorldSettings.Current.fires && !InGrace && (Instance == null || Instance.ShieldLeft <= 0f);

        /// <summary>One game day of fire risk. Public so a test can pass a day.</summary>
        public void PassDay()
        {
            if (!CanStart) return;
            var config = BalanceConfig.Instance;
            var standing = new List<BuildingInstance>(BuildingInstance.All);
            // burnable buildings per island: a young island (under fire_small_island of them) burns less (the user, 2026-11-19)
            var burnable = new Dictionary<int, int>();
            foreach (var b in standing)
            {
                if (!FireRules.Burns(b)) continue;
                var island = HousePeople.IslandOf(b);
                burnable.TryGetValue(island, out var n);
                burnable[island] = n + 1;
            }
            foreach (var b in standing)
            {
                if (!FireRules.Burns(b) || b.GetComponent<BuildingFire>() != null) continue;
                var chance = config.FireChancePerDay;
                if (burnable.TryGetValue(HousePeople.IslandOf(b), out var onIsland) && onIsland < config.FireSmallIsland)
                    chance *= config.FireSmallIslandMultiplier;
                if (!FireRules.WaterNear(b)) chance *= config.FireDryMultiplier;
                if (BrigadeLevelOn(HousePeople.IslandOf(b)) >= config.FirePreventLevel) chance *= config.FirePreventMultiplier;
                if (Random.value < chance) Ignite(b, "#log_fire_started");
            }
        }

        /// <summary>
        /// Sets a building alight (sandbox, a burnable one, no shield or grace). Anybody inside dies
        /// (ResidentVisits). `force` for a save's fires, which the shield must not put out.
        /// </summary>
        public static BuildingFire Ignite(BuildingInstance building, string logKey = null, bool force = false)
        {
            if (building == null || building.GetComponent<BuildingFire>() != null) return null;
            if (!FireRules.Burns(building)) return null;
            if (!force && !CanStart) return null;
            var fire = building.gameObject.AddComponent<BuildingFire>();
            Instance?._fires.Add(fire);
            // a new fire (not one spreading, not one a save brings back): its cause = the log key's end
            if (logKey != null && logKey != "#log_fire_spread") SandboxAnalytics.Log("sb_fire", "cause", logKey.Replace("#log_fire_", ""));
            ResidentVisits.Instance?.Burned(building);
            if (logKey != null)
                EventLogManager.Instance?.Post(GameEvent.About(building, Localization.Format(logKey,
                    building.Data != null ? building.Data.LocalizedName : string.Empty), EventSeverity.Danger, EventGlyph.Fire));
            Instance?.TellNoBrigade(building);
            return fire;
        }

        /// <summary>A fire's try at the burnable buildings touching it (BuildingFire, every fire_spread_every_sec).</summary>
        public void SpreadFrom(BuildingInstance source)
        {
            if (source == null || !CanStart) return;
            var chance = BalanceConfig.Instance.FireSpreadChance;
            var all = new List<BuildingInstance>(BuildingInstance.All);
            foreach (var b in all)
            {
                if (b == source || b.GetComponent<BuildingFire>() != null || !FireRules.Burns(b)) continue;
                if (!FireRules.Touching(source, b)) continue;
                if (Random.value < chance) Ignite(b, "#log_fire_spread");
            }
        }

        /// <summary>A building the fire took down: counted for the banner.</summary>
        public void RecordBurnt(BuildingInstance building)
        {
            if (!FireRules.Active) return;
            var config = BalanceConfig.Instance;
            var now = Time.time;
            // a new fire after a long quiet starts its own count of losses
            if (_episode.Count > 0 && now - _episode[_episode.Count - 1].at > config.FireBannerWindowSeconds) _episode.Clear();
            if (building != null && !building.IsBot && building.Data != null) _episode.Add((now, building.Data, building.Level));
            _burnt.Add(now);
            _burnt.RemoveAll(t => now - t > config.FireBannerWindowSeconds);
            var standing = 0;
            foreach (var b in BuildingInstance.All)
                if (b != null && !b.IsBot && b.Data != null && b.CurrentHealth > 0 && !b.Data.IsGroundWork) standing++;
            // a small town is spared the banner (the user, 2026-11-19): a big enough town and enough lost in the window
            if (standing + _burnt.Count < config.FireBannerMinBuildings || _burnt.Count < config.FireBannerMinBurnt) return;
            if (_burnt.Count < config.FireBannerShare * Mathf.Max(1, standing + _burnt.Count)) return;
            _burnt.Clear();
            UI.FireBanner.Instance?.Show(0);
        }

        /// <summary>The banner: every fire out, and the shield up for fire_shield_sec.</summary>
        public void EndByBanner()
        {
            SandboxAnalytics.Log("sb_fire_banner");
            // the compensation first: half the restore price of what this fire took (the user, 2026-11-19), past the stores'
            // ceiling into the Town Hall like any gift
            var resources = ResourceManager.Instance;
            var comp = Compensation();
            if (resources != null)
                foreach (var a in comp) resources.AddOverCapacity(a.type, a.amount);
            if (comp.Count > 0)
                EventLogManager.Instance?.Post(GameEvent.ForSettlement(Localization.Format("#log_fire_comp", CompensationText(comp)),
                    EventSeverity.Good, EventGlyph.Check, BrigadeId));
            _episode.Clear();
            ExtinguishAll();
            ShieldLeft = Mathf.Max(ShieldLeft, BalanceConfig.Instance.FireShieldSeconds);
            EventLogManager.Instance?.Post(GameEvent.ForSettlement(Localization.Format("#log_fire_shield",
                Mathf.RoundToInt(ShieldLeft / 60f)), EventSeverity.Good, EventGlyph.Check, BrigadeId));
        }

        /// <summary>«12 дерево, 8 камень» -- the compensation in words (the banner, the log).</summary>
        public static string CompensationText(List<ResourceAmount> comp)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var a in comp)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(a.amount).Append(' ').Append(ResourceNames.Of(a.type));
            }
            return sb.ToString();
        }

        public void ExtinguishAll()
        {
            foreach (var f in new List<BuildingFire>(_fires)) if (f != null) f.Out(false);
            _fires.Clear();
        }

        public IEnumerable<BuildingFire> Fires
        {
            get
            {
                _fires.RemoveAll(f => f == null);
                return _fires;
            }
        }

        // ---------------------------------------------------------------- the crews

        private void Update()
        {
            if (ShieldLeft > 0f) ShieldLeft = Mathf.Max(0f, ShieldLeft - Time.deltaTime);
            _fires.RemoveAll(f => f == null);
            for (var i = _crews.Count - 1; i >= 0; i--)
                if (!Step(_crews[i])) Release(i);
            if (_fires.Count == 0) return;
            _dispatchIn -= Time.deltaTime;
            if (_dispatchIn > 0f) return;
            _dispatchIn = DispatchSeconds;
            Dispatch();
        }

        /// <summary>Every brigade's free workers to the nearest fire on its island.</summary>
        private void Dispatch()
        {
            var visuals = CitizenVisualsManager.Instance;
            if (visuals == null) return;
            foreach (var brigade in BuildingInstance.All)
            {
                if (!IsBrigade(brigade)) continue;
                var island = HousePeople.IslandOf(brigade);
                var production = brigade.GetComponent<ProductionBuilding>();
                if (production == null) continue;
                visuals.WorkersAt(production, _workers);
                foreach (var agent in _workers)
                {
                    if (agent == null || Busy(agent)) continue;
                    var fire = NearestFire(agent.transform.position, island);
                    if (fire == null) break;
                    var crew = new Crew { Agent = agent, Brigade = brigade, Fire = fire, Full = brigade.Level >= BalanceConfig.Instance.FireBarrelLevel };
                    agent.SpeedBonus = brigade.Level >= BalanceConfig.Instance.FireFastLevel ? BalanceConfig.Instance.FireFastMultiplier : 1f;
                    Bucket(crew);
                    _crews.Add(crew);
                    if (crew.Full) GoToFire(crew);
                    else GoToWater(crew);
                }
            }
        }

        private bool Busy(CitizenAgent agent)
        {
            foreach (var c in _crews) if (c.Agent == agent) return true;
            return false;
        }

        private BuildingFire NearestFire(Vector3 from, int island)
        {
            BuildingFire best = null;
            var bestD = float.MaxValue;
            foreach (var f in _fires)
            {
                if (f == null || !HousePeople.Same(HousePeople.IslandOf(f.transform.position), island)) continue;
                var d = (f.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        /// <summary>One crew's frame. False when the job is over (the fire out, the man gone).</summary>
        private bool Step(Crew c)
        {
            if (c.Agent == null || c.Brigade == null) return false;
            if (c.Water != null && c.Water.activeSelf != c.Full) c.Water.SetActive(c.Full);
            if (c.Fire == null)
            {
                // this fire is out: another on the island, or home
                c.Fire = NearestFire(c.Agent.transform.position, HousePeople.IslandOf(c.Brigade));
                if (c.Fire == null) return false;
                if (c.Full) GoToFire(c);
                else GoToWater(c);
            }
            // a man who stopped short and cannot get on is let go (Arrived gives him a few tries)
            if (c.Stuck > StuckGiveUpSeconds) return false;
            switch (c.Leg)
            {
                case Leg.ToWater:
                    if (!Arrived(c)) return true;
                    c.Leg = Leg.Filling;
                    c.Timer = BalanceConfig.Instance.FireFillSeconds;
                    return true;
                case Leg.Filling:
                    c.Timer -= Time.deltaTime;
                    if (c.Timer > 0f) return true;
                    c.Full = true;
                    GoToFire(c);
                    return true;
                default:
                    if (!Arrived(c)) return true;
                    var config = BalanceConfig.Instance;
                    var bucket = c.Brigade.Level >= config.FireBucketBigLevel ? config.FireBucketBig : config.FireBucket;
                    c.Full = false;
                    if (c.Fire.Douse(bucket)) c.Fire = null;
                    else GoToWater(c);
                    return true;
            }
        }

        // A man who STOPPED counted as arrived wherever he stood (the user, 2026-11-20: a fire went out in 2 seconds,
        // three times -- a walk that never started "arrived" at once, filled and poured in a second): now he must
        // stand near the goal; stopped short he is sent again, and let go after StuckGiveUpSeconds.
        private const float StopNearMeters = 4f;
        private const float StuckGiveUpSeconds = 8f;

        private bool Arrived(Crew c)
        {
            var to = c.Goal - c.Agent.transform.position;
            to.y = 0f;
            var d = to.magnitude;
            if (d <= ArriveMeters) { c.Stuck = 0f; return true; }
            if (c.Agent.ManualMoving) { c.Stuck = 0f; return false; }
            // stopped: near enough (a door inside the building's footprint, the water's edge) is there
            if (d <= StopNearMeters) { c.Stuck = 0f; return true; }
            var before = c.Stuck;
            c.Stuck += Time.deltaTime;
            // sent again once a second, not every frame (a path search each)
            if (Mathf.Floor(c.Stuck) != Mathf.Floor(before)) c.Agent.MoveTo(c.Goal);
            return false;
        }

        private void GoToWater(Crew c)
        {
            var water = FireRules.NearestWater(c.Agent.transform.position, HousePeople.IslandOf(c.Brigade));
            if (!water.HasValue)
            {
                // no water anywhere near: straight to the fire with what he has (sand and blankets)
                c.Full = true;
                GoToFire(c);
                return;
            }
            c.Leg = Leg.ToWater;
            c.Goal = water.Value;
            c.Agent.MoveTo(c.Goal);
        }

        private void GoToFire(Crew c)
        {
            c.Leg = Leg.ToFire;
            var visuals = CitizenVisualsManager.Instance;
            var building = c.Fire.Building;
            c.Goal = visuals != null && building != null ? visuals.DoorOf(building) : c.Fire.transform.position;
            c.Agent.MoveTo(c.Goal);
        }

        private void Release(int index)
        {
            var c = _crews[index];
            _crews.RemoveAt(index);
            if (c.Bucket != null) Destroy(c.Bucket);
            if (c.Agent == null) return;
            c.Agent.SpeedBonus = 1f;
            // home: the walk back ends in his work again (CitizenAgent's ManualMove resumes it)
            var visuals = CitizenVisualsManager.Instance;
            if (visuals != null && c.Brigade != null) c.Agent.MoveTo(visuals.DoorOf(c.Brigade));
        }

        private static bool IsBrigade(BuildingInstance b) =>
            b != null && !b.IsBot && b.Data != null && b.Data.buildingName == BrigadeId && b.IsOperational && b.CurrentHealth > 0;

        /// <summary>The highest level of a staffed brigade on the island, 0 for none.</summary>
        public static int BrigadeLevelOn(int island)
        {
            var level = 0;
            foreach (var b in BuildingInstance.All)
            {
                if (!IsBrigade(b) || !HousePeople.Same(HousePeople.IslandOf(b), island)) continue;
                var p = b.GetComponent<ProductionBuilding>();
                if (p == null || p.AssignedWorkers <= 0) continue;
                level = Mathf.Max(level, b.Level);
            }
            return level;
        }

        /// <summary>A fire on an island with no staffed brigade: «Пожар! Постройте пожарную бригаду» / «Назначьте пожарного».</summary>
        private void TellNoBrigade(BuildingInstance building)
        {
            var island = HousePeople.IslandOf(building);
            if (_told.TryGetValue(island, out var last) && Time.time - last < NoticeEverySeconds) return;
            var any = false;
            var staffed = false;
            foreach (var b in BuildingInstance.All)
            {
                if (!IsBrigade(b) || !HousePeople.Same(HousePeople.IslandOf(b), island)) continue;
                any = true;
                var p = b.GetComponent<ProductionBuilding>();
                if (p != null && p.AssignedWorkers > 0) staffed = true;
            }
            if (staffed) return;
            _told[island] = Time.time;
            if (any)
            {
                // a brigade stands but nobody works there: the camera goes to it, its card opens to assign one
                BuildingInstance brigade = null;
                foreach (var b in BuildingInstance.All)
                    if (IsBrigade(b) && HousePeople.Same(HousePeople.IslandOf(b), island)) { brigade = b; break; }
                var notice = GameEvent.About(brigade, Localization.Get("#log_brigade_no_worker"), EventSeverity.Warning, EventGlyph.Fire);
                notice.Tapped = () => { if (brigade != null) UI.BuildingFocus.Instance?.Select(brigade); };
                EventLogManager.Instance?.Post(notice);
                return;
            }
            // no brigade on the island: a tap opens the build menu on the Пожарная бригада (or the way to
            // it -- its research in the Laboratory), the plague's notices' shape (the user, 2026-11-14)
            var build = GameEvent.Nowhere(Localization.Get("#log_fire_no_brigade"), EventSeverity.Warning, EventGlyph.Fire, BrigadeId);
            build.Tapped = () => UI.BuildHints.LeadToBuild(BrigadeId);
            EventLogManager.Instance?.Post(build);
        }

        // ---------------------------------------------------------------- looks

        /// <summary>
        /// The brigade's red bucket in the firefighter's hand while he is on the job (ToolFireBucket, laid
        /// over the villager in his own space like the work tools; its water shows while it is full).
        /// </summary>
        private void Bucket(Crew crew)
        {
            if (bucketModel == null) return;
            var waddle = crew.Agent.GetComponent<CitizenWaddle>();
            var figure = waddle != null && waddle.Figure != null ? waddle.Figure : crew.Agent.transform;
            var go = Instantiate(bucketModel, figure, false);
            go.name = "FireBucket";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith("Water"))
                {
                    crew.Water = t.gameObject;
                    // the FBX gives the bucket's grandchild a stray turn and offset (tools.py's nesting; checked in Blender
                    // 2026-11-19): its mesh is pivoted like the Swing's, so it belongs at the Swing's origin (the user:
                    // «вода от вёдер передвигается отдельно чуть дальше их самих»)
                    t.localPosition = Vector3.zero;
                    t.localRotation = Quaternion.identity;
                    t.localScale = Vector3.one;
                }
            if (crew.Water != null) crew.Water.SetActive(crew.Full);
            crew.Bucket = go;
        }

        public static Mesh MarkQuad()
        {
            if (_markQuad != null) return _markQuad;
            var h = 0.5f;
            _markQuad = new Mesh
            {
                name = "FireMarkQuad",
                vertices = new[] { new Vector3(-h, -h, 0f), new Vector3(h, -h, 0f), new Vector3(h, h, 0f), new Vector3(-h, h, 0f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
            _markQuad.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            return _markQuad;
        }

        // ---------------------------------------------------------------- save

        /// <summary>The save's shield (the fires themselves come back one by one through Ignite(force)).</summary>
        public void RestoreShield(float seconds) => ShieldLeft = Mathf.Max(0f, seconds);
    }
}
