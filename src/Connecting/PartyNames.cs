using System.Collections.Generic;
using System.Linq;

namespace Raidiance.Connecting;

/// <summary>
/// The names of all players in the Party, in the order in which they joined.
/// </summary>
/// <remarks>
/// Only the Host keeps this list. <see cref="PartyConnection"/> sends the names to the other players. A name comes
/// from a different computer. Thus, this class makes sure that each name fits on one line.
/// </remarks>
public sealed class PartyNames
{
    public const int MostCharacters = 20;

    private const string Nameless = "Raider";

    private readonly List<(long PlayerId, string Name)> _players = [];

    public string[] InJoiningOrder => [.. _players.Select(player => player.Name)];

    public void Add(long playerId, string name)
    {
        var player = (playerId, OnOneLine(name));
        var known = _players.FindIndex(other => other.PlayerId == playerId);
        if (known >= 0)
        {
            _players[known] = player;
        }
        else
        {
            _players.Add(player);
        }
    }

    public void Remove(long playerId) => _players.RemoveAll(player => player.PlayerId == playerId);

    public void Clear() => _players.Clear();

    private static string OnOneLine(string name)
    {
        var visible = string.Concat(name.Where(character => !char.IsControl(character))).Trim();
        var shortened = visible.Length > MostCharacters ? visible[..MostCharacters].TrimEnd() : visible;
        return shortened.Length > 0 ? shortened : Nameless;
    }
}
