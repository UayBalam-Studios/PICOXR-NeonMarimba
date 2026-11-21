"""Kiosco de Jovel's bandstand (PRD GM-35; the Kiosco feature, part 2; rebuilt in the Kiosco realism feature, part 1):
the octagonal deck of cement tiles (mosaicos de pasta: a quarter rosette in each 20 cm tile, four tiles to a rosette)
with the PEJEL frieze round its fascia; the railing in cast iron (a moulded handrail on a top rail, a bottom rail,
square balusters between bays, each bay a cast PEJEL rosette held by C-scrolls: the full pattern on the three faces in
front of the player, a lighter one behind); eight cast-iron columns at the octagon's corners (a square plinth, an Attic
base, a fluted shaft with a swell, a banded collar, an astragal, a bell capital in two rings of acanthus leaves with
corner volutes under a square abacus, an uplight at its foot); the moulded eave beam with the brocade frieze in its
inner face; pierced iron spandrels between the columns (an arched chord, scrolls, a rosette and a drop); the roof's
pressed-metal valance round the eave, scalloped, with turned drops; and opal globe lamps on scrolled brackets.

Light comes from real fixtures, never outlines: the railing's scrollwork is lit from an LED strip under the handrail,
each column from the uplight at its foot, the spandrels from a cove under the beam, the valance from behind the eave;
their slot weights fall off from the fixture across what it lights (`KPart.washing`), on AR_KioscoIron's three rows.

Texture sets (all canvas rows, row 0 = v 0):
- KioscoTiles (2048², 1.6 m a repeat: 8 × 8 tiles of 20 cm): a two-colour Jovel rosette in oxblood and charcoal on a
  cream field with ochre petals and a sage border line, each tile a little uneven in tint and level, the glaze worn
  pale where feet go, the grout sunk and dirty, fine scuffs.
- KioscoIron (1024², 1 m per repeat): dark green paint over cast iron, its orange peel, sand-cast pitting under it, chips
  to bare iron with rust in them and streaks running from them; its emissive map is the paint lit (the fixtures' washes).
- KioscoLattice (512², one repeat across a panel bay): the PEJEL lattice's bars (AlbedoA) for the fences round the
  kiosk's body, the planters and the benches; no glowing lines.
- KioscoLace (1024 × 512): the valance's pressed sheet, four scallops across (1.2 m), v from the eave down: embossed
  beads and rims, punched holes (AlbedoA), the paint lit its emissive map.
- KioscoBrocade (1024²): the PEJEL frieze tile (_brocade.draw) stencilled in muted weavers' colours on an aged cream
  ground across the top 292 rows, tiling in u, lit from below (its emissive falls off up the band); the medallion.
- KioscoLeds (512²): kk.LEDS's bands: an LED strip, a neon core, frosted lens (bright and dim), a window's warm panes
  behind glazing bars, the vane's N S E O.

Modules (standalone frame through KPart):
- Deck (AR_KioscoTiles): the top fan (UV p / 1.6) and the soffit, lightmapped.
- Brocade (AR_KioscoBrocade): the fascia's frieze (slot FASCIA) and the eave beam's (slot EAVE, inner face).
- Iron (AR_KioscoIron, slots RAIL / COLUMN / BRACKET washed): the deck's edge bars, the railing, the columns and their
  uplights' bodies, the beam, the spandrels, the valance's drops, the globes' brackets. True-scale UVs (1 m a repeat).
- Lace (AR_KioscoLace, two-sided, probe-lit): the valance (slot VALANCE, washed from the eave).
- Globes (AR_KioscoLamps, slot STEADY): the opal globes and the uplights' lenses on the lens's bright stretch.
- Halos (AR_KioscoHalo glow, Round): a 1 m card behind each globe, facing the middle; vertex colour #ffd9a0."""

import math

import numpy as np

import _brocade as brocade
import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6101
BUDGETS = {"Deck": 600, "Brocade": 200, "Iron": 76000, "Lace": 4000, "Globes": 3500, "Halos": 50}
IRON_TILE = 1.0
TILE_REPEAT = 1.6        # metres per KioscoTiles repeat (8 × 8 tiles of 20 cm)
FRIEZE_H = 0.16          # the eave frieze's height (plaza.js fH)
ARCH_H = 0.77            # the spandrels' depth below the beam at the columns
SCALLOP = 0.3            # the valance's scallop
VALANCE_SHEET = 1.2      # metres of valance across KioscoLace (four scallops)
VALANCE_H = 0.36         # the valance's depth from the eave at the scallops' lowest points

UP = [0.0, 1.0, 0.0]


def build(ctx):
    nm.reset_scene(SEED)
    tile_maps(ctx)
    iron_maps(ctx)
    lattice_maps(ctx)
    lace_maps(ctx)
    brocade_maps(ctx)
    led_maps(ctx)

    L = kk.L_()
    K = L["kiosk"]
    entries = [kk.export(ctx, deck(K), "Deck", BUDGETS["Deck"])]
    entries.append(kk.export(ctx, brocade_part(K), "Brocade", BUDGETS["Brocade"]))
    entries.append(kk.export(ctx, iron(K, L), "Iron", BUDGETS["Iron"]))
    entries.append(kk.export(ctx, lace(K), "Lace", BUDGETS["Lace"], lightmapped=False))
    entries.append(kk.export(ctx, globes(K), "Globes", BUDGETS["Globes"]))
    entries.append(kk.export(ctx, halos(K), "Halos", BUDGETS["Halos"], lightmapped=False))
    kk.write_sidecar(ctx, entries, "KioscoTiles")


# ---------------------------------------------------------------- the washes (fixtures' light, per vertex)


def rail_wash(p):
    """The LED strip under the handrail lights the scrollwork below it, most just under the rail."""
    railH = kk.L_()["kiosk"]["railH"]
    t = min(1.0, max(0.0, (p[1] - 0.08) / (railH - 0.12)))
    return (0.08 + 0.92 * t ** 1.6, 0.0, 0.0)


def column_wash(p):
    """Each column's uplight stands at its foot on the bandstand's side: the shaft is brightest low on the face toward
    the middle, fading up the flutes and round to the plaza's side; the capital catches a little."""
    K = kk.L_()["kiosk"]
    az = kk.az_of(p[0], p[2])
    k = round((az / kk.DEG - 22.5) / 45.0) % 8
    c = kk.at_az(kk.v_az(k), K["colR"], 0.0)
    dx, dz = p[0] - c[0], p[2] - c[2]
    radial = math.hypot(dx, dz) or 1.0
    inward = (-c[0] * dx - c[2] * dz) / (radial * math.hypot(c[0], c[2]))
    lit = min(1.0, max(0.0, (inward + 0.35) / 1.35)) ** 1.5
    y = p[1]
    rise = kk.smooth(0.12, 0.55, y) * (1.0 - 0.72 * min(1.0, max(0.0, (y - 0.55) / 2.4)))
    if y > 2.85:
        rise = 0.32
    return (0.0, lit * rise, 0.0)


def bracket_wash(p):
    """The cove under the beam washes the spandrels down from the top."""
    K = kk.L_()["kiosk"]
    t = min(1.0, max(0.0, (p[1] - (K["colH"] - ARCH_H - 0.05)) / (ARCH_H + 0.05)))
    return (0.0, 0.0, 0.1 + 0.9 * t ** 1.3)


def valance_wash(p):
    """The valance is lit from behind the eave: brightest along its top."""
    K = kk.L_()["kiosk"]
    t = min(1.0, max(0.0, (p[1] - (K["eaveY"] - VALANCE_H)) / (VALANCE_H + 0.02)))
    return (0.25 + 0.75 * t ** 1.2, 0.0, 0.0)


# ---------------------------------------------------------------- geometry


def deck(K):
    p = kk.KPart("Deck")
    p.fan(kk.octagon(K["deckR"], 0.0), UP, lambda q: (q[0] / TILE_REPEAT, q[2] / TILE_REPEAT))
    # The soffit isn't seen from the bandstand: one plain spot of a tile's cream field.
    p.fan(kk.octagon(K["deckR"], -K["deckT"]), [0.0, -1.0, 0.0], lambda q: (0.0625, 0.07))
    return p


def brocade_part(K):
    p = kk.KPart("Brocade", uv=kk.frieze_uv())
    fascia_len = (K["deckT"] - 0.06) * 190.0 / 54.0
    hw, a = kk.half_w(K["deckR"]), kk.apo(K["deckR"])
    with p.slot(kk.BROCADE_FASCIA):
        for k in range(8):
            az = kk.f_az(k)
            with p.frame(kk.at_az(az, a, 0.0), kk.out_q(az)):
                u1 = 2 * hw / fascia_len
                p.quad_out([[-hw, -K["deckT"] + 0.03, 0], [hw, -K["deckT"] + 0.03, 0], [hw, -0.03, 0], [-hw, -0.03, 0]],
                           [(0, 1), (u1, 1), (u1, 0), (0, 0)], [0, 0, 1])
    f_len = FRIEZE_H * 190.0 / 54.0
    with p.slot(kk.BROCADE_EAVE):
        for k in range(8):
            az = kk.f_az(k)
            # The frieze sits in the beam's recessed band (the beam's inner face 9 cm in from its line), between columns.
            hw = kk.half_w(K["colR"]) - 0.09 * math.tan(22.5 * kk.DEG)
            with p.frame(kk.at_az(az, kk.apo(K["colR"]), 0.0), kk.out_q(az)):
                y0, y1, z = K["colH"] + 0.015, K["colH"] + 0.015 + FRIEZE_H, -0.092
                u1 = 2 * hw / f_len
                p.quad_out([[-hw, y0, z], [hw, y0, z], [hw, y1, z], [-hw, y1, z]], [(u1, 1), (0, 1), (0, 0), (u1, 0)], [0, 0, -1])
    return p


def iron(K, L):
    p = kk.KPart("Iron", tile=IRON_TILE)
    spot = L["spot"]
    deck_edge(p, K)
    with p.washing(rail_wash):
        for k in range(8):
            az = kk.f_az(k)
            centre = kk.at_az(az, kk.apo(K["railR"]), 0.0)
            d = math.hypot(centre[0] - spot[0], centre[2] - spot[2])
            railing_face(p, K, az, 0 if d < 4.0 else 1 if d < 5.0 else 2)
    for k in range(8):
        column(p, K, kk.v_az(k))
    beam(p, K)
    with p.washing(bracket_wash):
        for k in range(8):
            spandrel(p, K, kk.f_az(k))
    valance_drops(p, K)
    for k in range(8):
        globe_bracket(p, K, kk.v_az(k))
    return p


def deck_edge(p, K):
    """The deck's edge: two chamfered bars framing the fascia."""
    hw = kk.half_w(K["deckR"])
    for k in range(8):
        az = kk.f_az(k)
        with p.frame(kk.at_az(az, kk.apo(K["deckR"]) + 0.005, 0.0), kk.out_q(az)):
            for y in (-K["deckT"] + 0.03, -0.015):
                kk.sweep(p, [[-hw - 0.02, y, 0.0], [hw + 0.02, y, 0.0]], kk.rect(0.06, 0.06 if y < -0.1 else 0.03, 0.008), UP)


HANDRAIL = [(-0.035, -0.012), (-0.028, -0.022), (-0.012, -0.026), (0.012, -0.026), (0.028, -0.022), (0.035, -0.012),
            (0.036, 0.004), (0.03, 0.016), (0.018, 0.024), (0.0, 0.027), (-0.018, 0.024), (-0.03, 0.016), (-0.036, 0.004)]


def railing_face(p, K, az, level):
    """One face of the railing, in the face's frame (x along it, y up, z out): the handrail on its top rail, the bottom
    rail, the balusters between four bays, and each bay's cast pattern (level 0 the full one, in front of the player;
    1 beside, 2 behind)."""
    rh = K["railH"]
    hw = kk.half_w(K["railR"]) - 0.085
    out = [0.0, 0.0, 1.0]
    with p.frame(kk.at_az(az, kk.apo(K["railR"]), 0.0), kk.out_q(az)):
        kk.sweep(p, [[-hw, rh, 0.0], [hw, rh, 0.0]], HANDRAIL, UP)
        kk.sweep(p, [[-hw, rh - 0.048, 0.0], [hw, rh - 0.048, 0.0]], kk.rect(0.012, 0.04), UP)
        kk.sweep(p, [[-hw, 0.11, 0.0], [hw, 0.11, 0.0]], kk.rect(0.016, 0.044, 0.003), UP)
        bays = 4
        y0, y1 = 0.133, rh - 0.068
        to3d = kk.plane([0.0, 0.0, 0.0], [1.0, 0.0, 0.0], UP)
        for b in range(1, bays):
            x = -hw + 2 * hw * b / bays
            kk.sweep(p, [[x, y0, 0.0], [x, y1, 0.0]], kk.rect(0.02, 0.02, 0.002), out)
            p.box(x - 0.016, 0.5, -0.016, x + 0.016, 0.56, 0.016)
        for b in range(bays):
            xl, xr = -hw + 2 * hw * b / bays, -hw + 2 * hw * (b + 1) / bays
            bay(p, to3d, out, (xl + xr) / 2.0, (y0 + y1) / 2.0, xr - xl, y1 - y0, level)


def rosette(p, to3d, out, cx, cy, hw, hh):
    """A cast PEJEL rosette: a rhombus in a rhombus round a boss, its four eyes curling off the outer rhombus's sides."""
    for f in (1.0, 0.5):
        kk.sweep(p, [to3d(q) for q in kk.rhombus_path((cx, cy), hw * f, hh * f)], kk.rect(0.01, 0.014), out, closed=True)
    centre = to3d((cx, cy))
    p.sphere(centre, 0.018, 6, 4)
    for sx in (-1, 1):
        for sy in (-1, 1):
            a = (cx + sx * hw * 0.5, cy + sy * hh * 0.5)
            pts = [a] + kk.eye(a, kk._n2((sx * 0.7, sy * 0.7)), sx * sy, 0.022, 0.9, 5)
            kk.bar2d(p, to3d, pts, out, kk.rect(0.008, 0.012))


def bay(p, to3d, out, cx, cy, bw, bh, level):
    """A bay of the railing: the rosette in the middle; at level 0 a C-scroll in each quarter with its back to the frame;
    at levels 0 and 1 a C-scroll against each baluster with its eyes curling in; at levels 1 and 2 a bar from the
    rosette to each rail."""
    rhw, rhh = min(0.11, bw * 0.13), min(0.13, bh * 0.17)
    rosette(p, to3d, out, cx, cy, rhw, rhh)
    hx, hy = bw / 2.0, bh / 2.0
    if level == 0:
        for sx in (-1, 1):
            for sy in (-1, 1):
                a = (cx + sx * (rhw + 0.03), cy + sy * 0.035)
                b = (cx + sx * 0.04, cy + sy * (hy - 0.06))
                bulge = -0.06 if sx * sy > 0 else 0.06
                kk.bar2d(p, to3d, kk.scroll_path(kk.c_body(a, b, bulge, 6), 0.034, 0.042, 1.05, 1.15, 9), out)
    for sx in ((-1, 1) if level < 2 else ()):
        top = (cx + sx * (hx - 0.075), cy + hy * (0.62 if level == 0 else 0.7))
        bottom = (cx + sx * (hx - 0.075), cy - hy * (0.62 if level == 0 else 0.7))
        bulge = -0.05 if sx < 0 else 0.05
        kk.bar2d(p, to3d, kk.scroll_path(kk.c_body(top, bottom, bulge, 6), 0.04, 0.04, 1.1, 1.1, 9 if level == 0 else 7), out)
    if level > 0:
        # The lighter pattern behind the player: a straight bar from the rosette to each rail instead of the quarters.
        for sy in (-1, 1):
            kk.sweep(p, [to3d((cx, cy + sy * rhh)), to3d((cx, cy + sy * hy))], kk.rect(0.012, 0.016), out)


COLUMN_BASE = [(0.155, 0.06), (0.16, 0.072), (0.16, 0.098), (0.15, 0.112), (0.128, 0.118), (0.122, 0.135), (0.128, 0.152),
               (0.127, 0.165), (0.108, 0.176), (0.098, 0.19), (0.103, 0.205), (0.098, 0.218), (0.086, 0.228), (0.081, 0.255),
               (0.081, 0.3)]
COLLAR = [(0.0805, 1.13), (0.088, 1.14), (0.091, 1.16), (0.096, 1.18), (0.091, 1.2), (0.088, 1.22), (0.079, 1.23)]
ASTRAGAL = [(0.0685, 2.79), (0.077, 2.8), (0.08, 2.82), (0.077, 2.84), (0.066, 2.85)]
BELL = [(0.066, 2.85), (0.069, 2.94), (0.08, 3.06), (0.1, 3.18), (0.125, 3.28), (0.148, 3.34), (0.15, 3.36)]


def column(p, K, az):
    base = kk.at_az(az, K["colR"], 0.0)
    radial = [math.sin(az), 0.0, -math.cos(az)]
    with p.washing(column_wash):
        with p.frame(base, kk.in_q(az)):
            p.rbox(-0.17, 0.0, -0.17, 0.17, 0.06, 0.17, 0.008, 1)
        kk.lathe_at(p, base, COLUMN_BASE, 16, IRON_TILE)
        kk.fluted(p, base, 0.3, 2.79, 0.081, 0.0685, 16, 48, 4, depth=0.12, tile=IRON_TILE)
        kk.lathe_at(p, base, COLLAR, 16, IRON_TILE)
        kk.lathe_at(p, base, ASTRAGAL, 16, IRON_TILE)
        kk.lathe_at(p, base, BELL, 16, IRON_TILE)
        # Two rings of cast acanthus round the bell, the upper ring between the lower's leaves and curling further.
        p.double = True
        for ring, (y, r, length, width, curl, lean, offset) in enumerate(((2.85, 0.068, 0.2, 0.036, 0.55, 0.1, 0.0),
                                                                          (2.95, 0.074, 0.27, 0.042, 0.75, 0.22, 0.5))):
            for i in range(8):
                a = (i + offset) * kk.TAU / 8
                d = [math.cos(a), 0.0, math.sin(a)]
                kk.leaf(p, kk.vadd(base, [d[0] * r, y, d[2] * r]), d, width, length, curl, 2, 5, IRON_TILE, lean=lean)
        p.double = False
        # The volutes under the abacus's corners: an eye curling down from each corner, in the corner's vertical plane.
        for i in range(4):
            a = az + kk.TAU * (i + 0.5) / 4
            d = [math.sin(a), 0.0, -math.cos(a)]
            n = [math.cos(a), 0.0, math.sin(a)]
            to3d = kk.plane(base, d, UP)
            body = [(0.1, 3.15), (0.165, 3.26), (0.215, 3.33)]
            kk.bar2d(p, to3d, kk.scroll_path(body, 0.0, 0.042, 0.0, 1.25, 9), n, kk.rect(0.016, 0.024))
        with p.frame(kk.vadd(base, [0.0, 3.36, 0.0]), kk.in_q(az)):
            p.rbox(-0.18, 0.0, -0.18, 0.18, K["colH"] - 3.36, 0.18, 0.008, 1)
    # The uplight at the column's foot, on the bandstand's side, tilted up at the shaft.
    foot = kk.vadd(base, vscale_(radial, -0.27))
    head = kk.vadd(foot, kk.vadd(vscale_(radial, 0.035), [0.0, 0.07, 0.0]))
    p.cyl(foot, head, 0.03, 0.03, 12, caps=True)
    p.box(foot[0] - 0.02, 0.0, foot[2] - 0.02, foot[0] + 0.02, 0.012, foot[2] + 0.02)


def vscale_(v, s):
    return [v[0] * s, v[1] * s, v[2] * s]


def beam(p, K):
    """The eave beam over the columns, mitred round the octagon: a plain soffit, the outer face under a small cornice,
    and its inner face (the bandstand's) a bead, the frieze's recessed band and an ovolo under the cornice."""
    h = K["colH"]
    profile = [(-0.085, h), (0.085, h), (0.088, h + 0.012), (0.088, h + 0.165), (0.1, h + 0.175), (0.112, h + 0.188),
               (0.112, h + 0.2), (-0.112, h + 0.2), (-0.114, h + 0.19), (-0.104, h + 0.182), (-0.096, h + 0.178),
               (-0.09, h + 0.175), (-0.09, h + 0.015), (-0.097, h + 0.011), (-0.1, h + 0.006), (-0.094, h + 0.001),
               (-0.085, h)]
    kk.moulding(p, profile, kk.octagon(K["colR"], 0.0), closed=True)


def spandrel(p, K, az):
    """The pierced spandrel between two columns: an arched chord (doubled), a C-scroll and an S-scroll in each haunch,
    a rosette at the crown, a turned drop under it."""
    h = K["colH"]
    hw = kk.half_w(K["colR"]) - 0.08
    out = [0.0, 0.0, 1.0]

    def chord(x, lift=0.0):
        u = x / hw
        return h - ARCH_H * (1.0 - 0.72 * math.sqrt(max(0.0, 1.0 - u * u))) + lift

    with p.frame(kk.at_az(az, kk.apo(K["colR"]), 0.0), kk.out_q(az)):
        to3d = kk.plane([0.0, 0.0, 0.0], [1.0, 0.0, 0.0], UP)
        xs = [-hw + 2 * hw * k / 16 for k in range(17)]
        kk.sweep(p, [to3d((x, chord(x))) for x in xs], kk.rect(0.014, 0.022), out)
        inner = [x * 0.93 for x in xs]
        kk.sweep(p, [to3d((x, chord(x / 0.93, 0.075))) for x in inner], kk.rect(0.01, 0.016), out)
        for s in (-1, 1):
            a = (s * hw * 0.94, chord(hw * 0.94, 0.13))
            b = (s * hw * 0.66, h - 0.075)
            kk.bar2d(p, to3d, kk.scroll_path(kk.c_body(a, b, -0.07 * s, 6), 0.07, 0.05, 1.15, 1.1, 9), out)
            c = (s * hw * 0.6, chord(hw * 0.6, 0.1))
            d = (s * hw * 0.17, h - 0.055)
            kk.bar2d(p, to3d, kk.scroll_path(kk.s_body(c, d, -0.03 * s, 8), 0.036, 0.03, 1.1, 1.0, 7), out,
                     kk.rect(0.01, 0.014))
        crown = chord(0.0, 0.075)
        rosette(p, to3d, out, 0.0, (crown + h) / 2.0, 0.085, (h - crown) * 0.42)
        # A gallery of cast rings in the band between the inner chord and the beam, either side of the rosette.
        x = 0.16
        while x < hw * 0.5:
            gap = h - 0.012 - chord(x / 0.93, 0.075)
            r = min(0.05, gap / 2.0 - 0.006)
            if r < 0.026:
                break
            for s in (-1, 1):
                cy = chord(x / 0.93, 0.075) + 0.006 + r
                kk.sweep(p, [to3d((s * x + r * math.cos(kk.TAU * i / 8), cy + r * math.sin(kk.TAU * i / 8))) for i in range(8)],
                         kk.rect(0.008, 0.012), out, closed=True)
            x += 2.0 * r + 0.012
        drop = to3d((0.0, chord(0.0)))
        kk.lathe_at(p, drop, [(0.0, 0.0), (0.012, -0.006), (0.018, -0.03), (0.011, -0.06), (0.02, -0.09), (0.014, -0.12),
                              (0.0, -0.14)], 6, IRON_TILE)


def scallops(K, k):
    """A valance face's scallops: (A, B, count, lowest(x)) along the eave from corner k − 1 to corner k."""
    A, B = kk.at_az(kk.v_az(k - 1), K["roofR"], 0.0), kk.at_az(kk.v_az(k), K["roofR"], 0.0)
    length = math.hypot(B[0] - A[0], B[2] - A[2])
    count = max(1, round(length / SCALLOP))
    return A, B, length, count


def valance_bottom(K, phase):
    """The valance's lower edge at a phase across a scallop (0..1): a lobe hanging between pointed cusps."""
    return K["eaveY"] - 0.15 - (VALANCE_H - 0.15) * math.sin(math.pi * phase) ** 0.65


def valance_drops(p, K):
    """A turned drop under every other scallop's lowest point."""
    for k in range(8):
        A, B, length, count = scallops(K, k)
        for i in range(1, count, 3):
            t = (i + 0.5) / count
            q = [A[0] + (B[0] - A[0]) * t, valance_bottom(K, 0.5), A[2] + (B[2] - A[2]) * t]
            kk.lathe_at(p, q, [(0.0, 0.0), (0.012, -0.018), (0.008, -0.045), (0.015, -0.065), (0.0, -0.09)], 5, IRON_TILE)


def globe_bracket(p, K, az):
    """The globe's bracket outside each column: a scrolled arm and a straight stay from the shaft to the fitter."""
    radial = [math.sin(az), 0.0, -math.cos(az)]
    tangent = [math.cos(az), 0.0, math.sin(az)]
    to3d = kk.plane([0.0, 0.0, 0.0], radial, UP)
    r0 = K["colR"]
    body = [(r0 + 0.07, 2.66), (r0 + 0.17, 2.72), (r0 + 0.25, 2.83), (r0 + 0.27, 2.92)]
    kk.bar2d(p, to3d, kk.scroll_path(body, 0.035, 0.0, 1.2, 0.0, 9), tangent, kk.rect(0.016, 0.022, 0.004))
    kk.sweep(p, [to3d((r0 + 0.075, 2.95)), to3d((r0 + 0.25, 2.95))], kk.rect(0.012, 0.016), tangent)
    kk.lathe_at(p, to3d((r0 + 0.27, 2.905)), [(0.0, 0.0), (0.03, 0.0), (0.045, 0.018), (0.062, 0.045), (0.066, 0.06),
                                              (0.058, 0.066)], 12, IRON_TILE)


def lace(K):
    """The valance: a pressed sheet round the eave, its top along the eave, its lower edge in scallops (the shape is the
    geometry, the punched holes the sheet's alpha), lit from behind the eave."""
    p = kk.KPart("Lace", double=True)
    yt = K["eaveY"] + 0.02
    with p.slot(kk.LACE_VALANCE), p.washing(valance_wash):
        for k in range(8):
            A, B, length, count = scallops(K, k)
            out = [math.sin(kk.f_az(k)), 0.0, -math.cos(kk.f_az(k))]
            mid = yt - 0.15

            def at(t):
                return A[0] + (B[0] - A[0]) * t, A[2] + (B[2] - A[2]) * t

            def quad(t0, t1, u0, u1, ya0, ya1, yb0, yb1):
                (x0, z0), (x1, z1) = at(t0), at(t1)
                p.quad_out([[x0, yb0, z0], [x1, yb1, z1], [x1, ya1, z1], [x0, ya0, z0]],
                           [(u0, (yt - yb0) / VALANCE_H), (u1, (yt - yb1) / VALANCE_H), (u1, (yt - ya1) / VALANCE_H),
                            (u0, (yt - ya0) / VALANCE_H)], out)

            # Each scallop is a quarter of the sheet: its band one quad, its lobe six down the scallop's curve.
            cols = 6
            for i in range(count):
                quad(i / count, (i + 1) / count, i / 4.0, (i + 1) / 4.0, yt, yt, mid, mid)
                for c in range(cols):
                    t0, t1 = (i + c / cols) / count, (i + (c + 1) / cols) / count
                    quad(t0, t1, (i + c / cols) / 4.0, (i + (c + 1) / cols) / 4.0, mid, mid,
                         valance_bottom(K, c / cols), valance_bottom(K, (c + 1) / cols))
    return p


def globes(K):
    p = kk.KPart("Globes", uv=kk.lens_uv())
    with p.slot(kk.LAMP_STEADY):
        for k in range(8):
            az = kk.v_az(k)
            p.sphere(kk.at_az(az, K["colR"] + 0.27, 3.04), 0.125, 16, 10)
            # The uplight's lens, facing up at the shaft.
            radial = [math.sin(az), 0.0, -math.cos(az)]
            foot = kk.vadd(kk.at_az(az, K["colR"], 0.0), vscale_(radial, -0.27))
            head = kk.vadd(foot, kk.vadd(vscale_(radial, 0.036), [0.0, 0.072, 0.0]))
            d = kk.vnorm(kk.vsub(head, foot))
            p.cyl(kk.vsub(head, vscale_(d, 0.002)), kk.vadd(head, vscale_(d, 0.001)), 0.026, 0.024, 10, caps=True)
    return p


def halos(K):
    p = kk.KPart("Halos", glow=True)
    p.slots = tuple(kk.lin("#ffd9a0"))
    for k in range(8):
        az = kk.v_az(k)
        with p.frame(kk.at_az(az, K["colR"] + 0.2, 3.04), kk.in_q(az)):
            p.face([[-0.5, -0.5, 0], [0.5, -0.5, 0], [0.5, 0.5, 0], [-0.5, 0.5, 0]], [(0, 1), (1, 1), (1, 0), (0, 0)])
    return p


# ---------------------------------------------------------------- maps


def lin_hex(colour):
    return np.array(kk.lin(colour))


def tile_pattern(s):
    """One 20 cm tile (s px): a quarter rosette round its top-left corner (four tiles make a 40 cm rosette), a small
    quarter disc in the opposite corner (a little rosette where four tiles' far corners meet), a sage line round it."""
    cv = kk.Canvas(s, s, "#d6ccb4")
    k = s / 256.0
    cv.fill_circle(0, 0, 128 * k, "#7b3427")
    cv.fill_circle(0, 0, 112 * k, "#d6ccb4")
    for i in range(5):
        a = (i + 0.5) * math.pi / 2 / 5
        cv.fill_ellipse(math.cos(a) * 80 * k, math.sin(a) * 80 * k, 22 * k, 9 * k, a, "#b98a3e")
    cv.fill_circle(0, 0, 50 * k, "#2c2825")
    cv.fill_circle(0, 0, 30 * k, "#7b3427")
    cv.fill_circle(0, 0, 12 * k, "#b98a3e")
    cv.fill_circle(s, s, 46 * k, "#2c2825")
    cv.fill_circle(s, s, 28 * k, "#b98a3e")
    cv.stroke([(9 * k, s - 9 * k), (s - 9 * k, s - 9 * k)], 3 * k, "#6f7d63")
    cv.stroke([(s - 9 * k, 9 * k), (s - 9 * k, s - 9 * k)], 3 * k, "#6f7d63")
    cv.stroke([(9 * k, 9 * k), (9 * k, s - 9 * k)], 3 * k, "#6f7d63")
    cv.stroke([(9 * k, 9 * k), (s - 9 * k, 9 * k)], 3 * k, "#6f7d63")
    return cv.linear()


def tile_maps(ctx):
    """Cement tiles at true scale (2048 over 1.6 m: 0.78 mm a texel), the tiles turned so their quarters meet in
    rosettes, and the texture-quality pass kept quiet: each tile its own faint tint and tilt, the glaze worn pale where
    feet go, the grout sunk 0.6 mm and dirty, fine scuffs, no blotches."""
    n = 2048
    tiles = 8
    s = n // tiles
    texel = TILE_REPEAT * 1000.0 / n
    one = tile_pattern(s)
    albedo = np.zeros((n, n, 3))
    turns = ((0, 3), (1, 2))
    for j in range(tiles):
        for i in range(tiles):
            albedo[j * s:(j + 1) * s, i * s:(i + 1) * s] = np.rot90(one, turns[j % 2][i % 2])
    rng = np.random.default_rng(SEED + 1)
    X, Y = np.meshgrid(np.arange(n), np.arange(n))
    ids = (Y // s) * tiles + (X // s)
    tint = selva.ids_random(ids, rng, tiles * tiles)
    tilt_x, tilt_y = selva.ids_random(ids, rng, tiles * tiles) - 0.5, selva.ids_random(ids, rng, tiles * tiles) - 0.5
    gx, gy = np.minimum(X % s, s - 1 - X % s), np.minimum(Y % s, s - 1 - Y % s)
    joint = np.clip(1.0 - (np.minimum(gx, gy) - 1.5) / 2.0, 0.0, 1.0)
    edge = np.clip(1.0 - (np.minimum(gx, gy) - 3.0) / 5.0, 0.0, 1.0)
    wear = selva.smoothstep(0.52, 0.8, kk.noise((n, n), SEED + 2, beta=3.4, low_cut=1.5))
    grain = selva.blur(kk.noise((n, n), SEED + 3, beta=2.2, low_cut=24.0), 1.0)
    scuffs = selva.scratches((n, n), (1600.0, 1600.0), rng, 220, (12.0, 70.0), half_mm=0.8, value=(0.15, 0.5))
    grout = lin_hex("#5f574c") * (0.85 + 0.3 * grain[..., None])
    albedo = albedo * (0.96 + 0.08 * tint)[..., None]
    albedo = albedo * (1.0 - 0.12 * wear[..., None]) + 0.12 * wear[..., None] * lin_hex("#cbbfa6")
    albedo = albedo * (1.0 + 0.08 * scuffs[..., None]) * (0.97 + 0.06 * grain[..., None])
    albedo = albedo * (1.0 - 0.15 * edge[..., None])
    albedo = albedo * (1.0 - joint[..., None]) + grout * joint[..., None]
    height = (0.6 * (1.0 - joint) * (1.0 + 0.25 * (tilt_x * (X % s - s / 2) + tilt_y * (Y % s - s / 2)) / s)
              - 0.25 * edge + 0.03 * (grain - 0.5) - 0.03 * scuffs)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.4, crease=0.08)
    roughness = np.clip(0.42 + 0.14 * wear + 0.05 * (grain - 0.5) + 0.4 * joint + 0.1 * scuffs, 0.08, 1.0)
    kk.save_set(ctx, "KioscoTiles", albedo, height, occlusion, roughness, texel_mm=(texel, texel))


def iron_maps(ctx):
    """Dark green paint over sand-cast iron, true scale (about 1 mm a texel): the paint's orange peel, the casting's
    pitting under it, chips to bare iron in smooth flakes (beta 3.2) with rust in the chips and in the deeper pits, rust
    streaks running down from the chips. The emissive map is the paint lit (its own colour, six times the paint's), for
    the washes of the fixtures that light the iron (the slot weights carry the falloff), so lit iron reads as iron."""
    n = 1024
    texel = IRON_TILE * 1000.0 / n
    paint = lin_hex("#1c2c23")
    bare = lin_hex("#2d2b28")
    rust = lin_hex("#5a2e18")
    casting = selva.blur(kk.noise((n, n), SEED + 11, beta=2.6, low_cut=6.0), 1.2)
    peel = selva.blur(kk.noise((n, n), SEED + 17, beta=2.0, low_cut=40.0), 1.5)
    f1, _, _ = selva.cells((n, n), (40, 40), np.random.default_rng(SEED + 12))
    pits = selva.smoothstep(0.16, 0.05, f1) * selva.smoothstep(0.45, 0.6, kk.noise((n, n), SEED + 13, beta=3.0, low_cut=3.0))
    chips = kk.paint_chips((n, n), SEED + 14, coverage=0.025)
    rusty = chips * selva.smoothstep(0.5, 0.7, kk.noise((n, n), SEED + 15, beta=3.0, low_cut=4.0))
    streaks = selva.blur(selva.run_down(rusty, 90.0, down=-1), (3.0, 1.0)) * (1.0 - chips) * 0.3
    tone = kk.noise((n, n), SEED + 16, beta=3.5, low_cut=2.0)

    albedo = paint[None, None, :] * (0.9 + 0.2 * (tone - 0.5))[..., None] * np.ones((n, n, 1))
    albedo = albedo * (1.0 - 0.3 * streaks[..., None]) + 0.3 * streaks[..., None] * rust
    albedo = albedo * (1.0 - chips[..., None]) + chips[..., None] * (bare * (1.0 - rusty[..., None]) + rust * rusty[..., None])
    albedo = albedo * (1.0 - 0.45 * pits[..., None]) + 0.45 * pits[..., None] * rust
    height = 0.15 * (1.0 - chips) - 0.3 * pits + 0.05 * (casting - 0.5) + 0.03 * (peel - 0.5)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    roughness = np.clip(0.38 + 0.08 * (tone - 0.5) + 0.1 * (peel - 0.5) + 0.15 * chips + 0.3 * rusty + 0.25 * pits, 0.05, 1.0)
    metallic = np.clip(0.25 * (1.0 - chips) + 0.85 * chips * (1.0 - rusty) + 0.1 * rusty, 0.0, 1.0)
    # The paint lit: its own colour (not the chips' rust, which would glow orange), dimmer on bare and rusty iron.
    emissive = np.clip(paint[None, None, :] * 6.0 * (0.9 + 0.2 * (tone - 0.5))[..., None] * (1.0 - 0.8 * chips)[..., None], 0.0, 1.0)
    kk.save_set(ctx, "KioscoIron", albedo, height, occlusion, roughness, metallic=metallic, emissive=emissive,
                texel_mm=(texel, texel))


def lattice_draw(p, full):
    """plaza.js's ironLattice draw(): the PEJEL lattice in one repeat (u across, v up)."""
    p.line([(-1.1, -0.94), (1.1, -0.94)])
    p.line([(-1.1, 0.94), (1.1, 0.94)])
    if full:
        p.rhombus(0, 0, 1.0, 0.94)
        for s in (-1, 1):
            for t in (-1, 1):
                p.spiral(s * 0.64, t * 0.6, 0.25, 1.15, s * t)
    p.rhombus(0, 0, 0.6, 0.56)
    p.rhombus(0, 0, 0.2, 0.19)
    p.line([(-1, 0), (-0.6, 0)])
    p.line([(0.6, 0), (1, 0)])
    p.line([(0, 0.56), (0, 0.94)])
    p.line([(0, -0.56), (0, -0.94)])


def lattice_maps(ctx):
    """ironLattice at 512² for the fences: the bars (alpha, rounded in the normal map), painted as the iron."""
    n = 512
    texel = 890.0 / n
    bars = kk.Canvas(n, n, "#000000", alpha=0.0)
    lattice_draw(kk.Pen(bars, n / 2, n / 2, n / 2, half=0.045), True)
    cover = bars.a
    tone = kk.noise((n, n), SEED + 21, beta=3.4, low_cut=2.0)
    chips = kk.paint_chips((n, n), SEED + 22, coverage=0.04)
    albedo = lin_hex("#1c2c23") * (0.92 + 0.16 * (tone - 0.5))[..., None] * np.ones((n, n, 1))
    albedo = albedo * (1.0 - chips[..., None]) + chips[..., None] * lin_hex("#2d2b28")
    height = 6.0 * selva.blur(cover, 3.0)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.4)
    roughness = np.clip(0.42 + 0.15 * chips, 0.05, 1.0)
    kk.save_set(ctx, "KioscoLattice", albedo, height, occlusion, roughness, metallic=np.clip(0.3 + 0.5 * chips, 0, 1),
                texel_mm=(texel, texel), alpha=cover)


def lace_maps(ctx):
    """The valance's pressed sheet, four scallops across (1.2 m) and its depth from the eave down (0.36 m): a rolled bead
    along the top, a row of punched holes in the band, an embossed rim following each lobe, a punched quatrefoil and two
    teardrops in each lobe; painted as the iron, a little dust in the pressings."""
    W, H = 1024, 512
    sx, sy = W / VALANCE_SHEET, H / VALANCE_H          # px per metre across and down
    texel = (1000.0 / sx, 1000.0 / sy)
    K = kk.L_()["kiosk"]
    holes = kk.Canvas(W, H)
    relief = kk.Canvas(W, H)
    yt = K["eaveY"] + 0.02
    band = 0.15 * sy
    relief.fill_rect(0, 0.012 * sy, W, 0.018 * sy, "#ffffff")
    relief.fill_rect(0, band - 0.02 * sy, W, 0.012 * sy, "#ffffff")
    for i in range(32):
        holes.fill_circle((i + 0.5) * W / 32, band * 0.55, 0.009 * sx, "#ffffff")
    for i in range(4):
        x0 = i * W / 4
        rim = []
        for c in range(41):
            ph = c / 40
            y = (yt - valance_bottom(K, ph)) * sy - 0.025 * sy
            rim.append((x0 + ph * W / 4, max(band, y)))
        relief.stroke(rim, 0.012 * sx, "#ffffff")
        cx, cy = x0 + W / 8, band + (VALANCE_H - 0.15) * sy * 0.42
        for a in range(4):
            ang = a * math.pi / 2
            holes.fill_ellipse(cx + math.cos(ang) * 0.018 * sx, cy + math.sin(ang) * 0.018 * sy, 0.016 * sx, 0.011 * sy, ang, "#ffffff")
        relief.stroke(kk.arc_points(cx, cy, 0.05 * sx, 0, kk.TAU, 40), 0.006 * sx, "#ffffff")
        for s in (-1, 1):
            holes.fill_ellipse(cx + s * 0.085 * sx, cy - 0.01 * sy, 0.008 * sx, 0.02 * sy, s * 0.5, "#ffffff")
    cut = holes.coverage()
    alpha = 1.0 - cut
    tone = kk.noise((H, W), SEED + 31, beta=3.4, low_cut=2.0)
    chips = kk.paint_chips((H, W), SEED + 32, coverage=0.03)
    raised = selva.blur(relief.coverage(), 2.0, wrap=False)
    albedo = lin_hex("#1c2c23") * (0.92 + 0.16 * (tone - 0.5))[..., None] * np.ones((H, W, 1))
    albedo = albedo * (1.0 - chips[..., None]) + chips[..., None] * lin_hex("#2d2b28")
    albedo = albedo * (1.0 + 0.12 * raised[..., None])
    height = 1.2 * raised - 0.4 * selva.blur(cut, 1.5, wrap=False)
    albedo, occlusion = kk.surface_detail(height, texel, albedo, strength=0.4, wrap=False)
    roughness = np.clip(0.4 + 0.12 * chips - 0.05 * raised, 0.05, 1.0)
    kk.save_set(ctx, "KioscoLace", albedo, height, occlusion, roughness, metallic=np.clip(0.3 + 0.5 * chips, 0, 1),
                emissive=np.clip(lin_hex("#1c2c23") * 6.0 * (1.0 + 0.12 * raised)[..., None] * (1.0 - 0.8 * chips)[..., None], 0, 1),
                texel_mm=texel, wrap=False, alpha=alpha)


def brocade_maps(ctx):
    """The PEJEL frieze tile (the marimba's, _brocade.draw) stencilled in muted weavers' colours on an aged cream ground
    (the paint flaked a little, crazed, dust in the stencil's edges), lit from below: its emissive is the paint's colour,
    fading up the band from the lamp along its lower edge. The kiosk's rhombic medallion (plaza.js medallionTex) in its
    region, stencilled the same way."""
    n = 1024
    f0, f1 = kk.BROCADE_FRIEZE
    fh = int(round(f1 * n))
    glow_f, cover_f = brocade.draw(n, fh)
    glow_f, cover_f = glow_f[::-1], cover_f[::-1]          # row 0 at the bottom -> canvas rows
    colour = np.zeros((n, n, 3))
    cover = np.zeros((n, n))
    colour[:fh] = glow_f
    cover[:fh] = cover_f
    u0, v0, u1, v1 = kk.BROCADE_MEDALLION
    mx, my, mw, mh = int(u0 * n), int(round(v0 * n)), int((u1 - u0) * n), int(round((v1 - v0) * n))
    med = kk.Canvas(mw, mh)
    p = kk.Pen(med, mw / 2, mh / 2, 118 * mw / 256, half=0.04)
    p.rhombus(0, 0, 0.98, 1.5)
    p.rhombus(0, 0, 0.74, 1.13)
    p.rhombus(0, 0, 0.26, 0.4)
    p.line([(0, 0.4), (0, 1.13)])
    p.line([(0, -0.4), (0, -1.13)])
    for s in (-1, 1):
        for t in (-1, 1):
            p.spiral(s * 0.3, t * 0.55, 0.2, 1.2, s * t)
    mc = med.coverage()
    colour[my:my + mh, mx:mx + mw] = np.array([0.5, 0.12, 0.08]) * mc[..., None]
    cover[my:my + mh, mx:mx + mw] = mc
    # Muted: halfway to grey and darkened, as old stencil paint is; the ground an aged cream.
    lum = (0.2126 * colour[..., 0] + 0.7152 * colour[..., 1] + 0.0722 * colour[..., 2])[..., None]
    peak = np.maximum(colour.max(axis=2, keepdims=True), 1e-4)
    hue = colour / peak
    stencil = (0.5 * hue + 0.5 * np.clip(lum / peak, 0, 1)) * np.array([0.42, 0.34, 0.3])
    ground = lin_hex("#c7b48c")
    grain = kk.noise((n, n), SEED + 41, beta=2.2, low_cut=30.0)
    flakes = kk.paint_chips((n, n), SEED + 42, coverage=0.06)
    f1c, f2c, _ = selva.cells((n, n), (60, 60), np.random.default_rng(SEED + 43))
    craze = selva.smoothstep(0.06, 0.0, f2c - f1c)
    dust = selva.blur(cover, 2.5) * (1.0 - cover)
    base = ground[None, None, :] * (0.88 + 0.2 * (grain - 0.5))[..., None] * np.ones((n, n, 1))
    albedo = base * (1.0 - cover[..., None]) + stencil * cover[..., None]
    albedo = albedo * (1.0 - flakes[..., None] * 0.5) + flakes[..., None] * 0.5 * lin_hex("#6d6658")
    albedo = albedo * (1.0 - 0.25 * craze[..., None]) * (1.0 - 0.3 * dust[..., None])
    height = 0.08 * cover - 0.2 * flakes - 0.1 * craze + 0.04 * (grain - 0.5)
    texel = 0.8
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    roughness = np.clip(0.62 - 0.1 * cover + 0.1 * flakes + 0.05 * (grain - 0.5), 0.05, 1.0)
    rows = (np.arange(n) + 0.5) / n
    falloff = np.ones(n)
    band = rows < f1
    falloff[band] = 0.3 + 0.7 * np.clip(rows[band] / f1, 0, 1) ** 1.5
    emissive = albedo * falloff[:, None, None]
    kk.save_set(ctx, "KioscoBrocade", albedo, height, occlusion, roughness, emissive=np.clip(emissive, 0, 1),
                texel_mm=(texel, texel))


def led_maps(ctx):
    """The emissive bands (kk.LEDS), white so their rows colour them: an LED strip (a diffused line with a hotspot every
    6 cm at u = 1 m a repeat), a neon tube's core, frosted lens glass (bright, then dim for the candles' wax), a window's
    six warm panes behind glazing bars, and the vane's N S E O in neon letters."""
    n = 512
    emissive = np.zeros((n, n))
    albedo = np.zeros((n, n, 3))
    rough = np.full((n, n), 0.4)
    X = (np.arange(n) + 0.5) / n

    def rows(name):
        v0, v1, _, _ = kk.LEDS[name]
        return int(round(v0 * n)), int(round(v1 * n))

    # The strip: an aluminium channel, a milky diffuser, the LEDs' hotspots (16 a metre: 32 px apart).
    j0, j1 = rows("strip")
    t = (np.arange(j1 - j0) + 0.5) / (j1 - j0)
    across = np.clip(1.0 - np.abs(t - 0.5) / 0.32, 0.0, 1.0) ** 0.6
    along = 0.8 + 0.2 * np.cos(kk.TAU * X * 16) ** 2
    emissive[j0:j1] = across[:, None] * along[None, :]
    albedo[j0:j1] = (0.06 + 0.7 * across[:, None, None]) * np.ones((1, n, 3))
    rough[j0:j1] = 0.35
    # The neon: a glowing core in a glass tube.
    j0, j1 = rows("neon")
    t = (np.arange(j1 - j0) + 0.5) / (j1 - j0)
    core = np.exp(-((t - 0.5) / 0.18) ** 2)
    emissive[j0:j1] = core[:, None] * np.ones((1, n))
    albedo[j0:j1] = (0.1 + 0.6 * core[:, None, None]) * np.ones((1, n, 3))
    rough[j0:j1] = 0.15
    # The lens: frosted glass, bright (u < 0.5) and dim (u > 0.5), a faint mottle.
    j0, j1 = rows("lens")
    mottle = kk.noise((j1 - j0, n), SEED + 51, beta=3.2, low_cut=2.0)
    level = np.where(X < 0.5, 1.0, 0.18)
    emissive[j0:j1] = (0.9 + 0.2 * (mottle - 0.5)) * level[None, :]
    albedo[j0:j1] = np.array([0.85, 0.82, 0.76]) * np.ones((j1 - j0, n, 1))
    rough[j0:j1] = 0.25
    # The window: warm panes behind a frame and glazing bars (2 across, 3 up), curtains' folds.
    j0, j1 = rows("window")
    win = kk.Canvas(n, j1 - j0, "#ffffff")
    hgt = j1 - j0
    win.stroke([(0, 0), (n, 0), (n, hgt), (0, hgt)], 22, "#000000", closed=True)
    win.fill_rect(n / 2 - 5, 0, 10, hgt, "#000000")
    for k in (1, 2):
        win.fill_rect(0, k * hgt / 3 - 4, n, 8, "#000000")
    folds = 0.82 + 0.18 * np.cos(kk.TAU * X * 9)[None, :] * np.ones((hgt, 1))
    emissive[j0:j1] = win.coverage() * folds
    albedo[j0:j1] = np.array([0.07, 0.05, 0.035]) * np.ones((hgt, n, 1)) + 0.1 * win.coverage()[..., None]
    rough[j0:j1] = 0.2
    # The letters: N S E O in neon on a dark plate.
    j0, j1 = rows("letters")
    letters = kk.Canvas(n, j1 - j0)
    for k, ch in enumerate("NSEO"):
        kk.neon_text(letters, ch, k * n / 4 + 8, 4, (k + 1) * n / 4 - 8, j1 - j0 - 4, width_frac=0.14)
    emissive[j0:j1] = letters.coverage()
    albedo[j0:j1] = 0.03 + 0.2 * letters.coverage()[..., None]
    rough[j0:j1] = 0.5
    height = 0.3 * selva.blur(emissive, 1.0)
    texel = 1.0
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.3)
    kk.save_set(ctx, "KioscoLeds", albedo, height, occlusion, rough, emissive=emissive, texel_mm=(texel, texel))
