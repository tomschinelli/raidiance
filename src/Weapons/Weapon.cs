using System;
using System.Collections.Generic;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// The base class of all Weapons. A Raider uses a Weapon to attack with Light.
/// </summary>
/// <remarks>
/// <para>Each type of Weapon decides how it attacks, what limits it and how it sounds. At this time, <see cref="Sword"/>
/// is the only type.</para>
/// <para>This class has what all types of Weapon can use: the Raider who holds it, the way that an attack goes to the
/// other computers, and the noise that Enemies Sense.</para>
/// <para>On the computer of the player who attacks, the Weapon decides when an attack starts and which Enemy it touches.
/// It only reports both. On every computer, <see cref="ShowAttack"/> and <see cref="ShowContact"/> show them.
/// <c>docs/architecture/weapon-setup.md</c> has the steps.</para>
/// </remarks>
public abstract partial class Weapon : Node2D
{
    /// <summary>
    /// Only on the computer of the player who attacks: an attack starts now, for <see cref="ShowAttack"/> to show. The
    /// number tells which one, and only the type of Weapon knows its meaning, such as the side of a <see cref="Swing"/>.
    /// </summary>
    public event Action<int>? AttackStarted;

    /// <summary>Only on the computer of the player who attacks: the attack touched this Enemy.</summary>
    public event Action<IAttackable>? EnemyTouched;

    /// <summary>
    /// The animation of the upper body for the attack that this computer shows now, or nothing if there is none.
    /// </summary>
    public virtual StringName? AttackAnimation => null;

    /// <summary>Whether the arms hold still in the attack, such as while an Enemy stops a blade.</summary>
    public virtual bool IsAttackStopped => false;

    /// <summary>Whether the Raider has it on their left, so that the arms are mirrored.</summary>
    public virtual bool IsOnTheLeft => false;

    /// <summary>The Raider who attacks with it.</summary>
    protected ICharacter Holder { get; private set; } = null!;

    /// <summary>The body of the holder, so that an attack can ignore it.</summary>
    protected Rid HolderBody { get; private set; }

    private LevelOverseer Rules => Game.Of(this).Host!.LevelOverseer;

    /// <summary>To be called before it enters the tree.</summary>
    public void Prepare(ICharacter holder, Rid holderBody)
    {
        Holder = holder;
        HolderBody = holderBody;
    }

    /// <summary>The player at this computer attacks: now, or in a moment if this Weapon is not ready yet.</summary>
    public abstract void AttackWhenReady();

    /// <summary>The player at this computer cannot attack now. An attack that still waits does not happen later.</summary>
    public abstract void ForgetWaitingAttack();

    /// <summary>Shows an attack, on every computer.</summary>
    /// <param name="variant">The number from <see cref="AttackStarted"/>.</param>
    public abstract void ShowAttack(int variant);

    /// <summary>The Host accepted an attack with it, so Enemies can Sense it now.</summary>
    public abstract void MakeAttackNoiseOnHost();

    /// <summary>Shows that the attack touched this Enemy, on every computer.</summary>
    public abstract void ShowContact(IAttackable enemy);

    /// <summary>For when the holder cannot attack any more: an attack under way ends at once.</summary>
    public abstract void EndAttackIfAny();

    protected void ReportAttackStart(int variant) => AttackStarted?.Invoke(variant);

    protected void ReportContact(IAttackable enemy) => EnemyTouched?.Invoke(enemy);

    protected void MakeNoiseOnHost(NoiseMade noise)
    {
        foreach (var character in Characters())
        {
            if (character is ISensing listener && Rules.CanSense(character, noise))
            {
                listener.SenseOnHost(noise);
            }
        }
    }

    private IReadOnlyList<ICharacter> Characters() => ICharacter.All.Members(GetTree());
}
