#!/usr/bin/env python3
"""Model tambahan untuk Mode Horor (The Lab Nightmare):
  Satpam.obj       satpam berseragam PDH (krem/coklat, Perpol 4/2020) dipecah per anggota tubuh
                   (panggul, badan, kepala, lengan atas/bawah, paha, betis) + penanda sendi -> dianimasikan
                   jalan/menoleh oleh script SatpamGerakHalus di Unity. Tangan kanan memegang senter.
  Loker.obj        loker besi satu pintu (pintu terpisah + engsel) untuk bersembunyi.
  Pistol.obj       pistol generik (item senjata -> bad ending).
  BangkuPanjang.obj bangku panjang kayu rangka besi (kursi non-kelas -> bad ending).
  PosSatpam.obj    pos jaga satpam di pintu masuk parkiran (meja, monitor CCTV, pintu beranimasi).
Sumbu lokal: x = samping (kanan = +x), y = atas, z = depan. (0,0,0) = lantai/tanah di tengah benda."""
import numpy as np, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gedung_ef as G
import kendaraan as K
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter
from tekstur_realistis import _wrapnoise, _normal_dari_tinggi, _simpan, FONT_B

M = G.M
M('Seragam_Krem',    (1, 1, 1), tex='seragam_krem.png', tile=0.3, sm=0.12, prev=(0.70, 0.60, 0.44))
M('Celana_Coklat',   (1, 1, 1), tex='celana_coklat.png', tile=0.3, sm=0.12, prev=(0.20, 0.14, 0.09))
M('Kulit_Satpam',    (0.55, 0.38, 0.27), sm=0.35)
M('Rambut_Hitam',    (0.03, 0.025, 0.02), sm=0.3)
M('Topi_Satpam',     (0.11, 0.08, 0.055), sm=0.2)
M('Sepatu_PDL',      (0.02, 0.02, 0.022), sm=0.8, me=0.05)
M('Sabuk_Hitam',     (0.025, 0.025, 0.028), sm=0.55)
M('Kuningan',        (0.78, 0.60, 0.25), sm=0.8, me=0.9)
M('Atribut_Satpam',  (1, 1, 1), tex='atribut_satpam.png', sm=0.3)
M('Mata_Gelap',      (0.02, 0.015, 0.012), sm=0.9)
M('Mata_Putih',      (0.82, 0.80, 0.76), sm=0.85)
M('Bibir',           (0.40, 0.22, 0.18), sm=0.45)
M('Senter_Badan',    (0.05, 0.05, 0.055), sm=0.55, me=0.6)
M('Lensa_Senter',    (1.0, 0.97, 0.88), sm=0.95, em=True)
M('Cat_Loker',       (1, 1, 1), tex='cat_loker.png', tile=0.6, sm=0.45, me=0.35, prev=(0.42, 0.47, 0.50), nrm='cat_loker_normal.png')
M('Loker_Dalam',     (0.13, 0.14, 0.15), sm=0.3, me=0.3)
M('Kayu_Bangku',     (1, 1, 1), tex='kayu_bangku.png', tile=1.0, sm=0.3, prev=(0.55, 0.38, 0.22))
M('Besi_Bangku',     (0.06, 0.09, 0.07), sm=0.45, me=0.55)
M('Pistol_Hitam',    (0.035, 0.035, 0.038), sm=0.55, me=0.6)
M('Pistol_Pegangan', (0.05, 0.05, 0.052), sm=0.2)
M('Plester_Pos',     (1, 1, 1), tex='plester_pos.png', tile=2.0, sm=0.1, prev=(0.80, 0.78, 0.72), nrm='plester_pos_normal.png')
M('Papan_PosSatpam', (1, 1, 1), tex='papan_pos.png', sm=0.3)
M('Layar_CCTV',      (1, 1, 1), tex='layar_cctv.png', sm=0.9)

X_ = np.array([1.0, 0, 0]); Z_ = np.array([0, 0, 1.0])

# ------------------------------------------------------------------ alat bantu: anggota tubuh (loft sepanjang polyline)
def _cincin(P, d, rx, rz, n, p):
    u = X_ - np.dot(X_, d) * d
    if np.linalg.norm(u) < 1e-3: u = Z_ - np.dot(Z_, d) * d
    u /= np.linalg.norm(u)
    v = np.cross(d, u)
    if np.dot(v, Z_) < -1e-6 or (abs(np.dot(v, Z_)) < 1e-6 and v[1] < 0): v = -v
    out = []
    for k in range(n):
        th = 2 * math.pi * k / n
        c, s = math.cos(th), math.sin(th)
        a = math.copysign(abs(c) ** (2 / p), c); b = math.copysign(abs(s) ** (2 / p), s)
        out.append(P + u * a * rx + v * b * rz)
    return out

def anggota(g, mat, titik, n=12, p=2.2, tutup=(True, True)):
    """titik = [((x,y,z), rx, rz), ...] -> tabung organik halus; mat boleh fungsi(i_segmen)"""
    P = [np.array(t[0], float) for t in titik]
    rings = []
    for i, (_, rx, rz) in enumerate(titik):
        d = (P[1] - P[0]) if i == 0 else ((P[-1] - P[-2]) if i == len(P) - 1 else (P[i + 1] - P[i - 1]))
        d = d / np.linalg.norm(d)
        rings.append(_cincin(P[i], d, rx, rz, n, p))
    mf = mat if callable(mat) else (lambda i: mat)
    for i in range(len(rings) - 1):
        cen = (P[i] + P[i + 1]) / 2
        for j in range(n):
            G.face(g, mf(i), [rings[i][j], rings[i][(j + 1) % n], rings[i + 1][(j + 1) % n], rings[i + 1][j]], cen)
    if tutup[0]: G.face(g, mf(0), rings[0], P[0] + (P[1] - P[0]) / np.linalg.norm(P[1] - P[0]) * 0.05)
    if tutup[1]: G.face(g, mf(len(rings) - 2), rings[-1], P[-1] - (P[-1] - P[-2]) / np.linalg.norm(P[-1] - P[-2]) * 0.05)

def quad_uv(g, mat, pts, uvr, pusat):
    u0, v0, u1, v1 = uvr
    G.face(g, mat, pts, pusat, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])

# atlas atribut (512x512): (u0, v0, u1, v1)
UV_EMBLEM = (0.0, 0.5, 0.5, 1.0)       # emblem lengan "SATPAM"
UV_LENCANA = (0.5, 0.5, 1.0, 1.0)      # lencana dada
UV_NAMA = (0.0, 0.3125, 1.0, 0.5)      # papan nama hitam

# ------------------------------------------------------------------ SATPAM
from scipy.interpolate import PchipInterpolator
def _halus(kunci, n):
    """sampel ulang cincin kunci [(y, cz, rx, rz)] jadi n cincin halus (kurva monoton Pchip)"""
    k = np.array(kunci, float); ys = np.linspace(k[0, 0], k[-1, 0], n)
    f = [PchipInterpolator(k[:, 0], k[:, i]) for i in (1, 2, 3)]
    return [((0.0, float(y), float(f[0](y))), float(f[1](y)), float(f[2](y))) for y in ys]

TORSO = _halus([(1.00, 0.000, 0.152, 0.104), (1.10, 0.003, 0.160, 0.108), (1.20, 0.008, 0.172, 0.117), (1.28, 0.012, 0.183, 0.124),
                (1.35, 0.011, 0.188, 0.120), (1.40, 0.006, 0.182, 0.112), (1.43, 0.003, 0.165, 0.100), (1.455, 0.0, 0.130, 0.085),
                (1.475, 0.0, 0.090, 0.070), (1.487, 0.0, 0.055, 0.050)], 16)
KEPALA = _halus([(1.508, 0.040, 0.030, 0.034), (1.522, 0.036, 0.048, 0.056), (1.545, 0.027, 0.062, 0.076), (1.575, 0.016, 0.071, 0.088),
                 (1.610, 0.008, 0.077, 0.096), (1.645, 0.003, 0.079, 0.099), (1.680, 0.000, 0.076, 0.096), (1.710, -0.003, 0.067, 0.086),
                 (1.732, -0.006, 0.050, 0.065), (1.746, -0.008, 0.026, 0.034), (1.752, -0.008, 0.008, 0.010)], 22)

def depan_torso(x, y, p=2.4):
    """z permukaan depan badan di (x, y)"""
    ys = [t[0][1] for t in TORSO]
    rx = np.interp(y, ys, [t[1] for t in TORSO]); rz = np.interp(y, ys, [t[2] for t in TORSO]); cz = np.interp(y, ys, [t[0][2] for t in TORSO])
    f = max(0.0, 1 - abs(x / rx) ** p)
    return cz + rz * f ** (1 / p)

def tempel_dada(g, mat, x0, x1, y0, y1, uvr, off=0.0035, nx=8, ny=3):
    """tempel stiker/lencana mengikuti lengkung dada (dipecah jadi kisi kecil supaya tidak tenggelam)"""
    u0, v0, u1, v1 = uvr
    P = lambda i, j: (x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny)
    for i in range(nx):
        for j in range(ny):
            pts, uvs = [], []
            for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                x, y = P(a, b); pts.append((x, y, depan_torso(x, y) + off))
                uvs.append((u0 + (u1 - u0) * a / nx, v0 + (v1 - v0) * b / ny))
            G.face(g, mat, pts, ((x0 + x1) / 2, (y0 + y1) / 2, 0.0), uvs)

def satpam():
    with K.wadah() as D:
        # --- panggul + sabuk + kantong HT di sabuk
        gp = 'Satpam_Panggul'
        anggota(gp, 'Celana_Coklat', [((0, 0.84, -0.005), 0.120, 0.085), ((0, 0.90, 0), 0.150, 0.100),
                                      ((0, 0.97, 0), 0.158, 0.108), ((0, 1.03, 0), 0.155, 0.106)], n=16, p=2.4)
        anggota(gp, 'Sabuk_Hitam', [((0, 0.985, 0), 0.163, 0.113), ((0, 1.035, 0), 0.161, 0.111)], n=16, p=2.4)
        G.box(gp, 'Kuningan', -0.03, 0.993, 0.110, 0.03, 1.027, 0.119)
        G.box(gp, 'Sabuk_Hitam', 0.150, 0.93, -0.035, 0.178, 1.02, 0.035)              # kantong di sabuk kanan
        G.box(gp, 'Sabuk_Hitam', -0.176, 0.95, -0.03, -0.150, 1.02, 0.02)              # tempat kunci kiri
        K.tabung(gp, 'Krom', (-0.163, 0.95, -0.005), (-0.163, 0.90, -0.005), 0.012, seg=8)
        # --- badan (kemeja PDH krem, kancing, lencana, papan nama, tali bahu, HT)
        gb = 'Satpam_Badan'
        anggota(gb, 'Seragam_Krem', TORSO, n=20, p=2.4)
        anggota(gb, 'Seragam_Krem', [((0, 1.445, 0.006), 0.074, 0.070), ((0, 1.50, 0.006), 0.071, 0.067)], n=14, tutup=(False, False))
        for y in (1.09, 1.18, 1.27, 1.36):
            z = depan_torso(0, y)
            G.box(gb, 'Celana_Coklat', -0.006, y - 0.006, z - 0.002, 0.006, y + 0.006, z + 0.004)
        tempel_dada(gb, 'Atribut_Satpam', -0.125, -0.055, 1.27, 1.34, UV_LENCANA)             # lencana dada kiri
        tempel_dada(gb, 'Atribut_Satpam', 0.050, 0.140, 1.30, 1.325, UV_NAMA)                # papan nama kanan
        for sx in (-1, 1):
            K.tabung(gb, 'Celana_Coklat', (sx * 0.07, 1.468, 0.0), (sx * 0.185, 1.432, 0.0), 0.017, seg=8)
            G.box(gb, 'Kuningan', sx * 0.165 - 0.007, 1.437, -0.007, sx * 0.165 + 0.007, 1.452, 0.007)
        zr = depan_torso(-0.085, 1.40)
        G.box(gb, 'Senter_Badan', -0.105, 1.36, zr - 0.01, -0.065, 1.44, zr + 0.022)              # HT di dada
        K.tabung(gb, 'Senter_Badan', (-0.075, 1.44, zr + 0.005), (-0.075, 1.53, zr + 0.005), 0.005, seg=6)
        # --- kepala (leher, wajah, kumis, telinga, topi lapangan)
        gk = 'Satpam_Kepala'
        anggota(gk, 'Kulit_Satpam', [((0, 1.43, 0.005), 0.050, 0.052), ((0, 1.56, 0.012), 0.050, 0.050)], n=12)
        anggota(gk, 'Kulit_Satpam', KEPALA, n=20, p=2.1)
        for sx in (-1, 1):
            G.box(gk, 'Mata_Putih', sx * 0.034 - 0.011, 1.6405, 0.086, sx * 0.034 + 0.011, 1.6475, 0.0925)
            G.box(gk, 'Mata_Gelap', sx * 0.033 - 0.0045, 1.6410, 0.0905, sx * 0.033 + 0.0045, 1.6470, 0.0935)
            G.box(gk, 'Kulit_Satpam', sx * 0.034 - 0.012, 1.6475, 0.085, sx * 0.034 + 0.012, 1.6515, 0.0945)
            G.box(gk, 'Rambut_Hitam', sx * 0.020, 1.656, 0.088, sx * 0.056, 1.663, 0.097)
            G.box(gk, 'Kulit_Satpam', sx * 0.073, 1.600, -0.016, sx * 0.087, 1.655, 0.014)
        K.tabung(gk, 'Kulit_Satpam', (0, 1.640, 0.094), (0, 1.603, 0.114), 0.010, seg=8, r1=0.017)
        G.box(gk, 'Rambut_Hitam', -0.026, 1.588, 0.097, 0.026, 1.597, 0.108)                       # kumis
        G.box(gk, 'Bibir', -0.018, 1.5735, 0.097, 0.018, 1.5785, 0.1035)                           # mulut
        anggota(gk, 'Topi_Satpam', [((0, 1.662, -0.004), 0.085, 0.104), ((0, 1.705, -0.004), 0.086, 0.105),
                                    ((0, 1.758, -0.006), 0.079, 0.098)], n=18, p=2.2, tutup=(False, True))
        G.hexa(gk, 'Topi_Satpam', [(-0.078, 1.664, 0.085), (0.078, 1.664, 0.085), (0.062, 1.650, 0.168), (-0.062, 1.650, 0.168),
                                   (-0.078, 1.671, 0.085), (0.078, 1.671, 0.085), (0.062, 1.657, 0.168), (-0.062, 1.657, 0.168)])
        G.box(gk, 'Kuningan', -0.013, 1.700, 0.100, 0.013, 1.728, 0.108)
        # --- lengan (kiri menggantung, kanan menekuk memegang senter ke depan)
        lengan_atas = {
            'L': [((-0.160, 1.468, 0.0), 0.040, 0.046), ((-0.188, 1.445, 0.0), 0.060, 0.063), ((-0.208, 1.39, -0.004), 0.059, 0.061),
                  ((-0.216, 1.30, -0.006), 0.050, 0.052), ((-0.220, 1.22, -0.008), 0.045, 0.047), ((-0.222, 1.14, -0.008), 0.042, 0.044)],
            'R': [((0.160, 1.468, 0.0), 0.040, 0.046), ((0.188, 1.445, 0.0), 0.060, 0.063), ((0.208, 1.39, -0.006), 0.059, 0.061),
                  ((0.216, 1.30, -0.012), 0.050, 0.052), ((0.220, 1.22, -0.016), 0.045, 0.047), ((0.222, 1.14, -0.020), 0.042, 0.044)]}
        for s, pts in lengan_atas.items():
            anggota(f'Satpam_LenganAtas_{s}', 'Seragam_Krem', pts, n=14)
        x = -0.272
        quad_uv('Satpam_LenganAtas_L', 'Atribut_Satpam', [(x, 1.29, 0.035), (x, 1.29, -0.045), (x, 1.37, -0.045), (x, 1.37, 0.035)], UV_EMBLEM, (-0.2, 1.33, 0))
        g = 'Satpam_LenganBawah_L'
        anggota(g, 'Seragam_Krem', [((-0.222, 1.150, -0.008), 0.042, 0.043), ((-0.222, 1.03, 0.0), 0.038, 0.040),
                                    ((-0.220, 0.92, 0.012), 0.034, 0.034), ((-0.219, 0.895, 0.015), 0.035, 0.035)], n=12)
        anggota(g, 'Kulit_Satpam', [((-0.219, 0.905, 0.015), 0.022, 0.028), ((-0.218, 0.86, 0.020), 0.022, 0.040),
                                    ((-0.217, 0.80, 0.022), 0.021, 0.037), ((-0.216, 0.75, 0.022), 0.015, 0.022)], n=10)
        g = 'Satpam_LenganBawah_R'
        anggota(g, 'Seragam_Krem', [((0.222, 1.150, -0.020), 0.042, 0.043), ((0.216, 1.115, 0.080), 0.039, 0.040),
                                    ((0.206, 1.078, 0.195), 0.034, 0.034), ((0.205, 1.075, 0.210), 0.035, 0.035)], n=12)
        anggota(g, 'Kulit_Satpam', [((0.204, 1.073, 0.205), 0.030, 0.030), ((0.203, 1.069, 0.235), 0.041, 0.043),
                                    ((0.201, 1.064, 0.270), 0.039, 0.041), ((0.200, 1.061, 0.292), 0.026, 0.028)], n=10)
        K.tabung(g, 'Senter_Badan', (0.201, 1.072, 0.190), (0.200, 1.055, 0.380), 0.019, seg=12)
        K.tabung(g, 'Senter_Badan', (0.200, 1.055, 0.380), (0.200, 1.051, 0.430), 0.022, seg=12, r1=0.030)
        K.tabung(g, 'Lensa_Senter', (0.200, 1.051, 0.429), (0.200, 1.051, 0.434), 0.027, seg=12)
        G.marker('Penanda_Senter', (0.200, 1.051, 0.445))
        G.marker('Penanda_SenterArah', (0.200, 0.80, 1.445))
        # --- kaki: paha, betis + sepatu PDL
        for s, sx in (('L', -1), ('R', 1)):
            xx = sx * 0.092
            anggota(f'Satpam_Paha_{s}', 'Celana_Coklat', [((xx, 0.95, 0.0), 0.085, 0.092), ((sx * 0.094, 0.84, 0.004), 0.080, 0.087),
                                                         ((sx * 0.093, 0.70, 0.006), 0.068, 0.074), ((sx * 0.090, 0.55, 0.004), 0.058, 0.062),
                                                         ((sx * 0.090, 0.48, 0.0), 0.055, 0.058)], n=12)
            gb_ = f'Satpam_Betis_{s}'
            xb = sx * 0.090
            anggota(gb_, 'Celana_Coklat', [((xb, 0.52, 0.0), 0.056, 0.059), ((xb, 0.40, -0.012), 0.058, 0.064),
                                           ((xb, 0.28, -0.008), 0.050, 0.054), ((xb, 0.19, 0.0), 0.047, 0.049)], n=12)
            anggota(gb_, 'Sepatu_PDL', [((xb, 0.215, 0.0), 0.050, 0.053), ((xb, 0.085, 0.005), 0.051, 0.057)], n=12)
            zs = [-0.075, -0.035, 0.03, 0.09, 0.14, 0.178]
            hw = [0.045, 0.050, 0.052, 0.050, 0.043, 0.026]; yt = [0.10, 0.11, 0.10, 0.075, 0.056, 0.036]
            K.Loft(zs, [K.superelips(h, 0.0, t, 14, 2.6, xb) for h, t in zip(hw, yt)]).bangun(gb_, lambda i, j: 'Sepatu_PDL', 'Sepatu_PDL', 'Sepatu_PDL')
            G.box(gb_, 'Sabuk_Hitam', xb - 0.048, 0.0, -0.07, xb + 0.048, 0.012, 0.17)                       # sol
        # --- penanda sendi (titik putar animasi di Unity)
        for nama, p in (('Pinggang', (0, 1.00, 0)), ('Leher', (0, 1.46, 0.005)), ('Mata', (0, 1.645, 0.09)),
                        ('Bahu_L', (-0.195, 1.43, 0)), ('Bahu_R', (0.195, 1.43, 0)),
                        ('Siku_L', (-0.222, 1.145, -0.008)), ('Siku_R', (0.222, 1.145, -0.020)),
                        ('Pinggul_L', (-0.092, 0.93, 0)), ('Pinggul_R', (0.092, 0.93, 0)),
                        ('Lutut_L', (-0.090, 0.50, 0)), ('Lutut_R', (0.090, 0.50, 0))):
            G.marker('Penanda_' + nama, p)
        return D

# ------------------------------------------------------------------ LOKER
def loker():
    with K.wadah() as D:
        W, Dp, H = 0.50, 0.48, 1.90; t = 0.012; zf = Dp / 2
        g = 'Loker_Badan'
        G.box(g, 'Loker_Dalam', -W / 2 + 0.01, 0.0, -Dp / 2 + 0.01, W / 2 - 0.01, 0.07, zf - 0.03)       # kaki/plint
        for sx in (-1, 1):
            G.box(g, 'Cat_Loker', sx * W / 2 - (t if sx > 0 else 0), 0.07, -Dp / 2, sx * W / 2 + (0 if sx > 0 else t), H, zf)
        G.box(g, 'Cat_Loker', -W / 2, 0.07, -Dp / 2, W / 2, H, -Dp / 2 + t)
        G.box(g, 'Cat_Loker', -W / 2, H - t, -Dp / 2, W / 2, H, zf)
        G.box(g, 'Cat_Loker', -W / 2 + t, 0.07, -Dp / 2 + t, W / 2 - t, 0.095, zf)
        G.box(g, 'Cat_Loker', -W / 2, H - 0.045, zf - 0.015, W / 2, H - t, zf)
        G.box(g, 'Loker_Dalam', -W / 2 + t + 0.001, 0.095, -Dp / 2 + t + 0.001, W / 2 - t - 0.001, H - t - 0.001, -Dp / 2 + t + 0.004)
        G.box(g, 'Cat_Loker', -W / 2 + t, 1.58, -Dp / 2 + t, W / 2 - t, 1.595, zf - 0.03)              # rak topi
        K.tabung(g, 'Krom', (0, 1.50, -Dp / 2 + t), (0, 1.47, -Dp / 2 + 0.07), 0.006, seg=6)
        for xx in (-0.12, 0.12):                                                                           # lubang ventilasi samping
            for k in range(4):
                yy = 1.62 + k * 0.04
                for sx in (-1, 1):
                    G.box(g, 'Loker_Dalam', sx * (W / 2 + 0.0005) - 0.0005, yy, xx - 0.06, sx * (W / 2 + 0.0005) + 0.0005, yy + 0.012, xx + 0.06)
        d = 'Loker_Pintu'
        x0, x1, y0, y1 = -W / 2 + 0.008, W / 2 - 0.008, 0.10, H - 0.05
        zd0, zd1 = zf - 0.014, zf
        G.box(d, 'Cat_Loker', x0, y0, zd0, x1, y1, zd1)
        for base in (1.56, 0.22):
            for k in range(6):
                yb = base + k * 0.035
                G.box(d, 'Loker_Dalam', x0 + 0.07, yb, zd1 - 0.002, x1 - 0.07, yb + 0.012, zd1 + 0.0015)
                G.box(d, 'Cat_Loker', x0 + 0.07, yb + 0.012, zd1, x1 - 0.07, yb + 0.02, zd1 + 0.009)
        G.box(d, 'Cat_Loker', x0 + 0.03, y0 + 0.03, zd1, x1 - 0.03, y0 + 0.04, zd1 + 0.004)                  # lipatan pintu
        G.box(d, 'Cat_Loker', x0 + 0.03, y1 - 0.04, zd1, x1 - 0.03, y1 - 0.03, zd1 + 0.004)
        G.box(d, 'Krom', x1 - 0.062, 0.94, zd1, x1 - 0.036, 1.12, zd1 + 0.008)                               # gagang
        G.box(d, 'Krom', x1 - 0.058, 1.00, zd1 + 0.008, x1 - 0.040, 1.06, zd1 + 0.024)
        K.tabung(d, 'Krom', (x1 - 0.049, 1.17, zd1), (x1 - 0.049, 1.17, zd1 + 0.01), 0.010, seg=10)
        K.tabung(d, 'Mata_Gelap', (x1 - 0.049, 1.17, zd1 + 0.01), (x1 - 0.049, 1.17, zd1 + 0.0105), 0.0035, seg=6)
        G.box(d, 'Kuningan', -0.045, 1.79, zd1, 0.045, 1.825, zd1 + 0.002)                                   # plat nomor
        G.marker('Engsel_Loker', (x0, 1.0, zf - 0.007))
        G.marker('Penanda_KeluarLoker', (0.0, 0.05, zf + 0.75))
        return D

# ------------------------------------------------------------------ PISTOL (tegak; di Unity dibaringkan)
def pistol():
    with K.wadah() as D:
        g = 'Pistol'
        G.box(g, 'Pistol_Hitam', -0.0145, 0.078, -0.095, 0.0145, 0.112, 0.105)
        for k in range(7):
            zz = -0.090 + k * 0.0075
            for sx in (-1, 1):
                G.box(g, 'Pistol_Pegangan', sx * 0.0145 - 0.0007, 0.083, zz, sx * 0.0145 + 0.0007, 0.107, zz + 0.0028)
        G.box(g, 'Pistol_Pegangan', 0.004, 0.1121, 0.005, 0.0146, 0.1125, 0.045)                     # jendela pelontar
        G.box(g, 'Pistol_Pegangan', -0.0135, 0.058, -0.072, 0.0135, 0.078, 0.096)
        K.tabung(g, 'Mata_Gelap', (0, 0.097, 0.1045), (0, 0.097, 0.106), 0.0065, seg=10)
        G.box(g, 'Pistol_Hitam', -0.0018, 0.112, 0.094, 0.0018, 0.117, 0.100)
        G.box(g, 'Pistol_Hitam', -0.009, 0.112, -0.093, 0.009, 0.118, -0.086)
        G.hexa(g, 'Pistol_Pegangan', [(-0.0152, -0.045, -0.100), (0.0152, -0.045, -0.100), (0.0152, -0.045, -0.054), (-0.0152, -0.045, -0.054),
                                      (-0.0145, 0.060, -0.074), (0.0145, 0.060, -0.074), (0.0145, 0.060, -0.024), (-0.0145, 0.060, -0.024)])
        G.box(g, 'Pistol_Hitam', -0.016, -0.053, -0.102, 0.016, -0.045, -0.052)
        G.box(g, 'Pistol_Pegangan', -0.004, 0.028, 0.018, 0.004, 0.060, 0.026)
        G.box(g, 'Pistol_Pegangan', -0.004, 0.026, -0.030, 0.004, 0.034, 0.026)
        G.box(g, 'Pistol_Hitam', -0.0025, 0.036, -0.003, 0.0025, 0.058, 0.005)
        G.box(g, 'Pistol_Hitam', -0.0035, 0.070, -0.010, 0.0145, 0.076, 0.004)                      # tuas pengaman
        return D

# ------------------------------------------------------------------ BANGKU PANJANG (kayu, rangka besi)
def bangku_panjang():
    with K.wadah() as D:
        g = 'Bangku_Panjang'; L = 1.80
        for k in range(5):
            z1 = 0.215 - k * 0.087
            G.box(g, 'Kayu_Bangku', -L / 2, 0.415, z1 - 0.070, L / 2, 0.442, z1)
        for k in range(3):
            ya = 0.52 + k * 0.115; yb = ya + 0.085
            za = -0.225 - (ya - 0.42) * 0.17; zb = -0.225 - (yb - 0.42) * 0.17
            G.hexa(g, 'Kayu_Bangku', [(-L / 2, ya, za), (L / 2, ya, za), (L / 2, ya, za + 0.024), (-L / 2, ya, za + 0.024),
                                      (-L / 2, yb, zb), (L / 2, yb, zb), (L / 2, yb, zb + 0.024), (-L / 2, yb, zb + 0.024)])
        for sx in (-1, 0, 1):
            x = sx * 0.80
            if sx == 0:
                G.box(g, 'Besi_Bangku', -0.015, 0.36, -0.24, 0.015, 0.415, 0.22)
                K.tabung(g, 'Besi_Bangku', (0, 0.415, -0.235), (0, 0.86, -0.31), 0.014, seg=8)
                continue
            K.tabung(g, 'Besi_Bangku', (x, 0.0, 0.17), (x, 0.415, 0.19), 0.024, seg=10)
            K.tabung(g, 'Besi_Bangku', (x, 0.0, -0.21), (x, 0.415, -0.235), 0.024, seg=10)
            K.tabung(g, 'Besi_Bangku', (x, 0.415, -0.235), (x, 0.88, -0.315), 0.021, seg=10)
            G.box(g, 'Besi_Bangku', x - 0.02, 0.37, -0.25, x + 0.02, 0.415, 0.23)
            K.tabung(g, 'Besi_Bangku', (x, 0.415, 0.19), (x, 0.64, 0.17), 0.019, seg=10)
            K.tabung(g, 'Besi_Bangku', (x, 0.64, 0.22), (x, 0.66, -0.27), 0.024, seg=10)
            K.tabung(g, 'Besi_Bangku', (x, 0.10, 0.17), (x, 0.10, -0.21), 0.012, seg=8)
            for zz in (0.17, -0.21): G.box(g, 'Besi_Bangku', x - 0.04, 0.0, zz - 0.04, x + 0.04, 0.012, zz + 0.04)
        K.tabung(g, 'Besi_Bangku', (-0.80, 0.10, -0.02), (0.80, 0.10, -0.02), 0.012, seg=8)
        G.marker('Penanda_Duduk', (0.0, 0.45, 0.03))
        return D

# ------------------------------------------------------------------ POS SATPAM
def pos_satpam():
    with K.wadah() as D:
        g = 'PosSatpam'; S = 1.2; t = 0.12; H = 2.6; y0 = 0.12
        G.box(g, 'Beton', -S - 0.12, 0.0, -S - 0.12, S + 0.12, y0, S + 0.12)
        G.box(g, 'Beton', -0.3, 0.0, S + 0.12, 1.23, y0 * 0.5, S + 0.45)                              # anak tangga pintu
        G.box(g, 'Lantai_Keramik', -S + t / 2, y0, -S + t / 2, S - t / 2, y0 + 0.008, S - t / 2)
        G.wall_h(g, 'Plester_Pos', 'x', -S - t / 2, S + t / 2, S, t, y0, H, [(-1.05, -0.4, y0 + 0.95, y0 + 2.0), (-0.2, 1.13, y0, y0 + 2.36)])
        G.wall_h(g, 'Plester_Pos', 'x', -S - t / 2, S + t / 2, -S, t, y0, H, [(-0.9, 0.9, y0 + 1.05, y0 + 2.0)])
        for sx in (-1, 1):
            G.wall_h(g, 'Plester_Pos', 'z', -S + t / 2, S - t / 2, sx * S, t, y0, H, [(-0.75, 0.75, y0 + 0.95, y0 + 2.0)])
            G.window(g, 'z', -0.75, 0.75, sx * S, y0 + 0.95, y0 + 2.0, 2, 1, frame='Aluminium', dep=t + 0.02)
        G.window(g, 'x', -1.05, -0.4, S, y0 + 0.95, y0 + 2.0, 2, 1, frame='Aluminium', dep=t + 0.02)
        G.window(g, 'x', -0.9, 0.9, -S, y0 + 1.05, y0 + 2.0, 3, 1, frame='Aluminium', dep=t + 0.02)
        G.door_frame(g, 'x', -0.2, 1.13, S, y0, h=2.36, t=t + 0.02)
        G.door_leaf('Pintu_PosSatpam', 'x', -0.2, 1.13, S, y0, True, 'kayu', h=2.33)
        G.box(g, 'Beton', -S - 0.35, H, -S - 0.35, S + 0.35, H + 0.16, S + 0.35)                       # atap dak
        G.box(g, 'Dinding_Luar', -S - 0.36, H + 0.02, -S - 0.36, S + 0.36, H + 0.14, S + 0.36)
        G.box(g, 'Atap_Metal', -S - 0.30, H + 0.16, -S - 0.30, S + 0.30, H + 0.18, S + 0.30)
        G.quad_sign(g, 'Papan_PosSatpam', (0.0, H + 0.08, S + 0.362), (0, 0, 1), 1.9, 0.12, (0, 0, 1, 1))
        G.box(g, 'Plafon', -S + t / 2, H - 0.03, -S + t / 2, S - t / 2, H, S - t / 2)
        G.box(g, 'Lampu', -0.30, H - 0.045, -0.06, 0.30, H - 0.03, 0.06)
        G.marker('Penanda_LampuPos', (0.0, H - 0.25, 0.0))
        # meja jaga di bawah jendela belakang + monitor CCTV + buku tamu
        zb = -S + t / 2
        G.box(g, 'Kayu_Meja', -1.08, y0 + 0.72, zb, 0.95, y0 + 0.75, zb + 0.58)
        G.box(g, 'Kayu_Meja', -1.08, y0 + 0.08, zb + 0.01, 0.95, y0 + 0.72, zb + 0.03)
        for xx in (-1.05, 0.92):
            G.box(g, 'Kayu_Meja', xx - 0.02, y0, zb, xx + 0.02, y0 + 0.72, zb + 0.58)
        G.box(g, 'Plastik_Hitam', 0.25, y0 + 0.80, zb + 0.07, 0.77, y0 + 1.12, zb + 0.12)
        G.box(g, 'Plastik_Hitam', 0.48, y0 + 0.75, zb + 0.06, 0.54, y0 + 0.80, zb + 0.14)
        G.box(g, 'Plastik_Hitam', 0.42, y0 + 0.75, zb + 0.05, 0.60, y0 + 0.758, zb + 0.18)
        G.quad_sign(g, 'Layar_CCTV', (0.51, y0 + 0.96, zb + 0.1205), (0, 0, 1), 0.48, 0.29, (0, 0, 1, 1))
        G.box(g, 'AC_Putih', -0.12, y0 + 0.75, zb + 0.20, 0.14, y0 + 0.765, zb + 0.38)
        G.box(g, 'Plastik_Hitam', -0.11, y0 + 0.765, zb + 0.20, 0.13, y0 + 0.767, zb + 0.21)
        # kursi plastik
        cx, cz = -0.15, -0.35
        G.box(g, 'Plastik_Hitam', cx - 0.21, y0 + 0.43, cz - 0.2, cx + 0.21, y0 + 0.46, cz + 0.2)
        G.box(g, 'Plastik_Hitam', cx - 0.20, y0 + 0.46, cz + 0.17, cx + 0.20, y0 + 0.88, cz + 0.20)
        for dx in (-0.18, 0.18):
            for dz in (-0.17, 0.17):
                K.tabung(g, 'Plastik_Hitam', (cx + dx, y0, cz + dz), (cx + dx * 0.9, y0 + 0.43, cz + dz * 0.9), 0.014, seg=6)
        # rak + gantungan topi + jam dinding
        G.box(g, 'Kayu_Meja', -S + t / 2, y0 + 1.55, 0.85, -S + t / 2 + 0.25, y0 + 1.57, S - t / 2)
        K.tabung(g, 'Plastik_Hitam', (S - t / 2, y0 + 2.15, -0.98), (S - t / 2 - 0.02, y0 + 2.15, -0.98), 0.14, seg=16)
        K.tabung(g, 'AC_Putih', (S - t / 2 - 0.02, y0 + 2.15, -0.98), (S - t / 2 - 0.022, y0 + 2.15, -0.98), 0.125, seg=16)
        G.marker('Penanda_Senjata', (-0.55, y0 + 0.75, zb + 0.30))
        return D

# ------------------------------------------------------------------ tekstur
def _kain(path, rgb, n=512, seed=0, kontras=1.0):
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    twill = np.sin((xx + yy) * 2 * math.pi / 8)
    serat = gaussian_filter(rng.normal(0, 1, (n, n)), 0.7, mode='wrap'); serat /= serat.std()
    belang = _wrapnoise(rng, n, 45); lipat = _wrapnoise(rng, n, 14)
    v = 1 + kontras * (0.03 * twill + 0.035 * serat + 0.03 * belang + 0.025 * lipat)
    _simpan(np.dstack([rgb[0] * v, rgb[1] * v, rgb[2] * v]) * 255, path)

def _atribut(path):
    n = 512
    khaki = (183, 158, 112)
    im = Image.new('RGB', (n, n), khaki); d = ImageDraw.Draw(im)
    F = lambda s: ImageFont.truetype(FONT_B, s)
    # emblem lengan (perisai)
    poly = [(30, 40), (226, 40), (226, 150), (128, 232), (30, 150)]
    d.polygon(poly, fill=(196, 160, 40)); d.polygon([(42, 52), (214, 52), (214, 146), (128, 218), (42, 146)], fill=(60, 40, 22))
    d.text((128, 92), 'SATPAM', font=F(34), fill=(226, 190, 70), anchor='mm')
    d.polygon([(128, 122), (136, 146), (162, 146), (141, 161), (149, 186), (128, 171), (107, 186), (115, 161), (94, 146), (120, 146)], fill=(226, 190, 70))
    # lencana dada
    cx, cy = 384, 128
    pts = [(cx + 88 * math.cos(math.radians(a)) * (1 if k % 2 == 0 else 0.55), cy + 88 * math.sin(math.radians(a)) * (1 if k % 2 == 0 else 0.55))
           for k, a in enumerate(range(-90, 270, 22))]
    d.polygon(pts, fill=(200, 165, 55)); d.ellipse([cx - 48, cy - 48, cx + 48, cy + 48], fill=(150, 115, 30))
    d.ellipse([cx - 36, cy - 36, cx + 36, cy + 36], fill=(40, 60, 120))
    d.text((cx, cy), 'S', font=F(46), fill=(230, 200, 90), anchor='mm')
    # papan nama
    d.rectangle([0, 256, 511, 352], fill=(14, 14, 16)); d.rectangle([6, 262, 505, 346], outline=(200, 200, 200), width=3)
    d.text((256, 304), 'SUPRIYADI', font=F(58), fill=(236, 236, 236), anchor='mm')
    a = np.array(im).astype(float)
    rng = np.random.default_rng(3)
    a *= 1 + 0.04 * gaussian_filter(rng.normal(0, 1, a.shape[:2]), 0.8)[..., None]
    _simpan(a, path)

def _cat_loker(folder, n=512, seed=21):
    rng = np.random.default_rng(seed)
    halus = rng.normal(0, 1, (n, n)); belang = _wrapnoise(rng, n, 50); bintik = _wrapnoise(rng, n, 3)
    base = np.array([100, 113, 122], float)
    c = base[None, None, :] * (1 + 0.025 * halus[..., None] + 0.05 * belang[..., None])
    tinggi = np.zeros((n, n))
    # goresan
    im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im)
    for _ in range(70):
        x, y = rng.uniform(0, n, 2); a = rng.uniform(-0.5, 0.5) + (math.pi / 2 if rng.random() < 0.3 else 0); L = rng.uniform(15, 90)
        for k in (-n, 0, n):
            d.line([(x + k, y), (x + k + L * math.cos(a), y + L * math.sin(a))], fill=int(rng.uniform(90, 255)), width=1)
    gores = np.array(im).astype(float) / 255
    gores = np.maximum(gores, np.roll(gores, n, 0))
    c = c * (1 - 0.35 * gores[..., None]) + np.array([175, 178, 180]) * 0.35 * gores[..., None]
    # karat & cat terkelupas
    karat = np.clip((bintik - 2.0) * 0.9, 0, 1) * np.clip(belang + 0.5, 0, 1)
    c = c * (1 - karat[..., None]) + np.array([96, 58, 34])[None, None, :] * karat[..., None] * (0.8 + 0.2 * halus[..., None])
    _simpan(c, f'{folder}/cat_loker.png')
    tinggi = gaussian_filter(-gores * 0.8 - karat * 0.6 + 0.08 * halus, 0.7, mode='wrap')
    _normal_dari_tinggi(tinggi, 3.0).save(f'{folder}/cat_loker_normal.png')

def _kayu_bangku(path, n=512, seed=22):
    rng = np.random.default_rng(seed)
    serat = gaussian_filter(rng.normal(0, 1, (n, n)), (2.5, 40), mode='wrap'); serat /= serat.std()
    halus = gaussian_filter(rng.normal(0, 1, (n, n)), (0.6, 6), mode='wrap'); halus /= halus.std()
    cuaca = _wrapnoise(rng, n, 30)
    c = np.array([142, 98, 60], float)[None, None, :] * (1 + 0.10 * serat[..., None] + 0.05 * halus[..., None])
    abu = np.clip(0.35 + 0.25 * cuaca, 0, 0.7)[..., None]
    c = c * (1 - abu) + np.array([118, 110, 98])[None, None, :] * abu
    retak = np.clip((gaussian_filter(rng.normal(0, 1, (n, n)), (0.5, 25), mode='wrap') * 9 - 2.6), 0, 1)
    c *= (1 - 0.45 * retak[..., None])
    _simpan(c, path)

def _plester(folder, n=1024, seed=23):
    rng = np.random.default_rng(seed)
    halus = rng.normal(0, 1, (n, n)); kasar = _wrapnoise(rng, n, 2.5); noda = _wrapnoise(rng, n, 70); noda2 = _wrapnoise(rng, n, 18)
    aliran = gaussian_filter(rng.normal(0, 1, (n, n)), (90, 3), mode='wrap'); aliran /= aliran.std()
    c = np.array([206, 201, 187], float)[None, None, :] * (1 + 0.02 * halus[..., None] + 0.025 * kasar[..., None])
    kotor = np.clip(0.18 * noda + 0.12 * noda2 + 0.25 * np.clip(aliran - 0.6, 0, 3), 0, 0.65)[..., None]
    c = c * (1 - kotor) + np.array([112, 108, 92])[None, None, :] * kotor
    lumut = np.clip((noda2 - 1.8) * 0.6, 0, 0.5)[..., None] * np.clip(-noda + 0.3, 0, 1)[..., None]
    c = c * (1 - lumut) + np.array([70, 82, 52])[None, None, :] * lumut
    _simpan(c, f'{folder}/plester_pos.png')
    _normal_dari_tinggi(gaussian_filter(kasar * 0.4 + 0.1 * halus, 0.8, mode='wrap'), 2.0).save(f'{folder}/plester_pos_normal.png')

def _papan_pos(path):
    im = Image.new('RGB', (1280, 80), (20, 44, 92)); d = ImageDraw.Draw(im)
    d.rectangle([4, 4, 1275, 75], outline=(230, 230, 230), width=3)
    d.text((640, 41), 'POS SATPAM  ·  INSTITUT TEKNOLOGI KALIMANTAN', font=ImageFont.truetype(FONT_B, 44), fill=(245, 245, 245), anchor='mm')
    a = np.array(im).astype(float)
    rng = np.random.default_rng(5); a *= 1 - 0.12 * np.clip(gaussian_filter(rng.normal(0, 1, a.shape[:2]), 8) * 4, 0, 1)[..., None]
    _simpan(a, path)

def _layar_cctv(path):
    w, h = 640, 400
    rng = np.random.default_rng(9)
    im = Image.new('RGB', (w, h), (0, 0, 0)); d = ImageDraw.Draw(im)
    F = ImageFont.truetype(FONT_B, 13)
    for k in range(4):
        x0, y0 = (k % 2) * w // 2, (k // 2) * h // 2
        cw, ch = w // 2, h // 2
        yy, xx = np.mgrid[0:ch, 0:cw].astype(float)
        vx, vy = cw * (0.4 + 0.2 * rng.random()), ch * 0.42
        lantai = np.clip((yy - vy) / (ch - vy), 0, 1); dinding = np.abs(xx - vx) / cw
        g = 40 + 70 * lantai + 50 * np.clip(1 - dinding * 2.2, 0, 1) * (yy < vy + 30)
        g += rng.normal(0, 9, g.shape)
        tile = Image.fromarray(np.clip(g, 0, 255).astype(np.uint8)).convert('RGB')
        td = ImageDraw.Draw(tile)
        for s in np.linspace(0, 1, 6):
            td.line([(vx, vy), (s * cw, ch)], fill=(95, 95, 95), width=1)
        td.text((8, 6), f'CAM 0{k + 1}  GEDUNG {"EF"[k % 2]}', font=F, fill=(230, 230, 230))
        td.text((8, ch - 20), '03-12-2026  23:4%d:%02d' % (7 + k, int(rng.integers(0, 60))), font=F, fill=(230, 230, 230))
        td.ellipse([cw - 26, 8, cw - 14, 20], fill=(210, 20, 20)); td.text((cw - 58, 6), 'REC', font=F, fill=(230, 230, 230))
        im.paste(tile, (x0, y0))
        d.rectangle([x0, y0, x0 + cw - 1, y0 + ch - 1], outline=(10, 10, 10), width=3)
    a = np.array(im).astype(float)
    a[::3] *= 0.85
    a[..., 1] *= 1.05
    _simpan(a, path)

def tekstur_horor(folder):
    _kain(f'{folder}/seragam_krem.png', (0.70, 0.60, 0.43), seed=31)
    _kain(f'{folder}/celana_coklat.png', (0.21, 0.145, 0.095), seed=32, kontras=1.3)
    _atribut(f'{folder}/atribut_satpam.png')
    _cat_loker(folder); _kayu_bangku(f'{folder}/kayu_bangku.png'); _plester(folder)
    _papan_pos(f'{folder}/papan_pos.png'); _layar_cctv(f'{folder}/layar_cctv.png')

# ------------------------------------------------------------------ ekspor
def tulis_mtl(path, nama_mat):
    with open(path, 'w') as f:
        for n in nama_mat:
            m = G.MATS[n]; kd = m['kd']
            f.write(f'newmtl {n}\nKa 0.1 0.1 0.1\nKd {kd[0]:.3f} {kd[1]:.3f} {kd[2]:.3f}\nKs 0.2 0.2 0.2\nNs {int(10 + m["sm"] * 200)}\nd {m["d"]}\nillum 2\n')
            if m['em']: f.write(f'Ke {kd[0]:.2f} {kd[1]:.2f} {kd[2]:.2f}\n')
            if m['tex']: f.write(f'map_Kd {m["tex"]}\n')
            if m.get('nrm'): f.write(f'map_Bump {m["nrm"]}\n')
            f.write('\n')

MODEL_HOROR = {'Satpam': satpam, 'Loker': loker, 'Pistol': pistol, 'BangkuPanjang': bangku_panjang, 'PosSatpam': pos_satpam}

def buat_semua(folder):
    tekstur_horor(folder)
    hasil = {}; mats = set()
    for nama, fn in MODEL_HOROR.items():
        D = fn(); hasil[nama] = D
        for g in D: mats |= set(D[g])
        print(nama, K.ekspor_obj(D, f'{folder}/{nama}.obj', mtl='Horor.mtl', judul=f'{nama} - Mode Horor Gedung E & F ITK'), 'face')
    tulis_mtl(f'{folder}/Horor.mtl', sorted(mats))
    return hasil

if __name__ == '__main__':
    buat_semua(sys.argv[1] if len(sys.argv) > 1 else G.MODEL)
