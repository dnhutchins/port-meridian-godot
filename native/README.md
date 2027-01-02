# The native game (in the making)

Port Meridian in standard Godot 4.8: GDScript, and a C++ library (`cpp/`) for the parts that are measured to be too slow in it. No .NET, no JavaScript. The plan is [`docs/NATIVE-DESIGN.md`](../docs/NATIVE-DESIGN.md); so far there are the land and its towns, to fly over; what is near is being given 0.1's picture ([`docs/NATIVE-PICTURE-DESIGN.md`](../docs/NATIVE-PICTURE-DESIGN.md)): part 1, the light and the land, part 2, buildings, part 3, what stands around them, part 4, the night, and part 5, the weather, are there.

```bash
./build.sh && godot --path .
```

W A S D, mouse, Space and X fly; Shift changes the speed; G puts you on foot and takes you up again; E looks into the nearest building and out again; T goes from noon to dusk and night, R through the weathers; Escape ends it. `-- --seed=name` shows another city's land, `-- --check`, `-- --measure`, `-- --walk` and `-- --far` test it, `check/land.sh`, `check/town.sh` and `check/surface.sh` compare it with the browser game's generator, `check/picture.sh` with its drawing code; `-- --compare=folder --against=compare` takes the pictures of 0.1's places; `package.sh` makes a folder to try elsewhere.
