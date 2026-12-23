using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using Raidiance.Enemies;

namespace Raidiance.Tests.Performance;

/// <summary>
/// Runs the real game for check.py and measures its ticks. In C#, because only that can ask the garbage collector what
/// it did, so it is compiled into debug builds of the game.
/// </summary>
public partial class Probe : Node
{
    // In the dark all around the Light that the Raider starts in, with a clear view of them.
    private static readonly Vector2[] StalkersAt =
        [new(840, 100), new(880, 200), new(880, 680), new(780, 700), new(200, 700), new(300, 60)];
    private static readonly Vector2 RaiderAt = new(640, 384);

    private readonly double _warmUpSeconds = Setting("PROBE_WARM_UP_SECONDS");
    private readonly double _measureSeconds = Setting("PROBE_SECONDS");
    private readonly List<double> _tickMilliseconds = new(capacity: 100_000);
    private readonly List<double> _pauseMilliseconds = new(capacity: 1000);
    private readonly List<long> _waitingForFinalizer = new(capacity: 1000);
    private readonly Dictionary<string, int> _doing = [];

    private Stalker[] _stalkers = [];
    private Node? _raiders;
    private double _running;
    private bool _isMeasuring;
    private long? _tickStart;
    private int _collections;
    private TimeSpan _paused;
    private long _allocated;

    public override void _Ready()
    {
        var main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate();
        main.ChildEnteredTree += PlaceStalkersIn;
        AddChild(main);
        // After everything else, so that a tick covers all that the game does, up to this node's own turn.
        ProcessPriority = int.MaxValue;
        GetTree().PhysicsFrame += StartTick;
    }

    public override void _Process(double delta)
    {
        EndTick();
        KeepRaiderUnhurt();
        _running += delta;
        if (!_isMeasuring && _running >= _warmUpSeconds)
        {
            StartMeasuring();
        }
        else if (_isMeasuring && _running >= _warmUpSeconds + _measureSeconds)
        {
            Report();
            GetTree().Quit();
        }
    }

    // Or they would soon be Downed, and the Stalkers would leave them alone. This is how the host tells a Raider's
    // health, and here it tells itself.
    private void KeepRaiderUnhurt()
    {
        foreach (var raider in _raiders?.GetChildren() ?? [])
        {
            raider.Call("Struck", 1f, Vector2.Zero);
        }
    }

    // The launch options start the game as soon as the main node is there. Its Level has not started yet at this point.
    private void PlaceStalkersIn(Node screen)
    {
        if (screen is Game)
        {
            PlaceStalkers(screen.GetNode("TestRoom/Stalkers"));
            _raiders = screen.GetNode("Raiders");
        }
    }

    // Before the game starts, because a Stalker looks and wanders from where it is placed.
    private void PlaceStalkers(Node parent)
    {
        var scene = GD.Load<PackedScene>("res://scenes/stalker.tscn");
        while (parent.GetChildCount() < StalkersAt.Length)
        {
            parent.AddChild(scene.Instantiate());
        }

        _stalkers = [.. parent.GetChildren().Cast<Stalker>()];
        foreach (var (stalker, at) in _stalkers.Zip(StalkersAt))
        {
            stalker.Position = at;
            stalker.Rotation = at.AngleToPoint(RaiderAt);
        }
    }

    private void StartMeasuring()
    {
        _isMeasuring = true;
        _collections = GC.CollectionCount(0);
        _paused = GC.GetTotalPauseDuration();
        _allocated = GC.GetTotalAllocatedBytes();
    }

    private void StartTick()
    {
        // Only one frame follows on several ticks if the game falls behind.
        EndTick();
        _tickStart = Stopwatch.GetTimestamp();
    }

    private void EndTick()
    {
        if (_tickStart is not { } start)
        {
            return;
        }

        _tickStart = null;
        if (!_isMeasuring)
        {
            return;
        }

        _tickMilliseconds.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        NoteCollections();
        foreach (var stalker in _stalkers)
        {
            var doing = stalker.State.Split(' ')[0];
            _doing[doing] = _doing.GetValueOrDefault(doing) + 1;
        }
    }

    private void NoteCollections()
    {
        var collections = GC.CollectionCount(0);
        if (collections == _collections)
        {
            return;
        }

        var paused = GC.GetTotalPauseDuration();
        _pauseMilliseconds.Add((paused - _paused).TotalMilliseconds);
        _waitingForFinalizer.Add(GC.GetGCMemoryInfo(GCKind.Any).FinalizationPendingCount);
        (_collections, _paused) = (collections, paused);
    }

    private void Report() => GD.Print("PROBE ", JsonSerializer.Serialize(new
    {
        tick_ms = _tickMilliseconds,
        pause_ms = _pauseMilliseconds,
        waiting_for_finalizer = _waitingForFinalizer,
        allocated_bytes = GC.GetTotalAllocatedBytes() - _allocated,
        stalkers = _stalkers.Length,
        doing = _doing,
    }));

    private static double Setting(string name) =>
        double.Parse(OS.GetEnvironment(name), CultureInfo.InvariantCulture);
}
