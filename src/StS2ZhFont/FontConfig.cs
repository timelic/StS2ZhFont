using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.addons.mega_text;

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
    public static bool EnableFontSpacingOptimization { get; set; } = true;

    [ConfigHideInUI]
    public static string SpectralCustomFont { get; set; } = string.Empty;

    [ConfigHideInUI]
    public static string KreonRegularCustomFont { get; set; } = string.Empty;

    [ConfigHideInUI]
    public static string KreonBoldCustomFont { get; set; } = string.Empty;

    [ConfigHideInUI]
    public static string BitterCustomFont { get; set; } = string.Empty;

    private Control? customFontWarningControl;
    private EventHandler? customFontWarningChangedHandler;
    private Action? customFontWarningReloadedHandler;

    public override void SetupConfigUI(Control optionContainer)
    {
        GenerateOptionsForAllProperties(optionContainer);
        AddFontSpacingOption(optionContainer);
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

    private void AddFontSpacingOption(Control optionContainer)
    {
        var property = typeof(StS2ZhFontConfig).GetProperty(
            nameof(EnableFontSpacingOptimization))
            ?? throw new InvalidOperationException(
                $"Could not find {nameof(EnableFontSpacingOptimization)}.");
        NConfigTickbox tickbox = CreateRawTickboxControl(property);
        Control title = CreateRawLabelControl(
            GetLocalizedText("ENABLE_FONT_SPACING_OPTIMIZATION.title"),
            28);
        title.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        optionContainer.AddChild(new NConfigOptionRow(
            ModPrefix,
            nameof(EnableFontSpacingOptimization),
            title,
            tickbox));
    }

    private void AddFontChangeWarning(Control optionContainer)
    {
        optionContainer.AddChild(CreateFullWidthWarning(
            "FONT_CHANGE_WARNING",
            "FontChangeWarning",
            includeTitle: false));
    }

    private void AddCustomFontWarning(Control optionContainer)
    {
        RemoveCustomFontWarningHandlers();

        customFontWarningControl = CreateFullWidthWarning(
            "CUSTOM_FONT_LAYOUT_WARNING",
            "CustomFontLayoutWarning");
        optionContainer.AddChild(customFontWarningControl);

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
        if (customFontWarningControl is not null)
            customFontWarningControl.Visible = HasAnyCustomFontSelected;
    }

    private Control CreateFullWidthWarning(
        string localizationKey,
        string nodeName,
        bool includeTitle = true)
    {
        string title = GetLocalizedText($"{localizationKey}.title");
        string body = GetLocalizedText($"{localizationKey}.body");
        MegaRichTextLabel label = CreateRawLabelControl(
            includeTitle ? $"[b]{title}[/b]  {body}" : body,
            24);
        label.Name = nodeName;
        label.CustomMinimumSize = new Vector2(0, 72);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.FitContent = true;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Center;
        return label;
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
