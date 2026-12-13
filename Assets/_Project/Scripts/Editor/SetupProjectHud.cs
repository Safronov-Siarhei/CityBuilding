using CityBuilder.Buildings;
using CityBuilder.Combat;
using CityBuilder.Core;
using CityBuilder.Resources;
using CityBuilder.Saving;
using CityBuilder.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.EditorTools
{
    /// <summary>
    /// The HUD after the user's layout sketch (2026-10-14): pictures instead of words, and each
    /// piece on the edge it belongs to --
    ///
    ///   top-left      the menu (save, settings, main menu), which pauses the game, the
    ///                 citizens button under it, and the inventory (a sack) under that;
    ///   top-centre    one resource bar, the day under it;
    ///   top-right     happiness as a round number (tap for the breakdown), then migration, army;
    ///   left          the event feed;
    ///   bottom-left   the minimap;
    ///   bottom-centre the build menu -- swapped for cancel/rotate/confirm while placing;
    ///   bottom-right  the tax: minus, "Налог: N%" in words, plus.
    ///
    /// Everything here is anchored to its own corner or edge directly, so nothing needs
    /// SetupProjectLayout's centre-to-corner pinning.
    /// </summary>
    public static partial class SetupProject
    {
        private const float HudMargin = 28f;
        private const float RoundButton = 108f;
        private const float MenuButtonTop = -HudMargin * 0.7f;
        private const float WorkforceButtonSize = 96f;
        private const float WorkforceButtonTop = MenuButtonTop - RoundButton - 18f;
        /// <summary>The inventory's round button, under the citizens button (the user, 2026-10-25).</summary>
        private const float InventoryButtonTop = WorkforceButtonTop - WorkforceButtonSize - 18f;
        /// <summary>Where the left column under the menu, the citizens, the inventory and the shop (with its timer, 24) frees up -- the event feed starts here.</summary>
        private const float LeftColumnTop = ShopButtonTop - WorkforceButtonSize - 20f - 24f;

        /// <summary>One of Tools/ui/make_hud_glyphs.py's white silhouettes, or null if it was never drawn.</summary>
        private static Sprite HudGlyph(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.GlyphsFolder}/Hud_{name}.png");
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>
        /// A round button with a picture on it and no words, drawn by the HUD's look (`role`, see
        /// Tools/ui/make_hud_skins.py); the white glyph takes the look's ink for that role.
        /// </summary>
        private static Button CreateGlyphButton(Transform parent, string name, string role, HudInk ink, string glyph, Sprite fallback, float size, float glyphScale = 0.56f)
        {
            var image = HudImage(parent, name, role, new Vector2(size, size), sliced: false);
            var button = image.gameObject.AddComponent<Button>();

            var icon = CreateImage(image.transform, "Icon", Color.white);
            icon.sprite = HudGlyph(glyph) ?? fallback;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (ink != HudInk.Keep) SkinInk(icon, ink);
            var iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, 3f);
            iconRect.sizeDelta = new Vector2(size * glyphScale, size * glyphScale);
            return button;
        }

        // ---------------------------------------------------------------- top-left: the menu

        /// <summary>
        /// The menu button and what it opens: a dim layer over the paused game with three round
        /// entries down from the button -- save, settings, home. Tapping the dim layer closes it.
        /// The save dialog and the settings card are the existing ones, opened over the menu.
        /// </summary>
        private static void BuildGameMenu(Transform uiRoot, Sprite panelSprite, HudHider hud, GameSaveController saveController,
            SaveDialogController saveDialog, GameObject saveDialogRoot)
        {
            var menuButton = CreateGlyphButton(uiRoot, "MenuButton", "round_main", HudInk.OnMain, "Menu", null, RoundButton);
            Anchor(menuButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(HudMargin, MenuButtonTop), new Vector2(RoundButton, RoundButton));

            var root = new GameObject("GameMenu", typeof(RectTransform));
            root.transform.SetParent(uiRoot, false);
            StretchFull((RectTransform)root.transform);
            root.AddComponent<HudOverlay>();

            var backdrop = CreateImage(root.transform, "Backdrop", new Color(0f, 0f, 0f, 0.45f));
            StretchBleed(backdrop.rectTransform);
            var backdropButton = backdrop.gameObject.AddComponent<Button>();
            backdropButton.transition = Selectable.Transition.None;

            // The menu's own button again, on top of the dim layer, so the same spot closes it.
            var closeButton = CreateGlyphButton(root.transform, "MenuCloseButton", "round_main", HudInk.OnMain, "Menu", null, RoundButton);
            Anchor(closeButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(HudMargin, MenuButtonTop), new Vector2(RoundButton, RoundButton));

            // «Настройки мира» under «Сохранить» (the user, 2026-11-17; a sandbox world only -- GameMenuController.LayEntries)
            var entries = new[] { ("SaveEntry", "Save"), ("WorldEntry", "World"), ("SettingsEntry", "Settings"), ("MainMenuEntry", "Home") };
            var buttons = new Button[entries.Length];
            for (var i = 0; i < entries.Length; i++)
            {
                buttons[i] = CreateGlyphButton(root.transform, entries[i].Item1, "round_alt", HudInk.OnAlt, entries[i].Item2, null, 96f);
                Anchor(buttons[i].GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(HudMargin + (RoundButton - 96f) * 0.5f, MenuButtonTop - RoundButton - 18f - i * 112f), new Vector2(96f, 96f));
            }

            // the archipelago's code at the menu's foot; a tap copies it
            var codePlaque = CreateImage(root.transform, "MapCode", Color.white);
            codePlaque.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.HudSkinsFolder}/Classic/plaque.png");
            codePlaque.type = Image.Type.Sliced;
            Anchor(codePlaque.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(880f, 76f));
            var codeLabel = CreateText(codePlaque.transform, "Label", string.Empty, 28, Vector2.zero, new Vector2(850f, 64f), UiTheme.Ink);
            codeLabel.font = UiTheme.Bold;
            var codeButton = codePlaque.gameObject.AddComponent<Button>();
            codeButton.targetGraphic = codePlaque;

            var settings = BuildSettingsPanel(uiRoot, panelSprite, null);
            settings.gameObject.AddComponent<HudOverlay>();

            var controllerGO = new GameObject("GameMenuController");
            controllerGO.transform.SetParent(uiRoot, false);
            var controller = controllerGO.AddComponent<GameMenuController>();
            var so = new SerializedObject(controller);
            so.FindProperty("menuRoot").objectReferenceValue = root;
            so.FindProperty("hud").objectReferenceValue = hud;
            so.FindProperty("saveController").objectReferenceValue = saveController;
            so.FindProperty("saveDialog").objectReferenceValue = saveDialog;
            so.FindProperty("saveDialogRoot").objectReferenceValue = saveDialogRoot;
            so.FindProperty("settingsPanel").objectReferenceValue = settings;
            so.FindProperty("settingsPanelRoot").objectReferenceValue = settings.gameObject;
            so.FindProperty("worldPanelRoot").objectReferenceValue = BuildWorldPanel(uiRoot);
            so.FindProperty("worldEntry").intValue = 1;
            var entriesProp = so.FindProperty("entries");
            entriesProp.arraySize = buttons.Length;
            for (var i = 0; i < buttons.Length; i++) entriesProp.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i].GetComponent<RectTransform>();
            so.FindProperty("entryStep").floatValue = 112f;
            so.FindProperty("mapCodePlaque").objectReferenceValue = codePlaque.gameObject;
            so.FindProperty("mapCodeLabel").objectReferenceValue = codeLabel;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(menuButton.onClick, controller.Toggle);
            UnityEventTools.AddPersistentListener(closeButton.onClick, controller.Close);
            UnityEventTools.AddPersistentListener(backdropButton.onClick, controller.Close);
            UnityEventTools.AddPersistentListener(buttons[0].onClick, controller.OpenSave);
            UnityEventTools.AddPersistentListener(buttons[1].onClick, controller.OpenWorld);
            UnityEventTools.AddPersistentListener(buttons[2].onClick, controller.OpenSettings);
            UnityEventTools.AddPersistentListener(buttons[3].onClick, controller.GoToMainMenu);
            UnityEventTools.AddPersistentListener(codeButton.onClick, controller.CopyMapCode);

            root.SetActive(false);
        }

        // ---------------------------------------------------------------- bottom-centre: a held building

        /// <summary>
        /// The «!» that a tapped building puts at the bottom centre, where the build menu stands
        /// (BuildingPlacerUIVisibility hides the menu meanwhile): it opens the building's card.
        /// BuildingFocus holds the building and shows the button.
        /// </summary>
        private static void BuildBuildingFocus(Transform uiRoot, BuildingSelector selector, BuildingInfoPanelController infoPanel,
            ResearchPanelController researchPanel, CitizenSelector citizenSelector, BuildingPlacer placer, ResourceIconLibrary iconLibrary)
        {
            // one centred row: a run's hiring buttons (FocusHireBar), then the «!» (the user's sketch, 2026-10-25)
            var row = new GameObject("BuildingFocusBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(uiRoot, false);
            Anchor((RectTransform)row.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HudMargin), new Vector2(1200f, 160f));
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            BuildHireBar(row.transform, FocusHireBar.Kind.Barracks, new[] { SoldierType.Militia, SoldierType.Spearman, SoldierType.Archer, SoldierType.ManAtArms, SoldierType.Crossbowman },
                new[] { "PortraitMilitia", "PortraitSpearman", "PortraitArcher", "PortraitManAtArms", "PortraitCrossbowman" }, iconLibrary);
            // the roster widening (the user, 2026-11-05): the Stable hires the knight, the Church the monk
            BuildHireBar(row.transform, FocusHireBar.Kind.Stable, new[] { SoldierType.Knight }, new[] { "PortraitKnight" }, iconLibrary);
            BuildHireBar(row.transform, FocusHireBar.Kind.Church, new[] { SoldierType.Monk }, new[] { "PortraitMonk" }, iconLibrary);
            // the Workshop's machines, each opened by a Workshop level
            BuildHireBar(row.transform, FocusHireBar.Kind.Workshop, new[] { SoldierType.Ram, SoldierType.Ballista, SoldierType.Catapult, SoldierType.SiegeTower },
                new[] { "PortraitRam", "PortraitBallista", "PortraitCatapult", "PortraitSiegeTower" }, iconLibrary);
            // the Smelter's metals (the user, 2026-11-12, concept A): a tap picks what is smelted; the soldier types are only slot fillers
            BuildHireBar(row.transform, FocusHireBar.Kind.Smelter, new[] { SoldierType.Militia, SoldierType.Spearman, SoldierType.Archer },
                new[] { "Res_CopperBar", "Res_IronBar", "Res_GoldBar" }, iconLibrary, new[] { "SmeltCopperBar", "SmeltIronBar", "SmeltGoldBar" });
            // the sandbox Лечебница's six beds (the user, 2026-11-13); the soldier types and faces are only slot fillers
            BuildHireBar(row.transform, FocusHireBar.Kind.Healer,
                new[] { SoldierType.Militia, SoldierType.Militia, SoldierType.Militia, SoldierType.Militia, SoldierType.Militia, SoldierType.Militia },
                new[] { "PortraitVillagerPeasant1", "PortraitVillagerPeasant1", "PortraitVillagerPeasant1", "PortraitVillagerPeasant1", "PortraitVillagerPeasant1", "PortraitVillagerPeasant1" },
                iconLibrary, new[] { "Bed1", "Bed2", "Bed3", "Bed4", "Bed5", "Bed6" });
            BuildHireBar(row.transform, FocusHireBar.Kind.Castle, new[] { SoldierType.King, SoldierType.Queen, SoldierType.Captain },
                new[] { "PortraitKing", "PortraitQueen", "PortraitCaptain" }, iconLibrary);
            // the Shipyard's ships (ShipStats.All order); the soldier types are only slot fillers
            BuildHireBar(row.transform, FocusHireBar.Kind.Shipyard, new[] { SoldierType.Militia, SoldierType.Spearman, SoldierType.Archer, SoldierType.ManAtArms },
                new[] { "PortraitShipScout", "PortraitShipTransport", "PortraitShipWar", "PortraitShipBattleship" }, iconLibrary,
                new[] { "ShipScout", "ShipTransport", "ShipWar", "ShipBattleship" });
            // the dungeon's hire camp (the user, 2026-11-01: «окно как в казарме»): a gnome per button
            BuildHireBar(row.transform, FocusHireBar.Kind.HireCamp, new[] { SoldierType.GnomeMiner, SoldierType.GnomeCrossbow, SoldierType.GnomeGuardian },
                new[] { "PortraitGnomeMiner", "PortraitGnomeCrossbow", "PortraitGnomeGuardian" }, iconLibrary);

            BuildLighthouseButton(row.transform, iconLibrary);
            BuildInstantBuildButton(row.transform);
            BuildDiplomacyButton(row.transform);

            // «Прокачка зданий», LEFT of the «!» on a held Laboratory (the user, 2026-11-17): the research window
            var labResearch = CreateGlyphButton(row.transform, "LabResearchButton", "round", HudInk.OnRound, "Research",
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.GlyphsFolder}/Upgrade.png"), 128f, 0.62f);
            labResearch.gameObject.SetActive(false);

            var button = CreateGlyphButton(row.transform, "BuildingDetailsButton", "round", HudInk.OnRound, null, null, 128f);
            var icon = button.transform.Find("Icon");
            if (icon != null) Object.DestroyImmediate(icon.gameObject);
            var mark = CreateText(button.transform, "Mark", "!", 76, new Vector2(0f, 4f), new Vector2(110f, 110f));
            mark.font = UiTheme.Heavy;
            SkinInk(mark, HudInk.OnRound);
            // «Перенести здание», right of the «!» (the user, 2026-11-17): four arrows; sandbox only (MoveBuildingBar)
            BuildMoveBuildingButton(row.transform);
            // a store's own goods, right of the «!» (StoreInventoryCard, the user 2026-11-17); wired by BuildStoreInventoryCard
            _storeSackButton = CreateGlyphButton(row.transform, "StoreInventoryButton", "round", HudInk.OnRound, "Bag", null, 128f, 0.62f);
            _storeSackButton.gameObject.SetActive(false);

            var go = new GameObject("BuildingFocus");
            go.transform.SetParent(uiRoot, false);
            var focus = go.AddComponent<BuildingFocus>();
            var so = new SerializedObject(focus);
            so.FindProperty("infoPanel").objectReferenceValue = infoPanel;
            so.FindProperty("researchPanel").objectReferenceValue = researchPanel;
            so.FindProperty("citizenSelector").objectReferenceValue = citizenSelector;
            so.FindProperty("buildingPlacer").objectReferenceValue = placer;
            so.FindProperty("detailsButton").objectReferenceValue = button.gameObject;
            so.FindProperty("researchButton").objectReferenceValue = labResearch.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(button.onClick, focus.OpenDetails);
            UnityEventTools.AddPersistentListener(labResearch.onClick, focus.OpenResearch);

            var selectorSO = new SerializedObject(selector);
            selectorSO.FindProperty("focus").objectReferenceValue = focus;
            selectorSO.ApplyModifiedPropertiesWithoutUndo();
            button.gameObject.SetActive(false);
        }

        /// <summary>
        /// A run's hiring buttons beside the «!» (FocusHireBar): a round face per soldier tier or
        /// hero, its price on a plaque at its foot, a tick for a hero the run has, «Замок ур. N» for
        /// one the castle is too low for.
        /// </summary>
        private static void BuildHireBar(Transform row, FocusHireBar.Kind kind, SoldierType[] types, string[] portraits, ResourceIconLibrary iconLibrary, string[] names = null)
        {
            var go = new GameObject($"HireBar{kind}");
            go.transform.SetParent(row.parent, false);
            var bar = go.AddComponent<FocusHireBar>();
            var n = types.Length;
            var buttons = new Object[n];
            var faces = new Object[n];
            var prices = new Object[n];
            var priceTexts = new Object[n];
            var priceIcons = new Object[n];
            var ticks = new Object[n];
            var picked = new Object[n];
            var locks = new Object[n];
            var lockTexts = new Object[n];
            var rings = new Object[kind == FocusHireBar.Kind.Healer ? n : 0];
            const float size = 128f;
            for (var i = 0; i < n; i++)
            {
                var button = CreateGlyphButton(row, names != null ? $"Build{names[i]}" : $"Hire{types[i]}", "round", HudInk.OnRound, null, null, size);
                var icon = button.transform.Find("Icon");
                if (icon != null) Object.DestroyImmediate(icon.gameObject);
                UnityEventTools.AddIntPersistentListener(button.onClick, bar.Tap, i);
                buttons[i] = button.gameObject;

                // the Smelter's chosen metal sits on the gold button (concept A)
                if (kind == FocusHireBar.Kind.Smelter)
                {
                    var lit = HudImage(button.transform, "Picked", "round_main", new Vector2(size, size * 226f / 216f), false);
                    lit.preserveAspect = true;
                    lit.raycastTarget = false;
                    lit.gameObject.SetActive(false);
                    picked[i] = lit.gameObject;
                }

                // the round button's disc sits 3 above the rect's centre (round.png is 192x202, a 10 px shadow below)
                const float discCentre = 3f;
                Transform faceParent = button.transform;
                var faceAt = new Vector2(0f, 8f);
                if (kind == FocusHireBar.Kind.Healer)
                {
                    // the patient's face clipped to a circle inside the rim (the user, 2026-11-22: faces stuck out of the circle)
                    var clip = CreateImage(button.transform, "FaceMask", Color.white);
                    clip.sprite = SkinSprite("circle_mask");
                    clip.raycastTarget = false;
                    Anchor(clip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, discCentre), new Vector2(size * 0.74f, size * 0.74f));
                    clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                    faceParent = clip.transform;
                    faceAt = Vector2.zero;
                }
                var face = CreateImage(faceParent, "Face", Color.white);
                face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/{portraits[i]}.png");
                face.preserveAspect = true;
                face.raycastTarget = false;
                Anchor(face.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), faceAt,
                    kind == FocusHireBar.Kind.Healer ? new Vector2(size * 0.74f, size * 0.74f) : new Vector2(size * 0.78f, size * 0.78f));
                faces[i] = face;

                if (kind == FocusHireBar.Kind.Healer)
                {
                    // the treatment's 60 s round the patient's face (UI/Icons/HealRing.png, filled clockwise)
                    var ring = CreateImage(button.transform, "Treatment", Color.white);
                    ring.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/HealRing.png");
                    ring.type = Image.Type.Filled;
                    ring.fillMethod = Image.FillMethod.Radial360;
                    ring.fillOrigin = (int)Image.Origin360.Top;
                    ring.fillClockwise = true;
                    ring.raycastTarget = false;
                    Anchor(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, discCentre), new Vector2(size * 0.86f, size * 0.86f));   // on the disc's centre, inside the rim: even all round
                    ring.gameObject.SetActive(false);
                    rings[i] = ring;
                }

                // the price on a plaque across the button's foot
                var price = HudImage(button.transform, "Price", "plaque", new Vector2(116f, 44f));
                price.raycastTarget = false;
                Anchor(price.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(116f, 44f));
                var coin = CreateImage(price.transform, "Coin", Color.white);
                coin.preserveAspect = true;
                coin.raycastTarget = false;
                Anchor(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30f, 1f), new Vector2(32f, 32f));
                var amount = CreateText(price.transform, "Amount", "0", 26, new Vector2(18f, 1f), new Vector2(70f, 40f));
                amount.font = UiTheme.Heavy;
                amount.alignment = TextAnchor.MiddleLeft;
                amount.raycastTarget = false;
                SkinInk(amount, HudInk.OnPlaque);
                prices[i] = price.gameObject;
                priceTexts[i] = amount;
                priceIcons[i] = coin;

                if (kind == FocusHireBar.Kind.Smelter)
                {
                    // a green tick at the top right of the metal being smelted
                    var tick = CreateImage(button.transform, "Smelting", new Color(0.35f, 0.8f, 0.35f, 1f));
                    tick.sprite = HudGlyph("Check");
                    tick.preserveAspect = true;
                    tick.raycastTarget = false;
                    Anchor(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(46f, 46f), new Vector2(46f, 46f));
                    tick.gameObject.SetActive(false);
                    ticks[i] = tick.gameObject;
                }
                if (kind == FocusHireBar.Kind.Castle)
                {
                    var mark = CreateImage(button.transform, "Owned", new Color(0.35f, 0.8f, 0.35f, 1f));
                    mark.sprite = HudGlyph("Check");
                    mark.preserveAspect = true;
                    mark.raycastTarget = false;
                    Anchor(mark.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(44f, 44f));
                    ticks[i] = mark.gameObject;
                }
                // «Замок ур. N» over a hero the castle is too low for, «Казарма ур. N» over a soldier
                // the Barracks is (the user, 2026-10-28: each level opens the next)
                var band = CreateImage(button.transform, "LockedBand", new Color(0.55f, 0.16f, 0.12f, 0.92f));
                band.raycastTarget = false;
                Anchor(band.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(150f, 32f));
                var locked = CreateText(band.transform, "Locked", string.Empty, 20, Vector2.zero, new Vector2(146f, 30f), Color.white);
                locked.font = UiTheme.Heavy;
                locks[i] = band.gameObject;
                lockTexts[i] = locked;
                band.gameObject.SetActive(false);
                button.gameObject.SetActive(false);
            }
            var so = new SerializedObject(bar);
            so.FindProperty("kind").enumValueIndex = (int)kind;
            var typeProp = so.FindProperty("types");
            typeProp.arraySize = n;
            for (var i = 0; i < n; i++) typeProp.GetArrayElementAtIndex(i).enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(SoldierType)), types[i]);
            WriteObjects(so.FindProperty("buttons"), buttons);
            WriteObjects(so.FindProperty("faces"), faces);
            WriteObjects(so.FindProperty("prices"), prices);
            WriteObjects(so.FindProperty("priceTexts"), priceTexts);
            WriteObjects(so.FindProperty("priceIcons"), priceIcons);
            WriteObjects(so.FindProperty("ticks"), ticks);
            WriteObjects(so.FindProperty("picked"), picked);
            WriteObjects(so.FindProperty("locks"), locks);
            WriteObjects(so.FindProperty("lockTexts"), lockTexts);
            if (kind == FocusHireBar.Kind.Healer)
            {
                WriteObjects(so.FindProperty("rings"), rings);
                so.FindProperty("freeBedSprite").objectReferenceValue = HudGlyph("Plus");
                so.FindProperty("lockedBedSprite").objectReferenceValue = HudGlyph("Lock");
            }
            so.FindProperty("iconLibrary").objectReferenceValue = iconLibrary;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- bottom-centre: placing

        /// <summary>
        /// Cancel, rotate, confirm -- in a row where the build menu stands, which steps aside while
        /// a building is in hand (BuildingPlacerUIVisibility). A layout group keeps the visible ones
        /// centred: rotate goes away for a road, cancel for the Town Hall, confirm for a mouse.
        /// </summary>
        private static (Button cancel, Button rotate, Button confirm, RectTransform row) BuildPlacementControls(Transform uiRoot)
        {
            var row = new GameObject("PlacementControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(uiRoot, false);
            var rowRect = (RectTransform)row.transform;
            Anchor(rowRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HudMargin), new Vector2(520f, 140f));
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 44f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var cancel = CreateGlyphButton(row.transform, "CancelPlacementButton", "round", HudInk.OnRound, "Cancel", CreateCancelIcon(), 112f);
            var rotate = CreateGlyphButton(row.transform, "RotateButton", "round", HudInk.OnRound, "Rotate", CreateRotateIcon(), 112f);
            // A neutral pill, because PlacementHudController tints it: green when it can be placed.
            var confirm = CreateGlyphButton(row.transform, "ConfirmPlacementButton", "round_tint", HudInk.Keep, "Check", CreateConfirmIcon(), 136f);
            confirm.transform.Find("Icon").GetComponent<Image>().color = Color.white;
            return (cancel, rotate, confirm, rowRect);
        }

        // ---------------------------------------------------------------- top-right: happiness

        /// <summary>The percentage on a round parchment button; a tap opens the factor breakdown under the corner.</summary>
        private static void BuildHappiness(Transform uiRoot)
        {
            var button = CreateGlyphButton(uiRoot, "Happiness", "round_value", HudInk.Keep, "-", null, RoundButton);
            Object.DestroyImmediate(button.transform.Find("Icon").gameObject);
            Anchor(button.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-HudMargin, -HudMargin * 0.7f), new Vector2(RoundButton, RoundButton));
            var label = CreateText(button.transform, "HappinessLabel", "99%", 30, new Vector2(0f, 4f), new Vector2(RoundButton - 12f, 50f));
            label.font = UiTheme.Heavy;

            var details = CreateSkinImage(uiRoot, "HappinessBreakdown", "panel", Vector2.zero, Vector2.zero);
            Anchor(details.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-HudMargin, -HudMargin * 0.7f - RoundButton - 86f), new Vector2(430f, 112f));
            var breakdown = CreateText(details.transform, "BreakdownLabel", string.Empty, 19, new Vector2(0f, 2f), new Vector2(400f, 90f));
            breakdown.color = UiTheme.Ink;
            details.gameObject.SetActive(false);

            var go = new GameObject("HappinessController");
            go.transform.SetParent(uiRoot, false);
            var controller = go.AddComponent<HappinessController>();
            var so = new SerializedObject(controller);
            so.FindProperty("happinessLabel").objectReferenceValue = label;
            so.FindProperty("breakdownLabel").objectReferenceValue = breakdown;
            so.FindProperty("breakdownPanel").objectReferenceValue = details.gameObject;
            so.FindProperty("widget").objectReferenceValue = button.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(button.onClick, controller.ToggleBreakdown);
        }

        // ---------------------------------------------------------------- top-right in a run: the King

        private const string KingPortraitPath = UiTextureImport.IconsFolder + "/PortraitKing.png";

        /// <summary>
        /// The King's portrait for an Invasion run, in the corner the sandbox gives contentment
        /// (KingPortraitController shows it only in a run): his face in a round frame with his level
        /// on a badge, a plaque to its left with his health and experience bars, a gold ring round
        /// the frame while he is selected, and a dark cover with a countdown while he is down. No
        /// guard button: let go of, he guards the base by himself (Hero.OnSelectionChanged).
        /// </summary>
        /// <summary>The three heroes' portraits down the right edge (HeroPortraitController stacks the shown ones).</summary>
        private static void BuildKingPortrait(Transform uiRoot)
        {
            BuildHeroPortrait(uiRoot, SoldierType.King, KingPortraitPath);
            BuildHeroPortrait(uiRoot, SoldierType.Queen, UiTextureImport.IconsFolder + "/PortraitQueen.png");
            BuildHeroPortrait(uiRoot, SoldierType.Captain, UiTextureImport.IconsFolder + "/PortraitCaptain.png");
        }

        /// <summary>The dungeon's potion icons (DungeonPotionBar) under the heroes' portraits, top right.</summary>
        private static void BuildDungeonPotionBar(Transform uiRoot)
        {
            const float icon = 84f;
            var root = new GameObject("DungeonPotionBar", typeof(RectTransform));
            root.transform.SetParent(uiRoot, false);
            var rootRect = (RectTransform)root.transform;
            Anchor(rootRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-HudMargin, -HudMargin * 0.7f - HeroPortraitStep), new Vector2(icon * 4f + 36f, icon + 10f));
            var circle = SkinSprite("circle_mask");
            var buttons = new Button[4];
            var counts = new Text[4];
            var names = new[] { "Healing", "Rage", "Speed", "Defence" };
            for (var i = 0; i < 4; i++)
            {
                var frame = HudImage(root.transform, "Potion" + names[i], "round_value", new Vector2(icon, icon), sliced: false);
                Anchor(frame.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(icon, icon));
                buttons[i] = frame.gameObject.AddComponent<Button>();
                var picture = CreateImage(frame.transform, "Icon", Color.white);
                picture.sprite = LoadSprite(UiTextureImport.IconsFolder + "/Potion" + names[i] + ".png");
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                Anchor(picture.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(icon - 18f, icon - 18f));
                var badge = CreateImage(frame.transform, "CountBadge", UiTheme.Wood);
                badge.sprite = circle;
                badge.raycastTarget = false;
                Anchor(badge.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(10f, 10f), new Vector2(36f, 36f));
                counts[i] = CreateText(badge.transform, "Count", "1", 22, new Vector2(0f, 1f), new Vector2(36f, 32f), UiTheme.OnWood);
                counts[i].font = UiTheme.Heavy;
            }

            var go = new GameObject("DungeonPotionBarController");
            go.transform.SetParent(uiRoot, false);
            var controller = go.AddComponent<DungeonPotionBar>();
            var so = new SerializedObject(controller);
            so.FindProperty("root").objectReferenceValue = rootRect;
            so.FindProperty("slot").floatValue = icon + 12f;
            for (var i = 0; i < 4; i++)
            {
                so.FindProperty("buttons").GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
                so.FindProperty("counts").GetArrayElementAtIndex(i).objectReferenceValue = counts[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            for (var i = 0; i < 4; i++) UnityEventTools.AddIntPersistentListener(buttons[i].onClick, controller.Tap, i);
            root.SetActive(false);   // DungeonPotionBar shows it below, once the bag has a potion
        }

        /// <summary>How far down the right edge each next hero's portrait stands.</summary>
        private const float HeroPortraitStep = RoundButton + 30f;

        private static void BuildHeroPortrait(Transform uiRoot, SoldierType type, string portraitPath)
        {
            var portraitSprite = LoadSprite(portraitPath);
            var circle = SkinSprite("circle_mask");

            var root = new GameObject($"{type}Portrait", typeof(RectTransform));
            root.transform.SetParent(uiRoot, false);
            // no HudOverlay: the menu and the full-screen panels hide the portraits with the rest (the user, 2026-11-05)
            var top = -HudMargin * 0.7f;
            Anchor((RectTransform)root.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-HudMargin, top), new Vector2(380f, RoundButton + 20f));

            // behind the frame: the selection ring
            var selected = CreateImage(root.transform, "Selected", UiTheme.Gold);
            selected.sprite = circle;
            Anchor(selected.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-RoundButton * 0.5f, -RoundButton * 0.5f), new Vector2(RoundButton + 18f, RoundButton + 18f));
            selected.raycastTarget = false;

            var frame = HudImage(root.transform, "Portrait", "round_value", new Vector2(RoundButton, RoundButton), sliced: false);
            Anchor(frame.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(RoundButton, RoundButton));
            var portraitButton = frame.gameObject.AddComponent<Button>();
            var mask = CreateImage(frame.transform, "Mask", UiTheme.Parchment);
            mask.sprite = circle;
            mask.raycastTarget = false;
            Anchor(mask.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RoundButton - 16f, RoundButton - 16f));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var face = CreateImage(mask.transform, "Face", Color.white);
            face.sprite = portraitSprite;
            face.preserveAspect = true;
            face.raycastTarget = false;
            StretchFull(face.rectTransform);

            var fallen = CreateImage(frame.transform, "Fallen", new Color(0.05f, 0.03f, 0.02f, 0.7f));
            fallen.sprite = circle;
            fallen.raycastTarget = false;
            Anchor(fallen.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RoundButton - 16f, RoundButton - 16f));
            var fallenText = CreateText(fallen.transform, "Countdown", "8", 44, Vector2.zero, new Vector2(RoundButton, 60f), Color.white, addShadow: true);
            fallenText.font = UiTheme.Heavy;
            fallen.gameObject.SetActive(false);

            var badge = CreateImage(frame.transform, "LevelBadge", UiTheme.Wood);
            badge.sprite = circle;
            badge.raycastTarget = false;
            Anchor(badge.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(10f, 10f), new Vector2(42f, 42f));
            var level = CreateText(badge.transform, "Level", "1", 24, new Vector2(0f, 1f), new Vector2(42f, 36f), UiTheme.OnWood);
            level.font = UiTheme.Heavy;

            // left of the frame: the bars on a plaque
            var plaque = HudImage(root.transform, "Bars", "plaque", new Vector2(220f, 62f));
            Anchor(plaque.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-RoundButton - 8f, -RoundButton * 0.5f), new Vector2(220f, 62f));
            var health = Bar(plaque.transform, "Health", new Vector2(0f, 9f), 18f, new Color(0.2f, 0.62f, 0.22f));
            var xp = Bar(plaque.transform, "Experience", new Vector2(0f, -13f), 10f, UiTheme.Gold);

            var go = new GameObject($"{type}PortraitController");
            go.transform.SetParent(uiRoot, false);
            var controller = go.AddComponent<HeroPortraitController>();
            var so = new SerializedObject(controller);
            so.FindProperty("heroType").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(SoldierType)), type);
            so.FindProperty("top").floatValue = top;
            so.FindProperty("step").floatValue = HeroPortraitStep;
            so.FindProperty("widget").objectReferenceValue = root;
            so.FindProperty("levelText").objectReferenceValue = level;
            so.FindProperty("healthFill").objectReferenceValue = health;
            so.FindProperty("xpFill").objectReferenceValue = xp;
            so.FindProperty("fallenOverlay").objectReferenceValue = fallen.gameObject;
            so.FindProperty("fallenText").objectReferenceValue = fallenText;
            so.FindProperty("selectedFrame").objectReferenceValue = selected.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(portraitButton.onClick, controller.SelectHero);
            root.SetActive(false);   // HeroPortraitController turns it on once the run has this hero
        }

        /// <summary>The King's skill pictures, on the buttons until a hero is held (HeroSkillBar then puts his own).</summary>
        private static readonly string[] SkillIcons = { "Skill_king_heal", "Skill_king_invuln", "Skill_king_rage", "Skill_king_bless" };

        /// <summary>
        /// The selected hero's four skills where the build menu stands (HeroSkillBar shows it only
        /// while a hero is in hand): round buttons with a picture, a dark radial sweep for the
        /// cooldown, a lock with the opening level; above them a plaque for the held-press hint.
        /// </summary>
        private static void BuildHeroSkillBar(Transform uiRoot)
        {
            const float size = 124f;
            var row = new GameObject("HeroSkillBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(uiRoot, false);
            Anchor((RectTransform)row.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HudMargin), new Vector2(4 * size + 3 * 28f, size + 16f));
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var circle = SkinSprite("circle_mask");
            var lockGlyph = HudGlyph("Lock");
            var buttons = new HoldTooltip[SkillIcons.Length];
            var icons = new Image[SkillIcons.Length];
            var cooldowns = new Image[SkillIcons.Length];
            var locks = new GameObject[SkillIcons.Length];
            var lockLevels = new Text[SkillIcons.Length];
            for (var i = 0; i < SkillIcons.Length; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.GlyphsFolder}/{SkillIcons[i]}.png");
                var button = CreateGlyphButton(row.transform, $"Skill{i + 1}", "round", HudInk.Keep, null, sprite, size, 0.7f);
                var face = button.gameObject;
                Object.DestroyImmediate(button);   // HoldTooltip takes the taps: a held press is a hint, not a use
                buttons[i] = face.AddComponent<HoldTooltip>();
                icons[i] = face.transform.Find("Icon").GetComponent<Image>();

                var sweep = CreateImage(face.transform, "Cooldown", new Color(0.05f, 0.03f, 0.02f, 0.68f));
                sweep.sprite = circle;
                sweep.type = Image.Type.Filled;
                sweep.fillMethod = Image.FillMethod.Radial360;
                sweep.fillOrigin = (int)Image.Origin360.Top;
                sweep.fillClockwise = false;
                sweep.fillAmount = 0f;
                sweep.raycastTarget = false;
                Anchor(sweep.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 14f, size - 14f));
                cooldowns[i] = sweep;

                var shade = CreateImage(face.transform, "Locked", new Color(0.05f, 0.03f, 0.02f, 0.72f));
                shade.sprite = circle;
                shade.raycastTarget = false;
                Anchor(shade.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 14f, size - 14f));
                var padlock = CreateImage(shade.transform, "Lock", Color.white);
                padlock.sprite = lockGlyph;
                padlock.preserveAspect = true;
                padlock.raycastTarget = false;
                Anchor(padlock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(54f, 54f));
                var level = CreateText(shade.transform, "Level", "5", 30, new Vector2(0f, -30f), new Vector2(size, 40f), Color.white, addShadow: true);
                level.font = UiTheme.Heavy;
                locks[i] = shade.gameObject;
                lockLevels[i] = level;
            }

            // the hint over a held button
            var tip = HudImage(uiRoot, "SkillHint", "plaque", new Vector2(520f, 150f));
            tip.raycastTarget = false;
            Anchor(tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HudMargin + size + 30f), new Vector2(520f, 150f));
            tip.gameObject.AddComponent<HudOverlay>();
            var tipText = CreateText(tip.transform, "Text", string.Empty, 26, Vector2.zero, new Vector2(480f, 130f), UiTheme.Ink);
            tipText.alignment = TextAnchor.MiddleCenter;
            tipText.raycastTarget = false;

            var go = new GameObject("HeroSkillBarController");
            go.transform.SetParent(uiRoot, false);
            var controller = go.AddComponent<HeroSkillBar>();
            var so = new SerializedObject(controller);
            so.FindProperty("bar").objectReferenceValue = row;
            SetArray(so.FindProperty("buttons"), buttons);
            SetArray(so.FindProperty("icons"), icons);
            SetArray(so.FindProperty("cooldowns"), cooldowns);
            SetArray(so.FindProperty("locks"), locks);
            SetArray(so.FindProperty("lockLevels"), lockLevels);
            so.FindProperty("tooltip").objectReferenceValue = tip.gameObject;
            so.FindProperty("tooltipText").objectReferenceValue = tipText;
            var pictures = new System.Collections.Generic.List<Object>();
            foreach (var guid in AssetDatabase.FindAssets("Skill_ t:Sprite", new[] { UiTextureImport.GlyphsFolder }))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite != null && sprite.name.StartsWith("Skill_")) pictures.Add(sprite);
            }
            SetArray(so.FindProperty("skillSprites"), pictures.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            row.SetActive(false);
        }

        /// <summary>
        /// A selected transport's landing button where the build menu stands (ShipActionBar): the
        /// people glyph, «aboard/seats» on a plaque at its foot.
        /// </summary>
        /// <summary>The lighthouse's button in the focus row: its glyph and its price in coins (LighthouseBar).</summary>
        private static void BuildLighthouseButton(Transform row, ResourceIconLibrary iconLibrary)
        {
            var button = CreateGlyphButton(row, "LighthouseButton", "round", HudInk.OnRound, "Radius", null, 128f);
            var plaque = HudImage(button.transform, "Price", "plaque", new Vector2(116f, 44f));
            plaque.raycastTarget = false;
            Anchor(plaque.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(116f, 44f));
            var coin = CreateImage(plaque.transform, "Coin", Color.white);
            coin.sprite = iconLibrary != null ? iconLibrary.GetIcon(ResourceType.Coins) : null;
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            Anchor(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30f, 1f), new Vector2(32f, 32f));
            var amount = CreateText(plaque.transform, "Amount", "0", 26, new Vector2(18f, 1f), new Vector2(70f, 40f));
            amount.font = UiTheme.Heavy;
            amount.alignment = TextAnchor.MiddleLeft;
            amount.raycastTarget = false;
            SkinInk(amount, HudInk.OnPlaque);

            var go = new GameObject("LighthouseBar");
            go.transform.SetParent(row.parent, false);
            var bar = go.AddComponent<LighthouseBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("button").objectReferenceValue = button.gameObject;
            so.FindProperty("icon").objectReferenceValue = button.transform.Find("Icon").GetComponent<Image>();
            so.FindProperty("price").objectReferenceValue = amount;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(button.onClick, bar.Tap);
            button.gameObject.SetActive(false);
        }

        /// <summary>«Построить сразу» (the user, 2026-11-17): a crystal and its price in the same round button, left of the «!».</summary>
        private static void BuildInstantBuildButton(Transform row)
        {
            var crystal = AssetDatabase.LoadAssetAtPath<Sprite>(UiTextureImport.IconsFolder + "/Res_UpgradeCrystal.png");
            var button = CreateGlyphButton(row, "InstantBuildButton", "round", HudInk.Keep, null, crystal, 128f, 0.6f);
            ((RectTransform)button.transform.Find("Icon")).anchoredPosition = new Vector2(-10f, 8f);
            var amount = CreateText(button.transform, "Amount", "1", 52, new Vector2(30f, -26f), new Vector2(70f, 60f));
            amount.font = UiTheme.Heavy;
            amount.alignment = TextAnchor.MiddleCenter;
            amount.raycastTarget = false;
            amount.color = new Color(1f, 0.97f, 0.86f);
            var outline = amount.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.33f, 0.2f, 0.09f);
            outline.effectDistance = new Vector2(3f, -3f);

            var go = new GameObject("InstantBuildBar");
            go.transform.SetParent(row.parent, false);
            var bar = go.AddComponent<InstantBuildBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("button").objectReferenceValue = button.gameObject;
            so.FindProperty("price").objectReferenceValue = amount;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(button.onClick, bar.Tap);
            button.gameObject.SetActive(false);
        }

        /// <summary>«Перенести здание» (the user, 2026-11-17): the four-arrow glyph (Hud_Move) in a round button right of the «!».</summary>
        private static void BuildMoveBuildingButton(Transform row)
        {
            var button = CreateGlyphButton(row, "MoveBuildingButton", "round", HudInk.OnRound, "Move", null, 128f, 0.62f);
            var go = new GameObject("MoveBuildingBar");
            go.transform.SetParent(row.parent, false);
            var bar = go.AddComponent<MoveBuildingBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("button").objectReferenceValue = button.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(button.onClick, bar.Tap);
            button.gameObject.SetActive(false);
        }

        /// <summary>«Дипломатия» (the user, 2026-11-17): the treaty with the seal in a round button left of the «!», on a held Diplomacy Hall.</summary>
        private static void BuildDiplomacyButton(Transform row)
        {
            var button = CreateGlyphButton(row, "DiplomacyButton", "round", HudInk.Keep, "Diplomacy", null, 128f, 0.7f);
            var go = new GameObject("DiplomacyBar");
            go.transform.SetParent(row.parent, false);
            var bar = go.AddComponent<DiplomacyBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("button").objectReferenceValue = button.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(button.onClick, bar.Tap);
            button.gameObject.SetActive(false);
        }

        private static void BuildShipActionBar(Transform uiRoot, ResourceIconLibrary iconLibrary)
        {
            const float size = 128f;
            // one centred row: land, then repair; each hides itself when it does not apply
            var row = new GameObject("ShipActionBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(uiRoot, false);
            Anchor((RectTransform)row.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HudMargin), new Vector2(size * 2f + 28f, size + 16f));
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var button = CreateGlyphButton(row.transform, "LandButton", "round", HudInk.OnRound, "People", null, size);
            var plaque = HudImage(button.transform, "Seats", "plaque", new Vector2(110f, 44f));
            plaque.raycastTarget = false;
            Anchor(plaque.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(110f, 44f));
            var seats = CreateText(plaque.transform, "Text", "0/0", 28, Vector2.zero, new Vector2(110f, 44f), UiTheme.Ink);
            seats.font = UiTheme.Heavy;
            seats.alignment = TextAnchor.MiddleCenter;
            seats.raycastTarget = false;

            // repair: the hammer, the wood it costs on a plaque
            var repair = CreateGlyphButton(row.transform, "RepairButton", "round", HudInk.OnRound, "Repair",
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.GlyphsFolder}/Hammer.png"), size);
            var costPlaque = HudImage(repair.transform, "Cost", "plaque", new Vector2(116f, 44f));
            costPlaque.raycastTarget = false;
            Anchor(costPlaque.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(116f, 44f));
            var wood = CreateImage(costPlaque.transform, "Wood", Color.white);
            wood.sprite = iconLibrary != null ? iconLibrary.GetIcon(CityBuilder.Resources.ResourceType.Wood) : null;
            wood.preserveAspect = true;
            wood.raycastTarget = false;
            Anchor(wood.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30f, 1f), new Vector2(32f, 32f));
            var cost = CreateText(costPlaque.transform, "Amount", "0", 26, new Vector2(18f, 1f), new Vector2(70f, 40f), UiTheme.Ink);
            cost.font = UiTheme.Heavy;
            cost.alignment = TextAnchor.MiddleLeft;
            cost.raycastTarget = false;

            var go = new GameObject("ShipActionBarController");
            go.transform.SetParent(uiRoot, false);
            var controller = go.AddComponent<ShipActionBar>();
            var so = new SerializedObject(controller);
            so.FindProperty("bar").objectReferenceValue = row;
            so.FindProperty("landButton").objectReferenceValue = button;
            so.FindProperty("landIcon").objectReferenceValue = button.transform.Find("Icon").GetComponent<Image>();
            so.FindProperty("seats").objectReferenceValue = seats;
            so.FindProperty("repairButton").objectReferenceValue = repair;
            so.FindProperty("repairIcon").objectReferenceValue = repair.transform.Find("Icon").GetComponent<Image>();
            so.FindProperty("repairCost").objectReferenceValue = cost;
            so.ApplyModifiedPropertiesWithoutUndo();
            row.SetActive(false);
        }

        /// <summary>
        /// Army control by squads (the user, 2026-11-05, Design/features/army-control.md): the army
        /// icon under the hero portraits, the squad row where the build menu stands (Garrison,
        /// squads, «＋», «!»), the machines' smaller row above it. See UI/ArmyBar.
        /// Crests are stand-ins (a tinted shield) until the crest set is drawn and approved.
        /// </summary>
        private static void BuildArmyBar(Transform uiRoot)
        {
            const float size = 116f;
            const float machineSize = 84f;
            var circle = SkinSprite("circle_mask");
            var shield = HudGlyph("Shield");
            var go = new GameObject("ArmyBarController");
            go.transform.SetParent(uiRoot, false);
            var bar = go.AddComponent<ArmyBar>();

            // the army icon, right edge, under the heroes
            var army = CreateGlyphButton(uiRoot, "ArmyButton", "round", HudInk.Keep, null,
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.GlyphsFolder}/Swords.png"), RoundButton, 0.62f);
            Anchor((RectTransform)army.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-HudMargin, -HudMargin * 0.7f), new Vector2(RoundButton, RoundButton));
            UnityEventTools.AddPersistentListener(army.onClick, bar.TapArmy);

            // the squad row, bottom centre
            var row = new GameObject("ArmySquadRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(uiRoot, false);
            Anchor((RectTransform)row.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HudMargin), new Vector2(8 * size + 7 * 22f, size + 16f));
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            Text CountUnder(Transform button)
            {
                var plaque = HudImage(button, "Count", "plaque", new Vector2(70f, 38f));
                plaque.raycastTarget = false;
                Anchor(plaque.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(70f, 38f));
                var text = CreateText(plaque.transform, "Text", "0", 26, Vector2.zero, new Vector2(70f, 38f), UiTheme.Ink);
                text.font = UiTheme.Heavy;
                text.alignment = TextAnchor.MiddleCenter;
                text.raycastTarget = false;
                return text;
            }

            GameObject RingBehind(Transform button, float diameter)
            {
                // a gold rim over the wooden button's edge, the button stays visible (the user, 2026-12-13)
                var ring = CreateImage(button, "Selected", Color.white);
                ring.sprite = SkinSprite("select_ring") ?? circle;
                ring.raycastTarget = false;
                Anchor(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diameter + 14f, diameter + 14f));
                ring.transform.SetAsFirstSibling();
                ring.gameObject.SetActive(false);
                return ring.gameObject;
            }

            var garrison = CreateGlyphButton(row.transform, "Garrison", "round", HudInk.OnRound, "Home", null, size, 0.5f);
            var garrisonCount = CountUnder(garrison.transform);
            UnityEventTools.AddPersistentListener(garrison.onClick, bar.TapGarrison);

            var max = 5;
            var squadButtons = new Object[max];
            var squadCrests = new Object[max];
            var squadCounts = new Object[max];
            var squadRings = new Object[max];
            for (var i = 0; i < max; i++)
            {
                var button = CreateGlyphButton(row.transform, $"Squad{i + 1}", "round", HudInk.Keep, null, shield, size, 0.72f);
                squadButtons[i] = button.gameObject;
                squadCrests[i] = button.transform.Find("Icon").GetComponent<Image>();
                squadCounts[i] = CountUnder(button.transform);
                squadRings[i] = RingBehind(button.transform, size);
                UnityEventTools.AddIntPersistentListener(button.onClick, bar.TapSquad, i);
                button.gameObject.SetActive(false);
            }

            // a drawn plus (the user, 2026-11-10: the glyph-less button showed a blank square over the text "+")
            var plus = CreateGlyphButton(row.transform, "NewSquad", "round", HudInk.OnRound, "Plus", null, size * 0.86f, 0.5f);
            UnityEventTools.AddPersistentListener(plus.onClick, bar.TapPlus);

            var info = CreateGlyphButton(row.transform, "SquadInfo", "round", HudInk.OnRound, "Info", null, size * 0.86f);
            UnityEventTools.AddPersistentListener(info.onClick, bar.TapInfo);
            info.gameObject.SetActive(false);

            // the machines' row, smaller, above the squads
            var machineRow = new GameObject("ArmyMachineRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            machineRow.transform.SetParent(row.transform, false);
            var machineLayoutElement = machineRow.AddComponent<LayoutElement>();
            machineLayoutElement.ignoreLayout = true;
            Anchor((RectTransform)machineRow.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(8 * machineSize + 7 * 16f, machineSize));
            var machineLayout = machineRow.GetComponent<HorizontalLayoutGroup>();
            machineLayout.spacing = 16f;
            machineLayout.childAlignment = TextAnchor.MiddleCenter;
            machineLayout.childControlWidth = machineLayout.childControlHeight = false;
            machineLayout.childForceExpandWidth = machineLayout.childForceExpandHeight = false;
            var machines = 8;
            var machineButtons = new Object[machines];
            var machineIcons = new Object[machines];
            var machineRings = new Object[machines];
            for (var i = 0; i < machines; i++)
            {
                var button = CreateGlyphButton(machineRow.transform, $"Machine{i + 1}", "round_value", HudInk.Keep, null, null, machineSize, 0.8f);
                machineButtons[i] = button.gameObject;
                machineIcons[i] = button.transform.Find("Icon").GetComponent<Image>();
                machineRings[i] = RingBehind(button.transform, machineSize);
                UnityEventTools.AddIntPersistentListener(button.onClick, bar.TapMachine, i);
                button.gameObject.SetActive(false);
            }
            machineRow.SetActive(false);

            // the three formation buttons under the army icon (ArmyBar.LateUpdate stacks them)
            const float formationSize = 88f;
            var formationPictures = FormationIcons();
            var formationButtons = new Object[3];
            var formationRings = new Object[3];
            for (var i = 0; i < 3; i++)
            {
                var button = CreateGlyphButton(uiRoot, $"Formation{i + 1}", "round", HudInk.Keep, null, formationPictures[i], formationSize, 0.66f);
                Anchor((RectTransform)button.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-HudMargin - (RoundButton - formationSize) * 0.5f, -400f - i * 100f), new Vector2(formationSize, formationSize));
                formationButtons[i] = button.gameObject;
                formationRings[i] = RingBehind(button.transform, formationSize);
                UnityEventTools.AddIntPersistentListener(button.onClick, bar.TapFormation, i);
                button.gameObject.SetActive(false);
            }

            var so = new SerializedObject(bar);
            so.FindProperty("armyButton").objectReferenceValue = army.gameObject;
            so.FindProperty("row").objectReferenceValue = row;
            so.FindProperty("garrisonCount").objectReferenceValue = garrisonCount;
            SetArray(so.FindProperty("squadButtons"), squadButtons);
            SetArray(so.FindProperty("squadCrests"), squadCrests);
            SetArray(so.FindProperty("squadCounts"), squadCounts);
            SetArray(so.FindProperty("squadRings"), squadRings);
            so.FindProperty("plusButton").objectReferenceValue = plus.gameObject;
            so.FindProperty("infoButton").objectReferenceValue = info.gameObject;
            so.FindProperty("machineRow").objectReferenceValue = machineRow;
            SetArray(so.FindProperty("machineButtons"), machineButtons);
            SetArray(so.FindProperty("machineIcons"), machineIcons);
            SetArray(so.FindProperty("machineRings"), machineRings);
            SetArray(so.FindProperty("formationButtons"), formationButtons);
            SetArray(so.FindProperty("formationRings"), formationRings);
            var portraits = new Object[4];
            var names = new[] { "PortraitRam", "PortraitBallista", "PortraitCatapult", "PortraitSiegeTower" };
            for (var i = 0; i < names.Length; i++) portraits[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/{names[i]}.png");
            SetArray(so.FindProperty("machinePortraits"), portraits);
            var colours = new[]
            {
                UiTheme.Rgb(0xc0392b), UiTheme.Rgb(0x2e6fb7), UiTheme.Rgb(0x3f9b4a), UiTheme.Rgb(0xd9a520), UiTheme.Rgb(0x7d4bb3),
                UiTheme.Rgb(0x1f9c9c), UiTheme.Rgb(0xd2691e), UiTheme.Rgb(0x8e8e8e), UiTheme.Rgb(0xc2477e), UiTheme.Rgb(0x5a3e2b),
            };
            var crests = new Object[10];
            for (var i = 0; i < crests.Length; i++) crests[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.GlyphsFolder}/Crest_{i}.png");
            SetArray(so.FindProperty("crestSprites"), crests);
            var crestColours = so.FindProperty("crestColours");
            crestColours.arraySize = colours.Length;
            for (var i = 0; i < colours.Length; i++) crestColours.GetArrayElementAtIndex(i).colorValue = colours[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            row.SetActive(false);
        }

        /// <summary>
        /// The three formation pictures (the user, 2026-11-05: квадрат, треугольник, врассыпную):
        /// dark dots in that shape, drawn here -- no glyph exists for them.
        /// </summary>
        private static Sprite[] FormationIcons()
        {
            var ink = new Color(0.23f, 0.14f, 0.08f);
            void Dot(Color[] p, int size, float x, float y) => FillIconRect(p, size, x - 0.07f, y - 0.07f, x + 0.07f, y + 0.07f, ink);
            return new[]
            {
                CreateIconSprite("Formation_Square", 96, (p, size) =>
                {
                    for (var i = 0; i < 3; i++)
                        for (var j = 0; j < 3; j++) Dot(p, size, 0.25f + i * 0.25f, 0.25f + j * 0.25f);
                }),
                CreateIconSprite("Formation_Triangle", 96, (p, size) =>
                {
                    for (var row = 0; row < 4; row++)
                        for (var k = 0; k <= row; k++) Dot(p, size, 0.5f + (k - row * 0.5f) * 0.2f, 0.82f - row * 0.2f);
                }),
                CreateIconSprite("Formation_Scatter", 96, (p, size) =>
                {
                    var spots = new[] { 0.18f, 0.8f, 0.55f, 0.72f, 0.3f, 0.45f, 0.82f, 0.38f, 0.5f, 0.15f, 0.2f, 0.2f };
                    for (var i = 0; i + 1 < spots.Length; i += 2) Dot(p, size, spots[i], spots[i + 1]);
                }),
            };
        }

        /// <summary>Стоять (shield), охранять город (home), наступать (swords), за героем (the King).</summary>
        private static Sprite[] BehaviourIcons() => new[]
        {
            HudGlyph("Shield"), HudGlyph("Home"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.GlyphsFolder}/Swords.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/PortraitKing.png"),
        };

        /// <summary>The tutorial's script and the King's hint panel (Tutorial/TutorialDirector): idle outside the tutorial; here only its sprites.</summary>
        private static void BuildTutorialDirector(Transform uiRoot)
        {
            var go = new GameObject("TutorialDirector");
            go.transform.SetParent(uiRoot, false);
            var director = go.AddComponent<CityBuilder.Tutorial.TutorialDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("uiRoot").objectReferenceValue = uiRoot;
            so.FindProperty("cardSprite").objectReferenceValue = SkinSprite("card");
            so.FindProperty("circleSprite").objectReferenceValue = SkinSprite("circle_mask");
            so.FindProperty("kingPortrait").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/PortraitKing.png");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The squad window (UI/SquadWindow): built at runtime; here only its sprites and the HUD root.</summary>
        private static void BuildSquadWindow(Transform uiRoot, HudHider hud)
        {
            var go = new GameObject("SquadWindowController");
            go.transform.SetParent(uiRoot, false);
            go.AddComponent<HudOverlay>();
            var window = go.AddComponent<SquadWindow>();
            var so = new SerializedObject(window);
            so.FindProperty("uiRoot").objectReferenceValue = uiRoot;
            so.FindProperty("hud").objectReferenceValue = hud;
            so.FindProperty("cardSprite").objectReferenceValue = SkinSprite("card");
            so.FindProperty("buttonSprite").objectReferenceValue = SkinSprite("pill_parchment");
            so.FindProperty("circleSprite").objectReferenceValue = SkinSprite("circle_mask");
            so.FindProperty("shieldSprite").objectReferenceValue = HudGlyph("Shield");
            so.FindProperty("homeSprite").objectReferenceValue = HudGlyph("Home");
            so.FindProperty("binSprite").objectReferenceValue = HudGlyph("Cancel");
            so.FindProperty("checkSprite").objectReferenceValue = HudGlyph("Check");
            var names = new string[17];
            names[(int)SoldierType.Militia] = "PortraitMilitia";
            names[(int)SoldierType.Spearman] = "PortraitSpearman";
            names[(int)SoldierType.Archer] = "PortraitArcher";
            names[(int)SoldierType.ManAtArms] = "PortraitManAtArms";
            names[(int)SoldierType.King] = "PortraitKing";
            names[(int)SoldierType.Queen] = "PortraitQueen";
            names[(int)SoldierType.Captain] = "PortraitCaptain";
            names[(int)SoldierType.Crossbowman] = "PortraitCrossbowman";
            names[(int)SoldierType.Knight] = "PortraitKnight";
            names[(int)SoldierType.Monk] = "PortraitMonk";
            names[(int)SoldierType.Ram] = "PortraitRam";
            names[(int)SoldierType.Ballista] = "PortraitBallista";
            names[(int)SoldierType.Catapult] = "PortraitCatapult";
            names[(int)SoldierType.SiegeTower] = "PortraitSiegeTower";
            var sprites = new Object[names.Length];
            for (var i = 0; i < names.Length; i++)
                sprites[i] = names[i] != null ? AssetDatabase.LoadAssetAtPath<Sprite>($"{UiTextureImport.IconsFolder}/{names[i]}.png") : null;
            SetArray(so.FindProperty("portraits"), sprites);
            SetArray(so.FindProperty("behaviourIcons"), BehaviourIcons());
            SetArray(so.FindProperty("formationIcons"), FormationIcons());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        /// <summary>A dark track with a coloured fill whose right edge the controller moves.</summary>
        private static RectTransform Bar(Transform parent, string name, Vector2 position, float height, Color colour)
        {
            var track = CreateImage(parent, name, new Color(0.17f, 0.11f, 0.07f, 0.9f));
            track.raycastTarget = false;
            Anchor(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(190f, height));
            var fill = CreateImage(track.transform, "Fill", colour);
            fill.raycastTarget = false;
            var rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(2f, 2f);
            rect.offsetMax = new Vector2(-2f, -2f);
            return rect;
        }

        /// <summary>A sprite from UI/Icons (UiTextureImport makes every PNG there a single UI sprite).</summary>
        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[SetupProject] {path} is missing -- run Tools/blender/render_portrait.py.");
            return sprite;
        }

        // ---------------------------------------------------------------- top-centre: day and citizens

        /// <summary>
        /// "День N" under the resource bar -- in a run "Волна N: орков M" -- on a plaque (the user,
        /// 2026-10-28: the light letters with a shadow read badly over the world). The plaque is
        /// the "SettlementStatus" piece the Dock layout moves; its text a child.
        /// </summary>
        private static void BuildDayLabel(Transform uiRoot, GameCalendar gameCalendar)
        {
            var plaque = HudImage(uiRoot, "SettlementStatus", "plaque", new Vector2(360f, 50f));
            plaque.raycastTarget = false;
            // under the windows, not over them (the user, 2026-11-10: the day hid the building card's name)
            var infoPanel = uiRoot.Find("BuildingInfoPanel");
            if (infoPanel != null) plaque.transform.SetSiblingIndex(infoPanel.GetSiblingIndex());
            Anchor(plaque.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -114f), new Vector2(360f, 50f));
            var statusText = CreateText(plaque.transform, "Label", string.Empty, 28, Vector2.zero, new Vector2(340f, 44f), UiTheme.Ink);
            statusText.font = UiTheme.Bold;
            statusText.raycastTarget = false;
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 18;
            statusText.resizeTextMaxSize = 28;
            var labelRect = statusText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(14f, 4f);
            labelRect.offsetMax = new Vector2(-14f, -2f);
            SkinInk(statusText, HudInk.OnPlaque);
            // the sandbox: on the minimap's foot, the boosters' row takes this place (the user, 2026-11-12)
            var day = plaque.gameObject.AddComponent<CityBuilder.Shop.DayOnMinimap>();
            var daySo = new SerializedObject(day);
            daySo.FindProperty("minimap").objectReferenceValue = uiRoot.Find("Minimap") as RectTransform;
            daySo.ApplyModifiedPropertiesWithoutUndo();

            var go = new GameObject("SettlementStatusController");
            go.transform.SetParent(uiRoot, false);
            var controller = go.AddComponent<SettlementStatusController>();
            var so = new SerializedObject(controller);
            so.FindProperty("gameCalendar").objectReferenceValue = gameCalendar;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
