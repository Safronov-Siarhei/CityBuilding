using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace CityBuilder.Core
{
    /// <summary>
    /// «Правки на лету» (the user, 2026-12-13): numbers changed after release without a new build. The game downloads the
    /// sheet tab «Правки на лету» (published as CSV) in the background at start, keeps the last good copy on the phone,
    /// and lays it over the numbers built in (BalanceConfig works on a copy of its asset, so nothing is written back).
    /// - Columns: key | value | mode (все / песочница / нашествие) | versions (empty = every build, else «1.0.3, 1.0.4») |
    ///   on (да / нет) | comment.
    /// - key: any economy key (the key/value tabs: «Армия и отряды», «Орки и набеги», «Песочница: настройки»...), or a
    ///   unit's number `unit.<id>.<column>[.<level>]` -- max_health, attack_damage, attack_interval_sec, walk_speed,
    ///   recruit_coins, upkeep_coins_per_day (no level = every level), attack_range_units, attack_range_structures,
    ///   engage_radius; or a building's price and time `building.<id>.cost.<resource>` (to build), `building.<id>.up3.<resource>`
    ///   (to reach level 3; up2..up5), `building.<id>.build_sec[.<level>]` -- resource as the sheet writes it («Дерево») or
    ///   Wood; 0 takes the resource out of the price. The sandbox's buildings are patched in memory (restored on quit).
    /// - A value that is no number, or more than ten times off the built-in one (either way), is skipped with a warning.
    /// - What arrives while a scene plays is used from the next scene load (a new game, the menu), never mid-fight.
    /// </summary>
    public static class RemoteTweaks
    {
        // the published «Правки на лету» tab (the sheet's publication id is public: verify_sheet.py has it too)
        private const string Url = "https://docs.google.com/spreadsheets/d/e/2PACX-1vSZ1UnjqdmTaPue3aALGzUU9r0Uh"
            + "XNGt-B8qes16Z8FpnxVy3vLdukeqWnAZsbRCG3ayHa8i21wuiCh/pub?gid=" + TabGid + "&single=true&output=csv";
        public const string TabGid = "2000100";
        private const float MaxFactor = 10f;
        private const int UnknownMax = 100000;

        private struct Row
        {
            public string Key;
            public float Value;
            public int Mode;   // 0 every mode, 1 sandbox, 2 Invasion
        }

        private static readonly List<Row> Rows = new List<Row>();
        private static bool _loaded;
        private static string _pending;

        private static string CachePath => Path.Combine(Application.persistentDataPath, "remote_tweaks.csv");

        /// <summary>How many tweaks are in force for this build (the settings screen may show it).</summary>
        public static int Count
        {
            get
            {
                EnsureLoaded();
                return Rows.Count;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!Application.isPlaying) return;
            EnsureLoaded();
            SceneManager.sceneLoaded += (_, __) =>
            {
                TakePending();
                PatchSandboxBuildings();
            };
            Application.quitting += RestoreSandboxBuildings;
            var host = new GameObject("RemoteTweaks") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<Runner>().StartCoroutine(Download());
        }

        private class Runner : MonoBehaviour { }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                if (File.Exists(CachePath)) Parse(File.ReadAllText(CachePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"RemoteTweaks: the saved copy could not be read ({e.Message}); playing on the built-in numbers.");
                Rows.Clear();
            }
        }

        private static IEnumerator Download()
        {
            using var request = UnityWebRequest.Get(Url + "&cb=" + DateTime.UtcNow.Ticks);
            request.timeout = 15;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.Log($"RemoteTweaks: no download ({request.error}); keeping the saved copy.");
                yield break;
            }
            var text = request.downloadHandler.text;
            // a Google error page instead of the tab: keep what we have
            if (string.IsNullOrEmpty(text) || text.TrimStart().StartsWith("<", StringComparison.Ordinal)) yield break;
            string saved = null;
            try
            {
                if (File.Exists(CachePath)) saved = File.ReadAllText(CachePath);
            }
            catch (Exception) { }
            if (saved == text) yield break;
            try
            {
                File.WriteAllText(CachePath, text);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"RemoteTweaks: could not save the copy ({e.Message}).");
            }
            _pending = text;
            // nothing is being played yet (the splash, the menu): in force at once
            var scene = SceneManager.GetActiveScene().name;
            if (scene == "Splash" || scene == "MainMenu") TakePending();
        }

        private static void TakePending()
        {
            if (_pending == null) return;
            var text = _pending;
            _pending = null;
            Parse(text);
            BalanceConfig.ReapplyTweaks();
            PatchSandboxBuildings();
        }

        // ---------------------------------------------------------------- the sandbox's building assets

        private static readonly HashSet<string> PatchedBuildings = new HashSet<string>();

        /// <summary>
        /// The sandbox builds from BuildingData assets baked from the sandbox rows: every building a tweak touches (now or
        /// before) takes its row again from the patched sandbox config. An Invasion run builds from its own copies
        /// (InvasionMode.ForRun reads the patched run config), so it is left alone.
        /// </summary>
        private static void PatchSandboxBuildings()
        {
            if (!Application.isPlaying || Invasion.InvasionMode.IsActive) return;
            var touched = new HashSet<string>(PatchedBuildings);
            foreach (var row in Rows)
                if (row.Mode != 2 && row.Key.StartsWith("building.", StringComparison.Ordinal))
                {
                    var parts = row.Key.Split('.');
                    if (parts.Length >= 3) touched.Add(parts[1]);
                }
            if (touched.Count == 0) return;
            var config = BalanceConfig.Sandbox;
            ApplyRows(touched, config);
            PatchedBuildings.Clear();
            foreach (var id in touched) PatchedBuildings.Add(id);
        }

        private static void RestoreSandboxBuildings()
        {
            if (PatchedBuildings.Count == 0 || BalanceConfig.SandboxSource == null) return;
            ApplyRows(PatchedBuildings, BalanceConfig.SandboxSource);
            PatchedBuildings.Clear();
        }

        private static void ApplyRows(HashSet<string> ids, BalanceConfig config)
        {
            var placer = UnityEngine.Object.FindAnyObjectByType<Buildings.BuildingPlacer>();
            if (placer == null || config == null) return;
            void Patch(Buildings.BuildingData data)
            {
                if (data == null || !ids.Contains(data.buildingName)) return;
                var row = config.Building(data.buildingName);
                if (row != null) data.ApplyBalance(row);
            }
            foreach (var data in placer.AvailableBuildings) Patch(data);
            Patch(placer.MandatoryFirstBuilding);
        }

        private static void Parse(string text)
        {
            Rows.Clear();
            var version = Application.version;
            var first = true;
            foreach (var cells in Csv(text))
            {
                if (first)
                {
                    first = false;
                    continue;   // the header
                }
                if (cells.Count < 2) continue;
                var key = cells[0].Trim();
                if (key.Length == 0 || key.StartsWith("#", StringComparison.Ordinal)) continue;
                var on = cells.Count > 4 ? cells[4].Trim().ToLowerInvariant() : string.Empty;
                if (on == "нет" || on == "no" || on == "0") continue;
                var versions = cells.Count > 3 ? cells[3].Trim() : string.Empty;
                if (versions.Length > 0 && !Lists(versions, version)) continue;
                if (!TryNumber(cells[1], out var value))
                {
                    Debug.LogWarning($"RemoteTweaks: '{key}' = '{cells[1]}' is no number; skipped.");
                    continue;
                }
                var mode = cells.Count > 2 ? cells[2].Trim().ToLowerInvariant() : string.Empty;
                Rows.Add(new Row
                {
                    Key = key,
                    Value = value,
                    Mode = mode.StartsWith("пес", StringComparison.Ordinal) || mode.StartsWith("sand", StringComparison.Ordinal) ? 1
                        : mode.StartsWith("наш", StringComparison.Ordinal) || mode.StartsWith("inv", StringComparison.Ordinal) ? 2 : 0,
                });
            }
        }

        private static bool Lists(string versions, string version)
        {
            foreach (var part in versions.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (part.Trim() == version) return true;
            return false;
        }

        private static bool TryNumber(string cell, out float value) =>
            float.TryParse(cell.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);

        /// <summary>Lays the tweaks for this mode over `copy`, starting each time from `source` (the asset as built).</summary>
        public static void ApplyTo(BalanceConfig copy, BalanceConfig source, bool run)
        {
            if (copy == null || source == null) return;
            EnsureLoaded();
            // back to the built-in numbers first, so a tweak taken out of the tab is gone too
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source), copy);
            if (Rows.Count == 0) return;

            var economy = new Dictionary<string, float>();
            var applied = 0;
            foreach (var row in Rows)
            {
                if (row.Mode == 1 && run || row.Mode == 2 && !run) continue;
                if (row.Key.StartsWith("unit.", StringComparison.Ordinal))
                {
                    if (PatchUnit(copy, row)) applied++;
                    continue;
                }
                if (row.Key.StartsWith("building.", StringComparison.Ordinal))
                {
                    if (PatchBuilding(copy, row)) applied++;
                    continue;
                }
                if (!copy.TryImportedValue(row.Key, out var built))
                {
                    Debug.LogWarning($"RemoteTweaks: no number '{row.Key}' in this build; skipped.");
                    continue;
                }
                if (!Sane(row.Key, built, row.Value)) continue;
                economy[row.Key] = row.Value;
            }
            if (economy.Count > 0)
            {
                if (copy.PatchEconomy(economy)) applied += economy.Count;
                else Debug.LogWarning("RemoteTweaks: this build's balance asset has no stored key set; economy tweaks skipped.");
            }
            if (applied > 0) Debug.Log($"RemoteTweaks: {applied} tweak(s) in force ({(run ? "Invasion" : "sandbox")}).");
        }

        private static bool Sane(string key, float built, float value)
        {
            bool ok;
            if (Mathf.Approximately(built, 0f)) ok = Mathf.Abs(value) <= UnknownMax;
            else if (Mathf.Sign(built) != Mathf.Sign(value) && !Mathf.Approximately(value, 0f)) ok = false;
            else ok = Mathf.Approximately(value, 0f) || (Mathf.Abs(value) <= Mathf.Abs(built) * MaxFactor && Mathf.Abs(value) >= Mathf.Abs(built) / MaxFactor);
            if (!ok) Debug.LogWarning($"RemoteTweaks: '{key}' = {value} is too far from the built-in {built}; skipped.");
            return ok;
        }

        private static bool PatchUnit(BalanceConfig copy, Row row)
        {
            // unit.<id>.<column>[.<level>]
            var parts = row.Key.Split('.');
            if (parts.Length < 3 || parts.Length > 4)
            {
                Debug.LogWarning($"RemoteTweaks: '{row.Key}' -- write unit.<id>.<column> or unit.<id>.<column>.<level>; skipped.");
                return false;
            }
            UnitBalance unit = null;
            foreach (var u in copy.UnitRows)
                if (u != null && u.id == parts[1]) unit = u;
            if (unit == null)
            {
                Debug.LogWarning($"RemoteTweaks: no unit '{parts[1]}'; skipped.");
                return false;
            }
            var column = parts[2];
            var level = 0;
            if (parts.Length == 4 && (!int.TryParse(parts[3], out level) || level < 1 || level > unit.levels.Count))
            {
                Debug.LogWarning($"RemoteTweaks: '{row.Key}' has no such level; skipped.");
                return false;
            }
            switch (column)
            {
                case "attack_range_units":
                    if (!Sane(row.Key, unit.attackRangeUnits, row.Value)) return false;
                    unit.attackRangeUnits = row.Value;
                    return true;
                case "attack_range_structures":
                    if (!Sane(row.Key, unit.attackRangeStructures, row.Value)) return false;
                    unit.attackRangeStructures = row.Value;
                    return true;
                case "engage_radius":
                    if (!Sane(row.Key, unit.engageRadius, row.Value)) return false;
                    unit.engageRadius = row.Value;
                    return true;
            }
            var any = false;
            for (var i = 0; i < unit.levels.Count; i++)
            {
                if (level > 0 && i != level - 1) continue;
                var stats = unit.levels[i];
                if (stats == null) continue;
                switch (column)
                {
                    case "max_health":
                        if (!Sane(row.Key, stats.maxHealth, row.Value)) return any;
                        stats.maxHealth = Mathf.Max(1, Mathf.RoundToInt(row.Value));
                        break;
                    case "attack_damage":
                        if (!Sane(row.Key, stats.attackDamage, row.Value)) return any;
                        stats.attackDamage = Mathf.Max(0, Mathf.RoundToInt(row.Value));
                        break;
                    case "attack_interval_sec":
                        if (!Sane(row.Key, stats.attackIntervalSeconds, row.Value)) return any;
                        stats.attackIntervalSeconds = Mathf.Max(0.05f, row.Value);
                        break;
                    case "walk_speed":
                        if (!Sane(row.Key, stats.walkSpeed, row.Value)) return any;
                        stats.walkSpeed = Mathf.Max(0.05f, row.Value);
                        break;
                    case "recruit_coins":
                        if (!Sane(row.Key, stats.recruitCoins, row.Value)) return any;
                        stats.recruitCoins = Mathf.Max(0, Mathf.RoundToInt(row.Value));
                        break;
                    case "upkeep_coins_per_day":
                        if (!Sane(row.Key, stats.upkeepCoinsPerDay, row.Value)) return any;
                        stats.upkeepCoinsPerDay = Mathf.Max(0, Mathf.RoundToInt(row.Value));
                        break;
                    default:
                        Debug.LogWarning($"RemoteTweaks: unit column '{column}' cannot be changed on the fly; skipped.");
                        return false;
                }
                any = true;
            }
            return any;
        }

        private static bool PatchBuilding(BalanceConfig copy, Row row)
        {
            // building.<id>.cost.<resource> | building.<id>.up<2..5>.<resource> | building.<id>.build_sec[.<level>]
            var parts = row.Key.Split('.');
            var building = parts.Length >= 3 ? copy.Building(parts[1]) : null;
            if (building == null)
            {
                Debug.LogWarning($"RemoteTweaks: '{row.Key}' -- no such building (write building.<id>.cost.<resource>); skipped.");
                return false;
            }
            if (parts[2] == "build_sec")
            {
                var level = 0;
                if (parts.Length == 4 && (!int.TryParse(parts[3], out level) || level < 1 || level > building.levels.Count))
                {
                    Debug.LogWarning($"RemoteTweaks: '{row.Key}' has no such level; skipped.");
                    return false;
                }
                var any = false;
                for (var i = 0; i < building.levels.Count; i++)
                {
                    if (level > 0 && i != level - 1) continue;
                    var stats = building.levels[i];
                    if (stats == null || !Sane(row.Key, stats.buildSeconds, row.Value)) continue;
                    stats.buildSeconds = Mathf.Max(0, Mathf.RoundToInt(row.Value));
                    any = true;
                }
                return any;
            }
            if (parts.Length != 4 || !Resources.ResourceNames.TryParse(parts[3], out var type))
            {
                Debug.LogWarning($"RemoteTweaks: '{row.Key}' -- write building.<id>.cost.<resource> or building.<id>.up3.<resource>; skipped.");
                return false;
            }
            List<Resources.ResourceAmount> price;
            switch (parts[2])
            {
                case "cost": price = building.cost; break;
                case "up2": price = building.upgradeToLevel2Cost; break;
                case "up3": price = building.upgradeToLevel3Cost; break;
                case "up4": price = building.upgradeToLevel4Cost; break;
                case "up5": price = building.upgradeToLevel5Cost; break;
                default:
                    Debug.LogWarning($"RemoteTweaks: '{row.Key}' -- the price is cost or up2..up5; skipped.");
                    return false;
            }
            var amount = Mathf.Max(0, Mathf.RoundToInt(row.Value));
            for (var i = 0; i < price.Count; i++)
            {
                if (price[i] == null || price[i].type != type) continue;
                if (!Sane(row.Key, price[i].amount, row.Value)) return false;
                if (amount == 0) price.RemoveAt(i);
                else price[i].amount = amount;
                return true;
            }
            if (amount == 0) return true;
            if (!Sane(row.Key, 0f, row.Value)) return false;
            price.Add(new Resources.ResourceAmount { type = type, amount = amount });
            return true;
        }

        /// <summary>A minimal CSV reader: quoted cells, doubled quotes, commas and line breaks inside quotes.</summary>
        private static IEnumerable<List<string>> Csv(string text)
        {
            var row = new List<string>();
            var cell = new System.Text.StringBuilder();
            var quoted = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else quoted = false;
                    }
                    else cell.Append(c);
                    continue;
                }
                switch (c)
                {
                    case '"':
                        quoted = true;
                        break;
                    case ',':
                        row.Add(cell.ToString());
                        cell.Clear();
                        break;
                    case '\r':
                        break;
                    case '\n':
                        row.Add(cell.ToString());
                        cell.Clear();
                        yield return row;
                        row = new List<string>();
                        break;
                    default:
                        cell.Append(c);
                        break;
                }
            }
            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                yield return row;
            }
        }
    }
}
