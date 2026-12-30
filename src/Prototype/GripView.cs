using System;
using Godot;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. Shows every player that a Focused beam has an Enemy in its grip. The picture of the Enemy trembles, and
/// this white copy of its body pulses over it. Both fade out while the Enemy is still slow after the beam.
/// </summary>
/// <remarks>Only the picture moves. The rules still have the Enemy where its body is.</remarks>
public partial class GripView : Polygon2D
{
    // The same for every screen. With a new place in each frame, a fast screen would only show a blur.
    private const float TremblesPerSecond = 30;

    // Once the Light has done its work, the Enemy calms down.
    private const float TrembleShareIfOpen = 0.5f;

    private const float WeakestOpacity = 0.05f;
    private const float StrongestOpacity = 0.2f;
    private const float PulseSeconds = 1.5f;
    private const float FadeInSeconds = 0.2f;

    private readonly Polygon2D _body;
    private readonly Polygon2D _head;

    // From 0 to 1.
    private float _strength;
    private float _trembleShare = 1;
    private float _clock;
    private float _untilNextTremble;

    public GripView(Polygon2D body, Polygon2D head)
    {
        (_body, _head) = (body, head);
        Name = nameof(GripView);
        Polygon = body.Polygon;
        // So Darkness hides it like the Enemy.
        UseParentMaterial = true;
        Color = Colors.Transparent;
    }

    /// <summary>For each frame.</summary>
    public void Show(Ward ward, bool isDead, PrototypeOptions options, float seconds)
    {
        _clock += seconds;
        FadeInOrOut(ward, isDead, seconds);
        var pulse = 0.5f + 0.5f * Mathf.Sin(_clock * Mathf.Tau / PulseSeconds);
        Color = new Color(1, 1, 1, Mathf.Lerp(WeakestOpacity, StrongestOpacity, pulse) * _strength);
        Tremble(options.TremblesByPixels * _trembleShare * _strength, seconds);
    }

    // --- Helpers ---

    private void FadeInOrOut(Ward ward, bool isDead, float seconds)
    {
        if (isDead)
        {
            _strength = 0;
        }
        else if (ward.Effect.HasFlag(LampEffect.InFocus))
        {
            _strength = Mathf.MoveToward(_strength, 1, seconds / FadeInSeconds);
            // Not after the beam, because the Ward closes again right away.
            _trembleShare = ward.OpenShare >= 1 ? TrembleShareIfOpen : 1;
        }
        else
        {
            _strength = Mathf.MoveToward(_strength, 0, seconds / WardHost.SecondsHeldAfterBeam);
        }
    }

    private void Tremble(float pixels, float seconds)
    {
        _untilNextTremble -= seconds;
        if (pixels > 0 && _untilNextTremble > 0)
        {
            return;
        }

        _untilNextTremble = 1 / TremblesPerSecond;
        // The figure of a big Enemy is larger, and would make this larger too.
        var offset = Vector2.FromAngle(Random.Shared.NextSingle() * Mathf.Tau) * pixels / GetParent<Node2D>().Scale.X;
        Position = _body.Position = _head.Position = offset;
    }
}
