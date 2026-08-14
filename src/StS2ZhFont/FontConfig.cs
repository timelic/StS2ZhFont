using BaseLib.Config;

namespace StS2ZhFont;

internal enum SpectralFontChoice
{
    GameDefault,
    SiYuanYingSong,
    NanXiChuXiaSong,
    ChillJinShuSong,
}

internal enum KreonFontChoice
{
    GameDefault,
    ZhenKai,
}

internal enum BitterFontChoice
{
    GameDefault,
    SweiSpringSugar,
}

internal sealed class StS2ZhFontConfig : SimpleModConfig
{
    [ConfigSection("FontSettings")]
    public static SpectralFontChoice SpectralFont { get; set; } = SpectralFontChoice.SiYuanYingSong;

    public static KreonFontChoice KreonFont { get; set; } = KreonFontChoice.ZhenKai;

    public static BitterFontChoice BitterFont { get; set; } = BitterFontChoice.SweiSpringSugar;

    public static bool EnableMsdfOptimization { get; set; } = true;

    public StS2ZhFontConfig()
    {
        ConfigChanged += (_, _) => SharedFontThemeManager.RefreshConfiguredOptions();
        OnConfigReloaded += SharedFontThemeManager.RefreshConfiguredOptions;
    }
}
