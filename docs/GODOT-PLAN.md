# Moving to Godot: review and plan

Written against v25.12 (2026-12-27), Godot 4.8. Status: **the move is agreed; stage 0 is built and was driven on the owner's machine (close, not inside its limits); stage 1 is built and accepted (`STAGE-1-DESIGN.md`); stage 2 is under way (`STAGE-2-DESIGN.md`).** Decided (2026-12-27): it becomes a desktop game and the browser and phone versions end; the work has a repository of its own, this one. Stage 0's design is `STAGE-0-DESIGN.md`. The other questions for the owner are in section 9.

"The browser game" is [dnhutchins/port-meridian](https://github.com/dnhutchins/port-meridian) at commit `c8fe14a` (v25.12). The copy in `game/` has since moved on to `25f47b0` (v25.18: a clearer view, fuller streets, cars that roll over and burn, shorter pauses, tunnels on the maps, kerbs that no longer tip a car). Every file, folder, release number and note named here without a link is in that repository.

## 1. In short

- **It can be done, and the world would survive it.** The generator already runs unchanged inside Godot at full speed, and all 149 models load in Godot after one change to how they are written.
- **It costs the browser** (accepted by the owner, 2026-12-27). Godot's C# can't be exported to the web, and GDScript is too slow for this generator. A Godot version is a desktop game to download: no link to open, no phone, no Docker site. This is the decision everything else hangs on.
- **It is mostly a new client.** The rules (engine, kits, cartridges: about 16,800 lines) can be kept. The client (about 12,400 lines) is WebGL, HTML and browser input. It turns out to run without a page, so it can be replaced a piece at a time, though most of it is in the end.
- **Recommended, if the browser can go:** Godot with C#, keeping today's JavaScript rules running inside it at first. Start with a small proof (stage 0) that settles look, speed and feel before anything large is spent. Move the rules to C# last, and only if there is a reason to.

## 2. What there is to move

The code went from a small shared city (v8) to an endless world (v12), real scale, metros and railways (v12 to v19), insides (v20), the story (v21 on), its own GPU renderer (v21.3 on), solo play (v22.9), cartridges (v23), new vehicles (v24), and layered roads, facades and people (v25). Three of those steps make this move much easier than it would have been: solo play, the split between engine and cartridges, and drawing recorded once per chunk.

| Part | Lines | What happens to it |
| --- | --- | --- |
| Engine: `world.js`, `interiors.js`, `parcels.js`, `sim.js`, `physics.js`… | 7,858 | Kept. No page in it, 130 tests |
| Kits: fights, police, conversations, consoles | 1,942 | The rules are kept. The page halves (`*-page.js`, `*-view.js`, `panel-host.js`) are written again |
| The Blackout | 6,611 | The rules, dialogue, puzzles and campaign are kept. `client.js`, `hud.js`, `underlay-view.js`, `fight-sites.js` and the 1,067 lines of `panels/` are drawn again |
| Cops & Robbers, Free Roam | 438 | The same split |
| Client | 12,411 | See section 5 |
| Model and picture generators (`dev-tools/`) | 4,458 | The model builders are kept as they are. The camera and page scripts are written again |
| Tests | 516 in 109 files | About 315 test the rules and stay. The client's 201 mostly read `game.js` as text or drive its modules: few carry over |

Lines are long here (the source is about 2.3 MB), so line counts make it look smaller than it is.

**What Godot would give:** many more lights and proper shadows (today: 4 lights a cell, one shadow map near the camera), global illumination, volumetric fog, texture streaming, threads, an editor for insides and set pieces, native gamepad and window handling, and a normal desktop release. It also ends the upkeep of a home-made renderer: 7,314 lines of `game.js` and 1,660 of `gl-renderer.js`.

**What Godot would not give:** a better city. Everything the generator makes is ours either way. It also has nothing ready-made for a world this size: streaming, far towns and moving the origin stay our work.

## 3. The choices

| | Keeps the browser and phones | Better picture | Work | Verdict |
| --- | --- | --- | --- | --- |
| A. Stay, and keep improving | yes | slowly | none | Right if anyone plays by link or on a phone |
| B. Stay, and wrap the page as a desktop app | yes | no | small | Right if the wish is only "a program to install" |
| C. Godot, all in GDScript | in principle | web: limited | very large | No: too slow (section 4) |
| D. Godot, rules in C++ or Rust | yes, with care | desktop yes, web limited | the largest | Only if both the browser and Godot are musts |
| **E. Godot with C#, today's rules inside it at first** | **no** | **yes** | **large, but in steps** | **Recommended if the browser can go** |
| F. Godot with C#, everything translated first | no | yes | very large before there is anything to see | No: the biggest cost comes before the first answer |

Even with C++ or Rust, Godot on the web has only its Compatibility renderer (WebGL 2). That is the same graphics interface the game uses now, without most of what section 2 lists. Moving to Godot *for the web* would buy little.

## 4. What was measured

All on one 4-core cloud machine without a GPU, with throwaway code that isn't in the repository. Each is the best of three or five runs, unless it says otherwise.

| Question | Found |
| --- | --- |
| **Is GDScript fast enough?** The generator's own noise function, a million times | JavaScript 16 ms, C# 17 ms, **GDScript 884 ms** |
| A grid of 100,000 objects and as many searches, like the road index | JavaScript 835 ms, C# 228 ms, **GDScript 8,390 ms** |
| What that means | The starting metro takes 7.4 s in JavaScript today. At 10 to 56 times slower it would take somewhere between one and seven minutes |
| **Can the JavaScript run inside C#?** `world.js`, unchanged, in V8 through ClearScript (one run, .NET 10) | Yes: the same city (fingerprint `15318171`, 6,879 buildings, 15,350 props) in **6.9 s** |
| **And inside Godot itself?** On a background thread of a Godot 4.8 C# project, no picture drawn | Yes: the same fingerprint in 6.8 s. Godot ran 1,018 frames meanwhile, the longest 7 ms |
| The same in QuickJS, a small interpreter | It stopped with a stack error. Not looked into, since V8 works |
| **Does C# do the same sums?** 200,000 values each | Not to the last bit: 3% of `sin` and `cos`, 10% of `exp` and `pow` and 18% of `atan2` differ, by one part in 10¹⁶ |
| Does that change the city? The same kind of error put into JavaScript's own functions, two seeds | **No.** Every building, tree and prop in the starting metro is in the same place to a centimetre. Other units weren't tried |
| `Math.hypot` (219 uses in the engine) | A plain square root differs in 38% of values. Written out the way V8 does it, none of a million differ |
| **Do the models load?** 149 files in Godot 4.8 | 53 did. **96 were refused**: Godot has no `KHR_mesh_quantization`. Rewritten with ordinary numbers, all 149 load, with every triangle and `pmAxis` (34 MB becomes 44 MB) |
| **Can changes be checked in a cloud session?** | Yes, slowly: Godot draws the coupe, a person and the tow truck there without a GPU, with both Forward+ and Compatibility. Paint and clothes come out white, because the game colours them |

| **Can the drawing code be reused?** (added later the same day, `probes/city/`) The whole client with no page and a stand-in for its renderer | **Yes, unchanged.** It made 501 finished meshes of the city round the start, and Godot draws them. A frame of it takes about 50 ms, of which the simulation is 2.7: see `STAGE-0-DESIGN.md` |

From Godot's 4.8 documentation:

- C# projects "currently cannot be exported to the web". Work on it exists as a draft, with no release named. Android and iOS are experimental with C#.
- Forward+ (the good renderer) gives an Intel HD 510 as its example of a minimum. **The Intel HD 4600 this project is measured on is older than that.** Compatibility goes down to an HD 2500, but allows 8 lights a mesh by default and no volumetric fog.
- Ordinary single-precision scenes are recommended to 4 to 8 km from the origin. This world is 30,000 km each way.

## 5. How it would be built

```
Godot 4.8 (.NET), Forward+                              this repository
├─ Rules host (C#)
│    a copy of the browser game's packages/, cartridges/ and client, unchanged, in V8, on a thread of its own
│    in: commands and actions     out: a state each tick, messages, chunks to draw
├─ World view (C#)       chunks to meshes, far towns, trees, lights, sky, weather
├─ Actors (C#)           vehicles, aircraft, people, trains, cameras
├─ Page (scenes)         HUD, map, journal, title, consoles, conversations, fights
└─ Sound, saves, input
```

- **The rules and the client are copied here** in stage 0 from a named commit of the browser game, with their tests, and not edited by hand while the browser game is still the real one. A fix there is brought over by copying again and naming the new commit.
- **The rules own the world; Godot shows it.** Godot's physics isn't used. The cars, walls, decks and tunnels have their own physics, tuned over many releases, and a second one would disagree with it.
- **Same line as now:** `sendAction` and commands in, `emit` and `statusFor` out. The new part is what `game.js` takes straight from the world: it uses 88 names from `world.js`. Those become a few bulk messages, never a call per object.
- **Chunks as finished meshes.** Since v21.4 the ground, buildings and props are recorded once per chunk, free of the camera, and packed into arrays. The packers (`mesh.js`, `ground-chunks.js` and the others) touch no page. The recorders inside `game.js` needn't even be separated: the client runs whole, with Godot in its renderer's place (`probes/city/`). Thousands of lines of building, road and prop drawing needn't be translated.
- **Units and axes:** (x, y, z) here becomes (x, z, y) × 0.1 in Godot, in metres. Rotations turn the other way.
- **A moving origin:** the rules keep their exact numbers. The scene is placed relative to an origin that jumps to the player every kilometre or two. Shaders get world position wrapped, as `vnp` does now. The other way, a double-precision Godot, means building our own editor and exports for good.
- **Loading** moves to other threads. That should end the 7 s start on the main thread, though not the 7 s itself.

What becomes of each part of the client:

| Now | In Godot | Effort |
| --- | --- | --- |
| `gl-renderer.js`: projection, sorting, shadow map, local lights, finishing pass | Godot's own | removed |
| Wall shader: windows, depth, brick, far facades, lit rooms (`textures.js`, `facades.js`) | one or two custom shaders; the 44 materials baked to texture arrays by a script | **high: most of the city's look** |
| Ground, buildings, roads, props drawing in `game.js` | recorded in JavaScript as above | low |
| Far towns, trees, lamps | MultiMesh | middling |
| Vehicles, aircraft, cockpits | the same models, with `make-models.mjs` writing plain numbers; paint, lamps, doors and surfaces wired up | middling |
| People, `gait.js` | the same models and Skeleton3D; the poses stay formulas | middling |
| HUD, title, journal, map (HTML, CSS, 2D canvas) | Control scenes and drawing | middling, all new |
| 20 lesson consoles and the terminal | drawn again; their rules and answers stay | middling, many |
| Keyboard, gamepad | input map; the layout in `gamepad.js` stays | low |
| Touch, phone HUD, home-screen app | dropped | none |
| `sfx.js` (made live by the browser), radio | sounds recorded to files or generated; the CC0 tracks play as they are | low to middling |
| Saves | files; see section 7 | low |

## 6. The stages

One stage is agreed at a time. Until stage 4 is accepted the browser game stays the real one, and gets fixes only: every new feature there would have to be built twice.

Sizes are in releases of the size this project usually makes, and are a judgement, not a measurement.

**Stage 0: the proof (1 to 2).** Free Roam's rules running inside Godot. The starting metro streamed with ground, roads and buildings in rough materials; the coupe to drive; day and night; the origin moving. Designed in `STAGE-0-DESIGN.md`.
  *Go on only if:* it passes the measurements in that design's section 5, on the owner's RTX 3080 Ti, and the coupe feels to the owner as it does in the browser.

**Stage 1: the street (2 to 4).** One district finished to the standard we want: walls and windows, lamps, wet roads, sky, fog, shadows, both looks (the gritty city and the neon).
  *Go on only if:* the owner, looking at the same places side by side, prefers it. If Godot's city isn't clearly better, the move isn't worth it, and stopping here is cheap.

**Stage 2: the whole world (2 to 4).** Overpasses, tunnels, expressway, rail, airports, water, countryside, far horizon, trees, props and breakable fences, weather, insides. Designed in `STAGE-2-DESIGN.md`: most of it is there already; insides moved to stage 3 (agreed 2026-12-28).

**Stage 3: everything that moves (3 to 4).** All vehicles and bodies, cabins, aircraft with cockpits, people and the walk, traffic, trains, towing, cameras, gamepad. Designed in `STAGE-3-DESIGN.md` (agreed 2026-12-30): vehicles and cockpits are there already; people and insides are what is missing.

**Stage 4: Free Roam, released (3 to 4).** Title, HUD, map and GPS, journal, garage, sound, radio, settings, saves, Windows and Linux builds. The first version for anyone else, and the point where Godot becomes the real one. Designed in `STAGE-4-DESIGN.md` (agreed 2026-12-31).

**Stage 5: Cops & Robbers (1 to 2).** Police, roadblocks, helicopter, jobs.

**Stage 6: The Blackout (4 to 6).** Conversations and scenes, turn-based fights, 20 consoles, the terminal, the Underlay, ANNEX, all six chapters.

**Before Windows and stage 5: native Godot** (asked for by the owner, 2027-01-01): no .NET, no JavaScript. `NATIVE-DESIGN.md`, agreed 2027-01-01: GDScript, with C++ for the heavy parts. It takes the place of stage 7.

**Stage 7: the rules in C# (5 to 8), optional.** One module at a time, each checked against the JavaScript before it replaces it: shapes, weather and props; physics; the generator; insides and parcels; the sim; the kits; the cartridges. Worth doing if carrying V8 proves to be trouble: memory (the starting metro alone takes roughly 260 MB in JavaScript today), pauses, debugging across two languages, or phones. Otherwise leave it.

Stages 0 to 4 come to 11 to 18 releases, all but stage 7 to 16 to 26. (Stage 2 was 4 to 6 before the probe.) For scale, the last 50 merged releases took seven days. This work will go slower: more of it waits on somebody looking at and playing it on a real graphics card.

## 7. Keeping it the same game

- **The world:** generator 51 stays frozen through stage 6. `world-sig.mjs` must print the same lines in Node and in V8 inside Godot. (Run it with a fixed amount of work and not its time budget, which gives different lines on a busy machine.)
- **The rules:** the 315 rule tests come over with the rules and run in Node in every pull request here. `story-record.mjs` plays the whole story and hashes everything; the same record must come out inside Godot.
- **For stage 7:** the C# needs its own `sin`, `cos`, `atan2`, `exp`, `pow` and `hypot`, written to match V8's. The city forgives a last-bit difference; the record of a long drive through traffic very likely doesn't, and without exact sums there would be no exact check.
- **The picture** isn't meant to match, so the 0.1% rule doesn't apply. The 56 camera places are shot in both for the owner to judge, then in Godot against itself from release to release.
- **Saves:** same seed, same city, so progress, cash and garage can come over. A browser's storage can't be read by another program: the browser game needs an EXPORT SAVE button first, and Godot an import. That button is useful whatever is decided.
- **Links** like `#seed=` have no equal in a download. The title screen's seed box and the daily city stay.

## 8. Risks

| Risk | How bad | What is done about it |
| --- | --- | --- |
| Losing whoever plays in a browser or on a phone | accepted | Keep the last browser version up |
| The JavaScript can't keep up: slow steps, pauses for clearing memory | high | It gets a thread of its own and loses all per-frame drawing; measured in stage 0 |
| The city looks *worse* for a long time: its look is in our own shaders | high | Stage 1 finishes one district before the rest is begun |
| Passing data between JavaScript and C# is slow | middling | Bulk arrays each tick; measured in stage 0 |
| ClearScript, a Microsoft library, is one more thing to keep up with, on desktop only | middling | Stage 7 is the way out |
| Older machines | certain, on the HD 4600 | Name a minimum card; don't promise Compatibility until it is tried |
| Two versions drift apart | middling | The rules are copied from a named commit and never edited here; a check compares the two; no new features in the browser |
| It is never finished: solo project, long middle | high | Each stage ends in something that can be judged; stopping after 0 or 1 loses little |

## 9. For the owner to decide

1. **Can the browser and phone versions end?** Decided 2026-12-27: yes. It becomes a desktop game.
2. **What is the move for?** A better picture, a desktop release, an editor, or less renderer to look after. Stage 0 and 1 are judged by that. If it is only a desktop release, B does it for a fraction of the work.
3. **What is the least powerful machine it must run on?** Forward+ rules out the HD 4600.
4. **May new features stop until stage 4?** Recommended: yes.
5. **Same repository?** Decided 2026-12-27: no, this one. The browser game's repository is for reading only.
6. **Start with stage 0?** Recommended. Its design is written and waits for agreement (`STAGE-0-DESIGN.md`, section 7).

## 10. Not checked

- Anything on a real graphics card: no frame rate in Godot has been measured.
- V8 inside an exported game, or with the city being drawn: it ran from the project, with no picture. Only the generator ran there, not the sim or a cartridge.
- Memory with both running, and how long passing chunks across takes.
- Windows and macOS. Everything above was on Linux.
- Whether the last-bit result holds for highways, railways and countryside further out.
- Who plays the browser version today.
