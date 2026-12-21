using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// A subtle red circle on the outline of a hurt Stalker that shrinks to an arc as its health drops. It is drawn with the
/// Stalker's material, so that it shows only where the Stalker can be seen, and it stays upright while the
/// Stalker turns.
/// </summary>
public partial class HealthCircle : Node2D
{
    // Reaches no further out than the Stalker's own body, or it would show in Light that the Stalker is not in.
    private const float Radius = 14;
    private const float Width = 2;
    private const int Points = 48;
    private static readonly Color Red = new(0.85f, 0.1f, 0.1f, 0.55f);

    private Stalker _stalker = null!;
    private float _drawnHealth = Stalker.MaxHealth;

    public override void _Ready()
    {
        _stalker = GetParent<Stalker>();
        TopLevel = true;
    }

    public override void _Process(double delta)
    {
        GlobalPosition = _stalker.Figure.GlobalPosition;
        Visible = HealthArc.IsShown(_stalker.HealthLeft, Stalker.MaxHealth);
        if (Visible && _drawnHealth != _stalker.HealthLeft)
        {
            _drawnHealth = _stalker.HealthLeft;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var sweep = (float)HealthArc.Sweep(_stalker.HealthLeft, Stalker.MaxHealth);
        // Starts at the top and runs clockwise, so that the arc empties from the end.
        DrawArc(Vector2.Zero, Radius, -Mathf.Pi / 2, -Mathf.Pi / 2 + sweep, Points, Red, Width, antialiased: true);
    }
}
