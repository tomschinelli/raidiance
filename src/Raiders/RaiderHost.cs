using Godot;
using Raidiance.Shared;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// The part of a <see cref="Raider"/> that is only on the computer of the Host. It moves the Raider, counts their Health
/// and decides if they can do what their player wants.
/// </summary>
/// <remarks>
/// <para>The Host has one for each Raider in the Party. The Raider sends the results to the players.</para>
/// <para><see cref="LastCheckedInput"/> has what the player wants, and <see cref="Reviving"/> brings back a Downed
/// Raider.</para>
/// </remarks>
public sealed class RaiderHost : IRevivable
{
    private readonly Raider _raider;
    private readonly Weapon _weapon;
    private readonly Game _game;
    private readonly RaiderHealth _health = new();
    private readonly Reviving _reviving = new();
    private readonly LastCheckedInput _input;

    public RaiderHost(Raider raider, Weapon weapon)
    {
        _raider = raider;
        _weapon = weapon;
        _game = Game.Of(raider);
        _input = new LastCheckedInput(raider.PlayerId, _health, _reviving);
        _reviving.Changed += ShareReviving;
    }

    public long PlayerId => _raider.PlayerId;

    public float HealthFraction => _health.Fraction;

    // The Raider is gone once their player has left the game.
    public bool CanBeRevived => GodotObject.IsInstanceValid(_raider) && _raider.IsDowned;

    /// <summary>For the Raider to call in each physics tick.</summary>
    public void MoveAndAct(float seconds)
    {
        _health.Tick(seconds);
        _reviving.ContinueIfStarted(seconds);
        _input.Tick(seconds);
        _raider.Velocity = _input.Velocity;
        _raider.SlideUnlessStill();
        _raider.Aim = _input.Aim;
        _weapon.Hold(_input.TriggerHeld && !_raider.Hands.AreFull, seconds);
    }

    public void SteerIfAllowed(long senderId, Vector2 move, float aim, bool triggerHeld) =>
        _input.KeepIfValid(senderId, move, aim, triggerHeld);

    public void UseIfAllowed(long senderId, NodePath path, Usage usage)
    {
        if (_input.MayUse(senderId)
            && _raider.GetNodeOrNull(path) is IUsable thing and Node node
            && IUsable.All.Has(node)
            && _raider.Hands.MayUse(_raider.GlobalPosition, thing, usage))
        {
            _raider.Hands.Use(_raider, thing);
        }
    }

    public void StartReviving(RaiderHost downed) => _reviving.Start(downed);

    public void StopRevivingIfAllowed(long senderId)
    {
        if (_input.IsOwner(senderId))
        {
            _reviving.Cancel();
        }
    }

    /// <summary>An Enemy's Strike hit the Raider, from where the Enemy stood.</summary>
    public void TakeStrikeIfPossible(Vector2 from)
    {
        if (_raider.IsDowned || _game.IsDecided)
        {
            return;
        }

        _reviving.Cancel();
        _health.TakeStrike();
        _raider.IsDowned = _health.IsDowned;
        if (_raider.IsDowned)
        {
            _raider.Hands.LetGo();
        }

        _raider.HostTellsToShowStrike(_health.Fraction, from - _raider.GlobalPosition);
    }

    public void StandUp()
    {
        _health.StandUp();
        _raider.IsDowned = false;
        _raider.HostTellsToShowRevive(_health.Fraction);
    }

    private void ShareReviving()
    {
        _raider.RevivesPlayerId = _reviving.Whom?.PlayerId ?? 0;
        _raider.ReviveProgress = _reviving.Progress;
    }
}
