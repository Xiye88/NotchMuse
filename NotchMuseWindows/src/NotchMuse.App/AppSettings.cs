using System.Globalization;
using System.IO;
using System.Text.Json;
using NotchMuse.Core;

namespace NotchMuse.App;

public enum AppThemeMode
{
    System,
    Light,
    Dark
}

public enum LyricsDisplayMode
{
    Taskbar,
    TopIsland,
    FreeFloat
}

public enum LyricColorMode
{
    Solid,
    Gradient
}

public enum CapsuleBackgroundPreset
{
    SoftGray,
    FrostedPaper,
    ObsidianDark,
    SlateBlue,
    Transparent,
    Custom
}

public enum PlayerStopBehavior
{
    Hide,
    Keep
}

public enum MissingLyricsAnimationStyle
{
    VinylSeek,
    CassetteB,
    RunawayNotes,
    RadarPulse,
    FloatingCloud,
    EqualizerBounce
}

public enum AppearanceStylePreset
{
    Warm = 0,
    Minimal = 1,
    Soft = 2,
    Pure = 3,
    SunsetGlow = 4,
    SakuraMist = 5,
    ObsidianGold = 6,
    MintSoda = 7
}

public sealed class AppSettings
{
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.Light;
    public LyricsDisplayMode DisplayMode { get; set; } = LyricsDisplayMode.Taskbar;
    public LyricColorMode ColorMode { get; set; } = LyricColorMode.Solid;
    public string AccentHex { get; set; } = "#E06D1B";
    public string GradientEndHex { get; set; } = "#FF2E88";
    public double FontSize { get; set; } = 22;
    public double AnimationSpeed { get; set; } = 1.0;
    public double LyricOpacity { get; set; } = 1.0;
    public bool BackgroundCapsuleEnabled { get; set; } = true;
    public CapsuleBackgroundPreset CapsulePreset { get; set; } = CapsuleBackgroundPreset.SoftGray;
    public string CapsuleCustomHex { get; set; } = "#3E3E44";
    public double CapsuleBackgroundOpacity { get; set; } = 0.82;
    public AppearanceStylePreset StylePreset { get; set; } = AppearanceStylePreset.Warm;
    public string PlayerSelection { get; set; } = "auto";
    public string DefaultLaunchPlayer { get; set; } = "none";
    public PlayerStopBehavior StopBehavior { get; set; } = PlayerStopBehavior.Hide;
    public MissingLyricsAnimationStyle MissingLyricsStyle { get; set; } = MissingLyricsAnimationStyle.VinylSeek;
    public bool EnglishLanguage { get; set; } = DefaultEnglishLanguage();
    public bool BilingualEnabled { get; set; } = true;
    public double TimeOffsetSeconds { get; set; }
    public string DisplayScreen { get; set; } = "Primary";
    public bool OverlayLocked { get; set; }
    public bool FloatingVerticalLayout { get; set; }
    public bool FloatingDoubleLine { get; set; } = true;
    public bool InteractionSoundsEnabled { get; set; } = true;
    public bool AutoUpdateEnabled { get; set; } = true;
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool AnonymousAnalyticsEnabled { get; set; } = true;
    public Guid? AnonymousAnalyticsId { get; set; }
    public bool HasLaunched { get; set; }
    public double? FloatingLeft { get; set; }
    public double? FloatingTop { get; set; }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static bool DefaultEnglishLanguage(CultureInfo? uiCulture = null) =>
        AppLanguageDefaults.DefaultEnglishLanguage(uiCulture);

    public static bool IsTestBuild =>
        BuildProfile.IsTestVersion(
            UpdateService.CurrentVersion,
            Environment.GetEnvironmentVariable("NOTCHMUSE_PROFILE"));

    public static string DataDirectory =>
        BuildProfile.ResolveDataDirectory(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            IsTestBuild);

    private static string SettingsPath =>
        Path.Combine(DataDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var parsed = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                if (parsed is not null)
                {
                    parsed.FontSize = Math.Clamp(parsed.FontSize, 12, 40);
                    parsed.AnimationSpeed = Math.Clamp(parsed.AnimationSpeed, 0.5, 2.0);
                    parsed.LyricOpacity = Math.Clamp(parsed.LyricOpacity, 0.3, 1.0);
                    parsed.CapsuleBackgroundOpacity = Math.Clamp(parsed.CapsuleBackgroundOpacity, 0.3, 1.0);
                    parsed.TimeOffsetSeconds = Math.Clamp(parsed.TimeOffsetSeconds, -10, 10);
                    if (!parsed.BackgroundCapsuleEnabled && parsed.CapsulePreset == CapsuleBackgroundPreset.SoftGray)
                    {
                        parsed.CapsulePreset = CapsuleBackgroundPreset.Transparent;
                    }
                    return parsed;
                }
            }
        }
        catch (IOException) { }
        catch (JsonException) { }
        catch (UnauthorizedAccessException) { }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static (string Hex, double DefaultOpacity) GetCapsulePresetDefaults(CapsuleBackgroundPreset preset) => preset switch
    {
        CapsuleBackgroundPreset.SoftGray => ("#3E3E44", 0.82),
        CapsuleBackgroundPreset.FrostedPaper => ("#F8F6F1", 0.88),
        CapsuleBackgroundPreset.ObsidianDark => ("#18181C", 0.84),
        CapsuleBackgroundPreset.SlateBlue => ("#1E293B", 0.82),
        CapsuleBackgroundPreset.Transparent => ("#000000", 0.0),
        _ => ("#3E3E44", 0.82)
    };
}
