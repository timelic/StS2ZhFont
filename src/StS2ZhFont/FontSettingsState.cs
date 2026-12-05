using Godot;

namespace StS2ZhFont;

internal enum SpectralFontChoice
{
    GameDefault = 0,
    NativeChineseWithNativeEnglish = 1,
    SiYuanYingSong = 2,
    NanXiChuXiaSong = 3,
    ChillJinShuSong = 4,
    Custom = 5,
}

internal enum KreonRegularFontChoice
{
    GameDefault = 0,
    NativeChineseWithNativeEnglish = 1,
    ZhenKai = 2,
    TsangerJinKai = 3,
    Custom = 4,
}

internal enum KreonBoldFontChoice
{
    GameDefault = 0,
    NativeChineseWithNativeEnglish = 1,
    TsangerJinKai = 2,
    Custom = 3,
}

internal enum BitterFontChoice
{
    GameDefault = 0,
    NativeChineseWithNativeEnglish = 1,
    SweiSpringSugar = 2,
    Custom = 3,
}

internal enum CustomFontSlot
{
    Spectral,
    KreonRegular,
    KreonBold,
    Bitter,
}

internal static class FontSettingsState
{
    internal static Action? Save { get; set; }
    public static SpectralFontChoice SpectralFont { get; set; } = SpectralFontChoice.SiYuanYingSong;
    public static KreonRegularFontChoice KreonRegularFont { get; set; } = KreonRegularFontChoice.ZhenKai;
    public static KreonBoldFontChoice KreonBoldFont { get; set; } = KreonBoldFontChoice.TsangerJinKai;
    public static BitterFontChoice BitterFont { get; set; } = BitterFontChoice.SweiSpringSugar;
    public static bool UseNativeEnglishCharacters { get; set; } = true;
    public static bool EnableMsdfOptimization { get; set; } = true;
    public static bool EnableUiLayoutAdaptiveOptimization { get; set; } = true;
    public static bool EnableFontSpacingOptimization { get; set; } = true;
    public static string SpectralCustomFont { get; set; } = string.Empty;
    public static string KreonRegularCustomFont { get; set; } = string.Empty;
    public static string KreonBoldCustomFont { get; set; } = string.Empty;
    public static string BitterCustomFont { get; set; } = string.Empty;
    internal static void NormalizeLegacyNativeEnglishOptions(Action? save = null)
    {
        bool migrated = false;
        if ((int)SpectralFont == 1)
        {
            SpectralFont = SpectralFontChoice.GameDefault;
            migrated = true;
        }

        if ((int)KreonRegularFont == 1)
        {
            KreonRegularFont = KreonRegularFontChoice.GameDefault;
            migrated = true;
        }

        if ((int)KreonBoldFont == 1)
        {
            KreonBoldFont = KreonBoldFontChoice.GameDefault;
            migrated = true;
        }

        if ((int)BitterFont == 1)
        {
            BitterFont = BitterFontChoice.GameDefault;
            migrated = true;
        }

        if (!migrated)
        {
            return;
        }

        UseNativeEnglishCharacters = true;
        (save ?? Save)?.Invoke();
        GD.Print("[StS2ZhFont] Migrated the legacy native-Chinese/native-English font selections to the global option.");
    }

    internal static void NormalizeTraditionalChineseOptions(Action? save = null)
    {
        if (SpectralFont != SpectralFontChoice.SiYuanYingSong)
        {
            return;
        }

        // SiYuanYingSong is missing a substantial part of the game's
        // Traditional Chinese vocabulary. Persist the safe replacement so the
        // settings page and the active runtime selection stay in agreement.
        SpectralFont = SpectralFontChoice.ChillJinShuSong;
        (save ?? Save)?.Invoke();
        GD.Print("[StS2ZhFont] Traditional Chinese does not support SiYuanYingSong; switched title font to ChillJinshuSong.");
    }

}
