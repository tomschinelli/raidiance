using Godot;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// Shows the <see cref="Raider"/> of a friend on this computer. The figure glides after the Raider, and attacks as
/// the friend did on their own computer.
/// </summary>
/// <remarks>
/// <para>Each computer has one for each Raider of another player. The Raider of the player at this computer has a
/// <see cref="RaiderPlayerController"/> instead. <see cref="RaiderSpawner"/> makes the choice.</para>
/// <para>What the friend does comes from <see cref="RaiderNetworkGateway"/>. Where the Raider is and where they aim does
/// not: the Synchronizer copies that to the Raider.</para>
/// </remarks>
public partial class RaiderRemoteController(Raider raider) : Node
{
    public override void _Ready()
    {
        raider.Network.AttackArrived += raider.ShowAttack;
        raider.Network.ContactArrived += ShowContactIfEnemyIsThere;
    }

    public override void _Process(double delta)
    {
        raider.ShowGliding((float)delta);
        // PROTOTYPE
        raider.ShowLampsFromHost();
    }

    // --- Helpers ---

    // The Enemy may have died while the message was under way.
    private void ShowContactIfEnemyIsThere(NodePath path)
    {
        if (IAttackable.Find(raider, path) is { } enemy)
        {
            raider.ShowContact(enemy);
        }
    }
}
