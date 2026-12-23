using System;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// A Shot that flies through the Level. It makes Light along its path and stops at the first object that it touches.
/// </summary>
/// <remarks>
/// <para>Each computer moves its own copy of the Shot. But only the Host decides where it stops. The other computers
/// then move their copy to that spot.</para>
/// <para><see cref="Gun"/> makes the Shots.</para>
/// </remarks>
public partial class Shot : Node2D
{
    // A screen in about half a second.
    private const float TilesPerSecond = 60;
    // How long its Light stays where it stopped.
    private const float LingerSeconds = 0.5f;
    // Keeps its Light out of the wall it hit, where the wall would swallow it.
    private const float StopShortInPixels = 2;
    // Not a limit on its reach: only a way out for a Shot that has left the Level through a gap.
    private const float LostAfterSeconds = 10;
    private const float TrailInTiles = 0.75f;
    private const float TrailWidth = 2;

    private static readonly Color TrailColour = new(1, 0.95f, 0.8f);

    [Export] private WeaponLight _light = null!;

    private Vector2 _direction;
    private Rid _shooter;
    private Action<Vector2, ICharacter?>? _stoppedOnHost;
    private ICharacter? _directHit;
    private Vector2? _toldToStopAt;
    private float _flownSeconds;

    public bool IsFlying { get; private set; } = true;

    /// <param name="stoppedOnHost">Given only on the host, which decides where every Shot stops and what it hit.</param>
    public void Prepare(Vector2 from, float direction, Rid shooter, Action<Vector2, ICharacter?>? stoppedOnHost)
    {
        TopLevel = true;
        GlobalPosition = from;
        _direction = Vector2.FromAngle(direction);
        _shooter = shooter;
        _stoppedOnHost = stoppedOnHost;
    }

    public override void _Ready() => _light.Shine();

    /// <summary>For everyone but the host: where the host's Shot stopped, which may be ahead or behind.</summary>
    public void StopAt(Vector2 spot)
    {
        if (IsFlying && _direction.Dot(spot - GlobalPosition) > 0)
        {
            _toldToStopAt = spot;
            return;
        }

        GlobalPosition = spot;
        Stop();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsFlying)
        {
            return;
        }

        _flownSeconds += (float)delta;
        var step = _direction * Tiles.ToPixels(TilesPerSecond) * (float)delta;
        if (_toldToStopAt is { } told)
        {
            var reaches = _direction.Dot(told - GlobalPosition) <= step.Length();
            GlobalPosition = reaches ? told : GlobalPosition + step;
            if (reaches)
            {
                Stop();
            }
        }
        else if (FirstInTheWay(GlobalPosition + step) is { } hit)
        {
            // Only a guess for everyone but the host, until they hear where it really stopped.
            GlobalPosition = hit.Spot - _direction * StopShortInPixels;
            _directHit = hit.Body as ICharacter;
            Stop();
        }
        else if (_flownSeconds > LostAfterSeconds)
        {
            QueueFree();
        }
        else
        {
            GlobalPosition += step;
        }
    }

    public override void _Process(double delta)
    {
        if (!IsFlying && !_light.IsShining)
        {
            QueueFree();
        }
    }

    public override void _Draw()
    {
        if (IsFlying)
        {
            DrawLine(Vector2.Zero, -_direction * Tiles.ToPixels(TrailInTiles), TrailColour, TrailWidth);
        }
    }

    private (Vector2 Spot, GodotObject? Body)? FirstInTheWay(Vector2 to)
    {
        using var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, to, (uint)PhysicsLayers.BlocksShots,
            [_shooter]);
        var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        return hit.Count > 0 ? (hit["position"].AsVector2(), hit["collider"].AsGodotObject()) : null;
    }

    private void Stop()
    {
        IsFlying = false;
        QueueRedraw();
        _light.ShineFor(LingerSeconds);
        _stoppedOnHost?.Invoke(GlobalPosition, _directHit);
    }
}
