#!/usr/bin/env python3
"""Bangun semua: Gedung E & F + parkiran (OBJ), kendaraan (OBJ terpisah), dan GLB pratinjau."""
import sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gedung_ef as G
import kendaraan as K
import pratinjau as P

def main(glb=None):
    G.build(); G.export(None)
    kend = K.buat_semua(G.MODEL)
    print('kendaraan di parkiran:', len(G.KENDARAAN))
    if not glb: return
    import trimesh
    scene = trimesh.Scene(); imgs = {}
    P.tambah(scene, G, G.DATA, G.MODEL, imgs, 'gedung')
    NH = {n: K.normal_halus(D) for n, D in kend.items()}
    for i, (jenis, tipe, warna, pos, arah) in enumerate(G.KENDARAAN):
        if jenis == 'Mobil':
            n = 'Mobil_Hatchback' if tipe == 'H' else 'Mobil_MPV'
            P.tambah(scene, G, kend[n], G.MODEL, imgs, f'v{i}', P.pose(pos, arah), NH[n], {'Cat_Mobil': P.WARNA[warna]})
        else:
            P.tambah(scene, G, kend['Motor_Sport'], G.MODEL, imgs, f'v{i}', P.pose(pos, arah, math.radians(-7)), NH['Motor_Sport'], {'Cat_Motor': P.WARNA[warna]})
    scene.export(glb); print('GLB pratinjau ok')

if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else None)
