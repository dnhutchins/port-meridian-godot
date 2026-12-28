# Stage 0, the proof: design

Written 2026-12-27 against the browser game's v25.12 (`c8fe14a`) and Godot 4.8. Status: **agreed 2026-12-27, for Linux first; built, and driven on the owner's machine 2026-12-27: close, but not inside its limits** (section 8). The owner chose to go on to stage 1. The stage's place in the whole is in `GODOT-PLAN.md`, section 6. Files named here without a link are the browser game's.

## 1. What it is for

One question: **is Port Meridian in Godot fast and good enough to go on with?** The answer comes from the owner driving across the starting metro on the RTX 3080 Ti, with the numbers written to a file.

## 2. What is known already

![Port Meridian from the air, drawn by Godot](pictures/probe-air.jpg)

This is the real city, drawn by Godot 4.8 from what the browser game's own code made. Not a line of that code was changed (`probes/city/`).

`game.js` talks to its renderer through one object, made by `createGLBackend`. The probe gives it another object that keeps the meshes, and a page that does nothing. **So nothing has to be taken out of `game.js`: Godot takes the renderer's place.** The recorders, the choice of what to build and when, the traffic, the cameras and Free Roam all run as they are.

| Measured (4-core cloud machine, Node, no GPU) | |
| --- | --- |
| The city round the start | 501 meshes, 303,000 triangles, 34 MB; about 10 s to start and 12 to 15 s more to record |
| Preparing it for Godot, and Godot loading it from a file | 0.2 s and 0.1 to 0.2 s |
| A frame of the whole client, once settled | **about 50 ms: far too slow** |
| of which: vehicles drawn by hand | 13 ms. The model files don't load in the probe, so all of them take the old way |
| building the world further out | 6 ms |
| clearing memory | 11 ms |
| **The simulation alone** | **2.7 ms; 19 in 20 under 7.4 ms** |

So the way through: keep the simulation and the recorders in JavaScript, take per-frame drawing away from it, and never let a frame of Godot's wait for it.

## 3. How it is built

```
Godot's main thread                          the game's thread (V8 in C#)
  each frame:                                  60 times a second:
  read the newest state           <── state ──   simulation, cameras
  place vehicles and the camera                  recorders, a few ms a step
  between the last two states     <── meshes ─   finished chunks
  draw                            ── input ──>   keys, mouse, gamepad
```

1. **The copy.** `packages/`, `cartridges/`, `apps/client/src/`, the models and all the tests are copied to `game/` from commit `c8fe14a`, unedited. A check in CI compares them with that commit. (The plan spoke of the rules only; the client comes too, since it turns out to run.)
2. **The host** (C#, `Microsoft.ClearScript.V8`): one V8 engine on a thread of its own. A bundling step swaps `gl-renderer.js` for the stand-in, as the probe does. The page stand-in gains what V8 lacks outside a browser: timers, `performance.now`, `console`, model loading from files.
3. **Meshes.** `meshCreate` hands over packed bytes; C# turns them into Godot meshes away from the main thread, and at most a set amount is added each frame. `meshFree` takes them away. All the vertex data is kept: position, normal, texture coordinates, colour, layer, material, lamp level, the building's centre and its tag.
4. **One world shader** for these meshes, with the 44 materials as a texture array. It does what `MESH_VS` does: near or far detail, day or lit version, the distances where things fade. Colour, bump and gloss are used; the finer wall and window detail is stage 1's.
5. **Trees** from `treeCreate`'s tables, as a MultiMesh.
6. **Vehicles.** The state is one flat array a step: number, type, place, angles, wheels, steering, colour. Godot draws the near and the far models. The old drawing of vehicles must cost nothing: the stand-in says that models are loaded, and takes each `model` call as the vehicle's place. If that proves awkward, the state is read from the simulation directly.
7. **The camera** is the client's own, smoothed between two states like the vehicles. That puts it one step (17 ms) behind the mouse. If the owner feels it, looking round moves to Godot; that is noted, not hidden.
8. **Light.** Sun with shadows, sky and fog by the clock; at night lit windows, and the nearest lamps and headlights as real lights.
9. **The moving origin.** The scene sits relative to an origin that jumps to the player every 1 km. The check is to start 20,000 km out and look for shaking.
10. **The readout.** F3 shows frame, state and mesh times. **F9 drives a fixed route by itself**: car park, downtown, expressway, suburbs, by day and by night, about three minutes. It writes every frame's time to a file.

**Left out, on purpose:** people, signs, trains, aircraft, insides, far towns, rain, sound, HUD, map, menus, saves and the story. They still run in JavaScript, unseen. Nothing here has to be pretty.

## 4. The order of work

Each step ends with something checked, and all but the last can be checked without a graphics card.

| Step | Done when |
| --- | --- |
| 1. The copy and the host | the city's fingerprint in Godot is `15318171`, and the copied rule tests pass |
| 2. Meshes, shader, trees | the probe's pictures, now live; driving away and back frees and rebuilds chunks without the count growing |
| 3. Vehicles, camera, input | the coupe can be driven with keys and gamepad, among traffic |
| 4. Light, night, origin | pictures by day and night; nothing shakes 20,000 km out |
| 5. Readout, F9, a Linux build | the owner runs it |

After step 3 it is worth a first look by the owner, even if it is slow.

## 5. Going on, or not

On the RTX 3080 Ti at 2560 by 1440, over the F9 route:

- **Frames:** 99 in 100 within 16.7 ms, none over 33 ms.
- **The game's thread:** 99 steps in 100 within 16.7 ms, none over 50 ms. It is a gate of its own: a slow step doesn't stop the picture, but the cars stand still.
- **Memory:** settles, and stays under 4 GB in all.
- **Feel:** the owner says that the coupe drives as it does in the browser.

If the frames fail, the reason is found before anything else is built. If only the game's thread fails, the first remedies are generating the world in a second V8 engine, as the far worker does now, or bringing the C# generator forward from stage 7.

## 6. What could go wrong

- **Pauses for clearing memory.** One client frame in the probe took about 400 ms. The cause wasn't looked for. This is the likeliest failure.
- **Building chunks at speed.** The probe stood still. An aircraft or the Interceptor asks far more than a car; stage 0 only judges the car.
- **The page stand-in.** Free Roam runs without a page. The story and the consoles haven't been tried.
- **Handing 34 MB across.** It went through a file in the probe, not from V8 to C# directly.

## 7. For the owner

1. **Which system first?** Decided 2026-12-27: Linux. Windows would take one more package (ClearScript's Windows library) and an export preset; a Mac isn't planned.
2. **May new features in the browser game stop from now?** Recommended: yes. The copy is of v25.12, and each change there has to be brought over.
3. **Is the RTX 3080 Ti the machine to judge by, and what is the least it must run on?** Stage 0 needs only the first. The second is needed before stage 1.
4. **Start?** Decided 2026-12-27: yes.

## 8. As built

| Where | What |
| --- | --- |
| `game/` | the browser game's v25.18 (`25f47b0`; first v25.12, then v25.16), untouched; `host/check-copy.mjs` compares every file with `host/copy.txt` |
| `host/build.mjs`, `patches.mjs` | bundles it; the named patches are the only differences, made on the way through. `check-world.mjs` proves they leave the world as it was |
| `host/src/` | `page.js` the page stand-in, `renderer.js` the renderer's, `frame.js` the frame without a canvas and the F9 drive, `loop.js` a step |
| `godot/src/` | `GameThread.cs` V8 and its thread, `FarWorker.cs` the second V8 that makes the far towns, `V8Tasks.cs` V8's clearing of memory between the steps, `MeshData.cs` bytes to meshes, `World.cs` what is drawn, `Main.cs` camera, light, input, readout |
| `godot/shaders/` | the world and the far towns, far lamps, what is new each step, the vehicles, the sky |

**Different from the plan above**

- **Nothing is culled by the game any more.** It gives everything all round and Godot leaves out what isn't seen, so nothing pops in as you turn.
- **What the browser draws by hand each frame though it stands still** (bridges, tunnels, rail, water, signs, fences) is made into a mesh now and then, one kind at a time (`__layers`). So signs are in after all.
- **Vehicles** are one MultiMesh for each kind of part, not a node each.
- **Trees** are simple solid ones of Godot's own at every distance.
- **The meshes' order matters:** they are made and freed strictly in the order the game asks, and a step's list of what shows counts only when all before it is in. Otherwise a chunk that changes its detail would blink.
- **Far towns are in after all** (with v25.16, whose clearer air would have shown them missing): blocks, streets, lamps, lit crowns and warning lights, from the game's own far records. Its far worker runs in a second V8 on a thread of its own and sends a town as text in small pieces.
- **Fire, explosions, smoke, skid marks, the lamps of far cars, airport lights and a car's underside** are the triangles the browser draws by hand, handed over each step. Walls of the screen door are kept, so near and far give way to each other as in the browser.
- **At VIEW DISTANCE: FAR** Godot lights the street with the nearest 128 lamps; the browser has up to 240, and painted pools of light beyond them. Smokestacks' far plumes and the glow over towns aren't drawn.
- **The mouse** goes through the game, as planned (item 7).

**Measured** on a 4-core 2.1 GHz cloud machine without a graphics card. None of this says how fast the picture is.

| The whole F9 drive: 10 km in 3 minutes, the packaged Linux build, no picture drawn | First build | Long steps cut up | Pauses fixed (v25.12) | **v25.16, normal** | **v25.16, far** | Limit |
| --- | --- | --- | --- | --- | --- | --- |
| A game step, middle | 12.9 ms | 12.3 ms | 12.0 ms | 11.6 ms | 15.6 ms | |
| 99 game steps in 100 | 53.6 ms | 32.5 ms | 35.7 ms | **35.7 ms: fails** | **43.8 ms: fails** | 16.7 |
| The longest game step | 474 ms | 524 ms | 142 ms | **155 ms: fails** | **142 ms: fails** | 50 |
| Game steps over 50 ms | 101 | 20 | 34 | **36: fails** | **60: fails** | 0 |
| Game steps over 200 ms | not noted | 8 | 0 | 0 | 0 | 0 |
| Godot's own work a frame, 99 in 100 (nothing drawn, held to 145 frames a second) | 8.9 ms | 8.2 ms | 8.4 ms | 9.5 ms | 9.5 ms | |
| The longest frame (nothing drawn) | 31.7 ms | 36.1 ms | 42.5 ms | **110 ms: fails** | **36.4 ms: fails** | 33 |
| Memory | 2.2 GB | 3.5 GB | 2.7 GB | 2.4 GB | 2.6 GB | 4 GB |

One run each, but v25.16 at the normal view distance twice: the longest frame was 110 ms once and 39 ms the other time, the longest step 155 and 154 ms. The longest step and frame differ from run to run.

- **The game steps are still the open risk,** but nothing stops the game for long any more. A desktop processor is faster than this one; how much is not known.
- **Clearing memory took 0.4 to 0.5 s at a time and now takes about 0.04 to 0.06 s,** 13 times in the 3 minutes. V8 goes through the 500 MB the game keeps in 1 ms tasks, each asking for the next, and ClearScript ran them until there were none. `V8Tasks.cs` puts itself where ClearScript's library takes a task from V8, keeps them all, and runs 1.5 to 5 ms of them after each step; V8 is also given 4 s for it, not half a second. V8's helper threads then do most of it, and what is left is its last stage, which can't be cut up.
- **It leans on the insides of ClearScript's library** (its own names for its functions, all of them in the library's public list). It checks the layout first, and leaves everything alone if it is different: the pauses are back then, and nothing else changes. GitHub's check fails if that happens. Looked at with 7.5.1.1 (V8 14.7), Linux x86-64 only.
- **A town going into the world took about 270 ms and now takes about 110 at most.** Which of its roads meet a neighbour's is worked out ahead in pieces, and its things are handed to the drawing over the next steps (`host/patches.mjs`).
- **Before that:** more of the world is made in pieces, a town's signs, its far picture and its litter wait for a quiet moment, and at most one town or three squares are unloaded a step.
- V8 is not taken apart at exit (it crashed there), and ends with the process.
- What is still long: a town going in, the last stage of clearing memory on top of a step that was long already, and the first moments of a new place.
- **The far view costs about 4 ms a game step on this slow machine** (more traffic, more far towns); normal costs what it did. V8 clears memory 16 times in the normal drive and 25 in the far one.
- The same city: the world's fingerprint in Godot is the browser game's own (`15318171`).
- 20,000 km from the start a town is made and drawn, and the car drives there. Two still pictures were looked at; nobody has looked for shaking while it moves.
- Meshes are given back: at most about 1,350 at once in a short fast drive at the normal view distance and 2,450 at the far one (the far towns' tiles count too), and none asked for that isn't there.

**On the owner's machine** (RTX 3080 Ti, Ryzen 9 5950X, 3840 by 1528, view distance far, held to 60 frames a second), 2026-12-27:

| | Result | Limit |
| --- | --- | --- |
| Frames, 99 in 100 | **18.1 ms: fails** (middle 16.7) | 16.7 |
| The longest frame | **114 ms: fails** | 33 |
| Game steps, 99 in 100 | **26.5 ms: fails** (middle 8.9) | 16.7 |
| The longest game step | **122 ms: fails** | 50 |
| Game steps over 50 ms | **6: fails** | 0 |
| Memory | 3.3 GB | 4 GB |

**Still open, put off by the owner's choice of stage 1:**

- **Mostly cured 2026-12-28** (see "The long steps, again" below). As it was: the five longest steps are all "making the world" (43 to 98 ms of it): probably a town going into the world in one go. First remedy: cut that up. Second: make the world in a second V8.
- One frame of 114 ms, cause unknown. (2026-12-28: C#'s own clearing of memory caused most long frames here and is cured, `STAGE-1-DESIGN.md`, step 5; whether it was that one is not proven.) One of three drives on the cloud machine had one of 110 ms, together with a long step.

**The long steps, again** (2026-12-28, on the owner's word). Timed piece by piece over the F9 drive, the long world-making steps on the owner's machine were these, at the same places along the way:

- **A finished town put into the world in one go** (up to 139 ms here): squares, junctions, buildings, lots, ground, listeners. It goes in a slice at a time now, at most 4 ms each; only the lists everybody reads and the listeners come in one last slice (16 to 37 ms here).
- **A town left behind taken out in one go** (55 to 80 ms): likewise.
- **Stages of making a town with no place to pause:** garages, ways in, the lanes' index, railway piers, bridges, the expressway's search.

While a town goes in or out nothing else is made, and one that is going in is never dropped, so the world is the same. `check-world.mjs` compares it with the browser game's, paused wherever it can pause; it also drives out and back now, dropping towns on the way, and compares every road, junction, building and prop left, and what 12,000 lookups answer.

| The world's part of a step, over the F9 drive, far, in Node on the cloud machine | Before | Now |
| --- | --- | --- |
| The longest | 139 ms | 34 ms |
| Over 50 ms | 6 | 0 |

The packaged build's F9 drive, three minutes, far, dry, on the same machine, one run each: the longest step 76 ms (145 after step 3, 155 after step 4), 20 over 50 ms (45 and 28), 99 in 100 within 37 ms (40 and 38). **The limits, 50 and 16.7, are still missed here.** What is left is mostly the last stage of V8's clearing of memory (about 30 ms here, 12 to 22 on the owner's machine) on top of an ordinary step.

At nightfall what shops and entrances throw on the street is worked out in spare time (it was 46 ms at once).

**On the owner's machine** (3840 by 1528, far, dry, rate not held, 2026-12-27, one run): 2 steps over 50 ms (9 before), the longest 65 ms (103 before), 99 in 100 within 26.1 ms, middle 9.4. None of the longest is making the world any more: both are the last stage of clearing memory (21 and 23 ms) on top of an ordinary step. Frames: 99 in 100 within 13.6 ms, longest 18.4. **Still missed:** 99 steps in 100 within 16.7 ms, and those two.

**Memory:** the report says who holds it. Here, 2.4 GB at most: the game's engine 1.0, the far towns' 0.25, C# 0.4. On the owner's machine 3.8 GB at most, inside the limit: the game's engine 1.1, the far towns' 0.23, C# 0.6; the other 1.9 are most likely the graphics driver's (1.3 GB lie on the card).

**Not checked by anyone yet:** how it feels to drive, keys and gamepad by hand, another Linux than this one (Ubuntu) and GitHub's.

**Not there:** people (you too, on foot), the driver at the wheel, trains, insides, rain, sound, the HUD, map, menus and saves. The game starts anew each time.
