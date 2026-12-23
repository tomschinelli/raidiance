namespace Raidiance.Sight;

/// <summary>
/// A character that can Sense a noise, such as an Enemy.
/// </summary>
/// <remarks>
/// A <see cref="Weapons.Weapon"/> makes the noise, and <see cref="LevelOverseer"/> decides who can Sense it.
/// </remarks>
public interface ISensing
{
    /// <summary>For the host only, and only for noise that <see cref="LevelOverseer.CanSense"/> lets through.</summary>
    void Sense(NoiseMade noise);
}
