# Trzy arkusze 6x4 -> frames/<animacja>.png (pasek 6 klatek, 1 piksel = 1 piksel sprite'a)
from PIL import Image
import numpy as np, os
from scipy import ndimage as nd
os.makedirs('frames', exist_ok=True)
SHEETS = [t for t in [('gpt/s2_a.png', ['idle','walk','sit','sleep']), ('gpt/s2_b.png', ['eat','play','happy','bath']), ('gpt/s2_c.png', ['sad','dirty','run','pet']), ('gpt/s2_d.png', ['bark','dig','sniff','stretch']), ('gpt/s2_e.png', ['greet','belly','carry','paw']),
    ('gpt/s2_f.png', ['play_slipper','play_hedgehog','play_long','sleep_slipper']), ('gpt/s2_g.png', ['carry_slipper','carry_hedgehog','carry_long','sleep_hedgehog']),
    ('gpt/s2_h.png', ['treat_sausage','treat_stick','treat_biscuit','treat_carrot']),
    ('gpt/s2_i.png', ['play_deer','carry_deer','gift','sleep_deer']), ('gpt/s2_j.png', ['rummage']),
    ('gpt/s2_k.png', ['spin','dead']), ('gpt/s2_l.png', ['cat_idle','cat_walk','cat_run','cat_sit']), ('gpt/s2_m.png', ['cat_sleep','cat_carry','cat_pounce','cat_stretch']),
    ('gpt/s2_n.png', ['blanket','scared','tail','peek']), ('gpt/s2_o.png', ['cat_groom','cat_rub','licked','noses']), ('gpt/s2_p.png', ['umbrella','yawn','pool','leaves']), ('gpt/s2_q.png', ['cat_umbrella','cat_umbidle','cat_umbsit'])] if os.path.exists(t[0])]
if os.environ.get('ONLY'): SHEETS = [t for t in SHEETS if t[0][4:-4] in os.environ['ONLY'].split(',')]   # szybki przebieg, np. ONLY=s2_a,s2_p,s2_q (a i p są wzorem kolorów)
P = 3; W, H = 96, 84; GROUND = 82      # wielkość piksela w arkuszu i rozmiar klatki
AIR = {'happy', 'run', 'cat_run', 'cat_pounce', 'cat_carry'}
out = {}
def clean(c, gaps=False):
    """Wygładza sylwetkę i rysuje obrys od nowa: równa linia 1 px bez ząbków."""
    a0 = c[..., 3] > 0; a0 = np.pad(a0, 4); rgb = np.pad(c[..., :3], ((4, 4), (4, 4), (0, 0)))
    m = nd.gaussian_filter(a0.astype(float), 1.25) > 0.5
    lab, n = nd.label(a0, np.ones((3, 3)))                 # drobiazgi (bąbelki, błoto) zostają bez zmian
    for i in range(1, n + 1):
        if (lab == i).sum() < 60: m |= lab == i
    m[4 + GROUND:] &= a0[4 + GROUND:]
    if gaps: m &= a0                                      # prześwit między kijkiem parasolki a głową zostaje pusty
    cross = nd.generate_binary_structure(2, 1); nb = nd.convolve(m.astype(int), cross.astype(int)) - m
    m &= nb > 1                                           # pojedyncze wystające piksele
    m |= ((nd.convolve(m.astype(int), cross.astype(int)) - m) >= 3) & (a0 if gaps else True)
    idx = nd.distance_transform_edt(~a0, return_distances=False, return_indices=True); col = rgb[idx[0], idx[1]].astype(float)
    r1 = m & ~nd.binary_erosion(m, cross); in1 = m & ~r1; r2 = in1 & ~nd.binary_erosion(in1, cross)
    old = a0 & ~nd.binary_erosion(a0, cross, iterations=2)  # skąd bierzemy kolor starego obrysu
    res = col.copy()
    for ring, rad, take in ((r1, 3, old), (r2, 1, r2)):
        for y, x in zip(*np.where(ring)):
            w = take[y - rad:y + rad + 1, x - rad:x + rad + 1]
            if w.any():
                q = col[y - rad:y + rad + 1, x - rad:x + rad + 1][w]; lum = q.sum(1)
                res[y, x] = np.median(q[lum <= np.percentile(lum, 45)], axis=0) if ring is r1 else np.median(q, axis=0)
    L = res.sum(2); warm = r1 & (res[..., 0] > res[..., 2]) & (L > 215); res[warm] *= (215 / L[warm])[:, None]   # równie ciemny obrys na ogonie
    o = np.dstack([res, m * 255.]).astype(np.uint8); o[~m] = 0
    return o[4:-4, 4:-4]
THIN = {'spin', 'dead', 'blanket', 'scared', 'tail', 'peek', 'licked', 'noses', 'umbrella', 'yawn', 'pool', 'leaves'}; RECOLOR = {'rummage', 'gift'}   # nowsze arkusze mają grubszy i prawie czarny obrys
def match(c, name):
    """Obrys taki sam jak u Yoko w starszych arkuszach: cieńszy o piksel i ciepły brąz."""
    thin = name in THIN or name.startswith('cat_')
    if not thin and name not in RECOLOR: return c
    c = c.copy(); m = c[..., 3] > 0; cross = nd.generate_binary_structure(2, 1)
    if thin:
        lab, n = nd.label(m); big = np.isin(lab, [i for i in range(1, n + 1) if (lab == i).sum() >= 60])
        m = (m & ~big) | nd.binary_erosion(big, cross); c[~m] = 0; c = np.roll(c, 1, axis=0); m = np.roll(m, 1, axis=0)
    rim = m & ~nd.binary_erosion(m, cross); v = c[..., :3].astype(float); dark = m & (v.sum(2) < 190)
    line = nd.binary_propagation(rim & dark, mask=dark); med = np.median(v[line], axis=0)
    v[line] = v[line] * .35 + med * .65 + np.array([84, 41, 54]) - med; c[..., :3] = np.clip(v, 0, 255).astype(np.uint8); return c
for path, names in SHEETS:
    a = Image.open(path).convert('RGBA')
    if 's2_q' in path: a = a.resize((a.width * 105 // 100, a.height * 105 // 100), Image.BICUBIC)   # kotek wyszedł mniejszy niż w innych arkuszach
    a = np.asarray(a).copy(); solid = a[..., 3] > 128
    if a[..., 3].min() > 200:   # arkusz z białym tłem w kratkę: jasne i bezbarwne = tło (od brzegu oraz większe prześwity)
        c = a[..., :3].astype(int); light = (c.min(2) > 236) & (c.max(2) - c.min(2) < 9); bl, bn = nd.label(light)
        ar = nd.sum(light, bl, range(bn + 1)); edge = set(np.unique(np.r_[bl[0], bl[-1], bl[:, 0], bl[:, -1]])) - {0}
        solid = ~np.isin(bl, [i for i in range(1, bn + 1) if i in edge or ar[i] > 35]); solid = nd.binary_opening(solid, iterations=1)
    if 's2_e' in path:   # ten arkusz ma w tle brązową poświatę: jaśniejszą i trochę bardziej przezroczystą niż obrys
        su = a[..., :3].astype(int).sum(2); solid = (a[..., 3] >= 241) | ((a[..., 3] >= 222) & (su < 262))
        solid = ~nd.binary_propagation(~solid, mask=~solid | nd.binary_opening((a[..., 3] <= 246) & (su >= 300), iterations=3))   # poświata wlewa się od zewnątrz i staje na obrysie
        solid = nd.binary_opening(solid, iterations=2)
    lab, n = nd.label(nd.binary_dilation(solid, iterations=2)); sl = nd.find_objects(lab)
    area = nd.sum(solid, lab, range(1, n + 1)); order = np.argsort(-area)
    mains = sorted([(sl[i], i + 1) for i in order[:6 * len(names)]], key=lambda t: t[0][0].start + t[0][0].stop)
    cells = [sorted(mains[r * 6:r * 6 + 6], key=lambda t: t[0][1].start) for r in range(len(names))]
    cent = {l: ((s[0].start + s[0].stop) / 2, (s[1].start + s[1].stop) / 2) for r in cells for s, l in r}
    member = {l: [l] for l in cent}
    for i in range(1, n + 1):
        if i in cent or area[i - 1] < 12: continue
        y, x = [(q.start + q.stop) / 2 for q in sl[i - 1]]
        def dist(l):
            s = sl[l - 1]; dy = max(s[0].start - y, 0, y - s[0].stop); dx = max(s[1].start - x, 0, x - s[1].stop); return dy * dy + dx * dx
        member[min(cent, key=dist)].append(i)
    for r, name in enumerate(names):
        rowbottom = max(s[0].stop for s, l in cells[r]); frames = []
        for s, l in cells[r]:
            keep = [k for k in member[l] if k == l or name not in ('idle', 'pet', 'rummage')]   # bez kresek ruchu
            m = np.isin(lab, keep) & solid
            ys, xs = np.where(m); x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
            base = rowbottom if name in AIR else s[0].stop
            base -= 2
            # faza siatki: najmniejsza zmienność koloru wewnątrz bloków 4x4
            best = None
            rgb = a[..., :3].astype(float) * m[..., None]
            for py in range(P):
                for px in range(P):
                    Y = y0 - P + py; X = x0 - P + px; h = (y1 - Y + P) // P * P; w = (x1 - X + P) // P * P
                    if Y < 0 or X < 0 or Y + h > a.shape[0] or X + w > a.shape[1]:
                        pad = 8; R = np.pad(rgb, ((pad, pad), (pad, pad), (0, 0))); M = np.pad(m, pad); Y += pad; X += pad; off = pad
                    else: R, M, off = rgb, m, 0
                    b = R[Y:Y + h, X:X + w].reshape(h // P, P, w // P, P, 3); v = b.var(axis=(1, 3)).sum()
                    if best is None or v < best[0]:
                        mm = M[Y:Y + h, X:X + w].reshape(h // P, P, w // P, P)
                        cnt = mm.sum(axis=(1, 3)); col = b.transpose(0, 2, 1, 3, 4).reshape(h // P, w // P, P * P, 3); mk = mm.transpose(0, 2, 1, 3).reshape(h // P, w // P, P * P)
                        best = (v, col, mk, cnt, Y - off, X - off)
            v, col, mk, cnt, Y, X = best
            hh, ww = cnt.shape; o = np.zeros((hh, ww, 4), np.uint8)
            for yy in range(hh):
                for xx in range(ww):
                    if cnt[yy, xx] >= P * P / 2:
                        q = col[yy, xx][mk[yy, xx]]; o[yy, xx, :3] = q[np.abs(q - np.median(q, axis=0)).sum(1).argmin()]; o[yy, xx, 3] = 255
            frames.append((o, int(round((base - Y) / P)), X))
        # wspólne płótno, potem dopasowanie w poziomie do pierwszej klatki
        def place(o, b, x):
            c = np.zeros((H, W + 40, 4), np.uint8); y = GROUND - b
            for yy in range(o.shape[0]):
                if 0 <= y + yy < H: c[y + yy, x:x + o.shape[1]] = o[yy]
            return c
        def core(o): xs = np.where(o[..., 3].sum(0) > 0)[0]; return (xs.min() + xs.max()) // 2
        ref = None; row = []
        for o, b, X in frames:
            x = (W + 40) // 2 - core(o)
            if name == 'rummage':   # klatki wyrównane do skrzynki, żeby stała w miejscu
                q = o.astype(int); xs = np.where(((q[..., 0] > 200) & (q[..., 1] > 130) & (q[..., 1] < 190) & (q[..., 2] < 110) & (q[..., 3] > 0)).sum(0) > 5)[0]; row.append(place(o, b, 100 - xs.max())); continue
            if ref is None: c = place(o, b, x)
            else:
                cand = []
                for d in range(-9, 10):
                    if 0 <= x + d and x + d + o.shape[1] <= W + 40:
                        c = place(o, b, x + d).astype(float); w = np.linspace(.4, 1.6, H)[:, None, None]
                        cand.append(((np.abs(c - ref) * w).sum(), d))
                c = place(o, b, x + min(cand)[1])
            ref = c.astype(float) if ref is None or name in ('sit', 'sleep', 'spin', 'cat_sit') else ref
            row.append(c)
        al = np.stack(row)[..., 3].max(axis=(0, 1)); xs = np.where(al > 0)[0]; mid = (xs.min() + xs.max() + 1) // 2; l = max(0, min(40, mid - W // 2))
        print(name, 'szer', xs.max() - xs.min() + 1, 'góra', min(np.where(c[..., 3].any(1))[0].min() for c in row))
        out[name] = [match(clean(c[:, l:l + W], '_umb' in name), name) for c in row]
from tone import tone, stats   # te same kolory futra i obrysu we wszystkich pozach
ref = stats(out['idle']); plain = stats(out['yawn'])
for n in out:
    if n != 'idle' and not n.startswith('cat_'): out[n] = tone(out[n], ref, plain if n in ('umbrella', 'pool', 'leaves') else None)
for c in out.get('noses', []) + out.get('umbrella', []):   # arkusz wyszedł za różowy: jasne futro cieplejsze, jak w 'idle'
    v = c[..., :3].astype(int); q = (c[..., 3] > 0) & (v[..., 0] > 185) & (v[..., 1] > 135) & (v[..., 1] - v[..., 2] < 31); c[..., 2][q] = np.clip(v[..., 1][q] - 31, 0, 255)
for n in out:   # czasza Rudzika: równe trzy odcienie mięty zamiast szarych plam
    if '_umb' not in n: continue
    for c in out[n]:
        v = c[..., :3].astype(int); m = c[..., 3] > 0; mint = m & (v[..., 1] > v[..., 0] + 14) & (v[..., 2] > v[..., 0] + 8); mint[44:] = False
        lab, k = nd.label(mint, np.ones((3, 3))); mint = lab == 1 + np.argmax(nd.sum(mint, lab, range(1, k + 1))); lum = v @ np.array([.3, .59, .11])
        for x in np.where(mint.any(0))[0]:
            q = np.where(mint[:, x])[0]; mint[q[0]:q[-1] + 1, x] = True
        mint &= m & (lum > 78)
        for lo, hi, col in ((78, 142, (62, 138, 140)), (142, 186, (112, 196, 184)), (186, 999, (176, 236, 216))): c[..., :3][mint & (lum >= lo) & (lum < hi)] = col
        ys, xs = np.where(mint); stray = m & ~mint & (v.min(2) > 205); stray[ys.max() + 2:] = False; stray[:, xs.min() + 12:] = False; c[stray] = 0
if any('_umb' in n for n in out):   # rude futro w tym samym odcieniu co w zwykłym chodzie
    def ginger(v): return (v[..., 3] > 0) & (v[..., 0] > 205) & (v[..., 1] > 125) & (v[..., 1] < 200) & (v[..., 2] < 120) & (v[..., 0] - v[..., 2] > 105)
    w = np.concatenate(out['cat_walk'], 1).astype(int) if 'cat_walk' in out else np.asarray(Image.open('frames/cat_walk.png').convert('RGBA')).astype(int); goal = np.median(w[ginger(w)][:, :3], 0)
    for n in out:
        if '_umb' not in n: continue
        z = np.concatenate(out[n], 1).astype(int); d = goal - np.median(z[ginger(z)][:, :3], 0)
        for c in out[n]: v = c.astype(int); g = ginger(v); c[..., :3][g] = np.clip(v[..., :3][g] + d, 0, 255)
rows = []
for v in out.values():   # osobna paleta dla każdej animacji, żeby nie zgubić np. żółtej piłki
    r = np.concatenate(v, 1); op = r[r[..., 3] > 0][:, :3]
    pal = Image.fromarray(op[None]).quantize(96, method=Image.MAXCOVERAGE, dither=0)
    q = np.asarray(Image.fromarray(r[..., :3]).quantize(palette=pal, dither=0).convert('RGB')); r = np.dstack([q, r[..., 3]]); r[r[..., 3] == 0] = 0; rows.append(r)
arr = np.concatenate(rows)
# skórka "Retro LCD": dwa odcienie i raster
lum = arr[..., :3] @ np.array([.3, .59, .11]); yy, xx = np.indices(lum.shape)
dark = (lum < 118) | ((lum < 158) & ((xx + yy) % 2 == 0))
lcd = np.zeros_like(arr); lcd[...] = (199, 211, 158, 255); lcd[dark] = (34, 52, 38, 255); lcd[arr[..., 3] == 0] = 0
icons = '../YokoPlugin/src/Images/'
from things import things   # zabawki, legowisko, smaczki; świąteczne rzeczy robi prep_xmas.py
things('gpt/toys.png', [('slipper', 37), ('hedgehog', 28), ('long', 41), ('ball', 12)])
things('gpt/bed.png', [('bed', 112)])
things('gpt/box.png', [('box', 40)])
things('gpt/treats.png', [('sausage', 19), ('stick', 26), ('biscuit', 18), ('carrot', 22)])
for i, n in enumerate(out):
    for pre, src in (('', arr), ('lcd_', lcd)): Image.fromarray(src[i * H:(i + 1) * H]).save(f'frames/{pre}{n}.png', optimize=True)
    for f in range(6):   # ikonki keypada 116x116, na dole miejsce na pasek
        ic = Image.new('RGBA', (116, 116), (0, 0, 0, 255)); ic.alpha_composite(Image.fromarray(arr[i * H:(i + 1) * H, f * W:(f + 1) * W]), (10, 8)); ic.convert('RGB').save(f'{icons}pet_{n}_{f}.png', optimize=True)
hp = Image.fromarray(arr[list(out).index('idle') * H:(list(out).index('idle') + 1) * H, :W]); hp = hp.crop(hp.getbbox()); q = max(hp.size)
sq = Image.new('RGBA', (q, q), (0, 0, 0, 0)); sq.alpha_composite(hp, ((q - hp.width) // 2, q - hp.height)); big = sq.resize((q * 4, q * 4), 0)
big.save('pet.ico', sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
c = Image.new('RGBA', (arr.shape[1], arr.shape[0]), (90, 130, 170, 255)); c.alpha_composite(Image.fromarray(arr))
S = 'podglad_'
prev = Image.new('RGBA', (W * 12, H * 34), (90, 130, 170, 255))
for i in range(len(out)): prev.alpha_composite(Image.fromarray(arr[i * H:(i + 1) * H]), ((i % 2) * W * 6, (i // 2) * H))
prev.alpha_composite(Image.fromarray(lcd[:H]), (0, H * 33)); prev.alpha_composite(Image.fromarray(lcd[7 * H:8 * H]), (W * 6, H * 33))
prev.resize((prev.width * 3 // 2, prev.height * 3 // 2), 0).save(S + 'f1.png')
