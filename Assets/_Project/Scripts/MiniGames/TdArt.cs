using UnityEngine;

namespace CityBuilder.MiniGames
{
    /// <summary>
    /// The pictures the daily mini-game's windows and HUD draw (the approved concept screens, 2026-12-10): the game's own
    /// skin pieces plus the tower icons (Tools/blender/td_icons.py). One asset in Resources (MiniGameArt), filled by
    /// SetupProject, so the main menu's button and the game's scene draw the same.
    /// </summary>
    [CreateAssetMenu(menuName = "CityBuilder/Mini-game art")]
    public class TdArt : ScriptableObject
    {
        public const string ResourcePath = "MiniGameArt";

        public Sprite coin, crystal, hall, bolt, play, lockGlyph, trophy, upgrade, trash, cancel, back, band, greenButton, card;
        /// <summary>The sandbox HUD's glyphs: the menu, settings, home, the heart (lives).</summary>
        public Sprite menuGlyph, settingsGlyph, homeGlyph, heart;
        /// <summary>The first-run tutorial: the approved 3D glove, the dim's soft hole, the gold ring (Tools/minigame/tutorial_sprites.py).</summary>
        public Sprite tutHand, tutHole, tutRing, tutHoleRect, tutRingRect;
        [Tooltip("Archer, cannon, mage, ballista -- the order of TdTower.")]
        public Sprite[] towers = new Sprite[4];
        [Tooltip("The picker's card pictures: tower defence, match-3, sea run, pairs (DailyGameMenu.Games order).")]
        public Sprite[] gameCards = new Sprite[4];

        private static TdArt _instance;
        public static TdArt Instance => _instance != null ? _instance : _instance = UnityEngine.Resources.Load<TdArt>(ResourcePath);

        public Sprite Tower(TdTower t) => towers != null && (int)t < towers.Length ? towers[(int)t] : null;
    }
}
