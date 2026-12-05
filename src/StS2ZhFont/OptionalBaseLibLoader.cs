using System.Reflection;
using System.Runtime.Loader;
using Godot;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Modding;

namespace StS2ZhFont;

internal static class OptionalBaseLibLoader
{
    private const string MinBaseLibVersionText = "3.4.4";
    private static bool handled;

    internal static void Start()
    {
        ModManager.OnModDetected += OnDetected;
        foreach (var mod in ModManager.GetLoadedMods())
        {
            if (mod.manifest?.id == "BaseLib")
            {
                OnDetected(mod);
                break;
            }
        }
    }

    private static void OnDetected(Mod mod)
    {
        if (handled || mod.manifest?.id != "BaseLib" || mod.state != ModLoadState.Loaded)
            return;

        handled = true;
        ModManager.OnModDetected -= OnDetected;

        SemanticVersion? version = mod.version;
        if (version is null && mod.manifest.version is not null)
        {
            SemanticVersion.TryFromString(mod.manifest.version, out version);
        }

        if (!SemanticVersion.TryFromString(MinBaseLibVersionText, out SemanticVersion? minVersion)
            || version is null
            || version.CompareTo(minVersion) < 0)
        {
            GD.PushWarning($"[StS2ZhFont] BaseLib {mod.manifest.version ?? "<unknown>"} is older than {MinBaseLibVersionText} or invalid; settings menu disabled.");
            return;
        }

        try
        {
            string bridgePath = $"res://{MainFile.ModId}/StS2ZhFont.BaseLibBridge.dll";
            byte[] bytes = Godot.FileAccess.GetFileAsBytes(bridgePath);
            if (bytes.Length == 0)
            {
                GD.PrintErr($"[StS2ZhFont] BaseLib settings bridge resource was missing or empty: {bridgePath}");
                return;
            }

            var context = AssemblyLoadContext.GetLoadContext(typeof(MainFile).Assembly)
                ?? throw new InvalidOperationException("Assembly load context unavailable");
            var assembly = context.LoadFromStream(new MemoryStream(bytes));
            assembly.GetType("StS2ZhFont.BaseLibBridge", true)!
                .GetMethod("Initialize", BindingFlags.Public | BindingFlags.Static)!
                .Invoke(null, new object[] { MainFile.ModId });
        }
        catch (Exception e)
        {
            GD.PrintErr($"[StS2ZhFont] BaseLib settings bridge failed: {e}");
        }
    }
}
