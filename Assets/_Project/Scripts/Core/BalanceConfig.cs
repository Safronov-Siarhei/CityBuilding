using System;
using System.Collections.Generic;
using CityBuilder.Buildings;
using CityBuilder.Resources;
using UnityEngine;

namespace CityBuilder.Core
{
    /// <summary>
    /// One hero skill (the user, 2026-10-23), from the economy tab's skill_&lt;id&gt;_* rows: the hero
    /// level that opens it, its cooldown, and its two magnitudes -- `power` (a share of health, a
    /// multiplier) and `duration` -- each growing by its *_per_level with every hero level past the
    /// one that opened it. Which of the two a skill uses is the skill's own (HeroSkills).
    /// </summary>
    /// <summary>
    /// One hero of the Invasion mode (the user, 2026-10-23: the King, the Queen, the Captain of the
    /// guard), from the economy tab's &lt;id&gt;_* keys: the level-1 fighter, what each hero level adds,
    /// and, for the two bought in the castle, the price and the castle level that allows it. The
    /// Queen's flee_* keys say when she backs off from a melee enemy and how far.
    /// </summary>
    [Serializable]
    public class HeroBalance
    {
        public string id;
        public int maxHealth;
        public int attackDamage;
        public float attackIntervalSeconds;
        public float attackRange;
        public float walkSpeed;
        public float engageRadius;
        public int healthPerLevel;
        public int damagePerLevel;
        public int price;
        public int castleLevel = 1;
        public float fleeRadius;
        public float fleeDistance;
    }

    [Serializable]
    public class HeroSkillBalance
    {
        public string id;
        public int unlockLevel = 1;
        public float cooldownSeconds;
        public float durationSeconds;
        public float durationPerLevel;
        public float power;
        public float powerPerLevel;

        /// <summary>Optional: the reach of a skill that has one (skill_&lt;id&gt;_radius), metres.</summary>
        public float radius;

        /// <summary>Optional: a level the skill works at (skill_&lt;id&gt;_tier) -- the Queen's summoned soldiers'.</summary>
        public int tier;

        public float PowerAt(int heroLevel) => power + powerPerLevel * Mathf.Max(0, heroLevel - unlockLevel);
        public float DurationAt(int heroLevel) => durationSeconds + durationPerLevel * Mathf.Max(0, heroLevel - unlockLevel);
    }

    /// <summary>
    /// What one research costs and how long it takes at an unstaffed Laboratory. Seconds are the
    /// BASE duration: scientists shorten it (see CityBuilder.Research.ResearchManager), they don't
    /// multiply it, which is why this is a plain number and not a rate.
    /// </summary>
    [Serializable]
    public class ResearchStep
    {
        public int coins;
        public float seconds;

        /// <summary>A step the sheet never filled in -- nothing to research, so nothing to gate on.</summary>
        public bool IsAuthored => seconds > 0f || coins > 0;
    }

    /// <summary>
    /// What a fighting unit is worth at one level. The same reasoning as BuildingLevelStats: these
    /// are exactly the stats a Laboratory upgrade improves, so nobody can read a soldier's strength
    /// without saying which level they mean.
    ///
    /// Authored per level in the units tab -- max_health / max_health_2 / max_health_3 and so on,
    /// where an empty higher-level column repeats the level below it.
    /// </summary>
    [Serializable]
    public class UnitLevelStats
    {
        public int maxHealth = 1;
        public int attackDamage;
        public float attackIntervalSeconds = 1f;
        public float walkSpeed = 1.3f;

        /// <summary>Recruitment cost in coins. Zero for units the player can't recruit (orcs).</summary>
        public int recruitCoins;

        public int upkeepCoinsPerDay;
    }

    /// <summary>
    /// One of the Invasion jungle's monsters at level 1, from the economy tab's mon_ID_* keys --
    /// four short rows of numbers, kept beside the King's rather than as blank-ridden rows of the
    /// units tab. Its level (InvasionJungle) multiplies health and damage, as an orc's does.
    /// </summary>
    [Serializable]
    public class MonsterStats
    {
        public string id = string.Empty;
        public int maxHealth = 30;
        public int attackDamage = 4;
        public float attackIntervalSeconds = 1f;
        public float attackRange = 1.2f;
        public float walkSpeed = 1.6f;
    }

    /// <summary>One row of the balance sheet's "units" tab -- everything that makes a fighting unit what it is.</summary>
    [Serializable]
    public class UnitBalance
    {
        /// <summary>Levels a unit can reach. Level 1 is how it is recruited; 2 and 3 come from the Laboratory.</summary>
        public const int MaxLevel = 3;

        public string id = string.Empty;
        public string displayName = string.Empty;

        /// <summary>Melee reach against another unit.</summary>
        public float attackRangeUnits = 1.4f;

        /// <summary>Reach against a building/portal. Wider on purpose: a structure's transform sits at its centre, metres from the wall being hit.</summary>
        public float attackRangeStructures = 3f;

        /// <summary>How far from where it belongs a unit will engage something it wasn't ordered to.</summary>
        public float engageRadius = 6f;

        /// <summary>
        /// Reach and engage radius are deliberately NOT per level: they are the unit's geometry, not
        /// its strength, and a tier that suddenly outranges itself would be a surprise rather than an
        /// upgrade. Everything the player would call a stat is in `levels`.
        /// </summary>
        public List<UnitLevelStats> levels = new List<UnitLevelStats>();

        /// <summary>False = this unit type cannot be recruited until it is opened in the Laboratory. Militia starts open; every tier above it does not.</summary>
        public bool startsUnlocked = true;

        /// <summary>
        /// The Barracks' level that hires this tier (the user, 2026-10-28: «каждый уровень открывал
        /// нового солдата»): units tab `barracks_level` -- militia 1, spearman 2, archer 3,
        /// man-at-arms 4. Both modes; in the sandbox the Laboratory still has to open the tier too.
        /// </summary>
        public int barracksLevel = 1;

        /// <summary>
        /// The roster widening (the user, 2026-11-05): the building that hires this type -- units tab
        /// `hired_at`, a building id: the Barracks (default), the Stable (the knight), the Church (the
        /// monk). `barracks_level` is then that building's level.
        /// </summary>
        public string hiredAt = "Barracks";

        /// <summary>Places in the army cap one of these takes (`army_slots`; the knight 2, a soldier 1).</summary>
        public int armySlots = 1;

        /// <summary>How many of this type the army may hold per level of the hiring building (`cap_per_level`; the knight 4, the monk 2; 0 = no cap of its own).</summary>
        public int capPerLevel;

        /// <summary>Wears armour (`armoured`): a crossbow bolt does `vs_armoured` times its damage to it.</summary>
        public bool armoured;

        /// <summary>A horseman (`cavalry`): a spear does `vs_cavalry` times its damage to it; walks no walls.</summary>
        public bool cavalry;

        /// <summary>Damage multipliers of this type's blows against armoured / cavalry targets (`vs_armoured`, `vs_cavalry`; 1 = none).</summary>
        public float vsArmoured = 1f;
        public float vsCavalry = 1f;

        /// <summary>The knight's charge: the first blow after a run of `charge_run` cells does `charge_mult` times its damage (0 run = no charge).</summary>
        public float chargeMultiplier = 1f;
        public float chargeRun;

        /// <summary>
        /// A healer (`healer`, the monk): never strikes; every attack interval he gives his attack
        /// damage back as health to the most wounded soldier within his unit reach.
        /// </summary>
        public bool healer;

        /// <summary>
        /// The Workshop's machines (the user, 2026-11-05): `crew` citizens it takes to hire (2; a
        /// soldier 1), `vs_buildings` its damage on a structure (catapult 2, ballista 0.3),
        /// `gates_only` (the ram: it strikes nothing but gates), `splash` the catapult's stone's
        /// radius, `min_range` its dead zone, `ranged_taken` the share of an arrow's or a thrown
        /// spear's damage it takes (ram 0.25, tower 0.5), `carrier` (the siege tower: no blows).
        /// </summary>
        public int crew = 1;
        public float vsBuildings = 1f;
        public bool gatesOnly;
        public float splash;
        public float minRange;
        public float rangedTaken = 1f;
        public bool carrier;

        /// <summary>A ship's row (ship_*): how many it carries, the Shipyard level that builds it, how many may sail (0 = no limit).</summary>
        public int capacity;

        /// <summary>
        /// A ship's places at levels 2..5 (units `capacity_2`..`capacity_5`, the user 2026-11-05: transport
        /// 8-10-12-14-16, battleship 12-14-16-18-20; levels from the Laboratory). Index 0 = level 2; an
        /// empty cell repeats the level below.
        /// </summary>
        public int[] capacityUp = new int[4];

        /// <summary>Places at this level (1..5).</summary>
        public int CapacityAt(int level)
        {
            var places = capacity;
            for (var l = 2; l <= level && l - 2 < capacityUp.Length; l++)
                if (capacityUp[l - 2] > 0) places = capacityUp[l - 2];
            return places;
        }

        /// <summary>The ship has levels to research: a later level carries more.</summary>
        public bool HasShipLevels
        {
            get
            {
                foreach (var places in capacityUp) if (places > 0) return true;
                return false;
            }
        }
        public int shipyardLevel = 1;
        public int maxCount;

        /// <summary>
        /// Smelted metal a recruit of this type has to be equipped with, on top of the coins.
        /// Militia is zero on both -- an armed peasant needs no forge, which is what makes it the
        /// tier a settlement can raise before it has an industry.
        ///
        /// FLAT, not per level, and deliberately: a level is training, and the kit a spearman is
        /// handed is the same kit whether or not the Laboratory has taught him to use it better.
        /// The level tax is paid in coins, where recruitCoins already rises.
        /// </summary>
        public int recruitIronBars;

        public int recruitCopperBars;

        /// <summary>Wood a machine is built of, on top of its coins (units `recruit_wood`; the ram 20, the catapult 30, the siege tower 60).</summary>
        public int recruitWood;

        /// <summary>What it costs to research levels 2 and 3, index 0 being level 2. Shorter than MaxLevel-1 for a unit the sheet gives no upgrades.</summary>
        public List<ResearchStep> levelResearch = new List<ResearchStep>();

        /// <summary>What it costs to make this type recruitable at all. Unused for a type that starts open.</summary>
        public ResearchStep unlockResearch = new ResearchStep();

        /// <summary>This unit's stats at the given level, clamped into what the sheet actually provided (see BuildingData.LevelStats for why this never returns null).</summary>
        public UnitLevelStats LevelStats(int level)
        {
            if (levels == null || levels.Count == 0) return FallbackLevel;

            var index = Mathf.Clamp(level, 1, levels.Count) - 1;
            return levels[index] ?? FallbackLevel;
        }

        /// <summary>The research that reaches the given level (2 or 3), or null when the sheet authors none.</summary>
        public ResearchStep ResearchToReach(int level)
        {
            var index = level - 2;
            if (levelResearch == null || index < 0 || index >= levelResearch.Count) return null;
            return levelResearch[index] != null && levelResearch[index].IsAuthored ? levelResearch[index] : null;
        }

        private static readonly UnitLevelStats FallbackLevel = new UnitLevelStats();
    }

    /// <summary>
    /// One row of the balance sheet's "buildings" tab: everything about a building that is a NUMBER
    /// rather than a shape. What the building looks like -- footprint, height, colours, which
    /// procedural generator or FBX builds its prefab -- stays in SetupProject, because none of it is
    /// balance and a spreadsheet is a bad place to author geometry.
    ///
    /// Read at build time only: SetupProject bakes these into the BuildingData assets the game
    /// actually loads, so the runtime never walks this list.
    /// </summary>
    [Serializable]
    public class BuildingBalance
    {
        public string id = string.Empty;
        public string displayName = string.Empty;
        public BuildingCategory category = BuildingCategory.Production;

        /// <summary>Placement cost. Built from the tab's cost_wood/cost_stone/... columns, zeroes omitted.</summary>
        public List<ResourceAmount> cost = new List<ResourceAmount>();

        /// <summary>
        /// What this building can make, from the recipes tab -- matched to this row by its id.
        /// Empty means it produces nothing, which is the ordinary case for a house or a wall and
        /// also the deliberate answer for the Пристань and the Водяная мельница.
        /// </summary>
        public List<BuildingRecipe> recipes = new List<BuildingRecipe>();

        public float productionIntervalSeconds = 6f;
        public int fogRevealRadius = 8;

        /// <summary>People who arrive with the building itself when it is placed -- see BuildingData.citizensOnBuild. Only the Town Hall has any.</summary>
        public int citizensOnBuild;

        /// <summary>Which family of resources this building stores, if any. How much it holds is per level.</summary>
        public ResourceStorageGroup storageGroup = ResourceStorageGroup.None;

        /// <summary>How many of this an Invasion run may have (the invasion tab's max_count), 0 for no limit.</summary>
        public int maxCount;

        /// <summary>Sandbox fires (the sheet's fireproof_level): 0 burns at every level, 1 never burns, N burns only below level N (a fence turns stone at 3).</summary>
        public int fireproofLevel;

        /// <summary>
        /// One entry per upgrade level, always BuildingInstance.MaxLevel of them. The sheet authors level 1 in the
        /// plain columns (max_health, defense, ...) and the higher levels in suffixed ones
        /// (max_health_2 .. max_health_5); an absent or empty suffixed column repeats the level below,
        /// so a building that gains nothing from upgrading simply has nothing extra to fill in.
        /// </summary>
        public List<BuildingLevelStats> levels = new List<BuildingLevelStats>();

        /// <summary>Id of a building that must already stand somewhere before this one can be placed. Empty = no prerequisite.</summary>
        public string requiredBuildingId = string.Empty;

        /// <summary>
        /// Upgrade costs, spelled out per level instead of derived in code from a multiplier. The
        /// sheet computes the ordinary cases with a formula (base cost x the level's multiplier) and
        /// the exceptions are authored by hand -- the Town Hall, which is free to place and so has
        /// nothing to scale, and the iron/coal that gate the mines and the defence line. That gating
        /// used to live in six scattered mutations in SetupProject, where it was invisible next to
        /// the numbers it was balancing against.
        /// </summary>
        public List<ResourceAmount> upgradeToLevel2Cost = new List<ResourceAmount>();
        public List<ResourceAmount> upgradeToLevel3Cost = new List<ResourceAmount>();
        public List<ResourceAmount> upgradeToLevel4Cost = new List<ResourceAmount>();
        public List<ResourceAmount> upgradeToLevel5Cost = new List<ResourceAmount>();

        /// <summary>
        /// False = this building cannot be built until it is opened in the Laboratory. Eighteen of
        /// the forty-nine start open (the Town Hall, the first houses, the first two gatherers, the
        /// fence line); everything else is a research away.
        /// </summary>
        public bool startsUnlocked = true;

        /// <summary>What opening this building for construction costs. Unused for a building that starts open.</summary>
        public ResearchStep unlockResearch = new ResearchStep();

        /// <summary>
        /// What researching each higher level costs, index 0 being level 2. Paying the upgrade cost
        /// in BuildingInstance.TryUpgrade is a separate, later transaction -- the research permits the
        /// upgrade, it does not perform it.
        /// </summary>
        public List<ResearchStep> levelResearch = new List<ResearchStep>();

        /// <summary>The research that permits upgrading to the given level (2..MaxLevel), or null when the sheet authors none -- which is how the Laboratory itself stays outside its own gate.</summary>
        public ResearchStep ResearchToReach(int level)
        {
            var index = level - 2;
            if (levelResearch == null || index < 0 || index >= levelResearch.Count) return null;
            return levelResearch[index] != null && levelResearch[index].IsAuthored ? levelResearch[index] : null;
        }
    }

    /// <summary>
    /// Every tunable gameplay number in one asset, generated from the balance spreadsheet's CSV
    /// export (see Assets/_Project/Balance and the Editor-side BalanceImporter). The spreadsheet is
    /// where balance is AUTHORED -- with derived columns showing what the numbers actually mean
    /// (dps, time-to-kill, payback in days) -- and this asset is what the game reads.
    ///
    /// Read once and cached: consumers pull what they need into locals/fields at startup rather
    /// than reaching through Instance every frame, so a number here costs exactly what a const did.
    ///
    /// The values written below as field initializers are a LAST-RESORT fallback for a build whose
    /// asset failed to generate -- never the place to change balance, since any import overwrites
    /// them. They exist so a broken import ships a playable game with a loud error rather than a
    /// game full of zeroes.
    /// </summary>
    public class BalanceConfig : ScriptableObject
    {
        /// <summary>Resources path (no extension) the runtime loads this from.</summary>
        public const string ResourcePath = "BalanceConfig";

        /// <summary>The Invasion run's config (the sheet's invasion tab laid over the others, BalanceImporter), loaded from here.</summary>
        public const string RunResourcePath = "BalanceConfigInvasion";

        private static BalanceConfig _instance;
        private static BalanceConfig _runInstance;
        // in play the game runs on copies, so «Правки на лету» (RemoteTweaks) never write into the assets; these are the originals
        private static BalanceConfig _instanceSource;
        private static BalanceConfig _runSource;

        /// <summary>The sandbox asset as built (RemoteTweaks restores the buildings from it); null outside play.</summary>
        public static BalanceConfig SandboxSource => _instanceSource;

        /// <summary>New «Правки на лету» arrived: lay them again over both configs already in use.</summary>
        public static void ReapplyTweaks()
        {
            if (_instance != null && _instanceSource != null) RemoteTweaks.ApplyTo(_instance, _instanceSource, false);
            if (_runInstance != null && _runSource != null) RemoteTweaks.ApplyTo(_runInstance, _runSource, true);
        }

        private static BalanceConfig PlayCopy(BalanceConfig asset, bool run, out BalanceConfig source)
        {
            source = null;
            if (asset == null || !Application.isPlaying) return asset;
            source = asset;
            var copy = Instantiate(asset);
            copy.name = asset.name;
            RemoteTweaks.ApplyTo(copy, source, run);
            return copy;
        }

        [Header("Units (units.csv)")]
        [SerializeField] private List<UnitBalance> units = new List<UnitBalance>();

        [Header("Buildings (buildings.csv)")]
        [SerializeField] private List<BuildingBalance> buildings = new List<BuildingBalance>();

        [Header("Army (economy.csv)")]
        [SerializeField] private int armyMaxSize = 20;
        // army control by squads (the user, 2026-11-05): how many squads, how far from the Town Hall the Garrison defends
        [SerializeField] private int armyMaxSquads = 5;
        [SerializeField] private float garrisonDefendCells = 30f;
        // squads' behaviours and formations (the user, 2026-11-05)
        [SerializeField] private float squadFormationSpacing = 0.9f;
        [SerializeField] private float squadScatterSpacing = 1.8f;
        [SerializeField] private float squadGuardPatrolCells = 10f;
        [SerializeField] private float squadGuardZoneCells = 22f;
        [SerializeField] private float squadFollowCells = 2f;
        // ship levels (the user, 2026-11-05): the Laboratory's price per level, the places a machine takes
        [SerializeField] private int[] shipLevelCoins = { 150, 300, 500, 800 };
        [SerializeField] private float[] shipLevelSeconds = { 60f, 120f, 180f, 240f };
        [SerializeField] private int shipMachinePlaces = 4;

        [Header("Raids (economy.csv)")]
        [SerializeField] private float raidIntervalSeconds = 90f;
        [SerializeField] private float attackNoticeSeconds = 30f;
        [SerializeField] private int raidBaseSize = 2;
        [SerializeField] private int raidProgressPerExtraRaider = 40;
        [SerializeField] private int raidMaxSize = 8;
        // A raid grows in two directions, not one: more raiders up to the cap, and tougher ones
        // past it. Without the second, a settlement that has out-built the size ceiling is never
        // threatened again.
        [SerializeField] private int raidProgressPerOrcLevel = 150;
        [SerializeField] private int raidMaxOrcLevel = 5;
        // And they come more often. raidIntervalSeconds is the wait at a standing start, this is
        // the wait once the player has become the score below -- interpolated in between.
        [SerializeField] private float raidMinIntervalSeconds = 45f;
        [SerializeField] private int raidProgressAtMinInterval = 400;
        // the sandbox's table waves + the orcs' tribute (the orcwaves tab, the user 2026-11-22)
        [SerializeField] private float tributeSeconds = 150f;
        [SerializeField] private float raidStuckSeconds = 180f;
        [SerializeField] private float raidHeavyShare = 0.4f;
        [SerializeField] private float raidHeavyMult = 0.5f;
        [SerializeField] private float raidHeavyRestSeconds = 300f;
        [SerializeField] private float raidHallRetreatShare = 0.25f;
        [SerializeField] private int raidSiegeSeats = 4;
        [SerializeField] private float raidRamHealthMult = 12f;
        [SerializeField] private float raidRamDamageMult = 6f;
        [SerializeField] private float raidTowerHealthMult = 15f;
        [SerializeField] private float raidSiegeSpeed = 0.6f;
        [SerializeField] private float raidTowerStaySeconds = 20f;
        [SerializeField] private float raidTowerClimbGapSeconds = 0.8f;
        [SerializeField] private int portalMaxHealth = 320;
        // The orc camp round each portal (see OrcCamp).
        [SerializeField] private int orcTowerHealth = 160;
        [SerializeField] private int orcTowerDamage = 3;
        [SerializeField] private float orcTowerIntervalSeconds = 1.5f;
        [SerializeField] private float orcTowerRangeMeters = 7f;
        [SerializeField] private int orcTentHealth = 220;
        [SerializeField] private int orcTotemHealth = 120;
        [SerializeField] private int orcGarrisonSize = 3;
        [SerializeField] private int raidThrowerFromLevel = 2;
        [SerializeField] private int raidThrowerEvery = 3;
        [SerializeField] private int raidChiefFromLevel = 3;
        [SerializeField] private float orcGarrisonRespawnSeconds = 30f;
        [SerializeField] private float orcGarrisonGuardRadiusMeters = 8f;
        // The walled bases (the user's sketches, 2026-10-16): numbers per LEVEL of the building,
        // index 0 = level 1. Level 1 of the tower, tent and totem keep their old keys.
        [SerializeField] private int[] portalHealthByLevel = { 320, 480, 700 };
        [SerializeField] private int[] orcTowerHealthByLevel = { 160, 220, 300 };
        [SerializeField] private int[] orcTowerDamageByLevel = { 3, 4, 5 };
        [SerializeField] private float[] orcTowerRangeByLevel = { 7f, 7.5f, 8f };
        [SerializeField] private int orcGateTowerHealth = 260;
        [SerializeField] private int orcGateTowerDamage = 4;
        [SerializeField] private float orcGateTowerRangeMeters = 7f;
        [SerializeField] private int[] orcPalisadeHealthByLevel = { 60, 100 };
        [SerializeField] private int[] orcGateHealthByLevel = { 120, 180 };
        [SerializeField] private int[] orcTotemHealthByLevel = { 120, 200 };
        [SerializeField] private int[] orcStorehouseHealthByLevel = { 150, 220 };
        [SerializeField] private int orcBrutePitHealth = 240;
        [SerializeField] private int orcThrowerRangeHealth = 200;
        // How a camp grows with the player (see OrcCamp.LevelFor), and what breaking one pays.
        [SerializeField] private int orcCampLevel2Score = 200;
        [SerializeField] private int orcCampLevel3Score = 450;
        [SerializeField] private int orcCampLevelScorePerRank = 40;
        [SerializeField] private int orcCampLootCoins = 40;
        [SerializeField] private int orcCampLootWood = 60;
        [SerializeField] private int orcCampLootStone = 40;
        [SerializeField] private float orcCampBreatherSeconds = 240f;
        // The main base (the great portal's): its own stone buildings, its miniboss.
        [SerializeField] private int mainPortalHealth = 1200;
        [SerializeField] private int orcMainWallHealth = 160;
        [SerializeField] private int orcMainGateHealth = 450;
        [SerializeField] private int orcMainGateDamage = 6;
        [SerializeField] private float orcMainGateRangeMeters = 8f;
        [SerializeField] private int orcMainTowerHealth = 420;
        [SerializeField] private int orcMainTowerDamage = 6;
        [SerializeField] private float orcMainTowerRangeMeters = 8.5f;
        [SerializeField] private int orcMainTotemHealth = 320;
        [SerializeField] private int orcMainStorehouseHealth = 300;
        [SerializeField] private int orcMainSpawnerHealth = 380;
        [SerializeField] private int orcChiefHouseHealth = 600;
        [SerializeField] private float orcChiefRespawnSeconds = 120f;
        // The prisoners' cages (the user's idea, 2026-10-19) and the townsfolk they hold.
        [SerializeField] private int[] orcCageHealthByLevel = { 120, 180, 260 };
        [SerializeField] private int orcMainCageHealth = 360;
        [SerializeField] private int[] orcCagePrisonersByLevel = { 2, 3, 4 };
        [SerializeField] private int orcMainCagePrisoners = 5;
        [SerializeField] private int prisonerHealth = 20;
        [SerializeField] private float prisonerWalkSpeed = 1.2f;
        // The chief's treasury on the main base: its health and what breaking it pays.
        [SerializeField] private int orcMainTreasuryHealth = 500;
        // How near a designed map's orc camps and main base the Town Hall may stand.
        [SerializeField] private float townHallMinDistanceToOrcs = 45f;
        [SerializeField] private int orcTreasuryLootCoins = 400;
        [SerializeField] private int orcTreasuryLootIronBars = 30;
        [SerializeField] private int orcTreasuryLootCopperBars = 30;
        // How many raid sources the map opens and where they stand -- see PortalPlacement, which
        // turns these three into the spiral of slots around the Town Hall. Kept here rather than
        // as constants because "spread the portals over the whole map" has to be a number the user
        // can try in the sheet, not a code change.
        [SerializeField] private int portalCount = 5;
        [SerializeField] private float portalDistanceFromTownHallMeters = 20f;
        [SerializeField] private float portalDistanceStepMeters = 8f;

        [Header("Player progression (economy.csv)")]
        // What each part of the settlement is worth to the progression score raids are measured
        // against -- see PlayerProgression, which explains why these five terms and not others.
        // Defence is weighted per POINT of defence rather than per building, and the sheet's
        // defence values run from 10 to 138, which is why its weight is a fraction where the
        // others are whole numbers.
        [SerializeField] private float progressPerBuildingLevel = 1f;
        [SerializeField] private float progressPerCitizen = 1f;
        [SerializeField] private float progressPerSoldierLevel = 2f;
        [SerializeField] private float progressPerDefencePoint = 0.2f;
        [SerializeField] private float progressPerProducedUnit = 0.02f;

        [Header("Defensive buildings (economy.csv)")]
        [SerializeField] private float defenceAttackIntervalSeconds = 1f;
        [SerializeField] private float defenceAttackRangeMeters = 6f;
        [SerializeField] private float castleAttackRangeMultiplier = 1.5f;

        [Header("Economy (economy.csv)")]
        [SerializeField] private float dayLengthSeconds = 120f;
        // the fight's sounds, every mode (CombatSound; the user, 2026-11-15): volume, the range (world units from the
        // screen's centre on the ground) past which a shot or a blow is not heard, the voices at once, the least gap
        // between two sounds of one kind, and the share of arrows that clink where they land
        [SerializeField] private float combatSfxVolume = 0.6f, combatSfxHearRange = 30f, combatSfxGapSeconds = 0.05f, combatSfxHitShare = 0.35f;
        [SerializeField] private float buildSfxVolume = 0.7f;
        [SerializeField] private int combatSfxVoices = 8;
        // the interface buttons' click (UI.UiClickSound; the user, 2026-11-15)
        [SerializeField] private float uiClickVolume = 0.5f;
        // coins a citizen pays a day (the user, 2026-11-02: the tax slider is gone, every citizen
        // pays this), and what each level of the Tax House adds to it
        [SerializeField] private float coinsPerCitizenPerDay = 1f;
        [SerializeField] private float taxHouseBonusPerLevel = 0.2f;
        // decor's money (the user, 2026-11-12): the most one resident can get a day from all the decor
        // round his house, and the gift bubbles over decorated houses (decor_* keys, DecorBonus/DecorGifts)
        [SerializeField] private float decorCoinsCapPerResident = 1f;
        [SerializeField] private float decorGiftSeconds = 240f;
        [SerializeField] private float decorGiftBonusRef = 0.2f;
        [SerializeField] private float decorGiftMinSeconds = 60f;
        [SerializeField] private float decorGiftCoinsBase = 3f;
        [SerializeField] private float decorGiftCoinsPerBonus = 5f;
        [SerializeField] private float decorGiftCrystalChance = 0.03f;
        [SerializeField] private int decorGiftCrystals = 1;
        [SerializeField] private float[] builderRepairHpSec = { 5f, 7f, 9f, 11f, 13f };
        // the sandbox's island portals (the user, 2026-12-09; Maps/Archipelago/IslePortals)
        [SerializeField] private int islePortalHealth = 1200;
        [SerializeField] private float islePortalTowerCells = 3f, islePortalGuardCells = 6f;
        [SerializeField] private int islePortalLootCoins = 150, islePortalLootWood = 100, islePortalLootStone = 100, islePortalLootCrystals = 2;
        [SerializeField] private float builderReachCells = 1.5f;
        [SerializeField] private float builderEnemyCells = 8f;
        [SerializeField] private float builderWalkSpeed = 1.4f;
        // the Tax House's research in the Laboratory: its opening and levels 2..5 cost these upgrade
        // crystals (tax_house_research_crystals_<1..5>; the user, 2026-11-02)
        [SerializeField] private int[] taxHouseResearchCrystals = { 3, 5, 7, 9, 11 };
        // the paid Crystal Mine (the user, 2026-11-14; crystal_mine_* keys, UI/CrystalMines): a crystal every N s by
        // level, its store's cap by level, the «almost full» notice share and how often it comes again
        [SerializeField] private float[] crystalMineSeconds = { 60f, 50f, 40f, 30f, 20f };
        [SerializeField] private int[] crystalMineCap = { 10, 20, 30, 40, 50 };
        [SerializeField] private float crystalMineNoticeShare = 0.8f;
        [SerializeField] private float crystalMineNoticeRepeatSeconds = 60f;
        // a construction finished at once for crystals (the user, 2026-11-17; UI/InstantBuildBar)
        [SerializeField] private int instantBuildCrystals = 1;
        // ...per started step of the construction's remaining seconds (the user, 2026-11-18: under 30 s 1, 30-60 s 2, ...)
        [SerializeField] private float instantBuildStepSeconds = 30f;
        // «Перенести здание» (the user, 2026-11-17): crystals for rebuilding a building on a new spot (move_building_crystals)
        [SerializeField] private int moveBuildingCrystals = 1;
        // the main menu's «Магазин» (the user, 2026-11-15; menu_shop_* keys, UI/MenuShopWindow): the mine's price (USD,
        // a stand-in until Google Play gives the player's own price) and its gift, the «Подожди!» price and the discount
        // it shows, hours between two «Подожди!» (0 = every time), the three crystal packs: crystals, USD, bonus %;
        // the «Подожди!» pool (the user, 2026-11-15): shop visits with no offer at all, the mine's chance while not
        // owned, each pack's sale price (USD stand-in) and the discount its sticker shows (0 = not in the pool)
        [SerializeField] private float menuShopMineUsd = 7.99f;
        [SerializeField] private int menuShopMineGift = 300;
        [SerializeField] private float menuShopMineSaleUsd = 5.49f;
        [SerializeField] private int menuShopMineSaleOffPercent = 30;
        [SerializeField] private float menuShopExitOfferHours = 24f;
        [SerializeField] private int menuShopExitFreeVisits = 1;
        // the campaign's «Поддержи разработку» banner after a won level, from this level on (the user, 2026-11-15: from the 2nd)
        [SerializeField] private int supportBannerFromLevel = 2;
        // the piggy bank (the user, 2026-11-15/16; card piggy-bank.md): each level's capacity and price (USD stand-in), the
        // regular pack its gain is measured against, from how many it breaks, the play minute, the tasks' slot
        [SerializeField] private int[] piggyCap = { 300, 500, 1000, 1500, 3000 };
        [SerializeField] private float[] piggyUsd = { 0.99f, 1.69f, 2.79f, 4.19f, 6.49f };
        [SerializeField] private int[] piggyRefPack = { 1, 1, 2, 2, 3 };
        [SerializeField] private int piggyBreakMin = 150;
        [SerializeField] private int piggyMinuteCrystals = 1;
        [SerializeField] private float piggyMinuteSeconds = 60f;
        [SerializeField] private float piggyIdleSeconds = 120f;
        [SerializeField] private float piggyTasksResetHours = 8f;
        [SerializeField] private int piggyTasksPerSlot = 3;
        [SerializeField] private float piggyFullBannerHours = 4f;
        [SerializeField] private float menuShopExitMineChance = 0.5f;
        [SerializeField] private float[] menuShopPackSaleUsd = { 0.89f, 4.19f, 7.99f };
        [SerializeField] private int[] menuShopPackSaleOffPercent = { 10, 15, 20 };
        [SerializeField] private int[] menuShopPackCrystals = { 200, 1200, 3000 };
        [SerializeField] private float[] menuShopPackUsd = { 0.99f, 4.99f, 9.99f };
        [SerializeField] private int[] menuShopPackBonusPercent = { 0, 20, 50 };
        // the walk along the walls (the user, 2026-11-02): from which level a Fence/Gate/Tower takes
        // part, the walk's height by level 3..5 (cells), the range a fighter up there gains (cells),
        // how far an idle ranged fighter looks for orcs and a free wall cell, the climb's seconds
        [SerializeField] private int wallWalkFromLevel = 3;
        [SerializeField] private float[] wallWalkHeight = { 0.9f, 1.1f, 1.3f };
        [SerializeField] private float wallRangeBonusCells = 2f;
        [SerializeField] private float wallSeekRadiusCells = 14f;
        [SerializeField] private float wallClimbSeconds = 1.2f;
        [SerializeField] private float wallJumpHealthShare = 0.3f;
        [SerializeField] private float siegeGangwayHeight = 0.6f;
        // the Moat (the user, 2026-11-02): the crystals its research costs, the speed in its water,
        // and how dear its cells are to a route (NavMesh area cost; dry land is 1)
        [SerializeField] private int moatResearchCrystals = 10;
        [SerializeField] private float moatSpeedMultiplier = 0.4f;
        [SerializeField] private float moatWadeDepth = 0.25f;
        [SerializeField] private float bridgeDeckHeight = 0.22f;
        [SerializeField] private float botRelationsStart = 0f;
        [SerializeField] private float botTradeMinScore = 30f;
        [SerializeField] private float botWarDeclareScoreLoss = 40f;
        // the diplomacy rework (the user, 2026-11-17; card bot.md): keys in the sheet tab «Зал дипломатии»,
        // the help requests, the bot's gifts and the trade offers in «Зал дипломатии: таблицы» (diplomacy.csv)
        [SerializeField] private float diplomacyRelationsFallPerDay = 1f;
        [SerializeField] private int[] diplomacyGiftCoins = { 20, 50, 120 };
        [SerializeField] private int[] diplomacyGiftRelations = { 1, 3, 5 };
        [SerializeField] private float diplomacyHelpEveryDays = 5f;
        [SerializeField] private int diplomacyHelpSendRelations = 5;
        [SerializeField] private int diplomacyHelpRefuseRelations = 1;
        [SerializeField] private float diplomacyBotGiftMinScore = 60f;
        [SerializeField] private float diplomacyBotGiftChanceAtMin = 0.1f;
        [SerializeField] private float diplomacyBotGiftChanceAtMax = 0.4f;
        [SerializeField] private int diplomacyBotGiftItems = 3;
        [SerializeField] private float diplomacyBotGiftPerLevel = 0.25f;
        [SerializeField] private float diplomacyWarChanceAtMinus100 = 0.25f;
        [SerializeField] private float diplomacyEdgeScore = -40f;
        [SerializeField] private int diplomacyTradeOffers = 10;
        [SerializeField] private int diplomacyTradeDeals = 2;
        [SerializeField] private float diplomacyTradeRefreshSeconds = 600f;
        [SerializeField] private int diplomacyTradeRefreshCrystals = 5;
        [SerializeField] private float diplomacyTradeBonusPerLevel = 0.1f;
        [SerializeField] private int diplomacyHallRazedCrystals = 50;
        [SerializeField] private float botRebuildCalmSeconds = 60f;
        [SerializeField] private int botRebuildEveryRaids = 3;
        [SerializeField] private float botCalmRadiusCells = 45f;
        [SerializeField] private float botGarrisonRespawnSeconds = 90f;
        [SerializeField] private int botGarrisonPatrols = 4;
        [SerializeField] private int botGarrisonPatrolSize = 3;
        [SerializeField] private int botGarrisonArchers = 16;
        [SerializeField] private int botGarrisonLevel = 5;
        [SerializeField] private float botRaidFirstSeconds = 300f;
        [SerializeField] private float botRaidIntervalSeconds = 600f;
        [SerializeField] private int botRaidSize = 30;
        [SerializeField] private int botRaidLevel = 3;
        // the war with the bot (Bot/BotWar, the user 2026-11-04)
        [SerializeField] private float botWarRaidFirstSeconds = 180.0f;
        [SerializeField] private float botWarRaidIntervalSeconds = 300.0f;
        [SerializeField] private int botWarLevel = 2;
        [SerializeField] private int botWarEscorts = 2;
        [SerializeField] private float botWarGuardRadiusCells = 6.0f;
        [SerializeField] private int botWarContributionBase = 200;
        [SerializeField] private int botWarContributionPerWave = 100;
        [SerializeField] private float botWarContributionHallDiscount = 0.1f;
        [SerializeField] private int botWarCoinsPerCrystal = 100;
        [SerializeField] private int botWarContributionPerBuilding = 5;
        [SerializeField] private int botWarContributionMin = 50;
        [SerializeField] private int botWarStartWaveStep = 2;
        [SerializeField] private float moatPathCost = 6f;
        // the Drawbridge's leaves: rise while an orc is within this many cells, to this angle, in this time
        [SerializeField] private float drawbridgeRaiseRadiusCells = 6f;
        [SerializeField] private float drawbridgeRaiseDegrees = 75f;
        [SerializeField] private float drawbridgeRaiseSeconds = 1.5f;
        // boulders laid on the archipelago's start island on top of its share (island_start_rocks)
        [SerializeField] private int islandStartRocks = 40;
        // sandbox: a worked-out boulder comes back now and then (the user, 2026-11-19), on the Town Hall's island
        [SerializeField] private float rockRespawnSeconds = 180f;
        [SerializeField] private float rockRespawnShare = 0.5f;
        // crystals for finishing the tutorial, shown on its menu tag (tutorial_reward_crystals)
        [SerializeField] private int tutorialRewardCrystals = 25;
        // the tutorial offered inside a sandbox game (UI/TutorialOfferBanner; tutorial_offer_*)
        [SerializeField] private float tutorialOfferWindowSeconds = 1200f;
        [SerializeField] private float tutorialOfferHallSeconds = 60f;
        [SerializeField] private float tutorialOfferStallSeconds = 180f;
        [SerializeField] private int tutorialOfferDay = 3;
        [SerializeField] private float tutorialOfferIdleSeconds = 60f;
        [SerializeField] private float tutorialOfferRaidSeconds = 60f;
        [SerializeField] private int tutorialOfferLowResource = 10;
        [SerializeField] private float tutorialOfferNoGainSeconds = 60f;
        [SerializeField] private int tutorialOfferMaxDeclines = 2;
        // the sandbox offer shop («Наборы: настройки»): a slot's real seconds, the slots' stagger, the
        // free bonus's chance per change and its earliest second, the loud notice's seconds, the
        // starter gift's second in the first game, the ad stand-in's seconds
        [SerializeField] private float shopSlotSeconds = 180f;
        [SerializeField] private float shopSlotStaggerSeconds = 60f;
        [SerializeField] private float shopBonusChance = 0.15f;
        [SerializeField] private float shopBonusMinSeconds = 300f;
        [SerializeField] private float shopNoticeSeconds = 30f;
        [SerializeField] private float uiInfoCloseSeconds = 7f;
        [SerializeField] private float shopStarterDelaySeconds = 120f;
        [SerializeField] private float shopAdStubSeconds = 2f;
        // the boosters tab's keys («Песочница (Лавка): Бустеры», the user 2026-11-12)
        [SerializeField] private int boosterSlots = 4;
        [SerializeField] private float boosterSlotRechargeSeconds = 900f;
        [SerializeField] private float boosterSlotRerollSeconds = 600f;
        [SerializeField] private float hintFadeSeconds = 8f;
        [SerializeField] private float hintRepeatSeconds = 600f;
        [SerializeField] private float hintGraceSeconds = 420f;
        [SerializeField] private int hintIgnoreLimit = 3;
        [SerializeField] private float hintShopOfferSeconds = 1200f;
        [SerializeField] private int hintRepairDamaged = 3;
        [SerializeField] private float hintLongBuildSeconds = 60f;
        [SerializeField] private float hintLongResearchSeconds = 60f;
        [SerializeField] private int hintSettlersLeft = 10;
        [SerializeField] private int hintSettlersFree = 20;
        [SerializeField] private int hintCoinsBelow = 50;
        [SerializeField] private int hintResourceBelow = 5;
        [SerializeField] private int hintWorkersMin = 3;
        [SerializeField] private float hintRaidNearCells = 30f;
        // a bundle's timer turns red and pulses this many seconds before it changes (shop_timer_warn_seconds)
        [SerializeField] private float shopTimerWarnSeconds = 30f;
        // the bases a crystal offer's bonus (+%) is counted from: a crystal's dollars, an ad's crystals
        [SerializeField] private float shopCrystalUsd = 0.01f;
        [SerializeField] private float shopAdCrystalsBase = 10f;
        // a goods bundle worth more ads than this is sold for crystals only (the user, 2026-11-11: no bundles for nothing)
        [SerializeField] private float shopAdMaxAds = 2f;
        // each resource's worth in crystals per 10 (shop_price10_<ResourceType>, «Наборы: настройки» -> «Цены ресурсов»):
        // prices the «Не хватает ресурсов» offer; indexed by ResourceType
        [SerializeField] private float[] shopPrice10 = new float[0];
        // the loading screen's ship: seconds it sails into a game and out to the menu (loading_seconds_enter / _exit)
        [SerializeField] private float loadingSecondsEnter = 10f;
        [SerializeField] private float loadingSecondsExit = 5f;
        // the ship from the menu to the campaign map (loading_seconds_campaign_map; the user, 2026-11-12: 5 s)
        [SerializeField] private float loadingSecondsCampaignMap = 5f;
        // the archipelago map a player gets while the later content is not downloaded (archipelago_start_seed; the user,
        // 2026-11-28: one fixed start map in the install, Design/features/download-size.md)
        [SerializeField] private int archipelagoStartSeed = 2028;
        // campaign mission 2 «Оборона города» (the economy tab «Кампания: оборона города», m2_*)
        [SerializeField] private CityDefenceBalance cityDefence = new CityDefenceBalance();
        [SerializeField] private EscortBalance escort = new EscortBalance();
        // the tutorial's rules (tutorial_build_sec, tutorial_start_people, tutorial_king_heal_below)
        [SerializeField] private float tutorialBuildSeconds = 5f;
        [SerializeField] private int tutorialStartPeople = 3;
        [SerializeField] private float tutorialKingHealBelow = 0.25f;
        // the tutorial's orcs: their blows and the tower's shots times this; the barge's orcs
        [SerializeField] private float tutorialOrcDamageMult = 0.2f;
        [SerializeField] private int tutorialRaidOrcs = 5;
        [SerializeField] private int tutorialPeopleCap = 5;
        [Tooltip("Analytics: the sandbox snapshot event sb_day goes out every this many game days (card analytics.md).")]
        [SerializeField] private int analyticsSnapshotDays = 5;
        [SerializeField] private float tutorialPortalSeconds = 7f;
        [SerializeField] private float tutorialZoneScale = 1.6f;
        [SerializeField] private float tutorialBirthSeconds = 7f;
        [SerializeField] private int tutorialOrcGuards = 3;
        // the tutorial's own tab (the user, 2026-11-05): orcs' health times this; the chop/dig;
        // the camera's distance on a person (share of its distance); fish shoals kept; the
        // «people came» line; one blink of a highlight
        [SerializeField] private float tutorialOrcHealthMult = 3f;
        [SerializeField] private float tutorialGatherSeconds = 5f;
        [SerializeField] private float tutorialPersonZoom = 0.5f;
        [SerializeField] private int tutorialFishShoals = 2;
        [SerializeField] private float tutorialPeopleHintSeconds = 6f;
        [SerializeField] private float tutorialBlinkSeconds = 0.5f;
        // the sandbox's «what is missing» hints (GuideHint): how long the arrow stays, one blink
        [SerializeField] private float hintSeconds = 8f;
        [SerializeField] private float hintBlinkSeconds = 0.5f;
        // the rate-us window's rhythm (RateUsDirector; the user, 2026-11-11): minutes of play, seconds
        [SerializeField] private float rateUsFirstMinutes = 20f;
        [SerializeField] private float rateUsGapMinutes = 20f;
        [SerializeField] private float rateUsRatedSessionMinutes = 10f;
        [SerializeField] private float rateUsFallbackMinutes = 35f;
        [SerializeField] private float rateUsDelaySeconds = 2f;
        [SerializeField] private float rateUsWaitSeconds = 120f;
        [SerializeField] private int[] rateUsPeopleSteps = { 25, 50, 100, 150, 200 };
        [SerializeField] private List<string> rateUsEventsOff = new List<string>();
        // the daily login bonus (DailyBonus): crystals per day of the 10-day chain
        [SerializeField] private int[] dailyBonusCrystals = { 10, 10, 10, 10, 50, 10, 10, 10, 10, 99 };
        [SerializeField] private float dailyBonusAdMultiplier = 2f;
        [SerializeField] private int dailyBonusFirst = 25;
        // «Подарок от разработчиков» (the user, 2026-11-19; UI/DevGiftBanner): a stuck sandbox town gets a free set
        [SerializeField] private float devGiftCheckSeconds = 30f;
        [SerializeField] private float devGiftHoldSeconds = 120f;
        [SerializeField] private float devGiftGapSeconds = 7200f;
        [SerializeField] private int devGiftMaxPerWorld = 3;
        [SerializeField] private int devGiftLowResource = 15;
        [SerializeField] private int devGiftWood = 60;
        [SerializeField] private int devGiftStone = 40;
        [SerializeField] private int devGiftFood = 30;
        [SerializeField] private int devGiftCoins = 50;
        [SerializeField] private int devGiftCrystals = 5;
        // the rate-us window keeps off a sandbox town in trouble (the user, 2026-11-19)
        [SerializeField] private float rateUsAfterHazardSeconds = 300f;
        [SerializeField] private float rateUsLossWindowSeconds = 120f;
        [SerializeField] private float rateUsLossShare = 0.1f;
        [SerializeField] private float tutorialRaidCameraSeconds = 3f;
        [SerializeField] private float victoryDelaySeconds = 3f;
        [SerializeField] private float decayPerDayAtLevel1 = 0.02f;
        [SerializeField] private float decayPenaltyThreshold = 0.7f;
        [SerializeField] private float minDecayProductionMultiplier = 0.5f;
        [SerializeField] private float repairCostFraction = 0.4f;

        /// <summary>Share of everything sunk into a building (its cost plus every upgrade) handed back when it is demolished.</summary>
        [SerializeField] private float demolishRefundFraction = 0.5f;
        // What one tree or one boulder holds in total, what a worker carries away per trip, and
        // how long that trip's digging takes. A tree's per-trip yield equals its whole stock, so
        // one visit fells it; a boulder is chipped away over many, and never comes back.
        [SerializeField] private int woodPerTree = 5;
        [SerializeField] private int stonePerRock = 20;
        [SerializeField] private int woodPerHarvest = 5;
        [SerializeField] private int stonePerHarvest = 1;

        /// <summary>
        /// A boulder's stock by its size, smallest first -- the ten Stone models RockSpawner deals
        /// (the user, 2026-10-21: every stone gets its own stock). stone_rock_size_1..10.
        /// </summary>
        [SerializeField] private int[] stoneRockSizes = { 12, 12, 12, 15, 18, 22, 27, 33, 40, 50 };
        [SerializeField] private float harvestSeconds = 15f;

        [Header("Food (economy.csv)")]
        // What one mouth -- citizen or soldier -- eats per day, how long a settlement may go short
        // before people start dying, how many kinds of food count as a varied diet, and how many
        // days of deaths the happiness model keeps remembering.
        [SerializeField] private float foodPerMouthPerDay = 0.5f;
        [SerializeField] private int hungryDaysBeforeDeaths = 2;
        [SerializeField] private float starveLeaveIntervalSeconds = 20f;
        [SerializeField] private float crowdedLeaveIntervalSeconds = 20f;
        [SerializeField] private float eventCaptionSeconds = 4f;
        [SerializeField] private int foodVarietyTarget = 2;
        [SerializeField] private int deathsMemoryDays = 3;
        [SerializeField] private int happinessPenaltyPerDeath = 10;

        /// <summary>Entertainment points per citizen that count as a fully entertained settlement -- the same shape as the defence factor's own target, which is a constant in HappinessManager.</summary>
        [SerializeField] private float happinessPerCitizenTarget = 0.8f;

        [Header("Illness (economy.csv)")]
        // Three chances that add up to one: the background risk, what going hungry adds, and what
        // living out of reach of a well adds. Then how long the ill last untreated, and how many
        // one healer gets back on their feet in a day.
        [SerializeField] private float sicknessBaseChancePerDay = 0.01f;
        [SerializeField] private float sicknessHungerChancePerDay = 0.15f;
        [SerializeField] private float sicknessThirstChancePerDay = 0.12f;
        [SerializeField] private int sicknessDaysBeforeDeath = 3;
        [SerializeField] private int healPerHealerPerDay = 2;
        // the sandbox Лечебница (the user, 2026-11-13): one patient's treatment, and how long one
        // with no bed lives
        [SerializeField] private float infirmaryTreatSeconds = 60f;
        [SerializeField] private float infirmaryWaitSeconds = 30f;
        // the dead and the plague (the user, 2026-11-13)
        [SerializeField] private float remainsSicknessPerBody = 0.02f;
        [SerializeField] private float remainsNoticeShare = 0.1f;
        [SerializeField] private int cemeteryDemolishCrystals = 50;
        [SerializeField] private float plagueDeathShare = 0.1f;
        [SerializeField] private float plagueWindowSeconds = 300f;
        // a small island never gets the plague (the user, 2026-11-19: one death on a 10-person island started it)
        [SerializeField] private int plagueMinResidents = 30;
        [SerializeField] private int plagueMinDeaths = 7;
        // a small island's sick live longer without a bed (the user, 2026-11-19)
        [SerializeField] private int infirmarySmallIsland = 30;
        [SerializeField] private float infirmaryWaitSmallSeconds = 150f;
        [SerializeField] private float plagueBannerShare = 0.4f;
        [SerializeField] private float plagueCalmSeconds = 180f;
        [SerializeField] private float plagueShieldSeconds = 420f;
        [SerializeField] private float menuFarClip = 85f;
        [SerializeField] private float menuFogStart = 30f;
        [SerializeField] private float menuFogEnd = 80f;
        [SerializeField] private float musicVolume = 0.3f, musicFadeInSeconds = 4f, musicFadeOutSeconds = 5f, musicPauseSeconds = 20f, musicSwitchSeconds = 2f;
        [SerializeField] private float menuLowFolkShare = 0.5f;
        // «Свобода песочницы» (Core/WorldSettings, the user 2026-11-17): what each level of a world setting means
        [SerializeField] private float[] freedomRaidSize = { 0f, 0.5f, 1f, 1.5f, 2f };
        [SerializeField] private float[] freedomRaidInterval = { 1f, 1.5f, 1f, 0.8f, 0.6f };
        [SerializeField] private float[] freedomQuietMinutes = { 0f, 7f, 15f, 30f };
        [SerializeField] private float[] freedomGoods = { 0.5f, 1f, 2f };
        [SerializeField] private float[] freedomSpeed = { 1f, 2f, 4f };
        [SerializeField] private float freedomUsd = 0.99f;
        // sandbox fires v2 (the user, 2026-11-14; Buildings/FireManager)
        [SerializeField] private float hazardGraceSeconds = 600f;
        [SerializeField] private float fireChancePerDay = 0.005f;
        [SerializeField] private float fireDryMultiplier = 2f;
        [SerializeField] private int fireWaterCells = 8;
        [SerializeField] private float fireSpreadEverySeconds = 10f;
        [SerializeField] private float fireRestoreGraceSeconds = 300f;
        [SerializeField] private float fireSpreadChance = 0.3f;
        [SerializeField] private float fireHpSharePerSecond = 0.015f;
        [SerializeField] private float fireStartStrength = 30f;
        [SerializeField] private float fireGrowPerSecond = 2f;
        [SerializeField] private float fireBucket = 25f;
        [SerializeField] private float fireBucketBig = 40f;
        [SerializeField] private int fireBucketBigLevel = 2;
        [SerializeField] private int fireBarrelLevel = 3;
        [SerializeField] private int fireFastLevel = 4;
        [SerializeField] private float fireFastMultiplier = 1.25f;
        [SerializeField] private int firePreventLevel = 5;
        [SerializeField] private float firePreventMultiplier = 0.5f;
        [SerializeField] private float fireFillSeconds = 1f;
        [SerializeField] private float fireRainMultiplier = 0.5f;
        [SerializeField] private float fireBannerShare = 0.15f;
        // a small town never gets the fire banner (the user, 2026-11-19: one burnt house in a town of six paused the game)
        [SerializeField] private int fireBannerMinBuildings = 20;
        [SerializeField] private int fireBannerMinBurnt = 3;
        // a young island burns less (the user, 2026-11-19)
        [SerializeField] private int fireSmallIsland = 15;
        [SerializeField] private float fireSmallIslandMult = 0.3f;
        [SerializeField] private int stormFromHallLevel = 2;
        // the fire banner also pays this share of the restore price of what the fire took down (the user, 2026-11-19)
        [SerializeField] private float fireCompShare = 0.5f;
        [SerializeField] private float invasionRoarVolume = 0.8f;
        [SerializeField] private float fireBannerWindowSeconds = 300f;
        [SerializeField] private float fireShieldSeconds = 420f;
        [SerializeField] private int fireEndCrystals = 30;
        [SerializeField] private float visitEverySeconds = 8f;
        [SerializeField] private float visitMinSeconds = 5f;
        [SerializeField] private float visitMaxSeconds = 15f;
        [SerializeField] private int visitReachCells = 4;
        [SerializeField] private int visitMax = 3;
        [SerializeField] private int torchFromHallLevel = 2;
        [SerializeField] private int torchMin = 1;
        [SerializeField] private int torchMax = 2;
        [SerializeField] private float torchLightSeconds = 3f;
        [SerializeField] private float stormEveryMinSeconds = 480f;
        [SerializeField] private float stormEveryMaxSeconds = 720f;
        [SerializeField] private float stormCrossSeconds = 90f;
        [SerializeField] private float stormRadiusCells = 10f;
        [SerializeField] private float strikeEveryMinSeconds = 15f;
        [SerializeField] private float strikeEveryMaxSeconds = 30f;
        [SerializeField] private float strikeChance = 0.25f;
        [SerializeField] private int plagueEndCrystals = 30;

        [Header("Migration (economy.csv)")]
        // How fast people find their way to the settlement, or away from it. Contentment above the
        // threshold brings settlers in and below it drives them out, and the further from the
        // threshold in either direction the shorter the wait -- the threshold itself is the dead
        // point where nobody moves. The floor is what keeps unhappiness from ever ending the map:
        // a miserable town stalls, it does not empty, and starvation stays the way to lose people.
        [SerializeField] private int migrationHappinessThreshold = 30;
        [SerializeField] private float migrationArriveIntervalAtThresholdSeconds = 90f;
        [SerializeField] private float migrationArriveIntervalAtFullSeconds = 30f;
        [SerializeField] private float migrationLeaveIntervalAtThresholdSeconds = 90f;
        [SerializeField] private float migrationLeaveIntervalAtZeroSeconds = 30f;
        [SerializeField] private int migrationMinPopulation = 1;

        /// <summary>How long after the Town Hall goes up the settlement is left alone to find its feet -- migration frozen, contentment still reported honestly. Without it a first settlement is abandoned before the player has anything to be content about.</summary>
        [SerializeField] private float settlingInSeconds = 420f;

        // The King, the hero of the Invasion mode: his numbers at level 1 and what each level adds.
        [SerializeField] private int kingMaxHealth = 120;
        [SerializeField] private int kingAttackDamage = 10;
        [SerializeField] private float kingAttackIntervalSeconds = 1f;
        [SerializeField] private float kingAttackRange = 1.6f;
        [SerializeField] private float kingWalkSpeed = 2.2f;
        [SerializeField] private float kingEngageRadius = 8f;
        [SerializeField] private int kingHealthPerLevel = 20;
        [SerializeField] private int kingDamagePerLevel = 2;
        [SerializeField] private int kingXpPerLevel = 60;
        [SerializeField] private int kingMaxLevel = 25;
        [SerializeField] private float kingRespawnBaseSeconds = 8f;
        [SerializeField] private float kingRespawnPerLevelSeconds = 2f;
        [SerializeField] private float shipRepairWoodPerHp = 0.5f;
        [SerializeField] private float shipRepairReachMeters = 14f;
        [SerializeField] private float shipIdleReturnSeconds = 30f;
        [SerializeField] private float shipHomeReachCells = 12f;
        [SerializeField] private int orcShipyardHealth = 900;
        [SerializeField] private int orcShipyardDamage = 10;
        [SerializeField] private float orcShipyardRangeMeters = 12f;
        [SerializeField] private float orcShipyardRebuildSeconds = 300f;
        [SerializeField] private int orcFleetEscorts = 1;
        [SerializeField] private float forestCellsPerTree = 6f;
        [SerializeField] private int archipelagoTreesMin = 600;
        [SerializeField] private int archipelagoTreesMax = 3000;
        [SerializeField] private float stonyCellsPerRock = 5f;
        [SerializeField] private int archipelagoRocksMin = 250;
        [SerializeField] private int archipelagoRocksMax = 900;
        [SerializeField] private float rocksScatteredShare = 0.3f;
        [SerializeField] private float sceneryStreamSquare = 24f;
        [SerializeField] private int dungeonEntranceCount = 3;
        [SerializeField] private float dungeonEnterReach = 4f;
        [SerializeField] private float dungeonWadeSpeedMultiplier = 0.7f;
        [SerializeField] private int dungeonRevealCells = 7;
        [SerializeField] private float dungeonCameraDistance = 12f;
        [SerializeField] private float dungeonCameraPitch = 50f;
        [SerializeField] private float dungeonGuardRadius = 4f;
        [SerializeField] private float dungeonBossGuardRadius = 7f;
        [SerializeField] private int dungeonMonsterLevel1 = 1;
        [SerializeField] private int dungeonMonsterLevel2 = 2;
        [SerializeField] private int dungeonMonsterLevel3 = 3;
        [SerializeField] private float dungeonCoinsPerHealth = 0.1f;
        [SerializeField] private float dungeonXpShare = 0.25f;
        [SerializeField] private int dungeonBossCoins = 300;
        [SerializeField] private int dungeonBossCrystals = 5;
        [SerializeField] private int dungeonBossWood = 150;
        [SerializeField] private int dungeonBossStone = 150;
        [SerializeField] private int dungeonBossGold = 50;
        [SerializeField] private float dungeonEngageFactor = 0.6f;
        [SerializeField] private float dungeonRangedRangeFactor = 0.5f;
        [SerializeField] private int lairRats = 8;
        [SerializeField] private int dungeonBossThemeLairs = 2;
        [SerializeField] private float dungeonMonsterWakeMargin = 6f;
        [SerializeField] private int dungeonCrystalsPerRoom = 2;
        [SerializeField] private int dungeonCrystalsLone = 1;
        [SerializeField] private float dungeonCrystalPickReach = 1f;
        [SerializeField] private float dungeonCrystalFloat = 0.45f;
        [SerializeField] private float dungeonLairPackShare = 0.75f;
        [SerializeField] private float dungeonGuardRoomShare = 0.5f;
        [SerializeField] private float dungeonGuardSingleShare = 0.35f;
        [SerializeField] private float dungeonGuardBossReach = 30f;
        [SerializeField] private int dungeonPatrolSize = 3;
        [SerializeField] private float dungeonPatrolPauseSeconds = 2f;
        [SerializeField] private int lairBats = 5;
        [SerializeField] private int lairSpiders = 3;
        [SerializeField] private int lairSpiderlings = 4;
        [SerializeField] private int lairSkeletons = 3;
        [SerializeField] private int lairKobolds = 3;
        [SerializeField] private int lairStoneGolems = 2;
        [SerializeField] private float spiderPoisonSeconds = 3f;
        [SerializeField] private float spiderPoisonKeep = 0.5f;
        [SerializeField] private float skeletonGetUpSeconds = 2.5f;
        [SerializeField] private float skeletonGetUpHealth = 0.5f;
        [SerializeField] private float queenWebEvery = 9f;
        [SerializeField] private float queenWebStun = 2f;
        [SerializeField] private float queenWebRange = 6f;
        [SerializeField] private float queenBroodEvery = 15f;
        [SerializeField] private int queenBroodCount = 2;
        [SerializeField] private float queenCocoonSeconds = 7f;
        [SerializeField] private int queenCocoonBrood = 4;
        [SerializeField] private float queenCocoonHeal = 0.015f;
        [SerializeField] private float golemSlamEvery = 8f;
        [SerializeField] private float golemSlamRadius = 2.2f;
        [SerializeField] private float golemSlamDamage = 1.5f;
        [SerializeField] private float golemBoulderEvery = 6f;
        [SerializeField] private float golemBoulderRange = 9f;
        [SerializeField] private float golemArmour = 0.4f;
        // the level-2 dungeon (Затопленные гномьи чертоги): its lairs and its monsters' powers
        [SerializeField] private int lair2DrownedRats = 8;
        [SerializeField] private int lair2DwarfSkeletons = 3;
        [SerializeField] private int lair2ForgeSpirits = 3;
        [SerializeField] private int lair2DrownedDwarfs = 4;
        [SerializeField] private int lair2Eels = 3;
        [SerializeField] private int lair2StoneGuards = 2;
        [SerializeField] private int dungeon2LoneEels = 12;
        [SerializeField] private float dungeon2EelSpacing = 10f;
        [SerializeField] private float dwarfSkeletonArmour = 0.4f;
        [SerializeField] private float ambushReach = 3f;
        [SerializeField] private float ambushRiseSeconds = 1.2f;
        [SerializeField] private float kingSlamEvery = 8f;
        [SerializeField] private float kingSlamRadius = 2.4f;
        [SerializeField] private float kingSlamDamage = 1.5f;
        [SerializeField] private float kingGuardsEvery = 20f;
        [SerializeField] private int kingGuardsCount = 2;
        [SerializeField] private int kingThroneGuards = 3;
        [SerializeField] private float kingThroneSeconds = 10f;
        [SerializeField] private float kingThroneHeal = 0.012f;
        [SerializeField] private float serpentDiveEvery = 10f;
        [SerializeField] private float serpentDiveSeconds = 3f;
        [SerializeField] private float serpentSurfaceReach = 6f;
        [SerializeField] private float serpentSpitStun = 0.8f;
        [SerializeField] private int dungeon2CrystalsPerRoom = 1;
        [SerializeField] private float dungeonChestReach = 1f;
        // Dungeon 3 (the user, 2026-11-04): a hero standing in lava, or by a fire vent, burns
        [SerializeField] private float dungeonLavaDamagePerSecond = 25f;
        // Dungeon 3, «Огненные глубины»: lairs, crystals, the bosses' powers, the tide, the bridges
        [SerializeField] private int lair3FireImps = 5;
        [SerializeField] private int lair3LavaHounds = 3;
        [SerializeField] private int lair3Salamanders = 3;
        [SerializeField] private int lair3EmberCultists = 2;
        [SerializeField] private int lair3ObsidianGolems = 2;
        [SerializeField] private int lair3MagmaSpawn = 3;
        [SerializeField] private int dungeon3CrystalsPerRoom = 4;
        [SerializeField] private float dragonBreathEvery = 6.0f;
        [SerializeField] private float dragonBreathRange = 4.5f;
        [SerializeField] private float dragonBreathAngle = 60.0f;
        [SerializeField] private float dragonBreathDamage = 1.4f;
        [SerializeField] private float dragonFlightEvery = 14.0f;
        [SerializeField] private float dragonFlightSeconds = 3.0f;
        [SerializeField] private float dragonFlightReach = 7.0f;
        [SerializeField] private float dragonLandingRadius = 2.2f;
        [SerializeField] private float dragonLandingDamage = 1.0f;
        [SerializeField] private float titanRiseReach = 6.0f;
        [SerializeField] private float titanRiseSeconds = 2.5f;
        [SerializeField] private float titanShedEvery = 0.2f;
        [SerializeField] private int titanShedCount = 3;
        [SerializeField] private float tideLowSeconds = 25.0f;
        [SerializeField] private float tideWarnSeconds = 4.0f;
        [SerializeField] private float tideHighSeconds = 12.0f;
        [SerializeField] private float bridgeFallDelay = 1.5f;
        [SerializeField] private float bridgeReformSeconds = 40.0f;
        [SerializeField] private int dungeonChestWood = 20;
        [SerializeField] private int dungeonChestStone = 20;
        [SerializeField] private int dungeonChestGold = 6;
        [SerializeField] private int dungeonChestCoins = 25;
        [SerializeField] private int fertilePatchesPerIsland = 2;
        [SerializeField] private int fertileMinCoastCells = 8;
        [SerializeField] private float fishShoalShoreMeters = 4f;
        [SerializeField] private float fishShoalMinSpacing = 14f;
        [SerializeField] private int dungeonHirelingMax = 5;
        [SerializeField] private float dungeonHirelingFollowCells = 2.5f;
        [SerializeField] private float dungeonHirelingLeashCells = 9f;
        // the dungeon's potions, by Dungeon.PotionKind (healing, rage, speed, defence)
        [SerializeField] private int[] potionCoins = { 30, 40, 25, 35 };
        [SerializeField] private float[] potionSeconds = { 10f, 20f, 30f, 20f };
        [SerializeField] private float[] potionPower = { 0.6f, 1.5f, 1.4f, 0.5f };
        private static readonly string[] PotionIds = { "healing", "rage", "speed", "defence" };
        [SerializeField] private float fertilePatchRadius = 5f;
        [SerializeField] private float fertileFarmBonus = 0.5f;
        [SerializeField] private int fishShoalCount = 12;
        [SerializeField] private int fishShoalStock = 60;
        [SerializeField] private float fishShoalBonus = 1f;
        [SerializeField] private float fishHutReachMeters = 16f;
        [SerializeField] private float fishShoalRespawnSeconds = 180f;
        [SerializeField] private float lighthouseRangeMeters = 80f;
        [SerializeField] private int lighthouseRevealCells = 18;
        [SerializeField] private int lighthouseRevealCoins = 30;
        [SerializeField] private float lighthouseCooldownSeconds = 90f;
        [SerializeField] private int lighthouseCoastCells = 2;
        // the lighthouse's own light by level (cells): a medium island at 1, a large one at 5
        [SerializeField] private int[] lighthouseLightCells = { 45, 52, 60, 70, 80 };
        // the archipelago's islands each have their riches (the user, 2026-11-02): veins per island by its kind
        [SerializeField] private int islandStartCoal = 2;
        [SerializeField] private int islandStartCopper = 1;
        [SerializeField] private int islandIronVeins = 4;
        [SerializeField] private int islandIronCoal = 1;
        [SerializeField] private int islandCopperVeins = 4;
        [SerializeField] private int islandGoldVeins = 3;
        [SerializeField] private int islandStoneCoal = 2;
        [SerializeField] private int islandVeinShoreGap = 4;
        [SerializeField] private int startScoutGraceCells = 50;
        [SerializeField] private int islandFertilePatches = 3;
        // Стражи Глубин's caches (Maps/Archipelago/TideCaches): guards per tier (rows) and kind
        // (crab, shark, puffer, shaman, serpent), the reward per tier (wood, stone, gold, crystals)
        [SerializeField] private int[] tideGuards = { 2, 0, 0, 0, 0, 2, 1, 1, 0, 0, 2, 2, 1, 1, 0, 0, 2, 0, 1, 1 };
        [SerializeField] private int[] tideRewards = { 60, 40, 15, 1, 120, 80, 30, 2, 200, 140, 60, 3, 400, 300, 150, 6 };
        [SerializeField] private float tideGuardRadius = 6f;
        // the food rework (the user, 2026-11-02): Food a day by building and level 1..5, the
        // Bakery's/Smokehouse's bonus to each producer in reach by its level, and where they stand
        // (food_day_<id>_<level>, food_boost_<id>_<level>, food_fertile_bonus, fisher_shore_cells,
        // food_inland_cells)
        [SerializeField] private int[] foodDayFisherHut = { 3, 4, 5, 6, 7 };
        [SerializeField] private int[] foodDayFarm = { 3, 4, 5, 6, 7 };
        [SerializeField] private int[] foodDayOrchard = { 5, 10, 15, 20, 25 };
        [SerializeField] private int[] foodDayPigFarm = { 5, 10, 15, 20, 25 };
        [SerializeField] private int[] foodBoostBaker = { 1, 2, 3, 4, 5 };
        [SerializeField] private int[] foodBoostSmokehouse = { 1, 2, 3, 4, 5 };
        [SerializeField] private int foodFertileBonus = 1;
        [SerializeField] private int fisherShoreCells = 2;
        [SerializeField] private int foodInlandCells = 2;
        // the sandbox's predators (the user, 2026-11-22; Maps/Predators, card predators.md): pred_* on «Еда и голод»;
        // the beasts' own stats are mon_pred_wolf_* / mon_pred_bear_*.
        [SerializeField] private float predFirstAttackSeconds = 900f;
        [SerializeField] private float predAttackMinSeconds = 360f;
        [SerializeField] private float predAttackMaxSeconds = 480f;
        [SerializeField] private int predCaves = 3;
        [SerializeField] private float predSpawnGapCells = 10f;
        [SerializeField] private int predWolfPerResidents = 10;
        [SerializeField] private int predBearFromResidents = 10;
        [SerializeField] private int predBearPerResidents = 40;
        [SerializeField] private float predBearChancePct = 33f;
        [SerializeField] private float predRetreatSeconds = 240f;
        [SerializeField] private float predWolfSuccessPct = 10f;
        [SerializeField] private float predStoreSuccessShare = 0.5f;
        [SerializeField] private int predWolfFood = 2;
        [SerializeField] private int predBearFood = 6;
        [SerializeField] private int predWolfHides = 2;
        [SerializeField] private int predBearHides = 5;
        [SerializeField] private int predHunterHealth = 60;
        [SerializeField] private int predHunterDamage = 12;
        [SerializeField] private float predHunterShotSeconds = 1.5f;
        [SerializeField] private float predHunterRangeCells = 5f;
        // the sandbox hunt (the user, 2026-11-21; Maps/Hunting, card hunting.md): hunt_* on «Еда и голод».
        // Kinds in Hunting.Kind order: hare, deer, boar; sizes small, medium, large.
        [SerializeField] private float huntFirstHerdSeconds = 600f;
        [SerializeField] private int huntHerds = 3;
        [SerializeField] private float huntHerdLifeSeconds = 480f;
        [SerializeField] private float huntCheckSeconds = 10f;
        [SerializeField] private float huntShotSeconds = 30f;
        [SerializeField] private float huntShotRangeCells = 5f;
        [SerializeField] private float huntHerdRadiusCells = 7f;
        [SerializeField] private float huntBuildingGapCells = 10f;
        [SerializeField] private float huntSizeSmallPct = 50f;
        [SerializeField] private float huntSizeMediumPct = 35f;
        [SerializeField] private int[] huntCount = { 4, 6, 8, 3, 5, 7, 2, 3, 5 };
        [SerializeField] private float[] huntHitPct = { 25f, 15f, 10f };
        [SerializeField] private int[] huntFood = { 1, 2, 3 };
        [SerializeField] private int[] huntHides = { 1, 2, 3 };
        [SerializeField] private float huntBoarAttackPct = 2f;
        [SerializeField] private float tideWakeRadius = 14f;
        [SerializeField] private int tideShamanHeal = 12;
        [SerializeField] private float tideShamanHealEverySeconds = 4f;
        [SerializeField] private float tideShamanHealRadius = 5f;
        [SerializeField] private float kingXpRadius = 12f;
        [SerializeField] private float kingGuardRadius = 30f;
        [SerializeField] private int kingRevealRadius = 9;
        [SerializeField] private float heroReturnWaitSeconds = 10f;
        [SerializeField] private float heroPatrolRadiusCells = 1.5f;
        [SerializeField] private float heroPatrolPauseSeconds = 5f;
        [SerializeField] private float ruinRestoreCostFraction = 0.5f;
        [SerializeField] private float ruinRestoreTimeFraction = 0.5f;
        [SerializeField] private List<HeroSkillBalance> heroSkills = new List<HeroSkillBalance>();
        [SerializeField] private List<HeroBalance> heroes = new List<HeroBalance>();

        /// <summary>The heroes, in the order their portraits stand: the King first, then those bought in the castle.</summary>
        public static readonly string[] HeroIds = { "king", "queen", "captain" };

        // The Invasion run's own economy (InvasionRules): the houses and their people, the opening stock.
        [SerializeField] private int invasionHouses = 6;
        [SerializeField] private float personRespawnSeconds = 15f;
        [SerializeField] private int invasionStartWood = 60;
        [SerializeField] private int invasionStartStone = 40;
        [SerializeField] private int invasionStartCoins = 50;

        // The Invasion run's waves (InvasionWaves): when they come, how many lanes, what is in them, the gold.
        [SerializeField] private float invasionFirstWaveSeconds = 60f;
        [SerializeField] private float invasionBreatherSeconds = 25f;
        [SerializeField] private float invasionWaveOvertimeSeconds = 240f;
        [SerializeField] private int invasionTwoLanesFromWave = 4;
        [SerializeField] private int invasionThreeLanesFromWave = 8;
        [SerializeField] private int invasionWaveBaseOrcs = 3;
        [SerializeField] private int invasionWaveExtraOrcEvery = 2;
        [SerializeField] private int invasionWaveMaxOrcs = 10;
        [SerializeField] private int invasionWaveLevelEvery = 5;
        [SerializeField] private int invasionWaveMaxOrcLevel = 12;
        [SerializeField] private int invasionThrowerFromWave = 3;
        [SerializeField] private int invasionThrowerEvery = 3;
        [SerializeField] private int invasionBruteFromWave = 6;
        [SerializeField] private int invasionBruteEvery = 4;
        [SerializeField] private int invasionBossWaveEvery = 5;
        [SerializeField] private int invasionGoldOrc = 2;
        [SerializeField] private int invasionGoldThrower = 3;
        [SerializeField] private int invasionGoldBrute = 6;
        [SerializeField] private int invasionGoldChief = 20;
        [SerializeField] private int invasionGoldPerWave = 10;
        [SerializeField] private float invasionOrcBuildingRadius = 6f;
        [SerializeField] private float invasionLaneDetourMeters = 6f;
        [SerializeField] private int invasionRaidPartyEvery = 3;
        [SerializeField] private int invasionRaidPartyRaiders = 5;
        [SerializeField] private int invasionRaidPartyThrowers = 2;
        [SerializeField] private float invasionRaidPartyBaseRadius = 22f;
        [SerializeField] private float invasionHealerHealShare = 0.01f;
        [SerializeField] private float invasionHealerHealSharePerLevel = 0.005f;
        // the New Year map's rules (InvasionNewYear; the user, 2026-10-25)
        [SerializeField] private int nyGiftsPerWave = 3;
        [SerializeField] private int nyGiftsMax = 8;
        [SerializeField] private float nyGiftMinRadius = 8f;
        [SerializeField] private float nyGiftMaxRadius = 32f;
        [SerializeField] private float nyGiftPickupMeters = 1.2f;
        [SerializeField] private int nyGiftWood = 15;
        [SerializeField] private int nyGiftStone = 10;
        [SerializeField] private int nyGiftGold = 20;
        [SerializeField] private int nyThiefFromWave = 2;
        [SerializeField] private int nyThievesPerWave = 1;
        [SerializeField] private int nyGoldThief = 5;
        [SerializeField] private float nyBlizzardChance = 0.35f;
        [SerializeField] private float nyBlizzardSeconds = 35f;
        [SerializeField] private float nyBlizzardWarningSeconds = 8f;
        [SerializeField] private float nyBlizzardRangeMult = 0.6f;
        [SerializeField] private float nyBlizzardSpeedMult = 0.8f;
        [SerializeField] private int nyChimesEvery = 12;
        [SerializeField] private float nyChimesOrcsMult = 1.5f;
        [SerializeField] private float nySaluteDelaySeconds = 8f;
        [SerializeField] private float nySaluteDamageShare = 0.3f;
        [SerializeField] private float nyShamanFreezeEverySeconds = 8f;
        [SerializeField] private float nyShamanFreezeRadius = 10f;
        [SerializeField] private float nyShamanFreezeSeconds = 4f;
        [SerializeField] private int nyGoldShaman = 60;

        // The Invasion run's jungle (InvasionJungle): its monsters, camps, shrines and boss.
        /// <summary>Every monster the economy tab has mon_ID_* keys for: the jungle's and the dungeon's.</summary>
        private static readonly string[] MonsterIds =
        {
            "wolf", "bear", "troll", "giant", "rat", "bat", "spider", "spiderling", "skeleton", "kobold", "stone_golem", "spider_queen", "ore_golem",
            "tide_crab", "tide_shark", "tide_shaman", "tide_puffer", "tide_serpent",
            "drowned_rat", "dwarf_skeleton", "stone_guard", "drowned_dwarf", "eel", "forge_spirit", "dwarf_king", "canal_serpent",
            "fire_imp", "lava_hound", "salamander", "obsidian_golem", "ember_cultist", "magma_spawn", "dragon", "lava_titan",
            "pred_wolf", "pred_bear",
        };

        [SerializeField] private List<MonsterStats> monsters = new List<MonsterStats>
        {
            new MonsterStats { id = "wolf", maxHealth = 30, attackDamage = 3, attackIntervalSeconds = 1f, attackRange = 1.1f, walkSpeed = 2f },
            new MonsterStats { id = "bear", maxHealth = 90, attackDamage = 8, attackIntervalSeconds = 1.4f, attackRange = 1.3f, walkSpeed = 1.5f },
            new MonsterStats { id = "troll", maxHealth = 200, attackDamage = 14, attackIntervalSeconds = 1.5f, attackRange = 1.5f, walkSpeed = 1.3f },
            new MonsterStats { id = "giant", maxHealth = 900, attackDamage = 30, attackIntervalSeconds = 2f, attackRange = 2f, walkSpeed = 1.2f },
            new MonsterStats { id = "rat", maxHealth = 14, attackDamage = 2, attackIntervalSeconds = 0.8f, attackRange = 0.7f, walkSpeed = 2.2f },
            new MonsterStats { id = "bat", maxHealth = 18, attackDamage = 3, attackIntervalSeconds = 1.0f, attackRange = 0.7f, walkSpeed = 2.4f },
            new MonsterStats { id = "spider", maxHealth = 45, attackDamage = 5, attackIntervalSeconds = 1.1f, attackRange = 0.8f, walkSpeed = 2.0f },
            new MonsterStats { id = "spiderling", maxHealth = 14, attackDamage = 2, attackIntervalSeconds = 0.9f, attackRange = 0.6f, walkSpeed = 2.2f },
            new MonsterStats { id = "skeleton", maxHealth = 70, attackDamage = 7, attackIntervalSeconds = 1.4f, attackRange = 0.8f, walkSpeed = 1.2f },
            new MonsterStats { id = "kobold", maxHealth = 35, attackDamage = 6, attackIntervalSeconds = 2.0f, attackRange = 4.0f, walkSpeed = 1.5f },
            new MonsterStats { id = "stone_golem", maxHealth = 180, attackDamage = 12, attackIntervalSeconds = 1.8f, attackRange = 1.0f, walkSpeed = 0.9f },
            new MonsterStats { id = "spider_queen", maxHealth = 1200, attackDamage = 22, attackIntervalSeconds = 1.6f, attackRange = 1.6f, walkSpeed = 1.4f },
            new MonsterStats { id = "ore_golem", maxHealth = 1600, attackDamage = 30, attackIntervalSeconds = 2.2f, attackRange = 1.8f, walkSpeed = 1.0f },
            // Стражи Глубин (the archipelago's caches)
            new MonsterStats { id = "tide_crab", maxHealth = 80, attackDamage = 5, attackIntervalSeconds = 1.4f, attackRange = 0.9f, walkSpeed = 1.2f },
            new MonsterStats { id = "tide_shark", maxHealth = 60, attackDamage = 9, attackIntervalSeconds = 1.0f, attackRange = 0.9f, walkSpeed = 2.2f },
            new MonsterStats { id = "tide_shaman", maxHealth = 50, attackDamage = 5, attackIntervalSeconds = 2.0f, attackRange = 4.5f, walkSpeed = 1.3f },
            new MonsterStats { id = "tide_puffer", maxHealth = 40, attackDamage = 6, attackIntervalSeconds = 2.0f, attackRange = 4.0f, walkSpeed = 1.4f },
            new MonsterStats { id = "tide_serpent", maxHealth = 1400, attackDamage = 26, attackIntervalSeconds = 2.0f, attackRange = 2.2f, walkSpeed = 1.0f },
            // the level-2 dungeon's (monsters2.py)
            new MonsterStats { id = "drowned_rat", maxHealth = 20, attackDamage = 3, attackIntervalSeconds = 0.8f, attackRange = 0.7f, walkSpeed = 2.2f },
            new MonsterStats { id = "dwarf_skeleton", maxHealth = 90, attackDamage = 8, attackIntervalSeconds = 1.4f, attackRange = 0.8f, walkSpeed = 1.1f },
            new MonsterStats { id = "stone_guard", maxHealth = 220, attackDamage = 13, attackIntervalSeconds = 1.8f, attackRange = 1f, walkSpeed = 0.9f },
            new MonsterStats { id = "drowned_dwarf", maxHealth = 60, attackDamage = 7, attackIntervalSeconds = 1.3f, attackRange = 0.8f, walkSpeed = 1.3f },
            new MonsterStats { id = "eel", maxHealth = 40, attackDamage = 7, attackIntervalSeconds = 1.2f, attackRange = 1.2f, walkSpeed = 1.5f },
            new MonsterStats { id = "forge_spirit", maxHealth = 40, attackDamage = 7, attackIntervalSeconds = 2.2f, attackRange = 4f, walkSpeed = 1.3f },
            new MonsterStats { id = "dwarf_king", maxHealth = 2000, attackDamage = 32, attackIntervalSeconds = 2f, attackRange = 1.8f, walkSpeed = 1f },
            new MonsterStats { id = "canal_serpent", maxHealth = 1800, attackDamage = 28, attackIntervalSeconds = 2.4f, attackRange = 5f, walkSpeed = 0.6f },
            // the level-3 dungeon's (monsters3.py)
            new MonsterStats { id = "fire_imp", maxHealth = 35, attackDamage = 5, attackIntervalSeconds = 0.8f, attackRange = 0.7f, walkSpeed = 2.4f },
            new MonsterStats { id = "lava_hound", maxHealth = 110, attackDamage = 10, attackIntervalSeconds = 1.1f, attackRange = 0.9f, walkSpeed = 2.3f },
            new MonsterStats { id = "salamander", maxHealth = 70, attackDamage = 9, attackIntervalSeconds = 2.2f, attackRange = 4.5f, walkSpeed = 1.3f },
            new MonsterStats { id = "obsidian_golem", maxHealth = 380, attackDamage = 18, attackIntervalSeconds = 1.9f, attackRange = 1.1f, walkSpeed = 0.85f },
            new MonsterStats { id = "ember_cultist", maxHealth = 65, attackDamage = 11, attackIntervalSeconds = 2.4f, attackRange = 5.0f, walkSpeed = 1.2f },
            new MonsterStats { id = "magma_spawn", maxHealth = 45, attackDamage = 6, attackIntervalSeconds = 1.0f, attackRange = 0.8f, walkSpeed = 1.6f },
            new MonsterStats { id = "dragon", maxHealth = 3200, attackDamage = 45, attackIntervalSeconds = 2.2f, attackRange = 2.6f, walkSpeed = 1.2f },
            new MonsterStats { id = "lava_titan", maxHealth = 3000, attackDamage = 42, attackIntervalSeconds = 2.4f, attackRange = 2.2f, walkSpeed = 0.8f },
            // the bot kingdom's soldiers at war (Bot/BotWar)
        };
        [SerializeField] private int invasionCamp1Monsters = 3;
        [SerializeField] private int invasionCamp2Monsters = 2;
        [SerializeField] private int invasionCamp3Monsters = 2;
        [SerializeField] private float invasionCampRespawnSeconds = 90f;
        [SerializeField] private float invasionBossRespawnSeconds = 300f;
        [SerializeField] private float invasionMonsterGuardRadius = 6f;
        [SerializeField] private float invasionBossGuardRadius = 9f;
        [SerializeField] private int invasionMonsterLevelEveryWaves = 5;
        [SerializeField] private int invasionGoldWolf = 3;
        [SerializeField] private int invasionGoldBear = 8;
        [SerializeField] private int invasionGoldTroll = 15;
        [SerializeField] private float invasionShrineRadius = 5f;
        [SerializeField] private float invasionShrineHealPerSecond = 0.15f;
        [SerializeField] private int invasionBossCoins = 150;
        [SerializeField] private int invasionBossWood = 80;
        [SerializeField] private int invasionBossStone = 60;
        [SerializeField] private float invasionBossBuffSeconds = 120f;
        [SerializeField] private float invasionBossBuffDamage = 0.5f;
        [SerializeField] private float invasionBossBuffHealth = 0.3f;
        // The Invasion run's round orc camps (InvasionOrcCamp): their buildings' level and their garrison.
        [SerializeField] private int invasionCampBuildingLevel = 3;
        [SerializeField] private int invasionCampGuardLevel = 5;
        [SerializeField] private int invasionCampRaiders = 8;
        [SerializeField] private int invasionCampThrowers = 4;
        [SerializeField] private float invasionCampGuardRadius = 8f;
        [SerializeField] private float invasionCampGuardRespawnSeconds = 20f;
        // A run's Barracks soldiers guard the base on their own (InvasionGarrison).
        [SerializeField] private float invasionSoldierGuardRadius = 30f;
        // How close to a building's wall an orc that fights hand to hand must stand to hit it (OrcUnit.CanStrike).
        [SerializeField] private float orcMeleeReachMeters = 0.8f;
        // The Invasion run's score (InvasionScore) and the local records (InvasionRecords).
        [SerializeField] private float invasionOrcHealthMultiplier = 4f;
        [SerializeField] private float invasionOrcDamageMultiplier = 1f;
        [SerializeField] private float invasionStoneReserveMultiplier = 3f;
        [SerializeField] private int invasionWoodPerHarvest = 1;
        [SerializeField] private int invasionStonePerHarvest = 1;
        [SerializeField] private float minimapRadius = 40f;
        [SerializeField] private int invasionCitizenHealth = 12;
        [SerializeField] private int invasionScorePerWaveSquared = 1;
        [SerializeField] private int invasionScoreBoss = 50;
        [SerializeField] private int invasionScoreCampBuilding = 10;
        [SerializeField] private int invasionCastleWorthWood = 40;
        [SerializeField] private int invasionCastleWorthStone = 40;
        [SerializeField] private int invasionRunsCountedPerDay = 5;
        // the online rating's rewards by place (the user, 2026-11-17): tier N covers places up to upto_N (0 = everyone
        // else) and pays prize_N crystals; the sheet's inv_rating_{day|week}_upto_N / _prize_N
        // the rating's prizes (the user, 2026-11-28): places 1-3, then the best N% of the board, then the rest
        [SerializeField] private int[] invasionRatingDayPlace = { 100, 80, 60 };
        [SerializeField] private float[] invasionRatingDayPercent = { 1f, 5f, 10f, 25f, 50f };
        [SerializeField] private int[] invasionRatingDayPercentPrize = { 40, 30, 20, 10, 5 };
        [SerializeField] private int invasionRatingDayOthers;
        [SerializeField] private int[] invasionRatingWeekPlace = { 500, 400, 300 };
        [SerializeField] private float[] invasionRatingWeekPercent = { 1f, 5f, 10f, 25f, 50f };
        [SerializeField] private int[] invasionRatingWeekPercentPrize = { 150, 100, 60, 40, 20 };
        [SerializeField] private int invasionRatingWeekOthers;

        /// <summary>What a new game opens with, before the Town Hall goes down.</summary>
        [SerializeField] private int startWood = 80;
        [SerializeField] private int startStone = 30;
        [SerializeField] private int startFood = 50;
        [SerializeField] private int startGold = 100;

        // the storage rework (the user, 2026-11-17; card resources-and-storage.md), the sandbox only: what the
        // start chain lays into the new stores, and how often the «stores full» notice may come per kind of store
        [SerializeField] private int chainRewardWood = 40;
        [SerializeField] private int chainRewardStone = 40;
        [SerializeField] private int chainRewardFood = 20;
        [SerializeField] private int chainRewardCoins = 100;
        [SerializeField] private float storeFullNoticeSeconds = 150f;

        [Header("Research (economy.csv)")]
        // How the Laboratory's scientists shorten a research, what a cancelled one pays back, and
        // the floor a fully staffed lab can never dip below. The first `research_free_workers`
        // scientists buy no speed at all -- one of them is what makes the research run in the first
        // place, so the bonus starts with the second.
        [SerializeField] private float researchSecondsPerWorker = 5f;
        [SerializeField] private int researchFreeWorkers = 1;
        [SerializeField] private int researchCancelRefundPercent = 70;
        [SerializeField] private float researchMinSeconds = 5f;
        [SerializeField] private int researchCrystals = 1;
        [SerializeField] private int researchCrystalsFromLevel = 3;

        [Header("Storage (economy.csv)")]
        // What the settlement can hold before a single storehouse is built. Without these a new
        // game would be unable to keep the resources it starts with.
        [SerializeField] private int baseCapacityMaterials = 200;
        [SerializeField] private int baseCapacityFood = 100;
        [SerializeField] private int baseCapacityValuables = 300;
        [SerializeField] private int baseCapacityGrain = 150;

        public IReadOnlyList<UnitBalance> Units => units;
        public IReadOnlyList<BuildingBalance> Buildings => buildings;
        public int ArmyMaxSize => armyMaxSize;
        public int ArmyMaxSquads => armyMaxSquads;
        [SerializeField] private int soldierCapPctDefault = 20, soldierCapPctStep = 5, soldierCapPctMax = 50;
        /// <summary>Sandbox: the army may be at most this % of the people (soldiers included); the player sets it in «Жители».</summary>
        public int SoldierCapPctDefault => Mathf.Clamp(soldierCapPctDefault, 0, 100);
        public int SoldierCapPctStep => Mathf.Max(1, soldierCapPctStep);
        public int SoldierCapPctMax => Mathf.Clamp(soldierCapPctMax, 0, 100);
        public float GarrisonDefendCells => garrisonDefendCells;

        // the sandbox Garrison v2 (GarrisonBrain, the user 2026-12-13)
        [SerializeField] private float garrisonZoneMarginCells = 4f, garrisonWallMarginCells = 1f, garrisonGatherBackCells = 6f,
            garrisonGatherSec = 6f, garrisonGatherShare = 0.75f, garrisonRetreatShare = 0.3f, garrisonBackShare = 0.8f,
            garrisonHealSharePerSec = 0.02f;
        public float GarrisonZoneMarginCells => Mathf.Max(0f, garrisonZoneMarginCells);
        public float GarrisonWallMarginCells => Mathf.Max(0f, garrisonWallMarginCells);
        public float GarrisonGatherBackCells => Mathf.Max(0f, garrisonGatherBackCells);
        public float GarrisonGatherSec => Mathf.Max(0f, garrisonGatherSec);
        public float GarrisonGatherShare => Mathf.Clamp01(garrisonGatherShare);
        public float GarrisonRetreatShare => Mathf.Clamp01(garrisonRetreatShare);
        public float GarrisonBackShare => Mathf.Clamp01(garrisonBackShare);
        public float GarrisonHealSharePerSec => Mathf.Max(0f, garrisonHealSharePerSec);

        // the feel of a blow in the sandbox (HitFx, the user 2026-12-13: «нет ощущения удара»)
        [SerializeField] private float combatCritChance = 0.1f, combatCritMultiplier = 2f, heroSwingArcDegrees = 140f, heroSwingKnockCells = 0.6f;
        [SerializeField] private int combatNumbersMax = 12, heroSwingEvery = 3, heroSwingTargets = 3, heroPierceTargets = 4;
        public float CombatCritChance => Mathf.Clamp01(combatCritChance);
        public float CombatCritMultiplier => Mathf.Max(1f, combatCritMultiplier);
        public int CombatNumbersMax => Mathf.Clamp(combatNumbersMax, 0, 40);
        public int HeroSwingEvery => Mathf.Max(0, heroSwingEvery);
        public int HeroSwingTargets => Mathf.Max(1, heroSwingTargets);
        public float HeroSwingArcDegrees => Mathf.Clamp(heroSwingArcDegrees, 10f, 360f);
        public float HeroSwingKnockCells => Mathf.Max(0f, heroSwingKnockCells);
        public int HeroPierceTargets => Mathf.Max(1, heroPierceTargets);
        public float SquadFormationSpacing => squadFormationSpacing;
        public float SquadScatterSpacing => squadScatterSpacing;
        public float SquadGuardPatrolCells => squadGuardPatrolCells;
        public float SquadGuardZoneCells => squadGuardZoneCells;
        public float SquadFollowCells => squadFollowCells;
        /// <summary>Coins to research ship level 2..5 (economy `ship_level_coins_N`).</summary>
        public int ShipLevelCoins(int level) => level >= 2 && level - 2 < shipLevelCoins.Length ? shipLevelCoins[level - 2] : 0;
        public float ShipLevelSeconds(int level) => level >= 2 && level - 2 < shipLevelSeconds.Length ? shipLevelSeconds[level - 2] : 60f;
        public int ShipMachinePlaces => shipMachinePlaces;
        public float RaidIntervalSeconds => raidIntervalSeconds;
        /// <summary>The sandbox's «Враги атакуют» notice comes at most this often (real seconds) for the whole town.</summary>
        public float AttackNoticeSeconds => attackNoticeSeconds;
        public int RaidBaseSize => raidBaseSize;
        public int RaidProgressPerExtraRaider => raidProgressPerExtraRaider;
        public int RaidMaxSize => raidMaxSize;
        public int RaidProgressPerOrcLevel => raidProgressPerOrcLevel;
        public int RaidMaxOrcLevel => raidMaxOrcLevel;
        public float RaidMinIntervalSeconds => raidMinIntervalSeconds;
        public int RaidProgressAtMinInterval => raidProgressAtMinInterval;
        public float TributeSeconds => tributeSeconds;
        public float RaidStuckSeconds => raidStuckSeconds;
        public float RaidHeavyShare => raidHeavyShare;
        public float RaidHeavyMult => raidHeavyMult;
        public float RaidHeavyRestSeconds => raidHeavyRestSeconds;
        public float RaidHallRetreatShare => raidHallRetreatShare;
        public int RaidSiegeSeats => raidSiegeSeats;
        public float RaidRamHealthMult => raidRamHealthMult;
        public float RaidRamDamageMult => raidRamDamageMult;
        public float RaidTowerHealthMult => raidTowerHealthMult;
        public float RaidSiegeSpeed => raidSiegeSpeed;
        public float RaidTowerStaySeconds => raidTowerStaySeconds;
        public float RaidTowerClimbGapSeconds => raidTowerClimbGapSeconds;
        public float ProgressPerBuildingLevel => progressPerBuildingLevel;
        public float ProgressPerCitizen => progressPerCitizen;
        public float ProgressPerSoldierLevel => progressPerSoldierLevel;
        public float ProgressPerDefencePoint => progressPerDefencePoint;
        public float ProgressPerProducedUnit => progressPerProducedUnit;
        public float SicknessBaseChancePerDay => sicknessBaseChancePerDay;
        public float SicknessHungerChancePerDay => sicknessHungerChancePerDay;
        public float SicknessThirstChancePerDay => sicknessThirstChancePerDay;
        public int SicknessDaysBeforeDeath => sicknessDaysBeforeDeath;
        public int HealPerHealerPerDay => healPerHealerPerDay;
        public float InfirmaryTreatSeconds => infirmaryTreatSeconds;
        public float InfirmaryWaitSeconds => infirmaryWaitSeconds;
        public float RemainsSicknessPerBody => remainsSicknessPerBody;
        public float RemainsNoticeShare => remainsNoticeShare;
        public int CemeteryDemolishCrystals => cemeteryDemolishCrystals;
        public float PlagueDeathShare => plagueDeathShare;
        public float PlagueWindowSeconds => plagueWindowSeconds;
        public int PlagueMinResidents => plagueMinResidents;
        public int PlagueMinDeaths => plagueMinDeaths;
        public int InfirmarySmallIsland => infirmarySmallIsland;
        public float InfirmaryWaitSmallSeconds => infirmaryWaitSmallSeconds;
        public float PlagueBannerShare => plagueBannerShare;
        public float PlagueCalmSeconds => plagueCalmSeconds;
        /// <summary>After the banner ended a plague: no plague breaks out anywhere for so long (the user, 2026-11-13: 7 minutes).</summary>
        public float PlagueShieldSeconds => plagueShieldSeconds;
        /// <summary>The main menu's village (2026-11-17, phones): how far its camera draws, and the haze that
        /// hides that edge (start, end), in metres.</summary>
        public float MenuFarClip => menuFarClip;
        public float MenuFogStart => menuFogStart;
        public float MenuFogEnd => menuFogEnd;
        /// <summary>The main menu's music: its loudness and its fade in (menu_music_volume, menu_music_fade_sec).</summary>
        public float MusicVolume => musicVolume;
        public float MusicFadeInSeconds => musicFadeInSeconds;
        public float MusicFadeOutSeconds => musicFadeOutSeconds;
        public float MusicPauseSeconds => musicPauseSeconds;
        public float MusicSwitchSeconds => musicSwitchSeconds;
        /// <summary>The main menu on the Low graphics tier: this share of the village's strolling folk.</summary>
        public float MenuLowFolkShare => menuLowFolkShare;
        /// <summary>«Свобода песочницы»: the raid wave's size x this at raid level 0..4 (0 = no raids).</summary>
        public float FreedomRaidSize(int level) => freedomRaidSize[Mathf.Clamp(level, 0, freedomRaidSize.Length - 1)];
        /// <summary>The time between raids x this at raid level 0..4.</summary>
        public float FreedomRaidInterval(int level) => freedomRaidInterval[Mathf.Clamp(level, 0, freedomRaidInterval.Length - 1)];
        /// <summary>The quiet start (no raids, no illness) in minutes, levels 0..3.</summary>
        public float FreedomQuietMinutes(int level) => freedomQuietMinutes[Mathf.Clamp(level, 0, freedomQuietMinutes.Length - 1)];
        /// <summary>The start chain's reward x this, levels 0..2 (few / normal / many).</summary>
        public float FreedomGoods(int level) => freedomGoods[Mathf.Clamp(level, 0, freedomGoods.Length - 1)];
        /// <summary>Building / research speed x this, levels 0..2.</summary>
        public float FreedomSpeed(int level) => freedomSpeed[Mathf.Clamp(level, 0, freedomSpeed.Length - 1)];
        /// <summary>The purchase's price in dollars (a stand-in until Google Play: product sandbox_freedom).</summary>
        public float FreedomUsd => freedomUsd;
        /// <summary>Sandbox: no fires and no illness for so long after the Town Hall is founded (the user, 2026-11-14: 10 minutes).</summary>
        public float HazardGraceSeconds => hazardGraceSeconds;
        /// <summary>Sandbox: the chance a day that a burnable building catches fire.</summary>
        public float FireChancePerDay => fireChancePerDay;
        /// <summary>Sandbox: the fire chance times this with no water (well, sea, river) within fire_water_cells.</summary>
        public float FireDryMultiplier => fireDryMultiplier;
        /// <summary>Sandbox: how near (cells) water must be to keep the fire chance down.</summary>
        public int FireWaterCells => fireWaterCells;
        /// <summary>Sandbox: how often a fire tries to jump to the burnable buildings touching it.</summary>
        public float FireSpreadEverySeconds => fireSpreadEverySeconds;
        /// <summary>A restored ruin cannot catch fire for so many seconds after it is built again.</summary>
        public float FireRestoreGraceSeconds => fireRestoreGraceSeconds;
        /// <summary>Sandbox: the chance of each try to set each touching neighbour alight.</summary>
        public float FireSpreadChance => fireSpreadChance;
        /// <summary>Sandbox: the share of max health a full-strength fire burns a second.</summary>
        public float FireHpSharePerSecond => fireHpSharePerSecond;
        /// <summary>Sandbox: a new fire strength (of 100).</summary>
        public float FireStartStrength => fireStartStrength;
        /// <summary>Sandbox: how much stronger a fire grows a second, to 100.</summary>
        public float FireGrowPerSecond => fireGrowPerSecond;
        /// <summary>Sandbox: the strength one bucket takes off a fire.</summary>
        public float FireBucket => fireBucket;
        /// <summary>Sandbox: the same with the big bucket (fire_bucket_big_level).</summary>
        public float FireBucketBig => fireBucketBig;
        /// <summary>Sandbox: the Fire Brigade level that brings the big bucket.</summary>
        public int FireBucketBigLevel => fireBucketBigLevel;
        /// <summary>Sandbox: the Fire Brigade level with a water barrel at the station (the first trip skips the water run).</summary>
        public int FireBarrelLevel => fireBarrelLevel;
        /// <summary>Sandbox: the Fire Brigade level whose firefighters run faster.</summary>
        public int FireFastLevel => fireFastLevel;
        /// <summary>Sandbox: how much faster.</summary>
        public float FireFastMultiplier => fireFastMultiplier;
        /// <summary>Sandbox: the Fire Brigade level that lowers the fire chance on its island.</summary>
        public int FirePreventLevel => firePreventLevel;
        /// <summary>Sandbox: the fire chance on that island times this.</summary>
        public float FirePreventMultiplier => firePreventMultiplier;
        /// <summary>Sandbox: seconds to fill a bucket.</summary>
        public float FireFillSeconds => fireFillSeconds;
        /// <summary>Sandbox: a fire under the storm rain grows and burns this much as fast.</summary>
        public float FireRainMultiplier => fireRainMultiplier;
        /// <summary>Sandbox: fire destroyed this share of the buildings within fire_banner_window_sec -- the banner.</summary>
        public float FireBannerShare => fireBannerShare;
        public int FireBannerMinBuildings => fireBannerMinBuildings;
        public int FireBannerMinBurnt => fireBannerMinBurnt;
        public int FireSmallIsland => fireSmallIsland;
        public float FireSmallIslandMultiplier => fireSmallIslandMult;
        public int StormFromHallLevel => stormFromHallLevel;
        /// <summary>Sandbox: the fire banner's compensation, a share of the burnt buildings' restore price (fire_comp_share).</summary>
        public float FireCompShare => fireCompShare;
        /// <summary>Invasion: the roar each wave comes out with (inv_roar_volume).</summary>
        public float InvasionRoarVolume => invasionRoarVolume;
        /// <summary>Sandbox: the window those losses count over.</summary>
        public float FireBannerWindowSeconds => fireBannerWindowSeconds;
        /// <summary>Sandbox: after the banner put the fires out, no fire starts for so long.</summary>
        public float FireShieldSeconds => fireShieldSeconds;
        /// <summary>Sandbox: crystals the banner asks to put every fire out.</summary>
        public int FireEndCrystals => fireEndCrystals;
        /// <summary>Sandbox: how often an idle resident may step into a building.</summary>
        public float VisitEverySeconds => visitEverySeconds;
        /// <summary>Sandbox: the shortest stay inside.</summary>
        public float VisitMinSeconds => visitMinSeconds;
        /// <summary>Sandbox: the longest stay inside.</summary>
        public float VisitMaxSeconds => visitMaxSeconds;
        /// <summary>Sandbox: how near a building must be for him to step in.</summary>
        public int VisitReachCells => visitReachCells;
        /// <summary>Sandbox: how many residents can be inside buildings at once.</summary>
        public int VisitMax => visitMax;
        /// <summary>Sandbox: from this Town Hall level orc raids bring torchbearers.</summary>
        public int TorchFromHallLevel => torchFromHallLevel;
        /// <summary>Sandbox: the fewest torchbearers in a raid.</summary>
        public int TorchMin => torchMin;
        /// <summary>Sandbox: the most torchbearers in a raid.</summary>
        public int TorchMax => torchMax;
        /// <summary>Sandbox: seconds a torchbearer needs to set a building alight.</summary>
        public float TorchLightSeconds => torchLightSeconds;
        /// <summary>Sandbox: the shortest time between thunderstorms.</summary>
        public float StormEveryMinSeconds => stormEveryMinSeconds;
        /// <summary>Sandbox: the longest time between thunderstorms.</summary>
        public float StormEveryMaxSeconds => stormEveryMaxSeconds;
        /// <summary>Sandbox: how long a storm takes to cross.</summary>
        public float StormCrossSeconds => stormCrossSeconds;
        /// <summary>Sandbox: the storm cloud radius (cells).</summary>
        public float StormRadiusCells => stormRadiusCells;
        /// <summary>Sandbox: the shortest time between lightning strikes.</summary>
        public float StrikeEveryMinSeconds => strikeEveryMinSeconds;
        /// <summary>Sandbox: the longest time between lightning strikes.</summary>
        public float StrikeEveryMaxSeconds => strikeEveryMaxSeconds;
        /// <summary>Sandbox: the chance a strike hits a building and sets it alight.</summary>
        public float StrikeChance => strikeChance;
        public int PlagueEndCrystals => plagueEndCrystals;
        public int PortalMaxHealth => portalMaxHealth;
        public int OrcTowerHealth => orcTowerHealth;
        public int OrcTowerDamage => orcTowerDamage;
        public float OrcTowerIntervalSeconds => orcTowerIntervalSeconds;
        public float OrcTowerRangeMeters => orcTowerRangeMeters;
        public int OrcTentHealth => orcTentHealth;
        public int OrcTotemHealth => orcTotemHealth;
        public int OrcGarrisonSize => orcGarrisonSize;
        /// <summary>The orc level from which waves and garrisons include throwers -- see OrcRaidManager.KindInGroup.</summary>
        public int RaidThrowerFromLevel => raidThrowerFromLevel;
        /// <summary>Every this-many-th orc of a wave or a garrison is a thrower.</summary>
        public int RaidThrowerEvery => raidThrowerEvery;
        /// <summary>The orc level from which a chief leads each wave.</summary>
        public int RaidChiefFromLevel => raidChiefFromLevel;
        public float OrcGarrisonRespawnSeconds => orcGarrisonRespawnSeconds;
        public float OrcGarrisonGuardRadiusMeters => orcGarrisonGuardRadiusMeters;
        public int PortalHealthAt(int level) => AtLevel(portalHealthByLevel, level);
        public int OrcTowerHealthAt(int level) => AtLevel(orcTowerHealthByLevel, level);
        public int OrcTowerDamageAt(int level) => AtLevel(orcTowerDamageByLevel, level);
        public float OrcTowerRangeAt(int level) => AtLevel(orcTowerRangeByLevel, level);
        public int OrcGateTowerHealth => orcGateTowerHealth;
        public int OrcGateTowerDamage => orcGateTowerDamage;
        public float OrcGateTowerRangeMeters => orcGateTowerRangeMeters;
        public int OrcPalisadeHealthAt(int level) => AtLevel(orcPalisadeHealthByLevel, level);
        public int OrcGateHealthAt(int level) => AtLevel(orcGateHealthByLevel, level);
        public int OrcTotemHealthAt(int level) => AtLevel(orcTotemHealthByLevel, level);
        public int OrcStorehouseHealthAt(int level) => AtLevel(orcStorehouseHealthByLevel, level);
        public int OrcBrutePitHealth => orcBrutePitHealth;
        public int OrcThrowerRangeHealth => orcThrowerRangeHealth;
        public int OrcCampLevel2Score => orcCampLevel2Score;
        public int OrcCampLevel3Score => orcCampLevel3Score;
        public int OrcCampLevelScorePerRank => orcCampLevelScorePerRank;
        public int OrcCampLootCoins => orcCampLootCoins;
        public int OrcCampLootWood => orcCampLootWood;
        public int OrcCampLootStone => orcCampLootStone;
        public float OrcCampBreatherSeconds => orcCampBreatherSeconds;
        public int MainPortalHealth => mainPortalHealth;
        public int OrcMainWallHealth => orcMainWallHealth;
        public int OrcMainGateHealth => orcMainGateHealth;
        public int OrcMainGateDamage => orcMainGateDamage;
        public float OrcMainGateRangeMeters => orcMainGateRangeMeters;
        public int OrcMainTowerHealth => orcMainTowerHealth;
        public int OrcMainTowerDamage => orcMainTowerDamage;
        public float OrcMainTowerRangeMeters => orcMainTowerRangeMeters;
        public int OrcMainTotemHealth => orcMainTotemHealth;
        public int OrcMainStorehouseHealth => orcMainStorehouseHealth;
        public int OrcMainSpawnerHealth => orcMainSpawnerHealth;
        public int OrcChiefHouseHealth => orcChiefHouseHealth;
        public float OrcChiefRespawnSeconds => orcChiefRespawnSeconds;
        public int OrcCageHealthAt(int level) => AtLevel(orcCageHealthByLevel, level);
        public int OrcMainCageHealth => orcMainCageHealth;
        public int OrcCagePrisonersAt(int level) => AtLevel(orcCagePrisonersByLevel, level);
        public int OrcMainCagePrisoners => orcMainCagePrisoners;
        public int PrisonerHealth => prisonerHealth;
        public float PrisonerWalkSpeed => prisonerWalkSpeed;
        public int OrcMainTreasuryHealth => orcMainTreasuryHealth;
        public float TownHallMinDistanceToOrcs => townHallMinDistanceToOrcs;
        public int OrcTreasuryLootCoins => orcTreasuryLootCoins;
        public int OrcTreasuryLootIronBars => orcTreasuryLootIronBars;
        public int OrcTreasuryLootCopperBars => orcTreasuryLootCopperBars;

        private static T AtLevel<T>(T[] byLevel, int level)
        {
            if (byLevel == null || byLevel.Length == 0) return default;
            return byLevel[Mathf.Clamp(level, 1, byLevel.Length) - 1];
        }
        public int PortalCount => portalCount;
        public float PortalDistanceFromTownHallMeters => portalDistanceFromTownHallMeters;
        public float PortalDistanceStepMeters => portalDistanceStepMeters;
        public float DefenceAttackIntervalSeconds => defenceAttackIntervalSeconds;
        public float DefenceAttackRangeMeters => defenceAttackRangeMeters;
        public float CastleAttackRangeMultiplier => castleAttackRangeMultiplier;
        public float DayLengthSeconds => dayLengthSeconds;
        public float CombatSfxVolume => combatSfxVolume;
        /// <summary>The building sounds' loudness: a building put down, an upgrade done (build_sfx_volume).</summary>
        public float BuildSfxVolume => buildSfxVolume;
        public float CombatSfxHearRange => combatSfxHearRange;
        public float CombatSfxGapSeconds => combatSfxGapSeconds;
        public float CombatSfxHitShare => combatSfxHitShare;
        public int CombatSfxVoices => combatSfxVoices;
        public float UiClickVolume => uiClickVolume;
        public float CoinsPerCitizenPerDay => coinsPerCitizenPerDay;
        public float TaxHouseBonusPerLevel => taxHouseBonusPerLevel;
        public float DecorCoinsCapPerResident => decorCoinsCapPerResident;
        public float DecorGiftSeconds => decorGiftSeconds;
        public float DecorGiftBonusRef => decorGiftBonusRef;
        public float DecorGiftMinSeconds => decorGiftMinSeconds;
        public float DecorGiftCoinsBase => decorGiftCoinsBase;
        public float DecorGiftCoinsPerBonus => decorGiftCoinsPerBonus;
        public float DecorGiftCrystalChance => decorGiftCrystalChance;
        public int DecorGiftCrystals => decorGiftCrystals;
        /// <summary>Health a second one builder mends for free, by his Builder's House's level (1..5).</summary>
        public float BuilderRepairHpSec(int level) =>
            builderRepairHpSec == null || builderRepairHpSec.Length == 0 ? 5f : builderRepairHpSec[Mathf.Clamp(level, 1, builderRepairHpSec.Length) - 1];
        /// <summary>How near (cells, from the building's edge) a builder stands to mend.</summary>
        public float BuilderReachCells => builderReachCells;
        /// <summary>A builder keeps off a building with an enemy this near (cells).</summary>
        public float BuilderEnemyCells => builderEnemyCells;
        public int IslePortalHealth => Mathf.Max(1, islePortalHealth);
        public float IslePortalTowerCells => islePortalTowerCells;
        public float IslePortalGuardCells => islePortalGuardCells;
        public int IslePortalLootCoins => islePortalLootCoins;
        public int IslePortalLootWood => islePortalLootWood;
        public int IslePortalLootStone => islePortalLootStone;
        public int IslePortalLootCrystals => islePortalLootCrystals;
        /// <summary>A builder's walk, cells a second.</summary>
        public float BuilderWalkSpeed => builderWalkSpeed;
        public int IslandStartRocks => islandStartRocks;
        public float RockRespawnSeconds => rockRespawnSeconds;
        public float RockRespawnShare => rockRespawnShare;
        public int TutorialRewardCrystals => tutorialRewardCrystals;
        public float TutorialOfferWindowSeconds => tutorialOfferWindowSeconds;
        public float TutorialOfferHallSeconds => tutorialOfferHallSeconds;
        public float TutorialOfferStallSeconds => tutorialOfferStallSeconds;
        /// <summary>The tutorial offer: from this game day on, a player with nothing of their own built (only the start chain) is offered it.</summary>
        public int TutorialOfferDay => tutorialOfferDay;
        public float TutorialOfferIdleSeconds => tutorialOfferIdleSeconds;
        public float TutorialOfferRaidSeconds => tutorialOfferRaidSeconds;
        public int TutorialOfferLowResource => tutorialOfferLowResource;
        public float TutorialOfferNoGainSeconds => tutorialOfferNoGainSeconds;
        public int TutorialOfferMaxDeclines => tutorialOfferMaxDeclines;
        public float ShopSlotSeconds => shopSlotSeconds;
        public float ShopSlotStaggerSeconds => shopSlotStaggerSeconds;
        public float ShopBonusChance => shopBonusChance;
        public float ShopBonusMinSeconds => shopBonusMinSeconds;
        public float ShopNoticeSeconds => shopNoticeSeconds;
        /// <summary>A top-bar chip's info panel closes by itself after this (ui_info_close_sec; the user, 2026-11-22: 7).</summary>
        public float UiInfoCloseSeconds => uiInfoCloseSeconds;
        public float ShopStarterDelaySeconds => shopStarterDelaySeconds;
        public float ShopAdStubSeconds => shopAdStubSeconds;
        public int BoosterSlots => Mathf.Max(1, boosterSlots);
        public float BoosterSlotRechargeSeconds => Mathf.Max(1f, boosterSlotRechargeSeconds);
        /// <summary>Every this many real seconds the shop's untaken places get new boosters; 0 = never.</summary>
        public float BoosterSlotRerollSeconds => Mathf.Max(0f, boosterSlotRerollSeconds);
        public float HintFadeSeconds => Mathf.Max(1f, hintFadeSeconds);
        public float HintRepeatSeconds => hintRepeatSeconds;
        public float HintGraceSeconds => hintGraceSeconds;
        public int HintIgnoreLimit => Mathf.Max(1, hintIgnoreLimit);
        public float HintShopOfferSeconds => hintShopOfferSeconds;
        public int HintRepairDamaged => Mathf.Max(1, hintRepairDamaged);
        public float HintLongBuildSeconds => hintLongBuildSeconds;
        public float HintLongResearchSeconds => hintLongResearchSeconds;
        public int HintSettlersLeft => Mathf.Max(1, hintSettlersLeft);
        public int HintSettlersFree => Mathf.Max(1, hintSettlersFree);
        public int HintCoinsBelow => hintCoinsBelow;
        public int HintResourceBelow => hintResourceBelow;
        public int HintWorkersMin => hintWorkersMin;
        /// <summary>Боевой дух: a raider this close to the Town Hall has landed on the town's island (cells).</summary>
        public float HintRaidNearCells => hintRaidNearCells;
        public float ShopTimerWarnSeconds => shopTimerWarnSeconds;
        public float ShopCrystalUsd => shopCrystalUsd;
        public float ShopAdCrystalsBase => shopAdCrystalsBase;
        public float ShopAdMaxAds => shopAdMaxAds;
        /// <summary>A resource's worth in crystals per 10 pieces (0 if the sheet has none).</summary>
        public float ShopPrice10(Resources.ResourceType type)
        {
            var i = (int)type;
            return shopPrice10 != null && i >= 0 && i < shopPrice10.Length ? shopPrice10[i] : 0f;
        }
        public float LoadingSecondsEnter => loadingSecondsEnter;
        public float LoadingSecondsExit => loadingSecondsExit;
        public float LoadingSecondsCampaignMap => loadingSecondsCampaignMap;
        public int ArchipelagoStartSeed => archipelagoStartSeed;
        public float TutorialBuildSeconds => tutorialBuildSeconds;
        public int TutorialStartPeople => tutorialStartPeople;
        public float TutorialKingHealBelow => tutorialKingHealBelow;
        /// <summary>Campaign mission 2's numbers (m2_*: Campaign.CityDefenceMode).</summary>
        public CityDefenceBalance CityDefence => cityDefence ??= new CityDefenceBalance();
        /// <summary>Campaign mission 3b «Клетка»'s numbers (m3_*: Campaign.CityDefenceMode.Escort.cs).</summary>
        public EscortBalance Escort => escort ??= new EscortBalance();
        public float TutorialOrcDamageMult => tutorialOrcDamageMult;
        public int TutorialRaidOrcs => tutorialRaidOrcs;
        public int TutorialPeopleCap => tutorialPeopleCap;
        public int AnalyticsSnapshotDays => Mathf.Max(1, analyticsSnapshotDays);

        /// <summary>The tutorial's portal falls to the King alone in about this many seconds (economy/tutorial `tutorial_portal_sec`; the user, 2026-11-06: ~7).</summary>
        public float TutorialPortalSeconds => tutorialPortalSeconds;

        /// <summary>The tutorial's Town Hall zone is this many times its drawn size, cleared of trees and boulders (tutorial `tutorial_zone_scale`; the user, 2026-12-05).</summary>
        public float TutorialZoneScale => tutorialZoneScale;

        /// <summary>The tutorial's Hovel brings a person in this many seconds (`tutorial_birth_sec`; the user, 2026-11-06: 7).</summary>
        public float TutorialBirthSeconds => tutorialBirthSeconds;

        /// <summary>Orcs on guard on the tutorial's orc island (`tutorial_orc_guards`; the user, 2026-11-06: at least 3).</summary>
        public int TutorialOrcGuards => tutorialOrcGuards;
        public float TutorialOrcHealthMult => tutorialOrcHealthMult;
        public float TutorialGatherSeconds => tutorialGatherSeconds;
        public float TutorialPersonZoom => tutorialPersonZoom;
        public int TutorialFishShoals => tutorialFishShoals;
        public float TutorialPeopleHintSeconds => tutorialPeopleHintSeconds;
        public float TutorialBlinkSeconds => tutorialBlinkSeconds;
        public float HintSeconds => hintSeconds;
        public float HintBlinkSeconds => hintBlinkSeconds;

        /// <summary>The rate-us window's events (rateus_ev_&lt;key&gt; on the sheet, 1 = on): ids, not words.</summary>
        public static readonly string[] RateUsEvents =
        {
            "raid_repelled", "research", "building_l3", "first_building", "sea_cache", "ship", "town_hall_level", "lab_level",
            "people", "hero_bought", "hero_level", "orc_camp", "bot_peace", "bot_destroyed", "orc_portal", "victory",
            "dungeon_boss", "campaign_mission", "invasion_record", "day2", "day7", "daily_big",
        };
        public bool RateUsEventOn(string key) => !rateUsEventsOff.Contains(key);
        public float RateUsFirstMinutes => rateUsFirstMinutes;
        public float RateUsGapMinutes => rateUsGapMinutes;
        public float RateUsRatedSessionMinutes => rateUsRatedSessionMinutes;
        public float RateUsFallbackMinutes => rateUsFallbackMinutes;
        public float RateUsDelaySeconds => rateUsDelaySeconds;
        public float RateUsWaitSeconds => rateUsWaitSeconds;
        public int[] RateUsPeopleSteps => rateUsPeopleSteps;
        public int[] DailyBonusCrystals => dailyBonusCrystals;
        public float DailyBonusAdMultiplier => dailyBonusAdMultiplier;
        /// <summary>The first login reward ever (daily_bonus_first).</summary>
        public int DailyBonusFirst => dailyBonusFirst;
        public float DevGiftCheckSeconds => devGiftCheckSeconds;
        public float DevGiftHoldSeconds => devGiftHoldSeconds;
        public float DevGiftGapSeconds => devGiftGapSeconds;
        public int DevGiftMaxPerWorld => devGiftMaxPerWorld;
        public int DevGiftLowResource => devGiftLowResource;
        public int DevGiftWood => devGiftWood;
        public int DevGiftStone => devGiftStone;
        public int DevGiftFood => devGiftFood;
        public int DevGiftCoins => devGiftCoins;
        public int DevGiftCrystals => devGiftCrystals;
        /// <summary>Rate-us: no window during a plague or a fire and this long after it (rateus_after_hazard_sec).</summary>
        public float RateUsAfterHazardSeconds => rateUsAfterHazardSeconds;
        /// <summary>Rate-us: the window over which buildings lost to enemies are counted (rateus_loss_window_sec).</summary>
        public float RateUsLossWindowSeconds => rateUsLossWindowSeconds;
        /// <summary>Rate-us: the share of the town's buildings lost in that window that keeps it off (rateus_loss_share).</summary>
        public float RateUsLossShare => rateUsLossShare;

        /// <summary>The tutorial's camera goes to the orcs this long after the soldier is hired (`tutorial_raid_camera_sec`; the user, 2026-11-06: 3).</summary>
        public float TutorialRaidCameraSeconds => tutorialRaidCameraSeconds;

        /// <summary>Seconds from the last portal's fall to the victory panel (economy `victory_delay_sec`; the user, 2026-11-06: 3).</summary>
        public float VictoryDelaySeconds => victoryDelaySeconds;
        public int WallWalkFromLevel => wallWalkFromLevel;
        public float WallRangeBonusCells => wallRangeBonusCells;
        public float WallSeekRadiusCells => wallSeekRadiusCells;
        public float WallClimbSeconds => wallClimbSeconds;

        /// <summary>The share of his health a fighter loses jumping off a wall with no stair (economy `wall_jump_health_share`; the user, 2026-11-05: 30%).</summary>
        public float WallJumpHealthShare => wallJumpHealthShare;

        /// <summary>How high a docked siege tower's gangway runs over a low fence (economy `siege_gangway_height`, world units above the ground).</summary>
        public float SiegeGangwayHeight => siegeGangwayHeight;
        public int MoatResearchCrystals => moatResearchCrystals;
        public float MoatSpeedMultiplier => moatSpeedMultiplier;
        /// <summary>How deep (world units) a figure wading the moat sinks: at least to the knee (the user, 2026-11-03).</summary>
        public float MoatWadeDepth => moatWadeDepth;
        /// <summary>How high (world units) a bridge's or drawbridge's deck stands: the figures crossing walk on it.</summary>
        public float BridgeDeckHeight => bridgeDeckHeight;
        /// <summary>The bot kingdom's relations scale (-100..100, the user 2026-11-03): where a new game starts it.</summary>
        public float BotRelationsStart => botRelationsStart;
        /// <summary>The relations Trade needs.</summary>
        public float BotTradeMinScore => botTradeMinScore;
        /// <summary>What declaring war costs on the scale.</summary>
        public float BotWarDeclareScoreLoss => botWarDeclareScoreLoss;
        /// <summary>How far the scale creeps back towards 0 in a day.</summary>
        public float DiplomacyRelationsFallPerDay => diplomacyRelationsFallPerDay;
        /// <summary>The gift to the neighbour: 0 small, 1 medium, 2 large.</summary>
        public int DiplomacyGiftCoins(int size) => diplomacyGiftCoins[Mathf.Clamp(size, 0, 2)];
        public int DiplomacyGiftRelations(int size) => diplomacyGiftRelations[Mathf.Clamp(size, 0, 2)];
        public float DiplomacyHelpEveryDays => diplomacyHelpEveryDays;
        public int DiplomacyHelpSendRelations => diplomacyHelpSendRelations;
        public int DiplomacyHelpRefuseRelations => diplomacyHelpRefuseRelations;
        public float DiplomacyBotGiftMinScore => diplomacyBotGiftMinScore;
        public float DiplomacyBotGiftChanceAtMin => diplomacyBotGiftChanceAtMin;
        public float DiplomacyBotGiftChanceAtMax => diplomacyBotGiftChanceAtMax;
        public int DiplomacyBotGiftItems => diplomacyBotGiftItems;
        public float DiplomacyBotGiftPerLevel => diplomacyBotGiftPerLevel;
        public float DiplomacyWarChanceAtMinus100 => diplomacyWarChanceAtMinus100;
        public float DiplomacyEdgeScore => diplomacyEdgeScore;
        public int DiplomacyTradeOffers => diplomacyTradeOffers;
        public int DiplomacyTradeDeals => diplomacyTradeDeals;
        public float DiplomacyTradeRefreshSeconds => diplomacyTradeRefreshSeconds;
        public int DiplomacyTradeRefreshCrystals => diplomacyTradeRefreshCrystals;
        public float DiplomacyTradeBonusPerLevel => diplomacyTradeBonusPerLevel;
        public int DiplomacyHallRazedCrystals => diplomacyHallRazedCrystals;
        /// <summary>How long the bot's castle must be clear of orcs before it rebuilds what a raid destroyed (the user, 2026-11-03).</summary>
        public float BotRebuildCalmSeconds => botRebuildCalmSeconds;
        /// <summary>The bot raises its ruins after every this many orc raids on it (the user, 2026-11-06: every third).</summary>
        public int BotRebuildEveryRaids => Mathf.Max(1, botRebuildEveryRaids);
        /// <summary>How far round the bot's castle an orc still counts as its raid.</summary>
        public float BotCalmRadiusCells => botCalmRadiusCells;
        /// <summary>The bot's garrison (the user, 2026-11-03): how long a fallen soldier takes to come back while its Town Hall stands.</summary>
        public float BotGarrisonRespawnSeconds => botGarrisonRespawnSeconds;
        /// <summary>Patrols on the avenues (up to 4), and men in each.</summary>
        public int BotGarrisonPatrols => botGarrisonPatrols;
        public int BotGarrisonPatrolSize => botGarrisonPatrolSize;
        /// <summary>Archers on the walls.</summary>
        public int BotGarrisonArchers => botGarrisonArchers;
        /// <summary>The level whose stats the garrison fights with.</summary>
        public int BotGarrisonLevel => botGarrisonLevel;
        /// <summary>The orcs' raids on the bot's castle (the user, 2026-11-03: massive, for show): the first after this long, then every interval; how many orcs, of which level (0 orcs: none).</summary>
        public float BotRaidFirstSeconds => botRaidFirstSeconds;
        public float BotRaidIntervalSeconds => botRaidIntervalSeconds;
        public int BotRaidSize => botRaidSize;
        public int BotRaidLevel => botRaidLevel;
        public float BotWarRaidFirstSeconds => botWarRaidFirstSeconds;
        public float BotWarRaidIntervalSeconds => botWarRaidIntervalSeconds;
        public int BotWarLevel => botWarLevel;

        /// <summary>One row of the bot's raid waves (the botwaves tab): `count` units of `unit` (an OrcKind sheet id) at `level` in wave `wave`.</summary>
        [System.Serializable]
        public class BotWaveRow
        {
            public int wave;
            public string unit;
            public int count;
            public int level;
        }

        [SerializeField] private List<BotWaveRow> botWaves = new List<BotWaveRow>();

        /// <summary>One row of the diplomacy tables (the sheet tab «Зал дипломатии: таблицы», the user 2026-11-17):
        /// kind help (the neighbour asks `amount` of `resource`; its words are #diplomacy_ask_&lt;id&gt;), botgift (the
        /// neighbour gives `amount` of `resource`) or trade (the player gives `amount` of `resource` for `getAmount`
        /// of `get`). minHall = from which Diplomacy Hall level it can come up; weight = how often; rare = «РЕДКОЕ».
        /// A resource is a ResourceType name or Crystals.</summary>
        [System.Serializable]
        public class DiplomacyRow
        {
            public string kind, id, resource, get;
            public int amount, getAmount, minHall = 1;
            public float weight = 1f;
            public bool rare;
        }

        [SerializeField] private List<DiplomacyRow> diplomacyRows = new List<DiplomacyRow>();

        public IReadOnlyList<DiplomacyRow> DiplomacyRows => diplomacyRows;

        public void EditorSetDiplomacyRows(List<DiplomacyRow> rows) => diplomacyRows = rows ?? new List<DiplomacyRow>();

        /// <summary>
        /// One row of the storage tab (storage.csv, the user 2026-11-17): how much of EACH of `resources` one
        /// `building` holds at levels 1-5 (the sandbox's stores; Resources.StoreLedger).
        /// </summary>
        [System.Serializable]
        public class StoreCapRow
        {
            public string building;
            public List<ResourceType> resources = new List<ResourceType>();
            public int[] caps = new int[5];
        }

        [SerializeField] private List<StoreCapRow> storeCapRows = new List<StoreCapRow>();

        public IReadOnlyList<StoreCapRow> StoreCapRows => storeCapRows;

        public void EditorSetStoreCapRows(List<StoreCapRow> rows) => storeCapRows = rows ?? new List<StoreCapRow>();

        /// <summary>One wave of campaign mission 2 (the m2waves tab, the user 2026-11-12): who comes, at what level,
        /// and the pause after the wave before it is beaten. Each kind's count is set PER ROAD (the user, 2026-11-13):
        /// index 0 = the west road, 1 = the north, 2 = the east (the order of Mission2Town.json's lanes).</summary>
        [System.Serializable]
        public class M2WaveRow
        {
            public int part, wave, level;
            public int[] raiders = new int[3], brutes = new int[3], throwers = new int[3], rams = new int[3], towers = new int[3];
            public float pause;
        }

        [SerializeField] private List<M2WaveRow> m2Waves = new List<M2WaveRow>();

        /// <summary>One sandbox orc raid (the orcwaves tab, the user 2026-11-22): the wait before it sails, who comes,
        /// at what level, and the tribute that buys it off (up to five resources, never crystals).</summary>
        [System.Serializable]
        public class OrcWaveRow
        {
            public int wave, raiders, throwers, brutes, chiefs, rams, towers, level = 1;
            public float delay;
            public List<CityBuilder.Resources.ResourceAmount> tribute = new List<CityBuilder.Resources.ResourceAmount>();
        }

        [SerializeField] private List<OrcWaveRow> orcWaves = new List<OrcWaveRow>();

        /// <summary>The table's waves, in order.</summary>
        public IReadOnlyList<OrcWaveRow> OrcWaves => orcWaves;

        /// <summary>Raid number `wave` (1 = the first); past the table's last row, the last again. Null when the table is empty.</summary>
        public OrcWaveRow OrcWave(int wave)
        {
            OrcWaveRow last = null, hit = null;
            foreach (var row in orcWaves)
            {
                if (last == null || row.wave > last.wave) last = row;
                if (row.wave == wave) hit = row;
            }
            return hit ?? last;
        }

        /// <summary>One wave of the sandbox's island portals (the portalwaves tab, the user 2026-12-09): the wait before it comes
        /// (wave 1: after the portal woke; later: after the last orc of the wave before died or went home), who comes, at what level.</summary>
        [System.Serializable]
        public class IslePortalWaveRow
        {
            public int wave, raiders, throwers, brutes, chiefs, level = 1;
            public float delay;
        }

        /// <summary>One island portal's guard (the portalguards tab, the user 2026-12-09): towers round it and orcs standing by it.
        /// There are as many portals as rows.</summary>
        [System.Serializable]
        public class IslePortalGuardRow
        {
            public int guard, towers, towerLevel = 1, raiders, throwers, brutes, chiefs, level = 1;
        }

        [SerializeField] private List<IslePortalWaveRow> islePortalWaves = new List<IslePortalWaveRow>();
        [SerializeField] private List<IslePortalGuardRow> islePortalGuards = new List<IslePortalGuardRow>();

        /// <summary>The island portals' guards, one per portal, in order.</summary>
        public IReadOnlyList<IslePortalGuardRow> IslePortalGuards => islePortalGuards;

        /// <summary>Island-portal wave `wave` (1 = the first since it woke); past the last row, the last. Null when the tab is empty.</summary>
        public IslePortalWaveRow IslePortalWave(int wave)
        {
            IslePortalWaveRow last = null, hit = null;
            foreach (var row in islePortalWaves)
            {
                if (last == null || row.wave > last.wave) last = row;
                if (row.wave == wave) hit = row;
            }
            return hit ?? last;
        }

        /// <summary>One task of the piggy bank (the piggytasks tab, the user 2026-11-16): what is counted (`kind`, a word
        /// Core/PiggyTasks knows), how many, the crystals it puts in the piggy, easy/medium/hard, where it counts (`mode`).</summary>
        [System.Serializable]
        public class PiggyTask
        {
            public string id, kind, difficulty, mode;
            public int target, reward;
        }

        [SerializeField] private List<PiggyTask> piggyTasks = new List<PiggyTask>();

        /// <summary>The piggy bank's tasks as the sheet has them.</summary>
        public IReadOnlyList<PiggyTask> PiggyTasks => piggyTasks;

        /// <summary>
        /// One item of the main menu's «Новости» (the sheet's tab «Новости», the user 2026-11-17): its number (bigger =
        /// newer, and the key the device remembers it by), the building/resource pictures under its text and its
        /// reward. Its title and text are localization keys `#news_&lt;number&gt;_title` / `_text`.
        /// </summary>
        [System.Serializable]
        public class NewsItem
        {
            public int number;
            public List<Sprite> icons = new List<Sprite>();
            public List<NewsReward> rewards = new List<NewsReward>();
        }

        /// <summary>A news reward: `crystal` (id empty) or `booster` with the booster's id; how many.</summary>
        [System.Serializable]
        public class NewsReward
        {
            public string kind, id;
            public int amount;
        }

        [SerializeField] private List<NewsItem> news = new List<NewsItem>();
        // how many of the newest the window lists; the play time after which it opens by itself (news_*)
        [SerializeField] private int newsShownCount = 10;
        [SerializeField] private float newsAutoOpenHours = 6f;

        /// <summary>The news, newest (biggest number) first.</summary>
        public IReadOnlyList<NewsItem> News => news;
        public int NewsShownCount => newsShownCount;
        public float NewsAutoOpenHours => newsAutoOpenHours;
        public void EditorSetNews(List<NewsItem> rows) => news = rows ?? new List<NewsItem>();

        public PiggyTask FindPiggyTask(string id)
        {
            foreach (var t in piggyTasks) if (t.id == id) return t;
            return null;
        }

        /// <summary>Wave `wave` (1 = the first) of part `part`; past the last row of the part, the last again. Null when the part has none.</summary>
        public IReadOnlyList<M2WaveRow> M2Waves => m2Waves;

        public M2WaveRow M2Wave(int part, int wave)
        {
            M2WaveRow last = null, hit = null;
            foreach (var row in m2Waves)
            {
                if (row.part != part) continue;
                if (last == null || row.wave > last.wave) last = row;
                if (row.wave == wave) hit = row;
            }
            return hit ?? last;
        }

        /// <summary>The waves' rows as the sheet has them.</summary>
        public IReadOnlyList<BotWaveRow> BotWaves => botWaves;

        /// <summary>
        /// The rows of the raid number `wave` (1 = the first); past the last wave in the table, the
        /// last one again (the user, 2026-11-04). Empty when the table is.
        /// </summary>
        public List<BotWaveRow> BotWave(int wave)
        {
            var last = 0;
            foreach (var row in botWaves) last = Mathf.Max(last, row.wave);
            var pick = Mathf.Min(Mathf.Max(1, wave), last);
            var rows = new List<BotWaveRow>();
            foreach (var row in botWaves)
                if (row.wave == pick && row.count > 0) rows.Add(row);
            return rows;
        }

#if UNITY_EDITOR
        /// <summary>The importer's way in (BalanceImporter, the botwaves tab).</summary>
        public void EditorSetBotWaves(List<BotWaveRow> rows) => botWaves = rows ?? new List<BotWaveRow>();
        public void EditorSetM2Waves(List<M2WaveRow> rows) => m2Waves = rows ?? new List<M2WaveRow>();
        public void EditorSetOrcWaves(List<OrcWaveRow> rows) => orcWaves = rows ?? new List<OrcWaveRow>();
        public void EditorSetIslePortals(List<IslePortalWaveRow> waves, List<IslePortalGuardRow> guards)
        {
            islePortalWaves = waves ?? new List<IslePortalWaveRow>();
            islePortalGuards = guards ?? new List<IslePortalGuardRow>();
        }
        public void EditorSetPiggyTasks(List<PiggyTask> rows) => piggyTasks = rows ?? new List<PiggyTask>();
        public void EditorSetTd(IDictionary<string, float> values)
        {
            var keys = new List<string>(values.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            tdKeys = keys.ToArray();
            tdValues = new float[keys.Count];
            for (var i = 0; i < keys.Count; i++) tdValues[i] = values[keys[i]];
            _td = null;
        }
#endif

        // the tower-defence mini-game's own tab «Мини-игра: оборона башнями» (minigametd.csv; the user, 2026-12-10: the
        // whole mode lives on its own sheet tab), every number of it by key -- see MiniGames/TdRules
        [SerializeField] private string[] tdKeys = new string[0];
        [SerializeField] private float[] tdValues = new float[0];
        private Dictionary<string, float> _td;

        /// <summary>A number of the tower-defence mini-game by its key (td_*). A missing key is an error and reads 0.</summary>
        public float Td(string key)
        {
            if (_td == null)
            {
                _td = new Dictionary<string, float>();
                for (var i = 0; i < tdKeys.Length && i < tdValues.Length; i++) _td[tdKeys[i]] = tdValues[i];
            }
            if (_td.TryGetValue(key, out var v)) return v;
            Debug.LogError($"[BalanceConfig] the mini-game tab has no key {key}");
            return 0f;
        }

        /// <summary>One good inside an offer bundle: a ResourceType name or `Crystals`, and how many.</summary>
        [System.Serializable]
        public class OfferGood
        {
            public string resource;
            public int amount;
        }

        /// <summary>
        /// One bundle of the «Наборы» tab on one level (the user, 2026-11-11): `kind` is `normal`
        /// (resources for crystals or an ad), `bonus` (the free «Подарок короля»), `starter` (the first
        /// game's free gift, once per account), `ad_crystals` (crystals for an ad) or `paid_crystals`
        /// (crystals for money). Offered to a player whose level is in levelFrom..levelTo.
        /// </summary>
        [System.Serializable]
        public class OfferBundle
        {
            public string id;
            /// <summary>The localization key of its name (#bundle_&lt;the sheet row's id&gt;, the same on every level).</summary>
            public string nameKey;
            public string kind;
            public float weight;
            public int levelFrom;
            public int levelTo;
            public List<OfferGood> goods = new List<OfferGood>();
            public int priceCrystals;
            /// <summary>paid_crystals only: the price in US dollars, the base tier (the game will show Google Play's price).</summary>
            public float priceUsd;
            /// <summary>What it is worth in ads (the sheet's lN_ads formula from «Цены ресурсов»); over shop_ad_max_ads -> crystals only.</summary>
            public float ads;
        }

        /// <summary>One row of «Наборы: уровни»: the player is at `level` once the lab and the citizens reach these.</summary>
        [System.Serializable]
        public class OfferLevel
        {
            public int level;
            public int labFrom;
            public int citizensFrom;
        }

        /// <summary>
        /// One booster of the «Песочница (Лавка): Бустеры» tab (the user, 2026-11-12): what it does is the
        /// code's (Shop.Boosters, by id); its strength, time, price and whether an ad gets it are the sheet's.
        /// </summary>
        [System.Serializable]
        public class BoosterDef
        {
            public string id;
            /// <summary>#booster_&lt;id&gt; (name) and #booster_desc_&lt;id&gt; (what it does, {0} = its strength), from the tab's own columns.</summary>
            public string nameKey;
            public string descKey;
            public float effect;
            /// <summary>0 = at once (Ремонт, Новосёлы).</summary>
            public float durationSeconds;
            public int priceCrystals;
            public bool ad;
        }

        [SerializeField] private List<BoosterDef> boosters = new List<BoosterDef>();
        public IReadOnlyList<BoosterDef> Boosters => boosters;

        public BoosterDef Booster(string id)
        {
            for (var i = 0; i < boosters.Count; i++)
                if (boosters[i].id == id) return boosters[i];
            return null;
        }

#if UNITY_EDITOR
        public void EditorSetBoosters(List<BoosterDef> list) => boosters = list ?? new List<BoosterDef>();
#endif

        [SerializeField] private List<OfferBundle> offerBundles = new List<OfferBundle>();
        [SerializeField] private List<OfferLevel> offerLevels = new List<OfferLevel>();
        public IReadOnlyList<OfferBundle> OfferBundles => offerBundles;
        public IReadOnlyList<OfferLevel> OfferLevels => offerLevels;

#if UNITY_EDITOR
        /// <summary>The importer's way in (BalanceImporter, the «Наборы» tabs).</summary>
        public void EditorSetOffers(List<OfferBundle> bundles, List<OfferLevel> levels)
        {
            offerBundles = bundles ?? new List<OfferBundle>();
            offerLevels = levels ?? new List<OfferLevel>();
        }
#endif
        public int BotWarEscorts => botWarEscorts;
        public float BotWarGuardRadiusCells => botWarGuardRadiusCells;
        public int BotWarContributionBase => botWarContributionBase;
        public int BotWarContributionPerWave => botWarContributionPerWave;
        public float BotWarContributionHallDiscount => botWarContributionHallDiscount;
        public int BotWarCoinsPerCrystal => botWarCoinsPerCrystal;
        public int BotWarContributionPerBuilding => botWarContributionPerBuilding;
        public int BotWarContributionMin => botWarContributionMin;
        public int BotWarStartWaveStep => botWarStartWaveStep;
        public float MoatPathCost => moatPathCost;
        public float DrawbridgeRaiseRadiusCells => drawbridgeRaiseRadiusCells;
        public float DrawbridgeRaiseDegrees => drawbridgeRaiseDegrees;
        public float DrawbridgeRaiseSeconds => drawbridgeRaiseSeconds;

        /// <summary>The walk's height above the ground on a wall of `level` (3..5), in cells.</summary>
        public float WallWalkHeight(int level) =>
            wallWalkHeight == null || wallWalkHeight.Length == 0 ? 1f : wallWalkHeight[Mathf.Clamp(level - 3, 0, wallWalkHeight.Length - 1)];

        /// <summary>The Crystal Mine's seconds a crystal at this level (1..5).</summary>
        public float CrystalMineSeconds(int level) =>
            crystalMineSeconds == null || crystalMineSeconds.Length == 0 ? 60f : crystalMineSeconds[Mathf.Clamp(level - 1, 0, crystalMineSeconds.Length - 1)];

        /// <summary>The crystals the Crystal Mine's store holds at this level (1..5).</summary>
        public int CrystalMineCap(int level) =>
            crystalMineCap == null || crystalMineCap.Length == 0 ? 10 : crystalMineCap[Mathf.Clamp(level - 1, 0, crystalMineCap.Length - 1)];

        public float CrystalMineNoticeShare => crystalMineNoticeShare;
        public int InstantBuildCrystals => instantBuildCrystals;
        [SerializeField] private int researchInstantCrystals = 1;
        [SerializeField] private float cameraSensitivityMin = 0.5f, cameraSensitivityMax = 2.5f;
        [SerializeField] private float foodReassignEverySec = 5f;
        /// <summary>Sandbox: how often one worker moves to a food building while food runs short (0 = never).</summary>
        public float FoodReassignEverySec => foodReassignEverySec;
        public float CameraSensitivityMin => Mathf.Max(0.1f, cameraSensitivityMin);
        public float CameraSensitivityMax => Mathf.Max(CameraSensitivityMin, cameraSensitivityMax);
        /// <summary>Crystals to finish a research under way at once (economy `research_instant_crystals`).</summary>
        public int ResearchInstantCrystals => Mathf.Max(0, researchInstantCrystals);
        public float InstantBuildStepSeconds => instantBuildStepSeconds;
        public int MoveBuildingCrystals => moveBuildingCrystals;
        public float CrystalMineNoticeRepeatSeconds => crystalMineNoticeRepeatSeconds;

        public float MenuShopMineUsd => menuShopMineUsd;
        public int MenuShopMineGift => menuShopMineGift;
        public float MenuShopMineSaleUsd => menuShopMineSaleUsd;
        public int MenuShopMineSaleOffPercent => menuShopMineSaleOffPercent;
        public float MenuShopExitOfferHours => menuShopExitOfferHours;
        public int MenuShopExitFreeVisits => menuShopExitFreeVisits;
        public int SupportBannerFromLevel => supportBannerFromLevel;
        public int PiggyLevels => piggyCap.Length;
        public int PiggyCap(int level) => piggyCap[Mathf.Clamp(level, 0, piggyCap.Length - 1)];
        public float PiggyUsd(int level) => piggyUsd[Mathf.Clamp(level, 0, piggyUsd.Length - 1)];
        /// <summary>The regular pack (0-based) a piggy of `level` (0-based) is compared with.</summary>
        public int PiggyRefPack(int level) => Mathf.Max(0, piggyRefPack[Mathf.Clamp(level, 0, piggyRefPack.Length - 1)] - 1);
        public int PiggyBreakMin => piggyBreakMin;
        public int PiggyMinuteCrystals => piggyMinuteCrystals;
        public float PiggyMinuteSeconds => piggyMinuteSeconds;
        public float PiggyIdleSeconds => piggyIdleSeconds;
        public float PiggyTasksResetHours => piggyTasksResetHours;
        public int PiggyTasksPerSlot => piggyTasksPerSlot;
        public float PiggyFullBannerHours => piggyFullBannerHours;
        public float MenuShopExitMineChance => menuShopExitMineChance;
        public float MenuShopPackSaleUsd(int i) => menuShopPackSaleUsd[Mathf.Clamp(i, 0, menuShopPackSaleUsd.Length - 1)];
        public int MenuShopPackSaleOffPercent(int i) => menuShopPackSaleOffPercent[Mathf.Clamp(i, 0, menuShopPackSaleOffPercent.Length - 1)];
        public int MenuShopPackCount => menuShopPackCrystals == null ? 0 : menuShopPackCrystals.Length;
        public int MenuShopPackCrystals(int i) => menuShopPackCrystals[Mathf.Clamp(i, 0, menuShopPackCrystals.Length - 1)];
        public float MenuShopPackUsd(int i) => menuShopPackUsd[Mathf.Clamp(i, 0, menuShopPackUsd.Length - 1)];
        public int MenuShopPackBonusPercent(int i) => menuShopPackBonusPercent[Mathf.Clamp(i, 0, menuShopPackBonusPercent.Length - 1)];

        /// <summary>The most crystals an hour the mine gives (its top level), for the shop's «до N в час».</summary>
        public int CrystalMineBestPerHour => Mathf.RoundToInt(3600f / Mathf.Max(0.1f, CrystalMineSeconds(5)));

        /// <summary>The crystals the Tax House's research costs: its opening (level 0 or 1) and levels 2..5.</summary>
        public int TaxHouseResearchCrystals(int level)
        {
            var i = Mathf.Max(1, level) - 1;
            return taxHouseResearchCrystals == null || i >= taxHouseResearchCrystals.Length ? 0 : taxHouseResearchCrystals[i];
        }
        public float DecayPerDayAtLevel1 => decayPerDayAtLevel1;
        public float DecayPenaltyThreshold => decayPenaltyThreshold;
        public float MinDecayProductionMultiplier => minDecayProductionMultiplier;
        public float RepairCostFraction => repairCostFraction;
        public float DemolishRefundFraction => demolishRefundFraction;
        public int WoodPerTree => woodPerTree;
        public int StonePerRock => stonePerRock;
        public int WoodPerHarvest => woodPerHarvest;
        public int StonePerHarvest => stonePerHarvest;

        /// <summary>The stock of a boulder of this size (0 = the smallest model); stone_per_rock past the table.</summary>
        public int StoneForRockSize(int sizeIndex) =>
            stoneRockSizes != null && sizeIndex >= 0 && sizeIndex < stoneRockSizes.Length ? stoneRockSizes[sizeIndex] : stonePerRock;
        public float HarvestSeconds => harvestSeconds;
        public int BaseCapacityMaterials => baseCapacityMaterials;
        public int BaseCapacityFood => baseCapacityFood;
        public int BaseCapacityValuables => baseCapacityValuables;
        public int BaseCapacityGrain => baseCapacityGrain;
        public float FoodPerMouthPerDay => foodPerMouthPerDay;
        public int HungryDaysBeforeDeaths => hungryDaysBeforeDeaths;
        /// <summary>Past the hungry grace with no food: one person leaves every this many seconds (the user, 2026-11-10).</summary>
        public float StarveLeaveIntervalSeconds => Mathf.Max(1f, starveLeaveIntervalSeconds);
        /// <summary>The sandbox: more people than room, one leaves every this many seconds (HousePeople).</summary>
        public float CrowdedLeaveIntervalSeconds => Mathf.Max(1f, crowdedLeaveIntervalSeconds);
        /// <summary>A tapped event icon shows its line this many seconds (the user, 2026-11-10).</summary>
        public float EventCaptionSeconds => Mathf.Max(0.5f, eventCaptionSeconds);
        public int FoodVarietyTarget => foodVarietyTarget;
        public int DeathsMemoryDays => deathsMemoryDays;
        public int HappinessPenaltyPerDeath => happinessPenaltyPerDeath;
        public float HappinessPerCitizenTarget => happinessPerCitizenTarget;
        public float ResearchSecondsPerWorker => researchSecondsPerWorker;
        public int ResearchFreeWorkers => researchFreeWorkers;
        public int ResearchCancelRefundPercent => researchCancelRefundPercent;
        public float ResearchMinSeconds => researchMinSeconds;

        /// <summary>Upgrade crystals a research costs from `research_crystals_from_level` up (the user, 2026-10-28: levels 3-5, one crystal each).</summary>
        public int ResearchCrystals => researchCrystals;
        public int ResearchCrystalsFromLevel => researchCrystalsFromLevel;
        public int MigrationHappinessThreshold => migrationHappinessThreshold;
        public float MigrationArriveIntervalAtThresholdSeconds => migrationArriveIntervalAtThresholdSeconds;
        public float MigrationArriveIntervalAtFullSeconds => migrationArriveIntervalAtFullSeconds;
        public float MigrationLeaveIntervalAtThresholdSeconds => migrationLeaveIntervalAtThresholdSeconds;
        public float MigrationLeaveIntervalAtZeroSeconds => migrationLeaveIntervalAtZeroSeconds;
        public int MigrationMinPopulation => migrationMinPopulation;
        public float SettlingInSeconds => settlingInSeconds;
        public int KingHealthPerLevel => kingHealthPerLevel;
        public int KingDamagePerLevel => kingDamagePerLevel;
        public int KingXpPerLevel => kingXpPerLevel;
        public int KingMaxLevel => kingMaxLevel;
        public float KingRespawnBaseSeconds => kingRespawnBaseSeconds;
        public float KingRespawnPerLevelSeconds => kingRespawnPerLevelSeconds;
        /// <summary>Wood a ship's repair costs per lost health point (the user: repair only for resources).</summary>
        public float ShipRepairWoodPerHp => shipRepairWoodPerHp;
        /// <summary>How near a working Shipyard a ship must be to be repaired, metres.</summary>
        public float ShipRepairReachMeters => shipRepairReachMeters;
        public float ShipIdleReturnSeconds => shipIdleReturnSeconds;
        public float ShipHomeReachCells => shipHomeReachCells;
        /// <summary>The orcs' shipyard on the archipelago (phase 4b): its health, its gun, and how long the orcs take to raise it again once broken.</summary>
        public int OrcShipyardHealth => orcShipyardHealth;
        public int OrcShipyardDamage => orcShipyardDamage;
        public float OrcShipyardRangeMeters => orcShipyardRangeMeters;
        public float OrcShipyardRebuildSeconds => orcShipyardRebuildSeconds;
        /// <summary>War ships that sail with every orc fleet to guard its transports.</summary>
        public int OrcFleetEscorts => orcFleetEscorts;
        /// <summary>The archipelago's forest and boulders: cells per tree/boulder and the bounds a phone carries; the share of boulders scattered over open land.</summary>
        public float ForestCellsPerTree => forestCellsPerTree;
        public int ArchipelagoTreesMin => archipelagoTreesMin;
        public int ArchipelagoTreesMax => archipelagoTreesMax;
        public float StonyCellsPerRock => stonyCellsPerRock;
        public int ArchipelagoRocksMin => archipelagoRocksMin;
        public int ArchipelagoRocksMax => archipelagoRocksMax;
        public float RocksScatteredShare => rocksScatteredShare;
        /// <summary>Trees and boulders are drawn by squares of this side (cells), only near the camera (SceneryStreamer).</summary>
        public float SceneryStreamSquare => sceneryStreamSquare;
        /// <summary>Dungeon entrances on an archipelago, and how near a hero must be to go in (cells).</summary>
        public int DungeonEntranceCount => dungeonEntranceCount;
        public float DungeonEnterReach => dungeonEnterReach;
        /// <summary>A dungeon's shallow water: how much slower everyone wades it (the user, 2026-11-04).</summary>
        public float DungeonWadeSpeedMultiplier => dungeonWadeSpeedMultiplier;
        public int DungeonRevealCells => dungeonRevealCells;
        public float DungeonCameraDistance => dungeonCameraDistance;
        public float DungeonCameraPitch => dungeonCameraPitch;
        /// <summary>The dungeon (Dungeon/DungeonMonsters, DungeonMonsterPowers): lairs, levels, rewards and the monsters' and bosses' powers.</summary>
        public float DungeonGuardRadius => dungeonGuardRadius;
        public float DungeonBossGuardRadius => dungeonBossGuardRadius;
        public int DungeonMonsterLevel1 => dungeonMonsterLevel1;
        public int DungeonMonsterLevel2 => dungeonMonsterLevel2;
        public int DungeonMonsterLevel3 => dungeonMonsterLevel3;
        public float DungeonCoinsPerHealth => dungeonCoinsPerHealth;
        public float DungeonXpShare => dungeonXpShare;
        public int DungeonBossCoins => dungeonBossCoins;
        public int DungeonBossCrystals => dungeonBossCrystals;
        /// <summary>The resources a boss pays (times the dungeon's level), into the town on the way out.</summary>
        public int DungeonBossWood => dungeonBossWood;
        public int DungeonBossStone => dungeonBossStone;
        public int DungeonBossGold => dungeonBossGold;
        /// <summary>Below, how far off a hero or a hireling picks a fight by himself, as a share of his own.</summary>
        public float DungeonEngageFactor => dungeonEngageFactor;
        /// <summary>Below, a shooter's reach as a share of his own.</summary>
        public float DungeonRangedRangeFactor => dungeonRangedRangeFactor;
        public int LairRats => lairRats;
        public int DungeonBossThemeLairs => dungeonBossThemeLairs;
        public float DungeonMonsterWakeMargin => dungeonMonsterWakeMargin;
        public int DungeonCrystalsPerRoom => dungeonCrystalsPerRoom;
        public int DungeonCrystalsLone => dungeonCrystalsLone;
        public float DungeonCrystalPickReach => dungeonCrystalPickReach;
        public float DungeonCrystalFloat => dungeonCrystalFloat;
        public float DungeonLairPackShare => dungeonLairPackShare;
        public float DungeonGuardRoomShare => dungeonGuardRoomShare;
        public float DungeonGuardSingleShare => dungeonGuardSingleShare;
        public float DungeonGuardBossReach => dungeonGuardBossReach;
        public int DungeonPatrolSize => dungeonPatrolSize;
        public float DungeonPatrolPauseSeconds => dungeonPatrolPauseSeconds;
        public int LairBats => lairBats;
        public int LairSpiders => lairSpiders;
        public int LairSpiderlings => lairSpiderlings;
        public int LairSkeletons => lairSkeletons;
        public int LairKobolds => lairKobolds;
        public int LairStoneGolems => lairStoneGolems;
        public float SpiderPoisonSeconds => spiderPoisonSeconds;
        public float SpiderPoisonKeep => spiderPoisonKeep;
        public float SkeletonGetUpSeconds => skeletonGetUpSeconds;
        public float SkeletonGetUpHealth => skeletonGetUpHealth;
        public float QueenWebEvery => queenWebEvery;
        public float QueenWebStun => queenWebStun;
        public float QueenWebRange => queenWebRange;
        public float QueenBroodEvery => queenBroodEvery;
        public int QueenBroodCount => queenBroodCount;
        public float QueenCocoonSeconds => queenCocoonSeconds;
        public int QueenCocoonBrood => queenCocoonBrood;
        public float QueenCocoonHeal => queenCocoonHeal;
        public float GolemSlamEvery => golemSlamEvery;
        public float GolemSlamRadius => golemSlamRadius;
        public float GolemSlamDamage => golemSlamDamage;
        public float GolemBoulderEvery => golemBoulderEvery;
        public float GolemBoulderRange => golemBoulderRange;
        public float GolemArmour => golemArmour;
        public int Lair2DrownedRats => lair2DrownedRats;
        public int Lair2DwarfSkeletons => lair2DwarfSkeletons;
        public int Lair2ForgeSpirits => lair2ForgeSpirits;
        public int Lair2DrownedDwarfs => lair2DrownedDwarfs;
        public int Lair2Eels => lair2Eels;
        public int Lair2StoneGuards => lair2StoneGuards;
        public int Dungeon2LoneEels => dungeon2LoneEels;
        public float Dungeon2EelSpacing => dungeon2EelSpacing;
        public float DwarfSkeletonArmour => dwarfSkeletonArmour;
        public float AmbushReach => ambushReach;
        public float AmbushRiseSeconds => ambushRiseSeconds;
        public float KingSlamEvery => kingSlamEvery;
        public float KingSlamRadius => kingSlamRadius;
        public float KingSlamDamage => kingSlamDamage;
        public float KingGuardsEvery => kingGuardsEvery;
        public int KingGuardsCount => kingGuardsCount;
        public int KingThroneGuards => kingThroneGuards;
        public float KingThroneSeconds => kingThroneSeconds;
        public float KingThroneHeal => kingThroneHeal;
        public float SerpentDiveEvery => serpentDiveEvery;
        public float SerpentDiveSeconds => serpentDiveSeconds;
        public float SerpentSurfaceReach => serpentSurfaceReach;
        public float SerpentSpitStun => serpentSpitStun;
        public int Dungeon2CrystalsPerRoom => dungeon2CrystalsPerRoom;
        public float DungeonChestReach => dungeonChestReach;
        public float DungeonLavaDamagePerSecond => dungeonLavaDamagePerSecond;
        public int Lair3FireImps => lair3FireImps;
        public int Lair3LavaHounds => lair3LavaHounds;
        public int Lair3Salamanders => lair3Salamanders;
        public int Lair3EmberCultists => lair3EmberCultists;
        public int Lair3ObsidianGolems => lair3ObsidianGolems;
        public int Lair3MagmaSpawn => lair3MagmaSpawn;
        public int Dungeon3CrystalsPerRoom => dungeon3CrystalsPerRoom;
        public float DragonBreathEvery => dragonBreathEvery;
        public float DragonBreathRange => dragonBreathRange;
        public float DragonBreathAngle => dragonBreathAngle;
        public float DragonBreathDamage => dragonBreathDamage;
        public float DragonFlightEvery => dragonFlightEvery;
        public float DragonFlightSeconds => dragonFlightSeconds;
        public float DragonFlightReach => dragonFlightReach;
        public float DragonLandingRadius => dragonLandingRadius;
        public float DragonLandingDamage => dragonLandingDamage;
        public float TitanRiseReach => titanRiseReach;
        public float TitanRiseSeconds => titanRiseSeconds;
        public float TitanShedEvery => titanShedEvery;
        public int TitanShedCount => titanShedCount;
        public float TideLowSeconds => tideLowSeconds;
        public float TideWarnSeconds => tideWarnSeconds;
        public float TideHighSeconds => tideHighSeconds;
        public float BridgeFallDelay => bridgeFallDelay;
        public float BridgeReformSeconds => bridgeReformSeconds;
        public int DungeonChestWood => dungeonChestWood;
        public int DungeonChestStone => dungeonChestStone;
        public int DungeonChestGold => dungeonChestGold;
        public int DungeonChestCoins => dungeonChestCoins;
        /// <summary>The archipelago's fertile soil: patches per island, their radius in cells, and a Farm's extra yield on it (0.5 = +50% with its whole plot fertile).</summary>
        public int FertilePatchesPerIsland => fertilePatchesPerIsland;
        public int FertileMinCoastCells => fertileMinCoastCells;
        public float FishShoalShoreMeters => fishShoalShoreMeters;
        public float FishShoalMinSpacing => fishShoalMinSpacing;
        /// <summary>The dungeon's gnome hirelings: how many may be alive at once, how far the hero walks before they set off after him, and how far from him they break off a fight to catch up (cells).</summary>
        public int DungeonHirelingMax => dungeonHirelingMax;
        public float DungeonHirelingFollowCells => dungeonHirelingFollowCells;
        public float DungeonHirelingLeashCells => dungeonHirelingLeashCells;
        /// <summary>A dungeon potion (Dungeon.PotionKind as an index): its price in the shop, how long it works, and its strength (healing: share of health back; rage/speed: factor; defence: share of damage taken).</summary>
        public int PotionCoins(int kind) => potionCoins[kind];
        public float PotionSeconds(int kind) => potionSeconds[kind];
        public float PotionPower(int kind) => potionPower[kind];
        public float FertilePatchRadius => fertilePatchRadius;
        public float FertileFarmBonus => fertileFarmBonus;
        /// <summary>The archipelago's fish shoals: how many, the fish in each, a Fisher's Hut's extra catch by one (1 = double), its reach, and the wait before a fished-out shoal turns up elsewhere.</summary>
        public int FishShoalCount => fishShoalCount;
        public int FishShoalStock => fishShoalStock;
        public float FishShoalBonus => fishShoalBonus;
        public float FishHutReachMeters => fishHutReachMeters;
        public float FishShoalRespawnSeconds => fishShoalRespawnSeconds;
        /// <summary>The lighthouse: how far from it a spot may be lit, how many cells round it open, its price in coins, the lantern's wait, and how near the water it must stand (cells).</summary>
        public float LighthouseRangeMeters => lighthouseRangeMeters;
        public int LighthouseRevealCells => lighthouseRevealCells;
        public int LighthouseRevealCoins => lighthouseRevealCoins;
        public float LighthouseCooldownSeconds => lighthouseCooldownSeconds;
        public int LighthouseCoastCells => lighthouseCoastCells;
        /// <summary>How far round itself (cells) a lighthouse of `level` clears the fog for good.</summary>
        public int LighthouseLightCells(int level) =>
            lighthouseLightCells == null || lighthouseLightCells.Length == 0 ? 45 : lighthouseLightCells[Mathf.Clamp(level, 1, lighthouseLightCells.Length) - 1];
        /// <summary>The archipelago's island riches: ore veins per island of each kind, and fertile patches on a fertile island.</summary>
        public int IslandStartCoal => islandStartCoal;
        public int IslandStartCopper => islandStartCopper;
        public int IslandIronVeins => islandIronVeins;
        public int IslandIronCoal => islandIronCoal;
        public int IslandCopperVeins => islandCopperVeins;
        public int IslandGoldVeins => islandGoldVeins;
        public int IslandStoneCoal => islandStoneCoal;
        public int IslandVeinShoreGap => islandVeinShoreGap;
        public int StartScoutGraceCells => startScoutGraceCells;
        public int IslandFertilePatches => islandFertilePatches;

        private static readonly string[] TideKindIds = { "crab", "shark", "puffer", "shaman", "serpent" };
        private static readonly string[] TideRewardIds = { "wood", "stone", "gold", "crystals" };

        /// <summary>How many guards of `kind` a cache of `tier` (1..4) has (tide_t{tier}_{kind}).</summary>
        public int TideGuards(int tier, Combat.OrcKind kind)
        {
            var k = kind == Combat.OrcKind.TideCrab ? 0 : kind == Combat.OrcKind.TideShark ? 1 : kind == Combat.OrcKind.TidePuffer ? 2
                : kind == Combat.OrcKind.TideShaman ? 3 : kind == Combat.OrcKind.TideSerpent ? 4 : -1;
            var i = (Mathf.Clamp(tier, 1, 4) - 1) * TideKindIds.Length + k;
            return k < 0 || tideGuards == null || i >= tideGuards.Length ? 0 : tideGuards[i];
        }

        /// <summary>What a looted cache of `tier` pays in wood, stone or gold (tide_reward_*_{tier}).</summary>
        public int TideReward(int tier, Resources.ResourceType type)
        {
            var k = type == Resources.ResourceType.Wood ? 0 : type == Resources.ResourceType.Stone ? 1 : type == Resources.ResourceType.Gold ? 2 : -1;
            var i = (Mathf.Clamp(tier, 1, 4) - 1) * TideRewardIds.Length + k;
            return k < 0 || tideRewards == null || i >= tideRewards.Length ? 0 : tideRewards[i];
        }

        public int TideRewardCrystals(int tier)
        {
            var i = (Mathf.Clamp(tier, 1, 4) - 1) * TideRewardIds.Length + 3;
            return tideRewards == null || i >= tideRewards.Length ? 0 : tideRewards[i];
        }

        public float TideGuardRadius => tideGuardRadius;

        private int[] FoodDayArray(string id) =>
            id == BuildingIds.FisherHut ? foodDayFisherHut : id == BuildingIds.Farm ? foodDayFarm
            : id == BuildingIds.Orchard ? foodDayOrchard : id == BuildingIds.PigFarm ? foodDayPigFarm : null;

        private int[] FoodBoostArray(string id) =>
            id == BuildingIds.Baker ? foodBoostBaker : id == BuildingIds.Smokehouse ? foodBoostSmokehouse : null;

        /// <summary>Food a day a producer makes at `level` before its bonuses (food_day_<id>_<level>); 0 for any other building.</summary>
        public int FoodPerDay(string id, int level)
        {
            var a = FoodDayArray(id);
            return a == null || a.Length == 0 ? 0 : a[Mathf.Clamp(level, 1, a.Length) - 1];
        }

        /// <summary>What a Bakery or Smokehouse at `level` adds to each producer in its reach (food_boost_<id>_<level>).</summary>
        public int FoodBoost(string id, int level)
        {
            var a = FoodBoostArray(id);
            return a == null || a.Length == 0 ? 0 : a[Mathf.Clamp(level, 1, a.Length) - 1];
        }

        public int FoodFertileBonus => foodFertileBonus;
        public int FisherShoreCells => fisherShoreCells;
        public int FoodInlandCells => foodInlandCells;

        // the sandbox hunt (Maps/Hunting); kind 0 hare, 1 deer, 2 boar; size 0 small, 1 medium, 2 large
        public float HuntFirstHerdSeconds => huntFirstHerdSeconds;
        public int HuntHerds => huntHerds;
        public float HuntHerdLifeSeconds => huntHerdLifeSeconds;
        public float HuntCheckSeconds => huntCheckSeconds;
        public float HuntShotSeconds => huntShotSeconds;
        public float HuntShotRangeCells => huntShotRangeCells;
        public float HuntHerdRadiusCells => huntHerdRadiusCells;
        public float HuntBuildingGapCells => huntBuildingGapCells;
        public float HuntSizeSmallPct => huntSizeSmallPct;
        public float HuntSizeMediumPct => huntSizeMediumPct;
        public int HuntCount(int kind, int size) => huntCount[Mathf.Clamp(kind, 0, 2) * 3 + Mathf.Clamp(size, 0, 2)];
        public float HuntHitPct(int kind) => huntHitPct[Mathf.Clamp(kind, 0, 2)];
        public int HuntFood(int kind) => huntFood[Mathf.Clamp(kind, 0, 2)];
        public int HuntHides(int kind) => huntHides[Mathf.Clamp(kind, 0, 2)];
        public float HuntBoarAttackPct => huntBoarAttackPct;
        // the sandbox's predators (Maps/Predators)
        public float PredFirstAttackSeconds => predFirstAttackSeconds;
        public float PredAttackMinSeconds => predAttackMinSeconds;
        public float PredAttackMaxSeconds => predAttackMaxSeconds;
        public int PredCaves => predCaves;
        public float PredSpawnGapCells => predSpawnGapCells;
        public int PredWolfPerResidents => predWolfPerResidents;
        public int PredBearFromResidents => predBearFromResidents;
        public int PredBearPerResidents => predBearPerResidents;
        public float PredBearChancePct => predBearChancePct;
        public float PredRetreatSeconds => predRetreatSeconds;
        public float PredWolfSuccessPct => predWolfSuccessPct;
        public float PredStoreSuccessShare => predStoreSuccessShare;
        public int PredWolfFood => predWolfFood;
        public int PredBearFood => predBearFood;
        public int PredWolfHides => predWolfHides;
        public int PredBearHides => predBearHides;
        public int PredHunterHealth => predHunterHealth;
        public int PredHunterDamage => predHunterDamage;
        public float PredHunterShotSeconds => predHunterShotSeconds;
        public float PredHunterRangeCells => predHunterRangeCells;
        public float TideWakeRadius => tideWakeRadius;
        public int TideShamanHeal => tideShamanHeal;
        public float TideShamanHealEverySeconds => tideShamanHealEverySeconds;
        public float TideShamanHealRadius => tideShamanHealRadius;
        public float KingXpRadius => kingXpRadius;
        public float KingGuardRadius => kingGuardRadius;
        public int KingRevealRadius => kingRevealRadius;
        public float HeroReturnWaitSeconds => heroReturnWaitSeconds;
        /// <summary>The sandbox's hero let go (the user, 2026-11-01): he stands where he is and strolls this far round it, a step every this many seconds.</summary>
        public float HeroPatrolRadiusCells => heroPatrolRadiusCells;
        public float HeroPatrolPauseSeconds => heroPatrolPauseSeconds;
        /// <summary>Ruins (the user, 2026-11-05): restoring one costs this share of what the building was worth (its price and every upgrade, coins too). The sandbox tab's ruin_restore_cost_fraction.</summary>
        public float RuinRestoreCostFraction => ruinRestoreCostFraction;
        /// <summary>Restoring a ruin takes this share of the time its building took to put up to its level. ruin_restore_time_fraction.</summary>
        public float RuinRestoreTimeFraction => ruinRestoreTimeFraction;

        /// <summary>A hero's row by id ("king", "queen", "captain"), or null.</summary>
        public HeroBalance Hero(string id)
        {
            foreach (var hero in heroes)
            {
                if (hero.id == id) return hero;
            }
            return null;
        }

        [NonSerialized] private Dictionary<string, UnitBalance> _heroUnits;

        /// <summary>
        /// A hero as a unit row, for the SoldierUnit that does his fighting: one level only -- a
        /// hero's levels are his own (Hero), not the Laboratory's.
        /// </summary>
        public UnitBalance HeroUnit(string id)
        {
            _heroUnits ??= new Dictionary<string, UnitBalance>();
            if (_heroUnits.TryGetValue(id, out var unit)) return unit;
            var hero = Hero(id);
            if (hero == null) return KingUnit;
            unit = new UnitBalance
            {
                id = id,
                displayName = id,
                attackRangeUnits = hero.attackRange,
                attackRangeStructures = hero.attackRange + 1.2f,
                engageRadius = hero.engageRadius,
                startsUnlocked = false,
                levels = new List<UnitLevelStats>
                {
                    new UnitLevelStats { maxHealth = hero.maxHealth, attackDamage = hero.attackDamage, attackIntervalSeconds = hero.attackIntervalSeconds, walkSpeed = hero.walkSpeed },
                },
            };
            _heroUnits[id] = unit;
            return unit;
        }

        /// <summary>Every hero skill in the sheet, by id order.</summary>
        public IReadOnlyList<HeroSkillBalance> HeroSkills => heroSkills;
        public int InvasionHouses => invasionHouses;
        /// <summary>How long a house takes to make its next person (HousePeople): the sandbox tab's person_respawn_sec, a run's inv_person_respawn_sec.</summary>
        public float PersonRespawnSeconds => personRespawnSeconds;
        public int InvasionStartWood => invasionStartWood;
        public int InvasionStartStone => invasionStartStone;
        public int InvasionStartCoins => invasionStartCoins;
        public float InvasionFirstWaveSeconds => invasionFirstWaveSeconds;
        public float InvasionBreatherSeconds => invasionBreatherSeconds;
        public float InvasionWaveOvertimeSeconds => invasionWaveOvertimeSeconds;
        public int InvasionTwoLanesFromWave => invasionTwoLanesFromWave;
        public int InvasionThreeLanesFromWave => invasionThreeLanesFromWave;
        public int InvasionWaveBaseOrcs => invasionWaveBaseOrcs;
        public int InvasionWaveExtraOrcEvery => invasionWaveExtraOrcEvery;
        public int InvasionWaveMaxOrcs => invasionWaveMaxOrcs;
        public int InvasionWaveLevelEvery => invasionWaveLevelEvery;
        public int InvasionWaveMaxOrcLevel => invasionWaveMaxOrcLevel;
        public int InvasionThrowerFromWave => invasionThrowerFromWave;
        public int InvasionThrowerEvery => invasionThrowerEvery;
        public int InvasionBruteFromWave => invasionBruteFromWave;
        public int InvasionBruteEvery => invasionBruteEvery;
        public int InvasionBossWaveEvery => invasionBossWaveEvery;
        public int InvasionGoldOrc => invasionGoldOrc;
        public int InvasionGoldThrower => invasionGoldThrower;
        public int InvasionGoldBrute => invasionGoldBrute;
        public int InvasionGoldChief => invasionGoldChief;
        public int InvasionGoldPerWave => invasionGoldPerWave;
        public float InvasionOrcBuildingRadius => invasionOrcBuildingRadius;
        /// <summary>How much longer than the straight line a wave orc's way round something on its portal's way may be before it breaks through instead (OrcUnit.WalkTheLane).</summary>
        public float InvasionLaneDetourMeters => invasionLaneDetourMeters;
        /// <summary>The raiding party (InvasionWaves.SendRaidParty): with every how-many-th wave it goes out, its raiders and throwers, and how far from the castle the base ends -- it breaks only what stands further out.</summary>
        public int InvasionRaidPartyEvery => invasionRaidPartyEvery;
        public int InvasionRaidPartyRaiders => invasionRaidPartyRaiders;
        public int InvasionRaidPartyThrowers => invasionRaidPartyThrowers;
        public float InvasionRaidPartyBaseRadius => invasionRaidPartyBaseRadius;
        /// <summary>The share of their health a manned Дом лекаря heals the wounded in its radius each second, at `level` (InvasionHealing).</summary>
        public float InvasionHealerHealShareAt(int level) => invasionHealerHealShare + invasionHealerHealSharePerLevel * (Mathf.Max(1, level) - 1);
        /// <summary>New Year map: Gifts laid on the island after each wave.</summary>
        public int NyGiftsPerWave => nyGiftsPerWave;
        /// <summary>New Year map: Most gifts lying about at once.</summary>
        public int NyGiftsMax => nyGiftsMax;
        /// <summary>New Year map: Nearest to the castle a gift is laid, metres.</summary>
        public float NyGiftMinRadius => nyGiftMinRadius;
        /// <summary>New Year map: Furthest from the castle a gift is laid, metres.</summary>
        public float NyGiftMaxRadius => nyGiftMaxRadius;
        /// <summary>New Year map: How close the King, a soldier or an islander comes to take a gift.</summary>
        public float NyGiftPickupMeters => nyGiftPickupMeters;
        /// <summary>New Year map: Wood in a gift of wood.</summary>
        public int NyGiftWood => nyGiftWood;
        /// <summary>New Year map: Stone in a gift of stone.</summary>
        public int NyGiftStone => nyGiftStone;
        /// <summary>New Year map: Gold in a gift of gold.</summary>
        public int NyGiftGold => nyGiftGold;
        /// <summary>New Year map: From which wave the Thief comes.</summary>
        public int NyThiefFromWave => nyThiefFromWave;
        /// <summary>New Year map: Thieves with each wave (while gifts lie about).</summary>
        public int NyThievesPerWave => nyThievesPerWave;
        /// <summary>New Year map: Gold for a Thief killed.</summary>
        public int NyGoldThief => nyGoldThief;
        /// <summary>New Year map: Chance a wave brings a blizzard (never the midnight wave).</summary>
        public float NyBlizzardChance => nyBlizzardChance;
        /// <summary>New Year map: How long a blizzard lasts.</summary>
        public float NyBlizzardSeconds => nyBlizzardSeconds;
        /// <summary>New Year map: How long before a blizzard it is announced.</summary>
        public float NyBlizzardWarningSeconds => nyBlizzardWarningSeconds;
        /// <summary>New Year map: Towers' reach in a blizzard, times.</summary>
        public float NyBlizzardRangeMult => nyBlizzardRangeMult;
        /// <summary>New Year map: Everyone's walking speed in a blizzard, times.</summary>
        public float NyBlizzardSpeedMult => nyBlizzardSpeedMult;
        /// <summary>New Year map: Every how-many-th wave is midnight: the salute, a bigger wave, the Ice Shaman.</summary>
        public int NyChimesEvery => nyChimesEvery;
        /// <summary>New Year map: The midnight wave's orcs, times a wave's.</summary>
        public float NyChimesOrcsMult => nyChimesOrcsMult;
        /// <summary>New Year map: Seconds after the midnight wave comes out that the salute bursts over it.</summary>
        public float NySaluteDelaySeconds => nySaluteDelaySeconds;
        /// <summary>New Year map: Share of its health the salute takes off every orc of the run.</summary>
        public float NySaluteDamageShare => nySaluteDamageShare;
        /// <summary>New Year map: How often the Ice Shaman freezes a tower.</summary>
        public float NyShamanFreezeEverySeconds => nyShamanFreezeEverySeconds;
        /// <summary>New Year map: How far from him a tower can be frozen.</summary>
        public float NyShamanFreezeRadius => nyShamanFreezeRadius;
        /// <summary>New Year map: How long a frozen tower does not shoot.</summary>
        public float NyShamanFreezeSeconds => nyShamanFreezeSeconds;
        /// <summary>New Year map: Gold for the Ice Shaman killed.</summary>
        public int NyGoldShaman => nyGoldShaman;
        public int InvasionCamp1Monsters => invasionCamp1Monsters;
        public int InvasionCamp2Monsters => invasionCamp2Monsters;
        public int InvasionCamp3Monsters => invasionCamp3Monsters;
        public float InvasionCampRespawnSeconds => invasionCampRespawnSeconds;
        public float InvasionBossRespawnSeconds => invasionBossRespawnSeconds;
        public float InvasionMonsterGuardRadius => invasionMonsterGuardRadius;
        public float InvasionBossGuardRadius => invasionBossGuardRadius;
        public int InvasionMonsterLevelEveryWaves => invasionMonsterLevelEveryWaves;
        public int InvasionGoldWolf => invasionGoldWolf;
        public int InvasionGoldBear => invasionGoldBear;
        public int InvasionGoldTroll => invasionGoldTroll;
        public float InvasionShrineRadius => invasionShrineRadius;
        public float InvasionShrineHealPerSecond => invasionShrineHealPerSecond;
        public int InvasionBossCoins => invasionBossCoins;
        public int InvasionBossWood => invasionBossWood;
        public int InvasionBossStone => invasionBossStone;
        public float InvasionBossBuffSeconds => invasionBossBuffSeconds;
        public float InvasionBossBuffDamage => invasionBossBuffDamage;
        public float InvasionBossBuffHealth => invasionBossBuffHealth;
        public int InvasionCampBuildingLevel => invasionCampBuildingLevel;
        public int InvasionCampGuardLevel => invasionCampGuardLevel;
        public int InvasionCampRaiders => invasionCampRaiders;
        public int InvasionCampThrowers => invasionCampThrowers;
        public float InvasionCampGuardRadius => invasionCampGuardRadius;
        public float InvasionCampGuardRespawnSeconds => invasionCampGuardRespawnSeconds;
        public float InvasionSoldierGuardRadius => invasionSoldierGuardRadius;
        public float OrcMeleeReachMeters => orcMeleeReachMeters;
        public float InvasionOrcHealthMultiplier => invasionOrcHealthMultiplier;
        public float InvasionOrcDamageMultiplier => invasionOrcDamageMultiplier;
        public float InvasionStoneReserveMultiplier => invasionStoneReserveMultiplier;
        /// <summary>What a run's sawmill man brings each trip (inv_wood_per_harvest) and a quarry man (inv_stone_per_harvest).</summary>
        public int InvasionWoodPerHarvest => invasionWoodPerHarvest;
        public int InvasionStonePerHarvest => invasionStonePerHarvest;
        /// <summary>Metres round the camera's look the minimap shows: the sandbox tab's minimap_radius, a run's inv_minimap_radius.</summary>
        public float MinimapRadius => minimapRadius;
        public int InvasionCitizenHealth => invasionCitizenHealth;
        public int InvasionScorePerWaveSquared => invasionScorePerWaveSquared;
        public int InvasionScoreBoss => invasionScoreBoss;
        public int InvasionScoreCampBuilding => invasionScoreCampBuilding;
        /// <summary>A run's castle is given, never bought: what it is worth for its repair price (the user, 2026-12-09: priced like every other building).</summary>
        public int InvasionCastleWorthWood => invasionCastleWorthWood;
        public int InvasionCastleWorthStone => invasionCastleWorthStone;
        public int InvasionRunsCountedPerDay => invasionRunsCountedPerDay;
        public int[] InvasionRatingPlacePrize(bool week) => week ? invasionRatingWeekPlace : invasionRatingDayPlace;
        public float[] InvasionRatingPercent(bool week) => week ? invasionRatingWeekPercent : invasionRatingDayPercent;
        public int[] InvasionRatingPercentPrize(bool week) => week ? invasionRatingWeekPercentPrize : invasionRatingDayPercentPrize;
        public int InvasionRatingOthersPrize(bool week) => week ? invasionRatingWeekOthers : invasionRatingDayOthers;

        /// <summary>A jungle monster (wolf, bear, troll, giant) as a unit row, built from its mon_ID_* keys like the King's.</summary>
        public UnitBalance MonsterUnit(string id)
        {
            _monsterUnits ??= new Dictionary<string, UnitBalance>();
            if (_monsterUnits.TryGetValue(id, out var unit)) return unit;

            MonsterStats stats = null;
            foreach (var m in monsters)
            {
                if (m.id == id) stats = m;
            }
            if (stats == null)
            {
                Debug.LogError($"BalanceConfig: no monster '{id}' (economy keys mon_{id}_*). Using fallback stats.");
                stats = new MonsterStats { id = id };
            }
            unit = new UnitBalance
            {
                id = id,
                displayName = id,
                attackRangeUnits = stats.attackRange,
                attackRangeStructures = stats.attackRange + 1.2f,
                engageRadius = invasionMonsterGuardRadius,
                startsUnlocked = false,
                levels = new List<UnitLevelStats>
                {
                    new UnitLevelStats { maxHealth = stats.maxHealth, attackDamage = stats.attackDamage, attackIntervalSeconds = stats.attackIntervalSeconds, walkSpeed = stats.walkSpeed },
                },
            };
            _monsterUnits[id] = unit;
            return unit;
        }

        [NonSerialized] private Dictionary<string, UnitBalance> _monsterUnits;

        /// <summary>
        /// The King as a unit row, built from the economy tab's king_* keys rather than read from
        /// the units tab: he is never recruited, researched or paid, so the units tab's columns
        /// would be blanks around six numbers. His LEVELS are the hero's own (see Hero), not
        /// the Laboratory's, so the row has the one level.
        /// </summary>
        public UnitBalance KingUnit => _kingUnit ??= new UnitBalance
        {
            id = "king",
            displayName = "King",
            attackRangeUnits = kingAttackRange,
            attackRangeStructures = kingAttackRange + 1.2f,
            engageRadius = kingEngageRadius,
            startsUnlocked = false,
            levels = new List<UnitLevelStats>
            {
                new UnitLevelStats { maxHealth = kingMaxHealth, attackDamage = kingAttackDamage, attackIntervalSeconds = kingAttackIntervalSeconds, walkSpeed = kingWalkSpeed },
            },
        };

        [NonSerialized] private UnitBalance _kingUnit;
        public int StartWood => startWood;
        public int StartStone => startStone;
        public int StartFood => startFood;
        public int StartGold => startGold;
        public int ChainRewardWood => chainRewardWood;
        public int ChainRewardStone => chainRewardStone;
        public int ChainRewardFood => chainRewardFood;
        public int ChainRewardCoins => chainRewardCoins;
        public float StoreFullNoticeSeconds => storeFullNoticeSeconds;

        /// <summary>
        /// The loaded config. Falls back to an in-memory instance carrying the field defaults above
        /// if the asset is missing, with one error in the log -- a build that lost its balance asset
        /// stays playable and says so, instead of silently running on zeroes.
        /// </summary>
        public static BalanceConfig Instance
        {
            get
            {
                // A run plays on its own numbers (the user, 2026-10-23): from the menu's «В бой»
                // (the intent, before the scene's Awakes) to the run's end (InvasionMode is gone).
                if (Saving.GameSessionIntent.NewGameIsInvasion || Invasion.InvasionMode.IsActive) return Run;
                return Sandbox;
            }
        }

        /// <summary>The Invasion run's numbers, whether or not a run is on (tests compare the two); the sandbox's if the run asset is missing.</summary>
        public static BalanceConfig Run
        {
            get
            {
                if (_runInstance != null) return _runInstance;
                _runInstance = UnityEngine.Resources.Load<BalanceConfig>(RunResourcePath);
                if (_runInstance == null)
                {
                    Debug.LogError($"BalanceConfig: no asset at Resources/{RunResourcePath} -- an Invasion run plays on the sandbox's numbers. Rebuild the config from the CSVs.");
                    _runInstance = Sandbox;
                    return _runInstance;
                }
                _runInstance = PlayCopy(_runInstance, true, out _runSource);
                return _runInstance;
            }
        }

        /// <summary>The sandbox's numbers, whatever mode is on.</summary>
        public static BalanceConfig Sandbox
        {
            get
            {
                if (_instance != null) return _instance;

                _instance = UnityEngine.Resources.Load<BalanceConfig>(ResourcePath);
                if (_instance == null)
                {
                    Debug.LogError($"BalanceConfig: no asset at Resources/{ResourcePath}. Running on built-in fallback values -- " +
                                   "regenerate it from Assets/_Project/Balance/*.csv (CityBuilder/Balance menu, or a full SetupProject run).");
                    _instance = CreateInstance<BalanceConfig>();
                    return _instance;
                }
                _instance = PlayCopy(_instance, false, out _instanceSource);
                return _instance;
            }
        }

        /// <summary>A unit row by id ("militia", "orc"), or a defaulted row plus an error if the sheet has no such unit.</summary>
        public UnitBalance Unit(string id)
        {
            foreach (var unit in units)
            {
                if (unit.id == id) return unit;
            }

            Debug.LogError($"BalanceConfig: no unit '{id}' in the balance sheet's units tab. Using fallback stats.");
            return new UnitBalance { id = id, displayName = id };
        }

        /// <summary>
        /// A building row by id ("House", "Tower"), or null if the sheet has no such row. Callers
        /// decide how loud a miss is: SetupProject treats it as a build error, because a building
        /// with no balance row would otherwise be generated silently full of defaults.
        /// </summary>
        public BuildingBalance Building(string id)
        {
            foreach (var building in buildings)
            {
                if (building.id == id) return building;
            }
            return null;
        }

        /// <summary>Editor-side entry point for the CSV importer -- see BalanceImporter.</summary>
        // every key/value the import read, kept so a live patch (RemoteTweaks) can re-read the whole set with a few changed
        [SerializeField] private List<string> economyKeys = new List<string>();
        [SerializeField] private List<float> economyValues = new List<float>();

        public void OverwriteFrom(List<UnitBalance> importedUnits, List<BuildingBalance> importedBuildings, Dictionary<string, float> economy)
        {
            units = importedUnits;
            buildings = importedBuildings;
            economyKeys = new List<string>(economy.Keys);
            economyValues = new List<float>(economyKeys.Count);
            foreach (var key in economyKeys) economyValues.Add(economy[key]);
            ApplyEconomy(economy);
        }

        /// <summary>
        /// The «Правки на лету» patch (RemoteTweaks): the imported key/values with `changes` laid over, read again into the
        /// fields. Keys the import never had are ignored. False when this asset predates the stored set (rebuild it).
        /// </summary>
        public bool PatchEconomy(IReadOnlyDictionary<string, float> changes)
        {
            if (economyKeys == null || economyKeys.Count == 0 || economyValues == null || economyValues.Count != economyKeys.Count) return false;
            var economy = new Dictionary<string, float>(economyKeys.Count);
            for (var i = 0; i < economyKeys.Count; i++) economy[economyKeys[i]] = economyValues[i];
            foreach (var pair in changes)
                if (economy.ContainsKey(pair.Key)) economy[pair.Key] = pair.Value;
            ApplyEconomy(economy);
            return true;
        }

        /// <summary>A key the import read (RemoteTweaks skips any other).</summary>
        public bool HasEconomyKey(string key) => economyKeys != null && economyKeys.Contains(key);

        /// <summary>The import's value of a key, before any patch.</summary>
        public bool TryImportedValue(string key, out float value)
        {
            value = 0f;
            var i = economyKeys != null ? economyKeys.IndexOf(key) : -1;
            if (i < 0 || economyValues == null || i >= economyValues.Count) return false;
            value = economyValues[i];
            return true;
        }

        /// <summary>The unit rows as they are (RemoteTweaks patches their numbers in place).</summary>
        public List<UnitBalance> UnitRows => units;

        private void ApplyEconomy(Dictionary<string, float> economy)
        {

            armyMaxSize = (int)Read(economy, "army_max_size", armyMaxSize);
            armyMaxSquads = (int)Read(economy, "army_max_squads", armyMaxSquads);
            soldierCapPctDefault = (int)Read(economy, "soldier_cap_pct_default", soldierCapPctDefault);
            soldierCapPctStep = (int)Read(economy, "soldier_cap_pct_step", soldierCapPctStep);
            soldierCapPctMax = (int)Read(economy, "soldier_cap_pct_max", soldierCapPctMax);
            garrisonDefendCells = Read(economy, "garrison_defend_cells", garrisonDefendCells);
            garrisonZoneMarginCells = Read(economy, "garrison_zone_margin_cells", garrisonZoneMarginCells);
            garrisonWallMarginCells = Read(economy, "garrison_wall_margin_cells", garrisonWallMarginCells);
            garrisonGatherBackCells = Read(economy, "garrison_gather_back_cells", garrisonGatherBackCells);
            garrisonGatherSec = Read(economy, "garrison_gather_sec", garrisonGatherSec);
            garrisonGatherShare = Read(economy, "garrison_gather_share", garrisonGatherShare);
            garrisonRetreatShare = Read(economy, "garrison_retreat_share", garrisonRetreatShare);
            garrisonBackShare = Read(economy, "garrison_back_share", garrisonBackShare);
            garrisonHealSharePerSec = Read(economy, "garrison_heal_share_per_sec", garrisonHealSharePerSec);
            combatCritChance = Read(economy, "combat_crit_chance", combatCritChance);
            combatCritMultiplier = Read(economy, "combat_crit_multiplier", combatCritMultiplier);
            combatNumbersMax = Mathf.RoundToInt(Read(economy, "combat_numbers_max", combatNumbersMax));
            heroSwingEvery = Mathf.RoundToInt(Read(economy, "hero_swing_every", heroSwingEvery));
            heroSwingTargets = Mathf.RoundToInt(Read(economy, "hero_swing_targets", heroSwingTargets));
            heroSwingArcDegrees = Read(economy, "hero_swing_arc_degrees", heroSwingArcDegrees);
            heroSwingKnockCells = Read(economy, "hero_swing_knock_cells", heroSwingKnockCells);
            heroPierceTargets = Mathf.RoundToInt(Read(economy, "hero_pierce_targets", heroPierceTargets));
            squadFormationSpacing = Read(economy, "squad_formation_spacing", squadFormationSpacing);
            squadScatterSpacing = Read(economy, "squad_scatter_spacing", squadScatterSpacing);
            squadGuardPatrolCells = Read(economy, "squad_guard_patrol_cells", squadGuardPatrolCells);
            squadGuardZoneCells = Read(economy, "squad_guard_zone_cells", squadGuardZoneCells);
            squadFollowCells = Read(economy, "squad_follow_cells", squadFollowCells);
            for (var l = 2; l <= 5; l++)
            {
                shipLevelCoins[l - 2] = (int)Read(economy, "ship_level_coins_" + l, shipLevelCoins[l - 2]);
                shipLevelSeconds[l - 2] = Read(economy, "ship_level_seconds_" + l, shipLevelSeconds[l - 2]);
            }
            shipMachinePlaces = (int)Read(economy, "ship_machine_places", shipMachinePlaces);
            raidIntervalSeconds = Read(economy, "raid_interval_seconds", raidIntervalSeconds);
            attackNoticeSeconds = Read(economy, "attack_notice_sec", attackNoticeSeconds);
            raidBaseSize = (int)Read(economy, "raid_base_size", raidBaseSize);
            raidProgressPerExtraRaider = (int)Read(economy, "raid_progress_per_extra_raider", raidProgressPerExtraRaider);
            raidMaxSize = (int)Read(economy, "raid_max_size", raidMaxSize);
            raidProgressPerOrcLevel = (int)Read(economy, "raid_progress_per_orc_level", raidProgressPerOrcLevel);
            raidMaxOrcLevel = (int)Read(economy, "raid_max_orc_level", raidMaxOrcLevel);
            raidMinIntervalSeconds = Read(economy, "raid_min_interval_seconds", raidMinIntervalSeconds);
            raidProgressAtMinInterval = (int)Read(economy, "raid_progress_at_min_interval", raidProgressAtMinInterval);
            tributeSeconds = Read(economy, "tribute_seconds", tributeSeconds);
            raidStuckSeconds = Read(economy, "raid_stuck_sec", raidStuckSeconds);
            raidHeavyShare = Read(economy, "raid_heavy_share", raidHeavyShare);
            raidHeavyMult = Read(economy, "raid_heavy_mult", raidHeavyMult);
            raidHeavyRestSeconds = Read(economy, "raid_heavy_rest_sec", raidHeavyRestSeconds);
            raidHallRetreatShare = Read(economy, "raid_hall_retreat_share", raidHallRetreatShare);
            raidSiegeSeats = (int)Read(economy, "raid_siege_seats", raidSiegeSeats);
            raidRamHealthMult = Read(economy, "raid_ram_health_mult", raidRamHealthMult);
            raidRamDamageMult = Read(economy, "raid_ram_damage_mult", raidRamDamageMult);
            raidTowerHealthMult = Read(economy, "raid_tower_health_mult", raidTowerHealthMult);
            raidSiegeSpeed = Read(economy, "raid_siege_speed", raidSiegeSpeed);
            raidTowerStaySeconds = Read(economy, "raid_tower_stay_sec", raidTowerStaySeconds);
            raidTowerClimbGapSeconds = Read(economy, "raid_tower_climb_gap_sec", raidTowerClimbGapSeconds);
            progressPerBuildingLevel = Read(economy, "progress_per_building_level", progressPerBuildingLevel);
            progressPerCitizen = Read(economy, "progress_per_citizen", progressPerCitizen);
            progressPerSoldierLevel = Read(economy, "progress_per_soldier_level", progressPerSoldierLevel);
            progressPerDefencePoint = Read(economy, "progress_per_defence_point", progressPerDefencePoint);
            progressPerProducedUnit = Read(economy, "progress_per_produced_unit", progressPerProducedUnit);
            sicknessBaseChancePerDay = Read(economy, "sickness_base_chance_per_day", sicknessBaseChancePerDay);
            sicknessHungerChancePerDay = Read(economy, "sickness_hunger_chance_per_day", sicknessHungerChancePerDay);
            sicknessThirstChancePerDay = Read(economy, "sickness_thirst_chance_per_day", sicknessThirstChancePerDay);
            sicknessDaysBeforeDeath = (int)Read(economy, "sickness_days_before_death", sicknessDaysBeforeDeath);
            healPerHealerPerDay = (int)Read(economy, "heal_per_healer_per_day", healPerHealerPerDay);
            infirmaryTreatSeconds = Read(economy, "infirmary_treat_sec", infirmaryTreatSeconds);
            infirmaryWaitSeconds = Read(economy, "infirmary_wait_sec", infirmaryWaitSeconds);
            remainsSicknessPerBody = Read(economy, "remains_sickness_per_body", remainsSicknessPerBody);
            remainsNoticeShare = Read(economy, "remains_notice_share", remainsNoticeShare);
            cemeteryDemolishCrystals = (int)Read(economy, "cemetery_demolish_crystals", cemeteryDemolishCrystals);
            plagueDeathShare = Read(economy, "plague_death_share", plagueDeathShare);
            plagueWindowSeconds = Read(economy, "plague_window_sec", plagueWindowSeconds);
            plagueMinResidents = Mathf.RoundToInt(Read(economy, "plague_min_residents", plagueMinResidents));
            plagueMinDeaths = Mathf.RoundToInt(Read(economy, "plague_min_deaths", plagueMinDeaths));
            infirmarySmallIsland = Mathf.RoundToInt(Read(economy, "infirmary_small_island", infirmarySmallIsland));
            infirmaryWaitSmallSeconds = Read(economy, "infirmary_wait_small_sec", infirmaryWaitSmallSeconds);
            plagueBannerShare = Read(economy, "plague_banner_share", plagueBannerShare);
            plagueCalmSeconds = Read(economy, "plague_calm_sec", plagueCalmSeconds);
            plagueShieldSeconds = Read(economy, "plague_shield_sec", plagueShieldSeconds);
            menuFarClip = Read(economy, "menu_far_clip", menuFarClip);
            menuFogStart = Read(economy, "menu_fog_start", menuFogStart);
            menuFogEnd = Read(economy, "menu_fog_end", menuFogEnd);
            musicVolume = Read(economy, "music_volume", musicVolume);
            musicFadeInSeconds = Read(economy, "music_fade_in_sec", musicFadeInSeconds);
            musicFadeOutSeconds = Read(economy, "music_fade_out_sec", musicFadeOutSeconds);
            musicPauseSeconds = Read(economy, "music_pause_sec", musicPauseSeconds);
            musicSwitchSeconds = Read(economy, "music_switch_sec", musicSwitchSeconds);
            menuLowFolkShare = Read(economy, "menu_low_folk_share", menuLowFolkShare);
            for (var i = 0; i < freedomRaidSize.Length; i++)
            {
                freedomRaidSize[i] = Read(economy, $"freedom_raid_size_{i}", freedomRaidSize[i]);
                freedomRaidInterval[i] = Read(economy, $"freedom_raid_interval_{i}", freedomRaidInterval[i]);
            }
            for (var i = 0; i < freedomQuietMinutes.Length; i++) freedomQuietMinutes[i] = Read(economy, $"freedom_quiet_min_{i}", freedomQuietMinutes[i]);
            for (var i = 0; i < freedomGoods.Length; i++) freedomGoods[i] = Read(economy, $"freedom_goods_{i}", freedomGoods[i]);
            for (var i = 0; i < freedomSpeed.Length; i++) freedomSpeed[i] = Read(economy, $"freedom_speed_{i}", freedomSpeed[i]);
            freedomUsd = Read(economy, "freedom_usd", freedomUsd);
            hazardGraceSeconds = Read(economy, "hazard_grace_sec", hazardGraceSeconds);
            fireChancePerDay = Read(economy, "fire_chance_per_day", fireChancePerDay);
            fireDryMultiplier = Read(economy, "fire_dry_mult", fireDryMultiplier);
            fireWaterCells = (int)Read(economy, "fire_water_cells", fireWaterCells);
            fireSpreadEverySeconds = Read(economy, "fire_spread_every_sec", fireSpreadEverySeconds);
            fireRestoreGraceSeconds = Read(economy, "fire_restore_grace_sec", fireRestoreGraceSeconds);
            fireSpreadChance = Read(economy, "fire_spread_chance", fireSpreadChance);
            fireHpSharePerSecond = Read(economy, "fire_hp_share_per_sec", fireHpSharePerSecond);
            fireStartStrength = Read(economy, "fire_start_strength", fireStartStrength);
            fireGrowPerSecond = Read(economy, "fire_grow_per_sec", fireGrowPerSecond);
            fireBucket = Read(economy, "fire_bucket", fireBucket);
            fireBucketBig = Read(economy, "fire_bucket_big", fireBucketBig);
            fireBucketBigLevel = (int)Read(economy, "fire_bucket_big_level", fireBucketBigLevel);
            fireBarrelLevel = (int)Read(economy, "fire_barrel_level", fireBarrelLevel);
            fireFastLevel = (int)Read(economy, "fire_fast_level", fireFastLevel);
            fireFastMultiplier = Read(economy, "fire_fast_mult", fireFastMultiplier);
            firePreventLevel = (int)Read(economy, "fire_prevent_level", firePreventLevel);
            firePreventMultiplier = Read(economy, "fire_prevent_mult", firePreventMultiplier);
            fireFillSeconds = Read(economy, "fire_fill_sec", fireFillSeconds);
            fireRainMultiplier = Read(economy, "fire_rain_mult", fireRainMultiplier);
            fireBannerShare = Read(economy, "fire_banner_share", fireBannerShare);
            fireBannerMinBuildings = Mathf.RoundToInt(Read(economy, "fire_banner_min_buildings", fireBannerMinBuildings));
            fireBannerMinBurnt = Mathf.RoundToInt(Read(economy, "fire_banner_min_burnt", fireBannerMinBurnt));
            fireSmallIsland = Mathf.RoundToInt(Read(economy, "fire_small_island", fireSmallIsland));
            fireSmallIslandMult = Read(economy, "fire_small_island_mult", fireSmallIslandMult);
            stormFromHallLevel = Mathf.RoundToInt(Read(economy, "storm_from_hall_level", stormFromHallLevel));
            fireCompShare = Read(economy, "fire_comp_share", fireCompShare);
            invasionRoarVolume = Read(economy, "inv_roar_volume", invasionRoarVolume);
            fireBannerWindowSeconds = Read(economy, "fire_banner_window_sec", fireBannerWindowSeconds);
            fireShieldSeconds = Read(economy, "fire_shield_sec", fireShieldSeconds);
            fireEndCrystals = (int)Read(economy, "fire_end_crystals", fireEndCrystals);
            visitEverySeconds = Read(economy, "visit_every_sec", visitEverySeconds);
            visitMinSeconds = Read(economy, "visit_min_sec", visitMinSeconds);
            visitMaxSeconds = Read(economy, "visit_max_sec", visitMaxSeconds);
            visitReachCells = (int)Read(economy, "visit_reach_cells", visitReachCells);
            visitMax = (int)Read(economy, "visit_max", visitMax);
            torchFromHallLevel = (int)Read(economy, "torch_from_hall_level", torchFromHallLevel);
            torchMin = (int)Read(economy, "torch_min", torchMin);
            torchMax = (int)Read(economy, "torch_max", torchMax);
            torchLightSeconds = Read(economy, "torch_light_sec", torchLightSeconds);
            stormEveryMinSeconds = Read(economy, "storm_every_min_sec", stormEveryMinSeconds);
            stormEveryMaxSeconds = Read(economy, "storm_every_max_sec", stormEveryMaxSeconds);
            stormCrossSeconds = Read(economy, "storm_cross_sec", stormCrossSeconds);
            stormRadiusCells = Read(economy, "storm_radius_cells", stormRadiusCells);
            strikeEveryMinSeconds = Read(economy, "strike_every_min_sec", strikeEveryMinSeconds);
            strikeEveryMaxSeconds = Read(economy, "strike_every_max_sec", strikeEveryMaxSeconds);
            strikeChance = Read(economy, "strike_chance", strikeChance);
            plagueEndCrystals = (int)Read(economy, "plague_end_crystals", plagueEndCrystals);
            portalMaxHealth = (int)Read(economy, "portal_max_health", portalMaxHealth);
            orcTowerHealth = (int)Read(economy, "orc_tower_health", orcTowerHealth);
            orcTowerDamage = (int)Read(economy, "orc_tower_damage", orcTowerDamage);
            orcTowerIntervalSeconds = Read(economy, "orc_tower_interval_seconds", orcTowerIntervalSeconds);
            orcTowerRangeMeters = Read(economy, "orc_tower_range_meters", orcTowerRangeMeters);
            orcTentHealth = (int)Read(economy, "orc_tent_health", orcTentHealth);
            orcTotemHealth = (int)Read(economy, "orc_totem_health", orcTotemHealth);
            orcGarrisonSize = (int)Read(economy, "orc_garrison_size", orcGarrisonSize);
            raidThrowerFromLevel = (int)Read(economy, "raid_thrower_from_level", raidThrowerFromLevel);
            raidThrowerEvery = (int)Read(economy, "raid_thrower_every", raidThrowerEvery);
            raidChiefFromLevel = (int)Read(economy, "raid_chief_from_level", raidChiefFromLevel);
            orcGarrisonRespawnSeconds = Read(economy, "orc_garrison_respawn_seconds", orcGarrisonRespawnSeconds);
            orcGarrisonGuardRadiusMeters = Read(economy, "orc_garrison_guard_radius_meters", orcGarrisonGuardRadiusMeters);
            portalHealthByLevel = new[] { portalMaxHealth,
                (int)Read(economy, "portal_max_health_2", 480), (int)Read(economy, "portal_max_health_3", 700) };
            orcTowerHealthByLevel = new[] { orcTowerHealth,
                (int)Read(economy, "orc_tower_health_2", 220), (int)Read(economy, "orc_tower_health_3", 300) };
            orcTowerDamageByLevel = new[] { orcTowerDamage,
                (int)Read(economy, "orc_tower_damage_2", 4), (int)Read(economy, "orc_tower_damage_3", 5) };
            orcTowerRangeByLevel = new[] { orcTowerRangeMeters,
                Read(economy, "orc_tower_range_meters_2", 7.5f), Read(economy, "orc_tower_range_meters_3", 8f) };
            orcGateTowerHealth = (int)Read(economy, "orc_gatetower_health", orcGateTowerHealth);
            orcGateTowerDamage = (int)Read(economy, "orc_gatetower_damage", orcGateTowerDamage);
            orcGateTowerRangeMeters = Read(economy, "orc_gatetower_range_meters", orcGateTowerRangeMeters);
            orcPalisadeHealthByLevel = new[] { (int)Read(economy, "orc_palisade_health", 60),
                (int)Read(economy, "orc_palisade_health_2", 100) };
            orcGateHealthByLevel = new[] { (int)Read(economy, "orc_gate_health", 120),
                (int)Read(economy, "orc_gate_health_2", 180) };
            orcTotemHealthByLevel = new[] { orcTotemHealth, (int)Read(economy, "orc_totem_health_2", 200) };
            orcStorehouseHealthByLevel = new[] { (int)Read(economy, "orc_storehouse_health", 150),
                (int)Read(economy, "orc_storehouse_health_2", 220) };
            orcBrutePitHealth = (int)Read(economy, "orc_brutepit_health", orcBrutePitHealth);
            orcThrowerRangeHealth = (int)Read(economy, "orc_thrower_range_health", orcThrowerRangeHealth);
            orcCampLevel2Score = (int)Read(economy, "orc_camp_level2_score", orcCampLevel2Score);
            orcCampLevel3Score = (int)Read(economy, "orc_camp_level3_score", orcCampLevel3Score);
            orcCampLevelScorePerRank = (int)Read(economy, "orc_camp_level_score_per_rank", orcCampLevelScorePerRank);
            orcCampLootCoins = (int)Read(economy, "orc_camp_loot_coins", orcCampLootCoins);
            orcCampLootWood = (int)Read(economy, "orc_camp_loot_wood", orcCampLootWood);
            orcCampLootStone = (int)Read(economy, "orc_camp_loot_stone", orcCampLootStone);
            orcCampBreatherSeconds = Read(economy, "orc_camp_breather_seconds", orcCampBreatherSeconds);
            mainPortalHealth = (int)Read(economy, "main_portal_health", mainPortalHealth);
            orcMainWallHealth = (int)Read(economy, "orc_main_wall_health", orcMainWallHealth);
            orcMainGateHealth = (int)Read(economy, "orc_main_gate_health", orcMainGateHealth);
            orcMainGateDamage = (int)Read(economy, "orc_main_gate_damage", orcMainGateDamage);
            orcMainGateRangeMeters = Read(economy, "orc_main_gate_range_meters", orcMainGateRangeMeters);
            orcMainTowerHealth = (int)Read(economy, "orc_main_tower_health", orcMainTowerHealth);
            orcMainTowerDamage = (int)Read(economy, "orc_main_tower_damage", orcMainTowerDamage);
            orcMainTowerRangeMeters = Read(economy, "orc_main_tower_range_meters", orcMainTowerRangeMeters);
            orcMainTotemHealth = (int)Read(economy, "orc_main_totem_health", orcMainTotemHealth);
            orcMainStorehouseHealth = (int)Read(economy, "orc_main_storehouse_health", orcMainStorehouseHealth);
            orcMainSpawnerHealth = (int)Read(economy, "orc_main_spawner_health", orcMainSpawnerHealth);
            orcChiefHouseHealth = (int)Read(economy, "orc_chief_house_health", orcChiefHouseHealth);
            orcChiefRespawnSeconds = Read(economy, "orc_chief_respawn_seconds", orcChiefRespawnSeconds);
            orcCageHealthByLevel = new[] { (int)Read(economy, "orc_cage_health", 120),
                (int)Read(economy, "orc_cage_health_2", 180), (int)Read(economy, "orc_cage_health_3", 260) };
            orcMainCageHealth = (int)Read(economy, "orc_main_cage_health", orcMainCageHealth);
            orcCagePrisonersByLevel = new[] { (int)Read(economy, "orc_cage_prisoners", 2),
                (int)Read(economy, "orc_cage_prisoners_2", 3), (int)Read(economy, "orc_cage_prisoners_3", 4) };
            orcMainCagePrisoners = (int)Read(economy, "orc_main_cage_prisoners", orcMainCagePrisoners);
            prisonerHealth = (int)Read(economy, "prisoner_health", prisonerHealth);
            prisonerWalkSpeed = Read(economy, "prisoner_walk_speed", prisonerWalkSpeed);
            orcMainTreasuryHealth = (int)Read(economy, "orc_main_treasury_health", orcMainTreasuryHealth);
            townHallMinDistanceToOrcs = Read(economy, "town_hall_min_distance_to_orcs", townHallMinDistanceToOrcs);
            orcTreasuryLootCoins = (int)Read(economy, "orc_treasury_loot_coins", orcTreasuryLootCoins);
            orcTreasuryLootIronBars = (int)Read(economy, "orc_treasury_loot_ironbar", orcTreasuryLootIronBars);
            orcTreasuryLootCopperBars = (int)Read(economy, "orc_treasury_loot_copperbar", orcTreasuryLootCopperBars);
            portalCount = (int)Read(economy, "portal_count", portalCount);
            portalDistanceFromTownHallMeters = Read(economy, "portal_distance_from_town_hall_meters", portalDistanceFromTownHallMeters);
            portalDistanceStepMeters = Read(economy, "portal_distance_step_meters", portalDistanceStepMeters);
            defenceAttackIntervalSeconds = Read(economy, "defence_attack_interval_seconds", defenceAttackIntervalSeconds);
            defenceAttackRangeMeters = Read(economy, "defence_attack_range_meters", defenceAttackRangeMeters);
            castleAttackRangeMultiplier = Read(economy, "castle_attack_range_mult", castleAttackRangeMultiplier);
            dayLengthSeconds = Read(economy, "day_length_seconds", dayLengthSeconds);
            combatSfxVolume = Read(economy, "combat_sfx_volume", combatSfxVolume);
            buildSfxVolume = Read(economy, "build_sfx_volume", buildSfxVolume);
            combatSfxHearRange = Read(economy, "combat_sfx_hear_range", combatSfxHearRange);
            combatSfxGapSeconds = Read(economy, "combat_sfx_gap_sec", combatSfxGapSeconds);
            combatSfxHitShare = Read(economy, "combat_sfx_hit_share", combatSfxHitShare);
            combatSfxVoices = (int)Read(economy, "combat_sfx_voices", combatSfxVoices);
            uiClickVolume = Read(economy, "ui_click_volume", uiClickVolume);
            coinsPerCitizenPerDay = Read(economy, "coins_per_citizen_per_day", coinsPerCitizenPerDay);
            taxHouseBonusPerLevel = Read(economy, "tax_house_bonus_per_level", taxHouseBonusPerLevel);
            decorCoinsCapPerResident = Read(economy, "decor_coins_cap_per_resident", decorCoinsCapPerResident);
            decorGiftSeconds = Read(economy, "decor_gift_seconds", decorGiftSeconds);
            decorGiftBonusRef = Read(economy, "decor_gift_bonus_ref", decorGiftBonusRef);
            decorGiftMinSeconds = Read(economy, "decor_gift_min_seconds", decorGiftMinSeconds);
            decorGiftCoinsBase = Read(economy, "decor_gift_coins_base", decorGiftCoinsBase);
            decorGiftCoinsPerBonus = Read(economy, "decor_gift_coins_per_bonus", decorGiftCoinsPerBonus);
            decorGiftCrystalChance = Read(economy, "decor_gift_crystal_chance", decorGiftCrystalChance);
            decorGiftCrystals = (int)Read(economy, "decor_gift_crystals", decorGiftCrystals);
            if (builderRepairHpSec == null || builderRepairHpSec.Length != 5) builderRepairHpSec = new float[5];
            for (var l = 1; l <= 5; l++) builderRepairHpSec[l - 1] = Read(economy, "builder_repair_hp_sec_" + l, builderRepairHpSec[l - 1] > 0f ? builderRepairHpSec[l - 1] : 3f + 2f * l);
            builderReachCells = Read(economy, "builder_reach_cells", builderReachCells);
            builderEnemyCells = Read(economy, "builder_enemy_cells", builderEnemyCells);
            builderWalkSpeed = Read(economy, "builder_walk_speed", builderWalkSpeed);
            islePortalHealth = Mathf.RoundToInt(Read(economy, "isle_portal_health", islePortalHealth));
            islePortalTowerCells = Read(economy, "isle_portal_tower_cells", islePortalTowerCells);
            islePortalGuardCells = Read(economy, "isle_portal_guard_cells", islePortalGuardCells);
            islePortalLootCoins = Mathf.RoundToInt(Read(economy, "isle_portal_loot_coins", islePortalLootCoins));
            islePortalLootWood = Mathf.RoundToInt(Read(economy, "isle_portal_loot_wood", islePortalLootWood));
            islePortalLootStone = Mathf.RoundToInt(Read(economy, "isle_portal_loot_stone", islePortalLootStone));
            islePortalLootCrystals = Mathf.RoundToInt(Read(economy, "isle_portal_loot_crystals", islePortalLootCrystals));
            for (var l = 0; l < taxHouseResearchCrystals.Length; l++) taxHouseResearchCrystals[l] = (int)Read(economy, $"tax_house_research_crystals_{l + 1}", taxHouseResearchCrystals[l]);
            for (var l = 0; l < crystalMineSeconds.Length; l++) crystalMineSeconds[l] = Read(economy, $"crystal_mine_seconds_{l + 1}", crystalMineSeconds[l]);
            for (var l = 0; l < crystalMineCap.Length; l++) crystalMineCap[l] = (int)Read(economy, $"crystal_mine_cap_{l + 1}", crystalMineCap[l]);
            crystalMineNoticeShare = Read(economy, "crystal_mine_notice_share", crystalMineNoticeShare);
            instantBuildCrystals = Mathf.Max(0, Mathf.RoundToInt(Read(economy, "instant_build_crystals", instantBuildCrystals)));
            researchInstantCrystals = Mathf.Max(0, Mathf.RoundToInt(Read(economy, "research_instant_crystals", researchInstantCrystals)));
            cameraSensitivityMin = Read(economy, "camera_sensitivity_min", cameraSensitivityMin);
            cameraSensitivityMax = Read(economy, "camera_sensitivity_max", cameraSensitivityMax);
            foodReassignEverySec = Read(economy, "food_reassign_every_sec", foodReassignEverySec);
            instantBuildStepSeconds = Mathf.Max(1f, Read(economy, "instant_build_step_sec", instantBuildStepSeconds));
            moveBuildingCrystals = Mathf.Max(0, Mathf.RoundToInt(Read(economy, "move_building_crystals", moveBuildingCrystals)));
            crystalMineNoticeRepeatSeconds = Read(economy, "crystal_mine_notice_repeat_sec", crystalMineNoticeRepeatSeconds);
            menuShopMineUsd = Read(economy, "menu_shop_mine_usd", menuShopMineUsd);
            menuShopMineGift = (int)Read(economy, "menu_shop_mine_gift", menuShopMineGift);
            menuShopMineSaleUsd = Read(economy, "menu_shop_mine_sale_usd", menuShopMineSaleUsd);
            menuShopMineSaleOffPercent = (int)Read(economy, "menu_shop_mine_sale_off_pct", menuShopMineSaleOffPercent);
            menuShopExitOfferHours = Read(economy, "menu_shop_exit_offer_hours", menuShopExitOfferHours);
            menuShopExitFreeVisits = (int)Read(economy, "menu_shop_exit_free_visits", menuShopExitFreeVisits);
            supportBannerFromLevel = (int)Read(economy, "support_banner_from_level", supportBannerFromLevel);
            for (var p = 0; p < piggyCap.Length; p++)
            {
                piggyCap[p] = (int)Read(economy, $"piggy_cap_{p + 1}", piggyCap[p]);
                piggyUsd[p] = Read(economy, $"piggy_usd_{p + 1}", piggyUsd[p]);
                piggyRefPack[p] = (int)Read(economy, $"piggy_ref_pack_{p + 1}", piggyRefPack[p]);
            }
            piggyBreakMin = (int)Read(economy, "piggy_break_min", piggyBreakMin);
            piggyMinuteCrystals = (int)Read(economy, "piggy_minute_crystals", piggyMinuteCrystals);
            piggyMinuteSeconds = Read(economy, "piggy_minute_seconds", piggyMinuteSeconds);
            piggyIdleSeconds = Read(economy, "piggy_idle_seconds", piggyIdleSeconds);
            piggyTasksResetHours = Read(economy, "piggy_tasks_reset_hours", piggyTasksResetHours);
            newsShownCount = Mathf.Max(1, Mathf.RoundToInt(Read(economy, "news_shown_count", newsShownCount)));
            newsAutoOpenHours = Mathf.Max(0f, Read(economy, "news_auto_open_hours", newsAutoOpenHours));
            piggyTasksPerSlot = (int)Read(economy, "piggy_tasks_per_slot", piggyTasksPerSlot);
            piggyFullBannerHours = Read(economy, "piggy_full_banner_hours", piggyFullBannerHours);
            menuShopExitMineChance = Read(economy, "menu_shop_exit_mine_chance", menuShopExitMineChance);
            for (var p = 0; p < menuShopPackSaleUsd.Length; p++)
            {
                menuShopPackSaleUsd[p] = Read(economy, $"menu_shop_pack_sale_usd_{p + 1}", menuShopPackSaleUsd[p]);
                menuShopPackSaleOffPercent[p] = (int)Read(economy, $"menu_shop_pack_sale_off_pct_{p + 1}", menuShopPackSaleOffPercent[p]);
            }
            for (var p = 0; p < menuShopPackCrystals.Length; p++)
            {
                menuShopPackCrystals[p] = (int)Read(economy, $"menu_shop_pack_crystals_{p + 1}", menuShopPackCrystals[p]);
                menuShopPackUsd[p] = Read(economy, $"menu_shop_pack_usd_{p + 1}", menuShopPackUsd[p]);
                menuShopPackBonusPercent[p] = (int)Read(economy, $"menu_shop_pack_bonus_pct_{p + 1}", menuShopPackBonusPercent[p]);
            }
            islandStartRocks = (int)Read(economy, "island_start_rocks", islandStartRocks);
            rockRespawnSeconds = Read(economy, "rock_respawn_sec", rockRespawnSeconds);
            rockRespawnShare = Read(economy, "rock_respawn_share", rockRespawnShare);
            loadingSecondsEnter = Read(economy, "loading_seconds_enter", loadingSecondsEnter);
            loadingSecondsExit = Read(economy, "loading_seconds_exit", loadingSecondsExit);
            loadingSecondsCampaignMap = Read(economy, "loading_seconds_campaign_map", loadingSecondsCampaignMap);
            archipelagoStartSeed = (int)Read(economy, "archipelago_start_seed", archipelagoStartSeed);
            tutorialRewardCrystals = (int)Read(economy, "tutorial_reward_crystals", tutorialRewardCrystals);
            tutorialOfferWindowSeconds = Read(economy, "tutorial_offer_window_sec", tutorialOfferWindowSeconds);
            tutorialOfferHallSeconds = Read(economy, "tutorial_offer_hall_sec", tutorialOfferHallSeconds);
            tutorialOfferStallSeconds = Read(economy, "tutorial_offer_stall_sec", tutorialOfferStallSeconds);
            tutorialOfferDay = (int)Read(economy, "tutorial_offer_day", tutorialOfferDay);
            tutorialOfferIdleSeconds = Read(economy, "tutorial_offer_idle_sec", tutorialOfferIdleSeconds);
            tutorialOfferRaidSeconds = Read(economy, "tutorial_offer_raid_sec", tutorialOfferRaidSeconds);
            tutorialOfferLowResource = (int)Read(economy, "tutorial_offer_low_res", tutorialOfferLowResource);
            tutorialOfferNoGainSeconds = Read(economy, "tutorial_offer_no_gain_sec", tutorialOfferNoGainSeconds);
            tutorialOfferMaxDeclines = (int)Read(economy, "tutorial_offer_max_declines", tutorialOfferMaxDeclines);
            shopSlotSeconds = Read(economy, "shop_slot_seconds", shopSlotSeconds);
            shopSlotStaggerSeconds = Read(economy, "shop_slot_stagger_seconds", shopSlotStaggerSeconds);
            shopBonusChance = Read(economy, "shop_bonus_chance", shopBonusChance);
            shopBonusMinSeconds = Read(economy, "shop_bonus_min_seconds", shopBonusMinSeconds);
            shopNoticeSeconds = Read(economy, "shop_notice_seconds", shopNoticeSeconds);
            uiInfoCloseSeconds = Read(economy, "ui_info_close_sec", uiInfoCloseSeconds);
            shopStarterDelaySeconds = Read(economy, "shop_starter_delay_seconds", shopStarterDelaySeconds);
            shopAdStubSeconds = Read(economy, "shop_ad_stub_seconds", shopAdStubSeconds);
            boosterSlots = Mathf.RoundToInt(Read(economy, "booster_slots", boosterSlots));
            boosterSlotRechargeSeconds = Read(economy, "booster_slot_recharge_sec", boosterSlotRechargeSeconds);
            boosterSlotRerollSeconds = Read(economy, "booster_slot_reroll_sec", boosterSlotRerollSeconds);
            hintFadeSeconds = Read(economy, "hint_fade_sec", hintFadeSeconds);
            hintRepeatSeconds = Read(economy, "hint_repeat_sec", hintRepeatSeconds);
            hintGraceSeconds = Read(economy, "hint_grace_sec", hintGraceSeconds);
            hintIgnoreLimit = Mathf.RoundToInt(Read(economy, "hint_ignore_limit", hintIgnoreLimit));
            hintShopOfferSeconds = Read(economy, "hint_shop_offer_sec", hintShopOfferSeconds);
            hintRepairDamaged = Mathf.RoundToInt(Read(economy, "hint_repair_damaged", hintRepairDamaged));
            hintLongBuildSeconds = Read(economy, "hint_long_build_sec", hintLongBuildSeconds);
            hintLongResearchSeconds = Read(economy, "hint_long_research_sec", hintLongResearchSeconds);
            hintSettlersLeft = Mathf.RoundToInt(Read(economy, "hint_settlers_left", hintSettlersLeft));
            hintSettlersFree = Mathf.RoundToInt(Read(economy, "hint_settlers_free", hintSettlersFree));
            hintCoinsBelow = Mathf.RoundToInt(Read(economy, "hint_coins_below", hintCoinsBelow));
            hintResourceBelow = Mathf.RoundToInt(Read(economy, "hint_resource_below", hintResourceBelow));
            hintWorkersMin = Mathf.RoundToInt(Read(economy, "hint_workers_min", hintWorkersMin));
            hintRaidNearCells = Read(economy, "hint_raid_near_cells", hintRaidNearCells);
            shopTimerWarnSeconds = Read(economy, "shop_timer_warn_seconds", shopTimerWarnSeconds);
            shopCrystalUsd = Read(economy, "shop_crystal_usd", shopCrystalUsd);
            shopAdCrystalsBase = Read(economy, "shop_ad_crystals_base", shopAdCrystalsBase);
            shopAdMaxAds = Read(economy, "shop_ad_max_ads", shopAdMaxAds);
            {
                var types = (Resources.ResourceType[])System.Enum.GetValues(typeof(Resources.ResourceType));
                var prices = new float[types.Length];
                for (var i = 0; i < types.Length; i++)
                {
                    var key = "shop_price10_" + types[i];
                    prices[i] = economy != null && economy.TryGetValue(key, out var v) ? v : ShopPrice10(types[i]);
                }
                shopPrice10 = prices;
            }
            tutorialBuildSeconds = Read(economy, "tutorial_build_sec", tutorialBuildSeconds);
            tutorialStartPeople = (int)Read(economy, "tutorial_start_people", tutorialStartPeople);
            tutorialKingHealBelow = Read(economy, "tutorial_king_heal_below", tutorialKingHealBelow);
            CityDefence.Read(key => economy != null && economy.TryGetValue(key, out var v) ? v : (float?)null);
            Escort.Read(key => economy != null && economy.TryGetValue(key, out var v) ? v : (float?)null);
            tutorialOrcDamageMult = Read(economy, "tutorial_orc_damage_mult", tutorialOrcDamageMult);
            tutorialOrcHealthMult = Read(economy, "tutorial_orc_health_mult", tutorialOrcHealthMult);
            tutorialGatherSeconds = Read(economy, "tutorial_gather_sec", tutorialGatherSeconds);
            tutorialPersonZoom = Read(economy, "tutorial_person_zoom", tutorialPersonZoom);
            tutorialFishShoals = (int)Read(economy, "tutorial_fish_shoals", tutorialFishShoals);
            tutorialPeopleHintSeconds = Read(economy, "tutorial_people_hint_sec", tutorialPeopleHintSeconds);
            tutorialBlinkSeconds = Read(economy, "tutorial_blink_sec", tutorialBlinkSeconds);
            hintSeconds = Read(economy, "hint_sec", hintSeconds);
            hintBlinkSeconds = Read(economy, "hint_blink_sec", hintBlinkSeconds);
            rateUsFirstMinutes = Read(economy, "rateus_first_min", rateUsFirstMinutes);
            rateUsGapMinutes = Read(economy, "rateus_gap_min", rateUsGapMinutes);
            rateUsRatedSessionMinutes = Read(economy, "rateus_rated_session_min", rateUsRatedSessionMinutes);
            rateUsFallbackMinutes = Read(economy, "rateus_fallback_min", rateUsFallbackMinutes);
            rateUsDelaySeconds = Read(economy, "rateus_delay_sec", rateUsDelaySeconds);
            rateUsWaitSeconds = Read(economy, "rateus_wait_sec", rateUsWaitSeconds);
            for (var i = 0; i < rateUsPeopleSteps.Length; i++)
                rateUsPeopleSteps[i] = (int)Read(economy, $"rateus_people_{i + 1}", rateUsPeopleSteps[i]);
            rateUsEventsOff.Clear();
            foreach (var key in RateUsEvents)
                if (Read(economy, "rateus_ev_" + key, 1f) < 0.5f) rateUsEventsOff.Add(key);
            for (var i = 0; i < dailyBonusCrystals.Length; i++)
                dailyBonusCrystals[i] = (int)Read(economy, $"daily_bonus_{i + 1}", dailyBonusCrystals[i]);
            dailyBonusAdMultiplier = Read(economy, "daily_bonus_ad_mult", dailyBonusAdMultiplier);
            dailyBonusFirst = Mathf.RoundToInt(Read(economy, "daily_bonus_first", dailyBonusFirst));
            devGiftCheckSeconds = Read(economy, "devgift_check_sec", devGiftCheckSeconds);
            devGiftHoldSeconds = Read(economy, "devgift_hold_sec", devGiftHoldSeconds);
            devGiftGapSeconds = Read(economy, "devgift_gap_sec", devGiftGapSeconds);
            devGiftMaxPerWorld = Mathf.RoundToInt(Read(economy, "devgift_max_per_world", devGiftMaxPerWorld));
            devGiftLowResource = Mathf.RoundToInt(Read(economy, "devgift_low_res", devGiftLowResource));
            devGiftWood = Mathf.RoundToInt(Read(economy, "devgift_wood", devGiftWood));
            devGiftStone = Mathf.RoundToInt(Read(economy, "devgift_stone", devGiftStone));
            devGiftFood = Mathf.RoundToInt(Read(economy, "devgift_food", devGiftFood));
            devGiftCoins = Mathf.RoundToInt(Read(economy, "devgift_coins", devGiftCoins));
            devGiftCrystals = Mathf.RoundToInt(Read(economy, "devgift_crystals", devGiftCrystals));
            rateUsAfterHazardSeconds = Read(economy, "rateus_after_hazard_sec", rateUsAfterHazardSeconds);
            rateUsLossWindowSeconds = Read(economy, "rateus_loss_window_sec", rateUsLossWindowSeconds);
            rateUsLossShare = Read(economy, "rateus_loss_share", rateUsLossShare);
            tutorialRaidCameraSeconds = Read(economy, "tutorial_raid_camera_sec", tutorialRaidCameraSeconds);
            victoryDelaySeconds = Read(economy, "victory_delay_sec", victoryDelaySeconds);
            tutorialRaidOrcs = (int)Read(economy, "tutorial_raid_orcs", tutorialRaidOrcs);
            tutorialPeopleCap = (int)Read(economy, "tutorial_people_cap", tutorialPeopleCap);
            analyticsSnapshotDays = (int)Read(economy, "analytics_snapshot_days", analyticsSnapshotDays);
            tutorialPortalSeconds = Read(economy, "tutorial_portal_sec", tutorialPortalSeconds);
            tutorialZoneScale = Read(economy, "tutorial_zone_scale", tutorialZoneScale);
            tutorialBirthSeconds = Read(economy, "tutorial_birth_sec", tutorialBirthSeconds);
            tutorialOrcGuards = (int)Read(economy, "tutorial_orc_guards", tutorialOrcGuards);
            wallWalkFromLevel = (int)Read(economy, "wall_walk_from_level", wallWalkFromLevel);
            for (var l = 0; l < wallWalkHeight.Length; l++) wallWalkHeight[l] = Read(economy, $"wall_walk_height_{l + 3}", wallWalkHeight[l]);
            wallRangeBonusCells = Read(economy, "wall_range_bonus_cells", wallRangeBonusCells);
            wallSeekRadiusCells = Read(economy, "wall_seek_radius_cells", wallSeekRadiusCells);
            wallClimbSeconds = Read(economy, "wall_climb_sec", wallClimbSeconds);
            wallJumpHealthShare = Read(economy, "wall_jump_health_share", wallJumpHealthShare);
            siegeGangwayHeight = Read(economy, "siege_gangway_height", siegeGangwayHeight);
            moatResearchCrystals = (int)Read(economy, "moat_research_crystals", moatResearchCrystals);
            moatSpeedMultiplier = Read(economy, "moat_speed_multiplier", moatSpeedMultiplier);
            moatWadeDepth = Read(economy, "moat_wade_depth", moatWadeDepth);
            bridgeDeckHeight = Read(economy, "bridge_deck_height", bridgeDeckHeight);
            botRelationsStart = Read(economy, "bot_relations_start", botRelationsStart);
            botTradeMinScore = Read(economy, "bot_trade_min_score", botTradeMinScore);
            botWarDeclareScoreLoss = Read(economy, "bot_war_declare_score_loss", botWarDeclareScoreLoss);
            diplomacyRelationsFallPerDay = Read(economy, "diplomacy_relations_fall_per_day", diplomacyRelationsFallPerDay);
            var giftSizes = new[] { "small", "medium", "large" };
            for (var g = 0; g < 3; g++)
            {
                diplomacyGiftCoins[g] = Mathf.Max(0, Mathf.RoundToInt(Read(economy, "diplomacy_gift_" + giftSizes[g] + "_coins", diplomacyGiftCoins[g])));
                diplomacyGiftRelations[g] = Mathf.RoundToInt(Read(economy, "diplomacy_gift_" + giftSizes[g] + "_relations", diplomacyGiftRelations[g]));
            }
            diplomacyHelpEveryDays = Mathf.Max(1f, Read(economy, "diplomacy_help_every_days", diplomacyHelpEveryDays));
            diplomacyHelpSendRelations = Mathf.RoundToInt(Read(economy, "diplomacy_help_send_relations", diplomacyHelpSendRelations));
            diplomacyHelpRefuseRelations = Mathf.RoundToInt(Read(economy, "diplomacy_help_refuse_relations", diplomacyHelpRefuseRelations));
            diplomacyBotGiftMinScore = Read(economy, "diplomacy_bot_gift_min_score", diplomacyBotGiftMinScore);
            diplomacyBotGiftChanceAtMin = Read(economy, "diplomacy_bot_gift_chance_at_min", diplomacyBotGiftChanceAtMin);
            diplomacyBotGiftChanceAtMax = Read(economy, "diplomacy_bot_gift_chance_at_max", diplomacyBotGiftChanceAtMax);
            diplomacyBotGiftItems = Mathf.Clamp(Mathf.RoundToInt(Read(economy, "diplomacy_bot_gift_items", diplomacyBotGiftItems)), 1, 3);
            diplomacyBotGiftPerLevel = Read(economy, "diplomacy_bot_gift_per_level", diplomacyBotGiftPerLevel);
            diplomacyWarChanceAtMinus100 = Read(economy, "diplomacy_war_chance_at_minus100", diplomacyWarChanceAtMinus100);
            diplomacyEdgeScore = Read(economy, "diplomacy_edge_score", diplomacyEdgeScore);
            diplomacyTradeOffers = Mathf.Clamp(Mathf.RoundToInt(Read(economy, "diplomacy_trade_offers", diplomacyTradeOffers)), 1, 10);
            diplomacyTradeDeals = Mathf.Max(1, Mathf.RoundToInt(Read(economy, "diplomacy_trade_deals", diplomacyTradeDeals)));
            diplomacyTradeRefreshSeconds = Mathf.Max(30f, Read(economy, "diplomacy_trade_refresh_sec", diplomacyTradeRefreshSeconds));
            diplomacyTradeRefreshCrystals = Mathf.Max(0, Mathf.RoundToInt(Read(economy, "diplomacy_trade_refresh_crystals", diplomacyTradeRefreshCrystals)));
            diplomacyTradeBonusPerLevel = Read(economy, "diplomacy_trade_bonus_per_level", diplomacyTradeBonusPerLevel);
            diplomacyHallRazedCrystals = Mathf.Max(0, Mathf.RoundToInt(Read(economy, "diplomacy_hall_razed_crystals", diplomacyHallRazedCrystals)));
            botRebuildCalmSeconds = Read(economy, "bot_rebuild_calm_sec", botRebuildCalmSeconds);
            botRebuildEveryRaids = Mathf.RoundToInt(Read(economy, "bot_rebuild_every_raids", botRebuildEveryRaids));
            botCalmRadiusCells = Read(economy, "bot_calm_radius_cells", botCalmRadiusCells);
            botGarrisonRespawnSeconds = Read(economy, "bot_garrison_respawn_sec", botGarrisonRespawnSeconds);
            botGarrisonPatrols = Mathf.RoundToInt(Read(economy, "bot_garrison_patrols", botGarrisonPatrols));
            botGarrisonPatrolSize = Mathf.RoundToInt(Read(economy, "bot_garrison_patrol_size", botGarrisonPatrolSize));
            botGarrisonArchers = Mathf.RoundToInt(Read(economy, "bot_garrison_archers", botGarrisonArchers));
            botGarrisonLevel = Mathf.RoundToInt(Read(economy, "bot_garrison_level", botGarrisonLevel));
            botRaidFirstSeconds = Read(economy, "bot_raid_first_sec", botRaidFirstSeconds);
            botRaidIntervalSeconds = Read(economy, "bot_raid_interval_sec", botRaidIntervalSeconds);
            botRaidSize = Mathf.RoundToInt(Read(economy, "bot_raid_size", botRaidSize));
            botRaidLevel = Mathf.RoundToInt(Read(economy, "bot_raid_level", botRaidLevel));
            botWarRaidFirstSeconds = Read(economy, "bot_war_raid_first_sec", botWarRaidFirstSeconds);
            botWarRaidIntervalSeconds = Read(economy, "bot_war_raid_interval_sec", botWarRaidIntervalSeconds);
            botWarLevel = Mathf.RoundToInt(Read(economy, "bot_war_level", botWarLevel));
            botWarEscorts = Mathf.RoundToInt(Read(economy, "bot_war_escorts", botWarEscorts));
            botWarGuardRadiusCells = Read(economy, "bot_war_guard_radius_cells", botWarGuardRadiusCells);
            botWarContributionBase = Mathf.RoundToInt(Read(economy, "bot_war_contribution_base", botWarContributionBase));
            botWarContributionPerWave = Mathf.RoundToInt(Read(economy, "bot_war_contribution_per_wave", botWarContributionPerWave));
            botWarContributionHallDiscount = Read(economy, "bot_war_contribution_hall_discount", botWarContributionHallDiscount);
            botWarCoinsPerCrystal = Mathf.RoundToInt(Read(economy, "bot_war_coins_per_crystal", botWarCoinsPerCrystal));
            botWarContributionPerBuilding = Mathf.RoundToInt(Read(economy, "bot_war_contribution_per_building", botWarContributionPerBuilding));
            botWarContributionMin = Mathf.RoundToInt(Read(economy, "bot_war_contribution_min", botWarContributionMin));
            botWarStartWaveStep = Mathf.RoundToInt(Read(economy, "bot_war_start_wave_step", botWarStartWaveStep));
            moatPathCost = Read(economy, "moat_path_cost", moatPathCost);
            drawbridgeRaiseRadiusCells = Read(economy, "drawbridge_raise_radius_cells", drawbridgeRaiseRadiusCells);
            drawbridgeRaiseDegrees = Read(economy, "drawbridge_raise_degrees", drawbridgeRaiseDegrees);
            drawbridgeRaiseSeconds = Read(economy, "drawbridge_raise_sec", drawbridgeRaiseSeconds);
            decayPerDayAtLevel1 = Read(economy, "decay_per_day_at_level1", decayPerDayAtLevel1);
            decayPenaltyThreshold = Read(economy, "decay_penalty_threshold", decayPenaltyThreshold);
            minDecayProductionMultiplier = Read(economy, "min_decay_production_multiplier", minDecayProductionMultiplier);
            repairCostFraction = Read(economy, "repair_cost_fraction", repairCostFraction);
            demolishRefundFraction = Read(economy, "demolish_refund_fraction", demolishRefundFraction);
            woodPerTree = (int)Read(economy, "wood_per_tree", woodPerTree);
            stonePerRock = (int)Read(economy, "stone_per_rock", stonePerRock);
            woodPerHarvest = (int)Read(economy, "wood_per_harvest", woodPerHarvest);
            stonePerHarvest = (int)Read(economy, "stone_per_harvest", stonePerHarvest);
            for (var i = 0; i < stoneRockSizes.Length; i++)
            {
                stoneRockSizes[i] = (int)Read(economy, $"stone_rock_size_{i + 1}", stoneRockSizes[i]);
            }
            harvestSeconds = Read(economy, "harvest_seconds", harvestSeconds);
            baseCapacityMaterials = (int)Read(economy, "base_capacity_materials", baseCapacityMaterials);
            baseCapacityFood = (int)Read(economy, "base_capacity_food", baseCapacityFood);
            baseCapacityValuables = (int)Read(economy, "base_capacity_valuables", baseCapacityValuables);
            baseCapacityGrain = (int)Read(economy, "base_capacity_grain", baseCapacityGrain);
            foodPerMouthPerDay = Read(economy, "food_per_mouth_per_day", foodPerMouthPerDay);
            hungryDaysBeforeDeaths = (int)Read(economy, "hungry_days_before_deaths", hungryDaysBeforeDeaths);
            starveLeaveIntervalSeconds = Read(economy, "starve_leave_interval_sec", starveLeaveIntervalSeconds);
            crowdedLeaveIntervalSeconds = Read(economy, "crowded_leave_interval_sec", crowdedLeaveIntervalSeconds);
            eventCaptionSeconds = Read(economy, "event_caption_sec", eventCaptionSeconds);
            foodVarietyTarget = (int)Read(economy, "food_variety_target", foodVarietyTarget);
            deathsMemoryDays = (int)Read(economy, "deaths_memory_days", deathsMemoryDays);
            happinessPenaltyPerDeath = (int)Read(economy, "happiness_penalty_per_death", happinessPenaltyPerDeath);
            happinessPerCitizenTarget = Read(economy, "happiness_per_citizen_target", happinessPerCitizenTarget);
            researchSecondsPerWorker = Read(economy, "research_seconds_per_worker", researchSecondsPerWorker);
            researchFreeWorkers = (int)Read(economy, "research_free_workers", researchFreeWorkers);
            researchCancelRefundPercent = (int)Read(economy, "research_cancel_refund_percent", researchCancelRefundPercent);
            researchMinSeconds = Read(economy, "research_min_seconds", researchMinSeconds);
            researchCrystals = (int)Read(economy, "research_crystals", researchCrystals);
            researchCrystalsFromLevel = (int)Read(economy, "research_crystals_from_level", researchCrystalsFromLevel);
            migrationHappinessThreshold = (int)Read(economy, "migration_happiness_threshold", migrationHappinessThreshold);
            migrationArriveIntervalAtThresholdSeconds = Read(economy, "migration_arrive_interval_at_threshold_sec", migrationArriveIntervalAtThresholdSeconds);
            migrationArriveIntervalAtFullSeconds = Read(economy, "migration_arrive_interval_at_full_sec", migrationArriveIntervalAtFullSeconds);
            migrationLeaveIntervalAtThresholdSeconds = Read(economy, "migration_leave_interval_at_threshold_sec", migrationLeaveIntervalAtThresholdSeconds);
            migrationLeaveIntervalAtZeroSeconds = Read(economy, "migration_leave_interval_at_zero_sec", migrationLeaveIntervalAtZeroSeconds);
            migrationMinPopulation = (int)Read(economy, "migration_min_population", migrationMinPopulation);
            settlingInSeconds = Read(economy, "settling_in_seconds", settlingInSeconds);
            kingMaxHealth = (int)Read(economy, "king_max_health", kingMaxHealth);
            kingAttackDamage = (int)Read(economy, "king_attack_damage", kingAttackDamage);
            kingAttackIntervalSeconds = Read(economy, "king_attack_interval_sec", kingAttackIntervalSeconds);
            kingAttackRange = Read(economy, "king_attack_range", kingAttackRange);
            kingWalkSpeed = Read(economy, "king_walk_speed", kingWalkSpeed);
            kingEngageRadius = Read(economy, "king_engage_radius", kingEngageRadius);
            kingHealthPerLevel = (int)Read(economy, "king_health_per_level", kingHealthPerLevel);
            kingDamagePerLevel = (int)Read(economy, "king_damage_per_level", kingDamagePerLevel);
            kingXpPerLevel = (int)Read(economy, "king_xp_per_level", kingXpPerLevel);
            kingMaxLevel = (int)Read(economy, "king_max_level", kingMaxLevel);
            kingRespawnBaseSeconds = Read(economy, "king_respawn_base_sec", kingRespawnBaseSeconds);
            kingRespawnPerLevelSeconds = Read(economy, "king_respawn_per_level_sec", kingRespawnPerLevelSeconds);
            shipRepairWoodPerHp = Read(economy, "ship_repair_wood_per_hp", shipRepairWoodPerHp);
            shipRepairReachMeters = Read(economy, "ship_repair_reach_meters", shipRepairReachMeters);
            shipIdleReturnSeconds = Read(economy, "ship_idle_return_sec", shipIdleReturnSeconds);
            shipHomeReachCells = Read(economy, "ship_home_reach_cells", shipHomeReachCells);
            orcShipyardHealth = (int)Read(economy, "orc_shipyard_health", orcShipyardHealth);
            orcShipyardDamage = (int)Read(economy, "orc_shipyard_damage", orcShipyardDamage);
            orcShipyardRangeMeters = Read(economy, "orc_shipyard_range_meters", orcShipyardRangeMeters);
            orcShipyardRebuildSeconds = Read(economy, "orc_shipyard_rebuild_seconds", orcShipyardRebuildSeconds);
            orcFleetEscorts = (int)Read(economy, "orc_fleet_escorts", orcFleetEscorts);
            forestCellsPerTree = Read(economy, "archipelago_forest_cells_per_tree", forestCellsPerTree);
            archipelagoTreesMin = (int)Read(economy, "archipelago_trees_min", archipelagoTreesMin);
            archipelagoTreesMax = (int)Read(economy, "archipelago_trees_max", archipelagoTreesMax);
            stonyCellsPerRock = Read(economy, "archipelago_stony_cells_per_rock", stonyCellsPerRock);
            archipelagoRocksMin = (int)Read(economy, "archipelago_rocks_min", archipelagoRocksMin);
            archipelagoRocksMax = (int)Read(economy, "archipelago_rocks_max", archipelagoRocksMax);
            rocksScatteredShare = Read(economy, "archipelago_rocks_scattered_share", rocksScatteredShare);
            sceneryStreamSquare = Read(economy, "scenery_stream_square_cells", sceneryStreamSquare);
            dungeonEntranceCount = (int)Read(economy, "dungeon_entrance_count", dungeonEntranceCount);
            dungeonEnterReach = Read(economy, "dungeon_enter_reach_cells", dungeonEnterReach);
            dungeonWadeSpeedMultiplier = Read(economy, "dungeon_wade_speed_multiplier", dungeonWadeSpeedMultiplier);
            dungeonRevealCells = (int)Read(economy, "dungeon_reveal_cells", dungeonRevealCells);
            dungeonCameraDistance = Read(economy, "dungeon_camera_distance", dungeonCameraDistance);
            dungeonCameraPitch = Read(economy, "dungeon_camera_pitch", dungeonCameraPitch);
            dungeonGuardRadius = Read(economy, "dungeon_monster_guard_radius", dungeonGuardRadius);
            dungeonBossGuardRadius = Read(economy, "dungeon_boss_guard_radius", dungeonBossGuardRadius);
            dungeonMonsterLevel1 = (int)Read(economy, "dungeon_monster_level_1", dungeonMonsterLevel1);
            dungeonMonsterLevel2 = (int)Read(economy, "dungeon_monster_level_2", dungeonMonsterLevel2);
            dungeonMonsterLevel3 = (int)Read(economy, "dungeon_monster_level_3", dungeonMonsterLevel3);
            dungeonCoinsPerHealth = Read(economy, "dungeon_coins_per_health", dungeonCoinsPerHealth);
            dungeonXpShare = Read(economy, "dungeon_xp_share", dungeonXpShare);
            dungeonBossCoins = (int)Read(economy, "dungeon_boss_coins", dungeonBossCoins);
            dungeonBossCrystals = (int)Read(economy, "dungeon_boss_crystals", dungeonBossCrystals);
            dungeonBossWood = (int)Read(economy, "dungeon_boss_wood", dungeonBossWood);
            dungeonBossStone = (int)Read(economy, "dungeon_boss_stone", dungeonBossStone);
            dungeonBossGold = (int)Read(economy, "dungeon_boss_gold", dungeonBossGold);
            dungeonEngageFactor = Read(economy, "dungeon_engage_factor", dungeonEngageFactor);
            dungeonRangedRangeFactor = Read(economy, "dungeon_ranged_range_factor", dungeonRangedRangeFactor);
            lairRats = (int)Read(economy, "dungeon_lair_rats", lairRats);
            dungeonBossThemeLairs = (int)Read(economy, "dungeon_boss_theme_lairs", dungeonBossThemeLairs);
            dungeonMonsterWakeMargin = Read(economy, "dungeon_monster_wake_margin", dungeonMonsterWakeMargin);
            dungeonCrystalsPerRoom = (int)Read(economy, "dungeon_crystals_per_room", dungeonCrystalsPerRoom);
            dungeonCrystalsLone = (int)Read(economy, "dungeon_crystals_lone", dungeonCrystalsLone);
            dungeonCrystalPickReach = Read(economy, "dungeon_crystal_pick_reach", dungeonCrystalPickReach);
            dungeonCrystalFloat = Read(economy, "dungeon_crystal_float", dungeonCrystalFloat);
            dungeonLairPackShare = Read(economy, "dungeon_lair_pack_share", dungeonLairPackShare);
            dungeonGuardRoomShare = Read(economy, "dungeon_guard_room_share", dungeonGuardRoomShare);
            dungeonGuardSingleShare = Read(economy, "dungeon_guard_single_share", dungeonGuardSingleShare);
            dungeonGuardBossReach = Read(economy, "dungeon_guard_boss_reach", dungeonGuardBossReach);
            dungeonPatrolSize = (int)Read(economy, "dungeon_patrol_size", dungeonPatrolSize);
            dungeonPatrolPauseSeconds = Read(economy, "dungeon_patrol_pause_sec", dungeonPatrolPauseSeconds);
            lairBats = (int)Read(economy, "dungeon_lair_bats", lairBats);
            lairSpiders = (int)Read(economy, "dungeon_lair_spiders", lairSpiders);
            lairSpiderlings = (int)Read(economy, "dungeon_lair_spiderlings", lairSpiderlings);
            lairSkeletons = (int)Read(economy, "dungeon_lair_skeletons", lairSkeletons);
            lairKobolds = (int)Read(economy, "dungeon_lair_kobolds", lairKobolds);
            lairStoneGolems = (int)Read(economy, "dungeon_lair_stone_golems", lairStoneGolems);
            spiderPoisonSeconds = Read(economy, "dungeon_spider_poison_sec", spiderPoisonSeconds);
            spiderPoisonKeep = Read(economy, "dungeon_spider_poison_keep", spiderPoisonKeep);
            skeletonGetUpSeconds = Read(economy, "dungeon_skeleton_getup_sec", skeletonGetUpSeconds);
            skeletonGetUpHealth = Read(economy, "dungeon_skeleton_getup_health", skeletonGetUpHealth);
            queenWebEvery = Read(economy, "dungeon_queen_web_every_sec", queenWebEvery);
            queenWebStun = Read(economy, "dungeon_queen_web_stun_sec", queenWebStun);
            queenWebRange = Read(economy, "dungeon_queen_web_range", queenWebRange);
            queenBroodEvery = Read(economy, "dungeon_queen_brood_every_sec", queenBroodEvery);
            queenBroodCount = (int)Read(economy, "dungeon_queen_brood_count", queenBroodCount);
            queenCocoonSeconds = Read(economy, "dungeon_queen_cocoon_sec", queenCocoonSeconds);
            queenCocoonBrood = (int)Read(economy, "dungeon_queen_cocoon_brood", queenCocoonBrood);
            queenCocoonHeal = Read(economy, "dungeon_queen_cocoon_heal", queenCocoonHeal);
            golemSlamEvery = Read(economy, "dungeon_golem_slam_every_sec", golemSlamEvery);
            golemSlamRadius = Read(economy, "dungeon_golem_slam_radius", golemSlamRadius);
            golemSlamDamage = Read(economy, "dungeon_golem_slam_damage_mult", golemSlamDamage);
            golemBoulderEvery = Read(economy, "dungeon_golem_boulder_every_sec", golemBoulderEvery);
            golemBoulderRange = Read(economy, "dungeon_golem_boulder_range", golemBoulderRange);
            golemArmour = Read(economy, "dungeon_golem_armour", golemArmour);
            lair2DrownedRats = (int)Read(economy, "dungeon2_lair_drowned_rats", lair2DrownedRats);
            lair2DwarfSkeletons = (int)Read(economy, "dungeon2_lair_dwarf_skeletons", lair2DwarfSkeletons);
            lair2ForgeSpirits = (int)Read(economy, "dungeon2_lair_forge_spirits", lair2ForgeSpirits);
            lair2DrownedDwarfs = (int)Read(economy, "dungeon2_lair_drowned_dwarfs", lair2DrownedDwarfs);
            lair2Eels = (int)Read(economy, "dungeon2_lair_eels", lair2Eels);
            lair2StoneGuards = (int)Read(economy, "dungeon2_lair_stone_guards", lair2StoneGuards);
            dungeon2LoneEels = (int)Read(economy, "dungeon2_lone_eels", dungeon2LoneEels);
            dungeon2EelSpacing = Read(economy, "dungeon2_eel_spacing", dungeon2EelSpacing);
            dwarfSkeletonArmour = Read(economy, "dungeon_dwarf_skeleton_armour", dwarfSkeletonArmour);
            ambushReach = Read(economy, "dungeon_ambush_reach", ambushReach);
            ambushRiseSeconds = Read(economy, "dungeon_ambush_rise_sec", ambushRiseSeconds);
            kingSlamEvery = Read(economy, "dungeon_king_slam_every_sec", kingSlamEvery);
            kingSlamRadius = Read(economy, "dungeon_king_slam_radius", kingSlamRadius);
            kingSlamDamage = Read(economy, "dungeon_king_slam_damage_mult", kingSlamDamage);
            kingGuardsEvery = Read(economy, "dungeon_king_guards_every_sec", kingGuardsEvery);
            kingGuardsCount = (int)Read(economy, "dungeon_king_guards_count", kingGuardsCount);
            kingThroneGuards = (int)Read(economy, "dungeon_king_throne_guards", kingThroneGuards);
            kingThroneSeconds = Read(economy, "dungeon_king_throne_sec", kingThroneSeconds);
            kingThroneHeal = Read(economy, "dungeon_king_throne_heal", kingThroneHeal);
            serpentDiveEvery = Read(economy, "dungeon_serpent_dive_every_sec", serpentDiveEvery);
            serpentDiveSeconds = Read(economy, "dungeon_serpent_dive_sec", serpentDiveSeconds);
            serpentSurfaceReach = Read(economy, "dungeon_serpent_surface_reach", serpentSurfaceReach);
            serpentSpitStun = Read(economy, "dungeon_serpent_spit_stun_sec", serpentSpitStun);
            dungeon2CrystalsPerRoom = (int)Read(economy, "dungeon2_crystals_per_room", dungeon2CrystalsPerRoom);
            dungeonChestReach = Read(economy, "dungeon_chest_reach", dungeonChestReach);
            dungeonLavaDamagePerSecond = Read(economy, "dungeon_lava_damage_per_second", dungeonLavaDamagePerSecond);
            lair3FireImps = (int)Read(economy, "dungeon3_lair_fire_imps", lair3FireImps);
            lair3LavaHounds = (int)Read(economy, "dungeon3_lair_lava_hounds", lair3LavaHounds);
            lair3Salamanders = (int)Read(economy, "dungeon3_lair_salamanders", lair3Salamanders);
            lair3EmberCultists = (int)Read(economy, "dungeon3_lair_ember_cultists", lair3EmberCultists);
            lair3ObsidianGolems = (int)Read(economy, "dungeon3_lair_obsidian_golems", lair3ObsidianGolems);
            lair3MagmaSpawn = (int)Read(economy, "dungeon3_lair_magma_spawn", lair3MagmaSpawn);
            dungeon3CrystalsPerRoom = (int)Read(economy, "dungeon3_crystals_per_room", dungeon3CrystalsPerRoom);
            dragonBreathEvery = Read(economy, "dragon_breath_every", dragonBreathEvery);
            dragonBreathRange = Read(economy, "dragon_breath_range", dragonBreathRange);
            dragonBreathAngle = Read(economy, "dragon_breath_angle", dragonBreathAngle);
            dragonBreathDamage = Read(economy, "dragon_breath_damage", dragonBreathDamage);
            dragonFlightEvery = Read(economy, "dragon_flight_every", dragonFlightEvery);
            dragonFlightSeconds = Read(economy, "dragon_flight_seconds", dragonFlightSeconds);
            dragonFlightReach = Read(economy, "dragon_flight_reach", dragonFlightReach);
            dragonLandingRadius = Read(economy, "dragon_landing_radius", dragonLandingRadius);
            dragonLandingDamage = Read(economy, "dragon_landing_damage", dragonLandingDamage);
            titanRiseReach = Read(economy, "titan_rise_reach", titanRiseReach);
            titanRiseSeconds = Read(economy, "titan_rise_seconds", titanRiseSeconds);
            titanShedEvery = Read(economy, "titan_shed_every", titanShedEvery);
            titanShedCount = (int)Read(economy, "titan_shed_count", titanShedCount);
            tideLowSeconds = Read(economy, "dungeon3_tide_low_seconds", tideLowSeconds);
            tideWarnSeconds = Read(economy, "dungeon3_tide_warn_seconds", tideWarnSeconds);
            tideHighSeconds = Read(economy, "dungeon3_tide_high_seconds", tideHighSeconds);
            bridgeFallDelay = Read(economy, "dungeon3_bridge_fall_delay", bridgeFallDelay);
            bridgeReformSeconds = Read(economy, "dungeon3_bridge_reform_seconds", bridgeReformSeconds);
            dungeonChestWood = (int)Read(economy, "dungeon_chest_wood", dungeonChestWood);
            dungeonChestStone = (int)Read(economy, "dungeon_chest_stone", dungeonChestStone);
            dungeonChestGold = (int)Read(economy, "dungeon_chest_gold", dungeonChestGold);
            dungeonChestCoins = (int)Read(economy, "dungeon_chest_coins", dungeonChestCoins);
            fertilePatchesPerIsland = (int)Read(economy, "fertile_patches_per_island", fertilePatchesPerIsland);
            fertileMinCoastCells = (int)Read(economy, "fertile_min_coast_cells", fertileMinCoastCells);
            fishShoalShoreMeters = Read(economy, "fish_shoal_shore_meters", fishShoalShoreMeters);
            fishShoalMinSpacing = Read(economy, "fish_shoal_min_spacing", fishShoalMinSpacing);
            dungeonHirelingMax = (int)Read(economy, "dungeon_hireling_max", dungeonHirelingMax);
            dungeonHirelingFollowCells = Read(economy, "dungeon_hireling_follow_cells", dungeonHirelingFollowCells);
            dungeonHirelingLeashCells = Read(economy, "dungeon_hireling_leash_cells", dungeonHirelingLeashCells);
            for (var i = 0; i < PotionIds.Length; i++)
            {
                potionCoins[i] = (int)Read(economy, $"potion_{PotionIds[i]}_coins", potionCoins[i]);
                potionSeconds[i] = Read(economy, $"potion_{PotionIds[i]}_seconds", potionSeconds[i]);
                potionPower[i] = Read(economy, $"potion_{PotionIds[i]}_power", potionPower[i]);
            }
            fertilePatchRadius = Read(economy, "fertile_patch_radius", fertilePatchRadius);
            fertileFarmBonus = Read(economy, "fertile_farm_bonus", fertileFarmBonus);
            fishShoalCount = (int)Read(economy, "fish_shoal_count", fishShoalCount);
            fishShoalStock = (int)Read(economy, "fish_shoal_stock", fishShoalStock);
            fishShoalBonus = Read(economy, "fish_shoal_bonus", fishShoalBonus);
            fishHutReachMeters = Read(economy, "fish_hut_reach_meters", fishHutReachMeters);
            fishShoalRespawnSeconds = Read(economy, "fish_shoal_respawn_seconds", fishShoalRespawnSeconds);
            lighthouseRangeMeters = Read(economy, "lighthouse_range_meters", lighthouseRangeMeters);
            lighthouseRevealCells = (int)Read(economy, "lighthouse_reveal_cells", lighthouseRevealCells);
            lighthouseRevealCoins = (int)Read(economy, "lighthouse_reveal_coins", lighthouseRevealCoins);
            lighthouseCooldownSeconds = Read(economy, "lighthouse_cooldown_seconds", lighthouseCooldownSeconds);
            lighthouseCoastCells = (int)Read(economy, "lighthouse_coast_cells", lighthouseCoastCells);
            lighthouseLightCells = new int[5];
            for (var level = 1; level <= 5; level++)
                lighthouseLightCells[level - 1] = (int)Read(economy, "lighthouse_light_cells_" + level, 45 + (level - 1) * 9);
            islandStartCoal = (int)Read(economy, "island_start_coal", islandStartCoal);
            islandStartCopper = (int)Read(economy, "island_start_copper", islandStartCopper);
            islandIronVeins = (int)Read(economy, "island_iron_veins", islandIronVeins);
            islandIronCoal = (int)Read(economy, "island_iron_coal", islandIronCoal);
            islandCopperVeins = (int)Read(economy, "island_copper_veins", islandCopperVeins);
            islandGoldVeins = (int)Read(economy, "island_gold_veins", islandGoldVeins);
            islandStoneCoal = (int)Read(economy, "island_stone_coal", islandStoneCoal);
            islandVeinShoreGap = (int)Read(economy, "island_vein_shore_gap", islandVeinShoreGap);
            startScoutGraceCells = (int)Read(economy, "start_scout_grace_cells", startScoutGraceCells);
            islandFertilePatches = (int)Read(economy, "island_fertile_patches", islandFertilePatches);
            for (var tier = 1; tier <= 4; tier++)
            {
                for (var k = 0; k < TideKindIds.Length; k++)
                {
                    var i = (tier - 1) * TideKindIds.Length + k;
                    tideGuards[i] = (int)Read(economy, $"tide_t{tier}_{TideKindIds[k]}", tideGuards[i]);
                }
                for (var k = 0; k < TideRewardIds.Length; k++)
                {
                    var i = (tier - 1) * TideRewardIds.Length + k;
                    tideRewards[i] = (int)Read(economy, $"tide_reward_{TideRewardIds[k]}_{tier}", tideRewards[i]);
                }
            }
            tideGuardRadius = Read(economy, "tide_guard_radius", tideGuardRadius);
            foreach (var id in new[] { BuildingIds.FisherHut, BuildingIds.Farm, BuildingIds.Orchard, BuildingIds.PigFarm })
            {
                var a = FoodDayArray(id);
                for (var l = 0; l < a.Length; l++) a[l] = (int)Read(economy, $"food_day_{id.ToLowerInvariant()}_{l + 1}", a[l]);
            }
            foreach (var id in new[] { BuildingIds.Baker, BuildingIds.Smokehouse })
            {
                var a = FoodBoostArray(id);
                for (var l = 0; l < a.Length; l++) a[l] = (int)Read(economy, $"food_boost_{id.ToLowerInvariant()}_{l + 1}", a[l]);
            }
            foodFertileBonus = (int)Read(economy, "food_fertile_bonus", foodFertileBonus);
            fisherShoreCells = (int)Read(economy, "fisher_shore_cells", fisherShoreCells);
            foodInlandCells = (int)Read(economy, "food_inland_cells", foodInlandCells);
            predFirstAttackSeconds = Read(economy, "pred_first_attack_sec", predFirstAttackSeconds);
            predAttackMinSeconds = Read(economy, "pred_attack_min_sec", predAttackMinSeconds);
            predAttackMaxSeconds = Read(economy, "pred_attack_max_sec", predAttackMaxSeconds);
            predCaves = (int)Read(economy, "pred_caves", predCaves);
            predSpawnGapCells = Read(economy, "pred_spawn_gap_cells", predSpawnGapCells);
            predWolfPerResidents = (int)Read(economy, "pred_wolf_per_residents", predWolfPerResidents);
            predBearFromResidents = (int)Read(economy, "pred_bear_from_residents", predBearFromResidents);
            predBearPerResidents = (int)Read(economy, "pred_bear_per_residents", predBearPerResidents);
            predBearChancePct = Read(economy, "pred_bear_chance_pct", predBearChancePct);
            predRetreatSeconds = Read(economy, "pred_retreat_sec", predRetreatSeconds);
            predWolfSuccessPct = Read(economy, "pred_wolf_success_pct", predWolfSuccessPct);
            predStoreSuccessShare = Read(economy, "pred_store_success_share", predStoreSuccessShare);
            predWolfFood = (int)Read(economy, "pred_wolf_food", predWolfFood);
            predBearFood = (int)Read(economy, "pred_bear_food", predBearFood);
            predWolfHides = (int)Read(economy, "pred_wolf_hides", predWolfHides);
            predBearHides = (int)Read(economy, "pred_bear_hides", predBearHides);
            predHunterHealth = (int)Read(economy, "pred_hunter_health", predHunterHealth);
            predHunterDamage = (int)Read(economy, "pred_hunter_damage", predHunterDamage);
            predHunterShotSeconds = Read(economy, "pred_hunter_shot_sec", predHunterShotSeconds);
            predHunterRangeCells = Read(economy, "pred_hunter_range_cells", predHunterRangeCells);
            huntFirstHerdSeconds = Read(economy, "hunt_first_herd_sec", huntFirstHerdSeconds);
            huntHerds = (int)Read(economy, "hunt_herds", huntHerds);
            huntHerdLifeSeconds = Read(economy, "hunt_herd_life_sec", huntHerdLifeSeconds);
            huntCheckSeconds = Read(economy, "hunt_check_sec", huntCheckSeconds);
            huntShotSeconds = Read(economy, "hunt_shot_sec", huntShotSeconds);
            huntShotRangeCells = Read(economy, "hunt_shot_range_cells", huntShotRangeCells);
            huntHerdRadiusCells = Read(economy, "hunt_herd_radius_cells", huntHerdRadiusCells);
            huntBuildingGapCells = Read(economy, "hunt_building_gap_cells", huntBuildingGapCells);
            huntSizeSmallPct = Read(economy, "hunt_size_small_pct", huntSizeSmallPct);
            huntSizeMediumPct = Read(economy, "hunt_size_medium_pct", huntSizeMediumPct);
            {
                var kinds = new[] { "hare", "deer", "boar" };
                for (var k = 0; k < kinds.Length; k++)
                {
                    for (var s = 0; s < 3; s++) huntCount[k * 3 + s] = (int)Read(economy, $"hunt_{kinds[k]}_count_{s + 1}", huntCount[k * 3 + s]);
                    huntHitPct[k] = Read(economy, $"hunt_{kinds[k]}_hit_pct", huntHitPct[k]);
                    huntFood[k] = (int)Read(economy, $"hunt_{kinds[k]}_food", huntFood[k]);
                    huntHides[k] = (int)Read(economy, $"hunt_{kinds[k]}_hides", huntHides[k]);
                }
            }
            huntBoarAttackPct = Read(economy, "hunt_boar_attack_pct", huntBoarAttackPct);
            tideWakeRadius = Read(economy, "tide_wake_radius", tideWakeRadius);
            tideShamanHeal = (int)Read(economy, "tide_shaman_heal", tideShamanHeal);
            tideShamanHealEverySeconds = Read(economy, "tide_shaman_heal_every_sec", tideShamanHealEverySeconds);
            tideShamanHealRadius = Read(economy, "tide_shaman_heal_radius", tideShamanHealRadius);
            kingXpRadius = Read(economy, "king_xp_radius", kingXpRadius);
            kingGuardRadius = Read(economy, "king_guard_radius", kingGuardRadius);
            kingRevealRadius = (int)Read(economy, "king_reveal_radius", kingRevealRadius);
            heroReturnWaitSeconds = Read(economy, "hero_return_wait_sec", heroReturnWaitSeconds);
            heroPatrolRadiusCells = ReadOptional(economy, "hero_patrol_radius_cells", heroPatrolRadiusCells);
            heroPatrolPauseSeconds = ReadOptional(economy, "hero_patrol_pause_sec", heroPatrolPauseSeconds);
            ruinRestoreCostFraction = ReadOptional(economy, "ruin_restore_cost_fraction", ruinRestoreCostFraction);
            ruinRestoreTimeFraction = ReadOptional(economy, "ruin_restore_time_fraction", ruinRestoreTimeFraction);
            heroSkills = ReadHeroSkills(economy);
            heroes = new List<HeroBalance>();
            foreach (var id in HeroIds) heroes.Add(ReadHero(economy, id));
            _heroUnits = null;
            _kingUnit = null;
            invasionHouses = (int)Read(economy, "inv_houses", invasionHouses);
            // the sandbox's own key first (its tab), else the run's
            personRespawnSeconds = ReadOptional(economy, "person_respawn_sec", Read(economy, "inv_person_respawn_sec", personRespawnSeconds));
            invasionStartWood = (int)Read(economy, "inv_start_wood", invasionStartWood);
            invasionStartStone = (int)Read(economy, "inv_start_stone", invasionStartStone);
            invasionStartCoins = (int)Read(economy, "inv_start_coins", invasionStartCoins);
            invasionFirstWaveSeconds = Read(economy, "inv_first_wave_sec", invasionFirstWaveSeconds);
            invasionBreatherSeconds = Read(economy, "inv_breather_sec", invasionBreatherSeconds);
            invasionWaveOvertimeSeconds = Read(economy, "inv_wave_overtime_sec", invasionWaveOvertimeSeconds);
            invasionTwoLanesFromWave = (int)Read(economy, "inv_two_lanes_from_wave", invasionTwoLanesFromWave);
            invasionThreeLanesFromWave = (int)Read(economy, "inv_three_lanes_from_wave", invasionThreeLanesFromWave);
            invasionWaveBaseOrcs = (int)Read(economy, "inv_wave_base_orcs", invasionWaveBaseOrcs);
            invasionWaveExtraOrcEvery = (int)Read(economy, "inv_wave_extra_orc_every", invasionWaveExtraOrcEvery);
            invasionWaveMaxOrcs = (int)Read(economy, "inv_wave_max_orcs", invasionWaveMaxOrcs);
            invasionWaveLevelEvery = (int)Read(economy, "inv_wave_level_every", invasionWaveLevelEvery);
            invasionWaveMaxOrcLevel = (int)Read(economy, "inv_wave_max_orc_level", invasionWaveMaxOrcLevel);
            invasionThrowerFromWave = (int)Read(economy, "inv_thrower_from_wave", invasionThrowerFromWave);
            invasionThrowerEvery = (int)Read(economy, "inv_thrower_every", invasionThrowerEvery);
            invasionBruteFromWave = (int)Read(economy, "inv_brute_from_wave", invasionBruteFromWave);
            invasionBruteEvery = (int)Read(economy, "inv_brute_every", invasionBruteEvery);
            invasionBossWaveEvery = (int)Read(economy, "inv_boss_wave_every", invasionBossWaveEvery);
            invasionGoldOrc = (int)Read(economy, "inv_gold_orc", invasionGoldOrc);
            invasionGoldThrower = (int)Read(economy, "inv_gold_thrower", invasionGoldThrower);
            invasionGoldBrute = (int)Read(economy, "inv_gold_brute", invasionGoldBrute);
            invasionGoldChief = (int)Read(economy, "inv_gold_chief", invasionGoldChief);
            invasionGoldPerWave = (int)Read(economy, "inv_gold_per_wave", invasionGoldPerWave);
            invasionOrcBuildingRadius = Read(economy, "inv_orc_building_radius", invasionOrcBuildingRadius);
            invasionLaneDetourMeters = Read(economy, "inv_lane_detour_meters", invasionLaneDetourMeters);
            invasionRaidPartyEvery = (int)Read(economy, "inv_raid_party_every", invasionRaidPartyEvery);
            invasionRaidPartyRaiders = (int)Read(economy, "inv_raid_party_raiders", invasionRaidPartyRaiders);
            invasionRaidPartyThrowers = (int)Read(economy, "inv_raid_party_throwers", invasionRaidPartyThrowers);
            invasionRaidPartyBaseRadius = Read(economy, "inv_raid_party_base_radius", invasionRaidPartyBaseRadius);
            invasionHealerHealShare = Read(economy, "inv_healer_heal_share", invasionHealerHealShare);
            invasionHealerHealSharePerLevel = Read(economy, "inv_healer_heal_share_per_level", invasionHealerHealSharePerLevel);
            nyGiftsPerWave = (int)Read(economy, "inv_ny_gifts_per_wave", nyGiftsPerWave);
            nyGiftsMax = (int)Read(economy, "inv_ny_gifts_max", nyGiftsMax);
            nyGiftMinRadius = Read(economy, "inv_ny_gift_min_radius", nyGiftMinRadius);
            nyGiftMaxRadius = Read(economy, "inv_ny_gift_max_radius", nyGiftMaxRadius);
            nyGiftPickupMeters = Read(economy, "inv_ny_gift_pickup_meters", nyGiftPickupMeters);
            nyGiftWood = (int)Read(economy, "inv_ny_gift_wood", nyGiftWood);
            nyGiftStone = (int)Read(economy, "inv_ny_gift_stone", nyGiftStone);
            nyGiftGold = (int)Read(economy, "inv_ny_gift_gold", nyGiftGold);
            nyThiefFromWave = (int)Read(economy, "inv_ny_thief_from_wave", nyThiefFromWave);
            nyThievesPerWave = (int)Read(economy, "inv_ny_thieves_per_wave", nyThievesPerWave);
            nyGoldThief = (int)Read(economy, "inv_gold_thief", nyGoldThief);
            nyBlizzardChance = Read(economy, "inv_ny_blizzard_chance", nyBlizzardChance);
            nyBlizzardSeconds = Read(economy, "inv_ny_blizzard_sec", nyBlizzardSeconds);
            nyBlizzardWarningSeconds = Read(economy, "inv_ny_blizzard_warning_sec", nyBlizzardWarningSeconds);
            nyBlizzardRangeMult = Read(economy, "inv_ny_blizzard_range_mult", nyBlizzardRangeMult);
            nyBlizzardSpeedMult = Read(economy, "inv_ny_blizzard_speed_mult", nyBlizzardSpeedMult);
            nyChimesEvery = (int)Read(economy, "inv_ny_chimes_every", nyChimesEvery);
            nyChimesOrcsMult = Read(economy, "inv_ny_chimes_orcs_mult", nyChimesOrcsMult);
            nySaluteDelaySeconds = Read(economy, "inv_ny_salute_delay_sec", nySaluteDelaySeconds);
            nySaluteDamageShare = Read(economy, "inv_ny_salute_damage_share", nySaluteDamageShare);
            nyShamanFreezeEverySeconds = Read(economy, "inv_ny_shaman_freeze_every_sec", nyShamanFreezeEverySeconds);
            nyShamanFreezeRadius = Read(economy, "inv_ny_shaman_freeze_radius", nyShamanFreezeRadius);
            nyShamanFreezeSeconds = Read(economy, "inv_ny_shaman_freeze_sec", nyShamanFreezeSeconds);
            nyGoldShaman = (int)Read(economy, "inv_gold_ice_shaman", nyGoldShaman);
            // the asset keeps the list it was first written with: a monster added since must be put in
            foreach (var id in MonsterIds)
            {
                if (!monsters.Exists(m => m.id == id)) monsters.Add(new MonsterStats { id = id });
            }
            foreach (var m in monsters)
            {
                // an entry the asset kept from before (the kingdom's bot_soldier / bot_archer) has no mon_ keys in the
                // sheet: it keeps its numbers, without 60 errors on every load (seen 2026-11-13)
                if (System.Array.IndexOf(MonsterIds, m.id) < 0) continue;
                m.maxHealth = (int)Read(economy, $"mon_{m.id}_health", m.maxHealth);
                m.attackDamage = (int)Read(economy, $"mon_{m.id}_damage", m.attackDamage);
                m.attackIntervalSeconds = Read(economy, $"mon_{m.id}_attack_interval_sec", m.attackIntervalSeconds);
                m.attackRange = Read(economy, $"mon_{m.id}_attack_range", m.attackRange);
                m.walkSpeed = Read(economy, $"mon_{m.id}_walk_speed", m.walkSpeed);
            }
            _monsterUnits = null;
            invasionCamp1Monsters = (int)Read(economy, "inv_camp1_monsters", invasionCamp1Monsters);
            invasionCamp2Monsters = (int)Read(economy, "inv_camp2_monsters", invasionCamp2Monsters);
            invasionCamp3Monsters = (int)Read(economy, "inv_camp3_monsters", invasionCamp3Monsters);
            invasionCampRespawnSeconds = Read(economy, "inv_camp_respawn_sec", invasionCampRespawnSeconds);
            invasionBossRespawnSeconds = Read(economy, "inv_boss_respawn_sec", invasionBossRespawnSeconds);
            invasionMonsterGuardRadius = Read(economy, "inv_monster_guard_radius", invasionMonsterGuardRadius);
            invasionBossGuardRadius = Read(economy, "inv_boss_guard_radius", invasionBossGuardRadius);
            invasionMonsterLevelEveryWaves = (int)Read(economy, "inv_monster_level_every_waves", invasionMonsterLevelEveryWaves);
            invasionGoldWolf = (int)Read(economy, "inv_gold_wolf", invasionGoldWolf);
            invasionGoldBear = (int)Read(economy, "inv_gold_bear", invasionGoldBear);
            invasionGoldTroll = (int)Read(economy, "inv_gold_troll", invasionGoldTroll);
            invasionShrineRadius = Read(economy, "inv_shrine_radius", invasionShrineRadius);
            invasionShrineHealPerSecond = Read(economy, "inv_shrine_heal_per_sec", invasionShrineHealPerSecond);
            invasionBossCoins = (int)Read(economy, "inv_boss_coins", invasionBossCoins);
            invasionBossWood = (int)Read(economy, "inv_boss_wood", invasionBossWood);
            invasionBossStone = (int)Read(economy, "inv_boss_stone", invasionBossStone);
            invasionBossBuffSeconds = Read(economy, "inv_boss_buff_sec", invasionBossBuffSeconds);
            invasionBossBuffDamage = Read(economy, "inv_boss_buff_damage", invasionBossBuffDamage);
            invasionBossBuffHealth = Read(economy, "inv_boss_buff_health", invasionBossBuffHealth);
            invasionCampBuildingLevel = (int)Read(economy, "inv_camp_building_level", invasionCampBuildingLevel);
            invasionCampGuardLevel = (int)Read(economy, "inv_camp_guard_level", invasionCampGuardLevel);
            invasionCampRaiders = (int)Read(economy, "inv_camp_raiders", invasionCampRaiders);
            invasionCampThrowers = (int)Read(economy, "inv_camp_throwers", invasionCampThrowers);
            invasionCampGuardRadius = Read(economy, "inv_camp_guard_radius", invasionCampGuardRadius);
            invasionCampGuardRespawnSeconds = Read(economy, "inv_camp_guard_respawn_sec", invasionCampGuardRespawnSeconds);
            invasionSoldierGuardRadius = Read(economy, "inv_soldier_guard_radius", invasionSoldierGuardRadius);
            orcMeleeReachMeters = Read(economy, "orc_melee_reach_meters", orcMeleeReachMeters);
            invasionOrcHealthMultiplier = Read(economy, "inv_orc_health_mult", invasionOrcHealthMultiplier);
            invasionOrcDamageMultiplier = Read(economy, "inv_orc_damage_mult", invasionOrcDamageMultiplier);
            invasionStoneReserveMultiplier = Read(economy, "inv_stone_reserve_mult", invasionStoneReserveMultiplier);
            invasionWoodPerHarvest = (int)Read(economy, "inv_wood_per_harvest", invasionWoodPerHarvest);
            invasionStonePerHarvest = (int)Read(economy, "inv_stone_per_harvest", invasionStonePerHarvest);
            minimapRadius = ReadOptional(economy, "minimap_radius", Read(economy, "inv_minimap_radius", minimapRadius));
            invasionCitizenHealth = (int)Read(economy, "inv_citizen_health", invasionCitizenHealth);
            invasionScorePerWaveSquared = (int)Read(economy, "inv_score_wave_sq", invasionScorePerWaveSquared);
            invasionScoreBoss = (int)Read(economy, "inv_score_boss", invasionScoreBoss);
            invasionScoreCampBuilding = (int)Read(economy, "inv_score_camp_building", invasionScoreCampBuilding);
            invasionCastleWorthWood = (int)Read(economy, "inv_castle_worth_wood", invasionCastleWorthWood);
            invasionCastleWorthStone = (int)Read(economy, "inv_castle_worth_stone", invasionCastleWorthStone);
            invasionRunsCountedPerDay = (int)Read(economy, "inv_runs_per_day", invasionRunsCountedPerDay);
            invasionRatingDayOthers = ReadPrizes(economy, "inv_rating_day", invasionRatingDayPlace, invasionRatingDayPercent, invasionRatingDayPercentPrize, invasionRatingDayOthers);
            invasionRatingWeekOthers = ReadPrizes(economy, "inv_rating_week", invasionRatingWeekPlace, invasionRatingWeekPercent, invasionRatingWeekPercentPrize, invasionRatingWeekOthers);
            startWood = (int)Read(economy, "start_wood", startWood);
            startStone = (int)Read(economy, "start_stone", startStone);
            startFood = (int)Read(economy, "start_food", startFood);
            startGold = (int)Read(economy, "start_gold", startGold);
            chainRewardWood = (int)Read(economy, "chain_reward_wood", chainRewardWood);
            chainRewardStone = (int)Read(economy, "chain_reward_stone", chainRewardStone);
            chainRewardFood = (int)Read(economy, "chain_reward_food", chainRewardFood);
            chainRewardCoins = (int)Read(economy, "chain_reward_coins", chainRewardCoins);
            storeFullNoticeSeconds = Read(economy, "store_full_notice_sec", storeFullNoticeSeconds);
        }

        /// <summary>A missing key is an error, not a silent default: the sheet and the game are supposed to describe the same set of numbers.</summary>
        private static HeroBalance ReadHero(Dictionary<string, float> economy, string id)
        {
            var k = id + "_";
            return new HeroBalance
            {
                id = id,
                maxHealth = (int)Read(economy, k + "max_health", 100f),
                attackDamage = (int)Read(economy, k + "attack_damage", 8f),
                attackIntervalSeconds = Read(economy, k + "attack_interval_sec", 1f),
                attackRange = Read(economy, k + "attack_range", 1.6f),
                walkSpeed = Read(economy, k + "walk_speed", 2.2f),
                engageRadius = Read(economy, k + "engage_radius", 8f),
                healthPerLevel = (int)Read(economy, k + "health_per_level", 20f),
                damagePerLevel = (int)Read(economy, k + "damage_per_level", 2f),
                // the King is no purchase: he has neither
                price = (int)ReadOptional(economy, k + "price", 0f),
                castleLevel = Mathf.Max(1, (int)ReadOptional(economy, k + "castle_level", 1f)),
                fleeRadius = ReadOptional(economy, k + "flee_radius", 0f),
                fleeDistance = ReadOptional(economy, k + "flee_distance", 0f),
            };
        }

        /// <summary>A key only some rows have (a skill's radius, a hero's price): silent when absent.</summary>
        private static float ReadOptional(Dictionary<string, float> economy, string key, float fallback) =>
            economy.TryGetValue(key, out var value) ? value : fallback;

        /// <summary>The skills are found, not listed: every skill_&lt;id&gt;_level row starts one.</summary>
        private static List<HeroSkillBalance> ReadHeroSkills(Dictionary<string, float> economy)
        {
            const string head = "skill_", tail = "_level";
            var ids = new List<string>();
            foreach (var key in economy.Keys)
            {
                if (key.StartsWith(head, StringComparison.Ordinal) && key.EndsWith(tail, StringComparison.Ordinal) && !key.EndsWith("_per_level", StringComparison.Ordinal))
                {
                    ids.Add(key.Substring(head.Length, key.Length - head.Length - tail.Length));
                }
            }
            ids.Sort(StringComparer.Ordinal);
            var skills = new List<HeroSkillBalance>(ids.Count);
            foreach (var id in ids)
            {
                var k = head + id + "_";
                skills.Add(new HeroSkillBalance
                {
                    id = id,
                    unlockLevel = Mathf.Max(1, (int)Read(economy, k + "level", 1f)),
                    cooldownSeconds = Read(economy, k + "cooldown_sec", 30f),
                    durationSeconds = Read(economy, k + "duration_sec", 0f),
                    durationPerLevel = Read(economy, k + "duration_per_level", 0f),
                    power = Read(economy, k + "power", 0f),
                    powerPerLevel = Read(economy, k + "power_per_level", 0f),
                    radius = ReadOptional(economy, k + "radius", 0f),
                    tier = (int)ReadOptional(economy, k + "tier", 0f),
                });
            }
            return skills;
        }

        /// <summary>The rating's prizes: _place_N (N = 1..3), _pct_N + _pct_prize_N (the best N% tiers), _others.</summary>
        private static int ReadPrizes(Dictionary<string, float> economy, string prefix, int[] place, float[] pct, int[] pctPrize, int others)
        {
            for (var i = 0; i < place.Length; i++) place[i] = (int)Read(economy, $"{prefix}_place_{i + 1}", place[i]);
            for (var i = 0; i < pct.Length && i < pctPrize.Length; i++)
            {
                pct[i] = Read(economy, $"{prefix}_pct_{i + 1}", pct[i]);
                pctPrize[i] = (int)Read(economy, $"{prefix}_pct_prize_{i + 1}", pctPrize[i]);
            }
            return (int)Read(economy, $"{prefix}_others", others);
        }

        private static float Read(Dictionary<string, float> economy, string key, float fallback)
        {
            if (economy.TryGetValue(key, out var value)) return value;

            Debug.LogError($"BalanceConfig: the balance sheet's economy tab has no key '{key}'. Keeping {fallback}.");
            return fallback;
        }
    }
    /// <summary>
    /// Campaign mission 2 «Оборона города» (Design/features/campaign.md): the economy tab
    /// «Кампания: оборона города», keys m2_*. Read by Campaign.CityDefenceMode and its parts.
    /// </summary>
    [System.Serializable]
    public class CityDefenceBalance
    {
        // the mission and the waves (the user, 2026-11-13: one part of 11 minutes; the courier reaches the capital
        // m2_reinforce_sec before the end and the clock counts down the help from then); an orc of the waves this
        // near the square (cells) once both gates are broken loses it
        public float missionSeconds = 660f, reinforceSeconds = 180f, squareLossCells = 4f;
        // the wreckers: a band loosed in the town once the outer gate falls, after houses only; the next band
        // this long after the last one is gone
        public int wreckers = 5;
        // the town's people lying dead in the lower town once the outer gate falls (the user's eighth playtest)
        public int corpses = 12;
        public float wreckersRespawnSeconds = 8f;
        // each wave's make-up is a row of the m2waves tab (the user's third playtest: «удобный лист с волнами»)
        public float firstWaveSeconds = 10f;
        public float meleeReachMult = 0.6f;
        // the shooters' reach and blow (the user's fourth playtest: range about half, damage a third)
        public float rangedRangeMult = 0.5f, rangedDamageMult = 0.34f;
        public float orcHealthMult = 1f, orcDamageMult = 1f;
        // the garrison: a squad inside each gate, shooters on the walls, patrols on the streets
        public int squadInfantry = 4, squadCrossbows = 3, squadMonks = 1, wallArchers = 3, wallCrossbows = 2;
        public int patrols = 2, patrolSize = 3, innerGuards = 2, innerArchers = 2, guardLevel = 2;
        // the town's people running for their houses
        public int townsfolk = 24;
        public float townsfolkRespawnSeconds = 4f;
        // Ардан: mortal (dies = lost), levels on his own kills, four skills opened by level
        public int ardenHealth = 400, ardenDamage = 30, ardenHealthPerLevel = 60, ardenDamagePerLevel = 6;
        // 20 levels over all the level's orcs (the user, 2026-11-13); the skills open at these levels
        public int ardenMaxLevel = 20, cryLevel = 1, whirlLevel = 5, dashLevel = 10, breathLevel = 15;
        public float ardenEngageCells = 3f;
        // the gates' own health (a level-3 Barbican has 850) and the height of their bar over the ground (cells)
        public int outerGateHealth = 2500, innerGateHealth = 2500;
        public float gateBarHeight = 1.3f;
        // the fight on the wall-walk (the user's seventh playtest): an orc off a tower walks the wall at this speed
        // (cells a second), fights the defenders up there and jumps into the town only when none is this near
        // (cells); this many of the town's infantry climb up against each orc on the wall
        public float wallOrcSpeed = 1.5f, wallFightCells = 10f;
        public int wallDefendersPerOrc = 2;
        // the gatehouses' end towers shoot (the user's eighth playtest) this far (cells); pace and damage a crossbowman's
        public float gateTowerRangeCells = 7f;
        public float cryCooldownSeconds = 20f, cryRadius = 7f, crySeconds = 6f, cryDamageMult = 1.5f, cryStunSeconds = 1.5f;
        public float whirlCooldownSeconds = 12f, whirlRadius = 3f, whirlOrcShare = 0.667f, whirlPush = 2.5f;
        public float dashCooldownSeconds = 14f, dashDistance = 3.5f, dashSeconds = 0.35f, dashWidth = 1.5f, dashOrcShare = 0.333f, dashStunSeconds = 2.5f, dashSeekCells = 6f;
        // the skills' damage is a share of this level's plain orc's (Raider) health in this mission (m2_skill_orc_level)
        public int skillOrcLevel = 2;
        public float breathCooldownSeconds = 40f, breathHeal = 0.5f, breathSeconds = 3f, breathRadius = 6f, breathAllyHeal = 0.4f;
        // the healers on the square
        public int squareHealers = 2;
        public float healRadius = 3f, healPerSecond = 0.08f;
        public float ardenRespawnSeconds = 15f;
        // the view, the minimap, the dark past the fields and the fords (plan cells)
        public float cameraDistance = 6f, cameraPitch = 50f, minimapRadius = 22f;
        public float litX0 = 8f, litY0 = 6f, litX1 = 92f, litY1 = 70f, darkSoft = 4f;
        // the look of the siege (the user's second playtest): the orcs' sand roads, the wheat, the fires, the healing glow
        public float sandRoadWidth = 2f, wheatHeight = 0.17f, fireSize = 1f, healFxSeconds = 0.8f;
        public int wheatEarsMax = 300;
        // the shooters on the walls walk between two posts this many cells apart, now and then
        public int wallPatrolCells = 3;
        public float wallPatrolSeconds = 8f;
        // the orcs' siege machines from the second half of a part (approved 2026-11-12)
        public float ramHealthMult = 6f;
        // the share of a haystack prop's height sunk into the ground (m2_haystack_sink_share)
        public float haystackSinkShare = 0.18f;
        // on the clock alone Ардан reaches the last skill's level this long before the mission's end (m2_skills_open_before_end_sec)
        public float skillsOpenBeforeEndSeconds = 60f;
        // the mission's music loop and the roar each wave sets off with (m2_music_volume, m2_roar_volume)
        public float musicVolume = 0.35f, roarVolume = 0.8f;
        public float ramDamageMult = 8f;
        public float towerHealthMult = 5f;
        public float siegeSpeed = 0.6f;
        public int towerCrew = 4;
        public float towerDockCells = 3.5f;
        public float towerStaySeconds = 20f;
        public float towerWallFromCells = 4f, towerWallToCells = 12f, towerClimbSeconds = 1.2f, towerClimbGapSeconds = 0.8f;
        public float gateCloseSeconds = 2.5f;

        public void Read(System.Func<string, float?> get)
        {
            float F(string key, float d) => get(key) ?? d;
            int I(string key, int d) => get(key).HasValue ? Mathf.RoundToInt(get(key).Value) : d;
            missionSeconds = F("m2_mission_sec", missionSeconds);
            reinforceSeconds = F("m2_reinforce_sec", reinforceSeconds);
            squareLossCells = F("m2_square_loss_cells", squareLossCells);
            wreckers = I("m2_wreckers", wreckers);
            corpses = I("m2_corpses", corpses);
            wreckersRespawnSeconds = F("m2_wreckers_respawn_sec", wreckersRespawnSeconds);
            firstWaveSeconds = F("m2_first_wave_sec", firstWaveSeconds);
            meleeReachMult = F("m2_melee_reach_mult", meleeReachMult);
            rangedRangeMult = F("m2_ranged_range_mult", rangedRangeMult);
            rangedDamageMult = F("m2_ranged_damage_mult", rangedDamageMult);
            orcHealthMult = F("m2_orc_health_mult", orcHealthMult);
            orcDamageMult = F("m2_orc_damage_mult", orcDamageMult);
            squadInfantry = I("m2_squad_infantry", squadInfantry);
            squadCrossbows = I("m2_squad_crossbows", squadCrossbows);
            squadMonks = I("m2_squad_monks", squadMonks);
            wallArchers = I("m2_wall_archers", wallArchers);
            wallCrossbows = I("m2_wall_crossbows", wallCrossbows);
            patrols = I("m2_patrols", patrols);
            patrolSize = I("m2_patrol_size", patrolSize);
            innerGuards = I("m2_inner_guards", innerGuards);
            innerArchers = I("m2_inner_archers", innerArchers);
            guardLevel = I("m2_guard_level", guardLevel);
            townsfolk = I("m2_townsfolk", townsfolk);
            townsfolkRespawnSeconds = F("m2_townsfolk_respawn_sec", townsfolkRespawnSeconds);
            ardenHealth = I("m2_arden_health", ardenHealth);
            ardenDamage = I("m2_arden_damage", ardenDamage);
            ardenHealthPerLevel = I("m2_arden_health_per_level", ardenHealthPerLevel);
            ardenDamagePerLevel = I("m2_arden_damage_per_level", ardenDamagePerLevel);
            ardenMaxLevel = I("m2_arden_max_level", ardenMaxLevel);
            cryLevel = I("m2_cry_level", cryLevel);
            whirlLevel = I("m2_whirl_level", whirlLevel);
            dashLevel = I("m2_dash_level", dashLevel);
            breathLevel = I("m2_breath_level", breathLevel);
            ardenEngageCells = F("m2_arden_engage_cells", ardenEngageCells);
            outerGateHealth = I("m2_outer_gate_health", outerGateHealth);
            innerGateHealth = I("m2_inner_gate_health", innerGateHealth);
            gateBarHeight = F("m2_gate_bar_height", gateBarHeight);
            wallOrcSpeed = F("m2_wall_orc_speed", wallOrcSpeed);
            wallFightCells = F("m2_wall_fight_cells", wallFightCells);
            wallDefendersPerOrc = I("m2_wall_defenders_per_orc", wallDefendersPerOrc);
            gateTowerRangeCells = F("m2_gate_tower_range_cells", gateTowerRangeCells);
            ardenRespawnSeconds = F("m2_arden_respawn_sec", ardenRespawnSeconds);
            cryCooldownSeconds = F("m2_cry_cooldown_sec", cryCooldownSeconds);
            cryRadius = F("m2_cry_radius", cryRadius);
            crySeconds = F("m2_cry_sec", crySeconds);
            cryDamageMult = F("m2_cry_damage_mult", cryDamageMult);
            cryStunSeconds = F("m2_cry_stun_sec", cryStunSeconds);
            whirlCooldownSeconds = F("m2_whirl_cooldown_sec", whirlCooldownSeconds);
            whirlRadius = F("m2_whirl_radius", whirlRadius);
            whirlOrcShare = F("m2_whirl_damage_orc_share", whirlOrcShare);
            whirlPush = F("m2_whirl_push", whirlPush);
            dashCooldownSeconds = F("m2_dash_cooldown_sec", dashCooldownSeconds);
            dashDistance = F("m2_dash_distance", dashDistance);
            dashSeconds = F("m2_dash_sec", dashSeconds);
            dashWidth = F("m2_dash_width", dashWidth);
            dashOrcShare = F("m2_dash_damage_orc_share", dashOrcShare);
            dashSeekCells = F("m2_dash_seek_cells", dashSeekCells);
            skillOrcLevel = I("m2_skill_orc_level", skillOrcLevel);
            dashStunSeconds = F("m2_dash_stun_sec", dashStunSeconds);
            breathCooldownSeconds = F("m2_breath_cooldown_sec", breathCooldownSeconds);
            breathHeal = F("m2_breath_heal", breathHeal);
            breathSeconds = F("m2_breath_sec", breathSeconds);
            breathRadius = F("m2_breath_radius", breathRadius);
            breathAllyHeal = F("m2_breath_ally_heal", breathAllyHeal);
            squareHealers = I("m2_square_healers", squareHealers);
            healRadius = F("m2_heal_radius", healRadius);
            healPerSecond = F("m2_heal_per_sec", healPerSecond);
            cameraDistance = F("m2_camera_distance", cameraDistance);
            cameraPitch = F("m2_camera_pitch", cameraPitch);
            minimapRadius = F("m2_minimap_radius", minimapRadius);
            litX0 = F("m2_lit_x0", litX0);
            litY0 = F("m2_lit_y0", litY0);
            litX1 = F("m2_lit_x1", litX1);
            litY1 = F("m2_lit_y1", litY1);
            darkSoft = F("m2_dark_soft", darkSoft);
            sandRoadWidth = F("m2_sand_road_width", sandRoadWidth);
            wheatHeight = F("m2_wheat_height", wheatHeight);
            wheatEarsMax = Mathf.RoundToInt(F("m2_wheat_ears_max", wheatEarsMax));
            fireSize = F("m2_fire_size", fireSize);
            healFxSeconds = F("m2_heal_fx_sec", healFxSeconds);
            wallPatrolCells = Mathf.RoundToInt(F("m2_wall_patrol_cells", wallPatrolCells));
            wallPatrolSeconds = F("m2_wall_patrol_sec", wallPatrolSeconds);
            ramHealthMult = F("m2_ram_health_mult", ramHealthMult);
            haystackSinkShare = F("m2_haystack_sink_share", haystackSinkShare);
            skillsOpenBeforeEndSeconds = F("m2_skills_open_before_end_sec", skillsOpenBeforeEndSeconds);
            musicVolume = F("m2_music_volume", musicVolume);
            roarVolume = F("m2_roar_volume", roarVolume);
            ramDamageMult = F("m2_ram_damage_mult", ramDamageMult);
            towerHealthMult = F("m2_tower_health_mult", towerHealthMult);
            siegeSpeed = F("m2_siege_speed", siegeSpeed);
            towerCrew = Mathf.RoundToInt(F("m2_tower_crew", towerCrew));
            towerDockCells = F("m2_tower_dock_cells", towerDockCells);
            towerStaySeconds = F("m2_tower_stay_sec", towerStaySeconds);
            towerWallFromCells = F("m2_tower_wall_from_cells", towerWallFromCells);
            towerWallToCells = F("m2_tower_wall_to_cells", towerWallToCells);
            towerClimbSeconds = F("m2_tower_climb_sec", towerClimbSeconds);
            towerClimbGapSeconds = F("m2_tower_climb_gap_sec", towerClimbGapSeconds);
            gateCloseSeconds = F("m2_gate_close_sec", gateCloseSeconds);
        }
    }

    /// <summary>
    /// Campaign mission 3b «Клетка» (Design/features/campaign.md, the user's design 2026-11-23): the King escorts the cage
    /// cart along the forest road to the capital. Keys m3_* on the economy tab.
    /// </summary>
    [System.Serializable]
    public class EscortBalance
    {
        // the ride: the whole road at the plain pace takes rideSeconds; monsters this near the cart slow it (each by
        // slowPerOrc, never below minSpeed of the pace); in the chase it goes chaseSpeedMult faster; at the felled tree it
        // stands blockSeconds
        public float rideSeconds = 480f, slowCells = 2.5f, slowPerOrc = 0.12f, minSpeed = 0.35f, chaseSpeedMult = 1.35f, blockSeconds = 15f;
        // the cage: its health only goes down; a monster this near the cart hits it every cageHitSeconds
        public int cageHealth = 3000;
        public float cageReachCells = 1.4f, cageHitSeconds = 1.6f, throwReachCells = 6f;
        public int cageDamageRaider = 12, cageDamageThrower = 8, cageDamageBrute = 80;
        // the column: riders round the cart (the opening scene's survivors), their level; the watch-tower's riders
        public int riders = 10, riderLevel = 2, postRiders = 4;
        // a rider lets go of the cart to fight a monster this near (cells); the cart's models x cartScale over the size
        // that makes its shaft horse a rider's horse
        public float riderFightCells = 2.5f, riderLeashCells = 6f, cartScale = 1f;
        // the King: health/damage at level 1 and per level, back at the cart after respawnSeconds, picks a fight this near
        public int kingHealth = 500, kingDamage = 40, kingHealthPerLevel = 60, kingDamagePerLevel = 8;
        public float kingRespawnSeconds = 12f, kingEngageCells = 3f;
        // the skills: «За мной!» at cryLevel, «Таранный бросок» at dashLevel; the clock gives a level every
        // levelSeconds (level 5 at ~4:00); riders called by «За мной!» follow him followSeconds
        public int cryLevel = 1, dashLevel = 5;
        public float levelSeconds = 60f, followSeconds = 8f;
        // the monsters: their level, toughness; the brute's extra health
        public int orcLevel = 2;
        public float orcHealthMult = 1f, orcDamageMult = 1f, bruteHealthMult = 3f;
        // the waves: the first after firstWaveSeconds, then every waveGapSeconds (chaseWaveGapSeconds in the chase);
        // waveBase monsters + waveGrowth per wave; throwers (throwersPerWave) from throwersFromSeconds; they come out of the
        // forest spawnCells off the road, ahead of the cart by aheadCells
        public float firstWaveSeconds = 50f, waveGapSeconds = 32f, chaseWaveGapSeconds = 18f, throwersFromSeconds = 140f;
        public int waveBase = 3, waveGrowth = 1, throwersPerWave = 2;
        public float spawnCells = 9f, aheadCells = 8f;
        // the set pieces: the block's wave, the bridge's ambush from the far bank, the brutes (at the brute mark, and in
        // the chase), the archers on the capital's walls
        public int blockWave = 6, bridgeWave = 7, brutes = 1, chaseBrutes = 1, wallArchers = 6;

        public void Read(System.Func<string, float?> get)
        {
            float F(string key, float d) => get(key) ?? d;
            int I(string key, int d) => get(key).HasValue ? Mathf.RoundToInt(get(key).Value) : d;
            rideSeconds = F("m3_ride_sec", rideSeconds);
            slowCells = F("m3_slow_cells", slowCells);
            slowPerOrc = F("m3_slow_per_orc", slowPerOrc);
            minSpeed = F("m3_min_speed", minSpeed);
            chaseSpeedMult = F("m3_chase_speed_mult", chaseSpeedMult);
            blockSeconds = F("m3_block_sec", blockSeconds);
            cageHealth = I("m3_cage_health", cageHealth);
            cageReachCells = F("m3_cage_reach_cells", cageReachCells);
            cageHitSeconds = F("m3_cage_hit_sec", cageHitSeconds);
            throwReachCells = F("m3_throw_reach_cells", throwReachCells);
            cageDamageRaider = I("m3_cage_dmg_raider", cageDamageRaider);
            cageDamageThrower = I("m3_cage_dmg_thrower", cageDamageThrower);
            cageDamageBrute = I("m3_cage_dmg_brute", cageDamageBrute);
            riders = I("m3_riders", riders);
            riderLevel = I("m3_rider_level", riderLevel);
            postRiders = I("m3_post_riders", postRiders);
            riderFightCells = F("m3_rider_fight_cells", riderFightCells);
            riderLeashCells = F("m3_rider_leash_cells", riderLeashCells);
            cartScale = F("m3_cart_scale", cartScale);
            kingHealth = I("m3_king_health", kingHealth);
            kingDamage = I("m3_king_damage", kingDamage);
            kingHealthPerLevel = I("m3_king_health_per_level", kingHealthPerLevel);
            kingDamagePerLevel = I("m3_king_damage_per_level", kingDamagePerLevel);
            kingRespawnSeconds = F("m3_king_respawn_sec", kingRespawnSeconds);
            kingEngageCells = F("m3_king_engage_cells", kingEngageCells);
            cryLevel = I("m3_cry_level", cryLevel);
            dashLevel = I("m3_dash_level", dashLevel);
            levelSeconds = F("m3_level_sec", levelSeconds);
            followSeconds = F("m3_follow_sec", followSeconds);
            orcLevel = I("m3_orc_level", orcLevel);
            orcHealthMult = F("m3_orc_health_mult", orcHealthMult);
            orcDamageMult = F("m3_orc_damage_mult", orcDamageMult);
            bruteHealthMult = F("m3_brute_health_mult", bruteHealthMult);
            firstWaveSeconds = F("m3_first_wave_sec", firstWaveSeconds);
            waveGapSeconds = F("m3_wave_gap_sec", waveGapSeconds);
            chaseWaveGapSeconds = F("m3_chase_wave_gap_sec", chaseWaveGapSeconds);
            throwersFromSeconds = F("m3_throwers_from_sec", throwersFromSeconds);
            waveBase = I("m3_wave_base", waveBase);
            waveGrowth = I("m3_wave_growth", waveGrowth);
            throwersPerWave = I("m3_throwers_per_wave", throwersPerWave);
            spawnCells = F("m3_spawn_cells", spawnCells);
            aheadCells = F("m3_ahead_cells", aheadCells);
            blockWave = I("m3_block_wave", blockWave);
            bridgeWave = I("m3_bridge_wave", bridgeWave);
            brutes = I("m3_brutes", brutes);
            chaseBrutes = I("m3_chase_brutes", chaseBrutes);
            wallArchers = I("m3_wall_archers", wallArchers);
        }
    }
}
