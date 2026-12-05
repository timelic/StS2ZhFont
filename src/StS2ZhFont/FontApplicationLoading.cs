using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.addons.mega_text;

namespace StS2ZhFont;

/// <summary>
/// Shows a modal status overlay before a synchronous font refresh starts.
/// Waiting briefly for the next frame is intentional: without it, the game
/// can enter the blocking refresh before it has rendered the overlay.
/// </summary>
internal static class FontApplicationLoading
{
    private const float RenderDelaySeconds = 0.05f;

    private static CanvasLayer? overlayLayer;
    private static MegaRichTextLabel? messageLabel;
    private static bool waitingToRun;
    private static bool running;

    internal static string GetLocalizedText(string key, string fallback) =>
        LocString.GetIfExists("settings_ui", key)?.GetFormattedText() ?? fallback;

    internal static void Run(string message, Action action)
    {
        if (running)
        {
            // ConfigReloaded can be raised while a custom font import is being
            // applied. Run that nested refresh before the outer operation ends.
            action();
            return;
        }

        RunStages(new[] { (message, action) });
    }

    internal static void RunStages(IReadOnlyList<(string Message, Action Action)> stages)
    {
        if (stages.Count == 0)
            return;

        if (running)
        {
            foreach ((_, Action action) in stages)
                action();
            return;
        }

        if (waitingToRun)
            return;

        SceneTree? tree = Engine.GetMainLoop() as SceneTree;
        if (tree?.Root is null)
        {
            foreach ((_, Action action) in stages)
                action();
            return;
        }

        waitingToRun = true;
        Show(tree, stages[0].Message);

        // A deferred call alone can still run before the next rendered frame.
        // The short timer gives the overlay a chance to become visible first.
        SceneTreeTimer timer = tree.CreateTimer(RenderDelaySeconds);
        timer.Timeout += () => ExecuteStage(tree, stages, 0);
    }

    private static void ExecuteStage(
        SceneTree tree,
        IReadOnlyList<(string Message, Action Action)> stages,
        int stageIndex)
    {
        running = true;
        try
        {
            stages[stageIndex].Action();
        }
        catch (Exception exception)
        {
            GD.PrintErr($"[StS2ZhFont] Font application failed: {exception.Message}");
            running = false;
            waitingToRun = false;
            Hide();
            return;
        }

        running = false;
        int nextStageIndex = stageIndex + 1;
        if (nextStageIndex >= stages.Count)
        {
            waitingToRun = false;
            Hide();
            return;
        }

        SetMessage(stages[nextStageIndex].Message);
        SceneTreeTimer timer = tree.CreateTimer(RenderDelaySeconds);
        timer.Timeout += () => ExecuteStage(tree, stages, nextStageIndex);
    }

    private static void Show(SceneTree tree, string message)
    {
        Hide();

        CanvasLayer layer = new()
        {
            Name = "StS2ZhFontApplicationLoading",
            Layer = 140,
        };
        Control shield = new()
        {
            Name = "Shield",
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        ColorRect dim = new()
        {
            Color = new Color(0, 0, 0, 0.68f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shield.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shield.AddChild(dim);
        layer.AddChild(shield);

        CenterContainer center = new()
        {
            Name = "Center",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        PanelContainer panel = new()
        {
            Name = "Panel",
            CustomMinimumSize = new Vector2(520, 128),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        StyleBoxFlat panelStyle = new()
        {
            BgColor = new Color(0.055f, 0.065f, 0.07f, 0.98f),
            BorderColor = new Color(0.72f, 0.62f, 0.34f, 0.9f),
        };
        panelStyle.SetBorderWidthAll(2);
        panelStyle.SetCornerRadiusAll(8);
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        center.AddChild(panel);
        layer.AddChild(center);

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 36);
        margin.AddThemeConstantOverride("margin_top", 28);
        margin.AddThemeConstantOverride("margin_right", 36);
        margin.AddThemeConstantOverride("margin_bottom", 28);
        panel.AddChild(margin);

        VBoxContainer content = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        margin.AddChild(content);

        MegaRichTextLabel label = new() { Text = message, BbcodeEnabled = true, ScrollActive = false, AutoSizeEnabled = false, MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None };
        label.AddThemeFontSizeOverride("normal_font_size", 30);
        label.Name = "Message";
        label.CustomMinimumSize = new Vector2(0, 56);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        content.AddChild(label);

        tree.Root.AddChild(layer);
        overlayLayer = layer;
        messageLabel = label;
    }

    private static void SetMessage(string message)
    {
        if (messageLabel is not null && GodotObject.IsInstanceValid(messageLabel))
            messageLabel.Text = message;
    }

    private static void Hide()
    {
        if (overlayLayer is null)
            return;

        if (GodotObject.IsInstanceValid(overlayLayer))
            overlayLayer.QueueFree();
        overlayLayer = null;
        messageLabel = null;
    }
}
