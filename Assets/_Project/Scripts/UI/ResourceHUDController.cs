using System;
using CityBuilder.Citizens;
using CityBuilder.Resources;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>
    /// The always-on resource bar.
    ///
    /// It shows only the resources the settlement has actually met. A fixed chip per ResourceType
    /// worked while there were six of them; at fifteen -- three ores, three bars, four foods -- a
    /// full row is unreadable, and most of it is zeroes for things the player has not built the
    /// mine for yet. So a chip appears the first time its resource does, and then stays for the
    /// rest of the session even if the stock falls back to zero: a number that vanishes when you
    /// spend it all is worse than a zero, because the player cannot tell empty from missing.
    /// </summary>
    public class ResourceHUDController : MonoBehaviour
    {
        // Parallel arrays wired by SetupProject.BuildResourceHUD: resourceOrder[i] is drawn by
        // icons[i] and amountTexts[i]. Positions are decided here rather than at build time,
        // because which chips are on screen changes as the settlement grows.
        [SerializeField] private ResourceType[] resourceOrder;
        [SerializeField] private RectTransform[] icons;
        [SerializeField] private Text[] amountTexts;
        [SerializeField] private RectTransform populationIcon;
        /// <summary>
        /// The upgrade crystals' own chip, right after the coins (the user, 2026-11-02: the top bar
        /// is wood, stone, coins, crystals, food, people -- the rest only in the inventory).
        /// </summary>
        [SerializeField] private RectTransform crystalIcon;
        [SerializeField] private Text crystalText;
        [SerializeField] private RectTransform crystalBackground;
        private int _crystals = -1;
        [SerializeField] private Text populationText;
        /// <summary>
        /// The free hands, a small disc on the people's icon -- shown only when there are any (the
        /// user, 2026-10-28: «18/18 (18)» did not fit the pill and broke onto two lines).
        /// </summary>
        [SerializeField] private GameObject idleBadge;
        [SerializeField] private Text idleText;
        [SerializeField] private float barWidth = 1800f;

        // Optional pill behind each chip (the skin's resource chip). With them the chips are
        // packed from the left at their own width, like a row of tokens, instead of being spread
        // across the whole bar -- a settlement with three resources should not have three chips
        // half a screen apart. Index-aligned with resourceOrder.
        [SerializeField] private RectTransform[] chipBackgrounds;
        [SerializeField] private RectTransform populationBackground;
        [SerializeField] private float chipWidth = 190f;
        [SerializeField] private float chipGap = 10f;

        // The one plaque the chips sit on (the user's layout, 2026-10-14: one resource bar along
        // the top). Sized to the chips, not to the row, and the chips centred on it -- a young
        // settlement's three resources make a short bar in the middle, not three tokens at the
        // left end of a long empty one.
        [SerializeField] private RectTransform barBackground;
        [SerializeField] private float barPadding = 10f;

        // Where the packed chips start, measured from the row's left end; recomputed each layout.
        private float _packOffset;

        /// <summary>Which resources have ever been in the settlement's hands. Index-aligned with resourceOrder.</summary>
        private bool[] _seen;

        private void Start()
        {
            _seen = new bool[resourceOrder != null ? resourceOrder.Length : 0];

            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.OnResourceChanged += HandleResourceChanged;
                ResourceManager.Instance.OnInfiniteResourcesChanged += HandleInfiniteResourcesChanged;
                ResourceManager.Instance.OnCapacityChanged += Refresh;
            }
            if (CitizenManager.Instance != null) CitizenManager.Instance.OnPopulationChanged += Refresh;
            // PlayerPrefs behind it: read when it changes, not every frame
            Core.Wallet.UpgradeCrystalsChanged += OnCrystalsChanged;
            _crystals = Core.Wallet.UpgradeCrystals;
            Refresh();
            WireInfoTaps();
        }

        /// <summary>
        /// Every chip a button: a tap opens its note (ResourceInfoPopup; the user, 2026-11-20: «+4 в день»). The pill
        /// takes the tap; with no pills (a skin without them) the icon does.
        /// </summary>
        private void WireInfoTaps()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            // the icons and numbers over the pills let the tap through to them
            foreach (var t in amountTexts) if (t != null) t.raycastTarget = false;
            foreach (var r in icons) if (r != null && r.GetComponent<Graphic>() != null) r.GetComponent<Graphic>().raycastTarget = false;
            if (crystalText != null) crystalText.raycastTarget = false;
            if (populationText != null) populationText.raycastTarget = false;
            for (var i = 0; resourceOrder != null && i < resourceOrder.Length; i++)
                Tap(Background(i) ?? (i < icons.Length ? icons[i] : null), canvas, (int)resourceOrder[i], i < icons.Length ? icons[i] : null);
            Tap(crystalBackground ?? crystalIcon, canvas, ResourceFlow.CrystalsKey, crystalIcon);
            Tap(populationBackground ?? populationIcon, canvas, ResourceInfoPopup.PeopleKey, populationIcon);
        }

        private static void Tap(RectTransform target, Canvas canvas, int key, RectTransform icon)
        {
            if (target == null || canvas == null) return;
            var graphic = target.GetComponent<Graphic>();
            if (graphic == null) return;
            graphic.raycastTarget = true;
            var button = target.GetComponent<Button>() ?? target.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            // added while its group was not interactable (the tutorial hides the bar before the hall), the
            // Button tinted the pill at once to its grey half-alpha «disabled» colour and None kept it there
            // (the user, 2026-12-05: «зачем-то делаешь прозрачной кнопку под числом жителей»)
            graphic.canvasRenderer.SetColor(Color.white);
            var sprite = icon != null && icon.GetComponent<Image>() != null ? icon.GetComponent<Image>().sprite : null;
            button.onClick.AddListener(() => ResourceInfoPopup.Toggle(canvas, key, target, sprite));
        }

        /// <summary>A rotation, a resized window or a fold changes the row's width: lay the chips out again.</summary>
        // the food chip's warning (the user, 2026-11-10): red and pulsing while the town is short
        private int _foodSlot = -2;
        private Color _foodInk;
        private bool _warning;

        private void Update()
        {
            BlinkFull();
            if (_foodSlot == -2) _foodSlot = resourceOrder != null ? System.Array.IndexOf(resourceOrder, ResourceType.Food) : -1;
            if (_foodSlot < 0 || amountTexts == null || _foodSlot >= amountTexts.Length || amountTexts[_foodSlot] == null) return;
            var food = FoodConsumptionManager.Instance;
            var warn = food != null && food.Hungry;
            var text = amountTexts[_foodSlot];
            var icon = icons != null && _foodSlot < icons.Length ? icons[_foodSlot] : null;
            if (warn)
            {
                if (!_warning) _foodInk = text.color;
                var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (food.Starving ? 9f : 5f));
                text.color = Color.Lerp(new Color(0.75f, 0.1f, 0.05f), new Color(1f, 0.35f, 0.2f), pulse);
                if (icon != null) icon.localScale = Vector3.one * (1f + 0.15f * pulse);
            }
            else if (_warning)
            {
                text.color = _foodInk;
                if (icon != null) icon.localScale = Vector3.one;
            }
            _warning = warn;
        }

        // the sandbox's full stores (the user, 2026-11-17): «10/10» blinks red, and a notice per kind of store
        // (склад, кладовая, сокровищница) at most once per store_full_notice_sec
        private Color[] _fullInk;
        private bool[] _fullBlinking;
        private float _fullCheck;
        private readonly float[] _nextFullNotice = new float[5];

        /// <summary>Whether `type` sits at its ceiling in the sandbox's stores (something in hand and no room for more).</summary>
        public static bool IsFull(ResourceType type)
        {
            var resources = ResourceManager.Instance;
            if (resources == null || resources.InfiniteResources || !StoreLedger.Active || !StoreLedger.Keeps(type)) return false;
            var amount = resources.GetAmount(type);
            return amount > 0 && amount >= resources.GetCapacity(type);
        }

        private void BlinkFull()
        {
            if (resourceOrder == null || amountTexts == null) return;
            var count = Math.Min(resourceOrder.Length, amountTexts.Length);
            if (_fullInk == null || _fullInk.Length != count) { _fullInk = new Color[count]; _fullBlinking = new bool[count]; }
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            for (var i = 0; i < count; i++)
            {
                var text = amountTexts[i];
                if (text == null || i == _foodSlot && _warning) continue;
                var full = text.gameObject.activeInHierarchy && IsFull(resourceOrder[i]);
                if (full)
                {
                    if (!_fullBlinking[i]) _fullInk[i] = text.color;
                    text.color = Color.Lerp(new Color(0.8f, 0.1f, 0.05f), new Color(1f, 0.4f, 0.3f), pulse);
                }
                else if (_fullBlinking[i]) text.color = _fullInk[i];
                _fullBlinking[i] = full;
            }
            _fullCheck -= Time.unscaledDeltaTime;
            if (_fullCheck > 0f || !StoreLedger.Active) return;
            _fullCheck = 1f;
            NoticeFull();
        }

        private static readonly ResourceType[] AllTypes = (ResourceType[])Enum.GetValues(typeof(ResourceType));

        private void NoticeFull()
        {
            if (Time.timeScale <= 0f || Tutorial.TutorialMode.IsActive) return;
            var every = Core.BalanceConfig.Instance != null ? Core.BalanceConfig.Instance.StoreFullNoticeSeconds : 150f;
            foreach (var type in AllTypes)
            {
                if (!IsFull(type)) continue;
                var kind = (int)ResourceStorage.GroupOf(type);
                if (kind < 0 || kind >= _nextFullNotice.Length || Time.unscaledTime < _nextFullNotice[kind]) continue;
                _nextFullNotice[kind] = Time.unscaledTime + every;
                var group = ResourceStorage.GroupOf(type);
                var picture = group == ResourceStorageGroup.Food ? Buildings.BuildingIds.Granary
                    : group == ResourceStorageGroup.Valuables ? Buildings.BuildingIds.Treasury : Buildings.BuildingIds.Warehouse;
                Core.EventLogManager.Instance?.Post(Core.GameEvent.Nowhere(Core.Localization.Get("#store_full_" + group), Core.EventSeverity.Warning, Core.EventGlyph.Alert, picture));
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_seen != null) Refresh();
        }

        private void HandleResourceChanged(ResourceType type, int amount)
        {
            Refresh();
        }

        private void HandleInfiniteResourcesChanged(bool enabled)
        {
            Refresh();
        }

        private void Refresh()
        {
            // still subscribed while the scene unloads round it
            if (this == null) return;
            if (ResourceManager.Instance == null || resourceOrder == null || amountTexts == null) return;

            // The row stretches across the screen, so its width is the screen's, not a constant.
            var rowWidth = ((RectTransform)transform).rect.width;
            if (rowWidth > 0f) barWidth = rowWidth;

            var resources = ResourceManager.Instance;
            var infinite = resources.InfiniteResources;
            var count = Math.Min(resourceOrder.Length, amountTexts.Length);

            // Which chips belong on screen, and how many -- the slot width depends on the count,
            // so this has to be known before anything is positioned.
            var visible = 0;
            var run = Invasion.InvasionMode.IsActive;
            var below = Dungeon.DungeonMode.IsActive;
            for (var i = 0; i < count; i++)
            {
                if (resources.GetAmount(resourceOrder[i]) > 0) _seen[i] = true;
                // a run has wood, stone and gold (and people) and nothing else to show
                if (run && !Invasion.InvasionRules.IsRunResource(resourceOrder[i])) _seen[i] = false;
                // a dungeon: the coins and the crystals, nothing else (the user, 2026-11-01)
                if (below) _seen[i] = resourceOrder[i] == ResourceType.Coins;
                // the tutorial: the people alone (the user, 2026-11-05)
                if (Tutorial.TutorialMode.IsActive) _seen[i] = false;
                if (_seen[i]) visible++;
            }
            // the crystals always (a run has none); the people everywhere but a dungeon (no people there)
            var crystals = !run && !Tutorial.TutorialMode.IsActive && crystalIcon != null;
            if (crystals) visible++;
            if (!below) visible++;

            var slots = Mathf.Max(1, visible);
            var packed = HasBackgrounds;
            var slotWidth = packed
                ? Mathf.Min(chipWidth + chipGap, barWidth / slots)
                : barWidth / slots;
            var span = slotWidth * slots;
            _packOffset = packed ? (barWidth - span) * 0.5f : 0f;
            if (barBackground != null)
            {
                barBackground.anchoredPosition = Vector2.zero;
                barBackground.sizeDelta = new Vector2(Mathf.Min(barWidth, span - chipGap + barPadding * 2f), barBackground.sizeDelta.y);
            }
            var slot = 0;

            for (var i = 0; i < count; i++)
            {
                var shown = _seen[i];
                if (icons[i] != null) icons[i].gameObject.SetActive(shown);
                if (amountTexts[i] != null) amountTexts[i].gameObject.SetActive(shown);
                var background = Background(i);
                if (background != null) background.gameObject.SetActive(shown);
                if (!shown) continue;
                // the crystals before the food when there are no coins yet to follow
                if (crystals && !_crystalsPlaced && resourceOrder[i] == ResourceType.Food) PlaceCrystals(ref slot, slotWidth);

                // the text first: the chip centres the icon and the number together by its width
                if (amountTexts[i] != null)
                {
                    amountTexts[i].text = Format(
                        resources.GetAmount(resourceOrder[i]),
                        resources.GetCapacity(resourceOrder[i]),
                        infinite);
                }
                PlaceChip(icons[i], amountTexts[i], background, slot++, slotWidth);
                if (crystals && resourceOrder[i] == ResourceType.Coins) PlaceCrystals(ref slot, slotWidth);
            }
            if (crystals && !_crystalsPlaced) PlaceCrystals(ref slot, slotWidth);
            if (crystalIcon != null) crystalIcon.gameObject.SetActive(crystals);
            if (crystalText != null) crystalText.gameObject.SetActive(crystals);
            if (crystalBackground != null) crystalBackground.gameObject.SetActive(crystals);
            _crystalsPlaced = false;

            if (populationIcon != null) populationIcon.gameObject.SetActive(!below);
            if (populationText != null) populationText.gameObject.SetActive(!below);
            if (populationBackground != null) populationBackground.gameObject.SetActive(!below);
            if (below) return;
            if (populationText != null)
            {
                var people = CitizenManager.Instance;
                // the tutorial: out of its own fixed number, 5/5 at the end (the user, 2026-12-05; the hall and the hut
                // alone made it «5/2»)
                var cap = people == null ? 0 : Tutorial.TutorialMode.IsActive && Core.BalanceConfig.Instance != null
                    ? Core.BalanceConfig.Instance.TutorialPeopleCap : people.Capacity;
                populationText.text = people != null ? $"{people.TotalPopulation}/{cap}" : "0";
                var idle = people != null ? people.IdlePopulation : 0;
                if (idleBadge != null && idleBadge.activeSelf != idle > 0) idleBadge.SetActive(idle > 0);
                if (idleText != null && idle > 0)
                {
                    idleText.text = idle.ToString();
                    idleText.color = Color.white;   // the HUD's theme pass inks every label; this one sits on green
                }
            }
            PlaceChip(populationIcon, populationText, populationBackground, slot, slotWidth);
        }

        private bool _crystalsPlaced;

        private void PlaceCrystals(ref int slot, float slotWidth)
        {
            if (crystalText != null) crystalText.text = _crystals.ToString();
            PlaceChip(crystalIcon, crystalText, crystalBackground, slot++, slotWidth, iconRight: true);
            _crystalsPlaced = true;
        }

        // the chip redrawn as the count changes: it used to wait for the next coin to move, so a
        // crystal taken did not always show (the user, 2026-11-02)
        private void OnCrystalsChanged()
        {
            var was = _crystals;
            _crystals = Core.Wallet.UpgradeCrystals;
            if (was >= 0 && was != _crystals) Refresh();
        }

        private void OnDestroy()
        {
            Core.Wallet.UpgradeCrystalsChanged -= OnCrystalsChanged;
        }

        /// <summary>Icon then number, centred in the slot -- the same proportions the bar was built with, now applied to however many chips are on screen.</summary>
        private const float IconTextGap = 8f;
        private const float PillInset = 10f;

        private void PlaceChip(RectTransform icon, Text amount, RectTransform background, int slot, float slotWidth, bool iconRight = false)
        {
            var center = -barWidth * 0.5f + _packOffset + slotWidth * (slot + 0.5f);

            if (background != null)
            {
                // A pill: the icon and the number together in its middle (the user, 2026-10-25: they
                // stood at the left end with the right half empty); a long number takes the pill's width.
                var width = slotWidth - chipGap;
                background.anchoredPosition = new Vector2(center, 0f);
                background.sizeDelta = new Vector2(width, background.sizeDelta.y);
                var iconWidth = icon != null ? icon.sizeDelta.x + IconTextGap : 0f;
                var maxText = width - iconWidth - 2f * PillInset;
                var textWidth = amount != null ? Mathf.Min(maxText, amount.preferredWidth + 2f) : 0f;
                var groupLeft = center - (iconWidth + textWidth) * 0.5f;
                // crystals: the number LEFT, the icon RIGHT (the user, 2026-11-11: the rule for the whole game)
                if (icon != null)
                    icon.anchoredPosition = new Vector2(iconRight ? groupLeft + textWidth + IconTextGap + icon.sizeDelta.x * 0.5f
                                                                  : groupLeft + icon.sizeDelta.x * 0.5f, 0f);
                if (amount != null)
                {
                    var rect = amount.GetComponent<RectTransform>();
                    rect.anchoredPosition = new Vector2(iconRight ? groupLeft + textWidth * 0.5f : groupLeft + iconWidth + textWidth * 0.5f, 0f);
                    rect.sizeDelta = new Vector2(textWidth, rect.sizeDelta.y);
                }
                return;
            }

            if (icon != null) icon.anchoredPosition = new Vector2(center - slotWidth * 0.22f, 0f);
            if (amount != null)
            {
                var rect = amount.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(center + slotWidth * 0.14f, 0f);
                rect.sizeDelta = new Vector2(slotWidth * 0.6f, 50f);
            }
        }

        private bool HasBackgrounds => chipBackgrounds != null && chipBackgrounds.Length > 0;

        private RectTransform Background(int index)
        {
            return chipBackgrounds != null && index < chipBackgrounds.Length ? chipBackgrounds[index] : null;
        }

        /// <summary>
        /// What one resource reads as in the top bar: the amount, and «amount/room» only once the store is FULL (the
        /// user, 2026-11-17: the ceiling shown from 80 % read as always there). Public and static so the rule itself is
        /// covered by an EditMode test without a canvas; the inventory uses it too.
        /// </summary>
        public static string Format(int amount, int capacity, bool infinite)
        {
            if (infinite) return "∞";
            if (capacity == int.MaxValue) return amount.ToString();
            return amount >= capacity ? $"{amount}/{capacity}" : amount.ToString();
        }
    }
}
