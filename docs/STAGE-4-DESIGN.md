# Stage 4: Free Roam, released

Written 2026-12-31, against v25.18 of the browser game. Status: **agreed by the owner on 2026-12-31 with the recommendations; steps 1 to 6 are built, and the owner accepted version 0.1 for Linux on 2027-01-01. Step 7, Windows, is next.** The licence (question 5) is MIT, decided on 2026-12-31. The release at its end waits for stages 2 and 3 to be accepted on the owner's machine.

## 1. In short

- **At the end of this stage Godot becomes the real game.** Until now it was a city to look at and drive in. What is missing is everything round it: title, HUD, map, journal, garage, sound, radio, settings, saves, and a package somebody else can start.
- **The browser's own code goes on running the screens.** HUD, journal, map and pause run in the Godot version today; they write into stand-ins that throw it away. Godot gets to show what they write.
- **The same for sound.** All effects are made live from tones and noise, 211 lines. Godot plays the part of the browser's sound machine.
- **Trains** can be ridden once the departures board is there (moved here from stage 3).
- **Windows** is the least certain part and comes last, apart from the rest.

## 2. What there is now

The browser's screens, which are the model: title, HUD, map; journal, garage, pause.

![The browser's six screens](pictures/stage-4-browser.jpg)

| | In the Godot version now | How it was found |
| --- | --- | --- |
| Title, choosing a city | none: it starts at once, always in the same city; another only with `--seed=` | seen |
| HUD: place, clock, weather, cash, speed, what E does | worked out every step, not shown | read in the code |
| Radar | not drawn | read in the code |
| Map, GPS, pins | shut off in stage 3 (opened unseen, it held the game); Q sets a pin nobody sees | read in the code |
| Journal, garage, quick page, departures, pause | shut off likewise | read in the code |
| The game's messages | shown since stage 3 | seen |
| Marks in the picture: the GPS's ribbon on the road, target marker, workshop signs, speed lines, countdown | missing | read in the code |
| Sound and radio | **none at all** | read in the code |
| Saves | **nothing is kept**: they go into memory and end with the game | read in the code |
| Settings | F5 for quality is kept; view distance follows it; weather only F6 | seen |
| Package | Linux, a folder of about 0.3 GB unpacked, for testers | built on every push |

**Measured for the design** (cloud machine, in Node):

| | Drawing calls | Time to work them out |
| --- | --- | --- |
| The radar, each time | 1,850 | 0.2 ms |
| The radar where it is new | 16,000 | 12.6 ms |
| The big map, each time | 24,800 | 2.2 ms |
| The big map the first time | 26,200 | 55 ms |

So handing the calls over to Godot is cheap, except for the first time in a new place, which has to be spread out.

## 3. What is made

1. **HUD:** the panel with place, clock, weather and cash; the radar; speed, vehicle and radio; the objective line; the GPS bar; messages. The same arrangement as in the browser, without the phone's parts. It grows with the size of the screen, and can be turned off. The lines for testers (F3 and the row of keys) go behind F3.
2. **Marks in the picture:** the GPS's ribbon on the road, the target marker, workshop signs, speed lines, countdown, and what the aircraft show in first person.
3. **The map:** drag, zoom, the list of places and their kinds, routes, pins; by mouse and by gamepad.
4. **Journal:** garage (deliver, buy, respray, wheels), quick page, departures board. **Riding a train** with its camera.
5. **Title and pause:** play, continue, city seed, a random city, the city of the day, back to the title, quit. Only Free Roam to choose until stage 5.
6. **Settings:** quality, view distance, full screen, held to the screen's rate or not, volumes (all, effects, radio), mouse speed, weather, how built-up the city is, HUD off. All kept.
7. **Saves as files,** one for each city as in the browser, written so that a crash leaves the last good one. **Bringing a browser save over:** see question 3.
8. **Sound:** engines, tyres, crashes, horn, sirens, rain, wind, thunder, rotor, fire, the echo in tunnels. `sfx.js` runs unchanged; Godot does its six kinds of building block (tones, noise, filters, loudness, left and right, echo).
9. **Radio:** three stations, 18 pieces, crossfades, preset keys.
10. **The release:** an icon, a version number of its own (`GODOT 0.1`, beside the rules' v25.18), the licences of everything inside, a first start that chooses the quality, a page on how to play.

**Not in it:** The Blackout, Cops & Robbers, the phone and touch, share links (a city's seed is its link).

## 4. Order of work

| Step | Done when |
| --- | --- |
| 1. HUD, radar, marks in the picture | beside the browser at six moments: on foot, driving, flying, inside, with a GPS route, at a workshop; **the owner's look** |
| 2. Map | every place reached, route and pin set by mouse and by gamepad; no step over 50 ms when it opens |
| 3. Journal, departures, trains | a car bought, painted, delivered; a ride from one station to the next |
| 4. Title, pause, settings, saves | a game left and gone on with; the game killed in the middle of saving, and the last good save still there; three cities one after another without memory growing |
| 5. Sound and radio | each sound beside the browser's, by its numbers and **by the owner's ear**; an hour without a gap |
| 6. The release on Linux | somebody who has never seen it starts it from the package and plays; two hours at a stretch; **the owner accepts it** |
| 7. Windows | the same on Windows, or a clear answer why not yet |

The HUD comes first because it is always in view, and because the way it is done carries the map and the menus.

Size: 3 to 4 releases, as in the plan. A judgement, not a measurement.

### As built: step 1 (HUD, radar, marks)

- The game's own code still writes the HUD. Its texts go to Godot by the name each has in the page (`page.js`), its 2D drawing as a list of calls (`canvas.js`), played back by `Canvas.cs`. The map's tiles are drawn once each into a picture. Step 2's map will use the same way.
- The radar is drawn every second step. Marks (the objective, the workshops' names) go over as places in the world, so they stay put between steps.
- The HUD grows with the window (1280 by 720 is its own size). F1 hides it; the testers' lines are behind F3 now. Type: Inter, with Noto for signs, all under the Open Font Licence (`godot/fonts/LICENSES.txt`).
- Not there yet: the radio's rows (step 5), and what J, N, Tab and Esc open (steps 2 to 4), though the hints already name them.
- **Cost** (cloud machine): a step 0.25 ms in the middle. A new map tile, one each 2 km or so, makes a single step 8 to 16 ms longer; it isn't spread out. A frame: 0.01 ms, and 0.2 to 0.9 ms in the frames that draw the radar anew. The graphics card's share hasn't been measured.
- `check-hud` plays through the moments and reads every text and call. Pictures: `docs/pictures/stage-4-step-1.jpg`. Set beside the browser at two of the six moments (on foot, at a workshop); the other four were only looked at by themselves.
- Pictures taken in the cloud no longer draw the frames in between, which Godot did whenever something new waited for the card.

### As built: step 2 (the map)

- N or Tab opens it, those or Esc close it; the pointer is free while it is open. On a gamepad Menu opens it, until there is a pause (step 4).
- `big-map.js` runs as it is, with two patches: lakes and tiles seen for the first time are made over several steps. The mouse goes to it as the browser's did, its lists come over with their buttons (`page.js`, `shape`), `MapPage.cs` shows them. The journal, title and pause will use the same way.
- **Cost** (cloud machine): the longest step when it opens 33 ms (the limit is 50), 2 to 4 ms a step while open, nothing drawn anew while nothing moves. In Godot a drawing of it takes 2.6 ms, measured without a picture. With the picture made by the processor as well it was 14, at most 28, which says little about a machine with a graphics card.
- `check-map` works everything by mouse and gamepad on the game's side; the built game's `--check` opens it, zooms, drags, chooses, sets and clears a route with a mouse of the window's own.
- Beside the browser at three zooms: `docs/pictures/stage-4-step-2.jpg`.

### As built: step 3 (journal, departures, trains)

- J opens the journal: the garage (deliver, buy, respray, wheels) and the quick page. E at a ticket machine opens the departures; E beside the train boards it. `journal.js` runs as it is; `MenuBox.cs` shows its lines and takes the mouse.
- On a ride the camera follows the train as in the browser, and the mouse turns it. Each line has a number of its own now, so that the train you ride keeps its place between steps. The railways round the other station are laid out from the moment you have the ticket: they took 0.35 s in the step of arriving.
- **Cost** (cloud machine, built game without a picture): a ride of 21 km, 263 s: steps 6.1 ms in the middle, 99 in 100 25.5, the longest 66. In Node the same ride has single steps of 0.3 s, which are its own clearing of memory.
- `check-journal` buys, paints, changes wheels, has the car delivered, buys and gives back a ticket, rides to the next station and skips a trip, by keys, presses and gamepad.
- Of the quick page the radio and mute do nothing until step 5. Its full screen and frame timings are Godot's.
- Pictures: `docs/pictures/stage-4-step-3.jpg` (`--part=journal`, `--part=ride`, with `--hud`).

### As built: step 4 (title, pause, settings, saves)

- The page's own code runs the title and the pause, with keyboard, mouse and gamepad; `Pages.cs` draws the two cards. Esc stops the game: nothing moves, nothing is sent. The MAP button and the gamepad's Menu are as in the browser.
- **Settings:** quality, view distance (from the next start), weather, density, full screen (on at the first start), held to the screen's rate, mouse speed, HUD, size of HUD and menus. All kept. A change of density builds the city again when you go on, not at every press. Volumes come with the sound.
- **Saves** (`Store.cs`): a file for each thing the browser keeps. It is written beside the old one, brought to the disk, then takes its place; the one before stays as `.old`. By a thread of its own, so that no step waits.
- **From the browser:** a line for its console, and the file it makes dropped on the window. Views and looks don't come along, saves and weather do.
- **Not kept, as in the browser:** where you stood in Free Roam.
- **A fault of the original, cured on the way in** (`patches.mjs`, "a new city: the last one goes"): a new city in the same session kept the last one's overpasses, tunnels and expressways in the ground, unseen, its garden people, and 160 MB. The browser's game has it still.
- **Measured** (cloud): the title 0.5 s after the start, a city to choose after 11 (limit 5; the owner's machine is faster), from PLAY to the city 6 s (limit 15), a new city 11 to 13 s. Seven cities one after another: 1.6 GB, then 1.8 to 2.1, no growth. In Node 393 MB after the first and 370 after the sixth, before the cure 592 and 1,375.
- **Checked:** `check-start`; the built game started twice as a player does (`--try`), with the window's mouse and keys; killed 30 times in the middle of saving (`host/kill-saves.sh`), whole each time; `--cities`. The console line makes its file in a real Chromium. **Not checked:** a file really dropped on the window.
- Beside the browser: `docs/pictures/stage-4-step-4.jpg`.

### As built: step 5 (sound and radio)

- `sfx.js` and `radio.js` run as they are. `audio.js` takes the place of the browser's sound machine and writes down every call with its time; `Synth.cs` works them out after the same standard: tones (with only the overtones that fit), noise, three filters, loudness, left and right, delay. `Sound.cs` gives the samples to Godot and plays the radio's files through Godot's own players.
- **On a thread of its own,** 50 ms ahead. Orders are dated 25 ms ahead of what the synth has reached. With the sound card's 15 ms that is about 0.09 s from the step to the ear, by reckoning; it wasn't measured with a microphone.
- **Compared** (`host/check-sound.mjs`): 33 sounds, each by a real Chromium and by the synth with the same random numbers. 32 differ by a hundredth of their strength or less (-39 dB to -118), breaking glass by a sixteenth (-24 dB, one of its tones begins a sample off). Two quirks of Chromium are done as it does them: the pitch of a tone that begins in the middle of a block, and an echo that comes round one block later.
- **Heard in the built game** (`--hear`): engine, horn, station change with its crossfade, mute, rain, explosion, the radio going on in the pause, recorded and looked at by their frequencies.
- **The radio:** 18 pieces in three stations. The build on GitHub fetches them (`host/music.mjs`) and refuses one that isn't what it was (`music.json`). Nothing is fetched while you play. On foot it is dull and quieter, as in the browser.
- **Volumes** in the pause: all, effects, radio. In the browser only the radio had one, on the HUD.
- **Cost:** a second of effects takes 50 ms of a processor's time in the cloud, on its own thread.
- **An hour** in the cloud, against a real sound system (PulseAudio with a silent output), the car driving itself without a picture: 2 gaps, so the goal of none isn't proven yet. One came at the start, from tables made too late (cured since), one after 19 minutes while other work ran on the same four cores. After a gap the synth now keeps 10 ms more ready, up to 85. The hour hasn't been run again with both, nor on the owner's machine (`--hear=folder --seconds=3600` counts them).
- **There are no footsteps,** in the browser either.

### As built: step 6 (the release on Linux), version 0.1

- **The package,** `port-meridian-0.1-linux.tar.gz`: one folder with the game, `HOW-TO-PLAY.txt`, `add-to-menu.sh` for the desktop's menu, the icon (the browser game's) and `LICENCES`. It needs glibc 2.34 (2022) and Vulkan. The browser's comparison pictures are no longer in it.
- **The version** stands in `godot/project.godot`; with the build's commit it is in `data/version.txt`, on the title beside the city's own (v25.18), and in every report.
- **Licences** (`release/licences.sh`): Godot's own words come out of the engine, .NET's, ClearScript's and V8's from their packages, with fonts, music and models. A missing one stops the build. **The game's own is MIT** (`LICENSE`; the owner on 2026-12-31: others may change and share it).
- **For strangers:** the testers' keys (F2, F4, F6 to F10) only work while F3's lines show: a touch of F9 took the wheel out of your hands. The first start says which quality was chosen for the card. Without a Vulkan driver the game says so and ends; before, Godot would have fallen back to a way of drawing that this game can't use.
- **Tried** in the cloud: unpacked into a folder with a space in its name, with an empty home; menu entry in and out.
- **Heights kept** (`patches.mjs`, "no more heights kept than a million"): an endurance run that stood in one place for an hour grew by some 400 MB. It was no leak but the store of road and pavement heights, which may hold 150 squares of 40,000; the browser game has it too. Now a million in all, then the oldest squares go: three million heights asked for take 68 MB instead of 194, with the same values and as fast. `check-world` finds the same world.
- **Two hours at a stretch** (`--soak=114 --far`, in the cloud, without a picture, against a silent sound system): 25 turns of driving, walking, flying and trains in three cities. 3,110 MB at most, and 1 gap in the sound, in minute 98 on a flight with nothing else running; what made it isn't known. Three turns came to nothing: twice no motorway near, once a train wasn't boarded, for a reason the test didn't say then. Rides do work in that city: the train there was boarded in a trace, and its line takes 7 minutes.
- **Accepted by the owner** on 2027-01-01, after the drive and the journey with the package (numbers below). Nobody who has never seen it has started it yet, and it is published: [v0.1](https://github.com/dnhutchins/port-meridian-godot/releases/tag/v0.1), the package of `54a24d9` as GitHub checked it (`publish.yml`).

### In between: memory (2026-12-31)

The owner's three runs of 2026-12-30 (RTX 3080 Ti, 3840 x 1600, far, high; the build of stage 3):

| | Frame, 99 in 100 | Longest frame | Card, middle | Step, 99 in 100 | Longest step | Memory |
| --- | --- | --- | --- | --- | --- | --- |
| Walk, 10 minutes | 17.8 ms | 34.5 | 4.0 to 9.3 | 13.2 | 37 | 3.8 GB |
| Rain drive (F9) | 18.1 | 28.4 | 9.3 | 27.2 | 50.7 | **4.13 GB (4,132 MB)** |
| Journey, 100 km | 18.2 | **135** | 5.5 to 9.4 | 26.1 | **103** | **4,224 MB** |

The limit is 4 GB, 4,096 MB. About 2.2 GB of it belonged to neither engine nor C#, from the first minute on. A recorder put before the C library (in the cloud, with the picture) says who asks for that: mostly **shaders**. Godot keeps some 0.4 MB for each variant of a shader, about 22 variants each, and the driver its own copies.

1. **16 programs of the world's shader are 4.** Ground, buildings, props and rooms are a value now (`kind`), not a program each. Near and far stay apart, as near writes the depth, and so do solid and see-through.
2. **The same text is one shader** (`World.Made`): the trees had 7 for 3 texts.
3. **The far towns' engine clears up when it has had nothing to do for two seconds,** on its own thread. It holds 156 MB round a city; the owner's held 342.

In the cloud the C library holds 2.15 GB in place of 2.63 (1 and 2 together, owner's settings, but the processor's own driver). The picture is the same: at four places by day and night only litter and smoke in the wind differ, as they do between two runs of the old build. 

**On the owner's machine** (2026-12-31, build `fe7afea`, the same screen and settings; whether it rained on the drive the report didn't say then):

| | Frame, 99 in 100 | Longest frame | Card, middle | Step, 99 in 100 | Longest step | Memory |
| --- | --- | --- | --- | --- | --- | --- |
| Drive | 18.2 ms | 24.4 | 9.4 | 27.5 | 48.6 | **3,167 MB** |
| Journey, 100 km | 17.9 | 28 (157, see below) | 5.5 to 9.6 | 27.0 | 88 | **3,328 MB** |

- **Memory is under the limit** by 768 MB on the journey, 896 less than before; on the drive 965 less. After the first minute the journey doesn't grow by more than the cities it passes. The limit on kept heights isn't in this build yet.
- **The card is as fast** with a value in place of a program.
- **The drive keeps every line of its report.**
- **The 157 ms frame** (135 before) was the test's fault: the journey, alone of the three, didn't wait until the game had got everything ready behind its dark curtain, and counted those frames. It waits now. That is read from the code and the times (3.6 s after the start, the card's memory going from 526 to 1,278 MB), not yet seen in a new run.
- **Five steps over 50 ms on the flight, 88 the longest,** all on the way down into the first city at 1,020 km/h, where everything is made anew at once. No frame there took longer than 28 ms. Two more, 57 at most, fell at the journey's start, and one of 85 ms outside the measured way (the car is set down somewhere else there).

The journey's report now says what was done before each long frame. The 135 ms are unexplained until the next run.

**A new material** is a new program with all its variants: rather a value in one that is there.

## 5. How it is measured

The limits stay. New ones:

| | Limit |
| --- | --- |
| HUD and radar | 1 ms of a game step, 1 ms of a frame |
| Opening the map or a menu | no step over 50 ms, no frame over 33 |
| Sound | no gap in an hour; heard within 0.1 s of what it belongs to |
| From start to the title | 5 s; from PLAY to the city 15 s |
| Memory | 4 GB, **after two hours and three cities** |

**Memory is the tightest once more.** The last drive on the owner's machine took 3.8 GB, before people came in. The walk, the rain drive and the long journey are still wanted (`STAGE-3-DESIGN.md`, step 6). If they are over 4 GB, that comes before step 1.

## 6. Decided by the owner

On 2026-12-31, as recommended: HUD and menus as in the browser, Windows last, saves by a line in the browser's console, music fetched by GitHub at the build. On the licence, later that day: others may change and share it, so MIT. The questions as they were put:

1. **HUD and menus as the browser has them?** The same arrangement, colours and words, drawn sharply at your screen's size. *Recommended: yes.* It is known to work, and a new design can come later without touching anything else.
2. **Windows in this stage?** *Recommended: as step 7, after Linux is accepted, and it doesn't hold up the release.* The cure for the half-second pauses (`V8Tasks.cs`) knows only the Linux library, so Windows may stutter until it is done again there. I can build and start it on GitHub's Windows machines, but not see it: somebody with Windows has to play it.
3. **How do browser saves come over?** The plan wanted an EXPORT button in the browser game, but that repository is only for reading here. *Recommended: a line of text you paste into the browser's console,* which copies your saves into a file the new game reads. The button is nicer if others have saves too; then you would add it there.
4. **Where does the music come from?** The 18 pieces are CC0 and aren't in the repository; the browser fetches them from OpenGameArt, which this cloud machine may not reach. *Recommended: GitHub fetches them when it builds the release,* and checks that each is what it was, so the package has them and nothing is fetched while you play. The other ways: put them into the repository, or release without a radio.
5. **What may others do with it?** A release needs a licence, or a line saying there is none. *No recommendation: it is yours.* The game itself starts either way.

## 7. What could go wrong

- **Sound gaps.** The game's thread has steps of 50 ms and more. The sound is therefore made on its own thread, from orders that come with a time; a late step delays a change of tone, but leaves no hole.
- **The same sound, but not quite.** A browser's filters and tones have exact formulas, which are written down in its standard. Each block is compared with what the browser gives, number by number; only the ear judges the whole.
- **Text from the browser's code contains HTML,** little and known: keys, bold, small, colour swatches. Anything unknown is shown as plain text and noted by a check.
- **Another city without starting anew** has never been tried here. The browser does it in place; if memory stays behind, the game's engine is started afresh, as the far towns' is.
- **Menus that hold the game** without being seen were a fault of stage 3. A check opens and closes every one, by keys and by gamepad.
- **It is the first version for others.** What only the owner's machine has shown may be wrong elsewhere: other cards, two screens, no card at all. The game says at the start what it can't run on, and its report file can be sent.
