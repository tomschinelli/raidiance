namespace Raidiance.Sight;

/// <summary>A character that Senses noise, as Enemies and the Boss do.</summary>
public interface ISensing
{
    /// <summary>For the host only, and only for noise that <see cref="LevelOverseer.CanSense"/> lets through.</summary>
    void Sense(NoiseMade noise);
}
