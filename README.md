# Port Meridian for Godot

A planned move of [Port Meridian](https://github.com/dnhutchins/port-meridian), a procedurally generated open world with a cyberpunk blackout story, from the browser to a desktop game in Godot.

![Stage 0: the car park, the city from the air, a street by day and night](docs/pictures/stage-0.jpg)

So far this is **stage 0, the proof**: Free Roam in Godot, on Linux. The world, traffic, vehicles, day and night are there. People, sound, the HUD, map, menus, saves and the story aren't. To play the whole game today, use the browser game.

## Run it

Take **port-meridian-linux** from the newest green run on the [Actions page](https://github.com/dnhutchins/port-meridian-godot/actions), unpack it and start it. Nothing else has to be installed; it wants a graphics card with Vulkan.

```bash
unzip port-meridian-linux.zip && tar -xzf port-meridian-linux.tar.gz && ./port-meridian/port-meridian.x86_64
```

From a checkout, with Node 22, the .NET SDK 10 and Godot 4.8 (.NET):

```bash
GODOT=/path/to/godot ./run.sh
```

| Key | |
| --- | --- |
| W A S D, mouse, E, Space | as in the browser game; E also opens doors, and held in the air it bails out; V changes the view; a gamepad works too |
| J | the journal: your garage, and every one-key action; at a station's ticket machine E opens the departures, and by your train boards it |
| N or Tab | the map: drag, wheel, click a place, double-click for a route, right-click for a pin |
| F1 | the HUD, on or off |
| F3 | the lines for testers: frame and step times (hidden until asked for) |
| F2 | the walk: 10 minutes on foot by itself through the middle of town, by day and in rain at night, in and out of five buildings, then the numbers, also written to a file |
| F4 | the long journey: 100 km of motorway, a city by night, back by air (25 minutes), then the numbers, also written to a file |
| F9 | the test drive: 3 minutes by itself, then the numbers, also written to a file |
| F10, F11, Esc | day or night, full screen, let the mouse go (again: quit) |

`port-meridian.x86_64 -- --compare` takes pictures of 32 scenes and puts each beside the browser game's (stage 1). `--look=neon` gives the city the Blackout's colours. The picture has four levels of quality: the graphics card's name chooses, F5 changes it, `--quality=low` (medium, high, best) sets it for one start. `--costs` measures what each part of the picture costs your card.

In the game, F6 makes it rain, F7 turns the wet street's reflections off and on, and F8 changes how light comes back from walls.

Options go after `--`: `--far` or `--normal` (the view distance; without either the game chooses by your graphics card), `--seed=name`, `--fps`.

The plan is [`docs/GODOT-PLAN.md`](docs/GODOT-PLAN.md); how this stage works and what was measured, [`docs/STAGE-0-DESIGN.md`](docs/STAGE-0-DESIGN.md).
