"""CGA memory -> picture, for looking at the reference runner's frames (testing only)."""
from PIL import Image, ImageDraw, ImageFont

RGBI = [(0, 0, 0), (0, 0, 0xAA), (0, 0xAA, 0), (0, 0xAA, 0xAA), (0xAA, 0, 0), (0xAA, 0, 0xAA), (0xAA, 0x55, 0),
        (0xAA, 0xAA, 0xAA), (0x55, 0x55, 0x55), (0x55, 0x55, 0xFF), (0x55, 0xFF, 0x55), (0x55, 0xFF, 0xFF),
        (0xFF, 0x55, 0x55), (0xFF, 0x55, 0xFF), (0xFF, 0xFF, 0x55), (0xFF, 0xFF, 0xFF)]


def palette320(mode_reg, color_reg):
    bg = color_reg & 0x0F
    hi = 8 if color_reg & 0x10 else 0
    if mode_reg & 0x04:                     # B/W bit (mode 5): cyan, red, white
        cols = [3, 4, 7]
    elif color_reg & 0x20:
        cols = [3, 5, 7]
    else:
        cols = [2, 4, 6]
    return [RGBI[bg]] + [RGBI[c + hi] for c in cols]


_font = None


def font():
    global _font
    if _font is None:
        try:
            from font8 import GLYPHS
            _font = GLYPHS
        except ImportError:
            _font = False
    return _font


def render(vram, video_mode, mode_reg, color_reg):
    if mode_reg & 0x02:                     # graphics
        if mode_reg & 0x10:                 # 640x200 mono
            img = Image.new('RGB', (640, 200))
            px = img.load()
            fg = RGBI[color_reg & 0x0F]
            for y in range(200):
                base = (y & 1) * 0x2000 + (y >> 1) * 80
                for xb in range(80):
                    b = vram[base + xb]
                    for k in range(8):
                        px[xb * 8 + k, y] = fg if b & (0x80 >> k) else (0, 0, 0)
            return img
        pal = palette320(mode_reg, color_reg)
        img = Image.new('RGB', (320, 200))
        px = img.load()
        for y in range(200):
            base = (y & 1) * 0x2000 + (y >> 1) * 80
            for xb in range(80):
                b = vram[base + xb]
                for k in range(4):
                    px[xb * 4 + k, y] = pal[(b >> (6 - 2 * k)) & 3]
        return img
    cols = 80 if mode_reg & 0x01 else 40
    img = Image.new('RGB', (cols * 8, 200))
    px = img.load()
    glyphs = font()
    draw = ImageDraw.Draw(img)
    pil_font = ImageFont.load_default() if not glyphs else None
    for row in range(25):
        for col in range(cols):
            a = (row * cols + col) * 2
            ch, at = vram[a], vram[a + 1]
            fg, bg = RGBI[at & 0x0F], RGBI[(at >> 4) & (0x07 if mode_reg & 0x20 else 0x0F)]
            for y in range(8):
                for x in range(8):
                    px[col * 8 + x, row * 8 + y] = bg
            if glyphs:
                g = glyphs[ch]
                for y in range(8):
                    for x in range(8):
                        if g[y] & (0x80 >> x):
                            px[col * 8 + x, row * 8 + y] = fg
            elif 32 < ch < 127:
                draw.text((col * 8 + 1, row * 8 - 2), chr(ch), fill=fg, font=pil_font)
    return img
