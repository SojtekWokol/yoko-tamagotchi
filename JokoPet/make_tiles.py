# Tła kafelków stanu na keypad: symbol + podpis (liczbę i pasek dorysowuje wtyczka)
from PIL import Image, ImageDraw, ImageFont
import os
R = os.path.dirname(os.path.abspath(__file__)); OUT = R + '/../YokoPlugin/src/Images/'
C = {'#': (90, 48, 62), 'r': (222, 78, 84), 'k': (176, 112, 62), 'w': (255, 250, 240), 'y': (255, 209, 84), 'o': (240, 160, 60), 'p': (244, 128, 148), 'b': (120, 190, 240), 'B': (74, 140, 210), 't': (247, 214, 178)}
ART = {
 'hunger': ['....####....', '..##kkkk##..', '.#kktkktkk#.', '############', '#rwrrrrrrrr#', '.#rrrrrrrr#.', '.#rrrrrrrr#.', '..########..'],
 'fun':    ['.##...##.', '#pp#.#pp#', '#pwp#ppp#', '#ppppppp#', '#ppppppp#', '.#ppppp#.', '..#ppp#..', '...#p#...', '....#....'],
 'bond':   ['..######..', '.#yyyyyy#.', '#yyyyyyyy#', '#yppyyppy#', '#yppppppy#', '#yppppppy#', '#yyppppyy#', '#yyyppyyy#', '.#yyyyyy#.', '..######..'],
 'energy': ['....####', '...#yy#.', '..#yy#..', '.#yy####', '#yyyyyo#', '####yo#.', '..#yo#..', '.#yo#...', '.#o#....', '.##.....'],
 'clean':  ['....#....', '...#b#...', '...#b#...', '..#bbb#..', '.#bwbbb#.', '.#wbbbb#.', '#bwbbbbB#', '#bbbbbBB#', '.#bbbBB#.', '..#####..'],
 'meet':   ['############', '#BBBBBBBBBB#', '#BwwBBBBwwB#', '#BwwBBBBwwB#', '#BBBBBBBBBB#', '#BwwwBBwwwB#', '#BwwwBBwwwB#', '############', '.....##.....', '...######...'],
 'act':    ['.##.##.##.', '#tt#tt#tt#', '#tt#tt#tt#', '.##.##.##.', '..######..', '.#tttttt#.', '#tttttttt#', '#tttttttt#', '.#tt##tt#.', '..##..##..'],
}
LABEL = {'bond': 'Więź', 'hunger': 'Brzuszek', 'fun': 'Humor', 'energy': 'Energia', 'clean': 'Czystość', 'act': 'Akcje', 'meet': 'Spotkanie'}
BIG = ('act', 'meet')
f = ImageFont.truetype('C:/Windows/Fonts/tahomabd.ttf', 17)
for n, a in ART.items():
    w, h = max(map(len, a)), len(a); s = Image.new('RGBA', (w, h))
    for y, row in enumerate(a):
        for x, c in enumerate(row):
            if c != '.': s.putpixel((x, y), C[c] + (255,))
    k = 6 if n in BIG else 4; s = s.resize((w * k, h * k), 0)
    im = Image.new('RGBA', (116, 116), (0, 0, 0, 255)); d = ImageDraw.Draw(im)
    im.alpha_composite(s, (58 - s.width // 2, 12) if n in BIG else (31 - s.width // 2, 29 - s.height // 2 + 3))
    d.text((58, 72 if n not in BIG else 94), LABEL[n], font=f, fill=(255, 246, 230), anchor='mm')
    im.convert('RGB').save(OUT + f'stat_{n}.png')

# trwa spotkanie: ten sam kafelek na zielono, z podpisem "Wróć"
im = Image.open(OUT + 'stat_meet.png').convert('RGBA'); d = ImageDraw.Draw(im); d.rectangle((0, 82, 115, 115), fill=(0, 0, 0, 255)); d.text((58, 94), 'Wróć', font=f, fill=(126, 210, 112), anchor='mm')
px = im.load()
for y in range(82):
    for x in range(116):
        if px[x, y][:3] == C['B']: px[x, y] = (84, 160, 84, 255)
im.convert('RGB').save(OUT + 'stat_meet_on.png')
# Yoko w czapce: te same obrazki co pet_*, tylko na święta
R2 = R + '/frames/'; hat = Image.open(R2 + 'hat.png').convert('RGBA')
for l in open(R2 + 'heads.txt'):
    n, v = l.strip().split('='); a = Image.open(R2 + n + '.png').convert('RGBA')
    for i, q in enumerate(v.split(';')):
        x, y, g = map(int, q.split(',')); k = (max(-60, min(20, g)) + 60) // 10; big = Image.new('RGBA', (176, 176)); big.alpha_composite(a.crop((i * 96, 0, i * 96 + 96, 84)), (40, 48))
        if x > 0: big.alpha_composite(hat.crop((k * 60, 0, k * 60 + 60, 60)), (40 + x - 30, 48 + y - 39)); ic = Image.new('RGBA', (116, 116), (0, 0, 0, 255)); ic.alpha_composite(big.crop((30, 40, 146, 156)))
        ic.convert('RGB').save(f'{OUT}xpet_{n}_{i}.png', optimize=True)

# Na okienko: Yoko siedzi na pasku okna
for pre in ('', 'x'):
    ic = Image.open(f'{OUT}{pre}pet_sit_4.png').convert('RGB'); o = Image.new('RGB', (116, 116)); o.paste(ic.crop((0, 0, 116, 92)), (0, 0)); d = ImageDraw.Draw(o)
    d.rectangle((8, 90, 107, 115), fill=(78, 42, 54)); d.rectangle((10, 92, 105, 104), fill=(120, 190, 240)); d.rectangle((10, 107, 105, 115), fill=(255, 250, 240))
    for i, c in enumerate(((222, 78, 84), (255, 209, 84), (126, 210, 112))): d.rectangle((14 + i * 9, 95, 19 + i * 9, 100), fill=c)
    o.save(f'{OUT}{pre}pet_window_0.png')

# Szafa: Yoko w każdym dodatku; reszta: symbole
for n in ('bow', 'bowblue', 'flowers', 'bowgold'):
    v = dict(l.strip().split('=') for l in open(R2 + 'heads.txt'))['idle'].split(';')[0]; x, y, g = map(int, v.split(',')); ic = Image.new('RGBA', (116, 116), (0, 0, 0, 255))
    ic.alpha_composite(Image.open(R2 + 'idle.png').convert('RGBA').crop((0, 0, 96, 84)), (10, 20)); ic.alpha_composite(Image.open(R2 + f'wear_{n}.png').crop((360, 0, 420, 60)), (10 + x - 30, 20 + y - 39)); ic.convert('RGB').save(f'{OUT}wear_{n}.png', optimize=True)
SYM = {'care': ['##########', '#........#', '#wwwwwwww#', '#bbbbbbbb#', '#bwbbbbbb#', '.#bwbbbB#.', '.#bbbbbB#.', '.#bbbbBB#.', '.#bbbbBB#.', '..######..'],
 'pranks': ['...kk.kk...', '...kk.kk...', '.kk.....kk.', '.kk.kkk.kk.', '...kkkkk...', '..kkkkkkk..', '..kkkkkkk..', '...kk.kk...'],
 'fire': ['.....p.....', '.y...p...y.', '..y..p..y..', '...y.w.y...', '....www....', 'pppwwwwwppp', '....www....', '...y.w.y...', '..y..p..y..', '.y...p...y.', '.....p.....'],
 'focus': ['..######..', '.#wwwwww#.', '#wwww#www#', '#wwww#www#', '#wwww#www#', '#wwww###w#', '#wwwwwwww#', '#wwwwwwww#', '.#wwwwww#.', '..######..'],
 'snow': ['....w....', '.w..w..w.', '..w.w.w..', '...www...', 'wwwwbwwww', '...www...', '..w.w.w..', '.w..w..w.', '....w....'],
 'sound': ['....##...', '...#w#.b.', '.###w#..b', '#wwww#b.b', '#wwww#b.b', '#wwww#b.b', '.###w#..b', '...#w#.b.', '....##...'],
 'mute': ['....##...', '...#w#...', '.###w#r.r', '#wwww#rrr', '#wwww#.r.', '#wwww#rrr', '.###w#r.r', '...#w#...', '....##...']}
for n, a in SYM.items():
    w, h = max(map(len, a)), len(a); s = Image.new('RGBA', (w, h)); [s.putpixel((x, y), C[c] + (255,)) for y, row in enumerate(a) for x, c in enumerate(row) if c != '.']
    im = Image.new('RGBA', (116, 116), (0, 0, 0, 255)); s = s.resize((w * 7, h * 7), 0); im.alpha_composite(s, (58 - s.width // 2, 50 - s.height // 2)); im.convert('RGB').save(OUT + f'stat_{n}.png')

# rzeczy ze spaceru: smycz, półka, motylek
for n, src, k in (('walkies', 'toy_find_leash', 4), ('shelf', 'toy_find_shelf', 1), ('butterfly', 'toy_find_butterfly', 6)):
    s = Image.open(R2 + src + '.png').convert('RGBA')
    if n == 'shelf':
        for i, q in enumerate(('stick', 'cone', 'clover', 'coin', 'key', 'gem')): z = Image.open(R2 + f'toy_find_{q}.png').convert('RGBA'); c = (0, 2, 1, 3, 0, 2)[i]; s.alpha_composite(z, (5 + 90 * (2 * c + 1) // 8 - z.width // 2, 25 + 24 * (i // 2) - z.height))
    s = s.resize((s.width * k, s.height * k), 0); im = Image.new('RGBA', (116, 116), (0, 0, 0, 255)); im.alpha_composite(s, (58 - s.width // 2, 50 - s.height // 2)); im.convert('RGB').save(OUT + f'stat_{n}.png')
