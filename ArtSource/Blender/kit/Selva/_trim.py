"""The Selva industrial trim sheet's layout (PRD 5.7, Phase 10): full-width bands that tile in u, after the reference
demo's shared materials (M_Hull_Gunmetal, M_Steel_Galvanized, M_Hazard_Paint, M_Grating, M_Concrete, M_Steel_Rusted,
M_Copper, M_Cable_Rubber, M_Tower_Plating, M_Anodized_Black, AR_Displays, the lamps). SelvaTrim.py paints the sheet;
every hardware module (towers, machines, catwalk, cranes, lamps, drones) maps its faces onto these bands, so the whole
kit shares one material (AR_Industrial) and one texture set.

A band is (v0, v1, tile, span): its rows on the sheet, the meters of surface one u repeat covers, and the meters its
height stands for (faces taller or shorter stretch it). The emissive bands light only through NM_Lit's slots: displays
and LEDs on slot 1, hazard lamps and beacons on slot 2, sodium lamps on slot 3."""

BANDS = {
    "hull": (0.000, 0.125, 2.0, 0.5),          # gunmetal hull panels: seams, bolts, a vent now and then
    "galvanized": (0.125, 0.21875, 2.0, 0.4),  # galvanized steel: spangle, scratches, drips
    "brushed": (0.21875, 0.28125, 1.0, 0.2),   # brushed steel, near chrome
    "hazard": (0.28125, 0.34375, 1.0, 0.2),    # yellow and black chevrons, worn and chipped
    "grating": (0.34375, 0.4375, 1.0, 0.4),    # bar grating: dark gaps between galvanized bars
    "concrete": (0.4375, 0.5625, 4.0, 1.0),    # cast concrete: form lines, cracks, stains, moss at the foot
    "rust": (0.5625, 0.625, 2.0, 0.4),         # rusted steel
    "copper": (0.625, 0.6875, 1.0, 0.25),      # copper with verdigris
    "rubber": (0.6875, 0.71875, 0.5, 0.1),     # cable rubber
    "plating": (0.71875, 0.84375, 3.0, 1.0),   # riveted tower plating, mossy (the demo's plating)
    "anodized": (0.84375, 0.875, 1.0, 0.1),    # black anodized
    "display": (0.875, 0.9375, 2.0, 0.5),      # screens: glyph rows and bars (emissive)
    "lens": (0.9375, 0.96875, 0.5, 0.1),       # lamp lenses (emissive): u 0–0.5 white, 0.5–0.75 teal, 0.75–1 red
    "grille": (0.96875, 1.000, 0.5, 0.15),     # fan and vent grilles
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
