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
/// <para>This class has what all types of Weapon can use: the Raider who holds it and the noise that Enemies Sense.</para>
/// </remarks>
public abstract partial class Weapon : Node2D
{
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
