"""GUSTLINE cliff gardens. All coordinates are in the stage's Y-up frame."""

from math import cos, sin, sqrt, tau
from random import Random


_PALETTE = (
    "Leaf_153F38", "Leaf_20634A", "Leaf_358653", "Leaf_66AC4C",
    "Leaf_A5CF51", "Leaf_D6E96B", "Leaf_FFCA48", "Leaf_FF508C",
    "Leaf_FFFBE4", "Rock_483831", "Rock_845634",
)
_UP = (0, 1, 0)
_FRONT = (0, 0, 1)


def _offset(p, v, d=1):
    return (p[0] + v[0]*d, p[1] + v[1]*d, p[2] + v[2]*d)


def _cross(a, b):
    x, y, z = a
    i, j, k = b
    return (y*k - z*j, z*i - x*k, x*j - y*i)


def _unit(v):
    x, y, z = v
    length = sqrt(x*x + y*y + z*z)
    return (x/length, y/length, z/length)


def _edge(x):
    return 1.92 - max(0, abs(x) - 5.8) * (.77 / 1.2)


def dress(mesh):
    """Emit deterministic, material-batched garden meshes via the stage callback."""
    rng = Random(72591)
    rand, pick = rng.uniform, rng.choice
    batches = [([], []) for _ in _PALETTE]

    def emit(color, points, faces):
        verts, polys = batches[color]
        base = len(verts)
        verts.extend(points)
        polys.extend(tuple(base + i for i in face) for face in faces)

    def stem(path, radius, color, sides=3):
        # Transport the cross section along the stem so curved roots never twist.
        points, faces = [], []
        side = _FRONT
        last = len(path)-1
        for i, p in enumerate(path):
            axis = _unit(_offset(path[min(last, i+1)], path[max(0, i-1)], -1))
            across = _unit(_cross(axis, side))
            side = _cross(across, axis)
            r = radius * (1 - .78*i/last)
            for j in range(sides):
                a = tau*j/sides
                points.append(_offset(_offset(p, side, r*cos(a)), across, r*sin(a)))
                if i:
                    u = (i-1)*sides + j
                    v = (i-1)*sides + (j+1) % sides
                    faces.append((u, v, v+sides, u+sides))
        for j in range(1, sides-1):
            end = last*sides
            faces.extend(((0, j+1, j), (end, end+j, end+j+1)))
        emit(color, points, faces)

    def cushion(p, width, height, depth, shade):
        # Broken carpet with soil undercuts, shaded flanks and sunlit hummocks.
        phase = rand(0, tau)
        outline = [(phase + (i+rand(-.16, .16))*tau/7, rand(.8, 1.14))
                   for i in range(7)]
        def ring(y, scale):
            return [(p[0]+width*r*scale*cos(a), p[1]+height*(y+rand(-.1, .1)),
                     p[2]+depth*r*scale*sin(a)) for a, r in outline]

        low, mid, high = ring(-.55, .72), ring(.02, 1), ring(.68, .77)
        for i in range(7):
            j = (i+1) % 7
            emit(pick((9, 0, 0)), [low[i], mid[i], mid[j], low[j]], [(0, 1, 2, 3)])
            emit(shade, [mid[i], high[i], high[j], mid[j]], [(0, 1, 2, 3)])
        fan = [(7, i, (i+1) % 7) for i in range(7)]
        emit(9, low + [_offset(p, _UP, -height)], fan)
        emit(shade+1, high + [_offset(p, _UP, height)], [f[::-1] for f in fan])

    def leaf(p, vector, width, color, ivy=False):
        # Refold the blade around a raised midrib. Local +Y points at the tip.
        across = _unit(_cross(vector, (rand(-.45, .45), rand(.22, 1.1), 1)))
        normal = _cross(across, _unit(vector))
        def local(x, y, h):
            return _offset(_offset(_offset(p, vector, y), across, width*x),
                           normal, width*h)

        if ivy:
            rim = [p, local(.64, -.10, 0), local(1, .2, -.06),
                   local(.72, .33, .02), local(.83, .55, -.08),
                   local(rand(-.15, .15), 1, -.19), local(-.77, .52, -.04),
                   local(-.69, .32, .02), local(-1, .17, -.08), local(-.56, -.08, 0)]
        else:
            rim = [p, local(.91, .28, .21), local(.68, .64, .18),
                   local(rand(-.28, .28), 1, -.23), local(-.65, .68, .16),
                   local(-1, .31, .18)]
        half = len(rim)//2
        ridge = local(0, .41, .48)
        for k in (0, half):
            arc = (rim + [p])[k:k+half+1]
            emit(color + int(k > 0 and color < 5), [ridge] + arc,
                 [(0, i+1, i+2) for i in range(half)])

    def blade(p, vector, bow, width, color):
        # A swept ribbon tapering to a needle point.
        side = _unit(_cross(vector, _FRONT))
        knee = _offset(_offset(p, vector, .54), bow)
        emit(color, [_offset(p, side, -width), _offset(p, side, width),
                     _offset(knee, side, width*.75), _offset(knee, side, -width*.75),
                     _offset(p, vector)], [(0, 1, 2, 3), (3, 2, 4)])

    def bloom(p, height, color, size):
        dx = rand(-.075, .075)
        knee = _offset(p, (dx*.22, height*.55, .018))
        center = _offset(p, (dx, height, rand(.035, .09)))
        stem([p, knee, center], .005, 2)
        leaf(knee, (pick((-1, 1))*.058, .035, .016), .014, 3)
        axis = _unit((rand(-.6, .6), rand(.18, 1.4), 1))
        u = _unit(_cross(_UP, axis))
        v = _cross(axis, u)
        phase = rand(0, tau)
        disk = []
        for i in range(5):
            a = phase + i*tau/5
            d = _offset((0, 0, 0), u, cos(a))
            d = _offset(d, v, sin(a))
            s = _cross(axis, d)
            tip = _offset(_offset(center, d, size*rand(.87, 1.13)), axis, .28*size)
            wide = _offset(_offset(center, d, size*.64), axis, .095*size)
            disk.append(_offset(_offset(center, d, size*.34), axis, .04*size))
            emit(color, [center, _offset(wide, s, -size*.39),
                         _offset(tip, s, -size*.21), _offset(tip, s, size*.21),
                         _offset(wide, s, size*.39)], [(0, 1, 4), (1, 2, 3, 4)])
        emit(6, disk + [_offset(center, axis, size*.37)],
             [(5, i, (i+1) % 5) for i in range(5)])

    def fern(p, sign, scale):
        # Pendant fronds with paired, progressively shorter pinnae.
        reach = rand(.16, .33)*sign
        def point(t):
            return _offset(p, (reach*t, .18*t - .49*t*t, .22*t - .08*t*t), scale)

        stem([point(i/5) for i in range(6)], .008*scale, 3)
        for i in range(8):
            t = .14 + i*.115
            tangent = _unit((reach, .18-.98*t, 0))
            side = _cross(tangent, _FRONT)
            for hand in (-1, 1):
                length = scale*(.118-.072*t)*rand(.84, 1.1)
                delta = _offset((0, 0, .025), side, length*hand)
                delta = _offset(delta, tangent, length*.68)
                blade(point(t+.015*hand), delta, (0, .009, 0), length*.19,
                      (2 if hand == 1 else 3) + int(t > .66))

    def runner(root, drop, drift, radius, fork=False):
        phase = rand(0, tau)
        count = max(4, round(drop/.085))
        path = []
        for i in range(count+1):
            t = i/count
            swing = sin(t*7+phase)-sin(phase)
            path.append(_offset(root, (drift*t + .046*swing, -drop*t,
                                       .07*sin(t*3) + .022*swing)))
        stem(path, radius, 10 if fork else 9, 3 if fork else 5)
        if not fork and drop > .68:
            branch = count//3
            runner(path[branch], drop*rand(.32, .52), pick((-.22, .21)), radius*.51, True)
            # A finer root winds around the old wood and peels away near the end.
            stem([_offset(p, (.028*sin(i*1.2), 0, .028*cos(i*1.2)))
                  for i, p in enumerate(path[:-2])], radius*.44, 10)
        for i, p in enumerate(path):
            t = i/count
            hand = (-1)**i
            size = (1 - .55*t)*rand(.14, .215)*(.72 if fork else 1)
            if i < count and rng.random() < .11:
                continue
            for sign in ((hand, -hand) if i < count*.62 and not fork else (hand,)):
                angle = rand(.35, 1.22) if i < count else .19
                delta = (sign*size*sin(angle), -size*cos(angle), rand(.04, .09))
                leaf(p, delta, size*rand(.37, .54), pick((1, 2, 2, 3)) + int(t > .8), True)

    def tuft(p, scale, hanging=False):
        cushion(p, .165*scale, (.112 if hanging else .051)*scale,
                .139*scale, pick((1, 1, 2)))
        for i in range(9):
            a = i*2.4 + rand(-.4, .4)
            reach = rand(.077, .195)*scale
            dy = rand(-.196, .103) if hanging else rand(.036, .135)
            dz = rand(.085, .223) if hanging else reach*sin(a)
            shade = pick((0, 1, 1, 2)) if dy < -.08 else pick((1, 2, 2, 3, 3, 4))
            leaf(p, (cos(a)*reach, dy*scale, dz*scale), rand(.024, .058)*scale,
                 shade, hanging and i % 3 == 0)
        wind = rand(-.055, .085)*scale
        for i in range(12):
            foot = _offset(p, (rand(-.075, .075)*scale, .008, rand(-.04, .04)))
            lean = rand(-.103, .103)*scale
            height = rand(.046, .176)*scale
            blade(foot, (lean+wind, height, rand(.09, .21) if hanging else rand(-.07, .07)),
                  (-lean*.27, .018, 0), rand(.005, .014)*scale, pick((2, 2, 3, 3, 4, 4, 5)))

    # Each cascade has its own rhythm of long leaders, short skirts and exposed stone.
    for x, drop, drift in (
        (-6.16, .69, .04), (-5.99, 1.08, -.11), (-5.76, .81, .09),
        (-5.55, 1.44, -.12), (-5.35, 1.17, .09), (-5.11, .62, -.03),
        (-4.88, .91, .15), (-4.72, .37, .05),
        (-3.43, .38, -.04), (-3.21, .78, .11), (-2.91, .47, .04),
        (1.89, .34, .07), (5.15, .49, -.11), (5.39, .71, .06),
        (5.68, .41, .09), (5.96, .88, -.18), (6.19, 1.17, -.04),
        (6.38, .73, .06), (6.55, .55, -.04),
    ):
        runner((x, -.33, _edge(x)+.063), drop, drift, rand(.019, .033))

    for start, stop, count, weight in (
        (-6.18, -4.68, 17, 1.07), (-3.46, -2.73, 8, .85),
        (5.10, 6.59, 14, .96), (1.88, 2.02, 3, .58),
    ):
        for i in range(count):
            t = i/(count-1)
            x = start + (stop-start)*t + rand(-.028, .028)
            z = _edge(x)
            scale = weight*rand(.82, 1.07)*(.76+.3*sin(t*3.14))
            root = (x, -.33, z+rand(.0, .055))
            tuft(root, scale, True)
            if i % 2 == 1:
                fern(_offset(root, _FRONT, .115), pick((-1, 1)),
                     scale * (.65 if count == 3 else 1))
            if i % 3 != 1:
                tuft((x, .006, z-rand(.029, .115)), min(1, scale))
                leaf((x, .015, z-.013), (rand(-.13, .13), -.17*scale, .126),
                     .063*scale, pick((1, 2, 3)), True)
            if i % 4 == 1:
                color = pick((7, 7, 8))
                for _ in range(3):
                    bloom(_offset(root, _FRONT, .142), rand(.065, .16), color, rand(.029, .049))
                bloom((x, .018, z-.04), .153, color, .042)

    # Rear meadow islands. Stagger the crowns and leave breaks at the masonry.
    for start, stop, count, weight in (
        (-6.55, -6.32, 3, .62), (-5.83, -4.73, 10, 1),
        (-4.61, -4.08, 6, .79), (-3.95, -2.88, 11, .98),
        (1.42, 1.99, 6, .87), (2.11, 3.34, 12, 1),
        (3.57, 4.02, 5, .7), (4.18, 5.47, 12, 1), (6.03, 6.33, 4, .74),
    ):
        phase = rand(0, tau)
        for i in range(count):
            t = i/(count-1)
            x = start + t*(stop-start) + rand(-.03, .03)
            z = max(-1.53 + .135*sin(phase+6*t) + rand(-.11, .11), -_edge(x)+.12)
            scale = weight*(.62+.38*sin(t*3.14))*rand(.87, 1.09)
            tuft((x, .002, z), scale)
            if i % 3 == 1:
                color = pick((7, 8))
                for _ in range(rng.randint(2, 4)):
                    bloom((x+rand(-.062, .062), .008, z+.064),
                          rand(.115, .177)*weight, color, rand(.028, .045))

    # Lateral roots follow the bevel, connecting the upper mat to the hanging
    # crowns. Keep a few vertical seams open between the colonies.
    for x, reach, depth in (
        (-6.13, .34, .24), (-5.64, -.31, .32), (-5.49, .45, .27),
        (-5.23, -.32, .34), (-4.63, -.23, .25), (-3.37, .34, .29),
        (-2.81, -.19, .17), (1.88, .11, .14), (5.18, .28, .19),
        (5.72, -.31, .31), (5.89, .33, .33), (6.28, -.2, .24),
        (6.55, -.32, .31),
    ):
        path = []
        for i in range(9):
            t = i/8
            u = x + reach*(t + .098*sin(t*8))
            path.append((u, .012-depth*t*t, _edge(u)-.023+.086*sin(2.6*t)))
        stem(path, .017, 10, 4)
        for i, p in enumerate(path[1:]):
            k = rand(.7, 1.15) * depth/.3
            if i in (1, 3, 4, 6):
                cushion(_offset(p, _FRONT, -.03), .098*k, .071*k, .09*k, pick((1, 2)))
            for hand in (-1, 1):
                leaf(p, (hand*rand(.045, .11)*k, rand(-.128, .023)*k, .073*k),
                     rand(.028, .055)*k, pick((1, 1, 2, 2, 3, 4)), True)
            if i in (2, 5):
                for j in range(5):
                    leaf(_offset(p, _FRONT, .049*k),
                         ((j-2)*.048*k, rand(.032, .089)*k, .09*k),
                         .016*k, pick((3, 4, 5, 6)))

    for material, (vertices, faces) in zip(_PALETTE, batches):
        mesh("Garden", material, vertices, faces)
