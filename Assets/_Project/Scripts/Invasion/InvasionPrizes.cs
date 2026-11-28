using System;
using System.Globalization;
using CityBuilder.Core;
using UnityEngine;

namespace CityBuilder.Invasion
{
    /// <summary>
    /// The rating's prizes (the user, 2026-11-28; card invasion-mode.md «Prize delivery»). Google does not tell a past
    /// period's place, so the game keeps the LAST place it read for each period (every board read with the player's
    /// place goes through <see cref="Remember"/>), and once that period is over the «Итоги» window
    /// (UI/InvasionResultsWindow) offers its prize by <see cref="InvasionRating.PrizeFor"/>. Cheatable and missed when
    /// the player was never online near the end -- accepted (2026-11-17).
    ///
    ///   - One record per period kind: «end|rank|total|score» under invasion.prize.{day|week} (a Prefs key, so it
    ///     rides with the cloud save: a prize claimed on one phone is not claimed again on another).
    ///   - A record whose period is over is NOT overwritten by the new period's place until it is claimed.
    /// </summary>
    public static class InvasionPrizes
    {
        private const string KeyPrefix = "invasion.prize.";

        public struct Result
        {
            public InvasionRecords.Period period;
            public int rank;
            public long total;
            public long score;
            public int prize;
        }

        private static string Key(InvasionRecords.Period period) =>
            KeyPrefix + (period == InvasionRecords.Period.Week ? "week" : "day");

        /// <summary>A board page with the player's place: kept as this period's last known result.</summary>
        public static void Remember(RatingPage page)
        {
            if (page == null || !page.online || page.playerRank <= 0) return;
            var key = Key(page.period);
            if (Read(page.period, out var end, out _, out _, out _) && end <= DateTime.UtcNow) return;   // an unclaimed past one
            var periodEnd = InvasionRating.PeriodEndUtc(page.period, DateTime.UtcNow);
            Prefs.SetString(key, string.Join("|", periodEnd.Ticks.ToString(CultureInfo.InvariantCulture),
                page.playerRank.ToString(CultureInfo.InvariantCulture), page.total.ToString(CultureInfo.InvariantCulture),
                page.playerScore.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>The first over period with a prize (the day before the week). Over periods without one are dropped.</summary>
        public static bool Pending(out Result result)
        {
            foreach (var period in new[] { InvasionRecords.Period.Day, InvasionRecords.Period.Week })
            {
                if (!Read(period, out var end, out var rank, out var total, out var score) || end > DateTime.UtcNow) continue;
                var prize = InvasionRating.PrizeFor(period, rank, total);
                if (prize <= 0)
                {
                    Prefs.DeleteKey(Key(period));
                    continue;
                }
                result = new Result { period = period, rank = rank, total = total, score = score, prize = prize };
                return true;
            }
            result = default;
            return false;
        }

        /// <summary>«Забрать»: the crystals, and the record is gone.</summary>
        public static void Claim(Result result)
        {
            if (!PlayerPrefs.HasKey(Key(result.period))) return;   // claimed already (a second window, a cloud reload)
            Prefs.DeleteKey(Key(result.period));
            Wallet.UpgradeCrystals += result.prize;
        }

        private static bool Read(InvasionRecords.Period period, out DateTime endUtc, out int rank, out long total, out long score)
        {
            endUtc = default;
            rank = 0;
            total = score = 0;
            var raw = PlayerPrefs.GetString(Key(period), "");
            var parts = raw.Split('|');
            if (parts.Length < 4) return false;
            if (!long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks)) return false;
            int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out rank);
            long.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out total);
            long.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out score);
            endUtc = new DateTime(ticks, DateTimeKind.Utc);
            return rank > 0;
        }
    }
}
