# How Weapons work

This page is a picture of the code in `src/Weapons`, not a specification. It is derived from the code and never the other way round: where the two differ, the code is right and this page is out of date. Distances, speeds and times are left out on purpose; they are constants in the code or set in the scenes.

The Gun is the only Weapon so far. How it is put together in Godot, and what has to change for a second one, is in [How Weapons are set up](weapon-setup.md).

## Weapon and Gun

![The Raider tells the Weapon that the trigger is held and hears when it fired; the Weapon uses the LevelOverseer; the Gun is a kind of Weapon and uses the Trigger, WeaponLight and Shot](assets/weapons-classes.svg)

`Weapon` is the agreement between a Raider and whatever they attack with. It has two parts:

- **`Hold`: the Raider tells the Weapon whether the trigger is held.** The Host's computer calls it in every physics tick, also while the trigger is not held. The Raider never says "fire". What a held trigger means is up to the Weapon, so one could charge up, or throw when the trigger is let go.
- **`Fired`: the Weapon tells the Raider that it fired.** This happens on every computer, and the Raider plays the firing animation.

So the code of a Raider does not know that it has a Gun.

`Weapon` also does what any kind of Weapon may need: it knows who holds it, hurts everyone near a burst, and lets Enemies Sense a noise. The rest is the Gun's own: how fast it fires, what it fires, how loud it is and how much it hurts.

## Firing a Shot

The example follows one Raider, Anna's, in a Party where Ben has also joined.

![Anna's input goes to the Host, which fires the Shot, tells every computer, decides where the Shot stops and lets it burst there](assets/weapons-firing.svg)

- **Blue is a wish.** The trigger travels with Anna's movement and aim, as in [How Raiders move together](raider-movement.md). Anna's computer never says that it fired, so a modified game cannot fire faster.
- **Orange is the result.** There are only two messages for each Shot: that it was fired, from where and in which direction, and where it stopped. Both always arrive. [Who decides what](who-decides-what.md) compares this with the rest of the game, and with the attacks that are planned.
- **Every computer flies its own copy in between.** A copy that touches something stops there, but that is only a guess. If the Host's Shot stopped elsewhere, a copy that has not got there yet flies on to that spot, and any other jumps to it.
- **Only the Host's Shot hurts and makes noise that Enemies Sense.** The bang that players hear is just a sound, though it carries as far.

A tap fires at once, and holding on fires at a steady rate. Tapping quickly is no faster than holding, and waiting saves up nothing.

## What its Light does

![The flash Exposes the Raider, the Shot lights up what it passes, and only the burst where it stops hurts Enemies](assets/weapons-light.svg)

**The Light one sees and the damage are two different things.** The flash and the Light of a Shot only reveal. The damage is a single burst when the Shot stops, and its Hurt Radius is smaller than the Light around it. The Light stays for a moment afterwards, but no longer hurts.

- **A direct hit takes the full damage.** Others near the spot take less the further away they are, and none in Shadow.
- **A Raider blocks a Shot but is never hurt**, nor by the burst beside them. The Shot ignores only the Raider who fired it.
- **The noise is made where the Raider stands**, not where the Shot stops.
- **There is no limit to its reach.** A Shot flies until it touches something.

What a Shot does to a Stalker beyond the damage is in [How Enemies behave](enemy-behavior.md#retreating).
