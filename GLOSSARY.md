# Raidiance

A top-down co-op action game where a Party of Raiders fights through pitch-dark Levels using light, solves Light Puzzles, then defeats the Boss. The name blends *raid* and *radiance*.

## Players

**Raider**:
A player-controlled character taking part in a Raid.
_Avoid_: Hero, player (when meaning the character), avatar

**Party**:
The group of Raiders playing a Raid together. A single Raider playing alone is still a Party. There is no hard cap on its size, but the game is designed for up to five Raiders. Raiders can leave it at any time but join it only between Raids, and how hard a Raid is depends on its size when the Raid starts: each Level sets which Enemies are there for which size. That stays so until the Raid ends, also when Raiders leave.
_Avoid_: Group, team, squad

**Party List**:
What each player reads in a top corner during a Raid: the name of each other Raider of the Party, and who of them is Downed. It tells no Health and nothing of where they are, and there is none for a Raider who is alone.
_Avoid_: Roster, team list, scoreboard

**Downed**:
The state of a Raider whose health has run out; they cannot act until another Raider revives them. Until then nothing can hurt them, Enemies ignore them, and they do not block movement. They keep their Weapon. The Party is wiped out when every Raider is Downed, so a lone Raider who is Downed ends the Raid.
_Avoid_: Dead, knocked out, incapacitated

**Revive**:
What a Raider does to bring back a Downed Raider within their Use Range: they hold E, or Cross on a joypad, for about 3 seconds, and can neither move nor attack meanwhile. Letting go or being hurt cancels it and loses all progress. A ring that only these two see fills as it goes. The Downed Raider then stands up with about a third of their Health. There is no limit on it, and no one can revive themselves.
_Avoid_: Resurrect, heal, rescue

**Host**:
The player whose game the rest of the Party joins. They alone start a Raid and can end it early, which gives it no Raid Result, and when they leave it ends for everyone.
_Avoid_: Server, leader, owner

**Port Check**:
The Host's game trying to reach itself through its internet address, to learn whether the router lets friends in. An answer confirms it. No answer proves nothing, because many routers never allow this, so the port is then not confirmed and never called closed.
_Avoid_: Port test, port scan

## Using

**Usable**:
Anything a Raider can act on with E, or Cross on a joypad, when it is within their Use Range, such as a switchable Light Source. Only the one thing they would act on shows a prompt: the button, a small "E" or the symbol for Cross by the device used last, with the name of its Usage, visible in Darkness too.
_Avoid_: Interactable, interactive object, trigger

**Usage**:
What E or Cross does to a Usable, named on its prompt: Revive, Switch, Take a Weapon, Carry and Put down, and later Drag. With several Usables in range, E or Cross prefers the Usage that comes first in this list, then the nearest. A Usable can offer nothing, as an always-on Light Source does. A Raider whose hands are full can only let go of what they hold, and its prompt goes away after a few seconds.
_Avoid_: Action, interaction, verb

**Full Hands**:
The state of a Raider who holds something with both hands, such as a portable Light Source. They cannot attack, Focus their Lantern, let go of their Weapon, or use or pick up anything else, until they let go. A Weapon alone does not fill the hands. What they let go of stays on the spot, whatever made them do so, also when their player leaves the game.
_Avoid_: Encumbered, busy, occupied

**Use Range**:
How close a Raider must be to a Usable to act on it with E or Cross, about one and a half tiles. It is not how far a Light Source's Light reaches.
_Avoid_: Reach, interaction radius

## Structure

**Lobby**:
Where the Party gathers before a Raid and returns to after it, and the only place to join the Party. It is not part of any Level.
_Avoid_: Hub, waiting room, menu

**Level**:
A self-contained map of Rooms, dark apart from its Twilight, containing exactly one Boss.
_Avoid_: Stage, map, dungeon

**Room**:
A walled space within a Level, joined to other Rooms by openings and corridors. Its walls cast Shadow and block Line of Sight.
_Avoid_: Chamber, area, zone

**Raid**:
One attempt by a Party at a Level, from entry until it has a Raid Result or the Host ends it.
_Avoid_: Run, match, session

**Raid Result**:
How a Raid ended: "Boss defeated" or "Party wiped out". The first one stands, but a win and a wipe at the same moment are a win. Everyone reads it over the Level for about 5 seconds, then the Party returns to the Lobby. Meanwhile nobody can be hurt and nobody can join, and standing Raiders can still move. The Host can go back to the Lobby sooner.
_Avoid_: Outcome, score, game over

**Boss**:
The single enemy that guards a Level and must be defeated to complete it. Like Enemies it is light-averse. Each Boss behaves in its own way, such as how its Ward breaks, whether it can be Staggered and whether it Regenerates.
_Avoid_: Final enemy, guardian

**Enemy**:
Any hostile creature in a Level other than the Boss. Enemies are light-averse: they never make Light, normal Light Weakens them, and only Banelight damages them. How much they shun Light, and how much it makes them Slowed, differs from kind to kind.
_Avoid_: Mob, monster, minion, creep

**Stalker**:
A kind of Enemy that circles a Raider at the edge of the Light and lunges in to Strike when it finds an opening. It crosses Light only to Strike, to Search or when there is no other way, ignores the brief Light of Weapons, and enters a Light Core only to finish a lunge.
_Avoid_: Lurker, hunter

**Elder**:
A stronger Enemy of its kind, such as an Elder Stalker. Its body is clearly bigger and its growl deeper, so players can tell it apart by eye and, in Darkness, by ear. Its grid has two by two Sections with a Pattern in each, takes longer to reveal, and has to be attacked from several sides. A Hammer throws it less far. In everything else it is like the others of its kind: it is no faster, and its Strikes hurt no more.
_Avoid_: Elite, alpha, miniboss

**Practice Dummy**:
A dummy in the test Room with the grid of an Enemy, for trying out Light and Weapons without being attacked. It stands still and never Strikes. Light Weakens it, but does not hurt it.
_Avoid_: Target, training dummy

**Strike**:
A close-range attack on a Raider by an Enemy or the Boss, and the only way they deal damage. It may carry the attacker forward, as a lunge or a charge does. Enemies prefer to launch it from Darkness or Shadow, but can do so in Light, where it is just as fast. It comes sooner at a Raider in Darkness. A Stalker too far away to lunge first approaches without a sound, through Light if need be. Then it growls and winds up for a moment, and lunges in a direction that no longer changes, so a Raider who hears it can step aside. A Critical Strike by a Raider breaks it off at any time, a Light Core or a Focused Lantern only until the lunge begins. Stalkers take turns: only one at a time winds up or lunges at a given Raider, the others keep circling.
_Avoid_: Melee, hit, bite, claw

**Grid**:
The square of cells above an Enemy that shows how much of its Patterns is revealed and filled. Each cell is hidden, revealed or filled. It is made of Sections and stays upright when the Enemy turns. A player sees it only while their own Raider sees the Enemy, and it moves below the Enemy while that Raider stands right above.
_Avoid_: Matrix, board, health bar

**Pattern**:
A shape on the grid of an Enemy that Raiders must fill with Banelight. The Enemy dies as soon as all its Patterns are filled. Once the whole grid is revealed, an attack fills those cells of a Pattern that the shape of the Weapon covers, so it can take several attacks to fill one. Patterns can overlap. An Elder has more of them than others of its kind. Enemies of the same kind and strength always have the same ones, whatever the size of the Party, so that players learn them. Each Pattern contains a shape of every Weapon, so everyone can land a Critical Strike on it.
_Avoid_: Life form, weak spot, symbol

**Section**:
One of the equal square parts that the grid of an Enemy is made of. A small Enemy has one, and a Boss at most three by three. An attack reaches only the Section on the side of the Enemy where the Raider stands, and an outline shows which one that is. Nobody can stand in the middle, so no Weapon reaches the middle Section of a Boss. Once all Patterns in a Section are filled, it stays filled for good.
_Avoid_: Tile (that is a piece of the floor), block, quadrant

**Mode**:
One of the few shapes that a Weapon can attack with, up to four, which its Raider chooses with the number keys or changes with right click. Each Weapon has its own number of them: few big ones, as a hammer has, or several small ones. The Modes of one Weapon together cover a whole Section, so any Weapon can fill any Pattern it can reach, but the fitting one is much faster.
_Avoid_: Stance, setting, fire mode

**Critical Strike**:
An attack by a Raider whose full shape lies on Patterns, once the whole grid is revealed, and that fills at least one new cell. Only then does the shape show in the outline. It Staggers the Enemy, with a cue that players see and hear, and also fills the open cells around the shape. Any other attack still fills what it covers, but the Enemy only seems to feel it, and its Strike goes on. Despite its name it is no Strike, which only Enemies and the Boss have.
_Avoid_: Effective, perfect hit, match

**Bounce Off**:
What every attack by a Raider does while an Enemy still has any of its Ward: it fills nothing, the Weapon springs back, and the Raider has to wait a moment before the next attack. It tells the player that the Enemy needs more Light first. An attack that only finds nothing to fill does not Bounce Off.
_Avoid_: Block, parry, Stagger (that happens to an Enemy)

**Ward**:
The part of an Enemy's grid that is not revealed yet. While any of it is left, the Enemy cannot be damaged and attacks Bounce Off. Raiders Weaken the Enemy to reveal it, and it comes back only if the Enemy is of a kind that Regenerates.
_Avoid_: Barrier, shield, force field

**Regenerate**:
What only some kinds of Enemy do: their filled cells open again, or their Ward comes back. Each kind has its own rules for when and how. Sections whose Patterns are all filled stay filled. A Stalker never Regenerates, and neither does an Elder Stalker: what is revealed or filled on it stays so for the whole Raid.
_Avoid_: Heal, recover, reset

**Weaken**:
What normal Light does to an Enemy: it reveals the Enemy's Patterns slowly, one element of the grid after the other. A Lantern that a Raider Focuses does it much faster. It does not damage the Enemy.
_Avoid_: Scan, reveal (as a name for this), break the Ward

## Light

**Light**:
Illumination cast by a Light Source; it reveals anyone it reaches, Raiders included. Normal Light damages no one, but Weakens Enemies and the Boss and makes them Slowed. Only Banelight damages them, and no Light ever hurts a Raider. It belongs to no side and works the same whoever made it.
_Avoid_: Glow, brightness, friendly light, enemy light

**Banelight**:
The Light that Weapons attack with and that a Light Puzzle can make too. It is the only thing that damages an Enemy: it fills the Enemy's Patterns once its Ward is gone. It is mystical and always violet, whatever makes it. All other Light is normal Light, which is never violet. Banelight exposes whoever it reaches, also the Raider who attacks, but it Weakens no one.
_Avoid_: Magic, damage light

**Darkness**:
The default state of every part of a Level that no Light reaches; Raiders see no one in Darkness, even where Twilight lets the walls and floor be made out. Enemies have Dark Sight.
_Avoid_: Shadow (that is Light blocked by an object), blackness

**Twilight**:
A faint dimness across a whole Level, set per Level, that lets Raiders make out walls and floor. It is not Light: it reveals no one and Weakens no one.
_Avoid_: Ambient light, glow, brightness

**Shadow**:
The area behind a wall or object where it blocks Light that would otherwise reach; anyone in Shadow is neither exposed by that Light nor, if light-averse, Weakened or Slowed by it.
_Avoid_: Cover, shade, Darkness

**Line of Sight**:
What one Raider, Enemy or Boss can see from where they stand; walls and objects block it, so a lit area out of Line of Sight stays hidden even though its glow may be noticed. A Raider sees all round, but an Enemy only what is in front of it. Each has their own Line of Sight, and Raiders do not share theirs with the Party.
_Avoid_: Vision, view, fog of war; field of view (that is only how wide Line of Sight reaches)

**Light Source**:
Anything that emits Light: a Weapon, a Lantern or something placed in the Level, whatever it looks like. Each kind behaves in its own way: a placed one is fixed or portable, and switchable or always on. A Raider carrying a portable one has their hands full and cannot attack. Enemies are never Light Sources.
_Avoid_: Lamp, emitter

**Lantern**:
The Light Source that every Raider carries on them, besides a Weapon. It shines in a cone in front of them, and they can switch it off to hide, or Focus it. While it is on, it always exposes its own Raider. It leaves the hands free.
_Avoid_: Torch, flashlight, lamp

**Focus**:
Narrowing one's Lantern to a shorter, stronger beam, for as long as one holds it. Enemies in the beam are Weakened much faster and Slowed a lot, but not Staggered. A Stalker feels in danger there: it starts no Strike and only tries to get out, and if it was after no Raider, it notices the one who Focuses at once. The beam shakes and is hard to control. The Raider walks slower meanwhile and cannot attack.
_Avoid_: Aim, zoom, concentrate

**Slowed**:
The state of an Enemy that Light makes move slower: about half as fast in normal Light, so that Raiders can catch it there, and hardly at all in the beam of a Focused Lantern and for about a second after it, when it starts no Strike either. A growl or a lunge is never Slowed. An Enemy in the beam trembles. Several beams do not make it slower than one. A Boss is Slowed much less.
_Avoid_: Slow motion, freeze, hold, stun

**Weapon**:
Something a Raider attacks with by making Banelight, such as a sword for Swings, a staff that fires Shots or a hammer for Blows; only Raiders have them. Each kind behaves in its own way, including what limits its use and how loud it is, and so how far away it can be Sensed. Every Raider starts a Raid with a sword and has at most one Weapon: taking another one leaves the old one in its place. They can also let go of it and have none. A Weapon on the floor makes no Light, and any Raider can take it.
_Avoid_: Light gun, blaster

**Swing**:
One attack with a sword, one for each click. The blade is made of Banelight and exists only while its Raider attacks, so a sword at rest exposes no one. It leaves a crescent of light in the air, which soon fades. The blade stops at the first Enemy it touches. Only a Critical Strike cuts through, and can then hit the next Enemy too. The next Swing comes from the other side if this one went through, and from the same side if it was stopped. A wall protects whoever is behind it, and other Raiders neither block a Swing nor are hurt by it.
_Avoid_: Slash, hit, Strike (that is what Enemies and the Boss do)

**Shot**:
A burst of Banelight fired from a staff, one for each click. It stops at the first Enemy or wall it touches, also when it is a Critical Strike, and goes out after about 12 tiles. It lights up its surroundings as it flies, and the shooter as it is fired. It flies past other Raiders and does not hurt them.
_Avoid_: Bullet, projectile, beam

**Blow**:
One attack with a hammer, one for each click. It is slow and loud, and winds up for a moment before it lands. It hits only one Enemy, and a Critical Strike throws that Enemy away. Other Raiders neither block it nor are hurt by it.
_Avoid_: Smash, slam, hit, Swing (that is what a sword does)

**Exposure**:
Anyone standing in Light, whatever its source; whoever is exposed can be seen from any distance by anyone who has them in their Line of Sight. Raiders see only the exposed, while Enemies also have Dark Sight. Being exposed does not by itself mean taking damage.
_Avoid_: Visibility, aggro, detection

**Health**:
How much more hurt a Raider can take. Enemies and the Boss have none: they die when their Patterns are filled. It runs out after three Strikes; the Raider is then Downed, and it comes back only when another Raider Revives them. Before that it comes back by itself once they have gone about 8 seconds unhurt, about a tenth of full Health per second. Each player sees only their own, as a small bar and a red edge of the screen.
_Avoid_: Hit points, life

**Stagger**:
What a Critical Strike by a Raider does to an Enemy: it breaks off a Strike and shows the force of the Weapon, so a Hammer throws the Enemy away while a Sword only makes it jerk back. That Raider becomes the one it goes for, even if it has to Search where they attacked from first. It is too short to hold an Enemy in place. Any other attack draws an Enemy to where it came from only if it is after no Raider yet. Light that is not an attack does not Stagger.
_Avoid_: Stun, flinch

**Retreat**:
What a Stalker does when it is caught in a Light Core or in the beam of a Focused Lantern, and after each Strike: it gets out of the Light by the shortest way, then goes on with what it was after. An attack does not make it Retreat, and neither does how much of its grid is revealed or filled. A Stalker without any Darkness or Shadow to go to only leaves the Light Core or the beam. It does not Circle then, but goes straight for the Raider.
_Avoid_: Flee, run away

**Light Core**:
The bright area right around a lasting Light Source, smaller than the area that its Light reveals. A Stalker never walks into it, but can lunge through it. Caught in it, it breaks off its growl and Retreats, so turning one's Lantern on a Stalker close by stops its Strike. It damages no one. The beam of a Focused Lantern and the brief Light of a Weapon have none.
_Avoid_: Core (on its own), Hurt Radius, bright core, damage zone

**Notice**:
What an Enemy does when it becomes aware of a Raider by seeing them, by Sensing them close by, or by being in the beam of their Focused Lantern. Other Light on it tells it nothing. It happens at once, except by Dark Sight, which takes longer the further away the Raider is. From then on it goes after them, until it neither sees nor Senses them.
_Avoid_: Aggro, spot, detect

**Dark Sight**:
How an Enemy sees Raiders in Darkness, or in Shadow that no other Light reaches: only within its Line of Sight and up to about 10 tiles away. Twilight does not help it. A Stalker that starts to notice a Raider this way gives a quiet sniff, which everyone nearby can hear. If it loses sight of them before it has noticed them, it forgets them within a couple of seconds. Raiders have none.
_Avoid_: Night vision, dark vision

**Wander**:
What an Enemy that knows of no Raider does: it goes slowly from place to place around the spot where the Level put it, its starting spot, and keeps out of Light.
_Avoid_: Patrol, idle, roam

**Chase**:
What a Stalker does while the Raider it noticed is further away than where it can Circle them: it goes after them, slightly faster than a Raider walks and without a sound.
_Avoid_: Pursue, close in, hunt

**Circle**:
What a Stalker does once it is close to the Raider it noticed: it goes round them from the dark, just outside the Light, or a few Raider widths away if the Raider is in Darkness. It turns back where Light or a wall is in its way, and can be heard doing it.
_Avoid_: Orbit, stalk, strafe

**Sighting**:
A short-lived memory of the spot where someone was last seen or Sensed; it shows only that spot, not where they went next. An Enemy keeps it until it has Searched there, sees or Senses someone again, or Senses a new noise.
_Avoid_: Last known position, ping, marker

**Search**:
An Enemy heading to a Sighting after losing track of a Raider or Sensing a noise, then hunting the area in Darkness for a while to find someone. It hurries there after a Raider it had noticed, and notices them again at once if they are still in its view there. To a noise it goes slowly. Only the Enemy that made the Sighting searches unless others are alerted.
_Avoid_: Investigate, patrol

**Sense**:
An Enemy's or Boss's awareness of a Raider who is close by or making noise, without seeing them; it works all around, also behind them, and in Light and Darkness alike.
_Avoid_: Hearing, smell, detection, aggro

**Light Puzzle**:
A puzzle in a Level that the Party solves by manipulating Light and Shadow.
_Avoid_: Riddle, light riddle

**Seal**:
A marker in a Light Puzzle that wants either Light (a Light Seal) or Shadow (a Dark Seal). It is one kind of puzzle piece: a Light Puzzle may use Seals or something else, and sets its own rules for what solves it.
_Avoid_: Stone, switch, sensor, receptor
