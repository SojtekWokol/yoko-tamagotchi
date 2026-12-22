from PIL import Image
import numpy as np, os
from scipy import ndimage as nd
# same zabawki i legowisko: zmniejszone do tych samych pikseli co Yoko
def things(path, sizes):
    if not os.path.exists(path): return
    a = np.asarray(Image.open(path).convert('RGBA')); c = a[..., :3].astype(int)
    light = (c.min(2) > 236) & (c.max(2) - c.min(2) < 9) | (a[..., 3] < 128); bl, bn = nd.label(light)
    edge = set(np.unique(np.r_[bl[0], bl[-1], bl[:, 0], bl[:, -1]])) - {0}; m = nd.binary_opening(~np.isin(bl, list(edge)), iterations=1)
    lab, n = nd.label(nd.binary_dilation(m, iterations=3)); ar = nd.sum(m, lab, range(1, n + 1)); sl = nd.find_objects(lab)
    big = sorted([i for i in np.argsort(-ar)[:len(sizes)]], key=lambda i: sl[i][1].start)
    for i, (name, w) in zip(big, sizes):
        q = m & (lab == i + 1); ys, xs = np.where(q); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; k = (x1 - x0) / w; h = int(round((y1 - y0) / k))
        o = np.zeros((h, w, 4), np.uint8)
        for yy in range(h):
            for xx in range(w):
                s0 = slice(int(y0 + yy * k), int(y0 + (yy + 1) * k)), slice(int(x0 + xx * k), int(x0 + (xx + 1) * k)); mk = q[s0]
                if mk.mean() >= .5: p = c[s0][mk]; o[yy, xx, :3] = p[np.abs(p - np.median(p, axis=0)).sum(1).argmin()]; o[yy, xx, 3] = 255
        op = o[..., 3] > 0; edge1 = op & ~nd.binary_erosion(op); L = o[..., :3].sum(2); o[edge1 & (L > 260), :3] = (62, 44, 62)   # domknięty ciemny obrys
        Image.fromarray(o).save(f'frames/toy_{name}.png', optimize=True)
        lu = o[..., :3] @ np.array([.3, .59, .11]); yy, xx = np.indices(lu.shape); dk = (lu < 118) | ((lu < 158) & ((xx + yy) % 2 == 0))
        z = np.zeros_like(o); z[...] = (199, 211, 158, 255); z[dk] = (34, 52, 38, 255); z[~op] = 0; Image.fromarray(z).save(f'frames/lcd_toy_{name}.png', optimize=True)
        print('rzecz', name, o.shape[1], 'x', o.shape[0])
