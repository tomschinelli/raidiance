using Godot;
using Raidiance.Levels;

namespace Raidiance.Sight;

/// <summary>
/// Limits this player's screen to what their own Raider can see. A hidden light at the Raider's eye
/// draws a mask, white where they can see; characters and the cover over the Level both read it.
/// </summary>
/// <remarks>Not a Node2D: what only the mask draws must have no parent that the screen draws.</remarks>
public partial class LineOfSight : Node
{
    private static readonly StringName MaskParameter = "line_of_sight";

    [Export] private SubViewport _mask = null!;
    [Export] private Node2D _eye = null!;
    [Export] private ShaderMaterial _fieldOfView = null!;
    [Export] private ShaderMaterial _cover = null!;
    [Export] private ShaderMaterial _character = null!;

    public override void _Ready()
    {
        var screen = GetViewport();
        _mask.World2D = screen.World2D;
        _mask.CanvasCullMask = _eye.VisibilityLayer;
        screen.CanvasCullMask &= ~_eye.VisibilityLayer;

        _fieldOfView.SetShaderParameter("half_angle", Mathf.DegToRad(Look.FieldOfViewInDegrees / 2));
        _fieldOfView.SetShaderParameter("side_softness", Mathf.DegToRad(Look.SideSoftnessInDegrees));
        _fieldOfView.SetShaderParameter("always_seen_radius", Tiles.ToPixels(Look.AlwaysSeenRadiusInTiles));
        _cover.SetShaderParameter("glow", Look.GlowOutside);
        _cover.SetShaderParameter("brightness", Look.BrightnessOutside);
        _cover.SetShaderParameter(MaskParameter, _mask.GetTexture());
        _character.SetShaderParameter(MaskParameter, _mask.GetTexture());

        RenderingServer.FramePreDraw += MatchScreen;
    }

    public override void _ExitTree() => RenderingServer.FramePreDraw -= MatchScreen;

    public void LookFrom(Vector2 position, float aim)
    {
        _eye.GlobalPosition = position;
        _eye.GlobalRotation = aim;
    }

    // As late as possible, because the camera still moves after every _Process.
    private void MatchScreen()
    {
        var screen = GetViewport();
        _mask.Size = GetWindow().Size;
        _mask.CanvasTransform = screen.GetStretchTransform() * screen.CanvasTransform;
    }
}
