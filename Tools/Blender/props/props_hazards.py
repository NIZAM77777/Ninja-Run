# Hazards. Spikes, arrow trap, falling rock and fire pit are 3D; the saw and the swinging blade only ever turn
# flat to the screen, so they are rendered into pictures.
import math
from proplib import *


@prop("Spikes")
def spikes():
    p = Part("Spikes", jitter=0.06, gradient=0.10)                 # origin: ground level, middle
    p.box((0, 0, 0.02), (2.0, 0.9, 0.16), IRON, chamfer=0.03, hi=IRON_L, top=IRON_D)
    for sx in (-1, 1):
        for sy in (-1, 1): p.cyl((sx * 0.9, sy * 0.36, 0.10), (sx * 0.9, sy * 0.36, 0.125), 0.035, seg=6, color=IRON_L, smooth=False)
    facets = (STEEL_L, STEEL, IRON_L, STEEL, STEEL_L, (0.95, 0.97, 1.0))
    blood = ((0.80, 0.14, 0.14), (0.62, 0.08, 0.10), (0.45, 0.06, 0.08), (0.62, 0.08, 0.10), (0.80, 0.14, 0.14), (0.95, 0.25, 0.22))
    def spike(x, y, h, r):
        p.cyl((x, y, 0.09), (x, y, 0.17), r * 1.3, r, seg=6, color=IRON_L, smooth=False, caps=(False, False))
        p.cyl((x, y, 0.17), (x, y, 0.17 + h * 0.70), r, r * 0.30, seg=6, smooth=False, colorfn=lambda j: facets[j % 6], caps=(False, False))
        p.cyl((x, y, 0.17 + h * 0.70), (x, y, 0.17 + h), r * 0.30, 0.0, seg=6, smooth=False, colorfn=lambda j: blood[j % 6], caps=(False, False))
    for i in range(6): spike(-0.8 + i * 0.32, -0.2, 0.60 + 0.07 * (i % 2), 0.115)
    for i in range(5): spike(-0.64 + i * 0.32, 0.2, 0.72, 0.115)
    return p


@prop("ArrowTrap")
def arrow_trap():
    p = Part("ArrowTrap", jitter=0.07, gradient=0.18)              # origin: ground; the arrows leave along +X
    p.box((0, 0, 0.06), (0.96, 0.96, 0.12), STONE_D, chamfer=0.03, hi=STONE)
    p.box((0, 0, 0.60), (0.80, 0.80, 0.98), STONE, chamfer=0.05, hi=STONE_L)
    p.box((0, 0, 1.15), (0.94, 0.94, 0.14), STONE_D, chamfer=0.03, hi=STONE, top=STONE)
    p.box((0, 0, 1.25), (0.5, 0.5, 0.08), STONE, chamfer=0.02, hi=STONE_L)
    p.box((0.405, 0, 0.66), (0.03, 0.50, 0.50), IRON, chamfer=0.012, hi=IRON_L)                       # the mouth plate
    p.cyl((0.41, 0, 0.66), (0.432, 0, 0.66), 0.19, seg=8, color=GOLD_D, cap_color=GOLD, smooth=False)
    p.cyl((0.41, 0, 0.66), (0.438, 0, 0.66), 0.13, seg=8, color=BLACK, smooth=False)
    for sx in (-1, 1):                                                                                 # a demon face looks at the camera
        with p.at(T(sx * 0.17, -0.405, 0.80) @ Ry(sx * 20)): p.box((0, 0, 0), (0.20, 0.02, 0.07), RED_L, glow=True)
        with p.at(T(sx * 0.17, -0.41, 0.875) @ Ry(sx * 20)): p.box((0, 0, 0), (0.26, 0.03, 0.05), STONE_D)
    p.box((0, -0.405, 0.47), (0.44, 0.02, 0.12), BLACK)
    for k in range(4):
        x = -0.15 + 0.10 * k
        p.cyl((x, -0.42, 0.535), (x, -0.42, 0.44), 0.036, 0.0, seg=4, color=STONE_L, smooth=False)
        p.cyl((x + 0.05, -0.42, 0.405), (x + 0.05, -0.42, 0.49), 0.03, 0.0, seg=4, color=STONE_L, smooth=False)
    p.box((0, -0.41, 0.66), (0.07, 0.03, 0.14), STONE_D, chamfer=0.01)
    p.glow((0, -0.45, 0.80), 0.45, RED_L)
    return p


@prop("Arrow")
def arrow():
    p = Part("Arrow", jitter=0.04, gradient=0.0)                   # flies along +X; origin at the middle of the shaft
    p.cyl((-0.42, 0, 0), (0.34, 0, 0), 0.016, seg=6, color=WOOD_L, smooth=False)
    p.cyl((0.29, 0, 0), (0.345, 0, 0), 0.025, seg=6, color=IRON, smooth=False)
    p.prism([(0.34, -0.055), (0.58, 0.0), (0.34, 0.055)], 0.022, STEEL_L, side=STEEL)
    for a in (90, 210, 330):
        with p.at(Rx(a)): p.prism([(-0.44, 0.014), (-0.41, 0.078), (-0.24, 0.078), (-0.17, 0.014)], 0.008, RED, side=RED_D)
    p.cyl((-0.45, 0, 0), (-0.42, 0, 0), 0.021, seg=6, color=RED_D, smooth=False)
    return p


@prop("FallingRock")
def falling_rock():
    p = Part("FallingRock", jitter=0.09, gradient=0.20)            # origin at its centre
    tone = lambda n: mix(ROCK_D, ROCK_L, max(0.0, min(1.0, n.z * 0.6 + 0.45)))
    p.blob((0, 0, 0), 0.58, tone, detail=2, noise=0.20, scale=(1.1, 0.95, 0.92))
    p.blob((0.40, -0.18, 0.22), 0.27, tone, detail=1, noise=0.25)
    p.blob((-0.38, -0.16, -0.20), 0.30, tone, detail=1, noise=0.25)
    p.blob((-0.1, 0.2, 0.42), 0.24, tone, detail=1, noise=0.25)
    return p


@prop("FirePit")
def fire_pit():
    base = Part("Base", jitter=0.08, gradient=0.15)                # origin: ground level, middle
    tone = lambda n: mix(STONE_D, STONE_L, max(0.0, min(1.0, n.z * 0.6 + 0.4)))
    with base.at(S(1, 0.72, 1)): base.cyl((0, 0, 0.0), (0, 0, 0.07), 0.62, seg=12, color=(0.10, 0.08, 0.09), smooth=False)
    for i in range(10):
        a = 2 * math.pi * i / 10
        base.blob((0.66 * math.cos(a), 0.48 * math.sin(a), 0.11), 0.19 + 0.03 * (i % 3), tone, detail=1, noise=0.18, scale=(1.1, 1.0, 0.85), flat_bottom=0.0)
    for (a, b) in (((-0.44, -0.10, 0.11), (0.42, 0.12, 0.24)), ((0.40, -0.16, 0.11), (-0.36, 0.14, 0.27)), ((-0.05, -0.34, 0.10), (0.06, 0.30, 0.30))):
        base.cyl(a, b, 0.075, 0.07, seg=7, color=(0.20, 0.12, 0.09), cap_color=WOOD_L, smooth=False)
    base.box((0, -0.02, 0.085), (0.62, 0.36, 0.05), FIRE_O, glow=True, taper=(0.7, 0.7))               # embers
    for (x, y) in ((-0.25, -0.2), (0.22, -0.24), (0.05, 0.16), (-0.3, 0.1)): base.box((x, y, 0.10), (0.09, 0.07, 0.05), FIRE_Y, glow=True)
    base.glow((0, -0.2, 0.55), 1.25, FIRE_O)
    fl = Part("Flame", pivot=(0, 0, 0.14), gradient=0.0, jitter=0.0)
    with fl.at(T(0, 0, 0.14)):                                     # nearer tongues are hotter, so from the front it reads red, orange, yellow
        fl.flame(1.10, 0.34, FIRE_R, lean=(0.06, 0))
        with fl.at(T(-0.27, 0.0, 0)): fl.flame(0.72, 0.21, FIRE_R, lean=(-0.12, 0))
        with fl.at(T(0.28, 0.0, 0)): fl.flame(0.64, 0.20, FIRE_R, lean=(0.12, 0))
        with fl.at(T(0.0, -0.20, 0)): fl.flame(0.80, 0.24, FIRE_O, lean=(0.03, 0))
        with fl.at(T(0.02, -0.38, 0)): fl.flame(0.48, 0.14, FIRE_Y, lean=(0.0, 0))
    return [base, fl]


@prop("SawTrap", kind="sprite", ppm=200)
def saw_trap():
    blade = Part("Blade", pivot=(0, 0, 0), jitter=0.03, gradient=0.0); blade.hang = True
    R, teeth = 0.62, 16
    outline = []
    for i in range(teeth):
        a0 = 2 * math.pi * i / teeth; a1 = a0 + 2 * math.pi / teeth * 0.62
        outline.append((R * math.cos(a0), R * math.sin(a0)))
        outline.append((R * 0.79 * math.cos(a1), R * 0.79 * math.sin(a1)))
    blade.prism(outline, 0.05, STEEL, side=IRON_L)
    with blade.at(Rx(90)):                                         # local +Z now looks at the camera
        blade.lathe([(R * 0.72, 0.027), (R * 0.30, 0.027)], seg=16, smooth=False, colorfn=lambda i, j: STEEL_L if j % 2 else lighten(STEEL, 0.08))
        blade.lathe([(R * 0.775, 0.026), (R * 0.72, 0.026)], seg=16, smooth=False, color=(0.78, 0.16, 0.14))
        blade.cyl((0, 0, -0.03), (0, 0, 0.045), R * 0.30, seg=10, color=IRON, cap_color=IRON_L, smooth=False)
        blade.cyl((0, 0, 0.04), (0, 0, 0.065), R * 0.11, seg=6, color=GOLD_D, cap_color=GOLD_L, smooth=False)
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2
            blade.cyl((R * 0.2 * math.cos(a), R * 0.2 * math.sin(a), 0.04), (R * 0.2 * math.cos(a), R * 0.2 * math.sin(a), 0.056), 0.022, seg=6, color=BLACK, smooth=False)
    rail = Part("Rail", jitter=0.05, gradient=0.10)
    rail.box((0, 0, 0.05), (3.3, 0.46, 0.10), IRON, chamfer=0.02, hi=IRON_L, top=IRON_L)
    rail.box((0, -0.03, 0.102), (3.0, 0.09, 0.012), BLACK)
    for sx in (-1, 1):
        rail.box((sx * 1.6, 0, 0.11), (0.16, 0.54, 0.22), IRON_D, chamfer=0.02, hi=IRON_L)
        rail.box((sx * 1.6, -0.275, 0.11), (0.10, 0.012, 0.10), GOLD)
    for k in range(7): rail.cyl((-1.35 + 0.45 * k, -0.17, 0.10), (-1.35 + 0.45 * k, -0.17, 0.118), 0.028, seg=6, color=IRON_D, smooth=False)
    return [blade, rail]


@prop("SwingBlade", kind="sprite", ppm=170)
def swing_blade():
    arm = Part("Arm", pivot=(0, 0, 0), jitter=0.04, gradient=0.0); arm.hang = True      # hangs from its origin
    arm.box((0, 0, -1.05), (0.085, 0.06, 2.1), IRON, chamfer=0.012, hi=IRON_L)
    for z in (-0.38, -0.92, -1.46): arm.box((0, 0, z), (0.135, 0.09, 0.07), IRON_L, chamfer=0.012)
    arm.cyl((0, 0.05, 0), (0, -0.05, 0), 0.12, seg=10, color=IRON_L, cap_color=IRON, smooth=False)
    C, Ro, n = (0.0, -1.52), 0.80, 16
    ang = [math.radians(200 + 140 * i / n) for i in range(n + 1)]
    outer = [(C[0] + Ro * math.cos(a), C[1] + Ro * math.sin(a)) for a in ang]
    (xL, zE), xR = outer[0], outer[-1][0]
    inner = [(lerp(xR, xL, i / n), zE - 0.27 * 4 * (i / n) * (1 - i / n)) for i in range(1, n)]
    arm.prism(outer + inner, 0.05, STEEL, side=IRON_L)
    lip = [math.radians(214 + 112 * i / n) for i in range(n + 1)]
    arm.prism([(C[0] + Ro * math.cos(a), C[1] + Ro * math.sin(a)) for a in lip] + [(C[0] + (Ro - 0.07) * math.cos(a), C[1] + (Ro - 0.07) * math.sin(a)) for a in reversed(lip)],
              0.058, (0.93, 0.96, 1.0), side=STEEL_L)
    arm.box((0, 0, -2.05), (0.26, 0.09, 0.22), IRON, chamfer=0.02, hi=IRON_L)
    arm.cyl((0, 0, -2.05), (0, -0.06, -2.05), 0.045, seg=6, color=GOLD_D, cap_color=GOLD_L, smooth=False)
    mount = Part("Mount", pivot=(0, 0, 0), jitter=0.04, gradient=0.0); mount.hang = True
    mount.box((0, 0.02, 0.24), (0.62, 0.34, 0.16), IRON, chamfer=0.025, hi=IRON_L)
    for sx in (-1, 1):
        mount.box((sx * 0.13, 0.02, 0.05), (0.07, 0.26, 0.30), IRON_D, chamfer=0.015, hi=IRON_L)
        mount.cyl((sx * 0.24, -0.16, 0.24), (sx * 0.24, -0.18, 0.24), 0.03, seg=6, color=GOLD, smooth=False)
    mount.cyl((-0.19, 0.02, 0), (0.19, 0.02, 0), 0.05, seg=8, color=GOLD_D, cap_color=GOLD, smooth=False)
    return [arm, mount]
