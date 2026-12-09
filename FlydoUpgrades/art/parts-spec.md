# Station part art spec (symbol overrides)

Goal: keep each vanilla kanim and its animations at runtime, and swap selected symbols for our own generated part sprites through a runtime symbol override. No vanilla pixels are copied into the repo: the override builds contain only our art, vanilla is only referenced by symbol name.

Conventions. Units are kanim units (`u`); 1 tile = 200 u, texture density in vanilla is 0.5 px per u. Anim space is y-down, ground = 0. A build frame stores (pivot x, pivot y, width, height) in u; the pivot is the **centre of the quad** relative to the element origin. Anchor = canvas centre = pivot. Canvas px below = u at 1 px per u (master resolution); the packer may downsample to 0.5 px per u. All part canvases have the exact size/pivot of the vanilla frame so the quad lands on the same place.

## 1. What the engine allows (verified in the decompiled game code)

- API: `KBatchedAnimController.SetupSymbolOverriding()` (runtime, returns the `SymbolOverrideController`), `SymbolOverrideController.AddSymbolOverride(HashedString target, KAnim.Build.Symbol source, int priority)`, or `SymbolOverrideControllerUtil.AddBuildOverride(controller, KAnimFileData, priority)`, which overrides every symbol of a build whose **hash equals the target symbol hash**. Name our override symbols exactly like the vanilla ones (lowercase; hashes are SDBM of the lowercase name) and one `AddBuildOverride` call does everything. Use priority 0 (the anim file itself registers at -1).
- Mapping is per frame **slot**, not per frame number: `SymbolOverrideInfoGpuData.SetSymbolOverrideInfo` copies target slot `i` from source slot `min(sourceFrames-1, i)`. A symbol override therefore replaces **all** frames of the target symbol at once; the override symbol must have the same slot order (for every symbol we replace the vanilla build lists slots 0..n-1 in consecutive frame-number order). An override symbol with fewer frames repeats its last frame. There is no way to keep vanilla frame k while replacing frame j of the same symbol, so partly-used multi-frame symbols are replaced completely, and unwanted slots are made invisible with a transparent pixel.
- Geometry comes from the source frame: bbox min/max = pivot -+ size/2 of the **source** build frame, uv from the source texture, atlas = our texture. Size and pivot of our frame are free, but then the placement changes; copy vanilla pivot/size for a drop-in. The element transform of the anim (rotation, scale, flip, translation) is still applied on top, so draw parts in the stored (unrotated) orientation.
- Not taken from the source: render flags (bloom flag 1 = additive, glass_dome_fg flag 8), colour channel, tint. Tint (`TintColour`, per-symbol tint) multiplies our art like vanilla. Do not override bloom symbols (they are additive light sprites).
- Texture budget: our texture becomes an extra atlas on the controller (limit `MaxAtlasesByMaterialType`); keep one texture per override build (<= 1024x1024 is enough).
- The meter symbols are drawn by a **separate child controller** (`MeterController` instantiates a meter prefab with the same anim file). Call `meter.meterController.SetupSymbolOverriding().AddBuildOverride(...)` as well. `MeterController` hides `meter_target` (and the extra symbols the mod passes: Refuelling Station hides `U2H_meter_target/tank/waterbody/level` on the building) on the building controller, so those symbols are not drawn on the building.
- Ghost / under construction / build-menu icon use the anim names `place` and `ui`, which are separate symbols (`place`, `ui`). The mod already patches the icon via `Def.GetUISprite`. These two get derived art (see pipeline step 7).

Not verified in a running game (needs one in-game test): that calling `SetupSymbolOverriding()` on an already instantiated building controller (in `OnSpawn`, before the first anim is queued) and on the meter child works without an `OnPrefabInit` of the new `SymbolOverrideController`. The game does the same at runtime in `StorageTile`/`KAnimLayering`. Fallback: add the controller in the building config via `SymbolOverrideControllerUtil.AddToPrefab(go)` (before the anim controller initialises) and `AddBuildOverride` in `OnSpawn`.

Slot rules for symbols with unused slots: supply one 2x2 transparent PNG, build size 1x1, pivot (0,0), for every slot that no anim of the mod uses (slots may reuse the same image in the atlas).

## 2. Symbol inventory and decisions

Decisions: REPLACE = our generated part, KEEP = vanilla stays (meters, lights, animated mechanisms), HIDDEN = not drawn in game, DERIVE = built from our final art by script. Frame sizes in px are the vanilla texture size; kanim units are 2x.

### Refuelling Station (electrolyzer_kanim, 2x2)

Texture 1024x512. Anims: on(3), off(3), open(12), close(14), working_pre(14), working_loop(30), working_pst(27), meter(30), place(6), ui(4).

| symbol | frames | frame size px (texture) | frame size u (kanim) | used by anims | motion | decision |
|---|---|---|---|---|---|---|
| `u0h_body` | 2 | 60x49 .. 131x87 (2 sizes) | 121x98 .. 262x174 (2 sizes) | close, off, on, open, working_loop, working_pre, working_pst | static | REPLACE |
| `u0h_bodyback` | 1 | 99x86 | 198x171 | close, off, on, open, working_loop, working_pre, working_pst | static | REPLACE |
| `u0h_leg` | 3 | 24x24 .. 26x24 (3 sizes) | 49x47 .. 53x47 (3 sizes) | close, off, on, open, working_loop, working_pre, working_pst | static | REPLACE |
| `u1h_exhaust` | 2 | 72x73 .. 108x58 (2 sizes) | 144x146 .. 216x117 (2 sizes) | close, off, on, open, working_loop, working_pre, working_pst | static in on/off (squashes in working_*) | REPLACE |
| `u1h_fxbubbles` | 31 | 13x14 .. 84x116 (30 sizes) | 26x27 .. 169x210 (30 sizes) | working_loop, working_pre, working_pst | working_* only (31 frames) | KEEP |
| `u2h_meter_tank` | 1 | 87x134 | 174x268 | meter | static | REPLACE (meter child) |
| `u2h_meter_target` | 1 | 95x146 | 190x293 | close, off, on, open, working_loop, working_pre, working_pst | hidden by MeterController | HIDDEN |
| `u2h_meter_waterbody` | 2 | 70x42 .. 70x44 (2 sizes) | 140x83 .. 140x88 (2 sizes) | meter | meter: scaled/stretched per level (26 states) | KEEP |
| `u2h_meter_waterlevel` | 1 | 72x16 | 144x31 | - | unused by any anim | KEEP |
| `u2h_tubing` | 2 | 58x76 .. 78x64 (2 sizes) | 115x151 .. 155x129 (2 sizes) | close, off, on, open, working_loop, working_pre, working_pst | static in on/off (rotated 85 deg, scale 0.67) | REPLACE |
| `bub` | 1 | 14x14 | 29x29 | working_loop, working_pre, working_pst | working_* only | KEEP |
| `filterwater` | 2 | 26x26 .. 109x85 (2 sizes) | 53x51 .. 218x170 (2 sizes) | working_loop, working_pre, working_pst | working_* only | KEEP |
| `place` | 1 | 222x190 | 443x380 | place | ghost outline | DERIVE |
| `tankbg` | 1 | 78x99 | 157x198 | meter | static | REPLACE (meter child) |
| `ui` | 1 | 140x127 | 280x254 | ui | build-menu icon | DERIVE |

### Power Bank Loading Station (electrobank_charger_small_kanim, 2x2)

Texture 1024x1024. Anims: off(4), on(4), working_pre(26), working_loop(30), working_pst(28), meter(11), place(6), ui(6).

| symbol | frames | frame size px (texture) | frame size u (kanim) | used by anims | motion | decision |
|---|---|---|---|---|---|---|
| `body` | 16 | 36x136 .. 252x242 (11 sizes) | 72x271 .. 504x484 (11 sizes) | off, on, working_loop, working_pre, working_pst | static in on/off; dial/arms move in working_* | REPLACE |
| `body_lights_bloom` | 2 | 18x18 .. 78x53 (2 sizes) | 36x37 .. 155x106 (2 sizes) | on, working_loop, working_pre, working_pst | bloom (additive) light | KEEP |
| `charger_meter_bloom` | 10 | 18x22 .. 60x24 (10 sizes) | 35x45 .. 120x47 (10 sizes) | meter | meter anim, unused by mod | KEEP |
| `dial_indicator_glow` | 2 | 20x18 | 39x35 | off, on, working_loop, working_pre, working_pst | light | KEEP |
| `dial_lights_dim` | 1 | 78x80 | 157x159 | off, on, working_loop, working_pre, working_pst | static ring light | KEEP |
| `dial_lights_glow` | 30 | 18x17 .. 74x36 (30 sizes) | 35x34 .. 147x73 (30 sizes) | working_loop, working_pst | working_loop only | KEEP |
| `discharger_indicator_lights_plug_bloom` | 3 | 22x28 .. 26x30 (3 sizes) | 45x55 .. 53x56 (3 sizes) | off, on, working_loop, working_pre, working_pst | light | KEEP |
| `dome` | 1 | 118x133 | 236x266 | - | unused by any anim | KEEP |
| `electric_bolt_b_bloom` | 6 | 68x102 .. 93x165 (6 sizes) | 135x205 .. 186x330 (6 sizes) | working_loop, working_pre, working_pst | working_* only | KEEP |
| `electric_bolt_c_bloom` | 6 | 135x34 .. 196x74 (6 sizes) | 270x69 .. 391x149 (6 sizes) | working_loop | working_* only | KEEP |
| `electric_bolt_e_bloom` | 6 | 106x42 .. 158x53 (6 sizes) | 213x84 .. 315x106 (6 sizes) | working_loop | working_* only | KEEP |
| `electrobank_l` | 1 | 48x78 | 96x155 | on, working_loop, working_pre, working_pst | static, on only | REPLACE |
| `electrobank_s` | 2 | 48x76 .. 60x79 (2 sizes) | 96x153 .. 119x158 (2 sizes) | - | unused by any anim | KEEP |
| `glass_dome_fg` | 1 | 130x136 | 259x273 | off, on, working_loop, working_pre, working_pst | static (small bob between on and working) | REPLACE |
| `green_light_bloom` | 1 | 28x28 | 56x56 | working_loop, working_pre, working_pst | light | KEEP |
| `lights_arrow` | 6 | 20x21 | 39x42 | off, on, working_loop, working_pre, working_pst | light, 6 frames chase | KEEP |
| `meter_back` | 1 | 60x24 | 120x47 | meter | meter, unused | KEEP |
| `meter_line` | 1 | 66x26 | 131x52 | meter | meter, unused | KEEP |
| `meter_target` | 10 | 66x26 | 131x52 | off, on, working_loop, working_pre, working_pst | static decal bar in on/off | KEEP |
| `place` | 1 | 252x242 | 504x484 | place | ghost outline | DERIVE |
| `red_light_bloom` | 1 | 28x28 | 56x56 | off, on, working_pre, working_pst | light | KEEP |
| `ref_charger` | 1 | 449x231 | 898x462 | - | unused reference art | KEEP |
| `ui` | 1 | 119x120 | 238x239 | ui | build-menu icon | DERIVE |

### Radbolt Charging Station (radbolt_battery_kanim, 3x3)

Texture 1024x512. Anims: on(30), off(4), meter(16), place(5), ui(4).

| symbol | frames | frame size px (texture) | frame size u (kanim) | used by anims | motion | decision |
|---|---|---|---|---|---|---|
| `body` | 1 | 325x325 | 651x650 | off, on | static | REPLACE |
| `hinge` | 1 | 38x150 | 77x300 | off, on | static (2 instances, same frame) | REPLACE |
| `input_center` | 1 | 56x57 | 113x114 | off, on | static | REPLACE |
| `input_cross` | 1 | 101x101 | 202x202 | off, on | static | REPLACE |
| `input_frame` | 1 | 114x123 | 228x246 | off, on | static | REPLACE |
| `meter_bracket` | 2 | 46x62 | 92x124 | meter | dark/lit frame swap, rotated | REPLACE (meter child) |
| `meter_curve` | 2 | 50x56 .. 53x62 (2 sizes) | 101x113 .. 106x125 (2 sizes) | meter | meter, 2 frames | KEEP |
| `meter_level` | 1 | 19x41 | 39x82 | meter | meter, scaled/rotated fill | KEEP |
| `meter_target` | 1 | 233x289 | 467x579 | off, on | hidden by MeterController, only an anchor | HIDDEN |
| `place` | 1 | 341x336 | 683x673 | place | ghost outline | DERIVE |
| `pump_backing` | 1 | 96x81 | 192x162 | off, on | static (2 instances, mirrored, +-47 deg) | REPLACE |
| `pump_cap` | 1 | 89x23 | 179x47 | off, on | animated: 32 distinct transforms in on | KEEP |
| `pump_casing` | 1 | 99x49 | 199x99 | off, on | static (2 instances, mirrored, +-47 deg) | REPLACE |
| `pump_tube` | 1 | 84x64 | 168x128 | off, on | animated: 32 distinct transforms in on | KEEP |
| `spout` | 1 | 100x131 | 201x263 | meter | static | REPLACE (meter child) |
| `ui` | 1 | 138x123 | 276x247 | ui | build-menu icon | DERIVE |

Summary of REPLACE: Refuelling Station 7 symbols (10 images: body, bodyback, 3 legs, 2 exhaust, tubing, tankbg, tank front; plus 2 optional pad frames), Power Bank Loading Station 3 symbols (3 images: body chassis, glass, bank; body has 6 hidden slots and 1 optional), Radbolt Charging Station 9 symbols (10 images, 7 on the building controller and 2 on the meter child).

## 3. Refuelling Station: liquid fuel pump and tank with exhaust

Override build name: `flydoupgrades_refuel` (symbols named like the vanilla ones). Controllers: building and meter child.

| symbol | frame slot | canvas px (W x H) | pivot u (build frame centre) | anchor / placement |
|---|---|---|---|---|
| `u0h_body` | 0 | 262 x 174 | (1.8, -69.8) | Anim-space centre (101,-85); spans x -30..232, y -172..2 (ground = 0). Legs overlap its bottom edge, exhaust stack sits on its top centre, hose enters at its left. |
| `u0h_body` | 1 (unused by on/off) | 121 x 98 | (0.2, -32.8) | Never drawn in on/off. Supply a copy of frame 0 scaled to fit, or a 2x2 transparent pixel. |
| `u0h_bodyback` | 0 | 198 x 171 | (-2.0, -69.0) | Anim-space centre (97,-84), sits behind the body shell and fills its opening. Must be fully opaque where the opening is. |
| `u0h_leg` | 0 | 49 x 47 | (-4.0, -14.8) | Centre (20,-6), left foot, stands on the ground line. |
| `u0h_leg` | 1 | 51 x 38 | (-2.5, -9.0) | Centre (142,1), middle foot, lower than the others. |
| `u0h_leg` | 2 | 53 x 47 | (0.9, -13.4) | Centre (176,-5), right foot. |
| `u1h_exhaust` | 0 | 144 x 146 | (0.0, -64.9) | Centre (103,-196), spans x 31..175, y -269..-123. The hood (frame 1) overlaps its top 35 units. |
| `u1h_exhaust` | 1 | 216 x 117 | (-0.9, -35.5) | Centre (106,-293), spans x -2..214, y -351..-234. Sits on top of frame 0. |
| `u2h_tubing` | 0 | 115 x 151 | (33.6, -38.8) | Drawn lying on its side in game: the engine rotates it about 85 deg and scales it to 0.67, element origin (-60,-57). Draw it VERTICAL in the stored orientation, centred on the canvas; the visible result is a short horizontal hose between tank (right edge x -21) and body (left edge x -30). |
| `u2h_tubing` | 1 (unused by on/off) | 155 x 129 | (-0.7, -1.9) | Never drawn in on/off; copy of frame 0 scaled, or a 2x2 transparent pixel. |
| `tankbg` | 0 | 157 x 198 | (0.1, 0.0) | Meter child. Child-space centre (0,-177); in building space about (-116,-161). Drawn behind the liquid fill. Must have exactly the interior silhouette of meter_tank below. |
| `u2h_meter_tank` | 0 | 174 x 268 | (-1.2, -122.1) | Meter child. Child-space centre (0,-134), building space about (-116,-118). Drawn IN FRONT of the liquid fill, so the middle must be transparent. Liquid window (liquid fill is drawn behind it): about x 12..162, y 36..198 of the canvas, leave it fully transparent. Cap above y 36, base band below y 198. |

Layout (anim space): tank (child) centre (-116,-118) | hose | pump body (101,-85) with exhaust stack (103,-196) and hood (106,-293) on top, feet at y 0.

Prompts (append "Image size 1024 on the long edge, transparent background." if the tool needs a size):

**`u0h_body` 0 (262x174)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: front shell of a compact liquid-fuel pump unit: a wide rounded-rectangle housing seen straight on, with thick riveted plates and a heavy rim around a large clean rectangular opening in the middle (the opening is fully transparent, about 62% of the width and 60% of the height, centred) so the pump interior shows through; a small pressure gauge and two bolt-on clamps on the side plates; no interior drawn inside the opening. Aspect ratio 262:174 (target canvas 262x174 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u0h_body` 1 (unused by on/off) (121x98)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: same pump housing shell as the main frame, smaller and simpler. Optional. Aspect ratio 121:98 (target canvas 121x98 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u0h_bodyback` 0 (198x171)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: interior back wall of a fuel pump unit, seen straight on: a large central piston pump cylinder with a brass band, two smaller pipes, a round dial gauge and a gear, all in mid-grey and warm-grey steel, dark soot-grey background plate. Fully opaque rectangle with rounded corners, no transparency inside. Aspect ratio 198:171 (target canvas 198x171 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u0h_leg` 0 (49x47)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: one small stubby machine foot: a trapezoid steel pad with a bolt, flat bottom, slightly rounded top. Aspect ratio 49:47 (target canvas 49x47 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u0h_leg` 1 (51x38)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: one small flat machine foot pad, wider than tall, with a bolt, flat bottom. Aspect ratio 51:38 (target canvas 51x38 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u0h_leg` 2 (53x47)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: one small stubby machine foot: a trapezoid steel pad with a bolt, flat bottom, slightly rounded top, mirror of the left foot. Aspect ratio 53:47 (target canvas 53x47 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u1h_exhaust` 0 (144x146)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: vertical exhaust stack: a short stack of three riveted pipe segments with clamp rings and a flared flange at the bottom, seen from the front, sooty dark mouth is not visible, plain closed side view. Aspect ratio 144:146 (target canvas 144x146 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u1h_exhaust` 1 (216x117)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: wide exhaust hood / muffler box: a flat angular vent hood with louvre slits on the front face, seen straight on, slightly wider at the bottom. Aspect ratio 216:117 (target canvas 216x117 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u2h_tubing` 0 (115x151)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: short flexible fuel hose section, vertical: black ribbed rubber hose with a brass coupling nut at the top and at the bottom, one gentle S bend, thick outline. Aspect ratio 115:151 (target canvas 115x151 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u2h_tubing` 1 (unused by on/off) (155x129)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: same hose as frame 0. Optional. Aspect ratio 155:129 (target canvas 155x129 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`tankbg` 0 (157x198)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: back wall of a transparent fuel tank, a flat rounded-rectangle silhouette (rounded top corners, nearly square bottom) filled with a plain dark neutral grey with a faint lighter inner vignette, thin dark outline, nothing else. Aspect ratio 157:198 (target canvas 157x198 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`u2h_meter_tank` 0 (174x268)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: front of a tall transparent fuel storage tank: a clear glass cylinder body (completely transparent inside, only a thin outline, two diagonal white glare streaks and graduation tick marks on the right edge), a heavy steel screw cap with a small valve on top, a thick riveted metal base band at the bottom, a small drain tap on the base. Aspect ratio 174:268 (target canvas 174x268 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```


## 4. Power Bank Loading Station: bank swapper rack

Override build name: `flydoupgrades_powerbank`. Controllers: building only (the mod has no meter on this station).

Overlay positions kept from vanilla on the body canvas (centres, canvas px, origin top-left of body frame 15): plug lamp (233,102) 44x56; arrow lamps (229,147), (229,175), (230,200) about 40x40; plug/battery lamp (232,233) 53x66; red/green light bloom (135,256) 95x59; dial ring light (194,363) 157x159; dial indicator glow (223,344) 39x35; body lights bloom (384,383) 155x106 and (402,124) 36x37; bar decal `meter_target` (389,329) 131x52; loaded bank (362,215) 96x155; glass (384,350) 259x273.

| symbol | frame slot | canvas px (W x H) | pivot u (build frame centre) | anchor / placement |
|---|---|---|---|---|
| `body` | 15 (and 0) | 474 x 484 | (-30.7, -31.7) | Anim-space centre (-38,-230), spans x -275..199, y -472..12. Frame 0 (used by working_*) must be the same art as frame 15. Canvas origin = top-left; coordinates below are canvas px. |
| `body` | 2 | 72 x 271 | (170.4, -82.6) | Optional. Hidden by default (see slot rules): supply a 2x2 transparent pixel. If drawn: glass bay right-edge lip at canvas x 430..502 of the body canvas. |
| `body` | 3,4,5,11,12,13 | 2 x 2 | (0, 0) | Hidden slots. These vanilla frames are dial, valve and wire stubs. Our body bakes them in, so supply a 2x2 transparent pixel with build size 1x1 for each slot; no art needed. |
| `glass_dome_fg` | 0 | 259 x 273 | (88.0, -83.5) | Anim-space centre (109,-122), spans x -20..239, y -258..14. Overhangs the body right edge by about 40. Keeps render flag 8 from the target symbol. |
| `electrobank_l` | 0 | 96 x 155 | (0.9, 2.2) | Anim-space centre (87,-257), canvas centre. Shown only while the station is lit (on). Sits in the bank recess of the body (canvas x 314..410, y 138..292 of the body). |

Note the vanilla `body` slots used by on/off: 15 (chassis), 2, 3, 4, 5, 11, 12, 13; working_* additionally uses 0. Slots 1, 6-10 and 14 are never drawn.

Prompts:

**`body` 15 (and 0) (474x484)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: bank swapper rack: a tall heavy rectangular machine chassis seen from the front. Left half: a stack of cooling fins on the upper left and a large round dial housing near the lower left (empty dark ring recess, diameter about 150, centre at canvas x 194, y 363, no needle drawn). Middle: a narrow column carrying three small empty lamp recesses (no lamps drawn) at canvas x 230, y 102 / 147-200 / 233. Right half: an open bay with a rack of vertical bank slots; the main bay recess spans canvas x 314..410, y 138..292; the lower right of the chassis (canvas x 254..474, y 214..487) is the dark interior of the glass bay, with a small orange-grey tray at the bottom. A small lamp recess at canvas x 135, y 256. Heavy plates, bolts, cables. Aspect ratio 474:484 (target canvas 474x484 px), the object fills the canvas edge to edge with a 4 px transparent margin. Leave the recesses empty: lamps, arrows, glyph lamps, dial ring light and the bank are separate overlay symbols that stay in the game.
```

**`body` 2 (72x271)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: thin vertical glass-bay edge strip. Optional. Aspect ratio 72:271 (target canvas 72x271 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`body` 3,4,5,11,12,13 (2x2)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: n/a Aspect ratio 2:2 (target canvas 2x2 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`glass_dome_fg` 0 (259x273)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: front glass pane of a battery loading bay: an almost fully transparent rounded-corner box (rounded top-right corner), thin dark outline, a few diagonal white glare streaks, a small round latch knob at the bottom left corner. Interior fully transparent. Aspect ratio 259:273 (target canvas 259x273 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`electrobank_l` 0 (96x155)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: one large rechargeable power bank cell: a tall rounded cylinder with a metal terminal cap on top, a recessed charge window with three bars in the middle, a simple lightning bolt emblem (symbol, not letters) and a base ring. Aspect ratio 96:155 (target canvas 96x155 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```


## 5. Radbolt Charging Station: radbolt capacitor / charger

Override build name: `flydoupgrades_radbolt`. Controllers: building and meter child (`meter_bracket`, `spout`). `meter_target` is hidden; nothing to draw. `pump_cap` and `pump_tube` stay vanilla because they animate (32 distinct transforms); they will sit on our corner plate and clamp.

| symbol | frame slot | canvas px (W x H) | pivot u (build frame centre) | anchor / placement |
|---|---|---|---|---|
| `body` | 0 | 651 x 650 | (-0.4, 0.0) | Anim-space centre (0,-292), spans x -325..326, y -617..33. Canvas coordinates below are canvas px, origin top-left. |
| `hinge` | 0 | 77 x 300 | (0.0, 0.0) | Two instances, identical (centres (301,-286) and (-305,-282)), overlapping the left and right body edges. |
| `input_frame` | 0 | 228 x 246 | (-2.4, 6.2) | Centre (1,-294), concentric with the ring meter centre (2,-295). Outermost ring of the core. |
| `input_cross` | 0 | 202 x 202 | (0.0, -0.7) | Centre (4,-299), on top of input_frame. |
| `input_center` | 0 | 113 x 114 | (0.0, 0.0) | Centre (2,-295), on top of input_cross. |
| `pump_casing` | 0 | 199 x 99 | (-0.1, 0.0) | Two instances mirrored by the engine (rotated about +-47 deg, centres (224,-80) and (-223,-78)). Must read well mirrored, no asymmetric lighting. |
| `pump_backing` | 0 | 192 x 162 | (0.3, 0.4) | Two instances mirrored (rotated about +-47 deg, centres (162,-142) and (-160,-139)), behind the casing, cap and tube. |
| `meter_bracket` | 0 (dark) | 92 x 124 | (0.0, 0.0) | Meter child. 7 instances around the ring, rotated by multiples of 45 deg (centres at radius about 155-175 from the ring centre). Frame 0 is the empty state. |
| `meter_bracket` | 1 (lit) | 92 x 124 | (0.0, 0.0) | Same shape as frame 0 for the full state; keep the silhouette identical. |
| `spout` | 0 | 201 x 263 | (0.0, 0.0) | Meter child, child-space centre (0,-231), building space (2,-509); the lower part is covered by the body top notch. Drawn above everything else of the ring. |

Ring geometry for the child parts: ring centre building space (2,-295); the child origin is the `meter_target` anchor at (2,-278); brackets at child (+-121, -138/104), (+-171,-17), (0,155).

Prompts:

**`body` 0 (651x650)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: radbolt capacitor cabinet: a big square heavy-shielded housing seen from the front, chamfered notches at the two top corners and a wide notch at top centre for the emitter nozzle, riveted armour panels, two feet at the bottom, a large shallow circular recessed plate in the middle (diameter about 330, centre canvas 326,323) left empty because the core rings are separate overlay parts; plain smaller recesses at the lower left and lower right corners (centres about canvas 165,478 and 487,475) where corner clamps sit. Aspect ratio 651:650 (target canvas 651x650 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`hinge` 0 (77x300)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: vertical capacitor column: a tall narrow cylinder with ribbed bands, end caps and bolts, symmetric left-right so it works for both sides. Aspect ratio 77:300 (target canvas 77x300 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`input_frame` 0 (228x246)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: outer charge-contact ring: a thick circular rim with a bevel, seen from the front, flat pale metal face, slightly egg-shaped (taller than wide), centre filled flat pale metal. Aspect ratio 228:246 (target canvas 228x246 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`input_cross` 0 (202x202)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: middle contact ring: circle with a thick rim and four small rectangular notches at north, east, south and west, centre a dark circular recess. Aspect ratio 202:202 (target canvas 202x202 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`input_center` 0 (113x114)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: centre socket: a small round socket with a metal collar and a dark hollow centre, concentric rings. Aspect ratio 113:114 (target canvas 113x114 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`pump_casing` 0 (199x99)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: corner clamp bracket: a wide shallow V-shaped steel bracket with two bolts at the upper corners, flat front. Aspect ratio 199:99 (target canvas 199x99 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`pump_backing` 0 (192x162)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: dark square backing plate for a corner coil: a flat dark grey square with thick outline, small corner bolts, slightly worn. Aspect ratio 192:162 (target canvas 192x162 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`meter_bracket` 0 (dark) (92x124)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: one ring segment clamp, a tapered trapezoid block wider at the outer edge, dark steel with ribs, seen from the front. Aspect ratio 92:124 (target canvas 92x124 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`meter_bracket` 1 (lit) (92x124)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: the same tapered ring segment clamp, but the ribs glow pale cyan white (neutral light so tint applies). Aspect ratio 92:124 (target canvas 92x124 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```

**`spout` 0 (201x263)**

```
2D game asset in the style of Oxygen Not Included building art: thick uneven black ink outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn wobble, front orthographic view with no perspective, a single isolated object, fully transparent background (PNG with alpha), neutral light grey and pale warm-grey base colours with only faint colour accents so a runtime colour tint works, no text, no letters, no logos, no watermark, no ground shadow, no border. Subject: radbolt emitter nozzle: a vertical cylindrical neck with focusing coil rings, a flared cap on top and a collar at the bottom, symmetric. Aspect ratio 201:263 (target canvas 201x263 px), the object fills the canvas edge to edge with a 4 px transparent margin.
```


## 6. Pipeline

1. Generate: run each prompt (the shared style block is already in it) at a roughly matching aspect ratio, about 1024 px on the long edge. Several candidates per part; pick one per symbol and keep a set consistent across the building. Save as `art/stations/<building>/raw/<symbol>_f<slot>.png`.
2. Crop and cut out: remove the background to transparent (rembg or a threshold on a flat-colour backdrop), crop to the opaque bounding box.
3. Scale to canvas: resample the crop to exactly the canvas W x H of the part table (Lanczos, keep the aspect by padding if needed, centre on the canvas so the canvas centre = pivot). Parts with a required transparent window (`u0h_body`, `u2h_meter_tank`) get the window punched with an alpha mask at the listed coordinates.
4. Touch up and fill: flood-fill stray holes, soften the outline, dilate colour 2 px into the transparent border (no dark halos with bilinear sampling), check overlays by compositing the assembled building with the vanilla overlay positions (lights, dial ring, bank, ring brackets).
5. Pack: a script `art/make-station-kanim.py` (modelled on `make-drone-kanim.py`, same kanimal-SE binary layout) reads a manifest (symbol, slot, image, pivot, w, h) per building, packs one atlas per build with 2 px padding, writes `<name>_0.png`, `<name>_build.bytes` and a minimal `<name>_anim.bytes` (one empty animation), and re-reads the files to verify. Hidden slots reference a 2x2 transparent image; symbol names are lowercase vanilla names; slots are in vanilla order.
6. Apply at runtime: in each station add `controller = anim.SetupSymbolOverriding(); controller.AddBuildOverride(Assets.GetAnim("flydoupgrades_<x>_kanim").GetData(), 0)`; repeat for `meter.meterController` after the `MeterController` is created. Keep `TintColour` as is.
7. Derive `place` and `ui`: composite the final building from our parts at the `on` pose, generate the white outline for the `place` symbol (size and pivot as in the inventory) and a 3/4-size icon for `ui`. `place` is overridden on the preview/under-construction prefabs with the same `AddBuildOverride`; the icon is returned from the existing `Def.GetUISprite` / `BuildingDef.GetUISprite` patch.
8. Verify in game: each station idle, lit, with fuel/banks/radbolts at several levels; placement ghost; construction; tint variants; saved and reloaded game.

## 7. Current art

The sheets in `stations/raw/` were generated with ChatGPT from prompts based on sections 3 to 5, one sheet per building on a flat #FF00FF background. `make-station-parts.py` cuts and keys them into `stations/<building>/`; `place_f0.png` and `ui_f0.png` were derived from a render of the vanilla `on` pose with these parts swapped in (step 7). `make-station-kanim.py` packs `anim/assets/flydoupgrades_<building>`, and `src/StationArt.cs` applies the builds to the stations, their meters, previews and icons.
