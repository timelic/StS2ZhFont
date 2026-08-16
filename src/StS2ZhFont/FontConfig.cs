using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.addons.mega_text;
using System.Reflection;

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

internal sealed class StS2ZhFontConfig : SimpleModConfig
{
    private static StS2ZhFontConfig? instance;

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

    public static bool UseNativeEnglishCharacters { get; set; } = true;

    public static bool EnableMsdfOptimization { get; set; } = true;

    public static bool EnableUiLayoutAdaptiveOptimization { get; set; } = true;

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
        if (SharedFontThemeManager.IsTraditionalChineseLanguage(
                LocManager.Instance?.Language))
        {
            // Normalize before BaseLib reads the config property. This makes
            // the persisted value and the visible selection agree immediately
            // when the settings page is opened in Traditional Chinese.
            NormalizeTraditionalChineseOptions();
        }

        NormalizeLegacyNativeEnglishOptions();

        GenerateOptionsForAllProperties(optionContainer);
        optionContainer.AddChild(CreateDividerControl());
        AddFontSpacingOption(optionContainer);
        AddFontChangeWarning(optionContainer);
        AddCustomFontWarning(optionContainer);
        AddRestoreDefaultsButton(optionContainer);
        SetupFocusNeighbors(optionContainer);
    }

    public StS2ZhFontConfig()
    {
        instance = this;
        OnConfigReloaded += NormalizeLegacyNativeEnglishOptions;
        ConfigChanged += (_, _) => ShowFontRefreshLoading();
        OnConfigReloaded += ShowFontRefreshLoading;
    }

    private static void ShowFontRefreshLoading()
    {
        FontApplicationLoading.RunStages(new[]
        {
            (
                FontApplicationLoading.GetLocalizedText(
                    "STS2ZHFONT-FONT_APPLYING.title",
                    "Applying font, please wait"),
                (Action)(static () => { })),
            (
                FontApplicationLoading.GetLocalizedText(
                    "STS2ZHFONT-FONT_LOADING.title",
                    "Loading font resources"),
                (Action)SharedFontThemeManager.RefreshConfiguredOptions),
            (
                FontApplicationLoading.GetLocalizedText(
                    "STS2ZHFONT-FONT_REFRESHING.title",
                    "Refreshing interface"),
                (Action)(static () => { })),
        });
    }

    internal static void NormalizeLegacyNativeEnglishOptions()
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
        instance?.Save();
        GD.Print("[StS2ZhFont] Migrated the legacy native-Chinese/native-English font selections to the global option.");
    }

    internal static void NormalizeTraditionalChineseOptions()
    {
        if (SpectralFont != SpectralFontChoice.SiYuanYingSong)
        {
            return;
        }

        // SiYuanYingSong is missing a substantial part of the game's
        // Traditional Chinese vocabulary. Persist the safe replacement so the
        // settings page and the active runtime selection stay in agreement.
        SpectralFont = SpectralFontChoice.ChillJinShuSong;
        instance?.Save();
        GD.Print("[StS2ZhFont] Traditional Chinese does not support SiYuanYingSong; switched title font to ChillJinshuSong.");
    }

    private void AddFontSpacingOption(Control optionContainer)
    {
        var property = typeof(StS2ZhFontConfig).GetProperty(
            nameof(EnableFontSpacingOptimization))
            ?? throw new InvalidOperationException(
                $"Could not find {nameof(EnableFontSpacingOptimization)}.");
        optionContainer.AddChild(CreateToggleOption(property));
    }

    internal static bool TryCreateCustomFontButtonRow(
        SimpleModConfig config,
        MethodInfo method,
        out NConfigOptionRow? row)
    {
        row = null;
        if (config is not StS2ZhFontConfig fontConfig)
            return false;

        CustomFontSlot? slot = method.Name switch
        {
            nameof(SelectSpectralCustomFont) => CustomFontSlot.Spectral,
            nameof(SelectKreonRegularCustomFont) => CustomFontSlot.KreonRegular,
            nameof(SelectKreonBoldCustomFont) => CustomFontSlot.KreonBold,
            nameof(SelectBitterCustomFont) => CustomFontSlot.Bitter,
            _ => null,
        };
        if (slot is null)
            return false;

        row = fontConfig.CreateCustomFontButtonRow(
            method.Name,
            slot.Value,
            config);
        return true;
    }

    private NConfigOptionRow CreateCustomFontButtonRow(
        string rowLabelKey,
        CustomFontSlot slot,
        ModConfig config)
    {
        NConfigButton button = CreateRawButtonControl(
            GetLabelText("SelectFontFile"),
            () => CustomFontStorage.OpenPicker(slot, config));
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;

        HBoxContainer buttonLine = new()
        {
            Name = "CustomFontButtonLine",
            CustomMinimumSize = new Vector2(0, 64),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Control buttonSpacer = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        buttonLine.AddChild(buttonSpacer);
        buttonLine.AddChild(button);

        MegaRichTextLabel fontNameLabel = CreateRawLabelControl(
            GetCustomFontName(slot) ?? string.Empty,
            24);
        fontNameLabel.Name = "CustomFontName";
        fontNameLabel.CustomMinimumSize = new Vector2(0, 32);
        fontNameLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        fontNameLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        fontNameLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        fontNameLabel.HorizontalAlignment = HorizontalAlignment.Right;
        fontNameLabel.VerticalAlignment = VerticalAlignment.Center;

        VBoxContainer selector = new()
        {
            Name = "CustomFontSelector",
            CustomMinimumSize = new Vector2(0, 104),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        selector.AddChild(buttonLine);
        selector.AddChild(fontNameLabel);

        Action updateFontName = () =>
        {
            if (GodotObject.IsInstanceValid(fontNameLabel))
                fontNameLabel.Text = GetCustomFontName(slot) ?? string.Empty;
        };
        config.OnConfigReloaded += updateFontName;
        void RemoveFontNameHandler()
        {
            config.OnConfigReloaded -= updateFontName;
            fontNameLabel.TreeExiting -= RemoveFontNameHandler;
        }

        fontNameLabel.TreeExiting += RemoveFontNameHandler;

        NConfigOptionRow row = new(
            ModPrefix,
            rowLabelKey,
            CreateRawLabelControl(GetLabelText(rowLabelKey), 28),
            selector);
        selector.CustomMinimumSize = new Vector2(0, 104);
        return row;
    }

    private static string? GetCustomFontName(CustomFontSlot slot) => slot switch
    {
        CustomFontSlot.Spectral => CustomFontStorage.GetFontName(SpectralCustomFont),
        CustomFontSlot.KreonRegular => CustomFontStorage.GetFontName(KreonRegularCustomFont),
        CustomFontSlot.KreonBold => CustomFontStorage.GetFontName(KreonBoldCustomFont),
        CustomFontSlot.Bitter => CustomFontStorage.GetFontName(BitterCustomFont),
        _ => null,
    };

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
            "CustomFontLayoutWarning",
            includeTitle: false);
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

/// <summary>
/// BaseLib's settings dropdown is backed by a private list of enum items,
/// rather than Godot's OptionButton. Filter the legacy per-family native
/// English option before BaseLib turns that list into visible controls.
/// </summary>
[HarmonyLib.HarmonyPatch(typeof(NConfigDropdown), "Initialize")]
internal static class FontConfigDropdownPatch
{
    private static void Postfix(NConfigDropdown __instance, PropertyInfo property)
    {
        if (property.Name is not (
                nameof(StS2ZhFontConfig.SpectralFont)
                or nameof(StS2ZhFontConfig.KreonRegularFont)
                or nameof(StS2ZhFontConfig.KreonBoldFont)
                or nameof(StS2ZhFontConfig.BitterFont)))
        {
            return;
        }

        FieldInfo? itemsField = typeof(NConfigDropdown).GetField(
            "_items",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (itemsField is null)
        {
            GD.PrintErr(
                "[StS2ZhFont] Could not filter the font dropdown: BaseLib.NConfigDropdown._items was not found.");
            return;
        }

        if (itemsField.GetValue(__instance) is not System.Collections.IList items)
        {
            GD.PrintErr(
                "[StS2ZhFont] Could not filter the font dropdown: BaseLib returned an unexpected item list.");
            return;
        }

        for (int index = items.Count - 1; index >= 0; index--)
        {
            if (items[index] is not NConfigDropdownItem.ItemData item)
            {
                continue;
            }

            if (item.Value is Enum enumValue
                && enumValue.ToString() == "NativeChineseWithNativeEnglish")
            {
                items.RemoveAt(index);
                continue;
            }

            if (item.Value is SpectralFontChoice choice
                && SharedFontThemeManager.IsTraditionalChineseLanguage(
                    LocManager.Instance?.Language)
                && property.Name == nameof(StS2ZhFontConfig.SpectralFont)
                && choice == SpectralFontChoice.SiYuanYingSong)
            {
                items.RemoveAt(index);
            }
        }
    }
}

[HarmonyLib.HarmonyPatch(typeof(SimpleModConfig), "GenerateButtonRowFromMethod")]
internal static class FontConfigCustomButtonRowPatch
{
    private static bool Prefix(
        SimpleModConfig __instance,
        MethodInfo method,
        ref NConfigOptionRow __result)
    {
        if (!StS2ZhFontConfig.TryCreateCustomFontButtonRow(
                __instance,
                method,
                out NConfigOptionRow? row))
        {
            return true;
        }

        __result = row!;
        return false;
    }
}
