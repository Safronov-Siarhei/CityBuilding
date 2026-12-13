---
name: project-monetization-ideas
description: "The user's monetization ideas for CityBuilding (2026-10-14): rotating rewarded-ad offer icon for resources, paid HUD looks via IAP. Ideas only — nothing built yet."
metadata:
  node_type: memory
  type: project
  originSessionId: 44eb0858-0eb9-49b7-8631-b0eada6c380b
  modified: 2026-10-15T18:58:10.687Z
---

The user's monetization ideas, as of 2026-10-14. None of them is built yet.

2026-11-14 BUILT (logic + lvl1/2 models approved, lvl3-5 shown; shop offer = next task; not seen in game): paid CRYSTAL MINE (~$8, 1 per sandbox map, Lab levels not for crystals, 1 crystal / 60-50-40-30-20 s, caps 10-50, manual collect with blinking icon, 80 % notice -> camera + arrow, repeats). Full spec: Design/features/monetization.md «Crystal Mine».

1. **Rewarded-ad offer icon (2026-10-14).** From time to time an icon with a good offer pops up in a corner of the HUD. Tapping it offers resources in exchange for watching an ad. The offers rotate: different resources and amounts each time.
   - Open questions, not yet discussed: how often it appears, how long it stays, which corner (the HUD layout in [[project_ui_skin]] is the user's sketch, so ask where it goes), what an offer is worth relative to the economy ([[project_balance_audit]]; resources are tight on purpose), and the ad SDK (Unity Ads / LevelPlay / AdMob).
   - The amounts should live in the balance sheet ([[project_balance_pipeline]]), not in C#.
2. **Paid HUD looks (Classic/Soft/Glass/Dock)** via Unity IAP non-consumables, plus "Restore purchases". Open: Android only or iOS too; real purchase tests need a Google Play merchant account. See [[project_ui_skin]] round 4.

3. **Promo codes for a 5-star review (2026-10-15, idea only).** A limited batch (~1000) of codes for ad removal or extra content. A player gets a code by sending proof that they left a 5-star review. The user accepts the lost revenue as a cost of promoting the game.
   - My answer the same day: the goal is good, but this mechanism is **forbidden**. Google Play's ratings policy bans incentivising ratings. Apple's guidelines ban manipulating reviews. Tying the reward to 5 stars specifically makes it worse, and in the US (FTC 2024 rule) and the EU it is also a consumer-law issue. The risk is removed reviews, rating penalties and, at worst, the app pulled. A rating built this way also lies to the store's algorithm about retention.
   - Proposed instead, using the same pool of codes: hand them out for joining Discord or Telegram, to beta testers and content creators, at launch or as a referral reward. Ask for reviews with an in-app review prompt (Play In-App Review API / SKStoreReviewController), timed after a win and never paid for. The user has not answered yet.

**Why:** this is a mobile-first game ([[feedback_mobile_first_optimization]]), and the user is planning its revenue around rewarded ads and cosmetics.

**How to apply:** when either idea comes up, start from these notes. Don't build anything until the user asks.

Related discussion the same day: the user feels the sandbox lacks goals. A campaign of scenario levels with stars was proposed, with tiers brought back as milestones in the sandbox. That is still being discussed; nothing is decided.

## Daily bonus roulette (the user's idea, 2026-11-01; IDEA ONLY, not designed)
- Every day the player spins a roulette once for free.
- Prizes: upgrade crystals, building skins, "and something else" (not decided yet: coins, resources, hero boosts?).
- Open questions for the user:
  - the prize table and odds;
  - whether an extra spin is paid for with an ad;
  - streak rewards;
  - where it lives in the menu.

2026-11-15: the main-menu shop BUILT: UI/MenuShopWindow.cs + Core/Store.cs (Buy grants at once -- no Google Play billing yet), in-game mine window, place/collect hints, mine lvl 1 free. Not seen by the user. Details: Design/features/monetization.md.

2026-11-15 DECIDED (not built): player ID = the Google Play account; prizes (e.g. a contest winner's 1000 crystals) go by personal signed ACCOUNT CODES bound to one ID + one reward, entered in the game, private key outside the public repo. Details: Design/features/monetization.md «Player ID + personal reward codes».

2026-11-15 DECIDED (not built): «Подожди!» = a POOL (mine −30 % + packs −10/−15/−20 %), not on the first shop visit, max one a day, mine ~half while not owned, never the same twice, none after a purchase; real prices live only in Google Play Console. Pack mockups sent for approval (Design/store/ExitOffer_Pack1-3.png). Card monetization.md.

2026-11-15: the «Подожди!» pool BUILT (pack mockups approved): MenuShopWindow PickExitOffer, Store sale_crystals_1..3, menu_shop_exit_* keys; not seen, untested.

2026-11-15: CAMPAIGN monetization = «Поддержи разработку» banner with Ардан after a won level (crystal packs at a discount, big «Продолжить»), no ads, no paywall; v1 beige rejected; v2 on the plague-banner base (crystal field, Ардан + mage, no flags, no corner studs) APPROVED 2026-11-15 (Design/store/SupportBanner_v2_Mockup.png); BUILT same day: SupportOfferWindow.ShowAfterWin(level, onDone), after every won level from the 2nd (support_banner_from_level); the campaign does not call it yet; not seen. Card monetization.md.

**Building skins (discussed 2026-12-13, nothing built):** the user's answers -- a skin is a THEMED SET for one building covering all 5 levels with their own models; once bought it shows in the sandbox AND the Invasion; sold for crystals, seasonal (only in their season) and for real money; looks only, no bonus. Why: crystals now come daily (mini-games) but have few sinks, and players need something to show off. Still open: what to start with (the user: discuss once limits refresh); likely pairs later with «гости в городе» (view a friend's town by code).
