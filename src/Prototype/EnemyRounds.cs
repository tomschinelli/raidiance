using System.Collections.Generic;
using Godot;
using Raidiance.Enemies;

namespace Raidiance.Prototype;

/// <summary>PROTOTYPE. The choices for "Start again with". Each one has all Enemies of those before it.</summary>
public enum Round
{
    PracticeDummies,
    SmallStalkersToo,
    BigStalkerToo,
}

/// <summary>PROTOTYPE. Where an Enemy starts, and which one it is.</summary>
/// <param name="IsDummy">Whether it only stands there and does nothing.</param>
/// <param name="Facing">In radians.</param>
public readonly record struct EnemyPlace(StalkerLook Look, bool IsDummy, Vector2 At, float Facing = 0);

/// <summary>
/// PROTOTYPE. Makes all Enemies of the test Room appear on each computer, and starts again with new ones when the Host
/// chooses that in the <see cref="OptionsPanel"/>. A practice dummy that dies comes back a moment later.
/// </summary>
/// <remarks>Only the Host decides. Godot does the same on the other computers, also for someone who joins late.</remarks>
public partial class EnemyRounds : MultiplayerSpawner
{
    private const float SecondsUntilDummyReturns = 2.5f;

    private static readonly EnemyPlace[] Dummies =
    [
        new(StalkerLook.Dart, IsDummy: true, new Vector2(400, 84), Mathf.Pi / 2),
        new(StalkerLook.Horned, IsDummy: true, new Vector2(480, 84), Mathf.Pi / 2),
        new(StalkerLook.Star, IsDummy: true, new Vector2(560, 84), Mathf.Pi / 2),
        new(StalkerLook.Big, IsDummy: true, new Vector2(660, 90), Mathf.Pi / 2),
    ];

    // Each in a dark corner of its own, away from where the Raiders start.
    private static readonly EnemyPlace[] SmallStalkers =
    [
        new(StalkerLook.Dart, IsDummy: false, new Vector2(96, 96)),
        new(StalkerLook.Horned, IsDummy: false, new Vector2(848, 656), Mathf.Pi / 2),
        new(StalkerLook.Star, IsDummy: false, new Vector2(1190, 110), Mathf.Pi / 2),
    ];

    private static readonly EnemyPlace BigStalker = new(StalkerLook.Big, IsDummy: false, new Vector2(1120, 650), -Mathf.Pi / 2);

    [Export] private PackedScene _stalkerScene = null!;
    [Export] private PrototypeOptions _options = null!;

    private readonly List<(Stalker Dummy, float SecondsLeft)> _deadDummies = [];
    private int _spawned;

    public override void _Ready()
    {
        SpawnFunction = Callable.From<Godot.Collections.Array, Node>(CreateStalker);
        _options.RoundChosen += StartAgainOnHost;
    }

    public override void _PhysicsProcess(double delta)
    {
        for (var index = _deadDummies.Count - 1; index >= 0; index--)
        {
            var (dummy, secondsLeft) = _deadDummies[index];
            _deadDummies[index] = (dummy, secondsLeft - (float)delta);
            if (secondsLeft <= 0)
            {
                _deadDummies.RemoveAt(index);
                SpawnAt(dummy.Place);
                dummy.QueueFree();
            }
        }
    }

    public void StartAgainOnHost()
    {
        _deadDummies.Clear();
        foreach (var old in GetNode(SpawnPath).GetChildren())
        {
            old.QueueFree();
        }

        foreach (var place in PlacesIn(_options.Round))
        {
            SpawnAt(place);
        }
    }

    public void BringBackLaterOnHost(Stalker dummy) => _deadDummies.Add((dummy, SecondsUntilDummyReturns));

    // --- Helpers ---

    private static IEnumerable<EnemyPlace> PlacesIn(Round round) =>
    [
        .. Dummies,
        .. round >= Round.SmallStalkersToo ? SmallStalkers : [],
        .. round >= Round.BigStalkerToo ? new[] { BigStalker } : [],
    ];

    // Never the same name twice, because a new one can come before the old one is gone.
    private void SpawnAt(EnemyPlace place) => Spawn(new Godot.Collections.Array
    {
        $"{place.Look}{(place.IsDummy ? "Dummy" : "")}_{++_spawned}", (int)place.Look, place.IsDummy, place.At, place.Facing,
    });

    private Node CreateStalker(Godot.Collections.Array nameAndPlace)
    {
        var stalker = _stalkerScene.Instantiate<Stalker>();
        stalker.Name = nameAndPlace[0].AsString();
        stalker.Prepare(new EnemyPlace(
            (StalkerLook)nameAndPlace[1].AsInt32(), nameAndPlace[2].AsBool(), nameAndPlace[3].AsVector2(), nameAndPlace[4].AsSingle()));
        return stalker;
    }
}
