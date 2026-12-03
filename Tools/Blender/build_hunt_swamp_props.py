"""
Elder Tree - props and creatures for the Crocodile's hunt map, "The Drowned Marches" (Blender 4.2+/5.x, headless).

    blender -b --factory-startup --python build_hunt_swamp_props.py -- <abs out_dir> [preview_prefix]

Reuses the Drowned Garrison kit's primitives and materials (build_swamp.py runs up to its "build all" section).
Front = Blender -Y (Unity +Z), up = Z, the creature's left = Blender +X. Creatures are rigid-part rigs: each part is a
child object whose origin is its joint, so Unity animates them procedurally (Enemies/Creatures/*):

  Mudskipper  (hostile, ~1.3 m long) Body > Head (> Jaw), FinL, FinR, Tail, Dorsal
              a bog-fish the size of a dog: crutches about on its fins, lunges to bite, sprays mud
  Bloodfly    (hostile, 1.7 m span) Body > Head, Abdomen, WingFL, WingFR, WingHL, WingHR
              a swamp dragonfly with a blood-red stare and a stabbing proboscis
  Stiltwader  (neutral, ~1.7 m tall) Body > Neck (> Head), WingL, WingR, LegL, LegR, Tail
              a grey heron that fishes the shallows and takes wing when you come close
  Reedhog     (neutral, ~1.2 m long) Body > Head (> EarL, EarR), LegFL, LegFR, LegHL, LegHR, Tail
              a bristled marsh boar that roots in the mud and bolts squealing

Props:
  RootWall_A / RootWall_B   2 m x 2 m tiles of roots and moss on a bank (wall = the XZ plane, roots toward -Y)
  Bogbloat                  a swollen gas bladder in a nest of roots you bounce off (child "Cap", origin at its base)
  StiltLegs                 four 1 m posts scaled to height in Unity;  StiltDeck_A / _B   plank decks to stand on
  RunwayMat                 a 4 m x 2 m slab of pierced-steel planking (one slab: PSX snap cracks separate plates)
  HangarRuin                a collapsed arched hangar: steel ribs, a few skin panels, a fallen rear
  PlaneWreck                an old crashed aeroplane: broken fuselage, a snapped wing, the tail, a bent prop
  RuinWall_A / RuinWall_B   broken concrete wall segments with rebar
  DeadTree_A / DeadTree_B   bare grey snags (heron perches);  HeronNest   a twig platform
  FuelDrums                 a cluster of olive fuel drums
  StranglerFig / Banyan_Small / Banyan_Great / BrokenCypress
                            giant trees you climb: trunk (collider), a root curtain down the front (the climbing face,
                            plane y = -F), a plank stand on top at P (child 'Deck'), the crown over it (child 'Crown');
                            the broken cypress has no stand or crown: you stand on its snapped top. P / F / W per tree
                            are mirrored in ElderTreeBuilder.HuntSwamp (ClimbTrees)
  Ladder / CargoNet         an iron ladder and a rope net for the garrison's concrete (5 m, scaled to the wall)
  BoardwalkSpan             a 4 m plank boardwalk span on posts with rope rails (child 'Rail')
"""
import os
import sys
import math
import random
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
_src = open(os.path.join(HERE, "build_swamp.py")).read()
_src = _src[:_src.index("# ------------------------------------------------------------------ build all")]
exec(compile(_src, os.path.join(HERE, "build_swamp.py"), "exec"), globals())

for n, c in [("M_SkipperSkin", (0.26, 0.24, 0.14)), ("M_SkipperFin", (0.32, 0.22, 0.14)), ("M_SkipperEye", (0.9, 0.85, 0.3)),
             ("M_FlyBody", (0.22, 0.08, 0.08)), ("M_FlyWing", (0.5, 0.45, 0.42)), ("M_FlyEye", (1.0, 0.15, 0.1)),
             ("M_HeronFeather", (0.42, 0.44, 0.46)), ("M_HeronBeak", (0.7, 0.62, 0.36)), ("M_HeronEye", (1.0, 0.8, 0.3)),
             ("M_HogHide", (0.2, 0.15, 0.11)), ("M_HogTusk", (0.82, 0.76, 0.62)), ("M_HogEye", (0.9, 0.45, 0.2)),
             ("M_BloatSkin", (0.5, 0.56, 0.3)), ("M_DeckPlanks", (0.36, 0.27, 0.18)), ("M_RunwayMat", (0.3, 0.32, 0.26)),
             ("M_SnagWood", (0.45, 0.43, 0.4))]:
    mat(n, c)


def shade(o, angle=40):
    activate(o)
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
    except Exception:
        bpy.ops.object.shade_flat()


def parent_to(o, parent):
    o.parent = parent
    o.matrix_parent_inverse = parent.matrix_world.inverted()


def part(name, pieces, joint, parent=None):
    """Join pieces into one part, origin at its joint, parented (keeping its place) under parent."""
    o = join(pieces, name) if len(pieces) > 1 else pieces[0]
    o.name = name
    set_origin(o, joint)
    shade(o, 40)
    if parent is not None:
        parent_to(o, parent)
    return o


def ball(name, r, loc, scale=(1, 1, 1), m="M_SkipperSkin", seg=8, rings=5, lumpy=0.0, seed=0):
    return sphere(name, r, loc, scale=scale, m=m, seg=seg, rings=rings, lumpy=lumpy, seed=seed)


def rod(name, a, b, r, m, sides=4, r2=None):
    a, b = Vector(a), Vector(b)
    return tube(name, [a, (a + b) / 2, b], [r, (r + (r2 if r2 else r)) / 2, r2 if r2 else r], sides, m, jag=0.05, uv_len=0.5)


def fan(name, root, tips, m, q=None):
    """A flat fin: a fan of triangles from root through tips (a list of points); UVs spread over 0..1."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    r = bm.verts.new(Vector(root))
    vs = [bm.verts.new(Vector(p)) for p in tips]
    for i in range(len(vs) - 1):
        f = bm.faces.new([r, vs[i], vs[i + 1]])
        for lp, (u, v) in zip(f.loops, [(0.5, 0.0), (i / (len(vs) - 1), 1.0), ((i + 1) / (len(vs) - 1), 1.0)]):
            lp[uv].uv = (u, v)
    bm.to_mesh(me)
    bm.free()
    o = new_obj(name, me)
    o.data.materials.append(MATS[m])
    return o


# ================================================================== Mudskipper
def build_mudskipper():
    body = [tube("trunk", [(0, -0.36, 0.26), (0, -0.16, 0.27), (0, 0.06, 0.25), (0, 0.28, 0.2), (0, 0.44, 0.15)],
                 [0.2, 0.22, 0.19, 0.14, 0.1], 8, "M_SkipperSkin", seed=11, jag=0.1, uv_len=0.5)]
    # a flat pale belly and warty spots along the flanks
    body.append(ball("belly", 0.21, (0, -0.06, 0.12), scale=(1.0, 1.9, 0.45), m="M_SkipperFin", seg=8, rings=4))
    rnd = random.Random(12)
    for k in range(10):
        y = rnd.uniform(-0.3, 0.35)
        s = rnd.choice((-1, 1))
        body.append(ball("wart", rnd.uniform(0.025, 0.045), (s * rnd.uniform(0.12, 0.17), y, 0.3 + rnd.uniform(-0.04, 0.06)), m="M_SkipperFin", seg=5, rings=3))
    b = part("Mudskipper", body, (0, 0, 0))
    # the head: blunt and wide, eyes bulging up on top like a frog's
    head = [ball("skull", 0.24, (0, -0.5, 0.28), scale=(1.15, 1.0, 0.85), m="M_SkipperSkin", seg=9, rings=6, lumpy=0.02, seed=13),
            ball("lip", 0.2, (0, -0.64, 0.22), scale=(1.25, 0.6, 0.45), m="M_SkipperFin", seg=8, rings=4)]
    for s in (-1, 1):
        head.append(ball("socket", 0.085, (s * 0.1, -0.52, 0.46), m="M_SkipperSkin", seg=7, rings=4))
        head.append(ball("eye", 0.065, (s * 0.1, -0.55, 0.5), m="M_SkipperEye", seg=7, rings=5))
    ho = part("Head", head, (0, -0.36, 0.28), b)
    jaw = [ball("jaw", 0.19, (0, -0.6, 0.13), scale=(1.2, 0.95, 0.35), m="M_SkipperFin", seg=8, rings=4)]
    for k in range(7):
        x = -0.15 + k * 0.05
        jaw.append(cyl("tooth", 0.014, 0.06, (x, -0.74 + abs(x) * 0.6, 0.2), m="M_HogTusk", verts=4, r2=0.0))
    part("Jaw", jaw, (0, -0.42, 0.18), ho)
    for s, nm in ((1, "FinL"), (-1, "FinR")):
        x = s * 0.17
        fin = [tube("arm", [(x, -0.26, 0.18), (x * 1.5, -0.32, 0.1), (x * 1.7, -0.36, 0.03)], [0.05, 0.045, 0.035], 5, "M_SkipperSkin", seed=20 + s, jag=0.1, uv_len=0.3),
               fan("web", (x * 1.6, -0.34, 0.04), [(x * 1.65 + s * 0.12, -0.24, 0.0), (x * 1.75 + s * 0.15, -0.36, 0.0), (x * 1.6 + s * 0.12, -0.48, 0.0)], "M_SkipperFin")]
        part(nm, fin, (x, -0.26, 0.18), b)
    tail = [tube("tail", [(0, 0.42, 0.16), (0, 0.62, 0.13), (0, 0.8, 0.1), (0, 0.92, 0.09)], [0.1, 0.07, 0.045, 0.02], 6, "M_SkipperSkin", seed=31, jag=0.1, uv_len=0.4),
            fan("tailfin", (0, 0.8, 0.1), [(0, 0.86, 0.3), (0, 1.02, 0.22), (0, 1.08, 0.08), (0, 1.02, -0.04), (0, 0.86, -0.02)], "M_SkipperFin")]
    part("Tail", tail, (0, 0.42, 0.16), b)
    dorsal = [fan("sail", (0, 0.1, 0.4), [(0, -0.24, 0.44), (0, -0.2, 0.66), (0, -0.04, 0.7), (0, 0.14, 0.62), (0, 0.3, 0.44)], "M_SkipperFin")]
    for k in range(5):
        y = -0.2 + k * 0.11
        dorsal.append(rod("spine", (0, y, 0.42), (0, y + 0.03, 0.66 - abs(k - 1.5) * 0.05), 0.012, "M_SkipperSkin", 3))
    part("Dorsal", dorsal, (0, 0.0, 0.42), b)
    export([b], "Mudskipper.fbx")
    return [b]


# ================================================================== Bloodfly
def wing_card(name, length, width, side, sweep):
    """A long narrow dragonfly wing in the XY plane, from the root out along side * X."""
    pts = []
    for i in range(9):
        t = i / 8
        x = side * length * t
        w = width * math.sin(math.pi * min(1.0, t * 1.05)) ** 0.6 + 0.02
        pts.append((x, -w * 0.45 + sweep * t, x * 0.0))
    for i in range(8, -1, -1):
        t = i / 8
        x = side * length * t
        w = width * math.sin(math.pi * min(1.0, t * 1.05)) ** 0.6 + 0.02
        pts.append((x, w * 0.55 + sweep * t, 0))
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    vs = [bm.verts.new(Vector(p)) for p in pts]
    n = 9
    for i in range(n - 1):
        a, bb = vs[i], vs[i + 1]
        c, d = vs[2 * n - 2 - i], vs[2 * n - 1 - i]
        f = bm.faces.new([a, bb, c, d] if side > 0 else [d, c, bb, a])
        for lp in f.loops:
            lp[uv].uv = (abs(lp.vert.co.x) / length, (lp.vert.co.y - sweep * abs(lp.vert.co.x) / length) / (width * 1.1) + 0.5)
    bm.to_mesh(me)
    bm.free()
    o = new_obj(name, me)
    o.data.materials.append(MATS["M_FlyWing"])
    return o


def build_bloodfly():
    body = [ball("thorax", 0.13, (0, 0, 0), scale=(0.9, 1.25, 0.95), m="M_FlyBody", seg=8, rings=5, lumpy=0.02, seed=41)]
    for k in range(3):
        for s in (-1, 1):
            y = -0.06 + k * 0.07
            a = Vector((s * 0.07, y, -0.08))
            m = a + Vector((s * 0.12, -0.04 + k * 0.03, -0.1))
            body.append(rod("leg", a, m, 0.012, "M_FlyBody", 3))
            body.append(rod("shin", m, m + Vector((s * 0.03, -0.02, -0.14)), 0.009, "M_FlyBody", 3))
    b = part("Bloodfly", body, (0, 0, 0))
    head = [ball("head", 0.08, (0, -0.17, 0.02), scale=(1.1, 0.9, 0.9), m="M_FlyBody", seg=7, rings=5)]
    for s in (-1, 1):
        head.append(ball("eye", 0.072, (s * 0.075, -0.19, 0.05), scale=(0.9, 1, 1.05), m="M_FlyEye", seg=8, rings=5))
    head.append(rod("proboscis", (0, -0.25, -0.01), (0, -0.52, -0.08), 0.014, "M_FlyBody", 4, r2=0.004))
    part("Head", head, (0, -0.12, 0.01), b)
    abd = [tube("abdomen", [(0, 0.1, 0.0), (0, 0.3, -0.01), (0, 0.5, -0.02), (0, 0.7, -0.03), (0, 0.86, -0.02)],
                [0.07, 0.06, 0.05, 0.04, 0.025], 6, "M_FlyBody", seed=43, jag=0.08, uv_len=0.25)]
    for k in range(5):
        abd.append(ball("ring", 0.06 - k * 0.007, (0, 0.18 + k * 0.15, -0.005 - k * 0.004), scale=(1.05, 0.5, 1.05), m="M_FlyEye", seg=6, rings=3))
    part("Abdomen", abd, (0, 0.1, 0.0), b)
    for s, nm in ((1, "L"), (-1, "R")):
        wf = wing_card("wf", 0.78, 0.13, s, -0.05)
        wf.location = (s * 0.05, -0.05, 0.08)
        part(f"WingF{nm}", [wf], (s * 0.05, -0.05, 0.08), b)
        wh = wing_card("wh", 0.7, 0.15, s, 0.04)
        wh.location = (s * 0.05, 0.06, 0.07)
        part(f"WingH{nm}", [wh], (s * 0.05, 0.06, 0.07), b)
    export([b], "Bloodfly.fbx")
    return [b]


# ================================================================== Stiltwader
def build_stiltwader():
    body = [ball("torso", 0.22, (0, 0.02, 1.02), scale=(0.75, 1.35, 0.8), m="M_HeronFeather", seg=9, rings=6, lumpy=0.015, seed=51)]
    # a ragged plume falling off the breast, and the folded tail
    for k in range(4):
        body.append(card("plume", [(-0.06 + k * 0.04, -0.2, 1.0), (-0.02 + k * 0.04, -0.2, 1.0), (-0.0 + k * 0.04, -0.24, 0.72), (-0.08 + k * 0.04, -0.24, 0.72)], Q_MOSS))
    b = part("Stiltwader", body, (0, 0, 0))
    neck = [tube("neck", [(0, -0.2, 1.12), (0, -0.26, 1.3), (0, -0.2, 1.46), (0, -0.26, 1.6)], [0.06, 0.05, 0.045, 0.045], 6, "M_HeronFeather", seed=52, jag=0.05, uv_len=0.3)]
    no = part("Neck", neck, (0, -0.2, 1.12), b)
    head = [ball("skull", 0.07, (0, -0.3, 1.64), scale=(0.85, 1.25, 0.85), m="M_HeronFeather", seg=7, rings=5),
            cyl("beak", 0.03, 0.32, (0, -0.5, 1.62), rot=(math.radians(90), 0, 0), m="M_HeronBeak", verts=5, r2=0.003)]
    for s in (-1, 1):
        head.append(ball("eye", 0.016, (s * 0.045, -0.36, 1.67), m="M_HeronEye", seg=5, rings=3))
    head.append(card("crest", [(0, -0.26, 1.68), (0, -0.24, 1.7), (0, -0.08, 1.66), (0, -0.1, 1.62)], Q_MOSS))
    part("Head", head, (0, -0.26, 1.6), no)
    for s, nm in ((1, "WingL"), (-1, "WingR")):
        x = s * 0.17
        w = fan("wing", (x, -0.1, 1.1), [(x + s * 0.02, -0.12, 1.16), (x + s * 0.06, 0.2, 1.08), (x + s * 0.04, 0.42, 0.94), (x + s * 0.01, 0.3, 0.86), (x, 0.06, 0.92)], "M_HeronFeather")
        tip = fan("prim", (x + s * 0.03, 0.2, 1.06), [(x + s * 0.05, 0.3, 1.02), (x + s * 0.06, 0.5, 0.92), (x + s * 0.03, 0.42, 0.9)], "M_FlyBody")
        part(nm, [w, tip], (x, -0.1, 1.1), b)
    for s, nm in ((1, "LegL"), (-1, "LegR")):
        x = s * 0.07
        leg = [rod("thigh", (x, 0.05, 0.9), (x, 0.08, 0.55), 0.022, "M_HeronBeak", 4, r2=0.015),
               rod("shank", (x, 0.08, 0.55), (x, 0.04, 0.03), 0.015, "M_HeronBeak", 4, r2=0.012)]
        for a in (-0.5, 0.0, 0.5):
            leg.append(rod("toe", (x, 0.04, 0.02), (x + math.sin(a) * 0.12, 0.04 - math.cos(a) * 0.12, 0.01), 0.008, "M_HeronBeak", 3))
        leg.append(rod("hind", (x, 0.04, 0.02), (x, 0.12, 0.01), 0.008, "M_HeronBeak", 3))
        part(nm, leg, (x, 0.05, 0.9), b)
    part("Tail", [fan("tail", (0, 0.28, 0.98), [(-0.08, 0.36, 0.92), (0, 0.44, 0.88), (0.08, 0.36, 0.92)], "M_HeronFeather")], (0, 0.28, 0.98), b)
    export([b], "Stiltwader.fbx")
    return [b]


# ================================================================== Reedhog
def build_reedhog():
    body = [ball("barrel", 0.3, (0, 0.05, 0.48), scale=(0.85, 1.45, 0.9), m="M_HogHide", seg=9, rings=6, lumpy=0.03, seed=61),
            ball("shoulder", 0.28, (0, -0.28, 0.52), scale=(0.95, 0.9, 1.0), m="M_HogHide", seg=8, rings=5, lumpy=0.03, seed=62)]
    # a bristle ridge along the spine
    for k in range(9):
        y = -0.42 + k * 0.1
        z = 0.8 - abs(y + 0.15) * 0.25
        body.append(card("bristle", [(-0.06, y, z - 0.04), (0.06, y, z - 0.04), (0.02, y + 0.03, z + 0.1), (-0.02, y + 0.03, z + 0.1)], Q_REED))
    b = part("Reedhog", body, (0, 0, 0))
    head = [ball("skull", 0.18, (0, -0.58, 0.5), scale=(0.9, 1.1, 0.95), m="M_HogHide", seg=8, rings=5, lumpy=0.02, seed=63),
            tube("snout", [(0, -0.66, 0.46), (0, -0.78, 0.4), (0, -0.86, 0.36)], [0.11, 0.09, 0.08], 6, "M_HogHide", seed=64, jag=0.06, uv_len=0.3),
            cyl("disc", 0.075, 0.03, (0, -0.875, 0.355), rot=(math.radians(80), 0, 0), m="M_Mud", verts=7)]
    for s in (-1, 1):
        head.append(ball("eye", 0.022, (s * 0.1, -0.68, 0.56), m="M_HogEye", seg=5, rings=3))
        head.append(rod("tusk", (s * 0.06, -0.8, 0.36), (s * 0.11, -0.86, 0.48), 0.018, "M_HogTusk", 4, r2=0.006))
    ho = part("Head", head, (0, -0.46, 0.52), b)
    for s, nm in ((1, "EarL"), (-1, "EarR")):
        base = Vector((s * 0.09, -0.56, 0.66))
        ear = [fan("ear", tuple(base), [tuple(base + Vector((s * 0.02, -0.02, 0.0))), tuple(base + Vector((s * 0.09, 0.04, 0.12))), tuple(base + Vector((s * 0.01, 0.05, 0.03)))], "M_HogHide")]
        part(nm, ear, tuple(base), ho)
    for nm, x, y in (("LegFL", 0.15, -0.32), ("LegFR", -0.15, -0.32), ("LegHL", 0.16, 0.34), ("LegHR", -0.16, 0.34)):
        leg = [tube("leg", [(x, y, 0.34), (x * 1.04, y, 0.18), (x * 1.05, y - 0.02, 0.05)], [0.075, 0.06, 0.05], 5, "M_HogHide", seed=int(70 + x * 10 + y * 7), jag=0.08, uv_len=0.3),
               ball("hoof", 0.055, (x * 1.05, y - 0.03, 0.03), scale=(1, 1.2, 0.6), m="M_Iron", seg=5, rings=3)]
        part(nm, leg, (x, y, 0.34), b)
    tail = [rod("tail", (0, 0.46, 0.6), (0, 0.6, 0.42), 0.02, "M_HogHide", 3, r2=0.012),
            card("tuft", [(-0.04, 0.6, 0.44), (0.04, 0.6, 0.44), (0.03, 0.64, 0.3), (-0.03, 0.64, 0.3)], Q_REED)]
    part("Tail", tail, (0, 0.46, 0.6), b)
    export([b], "Reedhog.fbx")
    return [b]


# ================================================================== climbing roots, bog bloats, stilt decks
def build_rootwall(name, seed):
    """A 2 m x 2 m tile of roots and moss climbing a bank (the bank is the XZ plane at y=0, roots stand off toward -Y)."""
    rnd = random.Random(seed)
    parts = []
    for k in range(5):
        x = -0.85 + k * 0.42 + rnd.uniform(-0.1, 0.1)
        pts, radii = [], []
        for i in range(7):
            z = i / 6 * 2.0
            pts.append((x + 0.12 * math.sin(i * 1.3 + seed + k), -0.07 - 0.05 * abs(math.sin(i * 1.9 + k)), z))
            radii.append(rnd.uniform(0.035, 0.07))
        parts.append(tube(f"r{k}", pts, radii, 5, "M_SwampBark", seed=seed + k, jag=0.25, uv_len=0.6, cap=False))
    # cross roots: the rungs hands and feet find
    for i in range(4):
        z = 0.22 + i * 0.5 + rnd.uniform(-0.06, 0.06)
        pts = [(-1.0 + j * 0.4, -0.1 - 0.04 * math.sin(j + i), z + 0.08 * math.sin(j * 1.7 + i)) for j in range(6)]
        parts.append(tube(f"h{i}", pts, [0.03] * 6, 4, "M_SwampBark", seed=seed + 40 + i, jag=0.25, uv_len=0.6, cap=False))
    # moss strands hanging off the roots
    for k in range(6):
        x = rnd.uniform(-0.9, 0.9)
        top = rnd.uniform(0.9, 2.0)
        parts.append(card("moss", [(x - 0.14, -0.13, top - rnd.uniform(0.5, 0.9)), (x + 0.14, -0.13, top - rnd.uniform(0.5, 0.9)), (x + 0.14, -0.1, top), (x - 0.14, -0.1, top)], Q_MOSS))
    o = finish(join(parts, name), project=False, smooth_angle=50)
    export([o], f"{name}.fbx")
    return [o]


def build_bogbloat():
    """A swollen marsh-gas bladder in a nest of roots: step on it and it bursts you up (Unity squashes child 'Cap')."""
    rnd = random.Random(901)
    nest = []
    for k in range(9):
        a = k / 9 * 2 * math.pi + rnd.uniform(-0.2, 0.2)
        p0 = Vector((math.cos(a) * 1.25, math.sin(a) * 1.25, 0.0))
        p1 = Vector((math.cos(a) * 0.95, math.sin(a) * 0.95, 0.35))
        p2 = Vector((math.cos(a + 0.3) * 0.7, math.sin(a + 0.3) * 0.7, 0.55))
        nest.append(tube(f"root{k}", [p0, p1, p2], [0.12, 0.1, 0.06], 5, "M_SwampBark", seed=900 + k, jag=0.2, uv_len=0.5))
    for k in range(4):
        a = rnd.uniform(0, 2 * math.pi)
        nest += clump(f"lf{k}", (math.cos(a) * 1.1, math.sin(a) * 1.1, 0.35), 0.8, Q_REED, n=2, tilt=0.3, seed=910 + k)
    root = part("Bogbloat", nest, (0, 0, 0))
    cap = [ball("bladder", 1.1, (0, 0, 0.75), scale=(1.0, 1.0, 0.62), m="M_BloatSkin", seg=12, rings=7, lumpy=0.05, seed=920)]
    for k in range(7):
        a = k / 7 * 2 * math.pi
        cap.append(ball("blister", rnd.uniform(0.12, 0.2), (math.cos(a) * 0.7, math.sin(a) * 0.7, 1.12), scale=(1, 1, 0.6), m="M_LilyFlower", seg=6, rings=3))
    part("Cap", cap, (0, 0, 0.32), root)
    export([root], "Bogbloat.fbx")
    return [root]


def build_stilts():
    """Decks are one slab each (boards are painted in M_DeckPlanks); the legs are 1 m posts scaled in Unity."""
    legs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            legs.append(cyl("post", 0.09, 1.0, (sx * 0.85, sy * 0.85, 0.5), m="M_DarkWood", verts=6))
    legs.append(box("brace", (1.9, 0.06, 0.08), (0, 0.85, 0.55), rot=(0, math.radians(26), 0), m="M_DarkWood"))
    legs.append(box("brace2", (1.9, 0.06, 0.08), (0, -0.85, 0.55), rot=(0, math.radians(-26), 0), m="M_DarkWood"))
    lg = part("StiltLegs", legs, (0, 0, 0))
    export([lg], "StiltLegs.fbx")
    out = [lg]
    for nm, s in (("StiltDeck_A", 2.2), ("StiltDeck_B", 3.0)):
        deck = [box("deck", (s, s, 0.16), (0, 0, -0.08), m="M_DeckPlanks")]
        for sx in (-1, 1):
            deck.append(box("beam", (0.14, s + 0.2, 0.18), (sx * (s * 0.5 - 0.1), 0, -0.2), m="M_DarkWood"))
        d = part(nm, deck, (0, 0, 0))
        export([d], f"{nm}.fbx")
        out.append(d)
    return out


# ================================================================== airstrip
def build_runway_mat():
    o = box("RunwayMat", (2.0, 4.0, 0.06), (0, 0, 0.03), m="M_RunwayMat")
    o = finish(o, project=True, uv_scale=0.25)
    export([o], "RunwayMat.fbx")
    return [o]


def build_hangar():
    """A collapsed arched hangar (Quonset type): ribs along Y, a few curved skin strips, the rear ribs fallen in."""
    parts = []
    R, L, N = 4.2, 12.0, 7
    for i in range(N):
        y = -L / 2 + i * L / (N - 1)
        fallen = i >= N - 2
        pts = []
        for k in range(9):
            a = math.pi * k / 8
            x, z = math.cos(a) * R, math.sin(a) * R
            if fallen:
                z *= 0.35 + 0.1 * (i - N + 2)
                x *= 1.08
            pts.append((x, y + (0.4 * math.sin(a * 2) if fallen else 0), z))
        parts.append(tube(f"rib{i}", pts, [0.09] * 9, 4, "M_OliveMetal", seed=950 + i, jag=0.05, uv_len=1.0, cap=False))
        parts.append(box(f"foot{i}a", (0.35, 0.35, 0.25), (R, y, 0.12), m="M_Concrete"))
        parts.append(box(f"foot{i}b", (0.35, 0.35, 0.25), (-R, y, 0.12), m="M_Concrete"))
    # skin strips: curved panels between ribs, some missing
    rnd = random.Random(960)
    for i in range(N - 3):
        y0 = -L / 2 + i * L / (N - 1)
        y1 = y0 + L / (N - 1)
        for k in range(8):
            if rnd.random() < 0.38:
                continue
            a0, a1 = math.pi * k / 8, math.pi * (k + 1) / 8
            me = bpy.data.meshes.new("skin")
            bm = bmesh.new()
            uvl = bm.loops.layers.uv.new("UVMap")
            vs = [bm.verts.new((math.cos(a0) * R, y0, math.sin(a0) * R)), bm.verts.new((math.cos(a1) * R, y0, math.sin(a1) * R)),
                  bm.verts.new((math.cos(a1) * R, y1, math.sin(a1) * R)), bm.verts.new((math.cos(a0) * R, y1, math.sin(a0) * R))]
            f = bm.faces.new(vs)
            for lp, uvv in zip(f.loops, [(0, 0), (1, 0), (1, 1), (0, 1)]):
                lp[uvl].uv = uvv
            bm.to_mesh(me)
            bm.free()
            sk = new_obj("skin", me)
            sk.data.materials.append(MATS["M_OliveMetal"])
            sol = sk.modifiers.new("s", 'SOLIDIFY')
            sol.thickness = 0.05
            activate(sk)
            bpy.ops.object.modifier_apply(modifier="s")
            parts.append(sk)
    # a few fallen panels on the floor at the back
    for k in range(4):
        parts.append(box("panel", (1.6, 1.2, 0.05), (rnd.uniform(-3, 3), L / 2 - rnd.uniform(0, 2.5), 0.15 + k * 0.06),
                         rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.2, 0.2), rnd.uniform(0, 3)), m="M_OliveMetal"))
    o = finish(join(parts, "HangarRuin"), project=False, smooth_angle=20)
    export([o], "HangarRuin.fbx")
    return [o]


def build_plane_wreck():
    """An old crashed aeroplane half sunk on an island: the broken fuselage nose-down, a snapped wing, the tail, a bent prop."""
    parts = []
    fus = tube("fus", [(0, -3.0, 0.2), (0, -1.8, 0.75), (0, 0.0, 1.05), (0, 2.0, 1.2), (0, 3.6, 1.5)], [0.55, 0.7, 0.72, 0.5, 0.25], 8,
               "M_OliveMetal", seed=971, jag=0.12, uv_len=1.5)
    parts.append(fus)
    parts.append(box("cockpit", (0.9, 1.0, 0.35), (0, -0.6, 1.75), rot=(0.1, 0, 0), m="M_DarkWood"))
    parts.append(box("wingL", (4.2, 1.5, 0.12), (2.6, -0.8, 0.9), rot=(0, math.radians(-14), math.radians(8)), m="M_Canvas"))
    parts.append(box("wingR", (2.0, 1.5, 0.12), (-1.6, -0.6, 0.55), rot=(0, math.radians(32), math.radians(-12)), m="M_Canvas"))
    parts.append(box("wingRbit", (1.6, 1.3, 0.1), (-3.6, 0.4, 0.12), rot=(0, math.radians(8), math.radians(40)), m="M_Canvas"))
    parts.append(box("strut", (0.08, 0.08, 1.2), (1.6, -0.8, 1.4), rot=(0.2, 0.3, 0), m="M_DarkWood"))
    parts.append(box("tailplane", (2.2, 0.8, 0.08), (0, 3.4, 1.55), rot=(0, math.radians(10), 0), m="M_Canvas"))
    parts.append(box("fin", (0.08, 0.9, 1.0), (0, 3.5, 2.0), rot=(math.radians(-8), 0, 0), m="M_OliveMetal"))
    parts.append(cyl("hub", 0.16, 0.3, (0, -3.15, 0.25), rot=(math.radians(90), 0, 0), m="M_Iron", verts=6))
    parts.append(box("blade1", (0.16, 0.06, 1.1), (0.1, -3.3, 0.7), rot=(0.4, 0.5, 0), m="M_DarkWood"))
    parts.append(box("blade2", (0.16, 0.06, 1.0), (-0.3, -3.3, -0.1), rot=(-0.6, 0.2, 0.9), m="M_DarkWood"))
    parts.append(cyl("wheel", 0.32, 0.12, (0.8, -1.5, 0.3), rot=(0, math.radians(90), 0), m="M_Iron", verts=8))
    o = finish(join(parts, "PlaneWreck"), project=True, uv_scale=0.6, smooth_angle=25)
    export([o], "PlaneWreck.fbx")
    return [o]


# ================================================================== garrison ruins
def build_ruin_wall(name, seed, length=4.0, height=3.0):
    rnd = random.Random(seed)
    o = box(name, (length, 0.5, height), (0, 0, height / 2), m="M_Concrete")
    activate(o)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.subdivide(number_cuts=5)
    bpy.ops.object.mode_set(mode='OBJECT')
    for v in o.data.vertices:
        # a broken, jagged top; the ends bitten off
        if v.co.z > height * 0.3:
            bite = 0.35 + 0.65 * abs(math.sin(v.co.x * 1.3 + seed)) * rnd.uniform(0.6, 1.0)
            end = max(0.0, abs(v.co.x) - length * 0.3) / (length * 0.2)
            v.co.z = min(v.co.z, height * (1 - 0.45 * (1 - bite)) * (1 - 0.5 * min(1.0, end)))
        v.co.y += rnd.uniform(-0.03, 0.03)
    parts = [o]
    for k in range(5):
        x = rnd.uniform(-length * 0.4, length * 0.4)
        z = height * rnd.uniform(0.45, 0.8)
        parts.append(rod("rebar", (x, 0, z), (x + rnd.uniform(-0.2, 0.2), rnd.uniform(-0.15, 0.15), z + rnd.uniform(0.5, 0.9)), 0.02, "M_Iron", 3))
    for k in range(3):
        parts.append(box("rubble", (rnd.uniform(0.4, 0.8), rnd.uniform(0.3, 0.6), rnd.uniform(0.25, 0.4)),
                         (rnd.uniform(-length * 0.5, length * 0.5), rnd.uniform(-0.9, 0.9), 0.15), rot=(0, 0, rnd.uniform(0, 3)), m="M_Concrete", jitter=0.05))
    w = finish(join(parts, name), project=True, uv_scale=0.5, smooth_angle=10)
    export([w], f"{name}.fbx")
    return [w]


# ================================================================== the bluff
def build_dead_tree(name, seed, height):
    rnd = random.Random(seed)
    trunk = [(0, 0, 0)]
    lean = Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), 0))
    for i in range(1, 7):
        t = i / 6
        trunk.append((lean.x * t * height * 0.15 + rnd.uniform(-0.15, 0.15), lean.y * t * height * 0.15 + rnd.uniform(-0.15, 0.15), t * height))
    parts = [tube("trunk", trunk, [0.5, 0.36, 0.3, 0.24, 0.17, 0.11, 0.04], 7, "M_SnagWood", seed=seed, jag=0.18, flute=0.6, uv_len=1.5)]
    for k in range(6):
        t = rnd.uniform(0.4, 0.92)
        i = int(t * 6)
        base = Vector(trunk[i])
        a = rnd.uniform(0, 2 * math.pi)
        d = Vector((math.cos(a), math.sin(a), rnd.uniform(0.2, 0.7))).normalized()
        L = height * rnd.uniform(0.18, 0.32) * (1.1 - t * 0.5)
        mid = base + d * L * 0.5 + Vector((0, 0, L * 0.15))
        tip = base + d * L + Vector((0, 0, L * rnd.uniform(-0.1, 0.25)))
        parts.append(tube(f"limb{k}", [base, mid, tip], [0.14 * (1.2 - t), 0.08, 0.02], 5, "M_SnagWood", seed=seed + k, jag=0.2, uv_len=1.0))
        if rnd.random() < 0.5:
            parts.append(hang_card(f"moss{k}", tuple(mid), 0.5, rnd.uniform(0.6, 1.2), a, q=Q_MOSS))
    o = finish(join(parts, name), project=False, smooth_angle=35)
    export([o], f"{name}.fbx")
    return [o]


def build_nest():
    rnd = random.Random(990)
    parts = []
    for k in range(16):
        a = k / 16 * 2 * math.pi
        r = 0.55 + rnd.uniform(-0.08, 0.08)
        p0 = Vector((math.cos(a) * r, math.sin(a) * r, rnd.uniform(0.0, 0.2)))
        p1 = Vector((math.cos(a + 0.9) * r, math.sin(a + 0.9) * r, rnd.uniform(0.05, 0.25)))
        parts.append(rod("twig", p0, p1, 0.025, "M_SnagWood", 3))
    parts.append(cyl("bed", 0.5, 0.12, (0, 0, 0.06), m="M_Mud", verts=8))
    o = finish(join(parts, "HeronNest"), project=False, smooth_angle=20)
    export([o], "HeronNest.fbx")
    return [o]


def build_fuel_drums():
    rnd = random.Random(995)
    parts = []
    spots = [(0, 0, 0), (0.62, 0.1, 0), (-0.6, 0.15, 0), (0.3, 0.62, 0), (0.05, 0.25, 0.92)]
    for k, (x, y, z) in enumerate(spots):
        parts.append(cyl(f"drum{k}", 0.29, 0.88, (x, y, z + 0.44), m="M_OliveMetal", verts=9))
        for h in (0.15, 0.73):
            parts.append(cyl(f"hoop{k}", 0.3, 0.04, (x, y, z + h), m="M_Iron", verts=9))
    parts.append(cyl("fallen", 0.29, 0.88, (-0.9, -0.7, 0.29), rot=(math.radians(90), 0, math.radians(40)), m="M_OliveMetal", verts=9))
    o = finish(join(parts, "FuelDrums"), project=True, uv_scale=1.0, smooth_angle=30)
    export([o], "FuelDrums.fbx")
    return [o]


# ================================================================== climbing trees, ladders, nets, boardwalks
def uv_project(o, scale=1.0):
    activate(o)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=1.0 / scale, scale_to_bounds=False, correct_aspect=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    return o


FRONT = -math.pi / 2          # Blender -Y is the prop's front (Unity +Z)


def around(a, r, z):
    return Vector((math.cos(a) * r, math.sin(a) * r, z))


def root_curtain(prefix, F, W, top, seed, m="M_SwampBark"):
    """The climbing face: a curtain of aerial roots down the front of a trunk (the plane y = -F), with cross roots for
    hands and feet and moss in it. No collider: the trunk behind it stops you."""
    rnd = random.Random(seed)
    parts = []
    n = max(4, int(round(W / 0.34)))
    for k in range(n):
        x = -W / 2 + (k + 0.5) * W / n + rnd.uniform(-0.06, 0.06)
        pts, radii = [], []
        steps = max(6, int(top / 0.9))
        for i in range(steps + 1):
            z = -0.35 + (top + 0.5) * i / steps
            pts.append((x + 0.1 * math.sin(i * 1.1 + k * 2.3 + seed), -F - 0.05 - 0.04 * abs(math.sin(i * 1.7 + k)), z))
            radii.append(rnd.uniform(0.05, 0.1) * (1.25 if i == 0 else 1.0))
        parts.append(tube(f"{prefix}_v{k}", pts, radii, 5, m, seed=seed + k, jag=0.25, uv_len=0.7, cap=False))
    rows = int(top / 0.55)
    for i in range(rows):
        z = 0.3 + i * 0.55 + rnd.uniform(-0.06, 0.06)
        pts = [(-W / 2 - 0.1 + j * (W + 0.2) / 5, -F - 0.09 - 0.03 * math.sin(j + i), z + 0.1 * math.sin(j * 1.7 + i)) for j in range(6)]
        parts.append(tube(f"{prefix}_h{i}", pts, [0.035] * 6, 4, m, seed=seed + 50 + i, jag=0.25, uv_len=0.6, cap=False))
    for k in range(int(W * 2.5)):
        x = rnd.uniform(-W / 2, W / 2)
        zt = rnd.uniform(1.2, top)
        parts.append(card(f"{prefix}_ms{k}", [(x - 0.16, -F - 0.14, zt - rnd.uniform(0.6, 1.1)), (x + 0.16, -F - 0.14, zt - rnd.uniform(0.6, 1.1)),
                                               (x + 0.16, -F - 0.11, zt), (x - 0.16, -F - 0.11, zt)], Q_MOSS))
    return parts


def tree_stand(prefix, F, P, half=2.3, depth=4.6):
    """A hunters' tree stand: a plank deck whose front edge is the climbing face, at height P."""
    cy = -F + depth / 2
    deck = [uv_project(box(f"{prefix}_deck", (half * 2, depth, 0.16), (0, cy, P - 0.08), m="M_DeckPlanks"), 0.5)]
    for sx in (-1, 1):
        deck.append(box(f"{prefix}_joist{sx}", (0.16, depth + 0.3, 0.2), (sx * (half - 0.25), cy, P - 0.26), m="M_DarkWood"))
    deck.append(box(f"{prefix}_beam", (half * 2 + 0.3, 0.18, 0.2), (0, cy + depth / 2 - 0.3, P - 0.26), m="M_DarkWood"))
    # a rope coil and a lantern hook at the back (dressing)
    deck.append(cyl(f"{prefix}_coil", 0.28, 0.12, (half - 0.6, cy + depth / 2 - 0.6, P + 0.06), m="M_Rope", verts=8))
    return deck


def build_climb_tree(name, kind, P, F, W, seed, crown_r=7.0, pillars=0):
    """A giant swamp tree you climb: a trunk (collider), a root curtain on its front (the Climbable, plane y = -F,
    width W, from the ground to P), a plank stand on top at P (collider, child 'Deck'), and a crown well over the stand
    (no collider, child 'Crown'). kind: 'fig' (a strangler fig wrapped round a dead host), 'banyan' (a banyan with prop
    roots standing round it like pillars: colliders), 'broken' (a giant cypress snapped off at P, no crown, no stand:
    you stand on the stump)."""
    rnd = random.Random(seed)
    random.seed(seed)
    core_r = F - 0.12
    trunk = [tube(f"{name}_core", [(0, 0, -0.8), (0, 0, 0.6), (0, 0, P * 0.4), (0, 0, P * 0.75), (0, 0, P - 0.05)],
                  [core_r * 1.06, core_r * 1.03, core_r, core_r * 0.97, core_r * (1.0 if kind != "broken" else 0.98)], 12, "M_SwampBark",
                  seed=seed, jag=0.05, flute=0.3, flute_n=7, uv_len=2.2)]
    # fused strands / buttresses round the sides and back (never across the face)
    n = 9 if kind == "fig" else 7
    for k in range(n):
        a = FRONT + math.radians(58 + (360 - 116) * k / (n - 1)) + rnd.uniform(-0.08, 0.08)
        twist = rnd.uniform(-0.25, 0.25) if kind == "fig" else 0.0
        pts, radii = [], []
        for i in range(6):
            t = i / 5
            r = core_r * (1.7 - 0.72 * t ** 0.5) if kind != "fig" else core_r * (1.45 - 0.5 * t ** 0.5)
            pts.append(around(a + twist * t * 3, r, -0.4 + (P - 0.2) * t ** (0.8 if kind == "fig" else 0.55) * (1.0 if kind == "fig" else 0.6)))
            radii.append((0.42 if kind == "fig" else 0.55) * (1.25 - 0.6 * t))
        trunk.append(tube(f"{name}_strand{k}", pts, radii, 5, "M_SwampBark", seed=seed + 10 + k, jag=0.2, uv_len=1.6))
    # banyan prop roots: pillars from the crown down into the mud, all round except in front of the face
    for k in range(pillars):
        a = FRONT + math.radians(45 + (360 - 90) * (k + 0.5) / pillars) + rnd.uniform(-0.12, 0.12)
        r = rnd.uniform(crown_r * 0.5, crown_r * 0.85)
        zt = P + rnd.uniform(2.5, 4.5)
        base = around(a, r + rnd.uniform(-0.3, 0.3), -0.5)
        top = around(a, r * 0.95, zt)
        rr = rnd.uniform(0.16, 0.3)
        trunk.append(tube(f"{name}_pillar{k}", [base, base.lerp(top, 0.5) + Vector((rnd.uniform(-0.2, 0.2), rnd.uniform(-0.2, 0.2), 0)), top],
                          [rr * 1.3, rr, rr * 0.8], 5, "M_SwampBark", seed=seed + 40 + k, jag=0.2, uv_len=1.5))
    crown = []
    deck = []
    if kind == "broken":
        # the snapped top: a level stump to stand on, splintered teeth round the back
        trunk.append(cyl(f"{name}_cap", core_r * 0.97, 0.3, (0, 0, P - 0.15), m="M_SnagWood", verts=12))
        for k in range(9):
            a = FRONT + math.radians(115 + 130 * k / 8) + rnd.uniform(-0.1, 0.1)
            h = rnd.uniform(0.5, 1.7)
            b0 = around(a, core_r * 0.86, P - 0.2)
            trunk.append(tube(f"{name}_tooth{k}", [b0, b0 + Vector((0, 0, h * 0.6)) + around(a, 0.1, 0), b0 + Vector((0, 0, h))],
                              [0.32, 0.2, 0.02], 4, "M_SnagWood", seed=seed + 70 + k, jag=0.3, uv_len=1.0))
        for k in range(6):
            a = FRONT + math.radians(rnd.uniform(70, 290))
            crown.append(hang_card(f"{name}_rim{k}", tuple(around(a, core_r * 0.95, P - 0.1)), rnd.uniform(0.6, 1.0), rnd.uniform(1.4, 2.6), a + math.pi / 2, sway=0.1))
        # a few snapped limb stubs
        for k in range(3):
            a = FRONT + math.radians(rnd.uniform(90, 270))
            z = rnd.uniform(P * 0.45, P * 0.8)
            trunk.append(tube(f"{name}_stub{k}", [around(a, core_r * 0.8, z), around(a, core_r + 1.1, z + 0.4)], [0.22, 0.1], 5, "M_SnagWood", seed=seed + 90 + k, uv_len=1.0))
    else:
        deck = tree_stand(name, F, P)
        # limbs from just under the stand, up and out past its corners; the crown well over your head
        n_limbs = 7 if kind == "banyan" else 5
        for k in range(n_limbs):
            a = FRONT + math.pi / 4 + k * 2 * math.pi / n_limbs + rnd.uniform(-0.15, 0.15)
            b0 = around(a, core_r * 0.6, P - 1.3)
            b1 = around(a, 3.4, P + 2.2)
            b2 = around(a, crown_r * rnd.uniform(0.7, 0.95), P + rnd.uniform(4.0, 5.5))
            crown.append(tube(f"{name}_limb{k}", [b0, b1, b2], [0.5, 0.32, 0.1], 6, "M_SwampBark", seed=seed + 100 + k, jag=0.15, uv_len=2.0))
            for c in range(3):
                p = b1.lerp(b2, rnd.uniform(0.3, 1.1)) + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(0.6, 1.8)))
                crown += clump(f"{name}_lf{k}_{c}", p, rnd.uniform(2.2, 3.2), seed=seed * 7 + k * 5 + c)
            for c in range(3):
                p = b1.lerp(b2, rnd.uniform(0.35, 1.0))
                if math.hypot(p.x, p.y + F - 2.3) < 3.8:
                    continue
                crown.append(hang_card(f"{name}_ms{k}_{c}", tuple(p), rnd.uniform(0.6, 1.0), rnd.uniform(1.8, 3.2), a + math.pi / 2, sway=0.2))
        crown += clump(f"{name}_top", (0, 0, P + 6.0), 3.4, seed=seed + 3, n=3)
        if kind == "banyan":
            # aerial root threads hanging off the limbs (thin, no collider)
            for k in range(10):
                a = FRONT + math.radians(rnd.uniform(40, 320))
                r = rnd.uniform(3.8, crown_r * 0.9)
                zt = P + rnd.uniform(3.0, 4.5)
                crown.append(tube(f"{name}_thread{k}", [around(a, r, zt), around(a, r, zt - rnd.uniform(2.0, 4.0))], [0.04, 0.02], 3, "M_SwampBark", seed=seed + 200 + k, uv_len=1.0, cap=False))
    trunk += root_curtain(name, F, W, P, seed + 300)          # the curtain is mesh-only in Unity anyway (thin)
    root = part(name, trunk, (0, 0, 0))
    if deck:
        part("Deck", deck, (0, 0, P), root)
    if crown:
        part("Crown", crown, (0, 0, P), root)
    export([root], f"{name}.fbx")
    return [root]


def build_ladder(name="Ladder", H=5.0):
    """An iron rung ladder, 5 m (scaled to the wall in Unity), standing just in front of a wall (rungs at y -0.12)."""
    p = []
    for sx in (-1, 1):
        p.append(box(f"rail{sx}", (0.06, 0.06, H), (sx * 0.32, -0.12, H / 2), m="M_Iron"))
        p.append(box(f"hook{sx}", (0.06, 0.3, 0.06), (sx * 0.32, 0.03, H - 0.03), m="M_Iron"))
    k = 0
    z = 0.3
    while z < H - 0.1:
        p.append(cyl(f"rung{k}", 0.022, 0.64, (0, -0.12, z), rot=(0, math.radians(90), 0), m="M_Iron", verts=5))
        z += 0.33
        k += 1
    o = part(name, p, (0, 0, 0))
    export([o], f"{name}.fbx")
    return [o]


def build_cargo_net(name="CargoNet", W=3.0, H=5.0):
    """A rope cargo net hung down a wall from a log bar on top, sagging off it (scaled to the wall in Unity)."""
    p = [cyl("bar", 0.11, W + 0.4, (0, -0.12, H - 0.05), rot=(0, math.radians(90), 0), m="M_DarkWood", verts=6)]
    bulge = lambda z: -0.1 - 0.16 * math.sin(math.pi * min(1.0, z / H))
    nv, nh = 9, 14
    for i in range(nv):
        x = -W / 2 + i * W / (nv - 1)
        pts = [(x + 0.04 * math.sin(j * 1.3 + i), bulge(H * j / 8), H * j / 8) for j in range(9)]
        p.append(tube(f"v{i}", pts, [0.03] * 9, 4, "M_Rope", seed=i, jag=0.1, uv_len=0.5, cap=False))
    for j in range(nh):
        z = 0.15 + j * (H - 0.3) / (nh - 1)
        pts = [(-W / 2 + i * W / 6, bulge(z) - 0.02, z + 0.04 * math.sin(i * 1.9 + j)) for i in range(7)]
        p.append(tube(f"h{j}", pts, [0.028] * 7, 4, "M_Rope", seed=50 + j, jag=0.1, uv_len=0.5, cap=False))
    o = part(name, p, (0, 0, 0))
    export([o], f"{name}.fbx")
    return [o]


def build_boardwalk():
    """A 4 m span of plank boardwalk on posts (deck top at the origin, 2.4 m wide, length along the prop's front),
    with rope rails on posts both sides (child 'Rail')."""
    rnd = random.Random(1201)
    deck = [uv_project(box("deck", (2.4, 4.0, 0.12), (0, 0, -0.06), m="M_DeckPlanks", jitter=0.01), 0.5)]
    for sx in (-1, 1):
        deck.append(box(f"stringer{sx}", (0.14, 4.05, 0.22), (sx * 0.95, 0, -0.23), m="M_DarkWood"))
        for sy in (-1, 1):
            deck.append(cyl(f"post{sx}{sy}", 0.11, 3.4, (sx * 1.05, sy * 1.7, -1.9), m="M_DarkWood", verts=6))
    root = part("BoardwalkSpan", deck, (0, 0, 0))
    rail = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            rail.append(cyl(f"rp{sx}{sy}", 0.06, 1.0, (sx * 1.14, sy * 1.8, 0.48), m="M_DarkWood", verts=5))
        rail.append(tube(f"rope{sx}", [(sx * 1.14, -1.8, 0.88), (sx * 1.14, 0, 0.76 + rnd.uniform(-0.03, 0.03)), (sx * 1.14, 1.8, 0.88)],
                         [0.025] * 3, 4, "M_Rope", seed=sx + 5, jag=0.05, uv_len=0.5, cap=False))
    part("Rail", rail, (0, 0, 0), root)
    export([root], "BoardwalkSpan.fbx")
    return [root]


groups = []
groups.append(build_mudskipper())
groups.append(build_bloodfly())
groups.append(build_stiltwader())
groups.append(build_reedhog())
groups.append(build_bogbloat())
groups.append(build_stilts())
groups.append(build_runway_mat())
groups.append(build_hangar())
groups.append(build_plane_wreck())
groups.append(build_ruin_wall("RuinWall_A", 41))
groups.append(build_ruin_wall("RuinWall_B", 77, length=5.0, height=2.4))
groups.append(build_dead_tree("DeadTree_A", 511, 9.0))
groups.append(build_dead_tree("DeadTree_B", 533, 6.5))
groups.append(build_nest())
groups.append(build_fuel_drums())
groups.append(build_climb_tree("StranglerFig", "fig", P=7.0, F=1.7, W=2.6, seed=1401, crown_r=7.0))
groups.append(build_climb_tree("Banyan_Small", "banyan", P=6.0, F=1.9, W=2.6, seed=1433, crown_r=8.0, pillars=7))
groups.append(build_climb_tree("Banyan_Great", "banyan", P=9.0, F=2.3, W=3.0, seed=1467, crown_r=10.5, pillars=11))
groups.append(build_climb_tree("BrokenCypress", "broken", P=6.5, F=2.1, W=2.4, seed=1499))
groups.append(build_ladder())
groups.append(build_cargo_net())
groups.append(build_boardwalk())
print("SWAMP HUNT PROPS DONE")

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
    crit_names = ("Mudskipper", "Bloodfly", "Stiltwader", "Reedhog")
    crit = [o for o in roots if o.name in crit_names]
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

    shoot(crit, 2.2, (2.2, -6.6, 2.6), (0, 0, 0.6), 30, PREVIEW + "_creatures.png")
    shoot([o for o in crit if o.name in ("Mudskipper", "Reedhog")], 1.8, (1.2, -3.2, 1.3), (0, 0, 0.35), 35, PREVIEW + "_ground.png")
    small = [o for o in props if o.name in ("Ladder", "CargoNet", "BoardwalkSpan", "Bogbloat", "StiltDeck_A", "StiltLegs", "RunwayMat", "FuelDrums", "HeronNest", "RuinWall_A")]
    shoot(small, 3.6, (0, -15, 6), (0, 0, 1.0), 30, PREVIEW + "_props.png")
    big = [o for o in props if o.name in ("HangarRuin", "PlaneWreck", "DeadTree_A", "RuinWall_B")]
    shoot(big, 11.0, (0, -34, 12), (0, 0, 2.5), 30, PREVIEW + "_big.png")
    trees = [o for o in props if o.name in ("StranglerFig", "Banyan_Small", "BrokenCypress", "Banyan_Great")]
    shoot(trees, 20.0, (0, -62, 12), (0, 0, 7.0), 30, PREVIEW + "_trees.png")
    shoot([o for o in trees if o.name == "Banyan_Great"], 1.0, (9, -16, 5), (0, 0, 6.0), 24, PREVIEW + "_banyan_face.png")
