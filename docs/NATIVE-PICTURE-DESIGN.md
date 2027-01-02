# The native game, step 3: the picture

Written 2027-01-01, after step 2. Status: **agreed by the owner on 2027-01-01, with the recommendations of section 7; parts 1 to 5 are built (their sections "As built", at the end), parts 1 to 3 measured on the owner's card; part 6, far away and the quality levels, is next.** It is step 3 of `NATIVE-DESIGN.md`: the world that stands still, looking as it does in 0.1, without .NET and without JavaScript.

## 1. In short

- **The same picture as 0.1, not a new one.** It is the same engine and the same shaders, so "the same" can be measured, not only judged.
- Seven parts, each with something to see. You look and measure after part 2 and at the end; the other parts show their pictures as they come.
- It has to cost your card no more than 0.1 does: 9.4 ms in the middle and 12.2 for 99 in 100 on the test drive. The plain world costs 5.7 now.

## 2. What today's picture is made of

| | Now | In the native game |
| --- | --- | --- |
| Shaders: walls and the rooms behind windows, ground, wet, leaves, lamps, sky, haze | 633 lines, Godot's own | **move as they are** |
| Textures: some fifty materials, painted by code at every start | JavaScript, 44 KB | **files**, painted once by today's code, so they are exactly the same; the ground's fine ones are files already |
| The shape of everything that stands: each wall, window, sign, kerb, fence, lamp | JavaScript, some 230 KB | **C++.** It works out every corner of every wall; GDScript measured 13 to 50 times slower at such work |
| Trees, lamps, rain, daylight, quality levels, and what is shown when | C#, 2,500 lines with everything else | **GDScript**, but for packing meshes and growing the trees, which are C++ |
| Far towns, past where the town itself is drawn | JavaScript in a second engine | C++, on the threads that make the world already |

That is about half as much to convert as step 2 was.

## 3. What belongs to it, and what doesn't

**In:** land, water, streets, buildings, lots, fences, furniture, trees, railways and stations, bridges and tunnels, signs, lamps, signals as things, smoke from stacks, turbines that turn, daylight, clouds, rain, lightning, far towns, the quality levels (F5). Parked vehicles and aircraft too, standing: a street without them can't be compared.

**Not yet, step 4:** people, whatever drives or flies, trains, what is knocked over, rooms as you walk in them. **Not yet, step 5:** everything drawn over the picture. **Later:** the Blackout's neon colours, with the story.

## 4. How it is checked

1. **By numbers, before there is a picture.** As in step 2, the C++ is compared with today's code: every corner, colour and texture of what a building, a piece of road or a lot is made of.
2. **By pictures, against 0.1's own.** 22 of 0.1's places for comparing, at their hours: 58 pairs, from a crossing at noon to a tunnel at night. Both are taken by the same Godot on the same machine, so a difference is a mistake or has a reason, and each one is written down. The limit: **less than 1 pixel in 100 that differs so that you could see it.** Clouds, smoke and rain are held at the same moment.
3. **Nothing may pop.** The checks for lamps, and a flight and a drive in which whatever comes into view is watched: it has to fade in.
4. **On your card:** the same route as 0.1's test drive, at the same height and speed, by day and in the rain at night.

| The limits | 0.1 on your card | The native game |
| --- | --- | --- |
| The card's work, middle / 99 in 100 | 9.4 / 12.2 ms | no more |
| A frame, 99 in 100 / longest | 18.2 / 24.4 ms | no more |
| Memory in all | 3,167 MB | no more; the aim is 2,500 |
| All within 13 km there | not measured the same way | 1.9 s now; not over 5 |

## 5. The parts

| Part | Done when |
| --- | --- |
| **1. Light and land** | 0.1's 58 pictures are taken and kept. Textures as files. Sun, sky, clouds, haze; the land with its grass and fields, water, streets with their markings, bridges and tunnels. The pairs with little building in them match |
| **2. Buildings** | Walls and windows with rooms behind them, roofs and what stands on them, doors, steps, parking decks, factories, churches, the airport. The pairs at noon match but for what stands around. **You look and measure** |
| **3. What stands around** | Lots, fences, street furniture, trees and hedges with leaves, poles, railways and stations, parked vehicles. All noon pairs match |
| **4. Night** | Street lamps and their shadows, lit windows, signs, signals, lights of the airport and of far towns. All dusk and night pairs match; no lamp jumps |
| **5. Weather** | Rain, wet streets that mirror, drops, lightning, smoke, turning turbines. All rain pairs match |
| **6. Far away** | Far towns in the game's own shapes, mountains, each thing fading where the next takes over, the quality levels. Nothing pops |
| **7. The drive** | 0.1's test drive, by day and in the rain at night, and a long flight, on your card. **You look and measure; your yes ends step 3** |

Buildings come second because they are the largest piece and decide the cost: if 2 is too dear, it is known before the rest is built.

## 6. What could go wrong

- **Too many things to hand over each frame.** 0.1 drew some 3,700 single things when standing in a street. GDScript may only touch whole tiles and towns; what is near or far, lit or dark is the shader's business, as it mostly is now.
- **Close up, more corners.** The plain world has simple boxes; 0.1's has sills, doors and letters. Memory and the time to make a town will rise. Detail is made for what is near, as now, on the threads.
- **Cloud pictures prove the shapes, not the speed.** There is no graphics card here. Hence your two measurements.
- **Shaders compiled in the middle of play** make a hitch. 0.1 makes one of each while it loads; the native game does the same, and the drive counts any that slipped through.

## 7. Decided by the owner (2027-01-01: as recommended)

1. **The same picture first** (recommended), and better only after it is the same? Otherwise nothing can be checked against anything.
2. **The order** of the parts as above?
3. **Car showrooms and motels.** In 0.1 their doors lead into small shops, so nobody sees the cars, and hardly anybody the rooms. Recommended: put right in step 4, when you can go in. The cities stay the same; only those insides change.

### As built: part 1 (light and land), 2027-01-01

- **0.1's pictures:** 58, taken by 0.1 itself (`--far --quality=best`, 960 by 540) and kept in `native/compare/`. `check/bare.mjs` makes a copy of 0.1 without what later parts bring, so that each part can be compared point by point before the rest is there; its pictures of the parts built so far are in `compare/things/` (parts 1 and 2 had their own, since replaced).
- **The land, roads, bridges, overpasses, tunnels, tracks, parks, fields, crossings, and what grows** are `cpp/src/picture.cpp`, one function for each of the game's drawers. It writes polygons down and packs them exactly as `mesh.js` does, so 0.1's shaders draw them as they are (`native/shaders/`, copied). `check/picture.sh` compares them with what today's code makes, corner by corner and to the last bit: round six places of three worlds, 0 of 349,000 shapes wrong. It is about the speed of a blink: 180 meshes in 0.1 to 0.3 s.
- **Round you:** `near.gd` and `PmPicture`, on a thread of their own, with their own loaded pieces of world: squares of 140 m, as detailed as their distance asks for (six steps, as in the game). Until a square is there the plain view stands in for it. At 900 km/h the nearest square missing was 400 to 800 m off here (`check/ride.gd`).
- **Light:** `look.gd` has the sun, the sky, the haze and the exposure of any hour, height and weather, in GDScript. The materials are files: `data/textures.bin` (the game's 44 materials, made once by `check/bake.mjs`) and the ground's fine ones.
- **Against 0.1, only the ground:** the crossing at noon, dusk and night 0.0 to 0.1 points in 100 different, the church 0.2, the lake 1.0 to 1.2, the motorway stack 1.7 (without what grows, 2027-01-01 also the tunnel: 20 at noon, its walls, see below); what is over 0.2 is otherwise nearly all the roads beyond 0.9 km, which come with part 6.
- **Three things are not as in 0.1, on purpose.** The columns under raised roads have all their sides (0.1 leaves out those that faced away when they were made). What is neither ground nor facade (tunnel walls, bridges, fountains; of part 2 sheds, piers, works, churches, doorsteps) is lighter: 0.1 multiplies the browser's own shading into its colours and has Godot light it as well, so that it is up to 40% too dark there. Dirt tracks, the rows of a field, crossings and manholes are there from further off, so that they don't come up before you.
- Bushes come with the trees, litter and stains on the road with part 3, the airport's ground with part 2, water's mirror of the shore with part 5.
- Memory: 370 MB for this part alone after 440 km, level.

### As built: part 2 (buildings), 2027-01-01

- **Facades with the rooms behind their windows, shops and their signs, roofs and what stands on them, doors and steps** are `cpp/src/houses.cpp`; works, tanks, silos, churches, parking decks, stations, piers, motels, showrooms, containers, sheds are `cpp/src/models.cpp`; the airport's aprons, runways and helipads are in `picture.cpp`. The generator now keeps the few colours and choices it used to throw away; the random numbers are drawn in the same order (`check/town.sh`: 0 wrong).
- **The same shapes as today's code makes**, to the last bit: `check/picture.sh` compares nine places in three worlds, 2,368,711 shapes, 0 wrong (ground included). Three slips of the game's own code are kept so that it is the same: a works' own roof colour is lost, a parking deck's floors are plain, a mechanic's garage has nothing but its air conditioning on the roof.
- **Against 0.1 without lots, trees and street furniture** (points in 100 that are visibly different): at noon eleven of twelve places 0.1 to 0.7, the airport 1.3 (mostly the roads beyond 0.9 km, part 6); at night the crossing and the airport 0.2. For this the copy of 0.1 has its doubled shading taken out (see part 1, "on purpose").
- **Near and far:** each square of 140 m has its buildings as from afar (to 0.9 km) and, within 300 m, their detail. New ones come in within a second. Beyond 0.9 km step 2's plain buildings stand in until part 6.
- **Always there in time:** at 900 km/h over the city the nearest square missing was 869 m off (`check/ride.gd`, in the cloud). It was 243 m until the towns ahead were begun 400 m earlier.
- **Memory** without a card: 1,250 MB after 200 km in eight hops, level. With the owner's card it is 2,242 MB (below).
- `--measure` has three rides of 30 s now: the city's streets at 90 km/h at noon and at night, then 900 km/h over the land.
- **Not there yet:** turning wind turbines (they stand, plain), the airport's and the roofs' points of light (part 4), rooms as you walk in (step 4).

**Measured on the owner's machine** (RTX 3080 Ti, 1920 by 1080, 2027-01-01; the frame is the screen's own, 60 a second):

| | Part 1, land and light | Part 2, with buildings | Limit |
| --- | --- | --- | --- |
| Card, streets at noon, middle / 99 in 100 | - | 6.0 / 6.9 ms | 9.4 / 12.2 |
| Card, streets at night | - | 5.9 / 6.7 ms | 9.4 / 12.2 |
| Card, 900 km/h over the land | 5.5 / 6.5 ms | 5.5 / 6.5 ms | 9.4 / 12.2 |
| Frame, the worst of the rides, 99 in 100 / longest | 17.7 / 19.1 ms | 17.5 / 19.9 ms | 18.2 / 24.4 |
| All within 13 km there after | 4.7 s | 2.5 s | 5 s |
| Nearest square missing at 900 km/h | 874 m | 876 m | - |
| Memory | 2,281 MB | 2,242 MB | 3,167 (aim 2,500) |

Lots, trees, lamps and cars have 3.4 ms of the card (middle) and about 260 MB to the aim left between them. The time until all is there was measured once each and varies.

### As built: part 3 (what stands around), 2027-01-02

- **Lots, fences, furniture, lamps, wrecks, ramps, poles** are `cpp/src/stands.cpp`, **railways, portals and stations** `rails.cpp`, **signs along the roads and billboards** `signs.cpp`, **litter, dirt, bushes, hedges, and where trees and parked vehicles stand** `scatter.cpp`. Each thing is written down with the distances its parts are seen from and to, as the game's own meshes of props are (`Recorder::ranged`, the game's `recProp`).
- **The same shapes as today's code makes**, to the last bit: nine places in three worlds, 3,185,407 shapes, 0 wrong (`check/picture.sh`, everything so far). The generator keeps more of what it drew before (colours, what stands in a lot), with the same random numbers in the same order: `check/town.sh`, 0 wrong.
- **Trees** are `trees.gd`: 0.1's five, grown by the same rules, with its two sprays of leaves, painted once (`check/leaves.py`, `data/leaves.bin`).
- **Parked vehicles and aircraft** are `cars.gd` and `shaders/parked.gdshaderinc`: 0.1's 18 bodies at their four levels, with their insides, from one file (`check/models.mjs`, `data/vehicles.bin`, 7.8 MB). The same car in the same colour stands in the same place as in 0.1.
- **Against 0.1** without people, traffic and trains, its doubled shading taken out (points in 100 visibly different, noon): street 0.2; shops, crossing, roof, towers, tunnel, deck 0.4 to 0.6; church 0.9; station and square 1.2; factory 1.5; airport 1.9; smoke 2.6; homes 2.8. What is over 1 is mostly the distance beyond 0.9 km (part 6) and trees, which the wind holds at another moment.
- **On purpose not as in 0.1:** signs and billboards come in softly from 1.5 to 5 times as far (there they come up at 52, 110 and 180 m); columns of a viaduct further off than its piers are boxes, not flat cards turned to you; parked aircraft have whole shadows, and no needles in their dials.
- **Always there in time:** at 900 km/h over the city the nearest square missing was 808 m off; the thread is busy 70% of the time then, at 216 km/h 21% (in the cloud).
- **Memory** without a card: 1,400 MB after the three rides of `--measure` (1,233 with part 2).
- Not there yet: the lit lamp of a signal, lamps' light, the airport's masts and lights (part 4); what is knocked over, and trains (step 4).

**Measured on the owner's machine** (2027-01-02, as before):

| | Part 2 | Part 3 | Limit |
| --- | --- | --- | --- |
| Card, streets at noon, middle / 99 in 100 | 6.0 / 6.9 ms | 6.1 / 6.7 ms | 9.4 / 12.2 |
| Card, streets at night | 5.9 / 6.7 ms | 6.0 / 6.7 ms | 9.4 / 12.2 |
| Card, 900 km/h over the land | 5.5 / 6.5 ms | 5.5 / 6.5 ms | 9.4 / 12.2 |
| Frame, the worst of the rides, 99 in 100 / longest | 17.5 / 19.9 ms | 17.6 / **1,118** ms | 18.2 / 24.4 |
| All within 13 km there after | 2.5 s | 4.9 s | 5 s |
| Memory | 2,242 MB | **2,729 MB** | 3,167 (aim 2,500) |

**Put right after it, and measured again on the card the same day:** the long frame was the card's driver making programs for the first parked cars seen from close by, and their meshes being unpacked. All models are unpacked beside the game and made while the world loads, and every material is shown once then, too small to be seen (`made.gd`, `cars.gd`, `near.gd`). And each text of a shader is one shader now, however many materials have it: there were three and more of the same, and one takes some 50 MB with the driver. Drawn by the processor over the same way: 13 programs made in the middle of it before, none now; 4,367 MB before, 2,835 now. `--measure` says when the longest frame came and how many programs were made on the way. On the owner's card then: the longest frame of the three rides 19.3 ms, no programs made on the way, 2,058 MB (184 less than with part 2), all within 13 km there after 2.3 s, and the card's work as in the table.

### As built: part 4 (night), 2027-01-02

- **The lights that stand still** are `cpp/src/lights.cpp`: street lamps, each with how far off the walls round it are in 64 directions, the masts of raised roads, what shops, entrances and roof signs throw on the street, an airport's floodlights, tunnels. The list is 0.1's to the last bit (13,068 lights at nine places in three worlds, `check/picture.sh`), and so are the masts' shapes. The table and the grid the shaders look into are made there as well, on the picture's thread, before anything else that waits: a late lamp would come up before your eyes.
- **Lamps** are `lamps.gd` (0.1's `Lamps.cs`): the glow, the cones that mist shows, and Godot's own lights with shadows for the six nearest street lamps.
- **What only shines** is one shader, `shaders/points.gdshaderinc`: signals, beacons on towers and elevators, an airport's runway, approach and glide path lights, the lamps of raised roads far off. What changes by the clock or by where you stand is worked out on the card, so nothing is sent anew. In 0.1 they were written down again in every step.
- **Far towns**: their street lamps as points, and their light in the sky, each in its own colour once the town has been made.
- **Against 0.1** (points in 100 visibly different; its clock held still, without what moves): at night the tunnel 0.1, church, shops, square, deck and station 0.3 to 0.4, crossing, roof and street 0.5 to 0.6, homes 0.8, factory 1.1, airport 1.6, smoke 2.0; at dusk crossing, shops, square and roof 0.3 to 0.8. What is over 1 is nearly all on the horizon: which of the far lamps are left out, the roads there, and far towers, which the copy of 0.1 doesn't have (part 6).
- **No lamp jumps**: `check/lamps.gd` rides through the city at 900 and 216 km/h; each lamp is as bright by a new list as by the one before. Found with it: a large town's litter was strewn in one go, 566 ms in which no list came. It is done a road at a time now, and the longest single job is about 80 ms.
- **Nightfall without a stop**: what first shows at night is made ready while the world loads, by daylight and then again under a lamp, since soft shadows from one give every surface a program of its own.
- Not there yet: lamps mirrored in the wet street (part 5), lit windows beyond 0.9 km (part 6), headlights (step 4).

### As built: part 5 (weather), 2027-01-02

- **The weather itself** is `weather.gd`: the game's spells, worked out from the city's name and the clock, how the streets dry, the wind, and lightning, all held against the browser game's at nine moments and over 200 s of storm: the same. R goes through the weathers; the first of them changes by itself.
- **Rain and wet** are `rain.gd` (0.1's `Rain.cs`): 9,000 streaks that stop at roofs, bridges and awnings, by a small picture from straight above; rings in puddles; the street mirrors what is on the screen, and lamps that aren't (`shaders/streak.gdshaderinc`). Under the lid of a tunnel it is dry. Water within 600 m is mirrored in any weather.
- **Smoke, flames and wind turbines** are `plumes.gd` with two shaders. In 0.1 the JavaScript worked out every puff and blade anew in each step; here they are laid out once, with the world, and move on the card by the clock. So they are there as far as the world is made (8 km), near and far by one shape.
- **Against 0.1** (points in 100 visibly different, clock and wind held still): in the rain crossing 0.6, square, shops and roof 0.4; the wind farm 0.3 at noon, 0.2 at night; smoke 2.5 at noon, 2.0 at night, nearly all of it far towers that the copy of 0.1 doesn't have (part 6). All other places as before.
- **On purpose not as in 0.1:** turbines have the sun's light on them and cast a shadow; a plume far off has as many puffs as near, each fainter, where 0.1 took some out at 250 and 800 m.
- **Nothing is made for the card when rain begins** (checked over noon, night, rain). `--measure` has a fourth ride: the streets at night in the rain.
- Not there yet: drops on the windscreen, spray from tyres, thunder (steps 4 and 5).
