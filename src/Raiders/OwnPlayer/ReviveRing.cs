using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Draws the ring that fills while a Raider revives another. It is hidden when no one does.
/// </summary>
/// <remarks>
/// Only two players see one. <see cref="UsePrompt"/> has it for the player who revives, and <see cref="DownedNotice"/>
/// for the player whose Raider is Downed. <see cref="Reviving"/> counts the progress.
/// </remarks>
public partial class ReviveRing(float radius, float width) : Node2D
{
    private const int Points = 64;

    private static readonly Color Filled = new(1, 1, 1, 0.8f);
    private static readonly Color Unfilled = new(1, 1, 1, 0.15f);

    private float _progress;

    // Godot itself makes one without arguments when it reloads the scripts.
    private ReviveRing()
        : this(0, 0)
    {
    }

    /// <summary>How much of it is filled, from 0 to 1, or nothing to hide it.</summary>
    public float? Progress
    {
        get => Visible ? _progress : null;
        set
        {
            Visible = value is not null;
            if (value is { } progress && progress != _progress)
            {
                _progress = progress;
                QueueRedraw();
            }
        }
    }

    public override void _Draw()
    {
        DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, Points, Unfilled, width, antialiased: true);
        if (_progress > 0)
        {
            // Starts at the top and runs clockwise.
            DrawArc(Vector2.Zero, radius, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * _progress, Points, Filled, width,
                antialiased: true);
        }
    }
}
