using System.Collections.Generic;
using CityBuilder.Core;
using CityBuilder.Grid;
using UnityEngine;

namespace CityBuilder.Combat
{
    /// <summary>
    /// A Garrison soldier in the sandbox (garrison v2, GarrisonBrain): he takes the enemy the Garrison is striking,
    /// and a wounded one goes home -- below `garrison_retreat_share` of his health he leaves the fight for his post
    /// at the Town Hall, gets `garrison_heal_share_per_sec` of it back each second there, and is back in at
    /// `garrison_back_share` (the user, 2026-12-13: «отступают раненые», healed at the hall by himself; monks heal faster).
    /// </summary>
    public partial class SoldierUnit
    {
        private bool _goingHome;
        private float _healCarry;

        /// <summary>Wounded, on his way to the hall or healing there.</summary>
        public bool GoingHome => _goingHome;

        /// <summary>Every live enemy (GarrisonBrain's scan).</summary>
        internal static IEnumerable<IDamageTarget> Enemies() => EnumerateEnemies();

        /// <summary>One frame of going home to heal; true when it took the frame.</summary>
        private bool TickGoingHome()
        {
            if (Group == null || !Group.IsGarrison || !GarrisonBrain.Active || IsHealer || IsCarrier || OnWall || CurrentHealth <= 0)
            {
                _goingHome = false;
                return false;
            }
            var b = BalanceConfig.Instance;
            var max = Mathf.Max(1, MaxHealth);
            var share = CurrentHealth / (float)max;
            if (!_goingHome)
            {
                if (share >= (b != null ? b.GarrisonRetreatShare : 0.3f)) return false;
                _goingHome = true;
                _target = null;
                _healCarry = 0f;
            }
            if (share >= (b != null ? b.GarrisonBackShare : 0.8f))
            {
                _goingHome = false;
                return false;
            }
            var home = Group.TryGetPost(this, out var post) ? post
                : Buildings.BuildingInstance.TownHall != null ? Buildings.BuildingInstance.TownHall.transform.position : transform.position;
            if (HorizontalDistance(home, transform.position) > SlotArrivalDistance * 2f)
            {
                WalkTowards(home);
                return true;
            }
            _healCarry += (b != null ? b.GarrisonHealSharePerSec : 0.02f) * max * Time.deltaTime;
            if (_healCarry >= 1f)
            {
                var whole = Mathf.FloorToInt(_healCarry);
                _healCarry -= whole;
                Heal(whole);
            }
            return true;
        }

        /// <summary>The sandbox Garrison's pick: what the Garrison strikes, else whoever is hitting him now.</summary>
        private IDamageTarget GarrisonV2Target()
        {
            var pick = GarrisonBrain.TargetFor(this, transform.position);
            if (pick != null) return pick;
            return Assailant(UnitAttackRange + 2f * (GridManager.Instance != null ? GridManager.Instance.CellSize : 1f));
        }
    }
}
