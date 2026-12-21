# How Enemies behave

This page is a picture of the code in `src/Enemies`, not a specification. It is derived from the code and never the other way round: where the two differ, the code is right and this page is out of date. Distances, speeds and times are left out on purpose; they are constants in the code.

The Stalker is the only kind of Enemy so far. It does not Strike yet.

## What a Stalker is doing

![A Stalker Wanders until it notices a Raider, then Chases or Circles them, and Searches when it loses track of them or Senses a noise](assets/enemy-behavior-states.svg)

- **It goes after one Raider at a time.** It picks the nearest one it is aware of and stays with them for as long as it sees or Senses them, even if another comes closer.
- **Chase or Circle is a matter of distance.** It Chases slightly faster than a Raider walks, and does everything else slightly slower. So a Raider can outwalk a Stalker that Circles, but not one that Chases.
- **Only Circling makes a sound.** A Stalker that goes silent may have left, or may be on its way to you.
- **Each Stalker decides alone.** It never learns what another one knows, but a loud noise can draw several to the same spot.

## How it becomes aware of someone

![A Stalker sees a Raider in Light in front of it, Senses one close by even in Darkness, and Senses a noise through walls](assets/enemy-behavior-awareness.svg)

Seeing and Sensing nearby tell it who is there, so it goes after them. A noise tells it only where to look. While it is after a Raider, noise does not draw it away.

The flash of a gun counts as Light here: whoever fires can be seen for a moment, on top of being Sensed.

## Circling

![A Stalker goes round a Raider in Light just outside its edge, goes round one in Darkness close by, and turns back where a wall or Light is in the way](assets/enemy-behavior-circling.svg)

The Light around a Raider keeps the Stalker at a distance. In Darkness nothing does, but it has to stay close, because there it can only Sense them.

If there is no Darkness it can get to, it does not Circle but goes straight for the Raider. Only a Raider inside a Hurt Radius is still Circled, just outside of it.

## Retreating

Light that hurts a Stalker interrupts whatever it was doing. A Shot first Staggers it, and then it Retreats away from whoever fired. Steady Light makes it Retreat at once, to the nearest Darkness. It backs away facing the Raider, stays in the dark for a moment, and then goes on after them. Without any Darkness to go to, it does not Retreat at all.

## Searching

![A Stalker that loses track of a Raider goes to where they last were, looks around in the dark there, and then Wanders again](assets/enemy-behavior-search.svg)

The Sighting is only a spot. A Raider who moves on in Darkness, out of its reach, is not followed. If the Stalker cannot get to the Sighting, it looks around where it got to instead.

## What Light does to its way

![Wandering, Chasing and Circling, a Stalker walks around Light; Searching, it crosses Light but goes around the Hurt Radius](assets/enemy-behavior-light.svg)

Light is a cost, not a wall. A Stalker weighs the Light on a way against the detour around it, and a Search makes it much more willing to cross. Otherwise it does so only when the detour would be very long, or to get back to its starting spot.

A Hurt Radius is a wall: it never walks into one, and if one is switched on over it, it Retreats. If there is no way out, it goes for the Raider all the same, or to where it hurts least if it knows of none.

The brief Light of Shots changes none of this, so firing does not clear a way.

## Who decides

Only the Host's computer runs any of this. Everyone else gets the Stalker's position, its aim and whether it is Circling, and sees a figure that glides after them, as with [Raiders](raider-movement.md).

To watch it live, press F3 on the Host: it shows each Enemy's state, Sighting and field of view.
