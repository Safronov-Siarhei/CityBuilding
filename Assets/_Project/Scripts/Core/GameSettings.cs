using System;
using UnityEngine;

namespace CityBuilder.Core
{
    /// <summary>How the land the player has not explored yet is drawn (see Maps.FogOfWarManager).</summary>
    public enum FogStyle
    {
        /// <summary>Drifting white cloud.</summary>
        Clouds = 0,

        /// <summary>An old map on parchment: ink outlines of the rivers, hills and forests under it.</summary>
        Parchment = 1,
    }

    /// <summary>
    /// The HUD's look, picked in the settings (see UI.HudSkinApplier). Classic, Soft and Glass
    /// differ only in how the pieces are drawn; Dock also moves them -- the build menu sits in a
    /// wooden dock along the bottom and the resources on a rail along the top.
    /// </summary>
    public enum HudSkin
    {
        /// <summary>А: parchment pills, dark wood and gold, round buttons.</summary>
        Classic = 0,

        /// <summary>В: light panels without outlines, soft shadows, orange and blue buttons.</summary>
        Soft = 1,

        /// <summary>Г: translucent dark capsules with a gold hairline.</summary>
        Glass = 2,

        /// <summary>Д: Classic's wood, laid out as a top rail and a bottom dock.</summary>
        Dock = 3,
    }

    /// <summary>
    /// The season the maps are dressed in (Maps.SeasonStyle; Tools/blender/seasons.py). The user,
    /// 2026-10-24: a style per season now, how the player comes by them is decided later -- until
    /// then it is a plain choice in the settings.
    /// </summary>
    public enum MapSeason
    {
        Summer = 0,
        Autumn = 1,
        Winter = 2,
        Spring = 3,
    }

    /// <summary>
    /// The look a map is played in, picked in the menu's sandbox and invasion screens (the user,
    /// 2026-10-25: the round theme buttons; replaces the settings' season and invasion-map rows).
    /// The four seasons dress any map (Maps.SeasonStyle); the New Year is its own Invasion map.
    /// Ordered as the buttons stand.
    /// </summary>
    public enum MapTheme
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3,
        NewYear = 4,
    }

    /// <summary>
    /// The player's own preferences that are not the language (Localization keeps that one), kept
    /// across sessions in PlayerPrefs. A change is announced, so whatever draws by a setting can
    /// follow it at once.
    /// </summary>
    public static class GameSettings
    {
        // The ".v2" is deliberate: the default changed from clouds to parchment (2026-10-14), and
        // a fresh key is what makes everyone who tried the switch while clouds were the default
        // start on parchment once. Nobody had a real choice to lose -- the game is not released.
        private const string FogStyleKey = "settings.fog_style.v2";

        /// <summary>What the fog looks like until the player picks otherwise.</summary>
        public const FogStyle DefaultFogStyle = FogStyle.Parchment;

        private const string HudSkinKey = "settings.hud_skin";

        /// <summary>The HUD's look until the player picks another.</summary>
        public const HudSkin DefaultHudSkin = HudSkin.Classic;

        private const string SandboxThemeKey = "menu.sandbox_theme";
        private const string InvasionThemeKey = "menu.invasion_theme";
        private static MapTheme? _sandboxTheme, _invasionTheme;

        /// <summary>The theme last picked in the sandbox screen: the next new game's.</summary>
        public static MapTheme SandboxTheme
        {
            get => _sandboxTheme ??= LoadTheme(SandboxThemeKey);
            set => SaveTheme(SandboxThemeKey, ref _sandboxTheme, value);
        }

        /// <summary>The theme last picked in the invasion screen: the next run's (InvasionMode.RunMapId).</summary>
        public static MapTheme InvasionTheme
        {
            get => _invasionTheme ??= LoadTheme(InvasionThemeKey);
            set => SaveTheme(InvasionThemeKey, ref _invasionTheme, value);
        }

        private static MapTheme LoadTheme(string key)
        {
            var saved = PlayerPrefs.GetInt(key, (int)MapTheme.Summer);
            return Enum.IsDefined(typeof(MapTheme), saved) ? (MapTheme)saved : MapTheme.Summer;
        }

        private static void SaveTheme(string key, ref MapTheme? cached, MapTheme value)
        {
            if (cached == value) return;
            cached = value;
            CityBuilder.Core.Prefs.SetInt(key, (int)value);
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }

        private static bool _loaded;
        private static FogStyle _fogStyle;
        private static bool _hudSkinLoaded;
        private static HudSkin _hudSkin;

        public static event Action OnChanged;

        // the player's loudness of the music and of everything else (the user, 2026-11-17: in the settings), 0..1
        private const string MusicVolumeKey = "settings.music_volume";
        private const string SfxVolumeKey = "settings.sfx_volume";
        private static float? _musicVolume, _sfxVolume;

        // how far the map flies under a dragging finger (the user, 2026-12-18: «чувствительность касаний для полёта камеры»):
        // the slider 0..1 spans camera_sensitivity_min..max, 1 = the ground stays under the finger
        private const string CameraSpeedKey = "settings.camera_speed";
        private static float? _cameraSpeed;

        /// <summary>The «Скорость камеры» slider, 0..1 (its default is the place of x1).</summary>
        public static float CameraSpeedSlider
        {
            get => _cameraSpeed ??= Mathf.Clamp01(PlayerPrefs.GetFloat(CameraSpeedKey, SliderFor(1f)));
            set { _cameraSpeed = Mathf.Clamp01(value); CityBuilder.Core.Prefs.SetFloat(CameraSpeedKey, _cameraSpeed.Value); }
        }

        /// <summary>How many times faster than the finger the map moves when dragged.</summary>
        public static float CameraSensitivity => Mathf.Lerp(CameraMin, CameraMax, CameraSpeedSlider);

        private static float CameraMin => BalanceConfig.Instance != null ? BalanceConfig.Instance.CameraSensitivityMin : 0.5f;
        private static float CameraMax => BalanceConfig.Instance != null ? BalanceConfig.Instance.CameraSensitivityMax : 2.5f;
        private static float SliderFor(float factor) => CameraMax > CameraMin ? Mathf.Clamp01((factor - CameraMin) / (CameraMax - CameraMin)) : 0.5f;

        /// <summary>The «Музыка» slider: multiplies the sheet's music loudness (MusicPlayer, the campaign's music).</summary>
        public static float MusicVolume
        {
            get => _musicVolume ??= Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
            set { _musicVolume = Mathf.Clamp01(value); CityBuilder.Core.Prefs.SetFloat(MusicVolumeKey, _musicVolume.Value); }
        }

        /// <summary>The «Эффекты» slider: multiplies every other sound (building, combat, clicks, the campaign's sounds).</summary>
        public static float SfxVolume
        {
            get => _sfxVolume ??= Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
            set { _sfxVolume = Mathf.Clamp01(value); CityBuilder.Core.Prefs.SetFloat(SfxVolumeKey, _sfxVolume.Value); }
        }

        public static FogStyle FogStyle
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    var saved = PlayerPrefs.GetInt(FogStyleKey, (int)DefaultFogStyle);
                    _fogStyle = Enum.IsDefined(typeof(FogStyle), saved) ? (FogStyle)saved : DefaultFogStyle;
                }
                return _fogStyle;
            }
            set
            {
                if (_loaded && _fogStyle == value) return;
                _loaded = true;
                _fogStyle = value;
                CityBuilder.Core.Prefs.SetInt(FogStyleKey, (int)value);
                PlayerPrefs.Save();
                OnChanged?.Invoke();
            }
        }

        public static HudSkin HudSkin
        {
            get
            {
                if (!_hudSkinLoaded)
                {
                    _hudSkinLoaded = true;
                    var saved = PlayerPrefs.GetInt(HudSkinKey, (int)DefaultHudSkin);
                    _hudSkin = Enum.IsDefined(typeof(HudSkin), saved) ? (HudSkin)saved : DefaultHudSkin;
                }
                return _hudSkin;
            }
            set
            {
                if (_hudSkinLoaded && _hudSkin == value) return;
                _hudSkinLoaded = true;
                _hudSkin = value;
                CityBuilder.Core.Prefs.SetInt(HudSkinKey, (int)value);
                PlayerPrefs.Save();
                OnChanged?.Invoke();
            }
        }

        /// <summary>Forgets the cached values so the next read comes from PlayerPrefs again -- for tests.</summary>
        public static void ReloadForTests()
        {
            _loaded = false;
            _hudSkinLoaded = false;
            _musicVolume = _sfxVolume = null;
            _sandboxTheme = null;
            _invasionTheme = null;
        }
    }
}
