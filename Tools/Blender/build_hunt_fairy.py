"""
Elder Tree - the Fairy's hunt map, "Starlit Hollows": five cave regions joined by tunnels, at different heights, with
ledges, ramps, pillars, a stone bridge over a chasm and climbable vine faces (Blender 4.2+/5.x, headless or live).

    blender -b --factory-startup --python build_hunt_fairy.py -- <abs out_dir> [preview_prefix]

The layout (regions, tunnels, rocks, pools, the roof hole) is Tools/Blender/hunt_fairy_layout.json, in UNITY
coordinates; ElderTreeBuilder.HuntFairy reads the same file to dress the scene. Here it becomes a signed distance
field (air < 0): every region and tunnel is a lumpy air volume with a floor, all smooth-unioned; rocks (ledges, ramps,
pillars, the bridge) are carved back in. The field is meshed with surface nets (numpy), decimated to PSX density,
split per region (seams stay welded: the split happens after decimation) and exported as one FBX:

  Cave_R1..Cave_R5   the cave per region (floor / moss / mud / rock slots, triplanar UVs)
  CaveStars          a copy of the high ceiling faces for the star layer (M_CaveStars in Unity)

Blender <-> Unity: with the project's FBX settings Blender X is Unity -X and Blender +Y is Unity -Z, so a Unity point
(x, y, z) is built at Blender (-x, -z, y). Faces look into the air (the cave is seen from inside).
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
LAYOUT = os.path.join(HERE, "hunt_fairy_layout.json")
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


def ramp_y(X, Z, rk, low_y):
    """Height of a ramp's top at (X, Z): max.y at the high end down to low_y at the low end."""
    mn, mx = rk["min"], rk["max"]
    ax = 0 if rk["axis"] == "x" else 2
    P = X if ax == 0 else Z
    t = np.clip((P - mn[ax]) / (mx[ax] - mn[ax]), 0, 1)
    if rk["low"] == "+":
        t = 1 - t          # t = 1 at the high end
    return low_y + (mx[1] - low_y) * t, (mx[1] - low_y) / (mx[ax] - mn[ax])


def floor_height(X, Z, reg):
    """A region's floor: its level, a gentle swell, the pools' dips."""
    f = reg["floor"] + 0.2 * snoise(X, np.zeros_like(X) + reg["id"] * 7.0, Z, 0.16, 2, 31 + reg["id"])
    for p in L["pools"]:
        if p["region"] != reg["id"]:
            continue
        d = np.sqrt((X - p["center"][0]) ** 2 + (Z - p["center"][1]) ** 2)
        wob = 1.0 + 0.18 * snoise(X, np.zeros_like(X), Z, 0.4, 1, 77)
        k = np.clip(d / (p["r"] * wob), 0, 1.4)
        dip = np.clip((1.25 - k) / 0.6, 0, 1)
        dip = dip * dip * (3 - 2 * dip)
        f = f - p["depth"] * dip
    return f


def wall_noise(X, Y, Z, amp=1.0):
    return amp * (1.7 * snoise(X, Y, Z, 0.06, 3, 101) + 0.45 * snoise(X, Y, Z, 0.24, 2, 202))


def air_sdf(X, Y, Z):
    # the noises every shape shares, computed once per slab
    WN = wall_noise(X, Y, Z)
    RN = snoise(X, Y, Z, 0.11, 2, 707) * 1.3 + snoise(X, Y, Z, 0.35, 2, 505) * 0.9 + snoise(X, Y, Z, 1.1, 1, 606) * 0.3
    parts = []
    for reg in L["regions"]:
        if "capsule" in reg:
            a, b = reg["capsule"]
            e = sd_capsule(X, Y, Z, a, b, reg["radius"])
        else:
            e = sd_ellipsoid(X, Y, Z, reg["center"], reg["radii"])
        parts.append(np.maximum(e + WN, floor_height(X, Z, reg) - Y))
    for t in L["tunnels"]:
        a, b, h = t["a"], t["b"], t["h"]
        A = [a[0], a[1] + h, a[2]]
        B = [b[0], b[1] + h, b[2]]
        c = sd_capsule(X, Y, Z, A, B, t["r"]) + WN * 0.4
        tt, _ = seg_t(X, Y, Z, a, b)
        fy = a[1] + (b[1] - a[1]) * tt + 0.04 * RN
        parts.append(np.maximum(c, fy - Y))
    air = parts[0]
    for p in parts[1:]:
        air = smin(air, p, 2.6)
    for o in L["openings"]:
        cyl = sd_cyl(X, Y, Z, o["center"], o["r"], o["bottom"], 999.0) + 0.4 * WN
        air = smin(air, cyl, 1.5)
    # rocks carved back in
    for rk in L["rocks"]:
        reg = REG[rk["region"]]
        amp = rk.get("noise", 0.2) * 1.6
        if rk["type"] == "box":
            d = sd_box(X, Y, Z, rk["min"], rk["max"])
            top_y = rk["max"][1]
        elif rk["type"] == "cyl":
            d = sd_cyl(X, Y, Z, rk["center"], rk["r"], -50.0, rk["top"])
            top_y = rk["top"]
        else:   # ramp: the top follows the slope, so only the sides get noise
            top, slope = ramp_y(X, Z, rk, reg["floor"])
            d = np.maximum(sd_box2(X, Z, rk["min"], rk["max"]), (Y - top) / math.sqrt(1 + slope * slope))
            d = np.maximum(d, rk["min"][1] - Y)
            top_y = top
        n = amp * RN
        if "climb" in rk:
            # the vine face stays a flat plane (the climb is planar), the rest of the rock stays rough
            ax = 0 if rk["climb"][1] == "x" else 2
            face = rk["max"][ax] if rk["climb"][0] == "+" else rk["min"][ax]
            P = X if ax == 0 else Z
            n = n * np.clip((np.abs(P - face) - 0.4) / 1.6, 0, 1)
        # walkable tops stay level: the noise fades out toward the top surface
        n = n * np.clip((top_y - Y - 0.2) / 1.0, 0, 1)
        air = smax(air, -(d + n), 0.45)
    return air


# ================================================================== field
def build_field():
    vx = L["voxel"]
    mn, mx = np.array(L["bounds"]["min"], np.float32), np.array(L["bounds"]["max"], np.float32)
    nx, ny, nz = [int(math.ceil((mx[i] - mn[i]) / vx)) + 1 for i in range(3)]
    log(f"grid {nx}x{ny}x{nz} = {nx * ny * nz / 1e6:.1f}M voxels")
    F = np.empty((nx, ny, nz), np.float32)
    ys = mn[1] + np.arange(ny, dtype=np.float32) * vx
    zs = mn[2] + np.arange(nz, dtype=np.float32) * vx
    slab = 16
    for i0 in range(0, nx, slab):
        i1 = min(nx, i0 + slab)
        xs = mn[0] + np.arange(i0, i1, dtype=np.float32) * vx
        X, Y, Z = np.meshgrid(xs, ys, zs, indexing="ij")
        F[i0:i1] = air_sdf(X, Y, Z)
    # the grid's outer shell is rock (closes the mesh where air would touch the box), except the roof hole
    F[0, :, :] = F[-1, :, :] = np.maximum(F[0, :, :], 0.5)
    F[:, 0, :] = np.maximum(F[:, 0, :], 0.5)
    F[:, :, 0] = F[:, :, -1] = np.maximum(F[:, :, 0], 0.5)
    log("field done; air voxels", int((F < 0).sum()))
    return F, mn, vx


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


MAT_NAMES = ["M_CaveFloor", "M_CaveFloorMoss", "M_CaveMud", "M_CaveRock"]


def mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    return m


def region_of(pu):
    """Which region a (Unity) point belongs to: the nearest air volume, normalised by its size."""
    best, bd = 1, 1e9
    for reg in L["regions"]:
        if "capsule" in reg:
            a, b = np.array(reg["capsule"][0]), np.array(reg["capsule"][1])
            t = np.clip(np.dot(pu - a, b - a) / np.dot(b - a, b - a), 0, 1)
            d = np.linalg.norm(pu - (a + (b - a) * t)) / reg["radius"]
        else:
            d = np.linalg.norm((pu - np.array(reg["center"])) / np.array(reg["radii"]))
        if d < bd:
            bd, best = d, reg["id"]
    return best


def floor_level_near(pu):
    return REG[region_of(pu)]["floor"]


def dress(o):
    """Decimate, then sort faces into floor / moss / mud / rock and give them triplanar UVs."""
    activate(o)
    mod = o.modifiers.new("dec", 'DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.ratio = 0.3
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="dec")
    log("decimated:", len(o.data.polygons), "faces")
    me = o.data
    for n, c in zip(MAT_NAMES, [(0.3, 0.27, 0.36), (0.16, 0.32, 0.34), (0.18, 0.15, 0.2), (0.24, 0.21, 0.3)]):
        me.materials.append(mat(n, c))
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.new("UVMap")
    reg_layer = bm.faces.layers.int.new("region")
    pools = L["pools"]
    for f in bm.faces:
        n = f.normal
        c = f.calc_center_median()
        pu = np.array([-c.x, c.z, -c.y])          # Blender -> Unity
        reg = region_of(pu)
        f[reg_layer] = reg
        if n.z > 0.72:
            in_pool = any(math.hypot(pu[0] - p["center"][0], pu[2] - p["center"][1]) < p["r"] * 1.05 for p in pools)
            moss = (math.sin(pu[0] * 0.21 + math.cos(pu[2] * 0.17) * 2.0) + math.sin(pu[2] * 0.13 - pu[0] * 0.07) * 0.8)
            raised = pu[1] > REG[reg]["floor"] + 0.8
            f.material_index = 2 if in_pool else 1 if moss > (0.2 if raised else 0.75) else 0
        else:
            f.material_index = 3
        ax = abs(n.x), abs(n.y), abs(n.z)
        for lp in f.loops:
            p = lp.vert.co
            if ax[2] >= ax[0] and ax[2] >= ax[1]:
                lp[uv].uv = (p.x / 3.5, p.y / 3.5)
            elif ax[0] >= ax[1]:
                lp[uv].uv = (p.y / 6.0, p.z / 6.0)
            else:
                lp[uv].uv = (p.x / 6.0, p.z / 6.0)
    bm.to_mesh(me)
    bm.free()
    return o


def split_regions(o):
    """One object per region (frustum culling, colliders), plus the star layer from the high ceiling faces."""
    me = o.data
    attr = me.attributes["region"]
    regs = np.zeros(len(me.polygons), np.int32)
    attr.data.foreach_get("value", regs)
    out = []
    for reg in L["regions"]:
        rid = reg["id"]
        bm = bmesh.new()
        bm.from_mesh(me)
        rl = bm.faces.layers.int.get("region")
        kill = [f for f in bm.faces if f[rl] != rid]
        bmesh.ops.delete(bm, geom=kill, context='FACES')
        nm = bpy.data.meshes.new(f"Cave_R{rid}")
        bm.to_mesh(nm)
        bm.free()
        for m in me.materials:
            nm.materials.append(m)
        ob = bpy.data.objects.new(f"Cave_R{rid}", nm)
        bpy.context.scene.collection.objects.link(ob)
        out.append(ob)
        log(f"Cave_R{rid}: {len(nm.polygons)} faces")
    # stars: ceiling faces well above the floor of their region
    bm = bmesh.new()
    bm.from_mesh(me)
    rl = bm.faces.layers.int.get("region")
    kill = []
    for f in bm.faces:
        c = f.calc_center_median()
        if f.normal.z > -0.2 or c.z < REG[f[rl]]["floor"] + 6.0:
            kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    sm = bpy.data.meshes.new("CaveStars")
    bm.to_mesh(sm)
    bm.free()
    sm.materials.append(mat("M_CaveStars", (0.05, 0.05, 0.12)))
    for p in sm.polygons:
        p.material_index = 0
    st = bpy.data.objects.new("CaveStars", sm)
    bpy.context.scene.collection.objects.link(st)
    out.append(st)
    log("CaveStars:", len(sm.polygons), "faces")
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
    scn = bpy.data.scenes.get("HuntFairy") or bpy.data.scenes.new("HuntFairy")
    if bpy.context.window is not None:
        bpy.context.window.scene = scn
    for ob in list(scn.collection.objects):
        bpy.data.objects.remove(ob)
    F, mn, vx = build_field()
    verts, quads = surface_nets(F, mn, vx)
    o = make_mesh("HuntCave", verts, quads)
    dress(o)
    objs = split_regions(o)
    export(objs, "HuntCave.fbx")
    return objs


if __name__ == "__main__":
    if bpy.app.background:
        bpy.ops.wm.read_factory_settings(use_empty=True)
    objs = build()
    if PREVIEW:
        scn = bpy.context.scene
        scn.render.engine = 'BLENDER_WORKBENCH'
        scn.display.shading.color_type = 'MATERIAL'
        scn.display.shading.show_cavity = True
        scn.display.shading.light = 'STUDIO'
        scn.render.resolution_x, scn.render.resolution_y = 1600, 1200
        cam = bpy.data.objects.new("HuntCam", bpy.data.cameras.new("HuntCam"))
        scn.collection.objects.link(cam)
        scn.camera = cam
        from mathutils import Vector
        stars = [o for o in objs if o.name == "CaveStars"]
        for s in stars:
            s.hide_render = True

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

        for o in objs:
            o.data.materials and None
        shoot((-1, 150, 36), (-1, 0, 36.01), 50, PREVIEW + "_top.png", ortho=140, clip=150 - 13.5)
        for reg in L["regions"]:
            r = reg["rest"]
            for k, (dx, dz) in enumerate([(1, -1), (-1, 1)]):
                eye = (r[0] + dx * 9, reg["floor"] + 7, r[2] + dz * 9)
                shoot(eye, (r[0], reg["floor"] + 2, r[2]), 16, PREVIEW + f"_r{reg['id']}_{k}.png")
