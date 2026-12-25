# Draws AIZEN's logo: a bold blue A on a deep-navy tile, with an eye where its crossbar would be and a violet arc above the eye for EREN.
# Needs Pillow and NumPy. Writes assets/aizen.ico (256 to 16 pixels) and docs/images/logo.png (512 pixels).
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

N = 1024; C = N / 2
BLUE, BLUE_HI, VIOLET_HI = (87, 173, 237), (150, 215, 255), (205, 175, 255)

def logo():
    im = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    # the tile: navy, a little lighter at the top left, with a thin light rim
    m = Image.new('L', (N, N), 0); ImageDraw.Draw(m).rounded_rectangle((32, 32, N - 32, N - 32), 220, fill=255)
    y, x = np.mgrid[0:N, 0:N]; t = np.clip((x + y) / (2 * N), 0, 1)[..., None]
    g = np.array((10, 26, 48)) * (1 - t) + np.array((6, 10, 24)) * t
    im.paste(Image.fromarray(np.dstack([g, np.full((N, N, 1), 255)]).astype(np.uint8), 'RGBA'), (0, 0), m)
    ImageDraw.Draw(im).rounded_rectangle((34, 34, N - 34, N - 34), 218, outline=(120, 190, 255, 90), width=6)
    # the A and its eye, drawn once softly blurred for the glow and once sharp
    mark = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(mark)
    top, base, w = (C, 190), 830, 300
    d.line((top[0], top[1], C - w, base), fill=BLUE + (255,), width=96, joint='curve'); d.line((top[0], top[1], C + w, base), fill=BLUE + (255,), width=96, joint='curve')
    d.ellipse((C - 118, 520, C + 118, 756), fill=(10, 30, 56, 255), outline=BLUE_HI + (255,), width=26)
    d.ellipse((C - 50, 588, C + 50, 688), fill=(0, 0, 0, 255)); d.ellipse((C - 82, 560, C - 44, 598), fill=(255, 255, 255, 230))
    d.arc((C - 170, 468, C + 170, 808), 200, 340, fill=VIOLET_HI + (255,), width=22)
    im.alpha_composite(mark.filter(ImageFilter.GaussianBlur(26))); im.alpha_composite(mark)
    return im

if __name__ == '__main__':
    root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); im = logo()
    sizes = [256, 128, 64, 48, 40, 32, 24, 20, 16]
    im.resize((256, 256), Image.LANCZOS).save(os.path.join(root, 'assets', 'aizen.ico'), sizes=[(s, s) for s in sizes])
    im.resize((512, 512), Image.LANCZOS).save(os.path.join(root, 'docs', 'images', 'logo.png'))
    print('wrote assets/aizen.ico and docs/images/logo.png')
