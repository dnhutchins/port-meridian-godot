# Port Meridian for Godot

A planned move of [Port Meridian](https://github.com/dnhutchins/port-meridian), a procedurally generated open world with a cyberpunk blackout story, from the browser to a desktop game in Godot.

![Stage 0: the car park, the city from the air, a street by day and night](docs/pictures/stage-0.jpg)

So far there is **Free Roam**, on Linux: the world, traffic, people, insides, vehicles and aircraft, trains, the map, the journal, title, pause, settings, saves, sound and the radio. The story isn't there yet. To play the whole game today, use the browser game.

## Run it

**[Download version 0.1 for Linux](https://github.com/dnhutchins/port-meridian-godot/releases/tag/v0.1)**, unpack it and start it. (The newest state is **port-meridian-linux** in the newest green run on the [Actions page](https://github.com/dnhutchins/port-meridian-godot/actions), for who is signed in to GitHub.) Nothing else has to be installed; it wants a graphics card with Vulkan and a Linux of 2022 or later. [`HOW-TO-PLAY.txt`](release/HOW-TO-PLAY.txt) lies in the folder, `add-to-menu.sh` puts the game into the desktop's menu.

```bash
tar -xzf port-meridian-*-linux.tar.gz && ./port-meridian-*/port-meridian.x86_64
```

From a checkout, with Node 22, the .NET SDK 10 and Godot 4.8 (.NET):

```bash
GODOT=/path/to/godot ./run.sh
```

The radio's music isn't in the repository. `node host/music.mjs godot/data/music` fetches it (18 pieces, all CC0); without it the radio stays silent.

| Key | |
| --- | --- |
| W A S D, mouse, E, Space | as in the browser game; E also opens doors, and held in the air it bails out; V changes the view; a gamepad works too |
| J | the journal: your garage, and every one-key action; at a station's ticket machine E opens the departures, and by your train boards it |
| N or Tab | the map: drag, wheel, click a place, double-click for a route, right-click for a pin |
| F1 | the HUD, on or off |
| F3 | the lines for testers: frame and step times. While they show, so do these keys work: |
| F2 | the walk: 10 minutes on foot by itself through the middle of town, by day and in rain at night, in and out of five buildings, then the numbers, also written to a file |
| F4 | the long journey: 100 km of motorway, a city by night, back by air (25 minutes), then the numbers, also written to a file |
| F9 | the test drive: 3 minutes by itself, then the numbers, also written to a file |
| F6, F7, F8, F10 | rain; the wet street's reflections; how light comes back from walls; day or night |
| Esc | the pause: settings, all the keys, back to the title, quit |
| F5, F11 | the picture's quality, full screen |

`port-meridian.x86_64 -- --compare` takes pictures of 32 scenes and puts each beside the browser game's (stage 1). `--look=neon` gives the city the Blackout's colours. The picture has four levels of quality: the graphics card's name chooses, F5 changes it, `--quality=low` (medium, high, best) sets it for one start. `--costs` measures what each part of the picture costs your card.

### Saves

Kept are your money, garage and statistics, and the last city you played; as in the browser, Free Roam doesn't remember where you stood. They lie in `~/.local/share/port-meridian/saves`, the settings beside that folder.

**From the browser's game:** press SAVES FROM THE BROWSER on the title. It puts a line on your clipboard; in the browser's game press F12, choose Console, paste it. It saves a file, `port-meridian-saves.json`: drop that onto the game's window while the title is open. What you had is copied into a folder beside your saves first.

Options go after `--`: `--far` or `--normal` (the view distance; without either the game chooses by your graphics card), `--seed=name`, `--fps`.

The plan is [`docs/GODOT-PLAN.md`](docs/GODOT-PLAN.md); how this stage works and what was measured, [`docs/STAGE-0-DESIGN.md`](docs/STAGE-0-DESIGN.md).

## Licence

[MIT](LICENSE): use it, change it, share it, as long as the copyright line and the licence go with it. That covers everything here that was made for the game, with its vehicle and people models and the copy of the browser game in `game/`. Parts by others keep their own: the fonts in `godot/fonts/` (SIL Open Font Licence, [`LICENSES.txt`](godot/fonts/LICENSES.txt)), the radio's music (CC0, [`SOUNDTRACK_LICENSES.md`](game/SOUNDTRACK_LICENSES.md); not in the repository), and Godot, .NET, ClearScript and V8, whose texts are in the package's folder `LICENCES`.
