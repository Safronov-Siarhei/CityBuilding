using System.Collections;
using System.Collections.Generic;
using CityBuilder.Campaign;
using CityBuilder.Core;
using CityBuilder.Maps.Archipelago;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The numbers of mini-game 3 «Морской забег», read from the sheet's tab «Мини-игра: морской забег» (merged into
    /// minigametd.csv, keys searun_*). The energy is the tower defence's (TdEnergy): one pool for every mini-game.
    /// </summary>
    public static class SeaRunRules
    {
        private static float M(string key) => BalanceConfig.Instance != null ? BalanceConfig.Instance.Td(key) : 0f;

        public static float Speed => Mathf.Max(1f, M("searun_speed"));
        public static float LaneWidth => Mathf.Max(1f, M("searun_lane_width"));
        public static float ChannelHalf => Mathf.Max(4f, M("searun_channel_half"));
        public static float LaneSwapSec => Mathf.Max(0.05f, M("searun_lane_swap_sec"));
        public static int Hearts => Mathf.Max(1, Mathf.RoundToInt(M("searun_hearts")));
        public static float GapStart => Mathf.Max(4f, M("searun_gap_start"));
        public static float GapMin => Mathf.Max(3f, M("searun_gap_min"));
        public static float GapShrink => M("searun_gap_shrink_per_sec");
        public static float CrystalChance => Mathf.Clamp01(M("searun_crystal_chance"));
        public static float CurrentChance => Mathf.Clamp01(M("searun_current_chance"));
        public static float CurrentLength => Mathf.Max(6f, M("searun_current_length"));
        public static float CurrentPushSec => Mathf.Max(0.3f, M("searun_current_push_sec"));
        public static float TentacleChance => Mathf.Clamp01(M("searun_tentacle_chance"));
        public static float TentacleUpSec => Mathf.Max(0.3f, M("searun_tentacle_up_sec"));
        public static float TentacleDownSec => Mathf.Max(0.3f, M("searun_tentacle_down_sec"));
        public static float TentacleWarnSec => Mathf.Max(0.1f, M("searun_tentacle_warn_sec"));
        public static float HitSafeSec => Mathf.Max(0f, M("searun_hit_safe_sec"));
        public static float CamDistance => Mathf.Max(5f, M("searun_camera_distance"));
        public static float CamAhead => M("searun_camera_ahead");
        public static float IslandOverlap => M("searun_island_overlap");
        public static float StartClear => Mathf.Max(20f, M("searun_start_clear"));
    }

    /// <summary>
    /// Mini-game 3 «Морской забег» (the user, 2026-12-11; card daily-minigames.md). Our war ship sails up a channel
    /// between two sandbox islands seen from the sandbox's camera (pitch 50, FOV 60); three lanes, a swipe moves it one
    /// lane. Reefs and the kraken's tentacles (rising and sinking in a rhythm: pass when it is down) take a heart each (3, no
    /// mending); a current drifts the ship a lane sideways every so often (row against it, or hit the reef/shore it
    /// carries you to); crystals turn up on a lane now and then, sailing through one = +1 crystal on the account at once. The
    /// obstacles come denser as the run goes. The route is ONE stretch built at start from two library islands (the
    /// install's: no new download), copied three times and moved ahead as the ship passes.
    /// </summary>
    public class SeaRunGame : MonoBehaviour
    {
        public const string SceneName = "SeaRun";
        private const float WaterY = ArchipelagoMeshes.WaterLevel;

        [SerializeField] private IslandAsset[] leftIslands, rightIslands;
        [SerializeField] private int[] leftTurns, rightTurns;   // quarter turns per island (picked for the straightest shore)
        [SerializeField] private Material terrain;
        [SerializeField] private GameObject shipModel, rockModel, firModel, leafyModel;
        [SerializeField] private Material crystalMaterial, glowMaterial, foamMaterial, tentacleMaterial, suckerMaterial, rippleMaterial;
        [SerializeField] private Material sparkMaterial, splashMaterial, dustMaterial;
        [SerializeField] private SettingsPanelController settingsPanel;
        [SerializeField] private string menuScene = "MainMenu";

        private enum Kind { Reef, Current, Tentacle, Crystal }

        private class Thing
        {
            public Kind kind;
            public int lane;          // a current: its direction (-1 left, +1 right)
            public float z;
            public GameObject go;
            public float length, pushClock, rise;
            public bool inside;
            public Transform arm;
            public Renderer[] ripples;
            public readonly List<Transform> streaks = new List<Transform>();
            public float bornAt, phase, sparkClock;
            public bool done;
            public Transform gem;
        }

        private struct Debris
        {
            public Transform t;
            public Vector3 v, w;
            public bool splashed;
        }

        private readonly List<Transform> _segments = new List<Transform>();
        private readonly List<Thing> _things = new List<Thing>();
        private float _segmentLength;
        private Transform _ship, _cam, _sea;
        private int _lane = 1;
        private float _shipX, _shipZ, _nextSpawnZ, _elapsed, _safeUntil;
        private int _hearts, _crystals, _picked;
        private bool _over, _paused;
        private Vector2? _press;
        private Text _crystalsText;
        private Image[] _hearts0;
        private RectTransform _safe, _chip, _menuButton;
        private GameObject _menu, _window;
        private readonly List<GameObject> _hidden = new List<GameObject>();
        private readonly List<Debris> _debris = new List<Debris>();
        private readonly List<Renderer> _shipRenderers = new List<Renderer>();
        private ParticleSystem _sparks, _splash, _dust, _wake;
        private float _wakeClock;
        private float _shakeLeft, _jolt, _sinkTime, _chipPunch, _heartPunch;
        private Mesh _crystalMesh, _shallowMesh, _glowMesh, _streakMesh, _tentacleMesh, _rippleMesh;
        private MaterialPropertyBlock _rippleBlock;

        public bool Over => _over;

        /// <summary>The first-run tutorial (the user: the sea run needs only «swipe to change lanes»).</summary>
        private MiniTutorial _tutorial;
        private bool _tutorialWaiting;
        public const string GameId = "sea";

        private void Start()
        {
            Time.timeScale = 1f;
            _hearts = SeaRunRules.Hearts;
            _crystalMesh = CrystalMesh();
            _streakMesh = StreakMesh();
            _tentacleMesh = TentacleMesh();
            _rippleMesh = RippleMesh(32);
            _rippleBlock = new MaterialPropertyBlock();
            _glowMesh = GlowMesh(1.6f, 24);
            _shallowMesh = DiscMesh(2.2f, 24, ArchipelagoMeshes.PaletteUvOf(21));
            var template = BuildStretch();
            for (var k = 0; k < 3; k++)
            {
                var seg = k == 0 ? template : Instantiate(template, transform);
                seg.position = new Vector3(0f, 0f, k * _segmentLength);
                _segments.Add(seg);
            }
            _sea = SeaPlane();
            _ship = Instantiate(shipModel, transform).transform;
            _ship.name = "Ship";
            _shipRenderers.AddRange(_ship.GetComponentsInChildren<Renderer>());
            BuildFx();
            _shipX = LaneX(_lane);
            _ship.position = new Vector3(_shipX, WaterY, 0f);
            _cam = Camera.main != null ? Camera.main.transform : null;
            _nextSpawnZ = SeaRunRules.StartClear;   // open water first: no obstacle right at the start (the user)
            BuildHud();
            PlaceCamera();
            _tutorial = MiniTutorial.Create(_safe);
            if (!MiniTutorial.Done(GameId)) _tutorialWaiting = true;
        }

        /// <summary>The swipe step: the hole on the ship, the glove swiping toward the next lane.</summary>
        private void ShowSwipeStep(System.Action onTap)
        {
            var cam = Camera.main;
            if (cam == null || _ship == null) return;
            // the ring round the ship's middle: its renderers' bounds, not its pivot (that sits at the stern; the user)
            var bounds = new Bounds(_ship.position, Vector3.zero);
            var first = true;
            foreach (var r in _shipRenderers)
            {
                if (!(r is MeshRenderer)) continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            var ship = _tutorial.FromScreen(cam.WorldToScreenPoint(bounds.center));
            var side = _tutorial.FromScreen(cam.WorldToScreenPoint(new Vector3(LaneX(_lane == 2 ? 1 : _lane + 1), WaterY, _ship.position.z)));
            _tutorial.Step(L("#mtut_sea_1"), null, ship, new Vector2(260f, 260f), MiniTutorial.Gesture.Swipe, side, onTap);
        }

        /// <summary>The «?» in the menu: the step again -- the run waits for a lane change, as in the first run.</summary>
        private void ReplayTutorial()
        {
            _tutorialWaiting = true;
            ShowSwipeStep(null);
        }

        private static float LaneX(int lane) => (lane - 1) * SeaRunRules.LaneWidth;

        // ------------------------------------------------------------------ the route

        /// <summary>
        /// One stretch of the route: the left island pushed so its land ends ChannelHalf left of the middle line, the right
        /// one mirrored, both with their land starting at z = 0; plains, relief and coastal water as the sandbox draws them,
        /// the forest's cells planted with trees and the island's props, merged into a few meshes (mobile).
        /// </summary>
        private Transform BuildStretch()
        {
            var root = new GameObject("Stretch").transform;
            root.SetParent(transform, false);
            var trees = new Dictionary<Material, List<CombineInstance>>();
            var props = new List<CombineInstance>();
            // each shore is a row of islands laid end to end, overlapping a little so their coasts merge
            var lenL = PlaceShore(leftIslands, leftTurns, -1, root, trees, props);
            var lenR = PlaceShore(rightIslands, rightTurns, 1, root, trees, props);
            _segmentLength = Mathf.Max(20f, Mathf.Max(lenL, lenR) - SeaRunRules.IslandOverlap);
            foreach (var pair in trees) Merged("Trees", pair.Value, pair.Key, root);
            if (props.Count > 0) Merged("Props", props, terrain, root);
            return root;
        }

        private float PlaceShore(IslandAsset[] islands, int[] turns, int side, Transform root, Dictionary<Material, List<CombineInstance>> trees,
            List<CombineInstance> props)
        {
            var z = 0f;
            if (islands == null) return 0f;
            for (var k = 0; k < islands.Length; k++)
            {
                var turn = turns != null && k < turns.Length ? turns[k] : 0;
                var len = PlaceIsland(islands[k], turn, side, z, root, trees, props);
                if (len > 0f) z += len - SeaRunRules.IslandOverlap;
            }
            return z + SeaRunRules.IslandOverlap;
        }

        private float PlaceIsland(IslandAsset island, int turn, int side, float startZ, Transform root, Dictionary<Material, List<CombineInstance>> trees,
            List<CombineInstance> props)
        {
            if (island == null) return 0f;
            var n = island.Frame;
            var half = n / 2f;
            var q = Quaternion.Euler(0f, -90f * turn, 0f);
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
            {
                if ((island.Cell(i, j) & IslandAsset.Land) == 0) continue;
                var c = q * new Vector3(i - half + 0.5f, 0f, j - half + 0.5f);
                minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x);
                minZ = Mathf.Min(minZ, c.z); maxZ = Mathf.Max(maxZ, c.z);
            }
            if (minX > maxX) return 0f;
            var cx = side < 0 ? -SeaRunRules.ChannelHalf - (maxX + 0.5f) : SeaRunRules.ChannelHalf - (minX - 0.5f);
            var cz = startZ - (minZ - 0.5f);
            var at = new Vector3(cx, 0f, cz);
            var parts = new List<GameObject>();
            foreach (var prefab in new[] { island.Ground, island.Relief, island.Water })
            {
                if (prefab == null) continue;
                var go = Instantiate(prefab, root);
                // islands of one shore overlap: each lies on its own height so no two surfaces share a plane (flicker,
                // the user 2026-12-11); the waters sit a little low so a neighbour's beach never fights them
                var layer = startZ > 0f ? 1 : 0;
                go.transform.localPosition = at + (prefab == island.Water
                    ? new Vector3(0f, -0.03f - layer * 0.012f + side * 0.003f, 0f)
                    : new Vector3(0f, layer * 0.025f, 0f));
                go.transform.localRotation = q * prefab.transform.rotation;
                if (island.Palette != null)
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = island.Palette;
                if (prefab == island.Water)
                {
                    foreach (var f in go.GetComponentsInChildren<MeshFilter>())
                        if (f.sharedMesh != null) f.sharedMesh = ArchipelagoMeshes.LightenCoast(f.sharedMesh);
                }
                else parts.Add(go);
            }
            // heights for the trees: a ray onto the plain and the relief (colliders only for this, then gone)
            var colliders = new List<MeshCollider>();
            foreach (var go in parts)
                foreach (var f in go.GetComponentsInChildren<MeshFilter>())
                    colliders.Add(f.gameObject.AddComponent<MeshCollider>());
            Physics.SyncTransforms();
            var rng = new System.Random(island.IslandName.GetHashCode());
            for (var j = 0; j < n; j += 2)
            for (var i = 0; i < n; i += 2)
            {
                if ((island.Cell(i, j) & IslandAsset.Forest) == 0) continue;
                var p = at + q * new Vector3(i - half + 0.5f + (float)rng.NextDouble() - 0.5f, 0f, j - half + 0.5f + (float)rng.NextDouble() - 0.5f);
                var world = root.TransformPoint(p);
                if (!Physics.Raycast(world + Vector3.up * 40f, Vector3.down, out var hit, 80f)) continue;
                var model = rng.NextDouble() < 0.55 ? firModel : leafyModel;
                AddModel(model, root.InverseTransformPoint(hit.point), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    0.8f + (float)rng.NextDouble() * 0.5f, trees);
            }
            foreach (var c in colliders) Destroy(c);
            // the island's own props (rocks, bushes...) as the sandbox draws them
            var decor = island.Decor;
            if (decor != null)
                for (var k = 0; k < decor.Count; k++)
                {
                    var mesh = decor.Prototypes[decor.PrototypeOf(k)];
                    if (mesh == null) continue;
                    var m = Matrix4x4.TRS(at + q * decor.PositionOf(k), q * Quaternion.Euler(0f, decor.YawOf(k), 0f), Vector3.one * decor.ScaleOf(k));
                    props.Add(new CombineInstance { mesh = mesh, transform = m });
                }
            return maxZ - minZ + 1f;
        }

        private static void AddModel(GameObject model, Vector3 at, Quaternion turn, float scale, Dictionary<Material, List<CombineInstance>> into)
        {
            if (model == null) return;
            var place = Matrix4x4.TRS(at, turn, Vector3.one * scale);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                var local = place * model.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                for (var s = 0; s < f.sharedMesh.subMeshCount && s < r.sharedMaterials.Length; s++)
                {
                    var mat = r.sharedMaterials[s];
                    if (!into.TryGetValue(mat, out var list)) into[mat] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = local });
                }
            }
        }

        private static void Merged(string name, List<CombineInstance> parts, Material material, Transform parent)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>The open sea under everything: one quad in the palette's blue, following the ship.</summary>
        private Transform SeaPlane()
        {
            var uv = ArchipelagoMeshes.PaletteUvOf(22);
            var mesh = new Mesh { name = "SeaRunSea" };
            const float s = 400f;
            mesh.vertices = new[] { new Vector3(-s, 0f, -s), new Vector3(s, 0f, -s), new Vector3(s, 0f, s), new Vector3(-s, 0f, s) };
            mesh.uv = new[] { uv, uv, uv, uv };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            var go = new GameObject("Sea", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, WaterY - 0.02f, 0f);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = terrain;
            return go.transform;
        }

        // ------------------------------------------------------------------ the run

        private void Update()
        {
            TickDebris(Time.deltaTime);
            if (_over || _paused)
            {
                if (_over && _ship != null) Sink(Time.deltaTime);
                PlaceCamera();
                return;
            }
            if (_tutorialWaiting)
            {
                // the run waits for the first swipe (the ship rocks on the spot)
                var lane = _lane;
                ReadInput();
                if (!_tutorial.Showing) ShowSwipeStep(null);
                _ship.position = new Vector3(_shipX, WaterY + Mathf.Sin(Time.time * 2.2f) * 0.04f, _shipZ);
                PlaceCamera();
                if (_lane == lane) return;
                _tutorialWaiting = false;
                _tutorial.Hide();
                MiniTutorial.MarkDone(GameId);
            }
            var dt = Time.deltaTime;
            _elapsed += dt;
            ReadInput();
            _shipZ += SeaRunRules.Speed * dt;
            _shipX = Mathf.MoveTowards(_shipX, LaneX(_lane), SeaRunRules.LaneWidth / SeaRunRules.LaneSwapSec * dt);
            var tilt = (LaneX(_lane) - _shipX) * 6f;
            _jolt = Mathf.MoveTowards(_jolt, 0f, 60f * dt);
            _ship.position = new Vector3(_shipX, WaterY + Mathf.Sin(_elapsed * 2.2f) * 0.04f, _shipZ);
            _ship.rotation = Quaternion.Euler(Mathf.Sin(_elapsed * 1.7f) * 1.5f - _jolt * 0.5f, 0f, -tilt + _jolt);
            // a blinking ship while it cannot be hit
            var blink = _elapsed < _safeUntil && Mathf.FloorToInt(_elapsed * 10f) % 2 == 0;
            foreach (var r in _shipRenderers) r.enabled = !blink;
            foreach (var seg in _segments)
                if (seg.position.z + _segmentLength < _shipZ - 30f) seg.position += new Vector3(0f, 0f, _segmentLength * _segments.Count);
            _sea.position = new Vector3(0f, _sea.position.y, _shipZ);
            Wake(dt);
            Spawn();
            TickThings(dt);
            PlaceCamera();
        }

        private void ReadInput()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) _lane = Mathf.Max(0, _lane - 1);
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) _lane = Mathf.Min(2, _lane + 1);
            }
            var p = Pointer.current;
            if (p == null) return;
            if (p.press.wasPressedThisFrame) _press = p.position.ReadValue();
            if (_press.HasValue && (p.press.wasReleasedThisFrame || p.press.isPressed))
            {
                var d = p.position.ReadValue() - _press.Value;
                if (Mathf.Abs(d.x) > Screen.width * 0.05f && Mathf.Abs(d.x) > Mathf.Abs(d.y))
                {
                    _lane = Mathf.Clamp(_lane + (d.x > 0 ? 1 : -1), 0, 2);
                    _press = null;
                }
                else if (p.press.wasReleasedThisFrame) _press = null;
            }
        }

        private void PlaceCamera()
        {
            if (_cam == null) return;
            var look = new Vector3(0f, WaterY, _shipZ + SeaRunRules.CamAhead);
            _cam.rotation = Quaternion.Euler(50f, 0f, 0f);
            _cam.position = look - _cam.forward * SeaRunRules.CamDistance;
            if (_shakeLeft > 0f)
            {
                _shakeLeft -= Time.unscaledDeltaTime;
                _cam.position += Random.insideUnitSphere * (0.45f * Mathf.Clamp01(_shakeLeft / 0.35f));
            }
        }

        private void Spawn()
        {
            var ahead = _shipZ + 70f;
            while (_nextSpawnZ < ahead)
            {
                var z = _nextSpawnZ;
                var r = Random.value;
                var cur = SeaRunRules.CrystalChance + SeaRunRules.CurrentChance;
                if (r < SeaRunRules.CrystalChance) Add(Kind.Crystal, Random.Range(0, 3), z);
                else if (r < cur && _elapsed > 8f)
                {
                    // a current across all three lanes; a reef waits on the lane it drifts you to
                    var dir = Random.value < 0.5f ? -1 : 1;
                    Add(Kind.Current, dir, z);
                    Add(Kind.Reef, dir < 0 ? 0 : 2, z + SeaRunRules.CurrentLength * 0.7f);
                    _nextSpawnZ += SeaRunRules.CurrentLength;
                }
                else if (r < cur + SeaRunRules.TentacleChance && _elapsed > 15f) Add(Kind.Tentacle, Random.Range(0, 3), z);
                else
                {
                    var free = Random.Range(0, 3);
                    Add(Kind.Reef, (free + 1) % 3, z);
                    if (Random.value < Mathf.Clamp01(_elapsed / 90f)) Add(Kind.Reef, (free + 2) % 3, z);
                }
                _nextSpawnZ += Mathf.Max(SeaRunRules.GapMin, SeaRunRules.GapStart - SeaRunRules.GapShrink * _elapsed);
            }
        }

        private void Add(Kind kind, int lane, float z)
        {
            var t = new Thing { kind = kind, lane = lane, z = z, bornAt = _elapsed, phase = Random.value * 10f };
            var at = new Vector3(LaneX(lane), WaterY, z);
            switch (kind)
            {
                case Kind.Reef:
                    t.go = new GameObject("Reef");
                    t.go.transform.position = at;
                    Piece("Shallow", _shallowMesh, terrain, t.go.transform, new Vector3(0f, 0.012f, 0f), Vector3.one);
                    for (var k = 0; k < 3; k++)
                    {
                        var rock = Instantiate(rockModel, t.go.transform);
                        rock.name = "Rock";
                        rock.transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), -0.1f, Random.Range(-0.6f, 0.6f));
                        rock.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                        rock.transform.localScale = Vector3.one * Random.Range(0.6f, 1.1f);
                    }
                    break;
                case Kind.Current:
                    // white streaks drifting sideways over a darker band of water, all three lanes, CurrentLength long
                    t.length = SeaRunRules.CurrentLength;
                    t.go = new GameObject("Current");
                    t.go.transform.position = new Vector3(0f, WaterY, z);
                    for (var k = 0; k < 14; k++)
                    {
                        var st = Piece("Streak", _streakMesh, foamMaterial, t.go.transform,
                            new Vector3(Random.Range(-1f, 1f) * SeaRunRules.LaneWidth * 1.7f, 0.03f, Random.Range(0.5f, t.length - 0.5f)),
                            Vector3.one * Random.Range(0.8f, 1.3f)).transform;
                        st.localRotation = Quaternion.Euler(0f, lane < 0 ? 180f : 0f, 0f);   // turned, not mirrored (culling)
                        t.streaks.Add(st);
                    }
                    break;
                case Kind.Tentacle:
                    // the kraken's arm: down under the water, bubbles, up for a while, down again (each one its own phase)
                    t.go = new GameObject("Tentacle");
                    t.go.transform.position = at;
                    var arm = new GameObject("Arm", typeof(MeshFilter), typeof(MeshRenderer));
                    arm.transform.SetParent(t.go.transform, false);
                    arm.GetComponent<MeshFilter>().sharedMesh = _tentacleMesh;
                    arm.GetComponent<MeshRenderer>().sharedMaterials = new[] { tentacleMaterial, suckerMaterial };
                    t.length = Random.value < 0.5f ? 0f : 180f;   // a tentacle's yaw
                    arm.transform.localRotation = Quaternion.Euler(0f, t.length, 0f);
                    t.arm = arm.transform;
                    t.phase = Random.value * (SeaRunRules.TentacleUpSec + SeaRunRules.TentacleDownSec);
                    // water rings spreading from the arm (the user, 2026-12-11)
                    t.ripples = new Renderer[3];
                    for (var k = 0; k < t.ripples.Length; k++)
                        t.ripples[k] = Piece("Ripple", _rippleMesh, rippleMaterial, t.go.transform, new Vector3(0f, 0.05f + k * 0.004f, 0f), Vector3.one)
                            .GetComponent<Renderer>();
                    break;
                case Kind.Crystal:
                    // a big glowing gem hovering over the water, a soft violet glow on the water under it
                    t.go = new GameObject("Crystal");
                    t.go.transform.position = at;
                    t.gem = Piece("Gem", _crystalMesh, crystalMaterial, t.go.transform, new Vector3(0f, 1.3f, 0f), Vector3.one * 2.6f).transform;
                    Piece("Glow", _glowMesh, glowMaterial, t.go.transform, new Vector3(0f, 0.04f, 0f), Vector3.one);
                    break;
            }
            t.go.transform.SetParent(transform, true);
            _things.Add(t);
        }

        private static GameObject Piece(string name, Mesh mesh, Material material, Transform parent, Vector3 at, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private void TickThings(float dt)
        {
            for (var i = _things.Count - 1; i >= 0; i--)
            {
                var t = _things[i];
                var dz = t.z - _shipZ;
                if (t.kind == Kind.Crystal && t.go != null && !t.done)
                {
                    // hovering: up and down, a little side to side, turning; sparkles rising off it
                    var a = _elapsed + t.phase;
                    t.go.transform.position = new Vector3(LaneX(t.lane) + Mathf.Sin(a * 1.3f) * 0.3f, WaterY, t.z);
                    t.gem.localPosition = new Vector3(0f, 1.3f + Mathf.Sin(a * 2.6f) * 0.3f, 0f);
                    t.gem.localRotation = Quaternion.Euler(Mathf.Sin(a * 1.9f) * 12f, a * 110f, 0f);
                    t.gem.localScale = Vector3.one * (2.6f + Mathf.Sin(a * 5f) * 0.12f);
                    t.sparkClock -= dt;
                    if (t.sparkClock <= 0f && dz < 60f)
                    {
                        t.sparkClock = 0.07f;
                        EmitOne(_sparks, t.gem.position + Random.insideUnitSphere * 0.6f, new Vector3(0f, Random.Range(0.6f, 1.4f), 0f),
                            Random.Range(0.18f, 0.32f), 0.9f, Spark);
                    }
                }
                if (t.kind == Kind.Current)
                {
                    TickCurrent(t, dt);
                    if (dz < -t.length - 12f) { Destroy(t.go); _things.RemoveAt(i); }
                    continue;
                }
                if (t.kind == Kind.Tentacle) TickTentacle(t, dt);
                if (!t.done && Mathf.Abs(dz) < 1.4f)
                {
                    var onLane = Mathf.Abs(_shipX - LaneX(t.lane)) < SeaRunRules.LaneWidth * 0.5f;
                    // a tentacle hits only while it is up
                    if (onLane && (t.kind != Kind.Tentacle || t.rise > 0.45f))
                    {
                        t.done = true;
                        if (t.kind == Kind.Crystal) TakeCrystal(t);
                        else Hit(t);
                    }
                }
                if (dz < -12f)
                {
                    if (t.go != null) Destroy(t.go);
                    _things.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// The current: while the ship is in its band, every CurrentPushSec it drifts one lane the current's way; past the
        /// outer lane it scrapes the shore (a heart). The streaks slide sideways and wrap.
        /// </summary>
        private void TickCurrent(Thing t, float dt)
        {
            var w = SeaRunRules.LaneWidth * 1.7f;
            foreach (var st in t.streaks)
            {
                var p = st.localPosition;
                p.x += t.lane * 3.2f * dt;
                if (p.x > w) p.x -= 2f * w;
                if (p.x < -w) p.x += 2f * w;
                st.localPosition = p;
            }
            var inside = _shipZ >= t.z && _shipZ <= t.z + t.length;
            if (inside && !t.inside) t.pushClock = SeaRunRules.CurrentPushSec * 0.6f;
            t.inside = inside;
            if (!inside || _over) return;
            if (Random.value < dt * 20f)
                EmitOne(_splash, _ship.position + new Vector3(Random.Range(-1f, 1f), 0.1f, Random.Range(-2f, 2f)),
                    new Vector3(t.lane * 3f, Random.Range(0.5f, 1.5f), 0f), Random.Range(0.15f, 0.3f), 0.6f, new Color(1f, 1f, 1f, 0.8f));
            t.pushClock -= dt;
            if (t.pushClock > 0f) return;
            t.pushClock = SeaRunRules.CurrentPushSec;
            var next = _lane + t.lane;
            if (next < 0 || next > 2) Hit(t);
            else _lane = next;
        }

        /// <summary>A tentacle's rhythm: down, bubbles in the last TentacleWarnSec, rising, up, sinking.</summary>
        private void TickTentacle(Thing t, float dt)
        {
            float up = SeaRunRules.TentacleUpSec, down = SeaRunRules.TentacleDownSec, warn = SeaRunRules.TentacleWarnSec;
            var c = (_elapsed + t.phase) % (up + down);
            // each time it surfaces it is somewhere else (the user, 2026-12-11: a tentacle in one place is just a rock):
            // once it is fully under, it moves to another lane and a little along the path; the boiling water that
            // comes before it rises is all the warning the player gets
            if (c < down && c > 0.3f && !t.inside && t.rise < 0.02f)
            {
                t.inside = true;
                var lane = t.lane;
                while (lane == t.lane) lane = Random.Range(0, 3);
                t.lane = lane;
                var nz = t.z + Random.Range(-3f, 3f);
                if (nz - _shipZ > 8f) t.z = nz;   // never shift it onto the ship
                t.go.transform.position = new Vector3(LaneX(t.lane), WaterY, t.z);
                t.done = false;
            }
            if (c >= down) t.inside = false;
            float target;
            if (c < down)
            {
                target = 0f;
                if (c > down - warn && Random.value < dt * 30f)
                    EmitOne(_splash, t.go.transform.position + new Vector3(Random.Range(-0.6f, 0.6f), 0.05f, Random.Range(-0.6f, 0.6f)),
                        new Vector3(0f, Random.Range(1.5f, 3f), 0f), Random.Range(0.15f, 0.3f), 0.5f, new Color(0.9f, 0.97f, 1f, 0.9f));
            }
            else target = 1f;
            var was = t.rise;
            t.rise = Mathf.MoveTowards(t.rise, target, dt * 4f);
            if (was < 0.05f && t.rise >= 0.05f) Splash(t.go.transform.position, 16, 0.8f);
            var a = _elapsed + t.phase;
            t.arm.localScale = new Vector3(1f, Mathf.Max(0.01f, t.rise), 1f);
            t.arm.localPosition = new Vector3(0f, -0.4f + t.rise * 0.2f, 0f);
            t.arm.localRotation = Quaternion.Euler(Mathf.Sin(a * 2.3f) * 8f * t.rise, t.length, Mathf.Sin(a * 1.7f) * 10f * t.rise);
            // rings spread out and fade while the arm is up, small quick ones while the water boils before it rises
            var boiling = c < down && c > down - warn;
            var strength = Mathf.Max(t.rise, boiling ? 0.5f : 0f);
            for (var k = 0; k < t.ripples.Length; k++)
            {
                var r = t.ripples[k];
                var life = boiling && t.rise < 0.05f ? 0.6f : 1.5f;
                var f = ((a + k * life / t.ripples.Length) % life) / life;
                r.enabled = strength > 0.02f;
                if (!r.enabled) continue;
                var size = boiling && t.rise < 0.05f ? Mathf.Lerp(0.3f, 1.1f, f) : Mathf.Lerp(0.6f, 2.6f, f);
                r.transform.localScale = new Vector3(size, 1f, size);
                _rippleBlock.SetColor("_BaseColor", new Color(1f, 1f, 1f, (1f - f) * 0.85f * strength));
                r.SetPropertyBlock(_rippleBlock);
            }
        }

        private void TakeCrystal(Thing t)
        {
            _picked++;
            var f = DailyGameMenu.CrystalFactor;  // «Игра дня» x2 (the user, 2026-12-12); the record counts pickups
            _crystals += f;
            Wallet.UpgradeCrystals += f;
            var at = t.gem != null ? t.gem.position : t.go.transform.position;
            for (var k = 0; k < 28; k++)
                EmitOne(_sparks, at, Random.onUnitSphere * Random.Range(2f, 5f) + Vector3.up * 1.5f, Random.Range(0.2f, 0.4f), 0.7f, Spark);
            if (t.go != null) t.go.SetActive(false);
            _chipPunch = 1f;
            DrawHud();
        }

        /// <summary>A hit: the reef's rocks burst into pieces, the water splashes, the camera shakes, the ship jolts.</summary>
        private void Hit(Thing t)
        {
            if (_elapsed < _safeUntil) return;
            var at = _ship.position;
            if (t.kind == Kind.Reef && t.go != null)
            {
                foreach (Transform c in t.go.transform)
                {
                    if (c.name != "Rock" || !c.gameObject.activeSelf) continue;
                    Shatter(c);
                    c.gameObject.SetActive(false);
                }
                Dust(t.go.transform.position + Vector3.up * 0.5f, 26);
            }
            if (t.kind == Kind.Tentacle) t.rise = Mathf.Min(t.rise, 0.5f);   // it recoils
            if (t.kind == Kind.Current)
            {
                // scraped along the shore
                Dust(at + Vector3.up * 0.6f, 18);
            }
            Splash(at, 40, 1.4f);
            _shakeLeft = 0.35f;
            _jolt = 14f;
            _safeUntil = _elapsed + SeaRunRules.HitSafeSec;
            _hearts--;
            _heartPunch = 1f;
            DrawHud();
            if (_hearts <= 0) End();
        }

        /// <summary>A rock breaks into a few smaller copies flying up and out, spinning, then falling into the sea.</summary>
        private void Shatter(Transform rock)
        {
            for (var k = 0; k < 4; k++)
            {
                var piece = Instantiate(rock.gameObject, rock.position + Random.insideUnitSphere * 0.3f, Random.rotation, transform);
                piece.transform.localScale = rock.lossyScale * Random.Range(0.3f, 0.5f);
                var out_ = (rock.position - _ship.position);
                out_.y = 0f;
                var dir = (out_.sqrMagnitude > 0.01f ? out_.normalized : Random.onUnitSphere) + Random.insideUnitSphere * 0.8f;
                dir.y = 0f;
                _debris.Add(new Debris
                {
                    t = piece.transform,
                    v = dir.normalized * Random.Range(2.5f, 5f) + Vector3.up * Random.Range(4.5f, 7.5f) + Vector3.forward * SeaRunRules.Speed * 0.4f,
                    w = Random.insideUnitSphere * 540f,
                });
            }
        }

        private void TickDebris(float dt)
        {
            for (var i = _debris.Count - 1; i >= 0; i--)
            {
                var d = _debris[i];
                d.v += Vector3.down * 16f * dt;
                d.t.position += d.v * dt;
                d.t.Rotate(d.w * dt, Space.World);
                if (!d.splashed && d.t.position.y < WaterY && d.v.y < 0f)
                {
                    d.splashed = true;
                    Splash(new Vector3(d.t.position.x, WaterY, d.t.position.z), 8, 0.6f);
                    d.v *= 0.2f;
                }
                if (d.t.position.y < WaterY - 1.5f)
                {
                    Destroy(d.t.gameObject);
                    _debris.RemoveAt(i);
                    continue;
                }
                _debris[i] = d;
            }
        }

        private void Sink(float dt)
        {
            _sinkTime += dt;
            _ship.position += Vector3.down * 0.35f * dt;
            _ship.rotation = Quaternion.Euler(Mathf.Min(18f, _sinkTime * 9f), 0f, Mathf.Min(25f, _sinkTime * 14f));
            foreach (var r in _shipRenderers) r.enabled = true;
        }

        private void End()
        {
            _over = true;
            SeaRunStats.EndRun(_picked);
            StartCoroutine(EndLater());
        }

        private IEnumerator EndLater()
        {
            yield return new WaitForSecondsRealtime(1.4f);
            if (_menu != null) CloseMenu();
            // only the crystal row: «Кристаллов: N» and the previous record said nothing the «+N» does not (the user)
            _window = MiniGameEndCard.Show(_safe, L("#searun_wrecked"), SeaRunStats.LastWasRecord,
                null, null, _crystals, "searun_double", Double, BackToMenu);
            HideHud(_window.transform);
        }

        /// <summary>The end card's ad: the run's crystals once more.</summary>
        private void Double() => Wallet.UpgradeCrystals += _crystals;

        private void BackToMenu()
        {
            Time.timeScale = 1f;
            LoadingScreen.Load(menuScene, false, TdRules.LoadingSeconds);
        }

        private void QuitToMenu()
        {
            if (!_over)
            {
                _over = true;
                SeaRunStats.EndRun(_picked);
            }
            BackToMenu();
        }

        private static string L(string key) => Localization.Get(key);

        // ------------------------------------------------------------------ effects

        private static readonly Color Spark = new Color(0.8f, 0.55f, 1f);

        private void BuildFx()
        {
            _sparks = Fx("Sparks", sparkMaterial, 0f);
            _splash = Fx("Splash", splashMaterial, 9f);
            _dust = Fx("Dust", dustMaterial, -0.4f);
            _wake = Fx("Wake", splashMaterial, 0f);
        }

        private ParticleSystem Fx(string name, Material material, float gravity)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(transform, false);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity / 9.81f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        private static void EmitOne(ParticleSystem ps, Vector3 at, Vector3 velocity, float size, float life, Color colour)
        {
            if (ps == null) return;
            var e = new ParticleSystem.EmitParams
            {
                position = at, velocity = velocity, startSize = size, startLifetime = life, startColor = colour,
                applyShapeToPosition = false,
            };
            ps.Emit(e, 1);
        }

        /// <summary>
        /// The ship cutting the water (the user, 2026-12-11): foam left at the bow spreading out sideways (the ship sails on,
        /// so it opens into a V behind it), a foam trail off the stern, and a little spray thrown up at the bow.
        /// </summary>
        private void Wake(float dt)
        {
            _wakeClock -= dt;
            if (_wakeClock > 0f) return;
            _wakeClock = 0.025f;
            var p = _ship.position;
            var y = WaterY + 0.04f;
            var foam = new Color(1f, 1f, 1f, 0.75f);
            for (var side = -1; side <= 1; side += 2)
                EmitOne(_wake, new Vector3(p.x + side * 0.45f, y, p.z + 2.2f), new Vector3(side * Random.Range(1.6f, 2.4f), 0f, Random.Range(-0.6f, 0f)),
                    Random.Range(0.35f, 0.6f), Random.Range(1.3f, 1.8f), foam);
            EmitOne(_wake, new Vector3(p.x + Random.Range(-0.35f, 0.35f), y, p.z - 2.3f), new Vector3(Random.Range(-0.3f, 0.3f), 0f, -0.4f),
                Random.Range(0.45f, 0.75f), Random.Range(1f, 1.4f), foam);
            if (Random.value < 0.35f)
                EmitOne(_splash, new Vector3(p.x + Random.Range(-0.4f, 0.4f), y, p.z + 2.5f),
                    new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(1.5f, 2.6f), Random.Range(0.5f, 1.5f)), Random.Range(0.15f, 0.28f), 0.45f, foam);
        }

        private void Splash(Vector3 at, int count, float power)
        {
            at.y = WaterY + 0.05f;
            for (var k = 0; k < count; k++)
            {
                var side = Random.insideUnitCircle * Random.Range(1f, 3f) * power;
                EmitOne(_splash, at + new Vector3(side.x, 0f, side.y) * 0.2f, new Vector3(side.x, Random.Range(3f, 6.5f) * power, side.y),
                    Random.Range(0.25f, 0.5f) * power, Random.Range(0.5f, 0.9f), new Color(0.95f, 0.98f, 1f, 0.95f));
            }
        }

        private void Dust(Vector3 at, int count)
        {
            for (var k = 0; k < count; k++)
                EmitOne(_dust, at + Random.insideUnitSphere * 0.6f, Random.insideUnitSphere * 2f + Vector3.up * 1.2f,
                    Random.Range(0.6f, 1.2f), Random.Range(0.8f, 1.4f), new Color(0.6f, 0.55f, 0.5f, 0.7f));
        }

        // ------------------------------------------------------------------ HUD: the menu top left, the run's crystals top
        // centre, three hearts top right (as the other mini-games, the user 2026-12-11)

        private void BuildHud()
        {
            var art = TdArt.Instance;
            _safe = TdUi.Canvas(transform, "SeaRunHud", 5);
            const float k = 2f / 3f;
            const float round = 108f * k, margin = 28f * k, rowY = -73.6f * k;
            var tl = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var tr = new Vector2(1f, 1f);
            var mid = new Vector2(0.5f, 0.5f);

            _menuButton = (RectTransform)Round(_safe, "MenuButton", art != null ? art.menuGlyph : null, tl, new Vector2(margin + round / 2f, rowY), round, ToggleMenu).transform;

            var chip = MissionSkin.Image(_safe, "Chip", "chip", top, mid, new Vector2(0f, rowY), new Vector2(150f, 50f));
            chip.raycastTarget = false;
            _chip = chip.rectTransform;
            var gem = TdUi.Pic(chip.transform, art != null ? art.crystal : null, new Vector2(-24f, 0f), new Vector2(38f, 38f));
            _crystalsText = TdUi.Label(chip.transform, "0", 26, HudSkins.Ink(HudInk.OnChip), new Vector2(14f, 0f), new Vector2(80f, 38f), TextAnchor.MiddleLeft, true);
            chip.gameObject.AddComponent<TdChipCentre>().Bind(gem.rectTransform, _crystalsText);

            var hearts = TdUi.Box(_safe, "Hearts", tr, new Vector2(-margin - 85f, rowY), new Vector2(170f, 56f));
            _hearts0 = new Image[SeaRunRules.Hearts];
            for (var i = 0; i < _hearts0.Length; i++)
            {
                var h = TdUi.Pic(hearts, art != null ? art.heart : null, new Vector2((i - (_hearts0.Length - 1) / 2f) * 54f, 0f), new Vector2(48f, 48f));
                h.raycastTarget = false;
                _hearts0[i] = h;
            }
            DrawHud();
        }

        private void LateUpdate()
        {
            // little pops on the chip (a crystal taken) and on the heart just lost
            if (_chipPunch > 0f)
            {
                _chipPunch = Mathf.MoveTowards(_chipPunch, 0f, Time.unscaledDeltaTime * 4f);
                if (_chip != null) _chip.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(_chipPunch * Mathf.PI));
            }
            if (_heartPunch > 0f && _hearts0 != null && _hearts >= 0 && _hearts < _hearts0.Length)
            {
                _heartPunch = Mathf.MoveTowards(_heartPunch, 0f, Time.unscaledDeltaTime * 3f);
                _hearts0[_hearts].rectTransform.localScale = Vector3.one * (1f + 0.5f * Mathf.Sin(_heartPunch * Mathf.PI));
            }
        }

        private void DrawHud()
        {
            if (_crystalsText != null) _crystalsText.text = _crystals.ToString();
            if (_hearts0 == null) return;
            for (var i = 0; i < _hearts0.Length; i++)
                _hearts0[i].color = i < _hearts ? new Color(0.9f, 0.2f, 0.22f) : new Color(0.25f, 0.2f, 0.2f, 0.45f);
        }

        private static Button Round(Transform parent, string name, Sprite glyph, Vector2 anchor, Vector2 at, float size, System.Action onClick, string role = "round_main", HudInk ink = HudInk.OnMain)
        {
            var img = MissionSkin.Image(parent, name, role, anchor, new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            img.type = Image.Type.Simple;
            img.raycastTarget = true;
            var icon = TdUi.Pic(img.transform, glyph, new Vector2(0f, 2f), new Vector2(size * 0.56f, size * 0.56f));
            icon.color = HudSkins.Ink(ink);
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            return b;
        }

        private void HideHud(Transform keep)
        {
            ShowHud();
            foreach (Transform c in _safe)
            {
                if (c == keep || !c.gameObject.activeSelf) continue;
                c.gameObject.SetActive(false);
                _hidden.Add(c.gameObject);
            }
        }

        private void ShowHud()
        {
            foreach (var g in _hidden) if (g != null) g.SetActive(true);
            _hidden.Clear();
        }

        private void ToggleMenu()
        {
            if (_menu != null) { CloseMenu(); return; }
            if (_over || _window != null) return;
            _paused = true;
            Time.timeScale = 0f;
            var art = TdArt.Instance;
            const float k = 2f / 3f;
            const float round = 108f * k, margin = 28f * k, rowY = -73.6f * k, entry = 96f * k;
            var layer = TdUi.Fill(_safe, "GameMenu");
            _menu = layer.gameObject;
            HideHud(layer);
            var dim = TdUi.Fill(layer, "Backdrop");
            dim.offsetMin = new Vector2(-400f, -400f);
            dim.offsetMax = new Vector2(400f, 400f);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(CloseMenu);
            var tl = new Vector2(0f, 1f);
            Round(layer, "MenuClose", art != null ? art.menuGlyph : null, tl, new Vector2(margin + round / 2f, rowY), round, CloseMenu);
            var x = margin + round / 2f;
            var y = rowY - round / 2f - 12f - entry / 2f;
            Round(layer, "SettingsEntry", art != null ? art.settingsGlyph : null, tl, new Vector2(x, y), entry, () =>
            {
                if (settingsPanel != null) settingsPanel.OpenPanel();
            }, "round_alt", HudInk.OnAlt);
            Round(layer, "MainMenuEntry", art != null ? art.homeGlyph : null, tl, new Vector2(x, y - entry - 11f), entry, () =>
            {
                CloseMenu();
                QuitToMenu();
            }, "round_alt", HudInk.OnAlt);
            var help = Round(layer, "HelpEntry", null, tl, new Vector2(x, y - 2f * (entry + 11f)), entry, () =>
            {
                CloseMenu();
                if (!_tutorialWaiting) ReplayTutorial();
            }, "round_alt", HudInk.OnAlt);
            MiniTutorial.MarkHelp(help, entry, HudSkins.Ink(HudInk.OnAlt));
        }

        private void CloseMenu()
        {
            if (_menu != null) Destroy(_menu);
            _menu = null;
            ShowHud();
            if (!_over)
            {
                _paused = false;
                Time.timeScale = 1f;
            }
        }

        // ------------------------------------------------------------------ meshes

        private static Mesh CrystalMesh()
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            const int seg = 6;
            const float r = 0.32f, h = 0.6f;
            for (var i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r);
                var p1 = new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
                foreach (var tip in new[] { Vector3.up * h, Vector3.down * h })
                {
                    var s = v.Count;
                    v.Add(p0); v.Add(tip.y > 0 ? tip : p1); v.Add(tip.y > 0 ? p1 : tip);
                    tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                }
            }
            var mesh = new Mesh { name = "SeaRunCrystal" };
            mesh.SetVertices(v);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>A white current streak: a flat chevron pointing +x (scaled by -1 for a current to the left).</summary>
        private static Mesh StreakMesh()
        {
            var v = new List<Vector3>
            {
                new Vector3(-0.7f, 0f, 0.35f), new Vector3(-0.45f, 0f, 0.35f), new Vector3(0.25f, 0f, 0f),
                new Vector3(0f, 0f, 0f), new Vector3(-0.7f, 0f, -0.35f), new Vector3(-0.45f, 0f, -0.35f),
            };
            var tris = new List<int> { 0, 1, 2, 0, 2, 3, 3, 2, 5, 3, 5, 4 };
            var mesh = new Mesh { name = "SeaRunStreak" };
            mesh.SetVertices(v);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>
        /// The kraken's arm (procedural, low poly): a tapering tube 3.4 high rising from the water and curling over at the
        /// top, faceted (unshared vertices); pale suckers in a row on its inner side (submesh 1).
        /// </summary>
        private static Mesh TentacleMesh()
        {
            const int rings = 12, sides = 7;
            const float height = 3.4f, r0 = 0.55f, r1 = 0.07f;
            var centres = new Vector3[rings + 1];
            var radii = new float[rings + 1];
            for (var i = 0; i <= rings; i++)
            {
                var u = i / (float)rings;
                // up, leaning forward (+z) more and more, the tip curling back over
                var bend = u * u * 1.6f;
                centres[i] = new Vector3(0f, Mathf.Sin(Mathf.Min(1f, u * 1.15f) * Mathf.PI * 0.5f) * height, bend - Mathf.Max(0f, u - 0.75f) * 2.4f);
                radii[i] = Mathf.Lerp(r0, r1, u);
            }
            var v = new List<Vector3>();
            var skin = new List<int>();
            var suck = new List<int>();
            Vector3 Ring(int i, int k)
            {
                var a = k * Mathf.PI * 2f / sides;
                return centres[i] + new Vector3(Mathf.Cos(a) * radii[i], 0f, Mathf.Sin(a) * radii[i]);
            }
            for (var i = 0; i < rings; i++)
            for (var k = 0; k < sides; k++)
            {
                var s0 = v.Count;
                v.Add(Ring(i, k)); v.Add(Ring(i, (k + 1) % sides)); v.Add(Ring(i + 1, (k + 1) % sides)); v.Add(Ring(i + 1, k));
                skin.AddRange(new[] { s0, s0 + 2, s0 + 1, s0, s0 + 3, s0 + 2 });
            }
            // suckers: small flat discs on the +z face (the inside of the forward curl), every ring up to near the tip
            for (var i = 1; i < rings - 1; i++)
            {
                var c = centres[i] + new Vector3(0f, 0f, radii[i] * 0.98f);
                var rr = radii[i] * 0.45f;
                var s0 = v.Count;
                v.Add(c + new Vector3(0f, 0f, 0.01f));
                for (var k = 0; k < 6; k++)
                {
                    var a = k * Mathf.PI * 2f / 6;
                    v.Add(c + new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, 0.01f));
                }
                for (var k = 0; k < 6; k++) suck.AddRange(new[] { s0, s0 + 1 + k, s0 + 1 + (k + 1) % 6 });
            }
            // unshare for the faceted look
            var fv = new List<Vector3>();
            var fs = new List<int>();
            var fk = new List<int>();
            foreach (var idx in skin) { fs.Add(fv.Count); fv.Add(v[idx]); }
            foreach (var idx in suck) { fk.Add(fv.Count); fv.Add(v[idx]); }
            var mesh = new Mesh { name = "SeaRunTentacle", subMeshCount = 2 };
            mesh.SetVertices(fv);
            mesh.SetTriangles(fs, 0);
            mesh.SetTriangles(fk, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A thin water ring of radius 1 (scaled as it spreads); UVs on the soft dot's bright centre, alpha by block.</summary>
        private static Mesh RippleMesh(int seg)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            for (var i = 0; i <= seg; i++)
            {
                var a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * 0.9f);
                v.Add(d);
                uv.Add(new Vector2(0.5f, 0.5f));
                uv.Add(new Vector2(0.5f, 0.5f));
                if (i == seg) continue;
                var s0 = i * 2;
                tris.AddRange(new[] { s0, s0 + 3, s0 + 1, s0, s0 + 2, s0 + 3 });
            }
            var mesh = new Mesh { name = "SeaRunRipple" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>A soft glow on the water: a disc mapped onto the soft-dot texture (bright centre, clear edge).</summary>
        private static Mesh GlowMesh(float radius, int seg)
        {
            var v = new List<Vector3> { Vector3.zero };
            var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (var i = 0; i < seg; i++)
            {
                var a = i * Mathf.PI * 2f / seg;
                v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
                uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                tris.AddRange(new[] { 0, 1 + (i + 1) % seg, 1 + i });
            }
            var mesh = new Mesh { name = "SeaRunGlow" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>A flat disc in one palette colour (the reef's shallow turquoise patch).</summary>
        private static Mesh DiscMesh(float radius, int seg, Vector2 uv)
        {
            var v = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            for (var i = 0; i < seg; i++)
            {
                var a = i * Mathf.PI * 2f / seg;
                v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * (0.85f + 0.15f * Mathf.PerlinNoise(i * 0.7f, 0.3f)));
                tris.AddRange(new[] { 0, 1 + (i + 1) % seg, 1 + i });
            }
            var mesh = new Mesh { name = "SeaRunShallow" };
            mesh.SetVertices(v);
            var uvs = new Vector2[v.Count];
            for (var i = 0; i < uvs.Length; i++) uvs[i] = uv;
            mesh.uv = uvs;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }

    /// <summary>The sea run's record (crystals in one run) and its lifetime crystals.</summary>
    public static class SeaRunStats
    {
        private const string RecordKey = "minigame.searun.record";
        private const string TotalKey = "minigame.searun.crystals";

        public static int Record => PlayerPrefs.GetInt(RecordKey, 0);
        public static int PreviousRecord { get; private set; }
        public static bool LastWasRecord { get; private set; }

        public static void EndRun(int crystals)
        {
            PreviousRecord = Record;
            LastWasRecord = crystals > Record;
            if (LastWasRecord) Prefs.SetInt(RecordKey, crystals);
            Prefs.SetInt(TotalKey, PlayerPrefs.GetInt(TotalKey, 0) + crystals);
            PlayerPrefs.Save();
        }
    }
}
