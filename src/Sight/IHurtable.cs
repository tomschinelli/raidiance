namespace Raidiance.Sight;

/// <summary>A character with health that Light can take away.</summary>
public interface IHurtable
{
    /// <summary>For the host only, which then tells everyone.</summary>
    void Hurt(float amount);
}
