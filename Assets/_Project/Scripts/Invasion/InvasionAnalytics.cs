using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Combat;
using CityBuilder.Core;
using CityBuilder.Resources;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CityBuilder.Invasion
{
    /// <summary>
    /// A run's analytics (the user's stage 2, 2026-12-07; card analytics.md). Added by InvasionMode.BeginRun.
    ///   start: `inv_run_start {theme}`; the chain like the tutorial's steps: `inv_chain_sawmill` / `inv_chain_quarry`
    ///     with `sec` and `taps` since the last;
    ///   waves: `inv_wave_done {wave, sec, castle_pct, gold}` every wave, and `inv_wave_5/10/15/20/30` for the funnel;
    ///   moments: `inv_build_first {building}` (each type once), `inv_first_upgrade {wave}`, `inv_first_soldier`,
    ///     `inv_first_hero`, `inv_giant_killed {wave}` (each), `inv_camp_first {wave}`, `inv_king_fell {wave, level}`;
    ///   end: `inv_run_end {wave, score, sec, record, fps, bosses, camps}`; leaving midway: `inv_quit {wave, sec}`.
    /// Nothing here changes the run; every call ends in GameAnalytics (silent off a phone).
    /// </summary>
    public class InvasionAnalytics : MonoBehaviour
    {
        private static readonly int[] Milestones = { 5, 10, 15, 20, 30 };

        private static InvasionAnalytics _live;

        private InvasionWaves _waves;
        private InvasionScore _score;
        private float _stepFrom;
        private int _taps;
        private bool _sawmill, _quarry;
        private readonly HashSet<string> _once = new HashSet<string>();
        private float _frameTime;
        private int _frames;

        public void Begin(InvasionWaves waves, InvasionScore score)
        {
            _live = this;
            _waves = waves;
            _score = score;
            if (_waves != null) _waves.WaveEnded += OnWaveEnded;
            InvasionScore.RunFinished += OnRunFinished;
            ConstructionSite.Finished += OnBuilt;
            OrcUnit.Died += OnOrcDied;
            OrcCampBuilding.OnDestroyed += OnCampBuildingFell;
            Hero.Fell += OnHeroFell;
            if (ArmyManager.Instance != null) ArmyManager.Instance.OnArmyChanged += OnArmyChanged;
            if (HeroRoster.Instance != null) HeroRoster.Instance.HeroesChanged += OnHeroesChanged;
            GameAnalytics.Log("inv_run_start", "theme", GameSettings.InvasionTheme.ToString().ToLowerInvariant());
        }

        private void OnDestroy()
        {
            if (_live == this) _live = null;
            if (_waves != null) _waves.WaveEnded -= OnWaveEnded;
            InvasionScore.RunFinished -= OnRunFinished;
            ConstructionSite.Finished -= OnBuilt;
            OrcUnit.Died -= OnOrcDied;
            OrcCampBuilding.OnDestroyed -= OnCampBuildingFell;
            Hero.Fell -= OnHeroFell;
            if (ArmyManager.Instance != null) ArmyManager.Instance.OnArmyChanged -= OnArmyChanged;
            if (HeroRoster.Instance != null) HeroRoster.Instance.HeroesChanged -= OnHeroesChanged;
        }

        private int Wave => _waves != null ? _waves.WavesSurvived + 1 : 0;
        private long Seconds => _score != null ? Mathf.RoundToInt(_score.RunSeconds) : 0;
        private bool Over => _score != null && _score.Finished;

        private void Update()
        {
            if (Over) return;
            // the average frame rate of the run (played time only)
            if (Time.timeScale > 0f)
            {
                _frameTime += Time.unscaledDeltaTime;
                _frames++;
            }
            if (_sawmill && _quarry) return;
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame) _taps++;
            if (!_sawmill && BuildingInstance.HasAny(BuildingIds.Sawmill)) { _sawmill = true; Chain("inv_chain_sawmill"); }
            if (!_quarry && BuildingInstance.HasAny(BuildingIds.Quarry)) { _quarry = true; Chain("inv_chain_quarry"); }
        }

        private void Chain(string name)
        {
            var now = _score != null ? _score.RunSeconds : Time.timeSinceLevelLoad;
            GameAnalytics.Log(name, "sec", Mathf.RoundToInt(now - _stepFrom), "taps", _taps);
            _stepFrom = now;
            _taps = 0;
        }

        private void Once(string name, params (string key, long value)[] numbers)
        {
            if (_once.Add(name)) GameAnalytics.Log(name, numbers);
        }

        private void OnWaveEnded(int wave)
        {
            if (Over) return;
            var castle = BuildingInstance.TownHall;
            var castlePct = castle != null && castle.MaxHealth > 0 ? Mathf.RoundToInt(100f * castle.CurrentHealth / castle.MaxHealth) : 0;
            var gold = ResourceManager.Instance != null ? ResourceManager.Instance.GetAmount(InvasionRules.Money) : 0;
            GameAnalytics.Log("inv_wave_done", ("wave", wave), ("sec", Seconds), ("castle_pct", castlePct), ("gold", gold));
            foreach (var mark in Milestones)
                if (wave == mark) GameAnalytics.Log("inv_wave_" + mark);
        }

        private void OnBuilt(BuildingInstance building)
        {
            if (Over || building == null || building.Data == null || building.IsBot) return;
            if (building.Level <= 1)
            {
                if (_once.Add("build:" + building.Data.buildingName))
                    GameAnalytics.Log("inv_build_first", "building", building.Data.buildingName);
            }
            else Once("inv_first_upgrade", ("wave", Wave));
        }

        private void OnArmyChanged()
        {
            if (!Over && ArmyManager.Instance != null && ArmyManager.Instance.SoldierCount > 0) Once("inv_first_soldier", ("wave", Wave));
        }

        private void OnHeroesChanged()
        {
            // the King is always there: a second hero is the first one hired
            if (!Over && HeroRoster.Instance != null && HeroRoster.Instance.Heroes.Count > 1) Once("inv_first_hero", ("wave", Wave));
        }

        private void OnOrcDied(OrcUnit orc)
        {
            if (!Over && orc != null && orc.Kind == OrcKind.Giant) GameAnalytics.Log("inv_giant_killed", "wave", Wave);
        }

        private void OnCampBuildingFell(OrcCampBuilding building)
        {
            if (!Over && building != null && InvasionScore.Scores(building.Kind)) Once("inv_camp_first", ("wave", Wave));
        }

        private void OnHeroFell(Hero hero)
        {
            if (!Over && hero != null && hero.Type == SoldierType.King)
                GameAnalytics.Log("inv_king_fell", ("wave", Wave), ("level", hero.Level));
        }

        private void OnRunFinished(InvasionScore score, bool record)
        {
            if (score != _score) return;
            var fps = _frameTime > 0f ? Mathf.RoundToInt(_frames / _frameTime) : 0;
            GameAnalytics.Log("inv_run_end", ("wave", score.WavesSurvived), ("score", score.Total), ("sec", Seconds),
                ("record", record ? 1 : 0), ("fps", fps), ("bosses", score.BossesSlain), ("camps", score.CampBuildingsRazed));
        }

        /// <summary>Out to the main menu from the game menu while the run is still on (GameMenuController).</summary>
        public static void LeftToMenu()
        {
            if (_live == null || _live.Over) return;
            GameAnalytics.Log("inv_quit", ("wave", _live.Wave), ("sec", _live.Seconds));
        }
    }
}
