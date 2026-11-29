using UnityEngine;

namespace CityBuilder.Core
{
    /// <summary>
    /// Has this ACCOUNT played the Invasion before (the user, 2026-11-29: like the sandbox's SandboxHistory)? A new
    /// player's first visit to the mode goes straight into a run -- after the «Доска славы» sign-in banner when not signed
    /// in -- with no hall, no theme choice; a player who played before (the flag comes back from the cloud after a
    /// reinstall, or the phone holds run records) gets the hall.
    /// </summary>
    public static class InvasionHistory
    {
        /// <summary>Written through Prefs, so it rides in the cloud's progress snapshot.</summary>
        public const string PlayedKey = "invasion.played";

        public static bool PlayedBefore => PlayerPrefs.GetInt(PlayedKey, 0) == 1 || Invasion.InvasionRecords.LoadDays().Count > 0;

        public static void MarkPlayed()
        {
            if (PlayerPrefs.GetInt(PlayedKey, 0) != 1) Prefs.SetInt(PlayedKey, 1);
        }
    }
}
