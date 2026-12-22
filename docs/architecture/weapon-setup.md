# How Weapons are set up

The first half of this page is a picture of the scenes and the code as they are: where the two differ, the code is right and this page is out of date. The second half is a **proposal** for when more Weapons come. None of it is built or decided.

What a Weapon does in the game is in [How Weapons work](weapons.md).

## Today: one Gun, built in

![The Raider scene contains the Gun scene, which names the Shot scene; looks and sound are set in the scenes, but most numbers are fixed in the code](assets/weapon-setup-today.svg)

Three scenes in `scenes/` belong together:

- **`raider.tscn` contains the Gun.** Each Raider is made from this scene, so each has a Gun from the start. The Raider's `_weapon` field points to that node.
- **`gun.tscn` is the Gun**, with its flash and its bang as child nodes. It also names the scene to make each Shot from.
- **`shot.tscn` is one Shot** with its Light. The Gun makes a new one each time it fires, and it removes itself when its Light goes out.

To change how the Gun looks or sounds, open its scene in Godot. To change how it plays, such as its fire rate or damage, change the constants at the top of `Gun.cs` and `Shot.cs`.

## What is hard-wired

The code of a Raider is ready for other Weapons, because it knows only `Weapon`. What is around it is not:

| Today | Why a second Weapon does not fit |
| --- | --- |
| The Gun is a fixed node in `raider.tscn` | Nothing says which Weapon a Raider has, so all have the same one and cannot change it. |
| The numbers are constants in `Gun.cs` and `Shot.cs` | A quieter or faster gun would need a copy of the class, although it behaves the same. |
| Noise and burst are private to the Gun | A light grenade needs both too and would have to copy them. |
| The Gun takes its parent node as the Raider who holds it | It works only directly below a Raider, not in a slot. |
| Shots are child nodes of the Gun | Taking the Gun away removes its Shots in flight, and they never burst. |
| The Gun is drawn into the Raider's upper body | Every Weapon would look like the Gun, held and fired. |
| Input is only the trigger and a direction | A grenade that lands at the cursor also needs to know how far away that is. |
| The Stalker's health is counted in Shots of the Gun | Making the Gun stronger makes the Stalker tougher too, so nothing changes against the Stalker, but other Weapons get weaker. |

The multiplayer and visibility checks also look for a node called `Gun`.

## Proposal: a slot, a list, and numbers in scenes

![The Raider has an empty slot, a list names all Weapon scenes, each scene sets its numbers and uses a class for its behaviour](assets/weapon-setup-proposal.svg)

The idea is to separate **how a kind of Weapon behaves**, which is a class, from **what one Weapon is like**, which is a scene.

| To add | It takes |
| --- | --- |
| Another gun | a scene that inherits `gun.tscn` with other numbers, and an entry in the list |
| Another kind of Weapon | a class that extends `Weapon`, a scene, and an entry in the list |

Neither changes the Raider or the other Weapons.

### What changes

1. **Numbers move into the scenes.** The constants of the Gun and the Shot become `[Export]` fields, as `ReachInTiles` of `WeaponLight` already is. Then they can be tuned in Godot. The `Trigger` must then be made in `_Ready`, because Godot fills these fields only after the constructor.
2. **`Weapon` gets what all Weapons need.** It knows its holder, who is given to it instead of taken from its parent node, and it can make a noise and a burst. The Gun keeps only what makes it a gun.
3. **The Raider gets an empty slot.** The Host decides which Weapon goes in, and sends its number from the list, as it already does with the Raider's colour. Every computer makes that Weapon itself. Its node has the same name for every Weapon, because messages find their node by its path.
4. **Shots move out of the Weapon** into the Level, so that they fly on when the Raider changes Weapons or leaves.
5. **The Stalker gets a health of its own.** How many Shots it takes then follows from both numbers, and a test can hold it in place.

A plain list of scenes is enough to begin with. An armory that shows Weapons without making them also needs a name, a picture and a description for each. The entries can then become a Godot `Resource` that holds these and the scene.

### When

Not all at once, and not before it is needed: the first playable has only the Gun.

- **With a second gun:** the numbers, the slot and the list, and the Stalker's health.
- **With the first Weapon that is not a gun:** the shared noise and burst. Only then is it clear what the two really share.
- **When Raiders can change Weapons during a Raid:** the Shots. The number of the Weapon must then also reach a player who joins late, who would otherwise see the Weapon that the Raider started with.

### Still open

- **The look:** either the upper body gets a hold and a fire animation for each Weapon, or the Weapon becomes a picture of its own on top of the Raider. The second needs fewer drawings, but the hands must fit every Weapon.
- **Aiming a throw:** whether the input also sends the spot under the cursor, or a grenade always flies equally far.
- **Stagger:** so far only a Shot Staggers an Enemy. Whether other Weapons do too is a rule for the `GLOSSARY.md`.
- **Choosing:** where Raiders get their Weapon, and whether they carry more than one. See [Leave a Raid through a door to a hub and spend loot](https://github.com/tomschinelli/raidiance/issues/16).
