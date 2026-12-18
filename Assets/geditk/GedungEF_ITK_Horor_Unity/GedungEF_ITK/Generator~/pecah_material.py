"""Pecah grup OBJ yang punya banyak material menjadi satu objek per material.

Importer OBJ Unity menyatukan semua material dalam satu objek menjadi SATU material (huruf E ikut tosca,
pohon/aspal putih, dst.). Dengan memecahnya, tiap objek hanya punya satu material sehingga warnanya benar.
Objek pecahan diberi nama  <grup>__<material>  dan di Unity otomatis dipindah menjadi anak dari <grup>
(lihat GedungEMaterialFix.OnPostprocessModel), jadi script yang mencari <grup> tetap bekerja.
Material dengan wajah terbanyak tetap memakai nama grup aslinya.
"""
import sys


def pecah(path):
    with open(path) as f:
        baris = f.read().split('\n')
    awal, grup = [], []          # grup: [nama, {material: [baris f]}, [urutan material]]
    cur = mat = None
    for ln in baris:
        if ln.startswith('o '):
            continue                                   # nama objek ditulis ulang dari baris g
        if ln.startswith('g '):
            cur = [ln[2:].strip(), {}, []]; grup.append(cur); mat = None
            continue
        if cur is None:
            if ln.strip(): awal.append(ln)
            continue
        if ln.startswith('usemtl '):
            mat = ln[7:].strip()
            if mat not in cur[1]: cur[1][mat] = []; cur[2].append(mat)
            continue
        if ln.startswith('f '):
            if mat is None:
                mat = ''; cur[1].setdefault('', []); cur[2].append('')
            cur[1][mat].append(ln)
        # baris s / kosong di dalam grup diabaikan
    out = list(awal); n_pecah = 0
    for nama, isi, urut in grup:
        if not urut: continue
        utama = max(urut, key=lambda m: len(isi[m]))
        for m in [utama] + [m for m in urut if m != utama]:
            if not isi[m]: continue
            nm = nama if m == utama else f'{nama}__{m}'
            if m != utama: n_pecah += 1
            out.append(f'o {nm}'); out.append(f'g {nm}')
            if m: out.append(f'usemtl {m}')
            out.extend(isi[m])
    with open(path, 'w') as f:
        f.write('\n'.join(out) + '\n')
    return n_pecah


if __name__ == '__main__':
    for p in sys.argv[1:]:
        print(p, pecah(p), 'objek pecahan')
