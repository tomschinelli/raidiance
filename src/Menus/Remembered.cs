using Godot;

namespace Raidiance.Menus;

/// <summary>
/// What the game remembers of a player until the next start: their name and the last address that they typed.
/// </summary>
/// <remarks>
/// <see cref="MainMenu"/> fills its fields with it. The file is in the player's own folder, not in the game's folder.
/// </remarks>
public sealed record Remembered(string Name, string Address)
{
    private const string Path = "user://player.cfg";
    private const string Section = "player";

    /// <summary>Both are empty at the first start.</summary>
    public static Remembered Load()
    {
        using var file = new ConfigFile();
        file.Load(Path);
        return new Remembered(Read(file, nameof(Name)), Read(file, nameof(Address)));
    }

    public void Save()
    {
        using var file = new ConfigFile();
        file.SetValue(Section, nameof(Name), Name);
        file.SetValue(Section, nameof(Address), Address);
        var error = file.Save(Path);
        if (error != Error.Ok)
        {
            GD.PrintErr($"Could not remember the name and the address: {error}");
        }
    }

    private static string Read(ConfigFile file, string key) => file.GetValue(Section, key, "").AsString();
}
