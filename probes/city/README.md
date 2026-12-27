# The city in Godot: a probe

Shows that the browser game's client runs with no page, and that Godot can draw what it makes. It is evidence for `docs/STAGE-0-DESIGN.md`, not the start of the game's code.

`make-city.mjs` bundles the untouched client with two stand-ins: `no-page.js` for the browser, `renderer-stand-in.js` for `gl-renderer.js`. It waits until the city round the starting place is finished and writes it to `godot/`, where a small scene draws it.

```
npm ci
node --stack-size=4000 make-city.mjs /path/to/port-meridian     # about 25 s; prints times and sizes
godot --path godot                                              # Godot 4.8: writes start.png, air.png, air2.png
```

Without a screen or a GPU: `xvfb-run -a godot --path godot`.

Left out: trees, vehicles, people, signs, far towns, bump and gloss, night, and the choice between near and far detail (made once, for where you stand).
