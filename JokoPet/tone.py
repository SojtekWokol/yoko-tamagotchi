# Jednakowe kolory Yoko we wszystkich pozach: wzorem jest animacja 'idle'. Zabawki, miski i jedzenie zostają bez zmian.
import numpy as np
from scipy import ndimage as nd
CR = nd.generate_binary_structure(2, 1)
def split(c):
    v = c[..., :3].astype(float); m = c[..., 3] > 0; r, g, b = v[..., 0], v[..., 1], v[..., 2]; s = v.sum(2); ch = v.max(2) - v.min(2)
    rim = m & ~nd.binary_erosion(m, CR); dk = m & (s < 205); line = nd.binary_propagation(rim & dk, mask=dk & (r >= b - 25) & (r >= g))
    fur = m & ~line & (s >= 190) & (s < 370) & (r >= g) & (b >= g - 12) & (ch < 85) & (r - b < 64)
    cream = m & ~line & (r > 185) & (g > 135) & (b > 95) & (r > g) & (g > b) & (r - b > 18) & (r - b < 118) & (r - g < 72)
    fur = big(fur, 25); cream = big(cream, 25)
    return v, line, fur, cream
def big(m, n): lab, k = nd.label(m, np.ones((3, 3))); a = nd.sum(m, lab, range(k + 1)); return m & (a[lab] >= n)
def stats(frames):
    acc = [[], [], []]
    for c in frames:
        v, *ms = split(c)
        for a, q in zip(acc, ms): a.append(v[q])
    r = []
    for a, lvl in zip(acc, (50, 50, None)):
        a = np.concatenate(a)
        if lvl is None:   # jasne futro mierzymy na oświetlonych miejscach, cienie zostają swoje
            t = a.sum(1); a = a[t >= np.percentile(t, 55)]
        r.append((np.median(a, 0), a.std(0) + 1e-6))
    return r
def tone(frames, ref, st=None):   # st: pomiar z innej pozy z tego samego arkusza, gdy rekwizyt zakłóca kolory
    st = st or stats(frames); res = []
    for c in frames:
        v, *ms = split(c); o = v.copy()
        for q, (m0, s0), (m1, s1), lo in zip(ms, st, ref, (.5, .75, 1)):
            k = np.clip(s1 / s0, lo, 1.25 if lo < 1 else 1); o[q] = (v[q] - m0) * k + m1
        c = c.copy(); c[..., :3] = np.clip(o, 0, 255).astype(np.uint8); res.append(c)
    return res
if __name__ == '__main__':   # podgląd: przed i po
    import sys, glob, os
    from PIL import Image
    names = [os.path.basename(f)[:-4] for f in sorted(glob.glob('frames/*.png'))]; names = [n for n in names if not n.startswith(('lcd_', 'toy_', 'hat', 'cat_', 'wear_'))]
    L = lambda n: [np.asarray(Image.open(f'frames/{n}.png').convert('RGBA').crop((i * 96, 0, i * 96 + 96, 84))) for i in range(6)]
    ref = stats(L('idle')); o = Image.new('RGBA', (96 * 16, 84 * ((len(names) + 1) // 2)), (90, 130, 170, 255))
    for r, n in enumerate(names):
        f = L(n); t = tone(f, ref); print(n, *[tuple(int(x) for x in s[0]) for s in stats(f)], '->', *[tuple(int(x) for x in s[0]) for s in stats(t)])
        for i, k in enumerate((0, 2, 3, 5)):
            for j, z in ((0, f), (4, t)): o.alpha_composite(Image.fromarray(z[k]), ((r % 2) * 768 + (i + j) * 96, r // 2 * 84))
    o.save(sys.argv[1] + '/tone.png'); print(o.size, len(names))
