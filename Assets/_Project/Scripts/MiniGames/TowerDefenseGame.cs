using System;
using System.Collections.Generic;
using CityBuilder.Core;
using CityBuilder.Maps;
using UnityEngine;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The daily mini-game «Оборона башнями» (the user, 2026-12-10; card daily-minigames.md): one smooth road from the
    /// orc portal to the Town Hall, ruins along it that the player restores into towers (archer, cannon, mage,
    /// ballista; 3 levels; one price, a sold tower turns back into a ruin), endless waves, a chief every
    /// td_chief_every-th wave dropping td_chief_crystals, the hall's health instead of lives. Lays the approved board out
    /// from TdBoard.json (Tools/minigame/td_board.py) at the start; every number comes from TdRules (its sheet tab).
    /// The HUD and the windows are TdHud's.
    /// </summary>
    public class TowerDefenseGame : MonoBehaviour
    {
        /// <summary>The boards (TdBoard1..5.json): one at random each run, never the same twice running (the user, 2026-12-10).</summary>
        [SerializeField] private TextAsset[] boards;
        /// <summary>The sandbox's living water (CityBuilder/MoatWater).</summary>
        [SerializeField] private Material waterMaterial;
        /// <summary>The sandbox maps' terrain palette: the ground's colour zones (and the season's copy through SeasonStyle).</summary>
        [SerializeField] private Material terrainMaterial;
        [SerializeField] private GameObject[] ruinModels = new GameObject[3];
        [Tooltip("Archer 1-3, cannon 1-3, mage 1-3, ballista 1-3.")]
        [SerializeField] private GameObject[] towerModels = new GameObject[12];
        [SerializeField] private GameObject firModel, leafyModel, bushModel;
        [SerializeField] private GameObject[] mountainModels = new GameObject[3];
        [SerializeField] private GameObject portalModel, hallModel;
        /// <summary>The portal's life as in the sandbox (OrcPortalFx): the whirlpool, the runes, the glow with embers.</summary>
        [SerializeField] private Material portalVortexMaterial, portalRunesMaterial, portalHaloMaterial;
        /// <summary>The turning tops of the cannon and the ballista (kind*3+level-1, the rest empty).</summary>
        [SerializeField] private GameObject[] towerTops;
        /// <summary>Which way each top's weapon points in its model, degrees (measured by setup: meshes are not readable here).</summary>
        [SerializeField] private float[] towerTopYaw;
        /// <summary>Where each top's muzzle / bolt tip is in its model (measured by setup).</summary>
        [SerializeField] private Vector3[] towerMuzzle;
        /// <summary>The mage's chain lightning.</summary>
        [SerializeField] private Material lightningMaterial;
        [Tooltip("Raider, thrower, brute, chief -- the order of TdOrc.")]
        [SerializeField] private GameObject[] orcModels = new GameObject[4];
        [SerializeField] private Material groundMaterial, roadMaterial, roadEdgeMaterial, rangeMaterial;
        [Tooltip("Arrow, cannonball, magic, bolt -- the order of TdTower.")]
        [SerializeField] private Material[] shotMaterials = new Material[4];
        [SerializeField] private string menuScene = "MainMenu";
        [SerializeField] private UI.SettingsPanelController settingsPanel;

        [Serializable]
        private class BoardFile
        {
            public string name;
            public int season, land;
            public float[] hall, ground;
            public float road_half, river_half, tower_scale, ruin_scale, orc_scale, tree_scale;
            public CameraFile camera;
        }

        [Serializable]
        private class CameraFile
        {
            public float[] look;
            public float pitch, distance, hfov;
        }

        public class Orc
        {
            public TdOrc Kind;
            public Transform Root, Model;
            public float Hp, MaxHp, Speed, Distance, SlowUntil, SlowFactor = 1f, Phase, DeadFor;
            /// <summary>The mage tower whose lightning slows this orc now (each holds at most td_mage_slow_max_N at once).</summary>
            public Slot SlowedBy;
            public int Index, Road;
            /// <summary>Seconds since it came out of the portal: it grows out of the whirlpool first.</summary>
            public float Age;
            public bool Dead, Arrived;
        }

        public class Slot
        {
            public int Id;
            public Vector3 Position;
            public GameObject Ruin, Tower;
            /// <summary>The cannon's / ballista's top, turned to its target; its own forward is <see cref="TopYaw"/> off the model's.</summary>
            public Transform Top;
            public float TopYaw;
            public Vector3 Muzzle;
            public bool Built;
            public TdTower Kind;
            public int Level;
            public float Cooldown;
            public float Yaw;
        }

        private class Shot
        {
            public Transform T;
            public TdTower Kind;
            public int Level;
            public Orc Target;
            public Vector3 From, Aim;
            public float Time, Duration;
        }

        public static TowerDefenseGame Live { get; private set; }

        // the run's state (TdHud reads it)
        public int Coins { get; private set; }
        public int HallHp { get; private set; }
        public int HallMax { get; private set; }
        public int Wave { get; private set; }
        public int RunCrystals { get; private set; }
        public int ChiefsKilled { get; private set; }
        public bool Over { get; private set; }
        public bool Fast { get; private set; }
        public bool Paused { get; private set; }
        /// <summary>The first-run tutorial holds the waves until the first tower stands (TdHud).</summary>
        public bool HoldWaves;
        public const string GameId = "td";
        /// <summary>Where the orcs come out (the first road's start): the tutorial's ruin is the one nearest to it.</summary>
        public Vector3 RoadStart => _roads.Count > 0 && _roads[0].Count > 0 ? _roads[0][0] : Vector3.zero;
        public float NextWaveIn => _queue.Count == 0 ? Mathf.Max(0f, _nextWave) : -1f;
        public IReadOnlyList<Slot> Slots => _slots;
        public IReadOnlyList<Orc> Orcs => _orcs;
        public Camera Cam => _cam;
        public event Action<int> ChiefWaveStarted;
        public event Action<Vector3> ChiefKilled;
        public event Action Defeated;
        public event Action HallHit;

        /// <summary>Each road from its portal to the hall, and how far along it each point is.</summary>
        private readonly List<List<Vector3>> _roads = new List<List<Vector3>>();
        private readonly List<List<float>> _alongs = new List<List<float>>();
        /// <summary>The fords: road, from, to (distances along it) -- orcs wade slower there.</summary>
        private readonly List<float[]> _fords = new List<float[]>();
        private int _spawned;
        private readonly List<GameObject> _portals = new List<GameObject>();
        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<Orc> _orcs = new List<Orc>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly Queue<TdOrc> _queue = new Queue<TdOrc>();
        private readonly Stack<Transform>[] _shotPool = { new Stack<Transform>(), new Stack<Transform>(), new Stack<Transform>(), new Stack<Transform>() };
        private BoardFile _board;
        private Camera _cam;
        private float _hfov = 57f, _nextWave, _spawnIn;
        private Transform _hall, _ring;
        private float _hallShake;
        private Vector3 _hallHome;
        private int _queueWave;
        private bool _ended;

        private void Awake()
        {
            Live = this;
            Time.timeScale = 1f;
        }

        /// <summary>The board of this run: random among the boards, not the one of the last run.</summary>
        private TextAsset PickBoard()
        {
            var count = boards != null ? boards.Length : 0;
            if (count == 0) return null;
            var last = PlayerPrefs.GetInt("td_last_board", -1);
            var pick = UnityEngine.Random.Range(0, count);
            if (count > 1 && pick == last) pick = (pick + 1 + UnityEngine.Random.Range(0, count - 1)) % count;
            PlayerPrefs.SetInt("td_last_board", pick);
            return boards[pick];
        }

        private void OnDestroy()
        {
            if (Live == this) Live = null;
            Time.timeScale = 1f;
            // the board's season was this scene's only: the next scene gets the player's own back
            SeasonStyle.MapForced = null;
            SeasonStyle.ApplyToScene();
        }

        private void Start()
        {
            var file = PickBoard();
            _board = JsonUtility.FromJson<BoardFile>(file.text);
            var raw = MiniJson(file.text);
            // each board in its own season (desert: summer without the forest), as a sandbox map would be dressed
            SeasonStyle.MapForced = (MapSeason)Mathf.Clamp(_board.season, 0, 3);
            SeasonStyle.ApplyToScene();
            BuildBoard(raw);
            SeasonStyle.DressAny(gameObject);
            SetUpCamera();
            Coins = TdRules.StartCoins;
            HallMax = HallHp = TdRules.HallHp;
            _nextWave = TdRules.FirstWaveSeconds;
            gameObject.AddComponent<TdHud>().Bind(this);
        }

        // ------------------------------------------------------------------ the board

        /// <summary>The arrays JsonUtility cannot read (arrays of arrays), parsed by hand.</summary>
        private static Dictionary<string, List<float[]>> MiniJson(string text)
        {
            var result = new Dictionary<string, List<float[]>>();
            foreach (var key in new[] { "road", "road2", "road3", "portals", "ruins", "trees", "bushes", "mountains", "fords", "lakes", "river", "bridges" })
            {
                var list = new List<float[]>();
                var at = text.IndexOf($"\"{key}\":[[", StringComparison.Ordinal);
                if (at >= 0)
                {
                    var i = at + key.Length + 5;  // past `"key":[[`
                    var end = text.IndexOf("]]", i, StringComparison.Ordinal);
                    foreach (var row in text.Substring(i, end - i).Split(new[] { "],[" }, StringSplitOptions.None))
                    {
                        var cells = row.Split(',');
                        var nums = new float[cells.Length];
                        for (var k = 0; k < cells.Length; k++)
                            float.TryParse(cells[k], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out nums[k]);
                        list.Add(nums);
                    }
                }
                result[key] = list;
            }
            return result;
        }

        private static Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);

        private void BuildBoard(Dictionary<string, List<float[]>> raw)
        {
            // the water first: the land sinks to it, and the roads follow the land (a ford goes under the water)
            foreach (var l in raw["lakes"]) _lakes.Add(l);
            foreach (var p in raw["river"]) _river.Add(P(p[0], p[1]));
            BuildLand();
            // the water reaches a little past where the bank meets its level: the land hides the rest
            foreach (var l in _lakes) WaterDisc(new[] { l[0], l[1], l[2] + LakeReach, l[3] + LakeReach });
            if (_river.Count > 1) WaterRibbon(_river, _board.river_half + RiverReach);

            foreach (var key in new[] { "road", "road2", "road3" })
            {
                if (raw[key].Count < 2) continue;
                var road = new List<Vector3>();
                foreach (var p in raw[key]) road.Add(P(p[0], p[1], HeightAt(p[0], p[1])));
                var along = new List<float> { 0f };
                for (var i = 1; i < road.Count; i++) along.Add(along[i - 1] + Vector3.Distance(road[i - 1], road[i]));
                _roads.Add(road);
                _alongs.Add(along);
                Ribbon("RoadEdge", road, _board.road_half + 0.14f, 0.015f, roadEdgeMaterial);
                Ribbon("Road", road, _board.road_half, 0.02f, roadMaterial);
            }
            _fords.AddRange(raw["fords"]);

            // a bridge: a plank deck where the road crosses itself (x, y, yaw, length, width)
            foreach (var b in raw["bridges"])
            {
                var rot = Quaternion.Euler(0f, b[2], 0f);
                var c = P(b[0], b[1], 0.035f);
                var u = rot * Vector3.forward * b[3] * 0.5f;
                var v = rot * Vector3.right * b[4] * 0.5f;
                Flat("Bridge", new[] { c - u - v, c + u - v, c + u + v, c - u + v }, roadEdgeMaterial);
            }

            var rng = new System.Random(11);
            var ruins = raw["ruins"];
            for (var i = 0; i < ruins.Count; i++)
            {
                var slot = new Slot { Id = i, Position = P(ruins[i][0], ruins[i][1]), Yaw = rng.Next(0, 360) };
                _slots.Add(slot);
                slot.Ruin = Place(ruinModels[i % ruinModels.Length], slot.Position, slot.Yaw, _board.ruin_scale, "Ruin" + i);
            }

            // the forest, the bushes and the mountains: one mesh each kind of material (mobile: a few draw calls)
            var parts = new List<(GameObject model, Vector3 at, float yaw, float scale)>();
            foreach (var t in raw["trees"]) parts.Add((t[0] < 0.5f ? firModel : leafyModel, P(t[1], t[2]), t[3], t[4] * _board.tree_scale));
            foreach (var b in raw["bushes"]) parts.Add((bushModel, P(b[0], b[1]), b[2], 1f));
            foreach (var m in raw["mountains"]) parts.Add((mountainModels[Mathf.Clamp((int)m[0], 0, mountainModels.Length - 1)], P(m[1], m[2]), m[3], m[4]));
            Combine("Scenery", parts);

            foreach (var portal in raw["portals"])
            {
                var look = Place(portalModel, P(portal[0], portal[1]), portal[2], 1f, "Portal");
                if (look == null) continue;
                // alive while it waits (the user, 2026-12-11), a flare when a wave comes out (WaveStarts)
                CityBuilder.Combat.OrcPortalFx.DressLit(look, portalVortexMaterial, portalRunesMaterial, portalHaloMaterial);
                _portals.Add(look);
            }
            var hall = _board.hall;
            var h = Place(hallModel, P(hall[0], hall[1]), hall[2], hall[3], "TownHall");
            if (h != null)
            {
                _hall = h.transform;
                _hallHome = _hall.position;
            }
            _ring = Disc("Range", rangeMaterial).transform;
            _ring.gameObject.SetActive(false);
        }

        private GameObject Place(GameObject model, Vector3 at, float yaw, float scale, string name)
        {
            if (model == null) return null;
            var go = Instantiate(model, at, Quaternion.Euler(0f, yaw, 0f), transform);
            go.name = name;
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        private GameObject Flat(string name, Vector3[] corners, Material material)
        {
            var mesh = new Mesh { vertices = corners, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            mesh.RecalculateNormals();
            return MeshObject(name, mesh, material);
        }

        private GameObject MeshObject(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private void Ribbon(string name, List<Vector3> line, float half, float y, Material material)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (var i = 0; i < line.Count; i++)
            {
                var a = line[Mathf.Max(0, i - 1)];
                var b = line[Mathf.Min(line.Count - 1, i + 1)];
                var d = (b - a).normalized;
                var n = new Vector3(-d.z, 0f, d.x);
                verts.Add(line[i] + n * half + Vector3.up * y);
                verts.Add(line[i] - n * half + Vector3.up * y);
                if (i == 0) continue;
                var k = 2 * i;
                tris.AddRange(new[] { k - 2, k, k - 1, k - 1, k, k + 1 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            // a ribbon wound either way must face up
            var normals = mesh.normals;
            if (normals.Length > 0 && normals[0].y < 0f)
            {
                for (var i = 0; i < tris.Count; i += 3) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
            }
            MeshObject(name, mesh, material);
        }

        // ------------------------------------------------------------------ the land and the water

        /// <summary>The lakes (cx, cz, rx, rz) and the river's line: the land sinks into them.</summary>
        private readonly List<float[]> _lakes = new List<float[]>();
        private readonly List<Vector3> _river = new List<Vector3>();
        private const float WaterLevel = -0.12f, LakeDepth = 0.6f, RiverDepth = 0.34f, BankWidth = 0.7f;
        /// <summary>The water's shore colours are laid out per this many cells (MoatWater's units: lip, foam, band).</summary>
        private const float WaterScale = 2.6f;
        /// <summary>
        /// How far the water mesh reaches past the lake's / river's line: its foam lip (MoatWater _Lip, 0.12 x WaterScale)
        /// must fall where the bank meets the water's level, the band before it is under the land.
        /// </summary>
        private const float LakeReach = 0.6f, RiverReach = 0.5f;

        // cells of the sandbox maps' terrain palette (Tools/blender/terrain.py TERRAIN_PALETTE, 8 x 6)
        private static readonly int[] GreenCells = { 0, 1, 2, 3, 41, 40 };   // grass_light, grass, grass_mid, grass_lush, *_b
        private static readonly int[] SandCells = { 8, 12, 9, 7, 15, 10 };   // sand, path, sand_wet, grass_dry, pebble, dirt
        private const int BankCell = 8, BedCell = 9, ForestCell = 5;         // sand, sand_wet, forest_floor

        private static Vector2 PaletteCell(int i) => new Vector2((i % 8 + 0.5f) / 8f, 1f - (i / 8 + 0.5f) / 6f);

        /// <summary>How far into the water a point is, in cells (negative: on land, that far from the shore).</summary>
        private float WaterDepthInto(float x, float z, out float depth)
        {
            var best = -99f;
            depth = RiverDepth;
            foreach (var l in _lakes)
            {
                var dx = (x - l[0]) / l[2];
                var dz = (z - l[1]) / l[3];
                var w = (1f - Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Min(l[2], l[3]);
                if (w > best) { best = w; depth = LakeDepth; }
            }
            if (_river.Count > 1)
            {
                var near = 99f;
                var p = new Vector3(x, 0f, z);
                for (var i = 1; i < _river.Count; i++)
                {
                    var a = _river[i - 1];
                    var ab = _river[i] - a;
                    var t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                    near = Mathf.Min(near, Vector3.Distance(p, a + ab * t));
                }
                var w = _board.river_half - near;
                if (w > best) { best = w; depth = RiverDepth; }
            }
            return best;
        }

        /// <summary>The land's height: 0 on the plain, sinking down a bank into each lake and the river.</summary>
        private float HeightAt(float x, float z)
        {
            if (_lakes.Count == 0 && _river.Count < 2) return 0f;
            var w = WaterDepthInto(x, z, out var depth);
            return -depth * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-BankWidth, BankWidth, w));
        }

        /// <summary>
        /// The ground as the sandbox maps draw theirs (the user, 2026-12-10: «земля с разными цветами»): the terrain palette,
        /// calm zones of several greens (sands in the desert), a sand bank round the water. Faces are flat-coloured
        /// (the palette is read Closest), so a zone follows the triangles. Outside the field one plain forest-floor quad.
        /// </summary>
        private void BuildLand()
        {
            var g = _board.ground;
            var material = terrainMaterial != null ? terrainMaterial : groundMaterial;
            var cells = _board.land == 1 ? SandCells : GreenCells;
            var seed = (_board.name ?? "").Length * 13.7f;
            const float x0 = -24f, x1 = 24f, z0 = -15f, z1 = 16f, step = 0.8f;
            var nx = Mathf.CeilToInt((x1 - x0) / step);
            var nz = Mathf.CeilToInt((z1 - z0) / step);
            var heights = new float[nx + 1, nz + 1];
            for (var i = 0; i <= nx; i++)
                for (var k = 0; k <= nz; k++)
                    heights[i, k] = HeightAt(x0 + i * step, z0 + k * step);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c, int cell)
            {
                var n = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                var uv = PaletteCell(cell);
                uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
            }
            int CellAt(Vector3 a, Vector3 b, Vector3 c)
            {
                var m = (a + b + c) / 3f;
                if (m.y < -0.06f) return BedCell;
                if (_lakes.Count > 0 || _river.Count > 1)
                    if (WaterDepthInto(m.x, m.z, out _) > -BankWidth - 0.35f) return _board.land == 1 ? 9 : BankCell;
                // big calm zones (a slow noise) with a finer one wobbling their edges
                var v = Mathf.PerlinNoise(m.x * 0.085f + seed, m.z * 0.085f + seed * 0.5f) * 0.8f
                        + Mathf.PerlinNoise(m.x * 0.3f + 40f, m.z * 0.3f + seed) * 0.2f;
                var band = Mathf.Clamp(Mathf.FloorToInt((v - 0.2f) / 0.6f * 4f), 0, 3);
                // a rare second-noise patch of the palette's other shades
                if (Mathf.PerlinNoise(m.x * 0.16f + 77f + seed, m.z * 0.16f) > 0.74f) band = 4 + (band & 1);
                return cells[band];
            }
            for (var i = 0; i < nx; i++)
                for (var k = 0; k < nz; k++)
                {
                    var a = P(x0 + i * step, z0 + k * step, heights[i, k]);
                    var b = P(x0 + (i + 1) * step, z0 + k * step, heights[i + 1, k]);
                    var c = P(x0 + (i + 1) * step, z0 + (k + 1) * step, heights[i + 1, k + 1]);
                    var d = P(x0 + i * step, z0 + (k + 1) * step, heights[i, k + 1]);
                    // alternate the diagonal: a regular grid of same-way triangles reads as a pattern
                    if (((i + k) & 1) == 0)
                    {
                        Face(a, d, c, CellAt(a, d, c));
                        Face(a, c, b, CellAt(a, c, b));
                    }
                    else
                    {
                        Face(a, d, b, CellAt(a, d, b));
                        Face(b, d, c, CellAt(b, d, c));
                    }
                }
            // the plain under the forest and the mountains, below the deepest lake bed (above it, it hid the water)
            var y = -LakeDepth - 0.1f;
            var outer = new[] { P(g[0], g[1], y), P(g[0], g[3], y), P(g[2], g[3], y), P(g[2], g[1], y) };
            var o = verts.Count;
            verts.AddRange(outer);
            for (var j = 0; j < 4; j++) uvs.Add(PaletteCell(_board.land == 1 ? 7 : ForestCell));
            tris.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            var land = MeshObject("Ground", mesh, material);
            land.GetComponent<MeshRenderer>().receiveShadows = true;
        }

        /// <summary>
        /// A lake as the sandbox's living water (MoatWater: foam at the shore, the shallows' turquoise, the deep): a fan whose
        /// UV0.x is the distance from the shore in WaterScale cells, UV1.x = 8 (that one «bank» side).
        /// </summary>
        private void WaterDisc(float[] l)
        {
            const int n = 48;
            var verts = new List<Vector3> { P(l[0], l[1], WaterLevel) };
            var uvs = new List<Vector2> { new Vector2(Mathf.Min(l[2], l[3]) / WaterScale, 0f) };
            var masks = new List<Vector2> { new Vector2(8f, 0f) };
            var tris = new List<int>();
            for (var i = 0; i < n; i++)
            {
                var a = 2f * Mathf.PI * i / n;
                verts.Add(P(l[0] + Mathf.Cos(a) * l[2], l[1] + Mathf.Sin(a) * l[3], WaterLevel));
                uvs.Add(Vector2.zero);
                masks.Add(new Vector2(8f, 0f));
                tris.Add(0); tris.Add(1 + (i + 1) % n); tris.Add(1 + i);
            }
            WaterMesh("Lake", verts, uvs, masks, tris);
        }

        /// <summary>The river the same way: UV0.x runs across it bank to bank, both banks marked (2 | 8).</summary>
        private void WaterRibbon(List<Vector3> line, float half)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var masks = new List<Vector2>();
            var tris = new List<int>();
            var across = 2f * half / WaterScale;
            for (var i = 0; i < line.Count; i++)
            {
                var d = (line[Mathf.Min(line.Count - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
                var n = new Vector3(-d.z, 0f, d.x);
                verts.Add(line[i] + n * half + Vector3.up * WaterLevel);
                verts.Add(line[i] - n * half + Vector3.up * WaterLevel);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(across, 0f));
                masks.Add(new Vector2(10f, 0f));
                masks.Add(new Vector2(10f, 0f));
                if (i == 0) continue;
                var k = 2 * i;
                tris.AddRange(new[] { k - 2, k, k - 1, k - 1, k, k + 1 });
            }
            WaterMesh("River", verts, uvs, masks, tris);
        }

        private void WaterMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<Vector2> masks, List<int> tris)
        {
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, masks);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0f)
            {
                for (var i = 0; i < tris.Count; i += 3) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
            }
            MeshObject(name, mesh, waterMaterial);
        }

        private GameObject Disc(string name, Material material)
        {
            const int n = 48;
            var verts = new Vector3[n + 1];
            var tris = new int[n * 3];
            for (var i = 0; i < n; i++)
            {
                var a = 2f * Mathf.PI * i / n;
                verts[i + 1] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                tris[3 * i] = 0;
                tris[3 * i + 1] = 1 + (i + 1) % n;
                tris[3 * i + 2] = 1 + i;
            }
            var mesh = new Mesh { vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            return MeshObject(name, mesh, material);
        }

        private void Combine(string name, List<(GameObject model, Vector3 at, float yaw, float scale)> parts)
        {
            var byMaterial = new Dictionary<Material, List<CombineInstance>>();
            foreach (var (model, at, yaw, scale) in parts)
            {
                if (model == null) continue;
                var place = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
                foreach (var f in model.GetComponentsInChildren<MeshFilter>())
                {
                    var r = f.GetComponent<MeshRenderer>();
                    if (f.sharedMesh == null || r == null) continue;
                    var local = model.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    for (var s = 0; s < f.sharedMesh.subMeshCount; s++)
                    {
                        var m = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)];
                        if (!byMaterial.TryGetValue(m, out var list)) byMaterial[m] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = place * local });
                    }
                }
            }
            foreach (var pair in byMaterial)
            {
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                var go = MeshObject(name, mesh, pair.Key);
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        private void SetUpCamera()
        {
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            var c = _board.camera;
            _hfov = c.hfov;
            var look = P(c.look[0], c.look[1]);
            var p = c.pitch * Mathf.Deg2Rad;
            _cam.transform.position = look + new Vector3(0f, Mathf.Sin(p), -Mathf.Cos(p)) * c.distance;
            _cam.transform.rotation = Quaternion.LookRotation(look - _cam.transform.position, Vector3.up);
            _cam.nearClipPlane = 1f;
            _cam.farClipPlane = 200f;
            FitCamera();
        }

        /// <summary>The board is framed by its WIDTH: the vertical field of view follows the screen's shape.</summary>
        private void FitCamera()
        {
            var aspect = Mathf.Max(0.5f, _cam.aspect);
            _cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(_hfov * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
        }

        // ------------------------------------------------------------------ the player's moves (TdHud calls them)

        public bool CanAfford(int price) => Coins >= price;

        public bool Build(Slot slot, TdTower kind)
        {
            if (Over || slot.Built) return false;
            var price = TdRules.Cost(kind, 1);
            if (Coins < price) return false;
            Coins -= price;
            slot.Built = true;
            slot.Kind = kind;
            slot.Level = 1;
            slot.Cooldown = 0.3f;
            if (slot.Ruin != null) slot.Ruin.SetActive(false);
            Swap(slot);
            return true;
        }

        public bool Upgrade(Slot slot)
        {
            if (Over || !slot.Built || slot.Level >= TdRules.MaxLevel) return false;
            var price = TdRules.Cost(slot.Kind, slot.Level + 1);
            if (Coins < price) return false;
            Coins -= price;
            slot.Level++;
            Swap(slot);
            return true;
        }

        public void Sell(Slot slot)
        {
            if (Over || !slot.Built) return;
            Coins += TdRules.SellPrice(slot.Kind, slot.Level);
            slot.Built = false;
            if (slot.Tower != null) Destroy(slot.Tower);
            slot.Tower = null;
            if (slot.Ruin != null) slot.Ruin.SetActive(true);
        }

        private void Swap(Slot slot)
        {
            if (slot.Tower != null) Destroy(slot.Tower);
            var index = (int)slot.Kind * TdRules.MaxLevel + slot.Level - 1;
            var model = towerModels[index];
            var yaw = slot.Top != null ? slot.Top.eulerAngles.y : 0f;
            slot.Tower = Place(model, slot.Position, 0f, _board.tower_scale, $"Tower{slot.Id}");
            slot.Top = null;
            var topModel = towerTops != null && index < towerTops.Length ? towerTops[index] : null;
            if (slot.Tower != null && topModel != null)
            {
                var top = Instantiate(topModel, slot.Tower.transform, false);
                top.name = "Top";
                slot.Top = top.transform;
                slot.TopYaw = towerTopYaw != null && index < towerTopYaw.Length ? towerTopYaw[index] : 0f;
                slot.Muzzle = towerMuzzle != null && index < towerMuzzle.Length ? towerMuzzle[index] : Vector3.zero;
                slot.Top.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            SeasonStyle.DressAny(slot.Tower);  // the board's season: snow on a winter tower
            if (slot.Tower != null) StartCoroutine(Pop(slot.Tower.transform));
        }

        private System.Collections.IEnumerator Pop(Transform t)
        {
            var full = t.localScale;
            for (var k = 0f; k < 1f && t != null; k += Time.unscaledDeltaTime / 0.35f)
            {
                var s = 1f + 0.25f * Mathf.Sin(k * Mathf.PI) * (1f - k);
                t.localScale = full * Mathf.Lerp(0.3f, 1f, Mathf.Min(1f, k * 2.5f)) * s;
                yield return null;
            }
            if (t != null) t.localScale = full;
        }

        public void ShowRange(Slot slot)
        {
            if (_ring == null) return;
            if (slot == null || !slot.Built)
            {
                _ring.gameObject.SetActive(false);
                return;
            }
            var r = TdRules.Range(slot.Kind, slot.Level);
            _ring.position = slot.Position + Vector3.up * 0.04f;
            _ring.localScale = new Vector3(r, 1f, r);
            _ring.gameObject.SetActive(true);
        }

        /// <summary>«Волну сейчас»: the next wave at once, td_call_bonus coins for the haste.</summary>
        public void CallWave()
        {
            if (Over || _queue.Count > 0) return;
            Coins += TdRules.CallBonus;
            _nextWave = 0f;
        }

        public void SetFast(bool fast)
        {
            Fast = fast;
            if (!Paused) Time.timeScale = fast ? 2f : 1f;
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : Fast ? 2f : 1f;
        }

        /// <summary>«Сдаться»: ends the run as a defeat (the crystals already won stay).</summary>
        public void GiveUp()
        {
            if (Over) return;
            SetPaused(false);
            Lose();
        }

        /// <summary>The menu's «В главное меню» mid-run: the run counts as ended (record, crystals), straight to the main menu.</summary>
        public void QuitToMenu()
        {
            if (!Over)
            {
                Over = true;
                _queue.Clear();
                TdStats.EndRun(Mathf.Max(0, Wave - 1), RunCrystals);
            }
            BackToMenu();
        }

        /// <summary>The settings panel (built by setup in this scene, the sandbox's own).</summary>
        public UI.SettingsPanelController Settings => settingsPanel;

        public void BackToMenu()
        {
            Time.timeScale = 1f;
            UI.LoadingScreen.Load(menuScene, false, TdRules.LoadingSeconds);
        }

        // ------------------------------------------------------------------ the run

        private void Update()
        {
            if (_cam != null) FitCamera();
            if (_hall != null)
            {
                _hallShake = Mathf.Max(0f, _hallShake - Time.deltaTime);
                _hall.position = _hallHome + (_hallShake > 0f ? new Vector3(Mathf.Sin(Time.time * 70f), 0f, Mathf.Cos(Time.time * 55f)) * 0.08f * _hallShake / 0.3f : Vector3.zero);
            }
            var dt = Time.deltaTime;
            if (!Over)
            {
                Waves(dt);
                Towers(dt);
            }
            Shots(dt);
            Bolts();
            Walk(dt);
        }

        private void Waves(float dt)
        {
            if (HoldWaves) return;
            if (_queue.Count > 0)
            {
                _spawnIn -= dt;
                if (_spawnIn <= 0f)
                {
                    Spawn(_queue.Dequeue(), _queueWave);
                    _spawnIn = TdRules.SpawnGapSeconds;
                    if (_queue.Count == 0) _nextWave = TdRules.WaveGapSeconds;
                }
                return;
            }
            _nextWave -= dt;
            if (_nextWave > 0f) return;
            Wave++;
            _queueWave = Wave;
            foreach (var o in TdRules.Wave(Wave)) _queue.Enqueue(o);
            // the portals flare: the whirlpool flashes white and a ring rolls out over the ground
            foreach (var portal in _portals) CityBuilder.Combat.OrcPortalFx.FlareOn(portal);
            _spawnIn = 0f;
            if (TdRules.IsChiefWave(Wave)) ChiefWaveStarted?.Invoke(Wave);
        }

        private void Spawn(TdOrc kind, int wave)
        {
            var model = orcModels[(int)kind];
            var root = new GameObject(kind.ToString()).transform;
            root.SetParent(transform, false);
            // the roads take the orcs in turn: on two portals each wave splits in half
            var road = _spawned++ % Mathf.Max(1, _roads.Count);
            root.position = _roads[road][0];
            Transform body = null;
            if (model != null)
            {
                body = Instantiate(model, root).transform;
                body.localPosition = Vector3.zero;
                body.localRotation = Quaternion.Euler(0f, 180f, 0f);
                body.localScale = Vector3.one * _board.orc_scale * (kind == TdOrc.Chief ? 1.25f : 1f);
            }
            var hp = TdRules.Hp(kind, wave);
            _orcs.Add(new Orc
            {
                Kind = kind, Root = root, Model = body, Hp = hp, MaxHp = hp, Speed = TdRules.Speed(kind, wave),
                Phase = UnityEngine.Random.value * 6f, Road = road,
            });
        }

        /// <summary>How far the orc still has to walk to the hall.</summary>
        private const float EmergeSeconds = 0.4f;

        private float Left(Orc o)
        {
            var along = _alongs[o.Road];
            return along[along.Count - 1] - o.Distance;
        }

        private bool InFord(Orc o)
        {
            foreach (var f in _fords)
                if ((int)f[0] == o.Road && o.Distance >= f[1] && o.Distance <= f[2]) return true;
            return false;
        }

        private void Walk(float dt)
        {
            for (var i = _orcs.Count - 1; i >= 0; i--)
            {
                var o = _orcs[i];
                if (o.Dead)
                {
                    o.DeadFor += dt;
                    if (o.Model != null)
                    {
                        o.Model.localRotation = Quaternion.Euler(Mathf.Min(90f, o.DeadFor * 300f), 180f, 0f);
                        o.Model.localPosition = Vector3.down * Mathf.Max(0f, o.DeadFor - 0.5f) * 0.8f;
                    }
                    if (o.DeadFor > 1.2f)
                    {
                        Destroy(o.Root.gameObject);
                        _orcs.RemoveAt(i);
                    }
                    continue;
                }
                if (Over) continue;
                if (o.Age < EmergeSeconds)
                {
                    o.Age += dt;
                    o.Root.localScale = Vector3.one * Mathf.SmoothStep(0.15f, 1f, o.Age / EmergeSeconds);
                }
                var slow = Time.time < o.SlowUntil ? o.SlowFactor : 1f;
                if (InFord(o)) slow *= TdRules.FordSlow;
                var path = _roads[o.Road];
                var along = _alongs[o.Road];
                o.Distance += o.Speed * slow * dt;
                if (o.Distance >= along[along.Count - 1])
                {
                    ReachHall(o);
                    Destroy(o.Root.gameObject);
                    _orcs.RemoveAt(i);
                    continue;
                }
                while (o.Index < along.Count - 2 && along[o.Index + 1] <= o.Distance) o.Index++;
                var a = path[o.Index];
                var b = path[o.Index + 1];
                var seg = Mathf.Max(1e-4f, along[o.Index + 1] - along[o.Index]);
                o.Root.position = Vector3.Lerp(a, b, (o.Distance - along[o.Index]) / seg);
                var dir = b - a;
                if (dir.sqrMagnitude > 1e-6f) o.Root.rotation = Quaternion.Slerp(o.Root.rotation, Quaternion.LookRotation(dir), 10f * dt);
                if (o.Model != null)
                {
                    var t = Time.time * (6f + o.Speed * 2f) + o.Phase;
                    o.Model.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(t)) * 0.08f;
                    o.Model.localRotation = Quaternion.Euler(0f, 180f, Mathf.Sin(t) * 6f);  // 180: the models look down -Z
                }
            }
        }

        private void ReachHall(Orc o)
        {
            HallHp = Mathf.Max(0, HallHp - TdRules.HallDamage(o.Kind));
            _hallShake = 0.3f;
            HallHit?.Invoke();
            if (HallHp <= 0) Lose();
        }

        private void Lose()
        {
            if (Over) return;
            Over = true;
            Time.timeScale = 1f;
            Fast = false;
            _queue.Clear();
            TdStats.EndRun(Mathf.Max(0, Wave - 1), RunCrystals);
            Defeated?.Invoke();
        }

        private void Towers(float dt)
        {
            foreach (var s in _slots)
            {
                if (!s.Built) continue;
                s.Cooldown -= dt;
                if (s.Cooldown > 0f && s.Top == null) continue;
                var range = TdRules.Range(s.Kind, s.Level);
                Orc best = null;
                foreach (var o in _orcs)
                {
                    if (o.Dead) continue;
                    var d = o.Root.position - s.Position;
                    d.y = 0f;
                    if (d.sqrMagnitude > range * range) continue;
                    // the one nearest the hall: the most dangerous
                    if (best == null || Left(o) < Left(best)) best = o;
                }
                if (best == null) continue;
                if (s.Top != null)
                {
                    // the gun turns to its target first (all round: the user, 2026-12-10)
                    var to = best.Root.position - s.Position;
                    var want = Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - s.TopYaw, 0f);
                    s.Top.rotation = Quaternion.RotateTowards(s.Top.rotation, want, 360f * dt);
                    if (s.Cooldown > 0f) continue;
                }
                s.Cooldown = TdRules.Reload(s.Kind, s.Level);
                Fire(s, best);
            }
        }

        private void Fire(Slot s, Orc target)
        {
            if (s.Kind == TdTower.Mage)
            {
                Lightning(s, target);
                return;
            }
            var t = TakeShot(s.Kind);
            // from the muzzle of a turning gun, else from the top of the tower
            var from = s.Top != null ? s.Top.TransformPoint(s.Muzzle) : s.Position + Vector3.up * (1.2f + 0.25f * s.Level) * _board.tower_scale;
            var aim = target.Root.position + Vector3.up * 0.6f;
            var speed = s.Kind == TdTower.Cannon ? 14f : s.Kind == TdTower.Ballista ? 22f : 16f;
            _shots.Add(new Shot { T = t, Kind = s.Kind, Level = s.Level, Target = target, From = from, Aim = aim, Duration = Vector3.Distance(from, aim) / speed });
            t.position = from;
        }

        // ------------------------------------------------------------------ the mage: chain lightning (the user, 2026-12-10)

        private class Bolt
        {
            public LineRenderer Line;
            public Vector3[] Points;
            public Orc[] Hits;
            public float Until;
        }

        private readonly List<Bolt> _bolts = new List<Bolt>();
        private readonly Stack<LineRenderer> _boltPool = new Stack<LineRenderer>();
        private readonly List<Orc> _chain = new List<Orc>();

        /// <summary>
        /// The mage's strike: the lightning hits its target at once, then jumps to the nearest orc not yet hit within
        /// td_mage_chain_range, td_mage_chain_N times; each jump does td_mage_chain_falloff of the one before, every
        /// orc it touches is slowed.
        /// </summary>
        private void Lightning(Slot s, Orc target)
        {
            _chain.Clear();
            _chain.Add(target);
            var jumps = TdRules.ChainJumps(s.Level);
            var reach = TdRules.ChainRange;
            for (var j = 0; j < jumps; j++)
            {
                var last = _chain[_chain.Count - 1];
                Orc next = null;
                var best = reach * reach;
                foreach (var o in _orcs)
                {
                    if (o.Dead || _chain.Contains(o)) continue;
                    var d = o.Root.position - last.Root.position;
                    d.y = 0f;
                    if (d.sqrMagnitude <= best) { best = d.sqrMagnitude; next = o; }
                }
                if (next == null) break;
                _chain.Add(next);
            }
            var from = s.Position + Vector3.up * (1.2f + 0.25f * s.Level) * _board.tower_scale;
            var bolt = new Bolt { Line = TakeBolt(), Hits = _chain.ToArray(), Until = Time.time + 0.22f };
            bolt.Points = new Vector3[1 + bolt.Hits.Length];
            bolt.Points[0] = from;
            var damage = TdRules.Damage(TdTower.Mage, s.Level);
            for (var i = 0; i < bolt.Hits.Length; i++)
            {
                var o = bolt.Hits[i];
                bolt.Points[i + 1] = o.Root.position + Vector3.up * 0.7f;
                // a tower slows at most td_mage_slow_max_N orcs at once (the user, 2026-12-10): the ones it already
                // holds are refreshed, a new one only while there is room
                if (o.SlowedBy == s && Time.time < o.SlowUntil || SlowedBy(s) < TdRules.SlowMax(s.Level))
                {
                    o.SlowUntil = Time.time + TdRules.SlowSeconds;
                    o.SlowFactor = TdRules.Slow(s.Level);
                    o.SlowedBy = s;
                }
                Hurt(o, damage);
                damage *= TdRules.ChainFalloff;
            }
            _bolts.Add(bolt);
            Zigzag(bolt);
        }

        private int SlowedBy(Slot s)
        {
            var n = 0;
            foreach (var o in _orcs)
                if (!o.Dead && o.SlowedBy == s && Time.time < o.SlowUntil) n++;
            return n;
        }

        private LineRenderer TakeBolt()
        {
            if (_boltPool.Count > 0)
            {
                var l = _boltPool.Pop();
                l.gameObject.SetActive(true);
                return l;
            }
            var line = new GameObject("Lightning").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = lightningMaterial;
            line.useWorldSpace = true;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        /// <summary>A fresh jagged line through the bolt's points: 6 kinks between each two.</summary>
        private static void Zigzag(Bolt b)
        {
            const int kinks = 6;
            var n = (b.Points.Length - 1) * kinks + 1;
            b.Line.positionCount = n;
            for (var i = 0; i < b.Points.Length - 1; i++)
            {
                var a = b.Points[i];
                var c = b.Points[i + 1];
                for (var k = 0; k < kinks; k++)
                {
                    var t = (float)k / kinks;
                    var p = Vector3.Lerp(a, c, t);
                    if (k > 0) p += UnityEngine.Random.insideUnitSphere * 0.28f;
                    b.Line.SetPosition(i * kinks + k, p);
                }
            }
            b.Line.SetPosition(n - 1, b.Points[b.Points.Length - 1]);
        }

        private void Bolts()
        {
            for (var i = _bolts.Count - 1; i >= 0; i--)
            {
                var b = _bolts[i];
                var left = b.Until - Time.time;
                if (left <= 0f)
                {
                    b.Line.gameObject.SetActive(false);
                    _boltPool.Push(b.Line);
                    _bolts.RemoveAt(i);
                    continue;
                }
                // the line follows the orcs it hit, flickers and thins out
                for (var h = 0; h < b.Hits.Length; h++)
                    if (b.Hits[h].Root != null) b.Points[h + 1] = b.Hits[h].Root.position + Vector3.up * 0.7f;
                Zigzag(b);
                var w = 0.34f * Mathf.Clamp01(left / 0.22f);
                b.Line.widthMultiplier = w;
            }
        }

        private Transform TakeShot(TdTower kind)
        {
            var pool = _shotPool[(int)kind];
            if (pool.Count > 0)
            {
                var t = pool.Pop();
                t.gameObject.SetActive(true);
                return t;
            }
            var go = GameObject.CreatePrimitive(kind == TdTower.Archer || kind == TdTower.Ballista ? PrimitiveType.Cube : PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localScale = kind switch
            {
                TdTower.Archer => new Vector3(0.06f, 0.06f, 0.55f),
                TdTower.Ballista => new Vector3(0.12f, 0.12f, 1.0f),
                TdTower.Cannon => Vector3.one * 0.32f,
                _ => Vector3.one * 0.34f,
            };
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = shotMaterials[(int)kind];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private void Shots(float dt)
        {
            for (var i = _shots.Count - 1; i >= 0; i--)
            {
                var s = _shots[i];
                if (s.Target != null && !s.Target.Dead) s.Aim = s.Target.Root.position + Vector3.up * 0.6f;
                s.Time += dt;
                var k = Mathf.Clamp01(s.Time / Mathf.Max(0.05f, s.Duration));
                var pos = Vector3.Lerp(s.From, s.Aim, k);
                // a cannon fires straight, the ball only dips a little (not a mortar: the user, 2026-12-10)
                if (s.Kind == TdTower.Cannon) pos += Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.06f * Vector3.Distance(s.From, s.Aim);
                var dir = pos - s.T.position;
                s.T.position = pos;
                if (dir.sqrMagnitude > 1e-6f) s.T.rotation = Quaternion.LookRotation(dir);
                if (k < 1f) continue;
                Hit(s);
                s.T.gameObject.SetActive(false);
                _shotPool[(int)s.Kind].Push(s.T);
                _shots.RemoveAt(i);
            }
        }

        private void Hit(Shot s)
        {
            var damage = TdRules.Damage(s.Kind, s.Level);
            if (s.Kind == TdTower.Cannon)
            {
                var r = TdRules.Splash(s.Level);
                foreach (var o in _orcs.ToArray())
                {
                    if (o.Dead) continue;
                    var d = o.Root.position - s.Aim;
                    d.y = 0f;
                    if (d.sqrMagnitude <= r * r) Hurt(o, damage);
                }
                return;
            }
            if (s.Target == null || s.Target.Dead) return;
            Hurt(s.Target, damage);
        }

        private void Hurt(Orc o, float damage)
        {
            if (o.Dead || Over) return;
            o.Hp -= damage;
            if (o.Hp > 0f) return;
            o.Dead = true;
            Coins += TdRules.Coins(o.Kind);
            if (o.Kind == TdOrc.Chief)
            {
                ChiefsKilled++;
                var c = TdRules.ChiefCrystals;
                RunCrystals += c;
                // credited at once: a run left by closing the game keeps what it won
                Wallet.UpgradeCrystals += c;
                TdStats.AddCrystals(c);
                ChiefKilled?.Invoke(o.Root.position);
            }
        }

        /// <summary>The ad's double after the defeat: the run's crystals once more.</summary>
        public void Double()
        {
            Wallet.UpgradeCrystals += RunCrystals;
            TdStats.AddCrystals(RunCrystals);
        }
    }

    /// <summary>The mini-game's records kept on the device: the best wave and the crystals won in all runs.</summary>
    public static class TdStats
    {
        private const string RecordKey = "minigame.td_record";
        private const string TotalKey = "minigame.td_total";
        public static int Record => PlayerPrefs.GetInt(RecordKey, 0);
        public static int Total => PlayerPrefs.GetInt(TotalKey, 0);
        public static bool LastWasRecord { get; private set; }
        /// <summary>The record before the run just ended (the end card's «прошлый рекорд»).</summary>
        public static int PreviousRecord { get; private set; }

        public static void EndRun(int waves, int crystals)
        {
            PreviousRecord = Record;
            LastWasRecord = waves > Record;
            if (LastWasRecord) Prefs.SetInt(RecordKey, waves);
            PlayerPrefs.Save();
        }

        public static void AddCrystals(int n)
        {
            Prefs.SetInt(TotalKey, Total + n);
            PlayerPrefs.Save();
        }
    }
}
