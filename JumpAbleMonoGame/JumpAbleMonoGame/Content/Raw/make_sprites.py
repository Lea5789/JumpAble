"""Erzeugt die PNGs in Content/ aus den Originalbildern in Content/Raw/.
Aufruf (einmalig, nach Änderung der Originale): pip install pillow; python make_sprites.py
Die ausgegebenen Zahlen (Grasoberkante) stehen als Konstanten in Game1.cs.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

RAW = Path(__file__).parent
OUT = RAW.parent


def load(name):
    return Image.open(RAW / name).convert("RGBA")


def trim(im):
    return im.crop(im.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox())


def surface_y(im):
    """Erste Zeile, die zu 90 % deckend ist = Oberkante des Grases (darüber nur Halme)."""
    a = im.getchannel("A").load()
    for y in range(im.height):
        if sum(a[x, y] > 128 for x in range(im.width)) > im.width * 0.9:
            return y
    return 0


# Hintergrund auf Fenstergröße
load("background.webp").resize((1280, 720), Image.LANCZOS).save(OUT / "Background.png")

# Insel: auf Inhalt zuschneiden, verkleinern
im = trim(load("island.webp"))
im = im.resize((round(im.width * 0.25), round(im.height * 0.25)), Image.LANCZOS)
im.save(OUT / "Island.png")
print("Island.png", im.size, "Grasoberkante y =", surface_y(im))

# Boden aus ground.webp: Grasstreifen (oberste 256 px) und darunter Erde, beide 512×64 (Zweierpotenz für Wrap-Sampling).
# Nahtlos in beide Richtungen:
# - waagrecht: die letzten 48 Spalten in die ersten überblenden (das Original ist nicht kachelbar)
# - senkrecht: Erdkachel beginnt FADE Zeilen unter dem Gras; jede Zeile auf die Helligkeit der obersten reinen Erde
#   angleichen (Original wird nach unten dunkler), letzte FADE Zeilen in die reine Erde über dem Kachelanfang überblenden.
#   Nicht auf die Graskante angleichen: deren Grün würde die Erde orange und fleckig hochrechnen.
# - gemeinsam und mit umliegenden Kopien skalieren, damit das Skalieren keine Randlinien erzeugt
g = trim(load("ground.webp"))
GRASS, FADE, HFADE = 256, 24, 48
W = g.width - HFADE
gp = g.load()


def row_mean(y):
    return sum(sum(gp[x, y][:3]) for x in range(g.width)) / g.width


target = sum(row_mean(y) for y in range(GRASS + FADE, g.height)) / (g.height - GRASS - FADE)  # mittlere Erdhelligkeit
tall = Image.new("RGBA", (g.width, 2 * GRASS))  # Grasstreifen + eine Erdkachel, volle Breite
tp = tall.load()
for y in range(GRASS):
    for x in range(g.width):
        tp[x, y] = gp[x, y]
for i in range(GRASS):
    src, above = GRASS + FADE + i, GRASS + i - (GRASS - FADE)  # above: reine Erde direkt über dem Kachelanfang
    k = target / row_mean(src)
    t = max(0.0, (i - (GRASS - FADE)) / FADE)  # 0 → Erde, 1 → Zeile über dem Kachelanfang
    k2 = target / row_mean(above) if t else 1.0
    for x in range(g.width):
        a, b2 = gp[x, src], gp[x, max(above, 0)]
        tp[x, GRASS + i] = tuple(min(255, round(a[c] * k * (1 - t) + b2[c] * k2 * t)) for c in range(3)) + (255,)
# Rautenflecken der Erde dämpfen: braune Pixel zur gemeinsamen Erdfarbe hin ziehen, Steine (grau) bleiben.
# Gilt auch für die Erde unten im Grasstreifen, sonst ist der Übergang ein heller Streifen.
def is_brown(c):
    return c[0] - c[2] > 50 and c[0] > c[1]


dirt_px = [tp[x, y] for y in range(GRASS, 2 * GRASS) for x in range(g.width) if is_brown(tp[x, y])]
ref = [sum(c[ch] for c in dirt_px) / len(dirt_px) for ch in range(3)]
for y in range(2 * GRASS):
    row = [tp[x, y] for x in range(g.width)]
    brown = [c for c in row if is_brown(c)]
    if len(brown) < 10:
        continue
    m = [sum(c[ch] for c in brown) / len(brown) for ch in range(3)]
    for x, c in enumerate(row):
        if is_brown(c):
            tp[x, y] = tuple(max(0, min(255, round(ref[ch] + (c[ch] - m[ch]) * 0.45))) for ch in range(3)) + (255,)
# waagrecht überblenden
tile = tall.crop((0, 0, W, 2 * GRASS))
tl = tile.load()
for x in range(HFADE):
    t = x / HFADE
    for y in range(2 * GRASS):
        a, b2 = tp[W + x, y], tp[x, y]
        tl[x, y] = tuple(round(a[c] * (1 - t) + b2[c] * t) for c in range(4))
# Je 3 Kopien nebeneinander skalieren und die Mitte ausschneiden (keine Randlinien durch das Skalieren);
# die Erde zusätzlich 3× übereinander, damit ihr oberer Rand an ihren eigenen unteren grenzt
big = Image.new("RGBA", (3 * W, 2 * GRASS))
for i in range(3):
    big.paste(tile, (i * W, 0))
big = big.resize((3 * 512, 128), Image.LANCZOS)
big.crop((512, 0, 1024, 64)).save(OUT / "Grass.png")
dirt_only = tile.crop((0, GRASS, W, 2 * GRASS))
big = Image.new("RGBA", (3 * W, 3 * GRASS))
for i in range(3):
    for j in range(3):
        big.paste(dirt_only, (i * W, j * GRASS))
big.resize((3 * 512, 3 * 64), Image.LANCZOS).crop((512, 64, 1024, 128)).save(OUT / "Dirt.png")
print("Grass.png Grasoberkante y =", surface_y(Image.open(OUT / "Grass.png")))

trim(load("coin.png")).save(OUT / "Coin.png")

# Weicher Bodenschatten (Ellipse, außen ausgeblendet)
shadow = Image.new("L", (64, 16))
ImageDraw.Draw(shadow).ellipse((6, 3, 58, 13), fill=150)
Image.merge("RGBA", (*[Image.new("L", (64, 16))] * 3, shadow.filter(ImageFilter.GaussianBlur(2.5)))).save(OUT / "Shadow.png")


def grid_frames(name, cols, rows, count):
    im = load(name)
    cw, ch = im.width // cols, im.height // rows
    return [im.crop(((i % cols) * cw, (i // cols) * ch, (i % cols + 1) * cw, (i // cols + 1) * ch)) for i in range(count)]


def sheet(frames, cols, dst, scale):
    """Alle Frames gleich groß auf ein Raster; gemeinsamer Ausschnitt je Quelle, damit nichts wackelt."""
    w = max(f.width for f in frames)
    h = max(f.height for f in frames)
    out = Image.new("RGBA", (cols * w, -(-len(frames) // cols) * h))
    for i, f in enumerate(frames):
        out.alpha_composite(f, ((i % cols) * w + (w - f.width) // 2, (i // cols) * h + h - f.height))
    out = out.resize((round(out.width * scale), round(out.height * scale)), Image.LANCZOS)
    out.save(OUT / dst)
    print(dst, out.size, "Frame", round(w * scale), "x", round(h * scale), "Frames", len(frames))


def common_crop(frames, own_y=False):
    """Alle Frames einer Quelle mit derselben Box zuschneiden (Füße bleiben auf einer Linie).
    own_y: senkrecht je Frame zuschneiden, wenn die Vorlage die Sprunghöhe schon eingezeichnet hat."""
    box = None
    for f in frames:
        b = f.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox()
        if b:
            box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    if not own_y:
        return [f.crop(box) for f in frames]
    out = []
    for f in frames:
        b = f.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox()
        out.append(f.crop((box[0], b[1], box[2], b[3])))
    return out


# Katzenritter: Laufen 12 (0-11), Springen 25 (12-36), Gehen 25 (37-61); alle schauen nach rechts
knight = (common_crop(grid_frames("knight_run.png", 5, 3, 12))
          + common_crop(grid_frames("knight_jump.webp", 5, 5, 25), own_y=True)
          + common_crop(grid_frames("knight_walk.webp", 5, 5, 25)))
sheet(knight, 8, "Knight.png", 0.5)

# Wildschwein, Seitenansicht nach rechts (untere Zeile jedes Blocks im Original): Rennen 5 (0-4), Tod 6 (5-10).
# Ohne den Schatten der Vorlage; das Spiel zeichnet einen weichen Schatten direkt unter die Hufe.
boar = load("boar.webp")
top, bottom = 901, 964
ranges = [(63, 133), (139, 209), (214, 286), (293, 363), (370, 440),
          (995, 1065), (1072, 1142), (1156, 1227), (1239, 1310), (1319, 1391), (1401, 1473)]


def no_shadow(im):
    """Grauen Schatten der Vorlage entfernen (Weiß der Hauer bleibt), dann auf Inhalt zuschneiden."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and max(r, g, b) - min(r, g, b) <= 0x18 and 0x58 <= min(r, g, b) and max(r, g, b) <= 0xb8:
                px[x, y] = (0, 0, 0, 0)
    return im


sheet(common_crop([no_shadow(boar.crop((a, top, b, bottom))) for a, b in ranges]), len(ranges), "Boar.png", 1.0)

# Eigene Pixel-Art im Stil der Vorlagen: dunkle Umrisse, Licht von links oben; Hochskalierung ×2 ohne Glätten
INK = (40, 30, 35, 255)


def px_art(w, h, draw_fn, dst, frames=1):
    im = Image.new("RGBA", (w * frames, h))
    for i in range(frames):
        draw_fn(ImageDraw.Draw(im), i * w, i)
    im.resize((im.width * 2, im.height * 2), Image.NEAREST).save(OUT / dst)


def spikes(d, ox, _):
    # eine Stahlspitze pro 16-px-Kachel: links hell, rechts Schatten, Umriss dunkel.
    # 12 hoch: die unteren 4 (×2 = 8 px) stecken im Spiel im Grasband
    for y in range(12):
        hw = 1 + y * 3 // 11
        for x in range(4 - hw, 4 + hw):
            edge = x in (4 - hw, 4 + hw - 1)
            d.point((ox + x, y), fill=INK if edge else (215, 222, 232, 255) if x < 4 else (135, 143, 158, 255))


def stone(d, x0, x1, y0, y1):
    d.rounded_rectangle((x0, y0, x1, y1), 2, fill=(140, 140, 150, 255), outline=INK)
    d.line([(x0 + 2, y0 + 1), (x1 - 3, y0 + 1)], fill=(190, 190, 200, 255))


def checkpoint(d, ox, active):
    # Holzpfahl mit Banner: inaktiv grau unten eingerollt, aktiv grün oben (Stellung ist auch ohne Farbe erkennbar)
    d.rectangle((ox + 3, 3, ox + 5, 37), fill=(139, 90, 43, 255), outline=INK)
    d.line([(ox + 4, 4), (ox + 4, 36)], fill=(190, 130, 70, 255))
    d.ellipse((ox + 2, 0, ox + 6, 4), fill=(240, 190, 40, 255), outline=INK)
    y = 6 if active else 24
    fill, light = ((70, 190, 60, 255), (150, 235, 110, 255)) if active else ((150, 150, 155, 255), (195, 195, 200, 255))
    d.polygon([(ox + 6, y), (ox + 18, y), (ox + 15, y + 5), (ox + 18, y + 10), (ox + 6, y + 10)], fill=fill, outline=INK)
    d.line([(ox + 7, y + 1), (ox + 16, y + 1)], fill=light)
    stone(d, ox, ox + 10, 35, 39)


def goal(d, ox, wave):
    # Metallmast mit goldener Kugel und wehender Schachbrettflagge
    d.rectangle((ox + 3, 3, ox + 5, 37), fill=(170, 175, 185, 255), outline=INK)
    d.line([(ox + 4, 4), (ox + 4, 36)], fill=(225, 230, 240, 255))
    d.ellipse((ox + 1, 0, ox + 7, 5), fill=(250, 200, 40, 255), outline=INK)
    for col in range(5):
        dy = (col + wave) % 2  # Welle: jede zweite Spalte 1 px tiefer, Phase wechselt
        for row in range(3):
            x, y = ox + 6 + col * 4, 6 + row * 4 + dy
            d.rectangle((x, y, x + 3, y + 3), fill=(245, 245, 245, 255) if (row + col) % 2 == 0 else (30, 30, 35, 255))
    d.line([(ox + 26, 6 + wave % 2), (ox + 26, 18 + wave % 2)], fill=INK)
    d.line([(ox + 6, 6), (ox + 25, 6 + (4 + wave) % 2)], fill=INK)
    stone(d, ox, ox + 12, 35, 39)


px_art(8, 12, spikes, "Spikes.png")                 # 16×24
px_art(20, 40, checkpoint, "Checkpoint.png", 2)     # 2 Frames je 40×80: inaktiv, aktiv
px_art(30, 40, goal, "Goal.png", 2)                 # 2 Frames je 60×80: Wehen
