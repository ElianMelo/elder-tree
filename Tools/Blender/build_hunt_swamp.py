"""
Elder Tree - the Crocodile's hunt map, "The Drowned Marches": six areas of firm ground in a flooded cypress swamp
under the open night sky (Blender 4.2+/5.x, headless or live).

    blender -b --factory-startup --python build_hunt_swamp.py -- <abs out_dir> [preview_prefix]

The layout is Tools/Blender/hunt_swamp_layout.json, in UNITY coordinates; ElderTreeBuilder.HuntSwamp reads the same
file to dress the scene. A swamp is flat: the ground is a HEIGHTFIELD around one water table (y 0). The areas are low
islands just above the water; between them the backswamp drops to deep water. Height comes from swamp landforms:
levee ridges (the trails, the levee, the runway's fill, the old road, an earth ramp), mounds (a shell mound's knoll,
hammocks, tree islands, peat banks with one cut face), and pools dug below the water. Only the garrison's concrete
(rampart, bunker) is carved in as boxes. The field (air < 0 = Y above the ground) is meshed with surface nets (numpy),
decimated to PSX density, split per area after decimation (the seams stay welded), one FBX:

  Marsh_R1..Marsh_R6   the ground per area, backswamp included (mud / moss / silt / bank / concrete, triplanar UVs)
  Marsh_Edge           an invisible wall along the 'edge' depth contour (both windings): you can't wade the backswamp.
                       Boardwalk trails are kept out of it, so it runs along both sides of them like a rail.

Blender <-> Unity: with the project's FBX settings Blender X is Unity -X and Blender +Y is Unity -Z, so a Unity point
(x, y, z) is built at Blender (-x, -z, y). Faces look into the air.
"""
import bpy
import bmesh
import json
import math
import os
import sys
import time
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.getcwd()
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(argv[0]) if argv else globals().get("HUNT_OUT", os.path.join(HERE, "export"))
PREVIEW = argv[1] if len(argv) > 1 else globals().get("HUNT_PREVIEW")
LAYOUT = os.path.join(HERE, "hunt_swamp_layout.json")
os.makedirs(OUT, exist_ok=True)
L = json.load(open(LAYOUT))
T0 = time.time()


def log(*a):
    print(f"[hunt {time.time() - T0:5.1f}s]", *a, flush=True)


# ================================================================== noise (numpy value noise)
def _hash(ix, iy, iz, seed):
    h = (ix.astype(np.int64) * 73856093) ^ (iy.astype(np.int64) * 19349663) ^ (iz.astype(np.int64) * 83492791) ^ (seed * 2654435761)
    h = h & 0xFFFFFFFF
    h = ((h >> 16) ^ h) * 0x45d9f3b & 0xFFFFFFFF
    h = ((h >> 16) ^ h) * 0x45d9f3b & 0xFFFFFFFF
    h = (h >> 16) ^ h
    return (h & 0xFFFFFF).astype(np.float32) / float(0xFFFFFF)


def vnoise(x, y, z, seed=0):
    ix, iy, iz = np.floor(x), np.floor(y), np.floor(z)
    fx, fy, fz = x - ix, y - iy, z - iz
    fx, fy, fz = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy), fz * fz * (3 - 2 * fz)
    ix, iy, iz = ix.astype(np.int64), iy.astype(np.int64), iz.astype(np.int64)
    c = lambda a, b, d: _hash(ix + a, iy + b, iz + d, seed)
    x00 = c(0, 0, 0) + (c(1, 0, 0) - c(0, 0, 0)) * fx
    x10 = c(0, 1, 0) + (c(1, 1, 0) - c(0, 1, 0)) * fx
    x01 = c(0, 0, 1) + (c(1, 0, 1) - c(0, 0, 1)) * fx
    x11 = c(0, 1, 1) + (c(1, 1, 1) - c(0, 1, 1)) * fx
    y0 = x00 + (x10 - x00) * fy
    y1 = x01 + (x11 - x01) * fy
    return y0 + (y1 - y0) * fz


def fbm(x, y, z, freq, octaves, seed):
    s, a, tot = 0.0, 1.0, 0.0
    for o in range(octaves):
        s = s + a * vnoise(x * freq, y * freq, z * freq, seed + o * 17)
        tot += a
        a *= 0.5
        freq *= 2.03
    return s / tot


def snoise(x, y, z, freq, octaves, seed):
    """Signed fbm in about -1..1."""
    return (fbm(x, y, z, freq, octaves, seed) - 0.5) * 2.0


# ================================================================== sdf primitives (Unity coords, arrays)
def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0.0, 1.0)
    return b + (a - b) * h - k * h * (1.0 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def sd_ellipsoid(X, Y, Z, c, r):
    px, py, pz = (X - c[0]) / r[0], (Y - c[1]) / r[1], (Z - c[2]) / r[2]
    k0 = np.sqrt(px * px + py * py + pz * pz)
    qx, qy, qz = (X - c[0]) / (r[0] * r[0]), (Y - c[1]) / (r[1] * r[1]), (Z - c[2]) / (r[2] * r[2])
    k1 = np.sqrt(qx * qx + qy * qy + qz * qz)
    return k0 * (k0 - 1.0) / np.maximum(k1, 1e-6)


def seg_t(X, Y, Z, a, b):
    ba = np.array(b, np.float32) - np.array(a, np.float32)
    t = ((X - a[0]) * ba[0] + (Y - a[1]) * ba[1] + (Z - a[2]) * ba[2]) / float(ba.dot(ba))
    return np.clip(t, 0.0, 1.0), ba


def sd_capsule(X, Y, Z, a, b, r):
    t, ba = seg_t(X, Y, Z, a, b)
    dx, dy, dz = X - a[0] - ba[0] * t, Y - a[1] - ba[1] * t, Z - a[2] - ba[2] * t
    return np.sqrt(dx * dx + dy * dy + dz * dz) - r


def sd_box(X, Y, Z, mn, mx):
    c = [(mn[i] + mx[i]) * 0.5 for i in range(3)]
    h = [(mx[i] - mn[i]) * 0.5 for i in range(3)]
    qx, qy, qz = np.abs(X - c[0]) - h[0], np.abs(Y - c[1]) - h[1], np.abs(Z - c[2]) - h[2]
    out = np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2 + np.maximum(qz, 0) ** 2)
    return out + np.minimum(np.maximum(qx, np.maximum(qy, qz)), 0.0)


def sd_box2(X, Z, mn, mx):
    cx, cz = (mn[0] + mx[0]) * 0.5, (mn[2] + mx[2]) * 0.5
    hx, hz = (mx[0] - mn[0]) * 0.5, (mx[2] - mn[2]) * 0.5
    qx, qz = np.abs(X - cx) - hx, np.abs(Z - cz) - hz
    return np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qz, 0) ** 2) + np.minimum(np.maximum(qx, qz), 0.0)


def sd_cyl(X, Y, Z, c, r, bottom, top):
    d2 = np.sqrt((X - c[0]) ** 2 + (Z - c[2]) ** 2) - r
    dy = np.maximum(bottom - Y, Y - top)
    return np.sqrt(np.maximum(d2, 0) ** 2 + np.maximum(dy, 0) ** 2) + np.minimum(np.maximum(d2, dy), 0.0)


REG = {r["id"]: r for r in L["regions"]}
WATER = L.get("water", 0.0)
DEEP = L.get("deep", -2.4)
EDGE = L.get("edge", -0.7)


def sstep(t):
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def norm2(X, Z, reg):
    """0 at an area's heart, 1 at its shore (horizontal only)."""
    if "capsule" in reg:
        a, b = reg["capsule"]
        abx, abz = b[0] - a[0], b[2] - a[2]
        t = np.clip(((X - a[0]) * abx + (Z - a[2]) * abz) / (abx * abx + abz * abz), 0, 1)
        dx, dz = X - a[0] - abx * t, Z - a[2] - abz * t
        return np.sqrt(dx * dx + dz * dz) / reg["radius"]
    c, r = reg["center"], reg["radii"]
    return np.sqrt(((X - c[0]) / r[0]) ** 2 + ((Z - c[2]) / r[2]) ** 2)


def seg2(X, Z, a, b):
    """Horizontal distance to the segment a-b ([x, y, z] or [x, z]) and where along it (0..1)."""
    az, bz = a[-1], b[-1]
    abx, abz = b[0] - a[0], bz - az
    t = np.clip(((X - a[0]) * abx + (Z - az) * abz) / (abx * abx + abz * abz), 0, 1)
    dx, dz = X - a[0] - abx * t, Z - az - abz * t
    return np.sqrt(dx * dx + dz * dz), t


def ground_base(X, Z):
    """The backswamp bed, the areas' firm ground rising out of it with ragged shores, the pools dug in."""
    Y0 = np.zeros_like(X)
    H = DEEP + 0.35 * snoise(X, Y0, Z, 0.07, 2, 909) + 0.15 * snoise(X, Y0, Z, 0.3, 2, 919)
    for reg in L["regions"]:
        k0, k1 = reg.get("fall", [0.82, 1.2])
        n = norm2(X, Z, reg) + 0.05 * snoise(X, Y0 + reg["id"] * 5.0, Z, 0.12, 2, 41 + reg["id"])
        w = sstep((k1 - n) / (k1 - k0))
        f = reg["floor"] + 0.18 * snoise(X, Y0 + reg["id"] * 7.0, Z, 0.16, 2, 31 + reg["id"])
        H = np.maximum(H, DEEP + (f - DEEP) * w)
    for p in L["pools"]:
        d = np.sqrt((X - p["center"][0]) ** 2 + (Z - p["center"][1]) ** 2)
        wob = 1.0 + 0.18 * snoise(X, Y0, Z, 0.4, 1, 77)
        dip = sstep((1.25 - d / (p["r"] * wob)) / 0.6)
        H = np.where(H > p["bottom"], H - (H - p["bottom"]) * dip, H)
    return H


def ridge_h(X, Z, a, b, half, slope, seed=0):
    """A levee: a flat crest (its height running from a to b) with sloping flanks."""
    d, t = seg2(X, Z, a, b)
    crest = a[1] + (b[1] - a[1]) * t + 0.06 * snoise(X, np.zeros_like(X) + seed, Z, 0.3, 1, 330 + seed)
    return crest - np.maximum(d - half, 0.0) * slope


def mound_h(X, Z, m, seed=0):
    """A shell mound, hammock or tree island: a rounded top and sloping sides; 'steep' cuts one side into a peat bank."""
    Y0 = np.zeros_like(X)
    dx, dz = X - m["center"][0], Z - m["center"][1]
    d = np.sqrt(dx * dx + dz * dz)
    slope = np.full_like(X, m.get("slope", 0.45))
    st = m.get("steep")
    if st:
        sx, sz = st["dir"]
        sl = math.hypot(sx, sz)
        cosang = (dx * sx + dz * sz) / (sl * np.maximum(d, 1e-3))
        w = sstep((cosang - math.cos(math.radians(st["arc"] * 0.5))) / 0.2)
        slope = slope + (st["slope"] - slope) * w
    r = m["r"] * (1.0 + 0.1 * snoise(X, Y0 + seed, Z, 0.35, 1, 550 + seed))
    dome = 0.12 * np.clip(1.0 - d / max(m["r"], 0.1), 0, 1)
    return m["top"] - 0.12 + dome - np.maximum(d - r, 0.0) * slope + 0.05 * snoise(X, Y0, Z, 0.8, 1, 560 + seed)


def landforms():
    """Every raised shape as (name, fn(X, Z) -> height)."""
    out = []
    for k, t in enumerate(L["tunnels"]):
        if t.get("boardwalk"):
            continue
        out.append((f"trail{k}", lambda X, Z, t=t, k=k: ridge_h(X, Z, t["a"], t["b"], t["r"] * 0.75, 0.5, seed=k)))
    for k, rg in enumerate(L.get("ridges", [])):
        out.append((rg["name"], lambda X, Z, rg=rg, k=k: ridge_h(X, Z, rg["a"], rg["b"], rg["half"], rg["slope"], seed=10 + k)))
    for k, m in enumerate(L.get("mounds", [])):
        out.append((m["name"], lambda X, Z, m=m, k=k: mound_h(X, Z, m, seed=20 + k)))
    return out


def ground(X, Z):
    H = ground_base(X, Z)
    for _, fn in landforms():
        H = smax(H, fn(X, Z), 0.5)
    return H


def walkable(X, Z, H):
    """The height the edge wall reads: the ground, raised along the boardwalks (they cross the deep water)."""
    Hb = H.copy()
    for t in L["tunnels"]:
        if not t.get("boardwalk"):
            continue
        d, _ = seg2(X, Z, t["a"], t["b"])
        Hb = np.where(d < t["r"] + 0.2, np.maximum(Hb, WATER + 1.0), Hb)
    return Hb


def concrete_boxes():
    return [rk for rk in L.get("rocks", []) if rk["type"] == "box"]


# ================================================================== field
def build_field():
    vx = L["voxel"]
    mn, mx = np.array(L["bounds"]["min"], np.float32), np.array(L["bounds"]["max"], np.float32)
    nx, ny, nz = [int(math.ceil((mx[i] - mn[i]) / vx)) + 1 for i in range(3)]
    log(f"grid {nx}x{ny}x{nz} = {nx * ny * nz / 1e6:.1f}M voxels")
    xs = mn[0] + np.arange(nx, dtype=np.float32) * vx
    ys = mn[1] + np.arange(ny, dtype=np.float32) * vx
    zs = mn[2] + np.arange(nz, dtype=np.float32) * vx
    X2, Z2 = np.meshgrid(xs, zs, indexing="ij")
    H = ground(X2, Z2).astype(np.float32)
    log(f"heightfield {H.min():.2f}..{H.max():.2f}")
    # air above the ground (negative), then the garrison's concrete carved back in, crisp
    F = H[:, None, :] - ys[None, :, None]
    boxes = concrete_boxes()
    slab = 24
    for i0 in range(0, nx, slab):
        i1 = min(nx, i0 + slab)
        X, Y, Z = np.meshgrid(xs[i0:i1], ys, zs, indexing="ij")
        for rk in boxes:
            F[i0:i1] = smax(F[i0:i1], -sd_box(X, Y, Z, rk["min"], rk["max"]), 0.12)
    F[:, 0, :] = np.maximum(F[:, 0, :], 0.5)
    F[:, -1, :] = np.minimum(F[:, -1, :], -0.5)
    log("field done; air voxels", int((F < 0).sum()))
    return F, mn, vx, (X2, Z2, H)


def edge_wall(X2, Z2, H, stride=2, y0=-6.0, y1=40.0):
    """The backswamp's invisible edge: a vertical wall along the EDGE contour of the walkable height (2D surface nets
    on a coarser grid, each contour segment extruded from y0 to y1, both windings)."""
    Hb = walkable(X2, Z2, H)[::stride, ::stride]
    xs, zs = X2[::stride, 0], Z2[0, ::stride]
    v = Hb - EDGE
    nx, nz = v.shape
    c = [v[:-1, :-1], v[1:, :-1], v[:-1, 1:], v[1:, 1:]]          # (i,j) (i+1,j) (i,j+1) (i+1,j+1)
    pos = [c_ > 0 for c_ in c]
    anyp = pos[0] | pos[1] | pos[2] | pos[3]
    allp = pos[0] & pos[1] & pos[2] & pos[3]
    active = anyp & ~allp
    acc = np.zeros(active.shape + (2,), np.float64)
    cnt = np.zeros(active.shape, np.float64)
    for (ia, ib, pa, pb) in [(0, 1, (0, 0), (1, 0)), (2, 3, (0, 1), (1, 1)), (0, 2, (0, 0), (0, 1)), (1, 3, (1, 0), (1, 1))]:
        va, vb = c[ia], c[ib]
        m = (va > 0) != (vb > 0)
        t = np.where(m, va / np.where(m, va - vb, 1.0), 0.0)
        acc[..., 0] += np.where(m, pa[0] + (pb[0] - pa[0]) * t, 0.0)
        acc[..., 1] += np.where(m, pa[1] + (pb[1] - pa[1]) * t, 0.0)
        cnt += m
    idx = np.argwhere(active)
    vmap = -np.ones(active.shape, np.int64)
    vmap[active] = np.arange(len(idx))
    f = acc[active] / cnt[active][:, None]
    dx = float(xs[1] - xs[0])
    px = xs[0] + (idx[:, 0] + f[:, 0]) * dx
    pz = zs[0] + (idx[:, 1] + f[:, 1]) * dx
    segs = []
    # grid edges along x between (i,j) and (i+1,j): cells (i,j-1) and (i,j)
    s = (v[:-1, 1:-1] > 0) != (v[1:, 1:-1] > 0)
    e = np.argwhere(s)
    if len(e):
        segs.append(np.stack([vmap[e[:, 0], e[:, 1]], vmap[e[:, 0], e[:, 1] + 1]], 1))
    s = (v[1:-1, :-1] > 0) != (v[1:-1, 1:] > 0)
    e = np.argwhere(s)
    if len(e):
        segs.append(np.stack([vmap[e[:, 0], e[:, 1]], vmap[e[:, 0] + 1, e[:, 1]], ], 1))
    S = np.concatenate(segs)
    S = S[(S >= 0).all(1)]
    # Two parallel sheets per segment, 0.1 m either side of the contour, one per winding. Opposite windings on the
    # same four vertices are duplicate faces: mesh.validate() drops one, and the wall turned one-sided in places
    # (the player walked out through it west of the peat bank).
    A = np.stack([px[S[:, 0]], pz[S[:, 0]]], 1)
    B = np.stack([px[S[:, 1]], pz[S[:, 1]]], 1)
    d = B - A
    m = np.stack([-d[:, 1], d[:, 0]], 1) / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6) * 0.1
    verts, quads = [], []
    for side, flip in ((1.0, False), (-1.0, True)):
        a, b = A + m * side, B + m * side
        base = sum(len(v) for v in verts)
        k = len(S)
        verts.append(np.concatenate([
            np.stack([a[:, 0], np.full(k, y0), a[:, 1]], 1), np.stack([b[:, 0], np.full(k, y0), b[:, 1]], 1),
            np.stack([b[:, 0], np.full(k, y1), b[:, 1]], 1), np.stack([a[:, 0], np.full(k, y1), a[:, 1]], 1)]))
        r = np.arange(k)
        q = np.stack([r, r + k, r + 2 * k, r + 3 * k], 1) + base
        quads.append(q[:, ::-1] if flip else q)
    log("edge wall:", len(S), "segments")
    return np.concatenate(verts), np.concatenate(quads)


# ================================================================== surface nets
CORNERS = np.array([[0, 0, 0], [1, 0, 0], [0, 1, 0], [1, 1, 0], [0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1]])
EDGES = [(0, 1), (2, 3), (4, 5), (6, 7), (0, 2), (1, 3), (4, 6), (5, 7), (0, 4), (1, 5), (2, 6), (3, 7)]


def surface_nets(F, mn, vx):
    nx, ny, nz = F.shape
    C = [F[c[0]:nx - 1 + c[0], c[1]:ny - 1 + c[1], c[2]:nz - 1 + c[2]] for c in CORNERS]
    neg = [c < 0 for c in C]
    anyneg = np.zeros_like(neg[0]); allneg = np.ones_like(neg[0])
    for n in neg:
        anyneg |= n; allneg &= n
    active = anyneg & ~allneg
    idx = np.argwhere(active)
    log("active cells", len(idx))
    vmap = -np.ones(active.shape, np.int64)
    vmap[active] = np.arange(len(idx))
    acc = np.zeros((len(idx), 3), np.float64)
    cnt = np.zeros(len(idx), np.float64)
    vals = [c[active] for c in C]
    for (a, b) in EDGES:
        va, vb = vals[a], vals[b]
        m = (va < 0) != (vb < 0)
        t = np.where(m, va / np.where(m, va - vb, 1.0), 0.0)
        p = CORNERS[a][None, :] + (CORNERS[b] - CORNERS[a])[None, :] * t[:, None]
        acc[m] += p[m]
        cnt[m] += 1
    verts = (idx + acc / cnt[:, None]) * vx + mn[None, :]
    quads, want = [], []
    # x edges: between F[i,j,k] and F[i+1,j,k]; cells sharing it: (i, j-1..j, k-1..k)
    s0 = F[:-1, 1:-1, 1:-1] < 0; s1 = F[1:, 1:-1, 1:-1] < 0
    e = np.argwhere(s0 != s1)
    if len(e):
        i, j, k = e[:, 0], e[:, 1] + 1, e[:, 2] + 1
        q = np.stack([vmap[i, j - 1, k - 1], vmap[i, j, k - 1], vmap[i, j, k], vmap[i, j - 1, k]], 1)
        d = np.where(s0[e[:, 0], e[:, 1], e[:, 2]], -1.0, 1.0)   # air at i: the face looks toward -x
        quads.append(q); want.append(np.stack([d, 0 * d, 0 * d], 1))
    s0 = F[1:-1, :-1, 1:-1] < 0; s1 = F[1:-1, 1:, 1:-1] < 0
    e = np.argwhere(s0 != s1)
    if len(e):
        i, j, k = e[:, 0] + 1, e[:, 1], e[:, 2] + 1
        q = np.stack([vmap[i - 1, j, k - 1], vmap[i - 1, j, k], vmap[i, j, k], vmap[i, j, k - 1]], 1)
        d = np.where(s0[e[:, 0], e[:, 1], e[:, 2]], -1.0, 1.0)
        quads.append(q); want.append(np.stack([0 * d, d, 0 * d], 1))
    s0 = F[1:-1, 1:-1, :-1] < 0; s1 = F[1:-1, 1:-1, 1:] < 0
    e = np.argwhere(s0 != s1)
    if len(e):
        i, j, k = e[:, 0] + 1, e[:, 1] + 1, e[:, 2]
        q = np.stack([vmap[i - 1, j - 1, k], vmap[i, j - 1, k], vmap[i, j, k], vmap[i - 1, j, k]], 1)
        d = np.where(s0[e[:, 0], e[:, 1], e[:, 2]], -1.0, 1.0)
        quads.append(q); want.append(np.stack([0 * d, 0 * d, d], 1))
    Q = np.concatenate(quads); W = np.concatenate(want)
    ok = (Q >= 0).all(1)
    Q, W = Q[ok], W[ok]
    # orient: the quad's normal must agree with the air side
    p0, p1, p2, p3 = verts[Q[:, 0]], verts[Q[:, 1]], verts[Q[:, 2]], verts[Q[:, 3]]
    n = np.cross(p2 - p0, p3 - p1)
    flip = (n * W).sum(1) < 0
    Q[flip] = Q[flip][:, ::-1]
    log("surface nets:", len(verts), "verts,", len(Q), "quads")
    return verts, Q


# ================================================================== blender mesh
def to_blender(v):
    """Unity (x, y, z) -> Blender (-x, -z, y)."""
    return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1)


def make_mesh(name, verts_u, quads):
    vb = to_blender(verts_u)
    # the axis swap mirrors the mesh: turn the faces back so they still look into the air
    quads = quads[:, ::-1]
    me = bpy.data.meshes.new(name)
    me.vertices.add(len(vb))
    me.vertices.foreach_set("co", vb.astype(np.float32).ravel())
    me.loops.add(len(quads) * 4)
    me.loops.foreach_set("vertex_index", quads.astype(np.int32).ravel())
    me.polygons.add(len(quads))
    me.polygons.foreach_set("loop_start", (np.arange(len(quads)) * 4).astype(np.int32))
    me.update(calc_edges=True)
    me.validate()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


MAT_NAMES = ["M_MarshMud", "M_MarshMoss", "M_MarshSilt", "M_MarshBank", "M_Concrete"]


def mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    return m


def region_of(pu):
    """Which region a (Unity) point belongs to: the nearest column, normalised by its size."""
    best, bd = 1, 1e9
    for reg in L["regions"]:
        d = float(norm2(np.array([pu[0]]), np.array([pu[2]]), reg)[0])
        if d < bd:
            bd, best = d, reg["id"]
    return best


def dress(o):
    """Decimate, then sort faces into mud / moss / silt (under the water) / bank / concrete and give them triplanar UVs."""
    activate(o)
    mod = o.modifiers.new("dec", 'DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.ratio = 0.24
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="dec")
    log("decimated:", len(o.data.polygons), "faces")
    me = o.data
    for n, c in zip(MAT_NAMES, [(0.2, 0.17, 0.12), (0.18, 0.26, 0.14), (0.1, 0.11, 0.08), (0.24, 0.2, 0.15), (0.4, 0.4, 0.38)]):
        me.materials.append(mat(n, c))
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.new("UVMap")
    reg_layer = bm.faces.layers.int.new("region")
    boxes = concrete_boxes()
    for f in bm.faces:
        n = f.normal
        c = f.calc_center_median()
        pu = np.array([-c.x, c.z, -c.y])          # Blender -> Unity
        reg = region_of(pu)
        f[reg_layer] = reg
        in_box = any(all(rk["min"][i] - 0.35 < pu[i] < rk["max"][i] + 0.35 for i in range(3)) for rk in boxes)
        if in_box and pu[1] > REG[reg]["floor"] - 0.3:
            f.material_index = 4
        elif n.z > 0.72:
            moss = (math.sin(pu[0] * 0.19 + math.cos(pu[2] * 0.15) * 2.0) + math.sin(pu[2] * 0.11 - pu[0] * 0.07) * 0.8)
            raised = pu[1] > REG[reg]["floor"] + 0.6
            f.material_index = 2 if pu[1] < WATER - 0.12 else 1 if moss > (0.0 if raised else 0.55) else 0
        else:
            f.material_index = 3 if pu[1] > WATER - 0.4 else 2
        ax = abs(n.x), abs(n.y), abs(n.z)
        for lp in f.loops:
            p = lp.vert.co
            if ax[2] >= ax[0] and ax[2] >= ax[1]:
                lp[uv].uv = (p.x / 4.0, p.y / 4.0)
            elif ax[0] >= ax[1]:
                lp[uv].uv = (p.y / 5.0, p.z / 5.0)
            else:
                lp[uv].uv = (p.x / 5.0, p.z / 5.0)
    bm.to_mesh(me)
    bm.free()
    return o


def split_regions(o):
    """One object per area (frustum culling, colliders); the backswamp goes with the nearest area."""
    me = o.data
    out = []
    for reg in L["regions"]:
        rid = reg["id"]
        bm = bmesh.new()
        bm.from_mesh(me)
        rl = bm.faces.layers.int.get("region")
        kill = [f for f in bm.faces if f[rl] != rid]
        bmesh.ops.delete(bm, geom=kill, context='FACES')
        nm = bpy.data.meshes.new(f"Marsh_R{rid}")
        bm.to_mesh(nm)
        bm.free()
        for m in me.materials:
            nm.materials.append(m)
        ob = bpy.data.objects.new(f"Marsh_R{rid}", nm)
        bpy.context.scene.collection.objects.link(ob)
        out.append(ob)
        log(f"Marsh_R{rid}: {len(nm.polygons)} faces")
    bpy.data.objects.remove(o)
    return out


def export(objs, fname):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = os.path.join(OUT, fname)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             use_tspace=False, add_leaf_bones=False, bake_anim=False)
    log("EXPORTED", path, sum(len(ob.data.polygons) for ob in objs), "faces")


def build():
    scn = bpy.data.scenes.get("HuntSwamp") or bpy.data.scenes.new("HuntSwamp")
    if bpy.context.window is not None:
        bpy.context.window.scene = scn
    for ob in list(scn.collection.objects):
        bpy.data.objects.remove(ob)
    F, mn, vx, (X2, Z2, H) = build_field()
    verts, quads = surface_nets(F, mn, vx)
    o = make_mesh("HuntMarsh", verts, quads)
    dress(o)
    objs = split_regions(o)
    ev, eq = edge_wall(X2, Z2, H)
    objs.append(make_mesh("Marsh_Edge", ev, eq))
    export(objs, "HuntMarsh.fbx")
    return objs


if __name__ == "__main__":
    if bpy.app.background:
        bpy.ops.wm.read_factory_settings(use_empty=True)
    objs = build()
    if PREVIEW:
        for ob in objs:
            ob.hide_render = ob.name == "Marsh_Edge"
        scn = bpy.context.scene
        scn.render.engine = 'BLENDER_WORKBENCH'
        scn.display.shading.color_type = 'MATERIAL'
        scn.display.shading.show_cavity = True
        scn.display.shading.show_shadows = True
        scn.display.shading.light = 'STUDIO'
        scn.render.resolution_x, scn.render.resolution_y = 1600, 1200
        cam = bpy.data.objects.new("HuntCam", bpy.data.cameras.new("HuntCam"))
        scn.collection.objects.link(cam)
        scn.camera = cam
        from mathutils import Vector

        def shoot(loc_u, look_u, lens, path, ortho=0, clip=0.1):
            loc = Vector((-loc_u[0], -loc_u[2], loc_u[1]))
            tgt = Vector((-look_u[0], -look_u[2], look_u[1]))
            cam.location = loc
            cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()
            cam.data.type = 'ORTHO' if ortho else 'PERSP'
            cam.data.ortho_scale = ortho or 1
            cam.data.lens = lens
            cam.data.clip_start = clip
            cam.data.clip_end = 1000
            scn.render.filepath = path
            bpy.ops.render.render(write_still=True)
            log("PREVIEW", path)

        cx = (L["bounds"]["min"][0] + L["bounds"]["max"][0]) * 0.5
        cz = (L["bounds"]["min"][2] + L["bounds"]["max"][2]) * 0.5
        shoot((cx, 150, cz), (cx, 0, cz + 0.01), 50, PREVIEW + "_top.png", ortho=200, clip=1)
        shoot((cx + 10, 95, cz - 95), (cx, 0, cz + 5), 30, PREVIEW + "_oblique.png")
        for reg in L["regions"]:
            r = reg["rest"]
            for k, (dx, dz) in enumerate([(1, -1), (-1, 1)]):
                eye = (r[0] + dx * 12, reg["floor"] + 6, r[2] + dz * 12)
                shoot(eye, (r[0], reg["floor"] + 2, r[2]), 16, PREVIEW + f"_r{reg['id']}_{k}.png")
