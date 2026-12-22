# Świąteczne rzeczy: czapka (pasek obrotów), choinka (dwie klatki światełek), prezent, reniferek
from PIL import Image
import numpy as np, os
from scipy import ndimage as nd
from things import things
things('gpt/xmas.png', [('hat', 32), ('tree', 72), ('gift', 23), ('deer', 28)])
def lcd(o):
    op = o[..., 3] > 0; lu = o[..., :3] @ np.array([.3, .59, .11]); yy, xx = np.indices(lu.shape); dk = (lu < 118) | ((lu < 158) & ((xx + yy) % 2 == 0))
    z = np.zeros_like(o); z[...] = (199, 211, 158, 255); z[dk] = (34, 52, 38, 255); z[~op] = 0; return z
# czapka: 9 kątów od -60 do 20 co 10 stopni, kratka 60x60, punkt zaczepienia (30,42) = środek dołu futerka
hat = Image.open('frames/toy_hat.png').convert('RGBA'); K = 8; cells = []; AX, AY = 21, hat.height - 1
for d in range(-60, 21, 10):
    c = Image.new('RGBA', (60, 60)); c.paste(hat, (30 - AX, 42 - AY)); c = c.resize((60 * K, 60 * K), 0).rotate(-d, Image.NEAREST, center=(30 * K + K // 2, 42 * K + K // 2))
    cells.append(np.asarray(c)[K // 2::K, K // 2::K])
strip = np.concatenate(cells, 1); Image.fromarray(strip).save('frames/hat.png', optimize=True); Image.fromarray(lcd(strip)).save('frames/lcd_hat.png', optimize=True)
for p in ('', 'lcd_'): os.remove(f'frames/{p}toy_hat.png')
# światełka: na zmianę przygasa co druga lampka
t = np.asarray(Image.open('frames/toy_tree.png').convert('RGBA')).copy(); c = t[..., :3].astype(int)
lit = (c[..., 0] > 225) & (c[..., 1] > 195) & (t[..., 3] > 0); lit[:20] = False; lab, n = nd.label(nd.binary_dilation(lit) & (c[..., 0] > 150) & (c[..., 1] > 120) & (t[..., 3] > 0)); print('lampki', n)
sz = nd.sum(np.ones(lab.shape), lab, range(1, n + 1)); lamps = [i for i in range(1, n + 1) if sz[i - 1] < 45]   # bombki się nie palą
for k in (0, 1):
    o = t.copy()
    for i in lamps:
        if lamps.index(i) % 2 == k: m = lab == i; o[m, :3] = (o[m, :3] * np.array([.80, .62, .45])).astype(np.uint8)
    for p, q in (('', o), ('lcd_', lcd(o))): Image.fromarray(q).save(f'frames/{p}toy_tree{"2" if k else ""}.png', optimize=True)
# podgląd czapki na każdej klatce
S = 'podglad_'
L = [l.strip().split('=') for l in open('frames/heads.txt')]; o = Image.new('RGBA', (96 * 12, 100 * ((len(L) + 1) // 2)), (90, 130, 170, 255)); H = Image.fromarray(strip)
for r, (nm, v) in enumerate(L):
    X, Y = r % 2 * 576, r // 2 * 100 + 16; o.alpha_composite(Image.open(f'frames/{nm}.png').convert('RGBA'), (X, Y))
    for i, q in enumerate(v.split(';')):
        x, y, a = map(int, q.split(','))
        if x < 0: continue   # główka schowana, bez czapki
        j = (max(-60, min(20, a)) + 60) // 10; cx, cy = X + i * 96 + x - 30, Y + y + 3 - 42
        o.alpha_composite(H.crop((j * 60, 0, j * 60 + 60, 60)), (max(0, cx), max(0, cy)), (max(0, -cx), max(0, -cy)))
o.resize((o.width * 3 // 2, o.height * 3 // 2), 0).save(S + 'hats.png')
z = Image.new('RGBA', (300, 110), (90, 130, 170, 255)); x = 4
for n in ('toy_tree', 'toy_tree2', 'lcd_toy_tree', 'toy_gift', 'toy_deer'): q = Image.open(f'frames/{n}.png'); z.alpha_composite(q, (x, 106 - q.height)); x += q.width + 4
z.resize((1500, 550), 0).save(S + 'xi.png')
