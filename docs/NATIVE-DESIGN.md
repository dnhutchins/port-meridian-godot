# Native Godot: no .NET, no JavaScript

Written 2027-01-01, after version 0.1 for Linux. Status: **way A agreed by the owner on 2027-01-01 (GDScript, and C++ for the heavy parts); step 1, the proof, is under way.** That a name builds the same city as today is taken as recommended; the owner's other milestones are still to be named. Asked for by the owner: before Windows, the game should run in native Godot without .NET, and the JavaScript should become GDScript. It replaces "stage 7: the rules in C#" of `GODOT-PLAN.md` and comes before Windows and the story.

## 1. In short

- **The direction is right, and now is the time.** The story, the police and the jobs aren't in the Godot version yet. Converted later, they would be built twice.
- **All of it in GDScript alone is too slow for this world.** Measured again today: the same sums take 13 to 50 times as long as in the JavaScript engine used now.
- **Recommended: GDScript for the game, and one C++ library for the few heavy parts** (a GDExtension, Godot's own way of adding fast code). Standard Godot loads it like any other file. No .NET, no JavaScript engine.
- **0.1 stays playable and is the yardstick.** The native game grows beside it and takes its place when it builds the same cities and looks the same.

## 2. What there is to convert

| | Size | Becomes |
| --- | --- | --- |
| The engine's rules: generator, traffic, physics, insides (JavaScript) | 638 KB | C++ where it is heavy, GDScript for the rest |
| The client: drawing, input, HUD, map, menus (JavaScript) | 1,011 KB, of which about 200 is the browser's renderer, textures and touch | GDScript, and C++ for packing meshes; much of it falls away |
| The host, standing in for the browser (JavaScript) | 137 KB | falls away |
| The Godot side (C#) | 292 KB | GDScript; the part that talks to the JavaScript engine falls away |
| Shaders, models, pictures, fonts, music | | stay as they are |
| Later: kits, Cops & Robbers, The Blackout (JavaScript) | 714 KB | GDScript, in their own stages |

## 3. Is GDScript fast enough?

Measured 2027-01-01 in the cloud, one thread, fully typed GDScript, the best of several runs. All three give the same result to the last digit shown.

| | JavaScript (now) | GDScript, release engine | C++ |
| --- | --- | --- | --- |
| The game's own terrain function, 100,000 places | 20 ms | 585 ms (29 times) | 22 ms |
| An index of 20,000 things, and as many searches | 16 ms | 211 ms (13 times) | 8 ms |
| 300 cars on roads for one second, each looking out for the others | 22 to 34 ms | 1,103 ms (33 to 50 times) | 12 ms |

The terrain on four threads took 243 ms in place of 585: threads help, but not enough.

What that means, with what the game spends now on a drive at 200 km/h (the same cloud machine, which is slower than the owner's):

| | Now | The same in GDScript alone | There is room for |
| --- | --- | --- | --- |
| The rules and making the world, each step | 6.6 ms | some 85 to 330 ms | 16.7 ms, drawing included |
| Building the first city | 7 s | some 1.5 to 6 minutes | |

These are the three tests' factors laid over today's times, not a converted game. Converted code can be made smarter, and some of it will be, but not by that much.

## 4. The ways

| | Gives | Costs |
| --- | --- | --- |
| **A. GDScript, and C++ for the heavy parts** (recommended) | The same endless world, traffic and speed or better. Opens in standard Godot | A third language in a small, closed corner; a library to build for each system (GitHub does it) |
| B. GDScript alone | One language, nothing to compile | **Another game:** some ready-made cities in place of endless ones from a name, fewer cars and people, or long waits |
| C. Stay as it is | Nothing to do | .NET and a JavaScript engine in the package, memory cleared in pieces, a cure for pauses that only works on Linux |

## 5. Way A: what goes where

**GDScript, everything you would want to change:** the start and the flow of the game, the player, the handling of vehicles and aircraft, cameras, weather and daylight, lamps, trains and tickets, garage, HUD, map, journal, title, pause, settings, saves, radio; later police, jobs and the whole story.

**C++, only what is measured to be too slow:** the generator (terrain, roads, towns, parcels, shapes, insides), the question "how high is the ground here", the movement of the crowd of cars and people, the collision solver, and packing meshes. Something goes there only with a measurement that says so.

- **The same cities.** A name has to build the same city as today. The generator prints a fingerprint (`harbor-falcon-42`: 15318171) and `world-sig.mjs` a longer one; both must match. Sine, cosine and some others differ in the last digit between JavaScript and other languages (`GODOT-PLAN.md`, section 4), so the library brings V8's own way of working them out, and GDScript asks it where the rules need that.
- **GDScript's numbers:** its plain numbers are as exact as JavaScript's, but `Vector2` and `Vector3` are not. Rules keep to plain numbers; vectors are for the picture.
- **Sound effects** are worked out live today, 48,000 times a second, which GDScript can't do. They are recorded to files once, from today's synth; engines and wind change pitch and loudness, which Godot's players do by themselves.
- **HUD, map and menus** become Godot's own controls in place of recorded browser pages.

**What it should bring:** the JavaScript engines held 1.0 to 1.4 GB of the owner's 3.3 GB on the last journey, and .NET 0.2. Native code needs room for the same world too, so how much of that is saved isn't known until step 1. The half-second pauses can't come back, as neither engine is there; that also takes away the biggest risk of the Windows version.

## 6. The steps

Each ends with something to see and a measurement, and is agreed by the owner before the next.

| Step | Done when |
| --- | --- |
| **1. The proof** | Terrain, water, roads and one town's buildings in standard Godot, flown over with a free camera; the same places and heights as today; time and memory beside today's. **Go on only if** it is as fast |
| 2. The whole generator | The fingerprints of ten cities match, a long drive's too; building a city takes no longer than now |
| 3. The picture | Ground, buildings, props, trees, far towns, lamps, rain: the comparison pictures as they are today; the card's time no higher |
| 4. Moving | On foot, all vehicles and aircraft, damage, traffic, people, trains, insides; **the owner's feel for the coupe** |
| 5. Screens and sound | HUD, map, journal, title, pause, settings, sound, radio; 0.1's saves are read |
| 6. In its place | The package without .NET and JavaScript; the three test runs inside today's limits; two hours at a stretch; **the owner accepts it.** Version 0.2 |

Then Windows, and after that Cops & Robbers and the story, straight in GDScript.

**Meanwhile** the game of 0.1 gets repairs only. New features would be built twice.

**What could go wrong**

- *The cars feel different.* The physics is checked step by step against recordings of today's, before anyone drives it.
- *The rules drift apart unnoticed over a long drive.* Recordings of whole drives are compared, not only their ends.
- *More and more slides into C++.* Each part there needs its measurement; the document keeps the list.
- *It is large.* This is the biggest piece of work since the move itself, and for most of it there is nothing new to play. Step 1 is there so that stopping is cheap.

### As built: step 1, its first half (the land), 2027-01-01

![The land in standard Godot: two views over the metro's empty ground and one of the country](pictures/native-step-1-land.jpg)

`native/` is the new game's project, for standard Godot 4.8. The C++ (`cpp/src/skeleton.cpp`) is the generator up to where a town's own streets begin: hills, moisture, towns with their footprints and airports' room, lakes and rivers, highways, interstates with their ramps, country lanes, railways, and the ground graded to all of them. `fly.gd` is the rest: the squares round you, the sky, the camera.

- **The same to the last bit.** Five worlds, some 287,000 numbers each way (towns, roads, water, railways, 140,000 heights): none differs. `native/check/land.sh` compares them on every push.
- **JavaScript's sine** comes from V8's own file (`cpp/third_party/ieee754.cc`, free to use). In 200,000 values each of sine, cosine, atan2, exp, pow and hypot none differs; the machine's own library misses 3% of the sines.
- **Time** (cloud, one thread): 40,000 heights over 15 km take 73 to 82 ms, in JavaScript 520 to 552. 160,000 in town take 35 to 41 ms, in JavaScript 286 to 292.
- **In Godot,** without a picture: the land 12.8 km to each side is there 2.0 s after the start; on a flight at 900 km/h the longest frame was 10 ms; 236 MB in all. That says little about the finished game yet, as nothing stands on the land.
- **Godot reads numbers from text a hair wrong:** whatever has to be exact is kept as raw numbers.

**Still to come in step 1:** one town's streets and buildings. They are the larger part of the generator (world.js from its "ROADS" on, and parcels.js). Only then is "go on only if it is as fast" answered. What is kept in memory isn't limited yet either.

## 7. What the owner decides

1. **May the heavy parts be C++?** *Recommended: yes (way A).* Without it, the endless world has to go.
2. **Must a name still build the same city as today?** *Recommended: yes.* It costs care, but it is also the only exact check that the conversion is right.
3. **What are the other milestones** that should come before Windows? They may change the order here.
