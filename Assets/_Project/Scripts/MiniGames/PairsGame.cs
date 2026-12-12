using System.Collections;
using System.Collections.Generic;
using CityBuilder.Campaign;
using CityBuilder.Core;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The numbers of mini-game 4 «Найди пару», read from the sheet's tab «Мини-игра: найди пару» (merged into
    /// minigametd.csv, keys pairs_*). The energy is the tower defence's (TdEnergy): one pool for every mini-game.
    /// </summary>
    public static class PairsRules
    {
        private static float M(string key) => BalanceConfig.Instance != null ? BalanceConfig.Instance.Td(key) : 0f;
        private static int I(string key) => Mathf.RoundToInt(M(key));

        public static int Hearts => Mathf.Max(1, I("pairs_hearts"));
        public static int HeartBack => Mathf.Max(0, I("pairs_heart_back"));
        public static int Rounds => Mathf.Max(1, I("pairs_rounds"));
        public static float PeekSeconds => Mathf.Max(0f, M("pairs_peek_sec"));
        public static float PeekPerCard => Mathf.Max(0f, M("pairs_peek_per_card"));
        public static float FlipSeconds => Mathf.Max(0.02f, M("pairs_flip_sec"));
        public static float MissSeconds => Mathf.Max(0.1f, M("pairs_miss_sec"));
        public static float NextRoundSeconds => Mathf.Max(0.1f, M("pairs_next_round_sec"));

        /// <summary>Round `round` (1-based): its columns and rows; past the last round in the sheet the last one repeats.
        /// The card count is made even: an odd field leaves its centre cell empty.</summary>
        public static (int cols, int rows) Size(int round)
        {
            var r = Mathf.Clamp(round, 1, Rounds);
            return (Mathf.Max(2, I($"pairs_round_{r}_cols")), Mathf.Max(1, I($"pairs_round_{r}_rows")));
        }

        /// <summary>Crystals for clearing round `round`: pairs_crystals_round, +1 from round pairs_crystals_bonus_from on.</summary>
        public static int Crystals(int round)
        {
            var from = I("pairs_crystals_bonus_from");
            return Mathf.Max(0, I("pairs_crystals_round")) + (from > 0 && round >= from ? 1 : 0);
        }
    }

    /// <summary>The memory game's records on the device: the most rounds cleared in one run and the crystals won in all.</summary>
    public static class PairsStats
    {
        private const string RecordKey = "minigame.pairs.record";
        private const string TotalKey = "minigame.pairs.crystals";

        public static int Record => PlayerPrefs.GetInt(RecordKey, 0);
        public static int PreviousRecord { get; private set; }
        public static bool LastWasRecord { get; private set; }

        public static void EndRun(int rounds)
        {
            PreviousRecord = Record;
            LastWasRecord = rounds > Record;
            if (LastWasRecord) Prefs.SetInt(RecordKey, rounds);
            PlayerPrefs.Save();
        }

        public static void AddCrystals(int n)
        {
            Prefs.SetInt(TotalKey, PlayerPrefs.GetInt(TotalKey, 0) + n);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Mini-game 4 «Найди пару» (the user, 2026-12-11; card daily-minigames.md, concept Pairs_C_Crown.png): cards with the
    /// sandbox's buildings (the level-1 icon on a colour by the building's kind) face down under the «Корона» back. Rounds
    /// grow (sizes from the sheet: 4x3, 4x4, 5x4...); each starts with every card face up for a few seconds (the peek),
    /// then they flip down in a wave. Two cards open at a time: a pair stays open (faded), a miss flips back. A heart is
    /// lost only for a FORGETFUL miss: the first card's twin had already been opened by the player this round (the peek
    /// does not count) and another card was opened. 5 hearts; a cleared round gives crystals at once and a heart back
    /// (cap 5); no hearts left ends the run. The whole game is UI (one canvas); the HUD follows the other mini-games.
    /// </summary>
    public class PairsGame : MonoBehaviour
    {
        public const string SceneName = "Pairs";
        public const string GameId = "pairs";

        [Tooltip("The buildings on the faces (their level-1 icons) and the colour of each one's kind.")]
        [SerializeField] private Sprite[] faces = new Sprite[0];
        [SerializeField] private Color[] faceColours = new Color[0];
        [SerializeField] private Sprite back, inner, frame, background;
        [SerializeField] private SettingsPanelController settingsPanel;
        [SerializeField] private string menuScene = "MainMenu";

        private class Card
        {
            public int Face;
            public RectTransform Root;
            public GameObject Back, FaceSide;
            public CanvasGroup Group;
            public bool Open, Done, Seen, Flipping;
        }

        private readonly List<Card> _cards = new List<Card>();
        private RectTransform _safe, _board, _peekBar, _peekFill, _chip, _menuButton;
        private Text _crystalsText, _roundText;
        private Image[] _hearts0;
        private GameObject _menu, _window;
        private readonly List<GameObject> _hidden = new List<GameObject>();
        private MiniTutorial _tutorial;
        private int _tutorialStep;
        private Card _tutA, _tutB;

        private int _round, _cleared, _hearts, _crystals;
        private Card _first;
        private bool _busy, _paused, _peeking;
        private float _peekLeft, _peekTotal, _chipPunch, _heartPunch;

        public bool Over { get; private set; }
        public int RoundsCleared => _cleared;
        public int Hearts => _hearts;
        public int RunCrystals => _crystals;

        private static string L(string key) => Localization.Get(key);

        // ------------------------------------------------------------------ the run

        private void Start()
        {
            Time.timeScale = 1f;
            _hearts = PairsRules.Hearts;
            BuildHud();
            _tutorial = MiniTutorial.Create(_safe);
            if (!MiniTutorial.Done(GameId)) _tutorialStep = 1;
            StartCoroutine(StartRound(1));
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private IEnumerator StartRound(int round)
        {
            _round = round;
            _busy = true;
            _first = null;
            foreach (var c in _cards) Destroy(c.Root.gameObject);
            _cards.Clear();

            var (cols, rows) = PairsRules.Size(round);
            var count = cols * rows / 2 * 2;
            var pairs = Mathf.Min(count / 2, Mathf.Max(1, faces.Length));
            count = pairs * 2;
            // the faces: distinct buildings, each twice, shuffled
            var pool = new List<int>();
            for (var i = 0; i < faces.Length; i++) pool.Add(i);
            Shuffle(pool);
            var deal = new List<int>();
            for (var i = 0; i < pairs; i++) { deal.Add(pool[i % pool.Count]); deal.Add(pool[i % pool.Count]); }
            Shuffle(deal);

            // the card size fits the board area (720 high canvas: under the round label, over the bottom edge)
            const float areaW = 760f, areaH = 560f, gap = 12f;
            var ch = Mathf.Min(170f, (areaH - gap * (rows - 1)) / rows, ((areaW - gap * (cols - 1)) / cols) / 0.89f);
            var cw = ch * 0.89f;
            // an odd field (3x3, 5x5) leaves its centre cell empty (the user's sizes, 2026-12-11)
            var skip = cols * rows % 2 == 1 ? rows / 2 * cols + cols / 2 : -1;
            for (int i = 0, cell = 0; i < count; i++, cell++)
            {
                if (cell == skip) cell++;
                var x = cell % cols;
                var y = cell / cols;
                var at = new Vector2((x - (cols - 1) / 2f) * (cw + gap), ((rows - 1) / 2f - y) * (ch + gap));
                _cards.Add(MakeCard(deal[i], at, new Vector2(cw, ch)));
            }
            _roundText.text = string.Format(L("#pairs_round_n"), round);
            DrawHud();

            // the peek: every card face up, then down in a wave
            foreach (var c in _cards) ShowSide(c, true);
            _peekTotal = _peekLeft = PairsRules.PeekSeconds + PairsRules.PeekPerCard * count;
            _peeking = true;
            _peekBar.gameObject.SetActive(true);
            while (_peekLeft > 0f)
            {
                _peekLeft -= Time.deltaTime;
                DrawPeek();
                yield return null;
            }
            _peeking = false;
            _peekBar.gameObject.SetActive(false);
            for (var i = 0; i < _cards.Count; i++)
            {
                StartCoroutine(Flip(_cards[i], false));
                yield return new WaitForSeconds(0.025f);
            }
            yield return new WaitForSeconds(PairsRules.FlipSeconds);
            _busy = false;
            if (_tutorialStep == 1) ShowTutorialStep();
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private Card MakeCard(int face, Vector2 at, Vector2 size)
        {
            var card = new Card { Face = face };
            card.Root = TdUi.Box(_board, "Card", new Vector2(0.5f, 0.5f), at, size);
            var catcher = card.Root.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
            card.Group = card.Root.gameObject.AddComponent<CanvasGroup>();
            var b = card.Root.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Tap(card));

            card.FaceSide = TdUi.Fill(card.Root, "Face").gameObject;
            var inr = Layer(card.FaceSide.transform, inner);
            inr.color = face < faceColours.Length ? faceColours[face] : Color.white;
            var icon = TdUi.Pic(card.FaceSide.transform, face < faces.Length ? faces[face] : null, Vector2.zero, new Vector2(size.x * 0.86f, size.x * 0.86f));
            icon.raycastTarget = false;
            Layer(card.FaceSide.transform, frame);
            card.Back = Layer(card.Root, back).gameObject;
            return card;
        }

        private static void ShowSide(Card c, bool open)
        {
            c.Open = open;
            c.FaceSide.SetActive(open);
            c.Back.SetActive(!open);
        }

        private IEnumerator Flip(Card c, bool open)
        {
            c.Flipping = true;
            var half = PairsRules.FlipSeconds / 2f;
            for (var t = 0f; t < half; t += Time.deltaTime)
            {
                c.Root.localScale = new Vector3(1f - t / half, 1f, 1f);
                yield return null;
            }
            ShowSide(c, open);
            for (var t = 0f; t < half; t += Time.deltaTime)
            {
                c.Root.localScale = new Vector3(t / half, 1f, 1f);
                yield return null;
            }
            c.Root.localScale = Vector3.one;
            c.Flipping = false;
        }

        private void Tap(Card c)
        {
            if (Over || _paused || _busy || _peeking || c.Open || c.Done || c.Flipping) return;
            // the tutorial takes only the shown card (the user, 2026-12-11: block the rest)
            if (_tutorialStep == 1 && c != _tutA) return;
            if (_tutorialStep == 2 && c != _tutB) return;
            StartCoroutine(Flip(c, true));
            if (_first == null)
            {
                _first = c;
                c.Seen = true;
                if (_tutorialStep == 1) { _tutorialStep = 2; ShowTutorialStep(); }
                return;
            }
            var a = _first;
            _first = null;
            // forgetful: a's twin had been opened before this turn and the player opened another card
            var forgetful = false;
            if (a.Face != c.Face)
                foreach (var o in _cards)
                    if (o != a && o.Face == a.Face && o.Seen) { forgetful = true; break; }
            c.Seen = true;
            StartCoroutine(Resolve(a, c, forgetful));
        }

        private IEnumerator Resolve(Card a, Card b, bool forgetful)
        {
            _busy = true;
            yield return new WaitForSeconds(PairsRules.FlipSeconds);
            if (a.Face == b.Face)
            {
                a.Done = b.Done = true;
                StartCoroutine(Found(a));
                StartCoroutine(Found(b));
                if (_tutorialStep == 2)
                {
                    _tutorialStep = 0;
                    _tutorial.Hide();
                    MiniTutorial.MarkDone(GameId);
                }
                _busy = false;
                var all = true;
                foreach (var c in _cards) if (!c.Done) { all = false; break; }
                if (all) StartCoroutine(RoundCleared());
                yield break;
            }
            if (forgetful) LoseHeart();
            yield return new WaitForSeconds(PairsRules.MissSeconds);
            if (Over) yield break;
            StartCoroutine(Flip(a, false));
            StartCoroutine(Flip(b, false));
            yield return new WaitForSeconds(PairsRules.FlipSeconds);
            _busy = false;
        }

        private static IEnumerator Found(Card c)
        {
            // a short pop, then faded
            for (var t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                c.Root.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t / 0.3f * Mathf.PI));
                yield return null;
            }
            c.Root.localScale = Vector3.one;
            c.Group.alpha = 0.55f;
        }

        private void LoseHeart()
        {
            if (_hearts <= 0) return;
            _hearts--;
            _heartPunch = 1f;
            DrawHud();
            if (_hearts <= 0) End();
        }

        private IEnumerator RoundCleared()
        {
            _busy = true;
            _cleared = _round;
            var gain = PairsRules.Crystals(_round) * DailyGameMenu.CrystalFactor;  // «Игра дня» x2
            if (gain > 0)
            {
                // the crystals on the account at once, as the other mini-games
                _crystals += gain;
                Wallet.UpgradeCrystals += gain;
                PairsStats.AddCrystals(gain);
                _chipPunch = 1f;
            }
            _hearts = Mathf.Min(PairsRules.Hearts, _hearts + PairsRules.HeartBack);
            DrawHud();
            yield return new WaitForSeconds(PairsRules.NextRoundSeconds);
            if (!Over) StartCoroutine(StartRound(_round + 1));
        }

        private void End()
        {
            if (Over) return;
            Over = true;
            PairsStats.EndRun(_cleared);
            StartCoroutine(EndLater());
        }

        private IEnumerator EndLater()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            if (_tutorial != null) _tutorial.Hide();
            var previous = PairsStats.PreviousRecord > 0 ? string.Format(L("#td_prev_record"), PairsStats.PreviousRecord) : null;
            _window = MiniGameEndCard.Show(_safe, L("#pairs_over"), PairsStats.LastWasRecord, string.Format(L("#pairs_rounds_n"), _cleared),
                previous, _crystals, "pairs_double", Double, BackToMenu);
            HideHud(_window.transform);
        }

        /// <summary>The end card's ad: the run's crystals once more.</summary>
        private void Double()
        {
            Wallet.UpgradeCrystals += _crystals;
            PairsStats.AddCrystals(_crystals);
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
                PairsStats.EndRun(_cleared);
            }
            BackToMenu();
        }

        // ------------------------------------------------------------------ the tutorial (one step: open the shown pair)

        private void ShowTutorialStep()
        {
            if (_tutorialStep == 1)
            {
                _tutA = _tutB = null;
                foreach (var c in _cards)
                {
                    if (c.Done || c.Open) continue;
                    foreach (var o in _cards)
                        if (o != c && !o.Done && !o.Open && o.Face == c.Face) { _tutA = c; _tutB = o; break; }
                    if (_tutA != null) break;
                }
                if (_tutA == null) { _tutorialStep = 0; return; }
            }
            var target = _tutorialStep == 1 ? _tutA : _tutB;
            var at = _tutorial.FromRect(target.Root);
            _tutorial.Step(L("#mtut_pairs_1"), null, at, target.Root.sizeDelta + new Vector2(22f, 22f), MiniTutorial.Gesture.Tap, default, null, true);
        }

        /// <summary>The «?» in the menu: the same step again on a pair still face down.</summary>
        private void ReplayTutorial()
        {
            if (_busy || _peeking || _first != null) return;
            _tutorialStep = 1;
            ShowTutorialStep();
        }

        // ------------------------------------------------------------------ HUD: menu top left, crystals top centre with the
        // round under it, five hearts top right (as the other mini-games)

        private void BuildHud()
        {
            var art = TdArt.Instance;
            _safe = TdUi.Canvas(transform, "PairsHud", 5);
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            bg.transform.SetParent(_safe.parent, false);
            bg.transform.SetAsFirstSibling();
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = background;
            bgImg.raycastTarget = false;
            if (background == null) bgImg.color = new Color(0.36f, 0.23f, 0.13f);
            var fitter = bg.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = background != null ? background.rect.width / background.rect.height : 16f / 9f;

            const float k = 2f / 3f;
            const float round = 108f * k, margin = 28f * k, rowY = -73.6f * k;
            var tl = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var tr = new Vector2(1f, 1f);
            var mid = new Vector2(0.5f, 0.5f);

            _board = TdUi.Box(_safe, "Board", mid, new Vector2(0f, -38f), new Vector2(760f, 560f));

            _menuButton = (RectTransform)Round(_safe, "MenuButton", art != null ? art.menuGlyph : null, tl, new Vector2(margin + round / 2f, rowY), round, ToggleMenu).transform;

            var chip = MissionSkin.Image(_safe, "Chip", "chip", top, mid, new Vector2(0f, rowY), new Vector2(150f, 50f));
            chip.raycastTarget = false;
            _chip = chip.rectTransform;
            var gem = TdUi.Pic(chip.transform, art != null ? art.crystal : null, new Vector2(-24f, 0f), new Vector2(38f, 38f));
            _crystalsText = TdUi.Label(chip.transform, "0", 26, HudSkins.Ink(HudInk.OnChip), new Vector2(14f, 0f), new Vector2(80f, 38f), TextAnchor.MiddleLeft, true);
            chip.gameObject.AddComponent<TdChipCentre>().Bind(gem.rectTransform, _crystalsText);
            _roundText = TdUi.Label(_safe, "", 26, TdUi.Cream, new Vector2(0f, rowY - 46f), new Vector2(300f, 34f), TextAnchor.MiddleCenter, true, TdUi.Ink, top);

            // the peek's countdown: a thin bar under the round label
            _peekBar = TdUi.Box(_safe, "PeekBar", top, new Vector2(0f, rowY - 74f), new Vector2(220f, 12f));
            _peekBar.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.09f, 0.05f);
            _peekFill = TdUi.Box(_peekBar, "Fill", new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(214f, 6f));
            _peekFill.pivot = new Vector2(0f, 0.5f);
            _peekFill.gameObject.AddComponent<Image>().color = new Color(1f, 0.84f, 0.35f);

            var hearts = TdUi.Box(_safe, "Hearts", tr, new Vector2(-margin - 140f, rowY), new Vector2(280f, 56f));
            _hearts0 = new Image[PairsRules.Hearts];
            for (var i = 0; i < _hearts0.Length; i++)
            {
                var h = TdUi.Pic(hearts, art != null ? art.heart : null, new Vector2((i - (_hearts0.Length - 1) / 2f) * 52f, 0f), new Vector2(46f, 46f));
                h.raycastTarget = false;
                _hearts0[i] = h;
            }
            DrawHud();
        }

        private void LateUpdate()
        {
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

        private void DrawPeek()
        {
            var t = _peekTotal > 0f ? Mathf.Clamp01(_peekLeft / _peekTotal) : 0f;
            _peekFill.sizeDelta = new Vector2(214f * t, 6f);
        }

        private static Image Layer(Transform parent, Sprite sprite)
        {
            var r = TdUi.Fill(parent, sprite != null ? sprite.name : "Layer");
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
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
                if (_tutorialStep == 0 && !Over) ReplayTutorial();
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
}
