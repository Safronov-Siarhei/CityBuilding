using UnityEngine;

namespace CityBuilder.Core
{
    /// <summary>
    /// A build for players (CB_RELEASE: `-release` or the store bundle; RELEASE_PLAN B «release flags», 2026-12-07) writes
    /// only warnings and errors to the phone's log: the ~70 Debug.Log lines are for us, cost a string and a logcat write
    /// each, and a player's log is nobody's reading. Errors and exceptions still reach the log and Crashlytics.
    /// BuildAndroid also drops the stack traces of plain logs and warnings in those builds.
    /// </summary>
    public static class ReleaseLogs
    {
#if CB_RELEASE
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Quiet() => Debug.unityLogger.filterLogType = LogType.Warning;
#endif
    }
}
