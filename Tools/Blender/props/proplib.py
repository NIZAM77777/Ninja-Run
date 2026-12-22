# proplib.py - a small modelling kit for the Little Ninja props.
# Units are metres. While modelling: X runs along the level, Z is up, and -Y faces the game camera (the front).
# Every face carries a painted colour (colour attribute "Col"); alpha 0 marks a face that glows in the game.
import bpy, bmesh, math, os, random, zlib
from mathutils import Vector, Matrix


# ------------------------------------------------------------------ small helpers
def T(x=0.0, y=0.0, z=0.0): return Matrix.Translation((x, y, z))
def Rx(d): return Matrix.Rotation(math.radians(d), 4, 'X')
def Ry(d): return Matrix.Rotation(math.radians(d), 4, 'Y')
def Rz(d): return Matrix.Rotation(math.radians(d), 4, 'Z')
def S(x, y=None, z=None):
    if y is None: y = z = x
    return Matrix.Diagonal((x, y, z, 1.0))

def mix(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
def lighten(c, t): return mix(c, (1.0, 1.0, 1.0), t)
def darken(c, t): return mix(c, (0.0, 0.0, 0.0), t)
def lerp(a, b, t): return a + (b - a) * t
def smooth01(t):
    t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)

# ------------------------------------------------------------------ palette (sRGB)
WOOD, WOOD_D, WOOD_L = (0.58, 0.34, 0.17), (0.36, 0.20, 0.11), (0.76, 0.50, 0.26)
PLANK, PLANK_D = (0.47, 0.27, 0.14), (0.30, 0.16, 0.09)
IRON, IRON_L, IRON_D = (0.21, 0.21, 0.26), (0.46, 0.47, 0.54), (0.11, 0.11, 0.14)
STEEL, STEEL_L = (0.62, 0.65, 0.72), (0.86, 0.89, 0.95)
STONE, STONE_D, STONE_L = (0.31, 0.31, 0.38), (0.17, 0.17, 0.22), (0.48, 0.48, 0.56)
ROCK, ROCK_D, ROCK_L = (0.36, 0.35, 0.41), (0.21, 0.20, 0.26), (0.55, 0.54, 0.60)
RED, RED_D, RED_L = (0.86, 0.10, 0.12), (0.52, 0.05, 0.08), (1.00, 0.33, 0.26)
BLACK, INK = (0.07, 0.07, 0.09), (0.11, 0.10, 0.15)
GOLD, GOLD_D, GOLD_L = (0.88, 0.64, 0.20), (0.60, 0.40, 0.10), (1.00, 0.84, 0.42)
GLOW, GLOW_HOT = (1.00, 0.74, 0.32), (1.00, 0.90, 0.60)
FIRE_Y, FIRE_O, FIRE_R = (1.00, 0.88, 0.36), (1.00, 0.52, 0.10), (0.94, 0.20, 0.06)
GREEN, GREEN_D, GREEN_L = (0.33, 0.63, 0.20), (0.16, 0.38, 0.13), (0.56, 0.80, 0.30)
MOSS = (0.44, 0.60, 0.22)
ICE, ICE_D, SNOW = (0.70, 0.88, 1.00), (0.42, 0.66, 0.90), (0.95, 0.97, 1.00)
ROPE, ROPE_D = (0.76, 0.60, 0.36), (0.52, 0.38, 0.20)
ROOF, ROOF_L = (0.10, 0.10, 0.14), (0.24, 0.24, 0.31)


class _At:
    def __init__(self, part, M): self.part, self.M = part, M
    def __enter__(self): self.old = self.part.M; self.part.M = self.old @ self.M
    def __exit__(self, *a): self.part.M = self.old


class Part:
    """One mesh object under construction."""

    def __init__(self, name, pivot=(0.0, 0.0, 0.0), gradient=0.20, jitter=0.05, seed=None):
        self.name, self.pivot = name, Vector(pivot)
        self.bm = bmesh.new()
        self.layer = self.bm.loops.layers.color.new("Col")
        self.gradient, self.jitter = gradient, jitter
        self.M = Matrix.Identity(4)
        self.rnd = random.Random(zlib.crc32((seed or name).encode()))
        self.glows = []          # (point, radius in metres, colour): soft light added in the game
        self.hang = False        # sprite parts: True = the picture is pinned at this part's pivot, not at its foot

    def at(self, M): return _At(self, M)
    def glow(self, point, radius, color=GLOW): self.glows.append((tuple(self.M @ Vector(point)), radius, color))
    def v(self, co): return self.bm.verts.new(self.M @ Vector(co))

    # ---- faces
    def _raw(self, vs, color, glow=False, smooth=False):
        try: f = self.bm.faces.new(vs)
        except ValueError: return None
        f.smooth = smooth
        a = 0.0 if glow else 1.0
        for l in f.loops: l[self.layer] = (color[0], color[1], color[2], a)
        return f

    def face(self, vs, color, glow=False, smooth=False, inside=None, hint=None):
        """inside: a point the face must look away from. hint: a direction it must look along. Neither: trust the winding."""
        f = self._raw(vs, color, glow, smooth)
        if f is None: return None
        if inside is not None or hint is not None:
            f.normal_update()
            if inside is not None: d = f.calc_center_median() - (self.M @ Vector(inside))
            else: d = self.M.to_3x3() @ Vector(hint)
            if f.normal.dot(d) < 0: f.normal_flip()
        elif self.M.determinant() < 0: f.normal_flip()
        return f

    # ---- box, with optional chamfered edges that take a lighter colour (painted edge highlights)
    def box(self, c, size, color, chamfer=0.0, hi=None, taper=(1.0, 1.0), glow=False, top=None, bottom=None, front=None, back=None, sides=None):
        cx, cy, cz = c; h = (size[0] / 2.0, size[1] / 2.0, size[2] / 2.0)
        ch = max(0.0, min(chamfer, h[0] * 0.49, h[1] * 0.49, h[2] * 0.49))
        hi = hi or lighten(color, 0.17)
        lo = darken(color, 0.14)
        def col(ax, s):
            if ax == 2: return (top if s > 0 else bottom) or color
            if ax == 1: return (front if s < 0 else back) or color
            return sides or color
        def P(s, ax):
            q = [s[i] * (h[i] if (ax == i or ch <= 0) else h[i] - ch) for i in range(3)]
            if s[2] > 0: q[0] *= taper[0]; q[1] *= taper[1]
            return (cx + q[0], cy + q[1], cz + q[2])
        inside = (cx, cy, cz)
        ring = ((-1, -1), (1, -1), (1, 1), (-1, 1))
        corners = [(sx, sy, sz) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
        if ch <= 0:
            V = {s: self.v(P(s, -1)) for s in corners}
            for ax in range(3):
                for s in (-1, 1):
                    vs = []
                    for a, b in ring:
                        k = [0, 0, 0]; k[ax] = s; k[(ax + 1) % 3] = a; k[(ax + 2) % 3] = b
                        vs.append(V[tuple(k)])
                    self.face(vs, col(ax, s), glow, inside=inside)
            return
        V = {(s, ax): self.v(P(s, ax)) for s in corners for ax in range(3)}
        for ax in range(3):
            for s in (-1, 1):
                vs = []
                for a, b in ring:
                    k = [0, 0, 0]; k[ax] = s; k[(ax + 1) % 3] = a; k[(ax + 2) % 3] = b
                    vs.append(V[(tuple(k), ax)])
                self.face(vs, col(ax, s), glow, inside=inside)
        for e in range(3):
            a, b = (e + 1) % 3, (e + 2) % 3
            for sa in (-1, 1):
                for sb in (-1, 1):
                    def K(se, ax):
                        k = [0, 0, 0]; k[e] = se; k[a] = sa; k[b] = sb
                        return V[(tuple(k), ax)]
                    zs = sa if a == 2 else sb if b == 2 else 0
                    ec = hi if zs > 0 else lo if zs < 0 else lighten(color, 0.07)
                    self.face([K(-1, a), K(1, a), K(1, b), K(-1, b)], ec, glow, inside=inside)
        for s in corners:
            self.face([V[(s, 0)], V[(s, 1)], V[(s, 2)]], hi if s[2] > 0 else lo, glow, inside=inside)

    # ---- frustum between two points
    def cyl(self, a, b, r0, r1=None, seg=10, color=(1, 1, 1), caps=(True, True), smooth=True, cap_color=None, glow=False, phase=0.0, colorfn=None):
        a, b = Vector(a), Vector(b); r1 = r0 if r1 is None else r1
        ax = b - a
        if ax.length < 1e-7: return
        ax.normalize()
        u = Vector((1, 0, 0)) if abs(ax.z) > 0.9 else Vector((0, 0, 1)).cross(ax).normalized()
        w = ax.cross(u)
        ph = math.radians(phase)
        def pts(p, r): return [p + (u * math.cos(ph + 2 * math.pi * j / seg) + w * math.sin(ph + 2 * math.pi * j / seg)) * r for j in range(seg)]
        A = [self.v(q) for q in pts(a, r0)] if r0 > 1e-6 else [self.v(a)]
        Bv = [self.v(q) for q in pts(b, r1)] if r1 > 1e-6 else [self.v(b)]
        mid = (a + b) / 2
        for j in range(seg):
            j2 = (j + 1) % seg
            c = colorfn(j) if colorfn else color
            if len(A) == 1 and len(Bv) == 1: break
            if len(A) == 1: vs = [A[0], Bv[j2], Bv[j]]
            elif len(Bv) == 1: vs = [A[j], A[j2], Bv[0]]
            else: vs = [A[j], A[j2], Bv[j2], Bv[j]]
            self.face(vs, c, glow, smooth, inside=mid)
        cc = cap_color or color
        if caps[0] and r0 > 1e-6: self.face([self.v(q) for q in pts(a, r0)], cc, glow, inside=mid)
        if caps[1] and r1 > 1e-6: self.face([self.v(q) for q in pts(b, r1)], cc, glow, inside=mid)

    # ---- surface of revolution around local Z. profile = (radius, z[, colour]) from bottom to top; the surface
    #      lies on the outer side of the profile as it is walked, so a step outwards at one height faces down.
    def lathe(self, profile, seg=12, color=(1, 1, 1), smooth=True, colorfn=None, phase=0.0, glow=False, sx=1.0, sy=1.0):
        ph = math.radians(phase); rings = []
        for pr in profile:
            r, z = pr[0], pr[1]
            if r <= 1e-6: rings.append([self.v((0, 0, z))])
            else: rings.append([self.v((r * sx * math.cos(ph + 2 * math.pi * j / seg), r * sy * math.sin(ph + 2 * math.pi * j / seg), z)) for j in range(seg)])
        for i in range(len(profile) - 1):
            A, Bv = rings[i], rings[i + 1]
            col = profile[i][2] if len(profile[i]) > 2 else color
            for j in range(seg):
                j2 = (j + 1) % seg
                c = colorfn(i, j) if colorfn else col
                if len(A) == 1 and len(Bv) == 1: break
                if len(A) == 1: vs = [A[0], Bv[j2], Bv[j]]
                elif len(Bv) == 1: vs = [A[j], A[j2], Bv[0]]
                else: vs = [A[j], A[j2], Bv[j2], Bv[j]]
                self.face(vs, c, glow, smooth)

    def sphere(self, c, r, color, seg=10, rings=6, scale=(1.0, 1.0, 1.0), smooth=True, glow=False):
        prof = [(r * math.sin(math.pi * i / rings), -r * math.cos(math.pi * i / rings)) for i in range(rings + 1)]
        prof[0] = (0.0, -r); prof[-1] = (0.0, r)
        with self.at(T(*c) @ S(*scale)): self.lathe(prof, seg, color, smooth, glow=glow)

    # ---- lumpy stone or foliage: an icosphere pushed about. color may be a function of the face normal.
    def blob(self, c, r, color, detail=2, noise=0.22, scale=(1.0, 1.0, 1.0), flat_bottom=None, smooth=False, glow=False):
        M = self.M @ T(*c) @ S(*scale)
        res = bmesh.ops.create_icosphere(self.bm, subdivisions=detail, radius=r, matrix=M)
        verts = res['verts']; centre = self.M @ Vector(c)
        for v in verts:
            d = v.co - centre
            v.co = centre + d * (1.0 + (self.rnd.random() * 2 - 1) * noise)
        if flat_bottom is not None:
            floor = (self.M @ Vector((c[0], c[1], flat_bottom))).z
            for v in verts:
                if v.co.z < floor: v.co.z = floor
        faces = set()
        for v in verts:
            for f in v.link_faces: faces.add(f)
        if M.determinant() < 0: bmesh.ops.reverse_faces(self.bm, faces=list(faces))
        for f in faces:
            f.smooth = smooth
            f.normal_update()
            col = color(f.normal) if callable(color) else color
            a = 0.0 if glow else 1.0
            for l in f.loops: l[self.layer] = (col[0], col[1], col[2], a)

    # ---- pipe along a path. radius may be a list (0 closes to a point). Rings turn counter-clockwise about the path.
    def tube(self, path, radius, seg=6, color=(1, 1, 1), smooth=True, closed=False, colorfn=None, glow=False, caps=True, up=(0, 0, 1), twist=0.0, phase=0.0):
        pts = [Vector(q) for q in path]; n = len(pts)
        rad = list(radius) if isinstance(radius, (list, tuple)) else [radius] * n
        tang = []
        for i in range(n):
            d = (pts[(i + 1) % n] - pts[(i - 1) % n]) if closed else (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)])
            tang.append(d.normalized())
        u = Vector(up).cross(tang[0])
        if u.length < 1e-4: u = Vector((1, 0, 0)).cross(tang[0])
        if u.length < 1e-4: u = Vector((0, 1, 0)).cross(tang[0])
        u.normalize(); rings = []; ph = math.radians(phase)
        for i in range(n):
            t = tang[i]
            u = u - t * u.dot(t)
            if u.length < 1e-6: u = t.orthogonal()
            u.normalize(); w = t.cross(u)
            if rad[i] <= 1e-6: rings.append([self.v(pts[i])])
            else: rings.append([self.v(pts[i] + (u * math.cos(ph + twist * i + 2 * math.pi * j / seg) + w * math.sin(ph + twist * i + 2 * math.pi * j / seg)) * rad[i]) for j in range(seg)])
        last = n if closed else n - 1
        for i in range(last):
            A, Bv = rings[i], rings[(i + 1) % n]
            for j in range(seg):
                j2 = (j + 1) % seg
                c = colorfn(i, j) if colorfn else color
                if len(A) == 1 and len(Bv) == 1: break
                if len(A) == 1: vs = [A[0], Bv[j2], Bv[j]]
                elif len(Bv) == 1: vs = [A[j], A[j2], Bv[0]]
                else: vs = [A[j], A[j2], Bv[j2], Bv[j]]
                self.face(vs, c, glow, smooth)
        if caps and not closed:
            if len(rings[0]) > 1: self.face(list(reversed(rings[0])), colorfn(0, 0) if colorfn else color, glow)
            if len(rings[-1]) > 1: self.face(list(rings[-1]), colorfn(n - 2, 0) if colorfn else color, glow)

    # ---- sheet through a grid of points (cloth, roofs, leaves)
    def grid(self, pts, color=(1, 1, 1), colorfn=None, double=False, back=None, smooth=False, hint=None, glow=False):
        rows, cols = len(pts), len(pts[0])
        flip = False
        if hint is not None:
            a, b, c = self.M @ Vector(pts[0][0]), self.M @ Vector(pts[1][0]), self.M @ Vector(pts[0][1])
            flip = (b - a).cross(c - a).dot(self.M.to_3x3() @ Vector(hint)) < 0
        elif self.M.determinant() < 0: flip = True
        for side in range(2 if double else 1):
            V = [[self.bm.verts.new(self.M @ Vector(q)) for q in row] for row in pts]
            for i in range(rows - 1):
                for j in range(cols - 1):
                    vs = [V[i][j], V[i + 1][j], V[i + 1][j + 1], V[i][j + 1]]
                    if flip != (side == 1): vs.reverse()
                    c = colorfn(i, j) if colorfn else color
                    if side == 1: c = back(i, j) if callable(back) else (back or darken(c, 0.22))
                    self._raw(vs, c, glow, smooth)

    # ---- flat outline (x, z) pushed through along Y; the front cap faces the camera
    def prism(self, outline, depth, color, side=None, y=0.0, glow=False, front=None, back=None, smooth_side=False):
        n = len(outline)
        area = sum(outline[i][0] * outline[(i + 1) % n][1] - outline[(i + 1) % n][0] * outline[i][1] for i in range(n))
        sgn = 1.0 if area > 0 else -1.0
        y0, y1 = y - depth / 2.0, y + depth / 2.0
        F = [self.v((q[0], y0, q[1])) for q in outline]; Bk = [self.v((q[0], y1, q[1])) for q in outline]
        self.face([self.v((q[0], y0, q[1])) for q in outline], front or color, glow, hint=(0, -1, 0))
        self.face([self.v((q[0], y1, q[1])) for q in outline], back or front or color, glow, hint=(0, 1, 0))
        for i in range(n):
            i2 = (i + 1) % n
            dx, dz = outline[i2][0] - outline[i][0], outline[i2][1] - outline[i][1]
            if abs(dx) + abs(dz) < 1e-9: continue
            self.face([F[i], F[i2], Bk[i2], Bk[i]], side or darken(color, 0.12), glow, smooth_side, hint=(dz * sgn, 0, -dx * sgn))

    # ---- decorations
    def tomoe(self, r, swirl, disc=None, ring=None, warp=None, seg=22, glow=False):
        """The three-comma crest, drawn in the XZ plane about the origin, facing the camera. warp(x, z, lift) bends it onto a surface."""
        W = warp or (lambda x, z, lift: (x, -lift, z))
        def poly(ps, col, lift): self.face([self.v(W(q[0], q[1], lift)) for q in ps], col, glow, hint=(0, -1, 0))
        ang = [2 * math.pi * i / seg for i in range(seg + 1)]
        if disc:
            for i in range(seg): poly([(0, 0), (r * math.cos(ang[i]), r * math.sin(ang[i])), (r * math.cos(ang[i + 1]), r * math.sin(ang[i + 1]))], disc, 0.002)
        if ring:
            ri = r * 0.84
            for i in range(seg):
                poly([(ri * math.cos(ang[i]), ri * math.sin(ang[i])), (r * math.cos(ang[i]), r * math.sin(ang[i])),
                      (r * math.cos(ang[i + 1]), r * math.sin(ang[i + 1])), (ri * math.cos(ang[i + 1]), ri * math.sin(ang[i + 1]))], ring, 0.004)
        k = 0.78 if ring else 0.96
        for c in range(3):
            th0 = 2 * math.pi * c / 3 + 0.55; n = 9; L = []; R = []
            for i in range(n + 1):
                t = i / n; a = th0 + t * 2.25
                rho = r * k * (0.40 + 0.31 * t); w = r * k * (0.27 * (1 - t) ** 0.75 + 0.012)
                L.append(((rho + w) * math.cos(a), (rho + w) * math.sin(a))); R.append(((rho - w) * math.cos(a), (rho - w) * math.sin(a)))
            for i in range(n): poly([L[i], L[i + 1], R[i + 1], R[i]], swirl, 0.006)
            rho0, w0 = r * k * 0.40, r * k * 0.282
            c0 = (rho0 * math.cos(th0), rho0 * math.sin(th0))
            for i in range(6):
                a0, a1 = th0 - math.pi * i / 6, th0 - math.pi * (i + 1) / 6
                poly([c0, (c0[0] + w0 * math.cos(a0), c0[1] + w0 * math.sin(a0)), (c0[0] + w0 * math.cos(a1), c0[1] + w0 * math.sin(a1))], swirl, 0.006)

    def chain(self, a, b, link=0.085, color=IRON, thick=0.011):
        a, b = Vector(a), Vector(b); d = b - a; L = d.length; d.normalize()
        n = max(2, int(round(L / (link * 0.72))))
        side = Vector((0, 1, 0)).cross(d)
        if side.length < 1e-4: side = Vector((1, 0, 0)).cross(d)
        side.normalize(); other = d.cross(side)
        for i in range(n):
            c = a + d * (L * (i + 0.5) / n); s = side if i % 2 == 0 else other
            hl, hw = link * 0.5, link * 0.26
            loop = [c + d * hl * 0.55 + s * hw, c + d * hl, c + d * hl * 0.55 - s * hw, c - d * hl * 0.55 - s * hw, c - d * hl, c - d * hl * 0.55 + s * hw]
            self.tube(loop, thick, 4, color if i % 2 == 0 else lighten(color, 0.12), smooth=False, closed=True, up=d.cross(s))

    def blade(self, base, tip, width, color, tip_color=None, bend=(0, 0, 0), segs=3, normal=(0, -1, 0), double=True):
        """A tapering leaf or grass blade from base to tip, curving by 'bend' at its middle."""
        base, tip, bend = Vector(base), Vector(tip), Vector(bend); nrm = Vector(normal)
        axis = (tip - base).normalized(); side = axis.cross(nrm)
        if side.length < 1e-5: side = Vector((1, 0, 0))
        side.normalize(); rows = []
        for i in range(segs + 1):
            t = i / segs
            c = base.lerp(tip, t) + bend * (4 * t * (1 - t))
            w = width * 0.5 * (1 - t) ** 0.8 if i < segs else 0.0
            rows.append([c - side * w, c + side * w] if i < segs else [c, c])
        tc = tip_color or lighten(color, 0.25)
        self.grid(rows, colorfn=lambda i, j: mix(color, tc, (i + 0.5) / segs), double=double, hint=tuple(nrm))

    def leaf(self, base, tip, width, color, tip_color=None, bend=(0, 0, 0), segs=3, normal=(0, -1, 0), thick=0.02, belly=0.0):
        """A solid blade (grass, bamboo leaf). It is closed, so it takes an ink outline when rendered as a picture. belly swells its middle."""
        base, tip, bend = Vector(base), Vector(tip), Vector(bend)
        axis = (tip - base).normalized(); side = axis.cross(Vector(normal))
        if side.length < 1e-5: side = Vector((1, 0, 0))
        side.normalize(); nn = side.cross(axis).normalized()
        tc = tip_color or lighten(color, 0.25)
        cs, rings = [], []
        for i in range(segs):
            t = i / segs
            c = base.lerp(tip, t) + bend * (4 * t * (1 - t))
            w = width * 0.5 * ((1 - t) ** 0.8 + belly * math.sin(math.pi * t)); th = thick * 0.5 * (1 - 0.6 * t)
            cs.append(c); rings.append([c - side * w, c - nn * th, c + side * w, c + nn * th])
        cs.append(tip)
        for i in range(segs):
            col = mix(color, tc, (i + 0.5) / segs); A = rings[i]; mid = tuple((cs[i] + cs[i + 1]) / 2)
            for j in range(4):
                j2 = (j + 1) % 4
                if i + 1 < segs: vs = [self.v(A[j]), self.v(A[j2]), self.v(rings[i + 1][j2]), self.v(rings[i + 1][j])]
                else: vs = [self.v(A[j]), self.v(A[j2]), self.v(tip)]
                self.face(vs, col, inside=mid)
        self.face([self.v(q) for q in rings[0]], color, hint=tuple(-axis))

    def flame(self, height, radius, color, lean=(0.0, 0.0), seg=7, rings=7, glow=True):
        """A teardrop of fire rising from the origin."""
        path, rad = [], []
        for i in range(rings + 1):
            t = i / rings
            path.append((lean[0] * math.sin(t * math.pi) * 0.6 + lean[0] * t * t, lean[1] * t * t, height * t))
            rad.append(radius * (math.sin(math.pi * min(1.0, t * 1.25 + 0.12)) ** 0.9) * (1 - t) ** 0.55 if 0 < i < rings else (radius * 0.45 if i == 0 else 0.0))
        self.tube(path, rad, seg, color, smooth=True, glow=glow)

    # ---- finish: paint in a little variation, cut many-sided faces into triangles, make the object
    def build(self):
        bm = self.bm
        if len(bm.verts) == 0: raise RuntimeError("empty part " + self.name)
        zs = [v.co.z for v in bm.verts]; z0 = min(zs); span = max(max(zs) - z0, 1e-6)
        for f in bm.faces:
            k = 1.0 + (self.rnd.random() * 2 - 1) * self.jitter
            for l in f.loops:
                c = l[self.layer]
                if c[3] < 0.5: continue
                g = 1.0 - self.gradient * (1.0 - (l.vert.co.z - z0) / span) ** 1.6
                l[self.layer] = (min(1.0, c[0] * k * g), min(1.0, c[1] * k * g), min(1.0, c[2] * k * g), 1.0)
        ngons = [f for f in bm.faces if len(f.verts) > 4]
        if ngons: bmesh.ops.triangulate(bm, faces=ngons, quad_method='BEAUTY', ngon_method='EAR_CLIP')
        bmesh.ops.translate(bm, verts=bm.verts, vec=-self.pivot)
        tris = sum(len(f.verts) - 2 for f in bm.faces)
        mesh = bpy.data.meshes.new(self.name)
        bm.to_mesh(mesh); bm.free()
        obj = bpy.data.objects.new(self.name, mesh)
        obj.location = self.pivot
        bpy.context.scene.collection.objects.link(obj)
        mesh.materials.append(painted_material())
        obj["tris"] = tris
        return obj


def painted_material():
    """Shows the painted colours in Blender and in the sprite renders; glowing faces (alpha 0) emit light."""
    m = bpy.data.materials.get("Painted")
    if m: return m
    m = bpy.data.materials.new("Painted")
    try:
        try: m.use_nodes = True
        except Exception: pass
        nt = m.node_tree; bsdf = nt.nodes.get("Principled BSDF")
        attr = nt.nodes.new("ShaderNodeVertexColor"); attr.layer_name = "Col"
        nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
        bsdf.inputs["Roughness"].default_value = 0.85
        for key, val in (("Specular IOR Level", 0.25), ("Specular", 0.25)):
            if key in bsdf.inputs: bsdf.inputs[key].default_value = val
        inv = nt.nodes.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
        nt.links.new(attr.outputs["Alpha"], inv.inputs[1])
        mul = nt.nodes.new("ShaderNodeMath"); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = 3.2
        nt.links.new(inv.outputs[0], mul.inputs[0])
        ecol = "Emission Color" if "Emission Color" in bsdf.inputs else "Emission"
        nt.links.new(attr.outputs["Color"], bsdf.inputs[ecol])
        if "Emission Strength" in bsdf.inputs: nt.links.new(mul.outputs[0], bsdf.inputs["Emission Strength"])
    except Exception as e:
        print("painted material:", e)
    return m


# ------------------------------------------------------------------ registry
PROPS = {}
def prop(name, kind="mesh", folder="Props", ppm=128, tilt=9.0):
    """kind 'mesh': exported as a 3D model. kind 'sprite': rendered here into a flat picture (ppm = pixels per metre)."""
    def deco(fn):
        PROPS[name] = dict(fn=fn, kind=kind, folder=folder, ppm=ppm, tilt=tilt); return fn
    return deco


def export_fbx(path, objs):
    for o in bpy.data.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=False, mesh_smooth_type='OFF',
                             colors_type='SRGB', use_mesh_modifiers=False, bake_anim=False)


# ------------------------------------------------------------------ sprite rendering
_cam = None
def setup_render():
    global _cam
    if _cam is not None: return
    scene = bpy.context.scene
    for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try:
            scene.render.engine = eng; break
        except Exception: pass
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.resolution_percentage = 100
    try:
        scene.view_settings.view_transform = 'Standard'; scene.view_settings.look = 'None'
    except Exception as e: print("view settings:", e)
    for key, val in (("use_shadows", True), ("taa_render_samples", 64), ("use_raytracing", True), ("ray_tracing_method", 'SCREEN'),
                     ("use_fast_gi", True), ("fast_gi_method", 'GLOBAL_ILLUMINATION'), ("fast_gi_distance", 1.2), ("shadow_ray_count", 2)):
        try: setattr(scene.eevee, key, val)
        except Exception as e: print("eevee", key, e)
    try: scene.eevee.ray_tracing_options.trace_max_roughness = 0.2
    except Exception as e: print("eevee trace", e)
    world = bpy.data.worlds.new("Studio"); scene.world = world
    try:
        try: world.use_nodes = True
        except Exception: pass
        bg = world.node_tree.nodes.get("Background")
        bg.inputs[0].default_value = (0.36, 0.38, 0.56, 1.0); bg.inputs[1].default_value = 0.75
    except Exception as e: print("world:", e)
    def sun(name, energy, color, rot, angle):
        d = bpy.data.lights.new(name, 'SUN'); d.energy = energy; d.color = color
        try: d.angle = math.radians(angle)
        except Exception: pass
        o = bpy.data.objects.new(name, d); scene.collection.objects.link(o)
        o.rotation_euler = tuple(math.radians(a) for a in rot)
    sun("Key", 3.8, (1.0, 0.94, 0.86), (50, 0, -40), 5)        # from the upper left, in front
    sun("Rim", 1.1, (0.65, 0.75, 1.0), (-55, 0, 140), 10)      # cool light from behind on the right
    cd = bpy.data.cameras.new("SpriteCam"); cd.type = 'ORTHO'; cd.clip_start = 0.1; cd.clip_end = 400
    _cam = bpy.data.objects.new("SpriteCam", cd); scene.collection.objects.link(_cam); scene.camera = _cam


def render_sprite(path, objs, ppm, tilt, pivot=None, margin=0.03):
    """Render objs from the front, looking down by 'tilt' degrees. Returns picture size and pivot in metres."""
    setup_render()
    scene = bpy.context.scene
    t = math.radians(tilt)
    r, u, f = Vector((1, 0, 0)), Vector((0, math.sin(t), math.cos(t))), Vector((0, math.cos(t), -math.sin(t)))
    xs, us, fs = [], [], []
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            xs.append(w.dot(r)); us.append(w.dot(u)); fs.append(w.dot(f))
    x0, x1, u0, u1 = min(xs) - margin, max(xs) + margin, min(us) - margin, max(us) + margin
    W, H = x1 - x0, u1 - u0
    rx, ry = max(8, int(round(W * ppm))), max(8, int(round(H * ppm)))
    W, H = rx / ppm, ry / ppm; x1, u1 = x0 + W, u0 + H
    scene.render.resolution_x, scene.render.resolution_y = rx, ry
    _cam.data.ortho_scale = max(W, H)
    centre = r * ((x0 + x1) / 2) + u * ((u0 + u1) / 2) + f * (min(fs) - 60.0)
    _cam.matrix_world = Matrix.Translation(centre) @ Matrix((r, u, -f)).transposed().to_4x4()
    keep = set(objs)
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o not in keep
    os.makedirs(os.path.dirname(path), exist_ok=True)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    if pivot is None: px, py = -x0, -u0                              # the prop's own origin: on the ground, on its centre line
    else: px, py = Vector(pivot).dot(r) - x0, Vector(pivot).dot(u) - u0
    def proj(pt): return (Vector(pt).dot(r) - x0 - px, Vector(pt).dot(u) - u0 - py)
    return W, H, px, py, proj, min((o.matrix_world @ v.co).z for o in objs for v in o.data.vertices)


def ink_outline(obj, thickness):
    """A dark shell just outside the model, seen only from its inside: it shows as an ink line round every shape."""
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bm.normal_update()
    for v in bm.verts:
        if v.normal.length > 0.3: v.co += v.normal * thickness
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(obj.name + "_ink"); bm.to_mesh(mesh); bm.free()
    m = bpy.data.materials.get("Ink")
    if m is None:
        m = bpy.data.materials.new("Ink")
        try:
            try: m.use_nodes = True
            except Exception: pass
            bsdf = m.node_tree.nodes.get("Principled BSDF")
            bsdf.inputs["Base Color"].default_value = (0.012, 0.012, 0.022, 1.0); bsdf.inputs["Roughness"].default_value = 1.0
            for key in ("Specular IOR Level", "Specular"):
                if key in bsdf.inputs: bsdf.inputs[key].default_value = 0.0
        except Exception as e: print("ink material:", e)
        m.use_backface_culling = True
    mesh.materials.append(m)
    ink = bpy.data.objects.new(obj.name + "_ink", mesh)
    ink.matrix_world = obj.matrix_world.copy()
    bpy.context.scene.collection.objects.link(ink)
    try: ink.visible_shadow = False
    except Exception: pass
    return ink


def _hex(c): return "#%02x%02x%02x" % tuple(int(max(0, min(1, k)) * 255 + 0.5) for k in c[:3])


def run(assets_dir, names=None, blend=None):
    """Build the named props (all when names is empty). Meshes go to Models/<folder>/*.fbx, sprites to Art/Sprites/*.png,
    and what Unity needs to know about them (sizes, pivots, glow points) to Art/Sprites/props.json."""
    import json
    todo = [n for n in PROPS if not names or n in names]
    missing = [n for n in (names or []) if n not in PROPS]
    if missing: raise RuntimeError("unknown props: " + ", ".join(missing))
    sprite_dir = os.path.join(assets_dir, "Art", "Sprites")
    meta_path = os.path.join(sprite_dir, "props.json")
    meta = {}
    if os.path.exists(meta_path):
        try: meta = {e["prop"]: e for e in json.load(open(meta_path))["props"]}
        except Exception as e: print("props.json unreadable, starting fresh:", e)
    slot = 0; total = 0
    for name in todo:
        info = PROPS[name]
        parts = info["fn"]()
        parts = list(parts) if isinstance(parts, (list, tuple)) else [parts]
        objs = [p.build() for p in parts]
        entry = dict(prop=name, kind=info["kind"], folder=info["folder"], sprites=[], glows=[])
        inks = []
        if info["kind"] == "mesh":
            export_fbx(os.path.join(assets_dir, "Models", info["folder"], name + ".fbx"), objs)
            for p in parts:
                for (pt, rad, col) in p.glows:
                    entry["glows"].append(dict(part=p.name, x=pt[0], y=pt[2], z=pt[1], r=rad, c=_hex(col)))
        else:
            for p, o in zip(parts, objs):
                fname = name + ("" if len(parts) == 1 else "_" + p.name) + ".png"
                tilt = 0.0 if p.hang else info["tilt"]
                ink = ink_outline(o, 2.6 / info["ppm"]); inks.append(ink)
                W, H, px, py, proj, zmin = render_sprite(os.path.join(sprite_dir, fname), [o, ink], info["ppm"], tilt, tuple(p.pivot) if p.hang else None)
                sp = dict(part=p.name, file=fname, w=W, h=H, px=px, py=py,
                          ox=(p.pivot.x if p.hang else 0.0), oy=(p.pivot.z if p.hang else 0.0), oz=(p.pivot.y if p.hang else 0.0), glows=[])
                for (pt, rad, col) in p.glows:
                    gx, gy = proj(pt)
                    sp["glows"].append(dict(part=p.name, x=gx, y=gy, z=0.0, r=rad, c=_hex(col)))
                entry["sprites"].append(sp)
        meta[name] = entry
        tris = sum(o["tris"] for o in objs); total += tris
        # parts of different props share short names (Base, Blade, Scabbard...). Blender keeps object names unique, so once
        # a prop is written its parts are renamed Prop.Part, leaving the short names free for the next prop's export.
        for p, o in zip(parts, objs):
            if len(parts) > 1 or p.name != name: o.name = name + "." + p.name; o.data.name = o.name
        print("PROP %-16s %-6s parts=%d tris=%d" % (name, info["kind"], len(objs), tris))
        root = bpy.data.objects.new(name, None)
        bpy.context.scene.collection.objects.link(root)
        root.empty_display_size = 0.2
        root.location = ((slot % 8) * 8.0, (slot // 8) * 10.0, 0.0)
        for o in objs + inks: o.parent = root
        slot += 1
    os.makedirs(sprite_dir, exist_ok=True)
    json.dump(dict(props=[meta[k] for k in sorted(meta)]), open(meta_path, "w"), indent=1)
    print("DONE %d props, %d triangles" % (len(todo), total))
    if blend:
        os.makedirs(os.path.dirname(blend), exist_ok=True)
        for o in bpy.data.objects:
            if o.type == 'MESH': o.hide_render = False
        bpy.ops.wm.save_as_mainfile(filepath=blend)
        print("saved", blend)
