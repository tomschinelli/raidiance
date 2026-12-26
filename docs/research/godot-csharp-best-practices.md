# Godot 4.8 C# best practices for raidiance

Question: how do the official sources say to structure a Godot 4 C# game, and what does that mean for this code? It covers scenes, large scripts, signals, folders, authority, Resources, hit detection, and which built-in node to use when.

**Version read:** the `4.8` branch of godot-docs at commit `c82889b` (10 December 2026), and the engine source at tag `4.8-stable`. Read on 23 December 2026.

**How to read this:** "Docs" is what a source says, cited as [S1] and listed at the end. "Here" is what it means for raidiance; that is our own reading. Other conclusions of our own are marked **(inference)**. Line of Sight and the basics of multiplayer are in [line-of-sight-2d.md](line-of-sight-2d.md) and [godot-multiplayer-csharp.md](godot-multiplayer-csharp.md).

## Short answer

1. **The code already follows most of the advice.** Rules are plain C# classes, nodes are thin, dependencies are handed in from above. Nothing here calls for a refactoring by itself.
2. **Split `Raider.cs` only when a feature needs the room.** The best first cut is a child node for what only the owning player sees and presses. Keep the RPCs and the synced properties on the Raider.
3. **Call methods to start something, raise an event to report something.** A C# `+=` on a custom `[Signal]` or a plain C# event is *not* undone when the receiver is freed.
4. **An `Area2D` answers one tick late and only checks where things stand at the end of a tick.** It suits zones. For one instant or a fast object, use a ray or shape query.
5. **A Shot moves a whole tile per tick, so its ray is right.** A thrown object can use the same pattern with a `ShapeCast2D`.
6. **Keep constants for numbers with one value. Use `[Export]` in a scene for the second variant.** Use a custom `Resource` only when a set of values is shared or needed without its scene.
7. **Own pathfinding is justified.** Built-in navigation can price Light, but Light would have to become navigation regions, and those classes are marked experimental.
8. **Only the Host decides hits.** Godot's physics is not deterministic, so two computers can disagree.

## 1. Scenes, nodes and plain classes

**Docs**
- Design scenes to have no dependencies if at all possible. If a scene needs something from outside, let its parent supply it: connect a signal, call a method, or set a `Callable`, a reference or a `NodePath` [S1].
- Siblings should know only their own hierarchy. An ancestor connects them [S1].
- Make a node a child only if removing the parent should remove the child too [S1].
- A concept particular to one game "should always be a scene". Large node trees also build faster from a scene than from code [S3].
- Do not use nodes for everything. `Object`, `RefCounted` and `Resource` are lighter; a `Resource` can also be saved and edited in the Inspector [S4].
- Use an autoload for a system with a wide scope that manages only its own data. Otherwise, global state makes bugs harder to trace [S5].

The docs do not discuss plain C# classes that do not derive from `GodotObject`. They cannot be exported, or passed through a Godot signal, because those need Variant-compatible types [S6][S7].

**Which one to pick (inference, apart from the citations above)**

| What it is | Use |
|---|---|
| Rules, counters, decisions; must be testable without a scene | Plain C# class: `Reviving`, `Trigger`, `StalkerMind` |
| Needs a position, drawing, sound, physics, RPCs or per-frame callbacks | Node |
| Several nodes, or art and values to set in the editor | Scene with a script on its root |
| One small node drawn by code, made in one place | Node class made with `new`, as `Crosshair` |
| Data to edit in the Inspector and share | `Resource` |

**Here**
- `Game` creates the shared rules and `Main` connects the screens. That is the "ancestor mediates" pattern. There are no autoloads, and none are needed.
- `Game.Of(node)` walks up the tree. That is a hidden dependency: a node that uses it works only inside a `Game`. It fails with a clear message, so it is fine. Prefer to hand things in where a parent creates the node, as `Prepare` does.
- `Weapon` takes its holder with `GetParent`, which ties it to its place in the tree [S2]. [weapon-setup.md](../architecture/weapon-setup.md) already plans to change that when a second Weapon comes.
- The docs warn against bullets as children of the shooter, because they move along with it [S2]. `Shot` avoids that with `TopLevel`, which the docs list as the way for a child to ignore its parent's transform [S1]. It still disappears with its Gun, which that same page of ours notes.

## 2. Splitting a large CharacterBody2D script

**Docs:** no page covers this. The nearest advice is to keep classes focused on a single purpose [S1]. For networked games, the docs add that players need only their own "PlayerController" logic, not a copy of everyone's [S1].

**The means (trade-offs are inference unless cited)**

| Means | Good for | Costs |
|---|---|---|
| Plain C# class | Rules and state. Tested without a scene. | No callbacks, RPCs or `[Export]`; the body has to call it. |
| Child node with a script | A part with its own drawing, input or lifetime. Can exist on one computer only. | One more node path. RPCs and synced properties that move to it get a new path. |
| `Resource` | Values, not behaviour. | Shared by default (section 6). |
| Partial class over several files | Almost nothing: the class stays as large, only the file shrinks. | Hides the size. Godot needs `partial` for its code generators [S8]; it does not suggest it for splitting. |

**What `Raider.cs` contains**

The rules are already out: `LastCheckedInput`, `RaiderHealth`, `Reviving`, `Hands`. Five jobs are left in its 486 lines, about a tenth of which are documentation:

1. The body on the Host: `_PhysicsProcess`, `TickReviving`, `StandUp`, `TakeStrike`.
2. What the network needs: four exported synced properties and five RPCs.
3. What everyone sees: smoothing, `ShowPose`, `ShowMovement`, `LieDownOrStand`.
4. What only the owner sees: Line of Sight, prompt, Health, Downed notice, zoom, ears.
5. What only the owner presses: `OfferUse` and `SendUseKey`.

**Suggestion, for the next feature that makes one of these grow:**

- **First cut: jobs 4 and 5 into one child node**, made only for the own Raider. It would hold what are now four nullable fields, and the `is not null` checks go away. It is also what the docs suggest for player controllers.
- **Second cut: job 3 into a script on the existing `Figure` node.** `Enemy` smooths its figure in the same way, but share that code only if both really stay the same.
- **Keep job 2 on the Raider.** Sender and receiver of an RPC must have the same node path, and `raider.tscn` syncs `.:Aim`, `.:IsDowned` and so on. The Raider can pass a message on in one line.
- **Watch the checks.** They look up `UsePrompt`, `DownedNotice`, `HealthHud`, `Crosshair`, `LineOfSight` and `Figure/UpperBody` directly under the Raider. Keep those paths or change the checks in the same commit.

## 3. Signals, C# events and direct references

**Docs**
- Signals let one object react to another without either referring to the other [S9]. Use them to respond to behaviour, not to start it, and name them in the past tense [S1]. To start behaviour, call a method [S1].
- In C#, use signals through `+=` and `-=`. `Connect` is less type-safe, and is for signals defined in GDScript and for flags such as `OneShot` [S7].
- A custom signal is a `[Signal]` delegate whose name ends in `EventHandler`. Its arguments must be Variant-compatible. You raise it with `EmitSignal`, not `Invoke` [S7].

**When the connection ends [S7]**

| Subscription | Undone when the receiver is freed? |
|---|---|
| Built-in signal, with a method or a lambda that captures no local variable | Yes |
| Built-in signal, with a lambda that captures a variable | **No** |
| Custom `[Signal]`, with `+=` | **No**; `Connect` does undo it |
| Any signal whose *emitter* is freed first | Not a problem: "totally reliable" |
| Plain C# `event` | **No** (inference: Godot does not know about it) |

A missed one shows up as `ObjectDisposedException`. The cure is `+=` in `_EnterTree` and `-=` in `_ExitTree`, with the same delegate: a method, or a lambda kept in a field [S7].

**Which to use (inference):** a direct call when the caller owns the other object or was given it. A plain C# event from C# to C#; it takes any type, such as `Action<RaidResult>`. A `[Signal]` when the editor, GDScript or `ToSignal` must connect to it.

**Here:** the code follows this. Longer-lived emitters are unsubscribed in `Lobby`, `LightSource`, `RaiderSpawner` and `LineOfSight`. `Raider` subscribes to `_weapon.Fired` with a lambda and never removes it. That is safe while the Gun is its child and dies no later than the Raider. `Weapon.Fired` is the only `[Signal]`; a C# event would do as well, but there is no reason to change it.

## 4. Project organization

**Docs**
- Godot has no required structure. The most common approach is to group assets close to the scenes that use them [S10].
- `snake_case` for folders and files, except C# scripts, which are named after their class in PascalCase. PascalCase for node names. Third-party content goes in `addons/` [S10].
- Exported games use a case-sensitive file system, so wrong case in a path can work on Windows and fail after export. An empty `.gdignore` keeps Godot out of a folder [S10].
- A script's class has the same name as its file [S11], also in upper and lower case for a `[GlobalClass]` [S12].
- C# style: PascalCase for types and members, `_camelCase` for private fields, and properties instead of non-private fields [S13].
- Prefer `MethodName`, `PropertyName` and `SignalName` over strings: they save `StringName` allocations and avoid the `snake_case` trap of built-in names [S11].

**Here:** names, `.gdignore` in `docs` and `tests`, and the cached `StringName`s in `Raider` all follow this. Two differences are fine as they are: folders in `src/` are PascalCase, to match the namespaces, and scenes sit in `scenes/` instead of beside their scripts. The docs call theirs "a good starting point", not a rule. Moving files would only break paths.

## 5. Multiplayer authority

The basics are in [godot-multiplayer-csharp.md, section 3](godot-multiplayer-csharp.md#3-authority). Only what it lacks:

- **Authority does not spread by itself.** `SetMultiplayerAuthority` does not tell other peers, and children added *later* do not inherit it [S14]. Every computer has to set it, for example in the spawn function.
- **Secure design** [S15]: let the server decide what matters, validate RPC arguments, do not trust positions, timers or cooldowns from clients, and limit actions that can be sent often. The docs recommend sending input or intent instead of a position.
- **Sync modes in use:** all synced properties here use `Always`, also rare ones such as `IsDowned`. That works, because the next update repairs a lost one. `OnChange`, which is reliable [S16], would save traffic, but we have no sign that this matters.

**Here:** the Host owns every node, and input arrives by `AnyPeer` RPCs. `LastCheckedInput` checks sender, finite numbers and speed; `HandsHost.MayUse` checks reach. `Trigger` keeps the fire rate on the Host. That is what the docs ask for. Since no node changes its authority, the first point matters only if that changes.

## 6. Custom Resources for tunable values

**Docs**
- A custom `Resource` can hold properties, methods and signals, and is saved as a readable `.tres` file [S17].
- `[GlobalClass]` adds the type to the create dialog and limits an exported field to that type [S12].
- **A file is loaded once, and everyone gets the same copy** [S17]. A change at run time therefore reaches all users.
- `ResourceLocalToScene` makes a copy for each scene instance [S18]. `Duplicate()` makes one by hand.

**C# pitfalls**
- Add a constructor without parameters. One with only default values does not count in C# [S17]. A class without any constructor already has it.
- Do not nest a Resource class in another class: its properties are not saved properly [S17].
- Exported values are assigned *after* the constructor [S19]. Build what depends on them in `_Ready`.
- The Inspector's default comes from reading the C# source, not from running it. Keep getters of exported properties simple [S6].
- `Changed` is not raised for your own properties unless your setter calls `EmitChanged` [S18].
- A Resource cannot be synced or sent in an RPC (see the [multiplayer note](godot-multiplayer-csharp.md#5-multiplayersynchronizer)). Send its number in a list.

**When to use what (inference; the docs do not say when constants suffice)**

| Situation | Use |
|---|---|
| One value, changed by whoever edits the code, used by a rule test | `const`, as now |
| Two scenes with the same script and other numbers | `[Export]` in the scene, as `WeaponLight.ReachInTiles` |
| Many scenes share one set of values, or a list shows items without making them | Custom `Resource` |

If a Resource is used, treat it as read-only and keep changing state, such as Health left, in the node:

```csharp
[GlobalClass]
public partial class GunNumbers : Resource
{
    [Export] public float ShotsPerSecond { get; private set; } = 3;
    [Export] public float LoudnessInTiles { get; private set; } = 50;
}
```

**Here:** the plan in [weapon-setup.md](../architecture/weapon-setup.md) agrees with this: first `[Export]` fields in each Weapon's scene, later a Resource for an armory. Rules in plain classes should keep receiving plain numbers, as `Trigger(shotsPerSecond)` does, so that the tests need no Resource.

## 7. Hit detection for melee and thrown objects

In this game, melee means a Strike of an Enemy, and thrown means something like the light grenade of the glossary. Raiders have no melee: their Weapons make Light.

### What an Area2D tells you, and when

**Docs**
- `BodyEntered` and `AreaEntered` need `Monitoring` on. `Monitorable` decides whether *other* areas can detect this one [S20].
- `GetOverlappingBodies()` is updated once per physics step, not when something moves. The docs suggest signals instead [S20].
- An area is therefore weak as an instant check. The docs name `ShapeCast2D` with a zero `TargetPosition` and `ForceShapecastUpdate()` for that [S21].
- A contact is found if the other's *layer* is in this one's *mask* [S22]. Detection can thus be one-way.
- Change `Disabled` of a shape with `SetDeferred` [S23].

**Engine source**
- Each tick runs in this order: send the overlap signals, then `_PhysicsProcess`, then the physics step that computes the overlaps [S24]. So an area that is moved or switched on in tick N reports in tick N+1, just before `_PhysicsProcess` **(inference from that order)**.
- Overlaps are tested without motion, only at the position at that moment [S25].
- Setting `Monitoring` inside an enter or exit signal fails with an error; use `SetDeferred`. Switching it off empties the list and sends exit signals. Switching it on reports again everyone who is inside [S26].

### Tunnelling

An area or body can jump over a thin target between two ticks. The docs suggest thicker shapes, a shape that grows with speed, or more ticks per second [S27]. The *Using Area2D* page does call areas "great for bullets" [S28], but it does not mention speed.

The rule of thumb **(inference)**: an area is safe only if it moves less per tick than its own length plus the target's.

- **Shot:** 60 tiles per second at 60 ticks is 32 pixels per tick. A Raider or Stalker is 28 pixels wide. A small area could jump over one, above all where it would only clip the edge, so the ray from the old to the new position in `Shot` is right.
- **Lunge:** 25 tiles per second is about 13 pixels per tick. That would not tunnel, but `StalkerStrike` calculates the exact touch, which also works in the rule tests.

### Hitting once

The docs do not cover this. `BodyEntered` fires once per *entry*, so a target that leaves and returns is hit again **(inference)**. For a swing that lasts several ticks, remember who was hit:

```csharp
private readonly HashSet<IHurtable> _alreadyHit = [];   // cleared when the swing starts

private void OnBodyEntered(Node2D body)
{
    if (Multiplayer.IsServer() && body is IHurtable target && _alreadyHit.Add(target))
    {
        // hurt it
    }
}
```

### Who decides

Godot's physics is not deterministic with any engine [S22], and combat results belong on the server [S15]. An area on a client also fires its signals, for positions that arrived late **(inference)**. So the Host decides, and clients show what it sends.

**Here:** `StalkerStrike` and `Gun.BurstAt` already work this way, and a client's own copy of a Shot only guesses until the Host answers.

### Suggested shape for a thrown object

Follow `Shot`: every computer flies a copy, the Host decides where it stops, and a burst does the hurting. Replace the ray by a circle:

```csharp
// _cast: a ShapeCast2D child with Enabled off and the mask of a Shot; the thrower is an exception.
_cast.TargetPosition = step;               // relative to the node, which must not be turned
_cast.ForceShapecastUpdate();
GlobalPosition += step * (_cast.IsColliding() ? _cast.GetClosestCollisionSafeFraction() : 1);
```

- The burst needs no area. `LevelOverseer.HurtBy` measures distance and Shadow, which an area cannot do.
- If the object should bounce, `MoveAndCollide` of a physics body stops at the hit and returns the collision [S22].

## 8. Which node, or own code

| Tool | Use it when | Prefer something else when |
|---|---|---|
| **CollisionShape2D** | Almost always. Primitive shapes are the most reliable for moving bodies, and often faster [S29]. | Never scale it; change the shape's size [S22]. The shape is shared between users, so make it unique before changing it [S27]. |
| **CollisionPolygon2D** | An odd outline that stands still. `Solids` fills it, `Segments` keeps only the edges [S29]. | Characters: the docs recommend primitive shapes, and the concave shape of `Segments` works only in static bodies [S29]. |
| **Area2D** | A lasting zone where *entering* or *leaving* matters: a door, a trap, a Seal's surroundings. | You need the answer now, the object is fast, or the rule also needs Shadow or Line of Sight. |
| **RayCast2D** | The same ray every tick; or a kept ray, asked with `ForceRaycastUpdate()` [S30]. | Rays only once in a while: a direct query needs no node. |
| **ShapeCast2D** | A thick ray, or an overlap check right now [S21]. | A thin ray will do: shape casts cost more [S21]. |
| **PhysicsDirectSpaceState2D** | One-off rays and overlaps from code. | Outside `_PhysicsProcess`: the docs call only that safe [S31]. Many queries per tick: each leaves C# objects for the garbage collector. |
| **NavigationAgent2D, NavigationServer2D** | Walking around walls in a large map that rarely changes. | See below. |
| **AnimationPlayer** | Several properties or method calls on one timeline, made in the editor [S32]. | Only frames: `AnimatedSprite2D`. End values known only at run time, or something simple: `Tween` [S32]. |
| **Timer** | A simple delay in one scene. `SceneTree.CreateTimer` for a single one without a node [S33]. | Below about 0.05 seconds: the docs advise own code [S33]. Rules: see below. |

**Own code is the better choice when (inference)** the rule must run in a test without a scene, the answer must be exact in the same tick, or the built-in node would need a second copy of what the game already knows. Otherwise use the node.

### Collision shapes here

All bodies use `CollisionShape2D` with a circle or a rectangle. One trap: `LevelSurroundings` turns shapes into obstacles for the Enemies and knows only circles, rectangles and convex polygons. A `CollisionPolygon2D` set to `Solids` is cut into convex parts [S34] and works. Set to `Segments`, it makes a concave shape [S34], and a capsule is also unknown, so either one throws `NotSupportedException` once it is on the layer of walls or Shadow.

### Rays here

`LevelSurroundings` keeps two switched-off `RayCast2D` nodes for Light and Line of Sight, because direct queries left so many objects that garbage collection stopped the game ([#110](https://github.com/tomschinelli/raidiance/issues/110)). The docs do not mention this cost; it was measured here. A Shot makes one direct query per tick, which is fine.

`RaiderSpawner.IsFree` queries the space outside `_PhysicsProcess`. The docs warn that the space may be locked then, because physics *can* run on its own thread [S31]. That setting is off by default and not set here, so it works. Remember it if that setting is ever turned on.

### Pathfinding here

The Enemies do not use Godot's navigation. `Paths` is an own A* search on the lazy half-tile grid of `Ground`. The code gives one reason: a search looks at many spots, and physics queries are too slow for that (`Obstacle`). No ADR, commit or issue that we found says why the navigation nodes were not used. Compared with the docs:

| Need of a Stalker | Navigation mesh | `AStarGrid2D` | `Paths` |
|---|---|---|---|
| Light costs extra | `TravelCost` per region [S35], so Light must be cut into regions | A weight per cell [S36] | Yes, with a cost per search |
| Moved crates, switched Light | Change the regions; takes effect after the next sync [S37] | Set cells again | Recalculated on demand |
| Out of a Hurt Radius, never deeper in | No setting found | Would need an own `_ComputeCost` [S36] | Yes |
| Nearest dark spot, without a known goal | No setting found | No setting found | Yes |
| Tested without a scene | No **(inference)** | Not without the engine **(inference)** | Yes |

The docs also mark `NavigationAgent2D`, `NavigationServer2D` and `NavigationRegion2D` as experimental: they may change or be removed [S35][S38]. Avoidance between agents is separate from pathfinding, does not change paths and has a real cost [S38]; `Crowding` does that job here.

**Conclusion:** keep `Paths`. Consider `NavigationAgent2D` only for a future Enemy that ignores Light. If you do, do not set a new target every frame, because each one is a new path query [S39].

### Timers and animation here

- Rules count seconds in `Tick(float seconds)`: `Reviving`, `Trigger`, `StalkerStrike`. Keep that. The tests can drive it, and it runs in the same tick and order as the rule. A `Timer` node counts in render frames unless `ProcessCallback` is set to physics [S33].
- Do not let an `AnimationPlayer` decide a hit. It updates in the render frame by default, and its method calls are delayed to the end of processing unless set otherwise [S32]. Let the rule decide and the animation follow, as the growl and the wind-up do.

## Where the sources and our notes or code differ

- **[line-of-sight-2d.md](line-of-sight-2d.md)** recommends `IntersectRay` for the rules. The code uses kept `RayCast2D` nodes instead, for the reason above. The note itself says that `src/Sight` is now the reference.
- Nothing we read contradicts [godot-multiplayer-csharp.md](godot-multiplayer-csharp.md).

**The docs are silent on:** how to split a large script; when constants suffice; hitting a target once per swing; plain C# events compared with `[Signal]`; garbage from physics queries in C#.

## Sources

- [S1] [Scene organization](https://docs.godotengine.org/en/4.8/tutorials/best_practices/scene_organization.html)
- [S2] [Instantiation with signals](https://docs.godotengine.org/en/4.8/tutorials/scripting/instancing_with_signals.html)
- [S3] [When to use scenes versus scripts](https://docs.godotengine.org/en/4.8/tutorials/best_practices/scenes_versus_scripts.html)
- [S4] [When and how to avoid using nodes for everything](https://docs.godotengine.org/en/4.8/tutorials/best_practices/node_alternatives.html)
- [S5] [Autoloads versus regular nodes](https://docs.godotengine.org/en/4.8/tutorials/best_practices/autoloads_versus_regular_nodes.html)
- [S6] [C# exported properties](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_exports.html)
- [S7] [C# signals](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_signals.html)
- [S8] [GD0001: missing partial modifier](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/diagnostics/GD0001.html)
- [S9] [Using signals](https://docs.godotengine.org/en/4.8/getting_started/step_by_step/signals.html)
- [S10] [Project organization](https://docs.godotengine.org/en/4.8/tutorials/best_practices/project_organization.html)
- [S11] [C# basics](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_basics.html)
- [S12] [C# global classes](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_global_classes.html)
- [S13] [C# style guide](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_style_guide.html)
- [S14] [Node](https://docs.godotengine.org/en/4.8/classes/class_node.html), `set_multiplayer_authority`
- [S15] [High-level multiplayer](https://docs.godotengine.org/en/4.8/tutorials/networking/high_level_multiplayer.html), "Secure multiplayer design"
- [S16] [SceneReplicationConfig](https://docs.godotengine.org/en/4.8/classes/class_scenereplicationconfig.html)
- [S17] [Resources](https://docs.godotengine.org/en/4.8/tutorials/scripting/resources.html)
- [S18] [Resource](https://docs.godotengine.org/en/4.8/classes/class_resource.html)
- [S19] [Godot notifications](https://docs.godotengine.org/en/4.8/tutorials/best_practices/godot_notifications.html), "_init vs. initialization vs. export"
- [S20] [Area2D](https://docs.godotengine.org/en/4.8/classes/class_area2d.html)
- [S21] [ShapeCast2D](https://docs.godotengine.org/en/4.8/classes/class_shapecast2d.html)
- [S22] [Physics introduction](https://docs.godotengine.org/en/4.8/tutorials/physics/physics_introduction.html)
- [S23] [CollisionShape2D](https://docs.godotengine.org/en/4.8/classes/class_collisionshape2d.html)
- [S24] [`main/main.cpp`](https://github.com/godotengine/godot/blob/4.8-stable/main/main.cpp), the physics loop in `Main::iteration`
- [S25] [`godot_area_pair_2d.cpp`](https://github.com/godotengine/godot/blob/4.8-stable/modules/godot_physics_2d/godot_area_pair_2d.cpp) and [`godot_step_2d.cpp`](https://github.com/godotengine/godot/blob/4.8-stable/modules/godot_physics_2d/godot_step_2d.cpp)
- [S26] [`area_2d.cpp`](https://github.com/godotengine/godot/blob/4.8-stable/scene/2d/physics/area_2d.cpp) and [`godot_area_2d.cpp`](https://github.com/godotengine/godot/blob/4.8-stable/modules/godot_physics_2d/godot_area_2d.cpp), `set_monitoring` and `set_monitor_callback`
- [S27] [Troubleshooting physics issues](https://docs.godotengine.org/en/4.8/tutorials/physics/troubleshooting_physics_issues.html)
- [S28] [Using Area2D](https://docs.godotengine.org/en/4.8/tutorials/physics/using_area_2d.html)
- [S29] [Collision shapes (2D)](https://docs.godotengine.org/en/4.8/tutorials/physics/collision_shapes_2d.html)
- [S30] [RayCast2D](https://docs.godotengine.org/en/4.8/classes/class_raycast2d.html)
- [S31] [Ray-casting](https://docs.godotengine.org/en/4.8/tutorials/physics/ray-casting.html)
- [S32] [AnimationPlayer](https://docs.godotengine.org/en/4.8/classes/class_animationplayer.html), [AnimationMixer](https://docs.godotengine.org/en/4.8/classes/class_animationmixer.html), [Tween](https://docs.godotengine.org/en/4.8/classes/class_tween.html) and [Data preferences](https://docs.godotengine.org/en/4.8/tutorials/best_practices/data_preferences.html)
- [S33] [Timer](https://docs.godotengine.org/en/4.8/classes/class_timer.html)
- [S34] [`collision_polygon_2d.cpp`](https://github.com/godotengine/godot/blob/4.8-stable/scene/2d/physics/collision_polygon_2d.cpp)
- [S35] [NavigationRegion2D](https://docs.godotengine.org/en/4.8/classes/class_navigationregion2d.html)
- [S36] [AStarGrid2D](https://docs.godotengine.org/en/4.8/classes/class_astargrid2d.html)
- [S37] [Using NavigationServer](https://docs.godotengine.org/en/4.8/tutorials/navigation/navigation_using_navigationservers.html)
- [S38] [NavigationAgent2D](https://docs.godotengine.org/en/4.8/classes/class_navigationagent2d.html), [NavigationServer2D](https://docs.godotengine.org/en/4.8/classes/class_navigationserver2d.html) and [Using NavigationAgents](https://docs.godotengine.org/en/4.8/tutorials/navigation/navigation_using_navigationagents.html)
- [S39] [Optimizing navigation performance](https://docs.godotengine.org/en/4.8/tutorials/navigation/navigation_optimizing_performance.html)
