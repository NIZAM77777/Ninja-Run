# Interactive objects: crate, barrel, jar, lantern post, banner, lever.
import math
from proplib import *


@prop("Crate")
def crate():
    p = Part("Crate", jitter=0.07)
    s, fw = 1.0, 0.115; h = s / 2; e = h - fw / 2
    p.box((0, 0, h), (s - 0.07, s - 0.07, s - 0.07), PLANK)
    for k in (-0.19, 0.0, 0.19):                                   # gaps between the boards of each panel
        p.box((k, 0, h), (0.018, s - 0.066, s - 0.24), PLANK_D)
        p.box((0, k, h), (s - 0.066, 0.018, s - 0.24), PLANK_D)
        p.box((k, 0, h), (0.018, s - 0.24, s - 0.066), PLANK_D)
    for a in (-1, 1):                                              # the twelve beams of the frame
        for b in (-1, 1):
            p.box((0, a * e, h + b * e), (s, fw, fw), WOOD, chamfer=0.017)
            p.box((a * e, 0, h + b * e), (fw, s - 2 * fw, fw), WOOD, chamfer=0.017)
            p.box((a * e, b * e, h), (fw, fw, s - 2 * fw), WOOD, chamfer=0.017)
    for sy in (-1, 1):                                             # crossed braces front and back, one brace each side
        for ang in (45, -45):
            with p.at(T(0, sy * (h - 0.014), h) @ Ry(ang)): p.box((0, 0, 0), (0.095, 0.05, 1.06), WOOD_L, chamfer=0.012)
    for sx in (-1, 1):
        with p.at(T(sx * (h - 0.014), 0, h) @ Rx(45 * sx)): p.box((0, 0, 0), (0.05, 0.095, 1.06), WOOD_L, chamfer=0.012)
    for sx in (-1, 1):                                             # nail heads
        for sz in (-1, 1):
            for sy in (-1, 1): p.box((sx * e, sy * (h + 0.002), h + sz * e), (0.03, 0.012, 0.03), IRON_D)
    return p


@prop("Barrel")
def barrel():
    p = Part("Barrel", jitter=0.03)
    H, R, Rb, seg = 1.06, 0.335, 0.435, 16
    def rad(z): return R + (Rb - R) * math.sin(math.pi * min(1.0, max(0.0, z / H))) ** 0.9
    shade = [0.84 + p.rnd.random() * 0.30 for _ in range(seg)]
    zs = [0.0, 0.10, 0.26, 0.42, 0.53, 0.64, 0.80, 0.96, H]
    prof = [(0.0, 0.0), (rad(0) - 0.02, 0.0)] + [(rad(z), z) for z in zs] + [(rad(H) - 0.05, H), (rad(H) - 0.05, H - 0.055), (0.0, H - 0.055)]
    n = len(prof)
    def col(i, j):
        if i <= 1: return PLANK_D
        if i == n - 4: return WOOD_L
        if i == n - 3: return PLANK_D
        if i == n - 2: return PLANK
        return tuple(min(1.0, c * shade[j]) for c in WOOD)
    p.lathe(prof, seg, smooth=False, colorfn=col)
    rl = rad(H) - 0.05
    for k in (-0.12, 0.0, 0.12):                                   # boards of the lid
        p.box((k, 0, H - 0.053), (0.014, 2 * rl * math.sqrt(1 - (k / rl) ** 2) * 0.97, 0.006), PLANK_D)
    for zc, wide in ((0.15, 0.05), (0.91, 0.05), (0.40, 0.022), (0.66, 0.022)):   # iron hoops
        p.lathe([(rad(zc - wide) + 0.002, zc - wide - 0.012, IRON_D), (rad(zc - wide) + 0.022, zc - wide, IRON),
                 (rad(zc + wide) + 0.022, zc + wide, IRON_L), (rad(zc + wide) + 0.002, zc + wide + 0.012)], seg, smooth=False)
    return p


@prop("Jar")
def jar():
    p = Part("Jar", jitter=0.0, gradient=0.28)
    body, shine = (0.155, 0.145, 0.215), (0.36, 0.35, 0.48)
    prof = [(0.0, 0.0), (0.17, 0.0), (0.205, 0.03), (0.275, 0.16), (0.315, 0.32), (0.30, 0.46), (0.235, 0.58), (0.16, 0.655),
            (0.128, 0.70, RED_D), (0.14, 0.735), (0.175, 0.765), (0.17, 0.785, shine), (0.125, 0.785, INK), (0.115, 0.72, BLACK), (0.0, 0.72)]
    seg = 18
    def col(i, j):
        if len(prof[i]) > 2: return prof[i][2]
        if 4 <= i <= 6 and j in (10, 11): return shine if j == 11 else mix(body, shine, 0.5)      # a painted highlight on the shoulder
        return body
    p.lathe(prof, seg, smooth=True, colorfn=col)
    wall = prof[1:8]
    def r_at(z):
        for a, b in zip(wall, wall[1:]):
            if a[1] <= z <= b[1]: return lerp(a[0], b[0], (z - a[1]) / max(b[1] - a[1], 1e-6))
        return wall[-1][0]
    def warp(x, z, lift):
        zz = 0.34 + z; r = r_at(zz); xx = max(-r * 0.98, min(r * 0.98, x))
        return (xx, -math.sqrt(max(r * r - xx * xx, 1e-6)) - lift - 0.003, zz)
    p.tomoe(0.155, RED, ring=RED, warp=warp)
    return p


@prop("LanternPost")
def lantern_post():
    post = Part("Post")
    post.box((0, 0, 0.07), (0.40, 0.40, 0.14), STONE, chamfer=0.03)
    post.box((0, 0, 0.19), (0.27, 0.27, 0.10), STONE_L, chamfer=0.02)
    post.box((0, 0, 1.44), (0.13, 0.13, 2.40), WOOD, chamfer=0.022)
    post.box((0, 0, 2.66), (0.20, 0.20, 0.05), WOOD_D, chamfer=0.012)
    post.box((0, 0, 2.71), (0.11, 0.11, 0.06), WOOD_L, chamfer=0.02)
    post.box((-0.40, 0, 2.36), (0.95, 0.10, 0.10), WOOD, chamfer=0.018)
    post.box((-0.89, 0, 2.36), (0.05, 0.13, 0.13), WOOD_D, chamfer=0.01)
    with post.at(T(-0.27, 0, 2.10) @ Ry(-45)): post.box((0, 0, 0), (0.07, 0.07, 0.52), WOOD_D, chamfer=0.012)
    post.box((0, 0, 0.36), (0.17, 0.17, 0.06), IRON, chamfer=0.01)
    post.box((0, 0, 2.20), (0.165, 0.165, 0.05), IRON, chamfer=0.01)
    post.cyl((-0.68, 0, 2.31), (-0.68, 0, 2.20), 0.012, seg=5, color=IRON)
    lan = Part("Lantern", pivot=(-0.68, 0, 2.20), gradient=0.0)
    with lan.at(T(-0.68, 0, 0)):
        lan.chain((0, 0, 2.20), (0, 0, 2.07), link=0.07)
        lan.lathe([(0.0, 1.985), (0.235, 1.985, ROOF), (0.25, 2.0, ROOF_L), (0.07, 2.07, ROOF), (0.0, 2.085)], seg=4, phase=45, smooth=False, color=ROOF)
        lan.box((0, 0, 1.822), (0.225, 0.225, 0.31), GLOW, glow=True)
        for sx in (-1, 1):
            for sy in (-1, 1): lan.box((sx * 0.122, sy * 0.122, 1.822), (0.036, 0.036, 0.33), IRON_D)
        for z in (1.672, 1.972): lan.box((0, 0, z), (0.285, 0.285, 0.03), IRON_D, chamfer=0.006)
        for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            lan.box((dx * 0.116, dy * 0.116, 1.822), (0.014 if dx == 0 else 0.008, 0.008 if dx == 0 else 0.014, 0.30), IRON_D)
            lan.box((dx * 0.116, dy * 0.116, 1.84), (0.21 if dx == 0 else 0.008, 0.008 if dx == 0 else 0.21, 0.014), IRON_D)
        lan.box((0, 0, 1.645), (0.17, 0.17, 0.03), IRON)
        lan.cyl((0, 0, 1.63), (0, 0, 1.54), 0.022, 0.0, seg=5, color=RED)
        lan.glow((0, -0.13, 1.82), 1.0, GLOW)
    return [post, lan]


@prop("Banner")
def banner():
    pole = Part("Pole")
    pole.box((0, 0, 0.06), (0.42, 0.42, 0.12), STONE, chamfer=0.03)
    pole.box((0, 0, 0.17), (0.26, 0.26, 0.10), STONE_L, chamfer=0.02)
    pole.cyl((0, 0, 0.2), (0, 0, 3.02), 0.034, 0.028, seg=8, color=IRON)
    pole.lathe([(0.0, 3.0), (0.05, 3.02, GOLD_D), (0.06, 3.05, GOLD), (0.03, 3.09, GOLD), (0.07, 3.15, GOLD), (0.085, 3.21, GOLD_L),
                (0.05, 3.30, GOLD), (0.0, 3.44)], seg=8, color=GOLD)
    pole.cyl((-0.43, -0.03, 2.84), (0.43, -0.03, 2.84), 0.024, seg=6, color=IRON_L)
    for sx in (-1, 1): pole.sphere((sx * 0.45, -0.03, 2.84), 0.04, GOLD, seg=8, rings=5)
    cloth = Part("Cloth", pivot=(0, -0.03, 2.84), gradient=0.10, jitter=0.03)
    W, top, bot, cols, rows = 0.76, 2.83, 1.02, 8, 14
    pts = []
    for i in range(rows + 1):
        row = []
        for j in range(cols + 1):
            z = lerp(top, bot, i / rows)
            if i == rows: z -= 0.17 * (j % 2)                      # torn, pointed hem
            if i == rows - 1: z -= 0.05 * (j % 2)
            row.append(((j / cols - 0.5) * W, -0.045, z))
        pts.append(row)
    def col(i, j):
        c = RED_D if (j == 0 or j == cols - 1) else RED
        return darken(c, 0.30 * smooth01((i / rows - 0.72) * 4))
    cloth.grid(pts, colorfn=col, double=True, hint=(0, -1, 0))
    with cloth.at(T(0, -0.047, 2.16)): cloth.tomoe(0.25, RED, disc=BLACK)
    with cloth.at(T(0, -0.043, 2.16) @ Rz(180)): cloth.tomoe(0.25, RED, disc=BLACK)
    cloth.box((0, -0.03, 2.84), (W, 0.07, 0.07), RED_D)
    return [pole, cloth]


@prop("Lever")
def lever():
    base = Part("Base")
    base.box((0, 0, 0.09), (1.0, 0.56, 0.18), STONE, chamfer=0.035)
    base.box((0, 0, 0.25), (0.70, 0.44, 0.14), STONE_L, chamfer=0.03)
    base.box((0, 0, 0.345), (0.46, 0.30, 0.05), IRON, chamfer=0.012)
    for sy in (-1, 1): base.box((0, sy * 0.09, 0.46), (0.24, 0.036, 0.22), GOLD_D, chamfer=0.01, taper=(0.5, 1.0))
    base.cyl((0, -0.125, 0.47), (0, 0.125, 0.47), 0.04, seg=8, color=IRON_L)
    h = Part("Handle", pivot=(0, 0, 0.47), gradient=0.0)
    h.sphere((0, 0, 0.47), 0.062, IRON, seg=8, rings=5)
    h.cyl((0, 0, 0.47), (0, 0, 1.06), 0.03, 0.026, seg=7, color=IRON_L)
    h.cyl((0, 0, 1.00), (0, 0, 1.035), 0.056, seg=8, color=GOLD)
    h.cyl((0, 0, 1.03), (0, 0, 1.30), 0.046, 0.052, seg=8, color=RED)
    h.sphere((0, 0, 1.33), 0.064, RED_L, seg=8, rings=5)
    return [base, h]
