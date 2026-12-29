# How Weapons are set up

The first half of this page describes the code as it is: where the two differ, the code is right and this page is out of date. The second half is a **proposal** for what is still to come, and none of it is built.

How the Sword, the Staff and the Hammer will fight is in [the fight system](fight-system.md).

## Today: everyone has a Sword

The Sword is the only kind of Weapon. One click is one Swing that everyone sees and hears. It stops at the first Enemy or practice dummy that it touches, but does nothing else to it yet.

- **A Raider has at most one Weapon.** The place for it may be empty, but nobody can let go of a Weapon yet.
- **The Raider's scene names the starting Weapon**, and `raider.tscn` names `sword.tscn`. Each computer makes the Weapon itself, together with the Raider. Its node is always called `Weapon`, because messages find their node by its path.
- **A Weapon is told who holds it**, instead of taking its parent node. It gets the Raider and their body, so that an attack can ignore that body.
- **The Weapon is a picture of its own** on top of the upper body, which has empty hands in its own pictures. It turns with the upper body and is as hidden in Darkness as its Raider. It is not drawn while the Raider has Full Hands, Revives someone or is Downed. They cannot attack then, and an attack under way ends.
- **A Weapon says how the arms move**: which animation of the upper body fits its attack, if they hold still, and on which side it is. The figure of the Raider plays that, and knows no kind of Weapon.
- **A kind of Weapon is a class and a scene**, such as `Sword` and `sword.tscn`. Its numbers stand on the top node of that scene, so that they can be tuned in Godot.

What all Weapons share is in `src/Weapons`: `Weapon` has the holder, the way an attack and its contact go to the others, and the noise that Enemies Sense, and `WeaponLight` is the brief Light.

### How an attack reaches everyone

1. **The player clicks.** Their computer hands the click to its Weapon, unless the player cannot attack now.
2. **The Weapon decides when the attack starts**, by its own rules. For the Sword, these rules are how fast it can Swing, the early click and the side. The Weapon only reports the start, with one number that only its own kind understands. For the Sword it is the side, and a Staff or a Hammer can send its Mode.
3. **The `RaiderPlayerController` hears the report.** It calls `Raider.ShowAttack` with the number, so its player sees the attack at once, and sends the number to the Host.
4. **The Host passes it on to everyone**, but only if it comes from the player whose Raider it is and that Raider can attack. It does not check how fast someone attacks. For each attack that it passes on, the Host makes the noise that Enemies Sense.
5. **On every other computer, the `RaiderRemoteController` of that Raider calls the same `Raider.ShowAttack`** with the number. The message also arrives at the attacker's own computer, but nothing there listens to it, because the Raider has a `RaiderPlayerController` instead.

### How a contact reaches everyone

1. **The attacker's computer decides which Enemy the attack touches**, by where its player sees the Enemies. What an attack can touch is an `IAttackable`: an Enemy or a practice dummy, never a Raider. An Enemy behind a wall is not touched. The Weapon reports the Enemy.
2. **The `RaiderPlayerController` calls `Raider.ShowContact`**, so the blade stops at once, and tells the Host which Enemy it is. The Host passes that on to everyone, unless the Raider cannot attack or the Enemy is dead or gone.
3. **On every other computer, the `RaiderRemoteController` calls the same `Raider.ShowContact`.** The Weapon there stops at that Enemy, wherever its own blade is at that moment. It judges nothing.

These messages are in `RaiderNetworkGateway`, a child node of the Raider, and are the same for every kind of Weapon.

## Proposal: a list, and numbers in scenes

![A list names all Weapon scenes and gives each a number, the place in the Raider takes one of them, and each scene sets its numbers and uses a class for its behaviour](assets/weapon-setup-proposal.svg)

The idea is to separate **how a kind of Weapon behaves**, which is a class, from **what one Weapon is like**, which is a scene.

| To add | It takes |
| --- | --- |
| A second Sword with other numbers | a scene that inherits the Sword's, and an entry in the list |
| Another kind of Weapon | a class that extends `Weapon`, a scene, and an entry in the list |

Neither changes the Raider or the other Weapons.

### What is still to come

1. **A list names all Weapons.** The Host [decides](who-decides-what.md) which one a Raider has, and sends its number from the list. Every computer makes that Weapon itself.
2. **Shots are in the Level**, not in the Staff, so that they fly on when the Raider changes Weapons or leaves.

A plain list of scenes is enough to begin with. An armory that shows Weapons without making them also needs a name, a picture and a description for each. The entries can then become a Godot `Resource` that holds these and the scene.

### When

Not before it is needed:

- **When Raiders [take and let go of Weapons](https://github.com/tomschinelli/raidiance/issues/217)**: the list. The number of a Raider's Weapon must then also reach a player who joins late, who would otherwise see the Weapon that the Raider started with.
- **With the Staff:** the Shots.
