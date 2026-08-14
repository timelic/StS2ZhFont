using BaseLib.Config;

namespace StS2ZhFont;

internal enum SpectralFontChoice
{
    GameDefault,
    SiYuanYingSong,
    NanXiChuXiaSong,
    ChillJinShuSong,
}

internal enum KreonRegularFontChoice
{
    GameDefault,
    ZhenKai,
    TsangerJinKai,
}

internal enum KreonBoldFontChoice
{
    GameDefault,
    TsangerJinKai,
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

    public static KreonRegularFontChoice KreonRegularFont { get; set; } = KreonRegularFontChoice.ZhenKai;

    public static KreonBoldFontChoice KreonBoldFont { get; set; } = KreonBoldFontChoice.TsangerJinKai;

    public static BitterFontChoice BitterFont { get; set; } = BitterFontChoice.SweiSpringSugar;

    public static bool EnableMsdfOptimization { get; set; } = true;

    public StS2ZhFontConfig()
    {
        ConfigChanged += (_, _) => SharedFontThemeManager.RefreshConfiguredOptions();
        OnConfigReloaded += SharedFontThemeManager.RefreshConfiguredOptions;
    }
}
