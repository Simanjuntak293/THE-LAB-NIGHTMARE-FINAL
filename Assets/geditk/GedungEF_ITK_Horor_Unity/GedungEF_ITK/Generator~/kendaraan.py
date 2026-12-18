#!/usr/bin/env python3
"""Model kendaraan prosedural (bukan kotak): mobil hatchback, mobil MPV, motor sport.
Bodi dibentuk dari irisan (loft) yang dihaluskan, normal halus (auto-smooth), kaca tembus pandang,
interior, velg berjari-jari, cakram rem, lampu, plat nomor.
Sumbu lokal: x = samping, y = atas, z = depan. Titik (0,0,0) = tanah di tengah kendaraan.
Motor dipisah per bagian agar bisa dianimasikan di Unity:
  Motor_Badan, Motor_Kemudi (garpu+setang), Motor_RodaDepan, Motor_RodaBelakang, Motor_Standar
  + penanda titik putar (Penanda_*)."""
import numpy as np, math, os, sys
from contextlib import contextmanager
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gedung_ef as G
from PIL import Image

M = G.M
M('Cat_Mobil',       (0.92, 0.92, 0.91), sm=0.88, me=0.35)
M('Cat_Motor',       (0.07, 0.07, 0.08), sm=0.88, me=0.45)
M('Kaca_Mobil',      (0.05, 0.07, 0.09), a=0.72, sm=0.97, me=0.2)
M('Kaca_Visor',      (0.10, 0.12, 0.14), a=0.5, sm=0.97)
M('Karet_Hitam',     (0.035, 0.035, 0.037), sm=0.25)
M('Bawah_Mobil',     (0.04, 0.04, 0.045), sm=0.1)
M('Trim_Hitam',      (0.015, 0.015, 0.018), sm=0.9, me=0.1)
M('Velg',            (0.74, 0.75, 0.77), sm=0.85, me=0.9)
M('Velg_Gelap',      (0.12, 0.12, 0.13), sm=0.6, me=0.7)
M('Velg_Motor',      (0.06, 0.06, 0.065), sm=0.75, me=0.5)
M('Rem_Cakram',      (0.60, 0.60, 0.62), sm=0.6, me=0.95)
M('Kaliper',         (0.78, 0.10, 0.07), sm=0.65, me=0.2)
M('Lampu_Depan',     (0.92, 0.93, 0.96), sm=0.97, me=0.6)
M('Lampu_Belakang',  (0.62, 0.03, 0.03), sm=0.95)
M('Sein',            (0.98, 0.55, 0.06), sm=0.95)
M('Krom',            (0.88, 0.89, 0.91), sm=0.97, me=1.0)
M('Interior_Gelap',  (0.10, 0.10, 0.11), sm=0.15)
M('Plat_Mobil',      (1, 1, 1), tex='plat_mobil.png', sm=0.4)
M('Plat_Motor',      (1, 1, 1), tex='plat_motor.png', sm=0.4)
M('Gril',            (1, 1, 1), tex='gril.png', tile=0.35, sm=0.5, prev=(0.04, 0.04, 0.045))
M('Mesin',           (0.33, 0.33, 0.35), sm=0.55, me=0.75)
M('Rangka',          (0.68, 0.69, 0.71), sm=0.65, me=0.85)
M('Garpu',           (0.82, 0.62, 0.18), sm=0.85, me=0.95)
M('Knalpot',         (0.10, 0.10, 0.11), sm=0.7, me=0.6)
M('Jok',             (0.045, 0.045, 0.05), sm=0.35)
M('Rantai',          (0.30, 0.30, 0.31), sm=0.5, me=0.85)
M('Instrumen',       (0.02, 0.03, 0.04), sm=0.95)

MAT_KENDARAAN = ['Cat_Mobil', 'Cat_Motor', 'Kaca_Mobil', 'Kaca_Visor', 'Karet_Hitam', 'Bawah_Mobil', 'Trim_Hitam', 'Velg',
                 'Velg_Gelap', 'Velg_Motor', 'Rem_Cakram', 'Kaliper', 'Lampu_Depan', 'Lampu_Belakang', 'Sein', 'Krom',
                 'Interior_Gelap', 'Plat_Mobil', 'Plat_Motor', 'Gril', 'Mesin', 'Rangka', 'Garpu', 'Knalpot', 'Jok',
                 'Rantai', 'Instrumen', 'Plastik_Hitam', 'Cermin', 'Penanda']

@contextmanager
def wadah():
    """kumpulkan geometri ke DATA tersendiri (tanpa transformasi gedung)"""
    simpan = (G.DATA, G.OFF, G.XF, G.BROT, G.PFX)
    G.DATA = {}; G.OFF = np.zeros(3); G.XF = None; G.BROT = None; G.PFX = ''
    try: yield G.DATA
    finally: G.DATA, G.OFF, G.XF, G.BROT, G.PFX = simpan

# ------------------------------------------------------------------ alat bantu bentuk
class Loft:
    """permukaan dari irisan-irisan berurutan sepanjang z; tiap irisan = cincin titik (x, y)"""
    def __init__(self, zs, cincin):
        self.zs = np.array(zs, float); self.c = [np.array(r, float) for r in cincin]; self.n = len(cincin[0])

    def titik(self, i, j): r = self.c[i][j % self.n]; return np.array([r[0], r[1], self.zs[i]])

    def bangun(self, g, matfn, tutup_awal=None, tutup_akhir=None):
        for i in range(len(self.zs) - 1):
            pusat_i = np.array([0.0, (self.c[i][:, 1].mean() + self.c[i + 1][:, 1].mean()) / 2, (self.zs[i] + self.zs[i + 1]) / 2])
            pusat_i[0] = (self.c[i][:, 0].mean() + self.c[i + 1][:, 0].mean()) / 2
            for j in range(self.n):
                pts = [self.titik(i, j), self.titik(i, j + 1), self.titik(i + 1, j + 1), self.titik(i + 1, j)]
                m = matfn(i, j)
                if m: G.face(g, m, pts, pusat_i)
        for idx, mat, arah in ((0, tutup_awal, -1), (len(self.zs) - 1, tutup_akhir, 1)):
            if not mat: continue
            r = self.c[idx]; z = self.zs[idx]
            cx, cy = r[:, 0].mean(), r[:, 1].mean()
            for j in range(self.n):
                pts = [(cx, cy, z), (r[j][0], r[j][1], z), (r[(j + 1) % self.n][0], r[(j + 1) % self.n][1], z)]
                G.face(g, mat, pts, (cx, cy, z - arah * 0.5))

    def sampel(self, z, t):
        i = int(np.clip(np.searchsorted(self.zs, z) - 1, 0, len(self.zs) - 2))
        f = (z - self.zs[i]) / (self.zs[i + 1] - self.zs[i])
        j = int(math.floor(t)) % self.n; ft = t - math.floor(t)
        def p(ii):
            a, b = self.c[ii][j], self.c[ii][(j + 1) % self.n]
            q = a + (b - a) * ft
            return np.array([q[0], q[1], self.zs[ii]])
        return p(i) * (1 - f) + p(i + 1) * f

    def normal(self, z, t):
        e = 0.01
        dz = self.sampel(z + e, t) - self.sampel(z - e, t)
        dt = self.sampel(z, t + 0.05) - self.sampel(z, t - 0.05)
        n = np.cross(dt, dz); n /= np.linalg.norm(n) + 1e-12
        p = self.sampel(z, t); cen = np.array([0, p[1], z])
        if np.dot(n, p - cen) < 0: n = -n
        return n

    def tempel(self, g, mat, z0, z1, t0, t1, nz=4, nt=3, off=0.004, uv=False):
        """tempelkan panel mengikuti permukaan (lampu, gril, garis pintu, dll.)"""
        P = [[self.sampel(z0 + (z1 - z0) * a / nz, t0 + (t1 - t0) * b / nt) + self.normal(z0 + (z1 - z0) * a / nz, t0 + (t1 - t0) * b / nt) * off
              for b in range(nt + 1)] for a in range(nz + 1)]
        for a in range(nz):
            for b in range(nt):
                pts = [P[a][b], P[a][b + 1], P[a + 1][b + 1], P[a + 1][b]]
                c = sum(pts) / 4; n = self.normal(z0 + (z1 - z0) * (a + .5) / nz, t0 + (t1 - t0) * (b + .5) / nt)
                uvs = [(b / nt, a / nz), ((b + 1) / nt, a / nz), ((b + 1) / nt, (a + 1) / nz), (b / nt, (a + 1) / nz)] if uv else None
                G.face(g, mat, pts, c - n, uvs)

def bubut(g, mat, pusat, profil, seg=24, sumbu='x', a0=0.0, a1=2 * math.pi):
    """benda putar (ban, velg): profil = [(jari, geser_sumbu), ...] poligon tertutup"""
    cx, cy, cz = pusat
    pr = np.array(profil, float); cen_r, cen_a = pr[:, 0].mean(), pr[:, 1].mean()
    def P(r, a, th):
        if sumbu == 'x': return (cx + a, cy + r * math.cos(th), cz + r * math.sin(th))
        if sumbu == 'y': return (cx + r * math.cos(th), cy + a, cz + r * math.sin(th))
        return (cx + r * math.cos(th), cy + r * math.sin(th), cz + a)
    ths = np.linspace(a0, a1, seg + 1)
    for k in range(seg):
        t0, t1 = ths[k], ths[k + 1]; tm = (t0 + t1) / 2
        for j in range(len(pr)):
            (r0, b0), (r1, b1) = pr[j], pr[(j + 1) % len(pr)]
            pts = [P(r0, b0, t0), P(r1, b1, t0), P(r1, b1, t1), P(r0, b0, t1)]
            G.face(g, mat, pts, P(cen_r, cen_a, tm))

def tabung(g, mat, p0, p1, r, seg=10, r1=None, tutup=True):
    """silinder bulat di antara dua titik sembarang"""
    p0, p1 = np.array(p0, float), np.array(p1, float); r1 = r if r1 is None else r1
    d = p1 - p0; L = np.linalg.norm(d); d /= L
    a = np.array([0, 1, 0]) if abs(d[1]) < 0.9 else np.array([1, 0, 0])
    u = np.cross(d, a); u /= np.linalg.norm(u); v = np.cross(d, u)
    ring = lambda c, rr: [c + rr * (math.cos(t) * u + math.sin(t) * v) for t in np.linspace(0, 2 * math.pi, seg + 1)[:-1]]
    A, B = ring(p0, r), ring(p1, r1)
    for i in range(seg):
        j = (i + 1) % seg; cm = (p0 + p1) / 2
        G.face(g, mat, [A[i], A[j], B[j], B[i]], cm)
    if tutup:
        G.face(g, mat, A, p0 + d * 0.5); G.face(g, mat, B, p1 - d * 0.5)

def superelips(hw, yb, yt, n=16, p=2.6, x0=0.0):
    yc, hh = (yb + yt) / 2, (yt - yb) / 2
    out = []
    for k in range(n):
        th = -math.pi / 2 + 2 * math.pi * k / n
        c, s = math.cos(th), math.sin(th)
        out.append((x0 + hw * math.copysign(abs(c) ** (2 / p), c), yc + hh * math.copysign(abs(s) ** (2 / p), s)))
    return out

def interp_kunci(kunci, z):
    """kunci = [(z, (param...)), ...] -> param di z (linear)"""
    zs = [k[0] for k in kunci]
    return tuple(np.interp(z, zs, [k[1][i] for k in kunci]) for i in range(len(kunci[0][1])))

def rapatkan(zs, sub=3):
    out = []
    for a, b in zip(zs[:-1], zs[1:]):
        out += list(np.linspace(a, b, sub + 1)[:-1])
    return out + [zs[-1]]

# ------------------------------------------------------------------ roda mobil
def roda_mobil(g, cx, cy, cz, r=0.315, w=0.112, sisi=1, seg=28):
    rr = r - 0.1
    ban = [(rr, -w * 0.92), (r - 0.025, -w), (r - 0.004, -w * 0.82), (r, -w * 0.45), (r, w * 0.45), (r - 0.004, w * 0.82), (r - 0.025, w), (rr, w * 0.92)]
    bubut(g, 'Karet_Hitam', (cx, cy, cz), ban, seg)
    bubut(g, 'Velg', (cx, cy, cz), [(rr, -w * 0.8), (rr, w * 0.8), (rr - 0.018, w * 0.8), (rr - 0.018, -w * 0.8)], seg)
    af = sisi * w * 0.62
    G.cyl(g, 'Velg_Gelap', 'x', cy, cz, cx + af - sisi * 0.05 - 0.004, cx + af - sisi * 0.05 + 0.004, rr - 0.01, 20)
    for k in range(5):
        phi = 2 * math.pi * k / 5 + 0.3
        for d in (-0.13, 0.13):
            a = phi + d * 0.6
            p0 = (cx + af, cy + 0.05 * math.cos(phi), cz + 0.05 * math.sin(phi))
            p1 = (cx + af - sisi * 0.012, cy + (rr - 0.012) * math.cos(a), cz + (rr - 0.012) * math.sin(a))
            G.bar3d(g, 'Velg', p0, p1, 0.028)
    G.cyl(g, 'Velg', 'x', cy, cz, min(cx + af, cx + af + sisi * 0.02), max(cx + af, cx + af + sisi * 0.02), 0.062, 14)
    G.cyl(g, 'Velg_Gelap', 'x', cy, cz, min(cx + af + sisi * 0.02, cx + af + sisi * 0.024), max(cx + af + sisi * 0.02, cx + af + sisi * 0.024), 0.03, 10)
    xd = cx - sisi * w * 0.15
    G.cyl(g, 'Rem_Cakram', 'x', cy, cz, xd - 0.012, xd + 0.012, 0.165, 22)
    G.box(g, 'Kaliper', xd - 0.035, cy + 0.08, cz - 0.17, xd + 0.035, cy + 0.17, cz - 0.07)

# ------------------------------------------------------------------ mobil (hatchback / MPV)
SPEK = {
    'Hatchback': dict(
        L=4.26, r=0.315, track=0.775, zaf=1.265, zar=-1.355, Ra=0.375, RW=0.70, atap_hitam=False, sunroof=(-1.10, -0.30),
        top=[(-2.13, 0.86), (-2.11, 0.94), (-2.04, 1.01), (-1.95, 1.06), (-1.80, 1.24), (-1.60, 1.39), (-1.40, 1.44), (-0.60, 1.47),
             (-0.15, 1.45), (0.10, 1.33), (0.40, 1.14), (0.70, 0.95), (0.80, 0.925), (1.30, 0.865), (1.80, 0.80), (2.00, 0.745), (2.08, 0.69), (2.13, 0.60)],
        belt=[(-2.13, 1.0), (0.8, 0.95), (2.13, 0.92)],
        lebar=[(-2.13, 0.80), (-2.0, 0.865), (-1.8, 0.895), (1.6, 0.895), (1.95, 0.86), (2.08, 0.82), (2.13, 0.76)],
        bawah=[(-2.13, 0.34), (-2.0, 0.27), (-1.85, 0.21), (1.75, 0.21), (2.0, 0.27), (2.13, 0.31)],
        jendela=(-1.30, 0.62), pilar=[(-0.32, -0.20)], kaca_depan=(-0.13, 0.74), kaca_belakang=(-1.94, -1.52),
        pintu=[0.58, -0.26, -1.28], rel_atap=False),
    'MPV': dict(
        L=4.42, r=0.33, track=0.765, zaf=1.32, zar=-1.43, Ra=0.39, RW=0.74, atap_hitam=False, sunroof=None,
        top=[(-2.21, 0.96), (-2.19, 1.08), (-2.16, 1.45), (-2.10, 1.66), (-2.0, 1.72), (-1.0, 1.745), (0.15, 1.735), (0.40, 1.68),
             (0.75, 1.38), (1.05, 1.08), (1.15, 1.03), (1.60, 0.98), (1.95, 0.93), (2.10, 0.86), (2.17, 0.78), (2.21, 0.68)],
        belt=[(-2.21, 1.08), (1.1, 1.03), (2.21, 0.98)],
        lebar=[(-2.21, 0.82), (-2.1, 0.87), (-1.9, 0.885), (1.7, 0.885), (2.05, 0.85), (2.16, 0.80), (2.21, 0.74)],
        bawah=[(-2.21, 0.40), (-2.08, 0.30), (-1.95, 0.24), (1.85, 0.24), (2.1, 0.30), (2.21, 0.35)],
        jendela=(-2.02, 0.95), pilar=[(-0.12, -0.02), (-1.18, -1.06)], kaca_depan=(0.38, 1.12), kaca_belakang=(-2.20, -2.05),
        pintu=[0.98, -0.07, -1.12], rel_atap=True),
}

def _f(tab, z): return float(np.interp(z, [a for a, _ in tab], [b for _, b in tab]))

def irisan_mobil(S, z):
    ytop = _f(S['top'], z)
    ybelt = min(_f(S['belt'], z), ytop - 0.03)
    Wb = _f(S['lebar'], z)
    yb = _f(S['bawah'], z)
    for za in (S['zaf'], S['zar']):
        d = abs(z - za)
        if d < S['Ra']: yb = max(yb, S['r'] + 0.015 + math.sqrt(S['Ra'] ** 2 - d * d))
    yb = min(yb, ybelt - 0.15)
    s = float(np.clip((ytop - ybelt - 0.03) / 0.25, 0, 1))
    Wr = Wb - 0.10 - s * (Wb - 0.10 - S['RW'])
    kap = [(Wb - 0.05, ybelt + 0.4 * (ytop - ybelt)), (Wb - 0.09, ybelt + 0.8 * (ytop - ybelt)), (Wb - 0.16, ytop - 0.003), (0.0, ytop)]
    kab = [(Wb - 0.07, ybelt + 0.02), (Wr + 0.035, ytop - 0.08), (Wr - 0.07, ytop - 0.01), (0.0, ytop + 0.01)]
    atas = [(k[0] * (1 - s) + c[0] * s, k[1] * (1 - s) + c[1] * s) for k, c in zip(kap, kab)]
    kanan = [(0.0, yb), (Wb - 0.12, yb), (Wb - 0.03, yb + 0.05), (Wb + 0.008, yb + 0.5 * (ybelt - yb)), (Wb, ybelt - 0.05), (Wb - 0.025, ybelt)] + atas
    # kanan = q0..q9 ; cincin = q0, q1..q8 (kanan), q9, q8..q1 (kiri, x negatif)
    cincin = kanan[:] + [(-x, y) for x, y in kanan[1:9][::-1]]
    return cincin, s

def mobil(nama, S):
    with wadah() as D:
        g = 'Mobil'
        L = S['L']; zf, zr = L / 2, -L / 2
        zs = sorted(set(list(np.round(np.arange(zr, zf + 1e-6, 0.06), 4)) + list(np.linspace(zr, zr + 0.08, 5)) + list(np.linspace(zf - 0.1, zf, 6))
                        + [round(z, 4) for za in (S['zaf'], S['zar']) for z in np.linspace(za - S['Ra'] - 0.02, za + S['Ra'] + 0.02, 15)]))
        cincin, sv = zip(*[irisan_mobil(S, z) for z in zs])
        body = Loft(zs, cincin)
        zmid = lambda i: (zs[i] + zs[i + 1]) / 2
        def dalam(z, rg): return rg[0] < z < rg[1]
        def mat(i, j):
            k = j if j < 9 else 17 - j
            z = zmid(i); s = (sv[i] + sv[i + 1]) / 2
            if k <= 1: return 'Bawah_Mobil'
            if k in (2, 3, 4, 5): return 'Cat_Mobil'
            if k == 6:
                if s > 0.2 and dalam(z, S['jendela']):
                    if any(dalam(z, p) for p in S['pilar']): return 'Trim_Hitam'
                    return 'Kaca_Mobil'
                return 'Cat_Mobil'
            if k == 7:
                if dalam(z, S['kaca_belakang']): return 'Kaca_Mobil'
                return 'Cat_Mobil'
            if k == 8:
                if dalam(z, S['kaca_depan']) or dalam(z, S['kaca_belakang']): return 'Kaca_Mobil'
                if S['sunroof'] and dalam(z, S['sunroof']): return 'Kaca_Mobil'
                return 'Cat_Mobil'
            return 'Cat_Mobil'
        body.bangun(g, mat, tutup_awal='Cat_Mobil', tutup_akhir='Cat_Mobil')
        # --- garis pintu, handle, lis jendela, spion
        for zp in S['pintu']:
            body.tempel(g, 'Trim_Hitam', zp - 0.004, zp + 0.004, 2.3, 6.0, 1, 4, 0.002)
            body.tempel(g, 'Trim_Hitam', zp - 0.004, zp + 0.004, 12.0, 15.7, 1, 4, 0.002)
        for zp in S['pintu'][:-1]:
            zh = zp - 0.18
            for t in (4.6, 13.4):
                body.tempel(g, 'Krom', zh - 0.12, zh, t - 0.1, t + 0.1, 1, 1, 0.012)
        lo, hi = S['jendela']
        for t in (6.0, 12.0):
            body.tempel(g, 'Trim_Hitam', lo, hi, t - 0.05, t + 0.05, 8, 1, 0.003)
        # --- spion
        zsp = S['kaca_depan'][1] - 0.12
        for sx in (1, -1):
            p = body.sampel(zsp, 6.0 if sx > 0 else 12.0)
            x0 = p[0]; y0 = p[1] + 0.02
            G.bar3d(g, 'Trim_Hitam', (x0, y0, zsp), (x0 + sx * 0.12, y0 + 0.04, zsp - 0.03), 0.035)
            G.hexa(g, 'Cat_Mobil', [(x0 + sx * 0.08, y0 + 0.0, zsp - 0.05), (x0 + sx * 0.25, y0 + 0.01, zsp - 0.08), (x0 + sx * 0.25, y0 + 0.01, zsp + 0.02), (x0 + sx * 0.08, y0, zsp + 0.04),
                                    (x0 + sx * 0.08, y0 + 0.15, zsp - 0.05), (x0 + sx * 0.25, y0 + 0.14, zsp - 0.08), (x0 + sx * 0.25, y0 + 0.14, zsp + 0.02), (x0 + sx * 0.08, y0 + 0.15, zsp + 0.04)])
            G.box(g, 'Cermin', min(x0 + sx * 0.09, x0 + sx * 0.24), y0 + 0.015, zsp - 0.085, max(x0 + sx * 0.09, x0 + sx * 0.24), y0 + 0.135, zsp - 0.078)
        # --- depan: lampu, gril, plat, lampu kabut
        for t0, t1 in ((4.3, 6.5), (11.5, 13.7)):
            body.tempel(g, 'Trim_Hitam', zf - 0.36, zf - 0.025, t0 - 0.08, t1 + 0.08, 5, 5, 0.004)
            body.tempel(g, 'Lampu_Depan', zf - 0.33, zf - 0.04, t0, t1, 5, 5, 0.007)
        yb_f = irisan_mobil(S, zf)[0][0][1]; yt_f = irisan_mobil(S, zf)[0][9][1]
        Wf = _f(S['lebar'], zf)
        G.box(g, 'Gril', -Wf * 0.62, yb_f + 0.05, zf - 0.01, Wf * 0.62, yb_f + 0.05 + (yt_f - yb_f) * 0.55, zf + 0.012)
        G.box(g, 'Trim_Hitam', -Wf * 0.66, yb_f + 0.03, zf - 0.012, Wf * 0.66, yb_f + 0.06, zf + 0.016)
        G.box(g, 'Krom', -Wf * 0.62, yb_f + 0.05 + (yt_f - yb_f) * 0.55, zf - 0.008, Wf * 0.62, yb_f + 0.07 + (yt_f - yb_f) * 0.55, zf + 0.014)
        yp = yb_f + 0.06
        G.face(g, 'Plat_Mobil', [(-0.215, yp, zf + 0.016), (0.215, yp, zf + 0.016), (0.215, yp + 0.148, zf + 0.016), (-0.215, yp + 0.148, zf + 0.016)],
               (0, yp, zf - 1), [(0, 0), (1, 0), (1, 1), (0, 1)])
        for sx in (1, -1):
            G.cyl(g, 'Lampu_Depan', 'z', sx * Wf * 0.78, yb_f + 0.07, zf - 0.03, zf + 0.008, 0.045, 12)
        # --- belakang: lampu, plat, bemper bawah, knalpot, spoiler
        body.tempel(g, 'Lampu_Belakang', zr + 0.015, zr + 0.26, 4.0, 6.2, 4, 5, 0.006)
        body.tempel(g, 'Lampu_Belakang', zr + 0.015, zr + 0.26, 11.8, 14.0, 4, 5, 0.006)
        yb_r = irisan_mobil(S, zr)[0][0][1]; yt_r = irisan_mobil(S, zr)[0][9][1]; Wr_ = _f(S['lebar'], zr)
        G.box(g, 'Trim_Hitam', -Wr_ * 0.8, yb_r, zr - 0.012, Wr_ * 0.8, yb_r + 0.08, zr + 0.01)
        yp = yb_r + 0.13
        G.face(g, 'Plat_Mobil', [(0.215, yp, zr - 0.014), (-0.215, yp, zr - 0.014), (-0.215, yp + 0.148, zr - 0.014), (0.215, yp + 0.148, zr - 0.014)],
               (0, yp, zr + 1), [(0, 0), (1, 0), (1, 1), (0, 1)])
        G.box(g, 'Lampu_Belakang', -Wr_ * 0.92, yt_r - 0.17, zr - 0.012, -Wr_ * 0.45, yt_r - 0.05, zr + 0.01)
        G.box(g, 'Lampu_Belakang', Wr_ * 0.45, yt_r - 0.17, zr - 0.012, Wr_ * 0.92, yt_r - 0.05, zr + 0.01)
        G.box(g, 'Trim_Hitam', -Wr_ * 0.45, yt_r - 0.15, zr - 0.008, Wr_ * 0.45, yt_r - 0.07, zr + 0.01)
        G.cyl(g, 'Krom', 'z', -0.45, yb_r + 0.02, zr - 0.06, zr + 0.25, 0.035, 12)
        ztop = S['kaca_belakang'][1]
        ysp = _f(S['top'], ztop)
        G.hexa(g, 'Cat_Mobil', [(-S['RW'] + 0.05, ysp - 0.01, ztop - 0.05), (S['RW'] - 0.05, ysp - 0.01, ztop - 0.05), (S['RW'] - 0.05, ysp - 0.01, ztop + 0.18), (-S['RW'] + 0.05, ysp - 0.01, ztop + 0.18),
                                (-S['RW'] + 0.08, ysp + 0.04, ztop - 0.12), (S['RW'] - 0.08, ysp + 0.04, ztop - 0.12), (S['RW'] - 0.08, ysp + 0.045, ztop + 0.12), (-S['RW'] + 0.08, ysp + 0.045, ztop + 0.12)])
        if S['rel_atap']:
            for sx in (1, -1):
                xr = sx * (S['RW'] - 0.12)
                G.box(g, 'Trim_Hitam', xr - 0.025, _f(S['top'], -0.5) + 0.01, -1.85, xr + 0.025, _f(S['top'], -0.5) + 0.06, 0.25)
        # antena sirip
        zan = S['kaca_belakang'][1] + 0.35
        G.hexa(g, 'Trim_Hitam', [(-0.02, _f(S['top'], zan), zan - 0.08), (0.02, _f(S['top'], zan), zan - 0.08), (0.02, _f(S['top'], zan), zan + 0.1), (-0.02, _f(S['top'], zan), zan + 0.1),
                                 (-0.008, _f(S['top'], zan) + 0.07, zan - 0.06), (0.008, _f(S['top'], zan) + 0.07, zan - 0.06), (0.008, _f(S['top'], zan) + 0.01, zan + 0.09), (-0.008, _f(S['top'], zan) + 0.01, zan + 0.09)])
        # wiper
        zw0 = S['kaca_depan'][1] - 0.05; yw = _f(S['top'], zw0) + 0.015
        for x0, x1 in ((-0.55, 0.05), (0.05, 0.6)):
            G.bar3d(g, 'Trim_Hitam', (x0, yw, zw0), (x1, yw + 0.05, zw0 - 0.08), 0.015)
        # --- roda
        for za in (S['zaf'], S['zar']):
            for sx in (1, -1):
                roda_mobil(g, sx * S['track'], S['r'], za, S['r'], 0.112, sx)
        # --- interior (terlihat dari balik kaca)
        lantai = 0.36
        G.box(g, 'Interior_Gelap', -0.78, lantai, S['zar'] + 0.2, 0.78, lantai + 0.04, S['zaf'] - 0.45)
        zd = S['kaca_depan'][1] - 0.18
        G.box(g, 'Interior_Gelap', -0.8, _f(S['belt'], zd) - 0.18, zd - 0.32, 0.8, _f(S['belt'], zd) + 0.02, zd)
        for sx in (1, -1):
            zk = zd - 0.95
            G.box(g, 'Interior_Gelap', sx * 0.38 - 0.25, lantai + 0.1, zk - 0.25, sx * 0.38 + 0.25, lantai + 0.26, zk + 0.28)
            G.hexa(g, 'Interior_Gelap', [(sx * 0.38 - 0.24, lantai + 0.26, zk - 0.28), (sx * 0.38 + 0.24, lantai + 0.26, zk - 0.28), (sx * 0.38 + 0.24, lantai + 0.26, zk - 0.16), (sx * 0.38 - 0.24, lantai + 0.26, zk - 0.16),
                                         (sx * 0.38 - 0.23, lantai + 0.86, zk - 0.42), (sx * 0.38 + 0.23, lantai + 0.86, zk - 0.42), (sx * 0.38 + 0.23, lantai + 0.86, zk - 0.32), (sx * 0.38 - 0.23, lantai + 0.86, zk - 0.32)])
            G.box(g, 'Interior_Gelap', sx * 0.38 - 0.13, lantai + 0.86, zk - 0.43, sx * 0.38 + 0.13, lantai + 1.0, zk - 0.35)
        zb = zd - 1.95
        G.box(g, 'Interior_Gelap', -0.72, lantai + 0.1, zb - 0.25, 0.72, lantai + 0.28, zb + 0.25)
        G.box(g, 'Interior_Gelap', -0.72, lantai + 0.28, zb - 0.3, 0.72, lantai + 0.85, zb - 0.18)
        # setir kanan (mobil Indonesia): sisi kanan pengemudi = x negatif
        cxs, cys, czs = -0.38, _f(S['belt'], zd) - 0.02, zd - 0.42
        bubut(g, 'Interior_Gelap', (cxs, cys, czs), [(0.175, -0.012), (0.19, 0.0), (0.175, 0.012), (0.16, 0.0)], 20, sumbu='z')
        G.cyl(g, 'Interior_Gelap', 'z', cxs, cys, czs - 0.02, czs + 0.02, 0.05, 10)
        G.bar3d(g, 'Interior_Gelap', (cxs, cys, czs + 0.02), (cxs, cys + 0.05, czs + 0.25), 0.05)
        for d in (-1, 1):
            G.bar3d(g, 'Interior_Gelap', (cxs, cys, czs), (cxs + d * 0.17, cys, czs), 0.025)
        return D

# ------------------------------------------------------------------ motor sport
MW = dict(rf=0.30, rr=0.31, zf=0.71, zr=-0.70, H=(0.0, 0.98, 0.45))

def roda_motor(g, cz, r, w, depan):
    cy = r
    ban = [(r - 0.075, -w * 0.8), (r - 0.04, -w), (r - 0.01, -w * 0.85), (r, -w * 0.35), (r, w * 0.35), (r - 0.01, w * 0.85), (r - 0.04, w), (r - 0.075, w * 0.8)]
    bubut(g, 'Karet_Hitam', (0, cy, cz), ban, 30)
    rr = r - 0.075
    bubut(g, 'Velg_Motor', (0, cy, cz), [(rr, -w * 0.55), (rr, w * 0.55), (rr - 0.015, w * 0.5), (rr - 0.015, -w * 0.5)], 30)
    for k in range(3):
        phi = 2 * math.pi * k / 3 + 0.4
        for d in (-0.18, 0.18):
            a = phi + d
            G.bar3d(g, 'Velg_Motor', (0, cy + 0.035 * math.cos(phi), cz + 0.035 * math.sin(phi)),
                    (0, cy + (rr - 0.01) * math.cos(a), cz + (rr - 0.01) * math.sin(a)), 0.022)
    G.cyl(g, 'Velg_Motor', 'x', cy, cz, -0.05, 0.05, 0.045, 12)
    if depan:
        for sx in (-1, 1):
            G.cyl(g, 'Rem_Cakram', 'x', cy, cz, sx * 0.075 - 0.003, sx * 0.075 + 0.003, 0.15, 24)
            G.cyl(g, 'Velg_Motor', 'x', cy, cz, sx * 0.075 - 0.005, sx * 0.075 + 0.005, 0.075, 12)
    else:
        G.cyl(g, 'Rem_Cakram', 'x', cy, cz, -0.078, -0.072, 0.11, 22)
        G.cyl(g, 'Rantai', 'x', cy, cz, 0.072, 0.082, 0.105, 24)

def lengkung(g, mat, cy, cz, R, th0, th1, lebar, tebal, n=10):
    """pelindung lumpur melengkung di atas roda (sudut dari +z ke +y)"""
    for k in range(n):
        a0 = th0 + (th1 - th0) * k / n; a1 = th0 + (th1 - th0) * (k + 1) / n
        pts = []
        for a in (a0, a1):
            for rr in (R, R + tebal):
                pts.append((cy + rr * math.sin(a), cz + rr * math.cos(a)))
        (y00, z00), (y01, z01), (y10, z10), (y11, z11) = pts
        G.hexa(g, mat, [(-lebar, y00, z00), (lebar, y00, z00), (lebar, y10, z10), (-lebar, y10, z10),
                        (-lebar, y01, z01), (lebar, y01, z01), (lebar, y11, z11), (-lebar, y11, z11)])

def loft_kunci(g, kunci, matfn=None, mat='Cat_Motor', sub=3, n=16, p=2.6, tutup=(None, None)):
    zs = rapatkan([k[0] for k in kunci], sub)
    cincin = [superelips(*interp_kunci(kunci, z)[:3], n=n, p=p) for z in zs]
    lf = Loft(zs, cincin)
    lf.bangun(g, matfn or (lambda i, j: mat), tutup[0], tutup[1])
    return lf

def motor():
    with wadah() as D:
        b = 'Motor_Badan'; k = 'Motor_Kemudi'
        rf, rr_, zf, zr = MW['rf'], MW['rr'], MW['zf'], MW['zr']
        H = np.array(MW['H']); A = np.array([0.0, rf, zf])
        sumbu = (H - A) / np.linalg.norm(H - A)
        # ---- fairing depan (cangkang) + kaca visor + lampu
        fair = [(-0.10, (0.16, 0.44, 0.74)), (0.05, (0.185, 0.42, 0.80)), (0.20, (0.19, 0.41, 0.86)), (0.36, (0.19, 0.46, 0.93)),
                (0.50, (0.185, 0.56, 0.98)), (0.64, (0.17, 0.64, 1.0)), (0.78, (0.14, 0.70, 0.98)), (0.89, (0.10, 0.75, 0.93)),
                (0.96, (0.05, 0.80, 0.88)), (0.99, (0.02, 0.83, 0.86))]
        n = 16
        def mat_fair(i, j):
            # bagian bawah (perut) hitam, panel samping bawah abu gelap
            if j in (0, 1, 15): return 'Plastik_Hitam'
            return 'Cat_Motor'
        lf = loft_kunci(b, fair, mat_fair, sub=3, n=n, tutup=('Plastik_Hitam', None))
        for t in (5.2, 10.8):
            lf.tempel(b, 'Lampu_Depan', 0.86, 0.955, t - 0.9, t + 0.9, 3, 3, 0.004)
        for t in (3.1, 12.9):
            lf.tempel(b, 'Plastik_Hitam', 0.12, 0.42, t - 0.9, t + 0.9, 4, 2, 0.003)
        lf.tempel(b, 'Plastik_Hitam', 0.90, 0.975, 15.2, 16.8, 2, 2, 0.004)
        # kaca visor (dua sisi)
        for u in range(6):
            for v in range(4):
                def P(uu, vv):
                    x = (uu * 2 - 1) * 0.15 * (1 - 0.3 * vv)
                    return (x, 0.975 + 0.175 * vv - 0.04 * (uu * 2 - 1) ** 2, 0.74 - 0.24 * vv - 0.03 * (uu * 2 - 1) ** 2)
                pts = [P(u / 6, v / 4), P((u + 1) / 6, v / 4), P((u + 1) / 6, (v + 1) / 4), P(u / 6, (v + 1) / 4)]
                G.face(b, 'Kaca_Visor', pts, (0, 0.9, 0.5)); G.face(b, 'Kaca_Visor', pts[::-1], (0, 1.6, 1.0))
        # spion + sein depan
        for sx in (-1, 1):
            tabung(b, 'Plastik_Hitam', (sx * 0.16, 0.96, 0.66), (sx * 0.25, 1.0, 0.62), 0.01, 6)
            G.box(b, 'Cat_Motor', sx * 0.24, 0.97, 0.57, sx * 0.34, 1.03, 0.66)
            G.box(b, 'Cermin', min(sx * 0.245, sx * 0.335), 0.975, 0.565, max(sx * 0.245, sx * 0.335), 1.025, 0.568)
            tabung(b, 'Sein', (sx * 0.14, 0.84, 0.80), (sx * 0.19, 0.845, 0.82), 0.016, 8)
        # instrumen
        G.hexa(b, 'Plastik_Hitam', [(-0.10, 0.93, 0.47), (0.10, 0.93, 0.47), (0.10, 0.95, 0.58), (-0.10, 0.95, 0.58),
                                    (-0.09, 1.01, 0.50), (0.09, 1.01, 0.50), (0.09, 1.0, 0.57), (-0.09, 1.0, 0.57)])
        G.face(b, 'Instrumen', [(-0.075, 0.952, 0.497), (0.075, 0.952, 0.497), (0.075, 1.002, 0.513), (-0.075, 1.002, 0.513)], (0, 1.1, 0.7))
        # ---- tangki
        tangki = [(-0.08, (0.12, 0.76, 0.86)), (0.02, (0.15, 0.77, 0.93)), (0.15, (0.165, 0.78, 0.97)), (0.30, (0.15, 0.80, 0.98)), (0.40, (0.11, 0.84, 0.96))]
        loft_kunci(b, tangki, sub=3, n=16, p=2.3, tutup=('Cat_Motor', 'Cat_Motor'))
        G.cyl(b, 'Krom', 'y', 0.0, 0.24, 0.972, 0.985, 0.04, 12)
        # ---- jok pengendara + boncengan
        jok = [(-0.62, (0.07, 0.85, 0.93)), (-0.52, (0.08, 0.83, 0.925)), (-0.42, (0.10, 0.79, 0.88)), (-0.34, (0.14, 0.74, 0.83)),
               (-0.20, (0.15, 0.72, 0.815)), (-0.08, (0.12, 0.72, 0.83))]
        loft_kunci(b, jok, mat='Jok', sub=2, n=16, p=3.0, tutup=('Jok', 'Jok'))
        # ---- buritan
        ekor = [(-0.98, (0.035, 0.80, 0.92)), (-0.88, (0.07, 0.76, 0.93)), (-0.70, (0.10, 0.70, 0.90)), (-0.50, (0.13, 0.62, 0.84)), (-0.30, (0.15, 0.55, 0.76))]
        lt = loft_kunci(b, ekor, sub=3, n=16, p=2.4, tutup=('Lampu_Belakang', None))
        lt.tempel(b, 'Lampu_Belakang', -0.985, -0.93, 3.0, 13.0, 2, 6, 0.004)
        # ---- rangka, mesin, knalpot
        for sx in (-1, 1):
            G.bar3d(b, 'Rangka', (sx * 0.06, 0.95, 0.43), (sx * 0.14, 0.62, 0.05), 0.06)
            G.bar3d(b, 'Rangka', (sx * 0.14, 0.62, 0.05), (sx * 0.13, 0.44, -0.18), 0.07)
            G.bar3d(b, 'Rangka', (sx * 0.12, 0.62, -0.18), (sx * 0.09, 0.74, -0.62), 0.03)
            G.bar3d(b, 'Rangka', (sx * 0.11, 0.43, -0.18), (sx * 0.11, rr_, zr), 0.06)          # lengan ayun
            G.box(b, 'Rangka', sx * 0.115 - 0.03, rr_ - 0.03, zr - 0.04, sx * 0.115 + 0.03, rr_ + 0.03, zr + 0.06)
        loft_kunci(b, [(-0.16, (0.13, 0.22, 0.44)), (-0.05, (0.155, 0.19, 0.47)), (0.22, (0.16, 0.18, 0.47)), (0.36, (0.13, 0.22, 0.44))],
                   mat='Mesin', sub=2, n=16, p=4.0, tutup=('Mesin', 'Mesin'))
        for zz in np.linspace(0.18, 0.38, 6):
            G.box(b, 'Mesin', -0.155, 0.50 + (zz - 0.18) * 0.6, zz - 0.008, 0.155, 0.52 + (zz - 0.18) * 0.6, zz + 0.008)
        G.hexa(b, 'Mesin', [(-0.16, 0.42, 0.12), (0.16, 0.42, 0.12), (0.16, 0.42, 0.40), (-0.16, 0.42, 0.40),
                            (-0.15, 0.72, 0.20), (0.15, 0.72, 0.20), (0.15, 0.72, 0.42), (-0.15, 0.72, 0.42)])
        G.cyl(b, 'Mesin', 'x', 0.36, 0.06, -0.21, -0.17, 0.11, 18)
        G.cyl(b, 'Krom', 'x', 0.36, 0.06, -0.215, -0.209, 0.07, 14)
        G.cyl(b, 'Mesin', 'x', 0.37, 0.12, 0.17, 0.205, 0.09, 16)
        loft_kunci(b, [(-0.04, (0.10, 0.13, 0.22)), (0.10, (0.12, 0.11, 0.22)), (0.27, (0.10, 0.13, 0.22))], mat='Mesin', sub=2, n=12, p=3.0, tutup=('Mesin', 'Mesin'))
        for kx in (-0.09, -0.03, 0.03, 0.09):
            tabung(b, 'Knalpot', (kx, 0.48, 0.40), (kx * 0.8, 0.20, 0.34), 0.02, 8)
            tabung(b, 'Knalpot', (kx * 0.8, 0.20, 0.34), (kx * 0.4, 0.14, 0.05), 0.02, 8)
        tabung(b, 'Knalpot', (0.0, 0.14, 0.05), (-0.12, 0.25, -0.30), 0.032, 10)
        mz0, mz1 = -0.30, -0.72
        tabung(b, 'Knalpot', (-0.15, 0.40, mz0), (-0.17, 0.53, mz1), 0.07, 16, 0.062)
        tabung(b, 'Krom', (-0.17, 0.53, mz1), (-0.172, 0.535, mz1 - 0.03), 0.05, 12)
        tabung(b, 'Knalpot', (-0.12, 0.25, -0.30), (-0.15, 0.40, mz0), 0.032, 10)
        # rantai (sisi kiri pengendara = +x)
        for dy in (0.09, -0.09):
            G.bar3d(b, 'Rantai', (0.12, 0.38 + dy * 0.55, -0.10), (0.12, rr_ + dy, zr), 0.018)
        G.cyl(b, 'Rantai', 'x', 0.38, -0.10, 0.11, 0.13, 0.05, 12)
        # pelindung roda belakang + tempat plat + sein belakang
        lengkung(b, 'Plastik_Hitam', rr_, zr, rr_ + 0.03, math.radians(55), math.radians(125), 0.08, 0.008, 8)
        G.bar3d(b, 'Plastik_Hitam', (0, 0.80, -0.90), (0, 0.66, -1.04), 0.06)
        G.face(b, 'Plat_Motor', [(0.12, 0.56, -1.05), (-0.12, 0.56, -1.05), (-0.12, 0.65, -1.045), (0.12, 0.65, -1.045)], (0, 0.6, -0.5),
               [(0, 0), (1, 0), (1, 1), (0, 1)])
        G.box(b, 'Plastik_Hitam', -0.13, 0.555, -1.044, 0.13, 0.655, -1.03)
        for sx in (-1, 1):
            G.bar3d(b, 'Plastik_Hitam', (sx * 0.04, 0.66, -1.0), (sx * 0.13, 0.68, -1.0), 0.012)
            G.cyl(b, 'Sein', 'x', 0.68, -1.0, min(sx * 0.13, sx * 0.17), max(sx * 0.13, sx * 0.17), 0.018, 8)
        # pijakan kaki
        for sx in (-1, 1):
            G.bar3d(b, 'Rangka', (sx * 0.12, 0.45, -0.05), (sx * 0.17, 0.38, -0.14), 0.03)
            G.cyl(b, 'Karet_Hitam', 'x', 0.38, -0.14, min(sx * 0.17, sx * 0.26), max(sx * 0.17, sx * 0.26), 0.014, 8)
            G.bar3d(b, 'Rangka', (sx * 0.10, 0.62, -0.30), (sx * 0.16, 0.50, -0.42), 0.025)
            G.cyl(b, 'Karet_Hitam', 'x', 0.50, -0.42, min(sx * 0.16, sx * 0.23), max(sx * 0.16, sx * 0.23), 0.012, 8)
        # ---- kemudi: garpu, segitiga, setang jepit, spakbor depan, kaliper
        bawah = A + sumbu * 0.02
        for sx in (-1, 1):
            o = np.array([sx * 0.10, 0, 0])
            p0 = A + o - sumbu * 0.02; p1 = A + o + sumbu * 0.36; p2 = H + o
            tabung(k, 'Garpu', tuple(p0), tuple(p1), 0.036, 12)
            tabung(k, 'Krom', tuple(p1), tuple(p2), 0.026, 12)
            G.box(k, 'Kaliper', sx * 0.075 - 0.02 + sx * 0.012, rf + 0.09, zf - 0.17, sx * 0.075 + 0.02 + sx * 0.012, rf + 0.19, zf - 0.08)
            # setang jepit
            pg = H + o + np.array([0, -0.035, 0.01])
            ujung = pg + np.array([sx * 0.22, -0.03, -0.08])
            tabung(k, 'Rangka', tuple(pg), tuple(ujung), 0.014, 8)
            tabung(k, 'Karet_Hitam', tuple(ujung - np.array([sx * 0.02, 0, -0.007])), tuple(ujung + np.array([sx * 0.11, -0.012, -0.04])), 0.017, 10)
            tabung(k, 'Rangka', tuple(ujung + np.array([0, 0.02, 0.06])), tuple(ujung + np.array([sx * 0.15, 0.0, 0.03])), 0.006, 6)
        for t in (0.0, -0.12):
            c = H + sumbu * t
            G.box(k, 'Rangka', -0.14, c[1] - 0.02, c[2] - 0.04, 0.14, c[1] + 0.02, c[2] + 0.04)
        lengkung(k, 'Cat_Motor', rf, zf, rf + 0.025, math.radians(30), math.radians(125), 0.07, 0.008, 10)
        # ---- roda
        roda_motor('Motor_RodaDepan', zf, rf, 0.06, True)
        roda_motor('Motor_RodaBelakang', zr, rr_, 0.09, False)
        # ---- standar samping (kiri pengendara = +x), posisi turun
        Ps = np.array([0.13, 0.33, -0.08]); Fs = np.array([0.36, 0.015, -0.20])
        tabung('Motor_Standar', 'Rangka', tuple(Ps), tuple(Fs), 0.013, 8)
        G.box('Motor_Standar', 'Rangka', Fs[0] - 0.035, 0.0, Fs[2] - 0.05, Fs[0] + 0.035, 0.02, Fs[2] + 0.05)
        # ---- penanda titik putar untuk Unity
        G.marker('Penanda_RodaDepan', tuple(A)); G.marker('Penanda_RodaBelakang', (0.0, rr_, zr))
        G.marker('Penanda_KemudiAtas', tuple(H)); G.marker('Penanda_KemudiBawah', tuple(A))
        G.marker('Penanda_Duduk', (0.0, 0.84, -0.18)); G.marker('Penanda_LampuDepan', (0.0, 0.90, 0.99))
        G.marker('Penanda_Standar', tuple(Ps)); G.marker('Penanda_StandarKaki', tuple(Fs))
        return D

# ------------------------------------------------------------------ ekspor dengan normal halus (auto-smooth)
def normal_halus(D, sudut=50.0):
    """hasil: {(grup, mat, idx_face): [normal per sudut]}"""
    cos_t = math.cos(math.radians(sudut))
    out = {}
    for g, mats in D.items():
        tetangga = {}
        faces = []
        for m, fl in mats.items():
            for fi, (pts, uvs, n) in enumerate(fl):
                area = np.linalg.norm(G.newell(pts)) / 2
                faces.append((m, fi, pts, n, area))
                for p in pts:
                    tetangga.setdefault(tuple(np.round(p, 4)), []).append((n, area))
        for m, fi, pts, n, area in faces:
            ns = []
            for p in pts:
                acc = np.zeros(3)
                for n2, a2 in tetangga[tuple(np.round(p, 4))]:
                    if np.dot(n, n2) >= cos_t: acc += n2 * max(a2, 1e-6)
                ln = np.linalg.norm(acc)
                ns.append(acc / ln if ln > 1e-9 else n)
            out[(g, m, fi)] = ns
    return out

def ekspor_obj(D, path, mtl='Kendaraan.mtl', judul=''):
    NH = normal_halus(D)
    vi, ti, ni = {}, {}, {}
    V, T, N, body = [], [], [], []
    def idx(d, L, key, line):
        if key not in d: d[key] = len(L) + 1; L.append(line)
        return d[key]
    nf = 0
    for g in sorted(D):
        body.append(f'o {g}\ng {g}')
        for m in sorted(D[g]):
            body.append(f'usemtl {m}')
            for fi, (pts, uvs, n) in enumerate(D[g][m]):
                ids = []
                for p, uv, nn in zip(pts, uvs, NH[(g, m, fi)]):
                    pk = (round(p[0], 4), round(p[1], 4), round(p[2], 4))
                    tk = (round(uv[0], 4), round(uv[1], 4))
                    nk = (round(nn[0], 3), round(nn[1], 3), round(nn[2], 3))
                    ids.append(f'{idx(vi, V, pk, f"v {pk[0]} {pk[1]} {pk[2]}")}/{idx(ti, T, tk, f"vt {tk[0]} {tk[1]}")}/{idx(ni, N, nk, f"vn {nk[0]} {nk[1]} {nk[2]}")}')
                body.append('f ' + ' '.join(ids)); nf += 1
    with open(path, 'w') as f:
        f.write(f'# {judul}\n# 1 unit = 1 meter, Y-up, depan = +Z, titik (0,0,0) = tanah di tengah kendaraan\nmtllib {mtl}\n')
        f.write('\n'.join(V) + '\n' + '\n'.join(T) + '\n' + '\n'.join(N) + '\n' + '\n'.join(body) + '\n')
    import pecah_material
    pecah_material.pecah(path)                       # satu objek per material
    return nf

def tulis_mtl(path):
    with open(path, 'w') as f:
        for n in MAT_KENDARAAN:
            m = G.MATS[n]; kd = m['kd']
            f.write(f'newmtl {n}\nKa 0.1 0.1 0.1\nKd {kd[0]:.3f} {kd[1]:.3f} {kd[2]:.3f}\nKs 0.2 0.2 0.2\nNs {int(10 + m["sm"] * 200)}\nd {m["d"]}\nillum 2\n')
            if m['tex']: f.write(f'map_Kd {m["tex"]}\n')
            f.write('\n')

def buat_semua(folder):
    from tekstur_realistis import tekstur_kendaraan
    tekstur_kendaraan(folder)
    hasil = {}
    for nama, S in SPEK.items():
        D = mobil(nama, S); hasil['Mobil_' + nama] = D
        print('Mobil_' + nama, ekspor_obj(D, f'{folder}/Mobil_{nama}.obj', judul=f'Mobil {nama} (generik)'), 'face')
    D = motor(); hasil['Motor_Sport'] = D
    print('Motor_Sport', ekspor_obj(D, f'{folder}/Motor_Sport.obj', judul='Motor sport (generik)'), 'face')
    tulis_mtl(f'{folder}/Kendaraan.mtl')
    return hasil

if __name__ == '__main__':
    buat_semua(sys.argv[1] if len(sys.argv) > 1 else G.MODEL)
