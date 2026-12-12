using CityBuilder.Campaign;
using CityBuilder.Core;
using CityBuilder.Shop;
using CityBuilder.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The mini-games' way in from the menu: the modes screen's «Мини-игры» banner calls PlayFromModes, which opens the
    /// picker SCREEN (the user, 2026-12-12, concept Picker_A + «Игра дня» variant 1): four game cards in a row, each with
    /// its picture, name, record and «Играть ⚡1»; the energy and its timer on top. «Играть» -> the energy, the loading
    /// screen and the game; without energy the «Нет энергии» window (the timer, +td_energy_ad for an ad). Today's game
    /// wears a gold frame and the plate «Игра дня ×N»: its crystals are multiplied by minigame_today_crystals.
    /// </summary>
    public class DailyGameMenu : MonoBehaviour
    {
        public const string SceneName = "TowerDefense";

        // ---------------------------------------------------------------- the game of the day (the user, 2026-12-11, picker А)

        /// <summary>The mini-games in turn order; the banner plays today's one, they change at local midnight.</summary>
        private static readonly (string scene, string nameKey, string id)[] Games =
        {
            (SceneName, "#td_name", "td"),
            (Match3Game.SceneName, "#match_name", "m3"),
            (SeaRunGame.SceneName, "#searun_name", "sea"),
            (PairsGame.SceneName, "#pairs_name", "pairs"),
        };

        private static int TodayIndex => (int)(System.DateTime.Now.Date.Ticks / System.TimeSpan.TicksPerDay % Games.Length);

        /// <summary>The game the last «Играть» started (the end card's «Ещё раз» plays it again).</summary>
        private static int _lastIndex;

        /// <summary>The running game is today's: its crystals count minigame_today_crystals times (the user, 2026-12-12).</summary>
        private static bool _runIsToday;

        /// <summary>What a crystal the mini-game pays is worth now: minigame_today_crystals in today's game, else 1.</summary>
        public static int CrystalFactor => _runIsToday ? TodayFactor : 1;

        private static int TodayFactor => Mathf.Max(1, Mathf.RoundToInt(BalanceConfig.Instance != null ? BalanceConfig.Instance.Td("minigame_today_crystals") : 1f));

        /// <summary>Today's game's name, for the banner's «Сегодня: …».</summary>
        public static string TodayName => Localization.Get(Games[TodayIndex].nameKey);

        private GameObject _window;
        private float _refreshAt;

        private void Update()
        {
            if (_window != null && Time.unscaledTime >= _refreshAt)
            {
                _refreshAt = Time.unscaledTime + 0.5f;
                RefreshEnergyWindow();
            }
            if (_picker == null) return;
            var unlimited = TdEnergy.Unlimited;
            _energyText.text = unlimited ? "∞" : $"{TdEnergy.Current}/{TdEnergy.Max}";
            _timerText.text = unlimited
                ? string.Format(Localization.Get("#minigames_pass_left"), TdEnergy.Clock(TdEnergy.PassSecondsLeft))
                : TdEnergy.Full ? "" : string.Format(Localization.Get("#minigames_next"), TdEnergy.Clock(TdEnergy.SecondsToNext));
            _crystalText.text = TdUi.Number(Wallet.UpgradeCrystals);
            if (_todayGlow != null) _todayGlow.color = new Color(1f, 0.84f, 0.3f, 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f));
        }

        private void CloseWindow()
        {
            if (_window != null) Destroy(_window);
            _window = null;
            _energyStatus = null;
            _adsLeft = null;
            _adButton = null;
            _buyButtons.Clear();
            Store.Granted -= OnGranted;
        }

        private Transform Layer()
        {
            // the windows go on a canvas of their own above the menu
            var safe = TdUi.Canvas(null, "DailyGameWindow", 50);
            return safe;
        }

        private static DailyGameMenu _live;

        /// <summary>The modes screen's «Мини-игры» banner, «Играть»: the picker screen (the user, 2026-12-12).</summary>
        public static void PlayFromModes()
        {
            if (_live == null) _live = new GameObject("MiniGamesMenu").AddComponent<DailyGameMenu>();
            _live.OpenPicker();
        }

        /// <summary>The end card's «Ещё раз»: the same game once more (energy as usual).</summary>
        public static void PlayAgain()
        {
            if (_live == null) _live = new GameObject("MiniGamesMenu").AddComponent<DailyGameMenu>();
            _live.Play(_lastIndex);
        }

        private void Play(int index)
        {
            var game = Games[index];
            // a game's first run (its tutorial) costs no energy (the user, 2026-12-11)
            if (MiniTutorial.Done(game.id) && !TdEnergy.Spend())
            {
                OpenEnergy(index);
                return;
            }
            _lastIndex = index;
            _runIsToday = index == TodayIndex;
            GameAnalytics.Log("minigame_start", "game", game.id);
            ClosePicker();
            CloseWindow();
            LoadingScreen.Load(game.scene, true, TdRules.LoadingSeconds);
        }

        /// <summary>
        /// The «Энергия» window (the user, 2026-12-12, concept Energy_A): the unlimited passes on top (big, gold, the last
        /// one «Выгоднее всего»), the energy packs below, the ad row (td_energy_ad_per_day a day) at the bottom and an
        /// underlined «Закрыть» under it (no cross). `index` >= 0: opened by «Играть» without energy -- after an ad or a
        /// purchase that game starts at once; -1: the picker's «+».
        /// </summary>
        private void OpenEnergy(int index)
        {
            CloseWindow();
            var art = TdArt.Instance;
            var layer = Layer();
            var size = new Vector2(680f, 600f);
            var panel = TdUi.Window(layer, Localization.Get("#minigames_energy"), size, out _);
            _window = layer.root.gameObject;
            _energyIndex = index;
            _energyStatus = TdUi.Label(panel, "", 20, TdUi.Ink, new Vector2(0f, 230f), new Vector2(600f, 28f), TextAnchor.MiddleCenter, true);

            // the unlimited passes
            TdUi.Label(panel, Localization.Get("#energy_pass_title"), 24, TdUi.Ink, new Vector2(0f, 202f), new Vector2(600f, 32f), TextAnchor.MiddleCenter, true);
            for (var i = 0; i < EnergyProducts.Passes; i++)
            {
                var at = new Vector2((i - 1) * 205f, 80f);
                var best = i == EnergyProducts.Passes - 1;
                var card = MissionSkin.Image(panel, "Pass" + i, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(190f, 168f));
                card.color = best ? new Color(1f, 0.82f, 0.4f) : new Color(1f, 0.9f, 0.6f);
                card.raycastTarget = false;
                TdUi.Pic(card.transform, art != null ? art.bolt : null, new Vector2(-22f, 46f), new Vector2(44f, 44f)).raycastTarget = false;
                TdUi.Label(card.transform, "∞", 44, new Color(1f, 0.82f, 0.2f), new Vector2(24f, 46f), new Vector2(60f, 50f), TextAnchor.MiddleCenter, true, TdUi.Ink);
                TdUi.Label(card.transform, Localization.Get("#energy_pass_" + (i + 1)), 28, TdUi.Ink, new Vector2(0f, 2f), new Vector2(180f, 36f), TextAnchor.MiddleCenter, true);
                BuyButton(card.transform, EnergyProducts.PassId(i), new Vector2(0f, -50f), new Vector2(150f, 50f));
                if (!best) continue;
                var ribbon = TdUi.Box(card.transform, "Best", new Vector2(0.5f, 1f), new Vector2(0f, 2f), new Vector2(164f, 28f));
                ribbon.gameObject.AddComponent<Image>().color = new Color(0.77f, 0.16f, 0.14f);
                TdUi.Label(ribbon, Localization.Get("#energy_best"), 16, new Color(1f, 0.93f, 0.59f), new Vector2(0f, 1f), new Vector2(164f, 26f), TextAnchor.MiddleCenter, true, TdUi.RedInk);
            }

            // the packs
            TdUi.Label(panel, Localization.Get("#energy_packs"), 22, TdUi.Ink, new Vector2(0f, -20f), new Vector2(600f, 30f), TextAnchor.MiddleCenter, true);
            for (var i = 0; i < EnergyProducts.Packs; i++)
            {
                var at = new Vector2((i - (EnergyProducts.Packs - 1) / 2f) * 210f, -94f);
                var card = MissionSkin.Image(panel, "Pack" + i, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(190f, 108f));
                card.raycastTarget = false;
                TdUi.Pic(card.transform, art != null ? art.bolt : null, new Vector2(-40f, 22f), new Vector2(38f, 38f)).raycastTarget = false;
                TdUi.Label(card.transform, "×" + EnergyProducts.PackAmount(i), 28, TdUi.Ink, new Vector2(18f, 22f), new Vector2(90f, 36f), TextAnchor.MiddleCenter, true);
                BuyButton(card.transform, EnergyProducts.PackId(i), new Vector2(0f, -24f), new Vector2(140f, 44f));
                // the bigger pack's tag: how much more energy a dollar buys than in the first one, to the nearest 5 %
                var bonus = PackBonusPercent(i);
                if (bonus < 5) continue;
                var tag = TdUi.Box(card.transform, "Bonus", new Vector2(1f, 1f), new Vector2(-34f, 4f), new Vector2(76f, 26f));
                tag.gameObject.AddComponent<Image>().color = new Color(0.77f, 0.16f, 0.14f);
                TdUi.Label(tag, "+" + bonus + "%", 17, new Color(1f, 0.93f, 0.59f), new Vector2(0f, 1f), new Vector2(76f, 24f), TextAnchor.MiddleCenter, true, TdUi.RedInk);
            }

            // the ad row
            var row = MissionSkin.Image(panel, "AdRow", "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -192f), new Vector2(540f, 70f));
            row.raycastTarget = false;
            TdUi.Pic(row.transform, art != null ? art.bolt : null, new Vector2(-236f, 0f), new Vector2(36f, 36f)).raycastTarget = false;
            TdUi.Label(row.transform, Localization.Get("#energy_ad"), 20, TdUi.Ink, new Vector2(-90f, 11f), new Vector2(260f, 26f), TextAnchor.MiddleLeft, true);
            _adsLeft = TdUi.Label(row.transform, "", 15, new Color(0.47f, 0.31f, 0.16f), new Vector2(-90f, -13f), new Vector2(260f, 22f), TextAnchor.MiddleLeft, false);
            Button ad = null;
            ad = TdUi.Green(row.transform, Localization.Get("#minigames_watch"), new Vector2(178f, 0f), new Vector2(160f, 54f), 20, () =>
            {
                ad.interactable = false;
                var shown = RewardedAds.Show("td_energy", ok =>
                {
                    if (ok)
                    {
                        TdEnergy.TakeAd();
                        AfterEnergy();
                    }
                    RefreshEnergyWindow();
                });
                if (!shown) RefreshEnergyWindow();
            });
            ad.transform.Find("Label").GetComponent<RectTransform>().anchoredPosition = new Vector2(14f, 3f);
            TdUi.Pic(ad.transform, art != null ? art.play : null, new Vector2(-56f, 3f), new Vector2(30f, 30f)).raycastTarget = false;
            _adButton = ad;

            // «Закрыть»: underlined text under the content (the user, 2026-12-12: no cross, room below it)
            var close = TdUi.Label(panel, Localization.Get("#energy_close"), 22, new Color(0.47f, 0.31f, 0.16f), new Vector2(0f, -258f), new Vector2(200f, 32f), TextAnchor.MiddleCenter, true);
            close.raycastTarget = true;
            var line = TdUi.Box(close.transform, "Underline", new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(Mathf.Max(60f, close.preferredWidth), 2f));
            line.gameObject.AddComponent<Image>().color = close.color;
            line.GetComponent<Image>().raycastTarget = false;
            close.gameObject.AddComponent<Button>().onClick.AddListener(CloseWindow);

            Store.Granted += OnGranted;
            RefreshEnergyWindow();
        }

        private static int PackBonusPercent(int i)
        {
            float PerUsd(int k) => EnergyProducts.PackAmount(k) / Mathf.Max(0.01f, EnergyProducts.Usd(EnergyProducts.PackId(k)));
            if (i == 0) return 0;
            return Mathf.RoundToInt((PerUsd(i) / PerUsd(0) - 1f) * 20f) * 5;
        }

        private int _energyIndex = -1;
        private Text _energyStatus, _adsLeft;
        private Button _adButton;
        private readonly System.Collections.Generic.List<(Button button, string id)> _buyButtons = new System.Collections.Generic.List<(Button, string)>();

        private void BuyButton(Transform parent, string id, Vector2 at, Vector2 size)
        {
            var b = TdUi.Green(parent, Store.PriceText(id), at, size, 22, () =>
            {
                if (Store.Buy(id)) GameAnalytics.Log("minigame_energy_buy", "item", id);
            });
            _buyButtons.Add((b, id));
        }

        private void OnGranted(string id)
        {
            if (!EnergyProducts.Is(id)) return;
            AfterEnergy();
            RefreshEnergyWindow();
        }

        /// <summary>Energy came (an ad, a purchase): opened by «Играть» -> that game at once; else the picker redraws.</summary>
        private void AfterEnergy()
        {
            if (_energyIndex >= 0 && TdEnergy.CanPlay)
            {
                var index = _energyIndex;
                CloseWindow();
                Play(index);
                return;
            }
            if (_picker != null) OpenPicker();
        }

        private void RefreshEnergyWindow()
        {
            if (_window == null || _energyStatus == null) return;
            _energyStatus.text = TdEnergy.Unlimited
                ? string.Format(Localization.Get("#minigames_pass_left"), TdEnergy.Clock(TdEnergy.PassSecondsLeft))
                : TdEnergy.Current >= TdEnergy.Max
                    ? $"{TdEnergy.Current}/{TdEnergy.Max}"
                    : string.Format(Localization.Get("#energy_status"), TdEnergy.Current, TdEnergy.Max, TdEnergy.Clock(TdEnergy.SecondsToNext));
            var left = TdEnergy.AdsLeftToday;
            _adsLeft.text = left > 0 ? string.Format(Localization.Get("#energy_ads_left"), left) : Localization.Get("#energy_ads_none");
            if (_adButton != null) _adButton.interactable = left > 0 && RewardedAds.IsReady;
            foreach (var (button, id) in _buyButtons)
                if (button != null) button.interactable = Store.CanBuy(id);
        }

        private void OnDestroy()
        {
            CloseWindow();
            ClosePicker();
        }

        // ---------------------------------------------------------------- the picker screen (the user, 2026-12-12)

        private GameObject _picker;
        private Text _energyText, _timerText, _crystalText;
        private Image _todayGlow;

        private void ClosePicker()
        {
            if (_picker != null) Destroy(_picker);
            _picker = null;
            _todayGlow = null;
        }

        private void OpenPicker()
        {
            ClosePicker();
            var art = TdArt.Instance;
            var safe = TdUi.Canvas(null, "MiniGamesPicker", 40);
            _picker = safe.root.gameObject;
            var top = new Vector2(0.5f, 1f);
            var mid = new Vector2(0.5f, 0.5f);

            // a dark veil over the modes screen; it takes every tap so nothing behind reacts
            var veil = TdUi.Fill(safe.root, "Veil");
            veil.SetAsFirstSibling();
            var veilImg = veil.gameObject.AddComponent<Image>();
            veilImg.color = new Color(0.07f, 0.04f, 0.02f, 0.84f);
            veilImg.raycastTarget = true;

            // back (top left), the energy pill with «+» (top centre) and its timer, the crystals (top right)
            var back = RoundGlyph(safe, art != null ? art.back : null, new Vector2(0f, 1f), new Vector2(64f, -52f), 84f, ClosePicker);
            back.name = "Back";
            var pill = MissionSkin.Image(safe, "Energy", "chip", top, mid, new Vector2(0f, -46f), new Vector2(230f, 58f));
            pill.raycastTarget = false;
            var bolt = TdUi.Pic(pill.transform, art != null ? art.bolt : null, new Vector2(-82f, 0f), new Vector2(42f, 42f));
            bolt.raycastTarget = false;
            _energyText = TdUi.Label(pill.transform, "", 30, HudSkins.Ink(HudInk.OnChip), new Vector2(-8f, 0f), new Vector2(110f, 44f), TextAnchor.MiddleCenter, true);
            var plus = TdUi.Round(pill.transform, mid, new Vector2(84f, 0f), 50f, new Color(0.35f, 0.72f, 0.25f), () => OpenEnergy(-1));
            TdUi.Label(plus.transform, "+", 36, Color.white, new Vector2(0f, 3f), new Vector2(50f, 50f), TextAnchor.MiddleCenter, true, TdUi.GreenInk);
            _timerText = TdUi.Label(safe, "", 20, TdUi.Cream, new Vector2(0f, -92f), new Vector2(320f, 28f), TextAnchor.MiddleCenter, true, TdUi.Ink, top);
            var chip = MissionSkin.Image(safe, "Crystals", "chip", new Vector2(1f, 1f), mid, new Vector2(-110f, -46f), new Vector2(170f, 54f));
            chip.raycastTarget = false;
            TdUi.Pic(chip.transform, art != null ? art.crystal : null, new Vector2(-50f, 0f), new Vector2(40f, 40f)).raycastTarget = false;
            _crystalText = TdUi.Label(chip.transform, "", 28, HudSkins.Ink(HudInk.OnChip), new Vector2(18f, 0f), new Vector2(110f, 40f), TextAnchor.MiddleCenter, true);

            // the red band with the title
            var band = TdUi.Pic(safe, art != null ? art.band : null, new Vector2(0f, -136f), new Vector2(420f, 84f), top);
            band.preserveAspect = false;
            band.raycastTarget = false;
            TdUi.Label(band.transform, Localization.Get("#minigames_title"), 34, new Color(1f, 0.94f, 0.78f), new Vector2(0f, 6f), new Vector2(400f, 50f), TextAnchor.MiddleCenter, true, TdUi.RedInk);

            // four cards in a row
            const float cw = 262f, ch = 404f, gap = 22f;
            var row = TdUi.Box(safe, "Cards", mid, new Vector2(0f, -78f), new Vector2(Games.Length * cw + (Games.Length - 1) * gap, ch));
            var today = TodayIndex;
            for (var i = 0; i < Games.Length; i++)
                Card(row, i, new Vector2((i - (Games.Length - 1) / 2f) * (cw + gap), 0f), new Vector2(cw, ch), i == today);
            Update();
        }

        private void Card(RectTransform row, int index, Vector2 at, Vector2 size, bool today)
        {
            var art = TdArt.Instance;
            var game = Games[index];
            var mid = new Vector2(0.5f, 0.5f);
            if (today)
            {
                // the gold frame (variant 1): a glowing gold panel just behind the card, breathing in Update
                _todayGlow = MissionSkin.Image(row, "TodayGlow", "panel", mid, mid, at, size + new Vector2(22f, 22f));
                _todayGlow.raycastTarget = false;
            }
            var card = MissionSkin.Image(row, "Card_" + game.id, "panel", mid, mid, at, size);
            card.raycastTarget = true;
            var picAt = new Vector2(0f, size.y / 2f - 16f - 102f);
            var frame = TdUi.Box(card.transform, "PicFrame", mid, picAt, new Vector2(size.x - 22f, 210f));
            frame.gameObject.AddComponent<Image>().color = today ? new Color(0.91f, 0.67f, 0.16f) : TdUi.WoodDark;
            var cards = art != null ? art.gameCards : null;
            var pic = TdUi.Pic(card.transform, cards != null && index < cards.Length ? cards[index] : null, picAt, new Vector2(size.x - 30f, 202f));
            pic.preserveAspect = false;
            pic.raycastTarget = false;
            if (today)
            {
                var plate = TdUi.Pill(card.transform, picAt + new Vector2(0f, -80f), new Vector2(200f, 38f));
                plate.color = new Color(0.98f, 0.8f, 0.3f);
                plate.raycastTarget = false;
                TdUi.Label(plate.transform, string.Format(Localization.Get("#minigames_today"), TodayFactor), 20, Color.white,
                    new Vector2(0f, 1f), new Vector2(200f, 34f), TextAnchor.MiddleCenter, true, new Color(0.47f, 0.27f, 0.04f));
            }
            TdUi.Label(card.transform, Localization.Get(game.nameKey), 25, TdUi.Ink, new Vector2(0f, -36f), new Vector2(size.x - 16f, 34f), TextAnchor.MiddleCenter, true);
            TdUi.Label(card.transform, RecordLine(game.id), 17, new Color(0.47f, 0.31f, 0.16f), new Vector2(0f, -68f), new Vector2(size.x - 16f, 26f), TextAnchor.MiddleCenter, false);

            var free = !MiniTutorial.Done(game.id);
            var play = TdUi.Green(card.transform, Localization.Get("#minigames_play"), new Vector2(0f, -size.y / 2f + 52f), new Vector2(size.x - 50f, 64f), 28, () => Play(index));
            if (free || TdEnergy.RunCost <= 0 || TdEnergy.Unlimited) return;
            // «Играть ⚡1»: the word moves left, the bolt and the cost sit on the right
            play.transform.Find("Label").GetComponent<RectTransform>().anchoredPosition = new Vector2(-24f, 3f);
            TdUi.Pic(play.transform, art != null ? art.bolt : null, new Vector2(54f, 3f), new Vector2(30f, 30f)).raycastTarget = false;
            TdUi.Label(play.transform, TdEnergy.RunCost.ToString(), 24, Color.white, new Vector2(80f, 4f), new Vector2(30f, 40f), TextAnchor.MiddleCenter, true, TdUi.GreenInk);
        }

        /// <summary>«Рекорд: …» for a card (each game keeps its own record); none yet -> «Рекорда пока нет».</summary>
        private static string RecordLine(string id)
        {
            var (record, key) = id switch
            {
                "td" => (TdStats.Record, "#minigames_rec_td"),
                "m3" => (MatchStats.Record, "#minigames_rec_m3"),
                "sea" => (SeaRunStats.Record, "#minigames_rec_sea"),
                _ => (PairsStats.Record, "#minigames_rec_pairs"),
            };
            return record > 0 ? string.Format(Localization.Get(key), TdUi.Number(record)) : Localization.Get("#minigames_no_record");
        }

        private static Button RoundGlyph(Transform parent, Sprite glyph, Vector2 anchor, Vector2 at, float size, System.Action onClick)
        {
            var img = MissionSkin.Image(parent, "Round", "round_main", anchor, new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            img.type = Image.Type.Simple;
            img.raycastTarget = true;
            var icon = TdUi.Pic(img.transform, glyph, new Vector2(0f, 2f), new Vector2(size * 0.56f, size * 0.56f));
            icon.color = HudSkins.Ink(HudInk.OnMain);
            icon.raycastTarget = false;
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            return b;
        }
    }

    /// <summary>A plain white circle sprite made once in code (the red dot).</summary>
    public static class MiniGamesSprites
    {
        private static Sprite _circle;
        public static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - d)));
                }
                tex.Apply();
                return _circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            }
        }
    }
}
