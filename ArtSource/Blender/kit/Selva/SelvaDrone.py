"""Selva drones (PRD GM-20, Phase 10 follow-up F5): the reference demo's quadcopters, which replace the fireflies, on the
shared industrial trim (SelvaTrim, _trim.py). One module, 0.37 m across its rotor guards, its nose toward Blender +Y
(Unity +Z: the swarm turns each drone toward where it flies) and its origin at its centre:

- Drone: a lens-shaped gunmetal body, four anodized arms out to octagonal rotor guards round their blades, two skids;
  its lights (the lens band, slot 1) are a ball at the nose, a smaller one at the tail and a ring round its belly. Unity
  draws the swarm instanced, one probe-lit material per set (AR_Drone_A/B/C: slot 1 on that set's AR_Firefly row, click,
  brilliance or onset), so a drone's lights glow in its set's colour and pulse with its channel."""

import math

from mathutils import Matrix, Vector

import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 3115
BUDGETS = {"Drone": 450}
ROTOR = 0.12                   # the rotors' centres, ± x and ± y
GUARD = 0.062                  # an octagonal guard's outer radius
GUARD_WALL = 0.006
GUARD_HEIGHT = 0.014
LENS = (0.05, 0.45)            # the lens band's white stretch (u)


def build(ctx):
    nm.reset_scene(SEED)
    b = drone()
    triangles = b.finish(sharp_angle=math.radians(40.0))
    obj = b.to_object(ctx)
    mesh, _ = selva.export_module(ctx, obj, "Drone")
    selva.write_sidecar(ctx, "SelvaTrim", [selva.module_entry("Drone", mesh, triangles, BUDGETS["Drone"], is_static=False)])
    print(f"[SelvaDrone] Drone: {triangles} triangles")


def drone():
    b = selva.Builder("Drone")
    # The body: a lens 0.17 m long along +Y, flattened to 0.07 m tall.
    lengthwise = Matrix.Diagonal((1.0, 1.0, 0.62, 1.0)) @ Matrix.Rotation(math.radians(-90.0), 4, "X")
    hull = trim.rows("hull")
    body = [(0.004, -0.085), (0.032, -0.072), (0.052, -0.04), (0.057, 0.0), (0.05, 0.04), (0.03, 0.072), (0.0, 0.088)]
    b.lathe(None, body, 8, [hull] * (len(body) - 1), u_range=(0.0, 0.25), matrix=lengthwise)

    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        centre = Vector((sx * ROTOR, sy * ROTOR, 0.008))
        b.beam((sx * 0.035, sy * 0.035, 0.0), tuple(centre), 0.014, 0.008, trim.beam_uvs("anodized"))
        guard(b, centre)
        blade(b, centre + Vector((0.0, 0.0, 0.002)), math.radians(25.0 + 50.0 * k))

    # The skids: a leg down from each corner of the belly to a runner along each side.
    for sx in (-1, 1):
        b.beam((sx * 0.045, -0.06, -0.055), (sx * 0.045, 0.06, -0.055), 0.008, 0.008, trim.beam_uvs("anodized"))
        for sy in (-1, 1):
            b.beam((sx * 0.026, sy * 0.035, -0.018), (sx * 0.045, sy * 0.035, -0.055), 0.007, 0.007, trim.beam_uvs("anodized"))

    # The lights: the nose ball, the tail ball, the belly ring (slot 1, the set's row).
    lens = trim.rows("lens")
    for centre, r in (((0.0, 0.094, 0.004), 0.017), ((0.0, -0.091, 0.002), 0.011)):
        ball = [(0.002, -r), (0.85 * r, -0.5 * r), (0.85 * r, 0.5 * r), (0.0, r)]
        b.lathe(centre, ball, 6, [lens] * 3, slots=lambda seg: trim.DISPLAYS, u_range=LENS)
    ring = [(0.03, -0.03), (0.044, -0.027), (0.04, -0.021)]
    b.lathe((0.0, 0.0, 0.0), ring, 10, [lens] * 2, slots=lambda seg: trim.DISPLAYS, u_range=LENS)
    return b


def guard(b, centre):
    """An octagonal rotor guard: a thin band, its outer and inner walls."""
    v0, v1 = trim.rows("anodized")
    lo, hi = centre.z - GUARD_HEIGHT * 0.3, centre.z + GUARD_HEIGHT * 0.7
    corners = [(math.cos(2.0 * math.pi * (k + 0.5) / 8.0), math.sin(2.0 * math.pi * (k + 0.5) / 8.0)) for k in range(8)]
    for k in range(8):
        (x0, y0), (x1, y1) = corners[k], corners[(k + 1) % 8]
        out = (x0 + x1, y0 + y1, 0.0)
        for radius, facing in ((GUARD, out), (GUARD - GUARD_WALL, tuple(-c for c in out))):
            quad = [b.vert((centre.x + x * radius, centre.y + y * radius, z)) for x, y, z in
                    ((x0, y0, lo), (x1, y1, lo), (x1, y1, hi), (x0, y0, hi))]
            b.face(quad, [(0.0, v0), (0.05, v0), (0.05, v1), (0.0, v1)], facing=facing)


def blade(b, centre, angle):
    """A two-bladed rotor: one thin flat bar across the guard, both sides."""
    v0, v1 = trim.rows("anodized")
    along = Vector((math.cos(angle), math.sin(angle), 0.0)) * (GUARD - 0.012)
    across = Vector((-math.sin(angle), math.cos(angle), 0.0)) * 0.006
    corners = [centre - along - across, centre + along - across, centre + along + across, centre - along + across]
    for facing in ((0.0, 0.0, 1.0), (0.0, 0.0, -1.0)):
        b.face([b.vert(tuple(c)) for c in corners], [(0.0, v0), (0.1, v0), (0.1, v1), (0.0, v1)], facing=facing)
