# How Enemies behave

This page is a picture of the code in `src/Enemies`, not a specification. It is derived from the code and never the other way round: where the two differ, the code is right and this page is out of date. Distances, speeds and times are left out on purpose. The ones to tune are in the Inspector, on the top node of `scenes/stalker.tscn`; the others are constants in the code.

The Stalker is the only kind of Enemy so far. A Swing stops at a Stalker but does nothing to it yet, so for now no attack hurts one.

## What a Stalker is doing

![A Stalker Wanders until it notices a Raider, then Chases, Circles and Strikes them, and Searches when it loses track of them or Senses a noise; Light that hurts it makes it Stagger and Retreat, or kills it](assets/enemy-behavior-states.svg)

- **It goes after one Raider at a time.** It picks the nearest one it is aware of and stays with them for as long as it sees or Senses them, even if another comes closer. Only an attack by a Raider that hurts it changes that: then it goes for that Raider. If it is not aware of them, it goes to where they attacked from, and no other Raider or noise draws it away before it is there.
- **Chase or Circle is a matter of distance.** It Chases slightly faster than a Raider walks, and Circles slightly slower. So a Raider can outwalk a Stalker that Circles, but not one that Chases. It Retreats as fast as it Chases, and Wanders and Searches as slowly as it Circles.
- **Of all it does by itself, only Circling and Striking make a sound.** A Stalker that goes silent may have left, or may be on its way to you. Besides that, it can be heard when an attack hurts it and when it dies; steady Light hurts it silently.
- **Each Stalker decides alone.** It never learns what another one knows, but a loud noise can draw several to the same spot.

## How it becomes aware of someone

![A Stalker sees a Raider in Light in front of it, Senses one close by even in Darkness, and Senses a noise through walls](assets/enemy-behavior-awareness.svg)

Seeing and Sensing nearby tell it who is there, so it goes after them. A noise tells it only where to look. While it is after a Raider, noise does not draw it away.

The brief Light of a Weapon counts as Light here: whoever stands in it can be seen for that moment.

## Circling

![A Stalker goes round a Raider in Light just outside its edge, goes round one in Darkness close by, and turns back where a wall or Light is in the way](assets/enemy-behavior-circling.svg)

The Light around a Raider keeps the Stalker at a distance. In Darkness nothing does, but it has to stay close, because there it can only Sense them.

If there is no Darkness it can get to, it does not Circle but goes straight for the Raider. Only a Raider inside a Hurt Radius is still Circled, just outside of it.

## Striking

![Once it has waited long enough, a Stalker goes into the Light to Strike, unless a wall, a Hurt Radius or another Stalker that is Striking keeps it Circling](assets/enemy-behavior-striking.svg)

Once it has Circled for a short, varying while, it Strikes. The time it Chases a Raider close enough to lunge at counts too, so walking on does not keep one safe. That while is shorter if the Raider is in Darkness. Circling a Raider in a large Light it may be too far away; then it first approaches through the Light, without a sound.

It winds up with a growl and stands still for a moment, then lunges to a little past where the Raider stood **when it growled**. So whoever hears the growl can step aside. The first Raider it touches is struck, whoever it was after. A wall stops it, and so does an attack that hurts it, during the wind-up as well. Steady Light that hurts it stops only the wind-up. If it does not lunge after all, the growl breaks off.

Stalkers take turns: while one winds up or lunges at a Raider, the others keep Circling them. And each Strikes only where it has a straight way to the Raider. A Hurt Radius is part of that way only for the lunge itself, so a Raider deep enough inside a large one is just Circled. Steady Light does not stop a lunge under way, but makes it Retreat once that is over.

Hit or miss, it then gets back out of the Light and Circles again. Where there is no Darkness to Circle in, it stays beside the Raider and Strikes again after each wait.

## Retreating

Light that hurts a Stalker interrupts whatever it was doing. An attack by a Raider first Staggers it, and then it Retreats away from that Raider. Steady Light makes it Retreat at once, to the nearest Darkness. It backs away facing the Raider, stays in the dark for a moment, and then goes on after them. If someone or something blocks its way, it looks for another one. Only without any Darkness to go to, it does not Retreat at all.

## Searching

![A Stalker that loses track of a Raider goes to where they last were, looks around in the dark there, and then Wanders again](assets/enemy-behavior-search.svg)

The Sighting is only a spot. A Raider who moves on in Darkness, out of its reach, is not followed. If the Stalker cannot get to the Sighting, it looks around where it got to instead.

## What Light does to its way

![Wandering, Chasing and Circling, a Stalker walks around Light; Searching, it crosses Light but goes around the Hurt Radius](assets/enemy-behavior-light.svg)

Light is a cost, not a wall. A Stalker weighs the Light on a way against the detour around it, and a Search makes it much more willing to cross. Otherwise it does so only when the detour would be very long, or to get back to its starting spot.

A Hurt Radius is a wall: it never walks into one, only lunges, and if one is switched on over it, it Retreats. If there is no way out, it goes for the Raider all the same, or to where it hurts least if it knows of none.

The brief Light of a Weapon changes none of this, so attacking does not clear a way.

## Who decides

Only the Host's computer runs any of this, as with nearly everything in the game: see [Who decides what](who-decides-what.md). Everyone else gets the Stalker's position, its aim, whether it is Circling and how much health it has left, and sees a figure that glides after them, as with [Raiders](raider-movement.md). They are also told when it growls, when an attack hurts it and when it dies, to show and sound that. What it is after and why stays with the Host.

To watch it live, press F3 on the Host: it shows each Enemy's state, Sighting and field of view.
