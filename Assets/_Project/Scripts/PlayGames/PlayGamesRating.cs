#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using CityBuilder.Invasion;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using UnityEngine;
using UnityEngine.SocialPlatforms;

namespace CityBuilder.PlayGames
{
    /// <summary>
    /// The Invasion's «Доска славы» on Google Play Games leaderboards (the user, 2026-11-17 / 2026-11-28; card
    /// invasion-mode.md). Two boards made in Play Console (Play Games Services → Таблицы лидеров), «Нашествие: день» and
    /// «Нашествие: неделя»: their ids in Resources/play_games_leaderboards.txt (line 1 the day's, line 2 the week's).
    /// The day board is read in its Daily span, the week board in its Weekly span (both reset on US Pacific time, as
    /// <see cref="InvasionRating.PeriodEndUtc"/> counts). Without ids, or before the sign-in, the device's own source
    /// answers (own points, no place).
    /// </summary>
    public sealed class PlayGamesRating : IRatingSource
    {
        public const string IdsResource = "play_games_leaderboards";
        private const int MaxRows = 25;   // one page of the Games API

        private readonly string _day, _week;
        private readonly LocalRatingSource _local = new LocalRatingSource();

        private PlayGamesRating(string day, string week)
        {
            _day = day;
            _week = week;
        }

        /// <summary>Called by PlayGamesCloud.Install once Play Games is active.</summary>
        public static void Install()
        {
            var ids = UnityEngine.Resources.Load<TextAsset>(IdsResource);
            var lines = ids != null ? ids.text.Split('\n') : Array.Empty<string>();
            var day = lines.Length > 0 ? lines[0].Trim() : "";
            var week = lines.Length > 1 ? lines[1].Trim() : "";
            if (day.Length == 0 || week.Length == 0)
            {
                Debug.Log("PlayGamesRating: no leaderboard ids in Resources/" + IdsResource + " -- the rating stays on the device");
                return;
            }
            InvasionRating.Source = new PlayGamesRating(day, week);
        }

        private string IdOf(InvasionRecords.Period period) => period == InvasionRecords.Period.Week ? _week : _day;

        public void Load(InvasionRecords.Period period, int count, Action<RatingPage> done)
        {
            var games = PlayGamesPlatform.Instance;
            long own = 0;
            _local.Load(period, count, page => own = page.playerScore);
            if (!games.IsAuthenticated())
            {
                _local.Load(period, count, done);
                return;
            }
            var span = period == InvasionRecords.Period.Week ? LeaderboardTimeSpan.Weekly : LeaderboardTimeSpan.Daily;
            games.LoadScores(IdOf(period), LeaderboardStart.TopScores, Mathf.Clamp(count, 1, MaxRows), LeaderboardCollection.Public, span, data =>
            {
                var page = new RatingPage { period = period, playerScore = own, online = data != null && data.Valid };
                if (!page.online)
                {
                    Debug.Log("PlayGamesRating: board not read: " + (data != null ? data.Status.ToString() : "null"));
                    done?.Invoke(page);
                    return;
                }
                page.total = (long)Math.Min(data.ApproximateCount, (ulong)long.MaxValue);   // the % tiers of the prizes
                if (data.PlayerScore != null && data.PlayerScore.rank > 0)
                {
                    page.playerRank = data.PlayerScore.rank;
                    page.playerScore = Math.Max(own, data.PlayerScore.value);
                }
                InvasionPrizes.Remember(page);   // the last known place: its prize once the period is over
                var scores = data.Scores ?? Array.Empty<IScore>();
                if (scores.Length == 0)
                {
                    done?.Invoke(page);
                    return;
                }
                var userIds = new string[scores.Length];
                for (var i = 0; i < scores.Length; i++) userIds[i] = scores[i].userID;
                games.LoadUsers(userIds, users =>
                {
                    var names = new Dictionary<string, string>();
                    if (users != null)
                        foreach (var user in users)
                            if (user != null && !string.IsNullOrEmpty(user.id)) names[user.id] = user.userName;
                    foreach (var score in scores)
                        page.top.Add(new RatingEntry
                        {
                            rank = score.rank,
                            name = names.TryGetValue(score.userID, out var name) && !string.IsNullOrEmpty(name) ? name : "?",
                            score = score.value,
                        });
                    done?.Invoke(page);
                });
            });
        }

        public void Submit(InvasionRecords.Period period, long score)
        {
            var games = PlayGamesPlatform.Instance;
            if (score <= 0 || !games.IsAuthenticated()) return;
            games.ReportScore(score, IdOf(period), ok =>
            {
                Debug.Log($"PlayGamesRating: {period} score {score} sent = {ok}");
                if (ok) Load(period, 1, null);   // the new place, remembered for the period's prize
            });
        }
    }
}
#endif
