# Port Meridian for Godot: project notes

Read this first, then `docs/GODOT-PLAN.md`: what the browser game is made of, what was measured, the stages, and what the owner has still to decide.

## Two repositories

- **This one** is where all the work happens.
- **`dnhutchins/port-meridian`**, the browser game, is **for reading only**: never commit, push or open anything there. The plan is written against its commit `c8fe14a` (v25.12, generator 51). Its `CLAUDE.md` says where things are, and its `docs/NOTES-*.md` hold the warnings to read before moving a part over.
- When something is copied from there, name the commit it came from.

## Where it stands

- Decided (2026-12-27): it becomes a desktop game, and the browser and phone versions end; a repository of its own.
- Nothing is built. Next is stage 0, the proof: `docs/STAGE-0-DESIGN.md`, waiting for the owner to agree it (its section 7).
- `probes/city/` runs the browser game's client with no page and draws its city in Godot. It is evidence, not the start of the code.

## Rules carried over from the browser game

- Discuss a large feature's design before writing code.
- No real brands and no copyrighted characters in names, models or art.
- The same seed always builds the same world: nothing in the rules may depend on time, unseeded random numbers, or the order things load in.
- Report every change with what changed, what was verified and what was not checked.
