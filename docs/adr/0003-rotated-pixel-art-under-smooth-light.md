# Rotated pixel art under smooth Light

Raiders aim freely with the mouse and Enemies see only what is in front of them, so the direction a character faces must be exact and easy to read. We draw each character once, facing right, and let Godot rotate the sprite to any angle. The game renders at full screen resolution, so rotated pixels sit at a slant, and Light, Shadow and Line of Sight have smooth edges on top of crisp sprites. A Raider has separate legs and upper body, because they often walk one way while aiming another.

When we decided this, a Raider's Line of Sight also reached only in front of them. Since commit [9503424](https://github.com/tomschinelli/raidiance/commit/95034248465a1639b2f0379f23766980a6238d13) they see all round. The decision stands, because aiming and Enemies still need exact directions.

## Considered Options

- **8 drawn directions.** Pixels always stay straight. Worse for us: up to 8 times the drawing for one artist, and the sprite snaps to 45° steps, so it often would not point where a Raider aims or show where an Enemy looks.
- **8 drawn body directions with a rotating gun.** Aims exactly with less drawing than fully separate poses. Worse for us: it suits an angled view, but seen from above the gun and shoulders come apart.
- **Rendering small and enlarging the picture.** Every pixel stays on one grid. Worse for us: rotating sprites shimmer, slow movement jerks from pixel to pixel, and smooth Light would turn blocky too.
- **Pixelated Light.** Matches the art more closely. Worse for us: it needs extra shaders for Light and for the Line of Sight mask, while the smooth look has already been tried in a prototype and works. It can still be added later without redrawing art.

## Consequences

- Characters are drawn strictly from above and shaded without a light direction, because a side that is painted bright would turn with the sprite.
- Each art pixel covers a whole number of screen pixels, with a fixed zoom, so unrotated art stays crisp.
- Switching to drawn directions later means redrawing every character.
