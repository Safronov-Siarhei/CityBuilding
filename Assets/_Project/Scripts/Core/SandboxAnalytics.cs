using System.Collections;
using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Citizens;
using CityBuilder.Resources;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CityBuilder.Core
{
    /// <summary>
    /// The sandbox's analytics (the user's stage 3, 2026-12-07: «Всё сразу»; card analytics.md). One runner across
    /// scenes (made at start, like PiggyRunner); a town is a sandbox game in the game scene, not a dungeon.
    ///   start: `sb_game_start {map; new, raids, peace, quiet, fires, storms, plague, goods, build, research, fog}`,
    ///     a new game's start chain `sb_chain_<building>` with `sec` and `taps` since the last link;
    ///   town: `sb_day` (a snapshot every analytics_snapshot_days game days), `sb_people_10/25/50/100/200`,
    ///     `sb_build_first {building, day}` (the town's first of a type), `sb_level_first {building, level}` (the first
    ///     to reach a level), `sb_research_done {count, day}`, `sb_ship {kind}`, `sb_new_island {islands, day}`,
    ///     `sb_relocate {building}`, `sb_dungeon_enter {level}` / `sb_dungeon_back`, `sb_save_manual`;
    ///   disasters: `sb_raid`, `sb_tribute`, `sb_first_building_lost {building}`, `sb_plague {people}`,
    ///     `sb_plague_end`, `sb_plague_banner`, `sb_fire {cause}`, `sb_fire_banner`, `sb_ruin_restore` / `sb_ruin_clear`,
    ///     `sb_first_death {cause}`, `sb_game_over {won, day}`;
    ///   money: `sb_instant_build {crystals}`;
    ///   leaving: `sb_session_end {min, day, how: 0 out of the town, 1 the app to the background}`.
    /// Nothing here changes the game; every call ends in GameAnalytics (silent off a phone).
    /// </summary>
    public class SandboxAnalytics : MonoBehaviour
    {
        // the death causes the snapshot counts (Died's argument)
        public const int Hunger = 0, Sickness = 1, Beasts = 2, Killed = 3;
        private static readonly string[] CauseNames = { "hunger", "sickness", "beasts", "killed" };
        private static readonly int[] PeopleMarks = { 10, 25, 50, 100, 200 };

        private static SandboxAnalytics _live;
        private static bool _opened;
        private static string _openedSave;

        private bool _town;          // a sandbox town is on screen now
        private bool _session;       // the played time below belongs to a session not yet reported
        private float _played;
        private bool _newGame;
        private int _chainNext = -1;
        private float _chainFrom;
        private int _taps;
        private GameCalendar _calendar;
        private CitizenManager _people;
        private Research.ResearchManager _research;
        private GameOverManager _gameOver;
        private int _researchSeen;
        private int _peopleMark;
        private readonly int[] _deaths = new int[4];
        private int _lost;
        private readonly HashSet<string> _once = new HashSet<string>();
        private readonly HashSet<int> _islands = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_live != null) return;
            var go = new GameObject("SandboxAnalytics");
            DontDestroyOnLoad(go);
            _live = go.AddComponent<SandboxAnalytics>();
            SceneManager.sceneLoaded += (scene, mode) => _live.OnSceneLoaded();
            SceneManager.sceneUnloaded += scene => _live.OnSceneUnloaded();
        }

        /// <summary>GameSaveController.Awake: the game scene is opening (a save's name, or null for a new world).</summary>
        public static void Opened(string saveName)
        {
            _opened = true;
            _openedSave = saveName;
        }

        /// <summary>Is a sandbox town being played now (the static hooks below send only then).</summary>
        public static bool Here => _live != null && _live._town;

        /// <summary>A sandbox-only event: nothing outside a sandbox town.</summary>
        public static void Log(string name)
        {
            if (Here) GameAnalytics.Log(name);
        }

        public static void Log(string name, string key, string text)
        {
            if (Here) GameAnalytics.Log(name, key, text);
        }

        public static void Log(string name, string key, long value)
        {
            if (Here) GameAnalytics.Log(name, key, value);
        }

        public static void Log(string name, params (string key, long value)[] numbers)
        {
            if (Here) GameAnalytics.Log(name, numbers);
        }

        public static void Log(string name, string key, string text, params (string key, long value)[] numbers)
        {
            if (Here) GameAnalytics.Log(name, key, text, numbers);
        }

        /// <summary>People died (the snapshot counts them by cause; the first of each cause is its own event).</summary>
        public static void Died(int cause, int count = 1)
        {
            if (!Here || count <= 0 || cause < 0 || cause >= CauseNames.Length) return;
            _live._deaths[cause] += count;
            if (_live._once.Add("death:" + cause)) GameAnalytics.Log("sb_first_death", "cause", CauseNames[cause]);
        }

        private static int Day => GameCalendar.Instance != null ? GameCalendar.Instance.CurrentDay : 0;

        // ------------------------------------------------------------ the town opening and closing

        private void OnSceneLoaded()
        {
            if (!_opened) return;
            _opened = false;
            StopAllCoroutines();
            StartCoroutine(Begin(_openedSave));
        }

        private IEnumerator Begin(string save)
        {
            // every Start of the scene first: the dungeon, the modes and the loaded town are known only then
            yield return null;
            if (GameCalendar.Instance == null || !PiggyTasks.InSandbox || Dungeon.DungeonMode.IsActive) yield break;
            var back = save == Saving.SaveSystem.HiddenTownSlot;
            if (!back)
            {
                // a new town: what was counted belongs to the last one
                _once.Clear();
                _peopleMark = 0;
                _lost = 0;
                System.Array.Clear(_deaths, 0, _deaths.Length);
                _newGame = string.IsNullOrEmpty(save);
                _chainNext = _newGame ? 0 : -1;
                _chainFrom = 0f;
                _taps = 0;
            }
            _town = true;
            if (!_session) { _session = true; _played = 0f; }
            Listen();
            _islands.Clear();
            foreach (var b in BuildingInstance.All)
                if (b != null && !b.IsBot) _islands.Add(HousePeople.IslandOf(b));
            _researchSeen = _research != null ? _research.CompletedCount : 0;
            if (back)
            {
                GameAnalytics.Log("sb_dungeon_back");
                yield break;
            }
            var w = WorldSettings.Current ?? new WorldSettings();
            var map = Maps.MeshMapApplier.Instance != null ? Maps.MeshMapApplier.Instance.CurrentMapId : "";
            GameAnalytics.Log("sb_game_start", "map", map ?? "", ("new", _newGame ? 1 : 0), ("raids", w.raids),
                ("peace", w.neighbourPeace ? 1 : 0), ("quiet", w.quietStart), ("fires", w.fires ? 1 : 0),
                ("storms", w.storms ? 1 : 0), ("plague", w.plague ? 1 : 0), ("goods", w.startGoods),
                ("build", w.buildSpeed), ("research", w.researchSpeed), ("fog", w.fog ? 1 : 0));
        }

        private void OnSceneUnloaded()
        {
            if (!_town) return;
            Unlisten();
            _town = false;
            // into a dungeon (DungeonTravel set its id; DungeonMode clears it on arrival): the session goes on
            if (!string.IsNullOrEmpty(Saving.GameSessionIntent.DungeonId)) return;
            EndSession(0);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                if (_town) EndSession(1);
            }
            else if (_town && !_session)
            {
                _session = true;
                _played = 0f;
            }
        }

        private void EndSession(int how)
        {
            if (!_session) return;
            _session = false;
            GameAnalytics.Log("sb_session_end", ("min", Mathf.RoundToInt(_played / 60f)), ("day", Day), ("how", how));
        }

        private void Listen()
        {
            Unlisten();
            _calendar = GameCalendar.Instance;
            _people = CitizenManager.Instance;
            _research = Research.ResearchManager.Instance;
            if (_calendar != null) _calendar.OnDayPassed += OnDay;
            if (_people != null) _people.OnPopulationChanged += OnPeople;
            if (_research != null) _research.OnResearchChanged += OnResearch;
            ConstructionSite.Finished += OnBuilt;
            BuildingInstance.OnDestroyedInCombat += OnLost;
            _gameOver = GameOverManager.Instance;
            if (_gameOver != null) _gameOver.OnGameEnded += OnGameEnded;
        }

        private void Unlisten()
        {
            if (_calendar != null) _calendar.OnDayPassed -= OnDay;
            if (_people != null) _people.OnPopulationChanged -= OnPeople;
            if (_research != null) _research.OnResearchChanged -= OnResearch;
            _calendar = null;
            _people = null;
            ConstructionSite.Finished -= OnBuilt;
            BuildingInstance.OnDestroyedInCombat -= OnLost;
            if (_gameOver != null) _gameOver.OnGameEnded -= OnGameEnded;
            _gameOver = null;
        }

        // ------------------------------------------------------------ the town going on

        private void Update()
        {
            if (!_town) return;
            if (Time.timeScale > 0f) _played += Time.unscaledDeltaTime;
            if (_chainNext < 0) return;
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame) _taps++;
            // the start chain: the Town Hall, then BuildingPlacer's links, each logged once it stands
            var ids = BuildingPlacer.StartChain;
            var id = _chainNext == 0 ? BuildingIds.TownHall : _chainNext - 1 < ids.Count ? ids[_chainNext - 1] : null;
            if (id == null) { _chainNext = -1; return; }
            if (!BuildingInstance.HasAny(id)) return;
            GameAnalytics.Log("sb_chain_" + id.ToLowerInvariant(), "sec", Mathf.RoundToInt(_played - _chainFrom), "taps", _taps);
            _chainFrom = _played;
            _taps = 0;
            _chainNext++;
        }

        private void OnDay()
        {
            var day = Day;
            if (BalanceConfig.Instance == null || day % BalanceConfig.Instance.AnalyticsSnapshotDays != 0) return;
            var buildings = 0;
            foreach (var b in BuildingInstance.All) if (b != null && !b.IsBot) buildings++;
            var hall = BuildingInstance.TownHall;
            var coins = ResourceManager.Instance != null ? ResourceManager.Instance.GetAmount(ResourceType.Coins) : 0;
            GameAnalytics.Log("sb_day", ("day", day), ("people", _people != null ? _people.TotalPopulation : 0),
                ("buildings", buildings), ("hall", hall != null ? hall.Level : 0), ("coins", coins),
                ("crystals", Wallet.UpgradeCrystals),
                ("happy", HappinessManager.Instance != null ? HappinessManager.Instance.HappinessPercent : 0),
                ("research", _research != null ? _research.CompletedCount : 0), ("islands", _islands.Count),
                ("min", Mathf.RoundToInt(_played / 60f)), ("lost", _lost), ("d_hunger", _deaths[Hunger]),
                ("d_sick", _deaths[Sickness]), ("d_beasts", _deaths[Beasts]), ("d_killed", _deaths[Killed]));
            _lost = 0;
            System.Array.Clear(_deaths, 0, _deaths.Length);
        }

        private void OnPeople()
        {
            if (_people == null) return;
            while (_peopleMark < PeopleMarks.Length && _people.TotalPopulation >= PeopleMarks[_peopleMark])
            {
                var mark = PeopleMarks[_peopleMark++];
                if (_once.Add("people:" + mark)) GameAnalytics.Log("sb_people_" + mark, "day", Day);
            }
        }

        private void OnResearch()
        {
            if (_research == null || _research.CompletedCount <= _researchSeen) return;
            _researchSeen = _research.CompletedCount;
            GameAnalytics.Log("sb_research_done", "count", _researchSeen, "day", Day);
        }

        private void OnBuilt(BuildingInstance building)
        {
            if (!_town || building == null || building.Data == null || building.IsBot) return;
            var id = building.Data.buildingName;
            if (building.Level <= 1)
            {
                if (BuildingInstance.CountOf(id) <= 1 && _once.Add("build:" + id))
                    GameAnalytics.Log("sb_build_first", "building", id, ("day", Day));
            }
            else
            {
                var first = true;
                foreach (var other in BuildingInstance.All)
                    if (other != null && other != building && !other.IsBot && other.Data == building.Data && other.Level >= building.Level) { first = false; break; }
                if (first && _once.Add("level:" + id + building.Level))
                    GameAnalytics.Log("sb_level_first", "building", id, ("level", building.Level), ("day", Day));
            }
            if (_islands.Add(HousePeople.IslandOf(building)) && _islands.Count > 1)
                GameAnalytics.Log("sb_new_island", "islands", _islands.Count, "day", Day);
        }

        private void OnLost(BuildingInstance building)
        {
            if (!_town || building == null || building.IsBot) return;
            _lost++;
            if (_once.Add("lost") && building.Data != null) GameAnalytics.Log("sb_first_building_lost", "building", building.Data.buildingName);
        }

        private void OnGameEnded(bool won) => GameAnalytics.Log("sb_game_over", "won", won ? 1 : 0, "day", Day);
    }
}
