# How Weapons are set up

The first half of this page describes the code as it is: where the two differ, the code is right and this page is out of date. The second half is a **proposal** for what is still to come, and none of it is built.

How the Sword, the Staff and the Hammer will fight is in [the fight system](fight-system.md).

## Today: a place that may be empty

There is no kind of Weapon yet, so every Raider has empty hands and attacking does nothing.

- **A Raider has at most one Weapon.** The place for it may be empty.
- **The Raider's scene names the starting Weapon**, and `raider.tscn` names none. Each computer makes the Weapon itself, together with the Raider. Its node is always called `Weapon`, because messages find their node by its path.
- **A Weapon is told who holds it**, instead of taking its parent node. It gets the Raider and their body, so that an attack can ignore that body.

What all Weapons share is in `src/Weapons`: `Weapon` has the holder and the noise that Enemies Sense, and `WeaponLight` is the brief Light.

## Proposal: a list, and numbers in scenes

![A list names all Weapon scenes and gives each a number, the place in the Raider takes one of them, and each scene sets its numbers and uses a class for its behaviour](assets/weapon-setup-proposal.svg)

The idea is to separate **how a kind of Weapon behaves**, which is a class, from **what one Weapon is like**, which is a scene.

| To add | It takes |
| --- | --- |
| A second Sword with other numbers | a scene that inherits the Sword's, and an entry in the list |
| Another kind of Weapon | a class that extends `Weapon`, a scene, and an entry in the list |

Neither changes the Raider or the other Weapons.

### What is still to come

1. **Numbers stand in the scenes.** Each Weapon has them as `[Export]` fields on the top node of its scene, so that they can be tuned in Godot.
2. **The Raider tells its Weapon that its player attacks.** The `attack` input action exists, but nothing reads it.
3. **The Weapon is a picture of its own** on top of the body with empty hands, as [Which art and sounds the fight system needs](https://github.com/tomschinelli/raidiance/issues/180) decided.
4. **A list names all Weapons.** The Host [decides](who-decides-what.md) which one a Raider has, and sends its number from the list. Every computer makes that Weapon itself.
5. **Shots are in the Level**, not in the Staff, so that they fly on when the Raider changes Weapons or leaves.

A plain list of scenes is enough to begin with. An armory that shows Weapons without making them also needs a name, a picture and a description for each. The entries can then become a Godot `Resource` that holds these and the scene.

### When

Not before it is needed:

- **With the first Weapon**, the [Sword](https://github.com/tomschinelli/raidiance/issues/206): its numbers, the attack and its picture.
- **When Raiders [take and let go of Weapons](https://github.com/tomschinelli/raidiance/issues/217)**: the list. The number of a Raider's Weapon must then also reach a player who joins late, who would otherwise see the Weapon that the Raider started with.
- **With the Staff:** the Shots.
