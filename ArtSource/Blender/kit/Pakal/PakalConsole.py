"""Tumba de Pakal's console (PRD GM-30, Phases 15–16): the steel desk beside the dais, its raked panel with two screens,
after the standalone's: the live spectrum in the lords' colours on the left, the scope on the right. It stands 4 m from
the player, so its body is rounded and its panel framed.

Module: Console (AR_PakalConsole: gunmetal body and panel on SelvaTrim's hull band, the screens on its display band,
slot 2: the spectrum's in u 0–0.5, the scope's in u 0.5–1, NM_Lit's _EqRect and _ScopeRect), lightmapped, in place."""

import _pakal as pk
import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 5112
BUDGET = 1500


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    CN = L["console"]
    p = pk.Part("Console")
    p.push(CN["at"], pk.qy(CN["yaw"]))
    v0, v1, tile, _ = trim.BANDS["hull"]
    p.cabinet(0.55, 0.3, 0.0, 0.85, 0.025, 2, lambda along, y: (along / tile, v0 + (v1 - v0) * (0.1 + 0.8 * y / 0.85)))
    p.push([0.0, 0.85, -0.18], pk.qx(-0.35))
    p.tbox(-0.6, 0.0, -0.04, 0.6, 0.48, 0.0, "hull")
    p.tbox(-0.6, 0.48, -0.04, 0.6, 0.5, 0.02, "brushed")
    d0, d1, _, _ = trim.BANDS["display"]
    with p.slot(pk.SLOT2):
        for (x0, x1), (u0, u1) in zip(((-0.56, -0.01), (0.01, 0.56)), ((0.0, 0.5), (0.5, 1.0))):
            p.face([[x0, 0.03, 0.002], [x1, 0.03, 0.002], [x1, 0.45, 0.002], [x0, 0.45, 0.002]],
                   [(u0, d0), (u1, d0), (u1, d1), (u0, d1)])
    p.pop()
    p.pop()
    selva.write_sidecar(ctx, "PakalConsole", [pk.export(ctx, p, "Console", BUDGET)])
