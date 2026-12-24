# Szuka główki Yoko w każdej klatce (dla czapki) -> frames/heads.txt: animacja=x,y,kąt;... (kąt w stopniach, + = zgodnie z zegarem)
from PIL import Image
import numpy as np, glob, os
from scipy import ndimage as nd
from scipy.signal import fftconvolve
W, H = 96, 84
def load(n):
    a = np.asarray(Image.open(f'frames/{n}.png').convert('RGBA')).astype(float); return [a[:, i * W:(i + 1) * W] for i in range(6)]
def lum(f): return np.where(f[..., 3] > 0, f[..., :3] @ np.array([.3, .59, .11]) / 255, 0), (f[..., 3] > 0).astype(float)
def template(frame, box, anchor):
    x0, y0, x1, y1 = box; f = frame[y0:y1, x0:x1].copy(); return f, (anchor[0] - x0, anchor[1] - y0)
def rotated(f, an, deg):
    im = Image.fromarray(f.astype(np.uint8)); p = 30; big = Image.new('RGBA', (im.width + 2 * p, im.height + 2 * p)); big.paste(im, (p, p))
    c = (an[0] + p, an[1] + p); r = big.rotate(-deg, Image.NEAREST, center=c); return np.asarray(r).astype(float), c
idle, sit, sleep, run, sad = load('idle')[0], load('pet')[2], load('sleep')[4], load('run')[1], load('sad')[0]
T = [template(idle, (40, 15, 80, 57), (58, 27))]
bank = [(rotated(f, an, d), d) for f, an in T for d in range(-60, 61, 10)]
ts, tan = template(sad, (32, 19, 81, 54), (56, 21)); sadbank = [(rotated(ts, tan, d), d) for d in range(-20, 31, 10)]
def find(fr, bank):
    L, M = lum(fr); P = 60; L = np.pad(L, P); M = np.pad(M, P); best = None
    for (t, c), d in bank:
        tl, tm = lum(t); n = tm.sum(); k = lambda a, b: fftconvolve(a, b[::-1, ::-1], mode='valid')
        # suma kwadratów różnic jasności w masce; brak postaci pod maską = duża kara
        ssd = k(M * L * L, tm) - 2 * k(M * L, tm * tl) + (k(M, tm * tl * tl)) + .35 * (n - k(M, tm))
        ssd = ssd / n; i = np.unravel_index(ssd.argmin(), ssd.shape); s = ssd[i] + abs(d) * .00012
        if best is None or s < best[0]: best = (s, i[1] + c[0] - P, i[0] + c[1] - P, d)
    return best
# poprawki ręczne tam, gdzie dopasowanie się pomyliło
FIX = {'umbrella': {i: (-99, 0, 0) for i in range(6)}, 'yawn': {0: (54, 32, -10), 1: (51, 32, -20), 2: (51, 30, -20), 3: (49, 27, -20), 4: (51, 31, -20), 5: (54, 32, -10)},
 'pool': {0: (50, 24, -10), 1: (49, 24, -10), 2: (50, 25, -10), 3: (50, 25, -10), 4: (48, 24, -10), 5: (50, 24, -10)}, 'leaves': {0: (57, 33, -10), 1: (54, 22, -10), 2: (56, 45, 0), 3: (-99, 0, 0), 4: (49, 30, -10), 5: (52, 28, -10)},
 'licked': {2: (55, 32, -10), 3: (54, 30, -10)}, 'noses': {1: (59, 32, -10), 3: (59, 32, -10), 4: (58, 32, -10)}, 'blanket': {i: (-99, 0, 0) for i in range(6)}, 'tail': {i: (-99, 0, 0) for i in range(6)}, 'peek': {0: (-99, 0, 0), 1: (-99, 0, 0), 2: (-99, 0, 0), 3: (-99, 0, 0), 4: (50, 45, 0), 5: (50, 45, 0)},
 'scared': {0: (60, 34, 0), 1: (60, 34, 0), 2: (60, 38, 0), 3: (60, 37, 0), 4: (62, 46, 0), 5: (62, 50, 0)}, 'rummage': {2: (-99, 0, 0), 3: (-99, 0, 0), 4: (-99, 0, 0)}, 'gift': {4: (55, 38, 0)}, 'play_deer': {0: (52, 43, 0), 2: (48, 40, -10), 3: (49, 39, -10)}, 'bark': {2: (55, 18, -10)}, 'bath': {2: (45, 19, -20), 3: (45, 19, -20)}, 'belly': {3: (22, 42, -60), 4: (22, 39, -50), 5: (53, 47, -10)}, 'carry_long': {2: (55, 31, -10)},
 'spin': {0: (63, 28, 0), 1: (58, 27, 0), 2: (50, 26, 0), 3: (38, 28, 0), 4: (50, 26, 0), 5: (67, 28, 0)}, 'dead': {0: (60, 24, -10), 1: (44, 27, -20), 2: (51, 38, -20), 3: (67, 50, 10), 4: (67, 50, 10), 5: (67, 30, 0)},
 'dig': {2: (63, 44, 0), 3: (63, 43, 0), 4: (62, 42, 0)}, 'dirty': {0: (60, 29, -10), 1: (60, 28, -10), 2: (60, 29, -10), 3: (58, 33, -20), 4: (53, 37, -20), 5: (61, 28, -10)},
 'eat': {0: (61, 22, 0), 1: (65, 34, 0), 2: (61, 46, 0), 3: (61, 37, 0), 4: (59, 29, 0), 5: (62, 25, 0)}, 'greet': {3: (49, 15, -10)}, 'happy': {1: (58, 27, -10), 2: (58, 17, -10), 3: (58, 13, -10)},
 'play': {5: (50, 40, 0)}, 'play_hedgehog': {4: (61, 36, 10)}, 'play_long': {2: (47, 28, -10), 4: (50, 30, -10)}, 'run': {0: (67, 34, 0), 1: (67, 36, 0), 2: (67, 38, 0), 3: (65, 39, 0), 4: (66, 38, 0), 5: (66, 35, 0)},
 'sleep': {4: (64, 53, 0), 5: (63, 58, 0)}, 'sniff': {1: (63, 48, 0), 2: (62, 52, 0), 3: (61, 53, 0), 4: (63, 49, 0), 5: (59, 46, -10)}, 'treat_biscuit': {1: (62, 46, 0)}, 'treat_carrot': {1: (60, 46, 0)},
 'treat_sausage': {1: (58, 45, 0)}, 'treat_stick': {1: (59, 45, 0)}, 'walk': {0: (62, 31, 0), 1: (61, 31, 0), 2: (62, 31, 0), 3: (63, 31, 0), 4: (62, 31, 0), 5: (64, 31, 0)}}
if __name__ == '__main__':   # python heads.py [animacje…]: szuka tylko w podanych, resztę bierze z pliku
    import sys
    old = dict(l.strip().split('=') for l in open('frames/heads.txt')) if os.path.exists('frames/heads.txt') else {}
    names = sorted(os.path.basename(f)[:-4] for f in glob.glob('frames/*.png')); names = [n for n in names if not n.startswith(('lcd_', 'toy_', 'hat', 'cat_', 'wear_'))]
    out = []
    for n in names:
        r = [tuple(map(int, q.split(','))) for q in old[n].split(';')] if n in old and n not in sys.argv else [tuple(map(int, find(f, sadbank if n == 'sad' else bank)[1:])) for f in load(n)]
        for i, v in FIX.get(n, {}).items(): r[i] = v
        out.append(n + '=' + ';'.join('%d,%d,%d' % q for q in r))
    open('frames/heads.txt', 'w').write('\n'.join(out) + '\n')
