#!/usr/bin/env python3
"""Tata letak Mode Horor -> Model/TataLetakHoror.json (dibaca menu Unity "Pasang Mode Horor").
Koordinat dunia model GedungEF_ITK.obj (1 unit = 1 m). yaw = derajat Unity (sumbu +z lokal -> arah (sin yaw, 0, cos yaw))."""
import json, math, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import gedung_ef as G

# Importer OBJ Unity membalik sumbu X (x_unity = -x_obj). Semua koordinat JSON ditulis dalam ruang Unity:
# x dibalik dan yaw dicerminkan (yaw_unity = -yaw), supaya loker/rute/pos/bangku/catatan cocok dengan gedung.
def v3(p): return {'x': round(-float(p[0]), 3) + 0.0, 'y': round(float(p[1]), 3), 'z': round(float(p[2]), 3)}
def yu(yaw): return round((-float(yaw)) % 360.0, 3)

def dunia(Bc, p): return G.ke_dunia(Bc, p)
def yaw_dunia(Bc, yaw): return (yaw + (180.0 if Bc == 'F' else 0.0)) % 360.0

def kamar(Bc, f, side, k):
    """ruang ke-k (urutan rooms_of) di sisi koridor -> (z0, z1, label)"""
    zl = G.rooms_of(f, side)
    for s, z0, z1, lab in G.room_labels(Bc, f):
        if s == side and abs(z1 - zl[k]) < 1e-3: return z0, z1, lab
    raise ValueError


# ------------------------------------------------------------------ catatan cerita (sesuai GDD The Lab Nightmare)
# Twist GDD: mahasiswa kolaps (henti jantung karena kelelahan) di meja lab pukul 02:14; Satpam yang "mengejar"
# adalah proyeksi Satpam asli yang sedang memberi CPR & memanggil ambulans. Gerbang depan = sadar kembali.
CATATAN = [
    # (judul, isi, gedung, posisi lokal gedung (x, y_relatif_lantai, z) atau None, lantai, yaw)
    ('Pengumuman Kampus (1/8)',
     'PENGUMUMAN\nGedung E & F dikunci pukul 22.00 WITA. Mahasiswa DILARANG menginap di lab maupun ruang kelas. '
     'Satpam berpatroli sepanjang malam.\n\nDi bawahnya ada tulisan tangan yang gemetar:\n'
     '"Jam di lobi berhenti di 02:14. Jam di lorong juga. Jam di HP-ku juga... Kenapa semuanya 02:14?"',
     'E', (-2.5, 0.0, -5.0), 1, 25.0),
    ('Catatan Tugas Proyek (2/8)',
     'Deadline tugas proyek: besok pukul 08.00.\nSudah tiga malam aku hampir tidak tidur. Ini kopi sachet keenam malam ini.\n\n'
     'Laptopku kutaruh di meja dosen biar bisa di-charge, lalu aku duduk di kursi sebentar... cuma mau memejamkan mata lima menit.\n'
     'SEMUA tugasku ada di laptop itu. Kalau aku ketiduran: AMBIL LAPTOPNYA DULU, baru cari jalan keluar.\n\n'
     'Dadaku terasa berat dan tangan kiriku kesemutan... mungkin cuma kurang tidur.',
     'E', (-12.58, 0.77, -17.6), 1, -8.0),
    ('Kertas Basah di Wastafel (3/8)',
     'Wajahku di cermin pucat sekali. Bibirku kebiruan.\nAku membasuh muka berkali-kali, tapi airnya tidak terasa dingin... tidak terasa apa-apa.\n\n'
     'Dari kejauhan terdengar sirine ambulans. Setiap aku menemukan kertas seperti ini, suaranya makin dekat.',
     'WC_E1', None, 1, 90.0),
    ('Buku Jaga Satpam (4/8)',
     'Petugas jaga malam - Pos Satpam ITK\n22.05  Semua ruangan dikunci. Lab komputer dikunci dari luar.\n'
     '01.50  Monitor di lab masih menyala. Mungkin ada yang lupa mematikan.\n02.14  Cek lab.\n\n'
     'Halaman berikutnya tertulis tergesa-gesa:\n"ADA MAHASISWA TIDAK SADAR DI MEJA LAB! TIDAK BERNAPAS! TELEPON AMBULANS SEKARANG!"',
     'POS', None, 0, 180.0),
    ('Catatan Log Medis #02 (5/8)',
     'Pukul 02:16 - Pasien mahasiswa, sekitar 21 tahun, ditemukan tidak sadarkan diri di meja lab komputer.\n'
     'Tidak bernapas. Nadi tidak teraba.\n\nTindakan: resusitasi jantung paru (CPR) oleh petugas keamanan kampus sambil menunggu ambulans.',
     'E', (-12.58, 0.77, -38.933), 2, 6.0),
    ('Suara yang Memanggil (6/8)',
     'Setiap kali Satpam itu mendekat, dadaku seperti ditekan keras.\nSatu... dua... tiga... empat... seperti ada yang menghitung.\n\n'
     'Dan samar-samar aku mendengar suaranya: "Dik! Bangun, Dik! Bertahan! Ambulansnya sudah dekat!"\n'
     'Kenapa suara orang yang memburuku terdengar seperti orang yang menangis?',
     'F', (-12.58, 0.77, -28.267), 1, -12.0),
    ('Catatan Log Medis #03 (7/8)',
     'Pukul 02:21 - AED (alat kejut jantung) dipasang. Kejutan pertama: belum ada respons.\n'
     'Pukul 02:23 - CPR dilanjutkan. Petugas keamanan menolak berhenti.\n\n'
     'Riwayat: kelelahan ekstrem (overwork), kurang tidur berhari-hari, konsumsi kafein berlebih. Kondisi: KRITIS.',
     'E', (-12.58, 0.77, -25.6), 3, 10.0),
    ('Halaman Terakhir (8/8)',
     'Aku mulai mengerti.\nSatpam itu tidak sedang memburuku. Dia sedang berusaha menyelamatkanku.\n'
     'Setiap kali dia hampir menangkapku, bunyi "bip... bip..." di kepalaku makin pelan.\n\n'
     'Gerbang depan ITK. Aku harus sampai ke sana.\nKalau aku sampai di gerbang... mungkin aku akan bangun.',
     'F', (-12.58, 0.77, -17.6), 3, 4.0),
]

# ------------------------------------------------------------------ kode keypad pintu kelas (per gedung & lantai)
KODE_PINTU = {'E1': '0214', 'E2': '7351', 'E3': '4826', 'F1': '1690', 'F2': '5302', 'F3': '9047'}

def _kode(judul, ruang, kode, petunjuk):
    return (judul, f'KODE KEYPAD RUANG KELAS {ruang}\n\n          {kode[0]}  {kode[1]}  {kode[2]}  {kode[3]}\n\n{petunjuk}')

CATATAN_KODE = [
    # di DALAM kelas E101 (tempat spawn) -> kode untuk keluar kelas lantai 1 Gedung E
    _kode('Memo Dosen - Kode Lantai 1 Gedung E', 'GEDUNG E LANTAI 1', KODE_PINTU['E1'],
          'Untuk dosen pengampu: pintu kelas otomatis terkunci pukul 22.00.\nAngkanya sama dengan jam di catatan medis itu... 02:14.')
    + ('E', (-13.45, 0.77, -17.6), 1, 12.0),
    # di LUAR kelas: meja lipat di bawah tangga depan Gedung E (lantai 1)
    _kode('Coretan Petugas Kebersihan - Kode Lantai 2 Gedung E', 'GEDUNG E LANTAI 2', KODE_PINTU['E2'],
          'Catatan petugas kebersihan: jangan lupa bersihkan kelas lantai 2 sebelum jam 10 malam.')
    + ('TANGGA_E_Depan', (2.375, 0.76, 1.4), 1, 70.0),
    # di DALAM kelas E202
    _kode('Kertas Terselip - Kode Lantai 3 Gedung E', 'GEDUNG E LANTAI 3', KODE_PINTU['E3'],
          'Ditulis terburu-buru di balik lembar absensi.\nSiapa pun yang menulis ini... tulisannya mirip tulisanku sendiri.\n\n'
          'P.S. Keycard KHUSUS untuk pintu kaca depan gedung ketinggalan di kursi paling belakang\nsalah satu kelas lantai 3, dekat jendela.')
    + ('E', (-13.45, 0.77, -28.267), 2, -6.0),
    # di LUAR gedung: teras depan pintu masuk Gedung F
    _kode('Kertas di Teras - Kode Lantai 1 Gedung F', 'GEDUNG F LANTAI 1', KODE_PINTU['F1'],
          'Kertas basah terinjak-injak di depan pintu masuk Gedung F.\nAda bekas sepatu satpam di atasnya.')
    + ('LUAR_F', (1.2, 0.6, 1.6), 1, 35.0),
    # di DALAM kelas F103
    _kode('Memo Asisten Lab - Kode Lantai 2 Gedung F', 'GEDUNG F LANTAI 2', KODE_PINTU['F2'],
          'Kode diganti tiap semester. Tolong jangan ditempel di meja!')
    + ('F', (-13.45, 0.77, -38.933), 1, 8.0),
    # di LUAR kelas: wastafel WC pria lantai 2 Gedung F
    _kode('Tisu Bertulisan - Kode Lantai 3 Gedung F', 'GEDUNG F LANTAI 3', KODE_PINTU['F3'],
          'Ditulis di tisu dengan spidol yang hampir habis.\n"Lantai 3. Ruang terakhir. Jangan sampai ketahuan."')
    + ('WC_F2', None, 2, 90.0),
]

# ------------------------------------------------------------------ toilet & urinal asli (model unduhan) di setiap WC
def yaw_arah(Bc, T, d):
    """yaw (derajat, ruang gedung sebelum dicerminkan) dari arah lokal d, lewat transformasi blok WC T (atau None)."""
    o = np.zeros(3); q = np.array(d, float)
    if T is not None: o, q = T(o), T(q)
    o, q = np.array(G.ke_dunia(Bc, o)), np.array(G.ke_dunia(Bc, q))
    dd = q - o
    return float(np.degrees(np.arctan2(dd[0], dd[2])))

def perabot_wc():
    """Titik dinding (di lantai) + arah hadap untuk kloset & urinal. pos = titik di permukaan dinding belakang."""
    out = []
    for Bc in 'EF':
        for f, y0 in enumerate(G.LV, start=1):
            for T, nmT in ((G.wc_depan, 'T1'), (G.wc_belakang, 'T2')):
                for zr0, zr1, pria in G.WC_RUANG:
                    kode = 'P' if pria else 'W'
                    n = G.JUMLAH_BILIK[pria]; wz = (zr1 - zr0) / n
                    for k in range(n):                       # kloset: menempel dinding x = W - WT/2 (mozaik), menghadap -x
                        zc = zr0 + (k + 0.5) * wz
                        p = T(np.array([G.W - G.WT / 2 - 0.024, y0, zc]))
                        out.append({'jenis': 'kloset', 'nama': f'Kloset_{Bc}_L{f}_{nmT}_{kode}{k + 1}',
                                    'pos': v3(G.ke_dunia(Bc, p)), 'yaw': yu(yaw_arah(Bc, T, (-1.0, 0.0, 0.0)))})
                    if pria:
                        for i, xs in enumerate(G.URINAL_X):  # urinal: menempel dinding z = zr1 (marmer), menghadap -z
                            p = T(np.array([xs, y0, zr1 - 0.016]))
                            out.append({'jenis': 'urinal', 'nama': f'Urinal_{Bc}_L{f}_{nmT}_{i + 1}',
                                        'pos': v3(G.ke_dunia(Bc, p)), 'yaw': yu(yaw_arah(Bc, T, (0.0, 0.0, -1.0)))})
    return out

# ------------------------------------------------------------------ alur cerita: keycard pintu kaca E, keycard Gedung F, kunci motor
def item_cerita():
    L3 = G.LV[2]
    ps = (-22.1, 0.0, 35.4)                                    # pos satpam (diputar 180): lokal meja (0.88, -0.84)
    return [
        {'id': 'KartuKacaE', 'nama': 'Keycard_PintuKaca_E', 'model': 'keycard', 'namaItem': 'Keycard Khusus Pintu Kaca Gedung E',
         'pos': v3(G.ke_dunia('E', (13.0, L3 + 0.77, -1.6))), 'yaw': yu(yaw_dunia('E', 25.0))},          # meja dosen E307
        {'id': 'KartuGedungF', 'nama': 'Keycard_Gedung_F', 'model': 'keycard', 'namaItem': 'Keycard Gedung F',
         'pos': v3((ps[0] - 0.88, 0.875, ps[2] + 0.84)), 'yaw': yu(200.0)},                               # meja pos satpam
        {'id': 'KunciMotor', 'nama': 'Kunci_Motor', 'model': 'kuncimotor', 'namaItem': 'Kunci Motor',
         'pos': v3(G.ke_dunia('F', (13.0, L3 + 0.77, -12.267))), 'yaw': yu(yaw_dunia('F', -30.0))},       # meja dosen F306
    ]

def catatan():
    out = []
    for k, (judul, isi, Bc, p, f, yaw) in enumerate(CATATAN + CATATAN_KODE, start=1):
        if Bc.startswith('WC_'):                # meja wastafel WC pria (blok WC depan), mis. WC_E1 / WC_F2
            gb, lt = Bc[3], int(Bc[4])
            y0 = G.LV[lt - 1]
            pw = G.wc_depan(np.array([9.15, y0 + 0.87, -7.875 + 0.38]))
            pos, yw = G.ke_dunia(gb, pw), yaw
        elif Bc.startswith('TANGGA_'):          # area bawah tangga lantai 1 (posisi lokal tangga: lx, y_rel, lz)
            _, gb, nm = Bc.split('_')
            S = [t for t in G.STAIRS if t['nama'] == nm][0]
            pos, yw = G.ke_dunia(gb, G.stair_P(S, p[0], G.LV[0] + p[1], p[2])), yaw_dunia(gb, yaw)
        elif Bc.startswith('LUAR_'):            # luar gedung (koordinat lokal gedung, y dijatuhkan ke tanah di Unity)
            gb = Bc[5]
            pos, yw = G.ke_dunia(gb, p), yaw_dunia(gb, yaw)
        elif Bc == 'POS':                       # meja jaga pos satpam (model PosSatpam, diputar 180)
            ps = (-22.1, 0.0, 35.4)
            pos, yw = (ps[0] + 0.9, 0.9, ps[2] + 0.85), yaw
        else:
            y0 = G.LV[f - 1]
            pos = G.ke_dunia(Bc, (p[0], y0 + p[1], p[2]))
            yw = yaw_dunia(Bc, yaw)
        out.append({'nama': f'Catatan_{k:02d}', 'judul': judul, 'isi': isi, 'pos': v3(pos), 'yaw': yu(yw)})
    return out

def susun():
    out = {'loker': [], 'rute': [], 'bangku': [], 'posSatpam': {}, 'spawn': {}}
    for Bc in 'EF':
        for f, y0 in enumerate(G.LV, start=1):
            # --- loker: di dalam kelas, menempel dinding belakang (tidak menghalangi pintu & lorong)
            for side, k in ((-1, 0), (1, len(G.rooms_of(f, 1)) - 2)):
                z0, z1, lab = kamar(Bc, f, side, k)
                p = (side * (7.0 + 3.0), y0, z0 + G.WT / 2 + 0.26)
                out['loker'].append({'nama': f'Loker_{lab}', 'pos': v3(dunia(Bc, p)), 'yaw': yu(yaw_dunia(Bc, 0.0)),
                                     'gedung': Bc, 'lantai': f})
            # --- rute patroli satu lantai: keliling koridor + menengok satu kelas di tiap sisi
            yy = y0 + 0.05
            def masuk_kelas(side, k):
                # pintu -> belakang kelas -> lorong tengah sampai baris depan -> kembali ke pintu
                z0, z1, _ = kamar(Bc, f, side, k)
                zd = z0 + 1.4; zdepan = G.KURSI_BARIS(z0, z1)[0] if G.KURSI_BARIS(z0, z1) else z1 - 3.0
                u = lambda uu: side * (7.0 + uu)
                return [(u(-1.1), zd), (u(1.0), zd), (u(G.KURSI_LORONG_U), z0 + 1.8), (u(G.KURSI_LORONG_U), zdepan),
                        (u(G.KURSI_LORONG_U), z0 + 1.8), (u(1.0), zd), (u(-1.1), zd)]
            titik = ([(-5.6, -3.5), (-5.6, -15.0)] + masuk_kelas(-1, 1) + [(-5.6, -36.0), (-5.6, -44.0),
                     (0.0, -44.5), (5.6, -44.0), (5.6, -36.0)] + masuk_kelas(1, 1) + [(5.6, -15.0), (5.6, -3.5), (0.0, -4.0)])
            out['rute'].append({'nama': f'{Bc}_L{f}', 'gedung': Bc, 'lantai': f,
                                'titik': [v3(dunia(Bc, (x, yy, z))) for x, z in titik]})
        # --- bangku panjang (ending) di lobi lantai 1, menghadap pintu masuk
        out['bangku'].append({'nama': f'BangkuPanjang_Lobi_{Bc}', 'pos': v3(dunia(Bc, (-4.0, G.LV[0], -4.2))), 'yaw': yu(yaw_dunia(Bc, 0.0))})
    # --- parkiran: rute satpam + pos satpam dekat pintu masuk
    pz = G.pz
    parkir = [(1.8, 10.5), (-11.4, pz(120)), (-11.4, pz(1800)), (-22.75, 33.2), (-22.0, 22.0), (1.8, 22.0), (1.8, 33.5)]
    out['rute'].append({'nama': 'Parkir', 'gedung': '-', 'lantai': 0, 'titik': [v3((x, 0.15, z)) for x, z in parkir]})
    out['posSatpam'] = {'nama': 'Pos_Satpam', 'pos': v3((-22.1, 0.0, 35.4)), 'yaw': yu(180.0)}
    out['spawn'] = {'nama': 'Spawn_Horor', 'pos': v3((1.8, 0.2, 13.0)), 'yaw': yu(180.0)}
    out['catatan'] = catatan()
    # spawn pemain di lorong tengah kelas E101 (menghadap papan tulis) + keycard di meja dosen E101
    y0 = G.LV[0]
    out['spawnKelas'] = {'nama': 'Spawn_Kelas_E101', 'pos': v3(G.ke_dunia('E', (-11.62, y0 + 1.15, -21.0))), 'yaw': yu(yaw_dunia('E', 0.0))}
    # (keycard universal lama dihapus: diganti alur cerita - lihat item_cerita())
    out['itemCerita'] = item_cerita()
    out['kodePintu'] = [{'lantai': k, 'kode': v} for k, v in KODE_PINTU.items()]
    # keycard KHUSUS (membuka pintu kaca depan Gedung E & F): terselip di kursi baris paling belakang kelas E306 (lantai 3)
    out['keycardKhusus'] = {'nama': 'Keycard_Khusus_E306', 'pos': v3(G.ke_dunia('E', (14.25, G.LV[2] + 0.48, -17.70))), 'yaw': yu(yaw_dunia('E', -25.0))}
    out['perabotWC'] = perabot_wc()
    # laptop asli (LaptopSET) di meja dosen E101, layar menghadap ke kursi mahasiswa (arah -z lokal gedung)
    out['laptop'] = {'nama': 'Laptop_E101', 'pos': v3(G.ke_dunia('E', (-13.0, y0 + 0.77, -17.62))), 'yaw': yu(yaw_arah('E', None, (0.0, 0.0, -1.0)))}
    return out

if __name__ == '__main__':
    folder = sys.argv[1] if len(sys.argv) > 1 else G.MODEL
    data = susun()
    with open(f'{folder}/TataLetakHoror.json', 'w') as f: json.dump(data, f, indent=1)
    print(len(data['loker']), 'loker,', len(data['rute']), 'rute,', len(data['bangku']), 'bangku')
