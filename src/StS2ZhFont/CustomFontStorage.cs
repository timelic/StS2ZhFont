using System.Security.Cryptography;
using Godot;
using MegaCrit.Sts2.Core.Localization;

namespace StS2ZhFont;

internal static class CustomFontStorage
{
    private const string CustomSourcePrefix = "custom:";
    private const long MaxFontFileSize = 128L * 1024L * 1024L;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ttf",
        ".otf",
        ".woff",
        ".woff2",
    };

    internal static string FontDirectory => Path.Combine(
        OS.GetUserDataDir(),
        "mod_data",
        "StS2ZhFont",
        "fonts");

    internal static void OpenPicker(
        CustomFontSlot slot,
        Action save,
        Action reload,
        Action<string>? reportError = null)
    {
        FontApplicationLoading.Run(
            FontApplicationLoading.GetLocalizedText(
                "STS2ZHFONT-CUSTOM_FONT_DIALOG_LOADING.title",
                "Opening font picker"),
            () => OpenPickerCore(slot, save, reload, reportError));
    }

    private static void OpenPickerCore(
        CustomFontSlot slot,
        Action save,
        Action reload,
        Action<string>? reportError)
    {
        SceneTree? tree = Engine.GetMainLoop() as SceneTree;
        if (tree?.Root is null)
        {
            ReportError(
                "[StS2ZhFont] Cannot open the font picker because the scene tree is unavailable.",
                reportError);
            return;
        }

        FileDialog dialog = new()
        {
            Title = LocString.GetIfExists(
                "settings_ui",
                "STS2ZHFONT-SELECT_FONT_DIALOG.title")?.GetFormattedText() ?? "Select a font file",
            FileMode = FileDialog.FileModeEnum.OpenFile,
            Access = FileDialog.AccessEnum.Filesystem,
            UseNativeDialog = true,
            Exclusive = true,
            Unresizable = false,
            Transparent = false,
            MinSize = new Vector2I(760, 520),
            Size = new Vector2I(760, 520),
        };
        dialog.AddFilter(
            "*.ttf,*.otf,*.woff,*.woff2",
            LocString.GetIfExists(
                "settings_ui",
                "STS2ZHFONT-SELECT_FONT_DIALOG.filter")?.GetFormattedText() ?? "Font files");

        bool closed = false;
        void CloseDialog()
        {
            if (closed)
                return;

            closed = true;
            if (GodotObject.IsInstanceValid(dialog))
                dialog.QueueFree();
        }

        dialog.Canceled += CloseDialog;
        dialog.CloseRequested += CloseDialog;
        dialog.FileSelected += selectedPath =>
        {
            CloseDialog();

            QueueImportAndApply(slot, selectedPath, save, reload, reportError);
        };

        PopupDialog(tree, dialog);
    }

    private static void QueueImportAndApply(
        CustomFontSlot slot,
        string selectedPath,
        Action save,
        Action reload,
        Action<string>? reportError)
    {
        string? storedFilename = null;
        bool failed = false;

        FontApplicationLoading.RunStages(new[]
        {
            (
                FontApplicationLoading.GetLocalizedText(
                    "STS2ZHFONT-CUSTOM_FONT_READING.title",
                    "Reading font file"),
                (Action)(() =>
                {
                    try
                    {
                        storedFilename = Import(selectedPath);
                    }
                    catch (Exception exception)
                    {
                        failed = true;
                        ReportError(
                            $"[StS2ZhFont] Could not import the selected font: {exception.Message}",
                            reportError);
                    }
                })),
            (
                FontApplicationLoading.GetLocalizedText(
                    "STS2ZHFONT-CUSTOM_FONT_SAVING.title",
                    "Saving font settings"),
                (Action)(() =>
                {
                    if (failed || storedFilename is null)
                        return;

                    try
                    {
                        SetSelectedFont(slot, storedFilename);
                        save();
                    }
                    catch (Exception exception)
                    {
                        failed = true;
                        ReportApplyFailure(exception, reportError);
                    }
                })),
            (
                FontApplicationLoading.GetLocalizedText(
                    "STS2ZHFONT-CUSTOM_FONT_APPLYING.title",
                    "Applying custom font"),
                (Action)(() =>
                {
                    if (failed || storedFilename is null)
                        return;

                    try
                    {
                        reload();
                    }
                    catch (Exception exception)
                    {
                        failed = true;
                        ReportApplyFailure(exception, reportError);
                    }
                })),
            (
                FontApplicationLoading.GetLocalizedText(
                    "STS2ZHFONT-CUSTOM_FONT_REFRESHING.title",
                    "Refreshing interface"),
                (Action)(static () => { })),
        });
    }

    private static void ReportApplyFailure(Exception exception, Action<string>? reportError)
    {
        // The file and config value may already be persisted at this point.
        // Report a runtime refresh failure accurately instead of mislabeling
        // it as an import/validation error.
        ReportError(
            "[StS2ZhFont] Font imported and saved, but the live font "
            + $"refresh failed: {exception.Message}",
            reportError);
    }

    private static void ReportError(string message, Action<string>? reportError)
    {
        if (reportError is not null)
        {
            reportError(message);
            return;
        }

        GD.PrintErr(message);
    }

    private static void PopupDialog(SceneTree tree, FileDialog dialog)
    {
        // BaseLib's settings page can be embedded inside another scene. Put
        // the picker in its own high CanvasLayer so it remains modal in that
        // case too, and restore the settings focus/mouse state on every close
        // path (including native dialog cancellation).
        CanvasLayer layer = new()
        {
            Name = "StS2ZhFontNativeFileDialogModal",
            Layer = 132,
        };
        Control shield = new()
        {
            Name = "Shield",
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        ColorRect dim = new()
        {
            Color = new Color(0, 0, 0, 0.45f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        shield.AddChild(dim);
        layer.AddChild(shield);
        layer.AddChild(dialog);

        Viewport viewport = tree.Root.GetViewport();
        Control? previousFocus = viewport.GuiGetFocusOwner();
        Input.MouseModeEnum previousMouseMode = Input.MouseMode;
        bool restored = false;

        void FitShield()
        {
            if (!GodotObject.IsInstanceValid(shield))
                return;

            shield.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }

        void RestoreModalState()
        {
            if (restored)
                return;

            restored = true;
            viewport.SizeChanged -= FitShield;
            Input.MouseMode = previousMouseMode;
            if (previousFocus is not null && GodotObject.IsInstanceValid(previousFocus))
                previousFocus.GrabFocus();
            if (GodotObject.IsInstanceValid(layer))
                layer.QueueFree();
        }

        dialog.TreeExiting += RestoreModalState;
        viewport.SizeChanged += FitShield;
        tree.Root.AddChild(layer);
        Callable.From(FitShield).CallDeferred();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        dialog.PopupCenteredRatio(0.55f);
    }

    internal static bool IsCustomSourceKey(string sourceKey) =>
        sourceKey.StartsWith(CustomSourcePrefix, StringComparison.Ordinal);

    internal static string ToSourceKey(string storedFilename) =>
        CustomSourcePrefix + storedFilename;

    internal static string? GetSourceKeyOrNull(string storedFilename)
    {
        if (string.IsNullOrWhiteSpace(storedFilename))
            return null;

        return TryGetStoredPath(storedFilename, out _) ? ToSourceKey(storedFilename) : null;
    }

    internal static string ResolveSourcePath(string sourceKey)
    {
        if (!IsCustomSourceKey(sourceKey))
            throw new ArgumentException("The source key is not a custom font key.", nameof(sourceKey));

        string storedFilename = sourceKey[CustomSourcePrefix.Length..];
        if (!TryGetStoredPath(storedFilename, out string? path))
            throw new FileNotFoundException("The stored custom font does not exist.", storedFilename);

        return path!;
    }

    internal static string? GetFontName(string storedFilename)
    {
        if (!TryGetStoredPath(storedFilename, out string? path))
            return null;

        try
        {
            FontFile font = new();
            if (font.LoadDynamicFont(path!) != Error.Ok)
                return null;

            string name = font.GetFontName();
            return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        }
        catch
        {
            // The settings page should remain usable even if a font's name
            // table cannot be read, while the font itself may still work.
            return null;
        }
    }

    private static string Import(string sourcePath)
    {
        string fullSourcePath = Path.GetFullPath(sourcePath);
        FileInfo sourceInfo = new(fullSourcePath);
        if (!sourceInfo.Exists)
            throw new FileNotFoundException("The selected file no longer exists.", fullSourcePath);
        if (!AllowedExtensions.Contains(sourceInfo.Extension))
            throw new InvalidDataException("Supported formats are TTF, OTF, WOFF and WOFF2.");
        if (sourceInfo.Length <= 0 || sourceInfo.Length > MaxFontFileSize)
            throw new InvalidDataException("The font file is empty or larger than 128 MiB.");

        FontFile probe = new();
        Error loadError = probe.LoadDynamicFont(fullSourcePath);
        if (loadError != Error.Ok)
            throw new InvalidDataException($"Godot could not load this font ({loadError}).");
        if (!probe.HasChar(0x4E2D))
            throw new InvalidDataException("The selected font does not contain the Chinese character 中.");

        string hash = ComputeSha256(fullSourcePath);
        string storedFilename = $"{hash}{sourceInfo.Extension.ToLowerInvariant()}";
        Directory.CreateDirectory(FontDirectory);
        string destinationPath = Path.Combine(FontDirectory, storedFilename);
        if (!File.Exists(destinationPath))
        {
            string temporaryPath = Path.Combine(
                FontDirectory,
                $".{storedFilename}.{Guid.NewGuid():N}.tmp");
            try
            {
                File.Copy(fullSourcePath, temporaryPath, overwrite: false);
                File.Move(temporaryPath, destinationPath, overwrite: false);
            }
            finally
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch
                {
                    // A failed cleanup is harmless; the next import can use a new temp name.
                }
            }
        }

        return storedFilename;
    }

    private static string ComputeSha256(string path)
    {
        using SHA256 sha256 = SHA256.Create();
        using FileStream stream = File.OpenRead(path);
        return Convert.ToHexString(sha256.ComputeHash(stream)).ToLowerInvariant();
    }

    private static bool TryGetStoredPath(string storedFilename, out string? path)
    {
        path = null;
        if (string.IsNullOrWhiteSpace(storedFilename)
            || Path.GetFileName(storedFilename) != storedFilename)
            return false;

        string root = Path.GetFullPath(FontDirectory);
        string candidate = Path.GetFullPath(Path.Combine(root, storedFilename));
        if (!candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return false;
        if (!File.Exists(candidate))
            return false;

        path = candidate;
        return true;
    }

    private static void SetSelectedFont(CustomFontSlot slot, string storedFilename)
    {
        switch (slot)
        {
            case CustomFontSlot.Spectral:
                FontSettingsState.SpectralCustomFont = storedFilename;
                FontSettingsState.SpectralFont = SpectralFontChoice.Custom;
                break;
            case CustomFontSlot.KreonRegular:
                FontSettingsState.KreonRegularCustomFont = storedFilename;
                FontSettingsState.KreonRegularFont = KreonRegularFontChoice.Custom;
                break;
            case CustomFontSlot.KreonBold:
                FontSettingsState.KreonBoldCustomFont = storedFilename;
                FontSettingsState.KreonBoldFont = KreonBoldFontChoice.Custom;
                break;
            case CustomFontSlot.Bitter:
                FontSettingsState.BitterCustomFont = storedFilename;
                FontSettingsState.BitterFont = BitterFontChoice.Custom;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(slot), slot, null);
        }
    }
}
