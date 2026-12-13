using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Core;
using CityBuilder.Grid;
using UnityEngine;

namespace CityBuilder.Combat
{
    /// <summary>
    /// The sandbox Garrison as one body (garrison v2, the user's playtest 2026-12-13: «гарнизон умирает втупую»;
    /// army-control.md «Garrison v2»):
    /// - it guards the whole town: any player building on the Town Hall's island plus `garrison_zone_margin_cells`;
    ///   inside walls (a town with fences or walls) its melee only take enemies within `garrison_wall_margin_cells`
    ///   of a building, so they hold the gates instead of running out;
    /// - in peace every man stands on the ring round the Town Hall;
    /// - enemies in the zone: it GATHERS at a point `garrison_gather_back_cells` from the nearest one toward the
    ///   hall (melee in front, shooters behind) and strikes together once `garrison_gather_share` of the men are there,
    ///   `garrison_gather_sec` have passed, or an enemy reaches the gathering point;
    /// - the wounded go home on their own (SoldierUnitGarrison).
    /// One scan every 0.5 s for the whole Garrison; the soldiers only read the result.
    /// </summary>
    public static class GarrisonBrain
    {
        private enum State { Peace, Gather, Strike }

        private struct Anchor
        {
            public Vector2 Centre;
            public float Half;
        }

        private static State _state;
        private static float _scanIn, _zoneIn, _gatherLeft, _calmFor;
        private static Vector3 _gatherPoint, _towardEnemy;
        private static bool _walled;
        private static readonly List<Anchor> Anchors = new List<Anchor>(256);
        private static readonly List<IDamageTarget> ThreatList = new List<IDamageTarget>(64);
        private static readonly HashSet<IDamageTarget> InnerSet = new HashSet<IDamageTarget>();
        private static readonly Dictionary<SoldierUnit, Vector3> Slots = new Dictionary<SoldierUnit, Vector3>();

        /// <summary>The sandbox only (not Invasion, not the campaign): elsewhere the old Garrison stands.</summary>
        public static bool Active => ArmyManager.PeopleCapActive && BuildingInstance.TownHall != null;

        public static bool Alarm => Active && _state != State.Peace;
        public static bool Striking => Active && _state == State.Strike;
        public static IReadOnlyList<IDamageTarget> Threats => ThreatList;

        private static float Cell => GridManager.Instance != null ? GridManager.Instance.CellSize : 1f;
        private static BalanceConfig B => BalanceConfig.Instance;

        public static void Reset()
        {
            _state = State.Peace;
            _scanIn = _zoneIn = _gatherLeft = _calmFor = 0f;
            Anchors.Clear();
            ThreatList.Clear();
            InnerSet.Clear();
            Slots.Clear();
        }

        /// <summary>Called by ArmyManager every frame.</summary>
        public static void Tick(ArmyGroup garrison, System.Func<int, Vector3> ringPost)
        {
            if (!Active || garrison == null)
            {
                if (_state != State.Peace) Reset();
                return;
            }
            var dt = Time.deltaTime;
            _zoneIn -= dt;
            if (_zoneIn <= 0f)
            {
                _zoneIn = 3f;
                RebuildZone();
                RepostFarOnes(garrison, ringPost);
            }
            if (_state == State.Gather) _gatherLeft -= dt;
            _scanIn -= dt;
            if (_scanIn > 0f) return;
            _scanIn = 0.5f;
            Scan(garrison);
        }

        // ---------------------------------------------------------------- the zone

        private static void RebuildZone()
        {
            Anchors.Clear();
            _walled = false;
            var hall = BuildingInstance.TownHall;
            if (hall == null) return;
            var island = Citizens.HousePeople.IslandOf(hall);
            foreach (var b in BuildingInstance.All)
            {
                if (b == null || b.IsBot || b.Data == null) continue;
                if (!Citizens.HousePeople.Same(Citizens.HousePeople.IslandOf(b), island)) continue;
                if (b.Data.connectsToFences || b.Data.isGate)
                {
                    _walled = true;
                    continue;
                }
                if (b.Data.isRoad || b.Data.isMoat || b.Data.isCrossing) continue;
                var p = b.transform.position;
                var size = b.RotatedFootprint();
                Anchors.Add(new Anchor { Centre = new Vector2(p.x, p.z), Half = 0.5f * Mathf.Max(size.x, size.y) * Cell });
            }
        }

        /// <summary>Within `marginCells` of a town building (its edge, near enough: a square footprint's half side).</summary>
        public static bool InZone(Vector3 at, float marginCells)
        {
            var margin = marginCells * Cell;
            var p = new Vector2(at.x, at.z);
            for (var i = 0; i < Anchors.Count; i++)
            {
                var a = Anchors[i];
                var reach = a.Half + margin;
                var d = p - a.Centre;
                if (Mathf.Abs(d.x) <= reach && Mathf.Abs(d.y) <= reach) return true;
            }
            return false;
        }

        /// <summary>A post far from the hall (a soldier hired at a far barracks, an old save) moves to the hall's ring.</summary>
        private static void RepostFarOnes(ArmyGroup garrison, System.Func<int, Vector3> ringPost)
        {
            var hall = BuildingInstance.TownHall;
            if (hall == null || ringPost == null) return;
            var far = 12f * Cell;
            var members = garrison.Members;
            for (var i = 0; i < members.Count; i++)
            {
                var unit = members[i];
                if (unit == null || !garrison.TryGetPost(unit, out var post)) continue;
                var d = post - hall.transform.position;
                d.y = 0f;
                if (d.magnitude > far) garrison.SetPost(unit, ringPost(i));
            }
        }

        // ---------------------------------------------------------------- the threat

        private static void Scan(ArmyGroup garrison)
        {
            ThreatList.Clear();
            InnerSet.Clear();
            var outer = B != null ? B.GarrisonZoneMarginCells : 4f;
            var inner = B != null ? B.GarrisonWallMarginCells : 1f;
            var hall = BuildingInstance.TownHall.transform.position;
            IDamageTarget nearest = null;
            var nearestD = float.MaxValue;
            foreach (var enemy in SoldierUnit.Enemies())
            {
                if (enemy == null || !enemy.IsAlive || enemy.IsStructure || enemy.Transform == null) continue;
                var at = enemy.Transform.position;
                if (!InZone(at, outer)) continue;
                ThreatList.Add(enemy);
                if (!_walled || InZone(at, inner)) InnerSet.Add(enemy);
                var d = Flat(at - hall).sqrMagnitude;
                if (d < nearestD)
                {
                    nearestD = d;
                    nearest = enemy;
                }
            }

            if (nearest == null)
            {
                // three quiet seconds and they go home
                _calmFor += 0.5f;
                if (_state != State.Peace && _calmFor >= 3f)
                {
                    _state = State.Peace;
                    Slots.Clear();
                }
                return;
            }
            _calmFor = 0f;

            if (_state == State.Peace)
            {
                _state = State.Gather;
                _gatherLeft = B != null ? B.GarrisonGatherSec : 6f;
                PlaceGathering(garrison, nearest.Transform.position, hall);
                return;
            }
            if (_state != State.Gather) return;

            // an enemy at the gathering point: they fight at once
            var hot = 3f * Cell;
            foreach (var t in ThreatList)
                if (Flat(t.Transform.position - _gatherPoint).sqrMagnitude <= hot * hot)
                {
                    _state = State.Strike;
                    return;
                }
            if (_gatherLeft <= 0f)
            {
                _state = State.Strike;
                return;
            }
            // enough of them there
            int able = 0, there = 0;
            var near = 2.5f * Cell;
            foreach (var pair in Slots)
            {
                var unit = pair.Key;
                if (unit == null || unit.CurrentHealth <= 0 || unit.WallBound || unit.GoingHome) continue;
                able++;
                if (Flat(unit.transform.position - pair.Value).sqrMagnitude <= near * near) there++;
            }
            var share = B != null ? B.GarrisonGatherShare : 0.75f;
            if (able == 0 || there >= Mathf.CeilToInt(able * share)) _state = State.Strike;
        }

        /// <summary>The gathering point and every man's place there: melee in front toward the enemy, shooters behind.</summary>
        private static void PlaceGathering(ArmyGroup garrison, Vector3 enemyAt, Vector3 hall)
        {
            Slots.Clear();
            var back = (B != null ? B.GarrisonGatherBackCells : 6f) * Cell;
            var toHall = Flat(hall - enemyAt);
            var length = toHall.magnitude;
            var dir = length > 0.01f ? toHall / length : Vector3.forward;
            var point = enemyAt + dir * Mathf.Min(back, length * 0.6f);
            // behind walls: step back toward the hall until the point is inside the town
            if (_walled)
            {
                var inner = B != null ? B.GarrisonWallMarginCells : 1f;
                for (var i = 0; i < 20 && !InZone(point, inner) && Flat(hall - point).magnitude > Cell; i++) point += dir * Cell;
            }
            if (UnityEngine.AI.NavMesh.SamplePosition(point, out var hit, 3f * Cell, UnityEngine.AI.NavMesh.AllAreas)) point = hit.position;
            _gatherPoint = point;
            _towardEnemy = -dir;
            var side = new Vector3(-_towardEnemy.z, 0f, _towardEnemy.x);

            int melee = 0, ranged = 0;
            var spacing = 1.1f * Cell;
            foreach (var unit in garrison.Members)
            {
                if (unit == null || unit.CurrentHealth <= 0) continue;
                var shooter = unit.IsRanged || unit.IsHealer;
                var index = shooter ? ranged++ : melee++;
                // rows of five across the line of the enemy
                var row = index / 5;
                var col = index % 5 - 2;
                var depth = shooter ? -(1.5f + row) : (1f - row * 0.9f);
                Slots[unit] = _gatherPoint + _towardEnemy * depth * spacing + side * col * spacing;
            }
        }

        /// <summary>His place while the Garrison gathers or strikes; false in peace (he goes to his post).</summary>
        public static bool TryGatherSlot(SoldierUnit unit, out Vector3 slot)
        {
            slot = default;
            if (!Alarm) return false;
            if (Slots.TryGetValue(unit, out slot)) return true;
            // hired during the alarm: he stands with the shooters
            slot = _gatherPoint - _towardEnemy * 2.5f * Cell;
            return true;
        }

        /// <summary>The nearest enemy he may take now: none while gathering, inner ones only for melee inside walls.</summary>
        public static IDamageTarget TargetFor(SoldierUnit unit, Vector3 from)
        {
            if (_state != State.Strike) return null;
            IDamageTarget best = null;
            var bestD = float.MaxValue;
            var meleeInside = _walled && !unit.IsRanged;
            for (var i = 0; i < ThreatList.Count; i++)
            {
                var t = ThreatList[i];
                if (t == null || !t.IsAlive || t.Transform == null) continue;
                if (meleeInside && !InnerSet.Contains(t)) continue;
                var d = Flat(t.Transform.position - from).sqrMagnitude;
                if (d >= bestD) continue;
                bestD = d;
                best = t;
            }
            return best;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
