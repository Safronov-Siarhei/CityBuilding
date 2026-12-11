using System;
using CityBuilder.Core;
using CityBuilder.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The end-of-run card every mini-game shows (the user, 2026-12-11: card Б, ×2 format 1, then the playtest): the
    /// title (gold «Новый рекорд!» on a record), the run's main line («Волна 6» / «Очки: 12450»), the previous record on a
    /// record, the crystal and «+N», a green «Забрать 2N» for an ad (the card stays and shows +2N after it), and «В меню»
    /// with «Ещё раз» side by side; «Ещё раз» is the modes banner's way in (energy, else the «Нет энергии» window).
    /// </summary>
    public static class MiniGameEndCard
    {
        public static GameObject Show(Transform safe, string title, bool record, string mainLine, string previousLine,
            int crystals, string adPlace, Action doubleCrystals, Action toMenu)
        {
            var art = TdArt.Instance;
            var panel = TdUi.Window(safe, record ? Localization.Get("#td_new_record") : title, new Vector2(420f, 420f), out var window,
                record ? new Color(1f, 0.84f, 0.35f) : (Color?)null);
            // no main line (the sea run: its score IS the crystals, the user 2026-12-11) -> the crystal row alone, bigger,
            // centred in the space above the buttons
            var plain = string.IsNullOrEmpty(mainLine);
            if (!plain)
            {
                TdUi.Label(panel, mainLine, 46, TdUi.Ink, new Vector2(0f, 100f), new Vector2(380f, 56f), TextAnchor.MiddleCenter, true);
                if (record && !string.IsNullOrEmpty(previousLine))
                    TdUi.Label(panel, previousLine, 18, new Color(0.47f, 0.31f, 0.16f), new Vector2(0f, 62f), new Vector2(380f, 26f), TextAnchor.MiddleCenter, false);
            }
            // the crystal as big as its number (the user: «+0» was too big next to it)
            var rowY = plain ? 62f : 14f;
            var gemSize = plain ? 84f : 64f;
            var gem = TdUi.Pic(panel, art != null ? art.crystal : null, new Vector2(-34f, rowY), new Vector2(gemSize, gemSize));
            var gain = TdUi.Label(panel, "+" + crystals, plain ? 50 : 36, TdUi.Ink, new Vector2(10f, rowY), new Vector2(160f, 60f), TextAnchor.MiddleLeft, true);
            panel.gameObject.AddComponent<TdChipCentre>().Bind(gem.rectTransform, gain);
            if (crystals > 0)
            {
                Button dbl = null;
                dbl = TdUi.Green(panel, string.Format(Localization.Get("#td_take_n"), crystals * 2), new Vector2(0f, -56f), new Vector2(320f, 72f), 28, () =>
                {
                    dbl.interactable = false;
                    var shown = RewardedAds.Show(adPlace, ok =>
                    {
                        if (ok)
                        {
                            doubleCrystals();
                            gain.text = "+" + crystals * 2;
                            dbl.gameObject.SetActive(false);
                        }
                        else dbl.interactable = true;
                    });
                    if (!shown) dbl.interactable = true;
                });
                dbl.transform.Find("Label").GetComponent<Text>().rectTransform.anchoredPosition = new Vector2(-18f, 3f);
                TdUi.Pic(dbl.transform, art != null ? art.crystal : null, new Vector2(98f, 3f), new Vector2(36f, 36f));
                // the ad mark: a red disc with the play triangle on the button's corner
                var badge = TdUi.Box(dbl.transform, "AdBadge", new Vector2(1f, 1f), new Vector2(-8f, -6f), new Vector2(38f, 38f));
                var disc = badge.gameObject.AddComponent<Image>();
                disc.sprite = MiniGamesSprites.Circle;
                disc.color = new Color(0.69f, 0.16f, 0.13f);
                disc.raycastTarget = false;
                var outline = badge.gameObject.AddComponent<Outline>();
                outline.effectColor = TdUi.Cream;
                outline.effectDistance = new Vector2(2f, -2f);
                TdUi.Pic(badge, art != null ? art.play : null, Vector2.zero, new Vector2(28f, 28f));
                dbl.interactable = RewardedAds.IsReady;
            }
            var y = crystals > 0 ? -146f : -90f;
            TdUi.WoodButton(panel, Localization.Get("#td_to_menu"), new Vector2(-92f, y), new Vector2(170f, 70f), 26, toMenu);
            TdUi.Green(panel, Localization.Get("#td_again"), new Vector2(92f, y), new Vector2(170f, 70f), 26, DailyGameMenu.PlayFromModes);
            return window;
        }
    }
}
