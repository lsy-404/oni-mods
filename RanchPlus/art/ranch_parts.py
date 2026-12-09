"""Part list for the RanchPlus building art (symbol overrides of the vanilla kanims the buildings use).

Every part replaces one frame slot of one vanilla symbol. A replaced symbol has all its slots covered:
slots without a part here are not drawn by any animation and become a transparent pixel.
Parts are generated in sheets (one sheet per prompt) on a flat #FF00FF background, laid out in a grid,
and cut by make-parts.py in the same reading order as listed here.
"""

STYLE = ("2D game asset sprite sheet in the style of Oxygen Not Included building art: thick uneven black ink "
         "outlines, hand-painted flat shading with one soft shadow tone and a small highlight, slight hand-drawn "
         "wobble, front orthographic view, no perspective. Background: one perfectly flat solid magenta #FF00FF "
         "colour everywhere, no gradient, no shadows, no ground, no text, no labels, no numbers. Every part is a "
         "separate isolated object with at least 40 px of magenta gap around it, nothing touching or overlapping. "
         "Glass and openings that should be see-through are filled with the flat magenta background. ")

# sheet -> (kanim, palette, size, grid rows, [(part key, symbol, slot, description)])
# A part key may also be reused by later entries through REUSE below.
SHEETS = {
    "sensors": ("Landscape 1536x1024 sheet. Palette: pale mint-green and cream painted metal with brass bolts.", [
        ["critter_sensor", "head", 0, "critter counting sensor head: a rounded dome housing on a short drum, a dark glass visor band around the middle, two short antenna stalks on top ending in small DARK RED bulbs (1:1)"],
        ["critter_sensor", "head", 1, "the exact same sensor head, but both antenna bulbs glow bright green (1:1)"],
        ["critter_sensor", "base", 0, "low curved saddle-shaped mounting base, wider than tall (5:2), two small rivets on the front"],
        ["presence_sensor", "sensor", 0, "widest flat stacked ring tier of a room scanner, a shallow metal band seen from the front with a seam and rivets (3:1)"],
        ["presence_sensor", "sensor", 1, "middle ring tier, slightly narrower and taller (2:1), same metal band style"],
        ["presence_sensor", "sensor", 2, "top ring tier, narrower (2:1), same style"],
        ["presence_sensor", "sensor", 3, "round scanner lens dome glowing soft green, segmented glass, metal rim (1:1)"],
        ["presence_sensor", "sensor", 8, "the same round scanner lens dome glowing soft red (1:1)"],
        ["presence_sensor", "sensor", 4, "tiny curly black cable (3:4)"],
    ]),
    "groomers": ("Landscape 1536x1024 sheet. Two large machines side by side. Palette: cream and pale teal painted metal, brass trim.", [
        ["rancherstation", "station", 0, "LEFT, tall automatic critter grooming station (2:3): a tall cabinet on a sturdy pedestal, three robotic arms ending in a round rotating brush, a comb and a spray nozzle folded at the front, shelves with tonic bottles, a coiled hose on the side, a control panel with buttons, no people"],
        ["rancherstation_aquatic", "station", 0, "RIGHT, automatic aquatic critter grooming station (5:6): a rounded pontoon platform base with a pale teal hull, on top a curved canopy arm holding a rotating brush and a spray nozzle, bottles on a side shelf, a small fish emblem lamp on the canopy, no people"],
    ]),
    "shearer": ("Landscape 1536x1024 sheet. Palette: steel grey and olive green painted metal with copper accents. Theme: automatic critter shearing machine.", [
        ["shearing_station", "ground_unit", 0, "control pillar standing on a small round foot: a tall capsule-shaped housing with a big round red lamp lens near the bottom and three small round indicator holes above it (2:3)"],
        ["shearing_station", "gate_ul", 0, "low trapezoid floor gate where the critter stands, metal plates with three vertical slots, wider than tall (2:1)"],
        ["shearing_station", "gate_ol_fg", 0, "front panel of the same gate, a slightly smaller trapezoid with the same slots (5:3)"],
        ["shearing_station", "gate_ol_fg", 1, "the same gate front panel drawn tilted open as a slanted parallelogram (6:5)"],
        ["shearing_station", "blade_unit_1", 0, "round overhead shearing head housing: a wide flat drum with a dark display slot on its front rim (3:2)"],
        ["shearing_station", "blade_unit_2", 0, "short vertical copper piston sleeve (5:6)"],
        ["shearing_station", "blade_unit_3", 0, "small copper piston rod segment (5:6)"],
        ["shearing_station", "mech_arm", 0, "long jointed robot arm: a horizontal beam with an elbow joint bending down into a forearm ending in a green clamp cuff (1:1)"],
        ["shearing_station", "arm_front", 0, "short bent robot forearm segment with a green cuff at the end (3:4)"],
        ["shearing_station", "blade_off", 0, "folded pair of shear blades, closed scissor clippers (1:1)"],
        ["shearing_station", "pipe_1", 0, "short horizontal grey pipe segment with a flange (2:1)"],
        ["shearing_station", "pipe_2", 0, "angled grey pipe elbow going down and right (4:5)"],
        ["shearing_station", "pipe_3", 0, "short vertical grey pipe stub (2:3)"],
    ]),
    "shearer_aquatic": ("Landscape 1536x1024 sheet. Palette: sunflower yellow and orange painted metal, dark grey joints. Theme: automatic aquatic critter shearing machine.", [
        ["shearing_station_aquatic", "ground_unit", 0, "long low sloped hull of an aquatic machine, like a yellow boat-shaped base with a raised round porthole tower at the right end and a cyan rivet lamp (7:5)"],
        ["shearing_station_aquatic", "ground_unit", 1, "round glass dome with a yellow lower half, the upper half is see-through glass filled with magenta except a white glare (1:1)"],
        ["shearing_station_aquatic", "ground_unit", 2, "the inside of the same dome: a round outline whose lower half holds a yellow bowl with dark brush strokes, upper half empty magenta (5:6)"],
        ["shearing_station_aquatic", "ground_unit_fg", 0, "front lip of the yellow hull, a long low sloped strip with a small round porthole bump at the right (2:1)"],
        ["shearing_station_aquatic", "ground_unit_fg", 1, "the same glass dome as before, front layer (1:1)"],
        ["shearing_station_aquatic", "ground_unit_back", 0, "small yellow trough seen from the front, a shallow tray wider than tall (2:1)"],
        ["shearing_station_aquatic", "blade_unit_1", 0, "round overhead shearing head, a fat yellow-orange striped drum with a grey lens ring and a small green light in the centre (4:3)"],
        ["shearing_station_aquatic", "mech_arm", 0, "small yellow oval arm joint segment with an orange stripe (2:3)"],
        ["shearing_station_aquatic", "mech_arm", 1, "short dark grey arm segment with a round end knuckle (2:3)"],
        ["shearing_station_aquatic", "arm_front", 0, "dark grey robot forearm with a round hinge at the bottom (1:2)"],
        ["shearing_station_aquatic", "arm_front", 1, "small yellow oval cap with an orange stripe (3:4)"],
        ["shearing_station_aquatic", "blade_off_l", 0, "three-bladed propeller shear head, grey, seen from the front (1:1)"],
        ["shearing_station_aquatic", "pipe_1", 0, "chunky grey nozzle clamp with a hose fitting (4:3)"],
        ["shearing_station_aquatic", "pipe_2", 0, "yellow capsule-shaped arm segment with two grey bolts (5:9)"],
        ["shearing_station_aquatic", "pipe_3", 0, "small grey pipe stub (3:5)"],
    ]),
    "milker": ("Landscape 1536x1024 sheet. Palette: pale blue-grey metal, teal and brass. Theme: automatic critter milking rack.", [
        ["milking_station", "part", 1, "tall frosted milk canister with a metal neck (2:5)"],
        ["milking_station", "part", 2, "small domed canister lid (5:2)"],
        ["milking_station", "part", 3, "plain milk bottle (1:2)"],
        ["milking_station", "part", 4, "tall thin vertical support post with brass caps at both ends (1:4)"],
        ["milking_station", "part", 5, "taller thin vertical support post with a brass cap at the top (1:5)"],
        ["milking_station", "part", 6, "long horizontal shelf rail with brass rings (6:1)"],
        ["milking_station", "part", 7, "long thin horizontal shelf bar (7:1)"],
        ["milking_station", "part", 8, "teal wire-mesh crate with two bottle caps sticking up on top (1:1)"],
        ["milking_station", "part", 9, "the same crate, pale silver mesh (1:1)"],
        ["milking_station", "part", 10, "the same crate, olive khaki mesh (1:1)"],
        ["milking_station", "funnel", 0, "brass milking funnel sitting on a small glass collection box (5:4)"],
        ["milking_station", "funnel", 1, "brass funnel alone, wide cone with a short spout (5:3)"],
        ["milking_station", "stool", 0, "round padded stool on a black hourglass pedestal, red cushion (4:5)"],
    ]),
    "milker_aquatic_a": ("Landscape 1536x1024 sheet. Palette: mustard yellow metal, steel grey, deep blue. Theme: automatic aquatic critter milking machine.", [
        ["milking_station_aquatic", "casing", 0, "big zig-zag machine frame: two parallel yellow girders stepping down from upper right to lower left like a staircase, with small red and blue indicator lamps and arrow markings (1:1)"],
        ["milking_station_aquatic", "globe", 0, "big glass sphere tank with a yellow lower band and a small jeweled cap on top, inside is see-through magenta except a white glare (1:1)"],
        ["milking_station_aquatic", "globe", 1, "yellow bowl shape, the liquid surface inside the sphere, with dark brush strokes (2:1)"],
        ["milking_station_aquatic", "globe", 2, "flat round deep blue water disc with a lighter blue rim (1:1)"],
        ["milking_station_aquatic", "globe", 3, "small orange knob on a thin black stalk (1:2)"],
        ["milking_station_aquatic", "back_panel", 0, "grey metal back plate with a slanted top edge and rivets (3:4)"],
        ["milking_station_aquatic", "back_panel", 1, "slanted grey metal plate (7:8)"],
        ["milking_station_aquatic", "back_panel", 2, "tall grey plate with two tool clips (3:5)"],
        ["milking_station_aquatic", "back_panel", 3, "small grey bracket with a lever (1:1)"],
        ["milking_station_aquatic", "top_end", 0, "yellow end cap block with two screws (4:3)"],
        ["milking_station_aquatic", "bottom_end", 0, "yellow flat foot plate with a gauge (2:1)"],
    ]),
    "milker_aquatic_b": ("Landscape 1536x1024 sheet. Palette: mustard yellow metal, steel grey, deep blue. Theme: automatic aquatic critter milking machine parts.", [
        ["milking_station_aquatic", "bottle", 0, "frosted grey-blue bottle (1:2)"],
        ["milking_station_aquatic", "bottle", 1, "the same bottle with a darker band (1:2)"],
        ["milking_station_aquatic", "funnel", 0, "wide yellow funnel bowl seen from the front (2:1)"],
        ["milking_station_aquatic", "funnel_fg", 0, "front rim of the same yellow funnel, a thin curved crescent lip (2:1)"],
        ["milking_station_aquatic", "top_casing", 0, "small flat yellow diamond-shaped plate (2:1)"],
        ["milking_station_aquatic", "brace", 0, "short grey bolt brace with a round head (2:1)"],
        ["milking_station_aquatic", "clasp", 0, "grey band clamp seen from the front (3:2)"],
        ["milking_station_aquatic", "clasp", 1, "slightly larger grey band clamp (4:3)"],
        ["milking_station_aquatic", "plug_cuff", 0, "small grey plug cuff, a short cone (4:3)"],
        ["milking_station_aquatic", "funnel_tube", 0, "chunky grey tube elbow with a ribbed cuff (4:5)"],
        ["milking_station_aquatic", "funnel_tube", 1, "long thin dark grey tube, slightly bent (1:4)"],
        ["milking_station_aquatic", "funnel_tube", 2, "short dark grey tube with a hook top (2:5)"],
    ]),
    "fertilizer": ("Landscape 1536x1024 sheet. Palette: sand beige and dusty blue painted metal. Theme: automatic plant fertilizer spreader.", [
        ["conveyor_transferarm", "arm", 0, "vertical spreader arm: a long dusty blue tube with a wide hopper funnel at the top and a small nozzle at the bottom (5:9)"],
        ["conveyor_transferarm", "base", 0, "sand beige hub housing, a squarish box with rounded corners and a small socket at the bottom (5:6)"],
        ["conveyor_transferarm", "sidething", 0, "side module with a small screen, a yellow gauge and a short antenna, with a ribbed connector pipe on its right (1:1)"],
        ["conveyor_transferarm", "sidething", 1, "side module with two round dark vents and a ribbed connector pipe on its right (7:6)"],
        ["conveyor_transferarm", "sidething", 2, "the first side module again with its antenna light lit yellow (1:1)"],
        ["conveyor_transferarm", "tube", 0, "short curved ribbed blue hose (8:5)"],
    ]),
    "harvester": ("Landscape 1536x1024 sheet. Palette: leaf green and warm brown painted metal, brass bolts. Theme: automatic crop harvester with a cutting arm.", [
        ["harvester", "arm", 0, "vertical harvester arm: a long leaf-green tube with a sickle-like curved blade head at the top and a small pivot ring at the bottom (5:9)"],
        ["harvester", "base", 0, "warm brown hub housing, a squarish box with rounded corners and a small socket at the bottom (5:6)"],
        ["harvester", "sidething", 0, "side module with a small screen, a green gauge and a short antenna, with a ribbed connector pipe on its right (1:1)"],
        ["harvester", "sidething", 1, "side module with a crop basket grille and a ribbed connector pipe on its right (7:6)"],
        ["harvester", "sidething", 2, "the first side module again with its antenna light lit green (1:1)"],
        ["harvester", "tube", 0, "short curved ribbed green hose (8:5)"],
    ]),
    "feeders": ("Landscape 1536x1024 sheet. Palette: teal and cream painted metal, copper trim. Theme: automatic critter feeders.", [
        ["feeder", "top", 0, "feeder hopper head: a rounded box with a small glass window on top, a big round copper food chute hatch on the front, small indicator lights (1:1)"],
        ["feeder", "back", 0, "tall narrow vertical support post (1:3)"],
        ["feeder", "base", 0, "low flat floor trough, a long tray slightly wider at the top (10:3)"],
        ["feeder", "spout", 0, "short stack of three flat metal rings, a spout collar (2:1)"],
        ["fishfeeder", "bulb", 0, "round glass food globe with a teal metal cap and teal bottom band, the glass is see-through magenta except a white glare (1:1)"],
        ["fishfeeder", "feederbody", 0, "flared teal pedestal neck with a round dial on the front (1:1)"],
        ["fishfeeder", "tile_fg", 0, "square stone and metal base block with a fish emblem engraved on the front (1:1)"],
        ["fishfeeder", "bottom", 0, "long jointed teal dispenser lever with a small scoop at its lower end, lying diagonal (4:5)"],
    ]),
    "incubator_scrubber": ("Landscape 1536x1024 sheet. Palette: warm cream and soft coral painted metal, steel grey. Theme: egg incubator and a life support air scrubber.", [
        ["incubator", "base", 0, "incubator pedestal: a wide drum-shaped base with a round recessed nest ring on top and stepped feet (4:3)"],
        ["incubator", "fishbowl_fg", 0, "big glass dome, only a thin white outline and two white glare streaks, everything inside is flat magenta (1:1)"],
        ["incubator", "fishbowl_rear", 0, "back half of a glass dome, a pale grey translucent cap shape with a flat bottom edge (6:5)"],
        ["incubator", "fishbowl_rear", 1, "a glass dome tilted open on a hinge, pale grey (10:9)"],
        ["incubator", "button", 0, "small coral push button block (2:1)"],
        ["incubator", "duct", 0, "small round air duct vent with a grille (1:1)"],
        ["incubator", "tube", 0, "short ribbed flexible steel hose curving down (2:3)"],
        ["incubator", "vent", 0, "long thin curved vent strip with slits (4:1)"],
        ["co2scrubber", "box", 0, "coral metal machine box with rounded corners, rivets and a round brass fan grille on the front (1:1)"],
        ["co2scrubber", "bowl01", 0, "round glass flask on a short brass neck and foot, the inside is see-through magenta (3:4)"],
        ["co2scrubber", "tube", 0, "wide stack of dark ribbed bellows rings (4:3)"],
        ["co2scrubber", "pipe", 0, "short brown pipe elbow with a flange clamp (4:3)"],
        ["co2scrubber", "base", 0, "short brass foot rail with two rivets (5:2)"],
        ["co2scrubber", "base", 1, "long brass foot rail with four rivets (4:1)"],
    ]),
}

# (kanim, symbol, slot) -> (kanim, symbol, slot) of a part listed above whose image is reused.
REUSE = {
    ("conveyor_transferarm", "arm_target", 0): ("conveyor_transferarm", "arm", 0),
    ("harvester", "arm_target", 0): ("harvester", "arm", 0),
    ("shearing_station_aquatic", "arm_front_fg", 0): ("shearing_station_aquatic", "arm_front", 0),
    ("shearing_station_aquatic", "arm_front_fg", 1): ("shearing_station_aquatic", "arm_front", 1),
    ("shearing_station_aquatic", "blade_off_r", 0): ("shearing_station_aquatic", "blade_off_l", 0),
    ("shearing_station_aquatic", "blade_off_fg", 0): ("shearing_station_aquatic", "blade_off_l", 0),
}

# Build -> vanilla kanim it overrides; each build becomes ranchplus_<build>_kanim.
BUILDS = {
    "critter_sensor": "critter_sensor",
    "presence_sensor": "presence_sensor",
    "rancherstation": "rancherstation",
    "rancherstation_aquatic": "rancherstation_aquatic",
    "shearing_station": "shearing_station",
    "shearing_station_aquatic": "shearing_station_aquatic",
    "milking_station": "milking_station",
    "milking_station_aquatic": "milking_station_aquatic",
    "conveyor_transferarm": "conveyor_transferarm",
    "harvester": "conveyor_transferarm",
    "feeder": "feeder",
    "fishfeeder": "fishfeeder",
    "incubator": "incubator",
    "co2scrubber": "co2scrubber",
}


def prompt(sheet):
    palette, parts = SHEETS[sheet]
    lines = ["Generate one image: " + STYLE + palette,
             "Arrange the %d parts in a neat grid in reading order (left to right, then the next row): " % len(parts)]
    for i, (_k, _s, _f, desc) in enumerate(parts, 1):
        lines.append("%d) %s." % (i, desc))
    return " ".join(lines)


if __name__ == "__main__":
    import sys
    print(prompt(sys.argv[1]))
