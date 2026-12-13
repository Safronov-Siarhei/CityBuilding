using CityBuilder.Buildings;
using CityBuilder.Core;
using CityBuilder.Resources;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.Combat
{
    /// <summary>
    /// The feel of a blow in the sandbox (the user, 2026-12-13: «солдаты и герои дерутся очень скучно»,
    /// picked from a list: a jolt and a flash, damage numbers, critical blows, a fall with dust, a hero's
    /// swing). The one struck is jolted back (FigureAnimator / OrcBodyAnimator .Flinch) with a white
    /// flash and sparks off armour or dust otherwise; a number of the damage rises over him; a share of
    /// blows (`combat_crit_chance`) strike `combat_crit_multiplier` times harder with a big flash, a big
    /// gold number and their own sound. The heroes' third blow is in SoldierUnitFeel.
    ///
    /// Mobile first: the motes are pooled quads on DustPuff's unlit material (no particle shader in the
    /// build), the numbers pooled Texts on one overlay canvas, at most `combat_numbers_max` at a time;
    /// nothing is allocated per blow. Only the sandbox (Invasion included): the campaign keeps its fights.
    /// </summary>
    public static class HitFx
    {
        public static bool On => Application.isPlaying && StoreLedger.Sandbox;

        private static BalanceConfig B => BalanceConfig.Instance;

        private static bool _pending;
        private static int _pendingFrame = -1;

        /// <summary>A critical blow? Rolled by whoever strikes, before the blow is dealt.</summary>
        public static bool RollCrit()
        {
            var b = B;
            return On && b != null && b.CombatCritChance > 0f && Random.value < b.CombatCritChance;
        }

        /// <summary>A blow made critical.</summary>
        public static int Crit(int blow) => Mathf.Max(blow + 1, Mathf.RoundToInt(blow * (B != null ? B.CombatCritMultiplier : 2f)));

        /// <summary>Says the TakeDamage about to be called this frame is (or is not) a critical one.</summary>
        public static void Mark(bool crit)
        {
            _pending = crit;
            _pendingFrame = Time.frameCount;
        }

        /// <summary>A unit has just lost `amount` health: the jolt, the flash, the sparks or dust and the number.</summary>
        public static void Struck(Transform unit, int amount, bool playerSide, bool armoured)
        {
            var crit = _pending && _pendingFrame == Time.frameCount;
            _pending = false;
            if (!On || unit == null || amount <= 0) return;

            var jolt = crit ? CritJolt : Jolt;
            var figure = unit.GetComponent<FigureAnimator>();
            if (figure != null) figure.Flinch(jolt);
            else
            {
                var body = unit.GetComponent<OrcBodyAnimator>();
                if (body != null) body.Flinch(jolt);
            }

            // nothing to show for one off screen or in the fog
            var shape = unit.GetComponentInChildren<Renderer>();
            if (shape == null || !shape.enabled || !shape.isVisible) return;
            var fx = Runner;
            if (fx == null) return;
            var bounds = shape.bounds;
            var scale = Mathf.Clamp(bounds.max.y - unit.position.y, 0.2f, 3f);
            var centre = bounds.center;
            fx.Burst(centre, scale, armoured, crit);
            fx.Number(new Vector3(centre.x, bounds.max.y + 0.15f * scale, centre.z), amount, crit, playerSide, scale);
            if (crit) CombatSound.Skill(centre);
        }

        /// <summary>A puff of dust where one has fallen (OrcCorpse).</summary>
        public static void FallDust(Transform unit)
        {
            if (!On || unit == null) return;
            var shape = unit.GetComponentInChildren<Renderer>();
            if (shape == null || !shape.isVisible) return;
            var fx = Runner;
            if (fx == null) return;
            fx.Dust(unit.position, Mathf.Clamp(shape.bounds.max.y - unit.position.y, 0.2f, 3f));
        }

        /// <summary>A hero's swing: a trail of light along the arc ahead of him.</summary>
        public static void Trail(Transform hero, float radius, float arcDegrees)
        {
            if (!On || hero == null) return;
            var fx = Runner;
            if (fx != null) fx.Trail(hero, radius, arcDegrees);
        }

        // how far a blow knocks the figure back, in metres (a sword's lunge is 0.1)
        private const float Jolt = 0.09f;
        private const float CritJolt = 0.18f;

        private static HitFxRunner _runner;

        private static HitFxRunner Runner
        {
            get
            {
                if (_runner == null) _runner = new GameObject("HitFx").AddComponent<HitFxRunner>();
                return _runner;
            }
        }
    }

    /// <summary>HitFx's pooled motes and numbers; one per scene, made on the first blow.</summary>
    internal class HitFxRunner : MonoBehaviour
    {
        private const int MoteCount = 72;
        private const float NumberSeconds = 0.85f;

        private struct Mote
        {
            public Transform T;
            public Renderer R;
            public Vector3 Pos, Vel;
            public float Age, Life, Size, Gravity;
            public Color Colour;
            public bool Grow, Live;
        }

        private struct NumberSlot
        {
            public Text Label;
            public RectTransform Rect;
            public Vector3 World;
            public float Age, Rise, Drift, Size;
            public bool Live;
        }

        private static readonly Color Spark = new Color(1f, 0.88f, 0.5f, 1f);
        private static readonly Color Flash = new Color(1f, 1f, 1f, 0.85f);
        private static readonly Color DustColour = new Color(0.84f, 0.76f, 0.6f, 0.8f);
        private static readonly Color BladeColour = new Color(1f, 0.95f, 0.75f, 0.9f);
        private static readonly Color EnemyHurt = new Color(1f, 0.97f, 0.9f, 1f);
        private static readonly Color OursHurt = new Color(1f, 0.42f, 0.32f, 1f);
        private static readonly Color CritColour = new Color(1f, 0.8f, 0.18f, 1f);

        private readonly Mote[] _motes = new Mote[MoteCount];
        private int _nextMote;
        private NumberSlot[] _numbers = new NumberSlot[0];
        private MaterialPropertyBlock _block;
        private Canvas _canvas;
        private static string[] _digits, _critDigits;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            var material = DustPuff.Material();
            var quad = DustPuff.Quad();
            for (var i = 0; i < MoteCount; i++)
            {
                var go = new GameObject("Mote", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = quad;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                _motes[i].T = go.transform;
                _motes[i].R = r;
            }
        }

        private void Emit(Vector3 at, Vector3 velocity, float size, float life, Color colour, float gravity, bool grow)
        {
            ref var m = ref _motes[_nextMote];
            _nextMote = (_nextMote + 1) % MoteCount;
            m.Pos = at;
            m.Vel = velocity;
            m.Size = size;
            m.Life = life;
            m.Age = 0f;
            m.Colour = colour;
            m.Gravity = gravity;
            m.Grow = grow;
            m.Live = true;
            if (!m.T.gameObject.activeSelf) m.T.gameObject.SetActive(true);
            m.T.position = at;
            m.T.localScale = Vector3.zero;
        }

        public void Burst(Vector3 centre, float scale, bool sparks, bool crit)
        {
            Emit(centre, Vector3.zero, (crit ? 0.95f : 0.5f) * scale, crit ? 0.16f : 0.1f, Flash, 0f, true);
            var count = crit ? 9 : 5;
            for (var i = 0; i < count; i++)
            {
                var dir = Random.insideUnitSphere;
                dir.y = Mathf.Abs(dir.y) + 0.3f;
                if (sparks) Emit(centre, dir.normalized * Random.Range(1.8f, 3.2f) * scale, Random.Range(0.06f, 0.11f) * scale, Random.Range(0.22f, 0.34f), Spark, 7f * scale, false);
                else Emit(centre, dir.normalized * Random.Range(0.4f, 0.9f) * scale, Random.Range(0.14f, 0.22f) * scale, Random.Range(0.35f, 0.5f), DustColour, 0f, true);
            }
        }

        public void Dust(Vector3 feet, float scale)
        {
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Mathf.PI * 0.25f + Random.Range(-0.2f, 0.2f);
                var out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Emit(feet + out_ * 0.15f * scale + Vector3.up * 0.05f * scale, (out_ * Random.Range(0.5f, 0.9f) + Vector3.up * 0.25f) * scale,
                    Random.Range(0.22f, 0.32f) * scale, Random.Range(0.55f, 0.75f), DustColour, 0f, true);
            }
        }

        public void Trail(Transform hero, float radius, float arcDegrees)
        {
            var forward = hero.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return;
            forward.Normalize();
            var chest = hero.position + Vector3.up * radius * 0.35f;
            const int steps = 9;
            for (var i = 0; i < steps; i++)
            {
                var t = i / (float)(steps - 1);
                var dir = Quaternion.AngleAxis(Mathf.Lerp(-arcDegrees * 0.5f, arcDegrees * 0.5f, t), Vector3.up) * forward;
                // the blade sweeps right to left: the far end lives longest
                Emit(chest + dir * radius * 0.85f, Vector3.zero, radius * 0.22f, 0.14f + 0.12f * t, BladeColour, 0f, false);
            }
        }

        public void Number(Vector3 world, int amount, bool crit, bool playerSide, float scale)
        {
            var b = BalanceConfig.Instance;
            var max = b != null ? b.CombatNumbersMax : 12;
            if (max <= 0) return;
            EnsureNumbers(max);
            var slot = -1;
            var oldest = -1;
            var oldestAge = -1f;
            for (var i = 0; i < max; i++)
            {
                if (!_numbers[i].Live) { slot = i; break; }
                if (_numbers[i].Age > oldestAge) { oldestAge = _numbers[i].Age; oldest = i; }
            }
            if (slot < 0) slot = oldest;
            ref var n = ref _numbers[slot];
            n.World = world;
            n.Age = 0f;
            n.Rise = 0.55f * scale;
            n.Drift = Random.Range(-14f, 14f);
            n.Size = crit ? 1.6f : 1f;
            n.Live = true;
            n.Label.text = Digits(amount, crit);
            n.Label.color = crit ? CritColour : playerSide ? OursHurt : EnemyHurt;
            if (!n.Label.gameObject.activeSelf) n.Label.gameObject.SetActive(true);
            n.Rect.position = new Vector3(-1000f, -1000f, 0f);
        }

        private void EnsureNumbers(int max)
        {
            if (_numbers.Length >= max) return;
            if (_canvas == null)
            {
                var go = new GameObject("HitNumbers", typeof(Canvas));
                go.transform.SetParent(transform, false);
                _canvas = go.GetComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = -20;   // under every window and the HUD
            }
            var grown = new NumberSlot[max];
            System.Array.Copy(_numbers, grown, _numbers.Length);
            for (var i = _numbers.Length; i < max; i++)
            {
                var go = new GameObject("Number", typeof(RectTransform), typeof(Text), typeof(Outline));
                go.transform.SetParent(_canvas.transform, false);
                var label = go.GetComponent<Text>();
                label.font = UI.UiTheme.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.raycastTarget = false;
                var outline = go.GetComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                outline.effectDistance = new Vector2(2f, -2f);
                go.SetActive(false);
                grown[i] = new NumberSlot { Label = label, Rect = (RectTransform)go.transform };
            }
            _numbers = grown;
        }

        private static string Digits(int amount, bool crit)
        {
            if (_digits == null)
            {
                _digits = new string[1000];
                _critDigits = new string[1000];
            }
            if (amount < 0 || amount >= 1000) return crit ? amount + "!" : amount.ToString();
            var cache = crit ? _critDigits : _digits;
            return cache[amount] ?? (cache[amount] = crit ? amount + "!" : amount.ToString());
        }

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            var cam = UnityEngine.Camera.main;
            if (cam == null) return;
            var facing = cam.transform.rotation;
            for (var i = 0; i < MoteCount; i++)
            {
                ref var m = ref _motes[i];
                if (!m.Live) continue;
                m.Age += dt;
                if (m.Age >= m.Life)
                {
                    m.Live = false;
                    m.T.gameObject.SetActive(false);
                    continue;
                }
                var t = m.Age / m.Life;
                m.Vel.y -= m.Gravity * dt;
                m.Pos += m.Vel * dt;
                m.T.SetPositionAndRotation(m.Pos, facing);
                m.T.localScale = Vector3.one * (m.Size * (m.Grow ? 0.6f + 0.8f * t : 1f - 0.7f * t));
                var colour = m.Colour;
                colour.a *= 1f - t * t;
                _block.SetColor("_BaseColor", colour);
                m.R.SetPropertyBlock(_block);
            }

            if (_numbers.Length == 0) return;
            var pixels = Screen.height / 1080f;
            for (var i = 0; i < _numbers.Length; i++)
            {
                ref var n = ref _numbers[i];
                if (!n.Live) continue;
                n.Age += dt;
                if (n.Age >= NumberSeconds)
                {
                    n.Live = false;
                    n.Label.gameObject.SetActive(false);
                    continue;
                }
                var t = n.Age / NumberSeconds;
                var screen = cam.WorldToScreenPoint(n.World + Vector3.up * (n.Rise * Mathf.Sqrt(t)));
                if (screen.z <= 0f)
                {
                    n.Rect.position = new Vector3(-1000f, -1000f, 0f);
                    continue;
                }
                screen.x += n.Drift * t * pixels;
                n.Rect.position = new Vector3(screen.x, screen.y, 0f);
                // a pop on the way in, a fade on the way out
                var pop = t < 0.15f ? Mathf.Lerp(1.5f, 1f, t / 0.15f) : 1f;
                n.Label.fontSize = Mathf.Max(10, Mathf.RoundToInt(30f * pixels * n.Size * pop));
                var colour = n.Label.color;
                colour.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                n.Label.color = colour;
            }
        }
    }
}
