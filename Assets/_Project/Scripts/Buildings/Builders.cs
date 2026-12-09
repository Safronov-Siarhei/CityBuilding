using System.Collections.Generic;
using CityBuilder.Citizens;
using CityBuilder.Combat;
using CityBuilder.Core;
using CityBuilder.Grid;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace CityBuilder.Buildings
{
    /// <summary>
    /// The Builder's House's builders (Дом строителя; the user, 2026-12-09, card builders-house.md): sandbox only, one
    /// house per island, one builder figure per worker of the house (1..5 by its level). A builder walks the house's
    /// island to the most damaged building of the player's there and mends it for FREE but slowly --
    /// builder_repair_hp_sec_<house level> health a second -- hammering at it; the paid «Починить» stays the fast way.
    /// He leaves a burning building to the fire crews and keeps off one with an enemy near. With nothing to mend he
    /// goes home and waits there.
    ///
    /// Mobile first: a handful of figures; a NavMesh path is worked out once per errand (one reused NavMeshPath), the
    /// choice of building once a second per builder. Builders are not saved: they are made again from the houses' workers.
    /// </summary>
    public class Builders : MonoBehaviour
    {
        [SerializeField] private GameObject builderModel;

        private const float CheckSeconds = 1f;

        private class Builder
        {
            public ProductionBuilding House;
            public Transform Root;
            public CitizenWaddle Waddle;
            public BuildingInstance Target;
            public readonly List<Vector3> Path = new List<Vector3>();
            public int Corner;
            public bool Mending;
            public bool Home;
            public float Check;
            public float Debt;
        }

        private readonly List<Builder> _builders = new List<Builder>();
        private NavMeshPath _path;
        private float _syncClock;

        public static Builders Instance { get; private set; }

        private static BalanceConfig Config => BalanceConfig.Instance;
        private static float Cell => GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Infirmary.Active || Config == null)
            {
                for (var i = _builders.Count - 1; i >= 0; i--) Drop(i);
                return;
            }
            var dt = Time.deltaTime;
            if ((_syncClock -= dt) <= 0f)
            {
                _syncClock = 1f;
                Sync();
            }
            for (var i = 0; i < _builders.Count; i++) Tick(_builders[i], dt);
        }

        /// <summary>How many builders walk the map now (the cheats, the tests).</summary>
        public int Count => _builders.Count;

        // ---------------------------------------------------------------------------------- the figures

        private static bool IsHouse(ProductionBuilding p) =>
            p != null && p.BuildingId == BuildingIds.BuilderHouse && p.Instance != null && !p.Instance.IsBot && p.Instance.IsOperational;

        private void Sync()
        {
            for (var i = _builders.Count - 1; i >= 0; i--)
            {
                var b = _builders[i];
                if (b.Root == null || !IsHouse(b.House)) Drop(i);
            }
            foreach (var house in ProductionBuilding.All)
            {
                if (!IsHouse(house)) continue;
                var have = 0;
                foreach (var b in _builders) if (b.House == house) have++;
                for (; have < house.AssignedWorkers; have++) _builders.Add(Make(house));
                for (var i = _builders.Count - 1; i >= 0 && have > house.AssignedWorkers; i--)
                    if (_builders[i].House == house) { Drop(i); have--; }
            }
        }

        private void Drop(int index)
        {
            var b = _builders[index];
            if (b.Root != null) Destroy(b.Root.gameObject);
            _builders.RemoveAt(index);
        }

        private Builder Make(ProductionBuilding house)
        {
            var root = new GameObject("Builder").transform;
            root.SetParent(transform, false);
            root.position = Door(house.Instance);
            root.localScale = Vector3.one * UnitSize.Scale;
            CitizenWaddle waddle = null;
            if (builderModel != null)
            {
                var figure = Instantiate(builderModel, root, false);
                figure.name = "Figure";
                figure.transform.localScale = Vector3.one / UnitSize.Scale;
                figure.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * figure.transform.localRotation;
                foreach (var r in figure.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                Maps.SeasonStyle.NoSnow(figure);
                waddle = root.gameObject.AddComponent<CitizenWaddle>();
                waddle.Bind(figure.transform);
            }
            return new Builder { House = house, Root = root, Waddle = waddle, Check = Random.Range(0f, CheckSeconds), Home = true };
        }

        // ---------------------------------------------------------------------------------- the work

        private void Tick(Builder b, float dt)
        {
            if (b.Root == null) return;
            if ((b.Check -= dt) <= 0f)
            {
                b.Check = CheckSeconds;
                if (b.Target != null && !StillWanted(b.Target)) StopMending(b);
                if (b.Target == null)
                {
                    var next = Choose(b);
                    if (next != null) SetOff(b, next, Approach(next, b.Root.position));
                    else if (!b.Home && b.Path.Count == 0) GoHome(b);
                }
            }

            if (b.Mending && b.Target != null)
            {
                b.Debt += Config.BuilderRepairHpSec(b.House.Level) * dt;
                var whole = Mathf.FloorToInt(b.Debt);
                if (whole <= 0) return;
                b.Debt -= whole;
                if (b.Target.MendBy(whole) || b.Target.CurrentHealth >= b.Target.MaxHealth) StopMending(b);
                return;
            }
            if (b.Corner < b.Path.Count)
            {
                Walk(b, dt);
                return;
            }
            if (b.Target != null)
            {
                // arrived: to work
                b.Mending = true;
                b.Debt = 0f;
                b.Waddle?.Work(WorkKind.Hammer, b.Target.transform.position);
            }
            else b.Home = true;
        }

        private void Walk(Builder b, float dt)
        {
            var here = b.Root.position;
            var goal = b.Path[b.Corner];
            var to = goal - here;
            var flat = new Vector3(to.x, 0f, to.z);
            var step = Config.BuilderWalkSpeed * Cell * dt;
            if (flat.magnitude <= step)
            {
                b.Root.position = goal;
                b.Corner++;
                return;
            }
            b.Root.position = here + to * (step / flat.magnitude);
        }

        private void SetOff(Builder b, BuildingInstance target, Vector3 to)
        {
            b.Target = target;
            b.Mending = false;
            b.Home = false;
            b.Waddle?.StopWork();
            PathTo(b, to);
        }

        private void StopMending(Builder b)
        {
            b.Target = null;
            b.Mending = false;
            b.Path.Clear();
            b.Corner = 0;
            b.Waddle?.StopWork();
        }

        private void GoHome(Builder b)
        {
            b.Waddle?.StopWork();
            PathTo(b, Door(b.House.Instance));
        }

        private void PathTo(Builder b, Vector3 to)
        {
            b.Path.Clear();
            b.Corner = 0;
            _path ??= new NavMeshPath();
            var from = b.Root.position;
            if (NavMesh.SamplePosition(from, out var start, 2f * Cell, NavMesh.AllAreas)) from = start.position;
            if (NavMesh.SamplePosition(to, out var end, 2f * Cell, NavMesh.AllAreas)) to = end.position;
            if (NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _path) && _path.status != NavMeshPathStatus.PathInvalid)
                b.Path.AddRange(_path.corners);
            else b.Path.Add(to);
        }

        /// <summary>The most damaged building of the player's on the house's island no other builder is on, else any.</summary>
        private BuildingInstance Choose(Builder b)
        {
            var island = HousePeople.IslandOf(b.House.Instance);
            BuildingInstance best = null, shared = null;
            float bestShare = 1f, sharedShare = 1f;
            foreach (var x in BuildingInstance.All)
            {
                if (!StillWanted(x) || !HousePeople.Same(island, HousePeople.IslandOf(x))) continue;
                var share = x.CurrentHealth / (float)Mathf.Max(1, x.MaxHealth);
                if (Taken(x, b))
                {
                    if (share < sharedShare) { sharedShare = share; shared = x; }
                    continue;
                }
                if (share < bestShare) { bestShare = share; best = x; }
            }
            return best != null ? best : shared;
        }

        private bool Taken(BuildingInstance x, Builder me)
        {
            foreach (var other in _builders) if (other != me && other.Target == x) return true;
            return false;
        }

        /// <summary>Damaged, standing, the player's, not burning, no enemy near: a builder's to mend.</summary>
        private static bool StillWanted(BuildingInstance x)
        {
            if (x == null || x.IsBot || x.Data == null || x.CurrentHealth <= 0 || x.CurrentHealth >= x.MaxHealth) return false;
            if (x.Site != null && !x.Site.IsUpgrade) return false;
            if (x.Data.isRoad) return false;
            if (x.GetComponent<BuildingFire>() != null) return false;
            var near = Config.BuilderEnemyCells * Cell;
            var near2 = near * near;
            var at = x.transform.position;
            foreach (var orc in OrcUnit.All)
                if (orc != null && orc.CurrentHealth > 0 && (orc.transform.position - at).sqrMagnitude < near2) return false;
            return true;
        }

        /// <summary>A spot by the building's edge on the side nearest `from`, builder_reach_cells out.</summary>
        private static Vector3 Approach(BuildingInstance x, Vector3 from)
        {
            var grid = GridManager.Instance;
            var at = x.transform.position;
            if (grid == null) return at;
            var size = x.RotatedFootprint();
            var origin = grid.CellToWorld(x.OriginCell);
            var cell = grid.CellSize;
            var min = new Vector3(origin.x, at.y, origin.z);
            var max = new Vector3(origin.x + size.x * cell, at.y, origin.z + size.y * cell);
            var edge = new Vector3(Mathf.Clamp(from.x, min.x, max.x), at.y, Mathf.Clamp(from.z, min.z, max.z));
            var out_ = edge - new Vector3((min.x + max.x) * 0.5f, at.y, (min.z + max.z) * 0.5f);
            out_.y = 0f;
            if (out_.sqrMagnitude < 0.0001f) out_ = Vector3.back;
            return edge + out_.normalized * (Config.BuilderReachCells * 0.5f * cell);
        }

        private static Vector3 Door(BuildingInstance house) =>
            house == null ? Vector3.zero : house.transform.position - house.transform.forward * (0.8f * Cell);
    }
}
