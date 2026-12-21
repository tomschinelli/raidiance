using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>How the rules find what is in a Level, whatever kind it is.</summary>
public static class Groups
{
    public static readonly Group<ILightSource> LightSources = new("light_sources");

    public static readonly Group<ICharacter> Characters = new("characters");

    public static readonly Group<IUsable> Usables = new("usables");
}
