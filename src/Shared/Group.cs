using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Raidiance.Shared;

/// <summary>
/// A list of nodes of one type in the Level, such as all characters. It is a Godot group that also keeps its list of
/// members.
/// </summary>
/// <remarks>
/// <para>Godot makes a new list each time you ask for a group. Many such lists cause the garbage collector to stop the
/// game for some frames. Thus, this class keeps the list until a member comes or goes.</para>
/// <para>See <see cref="Levels.Groups"/> for the groups that the game has.</para>
/// </remarks>
public sealed class Group<T>(StringName name)
    where T : class
{
    private IReadOnlyList<T>? _members;

    /// <summary>Everyone in it right now. The list stays as it is when someone comes or goes while it is gone through.</summary>
    public IReadOnlyList<T> Members(SceneTree tree) => _members ??= [.. tree.GetNodesInGroup(name).Cast<T>()];

    public bool Has(Node node) => node.IsInGroup(name);

    public void Add(Node node)
    {
        if (Has(node))
        {
            return;
        }

        node.AddToGroup(name);
        // Godot itself takes out whoever leaves the Level, and puts them back in if they return.
        node.TreeEntered += Forget;
        node.TreeExited += Forget;
        Forget();
    }

    public void Remove(Node node)
    {
        if (!Has(node))
        {
            return;
        }

        node.RemoveFromGroup(name);
        node.TreeEntered -= Forget;
        node.TreeExited -= Forget;
        Forget();
    }

    private void Forget() => _members = null;
}
