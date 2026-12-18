"""Tulis ulang tabel material di GedungEMaterialFix.cs dari daftar material Python (gedung + kendaraan)."""
import sys, os
sys.path.insert(0, '/home/claude')
import gedung_ef as G
import kendaraan  # mendaftarkan material kendaraan
import horor      # mendaftarkan material mode horor
p = '/home/claude/GedungEF_ITK/Editor/GedungEMaterialFix.cs'
s = open(p).read()
kepala = '        public static readonly Dictionary<string, Info> Tabel = new Dictionary<string, Info>\n        {\n'
a = s.index(kepala) + len(kepala); b = s.index('        };', a)
baris = []
for n, m in G.MATS.items():
    kd = m['kd']
    tex = f'"{m["tex"]}"' if m['tex'] else 'null'
    nrm = f', "{m["nrm"]}"' if m.get('nrm') else ''
    baris.append(f'            {{ "{n}", new Info({kd[0]:.3f}f, {kd[1]:.3f}f, {kd[2]:.3f}f, {m["d"]:.2f}f, {m["sm"]:.2f}f, {m["me"]:.2f}f, {"true" if m["em"] else "false"}, {tex}{nrm}) }},')
s = s[:a] + '\n'.join(baris) + '\n' + s[b:]
open(p, 'w').write(s)
print(len(baris), 'material')
