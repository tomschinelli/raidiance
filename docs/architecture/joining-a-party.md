# How players join a Party, and how a Raid starts and ends

The Host decides who can join, when a Raid starts and when the old Raid goes. This page shows in which order that happens, and why the Host sometimes waits. [Who decides what](who-decides-what.md) shows this for the whole game.

The examples follow Anna and Ben. Anna hosts, and Ben joins.

## Ben joins

```mermaid
sequenceDiagram
    participant Ben as Ben's computer
    participant Anna as Anna's computer (Host)
    Ben->>Anna: My version, and if I skipped the Lobby
    alt Ben cannot join
        Anna->>Ben: No, and the reason
        Note over Ben: Main menu with the reason
    else Ben can join
        Anna->>Ben: Yes
        Note over Ben,Anna: Godot connects the two. This takes a moment.
        Ben->>Anna: My name
        Anna->>Ben: The names of all players
    end
```

- **The Host answers before Godot lets Ben into the game.** Thus, a refused player never gets the Raiders, and reads the reason before the connection closes.
- **The Host decides two times.** Anna can start the Raid after the yes, while Godot still connects. The Host then refuses Ben after all.
- **The Raid waits until Ben is gone.** If it started before that, Godot would send the Raiders to a player who has no Raid to put them in.
- **A player with a launch option shows the Raid before the Host answers.** If the Party is in the Lobby, the Host tells that player to show the Lobby too.

## The Raid ends

```mermaid
sequenceDiagram
    participant Ben as Ben's computer
    participant Anna as Anna's computer (Host)
    Anna->>Ben: The Raid is over, and why
    Note over Ben,Anna: Both show the Lobby. The old Raid stays, out of sight.
    Ben->>Anna: I send nothing more about the old Raid
    Note over Anna: Removes the old Raid
    Anna->>Ben: The old Raid can go
    Note over Ben: Removes the old Raid
    Note over Ben,Anna: Now others can join, and the next Raid can start
```

- **The old Raid stays for a moment**, because messages about it can still be on their way. Godot logs an error for a message about something that is gone.
- **The Host waits for each player** who was in the Raid. It does not wait for a player who left.
- **The Host removes the old Raid first.** Godot then tells the others to remove the Raiders, and they must still have them.
- **Anna can start the next Raid at once.** It then starts as soon as the old Raid is gone.

## The connection ends

Godot does not say why a connection ends. Ben's computer works it out: if the Host was silent before, the connection was lost. If not, the Host left.

Only the Host knows all connections. The other players send messages to the Host only.
