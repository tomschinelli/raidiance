# Technical names, and on which computer they run

The technical parts of the game, such as a controller or a gateway, have names that also tell on which computer they run. This page says where the words come from, and which parts a Raider and a Stalker have. It is a picture of the code, not a specification: where the two differ, the code is right and this page is out of date.

## Where a new name comes from

1. **Godot's word**, if it has one.
2. **Else Unreal's word.** It may mean a little less or more there. The table below then says how.
3. **Else our own.**

We skip a word if it gives one thing two names or misleads:

- **Server** is Godot's word for what we already call the Host.
- **Authority** means in Godot which computer owns a node. That can be a player's computer, so it does not say "only on the Host".

The order is for technical parts only. Words of the game, such as Raider and Downed, are in the [glossary](../../GLOSSARY.md). Nothing gets a new name just because of the order.

## The words

| Word | What it is here | Runs on | Godot and Unreal |
| --- | --- | --- | --- |
| `…PlayerController` | steers for the player at this computer, and shows what only they see | only the computer of that player | Unreal's word. There it also exists on the server |
| `…RemoteController` | shows what a friend's Raider does | every computer but the friend's | our own word. In Unreal, a player's character has no controller on another player's computer |
| `…AiController` | decides what an Enemy wants to do | only the Host's computer | Unreal's word, with the same meaning |
| `…NetworkGateway` | carries the messages about one object, and decides nothing | every computer | our own word, after the design pattern "Gateway" |
| `Synchronizer` | copies values from the Host to the other computers | every computer | Godot's word, from `MultiplayerSynchronizer` |
| `…Spawner` | makes an object appear on the other computers when the Host makes it | every computer | Godot's word, from `MultiplayerSpawner` |
| `…Host` | the part of a class that only the Host runs | only the Host's computer | our own word. Godot says server. Unreal says listen server for a server with a player at it |
| `…OnHost` | a method that only works on the Host, in a class that every computer has | only the Host's computer | our own word, like `…Host` |

## The parts of a Raider

Each computer has one `Raider` object for each Raider in the Party. Which parts it has depends on where "my computer" stands.

| The `Raider` object | Controller | Gateway | `RaiderHost` |
| --- | --- | --- | --- |
| I am the Host: my Raider | `RaiderPlayerController` | yes | yes |
| I am the Host: a friend's Raider | `RaiderRemoteController` | yes | yes |
| I have joined: my Raider | `RaiderPlayerController` | yes | no |
| I have joined: anyone else's Raider | `RaiderRemoteController` | yes | no |

`RaiderSpawner` chooses the controller, on each computer for itself.

## The parts of a Stalker

| The `Stalker` object | Controller | Gateway | `StalkerHost` |
| --- | --- | --- | --- |
| I am the Host | `StalkerAiController` | no | yes |
| I have joined | none | no | no |

An object gets a controller if somebody steers it. It gets a gateway only if its messages crowd out the rest of its class, or if several kinds of thing share them. The messages of a Stalker are few, so they stay in `Stalker`. Those about a grid are the same for every Enemy that has one, so they are in `EnemyGridNetworkGateway`. So far only a practice dummy has a grid.

## Gateway or Synchronizer

- **The `Synchronizer` is for what is true all the time**, such as the position or being Downed. It only goes from the Host to the others.
- **The gateway is for messages.** It carries what happens once, such as an attack, in both directions, and it can tell a single player, such as about a Strike. It also carries the direction and aim that a player sends to the Host all the time.

[Who decides what](who-decides-what.md) shows what the computers tell each other.
