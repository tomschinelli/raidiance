# Human work

The makers build a part of the game by hand, to learn the code and to give the game its own look and sound. **The agent makes it work, a maker makes it feel good.**

## Generated and handmade files

- **`gen_` marks every sound and picture that an agent made**, such as `gen_growl.wav`. A file without it is a maker's work: change it only when a maker asks for that change.
- **Agents build pictures directly as PNG.** Aseprite files are a maker's work.
- **Both live side by side** in the same folder. A maker's `growl.wav` goes next to `gen_growl.wav`, and a maker deletes the `gen_` file once nobody needs it.
- **Prototypes** use `gen_` too, but need no tickets.
- **Existing pictures** in `art/` are generated but have no prefix yet. They get it when the makers start the epic for pixel art.

## A ticket for each generated sound

Whoever adds a `gen_` sound to the game also creates the ticket to replace it, before opening the PR. It is a sub-issue of the epic **Sounds made by hand** (find it with `gh issue list --search "Sounds made by hand in:title"`), with the type `Art` and the label `ready-for-human`. Its body:

- **File**: the `gen_` name and the name of the handmade one.
- **When it plays**, who hears it, and whether it loops.
- **What it tells the player.**
- **How it should feel**, such as "heavy, close, a warning in the dark".

How to put the sound into the game stays out of it: finding that out is part of the learning. `/coach` helps.

## Splitting a feature

When slicing a spec, look for the parts that a maker can do by hand: animations, effects, playing a sound, drawing.

- **The agent's ticket** has the rules, the network and the simplest version that plays, such as a still `gen_` picture that Godot turns. It also leaves one clear place to hook into, such as an empty `ShowCriticalStrike()` that is called at the right moment on every computer.
- **The human ticket** has what one sees and hears there. The game is complete and playable without it, and it blocks nothing.
- **Where it lives**: directly under the epic, after the spec it belongs to and blocked by the agent's ticket. Keep it outside the group, because `/implement-spec` builds and closes everything in a group. Its label is `ready-for-human`.

A human ticket has these parts:

- **Goal**: what one sees or hears at the end.
- **Already there**: the scene, the class and the method to start from.
- **Steps**: about five, in order. Each names what to do and gives a hint on how, such as the kind of node to use or a word to look up. Finished code stays out.
- **Done when**: how to see it in the test Room, also as a player who joined.
- **Read more**: the page in Godot's documentation.
