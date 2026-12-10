using System.Collections.Generic;
using CityBuilder.Core;
using UnityEngine;

namespace CityBuilder.MiniGames
{
    /// <summary>The tower-defence mini-game's orc kinds (the hall's damage: the user, 2026-12-10).</summary>
    public enum TdOrc { Raider, Thrower, Brute, Chief }

    /// <summary>The four towers (the user, 2026-12-10): archer fast single, cannon splash, mage slows, ballista big hit.</summary>
    public enum TdTower { Archer, Cannon, Mage, Ballista }

    /// <summary>
    /// Every number of the tower-defence mini-game, read from its own sheet tab «Мини-игра: оборона башнями»
    /// (minigametd.csv -> BalanceConfig.Td). Pure: the wave make-up and the towers' stats are functions of the wave and
    /// the level, so EditMode can test them without a scene.
    /// </summary>
    public static class TdRules
    {
        public const int MaxLevel = 3;

        public static float Td(string key) => BalanceConfig.Instance != null ? BalanceConfig.Instance.Td(key) : 0f;
        private static int TdInt(string key) => Mathf.RoundToInt(Td(key));

        public static string Id(TdTower t) => t.ToString().ToLowerInvariant();
        public static string Id(TdOrc o) => o.ToString().ToLowerInvariant();

        public static int StartCoins => TdInt("td_start_coins");
        public static int HallHp => Mathf.Max(1, TdInt("td_hall_hp"));
        public static float FirstWaveSeconds => Td("td_first_wave_sec");
        public static float WaveGapSeconds => Td("td_wave_gap_sec");
        public static float SpawnGapSeconds => Mathf.Max(0.1f, Td("td_spawn_gap_sec"));
        public static int CallBonus => TdInt("td_call_bonus");
        public static float SellShare => Td("td_sell_share");
        public static int ChiefEvery => Mathf.Max(1, TdInt("td_chief_every"));
        public static int ChiefCrystals => TdInt("td_chief_crystals");
        public static float LoadingSeconds => Mathf.Max(0.5f, Td("td_loading_sec"));
        public static float SlowSeconds => Td("td_mage_slow_sec");

        public static bool IsChiefWave(int wave) => wave > 0 && wave % ChiefEvery == 0;

        /// <summary>Waves until the next chief wave: 0 when this one has the chief.</summary>
        public static int WavesToChief(int wave) => (ChiefEvery - wave % ChiefEvery) % ChiefEvery;

        /// <summary>The orcs of wave `wave` (1-based) in the order they come out: raiders first, the fast ones mixed in,
        /// the brutes after, the chief last.</summary>
        public static List<TdOrc> Wave(int wave)
        {
            var list = new List<TdOrc>();
            var w = wave - 1;
            var raiders = Mathf.FloorToInt(Td("td_wave_raiders") + Td("td_wave_raiders_step") * w);
            var throwersFrom = TdInt("td_wave_throwers_from");
            var throwers = wave >= throwersFrom ? 1 + Mathf.FloorToInt(Td("td_wave_throwers_step") * (wave - throwersFrom)) : 0;
            var brutesFrom = TdInt("td_wave_brutes_from");
            var brutes = wave >= brutesFrom ? 1 + Mathf.FloorToInt(Td("td_wave_brutes_step") * (wave - brutesFrom)) : 0;
            var mix = throwers > 0 ? Mathf.Max(1, raiders / (throwers + 1)) : int.MaxValue;
            var t = 0;
            for (var i = 0; i < raiders; i++)
            {
                list.Add(TdOrc.Raider);
                if ((i + 1) % mix == 0 && t < throwers) { list.Add(TdOrc.Thrower); t++; }
            }
            for (; t < throwers; t++) list.Add(TdOrc.Thrower);
            for (var i = 0; i < brutes; i++) list.Add(TdOrc.Brute);
            if (IsChiefWave(wave)) list.Add(TdOrc.Chief);
            return list;
        }

        /// <summary>The hp of an orc in wave `wave`: its first-wave hp grown by td_wave_hp_growth a wave.</summary>
        public static float Hp(TdOrc o, int wave) => Td($"td_{Id(o)}_hp") * (1f + Td("td_wave_hp_growth") * (wave - 1));
        public static float Speed(TdOrc o, int wave) => Td($"td_{Id(o)}_speed") * (1f + Td("td_wave_speed_growth") * (wave - 1));
        public static int Coins(TdOrc o) => TdInt($"td_{Id(o)}_coins");
        public static int HallDamage(TdOrc o) => TdInt($"td_{Id(o)}_damage");

        /// <summary>The price of going to `level` (1 = restoring the ruin into the tower).</summary>
        public static int Cost(TdTower t, int level) => TdInt($"td_{Id(t)}_cost_{level}");
        public static float Damage(TdTower t, int level) => Td($"td_{Id(t)}_damage_{level}");
        public static float Reload(TdTower t, int level) => Mathf.Max(0.05f, Td($"td_{Id(t)}_reload_{level}"));
        public static float Range(TdTower t, int level) => Td($"td_{Id(t)}_range_{level}");
        public static float Splash(int level) => Td($"td_cannon_splash_{level}");
        public static float Slow(int level) => Td($"td_mage_slow_{level}");
        /// <summary>How many more orcs the mage's chain lightning jumps to after its target.</summary>
        public static int ChainJumps(int level) => Mathf.RoundToInt(Td($"td_mage_chain_{level}"));
        /// <summary>How many orcs one mage tower keeps slowed at once.</summary>
        public static int SlowMax(int level) => Mathf.RoundToInt(Td($"td_mage_slow_max_{level}"));
        public static float ChainRange => Td("td_mage_chain_range");
        public static float ChainFalloff => Td("td_mage_chain_falloff");
        /// <summary>An orc's speed in a ford (board 5, the river) as a share of its own.</summary>
        public static float FordSlow => Td("td_ford_slow");

        /// <summary>Everything spent on a tower up to `level` (for the sale).</summary>
        public static int Spent(TdTower t, int level)
        {
            var sum = 0;
            for (var l = 1; l <= level; l++) sum += Cost(t, l);
            return sum;
        }

        public static int SellPrice(TdTower t, int level) => Mathf.FloorToInt(Spent(t, level) * SellShare);
    }
}
