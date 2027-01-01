# Native Godot: no .NET, no JavaScript

Written 2027-01-01, after version 0.1 for Linux. Status: **way A agreed by the owner on 2027-01-01 (GDScript, and C++ for the heavy parts); step 1, the proof, is built and measured on the owner's card; step 2, the whole generator, is built too: ten worlds and a drive of 195 km are the game's to the last bit. Step 3, the picture, is planned in `NATIVE-PICTURE-DESIGN.md` and waits for the owner's yes.** That a name builds the same city as today is taken as recommended; the owner's other milestones are still to be named. Asked for by the owner: before Windows, the game should run in native Godot without .NET, and the JavaScript should become GDScript. It replaces "stage 7: the rules in C#" of `GODOT-PLAN.md` and comes before Windows and the story.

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

### As built: step 1, its second half (the towns), 2027-01-01

![Lantern City and its neighbours in standard Godot](pictures/native-step-1-town.jpg)

`cpp/src/town.cpp` and `parcels.cpp` are the generator from its "ROADS" on and `parcels.js`: how a town is laid out, its streets and how they are tied together, overpasses and tunnels, downtown blocks and parking decks, thirty kinds of plots from a terrace to a chemical plant, garages, stunt ramps, parked cars, and what fills the gaps.

- **The same to the last bit:** 55 cities, towns, airfields and villages of three worlds, 1.09 million numbers (every street, building, lot, tree, lamp, ramp and parked car). None differs. `native/check/town.sh` compares 35 of them on every push. The game's memory of heights, which rounds places to a centimetre, is off for that.
- **Time:** a city of 1,000 to 1,750 buildings takes 140 to 310 ms. The game takes 640 to 900 ms for five of them (with its memory of heights on, and without cutting the roads into pieces, which the C++ doesn't do yet), the C++ 195 to 242 for the same five: **three to four times as fast.**
- **In Godot,** without a picture: 201 squares of land and 24 towns, all within 13 km, are there 4.0 s after the start. At 900 km/h the longest frame was 17.9 ms, 99 in 100 under 7.1; 291 MB in all.
- **How much is C++:** the whole generator so far, some 800 long lines (183 KB); the viewer, 450 lines, is GDScript. The generator is the heaviest of the heavy parts, so this share will fall.

**Is it as fast? Yes, in the cloud and as far as it goes.** What the picture costs a real card with this way of drawing is for the owner's machine to say (`./fly.sh --measure` in the package `port-meridian-native-proof`).

**Left for step 2,** because the proof didn't need them: the metros (their avenues, the raised ring road; Port Meridian is one), the shapes of buildings (here they are boxes), insides, road pieces with their kerbs and markings, dirt tracks, street furniture, signals, traffic's road graph, race routes, and the countryside's own farms, woods and fences.

### As built: step 2, part 1 (the metros and the shapes of buildings), 2027-01-01

![Port Meridian in standard Godot: the airport, the ring road round downtown, and the streets from lower down](pictures/native-step-2-metro.jpg)

- **The metros** (`cpp/src/ring.cpp`): the avenues and the four patterns of streets between them, the raised road round downtown, its ramps and columns, and the stack with its link out to the motorway. With them come the station's hall, where you start, and the chemical plant the first town always has.
- **The shapes of buildings** (`cpp/src/shapes.cpp`): the L's, U's, courtyards, stepped and slim towers, set-back tops, cut corners, and houses with a wing of their own. Shopfronts are known as far as the shapes need them.
- **The same to the last bit.** 41 towns of three worlds on every push, seven of them parts of metros: 1.73 million numbers, none different. Eight more metro cells were compared by hand before the shapes were in, also without a difference.
- **Time:** a metro's cell of 5,600 to 7,800 buildings takes 1.2 to 2.3 s, in JavaScript 3.5 to 8.0 (its roads not cut into pieces in either). Port Meridian: 1.3 s for 4.7.
- **In Godot,** without a picture: Port Meridian and everything within 13 km, 41 towns in all, 12.6 s after the start, on one thread; on the flight the longest frame was 15.3 ms; 414 MB in all. The towns could be shared out over several threads: each needs only the land.
- **A quirk kept:** looking for a place for the stack, the game reads one number past the end of a list, and a comparison with "no number" passes. Done properly, the stack would stand elsewhere (`stack_roads`).

### As built: step 2, part 2 (streets and what stands along them), 2027-01-01

![A junction in Port Meridian's suburbs, and a street between its towers](pictures/native-step-2-streets.jpg)

- **The roads in pieces** (`cpp/src/streets.cpp`): pavements as wide as they fit, markings and where one may pass, the corners where two roads meet, the ends of those that meet nothing, and the raised road's barriers.
- **What joins lots to streets** (`cpp/src/ways.cpp`): driveways with their dropped kerbs, dirt tracks, the map traffic drives by, races, signals, crossings, and every lamp post, bench, bin and heap of junk.
- **With that a town is whole.** The same 41 towns, now compared with everything in them: 9.4 million numbers, none different, and for each the fingerprint the game works out itself. Port Meridian's is `15318171`, as the game has said at every start.
- **Time:** all of Port Meridian takes 2.0 s, in JavaScript 7.7.
- **In Godot** the towns are shared out over several threads, each with a world of its own (two on a machine with four processors, six at most). Without a picture, 41 towns and the land within 13 km are there after 11.4 s here, on one thread 18.9; the longest frame in flight was 19 ms; 504 MB in all.
- The viewer's colours and the simple shapes of the things are still for now: step 3 draws them as the game does.

### As built: step 2, part 3 (the country between the towns), 2027-01-01

![An interchange outside Port Meridian, a hamlet where a lane meets a highway, and a wind farm](pictures/native-step-2-country.jpg)

- **The country** (`cpp/src/country.cpp`), 400 m at a time as in the game: fields with their hedges, farms with barn, silos, pens and orchards, hamlets, gas stations, diners and motels by the highway, billboards, woods, wind farms, poles and wires, dirt tracks, and the railway's columns.
- **The roads between towns** in pieces like the streets: highways, country lanes, and interstates with their ramps.
- **Compared:** 2,055 pieces of country and 21 roads of three worlds, 1.7 million numbers, none different, each with the game's own fingerprint. The towns were compared again, now with their kinds of fence too (two kinds of garden had the wrong one): 9.5 million numbers, none different.
- **Time:** 694 pieces of country take 0.6 s, in JavaScript 2.7 to 5.
- **In Godot** the houses and trees of the country are there as far as 8 km, and everything in it within about 2.5 km. Without a picture, all within 13 km is there after 11.1 s here (11.4 before the country was in it); the longest frame in flight was 23 ms; 599 MB in all.
- **For now:** the turbines stand still, bridges have no columns, and where the banks of a ramp and its interstate meet, the edge of the road has a small kink. The ground close by is held down under the roads, because its 10 m triangles came through them.
- Not here yet: how the roads of a town join those outside it, which traffic will ask for.

### As built: step 2, part 4 (insides), 2027-01-01

![A house, a flat, an office; a diner, a store, a bank; a church, a warehouse, a barn](pictures/native-step-2-insides.jpg)

- **The ways in** (`cpp/src/doors.cpp`): what each building is inside, and its doors: the front door, a tower's porch, a church's under its steeple, and the shops of a row, each with a door of its own.
- **The insides** (`cpp/src/inside.cpp`): all nineteen kinds, with their rooms, walls, windows, furniture, people and tills, and which places in them are free to stand in. The furniture is put against walls in an order the game gets from a sort with a random answer; the C++ takes the same steps as the browser's sort, checked on 800,000 cases.
- **Compared:** every door and every inside of the 41 towns and 2,055 pieces of country: with all the rest 13.2 million numbers, none different. An inside takes about 0.2 ms, in JavaScript 2 to 3.
- **In the viewer** E looks into the building nearest to you, E again goes out. `-- --insides=folder` takes a picture of each kind.
- **One mistake of the game isn't copied:** a self-storage shed keeps its door's colour where the place of a door is looked for (since v25.6), so its way in is "not a number" and nobody can go in. Here they have one.
- **Copied as they are, for the owner to decide:** car showrooms and most motels count as shopfronts, so behind their doors are small shops, and the showroom with its cars and the motel rooms are seldom seen or never. A warehouse and a greenhouse have a house's wall colours, because the game looks for "house" in their names.
- A cartridge's own rooms (the story's) are not asked for yet.

### As built: step 2, part 5 (what you stand on), 2027-01-01

![On the pavement of an avenue in Port Meridian](pictures/native-step-2-on-foot.jpg)

- **The world near you** (`cpp/src/surface.cpp`, in GDScript `PmSurface`): the towns, roads and pieces of country round a place, put together. They are made on a thread of their own, the nearest first, and go again when you are far away.
- **What it answers:** how high you stand (street, pavement, a lowered kerb, lawn, car park, jump ramp, the steps to a door, an overpass, a tunnel, the raised road, an interstate's bridge, each floor of a parking deck, a station's hall, platform and escalators, a roof), the ceiling over you, and what stops you: walls, porches, columns, parapets, tunnel walls. Fences come in the bits they break into.
- **Compared** (`check/surface.sh`): 23 spots of three worlds, 150,000 questions at six heights each place: 1.4 million numbers, none different. A question takes about 0.01 ms, in JavaScript 0.02 to 0.03.
- **No waiting:** at first a step could take 200 ms, where a new area's lanes and railways had to be worked out first. The land is now kept twice: you ask the one while the thread gets the other ready for where you are going. Five minutes of walking (`-- --walk`): 0.02 ms a step, the longest 6.
- **In the viewer** G puts you on your feet, and G again takes you up; Shift runs.
- Not here: fences, trees, lamp posts and cars don't stop you yet, and walking is only for looking round; how the game walks, runs, jumps and drives is step 4.

**The first try on the owner's machine (2027-01-01) didn't reach the graphics card:** the system offered only the processor's own renderer (llvmpipe), so its numbers (590 ms a frame, 760 s until all was there) say nothing about the card. Every earlier report from that machine was on the RTX 3080 Ti. `--measure` now stops at once in that case and writes down why. The slow frames did show that only one finished piece came in per frame; now a fifth of each frame goes to that.

**On the owner's graphics card** (RTX 3080 Ti, Ryzen 9 5950X, 3840 x 1600, 2027-01-01):

| | The proof | 0.1's test drive (2026-12-31) |
| --- | --- | --- |
| A frame, middle / 99 in 100 / longest | 16.7 / 17.6 / 19.4 ms | 16.7 / 18.2 / 24.4 ms |
| The card's own work, middle / 99 in 100 | 5.7 / 6.4 ms | 9.4 / 12.2 ms |
| Memory in all | 1,674 MB | 3,167 MB |

Measured again the same day with step 2 done (the country, now with its houses and trees as far as 8 km, was in both): all within 13 km there after 1.9 s (6.5 before finished pieces came in several to a frame), a frame 16.7 / 17.7 / 19.9 ms, the card 5.7 / 6.4 ms, 1,301 MB.

The first time, all within 13 km was there after 6.5 s, and nothing was still to come at the end of a flight at 900 km/h, which made 144 squares and 2 towns on the way. The frame is the screen's own (60 a second). The two aren't the same thing: the proof has no light effects, materials, traffic, people or rules yet, and flies high up where 0.1 drove through the streets. So 5.7 ms is what the plain world costs, seen whole from 400 m; step 3 has about 11 ms left of a frame at this size, and has to keep to that.

### As built: step 2, part 6 (the roads as one network, and a limit on memory), 2027-01-01

- **Joins** (`Surface::link`): where a piece of world comes in, its roads join those that are there, as in the game: a highway at a town's gate, one part of a metro to the next, a ramp to the next stretch of interstate. When a piece goes, its joins go too.
- **Ways:** the cheapest way by road between two places, across all pieces that are loaded (`PmSurface.way`). Traffic will ask for these.
- **Compared** (`check/surface.sh`): every road and every join at 23 spots, and 880 routes: none different.
- **Memory:** the land remembers all it has ever worked out, 0.45 MB for each kilometre and copy. Everything in it points at everything else, so it isn't trimmed: past 64 MB a copy is given up for a fresh one (0.3 s, on a thread), and pieces still in use keep the old one until they go. The comparison also passes with a limit of 1 MB, where that happens all the time. A flight of 200 km in eight hops with everything made at each (`-- --far`): 711 MB at the start, 760 at the end.

**Step 2 is done.** What it had to show: the fingerprints of ten cities, and a long drive's. Ten worlds are compared (the three of the checks, and once by hand seven more with their city, the next town, and the road and country between: 15.5 million numbers), and a drive of 195 km from Port Meridian, 65 towns, 65 roads and 1,040 pieces of country (8.3 million): none different. Making a city takes 2 s, in JavaScript 8.

**Left for later steps:** a cartridge's own places and rooms (the story); the map of roads is worked out anew whenever a piece comes or goes, which step 4 may have to spread out once there is traffic.

## 7. What the owner decides

1. **May the heavy parts be C++?** *Recommended: yes (way A).* Without it, the endless world has to go.
2. **Must a name still build the same city as today?** *Recommended: yes.* It costs care, but it is also the only exact check that the conversion is right.
3. **What are the other milestones** that should come before Windows? They may change the order here.
