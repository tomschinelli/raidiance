# How Raiders move together

Every computer in the Party has a copy of every Raider, but only the Host's computer moves them. The others send what their player wants to do and show what the Host's computer decided. [Who decides what](who-decides-what.md) shows this for the whole game.

The examples follow one Raider, Anna's, in a Party where Ben has also joined.

## From key press to screen

![Anna's input goes to the host, which moves the body and sends position and aim back to every computer](assets/raider-movement-loop.svg)

- **Blue is a wish.** Anna's computer sends a direction and an aim, never a position.
- **Orange is the result.** Everyone gets it, Anna included, so all computers agree on who stands where and who bumped into whom.
- **The figure is not the body.** The body jumps to each update as it arrives. Ben sees a figure that glides after it, which hides uneven arrival.
- **Anna's own aim skips the trip** and follows their mouse or right stick at once. Everyone else sees the aim the Host's computer sent.

The Host plays too. For their own Raider, the same steps all happen on one computer.

## What it costs: a delay

![Anna sees their Raider move only after the input reached the host and the new position came back](assets/raider-movement-delay.svg)

Anna's Raider does not move until the answer is back, so a slow connection is felt as sluggish movement. The Host does not have this delay.

Hiding it would take client-side prediction: Anna's computer would move the Raider right away and correct it when the answer arrives. The game does not do this, which keeps a single place where movement happens.

Lost messages need no repair. Input and results are sent continuously, so the next one replaces whatever went missing.

## Whose input counts

![The host accepts input for a Raider only from the player who owns it](assets/raider-movement-sender.svg)

Input comes from other computers and cannot be trusted. The sender is not part of the message: Godot knows it from the connection, so Ben cannot pose as Anna. The Host's computer also limits the speed, so a modified game cannot make a Raider run faster.
