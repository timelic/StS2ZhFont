using System.Security.Cryptography;
using BaseLib.Config;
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

    internal static void OpenPicker(CustomFontSlot slot, ModConfig config)
    {
        SceneTree? tree = Engine.GetMainLoop() as SceneTree;
        if (tree?.Root is null)
        {
            ModConfig.ModConfigLogger.Error(
                "[StS2ZhFont] Cannot open the font picker because the scene tree is unavailable.");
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
            try
            {
                string storedFilename = Import(selectedPath);
                SetSelectedFont(slot, storedFilename);
                config.Save();
                config.ConfigReloaded();
            }
            catch (Exception exception)
            {
                ModConfig.ModConfigLogger.Error(
                    $"[StS2ZhFont] Could not import the selected font: {exception.Message}");
                Callable.From(ModConfig.ShowAndClearPendingErrors).CallDeferred();
            }
        };

        tree.Root.AddChild(dialog);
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
                StS2ZhFontConfig.SpectralCustomFont = storedFilename;
                StS2ZhFontConfig.SpectralFont = SpectralFontChoice.Custom;
                break;
            case CustomFontSlot.KreonRegular:
                StS2ZhFontConfig.KreonRegularCustomFont = storedFilename;
                StS2ZhFontConfig.KreonRegularFont = KreonRegularFontChoice.Custom;
                break;
            case CustomFontSlot.KreonBold:
                StS2ZhFontConfig.KreonBoldCustomFont = storedFilename;
                StS2ZhFontConfig.KreonBoldFont = KreonBoldFontChoice.Custom;
                break;
            case CustomFontSlot.Bitter:
                StS2ZhFontConfig.BitterCustomFont = storedFilename;
                StS2ZhFontConfig.BitterFont = BitterFontChoice.Custom;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(slot), slot, null);
        }
    }
}
