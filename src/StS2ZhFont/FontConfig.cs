using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using MegaCrit.Sts2.Core.Localization;

namespace StS2ZhFont;

internal enum SpectralFontChoice
{
    GameDefault,
    SiYuanYingSong,
    NanXiChuXiaSong,
    ChillJinShuSong,
    Custom,
}

internal enum KreonRegularFontChoice
{
    GameDefault,
    ZhenKai,
    TsangerJinKai,
    Custom,
}

internal enum KreonBoldFontChoice
{
    GameDefault,
    TsangerJinKai,
    Custom,
}

internal enum BitterFontChoice
{
    GameDefault,
    SweiSpringSugar,
    Custom,
}

internal enum CustomFontSlot
{
    Spectral,
    KreonRegular,
    KreonBold,
    Bitter,
}

internal sealed class StS2ZhFontConfig : SimpleModConfig
{
    [ConfigSection("FontSettings")]
    public static SpectralFontChoice SpectralFont { get; set; } = SpectralFontChoice.SiYuanYingSong;

    [ConfigVisibleIf(nameof(SpectralFont), SpectralFontChoice.Custom)]
    [ConfigButton("SelectFontFile")]
    private static void SelectSpectralCustomFont(ModConfig config) =>
        CustomFontStorage.OpenPicker(CustomFontSlot.Spectral, config);

    public static KreonRegularFontChoice KreonRegularFont { get; set; } = KreonRegularFontChoice.ZhenKai;

    [ConfigVisibleIf(nameof(KreonRegularFont), KreonRegularFontChoice.Custom)]
    [ConfigButton("SelectFontFile")]
    private static void SelectKreonRegularCustomFont(ModConfig config) =>
        CustomFontStorage.OpenPicker(CustomFontSlot.KreonRegular, config);

    public static KreonBoldFontChoice KreonBoldFont { get; set; } = KreonBoldFontChoice.TsangerJinKai;

    [ConfigVisibleIf(nameof(KreonBoldFont), KreonBoldFontChoice.Custom)]
    [ConfigButton("SelectFontFile")]
    private static void SelectKreonBoldCustomFont(ModConfig config) =>
        CustomFontStorage.OpenPicker(CustomFontSlot.KreonBold, config);

    public static BitterFontChoice BitterFont { get; set; } = BitterFontChoice.SweiSpringSugar;

    [ConfigVisibleIf(nameof(BitterFont), BitterFontChoice.Custom)]
    [ConfigButton("SelectFontFile")]
    private static void SelectBitterCustomFont(ModConfig config) =>
        CustomFontStorage.OpenPicker(CustomFontSlot.Bitter, config);

    public static bool EnableMsdfOptimization { get; set; } = true;

    [ConfigHideInUI]
    public static string SpectralCustomFont { get; set; } = string.Empty;

    [ConfigHideInUI]
    public static string KreonRegularCustomFont { get; set; } = string.Empty;

    [ConfigHideInUI]
    public static string KreonBoldCustomFont { get; set; } = string.Empty;

    [ConfigHideInUI]
    public static string BitterCustomFont { get; set; } = string.Empty;

    private NConfigOptionRow? customFontWarningRow;
    private EventHandler? customFontWarningChangedHandler;
    private Action? customFontWarningReloadedHandler;

    public override void SetupConfigUI(Control optionContainer)
    {
        GenerateOptionsForAllProperties(optionContainer);
        AddFontChangeWarning(optionContainer);
        AddCustomFontWarning(optionContainer);
        AddRestoreDefaultsButton(optionContainer);
        SetupFocusNeighbors(optionContainer);
    }

    public StS2ZhFontConfig()
    {
        ConfigChanged += (_, _) => SharedFontThemeManager.RefreshConfiguredOptions();
        OnConfigReloaded += SharedFontThemeManager.RefreshConfiguredOptions;
    }

    private void AddFontChangeWarning(Control optionContainer)
    {
        Control title = CreateRawLabelControl(GetLocalizedText("FONT_CHANGE_WARNING.title"), 28);
        title.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        var body = CreateRawLabelControl(
            GetLocalizedText("FONT_CHANGE_WARNING.body"),
            24);
        body.CustomMinimumSize = new Vector2(324, 96);
        body.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        body.SizeFlagsVertical = Control.SizeFlags.Fill;
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.FitContent = true;
        body.VerticalAlignment = VerticalAlignment.Center;

        optionContainer.AddChild(new NConfigOptionRow(
            ModPrefix,
            "FontChangeWarning",
            title,
            body));
    }

    private void AddCustomFontWarning(Control optionContainer)
    {
        RemoveCustomFontWarningHandlers();

        Control title = CreateRawLabelControl(GetLocalizedText("CUSTOM_FONT_LAYOUT_WARNING.title"), 28);
        title.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        var body = CreateRawLabelControl(
            GetLocalizedText("CUSTOM_FONT_LAYOUT_WARNING.body"),
            24);
        body.CustomMinimumSize = new Vector2(324, 96);
        body.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        body.SizeFlagsVertical = Control.SizeFlags.Fill;
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.FitContent = true;
        body.VerticalAlignment = VerticalAlignment.Center;

        customFontWarningRow = new NConfigOptionRow(
            ModPrefix,
            "CustomFontLayoutWarning",
            title,
            body);
        optionContainer.AddChild(customFontWarningRow);

        customFontWarningChangedHandler = (_, _) => UpdateCustomFontWarningVisibility();
        customFontWarningReloadedHandler = UpdateCustomFontWarningVisibility;
        ConfigChanged += customFontWarningChangedHandler;
        OnConfigReloaded += customFontWarningReloadedHandler;
        _configChangedHandlers.Add(customFontWarningChangedHandler);
        _configReloadedHandlers.Add(customFontWarningReloadedHandler);
        UpdateCustomFontWarningVisibility();
    }

    private void RemoveCustomFontWarningHandlers()
    {
        if (customFontWarningChangedHandler is not null)
            ConfigChanged -= customFontWarningChangedHandler;
        if (customFontWarningReloadedHandler is not null)
            OnConfigReloaded -= customFontWarningReloadedHandler;

        customFontWarningChangedHandler = null;
        customFontWarningReloadedHandler = null;
    }

    private void UpdateCustomFontWarningVisibility()
    {
        if (customFontWarningRow is not null)
            customFontWarningRow.Visible = HasAnyCustomFontSelected;
    }

    private static bool HasAnyCustomFontSelected =>
        SpectralFont == SpectralFontChoice.Custom
        || KreonRegularFont == KreonRegularFontChoice.Custom
        || KreonBoldFont == KreonBoldFontChoice.Custom
        || BitterFont == BitterFontChoice.Custom;

    private string GetLocalizedText(string key) =>
        LocString.GetIfExists("settings_ui", $"{ModPrefix}{key}")?.GetFormattedText()
        ?? key;
}
