"""Tekstur prosedural yang bisa diulang tanpa sambungan (tileable): aspal, cat marka, beton,
paving, rumput, noda oli, penahan roda, panah (dipotong dari gambar referensi parkir),
plat nomor, gril. Semua digambar dari noise berlapis, bukan warna polos."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter

import os as _os
_REF_LOKAL = _os.path.join(_os.path.dirname(_os.path.abspath(__file__)), 'referensi_parkir.png')
REF_PARKIR = _REF_LOKAL if _os.path.exists(_REF_LOKAL) else '/mnt/user-data/attachments/5acd48e4-81c9-51e6-959c-6d8d1bf7d5a0/b6c11526-image.png'
FONT_B = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'

def _wrapnoise(rng, n, sigma):
    a = gaussian_filter(rng.normal(0, 1, (n, n)), sigma, mode='wrap')
    return a / (a.std() + 1e-9)

def _normal_dari_tinggi(h, kuat):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * kuat
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * kuat
    n = np.dstack([-dx, dy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8))

def _simpan(arr, path):
    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(path)

def aspal(folder, n=1024, seed=1):
    rng = np.random.default_rng(seed)
    halus = rng.normal(0, 1, (n, n))
    batu = np.zeros((n, n))
    k = int(n * n * 0.045)
    ys, xs = rng.integers(0, n, k), rng.integers(0, n, k)
    batu[ys, xs] = rng.choice([1.0, -0.7], k, p=[0.55, 0.45]) * rng.uniform(0.6, 1.4, k)
    batu = gaussian_filter(batu, 0.9, mode='wrap'); batu /= np.abs(batu).max() + 1e-9
    tengah = _wrapnoise(rng, n, 20); besar = _wrapnoise(rng, n, 110)
    c = 78 + 19 * halus + 105 * batu + 3.5 * tengah + 4 * besar
    rgb = np.dstack([c + 1, c, c + 3])
    _simpan(rgb, f'{folder}/aspal.png')
    tinggi = gaussian_filter(np.abs(batu) * 1.0 + 0.15 * halus, 0.8, mode='wrap')
    _normal_dari_tinggi(tinggi, 3.0).save(f'{folder}/aspal_normal.png')
    return rgb

def cat_marka(folder, n=512, seed=2):
    rng = np.random.default_rng(seed)
    aus = _wrapnoise(rng, n, 7) + 0.6 * _wrapnoise(rng, n, 2)
    m = np.clip((aus - 2.3) * 1.2, 0, 1)
    halus = rng.normal(0, 1, (n, n))
    c = 232 + 6 * halus
    c = c * (1 - 0.55 * m) + (90 + 20 * halus) * 0.55 * m
    _simpan(np.dstack([c, c, c - 3]), f'{folder}/cat_marka.png')

def beton(folder, n=512, seed=3):
    rng = np.random.default_rng(seed)
    halus = rng.normal(0, 1, (n, n))
    pori = (rng.random((n, n)) < 0.012).astype(float)
    pori = gaussian_filter(pori, 0.7, mode='wrap'); pori /= pori.max()
    belang = _wrapnoise(rng, n, 30)
    c = 172 + 6 * halus - 70 * pori + 9 * belang
    _simpan(np.dstack([c, c, c - 2]), f'{folder}/beton.png')
    _normal_dari_tinggi(gaussian_filter(-pori + 0.1 * halus, 0.8, mode='wrap'), 4.0).save(f'{folder}/beton_normal.png')
    c2 = 226 + 4 * halus - 35 * pori + 5 * belang      # beton dicat (median)
    _simpan(np.dstack([c2, c2, c2]), f'{folder}/beton_cat.png')

def penahan_roda(folder):
    rng = np.random.default_rng(4)
    w, h = 512, 64
    a = np.zeros((h, w, 3)) + [236, 188, 28]
    for k in range(4):
        if k % 2: a[:, k * 128:(k + 1) * 128] = [30, 30, 32]
    halus = rng.normal(0, 1, (h, w))[..., None]
    aus = gaussian_filter(rng.normal(0, 1, (h, w)), 4)
    aus = np.clip((aus / aus.std() - 1.4), 0, 1)[..., None]
    a = a + 8 * halus
    a = a * (1 - aus) + (150 + 6 * halus) * aus
    _simpan(a, f'{folder}/penahan_roda.png')

def noda_oli(folder, n=256, seed=5):
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    r = np.sqrt(x ** 2 + (y * 1.2) ** 2)
    bentuk = gaussian_filter(rng.normal(0, 1, (n, n)), 10)
    bentuk /= bentuk.std()
    alpha = np.clip((0.75 - r + 0.18 * bentuk) * 2.2, 0, 1) ** 1.3 * 0.55
    alpha *= 0.75 + 0.25 * np.clip(gaussian_filter(rng.normal(0, 1, (n, n)), 3) * 2, -1, 1)
    rgb = np.zeros((n, n, 3)) + [24, 23, 26]
    img = np.dstack([rgb, np.clip(alpha, 0, 1) * 255])
    Image.fromarray(img.clip(0, 255).astype(np.uint8), 'RGBA').save(f'{folder}/noda_oli.png')

def panah_dari_gambar(folder):
    """potong panah persis dari gambar referensi parkir -> tekstur RGBA cat putih"""
    ref = Image.open(REF_PARKIR).convert('RGB')
    for nama, box in (('panah_lurus', (636, 704, 736, 892)), ('panah_belok', (1112, 598, 1242, 760))):
        c = ref.crop(box)
        c = c.resize((c.width * 4, c.height * 4), Image.LANCZOS)
        a = np.array(c).astype(float).min(2)
        alpha = np.clip((a - 150) / 70, 0, 1)
        alpha = gaussian_filter(alpha, 1.2)
        rng = np.random.default_rng(6)
        aus = gaussian_filter(rng.normal(0, 1, alpha.shape), 6); aus /= aus.std()
        alpha *= np.clip(1.15 - 0.25 * np.clip(aus - 1.2, 0, 2), 0, 1)
        rgb = np.zeros(alpha.shape + (3,)) + 236
        Image.fromarray(np.dstack([rgb, alpha * 255]).clip(0, 255).astype(np.uint8), 'RGBA').save(f'{folder}/{nama}.png')

def paving(folder, n=1024, seed=7):
    """paving blok 20x10 cm pola susun bata, 1024 px = 2 m"""
    rng = np.random.default_rng(seed)
    rows, cols = 20, 10
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    rh = n / rows; cw = n / cols
    r = (yy // rh).astype(int)
    xs = (xx + (r % 2) * cw / 2) % n
    cidx = (xs // cw).astype(int)
    fy = (yy % rh) / rh; fx = (xs % cw) / cw
    tepi = np.minimum(np.minimum(fy, 1 - fy) * rh, np.minimum(fx, 1 - fx) * cw)
    nada = rng.normal(0, 1, (rows, cols + 1)) * 9
    warna_blok = nada[r, cidx]
    halus = rng.normal(0, 1, (n, n))
    belang = _wrapnoise(rng, n, 40)
    tinggi = np.clip(tepi / 4.0, 0, 1)
    c = 152 + warna_blok + 5 * halus + 6 * belang
    c = np.where(tepi < 2.2, 92 + 6 * halus, c * (0.86 + 0.14 * tinggi))
    _simpan(np.dstack([c + 2, c, c - 4]), f'{folder}/paving.png')
    _normal_dari_tinggi(gaussian_filter(tinggi + 0.05 * halus, 0.8, mode='wrap'), 2.5).save(f'{folder}/paving_normal.png')

def rumput(folder, n=1024, seed=8):
    rng = np.random.default_rng(seed)
    helai = gaussian_filter(rng.normal(0, 1, (n, n)), (2.2, 0.6), mode='wrap')
    helai /= helai.std()
    kecil = _wrapnoise(rng, n, 6); besar = _wrapnoise(rng, n, 80); kering = _wrapnoise(rng, n, 35)
    g = 98 + 18 * helai + 6 * kecil + 6 * besar
    r = 66 + 10 * helai + 7 * np.clip(kering, 0, 3) + 3 * besar
    b = 42 + 7 * helai
    _simpan(np.dstack([r, g, b]), f'{folder}/rumput.png')

def daun(folder, n=512, seed=9):
    """rimbun daun: gumpalan terang-gelap + bintik daun kecil"""
    rng = np.random.default_rng(seed)
    besar = _wrapnoise(rng, n, 9); kecil = _wrapnoise(rng, n, 2.2); bintik = rng.normal(0, 1, (n, n))
    terang = np.clip(0.55 + 0.25 * besar + 0.2 * kecil, 0, 1)
    g = 52 + 70 * terang + 6 * bintik
    r = 26 + 34 * terang + 10 * np.clip(_wrapnoise(rng, n, 25), 0, 2) + 4 * bintik
    b = 18 + 22 * terang + 3 * bintik
    gelap = np.clip((-kecil - 1.1) * 0.8, 0, 0.7)
    _simpan(np.dstack([r, g, b]) * (1 - gelap[..., None]), f'{folder}/daun.png')

def tekstur_parkir(folder):
    aspal(folder); cat_marka(folder); beton(folder); penahan_roda(folder); noda_oli(folder)
    panah_dari_gambar(folder); paving(folder); rumput(folder); daun(folder)

# ------------------------------------------------------------------ kendaraan
def plat(path, teks, kecil, w, h, fs):
    im = Image.new('RGB', (w, h), (246, 246, 244)); d = ImageDraw.Draw(im)
    d.rectangle([3, 3, w - 4, h - 4], outline=(20, 20, 22), width=max(3, h // 30))
    d.text((w // 2, int(h * 0.44)), teks, font=ImageFont.truetype(FONT_B, fs), fill=(18, 18, 20), anchor='mm')
    d.text((int(w * 0.86), int(h * 0.84)), kecil, font=ImageFont.truetype(FONT_B, max(10, fs // 4)), fill=(18, 18, 20), anchor='mm')
    im.save(path)

def gril(path, n=256):
    im = Image.new('RGB', (n, n), (40, 40, 42)); d = ImageDraw.Draw(im)
    s = 16
    for j in range(-1, n // s + 2):
        for i in range(-1, n // s + 2):
            cx = i * s * 1.5; cy = j * s * 1.732 + (i % 2) * s * 0.866
            pts = [(cx + s * 0.8 * np.cos(a), cy + s * 0.8 * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 7)[:-1]]
            d.polygon(pts, fill=(8, 8, 9))
    im.save(path)

def tekstur_kendaraan(folder):
    plat(f'{folder}/plat_mobil.png', 'KT 1234 AB', '12.29', 512, 176, 68)
    plat(f'{folder}/plat_motor.png', 'KT 4521 AV', '08.28', 320, 120, 42)
    gril(f'{folder}/gril.png')

if __name__ == '__main__':
    import sys, os
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    tekstur_parkir(out); tekstur_kendaraan(out)
