# Stage 1: the street

Status: **begun 2026-12-27 on the owner's word; all seven steps are built** (section 8); the measuring on the owner's card is still to come; the owner saw the light on 2026-12-27 and chose to go on, with `screen`. Stage 0's pictures show the city in rough light and materials. This stage finishes one place to the standard the whole game is to have, so that the owner can say whether Godot's city is worth moving for.

## 1. What decides it

`GODOT-PLAN.md`: *go on only if the owner, looking at the same places side by side, prefers it.* Two things follow:

- **The comparison comes first**, before any improvement: the browser game and Godot from the same camera, at the same hour, in the same weather, next to each other. Without it nobody can say what a change was worth.
- **Better, not the same.** Matching the browser's look would cost as much and win nothing.

## 2. The place

Downtown Port Meridian, seed `harbor-falcon-42`: the avenue of stage 0's street pictures, with the blocks on both sides, one crossing with signals, a shopping parade, a square with trees, and the elevated expressway where it passes. All of it is in the first few hundred metres of the F9 route.

Eight cameras (`host/src/places.js`): four at eye height (a crossing, a street, City Hall's square, its shops), one from a car, one looking up at the towers, one from a roof, one from the air with the expressway in it. Each at noon, at dusk (17:40), at 23:00, and at 23:00 in rain: 32 pairs, in the gritty city's look. The Blackout's neon joins for the night ones in step 4.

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
| 1. The comparison: `host/compare.mjs` takes the browser's pictures, which are kept in `compare/browser/`; the game with `--compare` takes Godot's and puts each pair on a sheet, one sheet an hour | 32 pairs of stage 0 as it is |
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
3. **Start?** Decided 2026-12-27: yes, with stage 0's last long steps still open (`STAGE-0-DESIGN.md`, section 8).

## 8. As built

**Step 1, the comparison.** `port-meridian.x86_64 -- --compare` puts everything in a folder of its own beside the drive reports: each picture, and four sheets (noon, dusk, night, rain) with the browser game on the left, then Godot twice, with light that comes back worked out in two ways. No browser is needed: its pictures come with the build, because they hardly depend on the machine. `--places=`, `--hours=`, `--ways=` and `--size=` take only some.

- Same world, place, hour, weather and view distance (far, if the card gets it) on both sides. Moving cars and people are sent away in both; the player stands behind the camera, since the browser's rain falls round the player.
- The two can differ in what depends on the moment: which traffic light is green, litter, where a bus is.

**Step 2, the light.**

| | |
| --- | --- |
| Sun | its colour is what is left of it after the air it comes through: near white at noon, orange when low. It was a tint |
| Sky | the game's own colours for the hour and the weather, worked out in light; brighter and warmer toward a low sun, violet away from it; clouds that move, shade themselves and thicken with the weather; moon, stars, a town's glow |
| Haze | takes the sky's colour in its direction |
| Exposure | a film curve (AgX) with an exposure for the hour, so the sun can be many times as bright as the shade |
| Light that comes back | three ways, F8 changes between them in the game: `plain` (worked out from the way a wall faces; costs nothing), `screen` (that and SSIL; **the default**), `field` (SDFGI) |

- SDFGI needs every wall; the walls that face away from the camera, which the world's shader leaves out, are kept for it.
- Low sun made waves of the road's bumps, which were made for a high one: they are flattened as it goes down.
- **Found by the comparison:** big entrances (doors, steps, canopy) and signs on roofs weren't drawn; they are since step 3.
- **Still missing:** the mountains on the horizon and the glow over a town seen from outside, both part of the browser's hand-drawn sky (8-air).
- Windows, lamps, wet roads and falling rain are as they were in stage 0 (steps 3 to 5). In the night and rain pairs only the light is new.

**The first look, on the owner's machine** (RTX 3080 Ti, 2026-12-27). The owner's four sheets, as read by Claude; **the owner then chose to go on to the walls:**

- `field` (SDFGI) is too dark by day: at noon the shaded street in 5-car is nearly black. At night it is the better one: lamps light the walls round them.
- `screen` holds up by day; at night its walls away from the lamps are black.
- In both, lit shop windows burn out at dusk and night (4-shops), and at dusk many panes look lit where the sun is only reflected (6-towers, 7-roof).
- Litter that the browser shows at 1-crossing is missing from Godot's pictures; it was there in the cloud's. Not looked into.

**The F9 drive with the new light** (1280 by 720, far, `screen`, held to 60 a second): 10,769 frames, middle 16.7 ms, 99 in 100 within 18.1, longest 29.2. 17 frames took over 20 ms and none over 33. Game steps: middle 8.7 ms, 99 in 100 within 25.5, longest 127, 7 over 50 ms.

- **With the frame rate held to 60, "99 in 100 within 16.7 ms" can hardly be met:** frames spread a little to both sides of 16.7. Limits for the picture should be read from a drive with `--fps`.
- **What the light costs is still not known:** the rate was held, and the window was small.
- The 114 ms frame of the drive before didn't come back. Its cause is still unknown.

**Not checked:** the cost at full size; SDFGI while driving, where it may miss what arrives after it has looked.

**Step 3, walls and windows** (begun 2026-12-27 on the owner's word, with `screen` as the light that comes back):

- **Glass** reflects the sky, and low in a street the buildings opposite, by a skyline worked out from the window's height: cheaper than a probe a block, and right where there is nothing on the screen to reflect. Each pane is tilted a hair. Screen-space reflections wait for the wet roads (step 5), where they are worth their cost.
- **Rooms** behind it are worked out per pixel (`wall.gdshaderinc`): a box a bay wide and a floor high, its walls, floor, ceiling lights, something standing in it. Lit ones shine in the building's tones; dark ones are lit by what daylight comes in; now and then a television. Further off they fade into one colour.
- **The near walls' recesses and sills** come from the game's own mesh, for the lowest floors within 70 m (140 at the far view distance). Brick courses and siding laps are drawn at true size, as the browser does.
- **Doors, porches, hanging signs, graffiti and roof signs** are a layer of their own (`frame.js`), made again when it gets dark or light.
- **Towers' red warning lights** near you blink again; they are sent each step.
- **Cost to the game's thread:** none to speak of. The F9 drive here, far, one run: 15.2 ms a step in the middle, 99 in 100 within 40.4, longest 145 (15.6, 43.8 and 142 before the walls). What it costs the graphics card isn't known.
- **Different from the plan:** no reflection probes and no screen-space reflections yet, as said above. What a window mirrors low in a street is a made-up street, not the one that is there.
- **Different from the browser:** which of a tower's windows are lit; the two columns of a room now go on and off together.

**Step 4, lamps, signs and the neon** (2026-12-27; the owner saw lamps "pop in too close like popcorn", which the browser had cured in v25.12 and v25.13):

- **Why they popped here and not there.** Godot was given the nearest 128 lamps, and the next one was out: it went out long before the game's own soft fade (200 to 240 m at the far view distance). And past its real lights the browser paints pools of light on the ground out to 600 m, which were left out here.
- **Lights that stand still are a table now** (`Lamps.cs`, `light.gdshaderinc`): street lamps, expressway masts, tunnel lights. Every square of 16 m knows the eight that matter there, and each surface looks them up, out to 760 m (380 at the normal view distance). There is no limit to run into (about 2,000 were in the list downtown, of 4,096). Each comes in over the last fifth of its way, and the list reaches 80 m further than that.
- **The nearest six are Godot's as well, with shadows,** and the table gives only what those leave, so one becomes the other without a step.
- **Shops, entrances and roof signs** light what is round them. Lamp heads glow, more in rain and fog, and have a cone of light under them there.
- **The Blackout's look:** `--look=neon`, with pictures of its own (`compare/browser/*-neon*.jpg`; `LOOK=neon node host/compare.mjs`). At night the shade has the colour of the sky, so that it is violet there and no longer black here.
- **Measured** over the F9 drive, its night half, far view: lamps whose light changed by a tenth or more in one step, before: 4,069 (1,576 by half or more); now: none. `host/check-lamps.mjs` checks it on GitHub; with the list's extra reach taken away it finds 2,138 and fails.
- **Found on the way:** since v25.15 the F9 car could catch fire and end the drive standing still. It can't be damaged now.
- **Not there:** lamps' light has no highlight on glossy things yet (wet roads, step 5). Only the nearest six cast shadows: further off, light goes through walls.
- **Cost to the game's thread:** none to speak of: one F9 drive here, far, 14.4 ms a step in the middle, 99 in 100 within 38.1, longest 155, 28 over 50 ms. Godot's frames over 12 ms are as rare by night as by day (23 and 29 of 13,000 each). One frame of 69 ms by night isn't explained, like the one of 114 ms in stage 0. What it costs the graphics card isn't known.

**Step 5, rain and wet** (2026-12-28, on the owner's word):

- **The street** (`wet.gdshaderinc`, `world.gdshaderinc`): wet things are darker and smoother, a film of water lies over the grain, and puddles over flat hard ground, with rings where drops fall within 26 m. Grass soaks most of it up. Where the puddles lie is worked out from the place, so they stay put, but they are not the browser's puddles.
- **What it mirrors:** windows, signs and cars by Godot's screen-space reflections, on only while it is wet (F7 turns them off, to see what they cost). Street lamps by a picture of each, stood on its head under the ground and drawn long (`streak.gdshaderinc`): screen-space has no lamp that is above the top of the picture, and most are. A lamp hidden by a house on the screen isn't mirrored.
- **Lamps and signs give highlights** on whatever is smooth, wet or not.
- **Falling rain** (`Rain.cs`): 9,000 streaks in a box round the camera, moved by the graphics card, lit by the lamps they pass, leaning with the wind and with your speed.
- **Drops on the windscreen** from the driver's seat, running down, or up at speed. There are no wipers.
- **F6** makes it rain or stop.
- **Not there:** rain falls through awnings, bridges and roofs you stand under (not in tunnels, where it stops as in the browser). No splashes above the ground.
- **Found on the way: C#'s own clearing of memory stopped the picture.** The drive report now says what each long frame was doing, and in 9 of 11 it was that. C# made 4.7 GB of short-lived objects in a one-minute drive (buffers for each mesh; two for the loose triangles thrown away every step). They are lent and given back now, Godot's copies are let go by hand, and C# is told to sweep after every 3 MB (`Main.Sweep`, `PM_SWEEP`), when it is quick: left alone it swept three times and stood still for up to a quarter of a second.

  | F9 in one minute (three times the usual speed), far, nothing drawn, one run each | Before | Now |
  | --- | --- | --- |
  | The longest frame | 25 ms | 14 ms |
  | Made by C# | 4.7 GB | 0.5 GB |
  | Memory in all | 2.6 GB | 2.3 GB |

  Over the usual three minutes, in rain: frames over 24 ms, 11 before and 2 now; the longest 46 and 34 ms. **This may be what the owner's 114 ms frame was;** that isn't proven.
- **Rain's cost to the game's thread:** none to speak of (15.3 ms a step in the middle). To the graphics card: not known; `--drive=180 --rain` measures it.

**What steps 2 to 5 cost, on the owner's machine** (RTX 3080 Ti, Ryzen 9 5950X, 3840 by 1528, far, `screen`, frame rate not held, 2026-12-27, one run each):

| | Dry | Rain | Limit |
| --- | --- | --- | --- |
| Frames a second | 106 | 84 | |
| Frame, middle | 9.3 ms | 11.5 ms | |
| 99 frames in 100 | 13.7 ms | **18.8 ms: fails** | 16.7 |
| The longest frame | 21.6 ms | 21.9 ms | 33 |
| Game step, middle | 9.2 ms | 9.7 ms | |
| 99 game steps in 100 | **27.5 ms: fails** | **26.4 ms: fails** | 16.7 |
| The longest game step | **103 ms: fails** | **114 ms: fails** | 50 |
| Game steps over 50 ms | **9: fails** | **5: fails** | 0 |
| Memory | **4.4 GB: fails** | 3.9 GB | 4 GB |

- **The picture passes in the dry, for the first time,** with about 60% more pixels than the 2560 by 1440 the limits were set for. Rain adds about 2 ms in the middle and misses for 1 frame in 100; at 2560 by 1440 it hasn't been measured.
- **No frame over 24 ms in either.** The 114 ms frame hasn't come back.
- **The long game steps are the oldest open fault,** and are not the picture's: the longest are all making the world (58 to 83 ms of it in those over 65 ms).
- **Memory in the dry drive is over the limit.** Why is not known; the game's own part of it is 1 GB.

**Step 6, ground and trees close up** (begun 2026-12-27 on the owner's word):

- **Ground:** asphalt, concrete, paving, tiles, grass and gravel at 1024 by 1024, by the game's own recipes (`host/ground.mjs` and `ground.py` make them, by hand; `godot/ground/*.webp`, under 2 MB, are what the game reads). Close by, the browser's fine grain goes over them.
- **Trees** (`Trees.cs`, `tree.gdshaderinc`): three broadleaves and two conifers are grown at the start, with a trunk, limbs and sprays of leaves on cards. They stand where the game has its trees, at its sizes and in its leaf colours, but each isn't the very tree the browser grows there.
- **Three levels of detail,** and which one draws a pixel is a screen door by distance, so that no tree is swapped for another at once. A tile of 160 m switches on only the levels that some tree in it is at.
- **They sway** with the game's wind.
- **Tufts, flowers, stones and bushes** in the grass are drawn, out to 62 m.
- **Kept in tiles** (`__tileFrame` in `frame.js`): the grass, the entrances with what hangs over the shops (180 m at the far view distance), and the signs on roofs (300 m). A tile is made once, one a step, before it is near enough to be seen, and fades in. Until now entrances and signs came all at once, at 140 and 320 m.
- **`--shots=folder --part=trees`** takes a broadleaf, a conifer and a wood close up.
- **Not there:** bushes and hedges are still lumps, and litter still comes without a fade.
- **Cost to the game's thread:** the first way, all the grass and doors made again as you go, cost 28 steps over 50 ms in the F9 drive here; with tiles it is 18 (20 before this step), 99 in 100 within 36 ms, the longest 97. No frame but one over 24 ms (24.3). What lamps and shops need of a town is worked out in spare time when it comes, not at nightfall. What the trees cost the graphics card isn't known.

**Step 7, quality** (2026-12-28, on the owner's word):

- **Four levels** (`Quality.cs`): low, medium, high, best. The card's name chooses (low: chips in the processor and old cards; high: the strong ones; medium: the rest and any unknown one), `--quality=` or F5 overrides, and F5's choice is kept (`user://quality.txt`). They change at once; only how far you see waits for the next start (normal at low and medium, unless `--far`).
- **`best` is the picture as it was until now;** `high` differs only in the wet street's reflections, drawn at half size. Pictures (`--compare`, `--shots`) are taken at `best`.
- **`--costs`** measures what each part costs a card, by turning it off alone, at four places: noon, night, rain and a wood; and what each level comes to. Its table goes beside the drive reports.
- **The card's own time** is in F3 and in the drive report.
- **The levels are guesses until `--costs` has run on a real card.** Medium is meant for a GTX 1660 at 1920 by 1080, and nobody has tried it on one.
