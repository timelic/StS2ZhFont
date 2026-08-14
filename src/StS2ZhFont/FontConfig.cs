using BaseLib.Config;

namespace StS2ZhFont;

internal enum SpectralFontChoice
{
    SiYuanYingSong,
    NanXiChuXiaSong,
    ChillJinShuSong,
}

internal sealed class StS2ZhFontConfig : SimpleModConfig
{
    [ConfigSection("FontSettings")]
    public static SpectralFontChoice SpectralFont { get; set; } = SpectralFontChoice.SiYuanYingSong;

    public StS2ZhFontConfig()
    {
        ConfigChanged += (_, _) => SharedFontThemeManager.RefreshConfiguredSpectralFont();
        OnConfigReloaded += SharedFontThemeManager.RefreshConfiguredSpectralFont;
    }
}
