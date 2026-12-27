# Stage 1: the street

Status: **proposed 2026-12-27; nothing of it is built.** Stage 0's pictures show the city in rough light and materials. This stage finishes one place to the standard the whole game is to have, so that the owner can say whether Godot's city is worth moving for.

## 1. What decides it

`GODOT-PLAN.md`: *go on only if the owner, looking at the same places side by side, prefers it.* Two things follow:

- **The comparison comes first**, before any improvement: the browser game and Godot from the same camera, at the same hour, in the same weather, next to each other. Without it nobody can say what a change was worth.
- **Better, not the same.** Matching the browser's look would cost as much and win nothing.

## 2. The place

Downtown Port Meridian, seed `harbor-falcon-42`: the avenue of stage 0's street pictures, with the blocks on both sides, one crossing with signals, a shopping parade, a square with trees, and the elevated expressway where it passes. All of it is in the first few hundred metres of the F9 route.

Eight cameras: four at eye height along the street, one from a car, one looking up at the towers, one from a roof, one from the air. Each at noon, at dusk, at 23:00, and at 23:00 in rain: 32 pairs. The gritty city's look for all of them, the Blackout's neon for the night ones.

## 3. What is made

| | Now, in stage 0 | At the end of stage 1 |
| --- | --- | --- |
| **Walls** | flat windows, one gloss for all | windows set back in the wall, with sills and reveals; the brick courses, siding and grain the browser has close up |
| **Windows at night** | one flat colour | rooms behind the glass, with depth, blinds and furniture; blue televisions; dark ones still mirror the street |
| **Glass by day** | dull | mirrors the sky and the street (screen-space reflections, and one probe a block) |
| **Lamps** | light, no shadows | the nearest few cast shadows; a glow round each head; cones of light in mist and rain |
| **Indirect light** | an even grey from above | light that bounces: the sunny side of a street lights the shady side. Tried two ways: SDFGI, and cheaper screen-space (SSIL) |
| **Sky** | two colours and a sun | clouds that move, a sun that yellows, a night with the city's glow on the clouds |
| **Air** | plain distance fog | a haze that takes the light, thicker low down and over water |
| **Rain** | none | falling rain, wet roads that mirror lamps and signs, puddles in the hollows, drops on the glass of the car |
| **Signs** | painted, evenly lit | tubes and boxes that light the wall and the pavement round them |
| **Road and pavement** | the 256 by 256 materials | the same materials at 1024, made by the same recipes at a higher size, with real height |
| **Trees** | solid lumps | trunks, branches and leaf cards that move a little |

The game's own shapes stay: the same buildings, kerbs, lamps and props.

**Not in it:** people, trains, insides, the rest of the world (stage 2 and 3). They would show in the comparison, so the browser's people are hidden in its pictures.

## 4. Order of work

| Step | Done when |
| --- | --- |
| 1. The comparison: `host/compare.mjs` takes the browser's pictures and Godot's and puts each pair on one page | 32 pairs of stage 0 as it is |
| 2. Light: sun, sky, clouds, haze, bounced light, exposure | the noon and dusk pairs; **the owner's first look** |
| 3. Walls, windows, rooms, glass | the noon and night pairs |
| 4. Lamps, signs, neon, both looks | the night pairs |
| 5. Rain and wet | the rain pairs |
| 6. Road, pavement and trees close up | the four street cameras |
| 7. Settings for slower cards, and the drive again | F9 passes at the settings the pictures were taken with |

A look after step 2 is worth more than one at the end: light is most of the difference, and if it doesn't convince, the rest won't.

## 5. What it may cost

On the RTX 3080 Ti at 2560 by 1440, the F9 drive stays within stage 0's limits with everything on: 99 frames in 100 within 16.7 ms, none over 33. Each part above can be turned off by itself, so what each costs is known.

## 6. What could go wrong

- **It can't be judged from a cloud session.** Without a graphics card SDFGI, reflections and volumetric haze are slow or missing there. Pictures from the cloud show that something works, not how it looks. The owner has to take the real ones: one command makes the whole page.
- **The city is made of big flat faces**, and good light shows that. If walls look like cardboard after step 3, the answer is real sills and cornices near the camera, which is a stage 2 cost to be known now.
- **Rooms behind windows** are drawn with a trick (a box worked out per pixel). At a steep angle in a big window it can be seen through.
- **SDFGI and a moving world:** it is worked out anew whenever chunks arrive, and may shimmer at speed. SSIL is the way back.

## 7. For the owner

1. **Which is the look to judge by first:** the gritty city or the neon? Assumed: the gritty city, as Free Roam has it.
2. **The least powerful machine** it must run on? Decides how much of the above needs a cheaper version. Assumed until said otherwise: a GTX 1660 at 1920 by 1080, 60 frames a second, with the dear parts off.
3. **Start?** It should wait for the F9 numbers and for how the coupe feels (stage 0's gate). The game still stops for up to half a second now and then on the cloud machine; if it does on the owner's too, that comes before the street.
