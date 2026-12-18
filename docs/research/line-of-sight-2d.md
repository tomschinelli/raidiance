# Research: Line of Sight per Raider in Godot 2D

Answers [#4](https://github.com/tomschinelli/raidiance/issues/4): in Godot 4.8 2D, how can each player's screen show only what their own Raider's Line of Sight reveals (walls block it; only exposed characters inside it are drawn), while the host still runs the rules? It covers shadows from `LightOccluder2D` and `PointLight2D`, visibility polygons from raycasts, shaders and masks, hiding remote nodes per client, and the cost with up to 5 Raiders and many Light Sources.

Assumed context, already decided: the game is pure 2D (Node2D, PointLight2D, LightOccluder2D, CanvasModulate for Darkness). Co-op is online and host-authoritative, with up to 5 Raiders. Each Raider has their own Line of Sight and does not share it. Every Level has a faint Twilight that shows walls and floor but reveals no one.

Sources: the Godot 4.8 "stable" docs, and the Godot engine source on `master` at commit `a7f39f7` (December 2026). Source files are linked where a claim rests on reading code rather than docs. Anything marked **(verify)** is my reading of the source and has not been tested in a project.

## Short answer

1. **Separate the rules from the picture.** The host decides Exposure and Line of Sight with physics raycasts (`PhysicsDirectSpaceState2D.intersect_ray`) against the same wall shapes that the occluders use. The GPU's Light and Shadow pass produces pixels, not answers the game logic can read, so it cannot drive the rules. Each client renders only its *own* Raider's Line of Sight, locally, as a cosmetic layer.
2. **Exposure on screen comes free from the light-only mode.** Give characters (Raiders, Enemies, the Boss) a material with `light_only` (`CanvasItemMaterial.LIGHT_MODE_LIGHT_ONLY` or `render_mode light_only`). In that mode CanvasModulate is skipped and alpha is multiplied by the summed light alpha. A character in Darkness or Twilight is therefore invisible, while the walls and floor still show in Twilight. To make Shadow hide them too, set each Light's shadow colour alpha to 0 **(verify)**; see the light-only section below.
3. **Draw Line of Sight as a screen-space mask.** A hidden "sight light" on the local Raider, a shadow-casting PointLight2D that lights only a mask layer, renders a white Line of Sight mask through the existing LightOccluder2Ds into a SubViewport. Character shaders multiply alpha by that mask. A full-screen composite pass turns everything outside it into Twilight plus faint glow. That fits the glossary: a lit area out of Line of Sight stays hidden even though its glow may be noticed. The fallback is a CPU visibility polygon (Red Blob Games sweep, or raycasts to wall corners) drawn into the same mask.
4. **Don't use network visibility to hide characters per Line of Sight.** `MultiplayerSynchronizer` visibility filters can stop sending a node to a peer. With `MultiplayerSpawner` they also **despawn** the node on that peer, which causes pop-in when Line of Sight changes fast. For PvE co-op, send everything near each Raider and hide characters on the client. Keep filters for coarse, distance-based relevance.
5. **Cost does not grow with the number of Raiders on any one screen.** Each client draws one Line of Sight, its own. The real costs are the **Light Sources with shadows**: each one redraws its own shadow map every frame. The hard caps are **256 lights per viewport render** and **15 lights per canvas item**; lights past either cap are silently dropped.

## 1. Rules on the host: raycasts, not rendering

- `PhysicsDirectSpaceState2D.intersect_ray(PhysicsRayQueryParameters2D)` returns the first collider along a segment ([docs](https://docs.godotengine.org/en/stable/classes/class_physicsdirectspacestate2d.html)). Line of Sight from A to B means the ray from A to B hits no wall. Exposure of B means that for some Light Source L, B is inside L's reveal radius and the ray from L to B hits no wall.
- This means Light needs a **gameplay model**: a reveal radius and a Hurt Radius as numbers on the Light Source. The light texture's size must not be the gameplay model. The docs say that for a PointLight2D, "the texture's size determines the size of the light" ([2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)), so set the texture scale from the gameplay radius and not the other way round.
- Keep one source of truth for walls. A TileSet's occlusion polygon and its physics polygon should be the same shape. Otherwise the rules (physics) and the picture (occluders) disagree at corners. `TileMapLayer.occlusion_enabled` defaults to `true` ([docs](https://docs.godotengine.org/en/stable/classes/class_tilemaplayer.html)).
- The host already needs this for Enemies and the Boss: a Sighting needs "exposed and within the Enemy's Line of Sight", and the GPU cannot answer that cheaply. A cheap estimate for the cost: (characters) × (Raiders + Enemies watching + nearby Light Sources) rays per physics tick, which is a few hundred rays for a 5-Raider Party. This is an estimate, not a measurement.
- Soft light falloff on screen and a hard reveal radius in the rules will disagree slightly at the edge. Pick the gameplay radius where the light texture's alpha is still clearly visible.

## 2. Exposure on screen: the `light_only` material

From the canvas shader ([`canvas.glsl`](https://github.com/godotengine/godot/blob/a7f39f70ebe0a8a03018e136473c2d10f0d344a7/servers/rendering/renderer_rd/shaders/canvas.glsl)):

- In `MODE_LIGHT_ONLY`, the line `color *= canvas_data.canvas_modulation` is **skipped**. The shader collects `light_only_alpha += light_color.a` for each light and ends with `color.a *= light_only_alpha`. A light-only character outside every light's texture has alpha 0. Twilight, the CanvasModulate, never makes them visible. That is exactly "Twilight reveals no one".
- The [CanvasItemMaterial docs](https://docs.godotengine.org/en/stable/classes/class_canvasitemmaterial.html) describe it only as "Render the material as if there were only light." The `light_only` render mode is also available in custom `canvas_item` shaders ([`shader_types.cpp`](https://github.com/godotengine/godot/blob/a7f39f70ebe0a8a03018e136473c2d10f0d344a7/servers/rendering/shader_types.cpp)). Because of that, a character shader can use `light_only` and also sample the Line of Sight mask (section 3).
- **Shadow caveat (verify):** `light_shadow_compute` returns `mix(light_color, shadow_color, shadow)` with `shadow_color.a *= light_color.a`. With the default shadow colour (opaque black), the alpha in Shadow stays at the light's alpha, so a light-only character standing in Shadow would still be drawn. Set each Light's **shadow colour to transparent black** (alpha 0) so that alpha falls to 0 in Shadow. For Add-mode lights, opaque black and transparent black add the same nothing to ordinary sprites (`color.rgb += light.rgb * light.a`), so the Level should look the same. A prototype must confirm this.
- Light-only also means a character's colour is "base + light" and is not affected by CanvasModulate. Tune character art for that.

## 3. Line of Sight on screen: a mask per client

What the mask needs to do on the local client:
- (a) Hide characters outside the local Raider's Line of Sight, even when they are exposed.
- (b) Show lit areas out of Line of Sight only as a faint glow, and keep walls and floor in Twilight.

### Option A (recommended): a sight light in a mask SubViewport

This is the pattern of the community demo [jhlothamer/godot4_visibility_masking_demo](https://github.com/jhlothamer/godot4_visibility_masking_demo), built from documented engine features:

- **Shared world:** a `SubViewport` whose `world_2d` is the main viewport's World2D, so the Level is not duplicated. `Viewport.canvas_cull_mask` makes it draw only one visibility layer. A CanvasItem is drawn "if it and all its parents share a layer with the Viewport's canvas cull mask", and visibility layers are **not inherited** ([CanvasItem.visibility_layer](https://docs.godotengine.org/en/stable/classes/class_canvasitem.html), [Viewport.canvas_cull_mask](https://docs.godotengine.org/en/stable/classes/class_viewport.html)).
- **Mask surface:** a screen-sized white `ColorRect` or `TextureRect` on that layer, with a light-only material and its own `light_mask` bit, for example bit 20.
- **Sight light:** a `PointLight2D` that follows the local Raider (a `RemoteTransform2D` works), with `shadow_enabled` on and `range_item_cull_mask` set to bit 20 only. "Only objects with a matching CanvasItem.light_mask will be affected by the Light2D" ([Light2D](https://docs.godotengine.org/en/stable/classes/class_light2d.html)), so it lights nothing in the real game. Its `shadow_item_cull_mask` matches the wall occluders' `occluder_light_mask`. The mask therefore uses the same walls that cast Shadow. Every real Light Source must leave bit 20 out of its `range_item_cull_mask`.
- **Result:** the SubViewport's `ViewportTexture` is white inside Line of Sight and black outside, with soft edges from the shadow filter.
- **Use the mask:**
  - Character shaders (light-only, section 2) multiply `COLOR.a` by the mask sampled at `SCREEN_UV`. Pass the mask in as a global sampler uniform (`RenderingServer.global_shader_parameter_set`) or as a per-material uniform.
  - A full-screen `ColorRect` on a `CanvasLayer` above the world reads `hint_screen_texture`. Outside the mask it outputs the Twilight look plus a dimmed or blurred glow. This covers (b), and it is safe because characters are already masked out underneath.
- **Camera:** the mask viewport needs a camera that copies the main camera's transform each frame. The demo copies the limits as well.

**Known pitfalls** (community reports, not confirmed in the engine's own docs):
- The demo's README notes that Light2D nodes do not move to a shared World2D the way other visible nodes do. The workaround is to remove the light from the tree and add it back.
- A [forum thread](https://forum.godotengine.org/t/rendering-a-2d-light-to-a-subviewport/91774) reports that lights placed under a SubViewport do not interact with occluders outside it.
- Engine issue [#64939](https://github.com/godotengine/godot/issues/64939) covers wrong shadows when light and occluder masks differ, fixed by PR [#98835](https://github.com/godotengine/godot/pull/98835) (2024). "In 4.x, we render all lights in the same draw call."

Prototype this first; it is the riskiest part.

**Cost:** one extra shadow-casting light and one extra 2D viewport pass per client. The viewport can run at reduced resolution because the mask is smooth.

### Option B (fallback): a CPU visibility polygon

- Compute the Line of Sight polygon from the Raider's position against the wall segments. Red Blob Games' [2D Visibility](https://www.redblobgames.com/articles/visibility/) (Amit Patel, 2012, updated 2020) sweeps the wall endpoints sorted by angle and keeps "only the nearest wall" visible. The simpler variant casts rays at each wall endpoint (± a small angle) and fills the triangles between them. In Godot that can be `intersect_ray` against the wall colliders.
- Draw the result as a `Polygon2D` into the mask SubViewport (the same downstream use as Option A). The polygon could also be used as a clip mask, but `clip_children` only clips the node's *children* and "clipping nodes cannot be nested or placed within a CanvasGroup" ([CanvasItem.clip_children](https://docs.godotengine.org/en/stable/classes/class_canvasitem.html)), so it does not suit characters that live elsewhere in the tree.
- Pros: it avoids the Light2D-in-SubViewport quirks, and it is deterministic, so the host can run the same code. `Geometry2D.intersect_polygons` and `clip_polygons` handle polygon operations ([docs](https://docs.godotengine.org/en/stable/classes/class_geometry2d.html)).
- Cons: you maintain the wall-segment data and handle robustness at corners and seams, which the author calls "numerical robustness issues". Edges are hard unless you blur the mask.

### Rejected or weaker options

- **Toggling `visible` per character from client raycasts only:** cheap and simple, but a character half round a corner shows all or nothing. It also does nothing for (b). It is still useful as the CPU culling step before the shader mask.
- **Tricks inside `light()` to tell the sight light apart from other lights:** fragile. Shadow is applied after `light()` runs, and all lights share one draw.
- **A full SubViewport per Raider on one screen:** not needed. There is no split-screen; each client draws only its own Raider.

## 4. Hiding remote nodes per client (networking)

- `MultiplayerSynchronizer` "by default synchronizes configured properties to all peers". Visibility can be set with `set_visibility_for(peer, bool)`, `add_visibility_filter(Callable)` and `update_visibility()`, and is refreshed each process frame, each physics frame, or manually (`visibility_update_mode`). If the root node was spawned by a `MultiplayerSpawner`, it "will be also be spawned and despawned based on this synchronizer visibility options" ([source doc](https://github.com/godotengine/godot/blob/a7f39f70ebe0a8a03018e136473c2d10f0d344a7/modules/multiplayer/doc_classes/MultiplayerSynchronizer.xml)).
- Consequence: driving network visibility from exact Line of Sight despawns and respawns characters as Raiders turn corners, with network delay in between, and they pop in late. It also stops sync for nodes that the client's own Line of Sight mask could have shown a frame later.
- Recommendation: in PvE co-op, wallhack-style cheating is a low risk. Replicate every character within a generous radius of each Raider, or the whole Level if it is small, and let the client mask hide them. If anti-cheat matters later, use a host-side filter "within Line of Sight of this peer's Raider **or** within N metres", so that despawns happen only well outside view.
- The client needs the positions of all Light Sources and their on/off state, including other Raiders' Weapons and Shots. Without them it cannot draw Exposure or glow. Light is not secret.

## 5. Cost with 5 Raiders and many Light Sources

From the engine source ([`renderer_canvas_render_rd.h`](https://github.com/godotengine/godot/blob/a7f39f70ebe0a8a03018e136473c2d10f0d344a7/servers/rendering/renderer_rd/renderer_canvas_render_rd.h), [`renderer_canvas_render_rd.cpp`](https://github.com/godotengine/godot/blob/a7f39f70ebe0a8a03018e136473c2d10f0d344a7/servers/rendering/renderer_rd/renderer_canvas_render_rd.cpp), [`renderer_viewport.cpp`](https://github.com/godotengine/godot/blob/a7f39f70ebe0a8a03018e136473c2d10f0d344a7/servers/rendering/renderer_viewport.cpp)):

- **Culling:** each frame, a light whose rectangle does not intersect the viewport rectangle is skipped. Only on-screen Light Sources cost GPU time.
- **Shadow maps:** every on-screen light with `shadow_enabled` calls `light_update_shadow` every frame. That draws all intersecting occluders into a 1D shadow row (4 passes, one per direction) in the shared shadow atlas. The atlas is `rendering/2d/shadow_atlas/size` wide (default 2048, read at startup) and `MAX_LIGHTS_PER_RENDER * 2` rows tall. The cost scales with (shadowed lights on screen) × (occluders in each light's area).
- **Hard caps:**
  - `MAX_LIGHTS_PER_RENDER = 256`. Lights beyond that in a viewport get `render_index_cache = -1` and are ignored.
  - `MAX_LIGHTS_PER_ITEM = 16`. The loop stops at 15 lights affecting one canvas item ("max 15 lights" in `canvas.glsl`), and **further lights are silently not applied to that item**.

  Large canvas items are where this bites. A TileMapLayer draws each quadrant of `rendering_quadrant_size`² tiles (default 16 × 16 = 256 tiles) as one canvas item. A busy fight with many Shots over one quadrant could go past 15. A smaller quadrant size, or fewer light-emitting Shots, avoids it.
- **Pixel cost:** the docs say lighting is computed per screen pixel, and "larger lights … have a higher performance cost as they affect more pixels on screen". PCF13 "should only be used for a few lights at once" ([2D lights and shadows](https://docs.godotengine.org/en/stable/tutorials/2d/2d_lights_and_shadows.html)).
- **Raiders:** 5 Raiders add **no** per-client rendering for Line of Sight: one sight light and one mask pass per client. They add host CPU raycasts (section 1) and the Raiders' own Weapon lights.
- **Suggested budget:**
  - Shadows on for placed Light Sources and Weapons.
  - Short-lived Shots either without shadows, or as a single pooled shadowed light per Shot. The docs suggest additive sprites as "a cheaper alternative to lights for short-lived effects", but they do not cast shadows or light other sprites, so they cannot expose anyone.
  - Filter `None` or `PCF5`.
  - Measure in a stress scene: 5 Raiders firing, 30+ Light Sources on screen.

## Open questions for a prototype

1. Does a transparent-black shadow colour make light-only characters vanish in Shadow while leaving the Level's look unchanged?
2. Does Option A's sight light work with a shared World2D in 4.8, and is the remove-and-re-add workaround still needed?
3. At what light count do frame times drop on the target hardware?
4. How far apart are the rules and the picture at corners when occlusion and physics share polygons?
