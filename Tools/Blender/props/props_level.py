# Level elements: ground, platforms, breakable floor, moving platform, ladder, rope, bridge.
# Walkable pieces have their origin on the surface the ninja stands on.
import math
from proplib import *


def grass_top(p, x0, x1, y0, y1, z=0.0, color=RED, light=RED_L, dark=RED_D, tufts=9, fringe=True):
    """A mat of grass over a flat top: a slab, a ragged fringe hanging over the front edge, a few upright tufts."""
    p.box(((x0 + x1) / 2, (y0 + y1) / 2, z - 0.02), (x1 - x0, y1 - y0, 0.08), color, top=color, front=dark, chamfer=0.012, hi=light)
    if fringe:
        n = max(4, int((x1 - x0) / 0.12) // 2 * 2)
        outline = [(x0, z + 0.015), (x1, z + 0.015)]
        for k in range(n, -1, -1):
            x = x0 + (x1 - x0) * k / n
            outline.append((x, z - 0.035 if k % 2 == 0 else z - 0.07 - p.rnd.random() * 0.15))
        p.prism(outline, 0.05, color, y=y0 - 0.012, front=color, side=dark)
    for i in range(tufts):
        x = lerp(x0 + 0.1, x1 - 0.1, p.rnd.random()); y = lerp(y0 + 0.05, (y0 + y1) / 2, p.rnd.random())
        for k in range(3):
            lean = (p.rnd.random() - 0.5) * 0.16
            p.blade((x + (k - 1) * 0.035, y, z + 0.015), (x + (k - 1) * 0.06 + lean, y, z + 0.09 + p.rnd.random() * 0.12), 0.05, color, light)


@prop("Platform")
def platform():
    p = Part("Platform", jitter=0.09, gradient=0.30)
    p.box((0, 0, -0.19), (2.32, 1.22, 0.30), STONE, chamfer=0.07, hi=STONE_L)
    for x, w, d, h in ((0.0, 1.5, 0.95, 0.52), (-0.72, 0.72, 0.7, 0.34), (0.74, 0.62, 0.66, 0.30), (0.18, 0.7, 0.5, 0.78)):
        with p.at(T(x, 0, -0.30) @ S(1, 1, -1)): p.box((0, 0, h / 2), (w, d, h), mix(STONE_D, STONE, p.rnd.random() * 0.6), chamfer=0.06, taper=(0.45, 0.5), hi=STONE)
    grass_top(p, -1.2, 1.2, -0.66, 0.62, 0.0, tufts=9)
    return p


@prop("BreakableFloor")
def breakable_floor():
    crack = [(0.06, 0.02), (-0.08, -0.12), (0.06, -0.26), (-0.05, -0.40), (0.03, -0.52)]
    g = 0.035; parts = []
    for name, sx in (("HalfL", -1), ("HalfR", 1)):
        p = Part(name, pivot=(sx * 1.0, 0, 0), jitter=0.08, gradient=0.25)
        outline = [(sx * 1.0, 0.0)] + [(c[0] + sx * g, min(c[1], 0.0)) for c in crack] + [(sx * 1.0, -0.52)]
        p.prism(outline, 1.4, STONE, side=STONE_D, front=STONE)
        for cx, cz, w, h in ((0.62, -0.17, 0.52, 0.22), (0.36, -0.40, 0.44, 0.18), (0.80, -0.41, 0.3, 0.16)):
            p.box((sx * cx, -0.70, cz), (w, 0.07, h), mix(STONE_D, STONE_L, p.rnd.random() * 0.6), chamfer=0.03, hi=STONE_L)
        xa, xb = sorted((sx * 1.0, crack[0][0] + sx * (g + 0.02)))
        grass_top(p, xa, xb, -0.74, 0.70, 0.0, tufts=4)
        parts.append(p)
    glow = Part("Glow", gradient=0.0, jitter=0.0)
    outline = [(c[0] - 0.022, min(c[1], -0.03)) for c in crack] + [(c[0] + 0.022, min(c[1], -0.03)) for c in reversed(crack)]
    glow.prism(outline, 1.36, RED_L, glow=True)
    glow.glow((0, -0.7, -0.25), 0.7, RED_L)
    return parts + [glow]


@prop("MovingPlatform")
def moving_platform():
    p = Part("MovingPlatform", jitter=0.08, gradient=0.12)
    W, D, Th = 2.4, 1.2, 0.20
    for k, yc in enumerate((-0.4, 0.0, 0.4)):
        p.box((0, yc, -Th / 2), (W, 0.385, Th), WOOD if k != 1 else PLANK, chamfer=0.03, top=WOOD_L if k != 1 else WOOD)
    for sx in (-1, 1):
        p.box((sx * 0.98, 0, -Th / 2), (0.16, D + 0.04, Th + 0.035), IRON, chamfer=0.012, hi=IRON_L)
        for yc in (-0.4, 0.0, 0.4): p.box((sx * 0.98, yc, 0.022), (0.05, 0.05, 0.014), IRON_L)
        p.box((sx * 0.55, 0, -Th - 0.05), (0.14, D - 0.1, 0.10), PLANK_D, chamfer=0.015)
    yb = 0.45
    def ring(c, r, th):
        p.tube([(c[0] + r * math.cos(a), c[1], c[2] + r * math.sin(a)) for a in (2 * math.pi * i / 8 for i in range(8))], th, 5, IRON_L, smooth=False, closed=True, up=(0, 1, 0))
    for sx in (-1, 1):
        ring((sx * 0.98, yb, 0.07), 0.055, 0.016)
        p.chain((sx * 0.98, yb, 0.12), (sx * 0.07, yb, 1.69), link=0.115, thick=0.015)
    ring((0, yb, 1.77), 0.095, 0.022)
    p.chain((0, yb, 1.86), (0, yb, 2.75), link=0.115, thick=0.015)
    return p


@prop("Ladder")
def ladder():
    p = Part("Ladder", jitter=0.08, gradient=0.10)
    H = 3.0
    for sx in (-1, 1):
        p.box((sx * 0.30, 0, H / 2), (0.085, 0.07, H), WOOD, chamfer=0.016)
        p.box((sx * 0.30, 0, H + 0.02), (0.10, 0.085, 0.04), WOOD_D, chamfer=0.01)
    z = 0.24
    while z < H - 0.1:
        p.cyl((-0.33, 0, z), (0.33, 0, z), 0.03, seg=6, color=PLANK, smooth=False)
        for sx in (-1, 1): p.box((sx * 0.30, 0, z), (0.115, 0.095, 0.055), ROPE if int(z * 10) % 2 else ROPE_D, chamfer=0.008)
        z += 0.31
    return p


@prop("Rope")
def rope():
    p = Part("Rope", jitter=0.04, gradient=0.0)                    # origin at the top; the rope hangs down 4 m
    p.tube([(0.06 * math.cos(a), 0, 0.02 + 0.06 * math.sin(a)) for a in (2 * math.pi * i / 8 for i in range(8))], 0.018, 5, IRON_L, smooth=False, closed=True, up=(0, 1, 0))
    L, n = 4.0, 40
    path = [(0, 0, -0.04 - (L - 0.36) * i / n) for i in range(n + 1)]
    stripes = lambda i, j: ROPE if (i + j) % 4 < 2 else ROPE_D
    p.tube(path, 0.034, 8, smooth=True, colorfn=stripes, up=(0, 1, 0))
    for zc, r in ((-0.10, 0.055), (-3.22, 0.075), (-3.34, 0.085), (-3.46, 0.07)):          # knots
        p.sphere((0, 0, zc), r, ROPE if r < 0.08 else ROPE_D, seg=8, rings=5, scale=(1, 1, 0.8), smooth=False)
    for i in range(9):                                             # frayed end
        a = 2 * math.pi * i / 9
        p.blade((0.02 * math.cos(a), 0.02 * math.sin(a), -3.66), (0.09 * math.cos(a), 0.09 * math.sin(a), -3.98 + p.rnd.random() * 0.08), 0.035, ROPE_D, ROPE,
                normal=(math.cos(a), math.sin(a), 0.2))
    return p


@prop("Platform_Wood")
def platform_wood():
    p = Part("Platform_Wood", jitter=0.08, gradient=0.25)
    p.box((0, 0, -0.14), (2.4, 1.2, 0.28), WOOD, chamfer=0.05, top=WOOD_L)
    for sx in (-1, 1): p.box((sx * 1.17, 0, -0.14), (0.07, 1.22, 0.30), PLANK_D, chamfer=0.02)
    for k in (-0.7, 0.0, 0.7): p.box((k, 0, -0.33), (0.16, 1.0, 0.12), PLANK_D, chamfer=0.02)
    p.box((0, 0, -0.44), (1.5, 0.5, 0.14), PLANK_D, chamfer=0.04, taper=(1.0, 1.0))
    for i in range(7):                                             # moss lying over the front edge
        x = -1.1 + i * 0.36 + p.rnd.random() * 0.1; w = 0.22 + p.rnd.random() * 0.2
        p.box((x, -0.50, 0.0), (w, 0.26, 0.05), MOSS if i % 2 else GREEN, chamfer=0.02, hi=GREEN_L)
        p.box((x, -0.615, -0.06), (w * 0.9, 0.04, 0.12), GREEN if i % 2 else MOSS, chamfer=0.015)
    for i in range(11):                                            # hanging moss and roots
        x = -1.08 + i * 0.215 + (p.rnd.random() - 0.5) * 0.08; ln = 0.14 + p.rnd.random() * 0.30
        p.cyl((x, -0.60, -0.10), (x + (p.rnd.random() - 0.5) * 0.05, -0.60, -0.10 - ln), 0.035, 0.0, seg=5, color=GREEN_D if i % 3 else MOSS, smooth=False)
    for i in range(5):
        x = -1.0 + p.rnd.random() * 2.0
        for k in range(3): p.blade((x + k * 0.03, -0.35, 0.02), (x + k * 0.06 - 0.05, -0.35, 0.16 + p.rnd.random() * 0.1), 0.045, GREEN, GREEN_L)
    return p


@prop("Platform_Stone")
def platform_stone():
    p = Part("Platform_Stone", jitter=0.07, gradient=0.25)
    dark, mid = (0.14, 0.14, 0.19), (0.24, 0.24, 0.31)
    p.box((0, 0, -0.13), (2.4, 1.2, 0.26), mid, chamfer=0.045, hi=STONE_L, top=STONE)
    p.box((0, -0.605, -0.13), (2.02, 0.02, 0.05), GOLD_L, glow=True)                       # the gold line
    p.box((0, -0.607, -0.065), (2.02, 0.016, 0.014), GOLD_D); p.box((0, -0.607, -0.195), (2.02, 0.016, 0.014), GOLD_D)
    for sx in (-1, 1):
        p.box((sx * 1.10, 0, -0.13), (0.22, 1.25, 0.30), IRON, chamfer=0.02, hi=IRON_L)
        for z in (-0.05, -0.21): p.box((sx * 1.10, -0.63, z), (0.045, 0.02, 0.045), GOLD)
    for x, w, d, h in ((0.0, 1.7, 0.9, 0.34), (-0.35, 0.8, 0.6, 0.56), (0.5, 0.6, 0.5, 0.46)):
        with p.at(T(x, 0, -0.26) @ S(1, 1, -1)): p.box((0, 0, h / 2), (w, d, h), dark, chamfer=0.06, taper=(0.4, 0.5), hi=mid)
    p.glow((0, -0.62, -0.13), 0.5, GOLD_L)
    return p


@prop("Platform_Ice")
def platform_ice():
    p = Part("Platform_Ice", jitter=0.06, gradient=0.22)
    p.box((0, 0, -0.16), (2.34, 1.16, 0.26), ICE_D, chamfer=0.07, hi=ICE)
    for x, w, d, h in ((0.0, 1.6, 0.9, 0.36), (-0.6, 0.7, 0.6, 0.5), (0.62, 0.6, 0.56, 0.42)):
        with p.at(T(x, 0, -0.28) @ S(1, 1, -1)): p.box((0, 0, h / 2), (w, d, h), mix(ICE_D, (0.25, 0.42, 0.66), p.rnd.random() * 0.7), chamfer=0.06, taper=(0.35, 0.45), hi=ICE)
    p.box((0, 0, -0.02), (2.44, 1.24, 0.09), SNOW, chamfer=0.035, hi=(1, 1, 1))            # snow cap
    for i in range(9):
        x = -1.1 + i * 0.275 + (p.rnd.random() - 0.5) * 0.1
        p.blob((x, -0.60, -0.05), 0.10 + p.rnd.random() * 0.05, SNOW, detail=1, noise=0.15, scale=(1.3, 0.8, 0.7))
    for i in range(12):                                            # icicles
        x = -1.1 + i * 0.2 + (p.rnd.random() - 0.5) * 0.08; ln = 0.16 + p.rnd.random() * 0.34
        p.cyl((x, -0.56 + (i % 3) * 0.05, -0.08), (x, -0.56 + (i % 3) * 0.05, -0.08 - ln), 0.04 + p.rnd.random() * 0.015, 0.0, seg=5, color=ICE if i % 2 else (0.86, 0.95, 1.0), smooth=False)
    return p


@prop("Bridge")
def bridge():
    p = Part("Bridge", jitter=0.08, gradient=0.22)                 # origin: ground level, middle of the span
    A, RISE, y0, y1 = 4.0, 0.75, -0.72, 0.88
    top = lambda x: RISE * (1 - (x / A) ** 2)
    under = lambda x: 0.40 - 0.95 * (x / 3.3) ** 2                 # the opening beneath
    n = 16; xs = [-A + 2 * A * i / n for i in range(n + 1)]; ux = [-3.3 + 6.6 * i / n for i in range(n + 1)]
    outline = [(x, top(x)) for x in xs] + [(A, -0.55), (3.3, -0.55)] + [(x, under(x)) for x in reversed(ux)] + [(-A, -0.55)]
    p.prism(outline, y1 - y0, STONE, side=STONE_D, y=(y0 + y1) / 2, front=STONE)
    for i in range(n):                                             # paving: one slab per step of the curve
        xa, xb = xs[i], xs[i + 1]
        c = mix(STONE, STONE_L, 0.35 + 0.5 * p.rnd.random())
        p.grid([[(xa, y0, top(xa) + 0.012), (xa, y1, top(xa) + 0.012)], [(xb - 0.02, y0, top(xb) + 0.012), (xb - 0.02, y1, top(xb) + 0.012)]], c, hint=(0, 0, 1))
    m = 13                                                         # the ring of arch stones round the opening, front and back
    for i in range(m):
        t0, t1 = -3.2 + 6.4 * i / m, -3.2 + 6.4 * (i + 1) / m; xm = (t0 + t1) / 2
        ang = math.degrees(math.atan2(under(t1) - under(t0), t1 - t0))
        for yf in (y0 - 0.02, y1 + 0.02):
            with p.at(T(xm, yf, under(xm) + 0.17) @ Ry(-ang)): p.box((0, 0, 0), ((t1 - t0) * 1.02, 0.07, 0.34), mix(STONE, STONE_L, p.rnd.random()), chamfer=0.03, hi=STONE_L)
    for yr in (y0 + 0.07, y1 - 0.07):                              # low wooden rails
        k = 9
        for i in range(k):
            x = -3.7 + 7.4 * i / (k - 1)
            p.box((x, yr, top(x) + 0.24), (0.10, 0.10, 0.50), WOOD_D, chamfer=0.018, hi=WOOD)
            p.box((x, yr, top(x) + 0.50), (0.14, 0.14, 0.05), WOOD, chamfer=0.012)
        rail = [(x, yr, top(x) + 0.40) for x in [-3.7 + 7.4 * i / 24 for i in range(25)]]
        p.tube(rail, 0.04, 4, WOOD, smooth=False, up=(0, 1, 0), phase=45)
    return p


@prop("GrassCap")
def grass_cap():
    p = Part("GrassCap", jitter=0.06, gradient=0.0)                # the red grass along the top of a run of rock: 2 m, laid end to end
    y0, y1, lip = -0.74, 1.56, 0.26
    # seen from the side the top is a thin bright line, so only the lip is bright; behind it the mat falls into shade
    for a, b, c in ((y0 + lip, y0 + 0.62, mix(RED, RED_D, 0.80)), (y0 + 0.62, y0 + 1.15, mix(RED_D, BLACK, 0.45)), (y0 + 1.15, y1, mix(RED_D, BLACK, 0.72))):
        p.box((0, (a + b) / 2, -0.02), (2.0, b - a, 0.08), c, top=c, front=c)
    grass_top(p, -1.0, 1.0, y0, y0 + lip, 0.0, tufts=6)
    for i in range(9):                                             # tufts further back, in the shade
        x = lerp(-0.9, 0.9, p.rnd.random()); y = lerp(y0 + lip + 0.1, y1 - 0.25, p.rnd.random())
        for k in range(3):
            lean = (p.rnd.random() - 0.5) * 0.16
            p.blade((x + (k - 1) * 0.035, y, 0.015), (x + (k - 1) * 0.06 + lean, y, 0.10 + p.rnd.random() * 0.13), 0.05, mix(RED, RED_D, 0.55), RED)
    return p
