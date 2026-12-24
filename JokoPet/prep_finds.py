# Znaleziska, tort, smycz i motyl z arkusza 5x3 -> frames/toy_find_<nazwa>.png; półka rysowana tutaj
from PIL import Image, ImageDraw
import numpy as np
from scipy import ndimage as nd
N = [('stick', 22), ('cone', 14), ('feather', 18), ('acorn', 13), ('shell', 16), ('pebble', 15), ('clover', 15), ('button', 13), ('coin', 13), ('key', 18), ('star', 15), ('gem', 15), ('cake', 34), ('leash', 24), ('butterfly', 14)]
def save(o, name):
    Image.fromarray(o).save(f'frames/toy_find_{name}.png', optimize=True); op = o[..., 3] > 0
    lu = o[..., :3] @ np.array([.3, .59, .11]); yy, xx = np.indices(lu.shape); dk = (lu < 118) | ((lu < 158) & ((xx + yy) % 2 == 0))
    z = np.zeros_like(o); z[...] = (199, 211, 158, 255); z[dk] = (34, 52, 38, 255); z[~op] = 0; Image.fromarray(z).save(f'frames/lcd_toy_find_{name}.png', optimize=True)
a = np.asarray(Image.open('gpt/finds.png').convert('RGBA')); c = a[..., :3].astype(int); m = nd.binary_opening(a[..., 3] > 128, iterations=1)
lab, n = nd.label(nd.binary_dilation(m, iterations=5)); ar = nd.sum(m, lab, range(1, n + 1)); sl = nd.find_objects(lab)
big = sorted(np.argsort(-ar)[:15], key=lambda i: sl[i][0].start + sl[i][0].stop); big = [i for r in range(3) for i in sorted(big[r * 5:r * 5 + 5], key=lambda i: sl[i][1].start)]
for i, (name, w) in zip(big, N):
    q = m & (lab == i + 1); ys, xs = np.where(q); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; k = (x1 - x0) / w; h = int(round((y1 - y0) / k)); o = np.zeros((h, w, 4), np.uint8)
    for yy in range(h):
        for xx in range(w):
            s0 = slice(int(y0 + yy * k), int(y0 + (yy + 1) * k)), slice(int(x0 + xx * k), int(x0 + (xx + 1) * k)); mk = q[s0]
            if mk.mean() >= .5: p = c[s0][mk]; o[yy, xx, :3] = p[np.abs(p - np.median(p, axis=0)).sum(1).argmin()]; o[yy, xx, 3] = 255
    op = o[..., 3] > 0; e = op & ~nd.binary_erosion(op); L = o[..., :3].sum(2); o[e & (L > 260), :3] = (84, 41, 54); save(o, name); print(name, w, 'x', h)
# półka 3 x 4 miejsca
W, H = 100, 80; im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im); ink, wd, hi, back = (84, 41, 54, 255), (196, 134, 84, 255), (224, 168, 112, 255), (120, 78, 66, 255)
d.rectangle((1, 0, W - 2, H - 1), fill=ink); d.rectangle((0, 1, W - 1, H - 1), fill=ink); d.rectangle((1, 1, W - 2, H - 2), fill=wd); d.line((2, 1, W - 3, 1), fill=hi); d.line((1, 2, 1, H - 3), fill=hi)
for r in range(3): y = 5 + r * 24; d.rectangle((4, y, W - 5, y + 20), fill=ink); d.rectangle((5, y + 1, W - 6, y + 19), fill=back); d.line((5, y + 1, W - 6, y + 1), fill=(96, 58, 56, 255)); d.line((4, y + 21, W - 5, y + 21), fill=hi)
save(np.asarray(im).copy(), 'shelf')
