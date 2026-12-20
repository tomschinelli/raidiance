using Godot;

namespace Raidiance.Levels;

/// <summary>How the rules find what is in a Level, whatever kind it is.</summary>
public static class Groups
{
    /// <summary>For every <see cref="Sight.ILightSource"/>.</summary>
    public static readonly StringName LightSources = "light_sources";

    /// <summary>For every <see cref="Sight.ICharacter"/>.</summary>
    public static readonly StringName Characters = "characters";

    /// <summary>For every <see cref="Raiders.IUsable"/>.</summary>
    public static readonly StringName Usables = "usables";
}
