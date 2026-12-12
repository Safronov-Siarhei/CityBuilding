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
    /// The energy shop (the user, 2026-12-12): bought energy goes OVER the max and the refill clock stands while above it;
    /// an unlimited pass (until a UTC moment) makes every run free; the ad gives energy at most td_energy_ad_per_day
    /// times a local day.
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
        private const string PassKey = "minigame.energy_pass_until";
        private const string AdsDayKey = "minigame.energy_ads_day";
        private const string AdsCountKey = "minigame.energy_ads_count";

        // ---------------------------------------------------------------- the unlimited pass

        private static double PassUntil => double.TryParse(PlayerPrefs.GetString(PassKey, ""), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var u) ? u : 0.0;

        /// <summary>An unlimited pass runs: «Играть» costs nothing.</summary>
        public static bool Unlimited => PassUntil > Now;

        /// <summary>Seconds of the pass left (0 without one).</summary>
        public static float PassSecondsLeft => (float)Math.Max(0.0, PassUntil - Now);

        /// <summary>A bought pass: `hours` more, added after a pass still running.</summary>
        public static void AddPass(float hours)
        {
            var until = Math.Max(PassUntil, Now) + hours * 3600.0;
            Prefs.SetString(PassKey, until.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- the ad's daily limit

        public static int AdsPerDay => Mathf.Max(0, Mathf.RoundToInt(Td("td_energy_ad_per_day")));

        private static string Today => DateTime.Now.ToString("yyyy-MM-dd");

        /// <summary>How many more ads may give energy today.</summary>
        public static int AdsLeftToday => Math.Max(0, AdsPerDay - (PlayerPrefs.GetString(AdsDayKey, "") == Today ? PlayerPrefs.GetInt(AdsCountKey, 0) : 0));

        /// <summary>One ad watched for energy: counted against today's limit, the gift given.</summary>
        public static void TakeAd()
        {
            var used = PlayerPrefs.GetString(AdsDayKey, "") == Today ? PlayerPrefs.GetInt(AdsCountKey, 0) : 0;
            Prefs.SetString(AdsDayKey, Today);
            Prefs.SetInt(AdsCountKey, used + 1);
            Give(AdGift);
        }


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
        public static bool CanPlay => Unlimited || Current >= RunCost;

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
            if (Unlimited) return true;
            Settle(out var count, out var stamp);
            if (count < RunCost) return false;
            // the refill clock starts when the energy drops below full
            if (count >= Max) stamp = Now;
            Store(count - RunCost, stamp);
            return true;
        }

        /// <summary>The ad's gift: up to the max (bought energy, already above it, is kept).</summary>
        public static void Give(int amount)
        {
            Settle(out var count, out var stamp);
            Store(Math.Max(count, Math.Min(Max, count + amount)), stamp);
        }

        /// <summary>Bought energy: added over the max, nothing burns (the user, 2026-12-12).</summary>
        public static void GiveBought(int amount)
        {
            Settle(out var count, out var stamp);
            Store(count + amount, stamp);
        }

        /// <summary>m:ss or h:mm:ss for the timer.</summary>
        public static string Clock(float seconds)
        {
            var t = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return t >= 3600 ? $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}" : $"{t / 60}:{t % 60:00}";
        }
    }

    /// <summary>
    /// The energy shop's products (the user, 2026-12-12; card daily-minigames.md): two packs and three unlimited passes,
    /// all consumable on Google Play. Amounts, hours and the USD stand-in prices live in the sheet
    /// (energy_pack_N_amount/usd, energy_pass_N_hours/usd); the real price is Google Play's.
    /// </summary>
    public static class EnergyProducts
    {
        public const int Packs = 2, Passes = 3;
        public static string PackId(int i) => "energy_pack_" + (i + 1);
        public static string PassId(int i) => "energy_pass_" + (i + 1);

        private static float Td(string key) => BalanceConfig.Instance != null ? BalanceConfig.Instance.Td(key) : 0f;
        public static int PackAmount(int i) => Mathf.RoundToInt(Td($"energy_pack_{i + 1}_amount"));
        public static float PassHours(int i) => Td($"energy_pass_{i + 1}_hours");

        public static System.Collections.Generic.IEnumerable<string> All()
        {
            for (var i = 0; i < Packs; i++) yield return PackId(i);
            for (var i = 0; i < Passes; i++) yield return PassId(i);
        }

        public static bool Is(string id) => id != null && id.StartsWith("energy_");

        public static float Usd(string id) => Is(id) ? Td(id + "_usd") : 0f;

        /// <summary>A bought product handed over (Store.Grant calls this for every product).</summary>
        public static void Grant(string id)
        {
            for (var i = 0; i < Packs; i++)
                if (id == PackId(i)) TdEnergy.GiveBought(PackAmount(i));
            for (var i = 0; i < Passes; i++)
                if (id == PassId(i)) TdEnergy.AddPass(PassHours(i));
        }
    }
}
