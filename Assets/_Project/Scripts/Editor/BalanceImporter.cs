using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using CityBuilder.Buildings;
using CityBuilder.Core;
using CityBuilder.Resources;
using UnityEditor;
using UnityEngine;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// Where the balance spreadsheet becomes game data.
    ///
    /// The chain is: Google Sheet (authoring, with derived columns and formatting that make the
    /// numbers mean something) -> CSV files committed in Assets/_Project/Balance -> the
    /// BalanceConfig asset the game reads.
    ///
    /// The CSVs are committed deliberately: a batchmode build on any machine, and the whole test
    /// suite, must never depend on the network or on anyone's Google session. "Pull From Google
    /// Sheets" is a manual refresh of those files, not a build step.
    /// </summary>
    public static class BalanceImporter
    {
        public const string BalanceFolder = "Assets/_Project/Balance";
        public const string UnitsCsvPath = BalanceFolder + "/units.csv";
        public const string EconomyCsvPath = BalanceFolder + "/economy.csv";
        public const string BuildingsCsvPath = BalanceFolder + "/buildings.csv";
        public const string RecipesCsvPath = BalanceFolder + "/recipes.csv";
        public const string LocalizationCsvPath = BalanceFolder + "/localization.csv";
        public const string LocalizationAssetPath = "Assets/_Project/Resources/LocalizationConfig.asset";
        public const string SettingsAssetPath = BalanceFolder + "/BalanceSheetSettings.asset";
        /// <summary>Which sheet tabs make up which CSV: target, gid, the tab's name (for the reader).</summary>
        public const string SheetTabsPath = BalanceFolder + "/sheet_tabs.csv";
        public const string ConfigAssetPath = "Assets/_Project/Resources/BalanceConfig.asset";
        /// <summary>The sheet's invasion tab: the Invasion mode's own numbers, laid over the other tabs for a run.</summary>
        public const string InvasionCsvPath = BalanceFolder + "/invasion.csv";
        /// <summary>The sheet's sandbox tab (the user, 2026-10-25): the sandbox's building, people and hero numbers, laid over the other tabs for the sandbox.</summary>
        public const string SandboxCsvPath = BalanceFolder + "/sandbox.csv";

        /// <summary>The sheet's botwaves tab (the user, 2026-11-04): the bot's raid waves at war, a row per unit type in a wave.</summary>
        public const string BotWavesCsvPath = BalanceFolder + "/botwaves.csv";
        /// <summary>The sheet's tab «Кампания: волны обороны» (the user, 2026-11-12): mission 2's waves, a row each.</summary>
        public const string M2WavesCsvPath = BalanceFolder + "/m2waves.csv";
        public const string OrcWavesCsvPath = BalanceFolder + "/orcwaves.csv";
        public const string PortalWavesCsvPath = BalanceFolder + "/portalwaves.csv";
        public const string PortalGuardsCsvPath = BalanceFolder + "/portalguards.csv";
        /// <summary>The sheet's tab «Мини-игра: оборона башнями» (the user, 2026-12-10): the tower-defence mini-game's keys.</summary>
        public const string MiniGameTdCsvPath = BalanceFolder + "/minigametd.csv";
        /// <summary>The sheet's tab «Копилка: задания» (the user, 2026-11-16): the piggy bank's tasks, a row each.</summary>
        public const string PiggyTasksCsvPath = BalanceFolder + "/piggytasks.csv";
        /// <summary>The sheet's tab «Зал дипломатии: таблицы» (the user, 2026-11-17): help requests, the bot's gifts, trade offers.</summary>
        public const string DiplomacyCsvPath = BalanceFolder + "/diplomacy.csv";
        public const string StorageCsvPath = BalanceFolder + "/storage.csv";
        /// <summary>The sheet's tab «Новости» (the user, 2026-11-17): the main menu's news, a row each.</summary>
        public const string NewsCsvPath = BalanceFolder + "/news.csv";

        /// <summary>The sheet's tutorial tab (the user, 2026-11-05): every number of the tutorial, key/value, laid over the economy keys.</summary>
        public const string TutorialCsvPath = BalanceFolder + "/tutorial.csv";
        public const string RunConfigAssetPath = "Assets/_Project/Resources/" + BalanceConfig.RunResourcePath + ".asset";

        [MenuItem("CityBuilder/Balance/Rebuild Config From CSV")]
        public static void RebuildConfigMenuItem()
        {
            RebuildConfig();
            EditorUtility.DisplayDialog("Баланс", $"Конфиг пересобран из CSV:\n{ConfigAssetPath}", "OK");
        }

        /// <summary>
        /// Regenerates the BalanceConfig asset from the committed CSVs. Called by SetupProject.Run
        /// too, so a full project rebuild can never leave the asset behind the CSVs.
        /// </summary>
        public static BalanceConfig RebuildConfig()
        {
            var unitRows = ReadCsv(UnitsCsvPath);
            var buildingRows = ReadCsv(BuildingsCsvPath);
            var recipes = ReadRecipes(RecipesCsvPath);
            var units = ReadUnits(unitRows, UnitsCsvPath);
            var buildings = ReadBuildings(buildingRows, BuildingsCsvPath);
            AttachRecipes(buildings, recipes);
            var economy = ReadEconomy(ReadCsv(EconomyCsvPath), EconomyCsvPath);
            var invasion = OverlayTab.Read(InvasionCsvPath, "an Invasion run plays on the sandbox's numbers");
            var sandbox = OverlayTab.Read(SandboxCsvPath, "the sandbox plays on the buildings, units and economy tabs alone");

            // The sandbox has the run's own keys too (the waves', the jungle's...), so anything that
            // asks for one outside a run -- an EditMode test of the wave ramp -- reads the sheet's
            // value; the invasion tab's overrides of sandbox keys stay the run's alone. The sandbox
            // tab's own cells and keys come last and win (its heroes, its people, its build times).
            var sandboxEconomy = new Dictionary<string, float>(economy);
            foreach (var pair in invasion.Keys)
            {
                if (!sandboxEconomy.ContainsKey(pair.Key)) sandboxEconomy[pair.Key] = pair.Value;
            }
            foreach (var pair in sandbox.Keys) sandboxEconomy[pair.Key] = pair.Value;
            // the tutorial's own tab: its keys (tutorial_*) are the tutorial's alone, read from the sandbox config
            if (System.IO.File.Exists(TutorialCsvPath))
                foreach (var pair in ReadEconomy(ReadCsv(TutorialCsvPath), TutorialCsvPath)) sandboxEconomy[pair.Key] = pair.Value;
            var sandboxUnits = sandbox.Units.Count > 0 ? ReadUnits(sandbox.LayOver(unitRows, sandbox.Units, SandboxCsvPath), SandboxCsvPath) : units;
            var sandboxBuildings = buildings;
            if (sandbox.BuildingRows > 0)
            {
                sandboxBuildings = ReadBuildings(sandbox.LayOverBuildings(buildingRows, SandboxCsvPath), SandboxCsvPath);
                AttachRecipes(sandboxBuildings, recipes);
            }
            // the boosters tab: its keys are the sandbox's (slots, recharge, the hints), its rows the boosters
            var boosterTab = ReadBoosters(BoostersCsvPath);
            foreach (var pair in boosterTab.Keys) sandboxEconomy[pair.Key] = pair.Value;
            var config = WriteConfig(ConfigAssetPath, sandboxUnits, sandboxBuildings, sandboxEconomy);
            config.EditorSetBotWaves(ReadBotWaves(BotWavesCsvPath));
            config.EditorSetM2Waves(ReadM2Waves(M2WavesCsvPath));
            config.EditorSetOrcWaves(ReadOrcWaves(OrcWavesCsvPath));
            config.EditorSetIslePortals(ReadIslePortalWaves(PortalWavesCsvPath), ReadIslePortalGuards(PortalGuardsCsvPath));
            config.EditorSetPiggyTasks(ReadPiggyTasks(PiggyTasksCsvPath, out var piggyNames));
            if (System.IO.File.Exists(MiniGameTdCsvPath)) config.EditorSetTd(ReadEconomy(ReadCsv(MiniGameTdCsvPath), MiniGameTdCsvPath));
            config.EditorSetDiplomacyRows(ReadDiplomacy(DiplomacyCsvPath, out var diplomacyNames));
            config.EditorSetStoreCapRows(ReadStoreCaps(StorageCsvPath));
            config.EditorSetNews(ReadNews(NewsCsvPath, out var newsTexts));
            var offers = ReadBundles(BundlesCsvPath);
            config.EditorSetOffers(offers.Bundles, offers.Levels);
            bundleNames = offers.Names;
            config.EditorSetBoosters(boosterTab.Boosters);
            foreach (var pair in boosterTab.Names) bundleNames[pair.Key] = pair.Value;
            foreach (var pair in piggyNames) bundleNames[pair.Key] = pair.Value;
            foreach (var pair in diplomacyNames) bundleNames[pair.Key] = pair.Value;
            foreach (var pair in newsTexts) bundleNames[pair.Key] = pair.Value;
            EditorUtility.SetDirty(config);

            // The run's config: the same tabs with the invasion tab's cells laid over them.
            var runUnits = ReadUnits(invasion.LayOver(unitRows, invasion.Units, InvasionCsvPath), InvasionCsvPath);
            var runBuildings = ReadBuildings(invasion.LayOverBuildings(buildingRows, InvasionCsvPath, wholeRow: true), InvasionCsvPath);
            AttachRecipes(runBuildings, recipes);
            var runEconomy = new Dictionary<string, float>(economy);
            foreach (var pair in invasion.Keys) runEconomy[pair.Key] = pair.Value;
            // keys only the sandbox's own tabs carry (decor, boosters, hints, tutorial) -- the run does not use them,
            // but without them every rebuild logged ~60 "economy tab has no key" errors (seen 2026-11-13)
            foreach (var pair in sandboxEconomy)
                if (!runEconomy.ContainsKey(pair.Key)) runEconomy[pair.Key] = pair.Value;
            WriteConfig(RunConfigAssetPath, runUnits, runBuildings, runEconomy);

            var localizationKeys = RebuildLocalization();
            AssetDatabase.SaveAssets();

            Debug.Log($"BalanceImporter: {units.Count} units, {buildings.Count} buildings, {economy.Count} economy keys " +
                      $"and {localizationKeys} localization keys -> {ConfigAssetPath}; the invasion tab's " +
                      $"{invasion.BuildingRows} buildings, {Math.Max(0, invasion.Units.Count - 1)} units " +
                      $"and {invasion.Keys.Count} keys -> {RunConfigAssetPath}; the sandbox tab's " +
                      $"{sandbox.BuildingRows} buildings and {sandbox.Keys.Count} keys over {ConfigAssetPath}");
            return config;
        }

        /// <summary>The «Наборы» tabs (the user, 2026-11-11): the sandbox offer shop's bundles and levels.</summary>
        public const string BundlesCsvPath = BalanceFolder + "/bundles.csv";

        /// <summary>Bundle names read with the bundles (`#bundle_&lt;id&gt;` -> language -> text), added to the localization asset.</summary>
        private static Dictionary<string, Dictionary<string, string>> bundleNames = new Dictionary<string, Dictionary<string, string>>();

        private class OfferTables
        {
            public readonly List<BalanceConfig.OfferBundle> Bundles = new List<BalanceConfig.OfferBundle>();
            public readonly List<BalanceConfig.OfferLevel> Levels = new List<BalanceConfig.OfferLevel>();
            public readonly Dictionary<string, Dictionary<string, string>> Names = new Dictionary<string, Dictionary<string, string>>();
        }

        /// <summary>
        /// bundles.csv: the «Наборы» table (header `bundle`: kind, weight, l1..l5 _amount1..3 + _price,
        /// res1..3, name_ru, name_en -- the user's layout 2026-11-11) and, after it, the «Наборы:
        /// уровни» table (header `level`: lab_from, citizens_from). A header row switches the table.
        /// </summary>
        private static OfferTables ReadBundles(string path)
        {
            var result = new OfferTables();
            if (!File.Exists(path)) return result;
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            int ToInt(string s) => int.TryParse(s, System.Globalization.NumberStyles.Integer, culture, out var v) ? v : 0;
            float ToFloat(string s) => float.TryParse(s.Replace(',', '.'), System.Globalization.NumberStyles.Float, culture, out var v) ? v : 0f;
            List<string> header = null;
            foreach (var row in ReadCsv(path))
            {
                if (row.Count == 0) continue;
                var first = row[0].Trim();
                if (first == "bundle" || first == "level")
                {
                    header = row.ConvertAll(h => h.Trim());
                    continue;
                }
                if (header == null || first.Length == 0 || first.Contains(" ")) continue;
                string Cell(string name)
                {
                    var c = header.IndexOf(name);
                    return c >= 0 && c < row.Count ? row[c].Trim() : string.Empty;
                }
                if (header[0] == "level")
                {
                    if (!int.TryParse(first, out var lv)) continue;
                    result.Levels.Add(new BalanceConfig.OfferLevel { level = lv, labFrom = ToInt(Cell("lab_from")), citizensFrom = ToInt(Cell("citizens_from")) });
                    continue;
                }
                // one row = one bundle on every level: l<N>_amount1..3 + l<N>_price per level, the
                // resources res1..3 shared; a level whose amounts are empty does not offer it. The
                // crystal kinds fill level 1 only and are the same on every level.
                var kind = Cell("kind").Length > 0 ? Cell("kind") : "normal";
                var weight = ToFloat(Cell("weight"));
                if (weight <= 0f) weight = 1f;
                var resources = new[] { Cell("res1"), Cell("res2"), Cell("res3") };
                var known = true;
                foreach (var res in resources)
                {
                    if (res.Length == 0 || res == "Crystals" || Enum.TryParse<ResourceType>(res, out _)) continue;
                    Debug.LogError($"BalanceImporter: {path}: bundle '{first}' has an unknown resource '{res}'.");
                    known = false;
                }
                if (!known) continue;
                var crystalKind = kind == "ad_crystals" || kind == "paid_crystals";
                for (var level = 1; level <= (crystalKind ? 1 : 5); level++)
                {
                    var bundle = new BalanceConfig.OfferBundle
                    {
                        id = crystalKind ? first : first + "_" + level,
                        nameKey = "#bundle_" + first,
                        kind = kind,
                        weight = weight,
                        levelFrom = crystalKind ? 1 : level,
                        levelTo = crystalKind ? 99 : level,
                    };
                    var price = Cell($"l{level}_price");
                    if (kind == "paid_crystals") bundle.priceUsd = ToFloat(price);
                    else bundle.priceCrystals = ToInt(price);
                    bundle.ads = ToFloat(Cell($"l{level}_ads"));
                    for (var g = 0; g < 3; g++)
                    {
                        var amount = ToInt(Cell($"l{level}_amount{g + 1}"));
                        if (resources[g].Length == 0 || amount <= 0) continue;
                        bundle.goods.Add(new BalanceConfig.OfferGood { resource = resources[g], amount = amount });
                    }
                    if (bundle.goods.Count > 0) result.Bundles.Add(bundle);
                }
                result.Names["#bundle_" + first] = LangCells(header, row, "name_");
            }
            return result;
        }

        /// <summary>«Песочница (Лавка): Бустеры» (the user, 2026-11-12).</summary>
        public const string BoostersCsvPath = BalanceFolder + "/boosters.csv";

        private class BoosterTab
        {
            public readonly List<BalanceConfig.BoosterDef> Boosters = new List<BalanceConfig.BoosterDef>();
            public readonly Dictionary<string, float> Keys = new Dictionary<string, float>();
            public readonly Dictionary<string, Dictionary<string, string>> Names = new Dictionary<string, Dictionary<string, string>>();
        }

        /// <summary>
        /// boosters.csv: the `booster` table (name_ru, name_en, desc_ru, desc_en, effect, duration_sec,
        /// price_crystals, ad) and, after it, a `key` table (key, value) like economy. A header row switches.
        /// </summary>
        private static BoosterTab ReadBoosters(string path)
        {
            var result = new BoosterTab();
            if (!File.Exists(path)) return result;
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            float ToFloat(string s) => float.TryParse(s.Replace(',', '.'), System.Globalization.NumberStyles.Float, culture, out var v) ? v : 0f;
            List<string> header = null;
            foreach (var row in ReadCsv(path))
            {
                if (row.Count == 0) continue;
                var first = row[0].Trim();
                if (first == "booster" || first == "key")
                {
                    header = row.ConvertAll(h => h.Trim());
                    continue;
                }
                if (header == null || first.Length == 0 || first.Contains(" ")) continue;
                string Cell(string name)
                {
                    var c = header.IndexOf(name);
                    return c >= 0 && c < row.Count ? row[c].Trim() : string.Empty;
                }
                if (header[0] == "key")
                {
                    var value = Cell("value");
                    if (value.Length > 0) result.Keys[first] = ToFloat(value);
                    continue;
                }
                result.Boosters.Add(new BalanceConfig.BoosterDef
                {
                    id = first,
                    nameKey = "#booster_" + first,
                    descKey = "#booster_desc_" + first,
                    effect = ToFloat(Cell("effect")),
                    durationSeconds = Mathf.Max(0f, ToFloat(Cell("duration_sec"))),
                    priceCrystals = Mathf.Max(0, Mathf.RoundToInt(ToFloat(Cell("price_crystals")))),
                    ad = Cell("ad") != "0",
                });
                result.Names["#booster_" + first] = LangCells(header, row, "name_");
                result.Names["#booster_desc_" + first] = LangCells(header, row, "desc_");
            }
            return result;
        }

        /// <summary>The botwaves tab: wave, unit (an OrcKind sheet id: bot_soldier, bot_archer), count, level, comment.</summary>
        private static List<BalanceConfig.BotWaveRow> ReadBotWaves(string path)
        {
            var result = new List<BalanceConfig.BotWaveRow>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            int wave = Col("wave"), unit = Col("unit"), count = Col("count"), level = Col("level");
            if (wave < 0 || unit < 0 || count < 0 || level < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the columns wave, unit, count, level.");
                return result;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c < row.Count ? row[c].Trim() : string.Empty;
                if (!int.TryParse(Cell(wave), System.Globalization.NumberStyles.Integer, culture, out var w) || string.IsNullOrEmpty(Cell(unit))) continue;
                int.TryParse(Cell(count), System.Globalization.NumberStyles.Integer, culture, out var n);
                int.TryParse(Cell(level), System.Globalization.NumberStyles.Integer, culture, out var l);
                result.Add(new BalanceConfig.BotWaveRow { wave = w, unit = Cell(unit), count = Mathf.Max(0, n), level = Mathf.Max(1, l) });
            }
            return result;
        }

        /// <summary>
        /// The piggytasks tab: id, kind, target, reward, difficulty, mode, name_ru, name_en, comment. Each name becomes
        /// `#piggy_task_&lt;id&gt;` in the localization asset (like the bundles' names).
        /// </summary>
        private static List<BalanceConfig.PiggyTask> ReadPiggyTasks(string path, out Dictionary<string, Dictionary<string, string>> names)
        {
            var result = new List<BalanceConfig.PiggyTask>();
            names = new Dictionary<string, Dictionary<string, string>>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            int id = Col("id"), kind = Col("kind"), target = Col("target"), reward = Col("reward");
            if (id < 0 || kind < 0 || target < 0 || reward < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the columns id, kind, target, reward.");
                return result;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim() : string.Empty;
                var key = Cell(id);
                if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(Cell(kind))) continue;
                int.TryParse(Cell(target), System.Globalization.NumberStyles.Integer, culture, out var n);
                int.TryParse(Cell(reward), System.Globalization.NumberStyles.Integer, culture, out var r);
                var mode = Cell(Col("mode"));
                result.Add(new BalanceConfig.PiggyTask
                {
                    id = key, kind = Cell(kind), target = Mathf.Max(1, n), reward = Mathf.Max(0, r),
                    difficulty = Cell(Col("difficulty")), mode = string.IsNullOrEmpty(mode) ? "any" : mode,
                });
                names["#piggy_task_" + key] = LangCells(header, row, "name_");
            }
            return result;
        }

        /// <summary>
        /// Every `&lt;prefix&gt;&lt;lang&gt;` column of a row as language -> text (name_ru, name_en, name_de ...): a new
        /// language is a new column on the tab, no code (translations 2026-12-13).
        /// </summary>
        private static Dictionary<string, string> LangCells(List<string> header, List<string> row, string prefix)
        {
            var result = new Dictionary<string, string>();
            for (var c = 0; c < header.Count; c++)
            {
                var h = header[c].Trim();
                if (!h.StartsWith(prefix) || h.Length <= prefix.Length) continue;
                result[h.Substring(prefix.Length)] = c < row.Count ? row[c].Trim().Replace("\\n", "\n") : string.Empty;
            }
            return result;
        }

        /// <summary>
        /// The news tab: number, icons, reward, comment, then title_&lt;lang&gt; / text_&lt;lang&gt; for every language (the
        /// user, 2026-11-17: the texts last, more languages added to the right). The words become
        /// `#news_&lt;number&gt;_title` / `_text` in the localization asset; `\n` in a cell is a new line, Unity's rich-text
        /// tags (b, i, color, size) pass through. icons: building ids (or res:&lt;Name&gt;) -> pictures from UI/Icons.
        /// reward: `crystal:5; booster:architect:1`. Sorted newest (biggest number) first.
        /// </summary>
        private static List<BalanceConfig.NewsItem> ReadNews(string path, out Dictionary<string, Dictionary<string, string>> texts)
        {
            var result = new List<BalanceConfig.NewsItem>();
            texts = new Dictionary<string, Dictionary<string, string>>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            int number = Col("number"), icons = Col("icons"), reward = Col("reward");
            if (number < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the column number.");
                return result;
            }
            var seen = new HashSet<int>();
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim() : string.Empty;
                if (!int.TryParse(Cell(number), out var n)) continue;
                if (!seen.Add(n))
                {
                    Debug.LogError($"BalanceImporter: {path} has news number {n} twice; the second is skipped.");
                    continue;
                }
                var item = new BalanceConfig.NewsItem { number = n };
                foreach (var token in Cell(icons).Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var file = token.StartsWith("res:") ? "Res_" + token.Substring(4) : token;
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/{file}.png");
                    if (sprite != null) item.icons.Add(sprite);
                    else Debug.LogError($"BalanceImporter: news {n}: no picture {UiTextureImport.IconsFolder}/{file}.png for '{token}'.");
                }
                foreach (var token in Cell(reward).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = token.Trim().Split(':');
                    var kind = parts[0].Trim().ToLowerInvariant();
                    var id = kind == "booster" && parts.Length > 1 ? parts[1].Trim() : string.Empty;
                    int.TryParse(parts[parts.Length - 1].Trim(), out var amount);
                    if ((kind != "crystal" && kind != "booster") || amount <= 0 || (kind == "booster" && parts.Length < 3))
                    {
                        Debug.LogError($"BalanceImporter: news {n}: reward '{token}' is not crystal:N or booster:id:N.");
                        continue;
                    }
                    item.rewards.Add(new BalanceConfig.NewsReward { kind = kind, id = id, amount = amount });
                }
                var title = new Dictionary<string, string>();
                var text = new Dictionary<string, string>();
                for (var c = 0; c < header.Count; c++)
                {
                    var h = header[c].Trim();
                    if (h.StartsWith("title_")) title[h.Substring(6)] = Cell(c).Replace("\\n", "\n");
                    else if (h.StartsWith("text_")) text[h.Substring(5)] = Cell(c).Replace("\\n", "\n");
                }
                texts[$"#news_{n}_title"] = title;
                texts[$"#news_{n}_text"] = text;
                result.Add(item);
            }
            result.Sort((a, b) => b.number.CompareTo(a.number));
            return result;
        }

        /// <summary>
        /// The diplomacy tab: kind, id, resource, amount, get, get_amount, min_hall, weight, rare, text_ru, text_en, comment.
        /// A help row's words become `#diplomacy_ask_&lt;id&gt;` in the localization asset (like the piggy tasks' names).
        /// </summary>
        private static List<BalanceConfig.DiplomacyRow> ReadDiplomacy(string path, out Dictionary<string, Dictionary<string, string>> names)
        {
            var result = new List<BalanceConfig.DiplomacyRow>();
            names = new Dictionary<string, Dictionary<string, string>>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            int kind = Col("kind"), id = Col("id"), resource = Col("resource"), amount = Col("amount");
            if (kind < 0 || id < 0 || resource < 0 || amount < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the columns kind, id, resource, amount.");
                return result;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim() : string.Empty;
                var k = Cell(kind);
                var key = Cell(id);
                if (string.IsNullOrEmpty(k) || string.IsNullOrEmpty(key)) continue;
                int.TryParse(Cell(amount), System.Globalization.NumberStyles.Integer, culture, out var n);
                int.TryParse(Cell(Col("get_amount")), System.Globalization.NumberStyles.Integer, culture, out var gn);
                var hall = int.TryParse(Cell(Col("min_hall")), System.Globalization.NumberStyles.Integer, culture, out var h) ? h : 1;
                var weight = float.TryParse(Cell(Col("weight")).Replace(',', '.'), System.Globalization.NumberStyles.Float, culture, out var w) ? w : 1f;
                var rare = Cell(Col("rare")).ToLowerInvariant();
                result.Add(new BalanceConfig.DiplomacyRow
                {
                    kind = k, id = key, resource = Cell(resource), amount = Mathf.Max(0, n), get = Cell(Col("get")), getAmount = Mathf.Max(0, gn),
                    minHall = Mathf.Max(1, hall), weight = Mathf.Max(0f, weight), rare = rare == "1" || rare == "да" || rare == "true",
                });
                if (k == "help")
                    names["#diplomacy_ask_" + key] = LangCells(header, row, "text_");
            }
            return result;
        }

        /// <summary>
        /// The storage tab: building, resources (game names, space separated), cap_1..cap_5, comment. An empty
        /// cap repeats the level below.
        /// </summary>
        private static List<BalanceConfig.StoreCapRow> ReadStoreCaps(string path)
        {
            var result = new List<BalanceConfig.StoreCapRow>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            int building = Col("building"), resources = Col("resources");
            if (building < 0 || resources < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the columns building, resources, cap_1..cap_5.");
                return result;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim() : string.Empty;
                var id = Cell(building);
                if (string.IsNullOrEmpty(id)) continue;
                var entry = new BalanceConfig.StoreCapRow { building = id };
                foreach (var name in Cell(resources).Split(new[] { ' ', ';', ',' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    if (System.Enum.TryParse<ResourceType>(name, true, out var type)) entry.resources.Add(type);
                    else Debug.LogError($"BalanceImporter: {path} row {i + 1}: no resource called '{name}'.");
                }
                var last = 0;
                for (var level = 1; level <= 5; level++)
                {
                    if (int.TryParse(Cell(Col("cap_" + level)), System.Globalization.NumberStyles.Integer, culture, out var n)) last = Mathf.Max(0, n);
                    entry.caps[level - 1] = last;
                }
                result.Add(entry);
            }
            return result;
        }

        /// <summary>The m2waves tab: part, wave, then raiders/brutes/throwers/rams/towers each per road (_w, _n, _e), level, pause_sec, comment.</summary>
        private static List<BalanceConfig.M2WaveRow> ReadM2Waves(string path)
        {
            var result = new List<BalanceConfig.M2WaveRow>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            int part = Col("part"), wave = Col("wave");
            if (part < 0 || wave < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the columns part, wave.");
                return result;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim().Replace(',', '.') : string.Empty;
                int Int(string name) => int.TryParse(Cell(Col(name)), System.Globalization.NumberStyles.Integer, culture, out var v) ? Mathf.Max(0, v) : 0;
                if (!int.TryParse(Cell(part), System.Globalization.NumberStyles.Integer, culture, out var p)) continue;
                if (!int.TryParse(Cell(wave), System.Globalization.NumberStyles.Integer, culture, out var w)) continue;
                float.TryParse(Cell(Col("pause_sec")), System.Globalization.NumberStyles.Float, culture, out var pause);
                int[] Roads(string kind) => new[] { Int(kind + "_w"), Int(kind + "_n"), Int(kind + "_e") };
                result.Add(new BalanceConfig.M2WaveRow
                {
                    part = p, wave = w, raiders = Roads("raiders"), brutes = Roads("brutes"), throwers = Roads("throwers"),
                    rams = Roads("rams"), towers = Roads("towers"), level = Mathf.Max(1, Int("level")), pause = Mathf.Max(0f, pause)
                });
            }
            return result;
        }

        /// <summary>A small table keyed on its first column `key`: each row's cells by header name (blank -> 0), rows whose key is not a number skipped.</summary>
        private static List<System.Func<string, int>> ReadIntTable(string path, string key, out List<float> delays)
        {
            var result = new List<System.Func<string, int>>();
            delays = new List<float>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            if (Col(key) < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the column {key}.");
                return result;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim().Replace(',', '.') : string.Empty;
                if (!int.TryParse(Cell(Col(key)), System.Globalization.NumberStyles.Integer, culture, out _)) continue;
                float.TryParse(Cell(Col("delay_sec")), System.Globalization.NumberStyles.Float, culture, out var delay);
                delays.Add(Mathf.Max(0f, delay));
                result.Add(name => int.TryParse(Cell(Col(name)), System.Globalization.NumberStyles.Integer, culture, out var v) ? Mathf.Max(0, v) : 0);
            }
            return result;
        }

        /// <summary>The portalwaves tab: wave, delay_sec, raiders, throwers, brutes, chiefs, level, comment.</summary>
        private static List<BalanceConfig.IslePortalWaveRow> ReadIslePortalWaves(string path)
        {
            var result = new List<BalanceConfig.IslePortalWaveRow>();
            var rows = ReadIntTable(path, "wave", out var delays);
            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                result.Add(new BalanceConfig.IslePortalWaveRow
                {
                    wave = r("wave"), delay = delays[i], raiders = r("raiders"), throwers = r("throwers"), brutes = r("brutes"),
                    chiefs = r("chiefs"), level = Mathf.Max(1, r("level"))
                });
            }
            result.Sort((a, b) => a.wave.CompareTo(b.wave));
            return result;
        }

        /// <summary>The portalguards tab: guard, towers, tower_level, raiders, throwers, brutes, chiefs, level, comment.</summary>
        private static List<BalanceConfig.IslePortalGuardRow> ReadIslePortalGuards(string path)
        {
            var result = new List<BalanceConfig.IslePortalGuardRow>();
            foreach (var r in ReadIntTable(path, "guard", out _))
                result.Add(new BalanceConfig.IslePortalGuardRow
                {
                    guard = r("guard"), towers = r("towers"), towerLevel = Mathf.Clamp(r("tower_level"), 1, 3), raiders = r("raiders"),
                    throwers = r("throwers"), brutes = r("brutes"), chiefs = r("chiefs"), level = Mathf.Max(1, r("level"))
                });
            result.Sort((a, b) => a.guard.CompareTo(b.guard));
            return result;
        }

        /// <summary>The orcwaves tab: wave, delay_sec, raiders, throwers, brutes, chiefs, rams, towers, level, res1..5/amount1..5, comment.</summary>
        private static List<BalanceConfig.OrcWaveRow> ReadOrcWaves(string path)
        {
            var result = new List<BalanceConfig.OrcWaveRow>();
            if (!File.Exists(path)) return result;
            var rows = ReadCsv(path);
            if (rows.Count == 0) return result;
            var header = rows[0];
            int Col(string name) => header.FindIndex(h => h.Trim() == name);
            var wave = Col("wave");
            if (wave < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs the column wave.");
                return result;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(int c) => c >= 0 && c < row.Count ? row[c].Trim().Replace(',', '.') : string.Empty;
                int Int(string name) => int.TryParse(Cell(Col(name)), System.Globalization.NumberStyles.Integer, culture, out var v) ? Mathf.Max(0, v) : 0;
                if (!int.TryParse(Cell(wave), System.Globalization.NumberStyles.Integer, culture, out var w)) continue;
                float.TryParse(Cell(Col("delay_sec")), System.Globalization.NumberStyles.Float, culture, out var delay);
                var entry = new BalanceConfig.OrcWaveRow
                {
                    wave = w, delay = Mathf.Max(0f, delay), raiders = Int("raiders"), throwers = Int("throwers"), brutes = Int("brutes"),
                    chiefs = Int("chiefs"), rams = Int("rams"), towers = Int("towers"), level = Mathf.Max(1, Int("level"))
                };
                for (var k = 1; k <= 5; k++)
                {
                    var name = Cell(Col("res" + k));
                    var amount = Int("amount" + k);
                    if (string.IsNullOrEmpty(name) || amount <= 0) continue;
                    if (!System.Enum.TryParse<CityBuilder.Resources.ResourceType>(name, true, out var type) || type == CityBuilder.Resources.ResourceType.Population)
                    {
                        Debug.LogError($"BalanceImporter: {path} wave {w}: unknown tribute resource {name}.");
                        continue;
                    }
                    entry.tribute.Add(new CityBuilder.Resources.ResourceAmount { type = type, amount = amount });
                }
                result.Add(entry);
            }
            result.Sort((a, b) => a.wave.CompareTo(b.wave));
            return result;
        }

        private static BalanceConfig WriteConfig(string assetPath, List<UnitBalance> units, List<BuildingBalance> buildings, Dictionary<string, float> economy)
        {
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfig>(assetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<BalanceConfig>();
                Directory.CreateDirectory(Path.GetDirectoryName(assetPath) ?? string.Empty);
                AssetDatabase.CreateAsset(config, assetPath);
            }

            config.OverwriteFrom(units, buildings, economy);
            EditorUtility.SetDirty(config);
            return config;
        }

        /// <summary>
        /// The sheet's invasion tab (the user, 2026-10-23: the whole mode on a sheet of its own) and,
        /// in the same shape, its sandbox tab (2026-10-25; laid over without wholeRow: a column the
        /// sandbox table lacks keeps the buildings tab's cell). Three tables one under another, each opened by a header row whose first cell names it:
        /// `building` (columns of the buildings tab, plus max_count), `unit` (columns of the units
        /// tab) and `key` (key, value, comment -- like economy). A building's or a unit's row
        /// REPLACES, for a run, the cells of the columns its table has -- an empty cell is an empty
        /// cell, as in the buildings tab (a higher level repeats the one below, a price is nothing);
        /// a column the units table does not have keeps the sandbox's value; a BUILDING of the run is
        /// the buildings table's row and nothing else (the user, 2026-10-24: the two modes must not
        /// touch -- a column the table lacks is empty for it). A price the table sets is the
        /// whole price: the run's upgrade into level 2 is up2_wood/up2_stone/up2_gold as written,
        /// not those plus the sandbox's iron. A key replaces the economy tab's, or adds a run-only one.
        /// </summary>
        private class OverlayTab
        {
            /// <summary>
            /// The building tables, each header first, as the tabs have them: since 2026-11-12 the sandbox's
            /// buildings are split over several tabs by kind (the user: «Песочница: Здания (Город)»,
            /// «(Оборона)», «(Декор)»...), each with only the columns it needs -- each is laid over on its
            /// own, so a column one tab lacks keeps the buildings tab's value for its rows.
            /// </summary>
            public readonly List<List<List<string>>> BuildingTables = new List<List<List<string>>>();

            public int BuildingRows
            {
                get
                {
                    var n = 0;
                    foreach (var t in BuildingTables) n += Math.Max(0, t.Count - 1);
                    return n;
                }
            }

            /// <summary>The buildings tab's rows with every building table laid over in turn.</summary>
            public List<List<string>> LayOverBuildings(List<List<string>> rows, string path, bool wholeRow = false)
            {
                foreach (var t in BuildingTables) rows = LayOver(rows, t, path, wholeRow);
                return rows;
            }

            /// <summary>Each table header first, as the tab has it; empty when the tab has no such table.</summary>
            public readonly List<List<string>> Units = new List<List<string>>();
            public readonly Dictionary<string, float> Keys = new Dictionary<string, float>();

            /// <summary>The price columns' prefixes: one in a table makes the table the whole price for it.</summary>
            private static readonly string[] Prices = { "cost_", "up2_", "up3_", "up4_", "up5_", "recruit_" };

            public static OverlayTab Read(string path, string withoutIt)
            {
                var tab = new OverlayTab();
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"BalanceImporter: no {path} -- {withoutIt}.");
                    return tab;
                }

                List<List<string>> table = null;
                List<List<string>> keys = null;
                foreach (var row in ReadCsv(path))
                {
                    var first = row.Count > 0 ? row[0].Trim().TrimStart('\uFEFF') : string.Empty;
                    switch (first)
                    {
                        case "building": table = new List<List<string>> { Trimmed(row) }; tab.BuildingTables.Add(table); continue;
                        case "unit": table = tab.Units; table.Clear(); table.Add(Trimmed(row)); continue;
                        case "key": keys = new List<List<string>> { Trimmed(row) }; table = keys; continue;
                    }
                    if (table == null || first.Length == 0 || IsNoteRow(row)) continue;
                    table.Add(row);
                }
                if (keys != null)
                {
                    foreach (var pair in ReadEconomy(keys, path)) tab.Keys[pair.Key] = pair.Value;
                }
                return tab;
            }

            private static List<string> Trimmed(List<string> row)
            {
                var copy = new List<string>(row.Count);
                foreach (var cell in row) copy.Add(cell.Trim().TrimStart('\uFEFF'));
                return copy;
            }

            /// <summary>The sandbox's tab (header first) with this table's rows laid over the rows of the same id.</summary>
            /// <param name="wholeRow">True for the buildings: a column the table lacks is emptied, never the sandbox's.</param>
            public List<List<string>> LayOver(List<List<string>> sandbox, List<List<string>> table, string path, bool wholeRow = false)
            {
                if (sandbox.Count == 0 || table.Count == 0) return sandbox;

                var header = Trimmed(sandbox[0]);
                var tableHeader = table[0];
                var into = new int[tableHeader.Count];
                for (var c = 0; c < tableHeader.Count; c++)
                {
                    var name = tableHeader[c];
                    into[c] = -1;
                    if (c == 0 || name.Length == 0 || name == "comment") continue;
                    var index = header.IndexOf(name);
                    if (index < 0)
                    {
                        header.Add(name);
                        index = header.Count - 1;
                    }
                    into[c] = index;
                }

                var priced = new List<string>();
                foreach (var prefix in Prices)
                {
                    foreach (var name in tableHeader)
                    {
                        if (!name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                        priced.Add(prefix);
                        break;
                    }
                }

                var rows = new List<List<string>> { header };
                for (var i = 1; i < sandbox.Count; i++)
                {
                    var copy = new List<string>(sandbox[i]);
                    while (copy.Count < header.Count) copy.Add(string.Empty);
                    rows.Add(copy);
                }

                var idColumn = header.IndexOf("id");
                for (var r = 1; r < table.Count; r++)
                {
                    var row = table[r];
                    var id = row[0].Trim();
                    List<string> target = null;
                    for (var i = 1; i < rows.Count && idColumn >= 0; i++)
                    {
                        if (rows[i][idColumn].Trim() == id) target = rows[i];
                    }
                    if (target == null)
                    {
                        // a row of the run's own (the New Year map's orcs, 2026-10-25): the sandbox never meets it
                        target = new List<string>();
                        while (target.Count < header.Count) target.Add(string.Empty);
                        if (idColumn >= 0) target[idColumn] = id;
                        rows.Add(target);
                    }

                    for (var c = 0; c < header.Count; c++)
                    {
                        foreach (var prefix in priced)
                        {
                            if (header[c].StartsWith(prefix, StringComparison.Ordinal) && tableHeader.IndexOf(header[c]) < 0) target[c] = string.Empty;
                        }
                    }
                    if (wholeRow)
                    {
                        for (var c = 0; c < header.Count; c++)
                        {
                            if (c != idColumn && tableHeader.IndexOf(header[c]) < 0) target[c] = string.Empty;
                        }
                    }
                    for (var c = 0; c < into.Length; c++)
                    {
                        if (into[c] >= 0) target[into[c]] = c < row.Count ? row[c] : string.Empty;
                    }
                }
                return rows;
            }
        }

        /// <summary>
        /// Downloads the sheet's tabs, published as CSV, into the committed files, then rebuilds the
        /// asset. The sheet is many small tabs named for what they hold (the user, 2026-11-11), the
        /// files stay nine: Balance/sheet_tabs.csv says which tabs make up which file, in order, and
        /// a file is written only when every one of its tabs came down.
        /// </summary>
        [MenuItem("CityBuilder/Balance/Pull From Google Sheets")]
        public static void PullFromGoogleSheets() => Pull(quiet: false);

        /// <summary>The pull; `quiet` (the auto-run on opening the project, AutoSetupOnOpen) logs instead of dialogs.
        /// True if anything came down.</summary>
        public static bool Pull(bool quiet)
        {
            var settings = LoadOrCreateSettings();
            if (string.IsNullOrWhiteSpace(settings.publishedUrl))
            {
                if (quiet)
                {
                    Debug.LogWarning("BalanceImporter: no published sheet URL in BalanceSheetSettings -- pull skipped.");
                    return false;
                }
                Selection.activeObject = settings;
                EditorUtility.DisplayDialog("Баланс",
                    "Ссылка на опубликованную таблицу не задана.\n\n" +
                    "В Google Sheets: Файл → Поделиться → Опубликовать в интернете → весь документ → CSV.\n" +
                    "Ссылку (до /pub включительно) вставь в BalanceSheetSettings (открыт в инспекторе).", "OK");
                return false;
            }

            var downloaded = DownloadAll(settings.publishedUrl.Trim(), ReadSheetTabs());

            AssetDatabase.Refresh();
            if (downloaded == 0)
            {
                if (quiet) Debug.LogWarning("BalanceImporter: nothing came down from the sheet -- the CSVs are left as they were.");
                else EditorUtility.DisplayDialog("Баланс", "Ничего не скачалось — см. ошибки в консоли. CSV в проекте не тронуты.", "OK");
                return false;
            }

            RebuildConfig();
            if (quiet) Debug.Log($"BalanceImporter: pulled {downloaded} files from the sheet, config rebuilt.");
            else EditorUtility.DisplayDialog("Баланс", $"Обновлено файлов: {downloaded}. Конфиг пересобран.", "OK");
            return true;
        }

        private const int DownloadTimeoutSeconds = 30;

        /// <summary>sheet_tabs.csv: each target file (without .csv) with the gids of its tabs, in the listed order.</summary>
        private static List<(string target, List<string> gids)> ReadSheetTabs()
        {
            var targets = new List<(string target, List<string> gids)>();
            var lines = File.ReadAllLines(SheetTabsPath);
            for (var i = 1; i < lines.Length; i++)
            {
                var cells = lines[i].Split(',');
                if (cells.Length < 2 || cells[0].Trim().Length == 0) continue;
                var target = cells[0].Trim();
                var at = targets.FindIndex(t => t.target == target);
                if (at < 0)
                {
                    targets.Add((target, new List<string>()));
                    at = targets.Count - 1;
                }
                targets[at].gids.Add(cells[1].Trim());
            }
            return targets;
        }

        private static int DownloadAll(string publishedUrl, List<(string target, List<string> gids)> targets)
        {
            var requests = new Dictionary<string, UnityEngine.Networking.UnityWebRequest>();
            foreach (var (_, gids) in targets)
            {
                foreach (var gid in gids)
                {
                    var request = UnityEngine.Networking.UnityWebRequest.Get($"{publishedUrl}?gid={gid}&single=true&output=csv");
                    request.timeout = DownloadTimeoutSeconds;
                    request.SendWebRequest();
                    requests[gid] = request;
                }
            }

            var written = 0;
            try
            {
                while (true)
                {
                    var done = 0;
                    foreach (var r in requests.Values) done += r.isDone ? 1 : 0;
                    if (done == requests.Count) break;
                    if (EditorUtility.DisplayCancelableProgressBar("Баланс", $"Скачиваю листы таблицы: {done} из {requests.Count}", requests.Count > 0 ? done / (float)requests.Count : 1f))
                    {
                        Debug.LogWarning("BalanceImporter: pull cancelled -- CSVs not yet downloaded are left as they were.");
                        foreach (var r in requests.Values) if (!r.isDone) r.Abort();
                        break;
                    }
                    System.Threading.Thread.Sleep(50);
                }

                foreach (var (target, gids) in targets)
                {
                    var parts = new List<string>();
                    foreach (var gid in gids)
                    {
                        var csv = DownloadedCsv(requests[gid], gid);
                        if (csv != null) parts.Add(csv);
                    }
                    // half a file would silently lose the keys of the tab that failed
                    if (parts.Count < gids.Count)
                    {
                        Debug.LogError($"BalanceImporter: {target}.csv left as it was -- not all of its sheet tabs came down.");
                        continue;
                    }
                    File.WriteAllText($"{BalanceFolder}/{target}.csv", MergeTabs(parts), new UTF8Encoding(false));
                    written++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                foreach (var r in requests.Values) r.Dispose();
            }
            return written;
        }

        /// <summary>The tab's CSV, or null (logged) when it did not download or is not CSV.</summary>
        private static string DownloadedCsv(UnityEngine.Networking.UnityWebRequest request, string gid)
        {
            if (!request.isDone || request.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.LogError($"BalanceImporter: could not download sheet tab {gid} -- {request.error}");
                return null;
            }
            var csv = request.downloadHandler.text;
            if (string.IsNullOrWhiteSpace(csv) || csv.TrimStart().StartsWith("<", StringComparison.Ordinal))
            {
                // A published CSV link returns CSV; HTML means the publication was revoked or the tab is gone.
                Debug.LogError($"BalanceImporter: sheet tab {gid} returned HTML rather than CSV. Check that the whole document is published and the tab exists.");
                return null;
            }
            return csv;
        }

        /// <summary>
        /// One file out of a target's tabs. Tabs with the first tab's header (economy, localization)
        /// follow on with theirs dropped; a tab with a header of its own (the building / unit / key
        /// tables of invasion and sandbox) keeps it after a blank line, as one stacked tab had them.
        /// </summary>
        private static string MergeTabs(List<string> tabs)
        {
            if (tabs.Count == 1) return tabs[0];
            var merged = new StringBuilder(tabs[0].TrimEnd('\r', '\n'));
            var header = FirstCell(tabs[0]);
            for (var i = 1; i < tabs.Count; i++)
            {
                var tab = tabs[i].TrimEnd('\r', '\n');
                // a building/unit table keeps its header even when the first tab opens with the same
                // name: the sandbox's buildings are several tabs with columns of their own (2026-11-12)
                if (FirstCell(tab) == header && header != "building" && header != "unit")
                {
                    var lineEnd = tab.IndexOf('\n');
                    if (lineEnd < 0) continue;
                    tab = tab.Substring(lineEnd + 1);
                }
                else
                {
                    merged.Append("\r\n");
                }
                merged.Append("\r\n").Append(tab);
            }
            return merged.ToString();
        }

        private static string FirstCell(string csv)
        {
            var end = csv.IndexOfAny(new[] { ',', '\r', '\n' });
            return (end < 0 ? csv : csv.Substring(0, end)).Trim().TrimStart('\uFEFF');
        }

        private static BalanceSheetSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<BalanceSheetSettings>(SettingsAssetPath);
            if (settings != null) return settings;

            settings = ScriptableObject.CreateInstance<BalanceSheetSettings>();
            Directory.CreateDirectory(BalanceFolder);
            AssetDatabase.CreateAsset(settings, SettingsAssetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static List<UnitBalance> ReadUnits(List<List<string>> rows, string path)
        {
            var units = new List<UnitBalance>();
            if (rows.Count == 0) return units;

            var header = rows[0];
            for (var i = 0; i < header.Count; i++)
            {
                header[i] = header[i].Trim();
            }
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0])) continue;
                if (IsNoteRow(row)) continue;

                units.Add(new UnitBalance
                {
                    id = Text(header, row, "id"),
                    displayName = Text(header, row, "display_name"),
                    attackRangeUnits = Number(header, row, "attack_range_units", path),
                    attackRangeStructures = Number(header, row, "attack_range_structures", path),
                    engageRadius = Number(header, row, "engage_radius", path),
                    levels = ReadUnitLevels(header, row, path),
                    startsUnlocked = Flag(header, row, "starts_unlocked", true, path),
                    barracksLevel = Mathf.Max(1, (int)OptionalNumber(header, row, "barracks_level", 1f, path)),
                    hiredAt = Text(header, row, "hired_at").Length > 0 ? Text(header, row, "hired_at") : "Barracks",
                    armySlots = Mathf.Max(1, (int)OptionalNumber(header, row, "army_slots", 1f, path)),
                    capPerLevel = (int)OptionalNumber(header, row, "cap_per_level", 0f, path),
                    armoured = Flag(header, row, "armoured", false, path),
                    cavalry = Flag(header, row, "cavalry", false, path),
                    vsArmoured = OptionalNumber(header, row, "vs_armoured", 1f, path),
                    vsCavalry = OptionalNumber(header, row, "vs_cavalry", 1f, path),
                    chargeMultiplier = OptionalNumber(header, row, "charge_mult", 1f, path),
                    chargeRun = OptionalNumber(header, row, "charge_run", 0f, path),
                    healer = Flag(header, row, "healer", false, path),
                    crew = Mathf.Max(1, (int)OptionalNumber(header, row, "crew", 1f, path)),
                    vsBuildings = OptionalNumber(header, row, "vs_buildings", 1f, path),
                    gatesOnly = Flag(header, row, "gates_only", false, path),
                    splash = OptionalNumber(header, row, "splash", 0f, path),
                    minRange = OptionalNumber(header, row, "min_range", 0f, path),
                    rangedTaken = OptionalNumber(header, row, "ranged_taken", 1f, path),
                    carrier = Flag(header, row, "carrier", false, path),
                    capacity = (int)OptionalNumber(header, row, "capacity", 0f, path),
                    capacityUp = new[]
                    {
                        (int)OptionalNumber(header, row, "capacity_2", 0f, path), (int)OptionalNumber(header, row, "capacity_3", 0f, path),
                        (int)OptionalNumber(header, row, "capacity_4", 0f, path), (int)OptionalNumber(header, row, "capacity_5", 0f, path),
                    },
                    shipyardLevel = Mathf.Max(1, (int)OptionalNumber(header, row, "shipyard_level", 1f, path)),
                    maxCount = (int)OptionalNumber(header, row, "max_count", 0f, path),
                    recruitIronBars = CostAmount(header, row, "recruit_ironbar", path),
                    recruitCopperBars = CostAmount(header, row, "recruit_copperbar", path),
                    recruitWood = (int)OptionalNumber(header, row, "recruit_wood", 0f, path),
                    unlockResearch = ReadResearchStep(header, row, "research_coins", "research_sec", path),
                    levelResearch = ReadLevelResearch(header, row, UnitBalance.MaxLevel, path),
                });
            }
            return units;
        }

        /// <summary>
        /// A unit's three levels, on exactly the same inheritance rule as a building's (see
        /// ReadLevels): the plain column is level 1, `_2`/`_3` are the Laboratory's upgrades, and a
        /// blank higher-level cell means that level leaves the stat alone.
        /// </summary>
        private static List<UnitLevelStats> ReadUnitLevels(List<string> header, List<string> row, string path)
        {
            var levels = new List<UnitLevelStats>(UnitBalance.MaxLevel);

            for (var level = 1; level <= UnitBalance.MaxLevel; level++)
            {
                var previous = levels.Count > 0 ? levels[levels.Count - 1] : null;
                levels.Add(new UnitLevelStats
                {
                    maxHealth = LevelNumber(header, row, "max_health", level, previous?.maxHealth, path),
                    attackDamage = LevelNumber(header, row, "attack_damage", level, previous?.attackDamage, path),
                    attackIntervalSeconds = LevelFloat(header, row, "attack_interval_sec", level, previous?.attackIntervalSeconds, path),
                    walkSpeed = LevelFloat(header, row, "walk_speed", level, previous?.walkSpeed, path),
                    recruitCoins = LevelNumber(header, row, "recruit_coins", level, previous?.recruitCoins, path),
                    upkeepCoinsPerDay = LevelNumber(header, row, "upkeep_coins_per_day", level, previous?.upkeepCoinsPerDay, path),
                });
            }

            return levels;
        }

        /// <summary>
        /// The research that reaches levels 2 up to maxLevel, from research_coins_2/research_sec_2 onwards.
        /// A row that names neither is a thing whose levels are not gated at all -- which is exactly
        /// how the Laboratory escapes its own gate, by leaving those cells at zero.
        /// </summary>
        private static List<ResearchStep> ReadLevelResearch(List<string> header, List<string> row, int maxLevel, string path)
        {
            var steps = new List<ResearchStep>(maxLevel - 1);
            for (var level = 2; level <= maxLevel; level++)
            {
                steps.Add(ReadResearchStep(header, row, $"research_coins_{level}", $"research_sec_{level}", path));
            }
            return steps;
        }

        /// <summary>One coins/seconds pair. Absent columns are not an error: a sheet that predates research simply gates nothing.</summary>
        private static ResearchStep ReadResearchStep(List<string> header, List<string> row, string coinsColumn, string secondsColumn, string path)
        {
            return new ResearchStep
            {
                coins = CostAmount(header, row, coinsColumn, path),
                seconds = OptionalNumber(header, row, secondsColumn, path),
            };
        }

        /// <summary>
        /// A 1/0 (or true/false) cell. A MISSING column keeps the fallback rather than reading as
        /// false -- an un-migrated sheet must not lock every building in the game behind research
        /// nobody can reach.
        /// </summary>
        private static bool Flag(List<string> header, List<string> row, string column, bool fallback, string path)
        {
            if (header.IndexOf(column) < 0) return fallback;

            var raw = Text(header, row, column);
            if (raw.Length == 0) return fallback;
            if (bool.TryParse(raw, out var parsed)) return parsed;
            if (TryParseNumber(raw, out var value)) return value > 0.5f;

            Debug.LogError($"BalanceImporter: {path} column '{column}' has '{raw}', which is neither 1/0 nor true/false. Using {fallback}.");
            return fallback;
        }

        /// <summary>
        /// The buildings tab: one row per building, numbers only. Costs are spread across one column
        /// per resource (cost_wood, up2_stone, ...) rather than packed into a single cell, so the
        /// sheet can total and compare them -- "what does the defence line cost in stone" is a column
        /// sum, and the upgrade columns are formulas over the base cost.
        /// </summary>
        private static List<BuildingBalance> ReadBuildings(List<List<string>> rows, string path)
        {
            var buildings = new List<BuildingBalance>();
            if (rows.Count == 0) return buildings;

            var header = rows[0];
            for (var i = 0; i < header.Count; i++)
            {
                header[i] = header[i].Trim();
            }

            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0])) continue;
                if (IsNoteRow(row)) continue;

                buildings.Add(new BuildingBalance
                {
                    id = Text(header, row, "id"),
                    displayName = Text(header, row, "display_name"),
                    category = ParseEnum(header, row, "category", BuildingCategory.Production, path),
                    cost = ReadCost(header, row, "cost_", path),
                    productionIntervalSeconds = Number(header, row, "production_interval_sec", path),
                    fogRevealRadius = (int)Number(header, row, "fog_reveal_radius", path),
                    citizensOnBuild = (int)OptionalNumber(header, row, "citizens_on_build", 0f, path),
                    storageGroup = ParseEnum(header, row, "storage_group", ResourceStorageGroup.None, path),
                    maxCount = (int)OptionalNumber(header, row, "max_count", 0f, path),
                    fireproofLevel = (int)OptionalNumber(header, row, "fireproof_level", 0f, path),
                    levels = ReadLevels(header, row, path),
                    requiredBuildingId = Text(header, row, "requires"),
                    upgradeToLevel2Cost = ReadCost(header, row, "up2_", path),
                    upgradeToLevel3Cost = ReadCost(header, row, "up3_", path),
                    upgradeToLevel4Cost = ReadCost(header, row, "up4_", path),
                    upgradeToLevel5Cost = ReadCost(header, row, "up5_", path),
                    startsUnlocked = Flag(header, row, "starts_unlocked", true, path),
                    unlockResearch = ReadResearchStep(header, row, "research_coins", "research_sec", path),
                    levelResearch = ReadLevelResearch(header, row, BuildingInstance.MaxLevel, path),
                });
            }
            return buildings;
        }

        /// <summary>
        /// The localization tab into its own asset: `key` then one column per language, in whatever
        /// order the sheet has them. Adding a third language is a column in the sheet and nothing
        /// here -- the columns after `key` and `comment` ARE the language list.
        /// </summary>
        private static int RebuildLocalization()
        {
            var rows = ReadCsv(LocalizationCsvPath);
            if (rows.Count == 0) return 0;

            var header = rows[0];
            for (var i = 0; i < header.Count; i++)
            {
                header[i] = header[i].Trim();
            }

            var languageColumns = new List<int>();
            var languages = new List<string>();
            for (var i = 0; i < header.Count; i++)
            {
                if (header[i] == "key" || header[i] == "comment" || header[i].Length == 0) continue;
                languageColumns.Add(i);
                languages.Add(header[i]);
            }

            if (languages.Count == 0)
            {
                Debug.LogError($"BalanceImporter: {LocalizationCsvPath} has no language columns beside 'key' and 'comment'.");
                return 0;
            }

            var entries = new List<LocalizationConfig.Entry>();
            var seen = new HashSet<string>();
            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count == 0) continue;

                var key = row[0].Trim();
                // Keys never contain spaces, and the prose under the table always does -- the same
                // rule IsNoteRow uses, applied here because a note row's later cells are empty and
                // would otherwise import as a key with no text at all.
                if (key.Length == 0 || key.Contains(" ")) continue;

                if (!seen.Add(key))
                {
                    Debug.LogError($"BalanceImporter: '{key}' appears twice in the localization tab. The first one wins.");
                    continue;
                }

                var entry = new LocalizationConfig.Entry { key = key, values = new List<string>() };
                foreach (var column in languageColumns)
                {
                    var value = column < row.Count ? row[column].Trim() : string.Empty;
                    // A two-line label is written "\n" in the sheet, not as a real line break in
                    // the cell: a cell containing a newline comes back from a published CSV as two
                    // rows, and pasting one back into the sheet splits it in half.
                    entry.values.Add(value.Replace("\\n", "\n"));
                }
                entries.Add(entry);
            }

            // the bundles' names live on the «Наборы» tab beside their numbers (the user fills one row per bundle)
            foreach (var pair in bundleNames)
            {
                if (!seen.Add(pair.Key)) continue;
                var entry = new LocalizationConfig.Entry { key = pair.Key, values = new List<string>() };
                foreach (var language in languages)
                    entry.values.Add(pair.Value.TryGetValue(language, out var text) && text.Length > 0 ? text
                        : pair.Value.TryGetValue("en", out var en) ? en : string.Empty);
                entries.Add(entry);
            }

            var asset = AssetDatabase.LoadAssetAtPath<LocalizationConfig>(LocalizationAssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<LocalizationConfig>();
                Directory.CreateDirectory(Path.GetDirectoryName(LocalizationAssetPath) ?? string.Empty);
                AssetDatabase.CreateAsset(asset, LocalizationAssetPath);
            }

            asset.OverwriteFrom(languages, entries);
            EditorUtility.SetDirty(asset);
            return entries.Count;
        }

        /// <summary>
        /// The recipes tab: one row per thing a building can make. A building's rows are matched to
        /// it by the `building` column, so adding a second metal to the furnace is a new row and
        /// nothing else -- no schema, no widening of the buildings tab.
        /// </summary>
        private static List<(string building, BuildingRecipe recipe)> ReadRecipes(string path)
        {
            var recipes = new List<(string, BuildingRecipe)>();
            var rows = ReadCsv(path);
            if (rows.Count == 0) return recipes;

            var header = rows[0];
            for (var i = 0; i < header.Count; i++)
            {
                header[i] = header[i].Trim();
            }

            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0])) continue;
                if (IsNoteRow(row)) continue;

                var recipe = new BuildingRecipe
                {
                    id = Text(header, row, "recipe_id"),
                    displayName = Text(header, row, "display_name"),
                    output = ParseEnum(header, row, "out", ResourceType.Wood, path),
                    outputAmount = (int)Number(header, row, "out_amount", path),
                    seconds = Mathf.Max(0f, OptionalNumber(header, row, "seconds", 0f, path)),
                    secondsByLevel = RecipeSeconds(header, row, path),
                    inputs = ReadRecipeInputs(header, row, path),
                };

                if (recipe.outputAmount <= 0)
                {
                    Debug.LogError($"BalanceImporter: recipe '{recipe.id}' of {Text(header, row, "building")} produces {recipe.outputAmount} -- a recipe that makes nothing would consume its inputs for free.");
                    continue;
                }

                recipes.Add((Text(header, row, "building"), recipe));
            }
            return recipes;
        }

        /// <summary>
        /// A recipe's inputs, read from the in1/in2/... pairs. A blank slot is simply not an
        /// ingredient -- a mine names none of them, and smelting names two.
        /// </summary>
        private static List<ResourceAmount> ReadRecipeInputs(List<string> header, List<string> row, string path)
        {
            var inputs = new List<ResourceAmount>();

            for (var slot = 1; slot <= MaxRecipeInputs; slot++)
            {
                var typeColumn = $"in{slot}";
                var amountColumn = $"in{slot}_amount";
                if (header.IndexOf(typeColumn) < 0) continue;

                var raw = Text(header, row, typeColumn);
                if (raw.Length == 0) continue;

                var amount = CostAmount(header, row, amountColumn, path);
                if (amount <= 0)
                {
                    Debug.LogError($"BalanceImporter: {path} names '{raw}' in {typeColumn} but gives it no amount. Ignoring that ingredient.");
                    continue;
                }

                inputs.Add(new ResourceAmount { type = ParseEnum(header, row, typeColumn, ResourceType.Wood, path), amount = amount });
            }

            return inputs;
        }

        /// <summary>How many in{n}/in{n}_amount column pairs the importer looks for. Widening the tab is one number here.</summary>
        private const int MaxRecipeInputs = 3;

        /// <summary>
        /// Hands each recipe to its building. A recipe naming a building that does not exist is a
        /// loud error rather than a silent drop -- it means a renamed id, and the symptom would be
        /// a workshop that mysteriously stopped producing.
        /// </summary>
        private static void AttachRecipes(List<BuildingBalance> buildings, List<(string building, BuildingRecipe recipe)> recipes)
        {
            foreach (var building in buildings)
            {
                building.recipes = new List<BuildingRecipe>();
            }

            foreach (var (buildingId, recipe) in recipes)
            {
                var owner = buildings.Find(b => b.id == buildingId);
                if (owner == null)
                {
                    Debug.LogError($"BalanceImporter: recipe '{recipe.id}' names building '{buildingId}', which has no row in the buildings tab.");
                    continue;
                }
                owner.recipes.Add(recipe);
            }
        }

        /// <summary>
        /// The upgrade levels of one building, MaxLevel of them.
        ///
        /// Level 1 comes from the plain column, levels 2..5 from the same name with a _2 .. _5
        /// suffix, and anything the sheet doesn't say repeats the level below -- an upgrade that
        /// leaves a stat alone is the common case, and making every building spell out every stat
        /// three times would be a wall of duplicated numbers nobody would keep honest.
        ///
        /// Lookup is by column name, so giving a stat its own per-level column later needs a line
        /// here and nothing else -- no schema, no migration, no fixed column order.
        /// </summary>
        private static List<BuildingLevelStats> ReadLevels(List<string> header, List<string> row, string path)
        {
            var levels = new List<BuildingLevelStats>(BuildingInstance.MaxLevel);

            for (var level = 1; level <= BuildingInstance.MaxLevel; level++)
            {
                var previous = levels.Count > 0 ? levels[levels.Count - 1] : null;
                levels.Add(new BuildingLevelStats
                {
                    maxHealth = LevelNumber(header, row, "max_health", level, previous?.maxHealth, path),
                    defense = LevelNumber(header, row, "defense", level, previous?.defense, path),
                    housingCapacity = LevelNumber(header, row, "housing_capacity", level, previous?.housingCapacity, path),
                    maxWorkers = LevelNumber(header, row, "max_workers", level, previous?.maxWorkers, path),
                    // optional (only the sandbox Лечебница has it): no column = 0, a blank higher level repeats the one below
                    beds = header.IndexOf("beds") < 0 ? 0 : level == 1 ? (int)OptionalNumber(header, row, "beds", path) : LevelNumber(header, row, "beds", level, previous?.beds, path),
                    // optional (only the Кладбище has it), like the beds
                    graves = header.IndexOf("graves") < 0 ? 0 : level == 1 ? (int)OptionalNumber(header, row, "graves", path) : LevelNumber(header, row, "graves", level, previous?.graves, path),
                    batchesPerWorkerPerTick = LevelNumber(header, row, "batches_per_tick", level, previous?.batchesPerWorkerPerTick, path),
                    storageCapacity = LevelNumber(header, row, "storage_capacity", level, previous?.storageCapacity, path),
                    happiness = LevelNumber(header, row, "happiness", level, previous?.happiness, path),
                    harvestRadius = LevelNumber(header, row, "harvest_radius", level, previous?.harvestRadius, path),
                    serviceRadius = LevelNumber(header, row, "service_radius", level, previous?.serviceRadius, path),
                    // optional (only decor has it): blank level 1 = 0, a blank higher level repeats the one below
                    residentCoins = level == 1 ? OptionalNumber(header, row, "resident_coins", path)
                        : LevelFloat(header, row, "resident_coins", level, previous?.residentCoins, path),
                    buildSeconds = LevelNumber(header, row, "build_sec", level, previous?.buildSeconds, path),
                    // optional: a blank level repeats the one below; no column at all = the building's single interval
                    intervalSeconds = header.IndexOf("production_interval_sec") < 0 ? 0f
                        : LevelFloat(header, row, "production_interval_sec", level, previous?.intervalSeconds, path),
                });
            }

            return levels;
        }

        /// <summary>
        /// One stat at one level: "max_health" for level 1, "max_health_2" for level 2, and so on.
        /// Level 1 is required and says so when it's missing; a higher level silently inherits,
        /// which is the whole point -- only the stats an upgrade actually changes get typed in.
        /// </summary>
        private static int LevelNumber(List<string> header, List<string> row, string column, int level, int? inherited, string path)
        {
            var name = level == 1 ? column : $"{column}_{level}";

            if (header.IndexOf(name) < 0 || Text(header, row, name).Length == 0)
            {
                if (inherited.HasValue) return inherited.Value;
                return (int)Number(header, row, column, path); // level 1: report the miss properly
            }

            return (int)Number(header, row, name, path);
        }

        /// <summary>LevelNumber for a stat that is not a whole number -- an attack interval or a walking speed.</summary>
        private static float LevelFloat(List<string> header, List<string> row, string column, int level, float? inherited, string path)
        {
            var name = level == 1 ? column : $"{column}_{level}";

            if (header.IndexOf(name) < 0 || Text(header, row, name).Length == 0)
            {
                if (inherited.HasValue) return inherited.Value;
                return Number(header, row, column, path); // level 1: report the miss properly
            }

            return Number(header, row, name, path);
        }

        /// <summary>Number() for a column that is allowed to be absent or blank -- quiet about both, loud only about a cell holding something that is not a number.</summary>
        private static float OptionalNumber(List<string> header, List<string> row, string column, string path)
        {
            if (header.IndexOf(column) < 0) return 0f;

            var raw = Text(header, row, column);
            if (raw.Length == 0) return 0f;
            if (TryParseNumber(raw, out var value)) return value;

            Debug.LogError($"BalanceImporter: {path} has '{raw}' in column '{column}', which is not a number. Treating it as 0.");
            return 0f;
        }

        /// <summary>
        /// The resource columns sharing one prefix, as a cost list. Only the five resources a
        /// building can actually cost are looked for; a blank or zero cell means "not part of this
        /// cost" and is dropped, so the generated asset carries the same short lists it always did.
        /// </summary>
        private static List<ResourceAmount> ReadCost(List<string> header, List<string> row, string prefix, string path)
        {
            var cost = new List<ResourceAmount>();
            foreach (var type in CostResources)
            {
                var amount = CostAmount(header, row, prefix + type.ToString().ToLowerInvariant(), path);
                if (amount > 0) cost.Add(new ResourceAmount { type = type, amount = amount });
            }

            // the four price slots (the user, 2026-11-13, layout A): `cost_1` names the resource (a
            // dropdown -- «Дерево», «Медный слиток» ...), `cost_1_n` the amount; up2_1 .. up5_4 the same
            // for each upgrade. Any resource in any slot; an empty slot is no resource.
            for (var slot = 1; slot <= PriceSlots; slot++)
            {
                var column = prefix + slot;
                if (header.IndexOf(column) < 0) continue;
                var name = Text(header, row, column);
                if (name.Length == 0) continue;
                var amount = CostAmount(header, row, column + "_n", path);
                if (amount <= 0) continue;
                if (!TryResourceByName(name, out var type))
                {
                    Debug.LogError($"BalanceImporter: {path} has '{name}' in '{column}' of {row[0]} -- not a resource. Skipped.");
                    continue;
                }
                var known = cost.Find(c => c.type == type);
                if (known != null) known.amount += amount;
                else cost.Add(new ResourceAmount { type = type, amount = amount });
            }
            if (cost.Count > PriceSlots)
                Debug.LogWarning($"BalanceImporter: {path}: {row[0]} '{prefix}' asks for {cost.Count} resources; the cards show four.");
            return cost;
        }

        /// <summary>How many resources one price may hold (the user, 2026-11-13).</summary>
        public const int PriceSlots = 4;

        /// <summary>A slot's resource: the sheet's Russian dropdown names, or the enum's own name.</summary>
        private static bool TryResourceByName(string name, out ResourceType type)
        {
            switch (name.Trim().ToLowerInvariant())
            {
                case "дерево": type = ResourceType.Wood; return true;
                case "камень": type = ResourceType.Stone; return true;
                case "уголь": type = ResourceType.Coal; return true;
                case "медная руда": type = ResourceType.CopperOre; return true;
                case "железная руда": case "железо": type = ResourceType.Iron; return true;
                case "золотая руда": case "золото": type = ResourceType.Gold; return true;
                case "медный слиток": type = ResourceType.CopperBar; return true;
                case "железный слиток": type = ResourceType.IronBar; return true;
                case "золотой слиток": type = ResourceType.GoldBar; return true;
                case "монеты": type = ResourceType.Coins; return true;
                case "еда": type = ResourceType.Food; return true;
            }
            return Enum.TryParse(name.Trim(), true, out type);
        }

        /// <summary>A recipe's seconds at levels 1..5: seconds, seconds_2 .. seconds_5, a blank repeating the level below; null when none is given.</summary>
        private static float[] RecipeSeconds(List<string> header, List<string> row, string path)
        {
            if (header.IndexOf("seconds_2") < 0) return null;
            var levels = new float[5];
            var last = Mathf.Max(0f, OptionalNumber(header, row, "seconds", 0f, path));
            var any = false;
            for (var level = 1; level <= 5; level++)
            {
                var column = level == 1 ? "seconds" : "seconds_" + level;
                var value = OptionalNumber(header, row, column, 0f, path);
                if (value > 0f) { last = value; any = true; }
                levels[level - 1] = last;
            }
            return any ? levels : null;
        }

        /// <summary>
        /// Resources a building can be paid for, in the order the cost list is built -- which is the
        /// order the UI shows them in, so it stays the same for every building.
        /// </summary>
        private static readonly ResourceType[] CostResources =
        {
            ResourceType.Wood, ResourceType.Stone, ResourceType.Iron, ResourceType.Coal, ResourceType.Gold,
            // Smelted iron, so the Плавильня's output has somewhere to go: the three buildings that
            // used to be paid for in raw ore are what the furnace is for.
            ResourceType.IronBar,
            // coins (cost_coins; the Moat, 2026-11-02 -- 25 coins a cell)
            ResourceType.Coins,
        };

        /// <summary>Quiet about an absent column or an empty cell (that is simply a cost this building doesn't have), loud about a cell holding something that isn't a number.</summary>
        private static int CostAmount(List<string> header, List<string> row, string column, string path)
        {
            if (header.IndexOf(column) < 0) return 0;

            var raw = Text(header, row, column);
            if (raw.Length == 0) return 0;
            if (TryParseNumber(raw, out var value)) return (int)value;

            Debug.LogError($"BalanceImporter: {path} has '{raw}' in column '{column}', which is not a number. Treating it as 0.");
            return 0;
        }

        /// <summary>An enum-valued cell read by name ("Housing", "Food"). Empty keeps the fallback -- a building with no production names no resource.</summary>
        private static TEnum ParseEnum<TEnum>(List<string> header, List<string> row, string column, TEnum fallback, string path)
            where TEnum : struct
        {
            var raw = Text(header, row, column);
            if (raw.Length == 0) return fallback;
            if (Enum.TryParse(raw, true, out TEnum parsed)) return parsed;

            Debug.LogError($"BalanceImporter: {path} column '{column}' has '{raw}', which is not a valid {typeof(TEnum).Name} " +
                           $"(expected one of: {string.Join(", ", Enum.GetNames(typeof(TEnum)))}). Using {fallback}.");
            return fallback;
        }

        /// <summary>
        /// The economy tab as key -> number. Columns are found by their header name ("key",
        /// "value"), not by position, so the sheet is free to grow derived columns -- a published
        /// CSV exports every column of the tab, including formula results, and those must be able
        /// to sit anywhere without breaking the import.
        /// </summary>
        private static Dictionary<string, float> ReadEconomy(List<List<string>> rows, string path)
        {
            var values = new Dictionary<string, float>();
            if (rows.Count == 0) return values;

            var header = rows[0];
            for (var i = 0; i < header.Count; i++)
            {
                header[i] = header[i].Trim();
            }

            var keyColumn = header.IndexOf("key");
            var valueColumn = header.IndexOf("value");
            if (keyColumn < 0 || valueColumn < 0)
            {
                Debug.LogError($"BalanceImporter: {path} needs columns named 'key' and 'value' (found: {string.Join(", ", header)}).");
                return values;
            }

            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count <= valueColumn || string.IsNullOrWhiteSpace(row[keyColumn])) continue;
                if (IsNoteRow(row)) continue;

                var key = row[keyColumn].Trim();
                if (!TryParseNumber(row[valueColumn], out var value))
                {
                    Debug.LogError($"BalanceImporter: {path} row {i + 1} ('{key}') has a non-numeric value '{row[valueColumn]}'. Skipped.");
                    continue;
                }
                values[key] = value;
            }
            return values;
        }

        /// <summary>
        /// A note the author left under the table, not data. The sheet's tabs end with prose ("жёлтые
        /// ячейки — правишь ты"), and a published CSV exports it as an ordinary row whose first cell
        /// -- the id/key column -- is full of text. Such a row is recognised by everything *after*
        /// the first cell being empty, which no real row ever is: a unit always has a display name,
        /// and an economy key always has either a value or a comment beside it. That way an
        /// accidentally emptied value in a real row still shouts instead of being mistaken for prose.
        /// </summary>
        /// <summary>
        /// The sheets end with a few rows of prose for whoever is editing them ("Жёлтые ячейки --
        /// правишь ты"), which must never be read as data.
        ///
        /// Two ways to tell. The obvious one: everything after the first cell is empty. The
        /// second one exists because a note is a sentence, and a sentence with a comma in it comes
        /// back from Google split across two cells -- at which point the first test passes it
        /// through as a building whose id is a paragraph of Russian and whose every number is zero.
        /// An id never contains a space; a note always does.
        /// </summary>
        private static bool IsNoteRow(List<string> row)
        {
            if (row.Count > 0 && row[0] != null && row[0].Trim().Contains(" ")) return true;

            for (var i = 1; i < row.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(row[i])) return false;
            }
            return true;
        }

        private static string Text(List<string> header, List<string> row, string column)
        {
            var index = header.IndexOf(column);
            return index >= 0 && index < row.Count ? row[index].Trim() : string.Empty;
        }

        /// <summary>
        /// Number for a column most rows leave blank. An empty cell means the fallback rather than
        /// an error -- citizens_on_build is filled in for exactly one building out of forty-nine,
        /// and making the other forty-eight type a zero would be noise nobody would keep honest.
        /// </summary>
        private static float OptionalNumber(List<string> header, List<string> row, string column, float fallback, string path)
        {
            if (header.IndexOf(column) < 0) return fallback;

            var raw = Text(header, row, column);
            if (raw.Length == 0) return fallback;
            if (TryParseNumber(raw, out var value)) return value;

            Debug.LogError($"BalanceImporter: {path} column '{column}' has '{raw}', which is not a number. Using {fallback}.");
            return fallback;
        }

        private static float Number(List<string> header, List<string> row, string column, string path)
        {
            var raw = Text(header, row, column);
            if (TryParseNumber(raw, out var value)) return value;

            Debug.LogError($"BalanceImporter: {path} has no usable number in column '{column}' (got '{raw}'). Using 0.");
            return 0f;
        }

        /// <summary>Accepts both 1.5 and 1,5 -- a sheet edited in a Russian locale exports decimal commas, and silently reading those as zero would be a nasty way to lose a balance change.</summary>
        private static bool TryParseNumber(string raw, out float value)
        {
            raw = (raw ?? string.Empty).Trim();
            if (raw.Length == 0)
            {
                value = 0f;
                return false;
            }

            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                   || float.TryParse(raw.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>Minimal CSV reader: quoted fields (so a comment may contain commas) and doubled quotes inside them. Anything fancier belongs in the sheet, not here.</summary>
        private static List<List<string>> ReadCsv(string path)
        {
            var rows = new List<List<string>>();
            if (!File.Exists(path))
            {
                Debug.LogError($"BalanceImporter: {path} is missing -- the balance config cannot be built without it.");
                return rows;
            }

            foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var fields = new List<string>();
                var field = new StringBuilder();
                var inQuotes = false;

                for (var i = 0; i < line.Length; i++)
                {
                    var c = line[i];
                    if (inQuotes)
                    {
                        if (c != '"')
                        {
                            field.Append(c);
                        }
                        else if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                        continue;
                    }

                    if (c == '"') inQuotes = true;
                    else if (c == ',') { fields.Add(field.ToString()); field.Clear(); }
                    else field.Append(c);
                }
                fields.Add(field.ToString());
                rows.Add(fields);
            }

            return rows;
        }
    }
}
