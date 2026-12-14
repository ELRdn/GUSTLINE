"""GUSTLINE rigid vinyl racers. Run export_fighters(absolute_directory) in Blender 5.1."""

import sys
from math import cos, sin, pi, copysign, tau
from pathlib import Path

import bpy
from mathutils import Vector, Euler


INK = "10152E"
NAVY = "202B4D"
DENIM = "35486C"
SILVER = "90B6CC"
WHITE = "FFF9E9"
CREAM = "FFE1AF"
GOLD = "FFB31B"
LEMON = "FFE55A"
RED = "E52638"
FOX = "FF5921"
RUST = "AB2925"
PEACH = "FF9661"
MINT = "19D4BF"
SEA = "007F90"
ICE = "A1FFF3"
PINK = "FF8194"
BLUE = "1562B0"
GLASS = "41D6FF"
SNOW = "FFFFFF"


def _power(v, p):
    return copysign(abs(v) ** p, v)


def _linear(hexcode):
    def channel(i):
        c = int(hexcode[i:i+2], 16) / 255
        return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
    return tuple(channel(i) for i in (0, 2, 4)) + (1.0,)


class _Part:
    """Build disconnected closed shells in model coordinates, then bake to pivot space."""

    def __init__(self, name, at, parent=None):
        self.name, self.origin, self.parent = name, Vector(at), parent
        self.vertices, self.faces, self.colors = [], [], []

    def skin(self, rings, color):
        # Counterclockwise rings from base to tip. Single-point poles avoid pinched quads.
        prev = None
        for j, ring in enumerate(rings):
            start = len(self.vertices)
            self.vertices.extend(tuple(Vector(v) - self.origin) for v in ring)
            ids = list(range(start, len(self.vertices)))
            if prev is None:
                if len(ids) > 1:
                    self.faces.append(ids[::-1])
                    self.colors.append(color[0] if isinstance(color, list) else color)
            else:
                n = max(len(prev), len(ids))
                for i in range(n):
                    a, b = i, (i+1) % n
                    if len(prev) == 1:
                        f = (prev[0], ids[b], ids[a])
                    elif len(ids) == 1:
                        f = (prev[a], prev[b], ids[0])
                    else:
                        f = (prev[a], prev[b], ids[b], ids[a])
                    self.faces.append(f)
                    self.colors.append(color[j-1] if isinstance(color, list) else color)
            prev = ids
        if len(prev) > 1:
            self.faces.append(prev)
            self.colors.append(color[-1] if isinstance(color, list) else color)

    def bun(self, color, at, size, p=1, rot=(0, 0, 0), n=16, steps=10):
        """Soft injection-moulded superellipsoid."""
        basis = Euler(rot).to_matrix()
        center, scale = Vector(at), Vector(size)
        def point(x, y, z):
            return center + basis @ (scale * Vector((x, y, z)))
        rings = [[point(0, 0, -1)]]
        for j in range(1, steps):
            a = pi * (j / steps - .5)
            r = _power(cos(a), p)
            rings.append([point(r*_power(cos(t*tau/n), p), r*_power(sin(t*tau/n), p),
                                _power(sin(a), p)) for t in range(n)])
        self.skin(rings + [[point(0, 0, 1)]], color)

    def loft(self, color, rows, n=24, p=1):
        """Horizontal sections (x, y, z, radius X, radius Y)."""
        self.skin([[(x + w*_power(cos(i*tau/n), p), y + d*_power(sin(i*tau/n), p), z)
                    for i in range(n)] for x, y, z, w, d in rows], color)

    def tube(self, color, points, radius, axis=(0, 1, 0), n=12, p=1, smooth=False):
        """Sweep circular or oblong sections along a curved centreline."""
        path = list(map(Vector, points))
        if smooth:
            # Catmull-Rom midpoints keep the painted boundaries at their control rings.
            def refine(seq):
                extended = [2*seq[0]-seq[1], *seq, 2*seq[-1]-seq[-2]]
                out = []
                for a,b,c,d in zip(extended, extended[1:], extended[2:], extended[3:]):
                    out.extend([b, (9*(b+c)-a-d)/16])
                return out + [seq[-1]]
            path, radius = refine(path), refine(radius)
            color = [c for c in color for _ in range(2)]
        rings = []
        for j, c in enumerate(path):
            t = (path[min(j+1, len(path)-1)] - path[max(0, j-1)]).normalized()
            v = t.cross(Vector(axis)).normalized()
            u = v.cross(t)
            r = radius[j] if isinstance(radius, list) else radius
            w, h = r if isinstance(r, tuple) else (r, r)
            rings.append([c + u*(w*_power(cos(i*tau/n), p)) +
                          v*(h*_power(sin(i*tau/n), p)) for i in range(n)])
        self.skin(rings, color)


def _head(kite):
    h = _Part("Head", (0, 0, 1.155), "Body")
    b, tube = h.bun, h.tube
    fur, chin = (FOX, WHITE) if kite else (MINT, WHITE)
    w, d, z0, height = (.492, .407, 1.516, .412) if kite else (.467, .401, 1.50, .398)
    # Latitude of the cream blaze curls up at the cheekbones and dips below the eyes.
    def point(a, t):
        r = cos(a) * (1 - .105*sin(a))
        return (w*r*sin(t), -d*r*cos(t), z0 + height*sin(a))

    def front(x, z, relief):
        f = (z-z0)/height
        return -d * max(.001, (1-f*f)*(1-.105*f)**2 - (x/w)**2)**.5 - relief

    rings = [[(0, 0, z0-height)]]
    for j in range(1, 32):
        row = []
        for i in range(64):
            t = tau*i/64
            seam = -.26 + .25*cos(4*t) * max(0, cos(t)) - .26*(1-cos(t))
            if not kite:
                seam = -.25 + .13*cos(4*t) * max(0, cos(t)) - .16*(1-cos(t))
            a = (-pi/2 + (seam+pi/2)*j/13 if j <= 13 else
                 seam + (pi/2-seam)*(j-13)/19)
            row.append(point(a, t))
        rings.append(row)
    h.skin(rings + [[(0, 0, z0+height)]], [chin]*13 + [fur]*19)

    for s in (-1, 1):
        if kite:
            # Swept cheek tufts and dark ear tips.
            for x, z, r in ((.552, 1.418, .098), (.496, 1.324, .074)):
                tube(WHITE, [(s*.295, -.095, z-.005), (s*.40, -.105, z-.017),
                             (s*x, -.085, z+.044)], [(.16, r), (.13, r), .009], n=16)
            profile = [(.283, .065, 1.715, .185, .13), (.323, .085, 1.838, .166, .116),
                       (.37, .103, 2.001, .112, .09), (.404, .115, 2.105, .068, .062),
                       (.439, .125, 2.196, .022, .025), (.44, .126, 2.202, .009, .012)]
            h.loft([FOX, FOX, RUST, INK, INK], [(s*x,y,z,a,c) for x,y,z,a,c in profile])
            h.loft([CREAM, PEACH, PEACH], [(s*x,y,z,a,c) for x,y,z,a,c in (
                (.323, -.02, 1.801, .104, .047), (.343, -.013, 1.875, .102, .044),
                (.388, .013, 2.002, .058, .03), (.413, .039, 2.088, .01, .011))])
        else:
            profile = [(.179, .045, 1.79, .09, .087), (.21, .065, 1.925, .107, .092),
                       (.255, .09, 2.135, .121, .096), (.303, .13, 2.334, .111, .089),
                       (.319, .15, 2.394, .097, .082), (.332, .167, 2.459, .063, .055),
                       (.336, .17, 2.476, .036, .034), (.337, .17, 2.482, .011, .01)]
            h.loft([MINT, MINT, MINT, WHITE, MINT, MINT, MINT],
                   [(s*x,y,z,a,c) for x,y,z,a,c in profile])
            h.loft(PINK, [(s*x,y,z,a,c) for x,y,z,a,c in (
                (.209, -.02, 1.93, .031, .02), (.236, -.018, 2.042, .061, .028),
                (.276, .004, 2.222, .068, .029), (.31, .04, 2.342, .048, .022),
                (.32, .057, 2.383, .012, .01))])

        # Raised glass eyes follow the convex face. Iris crescents and two catchlights
        # are geometry so the face reads even with a single untextured URP shader.
        ex, ez = (.207, 1.505) if kite else (.19, 1.49)
        def mark(color, x, z, rx, rz, lift, thickness, tilt=0):
            b(color, (s*x, front(x, z, lift), z), (rx, thickness, rz),
              .91, (0, s*tilt, s*.39), n=22, steps=12)
        mark(INK, ex, ez, .084, .116, .002, .036, .11 if kite else -.04)
        mark(BLUE if kite else SEA, ex, ez-.037, .062, .068, .021, .02)
        mark(INK, ex, ez+.009, .059, .079, .033, .015)
        mark(SNOW, ex-.025*s, ez+.046, .027, .029, .048, .009)
        mark(LEMON if kite else ICE, ex+.023*s, ez-.052, .014, .013, .044, .008)
        mark(RUST if kite else SEA, .208, 1.65 if kite else 1.647,
             .064, .019, .007, .017, -.33 if kite else .21)
        mark(PEACH if kite else PINK, .323, 1.398, .061, .027, .005, .016, -.15)
        for dx in (-.016, .016):
            mark(CREAM if kite else WHITE, .323+dx, 1.4, .006, .014, .024, .005, .36)
        b(WHITE, (s*.063, -.365, 1.372), (.116, .073, .085), n=24)
        tube(INK, [(0, -.437, 1.36), (s*.026, -.441, 1.344), (s*.05, -.443, 1.344),
                   (s*.076, -.44, 1.36)], [.008, .009, .008, .005], n=8)
    h.loft(INK if kite else RUST, [(0,-.44,1.374,.012,.012), (0,-.443,1.399,.05,.027),
                                  (0,-.44,1.42,.053,.026), (0,-.443,1.428,.035,.018)], n=16)
    b(WHITE, (-.014,-.468,1.414), (.013,.004,.005), n=10, steps=6)
    _gear(h, kite)
    return h


def _gear(h, kite):
    b = h.bun
    if kite:
        h.loft(NAVY, [(0,0,1.666,.468,.385), (0,0,1.684,.474,.391),
                      (0,0,1.754,.428,.349), (0,0,1.762,.417,.336)], n=48)
        b(INK, (0,-.366,1.779), (.102,.052,.038), .65)
        for s in (-1,1):
            # Concentric tilted goggle cups, gold retaining rim and enamel reflections.
            basis = Euler((-.59, 0, s*.417))
            center = Vector((s*.185,-.268,1.787))
            def lens(col, xyz, size, p=.77):
                b(col, center + basis.to_matrix() @ Vector(xyz), size, p, basis, 28, 12)
            lens(INK, (0,0,0), (.188,.082,.14))
            lens(GOLD, (0,-.05,0), (.17,.058,.124))
            lens(NAVY, (0,-.081,0), (.149,.046,.104))
            lens(BLUE, (0,-.101,0), (.134,.045,.094))
            lens(GLASS, (0,-.128,.018), (.119,.024,.065))
            lens(WHITE, (-.048,-.15,.044), (.042,.009,.012))
            lens(ICE, (.016,-.15,.044), (.012,.008,.012))
    else:
        # Cream half-shell, floating peak, twin-stripe livery.
        h.loft([INK, SEA, WHITE, WHITE, WHITE, WHITE, WHITE], [
            (0,0,1.681,.45,.392), (0,0,1.699,.467,.41), (0,0,1.726,.467,.412),
            (0,0,1.8,.408,.37), (0,0,1.87,.32,.288), (0,0,1.915,.22,.205),
            (0,0,1.94,.125,.116), (0,0,1.951,.022,.02)], n=48)
        b(WHITE, (0,-.309,1.724), (.348,.158,.042), .76, (-.09,0,0), 32)
        for s in (-1,1):
            h.tube(GOLD if s == 1 else SEA,
                   [(s*.043,y,z) for y,z in [(-.413,1.739),(-.367,1.801),(-.288,1.871),
                    (-.204,1.918),(-.11,1.94),(0,1.951),(.11,1.94),(.204,1.918),
                    (.288,1.871),(.367,1.801),(.41,1.72)]], (.029,.009), (1,0,0), 12, .52)
        b(SEA, (0,-.469,1.729), (.077,.012,.025), .55)

    for s in (-1,1):
        # Ear defenders with a two-feather flight badge.
        z = 1.593 if kite else 1.54
        for x, r, depth, col in ((.456,.159,.084,INK),(.504,.136,.062,GOLD if kite else SEA),
                                 (.537,.114,.046,NAVY if kite else WHITE)):
            b(col,(s*x,.01,z),(depth,r,r),.84,n=24,steps=14)
        for j in range(2):
            b(WHITE if kite else SEA, (s*.583,.009+j*.018,z+.022-.046*j),
              (.009,.073-.021*j,.014),.56,(.25,0,0),12,8)


def _body(kite):
    t = _Part("Body", (0,0,.598))
    b, tube = t.bun, t.tube
    suit = FOX if kite else MINT
    b(NAVY, (0,.009,.8), (.303,.219,.317), .82, n=32, steps=18)
    b(DENIM, (0,.0,.587), (.282,.202,.127), .8, n=24)
    t.loft([INK, NAVY, INK], [(0,0,.583,.277,.212), (0,0,.598,.302,.226),
                              (0,0,.66,.304,.227), (0,0,.673,.281,.219)], n=32, p=.82)
    b(SILVER,(0,-.222,.624),(.083,.023,.051),.45)
    b(INK,(0,-.242,.624),(.064,.014,.033),.45)
    b(GOLD,(0,-.258,.624),(.037,.006,.016),.55)
    b(suit,(0,-.003,1.001),(.301,.226,.143),.78,n=24)
    for s in (-1,1):
        tube(WHITE, [(s*.26,-.134,.988),(s*.188,-.199,.95),(s*.112,-.226,.905),
                     (s*.014,-.229,.88)], .022, n=10)
        b(GOLD if kite else SEA, (s*.211,-.17,.626), (.035,.026,.058),.53,(0,0,s*.5))
        b(INK, (s*.212,-.169,.76),(.051,.023,.065),.5,(0,0,s*.5))
        for j in range(2):
            b(SILVER,(s*.215,-.191,.746+j*.03),(.031,.007,.006),.58,(0,0,s*.5),10,6)

    if kite:
        b(INK,(0,-.219,.834),(.027,.017,.169),.52)
        b(SILVER,(0,-.237,.799),(.009,.008,.12),.65)
        b(GOLD,(0,-.246,.935),(.031,.014,.045),.52)
        # Two rippling silk pennants, each with a contrasting woven end.
        for j in range(2):
            pts = [(-.09,.192,1.105),(-.316,.247,1.133),(-.51,.284,1.268),
                   (-.657,.325,1.305),(-.823,.362,1.287),(-.87,.376,1.297),
                   (-.923,.396,1.315),(-1.05,.416,1.394)]
            if j:
                pts = [(x*.87, y+.062, z-.178*i/7) for i,(x,y,z) in enumerate(pts)]
            tube([RED]*4 + [GOLD,RED,RED], pts,
                 [(.029, w*(.72 if j else 1)) for w in (.069,.092,.09,.092,.082,.08,.071,.012)],
                 n=14, p=.64)
        b(RED,(-.255,.097,1.119),(.112,.108,.098),.8)
        b(RED,(0,0,1.117),(.347,.301,.111),.81,(0,-.09,0),32,14)
        b(RUST,(0,-.009,1.075),(.326,.29,.059),.9,(0,.087,0),32)
        b(GOLD,(-.16,-.27,1.097),(.035,.017,.047),.6,(0,-.13,-.35))
    else:
        # Courier pack, lid, piping, envelope clasp and diagonal webbing.
        b(SEA,(0,.24,.856),(.296,.131,.252),.48,n=24,steps=14)
        b(GOLD,(0,.295,.852),(.273,.114,.227),.46,n=24,steps=14)
        b(WHITE,(0,.396,.929),(.259,.034,.111),.54)
        for s in (-1,1):
            tube(SEA, [(s*.226,.428,.992),(s*.036,.433,.873),(0,.433,.86)], .014)
        b(RED,(0,.437,.866),(.042,.019,.042))
        strap = [(.256,.108,1.048),(.245,-.114,1.069),(.177,-.215,.986),
                 (.048,-.256,.876),(-.102,-.243,.762),(-.235,-.184,.684),(-.284,.067,.648)]
        tube(INK, strap, (.018,.061), p=.48)
        tube(GOLD, [(x,y-.009,z+.007) for x,y,z in strap], (.017,.043), p=.48)
        b(WHITE,(.048,-.283,.877),(.067,.018,.059),.46,(0,-.67,0))
        b(SEA,(.048,-.303,.877),(.046,.011,.039),.48,(0,-.67,0))
        b(GOLD,(0,0,1.119),(.318,.278,.109),.72,n=28)
        b(LEMON,(0,0,1.14),(.321,.279,.046),.8,n=28)
    return t


def _limbs(kite, s):
    side = "L" if s > 0 else "R"
    trim, shell, glove = (GOLD, FOX, RUST) if kite else (GOLD, MINT, WHITE)
    arm = _Part("Arm"+side, (s*.304,0,.983), "Body")
    b = arm.bun
    b(INK,(s*.305,0,.969),(.139,.139,.137))
    b(NAVY,(s*.399,-.003,.862),(.123,.127,.202),.87,(0,-s*.48,0))
    b(shell,(s*.348,0,.989),(.149,.153,.131),.8,(0,-s*.42,0),20)
    b(WHITE,(s*.369,-.004,.951),(.151,.158,.032),.8,(0,-s*.42,0),20)
    b(INK,(s*.458,-.028,.793),(.134,.13,.133))
    rot = (-.66,-s*.29,0)
    for col, x, y, z, r, length in ((shell,.478,-.066,.75,.158,.081),
                                   (trim,.486,-.091,.722,.164,.036),
                                   (INK,.495,-.12,.692,.149,.038)):
        b(col,(s*x,y,z),(r,r,length),.6,rot,20)
    # Oversized driving gauntlets, rolled fingers and thumb.
    scale = 1 if kite else 1.088
    b(glove,(s*.512,-.197,.634),(.158*scale,.164*scale,.158*scale),.73,rot,22,14)
    for i in (-1,0,1):
        x = s*(.517 + i*.087*scale)
        b(FOX if kite else WHITE,(x,-.31+.016*i*i,.632),(.061,.074,.084),.73,rot)
    b(glove,(s*.395,-.259,.685),(.078,.09,.102),.86,(-.28,-s*.59,0))
    b(shell,(s*(.51+.152*scale),-.186,.651),(.018,.094,.083),.62,rot)
    b(WHITE,(s*(.51+.168*scale),-.186,.651),(.009,.056,.019),.59,(.44,0,0))

    leg = _Part("Leg"+side, (s*.157,0,.561))
    b = leg.bun
    b(NAVY,(s*.18,.008,.452),(.144,.15,.209),.82,(0,-s*.166,0),20)
    b(DENIM,(s*.189,-.11,.42),(.102,.064,.085),.76)
    b(INK,(s*.2,.004,.331),(.156,.164,.099),.7)
    b(shell,(s*.205,0,.277),(.174,.184,.131),.67,n=20)
    b(WHITE,(s*.204,.001,.353),(.177,.185,.041),.64,n=20)
    b(trim,(s*.206,-.178,.315),(.109,.038,.038),.53)
    # Flat contact patch and upturned toe. Sections keyed to the ground plane.
    x = s*.217
    leg.loft([INK, INK, WHITE, WHITE, shell, shell, shell], [
        (x,-.069,0,.166,.247),(x,-.069,.021,.192,.277),
        (x,-.069,.067,.199,.289),(x,-.069,.082,.199,.289),
        (x,-.069,.109,.195,.286),(x,-.067,.162,.19,.273),
        (x,-.049,.217,.173,.243),(x,-.024,.251,.139,.196)],n=28,p=.68)
    b(WHITE if not kite else RUST,(x,-.225,.162),(.182,.14,.084),.74,n=24)
    b(trim,(x,-.212,.235),(.13,.046,.028),.55,(-.28,0,0))
    for j in range(2):
        b(WHITE,(s*.405,-.05+j*.076,.174),(.014,.021,.063),.59,(-.55,0,0))
    return arm, leg


def _tail(kite):
    tail = _Part("Tail", (0,.165,.614))
    if kite:
        # Broad plume curling up from the right haunch, with a cream brush tip.
        tail.tube([RUST,FOX,FOX,FOX,FOX,FOX,PEACH,WHITE,WHITE,WHITE,WHITE],
                  [(0,.165,.614),(.082,.33,.535),(.223,.459,.465),(.411,.542,.455),
                   (.587,.597,.517),(.73,.62,.664),(.802,.627,.808),(.829,.629,.877),
                   (.845,.632,.958),(.875,.649,1.068),(.942,.66,1.179),(1.006,.67,1.234)],
                  [.089,.123,.16,.202,.231,.239,.221,.206,.18,.132,.062,.009], n=32, smooth=True)
    else:
        tail.bun(WHITE,(0,.36,.538),(.153,.15,.15),.94,n=24,steps=14)
    return tail


def _populate(scene, name, objects, meshes, materials):
    kite = name == "Kite"
    parts = [_body(kite), _head(kite), *_limbs(kite, 1), *_limbs(kite,-1), _tail(kite)]
    pivots = {}
    def add(label, data=None):
        obj = bpy.data.objects.new(label, data)
        objects.append(obj)
        scene.collection.objects.link(obj)
        return obj

    for part in parts:
        pivot = add("Pivot"+part.name)
        pivot.empty_display_size = .072
        pivot.location = part.origin
        if part.parent:
            pivot.parent = pivots[part.parent]
            pivot.location -= pivot.parent.location
        pivots[part.name] = pivot
        mesh = bpy.data.meshes.new(name+"_"+part.name)
        meshes.append(mesh)
        mesh.from_pydata(part.vertices, [], part.faces)
        slots = {}
        for color in dict.fromkeys(part.colors):
            if color not in materials:
                label = name+"_Vinyl_"+color
                serial = 0
                while label in bpy.data.materials:
                    serial += 1
                    label = f"{name}_Vinyl{serial}_{color}"
                mat = bpy.data.materials.new(label)
                materials[color] = mat
                mat.diffuse_color = _linear(color)
                mat.roughness = .22 if color in (INK, BLUE, GLASS) else .42
                shader = mat.node_tree.nodes.get("Principled BSDF")
                shader.inputs["Base Color"].default_value = _linear(color)
                shader.inputs["Roughness"].default_value = mat.roughness
            slots[color] = len(slots)
            mesh.materials.append(materials[color])
        for face, color in zip(mesh.polygons, part.colors):
            face.material_index = slots[color]
            face.use_smooth = len(face.vertices) <= 4
        mesh.update()
        add(mesh.name, mesh).parent = pivot


def _export_one(name, path):
    scene = bpy.data.scenes.new("Gustline_"+name)
    objects, meshes, materials = [], [], {}
    try:
        scene.unit_settings.system = 'METRIC'
        scene.unit_settings.scale_length = 1
        _populate(scene, name, objects, meshes, materials)
        layer = scene.view_layers[0]
        with bpy.context.temp_override(scene=scene, view_layer=layer):
            layer.update()
            result = bpy.ops.export_scene.fbx(
                filepath=str(path), check_existing=False, object_types={'EMPTY','MESH'},
                axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
                apply_scale_options='FBX_SCALE_UNITS', global_scale=1,
                use_mesh_modifiers=False, bake_anim=False, add_leaf_bones=False,
                use_triangles=True)
            if result != {'FINISHED'}:
                raise RuntimeError(f"FBX export failed for {name}: {result}")
    finally:
        for obj in reversed(objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        for mesh in meshes:
            bpy.data.meshes.remove(mesh)
        for mat in materials.values():
            bpy.data.materials.remove(mat)
        bpy.data.scenes.remove(scene)


def export_fighters(output_dir):
    """Export both characters without selecting or altering the current scene."""
    directory = Path(output_dir)
    if not directory.is_absolute() or not directory.is_dir():
        raise ValueError("Expected an existing absolute directory")
    paths = [directory / (name + ".fbx") for name in ("Kite", "Mica")]
    # Blender names objects globally. If the open file already has these pivots,
    # export in a fresh process rather than renaming anyone else's objects.
    if any("Pivot"+part in bpy.data.objects for part in
           ("Head", "Body", "ArmL", "ArmR", "LegL", "LegR", "Tail")):
        import subprocess
        script = Path(export_fighters.__code__.co_filename).resolve()
        if not script.is_file():
            raise RuntimeError("Pivot names in use. Load fighters.py via runpy.run_path to isolate export.")
        subprocess.run([bpy.app.binary_path, "--background", "--factory-startup",
                        "--python-exit-code", "1", "--python", str(script),
                        "--", str(directory)], check=True)
        return list(map(str, paths))
    for path in paths:
        _export_one(path.stem, path)
    return list(map(str, paths))


if __name__ == "__main__" and "--" in sys.argv and any(
        arg in ("-P", "--python") and Path(sys.argv[i+1]).resolve() == Path(export_fighters.__code__.co_filename).resolve()
        for i, arg in enumerate(sys.argv[:-1])):
    args = sys.argv[sys.argv.index("--")+1:]
    if len(args) == 1:
        export_fighters(args[0])
