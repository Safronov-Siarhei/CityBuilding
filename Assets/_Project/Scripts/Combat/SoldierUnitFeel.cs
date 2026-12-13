using CityBuilder.Core;
using CityBuilder.Grid;
using UnityEngine;

namespace CityBuilder.Combat
{
    /// <summary>
    /// The heroes' blows in the sandbox (the user, 2026-12-13: «герои дерутся как обычные солдаты»):
    /// every `hero_swing_every`-th blow of the King and the Captain is a wide swing in an arc
    /// (`hero_swing_arc_degrees`) that also strikes up to `hero_swing_targets` - 1 more enemies near
    /// him and knocks the orcs back `hero_swing_knock_cells`, a trail of light along the arc; every
    /// such shot of the Queen's goes through a line of enemies (`hero_pierce_targets`).
    /// </summary>
    public partial class SoldierUnit
    {
        private int _heroBlows;

        /// <summary>Counts a hero's blow: true on every `hero_swing_every`-th (never outside the sandbox).</summary>
        private bool HeroThird()
        {
            var b = BalanceConfig.Instance;
            if (!HitFx.On || b == null || b.HeroSwingEvery <= 0) return false;
            _heroBlows++;
            return _heroBlows % b.HeroSwingEvery == 0;
        }

        private const float KnockSeconds = 0.2f;

        private static float Cell => GridManager.Instance != null ? GridManager.Instance.CellSize : 2f;

        private void HeroSwing(IDamageTarget struck, int blow)
        {
            var b = BalanceConfig.Instance;
            var reach = _unitAttackRange * 1.4f + 0.25f;
            var arc = b.HeroSwingArcDegrees;
            var knock = b.HeroSwingKnockCells * Cell;
            var me = transform.position;
            var forward = transform.forward;
            forward.y = 0f;
            HitFx.Trail(transform, reach, arc);
            if (struck is OrcUnit first && first != null && first.CurrentHealth > 0) first.Knock(Away(me, first.transform.position, forward) * knock, KnockSeconds);

            var left = b.HeroSwingTargets - 1;
            if (left <= 0) return;
            foreach (var enemy in Enemies())
            {
                if (left <= 0) break;
                if (enemy == null || enemy.IsStructure || !enemy.IsAlive || ReferenceEquals(enemy, struck)) continue;
                var at = enemy.Transform;
                if (at == null) continue;
                var offset = at.position - me;
                offset.y = 0f;
                if (offset.sqrMagnitude > reach * reach || Vector3.Angle(forward, offset) > arc * 0.5f) continue;
                left--;
                if (enemy is OrcUnit orc)
                {
                    orc.TakeDamage(blow, this);
                    if (orc != null && orc.CurrentHealth > 0) orc.Knock(Away(me, at.position, forward) * knock, KnockSeconds);
                }
                else enemy.TakeDamage(blow);
            }
        }

        private static Vector3 Away(Vector3 from, Vector3 to, Vector3 fallback)
        {
            var away = to - from;
            away.y = 0f;
            return away.sqrMagnitude > 0.0001f ? away.normalized : fallback.normalized;
        }

        private void HeroPierce(IDamageTarget aimed, int shot, ProjectileKind kind, Vector3 muzzle)
        {
            var b = BalanceConfig.Instance;
            if (aimed == null || aimed.Transform == null) return;
            var me = transform.position;
            var line = aimed.Transform.position - me;
            line.y = 0f;
            if (line.sqrMagnitude < 0.0001f) return;
            line.Normalize();
            var length = _unitAttackRange + Cell;
            var width = Cell * 0.3f;
            var left = b.HeroPierceTargets - 1;
            foreach (var enemy in Enemies())
            {
                if (left <= 0) break;
                if (enemy == null || enemy.IsStructure || !enemy.IsAlive || ReferenceEquals(enemy, aimed)) continue;
                var at = enemy.Transform;
                if (at == null) continue;
                var offset = at.position - me;
                offset.y = 0f;
                var along = Vector3.Dot(offset, line);
                if (along <= 0f || along > length || (offset - line * along).sqrMagnitude > width * width) continue;
                left--;
                // its own bolt, on the same line: one bolt going through, to the eye
                CombatProjectiles.Fire(kind, muzzle, enemy, shot, this);
            }
        }
    }
}
