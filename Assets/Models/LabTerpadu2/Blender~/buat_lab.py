# Lab Terpadu 2 (The Lab Nightmare) -> Blender:
#  1) Monster_Shepbird (rig + 5 aksi: Idle, Jalan, Lari, Lumpuh, Serang) - salinan dengan tekstur dikemas (packed).
#  2) Pintu lab, pintu toilet putih, pintu server, pintu kaca geser lobi - kurva animasi disalin dari game:
#     PasangLabTerpadu2.cs: pintu engsel kecepatan 2,4, sudutBuka 100° (pintu server ke koridor 88°)
#                           pintu kaca lobi: geser (lebar - 0,04 m), kecepatan 3
#     PintuInteraktif.cs  : nilai(t) = A (1 - e^(-k t)) saat membuka, A e^(-k t) saat menutup.
import bpy, math, os
from mathutils import Vector

OUT = '/home/claude/blend/out/LabTerpadu2'
os.makedirs(OUT, exist_ok=True)
FPS = 30
L = '/mnt/user-data/outputs/LabTerpadu2'

# ---------------------------------------------------------------- 1) monster
bpy.ops.wm.open_mainfile(filepath='/mnt/user-data/outputs/Monster/Blender/Monster_Shepbird.blend')
for im in bpy.data.images:
    im.filepath = '/mnt/user-data/outputs/Monster/Textures/' + os.path.basename(im.filepath)
    try: im.pack()
    except Exception as e: print('gagal pack', im.name, e)
t = bpy.data.texts.get('BACA_SAYA') or bpy.data.texts.new('BACA_SAYA'); t.clear()
t.write("Monster Lab Terpadu 2 - The Lab Nightmare (model The Shepbird, di-rig & dianimasikan ulang).\n"
        "Aksi (sama dengan klip di Assets/Models/Monster/Monster_Shepbird.fbx yang dipakai Animator di game):\n"
        "  Idle, Jalan, Lari  -> dipilih dari parameter Speed (kecepatan NavMeshAgent)\n"
        "  Lumpuh             -> saat disemprot APAR (parameter Lumpuh)\n"
        "  Serang             -> saat dekat pemain (trigger Serang, MonsterAnimasi.cs)\n"
        "Pilih aksi lewat Nonlinear Animation (NLA) atau Action Editor.\n")
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/Monster_Shepbird.blend', compress=True)
print('MONSTER', [a.name for a in bpy.data.actions])

# ---------------------------------------------------------------- 2) pintu
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = FPS

def ambil(blend):
    with bpy.data.libraries.load(blend, link=False) as (src, dst):
        dst.objects = list(src.objects)
    hasil = []
    for o in dst.objects:
        if o is None: continue
        sc.collection.objects.link(o); o.animation_data_clear(); hasil.append(o)
    return hasil

def kurva(nilai_buka, k, f_buka, f_tahan, f_tutup):
    v = [nilai_buka * (1 - math.exp(-k * f / FPS)) for f in range(f_buka + 1)]
    p = v[-1]; v += [p] * f_tahan
    v += [p * math.exp(-k * f / FPS) for f in range(1, f_tutup + 1)]
    v[-1] = 0.0
    return v

F_BUKA, F_TAHAN, F_TUTUP = 60, 15, 60          # k = 2,4 -> butuh ~2 dtk untuk terbuka penuh
def animasi_engsel(o, derajat, k=2.4):
    o.animation_data_create()
    act = bpy.data.actions.new(o.name + '_BukaTutup'); act.use_fake_user = True
    o.animation_data.action = act
    for i, x in enumerate(kurva(derajat, k, F_BUKA, F_TAHAN, F_TUTUP)):
        o.rotation_euler[2] = math.radians(x); o.keyframe_insert('rotation_euler', index=2, frame=i + 1)
    o.rotation_euler[2] = 0

x = 0.0
pintu = ambil(L + '/PintuFoto/PintuLab.blend') + ambil(L + '/PintuPutih/PintuPutih.blend') + ambil(L + '/PintuServer/PintuServer.blend')
for o in sorted(pintu, key=lambda o: o.name):
    o.location = (x, 0, 0); o.rotation_euler = (0, 0, 0)
    animasi_engsel(o, 88.0 if o.name.startswith('PintuServer') else 100.0)
    x += max(o.dimensions.x, 0.8) + 0.8

# pintu kaca geser lobi (dibuat dari ukuran di PasangLabTerpadu2.cs)
def bahan(nama, warna, alpha=1.0, logam=0.0, kasar=0.5):
    m = bpy.data.materials.new(nama); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*warna, 1); b.inputs['Alpha'].default_value = alpha
    b.inputs['Metallic'].default_value = logam; b.inputs['Roughness'].default_value = kasar
    m.diffuse_color = (*warna, alpha)
    return m
kaca = bahan('Kaca_Lobi', (0.6, 0.75, 0.8), 0.25, 0, 0.05); kusen = bahan('Kusen_Aluminium', (0.55, 0.56, 0.58), 1, 0.8, 0.35)
krom = bahan('Gagang_Krom', (0.85, 0.85, 0.87), 1, 1, 0.15)

def kotak(nama, induk, mat, pusat, ukuran):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pusat)
    o = bpy.context.active_object; o.name = nama; o.scale = ukuran
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat); o.parent = induk
    return o

Y0, Y1 = 0.01, 2.38; h = Y1 - Y0
bukaan = [(-7.75, -6.69), (-6.71, -5.65)]
x0 = x + 1.5
grup = bpy.data.objects.new('PintuKaca_Lobi', None); sc.collection.objects.link(grup); grup.location = (x0 + 6.7, 0, 0)
for i, (za, zb) in enumerate(bukaan):
    w = zb - za; zc = (za + zb) / 2
    daun = bpy.data.objects.new('PintuKaca_Lobi_' + 'AB'[i], None); sc.collection.objects.link(daun)
    daun.parent = grup; daun.location = (zc, 0, Y0)
    kotak('Kaca', daun, kaca, (0, 0, h / 2), (w - 0.08, 0.012, h - 0.14))
    kotak('Rangka_Kiri', daun, kusen, (-w / 2 + 0.025, 0, h / 2), (0.05, 0.045, h))
    kotak('Rangka_Kanan', daun, kusen, (w / 2 - 0.025, 0, h / 2), (0.05, 0.045, h))
    kotak('Rangka_Atas', daun, kusen, (0, 0, h - 0.035), (w, 0.045, 0.07))
    kotak('Rangka_Bawah', daun, kusen, (0, 0, 0.05), (w, 0.045, 0.1))
    zg = (1 if i == 0 else -1) * (w / 2 - 0.12)
    for sx in (-0.045, 0.045): kotak('Gagang', daun, krom, (zg, sx, 1.05), (0.025, 0.025, 0.6))
    # geser ke balik kaca mati: (i==0 ? -1 : 1) * (w - 0.04), kecepatan 3
    geser = (-1 if i == 0 else 1) * (w - 0.04)
    daun.animation_data_create(); act = bpy.data.actions.new(daun.name + '_BukaTutup'); act.use_fake_user = True
    daun.animation_data.action = act
    for f, v in enumerate(kurva(geser, 3.0, 45, 15, 45)):
        daun.location.x = zc + v; daun.keyframe_insert('location', index=0, frame=f + 1)
    daun.location.x = zc
kotak('Rel_Atas', grup, kusen, (-6.7, 0, Y1 + 0.035), (4.2, 0.1, 0.07))

for im in bpy.data.images:
    if not im.packed_file:
        try: im.pack()
        except Exception as e: print('gagal pack', im.name, e)
sc.frame_start = 1; sc.frame_end = F_BUKA + F_TAHAN + F_TUTUP + 1
t = bpy.data.texts.new('BACA_SAYA')
t.write("Pintu Lab Terpadu 2 - The Lab Nightmare\n"
        "PintuLab_* (tekstur foto), PintuPutih_* (toilet), PintuServer_95: engsel 100° (server 88°), kecepatan 2,4.\n"
        "  frame 1-61 membuka, 62-76 tertahan, 77-136 menutup.\n"
        "PintuKaca_Lobi A/B: pintu kaca geser lobi (terkunci sampai Keycard Lab Terpadu 2), kecepatan 3,\n"
        "  frame 1-46 membuka, 47-61 tertahan, 62-106 menutup.\n")
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/Pintu_LabTerpadu2.blend', compress=True)
print('PINTU', [o.name for o in bpy.data.objects if o.animation_data and o.animation_data.action])
