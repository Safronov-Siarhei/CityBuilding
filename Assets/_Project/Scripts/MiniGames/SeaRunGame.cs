using System.Collections.Generic;
using CityBuilder.Core;
using CityBuilder.Maps.Archipelago;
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
        public static float CannonChance => Mathf.Clamp01(M("searun_cannon_chance"));
        public static float SerpentChance => Mathf.Clamp01(M("searun_serpent_chance"));
        public static float CannonWarnSec => Mathf.Max(0.3f, M("searun_cannon_warn_sec"));
        public static float HitSafeSec => Mathf.Max(0f, M("searun_hit_safe_sec"));
        public static float CamDistance => Mathf.Max(5f, M("searun_camera_distance"));
        public static float CamAhead => M("searun_camera_ahead");
        public static float IslandOverlap => M("searun_island_overlap");
    }

    /// <summary>
    /// Mini-game 3 «Морской забег» (the user, 2026-12-11; card daily-minigames.md). Our war ship sails up a channel
    /// between two sandbox islands seen from the sandbox's camera (pitch 50, FOV 60); three lanes, a swipe moves it one
    /// lane. Reefs, shore cannonballs (a red circle first) and the sea serpent across two lanes take a heart each (3, no
    /// mending); crystals turn up on a lane now and then, sailing through one = +1 crystal on the account at once. The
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
        [SerializeField] private GameObject shipModel, serpentModel, rockModel, firModel, leafyModel;
        [SerializeField] private Material crystalMaterial, dangerMaterial, ballMaterial;
        [SerializeField] private string menuScene = "MainMenu";

        private enum Kind { Reef, Cannon, Serpent, Crystal }

        private class Thing
        {
            public Kind kind;
            public int lane;          // the serpent covers lane and lane + 1
            public float z;
            public GameObject go;
            public Transform ball;
            public float bornAt;
            public bool done;
        }

        private readonly List<Transform> _segments = new List<Transform>();
        private readonly List<Thing> _things = new List<Thing>();
        private float _segmentLength;
        private Transform _ship, _cam, _sea;
        private int _lane = 1;
        private float _shipX, _shipZ, _nextSpawnZ, _elapsed, _safeUntil;
        private int _hearts, _crystals;
        private bool _over;
        private Vector2? _press;
        private Text _heartsText, _crystalsText;
        private Mesh _crystalMesh, _ringMesh, _shallowMesh;

        public bool Over => _over;

        private void Start()
        {
            Time.timeScale = 1f;
            _hearts = SeaRunRules.Hearts;
            _crystalMesh = CrystalMesh();
            _ringMesh = RingMesh(1.1f, 0.16f, 32);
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
            _shipX = LaneX(_lane);
            _ship.position = new Vector3(_shipX, WaterY, 0f);
            _cam = Camera.main != null ? Camera.main.transform : null;
            _nextSpawnZ = 30f;
            BuildHud();
            PlaceCamera();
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
                go.transform.localPosition = at + (prefab == island.Water ? new Vector3(0f, side * 0.004f + startZ * 0.00002f, 0f) : Vector3.zero);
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
            if (_over) return;
            var dt = Time.deltaTime;
            _elapsed += dt;
            ReadInput();
            _shipZ += SeaRunRules.Speed * dt;
            _shipX = Mathf.MoveTowards(_shipX, LaneX(_lane), SeaRunRules.LaneWidth / SeaRunRules.LaneSwapSec * dt);
            var tilt = (LaneX(_lane) - _shipX) * 6f;
            _ship.position = new Vector3(_shipX, WaterY + Mathf.Sin(_elapsed * 2.2f) * 0.04f, _shipZ);
            _ship.rotation = Quaternion.Euler(Mathf.Sin(_elapsed * 1.7f) * 1.5f, 0f, -tilt);
            foreach (var seg in _segments)
                if (seg.position.z + _segmentLength < _shipZ - 30f) seg.position += new Vector3(0f, 0f, _segmentLength * _segments.Count);
            _sea.position = new Vector3(0f, _sea.position.y, _shipZ);
            Spawn();
            TickThings();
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
            var pitch = 50f;
            var look = new Vector3(0f, WaterY, _shipZ + SeaRunRules.CamAhead);
            _cam.rotation = Quaternion.Euler(pitch, 0f, 0f);
            _cam.position = look - _cam.forward * SeaRunRules.CamDistance;
        }

        private void Spawn()
        {
            var ahead = _shipZ + 70f;
            while (_nextSpawnZ < ahead)
            {
                var z = _nextSpawnZ;
                var r = Random.value;
                if (r < SeaRunRules.CrystalChance) Add(Kind.Crystal, Random.Range(0, 3), z);
                else if (r < SeaRunRules.CrystalChance + SeaRunRules.SerpentChance && _elapsed > 15f) Add(Kind.Serpent, Random.Range(0, 2), z);
                else if (r < SeaRunRules.CrystalChance + SeaRunRules.SerpentChance + SeaRunRules.CannonChance) Add(Kind.Cannon, Random.Range(0, 3), z);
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
            var t = new Thing { kind = kind, lane = lane, z = z, bornAt = _elapsed };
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
                        rock.transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), -0.1f, Random.Range(-0.6f, 0.6f));
                        rock.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                        rock.transform.localScale = Vector3.one * Random.Range(0.6f, 1.1f);
                    }
                    break;
                case Kind.Cannon:
                    // the red circle now, the ball lands when the ship gets near (it was fired from the shore)
                    t.go = new GameObject("Cannon");
                    t.go.transform.position = at;
                    Piece("Ring", _ringMesh, dangerMaterial, t.go.transform, new Vector3(0f, 0.03f, 0f), Vector3.one);
                    Piece("Inner", _ringMesh, dangerMaterial, t.go.transform, new Vector3(0f, 0.03f, 0f), Vector3.one * 0.45f);
                    var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(ball.GetComponent<Collider>());
                    ball.GetComponent<Renderer>().sharedMaterial = ballMaterial;
                    ball.transform.SetParent(t.go.transform, false);
                    ball.transform.localScale = Vector3.one * 0.7f;
                    ball.SetActive(false);
                    t.ball = ball.transform;
                    break;
                case Kind.Serpent:
                    t.go = Instantiate(serpentModel);
                    t.go.transform.position = new Vector3((LaneX(lane) + LaneX(lane + 1)) / 2f, WaterY - 0.2f, z);
                    t.go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    break;
                case Kind.Crystal:
                    t.go = new GameObject("Crystal");
                    t.go.transform.position = at + Vector3.up * 0.8f;
                    Piece("Gem", _crystalMesh, crystalMaterial, t.go.transform, Vector3.zero, Vector3.one);
                    break;
            }
            t.go.transform.SetParent(transform, true);
            _things.Add(t);
        }

        private static void Piece(string name, Mesh mesh, Material material, Transform parent, Vector3 at, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void TickThings()
        {
            for (var i = _things.Count - 1; i >= 0; i--)
            {
                var t = _things[i];
                var dz = t.z - _shipZ;
                if (t.kind == Kind.Crystal && t.go != null)
                {
                    t.go.transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
                    t.go.transform.position = new Vector3(LaneX(t.lane), WaterY + 0.8f + Mathf.Sin(_elapsed * 3f + t.z) * 0.15f, t.z);
                }
                if (t.kind == Kind.Cannon && t.ball != null)
                {
                    // the ball falls from high up during the warning time before the ship would reach the circle
                    var reachIn = dz / SeaRunRules.Speed;
                    var k = 1f - reachIn / SeaRunRules.CannonWarnSec;
                    t.ball.gameObject.SetActive(k > 0f && !t.done);
                    if (k > 0f) t.ball.localPosition = new Vector3(0f, Mathf.Lerp(14f, 0.1f, Mathf.Clamp01(k)), 0f);
                }
                if (t.kind == Kind.Serpent && t.go != null)
                    t.go.transform.position = new Vector3(t.go.transform.position.x, WaterY - 0.25f + Mathf.Sin(_elapsed * 2f) * 0.2f, t.z);
                if (!t.done && Mathf.Abs(dz) < 1.4f)
                {
                    var onLane = Mathf.Abs(_shipX - LaneX(t.lane)) < SeaRunRules.LaneWidth * 0.5f
                                 || (t.kind == Kind.Serpent && Mathf.Abs(_shipX - LaneX(t.lane + 1)) < SeaRunRules.LaneWidth * 0.5f);
                    if (onLane)
                    {
                        t.done = true;
                        if (t.kind == Kind.Crystal) TakeCrystal(t);
                        else Hit();
                    }
                }
                if (dz < -12f)
                {
                    if (t.go != null) Destroy(t.go);
                    _things.RemoveAt(i);
                }
            }
        }

        private void TakeCrystal(Thing t)
        {
            _crystals++;
            Wallet.UpgradeCrystals += 1;
            if (t.go != null) t.go.SetActive(false);
            DrawHud();
        }

        private void Hit()
        {
            if (_elapsed < _safeUntil) return;
            _safeUntil = _elapsed + SeaRunRules.HitSafeSec;
            _hearts--;
            DrawHud();
            if (_hearts <= 0) End();
        }

        private void End()
        {
            _over = true;
            SeaRunStats.EndRun(_crystals);
            Time.timeScale = 0f;
        }

        // ------------------------------------------------------------------ HUD (the full one comes with the approved look)

        private void BuildHud()
        {
            var safe = TdUi.Canvas(transform, "SeaRunHud", 10);
            var tr = new Vector2(1f, 1f);
            _heartsText = TdUi.Label(safe, "", 34, new Color(0.95f, 0.25f, 0.25f), new Vector2(-110f, -40f), new Vector2(200f, 50f), TextAnchor.MiddleRight, true, TdUi.Ink, tr);
            _crystalsText = TdUi.Label(safe, "", 28, TdUi.Cream, new Vector2(-110f, -90f), new Vector2(200f, 40f), TextAnchor.MiddleRight, true, TdUi.Ink, tr);
            DrawHud();
        }

        private void DrawHud()
        {
            if (_heartsText != null) _heartsText.text = new string('♥', Mathf.Max(0, _hearts));
            if (_crystalsText != null) _crystalsText.text = "+" + _crystals;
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

        private static Mesh RingMesh(float radius, float width, int seg)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            for (var i = 0; i <= seg; i++)
            {
                var a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * (radius - width));
                v.Add(d * radius);
                if (i == seg) continue;
                var s = i * 2;
                tris.AddRange(new[] { s, s + 1, s + 3, s, s + 3, s + 2 });
            }
            var mesh = new Mesh { name = "SeaRunRing" };
            mesh.SetVertices(v);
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
