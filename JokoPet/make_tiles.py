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
 'act':    ['.##.##.##.', '#tt#tt#tt#', '#tt#tt#tt#', '.##.##.##.', '..######..', '.#tttttt#.', '#tttttttt#', '#tttttttt#', '.#tt##tt#.', '..##..##..'],
}
LABEL = {'bond': 'Więź', 'hunger': 'Brzuszek', 'fun': 'Humor', 'energy': 'Energia', 'clean': 'Czystość', 'act': 'Akcje'}
f = ImageFont.truetype('C:/Windows/Fonts/tahomabd.ttf', 17)
for n, a in ART.items():
    w, h = max(map(len, a)), len(a); s = Image.new('RGBA', (w, h))
    for y, row in enumerate(a):
        for x, c in enumerate(row):
            if c != '.': s.putpixel((x, y), C[c] + (255,))
    k = 6 if n == 'act' else 4; s = s.resize((w * k, h * k), 0)
    im = Image.new('RGBA', (116, 116), (0, 0, 0, 255)); d = ImageDraw.Draw(im)
    im.alpha_composite(s, (58 - s.width // 2, 12) if n == 'act' else (31 - s.width // 2, 29 - s.height // 2 + 3))
    d.text((58, 72 if n != 'act' else 94), LABEL[n], font=f, fill=(255, 246, 230), anchor='mm')
    im.convert('RGB').save(OUT + f'stat_{n}.png')
