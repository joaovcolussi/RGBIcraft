"""Gera o ícone do RGBIcraft (quadrado arredondado em gradiente com um raio)."""
from PIL import Image, ImageDraw, ImageFilter
import math
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "src", "RGBIcraft", "Resources", "app.ico")

SIZE = 1024


def lerp(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def gradient(size, c1, c2):
    img = Image.new("RGB", (size, size))
    px = img.load()
    for y in range(size):
        for x in range(size):
            t = (x + y) / (2 * (size - 1))
            px[x, y] = lerp(c1, c2, t)
    return img


def rounded_mask(size, radius):
    mask = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(mask)
    d.rounded_rectangle((0, 0, size - 1, size - 1), radius=radius, fill=255)
    return mask


def bolt_points(cx, cy, s):
    # Raio estilizado, proporções desenhadas em uma grade 100x100.
    pts = [
        (57, 4), (20, 56), (45, 56), (36, 96),
        (80, 40), (54, 40), (72, 4),
    ]
    return [(cx + (x - 50) * s, cy + (y - 50) * s) for x, y in pts]


def make_icon():
    base = gradient(SIZE, (124, 92, 255), (34, 211, 238)).convert("RGBA")
    # Brilho suave no canto superior esquerdo.
    glow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((-260, -340, 720, 520), fill=(255, 255, 255, 58))
    glow = glow.filter(ImageFilter.GaussianBlur(140))
    base = Image.alpha_composite(base, glow)

    # Faixa diagonal sutil de "vidro".
    sheen = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheen)
    sd.polygon([(120, -80), (520, -80), (-80, 860), (-80, 460)], fill=(255, 255, 255, 22))
    sheen = sheen.filter(ImageFilter.GaussianBlur(24))
    base = Image.alpha_composite(base, sheen)

    mask = rounded_mask(SIZE, 232)

    # Sombra do raio.
    shadow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    shd = ImageDraw.Draw(shadow)
    pts = bolt_points(524, 532, 6.6)
    shd.polygon(pts, fill=(8, 10, 30, 135))
    shadow = shadow.filter(ImageFilter.GaussianBlur(22))

    # Raio branco.
    bolt = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    bd = ImageDraw.Draw(bolt)
    pts = bolt_points(512, 512, 6.6)
    bd.polygon(pts, fill=(255, 255, 255, 255))
    # Borda interna suave para dar volume.
    inner = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    idr = ImageDraw.Draw(inner)
    idr.polygon(pts, outline=(255, 255, 255, 255), width=18)
    inner = inner.filter(ImageFilter.GaussianBlur(10))

    content = Image.alpha_composite(shadow, bolt)
    content = Image.alpha_composite(content, inner)
    base = Image.alpha_composite(base, content)

    # Borda interna clara.
    edge = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    ed = ImageDraw.Draw(edge)
    ed.rounded_rectangle((10, 10, SIZE - 11, SIZE - 11), radius=224, outline=(255, 255, 255, 70), width=12)
    base = Image.alpha_composite(base, edge)

    icon = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    icon.paste(base, (0, 0), mask)

    sizes = [256, 128, 64, 48, 32, 24, 16]
    frames = []
    for s in sizes:
        frames.append(icon.resize((s, s), Image.Resampling.LANCZOS))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    frames[0].save(OUT, format="ICO", sizes=[(s, s) for s in sizes], append_images=frames[1:])

    # Prévia PNG para documentação.
    preview = os.path.join(ROOT, "docs", "icon-preview.png")
    os.makedirs(os.path.dirname(preview), exist_ok=True)
    frames[0].save(preview)
    print("Ícone gerado:", OUT)


if __name__ == "__main__":
    make_icon()
