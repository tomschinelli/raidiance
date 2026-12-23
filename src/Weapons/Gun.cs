using System.Collections.Generic;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// A Weapon that fires Shots in the direction in which the Raider aims. It continues to fire while the player holds the
/// trigger.
/// </summary>
/// <remarks>
/// Only the fire rate limits it, and <see cref="Trigger"/> controls that rate. The Host fires each <see cref="Shot"/>,
/// decides where it stops and what it hurts, and tells all players. The Gun also makes the noise that Enemies Sense.
/// </remarks>
public partial class Gun : Weapon
{
    private const float ShotsPerSecond = 3;
    // Long enough to expose the shooter to anyone looking their way.
    private const float FlashSeconds = 0.3f;
    // About two Rooms of the first Level, which are some 25 tiles across. Measured in the Level, so that
    // zooming the camera does not change it.
    private const float LoudnessInTiles = 50;
    private const float BurstHurtRadiusInTiles = 1.5f;
    public const float BurstHurtAtCentre = 10;

    [Export] private PackedScene _shotScene = null!;
    [Export] private WeaponLight _flash = null!;
    [Export] private AudioStreamPlayer2D _bang = null!;

    private readonly Trigger _trigger = new(ShotsPerSecond);

    private ICharacter _holder = null!;
    private Rid _holderBody;
    private int _shotsFired;

    public override void _Ready()
    {
        _holder = GetParent<ICharacter>();
        _holderBody = GetParent<CollisionObject2D>().GetRid();
        _bang.MaxDistance = Tiles.ToPixels(LoudnessInTiles);
    }

    public override void Hold(bool triggerHeld, float seconds)
    {
        if (!_trigger.Fires(triggerHeld, seconds))
        {
            return;
        }

        Rpc(MethodName.Fire, ++_shotsFired, _holder.Centre, _holder.Aim);
        MakeNoise(new NoiseMade(_holder.Centre, LoudnessInTiles));
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Fire(int number, Vector2 from, float direction)
    {
        _flash.ShineFor(FlashSeconds);
        _bang.Play();
        var shot = _shotScene.Instantiate<Shot>();
        shot.Name = ShotName(number);
        shot.Prepare(from, direction, _holderBody, Multiplayer.IsServer() ? (spot, directHit) => BurstAt(number, spot, directHit) : null);
        AddChild(shot);
        EmitSignalFired();
    }

    // For everyone but the host, whose own Shot already stopped there.
    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShotStopped(int number, Vector2 spot) => GetNodeOrNull<Shot>(ShotName(number))?.StopAt(spot);

    private void BurstAt(int number, Vector2 spot, ICharacter? directHit)
    {
        Rpc(MethodName.ShotStopped, number, spot);
        var burst = new Burst(spot, BurstHurtRadiusInTiles, BurstHurtAtCentre, directHit);
        foreach (var (hurtable, amount) in IHurtable.HurtAmong(Characters(), character => Rules.HurtBy(burst, character)))
        {
            hurtable.Hurt(amount, _holder);
        }
    }

    private void MakeNoise(NoiseMade noise)
    {
        foreach (var character in Characters())
        {
            if (character is ISensing listener && Rules.CanSense(character, noise))
            {
                listener.Sense(noise);
            }
        }
    }

    private LevelOverseer Rules => Game.Of(this).LevelOverseer!;

    private IReadOnlyList<ICharacter> Characters() => Groups.Characters.Members(GetTree());

    private static string ShotName(int number) => $"Shot{number}";
}
