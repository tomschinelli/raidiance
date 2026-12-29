# Coding standards

For everyone who writes or reviews C# here. The goal: a maker finds their way quickly, understands what agents build, and builds small parts alone.

Each rule is a judgement call; anything mechanical belongs in a check instead. **Having to think is fine, being misled is not.** Basic knowledge of Godot and C# is assumed, so `??` chains, `is { } x` and LINQ are welcome. New code follows these rules. Older code that does not is changed on purpose, in a commit of its own, and not in passing.

## Names

**A name tells the whole truth.** A reader knows what it does, and what a variable holds, without opening the method. A method that does two things is named after both or after the larger job.

- Bad: `SendInput()` reads the keys and sends them. `chosen`
- Good: `HandleInputKeys()`, which calls `AskHostToSteer(...)`. `thingToUse`

**A new technical part takes Godot's word, else Unreal's, else our own**, and never a word that gives one thing two names or misleads. [Technical names](docs/architecture/technical-names.md) has the words and on which computer they run.

**`…If…` for a method that may do nothing.** `May…` only asks whether something is allowed.

- Bad: `Retreat(self, seconds)`, which returns `null` if there is no reason to
- Good: `RetreatIfNeeded(self, seconds)`, `UseIfAllowed(...)`

**A question changes nothing.** A name that sounds like a question or a value, such as `Is…`, `Has…` or `Heading`, can be asked twice with the same answer. What changes something has a verb.

- Bad: `Heading(seconds)`, which also counts down the time
- Good: `WalkOn(seconds)`

**What a method returns is clear from its name.** A method that does something returns nothing, or says what comes back.

- Bad: `if (_reviving.Tick(seconds)) { downed!.StandUp(); }`
- Good: `_reviving.ContinueIfStarted(seconds);`

**First the player's view, then the game's.** What a player does is named after the input action, as `Handle…KeyInput`. It is translated once, and from there on names take the view of the object.

- Bad: `AskHostToReleaseUseKey()`, which names the key and not what the Raider stops doing
- Good: `HandleUseKeyInput()`, which calls `AskHostToStopReviving()`

**One word for one idea.** Not the same name for doing something and having it done.

- Bad: `Raider.Use(path, usage)` and `Raider.Use(raider)`
- Good: `StartReviving` for reviving another, `StandUp` for being revived

**A hard condition gets a name first**, as a variable or a method.

- Bad: `if (_retreating.IsOver || _retreating.Heading(self, seconds) is not { } heading)`
- Good: `var hasNowhereToGo = ...; if (_retreating.IsOver || hasNowhereToGo)`

## Domain language

A new idea that a player or the rules would name gets a `GLOSSARY.md` entry in the same PR, and its name in code matches. A change to a rule updates every entry that states the old one.

- Bad: `UseRange` for a Raider and for a Light Source
- Good: a Raider's `UseRange`, a Light Source's `ReachInTiles`: two ideas, two words

## Which computer runs it

**Code that only the Host runs lives in a `…Host` class**, a plain C# class in a file of its own, next to the class it belongs to. It exists only on the Host, as `RaiderPlayerController` exists only on the computer of its player. The object on the Host and the one on a player's computer are two different objects, and the class shows it. This holds for one short method too. A rule class that only the Host makes, such as `StalkerMind`, needs no other name, and neither does the AI controller of an Enemy.

```csharp
// Bad
if (Multiplayer.IsServer()) { _health.Tick(seconds); TickReviving(seconds); ... }

// Good: asked once, when the Raider is made
public RaiderHost? Host { get; private set; }    // in RaiderNetworkGateway: only on the Host

Network.Host?.MoveAndAct(seconds);
```

**A method that only works on the Host, in a class that every computer has, ends in `OnHost`.** Otherwise a reader has to follow the whole chain of calls to find out where it runs.

- Bad: `BeUsedBy(raider)`, with the comment "For the host only"
- Good: `BeUsedByOnHost(raider)`

**If a method would work anywhere, but only the Host calls it, its summary says so.** Its name stays, because the class does not care where it runs.

```csharp
// Bad: only the callers of its callers show where it runs
public void Reveal(Vector2I cell)

// Good
/// <summary>Only the Host calls this. The others get the change with <see cref="TakeOverChangeFromHost"/>.</summary>
public void Reveal(Vector2I cell)
```

**A message is a pair**: the method that sends, and directly below it the one that receives. `RpcId` and `MethodName` appear nowhere else. The receiver is one line that passes on or shows, and decides nothing.

**The messages of a Raider are in `RaiderNetworkGateway`**, a child node of the Raider that every computer has. It holds the `RaiderHost`, and what arrives for a player is an event, such as `StrikeArrived`. Only a controller of the Raider listens, and calls the Raider. Other things keep their messages in their own class, unless these crowd out the rest of it, or several kinds of thing share them. `EnemyGridNetworkGateway` is for every Enemy with a grid.

| Direction | Sender | Receiver |
| --- | --- | --- |
| a wish, from a player to the Host | `AskHostToUse` | `UseOnHost`, `[Rpc(AnyPeer)]` |
| a result, from the Host to players | `HostTellsToShowStrike` | `ShowStrike`, `[Rpc]` |

```csharp
public void AskHostToUse(Node thing, Usage usage) =>
    RpcId(MultiplayerPeer.TargetPeerServer, MethodName.UseOnHost, thing.GetPath(), (int)usage);

[Rpc(MultiplayerApi.RpcMode.AnyPeer, ...)]
private void UseOnHost(NodePath thing, int usage) =>
    Host?.UseIfAllowed(Multiplayer.GetRemoteSenderId(), thing, (Usage)usage);
```

## Classes and files

**A class reads from top to bottom:**

1. What it has: constants, `[Export]` fields, events, other fields, properties
2. Where it starts: `_Ready`, `_PhysicsProcess`, `_Process`. In a plain class its main method, such as `Decide`. These are the clearest methods of all, because readers start here
3. What others call: the other public methods
4. `// --- Messages ---`
5. `// --- Helpers ---`, in the order in which they are called

**A method fits on a screen**, about 30 lines. Move steps into helpers with clear names.

**A class may be long if it belongs together.** From about 300 lines, suggest a split in the PR or the review. Split only when a maker agrees.

**A class does a whole job.** If its code were moved to the caller, the caller would get clearly harder to read. Otherwise it needs no class.

- Bad: a class that counts the seconds, while its caller cancels, finishes and shares the progress
- Good: one call to `ContinueIfStarted`, and the class does all of it

**A small type lives in the file of the class it serves**, below it. It gets its own file when several folders or many classes use it. Nodes and `…Host` classes always have their own.

- Bad: `UseRange.cs`, which only `Hands` uses
- Good: `UseRange` in `Hands.cs`; `Tiles.cs`, which the whole project uses

**One folder per thing in the game.** A class that belongs to one kind of Enemy starts with its name: `StalkerRetreat`, not `Retreating`.

## How classes talk

**Plain classes decide, nodes show and send.** A node holds no rule of the game.

**Call down, report up, never sideways.** An owner calls its parts. A part raises an event. The owner connects two parts, all of them together in `_Ready`. A call is the first choice, because one can follow it with Ctrl+click.

- Bad: `Hands` gets the `RaiderFigure` and calls `_figure.ShowPose(RaiderPose.Carrying)`
- Good: `Hands.Changed += ShowPose;` in the Raider

**Events say what happened**, such as `Changed`. Use Godot's own signals where a node has them, and a C# `event` for ours. An own `[Signal]` needs a benefit, such as being connected in the editor. Whoever listens to something that lives longer also stops listening, in `_ExitTree`.

## Scenes and numbers

**What one sees or hears stands in the scene**, so that a maker can change it without code. Code only creates what appears during the game, and then as a finished scene. It gets its nodes through `[Export]`.

- Bad: `AddChild(new HealthHud(_health));`
- Good: `[Export] private HealthHud _healthHud = null!;`

**What the player should notice has its own `Show…` method**, apart from the rule, so that a maker finds where an animation or a sound goes. It may be empty only if there is a ticket to fill it by hand. Otherwise it has something generated (`gen_*`).

- Bad: `_health -= amount; _hitSound.Play(); Figure.Modulate = HitColour;`
- Good: `ShowCriticalStrike();`

**Numbers to tune are `[Export]` fields on the top node of the scene**, one per line, in groups. So all numbers of a Weapon stand in one place, a second kind is a second scene, and a Level can change them for one Enemy. Numbers of a Level stand on its top node. Rule classes get their numbers handed in. Everything else is a constant at the top of its class. Use no `Resource` until several scenes share the same numbers.

```csharp
// Bad: hidden in a rule class
private const float WindUpSeconds = 0.4f;

// Good
[ExportGroup("Strike")]
[Export] public float WindUpSeconds { get; private set; } = 0.4f;
[Export] public float ReachInTiles { get; private set; } = 2;
```

## Comments

**Every type in `src/` has a short section above it**, as **Documentation** in `CLAUDE.md` says. **Any other comment says why, never what.** If it has to explain what the code does, find a better name.

- Bad: `/// <summary>Nothing unless it retreats.</summary>` above `Retreat`
- Good: `// Right away when it hurts, or it could walk deeper into the Light that was just switched on.`

## Tests

- **The name is a sentence about the game:** `A_Raider_in_Darkness_is_not_noticed`, not `Decide_ReturnsNull`.
- **Three parts with an empty line between them:** set up, do, check. One rule per test.
- **Test what a player would notice if it broke**, and who may join or act.
- **No test** for tuned numbers, looks and sounds, rare cases, code that only passes on, or Godot itself.
- **Through the front door:** only the public methods of the class that does the whole job.
- **The test brings its own numbers:**

```csharp
// Bad: breaks as soon as a maker tunes the wind-up
Assert.InRange(secondsUntilLunge, 0.35f, 0.45f);

// Good: checks the rule
var stalker = StalkerWith(windUpSeconds: 1);
...
Assert.Equal(1, secondsUntilLunge, tolerance: 0.05f);
```

## Reuse

Code uses or extends the helper, constant, group or test fake that already exists. The change that adds a shared one also moves the older copies over to it.

- Bad: a second `StalkerAt(...)` in a new test class
- Good: the one in the shared test fakes, used by both

## For the reviewer

Report what matters under **How careful to be** in `CLAUDE.md`. List smaller flaws in one line each under "Known flaws"; they need no fix. A test or guard for an unlikely case is itself a finding: suggest removing it.

Check that each new or changed type has a true section that someone who knows the game but little about game engines understands.

When a rule has not been broken for a long time, suggest removing it. This file stays short enough to read before every change.
