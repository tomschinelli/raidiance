using Godot;
using Raidiance.Shared;

namespace Raidiance.Sight;

/// <summary>
/// Hides all that the Raider of this player cannot see. This is the effect that limits the view on the screen.
/// </summary>
/// <remarks>
/// <para>A hidden light at the position of the Raider draws a mask. The mask is white where the Raider can see. The
/// shaders of the characters and of the dark cover use this mask.</para>
/// <para>For a Downed Raider, the cover also removes most of the color from the full picture.</para>
/// <para>This class only changes the picture. For the rules, see <see cref="LevelOverseer"/>. For the values, see
/// <see cref="Look"/>.</para>
/// <para>It is not a Node2D. A node that only the mask draws must not have a parent that the screen draws.</para>
/// </remarks>
public partial class LineOfSight : Node
{
    private static readonly StringName MaskParameter = "line_of_sight";

    [Export] private SubViewport _mask = null!;
    [Export] private Node2D _eye = null!;
    [Export] private ShaderMaterial _cover = null!;
    [Export] private ShaderMaterial _character = null!;

    public override void _Ready()
    {
        var screen = GetViewport();
        _mask.World2D = screen.World2D;
        _mask.CanvasCullMask = _eye.VisibilityLayer;
        screen.CanvasCullMask &= ~_eye.VisibilityLayer;

        _cover.SetShaderParameter("glow", Look.GlowOutside);
        _cover.SetShaderParameter("brightness", Look.BrightnessOutside);
        _cover.SetShaderParameter(MaskParameter, _mask.GetTexture());
        _character.SetShaderParameter(MaskParameter, _mask.GetTexture());

        RenderingServer.FramePreDraw += MatchScreen;
    }

    public override void _ExitTree() => RenderingServer.FramePreDraw -= MatchScreen;

    /// <summary>Takes most of the colour out of the picture, for a Raider who is Downed, or gives it back.</summary>
    public void WashOut(bool isWashedOut) =>
        _cover.SetShaderParameter("colour_left", isWashedOut ? Look.ColourLeftWhileDowned : 1);

    public void LookFrom(Vector2 position)
    {
        _eye.GlobalPosition = position;
    }

    // As late as possible, because the camera still moves after every _Process.
    private void MatchScreen()
    {
        var screen = GetViewport();
        _mask.Size = GetWindow().Size;
        _mask.CanvasTransform = screen.GetStretchTransform() * screen.CanvasTransform;
    }
}
