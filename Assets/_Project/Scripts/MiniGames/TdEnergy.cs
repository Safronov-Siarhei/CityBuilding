using System;
using CityBuilder.Core;
using UnityEngine;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The daily mini-games' energy (the user, 2026-12-10; card daily-minigames.md): a run costs td_run_cost, one comes
    /// back every td_energy_refill_sec up to td_energy_max (3), an ad in the «Нет энергии» window gives td_energy_ad.
    /// Full at the first start. Kept on the device as the count at a moment plus that moment (UTC); the refill is
    /// counted from it whenever asked, so it runs while the game is closed.
    /// </summary>
    public static class TdEnergy
    {
        private const string CountKey = "minigame.energy";
        private const string StampKey = "minigame.energy_at";

        public static event Action Changed;

        private static float Td(string key) => BalanceConfig.Instance != null ? BalanceConfig.Instance.Td(key) : 0f;
        public static int Max => Mathf.Max(1, Mathf.RoundToInt(Td("td_energy_max")));
        public static int RunCost => Mathf.Max(0, Mathf.RoundToInt(Td("td_run_cost")));
        public static int AdGift => Mathf.Max(1, Mathf.RoundToInt(Td("td_energy_ad")));
        private static double Refill => Math.Max(1.0, Td("td_energy_refill_sec"));

        private static double Now => (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;

        /// <summary>The energy now, refills counted in (and banked, so the clock restarts from the last whole one).</summary>
        public static int Current
        {
            get
            {
                Settle(out var count, out _);
                return count;
            }
        }

        public static bool Full => Current >= Max;
        public static bool CanPlay => Current >= RunCost;

        /// <summary>Seconds until the next one comes back; 0 when full.</summary>
        public static float SecondsToNext
        {
            get
            {
                Settle(out var count, out var stamp);
                if (count >= Max) return 0f;
                return (float)Math.Max(0.0, stamp + Refill - Now);
            }
        }

        private static void Settle(out int count, out double stamp)
        {
            if (!PlayerPrefs.HasKey(CountKey))
            {
                count = Max;
                stamp = Now;
                Store(count, stamp);
                return;
            }
            count = PlayerPrefs.GetInt(CountKey, Max);
            stamp = double.TryParse(PlayerPrefs.GetString(StampKey, ""), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : Now;
            if (stamp > Now) stamp = Now;   // a clock set back must not freeze the refill
            if (count >= Max)
            {
                stamp = Now;
                return;
            }
            var gained = (int)((Now - stamp) / Refill);
            if (gained <= 0) return;
            count = Math.Min(Max, count + gained);
            stamp = count >= Max ? Now : stamp + gained * Refill;
            Store(count, stamp);
        }

        private static void Store(int count, double stamp)
        {
            Prefs.SetInt(CountKey, count);
            Prefs.SetString(StampKey, stamp.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Takes one run's energy; false (and nothing taken) when there is not enough.</summary>
        public static bool Spend()
        {
            Settle(out var count, out var stamp);
            if (count < RunCost) return false;
            // the refill clock starts when the energy drops below full
            if (count >= Max) stamp = Now;
            Store(count - RunCost, stamp);
            return true;
        }

        /// <summary>The ad's gift (may go over the max? no -- up to the max).</summary>
        public static void Give(int amount)
        {
            Settle(out var count, out var stamp);
            Store(Math.Min(Max, count + amount), stamp);
        }

        /// <summary>m:ss or h:mm:ss for the timer.</summary>
        public static string Clock(float seconds)
        {
            var t = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return t >= 3600 ? $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}" : $"{t / 60}:{t % 60:00}";
        }
    }
}
