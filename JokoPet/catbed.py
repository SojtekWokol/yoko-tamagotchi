# Łóżeczko Rudzika: mniejsza, miętowa wersja legowiska Yoko z rybką z przodu
from PIL import Image
import numpy as np
W = 84
a = np.asarray(Image.open('frames/toy_bed.png').convert('RGBA')).astype(float); w = a.shape[1]; cut = w - W
# środek futra skrócony z płynnym przejściem, boki zostają bez zmian
L = W // 2; o = np.concatenate([a[:, :L], a[:, w - (W - L):]], 1)
rng = np.random.RandomState(4)
for y in range(a.shape[0]):
    j = rng.randint(-5, 6); o[y, :L + j] = a[y, :L + j]; o[y, L + j:] = a[y, L + j + cut:]
op = o[..., 3] > 0; l = o[..., :3] @ np.array([.3, .59, .11]) / 255; dark = op & (l < .3)
lo, mid, hi = np.array([58, 112, 118.]), np.array([128, 196, 184.]), np.array([226, 250, 236.])
t = np.clip((l - .3) / .6, 0, 1)[..., None]; c = np.where(t < .5, lo + (mid - lo) * t * 2, mid + (hi - mid) * (t * 2 - 1))
o[op & ~dark, :3] = c[op & ~dark]
FISH = ['...###.....#', '.##ooo##..#o', '#oowoooo##oo', '#okooooooooo', '#ooooooo##oo', '.##ooo##..#o', '...###.....#']
C = {'#': (90, 48, 62), 'o': (244, 152, 72), 'w': (255, 214, 150), 'k': (60, 34, 50)}
y0 = a.shape[0] - 11; x0 = W // 2 - 6
for y, r in enumerate(FISH):
    for x, k in enumerate(r):
        if k != '.': o[y0 + y, x0 + x] = C[k] + (255,)
o = o.astype(np.uint8); Image.fromarray(o).save('frames/toy_catbed.png', optimize=True)
lu = o[..., :3] @ np.array([.3, .59, .11]); yy, xx = np.indices(lu.shape); dk = (lu < 118) | ((lu < 158) & ((xx + yy) % 2 == 0))
z = np.zeros_like(o); z[...] = (199, 211, 158, 255); z[dk] = (34, 52, 38, 255); z[~op] = 0; Image.fromarray(z).save('frames/lcd_toy_catbed.png', optimize=True)
