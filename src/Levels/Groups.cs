using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>
/// The groups of the game: all Light Sources that are on, all characters, all Raiders and all Usables in the Level. The
/// rules use them to find these objects.
/// </summary>
public static class Groups
{
    public static readonly Group<ILightSource> LightSources = new("light_sources");

    public static readonly Group<ICharacter> Characters = new("characters");

    public static readonly Group<Raider> Raiders = new("raiders");

    public static readonly Group<IUsable> Usables = new("usables");
}
