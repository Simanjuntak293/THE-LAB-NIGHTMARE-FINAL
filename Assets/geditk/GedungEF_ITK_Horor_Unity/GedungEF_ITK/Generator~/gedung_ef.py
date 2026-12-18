#!/usr/bin/env python3
"""Gedung E & Gedung F - Institut Teknologi Kalimantan.
Model prosedural 3 lantai dari foto + denah jalur evakuasi. 1 unit = 1 m, Y-up.
Koordinat lokal tiap gedung: x = lebar (-15..15), z = panjang (0 = fasad depan/pintu masuk, -48 = belakang).
Gedung E di x=0, Gedung F digeser +50 m di sumbu x.
"""
import numpy as np, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tekstur_realistis import tekstur_parkir, tekstur_kendaraan
from contextlib import contextmanager
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = '/home/claude/GedungEF_ITK'
MODEL = ROOT + '/Model'
os.makedirs(MODEL, exist_ok=True)
FONT_B = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
FONT_R = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
NAMA = 'GedungEF_ITK'

# ------------------------------------------------------------------ material
MATS = {}
def M(name, rgb, a=1.0, tex=None, tile=2.0, sm=0.2, me=0.0, em=False, prev=None, nrm=None):
    MATS[name] = dict(kd=rgb, d=a, tex=tex, tile=tile, sm=sm, me=me, em=em, prev=prev or rgb, nrm=nrm)

M('Dinding_Putih',   (0.93, 0.91, 0.86), sm=0.15)
M('Dinding_Luar',    (0.95, 0.95, 0.94), sm=0.1)
M('Plafon',          (0.97, 0.97, 0.96), sm=0.05)
M('Beton',           (0.62, 0.62, 0.60), tile=4.0)
M('ACP_Abu',         (1, 1, 1), tex='acp_abu.png', tile=4.8, sm=0.45, me=0.3, prev=(0.47, 0.50, 0.56))
M('ACP_Tosca',       (1, 1, 1), tex='acp_tosca.png', tile=3.0, sm=0.5, me=0.2, prev=(0.05, 0.58, 0.58))
M('Tosca_Gedung',    (1, 1, 1), tex='tosca_gedung.png', sm=0.5, me=0.2, prev=(0.05, 0.58, 0.58))
M('Tosca_Frame',     (0.06, 0.55, 0.56), sm=0.5, me=0.2)
M('Huruf_Gelap',     (0.20, 0.22, 0.25), sm=0.4, me=0.5)
M('Atap_Metal',      (0.74, 0.76, 0.78), tile=4.0, sm=0.4, me=0.4)
M('Kaca',            (0.70, 0.82, 0.88), a=0.28, sm=0.95)
M('Kaca_Gelap',      (0.10, 0.14, 0.18), a=0.70, sm=0.95, me=0.2)
M('Frame_Putih',     (0.96, 0.96, 0.96), sm=0.3)
M('Kayu_Pintu',      (1, 1, 1), tex='kayu_pintu.png', tile=1.0, sm=0.35, prev=(0.80, 0.55, 0.30))
M('Stainless',       (0.86, 0.86, 0.88), sm=0.75, me=0.6)
M('Lantai_Atrium',   (1, 1, 1), tex='lantai_atrium.png', tile=4.8, sm=0.85, prev=(0.90, 0.90, 0.89))
M('Lantai_Keramik',  (1, 1, 1), tex='lantai_keramik.png', tile=1.2, sm=0.8, prev=(0.93, 0.92, 0.90))
M('Lantai_WC',       (1, 1, 1), tex='lantai_wc.png', tile=0.6, sm=0.5, prev=(0.62, 0.62, 0.63))
M('Marmer_WC',       (1, 1, 1), tex='marmer_wc.png', tile=1.2, sm=0.6, prev=(0.72, 0.64, 0.55))
M('Mozaik',          (1, 1, 1), tex='mozaik.png', tile=0.6, sm=0.7, prev=(0.55, 0.55, 0.55))
M('Plint_Hitam',     (0.07, 0.07, 0.08), sm=0.8)
M('Granit_Tangga',   (0.30, 0.31, 0.33), tile=1.0, sm=0.7)
M('Granit_Hitam',    (0.06, 0.06, 0.07), sm=0.85)
M('Lampu',           (1.0, 1.0, 0.96), em=True)
M('Exit_Hijau',      (1, 1, 1), tex='exit.png', em=True, prev=(0.05, 0.55, 0.25))
M('Papan_Nama',      (1, 1, 1), tex='papan_nama.png', prev=(0.06, 0.55, 0.56))
M('Papan_Toilet',    (1, 1, 1), tex='papan_toilet.png', prev=(0.0, 0.45, 0.8))
M('Tanda_APAR',      (1, 1, 1), tex='tanda_apar.png', prev=(0.85, 0.2, 0.2))
M('Kursi_Biru',      (0.12, 0.22, 0.62), sm=0.35)
M('Kursi_Lipat',     (0.07, 0.07, 0.08), sm=0.45, me=0.2)
M('Kursi_Merah',     (0.55, 0.07, 0.08), sm=0.35)
M('Meja_Lipat',      (0.93, 0.93, 0.92), sm=0.4)
M('Besi_Hitam',      (0.12, 0.12, 0.13), sm=0.5, me=0.6)
M('Besi_Abu',        (0.55, 0.56, 0.58), sm=0.5, me=0.6)
M('Papan_Tulis',     (0.98, 0.98, 0.98), sm=0.9)
M('Aluminium',       (0.76, 0.77, 0.79), sm=0.6, me=0.8)
M('Layar_Proyektor', (0.97, 0.97, 0.97), sm=0.1)
M('Kayu_Meja',       (0.80, 0.68, 0.52), sm=0.35)
M('Plastik_Hitam',   (0.06, 0.06, 0.07), sm=0.5)
M('AC_Putih',        (0.95, 0.95, 0.95), sm=0.4)
M('AC_Outdoor',      (0.80, 0.81, 0.82), sm=0.3, me=0.2)
M('Saklar_Putih',    (0.97, 0.97, 0.96), sm=0.5)
M('Porselen',        (0.98, 0.98, 0.98), sm=0.9)
M('Cermin',          (0.80, 0.86, 0.90), sm=0.97, me=0.75)
M('Partisi_WC',      (0.86, 0.81, 0.72), sm=0.4)
M('Ember_Biru',      (0.10, 0.35, 0.78), sm=0.5)
M('Galon_Biru',      (0.30, 0.58, 0.90), a=0.75, sm=0.9)
M('Sampah_Kuning',   (0.96, 0.78, 0.08), sm=0.4)
M('Rangka_Baja',     (0.95, 0.95, 0.95), sm=0.4, me=0.3)
M('Polikarbonat',    (0.62, 0.62, 0.90), a=0.45, sm=0.9)
M('APAR_Merah',      (0.80, 0.05, 0.05), sm=0.6)
M('Rumput',          (1, 1, 1), tex='rumput.png', tile=3.0, sm=0.05, prev=(0.36, 0.55, 0.22))
M('Paving',          (1, 1, 1), tex='paving.png', tile=2.0, sm=0.12, nrm='paving_normal.png', prev=(0.64, 0.62, 0.58))
M('Aspal',           (1, 1, 1), tex='aspal.png', tile=4.0, sm=0.12, nrm='aspal_normal.png', prev=(0.31, 0.31, 0.32))
M('Daun',            (1, 1, 1), tex='daun.png', tile=1.2, sm=0.1, prev=(0.16, 0.38, 0.17))
M('Batang',          (0.36, 0.26, 0.17), sm=0.1)
M('Papan_Hijau',     (0.08, 0.45, 0.28), sm=0.3)
M('Cat_Marka',       (1, 1, 1), tex='cat_marka.png', tile=1.0, sm=0.3, prev=(0.9, 0.9, 0.88))
M('Median_Cat',      (1, 1, 1), tex='beton_cat.png', tile=1.0, sm=0.2, prev=(0.88, 0.88, 0.87))
M('Kanstin',         (1, 1, 1), tex='beton.png', tile=1.0, sm=0.15, nrm='beton_normal.png', prev=(0.74, 0.74, 0.72))
M('Penahan_Roda',    (1, 1, 1), tex='penahan_roda.png', tile=1.6, sm=0.2, prev=(0.85, 0.75, 0.2))
M('Noda_Oli',        (1, 1, 1), a=0.97, tex='noda_oli.png', sm=0.6, prev=(0.15, 0.15, 0.15))
M('Panah_Lurus',     (1, 1, 1), a=0.97, tex='panah_lurus.png', sm=0.3, prev=(0.9, 0.9, 0.9))
M('Panah_Belok',     (1, 1, 1), a=0.97, tex='panah_belok.png', sm=0.3, prev=(0.9, 0.9, 0.9))
M('Papan_Parkir',    (1, 1, 1), tex='papan_parkir.png', prev=(0.1, 0.3, 0.7))
M('Penanda',         (1.0, 0.0, 1.0), a=0.0)
# material yang dibuat Unity saat runtime (tidak dipakai geometri)
M('Slide_E',         (1, 1, 1), tex='slide_E.png', em=True)
M('Slide_F',         (1, 1, 1), tex='slide_F.png', em=True)
M('Air',             (0.60, 0.80, 0.98), a=0.55, sm=0.95)
RUNTIME_ONLY = {'Slide_E', 'Slide_F', 'Air'}

# ------------------------------------------------------------------ tata ruang (dari denah evakuasi)
def rooms_of(f, side):
    """batas z ruang kelas di satu sisi koridor.
    Kiri: tangga depan (z 0..-8), WC (z -8..-16), kelas -16..-48.  Kanan: kelas 0..-32, WC (z -32..-40), tangga belakang (-40..-48)."""
    if side < 0:
        if f == 3: return [-16.0, -24.0, -32.0, -40.0, -48.0]
        return [-16.0, -26.667, -37.333, -48.0]
    return [0.0, -10.667, -21.333, -32.0]

# blok WC: toilet_blok() digambar di x 7..15, z -8..0 lalu dipindah dengan transformasi ini
# diputar 90 derajat: dinding berpintu (lokal x = 7) menjadi dinding z = -8 yang menghadap area tangga depan
def wc_depan(p): return np.array([p[2] - 7.0, p[1], -p[0] - 1.0])       # -> x -15..-7, z -16..-8
def wc_belakang(p): return rot180(wc_depan(p))                          # -> x 7..15, z -40..-32, pintu menghadap tangga belakang

def room_labels(Bc, f):
    """(side, z0, z1, label) urut nomor ruang"""
    out = []; n = 1
    zl = rooms_of(f, -1)
    for k in range(len(zl) - 1):
        out.append((-1, zl[k + 1], zl[k], f'{Bc}{f}{n:02d}')); n += 1
    zr = rooms_of(f, 1)
    for k in reversed(range(len(zr) - 1)):
        out.append((1, zr[k + 1], zr[k], f'{Bc}{f}{n:02d}')); n += 1
    return out

ROOM_LABELS = []
for _b in 'EF':
    for _f in (1, 2, 3):
        ROOM_LABELS += [r[3] for r in room_labels(_b, _f)]

# ------------------------------------------------------------------ tekstur
def make_textures():
    rng = np.random.default_rng(7)
    def noise(im, amp):
        a = np.array(im).astype(np.int16)
        a += rng.integers(-amp, amp + 1, size=(a.shape[0], a.shape[1], 1))
        return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    F = lambda s, b=True: ImageFont.truetype(FONT_B if b else FONT_R, s)
    s = 512; im = noise(Image.new('RGB', (s, s), (118, 124, 134)), 3); d = ImageDraw.Draw(im)
    for x in range(0, s, 128): d.rectangle([x, 0, x + 3, s], fill=(196, 200, 206))
    for y in range(0, s, 256): d.rectangle([0, y, s, y + 3], fill=(196, 200, 206))
    for y in range(128, s, 256): d.rectangle([128, y, 256, y + 3], fill=(196, 200, 206))
    im.save(f'{MODEL}/acp_abu.png')
    im = noise(Image.new('RGB', (s, s), (16, 150, 152)), 3); d = ImageDraw.Draw(im)
    for k in range(0, s, s // 3 + 1):
        d.rectangle([k, 0, k + 3, s], fill=(200, 235, 235)); d.rectangle([0, k, s, k + 3], fill=(200, 235, 235))
    im.save(f'{MODEL}/acp_tosca.png')
    W, H = 1024, 812
    im = noise(Image.new('RGB', (W, H), (16, 150, 152)), 3); d = ImageDraw.Draw(im)
    for k in range(7): d.rectangle([int(k * W / 7), 0, int(k * W / 7) + 3, H], fill=(200, 235, 235))
    for k in range(6): d.rectangle([0, int(k * H / 5.55), W, int(k * H / 5.55) + 3], fill=(200, 235, 235))
    d.text((W // 2 + 4, 116), 'G E D U N G', font=F(96), fill=(10, 90, 92), anchor='mm')
    d.text((W // 2, 112), 'G E D U N G', font=F(96), fill=(52, 58, 66), anchor='mm')
    im.save(f'{MODEL}/tosca_gedung.png')
    W = 1024; t = W // 8
    im = noise(Image.new('RGB', (W, W), (238, 238, 236)), 2); d = ImageDraw.Draw(im)
    dark = (70, 72, 76); c = W // 2
    d.polygon([(c, c - 2 * t), (c + t, c - t), (c, c), (c - t, c - t)], fill=dark)
    d.polygon([(c, c), (c + t, c + t), (c, c + 2 * t), (c - t, c + t)], fill=dark)
    for cx in (0, W):
        for cy in (0, W): d.polygon([(cx, cy - t), (cx + t, cy), (cx, cy + t), (cx - t, cy)], fill=dark)
    for k in range(0, W, t):
        d.line([k, 0, k, W], fill=(205, 205, 205), width=2); d.line([0, k, W, k], fill=(205, 205, 205), width=2)
    im.save(f'{MODEL}/lantai_atrium.png')
    im = noise(Image.new('RGB', (256, 256), (236, 234, 229)), 2); d = ImageDraw.Draw(im)
    for k in (0, 128): d.line([k, 0, k, 256], fill=(200, 198, 192), width=2); d.line([0, k, 256, k], fill=(200, 198, 192), width=2)
    im.save(f'{MODEL}/lantai_keramik.png')
    im = noise(Image.new('RGB', (256, 256), (150, 150, 152)), 6); d = ImageDraw.Draw(im)
    for k in (0, 128): d.line([k, 0, k, 256], fill=(105, 105, 108), width=3); d.line([0, k, 256, k], fill=(105, 105, 108), width=3)
    im.save(f'{MODEL}/lantai_wc.png')
    # travertine krem (foto toilet)
    a = np.zeros((512, 512, 3), np.float32) + np.array([190, 170, 148], np.float32)
    yy = np.arange(512)[:, None]
    streak = np.sin(yy / 2.6 + rng.normal(0, 0.6, (512, 1)).cumsum(0) * 0.05) * 9 + rng.normal(0, 4, (512, 512))
    a += streak[..., None] * np.array([1, 0.9, 0.8])
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8)); d = ImageDraw.Draw(im)
    for k in range(0, 512, 128): d.line([0, k, 512, k], fill=(140, 124, 106), width=2)
    for k in (0, 256): d.line([k, 0, k, 512], fill=(140, 124, 106), width=2)
    im.save(f'{MODEL}/marmer_wc.png')
    # mozaik abu-putih-hitam (aksen bilik)
    im = Image.new('RGB', (256, 256), (60, 60, 62)); d = ImageDraw.Draw(im)
    pal = [(235, 235, 232), (190, 190, 188), (140, 140, 142), (90, 90, 92), (210, 205, 198), (40, 40, 42)]
    for i in range(16):
        for j in range(16):
            d.rectangle([i * 16 + 1, j * 16 + 1, i * 16 + 15, j * 16 + 15], fill=pal[rng.integers(0, len(pal))])
    im.save(f'{MODEL}/mozaik.png')
    a = np.zeros((256, 256, 3), np.float32) + np.array([206, 146, 84], np.float32)
    xx = np.arange(256)[None, :]
    g = np.sin(xx / 2.3 + np.sin(np.arange(256)[:, None] / 40.0) * 2) * 9 + rng.normal(0, 3, (256, 256))
    a += g[..., None] * np.array([1, 0.8, 0.6])
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(f'{MODEL}/kayu_pintu.png')
    im = Image.new('RGB', (256, 96), (18, 140, 70)); d = ImageDraw.Draw(im)
    d.rectangle([4, 4, 251, 91], outline=(240, 255, 245), width=4)
    d.text((100, 48), 'EXIT', font=F(48), fill=(255, 255, 255), anchor='mm')
    d.polygon([(185, 36), (215, 48), (185, 60)], fill=(255, 255, 255)); d.rectangle([168, 44, 186, 52], fill=(255, 255, 255))
    im.save(f'{MODEL}/exit.png')
    # papan nomor ruang tosca (foto pintu F105 / E105)
    rows = (len(ROOM_LABELS) + 3) // 4
    im = Image.new('RGB', (1024, rows * 128), (20, 130, 135)); d = ImageDraw.Draw(im)
    for i, lab in enumerate(ROOM_LABELS):
        cx, cy = (i % 4) * 256, (i // 4) * 128
        d.rectangle([cx + 2, cy + 2, cx + 253, cy + 125], fill=(14, 150, 156), outline=(230, 250, 250), width=4)
        d.text((cx + 128, cy + 26), 'RUANG KELAS', font=F(18), fill=(225, 250, 250), anchor='mm')
        d.text((cx + 128, cy + 78), lab, font=F(64), fill=(255, 255, 255), anchor='mm')
    im.save(f'{MODEL}/papan_nama.png')
    # papan toilet biru: Mahasiswa (pria) / Mahasiswi (wanita)
    im = Image.new('RGB', (512, 256), (0, 115, 200)); d = ImageDraw.Draw(im)
    for r, (teks, pria) in enumerate((('Toilet\nMahasiswa', True), ('Toilet\nMahasiswi', False))):
        y0 = r * 128
        d.rectangle([2, y0 + 2, 509, y0 + 125], outline=(255, 255, 255), width=4)
        cx, cy = 64, y0 + 64
        d.ellipse([cx - 12, cy - 46, cx + 12, cy - 22], fill=(255, 255, 255))
        if pria: d.rectangle([cx - 18, cy - 18, cx + 18, cy + 14], fill=(255, 255, 255))
        else: d.polygon([(cx - 6, cy - 18), (cx + 6, cy - 18), (cx + 24, cy + 14), (cx - 24, cy + 14)], fill=(255, 255, 255))
        d.rectangle([cx - 13, cy + 14, cx - 4, cy + 50], fill=(255, 255, 255)); d.rectangle([cx + 4, cy + 14, cx + 13, cy + 50], fill=(255, 255, 255))
        d.multiline_text((300, cy), teks, font=F(40), fill=(255, 255, 255), anchor='mm', align='center', spacing=4)
    im.save(f'{MODEL}/papan_toilet.png')
    # tanda APAR segitiga merah
    im = Image.new('RGB', (256, 256), (245, 245, 243)); d = ImageDraw.Draw(im)
    d.polygon([(20, 30), (236, 30), (128, 236)], fill=(215, 40, 40)); d.polygon([(52, 48), (204, 48), (128, 196)], fill=(250, 250, 250))
    d.text((128, 92), 'APAR', font=F(40), fill=(215, 40, 40), anchor='mm')
    im.save(f'{MODEL}/tanda_apar.png')
    tekstur_parkir(MODEL); tekstur_kendaraan(MODEL)
    # rambu parkir
    im = Image.new('RGB', (256, 256), (20, 70, 170)); d = ImageDraw.Draw(im)
    d.rectangle([6, 6, 249, 249], outline=(255, 255, 255), width=8)
    d.text((128, 112), 'P', font=F(170), fill=(255, 255, 255), anchor='mm')
    d.text((128, 214), 'PARKIR', font=F(34), fill=(255, 255, 255), anchor='mm')
    im.save(f'{MODEL}/papan_parkir.png')
    # slide presentasi untuk proyektor
    for Bc in 'EF':
        W, H = 1600, 1000
        im = Image.new('RGB', (W, H), (248, 250, 252)); d = ImageDraw.Draw(im)
        d.rectangle([0, 0, W, 170], fill=(14, 120, 130)); d.rectangle([0, 170, W, 182], fill=(250, 190, 20))
        d.text((70, 85), 'INSTITUT TEKNOLOGI KALIMANTAN', font=F(64), fill=(255, 255, 255), anchor='lm')
        d.text((W // 2, 360), f'Selamat Datang di Gedung {Bc}', font=F(96), fill=(20, 40, 60), anchor='mm')
        d.text((W // 2, 480), 'Perkuliahan hari ini', font=F(56, False), fill=(60, 80, 100), anchor='mm')
        for k, t in enumerate(['1.  Pengantar materi', '2.  Diskusi kelompok', '3.  Tugas & kuis']):
            d.text((420, 600 + k * 90), t, font=F(52, False), fill=(40, 60, 80), anchor='lm')
        d.rectangle([0, H - 60, W, H], fill=(14, 120, 130))
        d.text((W - 40, H - 30), f'Gedung {Bc} - ITK Balikpapan', font=F(30, False), fill=(255, 255, 255), anchor='rm')
        im.save(f'{MODEL}/slide_{Bc}.png')

def label_uv(lab):
    i = ROOM_LABELS.index(lab); rows = (len(ROOM_LABELS) + 3) // 4; Ht = rows * 128
    cx, cy = (i % 4) * 256, (i // 4) * 128
    return (cx / 1024, 1 - (cy + 128) / Ht, (cx + 256) / 1024, 1 - cy / Ht)

# ------------------------------------------------------------------ geometri dasar + transformasi gedung
DATA = {}
OFF = np.zeros(3)
XF = None          # transformasi lokal tambahan (mis. putar 180 untuk blok toilet ke-2)
PFX = ''
BC = 'E'
NOPFX = ('Engsel_', 'Geser_', 'Penanda_', 'Saklar_', 'Keran_', 'Layar_', 'Proyektor_', 'Kursi_', 'Pintu', 'Tanah')

BROT = None       # rotasi gedung (Gedung F diputar 180 derajat menghadap Gedung E)

def T(p):
    p = np.asarray(p, float)
    if XF is not None: p = XF(p)
    if BROT is not None: p = BROT(p)
    return p + OFF

def putar180(p): return np.array([-p[0], p[1], -p[2]])

def rot180(p): return np.array([-p[0], p[1], -48.0 - p[2]])

@contextmanager
def lokal(xf):
    global XF
    old = XF; XF = xf
    try: yield
    finally: XF = old

@contextmanager
def gedung(Bc, off, rot=None):
    global OFF, PFX, BC, BROT
    o = (OFF.copy(), PFX, BC, BROT)
    OFF = np.array(off, float); PFX = Bc + '_'; BC = Bc; BROT = rot
    try: yield
    finally: OFF, PFX, BC, BROT = o

def newell(p):
    n = np.zeros(3)
    for i in range(len(p)):
        a, b = p[i], p[(i + 1) % len(p)]
        n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1])
    return n

def face(g, m, pts, center, uvs=None):
    pts = [T(p) for p in pts]
    if center is not None: center = T(center)
    n = newell(pts); ln = np.linalg.norm(n)
    if ln < 1e-10: return
    if center is not None and np.dot(n, sum(pts) / len(pts) - center) < 0:
        pts = pts[::-1]; n = -n
        if uvs: uvs = uvs[::-1]
    n = n / ln
    if uvs is None:
        t = MATS[m]['tile']; a = int(np.argmax(np.abs(n)))
        if a == 0:   uvs = [(-np.sign(n[0]) * p[2] / t, p[1] / t) for p in pts]
        elif a == 2: uvs = [(np.sign(n[2]) * p[0] / t, p[1] / t) for p in pts]
        else:        uvs = [(p[0] / t, p[2] / t) for p in pts]
    if not g.startswith(NOPFX): g = PFX + g
    DATA.setdefault(g, {}).setdefault(m, []).append((pts, uvs, n))

FACES6 = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
def hexa(g, m, v):
    v = [np.array(p, float) for p in v]; c = sum(v) / 8
    for idx in FACES6: face(g, m, [v[i] for i in idx], c)

def box(g, m, x0, y0, z0, x1, y1, z1):
    x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); z0, z1 = sorted((z0, z1))
    if min(x1 - x0, y1 - y0, z1 - z0) < 1e-6: return
    hexa(g, m, [(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1),
                (x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)])

def wbox(g, m, axis, a0, a1, c, t, y0, y1):
    if axis == 'x': box(g, m, a0, y0, c - t / 2, a1, y1, c + t / 2)
    else:           box(g, m, c - t / 2, y0, a0, c + t / 2, y1, a1)

def wall_h(g, m, axis, a0, a1, c, t, y0, y1, holes=()):
    cur = a0
    for s, e, hb, ht in sorted(holes):
        if s > cur: wbox(g, m, axis, cur, s, c, t, y0, y1)
        if hb > y0: wbox(g, m, axis, s, e, c, t, y0, hb)
        if ht < y1: wbox(g, m, axis, s, e, c, t, ht, y1)
        cur = e
    if cur < a1: wbox(g, m, axis, cur, a1, c, t, y0, y1)

def prism(g, m, poly, axis, c0, c1):
    def mp(a, b, c):
        return (a, b, c) if axis == 'z' else ((a, c, b) if axis == 'y' else (c, a, b))
    A = [mp(a, b, c0) for a, b in poly]; B = [mp(a, b, c1) for a, b in poly]
    cen = sum(np.array(p) for p in A + B) / (2 * len(A))
    face(g, m, A, cen); face(g, m, B, cen)
    for i in range(len(A)):
        j = (i + 1) % len(A); face(g, m, [A[i], A[j], B[j], B[i]], cen)

def cyl(g, m, axis, a, b, c0, c1, r, seg=8, rb=None):
    rb = r if rb is None else rb
    poly = [(a + r * math.cos(2 * math.pi * (i + .5) / seg), b + rb * math.sin(2 * math.pi * (i + .5) / seg)) for i in range(seg)]
    prism(g, m, poly, axis, c0, c1)

def cone(g, m, cx, cz, y0, y1, r, seg=8):
    base = [(cx + r * math.cos(2 * math.pi * i / seg), y0, cz + r * math.sin(2 * math.pi * i / seg)) for i in range(seg)]
    apex = (cx, y1, cz); cen = (cx, (y0 + y1) / 3, cz)
    face(g, m, base, cen)
    for i in range(seg): face(g, m, [base[i], base[(i + 1) % seg], apex], cen)

def bar3d(g, m, p0, p1, w):
    p0, p1 = np.array(p0, float), np.array(p1, float)
    d = p1 - p0; d /= np.linalg.norm(d)
    up = np.array([0, 1, 0]) if abs(d[1]) < 0.9 else np.array([1, 0, 0])
    u = np.cross(d, up); u = u / np.linalg.norm(u) * w / 2
    v = np.cross(d, u); v = v / np.linalg.norm(v) * w / 2
    L = [p0 + u + v, p0 - u + v, p0 - u - v, p0 + u - v]
    hexa(g, m, L + [p + (p1 - p0) for p in L])

def quad_sign(g, m, c, n, w, h, uvr):
    c = np.array(c, float); n = np.array(n, float); up = np.array([0, 1, 0.])
    r = np.cross(-n, up)
    u0, v0, u1, v1 = uvr
    pts = [c - r * w / 2 - up * h / 2, c + r * w / 2 - up * h / 2, c + r * w / 2 + up * h / 2, c - r * w / 2 + up * h / 2]
    face(g, m, pts, c - n, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])

def rect_minus(x0, x1, z0, z1, holes):
    xs = sorted({x0, x1, *[h[i] for h in holes for i in (0, 1) if x0 < h[i] < x1]})
    zs = sorted({z0, z1, *[h[i] for h in holes for i in (2, 3) if z0 < h[i] < z1]})
    out = []
    for i in range(len(zs) - 1):
        row = []
        for j in range(len(xs) - 1):
            cx, cz = (xs[j] + xs[j + 1]) / 2, (zs[i] + zs[i + 1]) / 2
            if not any(h[0] < cx < h[1] and h[2] < cz < h[3] for h in holes):
                if row and abs(row[-1][1] - xs[j]) < 1e-9: row[-1] = (row[-1][0], xs[j + 1])
                else: row.append((xs[j], xs[j + 1]))
        out += [(a, b, zs[i], zs[i + 1]) for a, b in row]
    return out

def window(g, axis, s, e, c, yb, yt, cols, rows, glass='Kaca', frame='Frame_Putih', ft=0.06, dep=0.14, tr=None):
    wbox(g, glass, axis, s, e, c, 0.02, yb, yt)
    wbox(g, frame, axis, s, s + ft, c, dep, yb, yt); wbox(g, frame, axis, e - ft, e, c, dep, yb, yt)
    wbox(g, frame, axis, s, e, c, dep, yb, yb + ft); wbox(g, frame, axis, s, e, c, dep, yt - ft, yt)
    for i in range(1, cols):
        p = s + (e - s) * i / cols; wbox(g, frame, axis, p - ft / 2, p + ft / 2, c, dep * 0.8, yb, yt)
    ys = tr if tr is not None else [yb + (yt - yb) * j / rows for j in range(1, rows)]
    for y in ys: wbox(g, frame, axis, s, e, c, dep * 0.8, y - ft / 2, y + ft / 2)

def marker(name, p):
    x, y, z = p; box(name, 'Penanda', x - 0.03, y - 0.03, z - 0.03, x + 0.03, y + 0.03, z + 0.03)

# ------------------------------------------------------------------ dimensi (m)
W = 15.0; LZ = 48.0; WT = 0.25
GF = 0.45; FH = 4.2
LV = [GF, GF + FH, GF + 2 * FH]
ROOF = GF + 3 * FH
CEIL = 3.5
ATR = (-4.0, 4.0, -40.0, -8.0)
# Tangga: lx = arah lebar (lajur naik 0..1.6, lajur turun 1.8..3.4, dinding 3.5), lz = arah naik (0..5.06, bordes 3.36..5.06).
# Diputar: kaki tangga menghadap lobi/bangku panjang (+x untuk tangga depan), naik ke arah dinding samping,
# lajur pertama menempel dinding depan (z = 0) sehingga pintu WC di dinding z = -8 tetap leluasa.
STAIRS = [dict(x0=-9.8, zs=-0.15, sx=-1, sz=-1, nama='Depan'), dict(x0=9.8, zs=-47.85, sx=1, sz=1, nama='Belakang')]
def stair_P(S, lx, y, lz): return (S['x0'] + S['sx'] * lz, y, S['zs'] + S['sz'] * lx)
def stair_hole(S):
    a = stair_P(S, 0, 0, 0); b = stair_P(S, 3.4, 0, 5.06)
    xa, xb = sorted((a[0], b[0])); za, zb = sorted((a[2], b[2]))
    return (xa, xb, za, zb)
SHOLES = [stair_hole(S) for S in STAIRS]

# ------------------------------------------------------------------ pintu
def door_leaf(name, axis, s, e, c, y0, hinge_min=True, kind='kayu', h=2.36):
    """name harus sudah memuat kode gedung (tidak diberi prefix otomatis)"""
    if kind == 'geser':
        off = -(e - s - 0.05) if hinge_min else (e - s - 0.05)
        mid = (s + e) / 2 + off
        marker('Geser_' + name, (mid, y0 + 1.2, c) if axis == 'x' else (c, y0 + 1.2, mid))
    else:
        hp = s if hinge_min else e
        marker('Engsel_' + name, (hp, y0 + 1.0, c) if axis == 'x' else (c, y0 + 1.0, hp))
    if kind == 'kayu':
        vs = s + (e - s) * (0.62 if hinge_min else 0.25); ve = vs + 0.11
        wall_h(name, 'Kayu_Pintu', axis, s, e, c, 0.045, y0, y0 + h, [(vs, ve, y0 + 0.95, y0 + 1.75)])
        wbox(name, 'Kaca', axis, vs, ve, c, 0.012, y0 + 0.95, y0 + 1.75)
    elif kind == 'kayu_wc':
        vs, ve = s + 0.15, e - 0.15
        wall_h(name, 'Kayu_Pintu', axis, s, e, c, 0.045, y0, y0 + h, [(vs, ve, y0 + 0.12, y0 + 0.4)])
        for k in range(5):
            yy = y0 + 0.14 + k * 0.055; wbox(name, 'Plastik_Hitam', axis, vs, ve, c, 0.035, yy, yy + 0.025)
    elif kind == 'wc':
        wbox(name, 'Partisi_WC', axis, s, e, c, 0.035, y0 + 0.15, y0 + h)
    elif kind == 'geser':
        wbox(name, 'Kaca', axis, s, e, c, 0.012, y0, y0 + h)
        for a, b in ((s, s + 0.06), (e - 0.06, e)): wbox(name, 'Aluminium', axis, a, b, c, 0.05, y0, y0 + h)
        wbox(name, 'Aluminium', axis, s, e, c, 0.05, y0, y0 + 0.12); wbox(name, 'Aluminium', axis, s, e, c, 0.05, y0 + h - 0.06, y0 + h)
    hp = e - 0.1 if hinge_min else s + 0.1
    if kind != 'geser':
        hy = y0 + 1.0
        wbox(name, 'Stainless', axis, hp - 0.025, hp + 0.025, c, 0.16, hy - 0.025, hy + 0.025)
        dd = -0.12 if hinge_min else 0.12
        for sg in (-1, 1):
            wbox(name, 'Stainless', axis, min(hp, hp + dd), max(hp, hp + dd), c + sg * 0.075, 0.02, hy - 0.015, hy + 0.015)

def door_frame(g, axis, s, e, c, y0, h=2.4, t=0.27):
    for a, b in ((s - 0.06, s), (e, e + 0.06)): wbox(g, 'Kayu_Pintu', axis, a, b, c, t, y0, y0 + h + 0.06)
    wbox(g, 'Kayu_Pintu', axis, s - 0.06, e + 0.06, c, t, y0 + h, y0 + h + 0.06)

# ------------------------------------------------------------------ furnitur
def kursi_kuliah(g, x, y, z):
    """kursi kuliah biru + meja lipat (Gedung E), menghadap +z"""
    box(g, 'Kursi_Biru', x - 0.22, y + 0.43, z - 0.22, x + 0.22, y + 0.48, z + 0.20)
    box(g, 'Kursi_Biru', x - 0.21, y + 0.52, z - 0.27, x + 0.21, y + 0.88, z - 0.22)
    for lx, lz in ((-0.19, 0.16), (0.19, 0.16), (-0.19, -0.2), (0.19, -0.2)):
        box(g, 'Besi_Hitam', x + lx - 0.013, y, z + lz - 0.013, x + lx + 0.013, y + 0.43, z + lz + 0.013)
    box(g, 'Meja_Lipat', x + 0.04, y + 0.70, z - 0.06, x + 0.36, y + 0.725, z + 0.30)
    box(g, 'Besi_Hitam', x + 0.27, y + 0.48, z - 0.12, x + 0.30, y + 0.70, z - 0.09)

def kursi_lipat(g, x, y, z):
    """kursi lipat hitam dengan papan tulis putih (Gedung F), menghadap +z"""
    box(g, 'Kursi_Lipat', x - 0.21, y + 0.44, z - 0.2, x + 0.21, y + 0.48, z + 0.2)
    box(g, 'Kursi_Lipat', x - 0.2, y + 0.6, z - 0.25, x + 0.2, y + 0.86, z - 0.21)
    for sx in (-1, 1):
        bar3d(g, 'Besi_Hitam', (x + sx * 0.2, y, z + 0.2), (x + sx * 0.2, y + 0.88, z - 0.24), 0.022)
        bar3d(g, 'Besi_Hitam', (x + sx * 0.2, y, z - 0.22), (x + sx * 0.2, y + 0.46, z + 0.12), 0.022)
    box(g, 'Meja_Lipat', x + 0.02, y + 0.70, z - 0.08, x + 0.38, y + 0.72, z + 0.26)
    box(g, 'Besi_Hitam', x + 0.2, y + 0.48, z - 0.12, x + 0.22, y + 0.70, z - 0.1)

def kursi_kantor(g, x, y, z, hadap=-1, mat='Kursi_Merah'):
    box(g, mat, x - 0.25, y + 0.45, z - 0.25, x + 0.25, y + 0.53, z + 0.25)
    zb = z - hadap * 0.25
    box(g, mat, x - 0.23, y + 0.58, zb - 0.03, x + 0.23, y + 1.05, zb + 0.03)
    cyl(g, 'Besi_Hitam', 'y', x, z, y + 0.08, y + 0.45, 0.03, 6)
    box(g, 'Besi_Hitam', x - 0.3, y + 0.03, z - 0.03, x + 0.3, y + 0.08, z + 0.03)
    box(g, 'Besi_Hitam', x - 0.03, y + 0.03, z - 0.3, x + 0.03, y + 0.08, z + 0.3)

def meja_dosen(g, x, y, z, lx=1.4, lz=0.7):
    box(g, 'Kayu_Meja', x - lx / 2, y + 0.72, z - lz / 2, x + lx / 2, y + 0.76, z + lz / 2)
    for sx in (-1, 1):
        xx = x + sx * (lx / 2 - 0.08)
        box(g, 'Besi_Abu', xx - 0.03, y, z - lz / 2 + 0.05, xx + 0.03, y + 0.72, z - lz / 2 + 0.11)
        box(g, 'Besi_Abu', xx - 0.03, y, z + lz / 2 - 0.11, xx + 0.03, y + 0.72, z + lz / 2 - 0.05)
        box(g, 'Besi_Abu', xx - 0.03, y + 0.02, z - lz / 2 + 0.05, xx + 0.03, y + 0.06, z + lz / 2 - 0.05)
    box(g, 'Kayu_Meja', x - lx / 2 + 0.05, y + 0.35, z + lz / 2 - 0.04, x + lx / 2 - 0.05, y + 0.72, z + lz / 2 - 0.02)

def bangku_tunggu(g, x, y, z, along='z', n=4):
    L = 0.6 * n
    if along == 'z':
        box(g, 'Stainless', x - 0.25, y + 0.42, z, x + 0.25, y + 0.46, z + L)
        box(g, 'Plastik_Hitam', x - 0.23, y + 0.46, z, x + 0.23, y + 0.5, z + L)
        for zz in (z + 0.2, z + L - 0.2): box(g, 'Stainless', x - 0.2, y, zz - 0.03, x + 0.2, y + 0.42, zz + 0.03)
    else:
        box(g, 'Stainless', x, y + 0.42, z - 0.25, x + L, y + 0.46, z + 0.25)
        box(g, 'Plastik_Hitam', x, y + 0.46, z - 0.23, x + L, y + 0.5, z + 0.23)
        for xx in (x + 0.2, x + L - 0.2): box(g, 'Stainless', xx - 0.03, y, z - 0.2, xx + 0.03, y + 0.42, z + 0.2)

def apar(g, x, y, z, nx):
    cyl(g, 'APAR_Merah', 'y', x, z, y + 0.95, y + 1.45, 0.08, 8)
    box(g, 'Plastik_Hitam', x - 0.02, y + 1.45, z - 0.02, x + 0.02, y + 1.53, z + 0.02)
    quad_sign(g, 'Tanda_APAR', (x - nx * 0.075, y + 1.85, z), (nx, 0, 0), 0.32, 0.32, (0, 0, 1, 1))

def tanaman_pot(g, x, y, z, s=1.0):
    cyl(g, 'Plastik_Hitam', 'y', x, z, y, y + 0.45 * s, 0.22 * s, 8)
    cone(g, 'Daun', x, z, y + 0.35 * s, y + 1.3 * s, 0.38 * s, 7)

def tempat_sampah(g, x, y, z):
    cyl(g, 'Sampah_Kuning', 'y', x, z, y, y + 0.62, 0.2, 10)
    cyl(g, 'Sampah_Kuning', 'y', x, z, y + 0.62, y + 0.68, 0.22, 10)

def exit_sign(g, c, n):
    c = np.array(c, float); n = np.array(n, float)
    if abs(n[0]) > 0.5: box(g, 'Plastik_Hitam', c[0] - n[0] * 0.03, c[1] - 0.11, c[2] - 0.2, c[0], c[1] + 0.11, c[2] + 0.2)
    else: box(g, 'Plastik_Hitam', c[0] - 0.2, c[1] - 0.11, c[2] - n[2] * 0.03, c[0] + 0.2, c[1] + 0.11, c[2])
    quad_sign(g, 'Exit_Hijau', c + n * 0.003, n, 0.38, 0.14, (0, 0, 1, 1))

def papan(g, mat, uvr, c, n, w=0.42, h=0.21):
    c = np.array(c, float); n = np.array(n, float)
    quad_sign(g, mat, c + n * 0.006, n, w, h, uvr)
    if abs(n[0]) > 0.5: box(g, 'Aluminium', c[0], c[1] - h / 2 - 0.01, c[2] - w / 2 - 0.01, c[0] + n[0] * 0.005, c[1] + h / 2 + 0.01, c[2] + w / 2 + 0.01)
    else: box(g, 'Aluminium', c[0] - w / 2 - 0.01, c[1] - h / 2 - 0.01, c[2], c[0] + w / 2 + 0.01, c[1] + h / 2 + 0.01, c[2] + n[2] * 0.005)

def dispenser(f, y0, x, z, nx):
    """dispenser galon (item interaktif: ambil air)"""
    name = f'Keran_{BC}_L{f}_Dispenser'
    box(name, 'AC_Putih', x - 0.16, y0, z - 0.16, x + 0.16, y0 + 1.0, z + 0.16)
    box(name, 'Plastik_Hitam', x - 0.13, y0 + 0.55, z - 0.17 * 0 - 0.13, x + 0.13, y0 + 0.57, z + 0.13)
    cyl(name, 'Galon_Biru', 'y', x, z, y0 + 1.0, y0 + 1.42, 0.14, 12)
    cyl(name, 'Galon_Biru', 'y', x, z, y0 + 1.42, y0 + 1.48, 0.06, 8)
    tx = x + nx * 0.18
    box(name, 'Stainless', min(x + nx * 0.16, tx), y0 + 0.82, z - 0.03, max(x + nx * 0.16, tx), y0 + 0.86, z + 0.03)
    marker(f'Penanda_Air_{BC}_L{f}_Dispenser', (tx, y0 + 0.81, z))
    marker(f'Penanda_AirBawah_{BC}_L{f}_Dispenser', (tx, y0 + 0.58, z))
    box(name, 'Plastik_Hitam', min(x + nx * 0.16, tx + nx * 0.06), y0 + 0.55, z - 0.1, max(x + nx * 0.16, tx + nx * 0.06), y0 + 0.57, z + 0.1)

# ------------------------------------------------------------------ lantai, plafon, struktur
def floors_and_slabs():
    for i, y in enumerate(LV + [ROOF]):
        holes = [] if i == 0 else [ATR] + (SHOLES if i in (1, 2) else [])
        if i == 3: holes = [ATR]
        g = 'Struktur'
        if i == 0:
            box(g, 'Beton', -W - WT / 2, 0, -LZ - WT / 2, W + WT / 2, y - 0.012, WT / 2)
        else:
            for a, b, c, d in rect_minus(-W - WT / 2, W + WT / 2, -LZ - WT / 2, WT / 2, holes):
                box(g, 'Plafon', a, y - 0.27, c, b, y - 0.012, d)
        if i == 3: break
        gl = f'L{i + 1}_Lantai'
        zones = [(-7.0, 7.0, -LZ + WT / 2, -WT / 2, 'Lantai_Atrium'),
                 (-W + WT / 2, -7.0, -8.0, -WT / 2, 'Lantai_Keramik'),
                 (-W + WT / 2, -7.0, -16.0, -8.0, 'Lantai_WC'),
                 (-W + WT / 2, -7.0, -LZ + WT / 2, -16.0, 'Lantai_Keramik'),
                 (7.0, W - WT / 2, -32.0, -WT / 2, 'Lantai_Keramik'),
                 (7.0, W - WT / 2, -40.0, -32.0, 'Lantai_WC'),
                 (7.0, W - WT / 2, -LZ + WT / 2, -40.0, 'Lantai_Keramik')]
        for x0, x1, z0, z1, mat in zones:
            for a, b, c, d in rect_minus(x0, x1, z0, z1, holes):
                box(gl, mat, a, y - 0.012, c, b, y, d)
        ch = [ATR] + (SHOLES if i < 2 else [])
        for a, b, c, d in rect_minus(-W + WT / 2, W - WT / 2, -LZ + WT / 2, -WT / 2, ch):
            box(f'L{i + 1}_Plafon', 'Plafon', a, y + CEIL, c, b, y + CEIL + 0.03, d)
    x0, x1, z0, z1 = ATR
    for y in LV[1:] + [ROOF]:
        for (a, b, c, d) in ((x0 - 0.2, x0, z0 - 0.2, z1 + 0.2), (x1, x1 + 0.2, z0 - 0.2, z1 + 0.2),
                             (x0, x1, z0 - 0.2, z0), (x0, x1, z1, z1 + 0.2)):
            box('Struktur', 'Plafon', a, y - 0.8, c, b, y + (0.1 if y < ROOF else 0), d)
    for z in (-8, -16, -24, -32, -40):
        for sx in (-1, 1):
            box('Struktur', 'Dinding_Putih', sx * 4.25 - 0.25, GF, z - 0.25, sx * 4.25 + 0.25, ROOF - 0.27, z + 0.25)
            for y in LV: box('Struktur', 'Plint_Hitam', sx * 4.25 - 0.27, y, z - 0.27, sx * 4.25 + 0.27, y + 0.1, z + 0.27)

def railing_line(g, p0, p1, y, h=1.05, spacing=1.6):
    p0, p1 = np.array(p0, float), np.array(p1, float)
    L = np.linalg.norm(p1 - p0); d = (p1 - p0) / L
    n = max(1, int(round(L / spacing)))
    for i in range(n + 1):
        p = p0 + d * L * i / n
        cyl(g, 'Stainless', 'y', p[0], p[1], y, y + h, 0.025, 8)
    ax = 'x' if abs(d[0]) > 0.5 else 'z'
    for k, yy in enumerate([y + 0.25, y + 0.5, y + 0.75, y + h]):
        r = 0.022 if k == 3 else 0.012
        if ax == 'x': cyl(g, 'Stainless', 'x', yy, p0[1], min(p0[0], p1[0]), max(p0[0], p1[0]), r, 8)
        else:         cyl(g, 'Stainless', 'z', p0[0], yy, min(p0[1], p1[1]), max(p0[1], p1[1]), r, 8)

def atrium_railings():
    x0, x1, z0, z1 = ATR
    for f in (2, 3):
        y = LV[f - 1] + 0.1; g = f'L{f}_Railing'
        railing_line(g, (x0 - 0.1, z0 - 0.1), (x0 - 0.1, z1 + 0.1), y)
        railing_line(g, (x1 + 0.1, z0 - 0.1), (x1 + 0.1, z1 + 0.1), y)
        railing_line(g, (x0 - 0.1, z0 - 0.1), (x1 + 0.1, z0 - 0.1), y)
        railing_line(g, (x0 - 0.1, z1 + 0.1), (x1 + 0.1, z1 + 0.1), y)

def stairs():
    for S in STAIRS:
        def P(lx, y, lz): return stair_P(S, lx, y, lz)
        def dinding_lx(g, lx, lz0, lz1, ya, yb):        # dinding tipis sejajar arah naik, pada posisi lebar lx
            a = P(lx, ya, lz0); b = P(lx, ya, lz1)
            wbox(g, 'Dinding_Putih', 'x', min(a[0], b[0]), max(a[0], b[0]), a[2], 0.2, ya, yb)
        def B(g, m, lx0, y0, lz0, lx1, y1, lz1):
            a = P(lx0, y0, lz0); b = P(lx1, y1, lz1); box(g, m, a[0], a[1], a[2], b[0], b[1], b[2])
        for fi in range(2):
            y0 = LV[fi]; g = f'L{fi + 1}_Tangga_{S["nama"]}'
            for i in range(12):
                top = y0 + (i + 1) * 0.175
                B(g, 'Granit_Tangga', 0, y0, i * 0.28, 1.6, top, (i + 1) * 0.28)
                B(g, 'Plint_Hitam', 0.02, top - 0.03, (i + 1) * 0.28 - 0.04, 1.58, top + 0.003, (i + 1) * 0.28 - 0.005)
                tb = y0 + 2.1 + (i + 1) * 0.175
                B(g, 'Granit_Tangga', 1.8, tb - 0.35, 3.36 - (i + 1) * 0.28, 3.4, tb, 3.36 - i * 0.28)
                B(g, 'Plint_Hitam', 1.82, tb - 0.03, 3.36 - (i + 1) * 0.28 + 0.005, 3.38, tb + 0.003, 3.36 - (i + 1) * 0.28 + 0.04)
            B(g, 'Granit_Tangga', -0.2, y0 + 2.1 - 0.25, 3.36, 3.4, y0 + 2.1, 5.06)
            for (lx, ya, yb, la, lb) in ((1.64, y0, y0 + 2.1, 0.0, 3.36), (1.76, y0 + 2.1, y0 + 4.2, 3.36, 0.0)):
                for k in range(4):
                    t = k / 3; lz = la + (lb - la) * t; yy = ya + (yb - ya) * t + 0.175
                    a = P(lx, yy, lz); cyl(g, 'Stainless', 'y', a[0], a[2], yy, yy + 0.95, 0.022, 8)
                for hh, r in ((0.95, 0.02), (0.6, 0.011), (0.3, 0.011)):
                    bar3d(g, 'Stainless', P(lx, ya + 0.175 + hh, la), P(lx, yb + 0.175 + hh, lb), r * 2)
            dinding_lx(g, 3.5, 0.2, 5.06, y0, y0 + FH - 0.27)
            # ruang di bawah tangga (foto): papan tulis bekas bersandar di dinding + meja lipat, galon di bawah bordes.
            # Hanya lantai dasar: di lantai 2 area ini adalah lubang tangga dari lantai 1 (barang akan menghalangi).
            gd = f'L{fi + 1}_Detail'
            if fi == 0:
                hexa(gd, 'Papan_Tulis', [P(3.08, y0 + 0.02, 0.45), P(3.11, y0 + 0.02, 0.45), P(3.11, y0 + 0.02, 2.35), P(3.08, y0 + 0.02, 2.35),
                                         P(3.36, y0 + 1.2, 0.45), P(3.39, y0 + 1.2, 0.45), P(3.39, y0 + 1.2, 2.35), P(3.36, y0 + 1.2, 2.35)])
                for (ly0, ly1) in ((0.02, 0.06), (1.16, 1.2)):
                    lx0 = 3.08 + 0.28 * ly0 / 1.18; lx1 = 3.08 + 0.28 * ly1 / 1.18
                    hexa(gd, 'Aluminium', [P(lx0 - 0.01, y0 + ly0, 0.43), P(lx0 + 0.04, y0 + ly0, 0.43), P(lx0 + 0.04, y0 + ly0, 2.37), P(lx0 - 0.01, y0 + ly0, 2.37),
                                           P(lx1 - 0.01, y0 + ly1, 0.43), P(lx1 + 0.04, y0 + ly1, 0.43), P(lx1 + 0.04, y0 + ly1, 2.37), P(lx1 - 0.01, y0 + ly1, 2.37)])
                B(gd, 'Meja_Lipat', 2.05, y0 + 0.72, 0.85, 2.7, y0 + 0.75, 1.95)
                for lz_ in (0.92, 1.88):
                    bar3d(gd, 'Besi_Hitam', P(2.1, y0, lz_), P(2.65, y0 + 0.72, lz_), 0.025)
                    bar3d(gd, 'Besi_Hitam', P(2.65, y0, lz_), P(2.1, y0 + 0.72, lz_), 0.025)
                for k, lx_ in enumerate((2.15, 2.47, 2.79)):
                    c = P(lx_, y0, 4.72 - (k % 2) * 0.06)
                    cyl(gd, 'Galon_Biru', 'y', c[0], c[2], y0, y0 + 0.42, 0.14, 12)
                    cyl(gd, 'Galon_Biru', 'y', c[0], c[2], y0 + 0.42, y0 + 0.5, 0.06, 8)
                    cyl(gd, 'Ember_Biru', 'y', c[0], c[2], y0 + 0.5, y0 + 0.53, 0.05, 8)
        y3 = LV[2]; g = f'L3_Tangga_{S["nama"]}'
        a = P(0.0, 0, -0.05); b = P(1.7, 0, -0.05)
        railing_line(g, (a[0], a[2]), (b[0], b[2]), y3, 1.05, 0.85)
        dinding_lx(g, 1.7, -0.05, 0.6, LV[1], y3)
        dinding_lx(g, 3.5, 0.2, 5.06, y3, y3 + FH - 0.27)
        for fi in range(3):
            c = P(1.7, LV[fi] + CEIL - 0.14, -1.5)                    # papan EXIT menggantung di plafon
            n_ = np.array(P(0, 0, -1)) - np.array(P(0, 0, 0))
            exit_sign(f'L{fi + 1}_Detail', (c[0], c[1], c[2]), tuple(n_))
            mk = P(1.7, LV[fi] + CEIL - 0.5, 2.5)
            marker(f'Penanda_Lampu_{BC}_L{fi + 1}_Tangga{S["nama"]}', mk)

# ------------------------------------------------------------------ ruang kelas
KURSI_KOLOM_U = [1.9, 2.65, 3.4, 5.85, 6.6, 7.35]   # 2 blok x 3 kursi, lorong tengah ~1.7 m
KURSI_LORONG_U = 4.62                                   # tengah lorong kursi
def KURSI_BARIS(z0, z1):
    out = []; zr = z1 - 3.4
    while zr >= z0 + 3.3: out.append(zr); zr -= 1.2
    return out

def kelas(f, y0, side, z0, z1, lab):
    X = f'{BC}_L{f}_{lab}'
    gW, gF = f'L{f}_Dinding', f'L{f}_Kelas_{lab}'
    xc = side * 11.0; xw = side * 7.0
    H = FH - 0.27; L = z1 - z0
    ds, de = z0 + 0.5, z0 + 2.3
    if L > 9.5: wins = [(z0 + 3.0, z0 + 5.4), (z0 + 6.2, z1 - 1.2)]
    else:       wins = [(z0 + 3.0, z1 - 0.9)]
    holes = [(ds, de, y0, y0 + 2.85)] + [(a, b, y0 + 0.95, y0 + 2.85) for a, b in wins]
    wall_h(gW, 'Dinding_Putih', 'z', z0, z1, xw, WT, y0, y0 + H, holes)
    for a, b in wins: window(gW, 'z', a, b, xw, y0 + 0.95, y0 + 2.85, max(2, round((b - a) / 1.2)), 3)
    # kusen pintu + boven kaca gelap berbingkai tosca (foto pintu kelas)
    door_frame(gW, 'z', ds, de, xw, y0)
    wbox(gW, 'Kaca_Gelap', 'z', ds - 0.06, de + 0.06, xw, 0.02, y0 + 2.46, y0 + 2.85)
    for a, b in ((ds - 0.06, ds), (de, de + 0.06)): wbox(gW, 'Tosca_Frame', 'z', a, b, xw, 0.27, y0 + 2.46, y0 + 2.85)
    wbox(gW, 'Tosca_Frame', 'z', ds - 0.06, de + 0.06, xw, 0.27, y0 + 2.79, y0 + 2.85)
    m = (ds + de) / 2
    door_leaf(f'Pintu_{X}_A', 'z', ds, m, xw, y0, True)
    door_leaf(f'Pintu_{X}_B', 'z', m, de, xw, y0, False)
    cx = xw - side * (WT / 2 + 0.006)
    wall_h(gW, 'Plint_Hitam', 'z', z0 + 0.1, z1 - 0.1, cx, 0.012, y0, y0 + 0.1, [(ds - 0.07, de + 0.07, y0, y0 + 0.2)])
    papan(gW, 'Papan_Nama', label_uv(lab), (xw - side * (WT / 2 + 0.002), y0 + 1.75, de + 0.4), (-side, 0, 0), 0.4, 0.2)
    # saklar lampu (item interaktif) di sisi dalam dekat pintu
    xs = xw + side * (WT / 2)
    sk = f'Saklar_{X}'
    box(sk, 'Saklar_Putih', xs, y0 + 1.3, de + 0.3, xs + side * 0.018, y0 + 1.42, de + 0.46)
    box(sk, 'Plastik_Hitam', xs + side * 0.018, y0 + 1.34, de + 0.33, xs + side * 0.026, y0 + 1.38, de + 0.37)
    box(sk, 'Plastik_Hitam', xs + side * 0.018, y0 + 1.34, de + 0.39, xs + side * 0.026, y0 + 1.38, de + 0.43)
    # dinding depan: 2 papan tulis + layar proyektor
    zf = z1 - (WT / 2 if z1 > -0.01 else 0.1)
    for dx in (-2.6, 2.6):
        box(gF, 'Aluminium', xc + dx - 1.15, y0 + 0.88, zf - 0.04, xc + dx + 1.15, y0 + 2.12, zf)
        box(gF, 'Papan_Tulis', xc + dx - 1.12, y0 + 0.91, zf - 0.045, xc + dx + 1.12, y0 + 2.09, zf - 0.035)
        box(gF, 'Aluminium', xc + dx - 1.1, y0 + 0.86, zf - 0.12, xc + dx + 1.1, y0 + 0.89, zf - 0.035)
        box(gF, 'Plastik_Hitam', xc + dx - 0.3, y0 + 0.895, zf - 0.1, xc + dx - 0.18, y0 + 0.92, zf - 0.07)   # spidol
    box(gF, 'Plastik_Hitam', xc - 1.3, y0 + 2.9, zf - 0.12, xc + 1.3, y0 + 3.02, zf)                       # kotak gulungan layar
    box(gF, 'Layar_Proyektor', xc - 1.25, y0 + 1.25, zf - 0.03, xc + 1.25, y0 + 2.9, zf - 0.02)
    quad_sign(f'Layar_{X}', 'Layar_Proyektor', (xc, y0 + 2.05, zf - 0.035), (0, 0, -1), 2.4, 1.5, (0, 0, 1, 1))
    marker(f'Penanda_Depan_{X}', (xc, y0, zf - 0.05))
    box(gF, 'AC_Putih', xc + side * 2.6 - 0.5, y0 + 2.75, zf - 0.22, xc + side * 2.6 + 0.5, y0 + 3.05, zf)
    box(gF, 'Plastik_Hitam', xc - side * 3.35 - 0.15, y0 + 2.55, zf - 0.22, xc - side * 3.35 + 0.15, y0 + 2.95, zf)
    # meja + kursi dosen
    gk = f'Kursi_{X}'
    meja_dosen(gF, xc + 2.0 * side, y0, z1 - 1.6)
    # (laptop buatan script dihapus: diganti model laptop asli "LaptopSET" yang hanya ada di meja dosen E101 - lihat PasangPerabotAsli)
    kursi_kantor(gk, xc + 2.0 * side, y0, z1 - 0.95, -1)
    # proyektor di atas tiang (foto) - item interaktif
    xin = -W + WT / 2 if side < 0 else 7.0 + WT / 2
    xp = xin + 3.32; zp = z1 - 2.25
    pj = f'Proyektor_{X}'
    for k in range(3):
        ang = 2 * math.pi * k / 3 + 0.5
        bar3d(pj, 'Besi_Hitam', (xp, y0 + 0.35, zp), (xp + 0.32 * math.cos(ang), y0 + 0.01, zp + 0.32 * math.sin(ang)), 0.025)
    cyl(pj, 'Besi_Hitam', 'y', xp, zp, y0 + 0.3, y0 + 1.12, 0.022, 6)
    box(pj, 'Besi_Hitam', xp - 0.2, y0 + 1.12, zp - 0.17, xp + 0.2, y0 + 1.14, zp + 0.17)
    box(pj, 'AC_Putih', xp - 0.16, y0 + 1.14, zp - 0.13, xp + 0.16, y0 + 1.25, zp + 0.12)
    cyl(pj, 'Plastik_Hitam', 'z', xp + 0.07, y0 + 1.195, zp + 0.12, zp + 0.145, 0.035, 8)
    marker(f'Penanda_Lensa_{X}', (xp + 0.07, y0 + 1.195, zp + 0.16))
    # AC split dinding + lampu
    xa = xw + side * (WT / 2)
    box(gF, 'AC_Putih', xa, y0 + 2.75, (z0 + z1) / 2 - 0.45, xa + side * 0.22, y0 + 3.05, (z0 + z1) / 2 + 0.45)
    marker(f'Penanda_Lampu_{X}', (xc, y0 + CEIL - 0.4, (z0 + z1) / 2))
    nl = max(2, int(L / 3.3))
    for i in (-1, 0, 1):
        for j in range(nl):
            zz = z1 - 1.8 - j * (L - 2.6) / max(1, nl - 1)
            box(gF, 'Lampu', xc + i * 2.5 - 0.6, y0 + CEIL - 0.015, zz - 0.15, xc + i * 2.5 + 0.6, y0 + CEIL, zz + 0.15)
    tempat_sampah(gF, xw + side * 0.4, y0, z1 - 0.4)
    # kursi mahasiswa
    # tertata & berjarak: lorong dekat pintu (~1.6 m), lorong tengah (~1.4 m) dan area belakang (dekat pintu) dibiarkan
    # kosong, supaya pemain & satpam (NavMesh, radius 0.5 m) bisa masuk dan berkeliling kelas.
    # u = jarak dari dinding koridor (dinding berpintu) ke dalam kelas
    kursi = kursi_kuliah if BC == 'E' else kursi_lipat
    for zr in KURSI_BARIS(z0, z1):
        for u in KURSI_KOLOM_U:
            kursi(gk, xw + side * u, y0, zr)

# ------------------------------------------------------------------ toilet pria & wanita
def kloset_duduk(g, x, y, zc):
    box(g, 'Porselen', 14.6, y + 0.40, zc - 0.21, 14.85, y + 0.82, zc + 0.21)
    cyl(g, 'Porselen', 'y', 14.25, zc, y, y + 0.40, 0.19, 10, 0.17)
    cyl(g, 'Porselen', 'y', 14.22, zc, y + 0.40, y + 0.43, 0.23, 10, 0.19)
    box(g, 'Stainless', 14.75, y + 0.6, zc + 0.3, 14.85, y + 0.7, zc + 0.36)

def kloset_jongkok(g, y, zc):
    box(g, 'Lantai_WC', 13.3, y, zc - 0.42, 14.84, y + 0.12, zc + 0.42)
    box(g, 'Porselen', 13.75, y + 0.12, zc - 0.22, 14.4, y + 0.15, zc + 0.22)
    cyl(g, 'Plastik_Hitam', 'y', 13.92, zc, y + 0.15, y + 0.152, 0.12, 10, 0.1)
    for s in (-1, 1): box(g, 'Porselen', 14.12, y + 0.15, zc + s * 0.2 - 0.06, 14.34, y + 0.17, zc + s * 0.2 + 0.06)
    cyl(g, 'Ember_Biru', 'y', 14.6, zc + 0.3 if zc < 0 else zc - 0.3, y + 0.12, y + 0.42, 0.15, 10)

def troli_pel(g, x, y, z, s=1):
    """troli pel: ember biru & merah, pemeras kuning, gagang pel bersandar (memanjang di x; dinding di arah s*z)"""
    Z = lambda dz: z + s * dz
    def bx(m, x0, y0_, dz0, x1, y1, dz1): box(g, m, x0, y0_, min(Z(dz0), Z(dz1)), x1, y1, max(Z(dz0), Z(dz1)))
    bx('Besi_Abu', x - 0.36, y + 0.07, -0.22, x + 0.36, y + 0.1, 0.22)
    for dx in (-0.32, 0.32):
        for dz in (-0.18, 0.18):
            cyl(g, 'Plastik_Hitam', 'x', y + 0.04, Z(dz), x + dx - 0.02, x + dx + 0.02, 0.04, 8)
    bx('Ember_Biru', x - 0.34, y + 0.1, -0.2, x - 0.01, y + 0.42, 0.2)
    bx('APAR_Merah', x + 0.01, y + 0.1, -0.2, x + 0.34, y + 0.42, 0.2)
    bx('Air', x - 0.32, y + 0.33, -0.18, x - 0.03, y + 0.36, 0.18)
    bx('Sampah_Kuning', x + 0.04, y + 0.42, -0.16, x + 0.3, y + 0.64, 0.12)
    bar3d(g, 'Besi_Hitam', (x + 0.17, y + 0.62, Z(-0.02)), (x - 0.15, y + 0.9, Z(-0.02)), 0.025)
    bar3d(g, 'Besi_Abu', (x - 0.36, y + 0.1, Z(0.2)), (x - 0.36, y + 0.95, Z(0.2)), 0.025)
    bar3d(g, 'Besi_Abu', (x - 0.36, y + 0.95, Z(0.2)), (x - 0.36, y + 0.95, Z(-0.2)), 0.025)
    # gagang pel dengan kepala pel di atas (disandarkan ke dinding)
    bar3d(g, 'Aluminium', (x + 0.3, y + 0.12, Z(-0.1)), (x + 0.52, y + 1.25, Z(0.18)), 0.03)
    bx('Kursi_Biru', x + 0.44, y + 1.2, 0.08, x + 0.66, y + 1.62, 0.26)

URINAL_X = (8.6, 9.6, 10.6)              # posisi urinal di WC pria (lokal blok WC)
WC_RUANG = ((-3.925, -0.125, False), (-7.875, -4.075, True))   # (zr0, zr1, pria) lokal blok WC
JUMLAH_BILIK = {False: 3, True: 2}          # wanita 3 bilik, pria 2 bilik

def toilet_blok(f, y0, T):
    """blok toilet di x 7..15, z -8..0 (lokal, dipindah lewat lokal()); T = 'T1' atau 'T2'"""
    gW, g = f'L{f}_Dinding', f'L{f}_Toilet_{T}'
    H = FH - 0.27
    dW = (-3.62, -2.32); dP = (-5.62, -4.32)          # lebar 1.3 m (muat Character Controller radius 0.5)
    wall_h(gW, 'Dinding_Putih', 'z', -8.0, 0.0, 7.0, WT, y0, y0 + H, [(dW[0], dW[1], y0, y0 + 2.4), (dP[0], dP[1], y0, y0 + 2.4)])
    wbox(gW, 'Dinding_Putih', 'x', 7.0, W, -4.0, 0.15, y0, y0 + H)
    for (a, b), nm, row in ((dW, 'Wanita', 1), (dP, 'Pria', 0)):
        door_frame(gW, 'z', a, b, 7.0, y0)
        door_leaf(f'Pintu_{BC}_L{f}_{T}_Toilet{nm}_A', 'z', a, b, 7.0, y0, True, 'kayu_wc')
        papan(gW, 'Papan_Toilet', (0, 1 - (row + 1) * 0.5, 1, 1 - row * 0.5), (7.0 - WT / 2 - 0.002, y0 + 1.7, (b + 0.45) if row else (a - 0.45)), (-1, 0, 0), 0.56, 0.14)
    hl = 2.6
    for zr0, zr1, door, pria in ((-3.925, -0.125, dW, False), (-7.875, -4.075, dP, True)):
        kode = 'P' if pria else 'W'
        wall_h(g, 'Marmer_WC', 'z', zr0, zr1, 7.0 + WT / 2 + 0.008, 0.016, y0, y0 + hl, [(door[0] - 0.07, door[1] + 0.07, y0, y0 + 2.47)])
        wbox(g, 'Marmer_WC', 'z', zr0, zr1, W - WT / 2 - 0.008, 0.016, y0, y0 + hl)
        wbox(g, 'Marmer_WC', 'x', 7.0 + WT / 2, W - WT / 2, zr0 + 0.008, 0.016, y0, y0 + hl)
        wbox(g, 'Marmer_WC', 'x', 7.0 + WT / 2, W - WT / 2, zr1 - 0.008, 0.016, y0, y0 + hl)
        # meja wastafel granit hitam + 2 wastafel bulat + cermin + tanaman
        zw = zr0 if pria else zr1; sg = 1 if pria else -1
        box(g, 'Granit_Hitam', 7.9, y0 + 0.80, zw, 10.6, y0 + 0.86, zw + sg * 0.55)
        box(g, 'Granit_Hitam', 7.9, y0 + 0.62, zw + sg * 0.53, 10.6, y0 + 0.86, zw + sg * 0.55)
        box(g, 'Cermin', 7.95, y0 + 1.1, zw + sg * 0.016, 10.55, y0 + 2.05, zw + sg * 0.026)
        tanaman_pot(g, 10.3, y0 + 0.86, zw + sg * 0.25, 0.35)
        for k, xs in enumerate((8.6, 9.7)):
            zc = zw + sg * 0.3
            cyl(g, 'Porselen', 'y', xs, zc, y0 + 0.86, y0 + 0.93, 0.22, 12)
            cyl(g, 'Plastik_Hitam', 'y', xs, zc, y0 + 0.93, y0 + 0.932, 0.04, 6)
            kr = f'Keran_{BC}_L{f}_{T}_{kode}{k + 1}'
            box(kr, 'Stainless', xs - 0.025, y0 + 0.86, zw + sg * 0.05, xs + 0.025, y0 + 1.06, zw + sg * 0.1)
            box(kr, 'Stainless', xs - 0.02, y0 + 1.03, zw + sg * 0.05, xs + 0.02, y0 + 1.06, zw + sg * 0.2)
            box(kr, 'Stainless', xs - 0.012, y0 + 1.06, zw + sg * 0.06, xs + 0.012, y0 + 1.14, zw + sg * 0.08)
            box(kr, 'Stainless', xs - 0.012, y0 + 1.12, zw + sg * 0.06, xs + 0.012, y0 + 1.14, zw + sg * 0.15)
            marker(f'Penanda_Air_{BC}_L{f}_{T}_{kode}{k + 1}', (xs, y0 + 1.025, zw + sg * 0.19))
            marker(f'Penanda_AirBawah_{BC}_L{f}_{T}_{kode}{k + 1}', (xs, y0 + 0.9, zw + sg * 0.19))
            box(g, 'Porselen', xs + 0.32, y0 + 0.86, zw + sg * 0.05, xs + 0.4, y0 + 1.06, zw + sg * 0.13)
        box(g, 'Aluminium', 10.9, y0 + 1.1, zw, 11.2, y0 + 1.5, zw + sg * 0.12)
        if pria:
            for xs in URINAL_X:
                # urinal buatan script dihapus: diganti model asli "UrinalFinal.fbx" (lihat PasangPerabotAsli)
                if xs < 10.5: box(g, 'Partisi_WC', xs + 0.47, y0 + 0.5, zr1 - 0.45, xs + 0.5, y0 + 1.5, zr1)
            jenis = ['duduk', 'jongkok']
        else:
            jenis = ['duduk', 'jongkok', 'jongkok']
        n = len(jenis); wz = (zr1 - zr0) / n
        for k in range(n):
            a, b = zr0 + k * wz, zr0 + (k + 1) * wz
            dw = min(0.7, wz - 0.4)
            wall_h(g, 'Partisi_WC', 'z', a, b, 12.0, 0.035, y0 + 0.15, y0 + 2.25, [(a + 0.2, a + 0.2 + dw, y0 + 0.1, y0 + 2.4)])
            door_leaf(f'Pintu_{BC}_L{f}_{T}_{kode}Bilik{k + 1}_A', 'z', a + 0.2, a + 0.2 + dw, 12.0, y0, True, 'wc', 2.25)
            cyl(g, 'Stainless', 'z', 12.0, y0 + 2.32, a, b, 0.025, 6)
            for ly in (a + 0.1, b - 0.1): cyl(g, 'Stainless', 'y', 12.0, ly, y0, y0 + 0.15, 0.025, 6)
            if k > 0: wall_h(g, 'Partisi_WC', 'x', 12.0, W - WT / 2, a, 0.035, y0 + 0.15, y0 + 2.25)
            zc = (a + b) / 2
            box(g, 'Mozaik', W - WT / 2 - 0.024, y0, a + 0.05, W - WT / 2 - 0.016, y0 + 2.1, b - 0.05)
            # kloset buatan script dihapus: diganti model asli "toilet.fbx" (lihat PasangPerabotAsli)
            cyl(g, 'Stainless', 'x', y0 + 0.75, zc + 0.3 * (1 if zc < -4 else -1), 14.8, 14.86, 0.03, 6)   # jet washer
        marker(f'Penanda_Lampu_{BC}_L{f}_{T}_{kode}', (10.0, y0 + CEIL - 0.4, (zr0 + zr1) / 2))
        for xx in (8.6, 10.6, 13.4):
            cyl(g, 'Lampu', 'y', xx, (zr0 + zr1) / 2, y0 + CEIL - 0.01, y0 + CEIL, 0.09, 8)

# ------------------------------------------------------------------ dinding luar & fasad
def exterior_walls():
    for f, y0 in enumerate(LV, start=1):
        g = f'L{f}_Dinding_Luar'; H = FH - 0.27
        for side in (-1, 1):
            xw = side * W; segs = []
            zl = rooms_of(f, side)
            for k in range(len(zl) - 1):
                z0, z1 = zl[k + 1], zl[k]
                if f == 1:
                    n = max(2, int((z1 - z0) / 3.4))
                    for j in range(n):
                        a = z0 + 1.0 + j * (z1 - z0 - 2.0) / n; segs.append((a, a + 1.8, 1.0, 2.8, 'L1'))
                else:
                    segs.append((z0 + 0.3, z1 - 0.3, 0.95, 3.2, 'R'))
            if side > 0:
                segs += [(-39.4, -37.6, 2.1, 2.8, 'T'), (-34.4, -32.6, 2.1, 2.8, 'T')]          # WC belakang
                segs += [(-47.6, -40.4, 0.12, FH - 0.42, 'K')]                                  # dinding kaca area tangga belakang
            else:
                segs += [(-10.4, -8.6, 2.1, 2.8, 'T'), (-15.4, -13.6, 2.1, 2.8, 'T')]          # WC depan
                segs += [(-7.6, -0.4, 0.12, FH - 0.42, 'K')]                                   # dinding kaca area tangga depan (foto)
            holes = [(a, b, y0 + yb, y0 + yt) for a, b, yb, yt, _ in segs]
            wall_h(g, 'Dinding_Luar', 'z', -LZ - WT / 2, WT / 2, xw, WT, y0, y0 + H, holes)
            for a, b, yb, yt, typ in segs:
                if typ == 'K':      # kaca bening setinggi lantai-plafon, bingkai putih, 3 baris panel
                    window(g, 'z', a, b, xw, y0 + yb, y0 + yt, max(3, round((b - a) / 1.2)), 3, 'Kaca', tr=[y0 + 1.15, y0 + 2.45])
                elif typ == 'R':
                    window(g, 'z', a, b, xw, y0 + yb, y0 + yt, max(2, round((b - a) / 1.33)), 2, 'Kaca_Gelap', tr=[y0 + 2.4])
                elif typ == 'T':
                    window(g, 'z', a, b, xw, y0 + yb, y0 + yt, 2, 1, 'Kaca_Gelap')
                else:
                    window(g, 'z', a, b, xw, y0 + yb, y0 + yt, 2, 3, 'Kaca_Gelap')
                    for k in range(1, 6):
                        zz = a + (b - a) * k / 6
                        box(g, 'Frame_Putih', xw + side * 0.14 - 0.015, y0 + yb, zz - 0.015, xw + side * 0.14 + 0.015, y0 + yt, zz + 0.015)
        wbox(g, 'Dinding_Luar', 'x', -W - WT / 2, -3.0, 0.0, WT, y0, y0 + H)
        wbox(g, 'Dinding_Luar', 'x', 5.0, W + WT / 2, 0.0, WT, y0, y0 + H)
        if f == 1:
            wall_h(g, 'Dinding_Luar', 'x', -3.0, 5.0, 0.0, WT, y0, y0 + H, [(-2.8, 4.8, y0, y0 + 3.4)])
            for a, b in ((-2.8, 0.6), (3.0, 4.8)): window(g, 'x', a, b, 0.0, y0, y0 + 3.4, 2, 2, 'Kaca', 'Aluminium', tr=[y0 + 2.45])
            window(g, 'x', 0.6, 3.0, 0.0, y0 + 2.45, y0 + 3.4, 2, 1, 'Kaca', 'Aluminium')
            box('Rel_PintuGeser', 'Aluminium', 0.0, y0 + 2.4, -0.25, 3.6, y0 + 2.5, -0.13)
            door_leaf(f'PintuGeser_{BC}_Utama_A', 'x', 0.6, 1.8, -0.2, y0, True, 'geser', 2.4)
            door_leaf(f'PintuGeser_{BC}_Utama_B', 'x', 1.8, 3.0, -0.2, y0, False, 'geser', 2.4)
        elif f == 2:
            wall_h(g, 'Dinding_Luar', 'x', -3.0, 5.0, 0.0, WT, y0, y0 + H, [(-2.8, -1.0, y0 + 0.9, y0 + 3.5)])
            window(g, 'x', -2.8, -1.0, 0.0, y0 + 0.9, y0 + 3.5, 2, 3)
        else:
            wall_h(g, 'Dinding_Luar', 'x', -3.0, 5.0, 0.0, WT, y0, y0 + H, [(-2.8, -1.0, y0 + 0.4, y0 + 1.2), (-2.8, 4.8, y0 + 1.5, y0 + 3.7)])
            window(g, 'x', -2.8, -1.0, 0.0, y0 + 0.4, y0 + 1.2, 2, 1)
            window(g, 'x', -2.8, 4.8, 0.0, y0 + 1.5, y0 + 3.7, 6, 2)
        wbox(g, 'Dinding_Luar', 'x', -W - WT / 2, -7.0, -LZ, WT, y0, y0 + H)
        wbox(g, 'Dinding_Luar', 'x', 7.0, W + WT / 2, -LZ, WT, y0, y0 + H)
        window(g, 'x', -7.0, 7.0, -LZ, y0, y0 + H, 10, 3, 'Kaca', tr=[y0 + 1.0, y0 + 3.0])
        gl = f'L{f}_Lampu'
        def di_lubang(x, z, m=0.3):     # lantai 1-2: plafon berlubang di atas tangga -> jangan pasang lampu di sana
            return f < 3 and any(xa - m <= x <= xb + m and za - m <= z <= zb + m for xa, xb, za, zb in SHOLES)
        for sx in (-1, 1):
            for z in np.arange(-9.5, -39.0, -2.7):
                cyl(gl, 'Lampu', 'y', sx * 5.5, z, y0 + CEIL - 0.01, y0 + CEIL, 0.08, 8)
        for x in (-5.5, -2.0, 2.0, 5.5):
            for z in (-2.0, -5.5, -42.0, -45.5):
                if di_lubang(x, z): continue
                cyl(gl, 'Lampu', 'y', x, z, y0 + CEIL - 0.01, y0 + CEIL, 0.08, 8)
        for x in (-12.5, -9.0, 9.0, 12.5):
            for z in (-43.0, -46.0) if x > 0 else (-2.0, -7.0):
                if di_lubang(x, z): continue
                cyl(gl, 'Lampu', 'y', x, z, y0 + CEIL - 0.01, y0 + CEIL, 0.08, 8)
        gd = f'L{f}_Detail'
        for sx in (-1, 1):
            zl = rooms_of(f, sx)
            for z in (zl[1] - 0.45, zl[2] - 0.45):
                apar(gd, sx * (7.0 - WT / 2 - 0.09), y0, z, -sx)
            if f > 1 and not (f == 3 and sx < 0): bangku_tunggu(gd, sx * 6.35, y0, -23.5, 'z', 3)
        dispenser(f, y0, -6.6, -15.1, 1)            # dekat pintu WC depan
        tempat_sampah(gd, 6.6, y0, -12.0)
        tempat_sampah(gd, -6.6, y0, -8.9)
        exit_sign(gd, (0.0, y0 + 2.9, -LZ + WT / 2 + 0.01), (0, 0, 1))
        for k, z in enumerate((-4.0, -16.0, -28.0, -44.0)):
            for sx in (-1, 1):
                if k == 0 and sx > 0: continue
                marker(f'Penanda_Lampu_{BC}_L{f}_Koridor{k}{"K" if sx < 0 else "N"}', (sx * 5.5, y0 + CEIL - 0.5, z))
        if f > 1:
            for side in (-1, 1):
                box('Fasad', 'Dinding_Luar', side * (W + WT / 2), y0 - 0.25, -LZ + 0.4, side * 16.05, y0 + 0.05, -0.4)
                for z in np.arange(-10.0, -39.0, -4.0):
                    xa = side * (W + WT / 2 + 0.1); xb = side * (W + WT / 2 + 0.38)
                    box('Fasad_AC', 'AC_Outdoor', xa, y0 + 0.05, z - 0.4, xb, y0 + 0.62, z + 0.4)
                    cyl('Fasad_AC', 'Plastik_Hitam', 'x', y0 + 0.335, z + 0.1, min(xb, xb + side * 0.005), max(xb, xb + side * 0.005), 0.2, 10)

def facade():
    g = 'Fasad'
    Ht = ROOF + 0.5
    for (xin, xob, xot) in ((-3.0, -15.15, -16.4), (5.0, 15.15, 16.4)):
        zb, zf0, zf1 = WT / 2, 0.4, 2.7
        hexa(g, 'ACP_Abu', [(xin, 0, zb), (xob, 0, zb), (xob, 0, zf0), (xin, 0, zf0),
                            (xin, Ht, zb), (xot, Ht, zb), (xot, Ht, zf1), (xin, Ht, zf1)])
    for (xin, xob, xot) in ((-7.0, -15.15, -16.4), (7.0, 15.15, 16.4)):
        zb, zf0, zf1 = -LZ - WT / 2, -LZ - 0.4, -LZ - 2.7
        hexa(g, 'ACP_Abu', [(xin, 0, zb), (xob, 0, zb), (xob, 0, zf0), (xin, 0, zf0),
                            (xin, Ht, zb), (xot, Ht, zb), (xot, Ht, zf1), (xin, Ht, zf1)])
    box(g, 'Dinding_Luar', -3.2, GF + FH, WT / 2, 5.2, GF + FH + 0.2, 0.9)
    gb = 'Fasad_Gedung'
    bx0, bx1, by0, by1, bz = -0.8, 6.2, LV[1], 10.2, 3.2
    box(gb, 'ACP_Tosca', bx0, by0, 0, bx1, by1, bz - 0.01)
    face(gb, 'Tosca_Gedung', [(bx0, by0, bz), (bx1, by0, bz), (bx1, by1, bz), (bx0, by1, bz)], (2.7, 7, 0),
         [(0, 0), (1, 0), (1, 1), (0, 1)])
    ex, ey = 1.9, by0 + 0.55
    bars = [(0, 0, 0.42, 3.4), (0, 1.5, 1.45, 1.9), (0, 2.98, 1.7, 3.4)]
    if BC == 'E': bars.append((0, 0, 1.7, 0.42))
    for (a, b, c, d) in bars:
        box(gb, 'Huruf_Gelap', ex + a, ey + b, bz, ex + c, ey + d, bz + 0.25)
    box(gb, 'ACP_Tosca', -1.9, LV[1] - 0.75, 0.0, 6.7, LV[1], 6.3)
    box(gb, 'Plafon', -1.75, LV[1] - 0.76, 0.0, 6.55, LV[1] - 0.74, 6.15)
    for x in (-1.3, 1.2, 3.7, 6.1):
        box(gb, 'Dinding_Luar', x - 0.22, GF, 5.4, x + 0.22, LV[1] - 0.75, 5.8)
    for x in (-1.3, 6.1):
        box(gb, 'Dinding_Luar', x - 0.22, GF, 1.0, x + 0.22, LV[1] - 0.75, 1.4)
    for x in (0.0, 2.4, 4.8):
        cyl(gb, 'Lampu', 'y', x, 3.2, LV[1] - 0.77, LV[1] - 0.76, 0.1, 8)
    box(gb, 'Granit_Tangga', -2.6, 0, 0.0, 7.4, GF, 6.8)
    for k in range(3):
        box(gb, 'Granit_Tangga', -2.6, 0, 6.8 + k * 0.3, 7.4, GF - (k + 1) * 0.15 + 0.0001, 7.1 + k * 0.3)
    box(gb, 'Granit_Tangga', 7.4, 0, 0.0, 9.0, 0.03, 7.7)
    hexa(gb, 'Granit_Tangga', [(7.4, 0, 6.8), (9.0, 0, 6.8), (9.0, 0, 0.6), (7.4, 0, 0.6),
                               (7.4, 0.03, 6.8), (9.0, 0.03, 6.8), (9.0, GF, 0.6), (7.4, GF, 0.6)])
    for xx in (7.45, 8.95):
        bar3d(gb, 'Stainless', (xx, 0.9, 6.8), (xx, GF + 0.9, 0.6), 0.045)
        for zz in (6.7, 3.7, 0.7):
            yy = GF * (6.8 - zz) / 6.2
            cyl(gb, 'Stainless', 'y', xx, zz, yy, yy + 0.9, 0.025, 8)
    holes = [ATR]
    for a, b, c, d in rect_minus(-16.6, 16.6, -LZ - 2.9, 2.9, holes):
        box('Atap', 'ACP_Abu', a, ROOF, c, b, ROOF + 0.45, d)
        box('Atap', 'Atap_Metal', a, ROOF + 0.45, c, b, ROOF + 0.5, d)
    x0, x1, z0, z1 = ATR; yb = ROOF + 0.5; ye = yb + 0.6; yr = ye + 1.3
    for (a, b, c, d) in ((x0 - 0.2, x0, z0 - 0.2, z1 + 0.2), (x1, x1 + 0.2, z0 - 0.2, z1 + 0.2),
                         (x0, x1, z0 - 0.2, z0), (x0, x1, z1, z1 + 0.2)):
        box('Atap_Skylight', 'Atap_Metal', a, ROOF, c, b, ye, d)
    gs = 'Atap_Skylight'
    for sgn in (-1, 1):
        xe = sgn * (x1 + 0.2)
        face(gs, 'Polikarbonat', [(xe, ye, z0 - 0.2), (0, yr, z0 - 0.2), (0, yr, z1 + 0.2), (xe, ye, z1 + 0.2)], (0, 0, -24))
        face(gs, 'Polikarbonat', [(xe, ye + 0.02, z0 - 0.2), (0, yr + 0.02, z0 - 0.2), (0, yr + 0.02, z1 + 0.2), (xe, ye + 0.02, z1 + 0.2)], (0, 100, -24))
    for zz in (z0 - 0.2, z1 + 0.2):
        face(gs, 'Polikarbonat', [(x0 - 0.2, ye, zz), (x1 + 0.2, ye, zz), (0, yr, zz)], (0, ye, -24))
        face(gs, 'Polikarbonat', [(x0 - 0.2, ye, zz + 0.01), (x1 + 0.2, ye, zz + 0.01), (0, yr, zz + 0.01)], (0, ye, -24 if zz > -24 else 100))
    def ytop(x): return ye + (yr - ye) * (1 - abs(x) / (x1 + 0.2)) - 0.12
    ybot = ye - 0.35
    for zz in np.arange(z1 - 0.1, z0, -2.0):
        bar3d(gs, 'Rangka_Baja', (x0, ybot, zz), (x1, ybot, zz), 0.07)
        bar3d(gs, 'Rangka_Baja', (x0, ytop(x0), zz), (0, ytop(0), zz), 0.08)
        bar3d(gs, 'Rangka_Baja', (0, ytop(0), zz), (x1, ytop(x1), zz), 0.08)
        bx = [-4, -2, 0, 2, 4]; tx = [-3, -1, 1, 3]
        for i in range(4):
            bar3d(gs, 'Rangka_Baja', (bx[i], ybot, zz), (tx[i], ytop(tx[i]), zz), 0.05)
            bar3d(gs, 'Rangka_Baja', (tx[i], ytop(tx[i]), zz), (bx[i + 1], ybot, zz), 0.05)
    for xx in (-3, -1, 0, 1, 3):
        bar3d(gs, 'Rangka_Baja', (xx, ytop(xx), z1 - 0.1), (xx, ytop(xx), z0 + 0.1), 0.06)
    for xx in (-4, -2, 0, 2, 4):
        bar3d(gs, 'Rangka_Baja', (xx, ybot, z1 - 0.1), (xx, ybot, z0 + 0.1), 0.05)
    for zz in (-5.0, -43.0):
        for xx in (-1.5, 1.5):
            cyl('Atap', 'Porselen', 'y', xx, zz, ROOF + 0.9, ROOF + 2.4, 0.75, 12)
            cone('Atap', 'Porselen', xx, zz, ROOF + 2.4, ROOF + 2.6, 0.75, 12)
        box('Atap', 'Besi_Hitam', -2.6, ROOF + 0.5, zz - 1.0, 2.6, ROOF + 0.9, zz + 1.0)
    for zz in np.arange(-12.0, -38.0, -6.5):
        for xx in (-9.0, 9.0):
            box('Atap', 'AC_Outdoor', xx - 0.8, ROOF + 0.5, zz - 0.5, xx + 0.8, ROOF + 1.4, zz + 0.5)

def site_gedung():
    g = 'Lingkungan'
    box(g, 'Paving', -17.5, -0.05, -50.5, 17.5, 0.0, 2.0)                 # selasar keliling
    box(g, 'Paving', -17.5, -0.05, 2.0, 21.0, 0.005, 8.6)                 # trotoar depan (sisi parkir)
    for (x, z, s_) in ((-6.0, 4.6, 0.6), (13.0, 5.0, 0.7)):
        cyl(g, 'Batang', 'y', x, z, 0, 1.4 * s_, 0.13 * s_, 6)
        for (r, y0, y1) in ((1.6, 1.0, 3.6), (1.25, 2.6, 5.0), (0.85, 4.0, 6.4)):
            cone(g, 'Daun', x, z, y0 * s_, y1 * s_, r * s_, 9)
    for x in np.arange(-14.0, -3.0, 1.6): cyl(g, 'Daun', 'y', x, 3.2, 0, 0.5, 0.45, 7)
    for z in np.arange(-6.0, -46.0, -3.0): cyl(g, 'Daun', 'y', 17.3, z, 0, 0.55, 0.5, 7)
    cyl(g, 'Besi_Hitam', 'y', 10.6, 7.6, 0, 2.6, 0.04, 6)
    box(g, 'Papan_Hijau', 10.15, 2.0, 7.55, 11.05, 2.9, 7.65)

# ------------------------------------------------------------------ halaman parkir di antara Gedung E dan F
# Tata letak mengikuti gambar referensi Parking-Area-Tex.png (1920x1080 px):
#   baris atas 9 petak mobil tegak lurus, jalur tengah lebar, dua blok 3 petak di kiri-kanan bawah,
#   median beton di tengah pintu masuk, panah lurus (keluar) dan panah belok (masuk).
# Pemetaan: piksel u (kiri->kanan) -> sumbu z (Gedung E -> Gedung F), piksel v (atas->bawah) -> sumbu -x
#   (bawah gambar = pintu masuk parkir di sisi jalan kampus barat).
JARAK_DEPAN = 44.0          # jarak fasad depan Gedung E ke fasad depan Gedung F (m)
PX_PER_M = 73.2             # skala gambar referensi (petak mobil = 2,7 m)
_S = 1.0 / PX_PER_M
P_ZC = JARAK_DEPAN / 2      # pusat parkir di sumbu z
P_XTOP = -5.25              # tepi atas gambar (sisi taman)
U_KIRI, U_KANAN = 60, 1856  # batas aspal di gambar (px)
PZ0, PZ1 = P_ZC + (U_KIRI - 958) * _S, P_ZC + (U_KANAN - 958) * _S
PX_MASUK = P_XTOP - 1080 * _S          # tepi bawah gambar (= -20.0)
KENDARAAN = []              # (jenis, tipe, warna, posisi, arah) -> jadi penanda untuk Unity

def pz(u): return P_ZC + (u - 958) * _S
def px(v): return P_XTOP - v * _S

def garis(g, u0, v0, u1, v1, w=0.10, y=0.024):
    """garis marka (permukaan atas saja) antara dua titik gambar"""
    x0, z0, x1, z1 = px(v0), pz(u0), px(v1), pz(u1)
    d = np.array([x1 - x0, z1 - z0]); L = np.linalg.norm(d); d /= L
    n = np.array([-d[1], d[0]]) * w / 2
    pts = [(x0 + n[0], y, z0 + n[1]), (x1 + n[0], y, z1 + n[1]), (x1 - n[0], y, z1 - n[1]), (x0 - n[0], y, z0 - n[1])]
    face(g, 'Cat_Marka', pts, (x0, y - 1, z0))

def decal(g, mat, u0, v0, u1, v1, y=0.027):
    """tempel potongan gambar (u0..u1, v0..v1 px) tepat di posisinya"""
    pts = [(px(v1), y, pz(u0)), (px(v1), y, pz(u1)), (px(v0), y, pz(u1)), (px(v0), y, pz(u0))]
    face(g, mat, pts, (px((v0 + v1) / 2), y - 1, pz((u0 + u1) / 2)), [(0, 0), (1, 0), (1, 1), (0, 1)])

def noda(g, x, z, rng, s=1.0):
    a = rng.uniform(0, math.pi); c, si = math.cos(a), math.sin(a)
    w, h = 0.9 * s * rng.uniform(0.7, 1.2), 0.7 * s * rng.uniform(0.7, 1.2)
    pts = [(x + c * dx - si * dz, 0.0205, z + si * dx + c * dz) for dx, dz in ((-w, -h), (w, -h), (w, h), (-w, h))]
    face(g, 'Noda_Oli', pts, (x, -1, z), [(0, 0), (1, 0), (1, 1), (0, 1)])

def lampu_jalan(g, x, z, arah):
    cyl(g, 'Besi_Abu', 'y', x, z, 0, 6.0, 0.07, 8)
    box(g, 'Besi_Abu', min(x, x + arah * 1.2), 5.9, z - 0.04, max(x, x + arah * 1.2), 5.98, z + 0.04)
    box(g, 'Besi_Abu', x + arah * 1.2 - 0.25, 5.8, z - 0.15, x + arah * 1.2 + 0.25, 5.95, z + 0.15)
    box(g, 'Lampu', x + arah * 1.2 - 0.22, 5.78, z - 0.12, x + arah * 1.2 + 0.22, 5.8, z + 0.12)

def lampu_parkir(g, x, z, arah_z):
    """tiang lampu parkir 8 m, lengan menghadap ke dalam parkiran (sumbu z)"""
    cyl(g, 'Besi_Abu', 'y', x, z, 0, 0.5, 0.16, 10)
    cyl(g, 'Besi_Abu', 'y', x, z, 0.5, 8.0, 0.075, 10)
    box(g, 'Besi_Abu', x - 0.04, 7.88, min(z, z + arah_z * 1.5), x + 0.04, 7.96, max(z, z + arah_z * 1.5))
    zz = z + arah_z * 1.5
    box(g, 'Besi_Abu', x - 0.22, 7.78, zz - 0.32, x + 0.22, 7.92, zz + 0.32)
    box(g, 'Lampu', x - 0.19, 7.765, zz - 0.28, x + 0.19, 7.78, zz + 0.28)

def pohon(g, x, z, s_=1.0):
    cyl(g, 'Batang', 'y', x, z, 0, 1.6 * s_, 0.15 * s_, 6)
    for (r, y0, y1) in ((1.8, 1.2, 3.9), (1.4, 2.9, 5.4), (0.9, 4.4, 6.8)):
        cone(g, 'Daun', x, z, y0 * s_, y1 * s_, r * s_, 9)

def semak(g, x0, x1, z0, z1, h=0.6):
    """pagar tanaman: badan + gundukan membulat di atas, tidak berbentuk balok rata"""
    box(g, 'Daun', x0, 0.0, z0, x1, h * 0.8, z1)
    xc = (x0 + x1) / 2; r = (x1 - x0) / 2
    n = max(1, int((z1 - z0) / 0.9))
    for k in range(n):
        za = z0 + (z1 - z0) * k / n; zb = z0 + (z1 - z0) * (k + 1) / n
        zm = (za + zb) / 2; tinggi = h * (0.95 + 0.12 * math.sin(k * 2.3))
        for t0, t1 in zip(np.linspace(0, math.pi, 7)[:-1], np.linspace(0, math.pi, 7)[1:]):
            xa_, ya_ = xc + r * 1.04 * math.cos(t0), h * 0.78 + (tinggi - h * 0.78) * math.sin(t0)
            xb_, yb_ = xc + r * 1.04 * math.cos(t1), h * 0.78 + (tinggi - h * 0.78) * math.sin(t1)
            face(g, 'Daun', [(xa_, ya_, za), (xb_, yb_, za), (xb_, yb_, zb), (xa_, ya_, zb)], (xc, h * 0.4, zm))
        for zz in (za, zb):
            pts = [(xc + r * 1.04 * math.cos(t), h * 0.78 + (tinggi - h * 0.78) * math.sin(t), zz) for t in np.linspace(0, math.pi, 7)]
            face(g, 'Daun', pts, (xc, h * 0.78, zm))

def halaman_parkir():
    rng = np.random.default_rng(11)
    KENDARAAN.clear()
    g = 'Parkir'; gm = 'Parkir_Marka'
    # aspal + akses ke jalan kampus (hanya di antara kedua blok bawah, seperti gambar)
    box(g, 'Aspal', PX_MASUK, -0.05, PZ0, P_XTOP, 0.015, PZ1)
    box(g, 'Aspal', -24.0, -0.05, pz(477) + 0.3, PX_MASUK, 0.015, pz(1442) - 0.3)
    # kanstin keliling (terbuka di pintu masuk)
    k = 'Kanstin'
    box(g, k, PX_MASUK, 0, PZ0 - 0.15, P_XTOP + 0.15, 0.15, PZ0)
    box(g, k, PX_MASUK, 0, PZ1, P_XTOP + 0.15, 0.15, PZ1 + 0.15)
    box(g, k, P_XTOP, 0, PZ0, P_XTOP + 0.15, 0.15, PZ1)
    box(g, k, PX_MASUK - 0.15, 0, PZ0 - 0.15, PX_MASUK, 0.15, pz(477) + 0.3)
    box(g, k, PX_MASUK - 0.15, 0, pz(1442) - 0.3, PX_MASUK, 0.15, PZ1 + 0.15)
    # garis tepi atas + 9 petak mobil (baris atas)
    us_atas = [65, 262, 460, 657, 856, 1055, 1253, 1450, 1647, 1844]
    garis(gm, 62, 7, 1854, 7)
    garis(gm, 62, 342, 1854, 342)
    for u in us_atas: garis(gm, u, 7, u, 342)
    # dua blok 3 petak (kiri bawah & kanan bawah)
    for (ua, ub, vs) in ((75, 477, (559, 722, 887, 1053)), (1442, 1843, (556, 719, 884, 1050))):
        for v in vs: garis(gm, ua, v, ub, v)
        garis(gm, ua, vs[0], ua, vs[-1]); garis(gm, ub, vs[0], ub, vs[-1])
    # panah (bentuk diambil persis dari gambar)
    decal(gm, 'Panah_Lurus', 636, 704, 736, 892)
    decal(gm, 'Panah_Belok', 1112, 598, 1242, 760)
    # median beton berujung bulat
    z0m, z1m, xa, xb = pz(888), pz(942), px(597), px(1062)
    r = (z1m - z0m) / 2; zc = (z0m + z1m) / 2
    poly = [(xa - r + r * math.cos(t), zc + r * math.sin(t)) for t in np.linspace(math.pi / 2, -math.pi / 2, 9)]
    poly += [(xb + r + r * math.cos(t), zc + r * math.sin(t)) for t in np.linspace(-math.pi / 2, -3 * math.pi / 2, 9)]
    prism(g, 'Median_Cat', poly[::-1], 'y', 0.0, 0.17)
    # penahan roda + noda oli di petak mobil, garis slot motor di petak tengah
    petak_motor = (3, 4, 5)
    for i in range(9):
        za, zb = pz(us_atas[i]), pz(us_atas[i + 1]); zc_ = (za + zb) / 2
        if i in petak_motor:
            for dz in (-(zb - za) / 6, (zb - za) / 6):
                garis(gm, (zc_ + dz - P_ZC) / _S + 958, 20, (zc_ + dz - P_ZC) / _S + 958, 330, 0.05)
            for _ in range(2): noda(g, rng.uniform(-9.5, -6.0), zc_ + rng.uniform(-0.8, 0.8), rng, 0.45)
            continue
        box(g, 'Penahan_Roda', P_XTOP - 0.85, 0.015, zc_ - 0.8, P_XTOP - 0.67, 0.13, zc_ + 0.8)
        if rng.random() < 0.75: noda(g, -7.4 + rng.uniform(-0.4, 0.4), zc_ + rng.uniform(-0.3, 0.3), rng)
    for (ua, ub, vs, ujung) in ((75, 477, (559, 722, 887, 1053), 'kiri'), (1442, 1843, (556, 719, 884, 1050), 'kanan')):
        for j in range(3):
            xc = (px(vs[j]) + px(vs[j + 1])) / 2
            zw = pz(ua) + 0.75 if ujung == 'kiri' else pz(ub) - 0.75
            box(g, 'Penahan_Roda', xc - 0.8, 0.015, zw - 0.09, xc + 0.8, 0.13, zw + 0.09)
            if rng.random() < 0.6: noda(g, xc, (pz(ua) + pz(ub)) / 2 + rng.uniform(-0.5, 0.5), rng)
    # ---- kendaraan (posisi + arah; modelnya dipasang oleh script Unity)
    L_mobil = {'H': 4.26, 'M': 4.42}
    isi_atas = {0: ('H', 'Putih', +1), 2: ('M', 'Silver', -1), 6: ('H', 'Merah', +1), 7: ('M', 'Hitam', +1), 8: ('H', 'AbuGelap', -1)}
    for i, (tipe, warna, hadap) in isi_atas.items():
        zc_ = (pz(us_atas[i]) + pz(us_atas[i + 1])) / 2
        xc = P_XTOP - 0.7 - L_mobil[tipe] / 2
        KENDARAAN.append(('Mobil', tipe, warna, (xc, 0.015, zc_), (xc + hadap * 3, 0.015, zc_)))
    isi_bawah = [((75, 477), (559, 722), 'H', 'Biru', -1), ((75, 477), (887, 1053), 'M', 'Putih', +1),
                 ((1442, 1843), (556, 719), 'M', 'Silver', +1), ((1442, 1843), (719, 884), 'H', 'Hitam', +1)]
    for (ua, ub), (va, vb), tipe, warna, hadap in isi_bawah:
        xc = (px(va) + px(vb)) / 2; zc_ = (pz(ua) + pz(ub)) / 2
        KENDARAAN.append(('Mobil', tipe, warna, (xc, 0.015, zc_), (xc, 0.015, zc_ + hadap * 3)))
    warna_motor = ['Hitam', 'Merah', 'Putih', 'Biru', 'Hitam', 'Merah', 'Putih']
    kosong = {(3, 1, 0), (4, 0, 2), (5, 1, 1), (5, 0, 0)}
    n = 0
    for i in petak_motor:
        za, zb = pz(us_atas[i]), pz(us_atas[i + 1])
        for baris, xc in enumerate((P_XTOP - 0.35 - 1.02, P_XTOP - 0.35 - 1.02 - 2.2)):
            for s_ in range(3):
                if (i, baris, s_) in kosong: continue
                zc_ = za + (zb - za) * (s_ + 0.5) / 3 + rng.normal(0, 0.04)
                x_ = xc + rng.normal(0, 0.06)
                yaw = rng.normal(0, 0.05)
                KENDARAAN.append(('Motor', 'S', warna_motor[n % len(warna_motor)], (x_, 0.015, zc_),
                                  (x_ - 3 * math.cos(yaw), 0.015, zc_ + 3 * math.sin(yaw))))
                n += 1
    # ---- tepi parkiran: lampu, pohon, rambu
    for zz, arah in ((PZ0 - 0.55, 1), (PZ1 + 0.55, -1)):
        for xx in (-8.6, -16.4):
            lampu_parkir('Parkir_Lampu', xx, zz, arah)
        pohon('Parkir', -12.5, zz, 0.75)
    for zz in (pz(250), pz(1650)):
        pohon('Parkir', -22.2, zz, 0.9)
    cyl(g, 'Besi_Abu', 'y', PX_MASUK - 0.9, pz(470), 0, 2.6, 0.04, 6)
    quad_sign(g, 'Papan_Parkir', (PX_MASUK - 0.95, 2.2, pz(470)), (-1, 0, 0), 0.7, 0.7, (0, 0, 1, 1))
    quad_sign(g, 'Papan_Parkir', (PX_MASUK - 0.85, 2.2, pz(470)), (1, 0, 0), 0.7, 0.7, (0, 0, 1, 1))
    # ---- taman antara parkiran dan jalur pejalan kaki E <-> F
    t = 'Taman'
    semak(t, P_XTOP + 0.2, P_XTOP + 0.9, PZ0, P_ZC - 0.8)
    semak(t, P_XTOP + 0.2, P_XTOP + 0.9, P_ZC + 0.8, PZ1)
    wx0, wx1 = -0.6, 4.2
    box(t, 'Paving', wx0, 0, 8.6, wx1, 0.12, JARAK_DEPAN - 8.6)
    for xx in (wx0, wx1): box(t, 'Kanstin', xx - 0.08, 0, 8.6, xx + 0.08, 0.15, JARAK_DEPAN - 8.6)
    box(t, 'Paving', P_XTOP + 0.15, 0, P_ZC - 0.8, wx0 - 0.08, 0.12, P_ZC + 0.8)        # jalan setapak dari parkiran
    for zz in np.arange(12.6, JARAK_DEPAN - 9.0, 8.0):
        lampu_jalan('Parkir_Lampu', wx1 + 0.3, zz, 1)
    for zz in (14.0, 30.0):
        bangku_tunggu(t, wx1 + 0.8, 0.0, zz - 1.2, 'z', 4)
    for (xx, zz, s_) in ((10.0, 13.5, 0.9), (16.0, 22.0, 1.0), (10.5, 30.5, 0.85), (20.5, 14.0, 0.8), (21.0, 30.0, 0.9), (-2.6, 13.0, 0.6), (-2.6, 31.0, 0.6)):
        pohon(t, xx, zz, s_)

def site_global():
    for gx in range(-80, 88, 28):
        for gz in range(-110, 150, 26):
            box('Tanah', 'Rumput', gx, -0.3, gz, gx + 28, -0.05, gz + 26)
    box('Tanah', 'Aspal', -32.0, -0.05, -60.0, -24.0, 0.015, JARAK_DEPAN + 60.0)    # jalan kampus samping
    halaman_parkir()
    for i, (jenis, tipe, warna, pos, arah) in enumerate(KENDARAAN, start=1):
        if jenis == 'Mobil':
            marker(f'Penanda_Mobil_{i:02d}_{tipe}_{warna}', pos); marker(f'Penanda_MobilArah_{i:02d}', arah)
        else:
            marker(f'Penanda_Motor_{i:02d}_{warna}', pos); marker(f'Penanda_MotorArah_{i:02d}', arah)

# ------------------------------------------------------------------ rakit satu gedung
def build_gedung(Bc, off, rot=None):
    with gedung(Bc, off, rot):
        floors_and_slabs(); atrium_railings(); stairs(); exterior_walls(); facade(); site_gedung()
        for f, y0 in enumerate(LV, start=1):
            for side in (-1, 1):
                for z in rooms_of(f, side):
                    if z > -0.01 or z < -LZ + 0.01: continue            # dinding luar sudah ada
                    wbox(f'L{f}_Dinding', 'Dinding_Putih', 'x', side * 7.0, side * (W - WT / 2), z, 0.2, y0, y0 + FH - 0.27)
            for side, za, zb in ((-1, -16.0, -8.0), (1, -40.0, -32.0)):    # dinding WC sisi koridor (pintu WC menghadap tangga)
                wbox(f'L{f}_Dinding', 'Dinding_Putih', 'z', za, zb, side * 7.0, 0.2, y0, y0 + FH - 0.27)
            for side, z0, z1, lab in room_labels(Bc, f):
                kelas(f, y0, side, z0, z1, lab)
            with lokal(wc_depan):
                toilet_blok(f, y0, 'T1')
            troli_pel(f'L{f}_Detail', -7.95, y0, -7.58, -1)               # troli pel di pojok depan WC
            with lokal(rot180):
                troli_pel(f'L{f}_Detail', -7.95, y0, -7.58, -1)
            with lokal(wc_belakang):
                toilet_blok(f, y0, 'T2')
            if f == 1:
                gd = 'L1_Detail'
                for z in (-14.0, -22.0, -30.0):
                    bangku_tunggu(gd, -2.5, y0, z, 'z', 4); bangku_tunggu(gd, 2.5, y0, z, 'z', 4)
                for p in ((-3.4, -9.0), (3.4, -9.0), (-3.4, -39.0), (3.4, -39.0)): tanaman_pot(gd, p[0], y0, p[1])
        marker(f'Penanda_Atrium_{Bc}', (0.0, 7.0, -24.0))

# Gedung E menghadap +z (fasad di z=0). Gedung F diputar 180 derajat, fasadnya di z=JARAK_DEPAN,
# pintu masuk keduanya segaris di x = 1.8 dan saling berhadapan di seberang halaman parkir.
GEDUNG = {'E': ((0.0, 0.0, 0.0), None), 'F': ((3.6, 0.0, JARAK_DEPAN), putar180)}

def ke_dunia(Bc, p):
    off, rot = GEDUNG[Bc]
    p = np.asarray(p, float)
    if rot is not None: p = rot(p)
    return tuple(p + np.array(off))

def build():
    make_textures()
    for Bc in 'EF': build_gedung(Bc, *GEDUNG[Bc])
    global PFX
    PFX = ''
    site_global()
    marker('Penanda_Spawn', (-2.3, 0.3, 22.0)); marker('Penanda_SpawnLihat', (-12.0, 1.3, 21.0))
    tur_e = [((-24, 12, 28), (1.8, 5, 0)), ((-6, 5, 24), (2.4, 5, 0)), ((2.4, 2.4, 13), (2.4, 2.4, 0)),
             ((2.4, 1.9, 2.5), (2.0, 2.2, -8)), ((1.0, 1.9, -7), (0, 4.5, -24)), ((0, 3.5, -18), (0, 14, -27)),
             ((0, 7.6, -24), (6, 6.4, -27)), ((5.4, 6.3, -24.5), (5.6, 6.3, -29)), ((5.6, 6.3, -27.9), (12, 6.0, -27.9)),
             ((8.6, 6.3, -27.6), (11, 5.6, -20)), ((13.6, 6.6, -28.6), (9.6, 5.4, -20.5)), ((12.0, 6.4, -24.0), (8, 6.0, -27.9)),
             ((5.6, 6.3, -27.9), (5.6, 6.3, -10)), ((5.6, 6.3, -6.2), (8.0, 6.2, -4.95)), ((6.2, 6.3, -4.95), (10, 6.0, -4.95)),
             ((8.6, 6.25, -5.2), (9.6, 5.5, -7.6)), ((9.8, 6.25, -4.6), (13.5, 5.3, -6.2)), ((6.0, 6.3, -4.95), (0, 6.5, -12)),
             ((-1.5, 10.6, -12), (0, 13, -30)), ((0, 12.0, -36), (0, 15, -22)), ((0, 22, -30), (2, 6, 20)),
             ((-12, 9, 14), (2, 2, 30))]
    tur_f = [((2.4, 2.4, 13), (2.4, 2.4, 0)), ((2.4, 1.9, 2.5), (2.0, 2.2, -8)),
             ((1.0, 1.9, -9), (-3, 2.0, -17.5)), ((-5.6, 2.1, -17.3), (-12, 2.0, -17.3)),
             ((-8.6, 2.1, -17.0), (-11, 1.4, -9)), ((-13.5, 2.5, -17.8), (-9.5, 1.3, -9.5)),
             ((-5.6, 2.1, -17.3), (-5.6, 2.1, -40)), ((-5.6, 2.1, -43.0), (-8.5, 2.0, -43.05)),
             ((-6.2, 2.1, -43.05), (-10, 1.8, -43.05)), ((-8.6, 2.0, -42.8), (-9.6, 1.2, -40.4)),
             ((-2, 6, -30), (0, 14, -24))]
    tour = tur_e + [(ke_dunia('F', p), ke_dunia('F', t)) for p, t in tur_f] + [((48, 34, 22), (2, 2, 22))]
    for i, (p, t) in enumerate(tour, start=1):
        marker(f'Penanda_Tur_{i:02d}', p); marker(f'Penanda_Lihat_{i:02d}', t)

# ------------------------------------------------------------------ ekspor
def export(glb_path=None):
    name = NAMA
    with open(f'{MODEL}/{name}.mtl', 'w') as f:
        for n, m in MATS.items():
            if n in RUNTIME_ONLY: continue
            kd = m['kd']
            f.write(f'newmtl {n}\nKa 0.1 0.1 0.1\nKd {kd[0]:.3f} {kd[1]:.3f} {kd[2]:.3f}\nKs 0.1 0.1 0.1\nNs {int(10 + m["sm"] * 200)}\nd {m["d"]}\nillum 2\n')
            if m['em']: f.write(f'Ke {kd[0]:.2f} {kd[1]:.2f} {kd[2]:.2f}\n')
            if m['tex']: f.write(f'map_Kd {m["tex"]}\n')
            if m.get('nrm'): f.write(f'map_Bump {m["nrm"]}\n')
            f.write('\n')
    vi, ti, ni = {}, {}, {}
    V, Tt, N, body = [], [], [], []
    def idx(d, L, key, line):
        if key not in d: d[key] = len(L) + 1; L.append(line)
        return d[key]
    nf = 0
    for g in sorted(DATA):
        body.append(f'o {g}\ng {g}')
        for m in sorted(DATA[g]):
            body.append(f'usemtl {m}')
            for pts, uvs, n in DATA[g][m]:
                k = (round(n[0], 3), round(n[1], 3), round(n[2], 3))
                nj = idx(ni, N, k, f'vn {k[0]} {k[1]} {k[2]}')
                ids = []
                for p, uv in zip(pts, uvs):
                    pk = (round(p[0], 4), round(p[1], 4), round(p[2], 4))
                    tk = (round(uv[0], 4), round(uv[1], 4))
                    ids.append(f'{idx(vi, V, pk, f"v {pk[0]} {pk[1]} {pk[2]}")}/{idx(ti, Tt, tk, f"vt {tk[0]} {tk[1]}")}/{nj}')
                body.append('f ' + ' '.join(ids)); nf += 1
    with open(f'{MODEL}/{name}.obj', 'w') as f:
        f.write(f'# Gedung E & Gedung F - Institut Teknologi Kalimantan (model prosedural)\n# 1 unit = 1 meter, Y-up\nmtllib {name}.mtl\n')
        f.write('\n'.join(V) + '\n' + '\n'.join(Tt) + '\n' + '\n'.join(N) + '\n' + '\n'.join(body) + '\n')
    import pecah_material
    npc = pecah_material.pecah(f'{MODEL}/{name}.obj')      # satu objek per material (lihat pecah_material.py)
    print('OBJ: verts', len(V), 'faces', nf, 'groups', len(DATA), 'pecahan', npc)
    if not glb_path: return
    import trimesh
    from trimesh.visual import TextureVisuals
    from trimesh.visual.material import PBRMaterial
    scene = trimesh.Scene(); imgs = {}; pbr = {}
    for mname, m in MATS.items():
        lin = [c ** 2.2 if m['tex'] is None else c for c in m['kd']] + [m['d']]
        kw = dict(baseColorFactor=[int(round(c * 255)) for c in lin], metallicFactor=m['me'], roughnessFactor=1 - m['sm'], name=mname)
        if m['d'] < 1: kw['alphaMode'] = 'BLEND'
        if m['tex']:
            if m['tex'] not in imgs: imgs[m['tex']] = Image.open(f'{MODEL}/{m["tex"]}').convert('RGB')
            kw['baseColorTexture'] = imgs[m['tex']]
        if m['em']: kw['emissiveFactor'] = [c ** 2.2 for c in m['kd']]
        pbr[mname] = kw
    for g in sorted(DATA):
        if g.startswith(('Penanda_', 'Engsel_', 'Geser_')): continue
        for m in sorted(DATA[g]):
            Vs, Ts, Fs, Ns = [], [], [], []
            for pts, uvs, n in DATA[g][m]:
                b = len(Vs)
                for p, uv in zip(pts, uvs): Vs.append(p); Ts.append(uv); Ns.append(n)
                for i in range(1, len(pts) - 1): Fs.append([b, b + i, b + i + 1])
            mesh = trimesh.Trimesh(vertices=np.array(Vs), faces=np.array(Fs), vertex_normals=np.array(Ns), process=False)
            mesh.visual = TextureVisuals(uv=np.array(Ts), material=PBRMaterial(**pbr[m]))
            scene.add_geometry(mesh, node_name=f'{g}__{m}', geom_name=f'{g}__{m}')
    scene.export(glb_path)
    print('GLB (preview) ok')

if __name__ == '__main__':
    build(); export(sys.argv[1] if len(sys.argv) > 1 else None)
