# Logo üretir: logo.png (1024), logo96.png, logo.ico
import glob, os
from PIL import Image, ImageDraw, ImageFont

here = os.path.dirname(os.path.abspath(__file__))
adaylar = [r"C:\Windows\Fonts\arialbd.ttf", r"C:\Windows\Fonts\segoeuib.ttf"] + \
    glob.glob('/usr/share/fonts/**/DejaVuSans-Bold.ttf', recursive=True)
fp = next(f for f in adaylar if os.path.exists(f))

S = 1024
im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
mask = Image.new('L', (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, S - 1, S - 1], 220, fill=255)
bg = Image.new('RGBA', (S, S))
bd = ImageDraw.Draw(bg)
bd.rectangle([0, 0, S, S], fill=(20, 24, 31, 255))
bd.polygon([(S, 0), (S, S), (0, S)], fill=(10, 92, 255, 255))
im.paste(bg, (0, 0), mask)
d = ImageDraw.Draw(im)

W = (255, 255, 255, 255)
# Flash bellek
d.rounded_rectangle([385, 130, 639, 330], 26, fill=W)
d.rectangle([445, 190, 485, 245], fill=(20, 24, 31, 255)); d.rectangle([539, 190, 579, 245], fill=(20, 24, 31, 255))
d.rounded_rectangle([310, 320, 714, 880], 70, fill=W)
# Üst üste katmanlar: kalıp
for i, y in enumerate((470, 580, 690)):
    d.rounded_rectangle([385, y, 639, y + 62], 20, fill=(10, 92, 255, 255) if i != 1 else (255, 150, 40, 255))
# Sağ altta programı ayırt eden rozet
d.ellipse([640, 640, 1010, 1010], fill=(20, 24, 31, 255)); d.ellipse([664, 664, 986, 986], fill=(255, 150, 40, 255))
f = ImageFont.truetype(fp, 230)
bb = d.textbbox((0, 0), 'M', font=f)
d.text((825 - (bb[0] + bb[2]) / 2, 825 - (bb[1] + bb[3]) / 2), 'M', font=f, fill=(20, 24, 31, 255))
im.save(os.path.join(here, 'logo.png'))

# ICO: küçük boyutlar BMP (Windows pencere/görev çubuğu için şart), 256 PNG
import io, struct
def bmp_girdi(img):
    w, h = img.size
    px = img.convert('RGBA').load()
    xor = bytearray()
    for y in range(h - 1, -1, -1):
        for x in range(w):
            r, g, b, a = px[x, y]
            xor += bytes((b, g, r, a))
    satir = ((w + 31) // 32) * 4
    and_mask = bytes(satir * h)
    bas = struct.pack('<IiiHHIIiiII', 40, w, h * 2, 1, 32, 0, len(xor) + len(and_mask), 0, 0, 0, 0)
    return bas + bytes(xor) + and_mask
girdiler = []
for n in (16, 20, 24, 32, 40, 48, 64, 128, 256):
    k = im.resize((n, n), Image.LANCZOS)
    if n == 256:
        bio = io.BytesIO(); k.save(bio, 'PNG'); veri = bio.getvalue()
    else:
        veri = bmp_girdi(k)
    girdiler.append((n, veri))
ust = struct.pack('<HHH', 0, 1, len(girdiler))
ofs = 6 + 16 * len(girdiler)
dizin = b''; govde = b''
for n, veri in girdiler:
    dizin += struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(veri), ofs + len(govde))
    govde += veri
open(os.path.join(here, 'logo.ico'), 'wb').write(ust + dizin + govde)
im.resize((96, 96), Image.LANCZOS).save(os.path.join(here, 'logo96.png'))
