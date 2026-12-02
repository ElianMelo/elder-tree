"""
Elder Tree - props and creatures for the Fairy's hunt map, "Starlit Hollows" (Blender 4.2+/5.x, headless).

    blender -b --factory-startup --python build_hunt_props.py -- <abs out_dir> [preview_prefix]

Reuses the Starlit Grotto kit's primitives and materials (build_cave.py runs up to its "build all" section).
Front = Blender -Y (Unity +Z), up = Z. Creatures are rigid-part rigs: each part is a child object whose origin is
its joint, so Unity animates them procedurally (Enemies/Creatures/*):

  Sporeling  (hostile, ~1.15 m) Body > Cap, ArmL, ArmR, LegL, LegR      a walking blue-violet mushroom with ember eyes
  Gloomwing  (hostile, 1.9 m span) Body > Head, WingFL, WingFR, WingHL, WingHR   a cave moth with eye-spotted wings
  Mossback   (friendly, ~1.7 m long) Body > Head, LegFL, LegFR, LegHL, LegHR, Tail   a mossy shelled grazer
  Glimmerhare (friendly, ~0.9 m to the ear tips) Body > Head (+ EarL, EarR), LegFL, LegFR, LegHL, LegHR, Tail
             a small dark cave hare with glowing ear tips and tail: it bolts when you come near

Props:
  VineWall_A / VineWall_B   2 m x 2 m tiles of climbing vines on a wall (wall = the XZ plane, vines toward -Y)
  Mush_Bounce               a springy violet cap you bounce off (child "Cap", origin at the cap's base)
  Mush_PlatStalk            1 m stalk scaled to height in Unity;  Mush_PlatCap_A / _B   flat caps to stand on
"""
import os
import sys
import math
import random
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
_src = open(os.path.join(HERE, "build_cave.py")).read()
_src = _src[:_src.index("# ------------------------------------------------------------------ build all")]
exec(compile(_src, os.path.join(HERE, "build_cave.py"), "exec"), globals())

for n, c in [("M_HuntVine", (0.12, 0.2, 0.16)), ("M_HuntLeaf", (0.14, 0.34, 0.3)), ("M_SporeEye", (1.0, 0.35, 0.2)),
             ("M_GloomEye", (0.8, 0.6, 1.0)), ("M_MothWing", (0.25, 0.2, 0.3)), ("M_MothBody", (0.18, 0.13, 0.16)),
             ("M_MossbackSkin", (0.32, 0.36, 0.42)), ("M_MossbackHorn", (0.75, 0.72, 0.62)),
             ("M_HareFur", (0.2, 0.18, 0.26)), ("M_HareGlow", (0.55, 0.9, 1.0))]:
    mat(n, c)


def part(name, pieces, joint, parent=None):
    """Join pieces into one part, origin at its joint, parented (keeping its place) under parent."""
    o = join(pieces, name) if len(pieces) > 1 else pieces[0]
    o.name = name
    set_origin(o, joint)
    shade(o, 40)
    if parent is not None:
        parent_to(o, parent)
    return o


def ball(name, r, loc, scale=(1, 1, 1), m="M_MushStalk", seg=8, rings=5, lumpy=0.0, seed=0):
    return sphere(name, r, loc, scale=scale, m=m, seg=seg, rings=rings, lumpy=lumpy, seed=seed)


# ================================================================== Sporeling
def build_sporeling():
    rnd = random.Random(501)
    body = [tube("torso", [(0, 0, 0.3), (0, 0.01, 0.42), (0, 0.0, 0.58), (0, -0.01, 0.74), (0, 0, 0.8)],
                 [0.15, 0.25, 0.27, 0.21, 0.16], 8, "M_MushStalk", seed=5, jag=0.14, uv_len=0.5)]
    # a ragged gill collar under the cap, and three young caps sprouting off the back
    body.append(lathe("collar", [(0.16, 0.78), (0.26, 0.74), (0.3, 0.7)], 8, "M_MushGillAlt", 0.3, 7, jag=0.2,
                      hint=lambda c: Vector((c.x, c.y, -0.5))))
    for k, (x, z, R) in enumerate([(-0.12, 0.6, 0.09), (0.1, 0.5, 0.07), (0.0, 0.42, 0.06)]):
        body += mushroom(f"sp{k}", (x, 0.2, z), 0.16, R, 0.02, 520 + k, "cone", bend=0.4, sides=6, alt=False, tilt=0.7)
    torso = part("Sporeling", body, (0, 0, 0))
    cap = cap_at("cap", (0, 0, 0.8), (0, 0.06, 1), 0.46, 0.17, "dome", 511, alt=True, sides=10)
    for s in (-1, 1):
        cap.append(ball("eye", 0.045, (0.1 * s, -0.24, 0.79), scale=(1, 0.6, 0.7), m="M_SporeEye", seg=6, rings=4))
    capo = part("Cap", cap, (0, 0, 0.8), torso)
    for s, nm in ((-1, "ArmL"), (1, "ArmR")):
        # Blender +X is Unity -X: "L" is the creature's left = Blender +X when it faces -Y
        x = -s * 0.24
        pts = [(x, 0, 0.66), (x * 1.2, -0.02, 0.55), (x * 1.3, -0.06, 0.44), (x * 1.32, -0.08, 0.36)]
        arm = [tube("arm", pts, [0.06, 0.055, 0.05, 0.05], 5, "M_MushStalk", seed=530 + s, jag=0.2, uv_len=0.3),
               ball("fist", 0.1, (x * 1.32, -0.09, 0.32), m="M_MushStalk", seg=6, rings=4, lumpy=0.03, seed=s)]
        part(nm, arm, (x, 0, 0.66), torso)
    for s, nm in ((-1, "LegL"), (1, "LegR")):
        x = -s * 0.11
        leg = [tube("leg", [(x, 0, 0.36), (x * 1.1, -0.01, 0.2), (x * 1.18, -0.02, 0.05)], [0.085, 0.075, 0.08], 5, "M_MushStalk", seed=540 + s, jag=0.15, uv_len=0.3),
               ball("foot", 0.1, (x * 1.18, -0.06, 0.04), scale=(1, 1.4, 0.55), m="M_MushStalk", seg=6, rings=4)]
        part(nm, leg, (x, 0, 0.36), torso)
    export([torso], "Sporeling.fbx")
    return [torso]


# ================================================================== Gloomwing
def wing_mesh(name, outline, uvbox, mirror):
    """A flat wing: a fan from the root (0,0) through the outline, in the XY plane; uvbox maps xy onto the atlas."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    x0, y0, x1, y1 = uvbox
    sx = -1 if mirror else 1
    root = bm.verts.new((0, 0, 0))
    vs = [bm.verts.new((sx * x, y, 0.02 * math.sin(i * 1.3))) for i, (x, y) in enumerate(outline)]
    xs = [p[0] for p in outline] + [0]
    ys = [p[1] for p in outline] + [0]
    mnx, mxx, mny, mxy = min(xs), max(xs), min(ys), max(ys)

    def uvat(v):
        u = (abs(v.co.x) - mnx) / (mxx - mnx)
        w = (v.co.y - mny) / (mxy - mny)
        return (x0 + (x1 - x0) * u, y0 + (y1 - y0) * w)

    for i in range(len(vs) - 1):
        f = bm.faces.new([root, vs[i], vs[i + 1]] if not mirror else [root, vs[i + 1], vs[i]])
        for lp in f.loops:
            lp[uv].uv = uvat(lp.vert)
    bm.to_mesh(me)
    bm.free()
    o = new_obj(name, me)
    o.data.materials.append(MATS["M_MothWing"])
    return o


def build_gloomwing():
    body = [ball("thorax", 0.15, (0, 0, 0), scale=(1, 1.1, 0.9), m="M_MothBody", seg=8, rings=5, lumpy=0.02, seed=3),
            tube("abdomen", [(0, 0.1, 0), (0, 0.3, -0.02), (0, 0.48, -0.05), (0, 0.62, -0.1)], [0.12, 0.13, 0.09, 0.03], 7,
                 "M_MothBody", seed=9, jag=0.1, uv_len=0.3),
            lathe("ruff", [(0.08, 0.05), (0.2, 0.0), (0.16, -0.06)], 9, "M_MothBody", 0.2, 11, jag=0.35,
                  hint=lambda c: Vector((c.x, c.y, 0.2)))]
    for k in range(3):
        for s in (-1, 1):
            y = -0.05 + k * 0.08
            body.append(rod("leg", (s * 0.08, y, -0.08), (s * 0.2, y - 0.04 + k * 0.03, -0.26), 0.012, "M_MothBody", 3))
    b = part("Gloomwing", body, (0, 0, 0))
    head = [ball("head", 0.09, (0, -0.17, 0.01), scale=(1, 0.9, 0.9), m="M_MothBody", seg=7, rings=5)]
    for s in (-1, 1):
        head.append(ball("eye", 0.065, (s * 0.07, -0.21, 0.03), m="M_GloomEye", seg=7, rings=5))
        a0 = Vector((s * 0.04, -0.23, 0.07))
        a1 = a0 + Vector((s * 0.12, -0.12, 0.18))
        a2 = a1 + Vector((s * 0.1, 0.02, 0.1))
        head.append(rod("ant", a0, a1, 0.01, "M_MothBody", 3))
        head.append(rod("ant2", a1, a2, 0.008, "M_MothBody", 3))
        for k in range(4):
            p = a0.lerp(a2, 0.3 + k * 0.17)
            head.append(card("feather", [p, p + Vector((s * 0.05, 0.03, -0.02)), p + Vector((s * 0.06, 0.05, 0.03)), p + Vector((0, 0.02, 0.04))],
                             Q_THREAD, "M_MothBody"))
    part("Head", head, (0, -0.12, 0.0), b)
    fore = [(0.12, -0.12), (0.45, -0.2), (0.78, -0.18), (0.95, -0.08), (0.92, 0.06), (0.7, 0.16), (0.42, 0.2), (0.15, 0.12)]
    hind = [(0.1, 0.02), (0.36, -0.02), (0.6, 0.06), (0.68, 0.24), (0.55, 0.42), (0.3, 0.46), (0.1, 0.3)]
    for s, nm in ((-1, "L"), (1, "R")):
        mirror = s < 0
        fw = wing_mesh("fw", fore, (0.0, 0.0, 0.5, 1.0), mirror)
        fw.location = (-s * 0.06 if False else 0, 0, 0)
        hw = wing_mesh("hw", hind, (0.5, 0.0, 1.0, 1.0), mirror)
        # the creature's left wing is Blender +X (it faces -Y): mirror=False draws toward +X
        fwo = part(f"WingF{'L' if not mirror else 'R'}", [fw], (0, 0, 0), b)
        fwo.location = Vector((0.06 if not mirror else -0.06, -0.04, 0.05))
        hwo = part(f"WingH{'L' if not mirror else 'R'}", [hw], (0, 0, 0), b)
        hwo.location = Vector((0.05 if not mirror else -0.05, 0.08, 0.02))
    export([b], "Gloomwing.fbx")
    return [b]


# ================================================================== Mossback
def build_mossback():
    shell = lathe("shell", [(0, 0.95), (0.35, 0.92), (0.6, 0.8), (0.78, 0.6), (0.86, 0.42), (0.84, 0.34)], 11, "M_CaveMoss", 0.9, 61, jag=0.1,
                  hint=lambda c: Vector((c.x, c.y, c.z - 0.2)))
    shell.scale = (0.85, 1.15, 1)
    activate(shell)
    bpy.ops.object.transform_apply(scale=True)
    belly = lathe("belly", [(0.84, 0.34), (0.7, 0.28), (0.4, 0.24), (0, 0.24)], 11, "M_MossbackSkin", 0.9, 62, jag=0.06,
                  hint=lambda c: Vector((0, 0, -1)))
    belly.scale = (0.85, 1.15, 1)
    activate(belly)
    bpy.ops.object.transform_apply(scale=True)
    parts = [shell, belly]
    rnd = random.Random(63)
    # a little grove growing on its back: glowing caps and a pair of tall ones
    for k in range(7):
        a = rnd.uniform(0, 2 * math.pi)
        r = rnd.uniform(0.1, 0.5)
        x, y = math.cos(a) * r * 0.85, math.sin(a) * r * 1.15
        z = 0.95 - (r / 0.86) ** 2 * 0.45
        h = rnd.uniform(0.12, 0.32) if k > 1 else rnd.uniform(0.38, 0.5)
        parts += mushroom(f"m{k}", (x, y, z - 0.03), h, h * rnd.uniform(0.4, 0.55), max(0.02, h * 0.08), 600 + k,
                          rnd.choice(("dome", "cone", "bell")), bend=0.3, sides=7, alt=(k % 2 == 0))
    for k in range(5):
        a = k / 5 * 2 * math.pi + 0.3
        parts.append(ball("knob", 0.07, (math.cos(a) * 0.62, math.sin(a) * 0.86, 0.62), m="M_CaveRock", seg=5, rings=3, lumpy=0.02, seed=k))
    b = part("Mossback", parts, (0, 0, 0))
    neck = (0, -0.8, 0.55)
    head = [tube("neck", [(0, -0.72, 0.56), (0, -0.88, 0.58), (0, -1.0, 0.54)], [0.17, 0.15, 0.14], 7, "M_MossbackSkin", seed=70, jag=0.08, uv_len=0.4),
            ball("skull", 0.19, (0, -1.06, 0.52), scale=(0.95, 1.2, 0.85), m="M_MossbackSkin", seg=8, rings=5, lumpy=0.02, seed=71),
            tube("snout", [(0, -1.18, 0.48), (0, -1.32, 0.4), (0, -1.4, 0.32)], [0.13, 0.11, 0.09], 6, "M_MossbackSkin", seed=72, jag=0.08, uv_len=0.3)]
    for s in (-1, 1):
        head.append(ball("eye", 0.03, (s * 0.12, -1.18, 0.57), m="M_GnomeNose", seg=5, rings=3))
        # little antler-like stems with tiny caps
        base = Vector((s * 0.1, -1.02, 0.66))
        tip = base + Vector((s * 0.1, 0.08, 0.2))
        head.append(rod("horn", base, tip, 0.025, "M_MossbackHorn", 4, r2=0.012))
        head += cap_at(f"hc{s}", tip, (s * 0.3, 0.1, 1), 0.07, 0.015, "cone", 80 + s, alt=True, sides=6)
    part("Head", head, neck, b)
    for nm, x, y in (("LegFL", 0.48, -0.45), ("LegFR", -0.48, -0.45), ("LegHL", 0.48, 0.5), ("LegHR", -0.48, 0.5)):
        leg = [tube("leg", [(x, y, 0.38), (x * 1.05, y, 0.2), (x * 1.08, y - 0.03, 0.06)], [0.13, 0.12, 0.12], 6, "M_MossbackSkin", seed=int(90 + x * 10 + y * 7), jag=0.1, uv_len=0.3),
               ball("foot", 0.13, (x * 1.08, y - 0.05, 0.05), scale=(1, 1.15, 0.5), m="M_MossbackSkin", seg=6, rings=4)]
        part(nm, leg, (x, y, 0.38), b)
    part("Tail", [tube("tail", [(0, 0.95, 0.4), (0, 1.12, 0.32), (0, 1.25, 0.2)], [0.1, 0.07, 0.03], 5, "M_MossbackSkin", seed=99, jag=0.1, uv_len=0.3)], (0, 0.95, 0.4), b)
    export([b], "Mossback.fbx")
    return [b]



# ================================================================== Glimmerhare
def build_glimmerhare():
    # a crouched body: haunches high at the back, chest low at the front (front = -Y)
    body = [ball("haunch", 0.2, (0, 0.08, 0.27), scale=(0.95, 1.15, 0.95), m="M_HareFur", seg=8, rings=6, lumpy=0.02, seed=31),
            ball("chest", 0.15, (0, -0.14, 0.27), scale=(0.9, 1.1, 1.0), m="M_HareFur", seg=8, rings=5, lumpy=0.02, seed=32)]
    b = part("Glimmerhare", body, (0, 0, 0))
    head = [ball("skull", 0.12, (0, -0.3, 0.44), scale=(0.9, 1.15, 0.9), m="M_HareFur", seg=8, rings=5, lumpy=0.015, seed=33),
            ball("muzzle", 0.07, (0, -0.41, 0.41), scale=(1.0, 1.0, 0.8), m="M_HareFur", seg=6, rings=4, seed=34)]
    for s in (-1, 1):
        head.append(ball("eye", 0.028, (s * 0.075, -0.38, 0.47), m="M_HareGlow", seg=5, rings=3))
    ho = part("Head", head, (0, -0.24, 0.38), b)
    for s, nm in ((1, "EarL"), (-1, "EarR")):
        # Blender +X is the creature's left (it faces -Y)
        base = Vector((s * 0.05, -0.27, 0.53))
        mid = base + Vector((s * 0.04, 0.06, 0.18))
        tip = mid + Vector((s * 0.03, 0.06, 0.16))
        ear = [tube("ear", [base, mid, tip], [0.04, 0.045, 0.02], 5, "M_HareFur", seed=40 + s, jag=0.05, uv_len=0.3),
               ball("glint", 0.035, tuple(tip), scale=(0.8, 0.8, 1.3), m="M_HareGlow", seg=5, rings=4)]
        part(nm, ear, tuple(base), ho)
    for nm, x, y, top, foot_y, r in (("LegFL", 0.07, -0.18, 0.2, -0.22, 0.04), ("LegFR", -0.07, -0.18, 0.2, -0.22, 0.04),
                                       ("LegHL", 0.13, 0.12, 0.24, -0.02, 0.07), ("LegHR", -0.13, 0.12, 0.24, -0.02, 0.07)):
        leg = [tube("leg", [(x, y, top), (x, (y + foot_y) * 0.5, top * 0.45), (x, foot_y, 0.03)], [r, r * 0.8, r * 0.7], 5, "M_HareFur",
                    seed=int(50 + x * 100 + y * 10), jag=0.06, uv_len=0.3),
               ball("paw", r * 1.1, (x, foot_y - 0.03, 0.03), scale=(1, 1.8 if y > 0 else 1.3, 0.55), m="M_HareFur", seg=5, rings=4)]
        part(nm, leg, (x, y, top), b)
    part("Tail", [ball("puff", 0.07, (0, 0.33, 0.3), m="M_HareGlow", seg=6, rings=4, lumpy=0.02, seed=61)], (0, 0.3, 0.3), b)
    export([b], "Glimmerhare.fbx")
    return [b]

# ================================================================== vines, bounce caps, platform caps
def build_vinewall(name, seed):
    """A 2 m x 2 m tile of vines climbing a wall (the wall is the XZ plane at y=0, the vines stand off toward -Y)."""
    rnd = random.Random(seed)
    parts = []
    for k in range(6):
        x = -0.85 + k * 0.34 + rnd.uniform(-0.08, 0.08)
        pts, radii = [], []
        for i in range(7):
            z = i / 6 * 2.0
            pts.append((x + 0.09 * math.sin(i * 1.7 + seed + k), -0.05 - 0.04 * abs(math.sin(i * 2.1 + k)), z))
            radii.append(rnd.uniform(0.025, 0.04))
        parts.append(tube(f"v{k}", pts, radii, 4, "M_HuntVine", seed=seed + k, jag=0.15, uv_len=0.6, cap=False))
        # leaves: small kite-shaped plates angled off the stem
        for i in range(9):
            t = rnd.uniform(0.02, 0.98)
            p = Vector(lerp_path(pts, t))
            s = rnd.choice((-1, 1))
            w, l = rnd.uniform(0.06, 0.1), rnd.uniform(0.12, 0.2)
            a = p + Vector((s * 0.02, -0.02, 0))
            tip = a + Vector((s * l, -0.05 - rnd.uniform(0, 0.05), -l * 0.3))
            mid = (a + tip) / 2
            side = Vector((0, 0, w)) + Vector((0, -0.02, 0))
            parts.append(card("lf", [a, mid - side * 0.5, tip, mid + side], Q_STAR, "M_HuntLeaf"))
    # horizontal runners tie the strands together (where hands and feet go)
    for i in range(4):
        z = 0.25 + i * 0.5 + rnd.uniform(-0.06, 0.06)
        pts = [(-1.0 + j * 0.4, -0.07 - 0.03 * math.sin(j + i), z + 0.06 * math.sin(j * 1.9 + i)) for j in range(6)]
        parts.append(tube(f"h{i}", pts, [0.022] * 6, 4, "M_HuntVine", seed=seed + 40 + i, jag=0.2, uv_len=0.6, cap=False))
    # a few glow blossoms
    for k in range(4):
        p = Vector((rnd.uniform(-0.8, 0.8), -0.1, rnd.uniform(0.2, 1.8)))
        parts.append(card("bl", [p + Vector((-0.07, 0, -0.07)), p + Vector((0.07, 0, -0.07)), p + Vector((0.07, -0.02, 0.07)), p + Vector((-0.07, -0.02, 0.07))], Q_STAR, FLOWERS))
    o = finish(join(parts, name), project_uv=False, smooth_angle=50)
    export([o], f"{name}.fbx")
    return [o]


def build_bounce():
    stalk = mushroom("st", (0, 0, 0), 0.95, 0.01, 0.32, 701, "flat", bend=0.06, sides=9, skirt=True)
    # (the tiny cap mushroom() put on top is dropped: the real cap is its own part)
    keep = [p for p in stalk if p.name.startswith(("st_s", "st_k"))]
    for p in stalk:
        if p not in keep:
            bpy.data.objects.remove(p)
    stalk = keep
    root = part("Mush_Bounce", stalk, (0, 0, 0))
    cap = cap_at("cap", (0, 0, 0.95), (0, 0, 1), 1.55, 0.32, "flat", 703, alt=True, sides=12)
    rnd = random.Random(704)
    for k in range(6):
        a = k / 6 * 2 * math.pi
        cap.append(ball("wart", 0.11, (math.cos(a) * 0.9, math.sin(a) * 0.9, 1.3), scale=(1, 1, 0.5), m="M_MushGillAlt", seg=6, rings=3))
    part("Cap", cap, (0, 0, 0.95), root)
    export([root], "Mush_Bounce.fbx")
    return [root]


def build_platforms():
    st = tube("PlatStalk", [(0, 0, -0.05), (0.02, 0, 0.25), (0.03, 0.01, 0.5), (0.02, 0.02, 0.75), (0, 0.02, 1.0)],
              [0.55, 0.42, 0.38, 0.36, 0.34], 9, "M_MushStalk", seed=711, jag=0.08, uv_len=0.6, cap=False)
    st = part("Mush_PlatStalk", [st], (0, 0, 0))
    export([st], "Mush_PlatStalk.fbx")
    a = part("Mush_PlatCap_A", cap_at("pa", (0, 0, 0), (0, 0, 1), 1.8, 0.36, "flat", 713, alt=False, sides=12), (0, 0, 0))
    export([a], "Mush_PlatCap_A.fbx")
    b = part("Mush_PlatCap_B", cap_at("pb", (0, 0, 0), (0, 0, 1), 2.4, 0.4, "flat", 717, alt=True, sides=12), (0, 0, 0))
    export([b], "Mush_PlatCap_B.fbx")
    return [st, a, b]


groups = []
groups.append(build_sporeling())
groups.append(build_gloomwing())
groups.append(build_mossback())
groups.append(build_glimmerhare())
groups.append(build_vinewall("VineWall_A", 801))
groups.append(build_vinewall("VineWall_B", 831))
groups.append(build_bounce())
groups.append(build_platforms())
print("HUNT PROPS DONE")

if PREVIEW:
    roots = [o for g in groups for o in g]
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.color_type = 'MATERIAL'
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.resolution_x, scene.render.resolution_y = 1800, 1000
    crit = [o for o in roots if o.name in ("Sporeling", "Gloomwing", "Mossback", "Glimmerhare")]
    props = [o for o in roots if o not in crit]

    def shoot(objs, spacing, cam_loc, target, lens, path):
        for o in roots:
            hide = o not in objs
            o.hide_render = hide
            for c in o.children_recursive:
                c.hide_render = hide
        for i, o in enumerate(objs):
            o.location = (i * spacing - (len(objs) - 1) * spacing / 2, 0, 0)
        cam.location = cam_loc
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam.data.lens = lens
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        print("PREVIEW", path)

    shoot(crit, 2.4, (1.6, -6.4, 2.2), (0, 0, 0.5), 30, PREVIEW + "_creatures.png")
    shoot([o for o in crit if o.name == "Glimmerhare"], 0, (1.1, -1.9, 0.9), (0, 0, 0.38), 35, PREVIEW + "_hare.png")
    shoot(props, 4.0, (0, -16, 5), (0, 0, 1.0), 30, PREVIEW + "_props.png")
