"""The Selva industrial trim sheet's layout (PRD 5.7, Phase 10): full-width bands that tile in u, after the reference
demo's shared materials (M_Hull_Gunmetal, M_Steel_Galvanized, M_Hazard_Paint, M_Grating, M_Concrete, M_Steel_Rusted,
M_Copper, M_Cable_Rubber, M_Tower_Plating, M_Anodized_Black, AR_Displays, the lamps). SelvaTrim.py paints the sheet;
every hardware module (towers, machines, catwalk, cranes, lamps, drones) maps its faces onto these bands, so the whole
kit shares one material (AR_Industrial) and one texture set.

A band is (v0, v1, tile, span): its rows on the sheet, the meters of surface one u repeat covers, and the meters its
height stands for (faces taller or shorter stretch it). Thin, far things (cables, rails, posts) sample the sheet's small
mipmaps, where neighbouring bands blend: so the bands run from dark to light, the dark ones that thin things use side by
side (hull, rubber, anodized, grille, display). The emissive bands light only through NM_Lit's slots: displays and LEDs
on slot 1, hazard lamps and beacons on slot 2, sodium lamps on slot 3."""

BANDS = {
    "hull": (0.000, 0.125, 2.0, 0.5),          # gunmetal hull panels: seams, bolts, a vent now and then
    "rubber": (0.125, 0.1875, 0.5, 0.1),       # cable rubber
    "anodized": (0.1875, 0.250, 1.0, 0.1),     # black anodized
    "grille": (0.250, 0.28125, 0.5, 0.15),     # fan and vent grilles
    "display": (0.28125, 0.34375, 2.0, 0.5),   # screens: glyph rows and bars (emissive)
    "lens": (0.34375, 0.375, 0.5, 0.1),        # lamp lenses (emissive): u 0–0.5 white, 0.5–0.75 teal, 0.75–1 red
    "hazard": (0.375, 0.4375, 1.0, 0.2),       # yellow and black chevrons, worn and chipped
    "rust": (0.4375, 0.500, 2.0, 0.4),         # rusted steel
    "copper": (0.500, 0.5625, 1.0, 0.25),      # copper with verdigris
    "grating": (0.5625, 0.625, 1.0, 0.4),      # bar grating: dark gaps between galvanized bars
    "galvanized": (0.625, 0.71875, 2.0, 0.4),  # galvanized steel: spangle, scratches, drips
    "brushed": (0.71875, 0.78125, 1.0, 0.2),   # brushed steel, near chrome
    "plating": (0.78125, 0.90625, 3.0, 1.0),   # riveted tower plating, mossy (the demo's plating)
    "concrete": (0.90625, 1.000, 4.0, 1.0),    # cast concrete: form lines, cracks, stains, moss at the foot
}

# Emission slots (NM_Lit _NM_EMISSIVE_SLOTS) on AR_Industrial.
DISPLAYS = (1.0, 0.0, 0.0)    # AR_Displays (presence): screens and status LEDs
HAZARD = (0.0, 1.0, 0.0)      # AR_HazardLamps (onset): hazard lamps and beacons
SODIUM = (0.0, 0.0, 1.0)      # AR_SodiumLamps (rms)
NONE = (0.0, 0.0, 0.0)


def rows(name):
    v0, v1, _, _ = BANDS[name]
    return v0, v1


def box_uvs(name, u_offset=0.0):
    """uvs_for a box (selva.Builder.box): each face tiles the band across its width (`tile` m per repeat) and
    stretches the band's height over its own."""
    v0, v1, tile, _ = BANDS[name]

    def uvs(key, width, height):
        u0 = u_offset
        u1 = u_offset + width / tile
        return [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    return uvs


def beam_uvs(name, u_offset=0.0):
    """uvs_for a beam (selva.Builder.beam): u runs along the member, `tile` m per repeat; v spans the band across it."""
    v0, v1, tile, _ = BANDS[name]
    return lambda key, width, height: [(u_offset, v0), (u_offset, v1), (u_offset + height / tile, v1),
                                       (u_offset + height / tile, v0)]


def lens_uvs(colour="white"):
    """uvs_for a lamp's lens: every face on one colour's stretch of the lens band."""
    v0, v1, _, _ = BANDS["lens"]
    u0, u1 = {"white": (0.05, 0.45), "teal": (0.55, 0.7), "red": (0.8, 0.95)}[colour]
    return lambda key, width, height: [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]


def quad_uvs(name, width, height, u_offset=0.0):
    """Four UVs for a quad `width` × `height` m on a band (u tiling across, the band's height stretched up)."""
    v0, v1, tile, _ = BANDS[name]
    return [(u_offset, v0), (u_offset + width / tile, v0), (u_offset + width / tile, v1), (u_offset, v1)]
