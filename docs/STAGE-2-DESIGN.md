# Stage 2: the whole world

Written 2026-12-28, against v25.18 of the browser game. Status: **agreed by the owner on 2026-12-28, as recommended; under way (section 8).**

## 1. In short

- **Stage 2 is smaller than `GODOT-PLAN.md` thought.** The browser game's own drawing already brings in the stack, the expressway, tunnels, airports, stations, countryside, far towns and trees, and stage 1's light, lamps, rain and trees work out there too.
- **What is missing is mostly one thing: buildings with a model of their own.** 1,322 of the 6,879 round the start aren't drawn: sheds, garages, factories, churches, silos, tanks, containers, parking decks, the station's hall and its piers.
- **After that:** water, things that break or smoke, the horizon, litter, and proof that long journeys hold.
- **Changed:** insides move to stage 3. They are a cutaway view with you and the people in it, and no people are drawn before stage 3.

## 2. What there is now

Nine places, taken from this build without a graphics card (`--shots=folder --part=world`): homes, factory, parking deck; church, station, tunnel; stack, airport, lake. The deck's camera stood inside a building.

![Nine places before stage 2](pictures/stage-2-before.jpg)

| | Now | How it was found |
| --- | --- | --- |
| Expressway, stack, overpasses, tunnel ramps | there, and good | seen |
| Airport: runways, terminal, tower, parked aircraft | there | seen, by day only |
| Station: deck, platforms, roofs, stairs | there, but it floats: no piers, no hall | seen |
| Countryside: fields, river, lake, woods, rail line | there | seen |
| Houses, gardens, fences, pools | there; sheds and garages missing | seen |
| Factories, churches, tanks, silos, diners, motels, parking decks | **missing** (a graveyard without its church) | seen, and counted |
| Water | flat blue paint; no ripples, no reflections | seen |
| Mountains on the horizon, the glow over towns | missing | seen in stage 1 |
| Trains | made into a still mesh, and made again once a minute: they stand, then jump | read in the code, not seen |
| A lamp, bin or fence you knock over | the standing one stays as well: the list of what to hide isn't passed on | read in the code, not seen |
| Wind turbines | turn, by the browser's own polygons | read in the code, not seen |
| Smoke from stacks, flares, wind-blown debris, the wall at the world's edge | missing | read in the code |
| Litter | there, but comes without a fade | stage 1 |
| Insides | missing; what happens when you go in hasn't been tried | read in the code |

## 3. What is made

1. **The missing buildings.** The browser draws them by hand each frame, in one function of 139 lines. It is recorded in tiles, like the grass and the doors since stage 1: made once, before they can be seen, faded in. No shape needs to be built again. The few that move or burn (turbines, flares) stay in each step's triangles.
2. **Water:** ripples, the sky and the shore mirrored, darker with depth towards the middle, rings in rain, a soft edge at the bank. Pools too.
3. **What breaks and smokes:** knocked things and fallen fences leave the mesh; hydrants spray; stacks smoke, near and far; flares burn; paper blows about.
4. **Trains that run.** Only the ones in view, each step. (Riding them stays in stage 3.)
5. **The horizon:** mountains, the glow over each town in its own colour, haze that lies in valleys and over water, lightning that lights the city, the wall at the world's edge.
6. **Loose ends of stage 1:** litter that fades in, bushes and hedges with leaves, rain that stops under a roof, lamp light that doesn't go through walls close by.
7. **Long journeys:** 100 km across the country, another metro, a night, a flight; memory, long steps, shaking far from the start.

**Not in it:** people, drivers, cabins, aircraft you fly, riding trains, insides (stage 3); sound, map, menus, saves (stage 4).

## 4. Order of work

| Step | Done when |
| --- | --- |
| 1. Comparison: ten places of the wider world, noon and night, in both games | 20 pairs of the world as it is now |
| 2. The missing buildings | none of the 6,879 is missing, near or far; none pops; F9 no slower |
| 3. Water, and the horizon | the lake, river, airport and air pairs; **the owner's look** |
| 4. What breaks and smokes, and trains | a street wrecked in both games looks the same; a train passes smoothly |
| 5. Loose ends | the list in 6 above |
| 6. Long journeys | a second drive, across the country, inside the limits; memory level after an hour |

Step 2 comes first because it is most of what is missing and the way to do it is known. The owner's look is halfway, as in stage 1.

Size: 2 to 3 releases, against 2 to 4 in the plan. A judgement, not a measurement.

## 5. How it is measured

At the quality level the card gets by itself, on the owner's machine:

| | Limit | Last measured (dry, `best`) |
| --- | --- | --- |
| 99 frames in 100 | 16.7 ms | 13.6 |
| The longest frame | 33 ms | 18.4 |
| The longest game step | 50 ms | **65** |
| 99 game steps in 100 | 33 ms (16.7 until 2026-12-28) | 26.1 |
| Memory | 4 GB | 3.8 |

**Why it was changed:** the picture doesn't wait for the game's steps. It moves between the last two, a little behind, and lengthens that a little when a step is late. So a single step of 25 ms is hardly seen, while bringing 99 in 100 under 16.7 would most likely mean moving the rules to C# (stage 7). What is seen is a long stop, and that limit stays.

**Memory is the tightest:** 0.2 GB are left, and this stage adds buildings and water. If it goes over, the first thing to look at is the 1.9 GB that are most likely the graphics driver's.

## 6. Decided by the owner

All four on 2026-12-28, as recommended: stage 1 is accepted, insides move to stage 3, 99 game steps in 100 may take up to 33 ms, water as the browser has it. The questions as they were put:

1. **Is stage 1 accepted?** The plan's condition: looking at the same places side by side, you prefer Godot's city. If not, stopping here is still cheap.
2. **Insides in stage 3?** Recommended: yes, straight after the people. The other way is to bring your own figure forward and do insides here.
3. **May 99 game steps in 100 take up to 33 ms?** Recommended: yes, for the reason above.
4. **Water:** as the browser has it (calm lakes and rivers, nothing to do in them)? Assumed: yes.

**Wanted before step 2:** the `--costs` table and the rain drive at `high` from the owner's card, to set the quality levels before more is drawn.

## 7. What could go wrong

- **The missing buildings cost more than doors do.** A factory or a station hall is hundreds of polygons. Tiles spread the making over many steps; if one building alone takes too long, it is made in parts.
- **They also have a plainer form far off,** which must take over without a jump. The browser changes at 100 to 400 m (twice that at the far view distance).
- **Reflections in water** use the same screen-space way as wet roads: what isn't in the picture isn't mirrored. A lake seen from low down needs the skyline worked out, as windows have it.
- **Trains by hand** are many polygons a step. If they are too many, they become models here and not in stage 3.

## 8. As built

### Steps 1 to 3 (2026-12-28)

In each pair the browser is on the left and Godot on the right.

![Twelve places at noon](pictures/stage-2-noon.jpg)

![The same at night](pictures/stage-2-night.jpg)

**The comparison.** Eleven places of the wider world (`host/src/places.js`, 11 to 21), noon and night, in both games. The eleventh, a wind farm, was added because its turbines turned out to be missing close by.

**The missing buildings.** Recorded in two kinds of kept tiles (`host/src/frame.js`): in full to 100 m, or 200 m at the far view distance, and plainer from there to 880 m. The one goes out through the same screen door by which the other comes in. A parking deck is recorded from above and from below, since the browser draws only the side you see.

- Counted: 5,557 drawn as walls and 1,322 as models make 6,879. None is left out and none is in two tiles.
- Wind turbines turn, so they are drawn each step.
- The viaduct's far piers are drawn as buildings, so the browser's flat stand-ins for them are switched off (a patch).

**Water** (`water.gdshaderinc`): waves that go with the wind, the bank showing through where it is shallow, a ragged edge, rings in rain. What is on the screen is mirrored when water is near. Rivers are drawn a little nearer than they are, or the ground would cover their bends.

**The horizon** (`sky.gdshader`): the mountains in the browser's own outline; a glow for each of the six strongest towns, in its colour, its width and its height; lightning that lights the city; the wall at the world's edge.

**Left out: haze that lies in valleys and over water.** The browser has none, and nothing in the game's data says where a valley is.

**Measured here**, without a graphics card, the F9 drive twice with the build before stage 2 and twice with this one, in turn:

| | Before | Now |
| --- | --- | --- |
| Step, middle | 14.2 and 15.2 ms | 14.1 and 15.8 ms |
| 99 steps in 100 | 35.6 and 38.9 | 37.5 and 40.8 |
| Longest step | 90 and 95 | 112 and 117 |
| Steps over 50 ms | 16 and 37 | 31 and 41 |
| Memory | 2.5 and 2.3 GB | 2.7 and 2.5 GB |

The runs differ from each other as much as the builds do, but each number is a little higher now. The layers' own costs are the same, one by one. What the graphics card pays for it, and what the owner's machine makes of it, isn't known.

**Not looked at:** the speed since the wind turbines close by were added (0.1 ms a step beside a farm, by the game's own clock), lightning, the world's edge, and the change from the full to the plain form of a building while driving.

**Pictures wait for the world now.** `todo` was 0 while the world was still being made, so a place gone to at once had no highway and no skyline.

### Step 4: what breaks, runs and smokes (2026-12-28)

Four more places (22 to 25), noon and night; the browser on the left of each pair.

![A wreck, fences, a train, smoke](pictures/stage-2-step-4.jpg)

**Knocked things and fallen fences.** The browser hides the standing copy by its middle and draws the fallen one by hand; so does this. The middles (64 at most, twice the browser's) go to the shader with each step. What lies still is in a layer, made again only when something new has come to rest; what is still falling is in a small mesh made anew each step. `host/check-wreck.mjs` knocks 34 props and 4 fences over and watches 480 steps: nothing is drawn twice and nothing is missing.

**Trains** (`__trains`): a car of each kind is recorded once and then moved like a part of a vehicle, so it has shadows and lamp light, and its way is smoothed between steps. They stood still in a mesh made once a minute before.

**Traffic signals.** Their lamps were in a layer made again every ten seconds, so they changed up to ten seconds late. The heads are in a layer, dark; the lamp that is lit is drawn each step.

**Smoke, flares, wind-blown paper.** Where a puff is, is the browser's own reckoning; here it is soft towards its rim and brighter in the sun.

**Billboards stood in other places than in the browser**, a fault of stage 1: a town's signs were placed over the steps after it came, and which spots were free then depended on what else had come meanwhile. Now nothing more of the world comes until they stand. All 113 of the first town are where the browser has them.

**Measured here** as before, the build of steps 1 to 3 and this one in turn, twice each: the middle step 13.2 and 13.8 ms, now 14.0 and 13.9; 99 in 100 36.3 and 37.8, now 37.7 and 39.2; steps over 50 ms 27 and 29, now 27 and 33; memory the same.

**Not looked at:** a thing while it falls, a hydrant's jet, a train as it passes (only a still picture; its way is smoothed like a vehicle's), and a town's signs coming late when you fly fast.

### Step 5: loose ends (2026-12-28)

![A hedge; under a viaduct in the rain; a lamp's light behind a building, before and after](pictures/stage-2-step-5.jpg)

**Litter fades in.** It was in a layer made again every 50 m, so it came all at once. It is in tiles now, like the grass, and so is the dirt along the kerbs. A tile waits until its town's litter has been strewn.

**Bushes and hedges have leaves:** the trees' sprays as cards round a dark core (`__spray`, material 8), a bush's 31 of them, a hedge's five to every 34 cm. A hedge's leaves go when a car goes through it. Past 100 m at the far view distance (50 m at the normal one) a hedge is its textured box.

**Rain stops under what is overhead:** bridges, awnings, roofs. While it rains, a small picture is taken straight down over 60 m, of how high the topmost thing is (`Rain.cs`), after every 7 m of your way or twice a second. So it knows whatever is drawn, without a list of roofs. It is 30 draw calls and makes no shadows of its own. Trees and vehicles aren't in it. The rings on puddles stop there too; the ground under a roof is still wet. Left out at the `low` level.

**A street lamp's light stops at walls.** Each lamp knows how far off the walls round it are in 64 directions (`__walls`), and every surface it would light asks (`light.gdshaderinc`). Counted as seen from above, so a wall lower than about 4.6 m lets light over. The lamps of shops, masts and tunnels don't have it.

**Measured here,** the build of step 4 and this one in turn, twice each, the same drive in Node by day: the tiles take 0.3 ms more a step (1.25 against 0.94 in the mean), the layers 0.14 less, and 99 in 100 of the layers' 4.6 ms against 10.5. The whole step: 14.3 and 13.6 ms before, 14.4 and 13.0 now. The packaged F9 drive said nothing this time: the cloud machine was half as slow again as earlier in the day, with either build.

**Not known:** what the walls' look-up, the leaves and the picture from above cost the graphics card (`--costs` has a line for the last one).

**Not looked at:** rain at an awning's edge while you drive, the hedge's change from leaves to box, and litter as it fades in.

### The card's time, from the owner's table (2026-12-28)

RTX 3080 Ti, 3840 by 1528, far, the build of step 5. The card's own time in ms a frame:

| | Noon | Night | Rain | Wood |
| --- | --- | --- | --- | --- |
| `best` | 13.4 | **29.9** | 19.4 | 15.1 |
| `high` | 12.8 | **30.1** | 19.9 | 14.4 |
| `medium` | 9.2 | 23.2 | 16.2 | 10.2 |
| `low` | 3.4 | 8.2 | 6.4 | 4.0 |

The rain drive at `high`: 61 frames a second, 99 in 100 within 26.1 ms, held up by the card all the way (its own time 15.8 ms in the middle, the game's step 11.4). Longest step 59 ms, 2 over 50. **Memory 4.6 GB, over the limit of 4.**

What was found and changed:

1. **Hidden surfaces were shaded in full.** Markings and road surfaces are drawn a little nearer than they are, and close by that is worked out per pixel. A shader that sets the depth keeps the card from skipping what is hidden, and it was used for whole meshes. Now each mesh has what needs it apart (`MeshData.World`, `Item.Lift`). Timed here with the software renderer, frame by frame, each build twice: noon 1,271 and 1,119 ms, now 711 and 749; night 1,286 and 1,258, now 941 and 971 (the night with the next point in it). The picture is the same.
2. **The moon's shadows** were as dear as the sun's (5.2 ms of a night) for a fiftieth of its light. They reach 120 m now, in two rings. It changes over when neither gives any light.
3. **Lamps:** the same sums in an order that drops first what doesn't reach a place. No gain could be measured here.
4. **`high`** was hardly cheaper than `best`. It has 2 samples a pixel for edges, not 4, three lamps with shadows, not six, and the sun's shadows to 300 m, not 500.
5. **Memory:** meshes are made ready by three threads of the game's own, not by .NET's pool, which has one for every core and keeps spare arrays for each. Here, told it had 20 cores: C# 207 MB, 687 before; 2.4 GB in all, 2.8 before.

**To be measured again on the owner's machine:** all of it. The software renderer says which build is faster, not how many milliseconds a card saves.

### Step 6: the long journeys (2026-12-29)

**F4, or `--journey=100`:** 100 km along the motorway at 400 km/h from afternoon into the night, on to the next city, three minutes round it by night, and back by air through the dawn at 1,000 km/h, as high as 1,200 m. `--speed=` and `--rounds=` change it. The report (`journey-*.txt`) has the times for each part, the memory every 30 s and every step over 40 ms with what it was doing.

**Found by the first one, and cured:**

1. **A stop of 0.66 s** on the motorway: a railway was laid out all at once because a block of far ground asked how high it is there. What lies under a block is laid out beforehand now, a little a step, and the block waits (`__farReady`).
2. **Runs of steps of 100 to 140 ms** where big roads meet: the planner of junctions did a whole one in a step. It can stop halfway now (`host/patches.mjs`); `check-world` says the world is the same.
3. **The far towns' engine kept everything it had ever made** (213 to 659 MB in 25 minutes). When it is idle and holds more than 380 MB, it is started afresh.
4. **Long steps at nightfall and dawn:** the lamps' walls all at once. They have 4 ms a step now.

**Measured in the cloud, without a picture** (so only the game's steps and memory count), the game's step in ms:

| | Middle | 99 in 100 | Longest | Over 50 ms, a journey |
| --- | --- | --- | --- | --- |
| Motorway, before | 5.7 | 25.9 | 661 | 45 |
| Motorway | 6.1 | 24.0 | 151 | 16 |
| To the city, before | 16.0 | 43.0 | 77 | 4 |
| To the city | 13.2 | 44.1 | 88 | 3 |
| City by night, before | 8.7 | 20.9 | 115 | 2 |
| City by night | 7.8 | 19.0 | 60 | 1 |
| Flight, before | 10.9 | 41.6 | 164 | 114 |
| Flight | 10.5 | 34.1 | 313 | 33 |

"Before" is one journey, the rows without it three in a row, 73 minutes and 600 km.

**Memory is level:** 1.6 GB at the start, 2.5 to 3.1 GB from the 25th minute to the 73rd. The far towns' engine began afresh three times.

**Nothing shakes far from the start:** the camera was never more than 512 m from the middle of the scene.

**Two older faults that the pictures showed, both cured:**

- **Grass and bushes on the road** in a town you come to all at once. Tiles and layers were to be made again when the world changes, and asked `worldVer`; but the browser game only counts that up for a new game. Now each unit that comes or goes marks the tiles and layers it touches (`__unitCame`). By car nobody saw it: the world comes long before it is near enough to be drawn.
- **Street names at crossings were bars, not letters,** since step 4: they went with the triangles made each step, which have no textures. They are a layer now.

![98 km from the start: before and after](pictures/stage-2-step-6.jpg)

**The final build, with these two in it, once more over one journey:** steps over 50 ms 36 on the motorway, 2 to the city, 2 in it, 51 in flight; the longest 158 ms; memory 2.5 GB at most. That is more long steps than in the table (16, 3, 1, 33), so the same 8 km journey was run in Node with `__unitCame` and without: 14, 14 and 17 with, 15 and 17 without. The difference is the cloud machine's, not the change's; the table's numbers are the better end of what it gives.

**Outside the limits here:** the longest step (50 ms). The longest ones left are the game's memory being cleared (one of 298 ms in 73 minutes) and the jump back to the start of each journey; the rest are single steps of up to 110 ms, most of them in flight.

**Not known:** all of it on the owner's machine: frame times on the way, and the memory with the graphics driver's share. **Not looked at:** the flight and the motorway as pictures; only places on the ground.

### The owner's table and rain drive again (2026-12-29)

RTX 3080 Ti, 3840 by 1600, far. The card's own time in ms a frame, in brackets before the work was cut (at 3840 by 1528):

| | Noon | Night | Rain | Wood |
| --- | --- | --- | --- | --- |
| `best` | 8.6 (13.4) | 11.0 (29.9) | 11.6 (19.4) | 10.6 (15.1) |
| `high` | 7.9 (12.8) | 10.2 (30.1) | 10.3 (19.9) | 9.6 (14.4) |
| `medium` | 6.1 (9.2) | 8.0 (23.2) | 8.4 (16.2) | 7.8 (10.2) |
| `low` | 3.1 (3.4) | 3.4 (8.2) | 3.8 (6.4) | 4.1 (4.0) |

**Every level is inside 16.7 ms, everywhere measured.** The levels need no more cutting.

The rain drive at `high`: 59 frames a second (the screen's rate held), the card 9.2 ms in the middle and 15.0 at most; steps 99 in 100 within 25.7 ms (limit 33), the longest 59.6 and 2 over 50 (limit 50). Two things were wrong:

1. **A stop of 1.7 s at the start of the drive,** and two frames of about 0.1 s after it. With empty shader caches the same happens in the cloud, and there it is trees at a level of detail not seen before: Godot has the driver make their shaders in the middle of drawing. Now one of everything is drawn behind the title while the game loads (`Main.Warm`). A drive in the rain, with empty caches, at `low` and at `high`, made 4 shaders on the way before and none now. That the stop on the owner's machine was this is likely, not proven; the report now names the first frame too, and each shader made on the way.
2. **Memory 4.9 GB, over the limit of 4.** The game's engines and C# hold 1.85 of it (C# 376 MB, 711 before). The other 3.1 are the C library's, Godot's and the driver's, and that part was 2.5 GB the day before. The C library is now told to hand large blocks back at once and to keep four stores of small ones, not up to eight for each core (`Mem.cs`; `PM_MALLOC=0` leaves it out): here, without a picture, 1.9 GB and 2.1 without it. **Whether that is what grew on the owner's machine isn't known.** The report now says what of it is mapped from the card, what the C library has in use, and what it only keeps.

The report also judges by the agreed limits now: steps by 33 ms, and with the screen's rate held only frames that came late.

**After both changes** (the owner's machine, the same drive in the rain at `high`, 2026-12-29 20:52, one run):

| | Before | After | Limit |
| --- | --- | --- | --- |
| Frames that came late for the screen | the first at least | **0 of 10,768** | 1 in 100 |
| Longest frame | 1,697 ms | **22.0** | 33 |
| 99 game steps in 100 | 25.7 | 26.2 | 33 |
| Longest step | 59.6, 2 over 50 | **53.1**, 1 over 50 and 1 at 50 | 50 |
| Memory | 4.9 GB | **3.8** | 4 |

Memory: C# 199 MB (376 before); at the end 185 MB are mapped from the card and the C library has 1.4 GB in use and keeps 0.16. One run each: how much of the gain is the change and how much chance isn't known.

Seven shaders were still made on the way, in frames of 16 to 18 ms, so nobody saw them; which things they belong to isn't known.

**The one limit still missed** is the longest step, by 3 ms: the last part of clearing memory (17 ms) on top of a step that was long already (36). No frame was late for it. **The owner accepted it on 2026-12-30.** The limit itself stays at 50 ms.
