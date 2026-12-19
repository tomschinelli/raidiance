# Godot 4.8 multiplayer from C#

Research for [#3](https://github.com/tomschinelli/raidiance/issues/3). Question: what Godot 4.8 offers C# for host-authoritative online co-op, and how to use it from C#.

Context already decided: online co-op, host-authoritative (the host runs all rules; clients send input and show state), join by direct IP or LAN, solo play means a host with nobody joined, and a Party has 1 to 5 Raiders.

Sources are cited inline as [S1], [S2], and so on. They are listed at the end. Anything not taken directly from a source is marked **(inference)**.

## Answer in brief

- The built-in high-level multiplayer API (ENet + `MultiplayerSpawner` + `MultiplayerSynchronizer` + RPCs) fits our model. The host is peer `1`, and every node's authority defaults to the server [S1]. A solo Raid is the same code with zero clients connected **(inference)**.
- In C#, RPCs are `[Rpc(...)]` attributes on methods of `Node`-derived classes, called with `Rpc(MethodName.Foo, args)` or `RpcId(peerId, MethodName.Foo, args)` [S1][S2].
- Recommended pattern: the server owns each Raider's body. A child "input" node is owned by that Raider's peer and carries input to the host, either through its own `MultiplayerSynchronizer` or through `AnyPeer` RPCs. The host simulates and replicates state back [S5].
- C# pitfalls are small and known: peer IDs are `long` in signals but `int` in some methods; avoid overloaded `[Rpc]` methods; never send Godot `Object`s or C# classes as RPC arguments; touch multiplayer only from the main thread; and C# projects cannot export to the Web. The Web limit does not matter for IP/LAN on desktop.
- Local testing: in the editor, use **Debug > Customize Run Instances** (formerly *Run Multiple Instances*) to launch 2 to 5 instances. Outside the editor, use command-line instances with `--position`/`--resolution` and user args after `--` [S5][S6][S7].

## 1. Hosting and joining by IP (ENet)

`ENetMultiplayerPeer` [S1]:

```csharp
const int Port = 7000;        // example value from the docs, not an engine default
const int MaxClients = 4;     // Party of 5 = host + 4 clients

// Host (also used for solo play)
var peer = new ENetMultiplayerPeer();
var err = peer.CreateServer(Port, MaxClients);
if (err != Error.Ok) { /* port in use, etc. */ }
Multiplayer.MultiplayerPeer = peer;

// Join
var peer = new ENetMultiplayerPeer();
peer.CreateClient(address, Port);   // e.g. "127.0.0.1" or a LAN IP
Multiplayer.MultiplayerPeer = peer;

// Leave / stop networking. The docs assign null, but then GetUniqueId() logs an error in
// every node that still runs (seen in #21).
Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
```

- The server's unique ID is always `1`. Clients get random positive IDs. Use `Multiplayer.GetUniqueId()` and `Multiplayer.IsServer()` [S1].
- `MultiplayerApi` signals: `PeerConnected(id)` and `PeerDisconnected(id)` fire on everyone. `ConnectedToServer`, `ConnectionFailed` and `ServerDisconnected` fire on clients only [S1]. These are the hooks for "a Raider joined or left the Party".
- ENet uses UDP only, so internet hosting needs a forwarded **UDP** port. LAN and direct IP need nothing extra [S1].
- Solo: call `CreateServer` and nobody joins. All "am I the server" branches still hold, because `IsServer()` is true **(inference)**. Another option is to never set a peer. The default `OfflineMultiplayerPeer` also reports the local ID as 1 [S1]. Using a real server keeps one code path, and a Raid could later open to joiners **(inference)**.

## 2. RPCs from C#

The attribute comes from the engine source (`RpcAttribute.cs`) [S3]:

```csharp
[Rpc(MultiplayerApi.RpcMode.AnyPeer,          // who may call: Authority (default) | AnyPeer
     CallLocal = false,                        // also run on the caller? default false
     TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable, // default Reliable
     TransferChannel = 0)]
private void SubmitInput(Vector2 move, Vector2 aim, bool firing) { ... }

// calling
Rpc(MethodName.SubmitInput, move, aim, firing);          // to all peers
RpcId(1, MethodName.SubmitInput, move, aim, firing);     // to the host only
```

- **Mode** [S1][S3]: `Authority` lets only the node's multiplayer authority invoke it remotely; this is the server by default and suits host-to-client "state/event" RPCs. `AnyPeer` lets any peer call it; this suits client-to-host input or requests. Methods without the attribute cannot be RPC'd (`RpcMode.Disabled`).
- **CallLocal** [S1]: set it to `true` when the host is also a Raider and must run the effect itself, for example a "play muzzle flash" broadcast.
- **TransferMode** [S1]: `Reliable` is resent until acknowledged, keeps order, and has a real cost. `Unreliable` may be lost or reordered. `UnreliableOrdered` drops late, older packets. Use unreliable or unreliable-ordered for per-tick input and position, and reliable for discrete events such as a Shot fired, a Raider downed, a Ward broken, or a Raid ended **(inference on the game mapping)**.
- **Who called**: `Multiplayer.GetRemoteSenderId()` inside the RPC [S1]. With `AnyPeer` the host **must** check that the sender owns the Raider it is acting on. This is the core anti-cheat and anti-bug rule for host-authoritative play **(inference)**.
- **Rules that bite** [S1]:
  - RPCs work only on `Node`-derived classes.
  - Sender and receiver nodes must have the **same NodePath**. When adding nodes that use RPCs, use `AddChild(node, forceReadableName: true)` or set names explicitly.
  - RPC config is check-summed **per script**. Every `[Rpc]` method must exist identically on client and server builds, even unused ones. Argument lists are not part of the check. A mismatch can surface as errors on a *different* RPC. Host and client always run the same build of our game, so this mostly matters while hot-iterating **(inference)**.
  - Arguments must be Variant-compatible. `Object`s and `Callable`s cannot be serialized [S1].

## 3. Authority

- Every node has a multiplayer authority. It defaults to the server (peer 1) and is changed with `SetMultiplayerAuthority(peerId)`; `IsMultiplayerAuthority()` tests it [S1][S5]. Authority applies per node, and by default the setting recurses into children.
- The host-authoritative pattern from the official scene-replication article [S5] works like this:
  - Each Raider scene is named after its peer ID (`raider.Name = id.ToString()`), so the NodePath matches on all peers.
  - The Raider body keeps **server authority**. Physics, damage, Light and Exposure all run on the host.
  - A child `PlayerInput` node gets `SetMultiplayerAuthority(id)` for the owning peer and processes input only where `IsMultiplayerAuthority()` is true. Its own `MultiplayerSynchronizer` sends the input fields to the host. The alternative is `AnyPeer` RPCs to peer 1.
  - Only the server spawns. Clients receive spawns through a `MultiplayerSpawner`.

## 4. MultiplayerSpawner

[S4a]

- It replicates nodes added as **direct children of `SpawnPath`** from the authority (the host) to all peers, including late joiners. Register scenes in the editor's Auto Spawn List or with `AddSpawnableScene(path)`.
- Custom spawns: set `SpawnFunction` (a `Callable`) on **all** peers, then call `Spawn(data)` on the authority. Every peer runs the function with that data. The function must return a Node that is **not** yet in the tree, and you must not `AddChild` it yourself.
- In C# this means a `Callable`, e.g. `SpawnFunction = Callable.From<Variant, Node>(SpawnRaider);`. The C# docs say Callables created with the C# `Callable` type are supported [S8]. This works as a `SpawnFunction` in 4.8, also with a typed parameter such as `Godot.Collections.Array` (confirmed in #21).
- `Spawned` and `Despawned` signals fire on remote peers only. `SpawnLimit` of 0 means unlimited. `ClearSpawnableScenes()` does not despawn existing nodes.
- Fit for us **(inference)**: one spawner for Raiders (keyed by peer ID), one for Enemies, and one for Shots if they are nodes. Short-lived Shots could also be plain reliable "Shot fired" RPCs that every peer simulates visually.

## 5. MultiplayerSynchronizer

[S4b][S4c]

- It sends listed properties (a `SceneReplicationConfig`) from the node's authority to the other peers. `RootPath` defaults to `".."`.
- Per-property modes: **Spawn** (sent once with the spawn), **Always** (sent every `ReplicationInterval` over unreliable transfer), and **OnChange** (sent over reliable transfer when the value changes, every `DeltaInterval`). The older `sync` and `watch` flags are deprecated.
- Visibility: `PublicVisibility`, `SetVisibilityFor(peer, bool)`, and `AddVisibilityFilter(Callable)`. If the root was spawned by a `MultiplayerSpawner`, visibility also controls whether that peer has the node spawned at all.
  - This could later support per-Raider Line of Sight: do not send Enemies a Raider cannot see. Note, though, that the glossary's Line of Sight is per Raider, while visibility is per peer **(inference)**.
- `Object`/`Resource` properties cannot be synced. Instance IDs and RIDs are meaningless across peers.
- Signals: `Synchronized` and `DeltaSynchronized`. Use them for client-side interpolation hooks.

## 6. Known C# gaps and pitfalls compared with GDScript

| Pitfall | Status | Source |
|---|---|---|
| Peer ID types: signals such as `PeerConnected` pass `long`, while `GetUniqueId()` and similar return `int`. You need casts. IDs are 32-bit positive, so `(int)id` is safe. | Closed as by-design / API compat. Expect the mix in 4.8. | [S9] godot#75396, #78011 |
| Overloaded methods where only one overload is `[Rpc]` resolve incorrectly. **Never overload an RPC method name.** | Open (filed on 3.x) | [S9] godot#40700 |
| `[Rpc]` methods emitted *entirely* by a source generator aren't found. A `partial` declaration in user code works. | Closed (fixed in 4.5 cycle) | [S9] godot#109061 |
| Passing a Godot `Object`-derived C# class as an RPC arg becomes `EncodedObjectAsId` and crashes. Send primitives, `Vector2`, arrays, or `Godot.Collections.Dictionary` instead. | Open (3.x); 4.x docs: Objects not serializable | [S1], [S9] godot#41917 |
| Calling `Rpc`/`RpcId` or touching multiplayer from a non-main thread (e.g. a `System.Timers.Timer` callback) crashes with `AccessViolationException`. Use Godot `Timer` nodes or `CallDeferred`. | Closed (user error, documented) | [S9] godot#77707 |
| C# (.NET) projects **cannot export to Web**, so the `WebSocket`/`WebRTC` peers matter less. Desktop ENet is unaffected. | Open | [S9] godot#70796 |
| Splitting nodes into a secondary csproj (shared client/server lib) breaks `[Export]`. Keep one game csproj. | Open (4.7.2) | [S9] godot#123459 |
| GDScript's `foo.rpc()` on a Callable has no C# form, so use `Rpc(MethodName.Foo)`. Mixing languages also fails: GDScript calling `.rpc()` on a C# method's Callable errors. Keep RPC code all-C#. Use `Callable.From(lambda)` in place of `bind`/`unbind`. | Closed | [S8], [S9] godot#84149 |

Apart from these, every high-level multiplayer class and method is exposed to C# through the generated bindings (`ENetMultiplayerPeer`, `MultiplayerApi`, `MultiplayerSpawner`, `MultiplayerSynchronizer`, `SceneReplicationConfig`). The official tutorial ships a C# version of every snippet [S1].

## 7. Running several instances locally

- **Editor:** use **Debug > Customize Run Instances**: enable multiple instances and set the count (we need up to 5). Each instance can get its own launch arguments, for example `--host` on instance 1 [S5][S7].
  - The scene-replication article calls the older menu *Debug > Run Multiple Instances* [S5].
  - The official manual page for this dialog could not be fetched; the 4.x menu name is confirmed only by third-party guides [S7].
- **Command line** [S6], for example:

  ```
  godot --path . --position 0,0     --resolution 960x540 --debug-mute-audio -- --host
  godot --path . --position 970,0   --resolution 960x540 --debug-mute-audio -- --join 127.0.0.1
  ```

  - Read the arguments after `--` with `OS.GetCmdlineUserArgs()`.
  - `--log-file` gives each instance its own log.
  - `--headless` exists for servers, but our host is also a Raider and needs a window.
- Suggested dev affordance **(inference)**: a debug-only auto-host or auto-join, driven by user args, so one press of F5 brings up a Party of N.

## Answered while building #21

- `SpawnFunction = Callable.From<…>(…)` works for custom Raider spawns.
- Input reaches the host through `AnyPeer` RPCs, sent unreliably and in order every physics tick. The host checks `GetRemoteSenderId()`, which is also right for its own local call.

## Open question

- How much latency does client-side display add without prediction? Host-authoritative movement with no client prediction feels laggy over the internet but is fine on a LAN.

## Sources

- [S1] Godot 4.8 docs, *High-level multiplayer*: https://docs.godotengine.org/en/4.8/tutorials/networking/high_level_multiplayer.html
- [S2] Godot docs, *C# API differences to GDScript*: https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_differences.html
- [S3] Godot source, `RpcAttribute.cs`: https://github.com/godotengine/godot/blob/master/modules/mono/glue/GodotSharp/GodotSharp/Core/Attributes/RpcAttribute.cs
- [S4a] Class reference, `MultiplayerSpawner`: https://docs.godotengine.org/en/stable/classes/class_multiplayerspawner.html
- [S4b] Class reference, `MultiplayerSynchronizer`: https://docs.godotengine.org/en/stable/classes/class_multiplayersynchronizer.html
- [S4c] Class reference, `SceneReplicationConfig`: https://docs.godotengine.org/en/stable/classes/class_scenereplicationconfig.html
- [S5] Godot blog, *Multiplayer in Godot 4.0: Scene Replication*: https://godotengine.org/article/multiplayer-in-godot-4-0-scene-replication/
- [S6] Godot docs, *Command line tutorial*: https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html
- [S7] Menu name "Customize Run Instances" (secondary; official page not found): https://doc.photonengine.com/fusion-godot/current/getting-started/quick-start-guide
- [S8] Godot docs, *C# API differences: Callable*: https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_differences.html#callable
- [S9] godotengine/godot issues:
  - #75396: https://github.com/godotengine/godot/issues/75396
  - #78011: https://github.com/godotengine/godot/issues/78011
  - #40700: https://github.com/godotengine/godot/issues/40700
  - #109061: https://github.com/godotengine/godot/issues/109061
  - #41917: https://github.com/godotengine/godot/issues/41917
  - #77707: https://github.com/godotengine/godot/issues/77707
  - #70796: https://github.com/godotengine/godot/issues/70796
  - #123459: https://github.com/godotengine/godot/issues/123459
  - #84149: https://github.com/godotengine/godot/issues/84149
