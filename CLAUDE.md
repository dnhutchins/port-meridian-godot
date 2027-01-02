# Port Meridian for Godot: project notes

Read this first, then `docs/GODOT-PLAN.md`: what the browser game is made of, what was measured, the stages, and what the owner has still to decide.

## Two repositories

- **This one** is where all the work happens.
- **`dnhutchins/port-meridian`**, the browser game, is **for reading only**: never commit, push or open anything there. The copy in `game/` is its commit `25f47b0` (v25.18, generator 53); the plan was written against `c8fe14a` (v25.12). Its `CLAUDE.md` says where things are, and its `docs/NOTES-*.md` hold the warnings to read before moving a part over.
- **Nothing may pop.** The owner notices it first. What comes into view fades in with distance, and a list of the nearest N needs a fade at its own end, or no end.
- When something is copied from there, name the commit it came from.
- **To take a newer version:** `git archive` it over `game/` (all but `.github/workflows/check.yml`), delete what it deleted, `node host/check-copy.mjs --write`, then `node host/build.mjs`: a patch whose place has changed stops it. Read its changelog for patches it has made needless and for anything drawn by hand each frame (`frame.js` has to ask for it).

## Where it stands

- Decided (2026-12-27): it becomes a desktop game, **Linux first**, and the browser and phone versions end; a repository of its own.
- **Stage 0, the proof, is built** (`docs/STAGE-0-DESIGN.md`, section 8 "As built"). Driven on the owner's RTX 3080 Ti 2026-12-27: close, but outside its limits (section 8). The long steps from making the world are cured (2026-12-28); 2 over 50 ms are left on the owner's machine, both from clearing memory.
- **Stage 1, the street, is done** (`docs/STAGE-1-DESIGN.md`): the comparison, the light, walls and windows, lamps, signs and neon, rain, ground and trees close up, and quality levels are built (all seven steps); the owner chose the `screen` light. The owner accepted it on 2026-12-28. **Stage 2 is agreed and under way:** `docs/STAGE-2-DESIGN.md`; all six steps (comparison, missing buildings, water and horizon, what breaks, runs and smokes, loose ends, long journeys) are built; the owner's look and numbers are wanted before stage 3. The owner's `--costs` table (2026-12-28) is in `docs/STAGE-2-DESIGN.md`; the second one (2026-12-29) is inside 16.7 ms at every level; the rain drive after it is inside every limit but the longest step (53 ms, limit 50; accepted by the owner); still wanted: a journey (F4). **Stage 3** (people, insides, a round through the vehicles) is agreed and under way: `docs/STAGE-3-DESIGN.md`. All six steps are built (2026-12-30), and the owner likes the figures; the walk, drive and journey wanted for it and for stage 2 came on 2026-12-30 and 12-31 (numbers in `docs/STAGE-4-DESIGN.md`, "In between: memory"). **Stage 4** (Free Roam released: HUD, map, menus, saves, sound, package) is agreed (2026-12-31): `docs/STAGE-4-DESIGN.md`. Steps 1 to 6 are built and **the owner accepted version 0.1 for Linux on 2027-01-01**; it was published the same day (v0.1). Step 7, Windows, waits: first the owner wants the game in native Godot without .NET, the JavaScript converted to GDScript. `docs/NATIVE-DESIGN.md`: GDScript, and C++ only for what is measured too slow (agreed 2027-01-01). Step 1, the proof, is built in `native/`: the land and ordinary towns, the same to the last bit (`native/check/land.sh`, `town.sh`) and three to seven times as fast. Step 2 (the whole generator) is under way: towns and metros are whole, each with the game's own fingerprint (`native/check/town.sh`), and so are the country between them and its roads (`native/cpp/src/country.cpp`); the insides of buildings are in too (`inside.cpp`, `doors.cpp`); so is what is at a place, ground, walls and roofs (`surface.cpp`, `native/check/surface.sh`); roads join across pieces, routes run over them, and memory has a limit: **step 2 is done**, step 3 (the picture) is agreed (`docs/NATIVE-PICTURE-DESIGN.md`) and under way: parts 1 (the light and the land), 2 (buildings), 3 (what stands around), 4 (night) and 5 (weather) are built (`picture.cpp`, `houses.cpp`, `models.cpp`, `stands.cpp`, `rails.cpp`, `signs.cpp`, `scatter.cpp`, `lights.cpp`, `trees.gd`, `cars.gd`, `lamps.gd`, `weather.gd`, `rain.gd`, `plumes.gd`, `near.gd`, `look.gd`; `native/check/picture.sh` compares every shape, `--compare` the pictures; `native/shaders/` are 0.1's, copied). Part 6, far away and the quality levels, is next. In the C++ only `js::` sine and the like, no order left to the compiler where the game draws random numbers.
- `probes/city/` runs the browser game's client with no page and draws its city in Godot. It is evidence, not the start of the code.

## Layout

| Path | What it holds |
| --- | --- |
| `game/` | The browser game at `25f47b0` (v25.18), **never edited** (`host/check-copy.mjs` fails otherwise). Its `CLAUDE.md` is that game's, not this repository's rules. |
| `host/` | What stands between the two: `build.mjs` bundles `game/` with the named patches of `patches.mjs`, `src/` stands in for the page and the renderer. The game's far worker is bundled as it is, for a second engine (`FarWorker.cs`). |
| `godot/` | The Godot 4.8 .NET project. `godot/data/` and `shaders/tables.gdshaderinc` are made by `host/build.mjs`. |
| `probes/city/` | The first probe, kept as evidence. |

## Checking a change

```
node host/check-copy.mjs                                    # game/ is untouched
cd host && node build.mjs && npm run check                  # the game with no Godot: city, drive, step times
cd host && npm run check-lamps                              # after a change to lamps: none may jump in brightness (2 minutes)
cd host && npm run check-people                             # after a change to people: none may come, go or change at once (2 minutes)
cd host && npm run check-rooms                              # after a change to insides: in and out of each kind (half a minute)
cd host && npm run check-hud                                # after a change to the HUD, the radar or 2D drawing (half a minute)
cd host && npm run check-journal                            # after a change to the journal, the garage or trains (a minute and a half); a ride in the built game: --headless -- --ride
cd host && npm run check-start                              # after a change to the title, the pause, settings or saves (two minutes); the built game: `--try --saves=folder`, `--cities`, `host/kill-saves.sh`
node host/check-sound.mjs $PWD/build/port-meridian/port-meridian.x86_64   # after a change to Synth.cs or audio.js: every sound beside a real Chromium's (half a minute); a folder after it gets the pairs as .wav
cd host && npm run check-map                                # after a change to the map (half a minute); `--check` of the built game works it with a real mouse
cd host && npm run check-vehicles                           # after a change to vehicles, aircraft, keys or gamepad (a minute and a half)
cd host && npm run check-wreck                              # after a change to props, fences or layers: what is knocked over is drawn once, and at once (1 minute)
cd host && npm run check-world                              # after any patch to the generator: still the same world (17 s)
GODOT=... ./build-linux.sh && build/port-meridian/port-meridian.x86_64 --headless -- --check
```

- `--compare` is stage 1's yardstick: 8 places at 4 hours beside the browser game's pictures in `compare/browser/` (`host/compare.mjs` takes those again, after a change to `host/src/places.js` or a newer `game/`). Without a graphics card take a few at a time: `--compare=folder --places=0,6 --hours=1 --ways=screen --size=640x360`.
- **To compare what two builds cost to draw,** without a card: `--compare=folder --places=3 --hours=0,2 --frames=24` prints the time of a frame in the middle. Run each build twice, in turn. The first frames compile the shaders, so a total says nothing.
- **A shader that sets `DEPTH` is dear:** the card then shades what is hidden as well. Only what has a bias goes through it (`MeshData.World`).
- **"Illegal instruction" with a picture, in the cloud:** the software renderer (llvmpipe) keeps compiled shaders on disk, and a cloud machine can be moved to another processor. Give it a new folder: `MESA_SHADER_CACHE_DIR`. It isn't the game (looked into with gdb, 2026-12-28).
- To tune a shader, add `--watch=folder`: the game stays at its places; copy `godot/shaders/*` into the folder and create a file `go` there, and it reads them again and retakes the pictures (about two minutes here, against five from the start).
- **A new kind of thing to draw** (a mesh format, material or light not seen before) needs a place in `Main.Warm`, or its shader is made in the middle of play. The drive's report lists the shaders made on the way: there should be none. To see it here, empty `shader_cache` and `vulkan` in the user folder and use a new `MESA_SHADER_CACHE_DIR`.
- `--mem` prints every 10 s who holds the memory. With a picture it says nothing in the cloud (finished meshes pile up at 3 s a frame): use `--headless`.
- `--walk=600` is the walk by itself (F2): it presses the keys, so it meets real obstacles; put back on its way when stuck.
- `--journey=100` is the long journey by itself (F4: 100 km of motorway, a city by night, back by air; 25 minutes); `--rounds=3` for memory over more than an hour. With `--headless` only the steps and the memory count.
- **`worldVer` doesn't tell you that a town has come:** the browser game counts it up for a new game only. A tile or layer that depends on the world is marked by `__unitCame` (`frame.js`).
- **HUD and 2D drawing:** the game's own code writes the page's texts and draws on its canvases. `page.js` sends each text over by its element's id, `canvas.js` writes the drawing calls down, `Hud.cs` and `Canvas.cs` show them. A text the page gains needs its id in `Hud.cs`; a new canvas call its number in `canvas.js`, `Canvas.cs` and `check-hud.mjs`. Lists and buttons go over as they are nested (`shape` in `page.js`), a press comes back by its number (`MapPage.cs`). Pictures: `--shots=folder --part=hud --hud`, `--part=map`.
- **Title, pause, saves:** the page's code runs them; `Pages.cs` draws the cards. A button needs its id in `PAGES` (`page.js`), which is also the gamepad's order; Godot's own begin with a `g` (`frame.js`, `Main.Do`). `localStorage` is `Store.cs`. Pictures, checks and measuring runs (`direct` in `Main.cs`) skip the title and keep nothing.
- **Sound:** `sfx.js` and `radio.js` run as they are. `audio.js` stands in for the browser's sound machine and writes the calls down, `Synth.cs` works them out on its own thread, `Sound.cs` gives them to Godot and plays the radio's files. A call the game newly uses needs its order in both. The music isn't in the repository: `MUSIC=folder ./build-linux.sh` fetches it (`host/music.mjs`, checksums in `music.json`). `--hear=folder` records what comes out and counts gaps.
- **Publishing** (`.github/workflows/publish.yml`), only when the owner has said so: `release/publish.json` names the version, a passed run of `check` and its commit, and `release/notes-<version>.md` the words; pushing a change to the first puts that run's package out.
- **The release:** `release/` has the words and licences that go into the package, `build-linux.sh` puts it together; the version is in `godot/project.godot`. A new part inside needs its licence in `release/licences.sh`. `--soak=120` plays two hours in three cities.
- **Shaders cost memory:** each program tens of MB with the driver (`docs/STAGE-4-DESIGN.md`, memory). What differs little is a uniform, not a `#define`. The same text is one shader (`World.Made`).
- **People:** the game poses them (`people.js`, `gait.js`), `People.cs` and `people.gdshaderinc` draw them. `--shots=folder --part=you` walks, runs and gets into a car. A new prim or person call in `renderer.js` needs its name in the lists of `host/check-*.mjs`.
- **Menus, map and pause are shut off** by patches (`no menus yet`, ...) until stage 4 draws them: opened unseen they hold the game.
- **`deferredTrans`** is flushed in the loose part of `__render`: what a drawer pushes there belongs to this step, not to a layer.
- **Insides:** `__room` in `frame.js`, `ROOM` in `world.gdshaderinc`, `Room` and `Lit` in `Main.cs`. `--shots=folder --part=rooms --kinds=house,bank` goes in and takes a picture; `--night` too.
- **What goes with `looseFrom` has no texture:** letters become bars. Text belongs in a layer.
- `--drive=180` is the F9 drive by itself; run nothing beside it. `--shots=folder` takes the pictures (slow without a graphics card); `--part=start`, `town`, `roof` or `roll` only some of them.
- Check a drawing change at both view distances: `--far` and `--normal`. Without either the game chooses by the graphics card's name, as in the browser. In Node: `node --stack-size=4000 check.mjs far`.
- What is new every step goes through `looseFrom` (`renderer.js`) into buffers that are kept. A mesh made anew each step has the renderer wait for the card.
- The drive's report lists each game step over 40 ms and each frame over 24 ms, and what they were doing. `--rain` drives in the rain.
- **C# may not make rubbish by the megabyte:** lend buffers from `ArrayPool`, dispose of Godot arrays and of the handles to the game's arrays at once. The report says how much was made. `PM_V8="--trace-gc"` (or any other V8 flags) replaces the game's own flags for V8 in `GameThread.cs`; `PM_SPREAD=0` leaves out `V8Tasks.cs`.
- **`V8Tasks.cs` depends on how ClearScript's library is laid out.** It checks that at the start and says "clearing memory in pieces: on", or why not; GitHub fails without it. Look at it with every new version of ClearScript.
- GitHub does the first and the last two on every push, with the copied game's own tests, and keeps the Linux build ("port-meridian-linux" on the run's page).
- A difference from the browser game's code is a named patch in `host/patches.mjs`, never an edit in `game/`.

## Rules carried over from the browser game

- Discuss a large feature's design before writing code.
- No real brands and no copyrighted characters in names, models or art.
- The same seed always builds the same world: nothing in the rules may depend on time, unseeded random numbers, or the order things load in.
- Report every change with what changed, what was verified and what was not checked.
