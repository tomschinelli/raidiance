# How Weapons are set up

The first half of this page is a picture of the scenes and the code as they are: where the two differ, the code is right and this page is out of date. The second half is a **proposal** for when more Weapons come. None of it is decided, and only the noise and burst that `Weapon` shares are built.

What a Weapon does in the game is in [How Weapons work](weapons.md).

## Today: one Gun, built in

![The Raider scene contains the Gun scene, which names the Shot scene; looks and sound are set in the scenes, but most numbers are fixed in the code](assets/weapon-setup-today.svg)

Three scenes in `scenes/` belong together:

- **`raider.tscn` contains the Gun.** Each Raider is made from this scene, so each has a Gun from the start. The Raider's `_weapon` field points to that node.
- **`gun.tscn` is the Gun**, with its flash and its bang as child nodes. It also names the scene to make each Shot from.
- **`shot.tscn` is one Shot** with its Light. The Gun makes a new one each time it fires, and it removes itself when its Light goes out.

To change how the Gun looks or sounds, open its scene in Godot. To change how it plays, such as its fire rate or damage, change the constants at the top of `Gun.cs` and `Shot.cs`.

## What is hard-wired

The code of a Raider is ready for other Weapons, because it knows only `Weapon`. `Weapon` also has what they share: who holds it, the burst and the noise. What is around it is not ready:

| Today | Why a second Weapon does not fit |
| --- | --- |
| The Gun is a fixed node in `raider.tscn` | Nothing says which Weapon a Raider has, so all have the same one and cannot change it. |
| The numbers are constants in `Gun.cs` and `Shot.cs` | A quieter or faster gun would need a copy of the class, although it behaves the same. |
| A Weapon takes its parent node as the Raider who holds it | It works only directly below a Raider, not in a slot. |
| Shots are child nodes of the Gun | Taking the Gun away removes its Shots in flight, and they never burst. |
| The Gun is drawn into the Raider's upper body | Every Weapon would look like the Gun, held and fired. |
| Input is only the trigger and a direction | A grenade that lands at the cursor also needs to know how far away that is. |

The multiplayer and visibility checks need only a node called `Weapon`. Those that follow Shots still expect them to be its child nodes.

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
2. **`Weapon` is given its holder**, instead of taking its parent node.
3. **The Raider gets an empty slot.** The Host [decides](who-decides-what.md) which Weapon goes in, and sends its number from the list. Every computer makes that Weapon itself. Its node has the same name for every Weapon, because messages find their node by its path.
4. **Shots move out of the Weapon** into the Level, so that they fly on when the Raider changes Weapons or leaves.

A plain list of scenes is enough to begin with. An armory that shows Weapons without making them also needs a name, a picture and a description for each. The entries can then become a Godot `Resource` that holds these and the scene.

### When

Not all at once, and not before it is needed: the first playable has only the Gun. The shared noise and burst are already in `Weapon`, so that they stay if the Gun goes before the next Weapon exists.

- **With a second Weapon:** the numbers, the slot with the given holder, and the list.
- **When Raiders can change Weapons during a Raid:** the Shots. The number of the Weapon must then also reach a player who joins late, who would otherwise see the Weapon that the Raider started with.

### Still open

- **The look** is decided in [Which art and sounds the fight system needs](https://github.com/tomschinelli/raidiance/issues/180): the Weapon is a picture of its own on top of a body with empty hands. The makers can later draw an attack animation for each Weapon.
- **Aiming a throw:** whether the input also sends the spot under the cursor, or a grenade always flies equally far.
- **Choosing** is decided in [The first Weapons and how to pick one](https://github.com/tomschinelli/raidiance/issues/159): everyone starts with a sword, carries at most one Weapon, and changes it during the Raid.
