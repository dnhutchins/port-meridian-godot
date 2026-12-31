# Stage 3: everything that moves

Written 2026-12-30, against v25.18 of the browser game. Status: **agreed by the owner on 2026-12-30, with all four recommendations; under way.** Stage 2 still waits for the long journey on the owner's machine, which is wanted before step 3.

## 1. In short

- **Stage 3 is mostly people.** Traffic, the vehicles' bodies, their cabins and the aircraft's cockpits came with stage 0's way of working and are there already.
- **Nobody is drawn yet:** not you, not the hundred people about, not the drivers of the cars that pass.
- **Insides are the second big thing.** Going through a door works in the rules, but the camera stays outside against the wall.
- **Then a round through everything you can drive, fly or tow,** to find what is wrong. One fault is known.
- **Changed:** riding trains goes to stage 4. You board through a menu, and menus come there.

## 2. What there is now

Taken with this build, without a graphics card. From the top: the car's seat, on foot; at a door, inside a warehouse; at an aeroplane, in its cockpit.

![Six places before stage 3](pictures/stage-3-before.jpg)

| | Now | How it was found |
| --- | --- | --- |
| Vehicles, their bodies, wheels, lamps | there | seen since stage 0 |
| The car from its seat: dash, wheel, dials, mirrors | there, and good | seen, one car |
| The light aircraft's cockpit | there: dials, figures, yoke | seen, standing still; the other three not |
| You, on foot | **nothing where you stand** | seen |
| Passers-by | **missing**; the rules walk them about all the same | seen, and counted |
| Drivers | **missing**: taken out on purpose in stage 0 | read in the code |
| Getting in and out, the parachute | missing | read in the code |
| Insides | the rules let you in (a warehouse with 413 things and 2 people); **the camera stays outside** | seen |
| A door from outside | the camera looks steeply down from above | seen; whether the browser does the same there isn't checked |
| At the aeroplane, on foot | **a grey wall over half the picture** | seen; cause not known |
| Towing, chutes, bailing out, the gamepad | not tried | |
| The game's messages ("Walk out the door to leave") | not shown anywhere | read in the code |

**How many people there are,** counted over the F9 drive at the far view distance:

| Within | 8 m | 36 m | 85 m | 300 m | 600 m |
| --- | --- | --- | --- | --- | --- |
| At most | 1 | 5 | 15 | 70 | 131 |
| On average | 0 | 0.3 | 1.6 | 33 | 103 |

The models are up to 15,000 triangles within 8 m, under 4,000 to 36 m and under 950 beyond. So a street with everybody in it is about 200,000 triangles; the parked cars alone are more.

**Working out how they stand** takes about 1.1 ms a step for 100 people on the cloud machine, whose steps take longer than the owner's.

## 3. What is made

1. **People, with the browser's own models and walk.** The 5 general figures at their levels, the 11 named ones and the 2 officers, their clothes, hair and colours by seed, umbrellas in the rain. `people.js` and `gait.js` run as they are and give each person's 21 bones; Godot's shader bends the figure. No model is made again and no walk is translated.
   - The bones are blended between two steps, as vehicles are, so that people move as smoothly as the picture. Everyone on foot has a number of their own for this (`__who` in `frame.js`; until 2026-12-31 it was their road's, so two on one road could be taken for each other for a step).
   - Shadows from sun, moon and street lamps, and the lamps' light on them.
   - Skin, hair, denim and leather each with their own shine, in the light of stage 1.
   - One level of detail gives way to the next softly, and the furthest fade out.
2. **You:** on foot, walking, running, falling, getting in and out, at the wheel, under the parachute. In first person you are not drawn, as in the browser.
3. **Drivers and passengers' seats:** everyone who drives, pilots included.
4. **Insides:** rooms, furniture, windows with the day outside, doors, lamps that throw shadows, the people in them. Walls in front of you are cut down as in the browser. The city isn't drawn meanwhile.
5. **The round through the vehicles:** each of the seven road types and four aircraft from outside and from the seat, by day and at night; flown, crashed, bailed out of; towing with its cable; the camera behind you near walls; the grey wall.
6. **One line of text** for the game's messages. Without it nobody knows how to leave a room. The real HUD is stage 4.
7. **The gamepad,** tried out with the browser's layout. It is passed on already.

**Not in it:** the police and anyone who fights (stage 5), conversations and the story's rooms (stage 6), riding trains, HUD, map, sound, menus and saves (stage 4). The named people are drawn when something asks for them, which here is only the comparison.

## 4. Order of work

| Step | Done when |
| --- | --- |
| 1. Comparison: ten places with people and rooms, day and night, in both games | 20 pairs as it is now |
| 2. You: on foot, at the wheel, getting in and out | the pairs with you in them; feet stay where they land; **the owner's look** |
| 3. Everybody else: passers-by, drivers, umbrellas | nobody comes or goes at once; F9 inside the limits |
| 4. Insides | one of each of the 19 kinds of inside entered and left; no wall hides you |
| 5. The round through the vehicles, messages, gamepad | the list in 5 above, each seen |
| 6. The whole of it together | a walk of 10 minutes through downtown at midday and in rain at night, in and out of five buildings, beside F9 and F4, inside the limits |

You come before everybody else because you are looked at most, at the closest level. If the figure isn't right, it is changed once and not nineteen times.

Size: 2 to 3 releases, against 3 to 4 in the plan. A judgement, not a measurement.

## 5. How it is measured

The limits stay as they are. On the owner's machine:

| | Limit | Last measured (F9, rain, `high`, 2026-12-29) |
| --- | --- | --- |
| Frames late for the screen | 1 in 100 | 0 |
| The longest frame | 33 ms | 22.0 |
| 99 game steps in 100 | 33 ms | 26.2 |
| The longest game step | 50 ms | 53.1 (accepted) |
| Memory | 4 GB | **3.8** |

- **Memory is the tightest again.** The people's files are 12 MB, 5 of them needed at once, and a room is small beside the city. So little should be added, but only 0.2 GB are left, and the long journey hasn't been measured on the owner's machine yet.
- **The steps have some room:** 7 ms to the limit for 99 in 100, against about 1 ms for the people.
- **The card has room:** at most 15.2 ms, 9.2 in the middle, of 16.7.

## 6. Decided by the owner

All four on 2026-12-30, as recommended: insides as the browser has them, the same people and walk, as many people as now, riding trains in stage 4. The questions as they were put:

1. **Insides as the browser has them?** The camera looks down from outside the room, and walls in front of you are cut away. *Recommended: yes.* The story's lessons and fights in rooms are laid out for it. The other way is a camera behind your shoulder: closer to a modern game, but the rooms have no ceilings and are small, so a wall would often be in the way. It could still be added later.
2. **The same people as in the browser?** The models you approved in v25.8 to v25.11, in better light. *Recommended: yes.* New models would be work of their own, better judged once these stand in Godot's light.
3. **As many people as now?** About 100 within 600 m, few of them close by. *Recommended: yes, for now.* The card could show more, but how many there are is the rules' business: more would change the game, traffic lights and crowds included, and make each step longer.
4. **Riding trains in stage 4?** *Recommended: yes,* with the menu it needs.

**Wanted before step 3:** the long journey (`--journey=100 --quality=high`) from the owner's machine, for the memory.

## 7. What could go wrong

- **Each figure wears a different set of parts,** so a hundred people could be several hundred things to draw. Those with the same part are drawn together. If that isn't enough, a figure's parts are put together once when it is first seen.
- **Feet that slide.** The walk is worked out per step, 60 a second at best; a blend between two steps can pull a planted foot along. If it shows, the feet are blended apart from the rest.
- **The first person to appear** could stop the picture while a shader is made, as the trees did. People go into `Main.Warm`.
- **Going through a door** changes everything drawn at once. The town has to stay loaded, or leaving would be a long wait.
- **Rooms are built from hundreds of boxes.** They are made once when you go in, not every step; only the cut walls follow you.
- **A person on a small screen hides faults** that a big one shows. Pictures from here are small and slow; the feel of the walk can only be judged on the owner's machine.

## 8. As built

### Steps 1 and 2: the comparison, and you (2026-12-30)

![The browser on the left, Godot on the right: you by day and by night, clothes, faces; at the bottom the game itself, running and at night](pictures/stage-3-step-2.jpg)

**Six places more to compare** (29 to 34 in `places.js`): you from four sides, you moving, seven outfits, four faces, a crowd, somebody at the wheel. Places in rooms come with step 4.

**How it works.** `people.js` and `gait.js` run unchanged. Each step the game hands over, for everybody in view, 21 bones and 9 colours, and which garments they wear (`personCreate` and `person` in `renderer.js`). `People.cs` blends the bones between two steps and puts them into a small texture, a line for each person; `people.gdshaderinc` bends the figure and gives cloth, skin, hair, denim and leather their finish. Everybody who wears the same garment is drawn in one go.

**Everybody else came along with it.** The way to draw you is the way to draw them, so passers-by, drivers, umbrellas and the parachute are drawn already. Step 3 is left with looking at them: how they come and go, and the change from one level of detail to the next, which is still at once, as in the browser.

**A fault since stage 0, found by the shoes.** Road surfaces are drawn up to 0.9 m nearer than they are, so that they win over the ground under them. The browser puts the ground's true depth back afterwards; Godot doesn't, so the road hid the lowest 10 to 30 cm of all that stood on it, tyres and posts too. The amount shrinks towards the camera now, within 30 m, and hides about 5 cm at most.

**Cost** in the cloud, F9's route in Node at the far view distance: 0.8 ms a step on average, 0.5 in the middle, 99 in 100 within 5.5. Giving those far off a new pose only every other step saved nothing and was taken out again.

**Checked:** nothing drawn twice or missing (`check-wreck`), no lamp jumps, the same world, the packaged game's own check at the far distance; pictures of walking, running, getting in, the open door, getting out, day and night.

**Not checked:** how the walk looks in motion; frame times and memory on a graphics card; the parachute and getting into an aircraft; more than one place for ground that might come through the road on a slope.

**The owner likes the figures** (2026-12-30), so nothing of them is changed.

### Step 3: everybody else (2026-12-30)

`host/check-people.mjs` drives F9's route and notes whoever appears, vanishes or changes at once in plain view. Before: every driver appeared at 60 m (120 at the far view distance), and each change of detail, at 8 and 36 m (16 and 72), was sudden. People on foot were in order: the rules put them behind you or behind a building.

- **Drivers** come softly between 48 and 59 m.
- **Levels of detail** give way over the last eighth of the distance, each with its part of the screen door (`__person`). Whoever is in between is drawn twice; that is few people.
- **After:** none within 150 m, at either view distance. Further off a walker sometimes comes round a corner that the check sees too coarsely (one at 222 m). Cars the test drive has rammed are left out: a rolled car hides its driver until it stands again.

### Step 4: insides (2026-12-30)

![A store by night and a warehouse, the browser on the left; then Godot alone: a house, a flat, a diner, a bank](pictures/stage-3-step-4.jpg)

**The room is recorded once** when you go in (`__room` in `frame.js`), in three meshes: what is low, what stands and hangs, tall furniture. It stands 3 km above its house, so nothing of the town is taken away for it; the town just isn't drawn.

**What would hide you is cut in the shader,** pixel by pixel, narrow beside you and wider towards the eye, so it moves along with you. The browser cuts walls in pieces of 1 m, at once. Tall furniture in the way grows thin. In the lamps' shadows everything stands whole.

**Light:** each ceiling lamp is one of Godot's own, with shadows, 20 at most. No sun, sky or rain; windows show the day or the night. Everybody is drawn at the closest level.

**Different from the browser:** the camera is 90 m away and not 300, for a little perspective. Nobody holds an umbrella up indoors when it rains outside.

**Checked:** `host/check-rooms.mjs` goes into every kind of inside, walks, and comes out again: 17 of the 19 kinds exist in the starting town, all are there and gone again, and the town stays loaded. Going in takes at most 24 ms here, the longest step after it 38. A greenhouse and a car showroom weren't found, so they are untried.

**Not checked:** how the cut looks while you walk, and what 20 lamps with shadows cost a graphics card (the city isn't drawn then, so there should be room). The story's own rooms come with stage 6.

**Still missing in rooms:** the line of text that says how to leave (step 5). Until then: walk out over the green arrow.

### Step 5: the round through the vehicles, messages, gamepad (2026-12-30)

![Seats, getting in, flying, a parachute, a tow, soft smoke; below, the interceptor by day and night with the browser on the left](pictures/stage-3-step-5.jpg)

`host/check-vehicles.mjs` puts each of the seven road types and four aircraft on a runway, gets in, drives or flies, looks from behind and from the seat, gets out or bails out at 90 m and lands under the parachute. Then it breaks a car, calls the tow truck and waits until the workshop has mended it, and last it walks, gets in and drives with the gamepad. **All of it goes.** `--shots=folder --part=vehicles --kinds=heli,bus` takes the pictures (`--night`, `--hurt`).

**Found and cured:**

1. **Menus nobody sees.** J, N, Tab, the gamepad's Menu and D-pad up, and E at a station opened the browser's menus, map or pause, which aren't drawn yet, and the game took no more input. They do nothing until stage 4; at a station it says there are no trains to board yet.
2. **What turns or glows on an aircraft** (the blur of propeller and rotor, the interceptor's field and wake) was drawn only when some layer of the town was made again, and then into that layer. It goes with each step now.
3. **The grey wall at the aeroplane** was a floodlight mast half a metre before the camera, which knows buildings but no masts; the browser has the same. Seen from behind, posts, signs and vehicles within 2.2 m of the camera are thin now (`too_close` in `light.gdshaderinc`). From a seat nothing changes.
4. **Smoke of tyres and engines** was hard octagons. It is soft, like the chimneys', and lamps light it.
5. **The apron's floodlights** painted a flat patch with a hard edge. They are real lights now, in the table with the street lamps.
6. **Coloured lamps** turned whitish, tail lights pink. They keep their colour.

**The game's messages** stand at the bottom of the picture and fade out.

**The camera on foot looking steeply down at a door** (section 2) is the browser's: the same code gives way before the wall and goes up. Left as it is.

**Not checked:** a gamepad in the hand (only its signals were fed in), how the aircraft feel to fly, the smoke under lamps as a picture, and the hook on the car close up.

### Step 6: the whole of it together (2026-12-30)

**The walk: F2, or `--walk=600`.** Ten minutes on foot through the middle of town by itself, the first half at midday, the second in the rain at 11 pm, running now and then, five times into a building for 20 seconds. It presses the keys, so it meets real walls, posts and traffic; when it is stuck for 2.5 seconds it is put back on its way. The report (`walk-*.txt`) is like the journey's.

**Measured in the cloud, without a picture** (only steps and memory count), far, `high`; the game's step in ms:

| | Middle | 99 in 100 | Longest | Over 50 ms | Memory at most |
| --- | --- | --- | --- | --- | --- |
| Walk: street, midday | 8.5 | 22.2 | 121 * | 4 | 2.0 GB |
| Walk: inside, day | 4.2 | 13.2 | 37 | 0 | |
| Walk: street, rain, night | 10.5 | 26.4 | 224 * | 6 | 2.1 GB |
| Walk: inside, night | 4.6 | 12.2 | 31 | 0 | 1.9 GB |
| F9 in the rain | 18.3 | 49.6 | 130 | not noted | 2.3 GB |
| F4, motorway | 5.6 | 25.2 | 103 | 20 | 2.3 GB |
| F4, to the city | 14.2 | 51.4 | 88 | 7 | 2.0 GB |
| F4, city by night | 10.4 | 23.8 | 77 | 2 | 2.2 GB |
| F4, flight | 10.7 | 37.0 | 108 | 53 | 2.1 GB |

\* The walk's own search for a building to go into, all in one step. It is spread out now: in a walk of 5 minutes after that the longest was 72 ms, 4 over 50.

3.8 km were walked, 5 buildings entered, 7 times put back on the way, never run over. Nothing failed in the 45 minutes.

**F9 was slower than before stage 3 (18.3 against 13 to 14 in the middle): the machine's doing.** The build from before stage 3 and this one, in turn, twice each, the same drive in Node: 18.0 and 17.3 ms before, 17.9 and 18.1 now. People take 0.5 ms of a step; nothing else has become dearer.

**So stage 3 is built.** Open until the owner has measured: frames, the card's time and memory with people, rooms and their lamps. On the owner's machine the last drive before stage 3 took 3.8 of 4 GB.
