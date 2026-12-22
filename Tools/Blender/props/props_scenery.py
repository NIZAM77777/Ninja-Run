# Scenery, rendered into flat pictures: structures and decorative details.
import math
from proplib import *


@prop("StoneLantern", kind="sprite", ppm=220)
def stone_lantern():
    p = Part("StoneLantern", jitter=0.07)
    mossy = lambda i, j: MOSS if p.rnd.random() < 0.22 else (STONE_L if i % 2 else STONE)
    p.lathe([(0.0, 0.0), (0.47, 0.0, STONE_D), (0.47, 0.10, STONE_L), (0.36, 0.13, STONE), (0.36, 0.22, STONE_L), (0.20, 0.26, STONE)], seg=6, smooth=False)
    p.lathe([(0.135, 0.24, STONE), (0.12, 0.55, STONE_L), (0.155, 0.57, STONE), (0.155, 0.63, STONE_L), (0.115, 0.65, STONE), (0.105, 0.95, STONE)], seg=8, smooth=False)
    p.lathe([(0.10, 0.93, STONE_D), (0.30, 1.00, STONE), (0.37, 1.07, STONE_L), (0.37, 1.12, STONE_L), (0.0, 1.12)], seg=6, smooth=False)
    p.lathe([(0.25, 1.12, STONE), (0.25, 1.47, STONE)], seg=6, smooth=False)
    ap = 0.25 * math.cos(math.radians(30))
    for a in (0, 60, -60, 180):
        with p.at(Rz(a)):
            p.box((0, -ap - 0.002, 1.295), (0.17, 0.012, 0.24), GLOW, glow=True)
            p.box((0, -ap - 0.01, 1.295), (0.018, 0.012, 0.25), STONE_D)
            p.box((0, -ap - 0.01, 1.30), (0.18, 0.012, 0.018), STONE_D)
            for sx in (-1, 1): p.box((sx * 0.095, -ap - 0.006, 1.295), (0.022, 0.02, 0.27), STONE_L)
    p.lathe([(0.0, 1.46), (0.27, 1.46, STONE_D), (0.50, 1.50, STONE_D), (0.52, 1.55, STONE_L), (0.31, 1.68, STONE), (0.15, 1.79, STONE_L), (0.10, 1.81, STONE),
             (0.07, 1.85, STONE), (0.12, 1.92, STONE_L), (0.085, 1.99, STONE), (0.0, 2.08)], seg=6, smooth=False, colorfn=None)
    for k in range(7):                                             # moss on the roof and the base
        a = p.rnd.random() * 2 * math.pi; r = 0.30 + p.rnd.random() * 0.14
        p.blob((r * math.cos(a), r * math.sin(a), 1.60 - (r - 0.3) * 0.35), 0.06 + p.rnd.random() * 0.03, MOSS, detail=1, scale=(1, 1, 0.45))
    p.glow((0, -0.3, 1.30), 0.9, GLOW)
    return p


# ------------------------------------------------------------------ shared pieces for buildings
PLASTER, PLASTER_D = (0.84, 0.80, 0.72), (0.66, 0.62, 0.56)
LACQUER, LACQUER_D = (0.74, 0.14, 0.11), (0.50, 0.08, 0.08)
PAPER = (0.44, 0.28, 0.10)                 # lit paper screens: glows amber


def hip_roof(p, hw, hd, z0, rise, top_w=0.04, top_d=0.04, color=ROOF, alt=None, edge=None, lift=0.22, flare=0.08,
             rows=5, per=6, power=1.6, soffit=(0.33, 0.12, 0.10), ribs=True, c=(0.0, 0.0)):
    """A tiled roof: eaves hw x hd (half sizes) at height z0, sweeping up to a top of half size top_w x top_d. The corners curl up."""
    alt = alt or mix(color, ROOF_L, 0.45); edge = edge or ROOF_L
    cx, cy = c
    def ring(t, dz=0.0, shrink=1.0, lifted=True):
        a = max(lerp(hw, top_w, t ** 0.8), 0.02) * shrink; b = max(lerp(hd, top_d, t ** 0.8), 0.02) * shrink
        z = z0 + rise * t ** power + dz
        pts = []
        for (s0, s1) in (((-a, -b), (a, -b)), ((a, -b), (a, b)), ((a, b), (-a, b)), ((-a, b), (-a, -b))):
            for k in range(per):
                u = k / per
                x = lerp(s0[0], s1[0], u); y = lerp(s0[1], s1[1], u)
                k2 = ((1 - t) ** 2) * abs(2 * u - 1) ** 3 if lifted else 0.0
                pts.append((cx + x * (1 + flare * k2), cy + y * (1 + flare * k2), z + lift * k2))
        return pts
    n = 4 * per; core = (cx, cy, z0 - 0.6)
    def band(A, B, col, hint=None):
        VA = [p.v(q) for q in A]; VB = [p.v(q) for q in B]
        for j in range(n):
            j2 = (j + 1) % n
            if hint: p.face([VA[j], VA[j2], VB[j2], VB[j]], col, hint=hint)
            else: p.face([VA[j], VA[j2], VB[j2], VB[j]], col, inside=core)
    rings = [ring(i / rows) for i in range(rows + 1)]
    for i in range(rows): band(rings[i], rings[i + 1], color if i % 2 == 0 else alt)
    low = ring(0.0, dz=-0.09)
    band(low, rings[0], edge)
    band(ring(0.0, dz=-0.09, shrink=0.5, lifted=False), low, soffit, hint=(0, 0, -1))
    p.face([p.v(q) for q in rings[-1]], alt, hint=(0, 0, 1))
    if ribs:
        for k in range(4): p.tube([rings[i][k * per] for i in range(rows + 1)], 0.05, 5, alt, smooth=False)


def ridge(p, half, z, y=0.0, color=ROOF_L, horn=GOLD):
    """The beam along the top of a roof, with an upswept ornament at each end."""
    p.box((0, y, z + 0.06), (2 * half + 0.16, 0.20, 0.20), color, chamfer=0.03)
    for sx in (-1, 1):
        p.prism([(sx * (half + 0.02), z - 0.02), (sx * (half + 0.40), z + 0.04), (sx * (half + 0.56), z + 0.52), (sx * (half + 0.30), z + 0.26), (sx * (half + 0.02), z + 0.20)],
                0.14, horn, side=GOLD_D, y=y)


def wall(p, x0, x1, z0, z1, y, body, frame=PLANK_D, posts=2, t=0.11, depth=0.12):
    """A wall panel looking at the camera at depth y, with a timber frame laid over it."""
    p.box(((x0 + x1) / 2, y + depth / 2, (z0 + z1) / 2), (x1 - x0, depth, z1 - z0), body)
    p.box(((x0 + x1) / 2, y - 0.02, z1 - t / 2), (x1 - x0 + 0.04, 0.08, t), frame)
    p.box(((x0 + x1) / 2, y - 0.02, z0 + t / 2), (x1 - x0 + 0.04, 0.08, t), frame)
    for k in range(posts):
        p.box((lerp(x0, x1, k / (posts - 1)), y - 0.03, (z0 + z1) / 2), (t, 0.10, z1 - z0), frame)


def window(p, cx, cz, w, h, y, paper=PAPER, bar=BLACK, nx=3, nz=2, glow=True):
    """A paper screen behind a lattice."""
    p.box((cx, y, cz), (w, 0.03, h), paper, glow=glow)
    for i in range(nx + 1): p.box((cx - w / 2 + w * i / nx, y - 0.02, cz), (0.035, 0.03, h + 0.03), bar)
    for k in range(nz + 1): p.box((cx, y - 0.02, cz - h / 2 + h * k / nz), (w + 0.03, 0.03, 0.035), bar)


def paper_lantern(p, c, r=0.17, h=0.42, color=(0.80, 0.16, 0.10)):
    x, y, z = c
    with p.at(T(x, y, z)):
        p.lathe([(r * 0.45, -h / 2), (r * 0.9, -h * 0.3), (r, 0.0), (r * 0.9, h * 0.3), (r * 0.45, h / 2)], seg=8, color=color, glow=True)
        p.cyl((0, 0, -h / 2 - 0.04), (0, 0, -h / 2), r * 0.5, seg=8, color=BLACK); p.cyl((0, 0, h / 2), (0, 0, h / 2 + 0.04), r * 0.5, seg=8, color=BLACK)
        p.cyl((0, 0, h / 2 + 0.04), (0, 0, h / 2 + 0.3), 0.012, seg=4, color=BLACK)
    p.glow(c, 1.1, GLOW)


def crest(p, x, y, z, r, swirl=GOLD, disc=None, ring=None, glow=False):
    with p.at(T(x, y, z)): p.tomoe(r, swirl, disc=disc, ring=ring, glow=glow)


# ------------------------------------------------------------------ structures
@prop("Torii", kind="sprite", ppm=120)
def torii():
    p = Part("Torii", jitter=0.05, gradient=0.10)
    for sx in (-1, 1):
        p.cyl((sx * 2.0, 0, 0), (sx * 2.0, 0, 0.40), 0.38, 0.31, seg=10, color=STONE, cap_color=STONE_L, smooth=False)
        p.cyl((sx * 2.0, 0, 0.40), (sx * 1.86, 0, 4.25), 0.215, 0.185, seg=12, color=LACQUER)
        p.cyl((sx * 1.995, 0, 0.40), (sx * 1.983, 0, 0.74), 0.235, 0.228, seg=12, color=BLACK)
        p.cyl((sx * 1.862, 0, 4.20), (sx * 1.858, 0, 4.36), 0.26, 0.26, seg=12, color=BLACK)
        p.box((sx * 2.22, 0, 3.42), (0.10, 0.28, 0.20), LACQUER_D)
    p.box((0, 0, 3.42), (4.9, 0.20, 0.30), LACQUER, chamfer=0.03, hi=RED_L)
    p.box((0, -0.02, 3.92), (0.54, 0.16, 0.74), BLACK, chamfer=0.02)
    p.box((0, -0.105, 3.92), (0.38, 0.02, 0.58), GOLD_D)
    crest(p, 0, -0.12, 3.92, 0.15, swirl=BLACK)
    def beam(z, h, half, depth, col, curve, side):
        n = 14; xs = [-half + 2 * half * i / n for i in range(n + 1)]
        c = lambda x: curve * (abs(x) / half) ** 2.2
        low = [(x, z + c(x)) for x in xs]; up = [(x, z + h + c(x) * 1.3) for x in reversed(xs)]
        up[0] = (half + 0.16, up[0][1]); up[-1] = (-half - 0.16, up[-1][1])
        p.prism(low + up, depth, col, side=side)
    beam(4.36, 0.26, 2.75, 0.34, LACQUER, 0.20, LACQUER_D)
    beam(4.62, 0.25, 3.05, 0.48, BLACK, 0.30, ROOF_L)
    n = 18                                                          # the straw rope between the posts, with paper streamers
    path = [(-1.80 + 3.6 * i / n, -0.24, 3.10 - 0.30 * math.sin(math.pi * i / n)) for i in range(n + 1)]
    p.tube(path, [0.035 + 0.05 * math.sin(math.pi * i / n) for i in range(n + 1)], 7, colorfn=lambda i, j: ROPE if (i + j) % 3 else ROPE_D, up=(0, 1, 0))
    for k in (3, 7, 11, 15):
        x, y, z = path[k]
        for m in range(3): p.box((x + (0.05 if m % 2 else -0.05), y - 0.05, z - 0.14 - 0.15 * m), (0.14, 0.012, 0.16), (0.96, 0.95, 0.90))
    for k in (5, 9, 13):
        x, y, z = path[k]
        p.cyl((x, y, z - 0.05), (x, y, z - 0.42), 0.03, 0.075, seg=6, color=ROPE, smooth=False)
    return p


@prop("Shrine", kind="sprite", ppm=120)
def shrine():
    p = Part("Shrine", jitter=0.06, gradient=0.12)
    p.box((0, 0, 0.25), (4.2, 2.8, 0.5), STONE, chamfer=0.05, hi=STONE_L, top=STONE_L)
    p.box((0, 0, 0.57), (3.5, 2.3, 0.14), STONE_D, chamfer=0.03, hi=STONE, top=STONE)
    p.box((0, -1.52, 0.17), (1.7, 0.30, 0.34), STONE, chamfer=0.03, hi=STONE_L, top=STONE_L)
    p.box((0, -1.80, 0.085), (1.7, 0.30, 0.17), STONE, chamfer=0.03, hi=STONE_L, top=STONE_L)
    z0, z1, yf = 0.64, 2.50, -0.85
    p.box((0, 0.05, (z0 + z1) / 2), (2.5, 1.7, z1 - z0), PLANK_D)
    for (xa, xb) in ((-1.22, -0.58), (0.58, 1.22)):                 # plastered side bays
        wall(p, xa, xb, z0, z1, yf, PLASTER, frame=PLANK_D)
        p.box(((xa + xb) / 2, yf - 0.02, 1.15), (xb - xa, 0.08, 0.08), PLANK_D)
        window(p, (xa + xb) / 2, 1.82, 0.36, 0.50, yf - 0.01, nx=2, nz=3)
    p.box((0, yf, 1.50), (1.12, 0.04, 1.70), (0.16, 0.10, 0.09))    # the doors
    for sx in (-1, 1):
        window(p, sx * 0.28, 1.72, 0.44, 1.02, yf - 0.03, nx=3, nz=5)
        p.box((sx * 0.28, yf - 0.04, 0.90), (0.46, 0.03, 0.42), LACQUER_D)
        crest(p, sx * 0.28, yf - 0.06, 0.90, 0.12, swirl=GOLD)
    for x in (-1.25, -0.58, 0.58, 1.25): p.cyl((x, yf - 0.08, z0), (x, yf - 0.08, z1), 0.085, seg=8, color=LACQUER)
    p.box((0, yf - 0.08, z1 - 0.02), (2.9, 0.22, 0.20), LACQUER, chamfer=0.03, hi=RED_L)
    for sx in (-1, 1): p.box((sx * 1.47, yf - 0.08, z1 - 0.02), (0.06, 0.26, 0.24), GOLD)
    for x in (-1.0, -0.33, 0.33, 1.0): p.box((x, yf - 0.02, z1 + 0.14), (0.26, 0.5, 0.12), PLANK_D, chamfer=0.02)
    p.box((0, -1.12, 0.84), (0.80, 0.40, 0.40), WOOD, chamfer=0.03, top=PLANK_D)                    # offering box
    for k in range(5): p.box((-0.28 + 0.14 * k, -1.12, 1.045), (0.05, 0.36, 0.02), WOOD_L)
    hip_roof(p, 2.45, 1.75, z1 + 0.20, 1.20, top_w=1.25, top_d=0.06, lift=0.30, flare=0.10)
    ridge(p, 1.25, z1 + 1.38)
    for sx in (-1, 1): paper_lantern(p, (sx * 1.85, -1.35, 2.18))
    p.tube([(0, -1.30, 2.62), (0.02, -1.33, 2.0), (0, -1.34, 1.45)], 0.04, 6, colorfn=lambda i, j: RED if j % 2 else (0.95, 0.93, 0.88), up=(0, 1, 0))
    p.sphere((0, -1.30, 2.60), 0.10, GOLD, seg=8, rings=5)
    return p


@prop("Pagoda", kind="sprite", ppm=100)
def pagoda():
    p = Part("Pagoda", jitter=0.06, gradient=0.10)
    p.box((0, 0, 0.25), (5.0, 4.6, 0.5), STONE, chamfer=0.06, hi=STONE_L, top=STONE_L)
    p.box((0, -2.42, 0.17), (1.5, 0.3, 0.34), STONE, chamfer=0.03, top=STONE_L); p.box((0, -2.70, 0.085), (1.5, 0.3, 0.17), STONE, chamfer=0.03, top=STONE_L)
    z = 0.5
    tiers = ((1.50, 1.75, 2.60, 0.80), (1.18, 1.25, 2.12, 0.74), (0.92, 1.10, 1.74, 1.15))
    for k, (hw, hh, eave, rise) in enumerate(tiers):
        yf = -hw
        p.box((0, 0, z + hh / 2), (2 * hw, 2 * hw, hh), LACQUER_D)
        wall(p, -hw, hw, z, z + hh, yf, LACQUER, frame=(0.20, 0.10, 0.09), posts=4 if k == 0 else 3)
        if k == 0:
            p.box((0, yf - 0.03, z + 0.62), (0.80, 0.04, 1.24), (0.14, 0.09, 0.08))
            for sx in (-1, 1): window(p, sx * 0.20, z + 0.72, 0.32, 0.86, yf - 0.05, nx=2, nz=4)
            for sx in (-1, 1): window(p, sx * 1.0, z + 0.95, 0.52, 0.60, yf - 0.02, nx=3, nz=3)
        else:
            for sx in (-1, 1): window(p, sx * hw * 0.5, z + hh * 0.55, hw * 0.55, hh * 0.42, yf - 0.02, nx=3, nz=2)
            rz = z + 0.30                                           # balcony rail
            p.box((0, yf - 0.34, rz), (2 * hw + 0.7, 0.05, 0.05), LACQUER); p.box((0, yf - 0.34, rz - 0.17), (2 * hw + 0.7, 0.04, 0.04), LACQUER_D)
            m = 7
            for i in range(m): p.box((-(hw + 0.33) + (2 * hw + 0.66) * i / (m - 1), yf - 0.34, rz - 0.14), (0.05, 0.05, 0.34), LACQUER)
        p.box((0, 0, z + hh + 0.02), (2 * hw + 0.36, 2 * hw + 0.36, 0.16), (0.20, 0.10, 0.09), chamfer=0.03)
        for i in range(5): p.box((-hw + 2 * hw * i / 4, yf - 0.26, z + hh + 0.06), (0.16, 0.30, 0.12), GOLD_D if i % 2 else LACQUER_D)
        last = k == len(tiers) - 1
        nxt = 0.06 if last else tiers[k + 1][0] + 0.10
        hip_roof(p, eave, eave, z + hh + 0.12, rise, top_w=nxt, top_d=nxt, lift=0.30, flare=0.10, rows=5)
        for sx in (-1, 1): p.glow((sx * hw * 0.5, yf - 0.1, z + hh * 0.55), 0.8, GLOW)
        z += hh + 0.12 + rise * (1.0 if last else 0.80)
    p.cyl((0, 0, z - 0.1), (0, 0, z + 1.55), 0.045, 0.03, seg=6, color=GOLD_D)                      # the spire
    p.lathe([(0.20, z - 0.02, GOLD_D), (0.24, z + 0.08, GOLD), (0.10, z + 0.20, GOLD_L)], seg=8, smooth=False)
    for i in range(5):
        zz = z + 0.34 + i * 0.20; r = 0.21 - i * 0.028
        p.lathe([(0.03, zz - 0.025, GOLD_D), (r, zz - 0.025, GOLD), (r, zz + 0.025, GOLD_L), (0.03, zz + 0.025, GOLD)], seg=8, smooth=False)
    p.sphere((0, 0, z + 1.50), 0.10, GOLD_L, seg=8, rings=5, scale=(1, 1, 1.5), glow=True)
    return p


@prop("Watchtower", kind="sprite", ppm=120)
def watchtower():
    p = Part("Watchtower", jitter=0.07, gradient=0.10)
    deckz = 4.30
    legs = [(sx, sy) for sx in (-1, 1) for sy in (-1, 1)]
    foot = lambda sx, sy, z: (sx * (1.30 - 0.32 * z / deckz), sy * (1.05 - 0.22 * z / deckz), z)
    for sx, sy in legs:
        p.tube([foot(sx, sy, 0.0), foot(sx, sy, deckz)], 0.11, 6, WOOD_D if sy > 0 else PLANK, smooth=False)
        p.box(foot(sx, sy, 0.10), (0.42, 0.42, 0.20), STONE, chamfer=0.04, hi=STONE_L)
    for sy in (-1, 1):
        col = PLANK_D if sy > 0 else WOOD
        for (za, zb) in ((0.45, 2.10), (2.25, 3.95)):
            p.tube([foot(-1, sy, za), foot(1, sy, zb)], 0.06, 4, col, smooth=False, phase=45)
            p.tube([foot(1, sy, za), foot(-1, sy, zb)], 0.06, 4, col, smooth=False, phase=45)
        for zz in (2.18, 4.05): p.tube([foot(-1, sy, zz), foot(1, sy, zz)], 0.075, 4, col, smooth=False, phase=45)
    for sx in (-1, 1):
        for zz in (2.18, 4.05): p.tube([foot(sx, -1, zz), foot(sx, 1, zz)], 0.075, 4, PLANK_D, smooth=False, phase=45)
    for k in range(4):                                              # rope lashings where the braces cross
        for sx in (-1, 1): p.cyl(foot(sx, -1, 2.08 + (1.95 if k > 1 else 0) + 0.06 * (k % 2)), foot(sx, -1, 2.24 + (1.95 if k > 1 else 0) + 0.06 * (k % 2)), 0.13, seg=6, color=ROPE, smooth=False)
    lx = -0.35                                                      # the ladder leans against the front
    for sx in (-1, 1): p.tube([(lx + sx * 0.26, -1.42, 0.0), (lx + sx * 0.26, -1.20, deckz + 0.55)], 0.045, 4, WOOD_L, smooth=False, phase=45)
    for i in range(13):
        t = (i + 0.7) / 13.5
        p.cyl((lx - 0.28, lerp(-1.42, -1.20, t), lerp(0, deckz + 0.55, t)), (lx + 0.28, lerp(-1.42, -1.20, t), lerp(0, deckz + 0.55, t)), 0.03, seg=5, color=WOOD, smooth=False)
    p.box((0, 0, deckz + 0.08), (3.1, 2.5, 0.16), PLANK, chamfer=0.03, top=WOOD)
    for i in range(7): p.box((-1.35 + 0.45 * i, -1.26, deckz + 0.08), (0.12, 0.06, 0.20), PLANK_D)
    hx, hy, topz = 1.32, 1.05, deckz + 2.05
    for sx, sy in legs: p.box((sx * hx, sy * hy, (deckz + topz) / 2 + 0.08), (0.14, 0.14, topz - deckz), WOOD_D if sy > 0 else PLANK, chamfer=0.02)
    for (xa, xb) in ((-hx, 0.25), (0.75, hx)):                      # woven screens along the front rail; the gap is where the ladder arrives
        p.box(((xa + xb) / 2, -hy, deckz + 0.50), (xb - xa, 0.07, 0.62), WOOD, chamfer=0.01)
        m = max(2, int((xb - xa) / 0.19))
        for i in range(m): p.box((xa + (xb - xa) * (i + 0.5) / m, -hy - 0.04, deckz + 0.50), (0.035, 0.02, 0.62), PLANK_D)
        p.box(((xa + xb) / 2, -hy - 0.01, deckz + 0.84), (xb - xa + 0.06, 0.10, 0.08), WOOD_L, chamfer=0.015)
    p.box((0, hy, deckz + 0.75), (2 * hx, 0.07, 1.25), PLANK_D)
    p.box((0, -hy, topz - 0.06), (2 * hx + 0.3, 0.14, 0.14), PLANK_D, chamfer=0.02)
    hip_roof(p, 1.95, 1.60, topz + 0.10, 0.95, top_w=0.75, top_d=0.06, color=(0.22, 0.13, 0.10), alt=(0.33, 0.20, 0.13), edge=WOOD, lift=0.20, flare=0.06, rows=5)
    ridge(p, 0.75, topz + 1.03, color=PLANK_D, horn=LACQUER)
    paper_lantern(p, (0.95, -1.25, topz - 0.48), r=0.15, h=0.36)
    p.tube([(-1.32, 1.0, topz + 0.2), (-1.36, 1.0, topz + 2.45)], 0.035, 5, PLANK_D, smooth=False)   # flag
    fx, fz = -1.34, topz + 2.36
    rows = [[(fx + 1.05 * j / 6, 1.0 + 0.05 * math.sin(j * 1.3), fz - 0.62 * i / 3 - 0.10 * (j / 6) ** 2 - (0.10 * (j % 2) if i == 3 else 0)) for j in range(7)] for i in range(4)]
    p.grid(rows, LACQUER, double=True, back=LACQUER_D)
    crest(p, fx + 0.50, 0.94, fz - 0.33, 0.17, swirl=GOLD_L)
    return p


@prop("FortGate", kind="sprite", ppm=110)
def fort_gate():
    f = Part("Frame", jitter=0.07, gradient=0.10)
    k45 = 1 / math.cos(math.radians(45))
    dark = (0.17, 0.10, 0.09)
    for sx in (-1, 1):
        with f.at(T(sx * 3.15, 0.1, 0)):                            # battered stone bases, in courses
            n = 7; prof = []
            for i in range(n + 1):
                zz = 2.8 * i / n; hw = lerp(1.30, 1.02, (i / n) ** 0.8)
                prof.append((hw * k45, zz, STONE if i % 2 else mix(STONE, STONE_D, 0.5)))
            f.lathe(prof + [(0.0, 2.8)], seg=4, phase=45, smooth=False)
            for (bx, bz, bw) in ((-0.5, 0.35, 0.5), (0.35, 0.95, 0.6), (-0.3, 1.55, 0.55), (0.45, 2.15, 0.45), (-0.55, 2.35, 0.4)):
                f.box((bx, -1.22 + 0.10 * bz, bz), (bw, 0.10, 0.30), STONE_L if bx > 0 else STONE, chamfer=0.03)
            f.box((0, 0, 2.86), (2.3, 2.3, 0.14), dark, chamfer=0.03)
            f.box((0, 0, 3.62), (1.8, 1.8, 1.4), PLASTER_D)
            wall(f, -0.9, 0.9, 2.93, 4.30, -0.90, PLASTER, frame=dark, posts=3)
            f.box((0.45 * sx, -0.94, 3.66), (0.30, 0.04, 0.46), BLACK); f.box((-0.45 * sx, -0.94, 3.66), (0.12, 0.04, 0.5), BLACK)
            hip_roof(f, 1.45, 1.45, 4.36, 0.95, top_w=0.06, top_d=0.06, lift=0.26, flare=0.10, rows=4)
            f.cyl((0, 0, 5.25), (0, 0, 5.62), 0.06, 0.0, seg=6, color=GOLD)
            f.box((0, -1.24, 1.55), (0.72, 0.03, 1.55), LACQUER); f.box((0, -1.25, 2.34), (0.84, 0.05, 0.07), dark)   # hanging banner
            crest(f, 0, -1.27, 1.75, 0.24, swirl=GOLD_L)
            for q in range(4): f.box((-0.27 + 0.18 * q, -1.24, 0.72), (0.14, 0.03, 0.16 + 0.07 * (q % 2)), LACQUER)
        f.box((sx * 1.78, -0.05, 2.2), (0.46, 0.60, 4.4), dark, chamfer=0.04, hi=PLANK)                 # gate posts
        for zz in (0.5, 2.0, 3.4): f.box((sx * 1.78, -0.06, zz), (0.50, 0.64, 0.14), IRON, chamfer=0.02, hi=IRON_L)
        f.box((sx * 1.78, -0.05, 0.12), (0.62, 0.74, 0.24), STONE, chamfer=0.04, hi=STONE_L)
        f.box((sx * 1.50, -0.42, 2.55), (0.08, 0.20, 0.08), IRON)                                         # torch bracket
        f.cyl((sx * 1.50, -0.50, 2.55), (sx * 1.50, -0.50, 2.85), 0.05, 0.08, seg=6, color=IRON_D, smooth=False)
        with f.at(T(sx * 1.50, -0.50, 2.85)):
            f.flame(0.42, 0.11, FIRE_O); 
            with f.at(T(0, -0.09, 0)): f.flame(0.24, 0.06, FIRE_Y)
        f.glow((sx * 1.50, -0.5, 3.0), 1.3, FIRE_O)
    f.box((0, -0.05, 4.02), (4.4, 0.66, 0.56), dark, chamfer=0.05, hi=PLANK)                              # lintel
    for i in range(9): f.cyl((-1.6 + 0.4 * i, -0.38, 4.02), (-1.6 + 0.4 * i, -0.42, 4.02), 0.055, seg=6, color=GOLD, smooth=False)
    f.box((0, 0.15, 4.80), (4.3, 1.3, 1.05), PLASTER_D)
    wall(f, -2.15, 2.15, 4.30, 5.32, -0.50, PLASTER, frame=dark, posts=5)
    for x in (-1.6, -0.54, 0.54, 1.6): window(f, x, 4.80, 0.50, 0.44, -0.52, nx=3, nz=2)
    hip_roof(f, 3.05, 1.45, 5.40, 1.15, top_w=1.9, top_d=0.06, lift=0.34, flare=0.10, rows=5, per=8)
    ridge(f, 1.9, 6.53)
    d = Part("Doors", jitter=0.06, gradient=0.08)
    for sx in (-1, 1):
        for i in range(5):
            x = sx * (0.155 + 0.305 * i)
            d.box((x, 0.0, 1.86), (0.295, 0.14, 3.72), (0.26, 0.15, 0.10) if i % 2 else (0.21, 0.12, 0.09), chamfer=0.012)
        for zz in (0.42, 1.86, 3.30):
            d.box((sx * 0.775, -0.075, zz), (1.50, 0.03, 0.20), IRON, chamfer=0.01, hi=IRON_L)
            for i in range(5): d.cyl((sx * (0.16 + 0.305 * i), -0.09, zz), (sx * (0.16 + 0.305 * i), -0.115, zz), 0.04, seg=6, color=GOLD, smooth=False)
        d.cyl((sx * 0.26, -0.09, 1.30), (sx * 0.26, -0.12, 1.30), 0.10, seg=8, color=IRON_L, cap_color=IRON, smooth=False)
        d.tube([(sx * 0.26 + 0.09 * math.cos(a), -0.13, 1.22 + 0.09 * math.sin(a)) for a in (2 * math.pi * i / 10 for i in range(10))], 0.018, 5, GOLD, closed=True, up=(0, 1, 0), smooth=False)
    crest(d, 0, -0.10, 2.56, 0.46, swirl=GOLD, disc=(0.13, 0.08, 0.08), ring=GOLD_D)
    return [f, d]


# ------------------------------------------------------------------ plants and stones
@prop("Tree", kind="sprite", ppm=100)
def tree():
    p = Part("Tree", jitter=0.10, gradient=0.10)
    bark, bark_l = (0.22, 0.15, 0.14), (0.34, 0.24, 0.20)
    stripe = lambda i, j: bark_l if j in (5, 6) else bark
    p.tube([(0.0, 0, -0.05), (0.06, 0, 0.8), (-0.12, 0, 1.7), (0.02, 0, 2.6), (0.22, 0, 3.4), (0.3, 0, 4.2)], [0.36, 0.27, 0.22, 0.19, 0.14, 0.08], 8, colorfn=stripe, up=(0, 1, 0))
    for (a, ln) in ((20, 0.6), (150, 0.55), (250, 0.5), (320, 0.6)):                                   # roots
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        p.tube([(0.12 * ca, 0.12 * sa, 0.45), (0.38 * ca, 0.38 * sa, 0.12), (ln * 1.2 * ca, ln * 1.2 * sa * 0.7, -0.03)], [0.14, 0.10, 0.03], 6, bark, up=(0, 1, 0))
    for path, rad in (([(-0.1, 0, 1.75), (-0.8, 0.05, 2.5), (-1.7, 0, 3.0), (-2.2, 0, 3.6)], [0.15, 0.12, 0.08, 0.04]),
                      ([(0.03, 0, 2.5), (0.9, -0.05, 3.0), (1.8, 0, 3.4), (2.4, 0, 3.9)], [0.14, 0.11, 0.08, 0.04]),
                      ([(0.1, 0, 3.0), (-0.5, 0.1, 3.8), (-0.9, 0, 4.6)], [0.11, 0.08, 0.04]),
                      ([(0.25, 0, 3.5), (0.9, -0.1, 4.3), (1.1, 0, 5.0)], [0.10, 0.07, 0.04])):
        p.tube(path, rad, 6, colorfn=stripe, up=(0, 1, 0))
    hot = (1.0, 0.42, 0.16)
    def leaves(n):
        k = max(0.0, min(1.0, n.z * 0.55 + 0.5 - n.x * 0.15)); r = p.rnd.random()
        c = mix(RED_D, RED_L, k)
        return mix(c, hot, 0.5) if r < 0.10 and k > 0.5 else (darken(c, 0.2) if r > 0.93 else c)
    crown = ((0.1, 0.0, 4.9, 1.55), (-1.55, 0.1, 4.25, 1.2), (1.7, -0.1, 4.4, 1.25), (-0.75, -0.35, 5.7, 1.1), (1.0, 0.2, 5.8, 1.05),
             (-2.5, 0.0, 3.65, 0.8), (2.65, 0.0, 3.85, 0.85), (0.15, -0.7, 4.1, 0.95), (-1.2, -0.5, 3.6, 0.6), (1.3, -0.5, 3.6, 0.62), (0.2, 0.1, 6.5, 0.7))
    for (x, y, z, r) in crown: p.blob((x, y, z), r, leaves, detail=2, noise=0.20, scale=(1.0, 0.8, 0.82))
    for i in range(16):                                             # loose clusters break up the outline
        a = 2 * math.pi * i / 16 + p.rnd.random() * 0.3
        x, z = 0.1 + 2.9 * math.cos(a) * (0.75 + 0.3 * p.rnd.random()), 4.75 + 1.9 * math.sin(a) * (0.8 + 0.3 * p.rnd.random())
        if z < 3.2: continue
        p.blob((x, -0.2, z), 0.26 + 0.16 * p.rnd.random(), leaves, detail=1, noise=0.25, scale=(1.0, 0.8, 0.8))
    return p


@prop("Bamboo", kind="sprite", ppm=110)
def bamboo():
    p = Part("Bamboo", jitter=0.05, gradient=0.08)
    greens = ((0.42, 0.66, 0.24), (0.33, 0.56, 0.20), (0.50, 0.72, 0.28))
    stalks = ((-0.75, 0.10, -0.35, 5.2, 0.075), (-0.30, -0.12, -0.10, 6.4, 0.09), (0.15, 0.15, 0.12, 5.8, 0.08), (0.55, -0.05, 0.40, 6.1, 0.085),
              (0.95, 0.12, 0.55, 4.6, 0.07), (-1.05, -0.10, -0.70, 3.6, 0.06))
    for k, (x0, y0, lean, H, r) in enumerate(stalks):
        col = greens[k % 3]; z = 0.0; i = 0
        pos = lambda zz: (x0 + lean * (zz / H) ** 2, y0, zz)
        while z < H - 0.05:
            z1 = min(H, z + 0.44 + 0.05 * (i % 3) + (z / H) * 0.12)
            rr, rr1 = r * (1 - 0.5 * z / H), r * (1 - 0.5 * z1 / H)
            p.cyl(pos(z), pos(z1), rr, rr1, seg=7, color=col if i % 2 == 0 else lighten(col, 0.10))
            if z1 < H: p.cyl(pos(z1 - 0.015), pos(z1 + 0.015), rr1 * 1.22, seg=7, color=darken(col, 0.35))
            if z1 > H * 0.42 and i % 2 == 0:
                side = 1 if (i // 2 + k) % 2 else -1
                bx, by, bz = pos(z1)
                tip = (bx + side * (0.55 + 0.3 * p.rnd.random()), by - 0.05, bz + 0.28 - 0.15 * p.rnd.random())
                p.tube([(bx, by, bz), tip], 0.014, 4, darken(col, 0.25), smooth=False)
                for m in range(5):
                    t = 0.30 + 0.70 * m / 4
                    b = (lerp(bx, tip[0], t), lerp(by, tip[1], t) - 0.02 * m, lerp(bz, tip[2], t))
                    a = math.radians(-70 + 24 * m + 14 * p.rnd.random()); L = 0.40 + 0.20 * p.rnd.random()
                    p.leaf(b, (b[0] + side * L * math.cos(a), b[1], b[2] + L * math.sin(a)), 0.11, GREEN, GREEN_L, belly=0.7, thick=0.02)
            z = z1; i += 1
        tx, ty, tz = pos(H)
        for m in range(4):
            a = math.radians(35 + 35 * m); L = 0.42 + 0.15 * p.rnd.random()
            p.leaf((tx, ty, tz - 0.03), (tx + L * math.cos(a), ty, tz + L * math.sin(a) * 0.8), 0.10, GREEN, GREEN_L, belly=0.7, thick=0.02)
    return p


def rock_tone(p, moss=0.0):
    def tone(n):
        k = max(0.0, min(1.0, n.z * 0.55 + 0.45 - n.x * 0.12))
        if moss > 0 and n.z > 0.55 and p.rnd.random() < moss: return MOSS if p.rnd.random() < 0.6 else GREEN
        return mix(ROCK_D, ROCK_L, k)
    return tone


@prop("Boulder", kind="sprite", ppm=170)
def boulder():
    p = Part("Boulder", jitter=0.07, gradient=0.16)
    tone = rock_tone(p, 0.30)
    p.blob((0, 0, 0.55), 0.95, tone, detail=2, noise=0.20, scale=(1.25, 0.85, 0.85), flat_bottom=0.0)
    p.blob((1.05, -0.15, 0.30), 0.55, tone, detail=2, noise=0.22, scale=(1.1, 0.9, 0.85), flat_bottom=0.0)
    p.blob((-1.0, 0.1, 0.26), 0.50, tone, detail=1, noise=0.22, scale=(1.2, 0.9, 0.8), flat_bottom=0.0)
    p.blob((0.45, -0.55, 0.14), 0.26, rock_tone(p), detail=1, noise=0.25, flat_bottom=0.0)
    for i in range(14):
        x = -1.5 + 3.0 * p.rnd.random(); L = 0.18 + 0.22 * p.rnd.random()
        p.leaf((x, -0.62, 0.0), (x + (p.rnd.random() - 0.5) * 0.2, -0.62, L), 0.07, RED, RED_L, thick=0.03)
    return p


def grass_tuft(p, base, tip, n=30, spread=0.62, hi=0.72):
    for i in range(n):
        u = (i + 0.5) / n * 2 - 1
        x = u * spread + (p.rnd.random() - 0.5) * 0.08; y = (p.rnd.random() - 0.5) * 0.22
        L = (hi * (1 - 0.55 * abs(u) ** 1.5)) * (0.55 + 0.45 * p.rnd.random())
        lean = u * 0.30 + (p.rnd.random() - 0.5) * 0.18
        k = p.rnd.random()
        p.leaf((x, y, -0.02), (x + lean, y, L), 0.085, mix(base, darken(base, 0.3), k * 0.6), mix(tip, base, k * 0.4), bend=(lean * 0.25, 0, 0), segs=4, thick=0.03)


@prop("Grass", kind="sprite", ppm=200)
def grass():
    p = Part("Grass", jitter=0.06, gradient=0.25)
    grass_tuft(p, RED, RED_L)
    return p


@prop("Statue", kind="sprite", ppm=200)
def statue():
    p = Part("Statue", jitter=0.06, gradient=0.14)                  # a guardian lion-dog on a pedestal, looking along +X
    tone = lambda n: mix(STONE_D, STONE_L, max(0.0, min(1.0, n.z * 0.5 + 0.5 - n.x * 0.1)))
    p.box((0, 0, 0.09), (1.5, 1.0, 0.18), STONE_D, chamfer=0.03, hi=STONE)
    p.box((0, 0, 0.27), (1.3, 0.86, 0.18), STONE, chamfer=0.03, hi=STONE_L)
    p.box((0, 0, 0.62), (1.12, 0.74, 0.52), STONE, chamfer=0.04, hi=STONE_L)
    p.box((0, -0.375, 0.62), (0.72, 0.02, 0.32), STONE_D)
    crest(p, 0, -0.39, 0.62, 0.12, swirl=STONE_L)
    p.box((0, 0, 0.93), (1.28, 0.86, 0.12), STONE_L, chamfer=0.03)
    z = 0.99
    p.blob((-0.22, 0, z + 0.25), 0.30, tone, detail=2, noise=0.05, scale=(1.25, 0.95, 0.85))            # haunches
    p.blob((0.04, 0, z + 0.50), 0.27, tone, detail=2, noise=0.05, scale=(0.95, 0.9, 1.25))              # chest
    for sy in (-1, 1):
        p.cyl((0.25, sy * 0.13, z), (0.19, sy * 0.13, z + 0.52), 0.075, 0.09, seg=7, color=STONE, smooth=False)
        p.blob((0.29, sy * 0.13, z + 0.05), 0.10, tone, detail=1, noise=0.05, scale=(1.3, 1, 0.6), flat_bottom=z)
        p.blob((-0.10, sy * 0.22, z + 0.07), 0.12, tone, detail=1, noise=0.05, scale=(1.7, 1, 0.6), flat_bottom=z)
    p.blob((0.22, 0, z + 0.93), 0.25, tone, detail=2, noise=0.04, scale=(1.05, 0.95, 0.95))             # head
    p.box((0.45, 0, z + 0.86), (0.20, 0.25, 0.15), STONE, chamfer=0.04, hi=STONE_L)                     # muzzle
    p.box((0.44, 0, z + 0.745), (0.17, 0.21, 0.06), STONE, chamfer=0.015)                               # jaw
    p.box((0.47, -0.11, z + 0.785), (0.13, 0.02, 0.03), BLACK)                                          # the open mouth
    for k in range(3): p.cyl((0.42 + 0.045 * k, -0.115, z + 0.80), (0.42 + 0.045 * k, -0.115, z + 0.765), 0.016, 0.0, seg=4, color=STONE_L, smooth=False)
    p.box((0.555, 0, z + 0.905), (0.04, 0.10, 0.05), STONE_D)
    for sy in (-1, 1):
        p.box((0.39, sy * 0.125, z + 0.975), (0.075, 0.02, 0.035), GOLD_L, glow=True)
        p.box((0.39, sy * 0.13, z + 1.01), (0.11, 0.03, 0.03), STONE_D)
        p.cyl((0.15, sy * 0.20, z + 1.08), (0.08, sy * 0.25, z + 1.24), 0.075, 0.0, seg=5, color=STONE_L, smooth=False)
    for (x, zz, r) in ((0.02, 0.98, 0.13), (-0.07, 0.84, 0.14), (-0.01, 0.70, 0.13), (0.14, 0.64, 0.11), (-0.14, 1.06, 0.11), (0.06, 1.15, 0.11), (-0.21, 0.92, 0.10), (-0.16, 0.74, 0.11)):
        for sy in (-1, 0, 1): p.blob((x, sy * 0.17, z + zz), r, STONE_L if (int(x * 100) + sy) % 2 else STONE, detail=1, noise=0.10)
    p.tube([(-0.48, 0, z + 0.16), (-0.64, 0, z + 0.46), (-0.52, 0, z + 0.78), (-0.62, 0, z + 1.04)], [0.10, 0.16, 0.12, 0.0], 6, STONE_L, smooth=False, up=(0, 1, 0))
    p.blob((-0.60, 0, z + 0.50), 0.17, tone, detail=1, noise=0.12)
    p.tube([(0.10 + 0.20 * math.cos(a), 0.22 * math.sin(a), z + 0.70 + 0.05 * math.cos(a)) for a in (2 * math.pi * i / 10 for i in range(10))], 0.03, 5, LACQUER, closed=True, smooth=False)
    p.sphere((0.31, -0.02, z + 0.64), 0.055, GOLD, seg=6, rings=4)
    for (x, y, zz, r) in ((-0.5, -0.3, 0.99, 0.09), (0.5, 0.2, 0.99, 0.08), (-0.6, -0.4, 0.36, 0.10), (0.62, -0.42, 0.18, 0.09), (-0.3, -0.35, z + 0.42, 0.06)):
        p.blob((x, y, zz), r, MOSS, detail=1, noise=0.2, scale=(1.3, 1.0, 0.45))
    return p
