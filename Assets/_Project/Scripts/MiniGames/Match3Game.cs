using System.Collections;
using System.Collections.Generic;
using CityBuilder.Campaign;
using CityBuilder.Core;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The numbers of mini-game 2 «Три в ряд», read from the sheet's tab «Мини-игра: три в ряд» (merged into
    /// minigametd.csv, keys match_*). The energy is the tower defence's (TdEnergy): one pool for every mini-game.
    /// </summary>
    public static class MatchRules
    {
        private static float M(string key) => BalanceConfig.Instance != null ? BalanceConfig.Instance.Td(key) : 0f;

        public static float TimeMax => Mathf.Max(5f, M("match_time_max"));
        public static float DrainStart => M("match_drain_start");
        public static float DrainGrowth => M("match_drain_growth");
        public static float TimePerPiece => M("match_time_per_piece");
        public static int KindsStart => Mathf.Clamp(Mathf.RoundToInt(M("match_kinds_start")), 3, Match3Game.KindCount);
        public static int KindsMax => Mathf.Clamp(Mathf.RoundToInt(M("match_kinds_max")), 3, Match3Game.KindCount);
        public static float KindsEvery => Mathf.Max(1f, M("match_kinds_every_sec"));
        public static float Row4 => M("match_row4_mult");
        public static float Row5 => M("match_row5_mult");
        public static float CascadeStep => M("match_cascade_step");
        public static float ScaleFirst => Mathf.Max(1f, M("match_scale_first"));
        public static float ScaleGrowth => Mathf.Max(1f, M("match_scale_growth"));
        public static int ScaleCrystals => Mathf.Max(0, Mathf.RoundToInt(M("match_scale_crystals")));
        public static float SwapSec => Mathf.Max(0.01f, M("match_swap_sec"));
        public static float ClearSec => Mathf.Max(0.01f, M("match_clear_sec"));
        public static float FallSpeed => Mathf.Max(1f, M("match_fall_speed"));

        private static readonly string[] PointKeys =
            { "match_points_stone", "match_points_coal", "match_points_copper", "match_points_iron", "match_points_gold", "match_points_crystal" };

        public static float Points(int kind) => M(PointKeys[Mathf.Clamp(kind, 0, PointKeys.Length - 1)]);

        /// <summary>A run of `length` pieces: ×1 for 3, row4 for 4, row5 for 5 and more.</summary>
        public static float RowMult(int length) => length >= 5 ? Row5 : length == 4 ? Row4 : 1f;
    }

    /// <summary>The match-3's records on the device: the best score and the crystals won in all runs.</summary>
    public static class MatchStats
    {
        private const string RecordKey = "minigame.match.record";
        private const string TotalKey = "minigame.match.crystals";

        public static int Record => PlayerPrefs.GetInt(RecordKey, 0);
        public static int PreviousRecord { get; private set; }
        public static bool LastWasRecord { get; private set; }

        public static void EndRun(int score)
        {
            PreviousRecord = Record;
            LastWasRecord = score > Record;
            if (LastWasRecord) Prefs.SetInt(RecordKey, score);
            PlayerPrefs.Save();
        }

        public static void AddCrystals(int n)
        {
            Prefs.SetInt(TotalKey, PlayerPrefs.GetInt(TotalKey, 0) + n);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Mini-game 2 «Три в ряд» (the user, 2026-12-11; concept Design/concepts/minigame-match3/M3_B_Play_Pieces.png, pieces
    /// approved): an 8x8 board of six faceted ores (stone, coal, copper, iron, gold, crystal -- own colour AND shape), a
    /// swap of two neighbours that makes a row of 3+ clears it, the pieces above fall, new ones drop in. Points for every
    /// piece (costly ore worth more), long rows and cascades multiply; the points fill a scale -- a full scale = a crystal
    /// on the account at once, the next scale longer. A time bar drains by itself and faster as the run goes, every
    /// cleared piece tops it up; when it is empty the run ends. More ore kinds come in over time. No special pieces yet.
    /// The whole game is UI (one canvas); the HUD follows the tower defence's (menu top left pauses and hides the rest).
    /// </summary>
    public class Match3Game : MonoBehaviour
    {
        public const string SceneName = "Match3";
        public const int KindCount = 6;
        private const int N = 8;
        private const float Cell = 58f;

        [SerializeField] private Sprite[] pieces = new Sprite[KindCount];
        [SerializeField] private Sprite background;
        [Tooltip("The crystal scale as a glass tube (concept «Колба», 2026-12-11): back, potion (shown Filled), front, surface, bubble.")]
        [SerializeField] private Sprite tubeBack, tubeLiquid, tubeFront, tubeSurface, bubble;
        [SerializeField] private SettingsPanelController settingsPanel;
        [SerializeField] private string menuScene = "MainMenu";

        private readonly int[,] _kind = new int[N, N];
        private readonly Image[,] _view = new Image[N, N];
        private RectTransform _safe, _board, _popups, _timeFill, _menuButton;
        private Image _timeImage, _scaleIcon, _tubeLiquid;
        private RectTransform _tubeSurface;
        private readonly RectTransform[] _bubbles = new RectTransform[5];
        // the tube canvas is 176x760 px (Tools/minigame/m3_tube.py); the potion spans these fractions of it from the bottom
        private const float TubeW = 80f, TubeH = 345f, LiqBottom = 38f / 760f, LiqTop = 692f / 760f;
        private Text _score, _scaleText, _crystalsText;
        private readonly List<Image> _oreIcons = new List<Image>();
        private Text _soon;
        private GameObject _menu, _window;
        private readonly List<GameObject> _hidden = new List<GameObject>();

        private float _time, _elapsed, _scaleNeed, _scaleFillPoints;
        private int _score0, _kinds, _crystals;
        public const string GameId = "m3";
        /// <summary>The first-run tutorial (the user, 2026-12-11): 1 swap two pieces (waits for the first row), 2 the time
        /// bar, 3 the flask (tap to go on). The time stands still until it is done.</summary>
        private MiniTutorial _tutorial;
        private int _tutorialStep;
        private RectTransform _timeBar, _tubeRect;
        private bool _busy, _paused;
        private Vector2Int? _pressed, _selected;
        private Vector2 _pressAt;

        public bool Over { get; private set; }
        public int Score => _score0;
        public int RunCrystals => _crystals;

        private static string L(string key) => Localization.Get(key);

        // ------------------------------------------------------------------ the run

        private void Start()
        {
            Time.timeScale = 1f;
            _time = MatchRules.TimeMax;
            _kinds = MatchRules.KindsStart;
            _scaleNeed = MatchRules.ScaleFirst;
            BuildHud();
            FillBoard();
            RedrawOres();
            _tutorial = MiniTutorial.Create(_safe);
            if (!MiniTutorial.Done(GameId)) _tutorialStep = 1;
        }

        private string StepMark(int i) => string.Format(L("#mtut_step"), i, 3);

        /// <summary>Step 1: the hole round a swap that makes a row, the glove swiping one piece onto the other.</summary>
        private void ShowSwapStep()
        {
            var move = FindMove();
            if (move == null) return;
            var (a, b) = move.Value;
            Vector2 P(Vector2Int c) => _tutorial.FromScreen(RectTransformUtility.WorldToScreenPoint(null, _board.TransformPoint(At(c.x, c.y))));
            var pa = P(a);
            var pb = P(b);
            var scale = _tutorial.transform.lossyScale.x > 0f ? _board.lossyScale.x / _tutorial.transform.lossyScale.x : 1f;
            var cell = Cell * scale;
            var size = a.y == b.y ? new Vector2(cell * 2f + 40f, cell + 40f) : new Vector2(cell + 40f, cell * 2f + 40f);
            _tutorial.Step(L("#mtut_m3_1"), StepMark(1), (pa + pb) / 2f, size, MiniTutorial.Gesture.Swipe, pb);
            // the glove starts on `a`: the swipe runs from the hole's centre, so start it on the piece instead
            _tutorial.SetSwipe(pa, pb);
        }

        private void ShowBarStep(System.Action next) =>
            _tutorial.Step(L("#mtut_m3_2"), StepMark(2), _tutorial.FromRect(_timeBar), _timeBar.rect.size * _timeBar.lossyScale.x / _tutorial.transform.lossyScale.x + new Vector2(40f, 50f),
                MiniTutorial.Gesture.None, default, next);

        private void ShowFlaskStep(System.Action next) =>
            _tutorial.Step(L("#mtut_m3_3"), StepMark(3), _tutorial.FromRect(_tubeRect), new Vector2(TubeW + 70f, TubeH + 60f) * _tubeRect.lossyScale.x / _tutorial.transform.lossyScale.x,
                MiniTutorial.Gesture.None, default, next);

        private void TutorialAfterFirstRow()
        {
            _tutorialStep = 2;
            ShowBarStep(() =>
            {
                _tutorialStep = 3;
                ShowFlaskStep(() =>
                {
                    _tutorialStep = 0;
                    _tutorial.Hide();
                    MiniTutorial.MarkDone(GameId);
                });
            });
        }

        /// <summary>The «?» in the menu: the three steps over the paused game, a tap each.</summary>
        private void ReplayTutorial()
        {
            _paused = true;
            Time.timeScale = 0f;
            void Resume()
            {
                _tutorial.Hide();
                _paused = false;
                Time.timeScale = 1f;
            }
            var move = FindMove();
            System.Action rest = () => ShowBarStep(() => ShowFlaskStep(Resume));
            if (move == null) { rest(); return; }
            ShowSwapStep();
            _tutorial.SetTap(rest);
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private void Update()
        {
            if (Over || _paused) return;
            if (_tutorialStep > 0)
            {
                // the time stands still while the tutorial runs
                if (_tutorialStep == 1)
                {
                    if (_score0 > 0) TutorialAfterFirstRow();
                    else if (!_tutorial.Showing && !_busy) ShowSwapStep();
                }
                DrawHud();
                return;
            }
            var dt = Time.deltaTime;
            _elapsed += dt;
            _time -= (MatchRules.DrainStart + MatchRules.DrainGrowth * _elapsed) * dt;
            var kinds = Mathf.Min(MatchRules.KindsMax, MatchRules.KindsStart + Mathf.FloorToInt(_elapsed / MatchRules.KindsEvery));
            if (kinds > _kinds)
            {
                _kinds = kinds;
                RedrawOres();
                Popup(L("#match_new_ore"), new Vector2(0f, 40f), new Color(1f, 0.85f, 0.4f), 34);
            }
            if (_time <= 0f)
            {
                _time = 0f;
                End();
            }
            DrawHud();
        }

        private void End()
        {
            if (Over) return;
            Over = true;
            _selected = null;
            MatchStats.EndRun(_score0);
            StartCoroutine(EndLater());
        }

        private IEnumerator EndLater()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            var previous = MatchStats.PreviousRecord > 0 ? string.Format(L("#td_prev_record"), MatchStats.PreviousRecord) : null;
            _window = MiniGameEndCard.Show(_safe, L("#match_time_up"), MatchStats.LastWasRecord, string.Format(L("#match_points_n"), TdUi.Number(_score0)),
                previous, _crystals, "match_double", Double, BackToMenu);
            HideHud(_window.transform);
        }

        /// <summary>The end card's ad: the run's crystals once more.</summary>
        private void Double()
        {
            Wallet.UpgradeCrystals += _crystals;
            MatchStats.AddCrystals(_crystals);
        }

        private void BackToMenu()
        {
            Time.timeScale = 1f;
            LoadingScreen.Load(menuScene, false, TdRules.LoadingSeconds);
        }

        private void QuitToMenu()
        {
            if (!Over)
            {
                Over = true;
                MatchStats.EndRun(_score0);
            }
            BackToMenu();
        }

        private void AddPoints(int points)
        {
            _score0 += points;
            _scaleFillPoints += points;
            while (_scaleFillPoints >= _scaleNeed)
            {
                _scaleFillPoints -= _scaleNeed;
                _scaleNeed *= MatchRules.ScaleGrowth;
                var c = MatchRules.ScaleCrystals;
                if (c <= 0) continue;
                // a full scale: the crystal on the account at once, as the tower defence's chiefs
                _crystals += c;
                Wallet.UpgradeCrystals += c;
                MatchStats.AddCrystals(c);
                StartCoroutine(Pulse(_scaleIcon.rectTransform));
            }
        }

        // ------------------------------------------------------------------ the board

        private Vector2 At(int x, int y) => new Vector2((x - (N - 1) / 2f) * Cell, ((N - 1) / 2f - y) * Cell);

        private int RandomKind() => Random.Range(0, _kinds);

        private void FillBoard()
        {
            for (var tries = 0; tries < 50; tries++)
            {
                for (var y = 0; y < N; y++)
                for (var x = 0; x < N; x++)
                {
                    int k;
                    var guard = 0;
                    do k = RandomKind();
                    while (guard++ < 20 && ((x >= 2 && _kind[x - 1, y] == k && _kind[x - 2, y] == k) || (y >= 2 && _kind[x, y - 1] == k && _kind[x, y - 2] == k)));
                    _kind[x, y] = k;
                }
                if (HasMove()) break;
            }
            for (var y = 0; y < N; y++)
            for (var x = 0; x < N; x++)
            {
                if (_view[x, y] == null) _view[x, y] = NewPiece();
                Show(_view[x, y], _kind[x, y], At(x, y));
            }
        }

        private Image NewPiece()
        {
            var img = TdUi.Pic(_board, null, Vector2.zero, new Vector2(Cell * 0.88f, Cell * 0.88f));
            img.name = "Piece";
            return img;
        }

        private void Show(Image img, int kind, Vector2 at)
        {
            img.sprite = pieces != null && kind < pieces.Length ? pieces[kind] : null;
            img.color = Color.white;
            img.rectTransform.anchoredPosition = at;
            img.rectTransform.localScale = Vector3.one;
        }

        /// <summary>The rows of 3+ on the board now, horizontal and vertical, each a list of cells.</summary>
        private List<List<Vector2Int>> FindRuns()
        {
            var runs = new List<List<Vector2Int>>();
            for (var y = 0; y < N; y++)
            {
                var x = 0;
                while (x < N)
                {
                    var e = x + 1;
                    while (e < N && _kind[e, y] == _kind[x, y]) e++;
                    if (e - x >= 3)
                    {
                        var run = new List<Vector2Int>();
                        for (var i = x; i < e; i++) run.Add(new Vector2Int(i, y));
                        runs.Add(run);
                    }
                    x = e;
                }
            }
            for (var x = 0; x < N; x++)
            {
                var y = 0;
                while (y < N)
                {
                    var e = y + 1;
                    while (e < N && _kind[x, e] == _kind[x, y]) e++;
                    if (e - y >= 3)
                    {
                        var run = new List<Vector2Int>();
                        for (var i = y; i < e; i++) run.Add(new Vector2Int(x, i));
                        runs.Add(run);
                    }
                    y = e;
                }
            }
            return runs;
        }

        private bool LineAt(int x, int y)
        {
            var k = _kind[x, y];
            var h = 1;
            for (var i = x - 1; i >= 0 && _kind[i, y] == k; i--) h++;
            for (var i = x + 1; i < N && _kind[i, y] == k; i++) h++;
            if (h >= 3) return true;
            var v = 1;
            for (var i = y - 1; i >= 0 && _kind[x, i] == k; i--) v++;
            for (var i = y + 1; i < N && _kind[x, i] == k; i++) v++;
            return v >= 3;
        }

        private void SwapKinds(Vector2Int a, Vector2Int b)
        {
            (_kind[a.x, a.y], _kind[b.x, b.y]) = (_kind[b.x, b.y], _kind[a.x, a.y]);
        }

        /// <summary>A swap of two neighbours that makes a row (null if none).</summary>
        private (Vector2Int, Vector2Int)? FindMove()
        {
            for (var y = N - 1; y >= 0; y--)
            for (var x = 0; x < N; x++)
            for (var d = 0; d < 2; d++)
            {
                var a = new Vector2Int(x, y);
                var b = d == 0 ? new Vector2Int(x + 1, y) : new Vector2Int(x, y - 1);
                if (b.x >= N || b.y < 0 || _kind[a.x, a.y] == _kind[b.x, b.y]) continue;
                SwapKinds(a, b);
                var ok = LineAt(a.x, a.y) || LineAt(b.x, b.y);
                SwapKinds(a, b);
                if (ok) return (a, b);
            }
            return null;
        }

        /// <summary>Whether any swap of two neighbours makes a row.</summary>
        private bool HasMove()
        {
            for (var y = 0; y < N; y++)
            for (var x = 0; x < N; x++)
            for (var d = 0; d < 2; d++)
            {
                var a = new Vector2Int(x, y);
                var b = d == 0 ? new Vector2Int(x + 1, y) : new Vector2Int(x, y + 1);
                if (b.x >= N || b.y >= N || _kind[a.x, a.y] == _kind[b.x, b.y]) continue;
                SwapKinds(a, b);
                var ok = LineAt(a.x, a.y) || LineAt(b.x, b.y);
                SwapKinds(a, b);
                if (ok) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ input

        private Vector2Int? CellAt(Vector2 screen)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_board, screen, null, out var local)) return null;
            var x = Mathf.FloorToInt(local.x / Cell + N / 2f);
            var y = Mathf.FloorToInt(N / 2f - local.y / Cell);
            if (x < 0 || y < 0 || x >= N || y >= N) return null;
            return new Vector2Int(x, y);
        }

        public void PointerDown(Vector2 screen)
        {
            if (Over || _paused || _busy) return;
            _pressed = CellAt(screen);
            _pressAt = screen;
        }

        public void PointerDrag(Vector2 screen)
        {
            if (_pressed == null || Over || _paused || _busy) return;
            var delta = screen - _pressAt;
            var scale = _safe.lossyScale.x > 0f ? _safe.lossyScale.x : 1f;
            if (delta.magnitude / scale < Cell * 0.35f) return;
            var dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                ? new Vector2Int(delta.x > 0f ? 1 : -1, 0)
                : new Vector2Int(0, delta.y > 0f ? -1 : 1);
            var from = _pressed.Value;
            _pressed = null;
            Select(null);
            TrySwap(from, from + dir);
        }

        public void PointerUp(Vector2 screen)
        {
            if (_pressed == null || Over || _paused || _busy) return;
            var cell = _pressed.Value;
            _pressed = null;
            // tap, tap: the second tap on a neighbour swaps, anywhere else picks the new piece
            if (_selected.HasValue && (_selected.Value - cell).sqrMagnitude == 1)
            {
                var from = _selected.Value;
                Select(null);
                TrySwap(from, cell);
            }
            else Select(_selected == cell ? (Vector2Int?)null : cell);
        }

        private void Select(Vector2Int? cell)
        {
            if (_selected.HasValue) _view[_selected.Value.x, _selected.Value.y].rectTransform.localScale = Vector3.one;
            _selected = cell;
            if (cell.HasValue) _view[cell.Value.x, cell.Value.y].rectTransform.localScale = Vector3.one * 1.15f;
        }

        private void TrySwap(Vector2Int a, Vector2Int b)
        {
            if (b.x < 0 || b.y < 0 || b.x >= N || b.y >= N || _busy || Over) return;
            StartCoroutine(SwapRoutine(a, b));
        }

        // ------------------------------------------------------------------ swaps, clears, falls

        private IEnumerator Move(List<(RectTransform r, Vector2 from, Vector2 to)> moves, float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var k = Mathf.SmoothStep(0f, 1f, t / seconds);
                foreach (var m in moves) m.r.anchoredPosition = Vector2.LerpUnclamped(m.from, m.to, k);
                yield return null;
            }
            foreach (var m in moves) m.r.anchoredPosition = m.to;
        }

        private IEnumerator SwapRoutine(Vector2Int a, Vector2Int b)
        {
            _busy = true;
            var va = _view[a.x, a.y];
            var vb = _view[b.x, b.y];
            var swap = new List<(RectTransform, Vector2, Vector2)>
            {
                (va.rectTransform, At(a.x, a.y), At(b.x, b.y)),
                (vb.rectTransform, At(b.x, b.y), At(a.x, a.y)),
            };
            yield return Move(swap, MatchRules.SwapSec);
            SwapKinds(a, b);
            _view[a.x, a.y] = vb;
            _view[b.x, b.y] = va;
            var runs = FindRuns();
            if (runs.Count == 0)
            {
                // no row: the two go back
                var back = new List<(RectTransform, Vector2, Vector2)>
                {
                    (va.rectTransform, At(b.x, b.y), At(a.x, a.y)),
                    (vb.rectTransform, At(a.x, a.y), At(b.x, b.y)),
                };
                yield return Move(back, MatchRules.SwapSec);
                SwapKinds(a, b);
                _view[a.x, a.y] = va;
                _view[b.x, b.y] = vb;
                _busy = false;
                yield break;
            }
            var chain = 1;
            while (runs.Count > 0 && !Over)
            {
                yield return Clear(runs, chain);
                yield return Fall();
                runs = FindRuns();
                chain++;
            }
            if (!Over && !HasMove()) yield return Shuffle();
            _busy = false;
        }

        private IEnumerator Clear(List<List<Vector2Int>> runs, int chain)
        {
            var cleared = new HashSet<Vector2Int>();
            var points = 0f;
            var centre = Vector2.zero;
            foreach (var run in runs)
            {
                var sum = 0f;
                foreach (var c in run)
                {
                    sum += MatchRules.Points(_kind[c.x, c.y]);
                    cleared.Add(c);
                }
                points += sum * MatchRules.RowMult(run.Count);
            }
            foreach (var c in cleared) centre += At(c.x, c.y);
            centre /= Mathf.Max(1, cleared.Count);
            var mult = 1f + MatchRules.CascadeStep * (chain - 1);
            var total = Mathf.RoundToInt(points * mult);
            AddPoints(total);
            _time = Mathf.Min(MatchRules.TimeMax, _time + cleared.Count * MatchRules.TimePerPiece);
            Popup("+" + total, centre + (Vector2)_board.anchoredPosition, new Color(1f, 0.93f, 0.6f), 30);
            if (chain >= 2)
                Popup(string.Format(L("#match_chain"), chain), centre + (Vector2)_board.anchoredPosition + new Vector2(0f, -44f), new Color(1f, 0.78f, 0.3f), 30);
            for (var t = 0f; t < MatchRules.ClearSec; t += Time.deltaTime)
            {
                var k = 1f - t / MatchRules.ClearSec;
                foreach (var c in cleared) _view[c.x, c.y].rectTransform.localScale = Vector3.one * (0.2f + 1f * k);
                yield return null;
            }
            foreach (var c in cleared)
            {
                _view[c.x, c.y].enabled = false;
                _kind[c.x, c.y] = -1;
            }
        }

        /// <summary>The pieces over the holes fall, new ones drop in from above the board; the cleared views are reused.</summary>
        private IEnumerator Fall()
        {
            var moves = new List<(RectTransform r, Vector2 from, Vector2 to)>();
            var longest = 0;
            for (var x = 0; x < N; x++)
            {
                var spare = new List<Image>();
                var write = N - 1;
                for (var y = N - 1; y >= 0; y--)
                {
                    if (_kind[x, y] < 0)
                    {
                        spare.Add(_view[x, y]);
                        continue;
                    }
                    if (write != y)
                    {
                        _kind[x, write] = _kind[x, y];
                        _view[x, write] = _view[x, y];
                        moves.Add((_view[x, write].rectTransform, At(x, y), At(x, write)));
                        longest = Mathf.Max(longest, write - y);
                    }
                    write--;
                }
                // the new ones: stacked above the board, they fall as far as the hole is deep
                var fresh = write + 1;
                for (var i = 0; i < fresh; i++)
                {
                    var y = write - i;
                    var img = spare[i];
                    var kind = RandomKind();
                    _kind[x, y] = kind;
                    _view[x, y] = img;
                    var from = At(x, y - fresh);
                    Show(img, kind, from);
                    img.enabled = true;
                    moves.Add((img.rectTransform, from, At(x, y)));
                    longest = Mathf.Max(longest, fresh);
                }
            }
            if (moves.Count == 0) yield break;
            var seconds = Mathf.Max(0.08f, longest / MatchRules.FallSpeed);
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                foreach (var m in moves)
                {
                    var cells = (m.from.y - m.to.y) / Cell;
                    var k = Mathf.Clamp01(t * MatchRules.FallSpeed / Mathf.Max(0.01f, cells));
                    m.r.anchoredPosition = Vector2.Lerp(m.from, m.to, k * k);
                }
                yield return null;
            }
            foreach (var m in moves) m.r.anchoredPosition = m.to;
        }

        /// <summary>No move left: the pieces shrink, are dealt again with no ready rows and a move, and grow back.</summary>
        private IEnumerator Shuffle()
        {
            Popup(L("#match_shuffle"), new Vector2(0f, 40f), TdUi.Cream, 32);
            for (var t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                foreach (var v in _view) v.rectTransform.localScale = Vector3.one * (1f - t / 0.25f);
                yield return null;
            }
            var bag = new List<int>();
            foreach (var k in _kind) bag.Add(k);
            for (var tries = 0; tries < 60; tries++)
            {
                for (var i = bag.Count - 1; i > 0; i--)
                {
                    var j = Random.Range(0, i + 1);
                    (bag[i], bag[j]) = (bag[j], bag[i]);
                }
                for (var i = 0; i < bag.Count; i++) _kind[i % N, i / N] = bag[i];
                if (FindRuns().Count == 0 && HasMove()) break;
                if (tries == 59) { FillKindsOnly(); break; }
            }
            for (var y = 0; y < N; y++)
            for (var x = 0; x < N; x++)
                Show(_view[x, y], _kind[x, y], At(x, y));
            for (var t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                foreach (var v in _view) v.rectTransform.localScale = Vector3.one * (t / 0.25f);
                yield return null;
            }
            foreach (var v in _view) v.rectTransform.localScale = Vector3.one;
        }

        private void FillKindsOnly()
        {
            for (var tries = 0; tries < 50; tries++)
            {
                for (var y = 0; y < N; y++)
                for (var x = 0; x < N; x++)
                {
                    int k;
                    var guard = 0;
                    do k = RandomKind();
                    while (guard++ < 20 && ((x >= 2 && _kind[x - 1, y] == k && _kind[x - 2, y] == k) || (y >= 2 && _kind[x, y - 1] == k && _kind[x, y - 2] == k)));
                    _kind[x, y] = k;
                }
                if (HasMove()) return;
            }
        }

        // ------------------------------------------------------------------ the HUD

        private void BuildHud()
        {
            var art = TdArt.Instance;
            _safe = TdUi.Canvas(transform, "MatchHud", 5);
            // the mine wall behind everything, filling the screen past the safe area
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            bg.transform.SetParent(_safe.parent, false);
            bg.transform.SetAsFirstSibling();
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = background;
            bgImg.raycastTarget = false;
            if (background == null) bgImg.color = new Color(0.18f, 0.14f, 0.12f);
            var fitter = bg.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = background != null ? background.rect.width / background.rect.height : 16f / 9f;

            const float k = 2f / 3f;
            const float round = 108f * k, margin = 28f * k, rowY = -73.6f * k;
            var tl = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var tr = new Vector2(1f, 1f);
            var mid = new Vector2(0.5f, 0.5f);
            const float boardY = -30f, side = N * Cell;

            // the board: a wood frame, the dark slots, the pieces (clipped: the new ones fall in from above)
            var frame = TdUi.Pill(_safe, new Vector2(0f, boardY), new Vector2(side + 26f, side + 26f), mid);
            frame.raycastTarget = false;
            var slots = TdUi.Box(_safe, "Slots", mid, new Vector2(0f, boardY), new Vector2(side, side));
            for (var y = 0; y < N; y++)
            for (var x = 0; x < N; x++)
            {
                var s = TdUi.Box(slots, "Slot", mid, At(x, y), new Vector2(Cell - 4f, Cell - 4f));
                var si = s.gameObject.AddComponent<Image>();
                si.color = (x + y) % 2 == 0 ? new Color(0.35f, 0.24f, 0.14f) : new Color(0.3f, 0.2f, 0.11f);
                si.raycastTarget = false;
            }
            _board = TdUi.Box(_safe, "Board", mid, new Vector2(0f, boardY), new Vector2(side, side));
            _board.gameObject.AddComponent<RectMask2D>();
            var catcher = _board.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
            _board.gameObject.AddComponent<MatchBoardInput>().Game = this;

            // the time bar over the board
            var bar = TdUi.Box(_safe, "TimeBar", top, new Vector2(0f, -112f), new Vector2(side + 14f, 30f));
            _timeBar = bar;
            bar.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.09f, 0.05f);
            _timeFill = TdUi.Box(bar, "Fill", new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(side + 6f, 22f));
            _timeFill.pivot = new Vector2(0f, 0.5f);
            _timeImage = _timeFill.gameObject.AddComponent<Image>();
            TdUi.Label(bar, L("#match_time"), 17, TdUi.Cream, new Vector2(0f, 1f), new Vector2(200f, 26f), TextAnchor.MiddleCenter, true, TdUi.Ink);

            // the points top centre
            _score = TdUi.Label(_safe, "0", 34, TdUi.Cream, new Vector2(0f, rowY + 4f), new Vector2(300f, 44f), TextAnchor.MiddleCenter, true, TdUi.Ink, top);

            // the crystal scale left of the board
            var scaleX = -side / 2f - 90f;
            var tube = TdUi.Box(_safe, "Scale", mid, new Vector2(scaleX, boardY - 8f), new Vector2(TubeW, TubeH));
            _tubeRect = tube;
            Layer(tube, tubeBack);
            _tubeLiquid = Layer(tube, tubeLiquid);
            _tubeLiquid.type = Image.Type.Filled;
            _tubeLiquid.fillMethod = Image.FillMethod.Vertical;
            _tubeLiquid.fillOrigin = (int)Image.OriginVertical.Bottom;
            for (var i = 0; i < _bubbles.Length; i++)
            {
                var b = TdUi.Pic(tube, bubble, Vector2.zero, Vector2.one * (6f + i % 3 * 2f), new Vector2(0.5f, 0f));
                b.raycastTarget = false;
                _bubbles[i] = b.rectTransform;
                _bubbles[i].anchoredPosition = new Vector2(((i * 7) % 5 - 2) * 5f, TubeH * LiqBottom + i * 40f);
            }
            var surface = TdUi.Pic(tube, tubeSurface, Vector2.zero, new Vector2(34f, 8f), new Vector2(0.5f, 0f));
            surface.raycastTarget = false;
            _tubeSurface = surface.rectTransform;
            Layer(tube, tubeFront);
            // the crystal: small, floating a little above the tube (the user, 2026-12-11: smaller, higher, no «+1»)
            _scaleIcon = TdUi.Pic(_safe, art != null ? art.crystal : null, new Vector2(scaleX, boardY - 8f + TubeH / 2f + 8f), new Vector2(46f, 46f), mid);
            _scaleText = TdUi.Label(_safe, "", 18, TdUi.Cream, new Vector2(scaleX, boardY - 200f), new Vector2(160f, 26f), TextAnchor.MiddleCenter, true, TdUi.Ink, mid);
            TdUi.Label(_safe, L("#match_points"), 15, TdUi.Cream, new Vector2(scaleX, boardY - 222f), new Vector2(160f, 22f), TextAnchor.MiddleCenter, false, TdUi.Ink, mid);

            // the ore kinds right of the board, the ones still to come greyed, «скоро» under the next
            var oreX = side / 2f + 90f;
            TdUi.Label(_safe, L("#match_ore"), 22, TdUi.Cream, new Vector2(oreX, boardY + 170f), new Vector2(160f, 30f), TextAnchor.MiddleCenter, true, TdUi.Ink, mid);
            for (var i = 0; i < KindCount; i++)
            {
                var icon = TdUi.Pic(_safe, pieces != null && i < pieces.Length ? pieces[i] : null, new Vector2(oreX, boardY + 125f - i * 52f), new Vector2(44f, 44f), mid);
                _oreIcons.Add(icon);
            }
            _soon = TdUi.Label(_safe, L("#match_soon"), 14, new Color(0.85f, 0.8f, 0.72f), Vector2.zero, new Vector2(100f, 20f), TextAnchor.MiddleCenter, false, TdUi.Ink, mid);

            // the run's crystals top right, the menu top left (as the tower defence)
            var chip = MissionSkin.Image(_safe, "Chip", "chip", tr, mid, new Vector2(-margin - 65f, rowY), new Vector2(130f, 44f));
            chip.raycastTarget = false;
            var gem = TdUi.Pic(chip.transform, art != null ? art.crystal : null, new Vector2(-22f, 0f), new Vector2(34f, 34f));
            _crystalsText = TdUi.Label(chip.transform, "0", 22, HudSkins.Ink(HudInk.OnChip), new Vector2(14f, 0f), new Vector2(80f, 34f), TextAnchor.MiddleLeft, true);
            chip.gameObject.AddComponent<TdChipCentre>().Bind(gem.rectTransform, _crystalsText);
            _menuButton = (RectTransform)Round(_safe, "MenuButton", art != null ? art.menuGlyph : null, tl, new Vector2(margin + round / 2f, rowY), round, ToggleMenu).transform;

            _popups = TdUi.Fill(_safe, "Popups");
            DrawHud();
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

        private void DrawHud()
        {
            var t = Mathf.Clamp01(_time / MatchRules.TimeMax);
            _timeFill.sizeDelta = new Vector2((N * Cell + 6f) * t, 22f);
            _timeImage.color = t > 0.5f ? new Color(0.47f, 0.78f, 0.27f) : t > 0.25f ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.88f, 0.26f, 0.18f);
            _score.text = TdUi.Number(_score0);
            DrawTube(Mathf.Clamp01(_scaleFillPoints / _scaleNeed));
            _scaleText.text = $"{Mathf.FloorToInt(_scaleFillPoints)} / {Mathf.CeilToInt(_scaleNeed)}";
            _crystalsText.text = _crystals.ToString();
        }

        private void RedrawOres()
        {
            for (var i = 0; i < _oreIcons.Count; i++)
                _oreIcons[i].color = i < _kinds ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.45f);
            var next = _kinds < KindCount && _kinds < MatchRules.KindsMax ? _kinds : -1;
            _soon.gameObject.SetActive(next >= 0);
            if (next >= 0) _soon.rectTransform.anchoredPosition = _oreIcons[next].rectTransform.anchoredPosition + new Vector2(0f, -28f);
        }

        private void Popup(string text, Vector2 at, Color colour, int size)
        {
            var label = TdUi.Label(_popups, text, size, colour, at, new Vector2(400f, 50f), TextAnchor.MiddleCenter, true, TdUi.Ink);
            StartCoroutine(Rise(label));
        }

        private static IEnumerator Rise(Text label)
        {
            var r = label.rectTransform;
            var from = r.anchoredPosition;
            for (var t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                r.anchoredPosition = from + new Vector2(0f, 50f * t);
                var c = label.color;
                c.a = Mathf.Clamp01(1.6f - t * 1.8f);
                label.color = c;
                yield return null;
            }
            Destroy(label.gameObject);
        }

        private static Image Layer(RectTransform parent, Sprite sprite)
        {
            var r = TdUi.Box(parent, sprite != null ? sprite.name : "Layer", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>The potion stands at `k` of the tube; its surface sits on it, the bubbles rise inside and start again at the bottom.</summary>
        private void DrawTube(float k)
        {
            var frac = LiqBottom + (LiqTop - LiqBottom) * k;
            _tubeLiquid.fillAmount = frac;
            var level = TubeH * frac;
            _tubeSurface.anchoredPosition = new Vector2(0f, level - 2f);
            _tubeSurface.gameObject.SetActive(k > 0.01f);
            var bottom = TubeH * LiqBottom + 6f;
            var show = level - bottom > 24f;
            for (var i = 0; i < _bubbles.Length; i++)
            {
                var b = _bubbles[i];
                var p = b.anchoredPosition;
                p.y += (18f + i * 4f) * Time.unscaledDeltaTime * (_paused ? 0f : 1f);
                if (p.y > level - 10f) p.y = bottom;
                b.anchoredPosition = p;
                if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
            }
        }

        private static IEnumerator Pulse(RectTransform r)
        {
            for (var t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                r.localScale = Vector3.one * (1f + 0.4f * Mathf.Sin(t / 0.5f * Mathf.PI));
                yield return null;
            }
            r.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ the menu (pauses; the rest of the HUD hidden)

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
            if (Over || _window != null) return;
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
                if (_tutorialStep == 0 && !_busy) ReplayTutorial();
            }, "round_alt", HudInk.OnAlt);
            MiniTutorial.MarkHelp(help, entry, HudSkins.Ink(HudInk.OnAlt));
        }

        private void CloseMenu()
        {
            if (_menu != null) Destroy(_menu);
            _menu = null;
            ShowHud();
            if (!Over)
            {
                _paused = false;
                Time.timeScale = 1f;
            }
        }
    }

    /// <summary>The match-3 board's touches: down, drag (a swipe swaps), up (tap, tap swaps).</summary>
    public class MatchBoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Match3Game Game;
        public void OnPointerDown(PointerEventData e) { if (Game != null) Game.PointerDown(e.position); }
        public void OnDrag(PointerEventData e) { if (Game != null) Game.PointerDrag(e.position); }
        public void OnPointerUp(PointerEventData e) { if (Game != null) Game.PointerUp(e.position); }
    }
}
