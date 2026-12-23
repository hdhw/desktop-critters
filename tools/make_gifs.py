"""Draws the README GIFs straight from the pet's own drawing code, without capturing the screen."""
import importlib.machinery
import importlib.util
import math
import sys
from pathlib import Path
from types import SimpleNamespace

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).parent.parent
sys.path.insert(0, str(ROOT))
loader = importlib.machinery.SourceFileLoader("pet", str(ROOT / "pet.pyw"))
pet = importlib.util.module_from_spec(importlib.util.spec_from_loader("pet", loader))
loader.exec_module(pet)

BACK = "#fff6fb"
FONT = ImageFont.truetype("segoeuib.ttf", 14)
PX, W, H = 5, 220, 190
FPS = 15


class PaperCanvas:
    """The few Tk canvas calls that draw() uses, painted onto an image."""

    def delete(self, _):
        self.image = Image.new("RGB", (W, H), BACK)
        self.pen = ImageDraw.Draw(self.image)

    def create_rectangle(self, left, top, right, bottom, fill, width):
        if right > left and bottom > top:
            self.pen.rectangle((left, top, right - 1, bottom - 1), fill=fill)

    def create_text(self, x, y, text, fill, **_):
        self.label = (x, y, text, fill)

    def bbox(self, _):
        x, y, text, _ = self.label
        return self.pen.textbbox((x, y), text, font=FONT, anchor="mm")

    def create_polygon(self, corners, fill, outline, width, **_):
        xs, ys = zip(*corners)
        self.pen.rounded_rectangle((min(xs), min(ys), max(xs), max(ys)), 9, fill=fill, outline=outline, width=width)
        x, y, text, color = self.label
        self.pen.text((x, y), text, font=FONT, fill=color, anchor="mm")

    def tag_lower(self, *_):
        pass


def frame(name, now, asleep=False, walking=False, hop=None, **state):
    critter = pet.Pet.__new__(pet.Pet)
    defaults = dict(px=PX, w=W, h=H, canvas=PaperCanvas(), choice=name, chat=SimpleNamespace(busy=False), drawn=None, flip=False, falling=False,
                    grab=None, dragged=False, landed=-9, speed=0, drift=0, thrown=False, scared_at=None, love_start=-9, blink_at=9e9, text="", text_until=0)
    critter.__dict__.update(defaults, **state)
    critter.draw(now, asleep, walking, hop)
    return critter.canvas.image


def save(name, frames):
    palette = frames[len(frames) // 2].quantize(128)
    frames = [f.quantize(palette=palette, dither=Image.Dither.NONE) for f in frames]
    frames[0].save(ROOT / "docs" / name, save_all=True, append_images=frames[1:], duration=1000 // FPS, loop=0, optimize=True)


def grid(cells, columns, height):
    sheet = Image.new("RGB", (W * columns, height * math.ceil(len(cells) / columns)), BACK)
    pen = ImageDraw.Draw(sheet)
    for i, (label, image) in enumerate(cells):
        x, y = i % columns * W, i // columns * height
        sheet.paste(image.crop((0, H - height + 30, W, H)), (x, y))
        pen.text((x + W // 2, y + height - 15), label, font=FONT, fill="#4a3f6b", anchor="mm")
    return sheet


def everyone(i):
    now = 100 + i / FPS
    return grid([(name, frame(name, now, walking=i >= 30, blink_at=now - 1 if (i + n * 4) % 45 < 3 else 9e9))
                 for n, name in enumerate(pet.CRITTERS)], 5, 140)


def tricks(i):
    now = 100 + i / FPS
    return grid([
        ("walks", frame("Nugget", now, walking=True)),
        ("jumps", frame("Lily", now, hop=now % 0.9)),
        ("loves pets", frame("Bun", now, love_start=now - i % 21 / FPS, text="prrrr", text_until=9e9)),
        ("falls", frame("Bit", now, falling=True, speed=2000)),
        ("naps", frame("Truffle", now, asleep=True)),
    ], 5, 200)


def throw():
    width, height, frames = 900, 360, []
    x, y, floor, drift, speed, landed = 0, height - H, height - H, 1500, -1350, -9
    for i in range(60):
        now = 100 + i / FPS
        flying = i >= 10 and (y < floor or speed)
        if flying:
            for _ in range(4):
                step = 1 / FPS / 4
                speed += 600 * PX * step
                x, y = x + drift * step, y + speed * step
                if not 0 <= x <= width - W:
                    x, drift = max(0, min(width - W, x)), drift * -0.6
                if y >= floor and speed > 0:
                    y, landed, drift = floor, now, drift * 0.4
                    speed = speed * -0.35 if speed > 700 else 0
                    if not speed:
                        break
        scene = Image.new("RGB", (width, height), BACK)
        talk = dict(text="AGAIN AGAIN", text_until=9e9) if i > 10 and not flying else {}
        scene.paste(frame("Boba", now, falling=bool(flying), thrown=True, drift=drift, speed=speed, landed=landed, **talk), (round(x), round(y)))
        frames.append(scene)
    return frames


(ROOT / "docs").mkdir(exist_ok=True)
save("critters.gif", [everyone(i) for i in range(45)])
save("tricks.gif", [tricks(i) for i in range(42)])
save("throw.gif", throw())
