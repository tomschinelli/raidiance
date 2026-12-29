# How a fight works

**This page is a plan, not a picture of the code.** Unlike the other pages here, it describes what is decided, and most of it is not built yet. Built so far: normal Light reveals the grids of two practice dummies, one of a Stalker and one of an Elder Stalker. Dots flicker in them meanwhile, a grid that is all revealed lights up once with a quiet sound, and a Swing stops at the dummies. It shows the decisions of the [Fight system map](https://github.com/tomschinelli/raidiance/issues/152) as a whole, and links the tickets that hold the reasons. Words such as Ward and Section are explained in the [glossary](../../GLOSSARY.md).

Distances, speeds and times are left out on purpose. The tickets have first values, and playing decides the rest.

## A fight at a glance

![Light reveals the grid of a Stalker cell by cell while attacks Bounce Off; once all of it is revealed, attacks fill the Pattern with Banelight, and the Stalker dies with the last cell](assets/fight-system-overview.svg)

Every fight has two steps: **first Light, then attack.**

1. **Reveal.** Each Enemy has a grid with one or more Patterns on it, hidden at first. Normal Light Weakens the Enemy: it reveals the grid cell by cell.
2. **Fill.** Once the whole grid is revealed, Weapons fill the Patterns with Banelight. The Enemy dies at once with the last cell, whichever attack fills it.

Enemies have no Health and no Health Circle: the grid takes their place. Raiders keep their Health as it is today.

Light helps and gives away at the same time. Darkness is dangerous, because Stalkers see in it and Strike sooner there. In Light, everyone can see the Raider from any distance.

## The grid

![The grid of a Stalker is one Section with one Pattern, the grid of an Elder Stalker is two by two Sections with a Pattern in each; a cell is hidden, revealed or filled](assets/fight-system-grid.svg)

- **Where it is**: upright above the Enemy, so it does not turn with the body. A player sees the grids of all Enemies that their own Raider sees, and everyone sees the same cells.
- **The Ward** is all that is still hidden. While any of it is left, nothing can be filled.
- **Revealing** goes at random over the whole grid, not Pattern by Pattern. Dots flicker first and then vanish, and the Patterns stay.
- **The cue to attack**: when the whole grid is revealed, it lights up once, with a quiet sound.
- **A Section** is a square of 7×7 cells. A finished one gets cracks over its gold cells (the gold frame in the picture is only a stand-in). On an Enemy with only one Section, they appear in a short animation as it dies. The outline of a Section is thin and white, and one's own shape in it has a violet edge. All of it is drawn by code, apart from the picture of the cracks. A finished Pattern gives a flash and a sound.
- **Patterns are always the same** for Enemies of the same kind and strength, so players learn them. Each one contains a shape of every Weapon.
- **Nothing goes back.** What is revealed or filled on a Stalker or an Elder Stalker stays so for the whole Raid, also when it is left alone.

More: [how the grid looks](https://github.com/tomschinelli/raidiance/issues/153), [how an Enemy takes damage and dies](https://github.com/tomschinelli/raidiance/issues/157), [why Stalkers never Regenerate](https://github.com/tomschinelli/raidiance/issues/161).

## The Lantern

![Unfocused, the Lantern is a wide and long cone with a Light Core that reveals slowly while its Raider can attack; Focused, it is a shorter beam that reveals much faster and holds Enemies nearly still, but its Raider is slow and cannot attack](assets/fight-system-lantern.svg)

Every Raider carries a Lantern, small on their belt. It is on when a Raid starts and never runs out.

- **On or off**: while it is on, it always exposes its own Raider, with a faint glow all round them. Off is the only way to hide. Switching is instant, and no Enemy Senses it.
- **Focus or attack, never both.** With both buttons held, Focus wins. If the Lantern is off, Focus does nothing.
- **The beam shakes**, so it is hard to hold on an Enemy, and hums steadily, which no Enemy Senses. An Enemy in it trembles, and less so once its whole grid is revealed. The beam reaches every Enemy in it: only walls and objects block it, not characters.
- **Several beams reveal faster together**, but do not slow an Enemy more than one does. All other normal Light counts only once, however much of it there is.
- **Other Light Sources** Weaken as slowly as an unfocused Lantern. They shine all round and stay where they are, so they cover a Raider's back. Each one sets how big its own Light Core is.

| The Raider | Their Lantern |
| --- | --- |
| has Full Hands | can be switched, but not Focused |
| Revives someone | stays as it was, unfocused |
| is Downed | stays as it was, unfocused, so the Party can find them by its Light |

More: [how the Lantern works](https://github.com/tomschinelli/raidiance/issues/154), [the shape and the feel of the beam](https://github.com/tomschinelli/raidiance/issues/163).

## An attack

### Where it hits

![A Raider who stands north-east of an Elder Stalker hits the north-east Section of its grid; an outline shows which one](assets/fight-system-section.svg)

**Where the Raider stands chooses the Section**, with every Weapon, near or far. The grid is upright, so it does not matter where the Enemy faces. An outline shows the Section that one would hit. A Stalker has only one Section, so there every side is right.

If the Enemy has its back to a wall, nobody reaches the Sections on that side. Raiders bait it away.

### What it does

![The Mode chooses the shape: on a grid with a Ward left the attack Bounces Off; a shape that fits only partly fills what it covers; a shape that fits completely is a Critical Strike and also fills the cells around it](assets/fight-system-attack.svg)

**The Mode chooses the shape.** The Modes of one Weapon together cover a whole Section, so any Weapon can finish any Pattern it reaches. The fitting Mode is just much faster.

| The attack | The grid | The Enemy |
| --- | --- | --- |
| **Bounces Off**: some of the Ward is left | nothing is filled, and the Ward flares violet | nothing stops it. The Weapon springs back, and the Raider has to wait a moment but can walk |
| **finds nothing to fill** | nothing, with a muffled sound | nothing |
| **fills cells** | the open cells under the shape | only seems to feel it: it does not move, and its Strike goes on |
| is a **Critical Strike**: the full shape lies on Patterns, and at least one cell is new | the open cells under the shape **and around it** | is Staggered: its Strike breaks off, and it reacts in the way of the Weapon |
| **fills the last cell** | is complete | dies, with the full reaction |

One's own shape shows in the outline only when the attack would be a Critical Strike; the picture draws it every time to explain it. No words appear on the screen: everything is told by light, movement and sound. Spamming works, but choosing the Mode pays off.

More: [how an attack fills the grid](https://github.com/tomschinelli/raidiance/issues/165), [how Modes fit Patterns](https://github.com/tomschinelli/raidiance/issues/156).

## The three Weapons

![The Sword is fast with four strokes and cuts through to the next Enemy, the Staff reaches far with four small shapes, and the Hammer is slow with two big shapes and throws the Enemy away](assets/fight-system-weapons.svg)

- **For all of them**: one click is one attack, and holding the button does nothing more. No Weapon needs ammunition or stamina, and none hurts or is blocked by another Raider.
- **Every attack makes noise**, hit or miss: the Sword the least, the Hammer the most.
- **Their Light** is Banelight, which is always violet. It exposes the Raider only while they attack, and whoever else it reaches. It Weakens nobody, and Stalkers do not shun it.
- **The Sword** stops at the first Enemy it touches. Only a Critical Strike cuts through, and can hit the next one. The next Swing comes from the other side if this one went through, and from the same side if it was stopped. Walls protect whoever is behind them, but do not stop the blade.
- **The Staff** fires a Shot that stops at the first Enemy or wall, also when it is a Critical Strike. Its feel is settled while building it.
- **The Hammer** winds up first. Its Raider walks slower meanwhile, but a Strike does not interrupt it. It hits only the nearest Enemy in front. An Enemy that it throws stops at a wall or at another Enemy, without extra damage, and flies at full speed also while it is Slowed. An Elder flies less far.

### Getting a Weapon

- **Everyone starts with a Sword** and has at most one Weapon. Staffs and Hammers lie in the Level, and each Level sets how many.
- **Taking another one swaps**: the old one stays where the new one lay. The new one starts with its first Mode.
- **One can let go of a Weapon** and have none. Such a Raider still has their Lantern, can carry, Switch and Revive, and Stalkers treat them like anyone else.
- **On the floor** a Weapon gently hovers, to show that one can take it. It makes no Light, so one finds it only in Light or by its prompt.
- **On the Raider** the Weapon is a picture of its own on top of the body. It is not drawn while they carry something, Revive someone or are Downed.
- **A Downed Raider keeps theirs.** With Full Hands it stays with the Raider, but works only once the hands are free. When a player leaves, it falls on the spot.

More: [the first Weapons](https://github.com/tomschinelli/raidiance/issues/159), [how the Sword fights](https://github.com/tomschinelli/raidiance/issues/166).

## What a Stalker does

![In Darkness a Stalker sees Raiders in front of it and Strikes sooner; in normal Light it moves slowly but Strikes at full speed; in a Light Core or the beam its growl breaks off and it Retreats](assets/fight-system-stalker.svg)

How a Stalker Wanders, Chases, Circles, Strikes and Searches stays as [today](enemy-behavior.md), apart from what follows.

**It notices Raiders in Darkness.** With Dark Sight it sees them in front of it. The further away they are, the longer it takes, and beyond a limit it does not see them at all. A quiet sniff warns everyone nearby when it starts to notice someone. Meanwhile it carries on with what it was doing.

**It is hard to shake off.** Only a wall or a lot of Darkness between them does it. It then hurries to where it lost the Raider. If they are still in its view there, it notices them again at once.

**Light slows its way, never its Strike.** So Raiders can catch it in Light, but are not safe there.

| | Normal Light | Light Core | Focused beam |
| --- | --- | --- | --- |
| **It moves** | about half as fast | about half as fast | hardly at all, also for a moment after it |
| **It wants to** | stay outside, but comes through to Strike | get out. It never walks in, but can lunge through | get out |
| **Its growl** | goes on | breaks off | breaks off |
| **Its lunge under way** | goes on | goes on | goes on |
| **It starts a Strike** | yes | no | no, also not for a moment after it |

**It Retreats** only from a Light Core, from the beam and after its own Strike, and then comes right back. No attack makes it Retreat, and neither does how much of its grid is filled. Without any Darkness to go to, it only leaves the Light Core or the beam.

**It Strikes sooner only at a Raider in Darkness.** Looking away no longer matters, because Raiders now see all round. Walls and Darkness still hide what they hide today.

**Whom it goes for:**

| What happens to it | It is after nobody | It is after someone |
| --- | --- | --- |
| **Critical Strike** | goes for that Raider | switches to that Raider |
| **any other attack**, also one that Bounces Off | goes to where it came from | stays with them |
| **Focused beam** | notices the one who Focuses at once, also from behind | stays with them |
| **other Light** | nothing | stays with them |

More: [how Stalkers notice Raiders in Darkness](https://github.com/tomschinelli/raidiance/issues/155), [how they react to Light](https://github.com/tomschinelli/raidiance/issues/158).

## Alone and as a Party

![A lone Raider takes turns: they Focus until the grid is revealed, let go and attack; in a Party one Raider Focuses while others attack the Sections on their own sides](assets/fight-system-party.svg)

**No rule forces teamplay, it pays off.** No Enemy needs two Raiders at once, but a bigger Party meets more than one Raider could handle.

- **Alone**, a Raider takes turns: Focus, let go, attack. The Stalker stays slow for a moment after the beam, which is the time to get to it.
- **Together**, one Focuses while others attack. Beams add up, different sides fill different Sections, and different Weapons need fewer attacks. Only others can Revive.
- **Two strengths of Stalker**: the normal one and the **Elder Stalker**. The Elder has a clearly bigger body and a deeper growl. It takes longer to reveal and has to be attacked from several sides. It is no faster, and its Strikes hurt no more.
- **Each Level sets by hand** how many of each come for which size of the Party. More than five Raiders meet what five meet, unless the Level sets something for them. The size at the start counts until the Raid ends, also when someone leaves or is Downed. The same Enemy is always equally strong.

More, with the numbers for the test Room: [teamplay for Parties of 1 to 5](https://github.com/tomschinelli/raidiance/issues/160).

## Practising in the test Room

Two **practice dummies** stand in the test Room: one has the grid of a Stalker, the other that of an Elder Stalker. They stand still and never Strike. A few seconds after their grid is complete, they start again with a full Ward. They are for practising Modes and for tuning the feel of a Weapon. See [What becomes of the Gun's leftovers](https://github.com/tomschinelli/raidiance/issues/181).

## Controls

A joypad works at any moment next to mouse and keyboard, without a setting. The mouse or the right stick aims, whichever moved last. The prompts show the button of the device used last. A Strike that hits one's Raider makes the joypad vibrate, strong and short, if it is the device used last. It also vibrates while one Focuses and on a Critical Strike. There is no aim assist, but the Staff may get some while it is built.

| | Keyboard and mouse | PS5 joypad |
| --- | --- | --- |
| Move | WASD | left stick |
| Aim | mouse | right stick |
| Attack | left click | R2 |
| Lantern on and off | Q | L1 |
| Focus, while held | Shift | L2 |
| Next Mode, also while Focusing | right click | R1 |
| Choose a Mode | 1 to 4 | |
| Take or swap a Weapon, and every other Usage | E | Cross |
| Let go of the Weapon | R | Triangle |

More: [how to play with a joypad](https://github.com/tomschinelli/raidiance/issues/176).

## Who decides

The computer of the player who attacks decides what the attack hits, by what its player sees, so an attack feels immediate. The Host keeps the one true grid and decides everything else. If two Raiders attack at the same moment, both count, and nobody gets the kill. [Who decides what](who-decides-what.md) shows this for the whole game.

## Room for later

The Boss and Light Puzzles are not part of this plan, but it [leaves room for them](https://github.com/tomschinelli/raidiance/issues/161):

- **What an Enemy does belongs to its own kind**, not to the shared grid: how it reacts to Light and to Critical Strikes, how its Ward breaks, and whether it Regenerates.
- **Not only Lanterns and Weapons can change a grid.** A Level can later reveal and fill cells too.
- **A grid can be shown elsewhere** than above the Enemy.
- **A Boss has up to 3×3 Sections.** Nobody can stand in the middle, so no Weapon reaches the middle one. That is the place for a Pattern that a Light Puzzle fills. A Boss is also Slowed less than others.
