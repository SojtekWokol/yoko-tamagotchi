# Dodatki z szafy -> frames/wear_<co>.png: 9 obrotów co 10 stopni, kratka 60x60, punkt (30,42) = to samo miejsce na główce co dla czapki
from PIL import Image
import numpy as np, os, sys
from things import things
SRC = [('bow', 21), ('x1', 30), ('flowers', 34), ('x2', 36)]   # x1, x2: okulary i czapka z arkusza, nieużywane
W = [('bow', 0), ('bowblue', 205), ('bowgold', 60), ('flowers', 0)]          # odcień kokardki
OFF = {'bow': (-13, 1), 'bowblue': (-13, 1), 'bowgold': (-13, 1), 'flowers': (1, 1)}      # środek rysunku względem punktu na główce
things('gpt/wear.png', SRC); K = 8
import colorsys
def tint(n, deg):   # ta sama kokardka w innym kolorze; kropki i obrys zostają
    a = np.asarray(Image.open('frames/toy_bow.png').convert('RGBA')).copy()
    for y, x in zip(*np.where(a[..., 3] > 0)):
        h, l, q = colorsys.rgb_to_hls(*(a[y, x, :3] / 255.)); 
        if q < .25 or l < .27 or l > .93: continue
        a[y, x, :3] = [int(255 * v) for v in colorsys.hls_to_rgb((deg / 360.) if deg != 60 else .115, l * (.92 if deg == 60 else .95), min(1, q * (1 if deg == 60 else .8)))]
    Image.fromarray(a).save(f'frames/toy_{n}.png'); Image.open('frames/lcd_toy_bow.png').save(f'frames/lcd_toy_{n}.png')
for n, d in W:
    if d: tint(n, d)
for n in ('x1', 'x2'):
    for p in ('', 'lcd_'): os.remove(f'frames/{p}toy_{n}.png')
for n, _ in W:
    for p in ('', 'lcd_'):
        im = Image.open(f'frames/{p}toy_{n}.png').convert('RGBA'); ox, oy = OFF[n]; cells = []
        for d in range(-60, 21, 10):
            if n != 'flowers': ox, oy = (-4, 7) if d <= -50 else OFF[n]   # na plecach bliżej uszka
            c = Image.new('RGBA', (60, 60)); c.paste(im, (30 + ox - im.width // 2, 42 + oy - im.height // 2)); c = c.resize((60 * K, 60 * K), 0).rotate(-d, Image.NEAREST, center=(30 * K + K // 2, 42 * K + K // 2)); cells.append(np.asarray(c)[K // 2::K, K // 2::K])
        Image.fromarray(np.concatenate(cells, 1)).save(f'frames/{p}wear_{n}.png', optimize=True); os.remove(f'frames/{p}toy_{n}.png')
if len(sys.argv) > 1:
    H = dict(l.strip().split('=') for l in open('frames/heads.txt')); L = ['idle', 'walk', 'run', 'sleep', 'happy', 'carry_slipper', 'belly', 'dead', 'spin', 'eat']
    o = Image.new('RGBA', (96 * 12, 92 * len(L)), (90, 130, 170, 255))
    for r, a in enumerate(L):
        s = Image.open(f'frames/{a}.png').convert('RGBA')
        for i in range(12):
            f = (0, 2, 4)[i % 3]; n = W[i // 3][0]; x, y, g = map(int, H[a].split(';')[f].split(',')); X, Y = i * 96, r * 92 + 6; o.alpha_composite(s.crop((f * 96, 0, f * 96 + 96, 84)), (X, Y))
            j = (max(-60, min(20, g)) + 60) // 10; q = Image.open(f'frames/wear_{n}.png').crop((j * 60, 0, j * 60 + 60, 60)); cx, cy = X + x - 30, Y + y - 39; o.alpha_composite(q, (max(0, cx), max(0, cy)), (max(0, -cx), max(0, -cy)))
    o.resize((o.width * 2, o.height * 2), 0).save(sys.argv[1] + '/wear2.png')
