# Stage 3: everything that moves

Written 2026-12-30, against v25.18 of the browser game. Status: **proposed, waiting for the owner's decisions (section 6).** Work starts when stage 2 is accepted.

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
   - The bones are blended between two steps, as vehicles are, so that people move as smoothly as the picture.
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

## 6. For the owner to decide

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
