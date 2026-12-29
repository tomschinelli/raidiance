# Who decides what

In a Party, every computer runs its own copy of the game. This page shows for each interaction which computer decides it, and what the others are told.

It is a picture of the code, not a specification: where the two differ, the code is right and this page is out of date. Rows marked **planned** belong to the [fight system](fight-system.md), which is decided but mostly not built. What can go wrong on the way, such as a late message, is in [Network cases](../agents/network-cases.md). Which parts of the code run on which computer is in [Technical names](technical-names.md).

The examples follow Anna and Ben, who have both joined a Host. In the pictures, blue is a wish, orange is what the Host decided, violet is what Anna's computer decided, and grey is a step inside one computer.

## The rule: the Host decides

![Anna's wish goes to the Host, which checks it, decides, and tells every computer the result, Anna's included](assets/who-decides-what-host.svg)

- **Anna's computer sends a wish, never a result.** The Host checks whether it is possible and whether it comes from Anna.
- **Everyone gets the same result**, so all computers agree. Anna sees it only when it is back, so a slow connection makes the game feel sluggish.
- **Anna and Ben never talk to each other directly.** All messages go to the Host or come from the Host.
- **The Host plays too.** For their own Raider, all of this happens on one computer, without the delay.

## The exception: an attack

![Anna's computer decides what the attack hits and shows it at once; the Host enters the result into the grid, decides what follows, and tells every computer](assets/who-decides-what-attack.svg)

What Anna sees on their screen counts, so an attack feels immediate. The Host still keeps the one true grid of each Enemy and decides everything that follows from the attack. The reasons are in [ADR 0004](../adr/0004-attackers-computer-decides-what-an-attack-hits.md). So far an attack only stops at the Enemy it touches; what it does to that Enemy is planned.

## Every interaction

"At once" is what a player's own computer shows without waiting for the Host.

### The Party and the Lobby

[How players join a Party](joining-a-party.md) shows the order of these steps, and why the Host sometimes waits.

| Interaction | Who decides | What the others are told | At once |
| --- | --- | --- | --- |
| Joining | the Host: only with the same version of the game, and not while a Raid runs, starts or ends | who joins: yes, or the reason for a no. Everyone else: the new list of names | the Lobby, still without names |
| One's name | each player for themselves; the Host shortens it if need be | the Host sends everyone the whole list | nothing |
| Joining a Raid under way, only possible if launch options started it | the Host | who joins: which Light Sources are on, where each portable one is or who carries it, and which cells of each grid are revealed, besides what everyone gets all the time | the Raid, still without Raiders |
| Opening the router, and the Port Check | the Host | nothing | |
| Leaving | each player for themselves | the Host notices, removes the Raider and sends the new list of names. What the Raider held stays on the spot | the main menu |
| The Host leaves, or the connection breaks | nobody: each computer notices it by itself | nothing. Each works out whether the Host left or the connection was lost | the main menu with the reason |

### A Raid from start to end

| Interaction | Who decides | What the others are told | At once |
| --- | --- | --- | --- |
| Starting a Raid | the Host, who first waits for anyone still joining | that it starts and how large the Party is, then every Raider and where they stand | |
| What the Level looks like | nobody: it is part of the game, so everyone has the same | nothing | the whole Level |
| The Raid Result | the Host | which one it is | |
| Going back to the Lobby | the Host: some time after the Raid Result, or sooner if the player who hosts chooses it | that the Raid is over, and why | |
| Clearing away the old Raid | the Host, once every computer has said that it sends nothing more about it | that it can go | the Lobby, while the old Raid waits out of sight |
| Opening the Esc menu | each player for themselves | nothing. The Raid goes on, and their Raider just gets no more input | the menu |

### Raiders

| Interaction | Who decides | What the others are told | At once |
| --- | --- | --- | --- |
| Moving | the Host, from the direction that the player presses, or how far they tilt the left stick. Without input for a moment, the Raider stands still | position and speed, all the time | nothing: one's own Raider waits for the Host too. See [How Raiders move together](raider-movement.md) |
| Aiming | the player, through the Host | the aim, all the time | one's own Raider turns with the mouse or the right stick |
| What E or Cross would act on | the player's computer: it picks the thing and shows the prompt | the Host: which thing, and what to do to it | the prompt |
| Using it | the Host: only if the Raider is close enough and using it still does what the prompt said | the result, see the next rows | nothing |
| Switching a Light Source | the Host | whether it is on | nothing |
| Carrying a portable Light Source and putting it down | the Host, who also makes a Raider let go when they are Downed or leave | who carries it, or where it lies | nothing |
| Reviving | the Host, who counts the time and cancels it when E or Cross is let go or the Raider is hurt | who revives whom and how far it is, all the time. Only these two players see the ring | nothing |
| Health | the Host | only the player whose Raider it is: how much is left after a Strike and after a Revive, and where the Strike came from | the Health that comes back by itself |
| Being Downed | the Host | that the Raider is Downed, all the time | nothing |

### Light, sight and noise

| Interaction | Who decides | What the others are told | At once |
| --- | --- | --- | --- |
| Whom Enemies see and Sense, who stands in Light, and how much it hurts an Enemy | the Host | nothing, only what follows from it | |
| What a player sees on the screen | each computer for its own Raider. It knows where everyone is, and hides whoever that Raider cannot see, with their grid | nothing | everything |
| Which noises Enemies Sense | the Host | nothing | |
| Which sounds a player hears | each computer, by how far away the sound is | nothing. The sound belongs to what they are told, such as a growl | |

### Enemies

| Interaction | Who decides | What the others are told | At once |
| --- | --- | --- | --- |
| What an Enemy does, where it goes and whom it is after | the Host | its position, its aim and whether it Circles, all the time. Not whom it is after, or why. See [How Enemies behave](enemy-behavior.md) | |
| Growling before a Strike | the Host | when the growl starts, and when it breaks off | |
| Whether a Strike hits | the Host, by where everyone stands on the Host's computer | what it does to the Raider, see Health and being Downed | nothing |
| Hurting an Enemy, and its death | the Host | how much Health it has left, all the time, and the moment when an attack hurts it and when it dies | nothing |
| Hurting the target dummy in the test Room | the Host | how much it was hurt, and when it Senses a noise | nothing |

The grid replaces the Health of Enemies once the fight system is built.

### Attacks and an Enemy's grid

These rows come from [What the computers of a Party send each other about an Enemy's grid](https://github.com/tomschinelli/raidiance/issues/171), and hold for every Weapon.

| Interaction | Who decides | What the others are told | At once |
| --- | --- | --- | --- |
| Attacking | the attacker's computer. The Host only passes on an attack that comes from the player whose Raider it is, and that Raider can attack | that the attack starts, and for a Swing from which side. They replay it. See [How Weapons are set up](weapon-setup.md) | the attack |
| Which Enemy it touches | the attacker's computer, by where its player sees the Enemy. The Host only passes on a contact with an Enemy that is still alive, and only if it comes from the player whose Raider it is, and that Raider can attack | which Enemy it is. They stop the blade there, without judging anything | the blade stops |
| **Planned:** which Section it hits, and whether it Bounces Off, fills cells or is a Critical Strike | the attacker's computer, by what its player sees | the Host: the Section, the Mode and the result, in the same message as the contact. Everyone else: only the contact and its result | the result, with flash and sound, and the cells it filled |
| **Planned:** refusing a contact with an Enemy much too far away, or one that does not fit the grid | the Host | nothing | the attacker saw a hit that does nothing, and the cells open again soon |
| Which cells Light reveals. So far only a practice dummy has a grid | the Host, who keeps the one true grid | the whole grid whenever it changes | nothing |
| **Planned:** which cells are filled, and whether an Enemy Regenerates | the Host, in the same grid | the whole grid whenever it changes | only the cells that one's own attack filled |
| **Planned:** throwing an Enemy, breaking off its Strike, and its death | the Host | the same as for everything an Enemy does | nothing |
| **Planned:** a Strike and a Critical Strike at the same moment | the Host: a Strike that has landed there stays | the Health of the Raider, as above | the attacker may have seen the Strike stop in time |
| **Planned:** the outline of a Section, and one's own shape in it | each computer for its own player | nothing | the outline and the shape |

The Lantern and changing Weapons have no rows yet, because no decision says how their messages go.
