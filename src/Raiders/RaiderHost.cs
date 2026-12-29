using Godot;
using Raidiance.Prototype;
using Raidiance.Shared;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// The part of a <see cref="Raider"/> that is only on the computer of the Host. It moves the Raider, counts their Health
/// and decides if they can do what their player wants.
/// </summary>
/// <remarks>
/// <para>The Host has one for each Raider in the Party. <see cref="RaiderNetworkGateway"/> holds it, gives it what their
/// player wants, and sends the results to the players.</para>
/// <para><see cref="LastCheckedInput"/> has what the player wants, <see cref="HandsHost"/> does what the use key does,
/// and <see cref="Reviving"/> brings back a Downed Raider.</para>
/// </remarks>
public sealed class RaiderHost : IRevivable
{
    private readonly Raider _raider;
    private readonly RaiderNetworkGateway _network;
    private readonly Game _game;
    private readonly RaiderHealth _health = new();
    private readonly Reviving _reviving = new();
    private readonly LastCheckedInput _input;
    private readonly HandsHost _hands;
    // PROTOTYPE
    private readonly RaiderLampsHost _lamps;

    public RaiderHost(Raider raider, RaiderNetworkGateway network)
    {
        _raider = raider;
        _network = network;
        _game = Game.Of(raider);
        _input = new LastCheckedInput(raider.PlayerId, _health, _reviving);
        _hands = new HandsHost(raider.Hands);
        _lamps = new RaiderLampsHost(raider, _game.Options);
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
        _lamps.DecideWhatShines();
        _raider.Velocity = _input.Velocity * _lamps.SpeedShare;
        _raider.SlideUnlessStill();
        _raider.Aim = _input.Aim;
    }

    public void SteerIfAllowed(long senderId, Vector2 move, float aim) =>
        _input.KeepIfValid(senderId, move, aim);

    /// <summary>PROTOTYPE.</summary>
    public void UseLampsIfAllowed(long senderId, LampWish wish)
    {
        if (_input.IsOwner(senderId))
        {
            _lamps.KeepIfValid(wish);
        }
    }

    public void UseIfAllowed(long senderId, NodePath path, Usage usage)
    {
        if (_input.SenderMayAct(senderId)
            && FindUsable(path) is { } thing
            && _hands.MayUse(_raider.GlobalPosition, thing, usage))
        {
            _hands.UseOrLetGo(_raider, thing);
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

    /// <summary>
    /// The Raider of this player attacks, and everyone else has to see it. How fast someone attacks is not checked.
    /// </summary>
    /// <param name="variant">The number from <see cref="Weapon.AttackStarted"/>.</param>
    public void PassOnAttackIfAllowed(long senderId, int variant)
    {
        // Their computer may not have known yet that they cannot attack.
        if (_input.IsOwner(senderId) && _raider.CanAttack)
        {
            _raider.Weapon?.MakeAttackNoiseOnHost();
            _network.HostTellsToShowAttack(variant);
        }
    }

    /// <summary>The attack of this player touched an Enemy, which their computer decides.</summary>
    public void PassOnContactIfAllowed(long senderId, NodePath enemy)
    {
        // It may have died while the message was under way, and their computer may not have known yet that they
        // cannot attack.
        if (_input.IsOwner(senderId) && _raider.CanAttack && IAttackable.Find(_raider, enemy) is not null)
        {
            _network.HostTellsToShowContact(enemy);
        }
    }

    public void LetGoIfHolding() => _hands.LetGoIfHolding();

    /// <summary>An Enemy's Strike hit the Raider, from where the Enemy stood.</summary>
    public void TakeStrikeIfPossible(Vector2 from)
    {
        if (_raider.IsDowned || _game.IsDecided)
        {
            return;
        }

        _reviving.Cancel();
        // PROTOTYPE: only the Health is spared, so that the player still notices each Strike.
        if (!_game.Options.AreRaidersInvincible)
        {
            _health.TakeStrike();
        }

        _raider.IsDowned = _health.IsDowned;
        if (_raider.IsDowned)
        {
            LetGoIfHolding();
        }

        _network.HostTellsToShowStrike(_health.Fraction, from - _raider.GlobalPosition);
    }

    public void StandUp()
    {
        _health.StandUp();
        _raider.IsDowned = false;
        _network.HostTellsToShowRevive(_health.Fraction);
    }

    // --- Helpers ---

    // The path comes from another computer, so it can lead to anything or to nothing.
    private IUsable? FindUsable(NodePath path) =>
        _raider.GetNodeOrNull(path) is IUsable thing and Node node && IUsable.All.Has(node) ? thing : null;

    private void ShareReviving()
    {
        _raider.RevivesPlayerId = _reviving.Whom?.PlayerId ?? 0;
        _raider.ReviveProgress = _reviving.Progress;
    }
}
