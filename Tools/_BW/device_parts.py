# SPDX-License-Identifier: AGPL-3.0-or-later
"""
Working parts of the Blue Wing devices: switches, pipes, pumps, busbars, coils. Used by device_ui.py.

They follow the sprites of the game itself: dull metal, big plain shapes, three tones to a material and a dark line of
the same hue round them. Shapes are laid out square by square. Slopes go only one to one or two to one, any other
angle comes out ragged. The one bright thing on a device is what the hand takes. Wear goes only where it is touched.
"""
from PIL import Image

CLEAR = (0, 0, 0, 0)


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def material(line, dark, middle, light, **more):
    return {k: rgb(v) for k, v in dict(l=line, d=dark, m=middle, h=light, **more).items()}


CASE = material("1D1F22", "2A2D30", "36393D", "4A4E52")
STEEL = material("26282A", "3B3E40", "53575A", "6C7072")
COPPER = material("2E2419", "4F3A27", "73533A", "946E4C")
# The same copper with no current in it.
COLD = material("1F1914", "33281F", "46372B", "594738")
RED = material("2C1311", "55221D", "74302A", "8E463B", w="A07A68")
CERAMIC = material("33352F", "5E6159", "7F8279", "A0A398")
CLOTH = material("38342C", "6A6353", "857D69", "979079")
FLUID = material("16242B", "2B4551", "456270", "6C93A1")
PAINT, PAINT_WORN = rgb("8F7B3C"), rgb("6B6040")
SLOT = rgb("131416")
INK, INK_DIM = rgb("9BA2A6"), rgb("5D6165")


class Sprite:
    def __init__(self, w, h):
        self.image = Image.new("RGBA", (w, h), CLEAR)
        self.w, self.h = w, h

    def dot(self, x, y, colour):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.image.putpixel((x, y), colour)

    def full(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h and self.image.getpixel((x, y))[3] > 0

    def rect(self, x, y, w, h, colour):
        for j in range(y, y + h):
            for i in range(x, x + w):
                self.dot(i, j, colour)

    def stamp(self, x, y, rows, colours):
        """Squares by letters, a dot is empty."""
        for j, row in enumerate(rows.strip("\n").split("\n")):
            for i, letter in enumerate(row):
                if letter != ".":
                    self.dot(x + i, y + j, colours[letter])

    def rows(self, cx, y, halves, tones, dark_from):
        """A body that is the same on both sides of its middle, given by its half widths from top to bottom."""
        for j, half in enumerate(halves):
            self.rect(cx - half, y + j, half * 2, 1, tones["d" if j >= dark_from else "m"])

    def box(self, x, y, w, h, tones, dark=1):
        """A plain block: a line round it, light along its top, shade along its foot."""
        self.rect(x, y, w, h, tones["l"])
        self.rect(x + 1, y + 1, w - 2, h - 2, tones["m"])
        self.rect(x + 1, y + 1, w - 2, 1, tones["h"])
        if dark:
            self.rect(x + 1, y + h - 1 - dark, w - 2, dark, tones["d"])

    def line(self, colour):
        """A line round everything drawn so far."""
        edge = [(x, y) for y in range(self.h) for x in range(self.w) if not self.full(x, y)
                and (self.full(x - 1, y) or self.full(x + 1, y) or self.full(x, y - 1) or self.full(x, y + 1))]
        for x, y in edge:
            self.dot(x, y, colour)

    def lay(self, other, x=0, y=0):
        self.image.alpha_composite(other.image, (x, y))


ARROW = """
...........o......
...........oo.....
...........ooo....
ooooooooooooooo...
ooqoooooooooqooo..
ooooooooooooooo...
...........ooo....
...........oo.....
...........o......
"""


def arrow(s, x, y):
    """The way of the gas, stencilled on a casting."""
    s.stamp(x, y, ARROW, {"o": PAINT, "q": PAINT_WORN})


# ---------------------------------------------------------------- the switch

def breaker(on):
    """A lever in a slot, with the two ends of its way painted beside it."""
    s = Sprite(26, 38)
    s.rect(0, 0, 26, 38, CASE["l"])
    s.rect(1, 1, 24, 36, CASE["m"])
    s.rect(1, 1, 24, 1, CASE["h"])
    s.rect(1, 35, 24, 2, CASE["d"])

    # The slot, rubbed bright where the neck of the lever stops.
    s.rect(10, 6, 6, 26, SLOT)
    s.rect(16, 7, 1, 25, CASE["h"])
    s.rect(10, 32, 7, 1, CASE["h"])
    s.rect(9, 11, 1, 3, CASE["h"])
    s.rect(9, 25, 1, 2, CASE["h"])

    s.rect(5, 14, 1, 5, INK if on else INK_DIM)
    s.stamp(3, 21, ".ooo.\no...o\no...o\no...o\n.ooo.", {"o": INK_DIM if on else INK})

    neck = 9 if on else 18
    s.rect(11, neck, 4, 10, STEEL["d"])
    s.rect(11, neck, 1, 10, STEEL["m"])
    s.rect(14, neck, 1, 10, STEEL["l"])
    if on:
        s.rect(4, 9, 18, 1, CASE["l"])
        s.stamp(3, 2, """
.llllllllllllllllll.
lhhhhhhhhhhhhhhhhhhl
lhhhwhhhhhhhhhwwhhml
lmmmmmmmmmmmmmmmmmml
lmmmmmmmmmmmmmmmmmdl
lddddddddddddddddddl
.llllllllllllllllll.
""", RED)
    else:
        # Seen more from the front, there is less of its top.
        s.rect(4, 34, 18, 1, CASE["l"])
        s.stamp(3, 27, """
.llllllllllllllllll.
lhhhhhhhhhhhhhhhhhhl
lmmmwmmmmmmmmmwwmmml
lmmmmmmmmmmmmmmmmmdl
lddddddddddddddddddl
lddddddddddddddddddl
.llllllllllllllllll.
""", RED)
    return s


def hasp():
    """A strap over the lever with a padlock on it."""
    s = Sprite(26, 16)
    s.box(0, 1, 26, 6, STEEL)
    s.rect(9, 3, 8, 5, STEEL["l"])
    s.rect(10, 4, 6, 4, STEEL["h"])
    s.rect(11, 5, 4, 3, STEEL["l"])
    s.box(7, 7, 12, 9, COPPER, 2)
    s.rect(12, 10, 2, 3, COPPER["l"])
    return s


# ---------------------------------------------------------------- pipes

PIPE = "lmhmmddl"
CONDUIT = "ldmddl"
TUBE = "lmhmmmmddl"


def slice_of(tones, letters, upright=False):
    """One square of the length of a pipe or a bar, the game stretches it."""
    size = len(letters)
    s = Sprite(size, 1) if upright else Sprite(1, size)
    for i, letter in enumerate(letters):
        s.dot(i if upright else 0, 0 if upright else i, tones[letter])
    return s


def turned(s):
    """The same part standing up: what was its top is now its left side."""
    result = Sprite(s.h, s.w)
    result.image = s.image.transpose(Image.Transpose.TRANSPOSE)
    return result


def flange():
    s = Sprite(4, 12)
    s.rect(0, 0, 4, 12, STEEL["l"])
    s.rect(1, 1, 2, 10, STEEL["m"])
    s.rect(1, 1, 2, 2, STEEL["h"])
    s.rect(1, 8, 2, 3, STEEL["d"])
    return s


def band():
    """A ring of tape that tells one pipe from another."""
    s = Sprite(3, 8)
    s.stamp(0, 0, "lll\nhhm\nhhm\nmmm\nmmm\nddd\nddd\nlll", COPPER)
    return s


def pump():
    """A plain casting with the gland of the cable on its top."""
    s = Sprite(32, 30)
    s.rows(16, 6, (10, 11, 12, 13, 13, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 13, 13, 12, 11, 10, 8), STEEL, 16)
    s.line(STEEL["l"])
    s.rect(6, 6, 20, 1, STEEL["h"])
    s.rect(5, 7, 2, 1, STEEL["h"])
    # The shade does not begin at one height all along.
    s.rect(4, 21, 10, 1, STEEL["d"])
    # Knocked off by whoever carried it.
    for x, y in ((3, 9), (28, 20), (27, 21), (28, 21)):
        s.dot(x, y, STEEL["h"])
    s.rect(12, 0, 8, 6, STEEL["l"])
    s.rect(13, 0, 6, 5, STEEL["d"])
    s.rect(13, 3, 6, 1, STEEL["m"])
    arrow(s, 7, 12)
    return s


def gear_pump():
    """The casting of a pump with two rotors, one over the other, so it has a waist."""
    s = Sprite(32, 40)
    half = (7, 9, 10, 11, 12, 12, 13, 13, 13, 13, 13, 13, 12, 12, 12, 11, 11, 11)
    s.rows(16, 2, half + half[::-1], STEEL, 30)
    s.line(STEEL["l"])
    s.rect(9, 2, 14, 1, STEEL["h"])
    s.rect(7, 3, 3, 1, STEEL["h"])
    s.rect(5, 31, 12, 1, STEEL["d"])
    # The covers of the shafts.
    for y in (6, 26):
        s.stamp(12, y, "..dddd..\n.dmmmmd.\ndmmmmmmd\ndmmllmmd\ndmmllmmd\ndmmmmmmd\n.dmmmmd.\n..dddd..", STEEL)
    for x, y in ((27, 9), (27, 10), (5, 29)):
        s.dot(x, y, STEEL["h"])
    s.rect(12, 0, 8, 2, STEEL["l"])
    s.rect(13, 0, 6, 1, STEEL["d"])
    arrow(s, 7, 16)
    return s


def tee(up):
    """The casting where a side pipe joins the main one."""
    s = Sprite(20, 20)
    s.rows(10, 3, (6, 7, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 7, 6), STEEL, 10)
    s.rect(5, 1 if up else 16, 10, 3, STEEL["m" if up else "d"])
    s.line(STEEL["l"])
    if up:
        s.rect(5, 1, 10, 1, STEEL["h"])
    else:
        s.rect(4, 3, 12, 1, STEEL["h"])
    s.dot(3, 5, STEEL["h"])
    s.dot(17, 11, STEEL["h"])
    return s


def strainer(up):
    """A wide body with a window over the gauze."""
    s = Sprite(26, 22)
    s.rows(13, 3, (11, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 11), STEEL, 13)
    s.rect(8, 1 if up else 18, 10, 3, STEEL["m" if up else "d"])
    s.line(STEEL["l"])
    s.rect(2, 3, 22, 1, STEEL["h"])
    if up:
        s.rect(8, 1, 10, 1, STEEL["h"])
    s.rect(5, 6, 16, 9, STEEL["l"])
    for y in range(7):
        for x in range(14):
            s.dot(6 + x, 7 + y, STEEL["m"] if x % 3 == 2 else SLOT)
    s.rect(5, 15, 16, 1, STEEL["h"])
    return s


def valve():
    """The body of a valve between two flanges, with the seat of its spring on top."""
    s = Sprite(48, 46)
    s.rows(24, 21, (9, 11, 13, 14, 15, 16, 17, 17, 18, 18, 18, 18, 18, 18, 18, 17, 17, 16, 15, 14, 12, 10), STEEL, 16)
    s.line(STEEL["l"])
    s.rect(14, 22, 20, 1, STEEL["h"])
    s.rect(9, 36, 14, 1, STEEL["d"])
    s.dot(9, 26, STEEL["h"])
    s.dot(39, 35, STEEL["h"])
    for x in (2, 42):
        s.rect(x, 24, 4, 16, STEEL["l"])
        s.rect(x + 1, 25, 2, 14, STEEL["m"])
        s.rect(x + 1, 25, 2, 2, STEEL["h"])
        s.rect(x + 1, 35, 2, 4, STEEL["d"])
    s.box(14, 18, 20, 4, STEEL)
    arrow(s, 15, 27)
    return s


def cap():
    """The cap over that spring, it is what moves."""
    s = Sprite(20, 6)
    s.box(0, 0, 20, 6, COPPER)
    s.rect(4, 2, 2, 1, COPPER["h"])
    return s


def spring_turn():
    s = Sprite(14, 2)
    s.rect(0, 0, 14, 2, STEEL["l"])
    s.rect(1, 0, 12, 1, STEEL["h"])
    return s


# ---------------------------------------------------------------- the canister

def tank_box():
    """A lying cylinder, a word goes over it."""
    s = Sprite(40, 22)
    s.rows(20, 1, (16, 18, 18, 19, 19, 19, 19, 19, 19, 19, 19, 19, 19, 19, 19, 19, 19, 18, 18, 16), STEEL, 16)
    s.line(STEEL["l"])
    s.rect(4, 1, 32, 1, STEEL["h"])
    s.rect(3, 2, 3, 1, STEEL["h"])
    s.rect(2, 16, 9, 1, STEEL["d"])
    s.dot(37, 14, STEEL["h"])
    s.dot(37, 15, STEEL["h"])
    return s


def reducer():
    s = Sprite(46, 18)
    for x in (0, 42):
        s.box(x, 3, 4, 12, COPPER, 3)
    s.box(3, 0, 40, 18, COPPER, 3)
    s.rect(4, 14, 11, 1, COPPER["m"])
    return s


def ring(s, cx, cy, outer, inner, tones):
    """A ring: light on its upper edge, dark on the lower one, plain between."""
    inside = lambda x, y: inner * inner < (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2 <= outer * outer
    for y in range(s.h):
        for x in range(s.w):
            if inside(x, y):
                s.dot(x, y, tones["h" if y < cy and not inside(x, y - 1) else "d" if not inside(x, y + 1) else "m"])


def handwheel(turned_by_half):
    s = Sprite(24, 24)
    for i in range(24):
        for j in range(24):
            x, y = i - 12, j - 12
            straight = x in (-1, 0) or y in (-1, 0)
            slanted = abs(x - y) <= 1 or abs(x + y + 1) <= 1
            if (x + 0.5) ** 2 + (y + 0.5) ** 2 < 70 and (slanted if turned_by_half else straight):
                s.dot(i, j, RED["m"])
    ring(s, 12, 12, 11, 8, RED)
    s.line(RED["l"])
    s.rect(9, 9, 6, 6, STEEL["l"])
    s.rect(10, 10, 4, 4, STEEL["m"])
    s.rect(10, 10, 4, 1, STEEL["h"])
    return s


def selector_valve(up):
    """A valve with two ways out and a pointer that lies along the open one."""
    s = Sprite(30, 30)
    s.rows(9, 8, (4, 6, 7, 7, 8, 8, 8, 8, 8, 8, 7, 7, 6, 4), STEEL, 10)
    s.line(STEEL["l"])
    s.rect(6, 8, 6, 1, STEEL["h"])
    pointer = Sprite(30, 30)
    for y in range(30):
        for x in range(30):
            a, b = x - 9, (14 - y if up else y - 15)
            if 0 <= a + b <= 24 and abs(a - b) <= 1:
                pointer.dot(x, y, PAINT if a + b > 17 else STEEL["h"])
    pointer.line(STEEL["l"])
    s.lay(pointer)
    return s


def elbow():
    s = Sprite(14, 14)
    s.rows(7, 1, (6,) * 12, STEEL, 9)
    s.rect(11, 12, 2, 1, CLEAR)
    s.rect(12, 11, 1, 1, CLEAR)
    s.line(STEEL["l"])
    s.rect(1, 1, 12, 1, STEEL["h"])
    return s


def union_nut():
    s = Sprite(16, 9)
    s.box(0, 0, 16, 9, COPPER, 2)
    s.rect(5, 1, 1, 7, COPPER["l"])
    s.rect(10, 1, 1, 7, COPPER["l"])
    return s


def plug():
    s = Sprite(14, 6)
    s.box(0, 0, 14, 6, STEEL)
    return s


def diffuser():
    """A mouth that lets the gas out into the room."""
    s = Sprite(18, 22)
    for x in range(8):
        half = 4 + (x + 1) // 2 * 1
        s.rect(x, 11 - half, 1, half * 2, STEEL["m"])
        s.rect(x, 11 + half - 3, 1, 3, STEEL["d"])
    s.line(STEEL["l"])
    s.rect(0, 8, 1, 6, STEEL["m"])
    s.box(7, 0, 11, 22, STEEL, 2)
    for y in (4, 8, 12, 16):
        s.rect(9, y, 7, 2, SLOT)
    return s


# ---------------------------------------------------------------- the busbar

BAR = "lhmmmmdl"


def lug(live):
    """The end of a bar, bolted to the cable."""
    tones = COPPER if live else COLD
    s = Sprite(14, 16)
    s.box(0, 0, 14, 16, tones, 2)
    s.rect(4, 5, 6, 6, STEEL["l"])
    s.rect(4, 5, 5, 5, STEEL["m"])
    s.rect(4, 5, 5, 1, STEEL["h"])
    return s


def insulator():
    """A ceramic post under a bar."""
    s = Sprite(13, 9)
    s.stamp(0, 0, """
...lmmmmdl...
.lhhmmmmmddl.
.lhmmmmmmddl.
..lddddddll..
.lhhmmmmmddl.
.lhmmmmmmddl.
..lddddddll..
...lmmmmdl...
..lllllllll..
""", CERAMIC)
    return s


KNIFE_FRAMES = 3


def bus_knife(frame, live):
    """
    A knife switch in a busbar, seen from the side. The blade lies in the jaw, is on its way, or stands at half a right
    angle.
    """
    tones = COPPER if live else COLD
    s = Sprite(56, 52)
    s.rect(1, 49, 54, 3, CASE["l"])
    s.rect(2, 49, 52, 1, CASE["h"])
    for x, w in ((0, 4), (52, 4)):
        for i, letter in enumerate(BAR):
            s.rect(x, 34 + i, w, 1, tones[letter])
    # The jaw with a gap for the blade.
    s.box(2, 30, 10, 19, tones, 3)
    s.rect(6, 30, 2, 12, SLOT)

    blade = Sprite(56, 52)
    handle = Sprite(56, 52)
    if frame == 0:
        blade.rect(5, 37, 42, 3, STEEL["m"])
        blade.rect(5, 37, 42, 1, STEEL["h"])
        handle.stamp(16, 20, """
.hhhhhhh.
hhmmmmmmd
hmmmmmmmd
hmmwmmmmd
hmmwmmmmd
hmmwmmmmd
hmmmmmmmd
hmmmmmmmd
hmmmmmmmd
hmmmmmmmd
hmmmmmmmd
hmmmmmmmd
mdddddddd
.ddddddd.
""", RED)
        blade.rect(18, 34, 5, 4, STEEL["d"])
    else:
        for y in range(52):
            for x in range(56):
                a, b = 48 - x, 38 - y
                if frame == 2:
                    over, along, end = b - a, a + b, 56
                    wide, light = 2, 1
                    # The handle stands square to the blade.
                    i, j = x - 30, y - 20
                    out, side = i - j, i + j
                    neck, foot, top, thick = 1, 6, 24, 5
                else:
                    over, along, end = 2 * b - a, 2 * a + b, 90
                    wide, light = 3, 2
                    i, j = x - 25, y - 26
                    out, side = i - 2 * j, 2 * i + j
                    neck, foot, top, thick = 2, 9, 38, 8
                if 0 <= along <= end and abs(over) <= wide:
                    blade.dot(x, y, STEEL["h" if over >= light else "m"])
                if neck < out <= foot and abs(side) <= thick - 2:
                    blade.dot(x, y, STEEL["d"])
                corner = abs(side) >= thick - (2 if frame == 1 else 1) and (out <= foot + 1 or out >= top - 1)
                if foot < out <= top and abs(side) <= thick and not corner:
                    lit = side <= 2 - thick or out >= top - 1
                    handle.dot(x, y, RED["h" if lit else "d" if side >= thick - 2 else "m"])
        for x, y in ((35, 11), (34, 12)) if frame == 2 else ((28, 16), (28, 17)):
            handle.dot(x, y, RED["w"])
    blade.line(STEEL["l"])
    handle.line(RED["l"])
    s.lay(blade)
    s.lay(handle)

    s.box(42, 31, 12, 18, tones, 3)
    s.rect(46, 36, 4, 4, STEEL["l"])
    s.rect(46, 36, 3, 3, STEEL["h"])
    return s


def flow_dial():
    """The rim of the round pointer on the branch to the battery."""
    s = Sprite(24, 24)
    for y in range(24):
        for x in range(24):
            if (x - 11.5) ** 2 + (y - 11.5) ** 2 <= 81:
                s.dot(x, y, SLOT)
    ring(s, 12, 12, 11, 8.6, STEEL)
    s.line(STEEL["l"])
    return s


# ---------------------------------------------------------------- the coil

def coil_turn(live):
    """One turn of a thick winding. Two cloth tapes hold the whole of it together."""
    tones = COPPER if live else COLD
    s = Sprite(68, 7)
    for y, letter in enumerate("mhmmdd"):
        inset = 1 if y in (0, 5) else 0
        s.rect(inset, y, 68 - inset * 2, 1, tones[letter])
        s.rect(inset, y, 2, 1, tones["d"])
        s.rect(66 - inset, y, 2, 1, tones["d"])
    s.rect(1, 6, 66, 1, tones["l"])
    # A tape lies over the turns, it only sinks a little between them and does not care for the current.
    for x in (12, 50):
        s.rect(x, 0, 6, 7, CLOTH["l"])
        s.rect(x + 1, 0, 4, 7, CLOTH["m"])
        s.rect(x + 1, 1, 4, 1, CLOTH["h"])
        s.rect(x + 1, 6, 4, 1, CLOTH["d"])
    return s


def coil_section(live):
    """The cut end of a turn of the outer winding."""
    s = Sprite(8, 7)
    s.box(0, 0, 8, 7, COPPER if live else COLD)
    return s


def coil_flange(top):
    """The end plate that clamps a winding."""
    s = Sprite(94, 9)
    s.rect(11, 6 if top else 0, 72, 3, STEEL["l"])
    s.rect(12, 6 if top else 1, 70, 2 if top else 1, STEEL["d"])
    y = 0 if top else 2
    s.box(0, y, 94, 7, STEEL, 2)
    for x in (7, 45, 83):
        s.rect(x, y + 2, 4, 3, STEEL["l"])
        s.rect(x, y + 2, 3, 2, STEEL["h"])
    return s


# ---------------------------------------------------------------- the jar

def magnet():
    """A magnet: wire between two pole pieces."""
    s = Sprite(48, 14)
    for x in range(8, 40):
        s.rect(x, 1, 1, 12, COPPER["hmml"[x % 4]])
        s.rect(x, 10, 1, 3, COPPER["mddl"[x % 4]])
    s.rect(4, 0, 40, 1, COPPER["l"])
    s.rect(4, 13, 40, 1, COPPER["l"])
    for x in (0, 40):
        s.box(x, 0, 8, 14, STEEL, 3)
    return s


def jar():
    """A glass vessel between two lids. The middle is clear, the game draws the fuel behind it."""
    s = Sprite(34, 52)
    for x in (3, 29):
        s.rect(x, 7, 2, 38, STEEL["l"])
    s.rect(3, 7, 1, 38, STEEL["m"])
    s.rect(30, 7, 1, 38, STEEL["d"])
    s.rect(8, 9, 1, 34, (222, 230, 232, 60))
    s.rect(9, 9, 1, 9, (222, 230, 232, 60))
    for y in (18, 31):
        s.box(2, y, 30, 4, STEEL, 0)
    for y in (0, 44):
        s.box(0, y, 34, 8, STEEL, 2)
    s.rect(5, 2, 6, 1, STEEL["h"])
    return s


def fluid():
    """What is in the jar, stretched up to its level."""
    s = Sprite(24, 1)
    s.rect(0, 0, 24, 1, FLUID["m"])
    s.rect(4, 0, 3, 1, FLUID["h"])
    s.rect(0, 0, 1, 1, FLUID["d"])
    s.rect(18, 0, 6, 1, FLUID["d"])
    return s


def latch():
    s = Sprite(12, 9)
    s.box(0, 0, 12, 9, RED, 2)
    s.rect(3, 3, 2, 1, RED["w"])
    return s


# ---------------------------------------------------------------- odds and ends

def slide_track():
    """The slot a handle is thrown along. The paint is gone at both ends of its way."""
    s = Sprite(62, 18)
    s.box(0, 0, 62, 18, CASE, 2)
    s.rect(7, 6, 48, 6, SLOT)
    s.rect(7, 12, 48, 1, CASE["h"])
    s.rect(9, 9, 44, 1, STEEL["d"])
    s.rect(11, 5, 5, 1, CASE["h"])
    s.rect(47, 5, 4, 1, CASE["h"])
    return s


def slide_grip(hovered):
    s = Sprite(16, 22)
    s.rect(1, 0, 14, 22, RED["l"])
    s.rect(0, 1, 16, 20, RED["l"])
    s.rect(1, 1, 14, 20, RED["h" if hovered else "m"])
    s.rect(1, 1, 14, 2, RED["w" if hovered else "h"])
    s.rect(1, 3, 1, 15, RED["w" if hovered else "h"])
    s.rect(1, 18, 14, 3, RED["d"])
    s.rect(14, 3, 1, 15, RED["d"])
    for x in (5, 10):
        s.rect(x, 5, 1, 11, RED["d"])
    s.rect(7, 6, 1, 3, RED["w"])
    return s


def pin():
    s = Sprite(6, 20)
    s.box(0, 0, 6, 5, STEEL)
    s.rect(1, 4, 4, 16, STEEL["l"])
    s.rect(2, 5, 2, 14, STEEL["m"])
    s.rect(2, 5, 1, 14, STEEL["h"])
    return s


def weight():
    """A test weight with an eye for the spring."""
    s = Sprite(26, 24)
    s.rect(10, 1, 6, 6, STEEL["m"])
    s.rect(10, 1, 6, 1, STEEL["h"])
    s.rect(12, 3, 2, 3, CLEAR)
    s.rows(13, 7, (5, 5, 6, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 12, 12), STEEL, 12)
    s.line(STEEL["l"])
    s.rect(8, 7, 10, 1, STEEL["h"])
    for x, y in ((6, 10), (5, 11), (5, 12), (4, 13), (4, 14)):
        s.rect(x, y, 2, 1, STEEL["h"])
    s.rect(2, 19, 11, 1, STEEL["m"])
    return s


def beam():
    """What the spring hangs from."""
    s = Sprite(38, 9)
    s.box(0, 0, 38, 6, STEEL)
    s.rect(16, 5, 6, 4, STEEL["l"])
    s.rect(17, 5, 4, 3, STEEL["d"])
    return s


def fuse():
    """A ceramic insert between two clamps, its rating goes over it."""
    s = Sprite(62, 18)
    s.rect(6, 1, 50, 16, CERAMIC["l"])
    s.rect(7, 2, 48, 14, CERAMIC["h"])
    s.rect(7, 13, 48, 3, CERAMIC["m"])
    s.rect(20, 13, 9, 1, CERAMIC["h"])
    for x in (0, 52):
        s.box(x, 0, 10, 18, COPPER, 2)
        s.rect(x + 3, 6, 4, 4, STEEL["l"])
        s.rect(x + 3, 6, 3, 3, STEEL["h"])
    return s


def lamp_socket():
    """A ring that a signal lamp is screwed into."""
    s = Sprite(18, 18)
    s.rect(4, 4, 10, 10, SLOT)
    ring(s, 9, 9, 8, 5.2, STEEL)
    s.line(STEEL["l"])
    return s


def starter_ring():
    """The collar of a starter button."""
    s = Sprite(38, 38)
    ring(s, 19, 19, 16, 0, dict.fromkeys("hmd", SLOT))
    ring(s, 19, 19, 18, 14, STEEL)
    s.line(STEEL["l"])
    s.rect(9, 6, 3, 1, STEEL["h"])
    return s


def starter_button():
    s = Sprite(26, 26)
    ring(s, 13, 13, 12, 0, CASE)
    s.line(CASE["l"])
    # Dished by thumbs.
    s.rect(9, 9, 8, 1, CASE["d"])
    s.rect(8, 10, 1, 6, CASE["d"])
    s.rect(9, 16, 8, 1, CASE["h"])
    return s


def coupling(hose):
    """Where the hose of a mask goes: an open thread, or the hose held by its nut."""
    s = Sprite(40, 24)
    if hose:
        for y in range(14, 24):
            wide = y % 3 == 0
            s.rect(12 if wide else 13, y, 16 if wide else 14, 1, CASE["l"])
            s.rect(13 if wide else 14, y, 14 if wide else 12, 1, CASE["h" if wide else "d"])
        s.box(9, 5, 22, 10, COPPER, 2)
        s.rect(16, 6, 1, 8, COPPER["l"])
        s.rect(23, 6, 1, 8, COPPER["l"])
    else:
        s.box(12, 4, 16, 10, COPPER, 0)
        for y in (7, 9, 11):
            s.rect(12, y, 16, 1, COPPER["l"])
        s.rect(15, 12, 10, 2, SLOT)
    s.box(6, 0, 28, 6, STEEL)
    return s


def parts():
    """All of them by the names of their files."""
    result = {
        "breaker_on": breaker(True),
        "breaker_off": breaker(False),
        "hasp": hasp(),
        "pipe": slice_of(STEEL, PIPE),
        "pipe_up": slice_of(STEEL, PIPE, True),
        "conduit": slice_of(STEEL, CONDUIT, True),
        "tube": slice_of(COPPER, TUBE, True),
        "pipe_flange": flange(),
        "pipe_flange_up": turned(flange()),
        "pipe_band": band(),
        "pipe_band_up": turned(band()),
        "pump": pump(),
        "gear_pump": gear_pump(),
        "tee_up": tee(True),
        "tee_down": tee(False),
        "strainer_up": strainer(True),
        "strainer_down": strainer(False),
        "valve": valve(),
        "valve_cap": cap(),
        "spring_turn": spring_turn(),
        "tank_box": tank_box(),
        "reducer": reducer(),
        "handwheel": handwheel(False),
        "handwheel_open": handwheel(True),
        "selector_up": selector_valve(True),
        "selector_down": selector_valve(False),
        "elbow": elbow(),
        "union_nut": union_nut(),
        "pipe_plug": plug(),
        "diffuser": diffuser(),
        "insulator": insulator(),
        "flow_dial": flow_dial(),
        "coil_flange_top": coil_flange(True),
        "coil_flange_bottom": coil_flange(False),
        "magnet": magnet(),
        "jar": jar(),
        "jar_fluid": fluid(),
        "latch": latch(),
        "slide_track": slide_track(),
        "slide_grip": slide_grip(False),
        "slide_grip_hover": slide_grip(True),
        "pin": pin(),
        "weight": weight(),
        "beam": beam(),
        "fuse": fuse(),
        "lamp_socket": lamp_socket(),
        "starter_ring": starter_ring(),
        "starter_button": starter_button(),
        "coupling": coupling(False),
        "coupling_hose": coupling(True),
    }
    for live in (True, False):
        state, tones = ("live", COPPER) if live else ("dead", COLD)
        result[f"busbar_{state}"] = slice_of(tones, BAR)
        result[f"busbar_up_{state}"] = slice_of(tones, BAR, True)
        result[f"lug_{state}"] = lug(live)
        result[f"coil_turn_{state}"] = coil_turn(live)
        result[f"coil_section_{state}"] = coil_section(live)
        for i in range(KNIFE_FRAMES):
            result[f"bus_knife_{state}_{i}"] = bus_knife(i, live)
    return {name: part.image for name, part in result.items()}
