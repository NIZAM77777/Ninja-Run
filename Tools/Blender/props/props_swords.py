# Swords. Each is modelled standing on its grip: the hand holds the origin, the blade runs up +Z, the cutting edge
# faces -Y and the back curves away toward +Y. The scabbard is a second part, modelled in place over the blade.
import math
from proplib import *

LEN, WIDTH, THICK, BASE, CURVE = 0.64, 0.050, 0.012, 0.034, 0.046


def section(u):
    """Height, width, centre line and thickness of the blade at u (0 = guard, 1 = point)."""
    z = BASE + LEN * u
    w = WIDTH * (1.0 if u < 0.8 else max(0.06, 1.0 - ((u - 0.8) / 0.2) ** 1.6))
    y0 = CURVE * u * u + (WIDTH - w) * 0.5
    t = THICK * (1.0 if u < 0.8 else max(0.25, 1.0 - (u - 0.8) / 0.2))
    return z, w, y0, t


def blade(p, flat, edge, back, glow_flat=False, glow_edge=False, n=18):
    rings = []
    for i in range(n + 1):
        z, w, y0, t = section(i / n)
        rings.append(((-t / 2, y0 + w / 2, z), (t / 2, y0 + w / 2, z), (t / 2, y0 - w * 0.10, z), (0.0, y0 - w / 2, z), (-t / 2, y0 - w * 0.10, z), (0.0, y0 + w * 0.2, z)))
    paint = ((back, glow_flat), (flat, glow_flat), (edge, glow_edge), (edge, glow_edge), (flat, glow_flat))
    for a, b in zip(rings[:-1], rings[1:]):
        mid = tuple((a[5][k] + b[5][k]) / 2 for k in range(3))
        for k in range(5):
            p.face([p.v(a[k]), p.v(a[(k + 1) % 5]), p.v(b[(k + 1) % 5]), p.v(b[k])], paint[k][0], glow=paint[k][1], inside=mid)
    p.face([p.v(q) for q in rings[0][:5]], back, hint=(0, 0, -1))
    p.face([p.v(q) for q in rings[-1][:5]], edge, glow=glow_edge, hint=(0, 0, 1))


def vine(p, color, glow=True, n=12):
    """A vine with leaves cut into both flats of the blade."""
    for sx in (-1, 1):
        prev = None
        for i in range(n):
            z, w, y0, t = section(0.06 + 0.68 * i / (n - 1))
            x = sx * (t / 2 + 0.0008); yc = y0 + w * 0.19 + 0.005 * math.sin(i * 1.9)
            if prev:
                p.face([p.v((x, prev[0] - 0.0024, prev[1])), p.v((x, prev[0] + 0.0024, prev[1])), p.v((x, yc + 0.0024, z)), p.v((x, yc - 0.0024, z))], color, glow, hint=(sx, 0, 0))
            prev = (yc, z)
            d = 1 if i % 2 else -1
            p.face([p.v((x, yc, z)), p.v((x, yc + d * 0.0045, z + 0.013)), p.v((x, yc + d * 0.0125, z + 0.020)), p.v((x, yc + d * 0.0095, z + 0.006))], color, glow, hint=(sx, 0, 0))


def grip(p, wrap, diamond, cap, cap_l, cap_d, glow=False):
    with p.at(S(0.8, 1, 1)):
        p.cyl((0, 0, -0.150), (0, 0, 0.016), 0.0175, seg=10, color=wrap)
        p.lathe([(0.0, -0.168), (0.016, -0.166, cap_d), (0.0215, -0.158, cap), (0.0215, -0.150, cap_l), (0.018, -0.146, cap), (0.0, -0.146)], seg=10, smooth=False)
        p.lathe([(0.019, 0.004, cap_d), (0.019, 0.016, cap)], seg=10, smooth=False)
    for sx in (-1, 1):
        for i in range(5):
            z = -0.130 + 0.031 * i; x = sx * 0.0146
            p.face([p.v((x, 0, z + 0.0115)), p.v((x, 0.0062, z)), p.v((x, 0, z - 0.0115)), p.v((x, -0.0062, z))], diamond, glow, hint=(sx, 0, 0))


def round_guard(p, mid, light, dark):
    p.lathe([(0.0, 0.015), (0.045, 0.015, dark), (0.051, 0.019, mid), (0.051, 0.027, light), (0.045, 0.031, light), (0.0, 0.031)], seg=14, smooth=False)
    p.box((0, 0.0, 0.046), (0.0175, 0.056, 0.030), light, chamfer=0.003)          # the collar at the foot of the blade


def scabbard(p, body, shine, fit, fit_l, fit_d, cord, n=16, motif=None, glow=False):
    """Lacquered sheath, following the curve of the blade. motif(p, x, y, z, sx) decorates its two flat sides."""
    hw, ht = WIDTH / 2 + 0.009, 0.0125
    def ring(u, k=1.0, grow=1.0):
        z = BASE + 0.004 + LEN * 1.035 * u; yc = CURVE * u * u
        pts = []
        for j in range(8):
            a = 2 * math.pi * j / 8 + math.pi / 8
            pts.append((ht * grow * k * math.cos(a), yc + hw * grow * k * math.sin(a) * (1.0 if abs(math.sin(a)) > 0.5 else 1.0), z))
        return pts, (0.0, yc, z)
    def band(u0, u1, cols, grow=1.0, k0=1.0, k1=1.0, glowing=False):
        A, ca = ring(u0, k0, grow); Bv, cb = ring(u1, k1, grow)
        mid = tuple((ca[i] + cb[i]) / 2 for i in range(3))
        for j in range(8):
            j2 = (j + 1) % 8
            p.face([p.v(A[j]), p.v(A[j2]), p.v(Bv[j2]), p.v(Bv[j])], cols[j] if isinstance(cols, list) else cols, glow=glowing, inside=mid)
        return A, Bv
    lac = [shine if j in (1, 6) else body for j in range(8)]
    for i in range(n):
        u0, u1 = i / n, (i + 1) / n
        band(u0, u1, lac, k1=(0.72 if i == n - 1 else 1.0))
    A, c0 = ring(0.0); p.face([p.v(q) for q in A], fit_d, hint=(0, 0, -1))
    Bv, c1 = ring(1.0, 0.72); p.face([p.v(q) for q in Bv], fit_d, hint=(0, 0, 1))
    band(0.0, 0.055, [fit_l if j in (1, 6) else fit for j in range(8)], grow=1.10)                      # mouth
    band(0.90, 1.004, [fit_l if j in (1, 6) else fit for j in range(8)], grow=1.10, k1=0.74)            # shoe
    Bv, _ = ring(1.004, 0.74, 1.10); p.face([p.v(q) for q in Bv], fit_d, hint=(0, 0, 1))
    band(0.20, 0.235, cord, grow=1.12); band(0.26, 0.275, cord, grow=1.08)                              # cord binding
    zk = BASE + 0.004 + LEN * 1.035 * 0.2175; yk = CURVE * 0.2175 ** 2
    p.box((0.017, yk, zk), (0.014, 0.022, 0.034), fit, chamfer=0.003)                                    # cord knob
    p.tube([(0.02, yk + 0.006, zk), (0.03, yk + 0.03, zk - 0.03), (0.022, yk + 0.02, zk - 0.085), (0.026, yk + 0.034, zk - 0.13)], [0.0045, 0.0045, 0.004, 0.006], 5, cord, smooth=False)
    if motif:
        for sx in (-1, 1):
            for u in (0.36, 0.52, 0.68, 0.82):
                z = BASE + 0.004 + LEN * 1.035 * u
                motif(p, sx * (ht * math.cos(math.pi / 8) + 0.0008), CURVE * u * u, z, sx)


def cloud(color, glow=True):
    def draw(p, x, y, z, sx):
        with p.at(T(x, y, z) @ Rz(90 * sx)): p.tomoe(0.0155, color, glow=glow, seg=14)
        for d in (-1, 1):
            p.face([p.v((x, y + d * 0.004, z + d * 0.022)), p.v((x, y + d * 0.016, z + d * 0.030)), p.v((x, y + d * 0.019, z + d * 0.040)), p.v((x, y + d * 0.008, z + d * 0.033))], color, glow, hint=(sx, 0, 0))
    return draw


@prop("Sword_Training", folder="Weapons")
def sword_training():
    s = Part("Sword", jitter=0.0, gradient=0.0)
    blade(s, (0.74, 0.78, 0.86), (0.96, 0.98, 1.0), (0.50, 0.53, 0.62))
    round_guard(s, GOLD, GOLD_L, GOLD_D)
    grip(s, (0.09, 0.08, 0.11), (0.93, 0.92, 0.88), GOLD, GOLD_L, GOLD_D)
    c = Part("Scabbard", jitter=0.0, gradient=0.0)
    scabbard(c, (0.07, 0.07, 0.10), (0.24, 0.24, 0.32), GOLD, GOLD_L, GOLD_D, (0.78, 0.14, 0.12))
    return [s, c]


@prop("Sword_Iron", folder="Weapons")
def sword_iron():
    s = Part("Sword", jitter=0.0, gradient=0.0)                     # the plain blade the enemy swordsmen carry
    blade(s, (0.58, 0.60, 0.68), (0.84, 0.86, 0.92), (0.36, 0.37, 0.44))
    round_guard(s, IRON, IRON_L, IRON_D)
    grip(s, (0.36, 0.08, 0.08), (0.10, 0.08, 0.09), IRON, IRON_L, IRON_D)
    c = Part("Scabbard", jitter=0.0, gradient=0.0)
    scabbard(c, (0.16, 0.10, 0.09), (0.32, 0.22, 0.18), IRON, IRON_L, IRON_D, (0.36, 0.08, 0.08))
    return [s, c]


@prop("Sword_Shadow", folder="Weapons")
def sword_shadow():
    blue, blue_l, blue_d, white = (0.16, 0.50, 0.95), (0.55, 0.85, 1.0), (0.06, 0.16, 0.40), (0.88, 0.97, 1.0)
    s = Part("Sword", jitter=0.0, gradient=0.0)
    blade(s, blue, white, blue_d, glow_flat=True, glow_edge=True)
    vine(s, white)
    with s.at(S(0.62, 1, 1)):                                       # a pointed guard, dark with a lit rim
        s.lathe([(0.0, 0.014), (0.050, 0.014, IRON_D), (0.060, 0.021, (0.10, 0.12, 0.20)), (0.060, 0.026, blue_l), (0.050, 0.032, IRON), (0.0, 0.032)], seg=4, smooth=False)
    s.box((0, 0.0, 0.046), (0.0175, 0.056, 0.030), (0.10, 0.12, 0.20), chamfer=0.003)
    for sx in (-1, 1): s.face([s.v((sx * 0.0092, 0, 0.057)), s.v((sx * 0.0092, 0.008, 0.046)), s.v((sx * 0.0092, 0, 0.035)), s.v((sx * 0.0092, -0.008, 0.046))], blue_l, True, hint=(sx, 0, 0))
    grip(s, (0.05, 0.06, 0.10), blue_l, IRON, IRON_L, IRON_D, glow=True)
    s.tube([(0, 0, -0.166), (0, 0.010, -0.188), (0, 0.026, -0.212)], 0.0032, 5, blue, smooth=False)   # tassel
    s.sphere((0, 0.028, -0.216), 0.0075, blue_l, seg=6, rings=4)
    s.cyl((0, 0.030, -0.222), (0, 0.046, -0.282), 0.0065, 0.0125, seg=7, color=blue, cap_color=blue_d, smooth=False, colorfn=lambda j: blue if j % 2 else blue_l)
    c = Part("Scabbard", jitter=0.0, gradient=0.0)
    scabbard(c, (0.05, 0.06, 0.10), (0.16, 0.20, 0.34), (0.20, 0.24, 0.36), (0.42, 0.50, 0.70), (0.08, 0.09, 0.14), blue, motif=cloud(blue_l))
    return [s, c]


@prop("Sword_Crimson", folder="Weapons")
def sword_crimson():
    red, red_l, dark = (0.90, 0.16, 0.14), (1.0, 0.55, 0.42), (0.13, 0.05, 0.07)
    s = Part("Sword", jitter=0.0, gradient=0.0)                     # the masked enemy's blade
    blade(s, dark, red_l, (0.06, 0.03, 0.04), glow_flat=False, glow_edge=True)
    vine(s, red, n=9)
    with s.at(S(0.62, 1, 1)):
        s.lathe([(0.0, 0.014), (0.052, 0.014, BLACK), (0.064, 0.021, dark), (0.064, 0.026, GOLD), (0.052, 0.032, BLACK), (0.0, 0.032)], seg=4, smooth=False)
    s.box((0, 0.0, 0.046), (0.0175, 0.056, 0.030), GOLD_D, chamfer=0.003)
    grip(s, (0.30, 0.05, 0.07), (0.05, 0.04, 0.05), GOLD_D, GOLD, BLACK)
    c = Part("Scabbard", jitter=0.0, gradient=0.0)
    scabbard(c, (0.20, 0.04, 0.06), (0.42, 0.10, 0.10), GOLD_D, GOLD, BLACK, BLACK, motif=cloud(GOLD, glow=False))
    return [s, c]
