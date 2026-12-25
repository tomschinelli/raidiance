using System.Collections.Generic;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// The base class of all Weapons. A Raider uses a Weapon to attack with Light.
/// </summary>
/// <remarks>
/// <para>The <see cref="Raiders.Raider"/> only tells the Weapon if the player holds the trigger. Each type of Weapon, such
/// as <see cref="Gun"/>, decides how it fires, what limits it and how it sounds.</para>
/// <para>This class has what all types of Weapon can use: the Raider who holds it, the damage of a <see cref="Burst"/>
/// and the noise that Enemies Sense.</para>
/// </remarks>
public abstract partial class Weapon : Node2D
{
    /// <summary>For everyone, whenever it fires, so that the Raider can show it.</summary>
    [Signal]
    public delegate void FiredEventHandler();

    /// <summary>The Raider who attacks with it.</summary>
    protected ICharacter Holder { get; private set; } = null!;

    /// <summary>The body of the holder, so that an attack can ignore it.</summary>
    protected Rid HolderBody { get; private set; }

    private LevelOverseer Rules => Game.Of(this).LevelOverseer!;

    public override void _Ready()
    {
        Holder = GetParent<ICharacter>();
        HolderBody = GetParent<CollisionObject2D>().GetRid();
    }

    /// <summary>Called by the host once every physics tick.</summary>
    public abstract void Hold(bool triggerHeld, float seconds);

    /// <summary>For the host only: hurts everyone whom the burst reaches, as an attack by the holder.</summary>
    protected void HurtWith(Burst burst)
    {
        foreach (var (hurtable, amount) in IHurtable.HurtAmong(Characters(), character => Rules.HurtBy(burst, character)))
        {
            hurtable.Hurt(amount, Holder);
        }
    }

    // PROTOTYPE
    public void PrototypeMakeNoise(float tiles) => MakeNoise(new NoiseMade(Holder.Centre, tiles));

    /// <summary>For the host only: tells everyone who can Sense the noise.</summary>
    protected void MakeNoise(NoiseMade noise)
    {
        foreach (var character in Characters())
        {
            if (character is ISensing listener && Rules.CanSense(character, noise))
            {
                listener.Sense(noise);
            }
        }
    }

    private IReadOnlyList<ICharacter> Characters() => ICharacter.All.Members(GetTree());
}
