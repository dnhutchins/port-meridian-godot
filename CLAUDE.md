# Port Meridian for Godot: project notes

Read this first, then `docs/GODOT-PLAN.md`: what the browser game is made of, what was measured, the stages, and what the owner has still to decide.

## Two repositories

- **This one** is where all the work happens.
- **`dnhutchins/port-meridian`**, the browser game, is **for reading only**: never commit, push or open anything there. The copy in `game/` is its commit `947fa48` (v25.16, generator 52); the plan was written against `c8fe14a` (v25.12). Its `CLAUDE.md` says where things are, and its `docs/NOTES-*.md` hold the warnings to read before moving a part over.
- When something is copied from there, name the commit it came from.
- **To take a newer version:** `git archive` it over `game/` (all but `.github/workflows/check.yml`), delete what it deleted, `node host/check-copy.mjs --write`, then `node host/build.mjs`: a patch whose place has changed stops it. Read its changelog for patches it has made needless and for anything drawn by hand each frame (`frame.js` has to ask for it).

## Where it stands

- Decided (2026-12-27): it becomes a desktop game, **Linux first**, and the browser and phone versions end; a repository of its own.
- **Stage 0, the proof, is built** (`docs/STAGE-0-DESIGN.md`, section 8 "As built"). It waits for the owner's F9 drive on the RTX 3080 Ti; its section 5 says what the numbers have to be. The game's long steps are the open risk: section 8 has what was done and what is left.
- Stage 1, the street, is proposed in `docs/STAGE-1-DESIGN.md`; nothing of it is built or agreed.
- `probes/city/` runs the browser game's client with no page and draws its city in Godot. It is evidence, not the start of the code.

## Layout

| Path | What it holds |
| --- | --- |
| `game/` | The browser game at `947fa48` (v25.16), **never edited** (`host/check-copy.mjs` fails otherwise). Its `CLAUDE.md` is that game's, not this repository's rules. |
| `host/` | What stands between the two: `build.mjs` bundles `game/` with the named patches of `patches.mjs`, `src/` stands in for the page and the renderer. The game's far worker is bundled as it is, for a second engine (`FarWorker.cs`). |
| `godot/` | The Godot 4.8 .NET project. `godot/data/` and `shaders/tables.gdshaderinc` are made by `host/build.mjs`. |
| `probes/city/` | The first probe, kept as evidence. |

## Checking a change

```
node host/check-copy.mjs                                    # game/ is untouched
cd host && node build.mjs && npm run check                  # the game with no Godot: city, drive, step times
cd host && npm run check-world                              # after any patch to the generator: still the same world (17 s)
GODOT=... ./build-linux.sh && build/port-meridian/port-meridian.x86_64 --headless -- --check
```

- `--drive=180` is the F9 drive by itself; run nothing beside it. `--shots=folder` takes the pictures (slow without a graphics card); `--part=start`, `town`, `roof` or `roll` only some of them.
- Check a drawing change at both view distances: `--far` and `--normal`. Without either the game chooses by the graphics card's name, as in the browser. In Node: `node --stack-size=4000 check.mjs far`.
- What is new every step goes through `looseFrom` (`renderer.js`) into buffers that are kept. A mesh made anew each step has the renderer wait for the card.
- The drive's report lists each game step over 40 ms and what it was doing. `PM_V8="--trace-gc"` (or any other V8 flags) replaces the game's own flags for V8 in `GameThread.cs`; `PM_SPREAD=0` leaves out `V8Tasks.cs`.
- **`V8Tasks.cs` depends on how ClearScript's library is laid out.** It checks that at the start and says "clearing memory in pieces: on", or why not; GitHub fails without it. Look at it with every new version of ClearScript.
- GitHub does the first and the last two on every push, with the copied game's own tests, and keeps the Linux build ("port-meridian-linux" on the run's page).
- A difference from the browser game's code is a named patch in `host/patches.mjs`, never an edit in `game/`.

## Rules carried over from the browser game

- Discuss a large feature's design before writing code.
- No real brands and no copyrighted characters in names, models or art.
- The same seed always builds the same world: nothing in the rules may depend on time, unseeded random numbers, or the order things load in.
- Report every change with what changed, what was verified and what was not checked.
