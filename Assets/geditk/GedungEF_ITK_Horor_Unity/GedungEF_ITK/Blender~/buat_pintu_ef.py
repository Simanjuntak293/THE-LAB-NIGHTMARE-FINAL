# Gedung E & F (The Lab Nightmare) -> Blender: semua pintu beranimasi + loker persembunyian.
# Kurva animasi disalin dari script game:
#   PintuInteraktif.cs : rot = Slerp(rot, target, 1 - exp(-kecepatan*dt))  -> sudut(t) = A(1 - e^(-k t))
#       engsel: sudutBuka 95° (bilik WC 90°), kecepatan 3,5 | geser (pintu kaca utama): kecepatan 4, ke penanda Geser_
#   LokerAnimasi.cs   : buka 105° selama 0,45 dtk, Slerp k = 14, lalu menutup.
import bpy, math, json, os, sys
from mathutils import Vector

SRC = '/home/claude/GedungEF_ITK/Model'
OUT = '/home/claude/blend/out/GedungEF'
os.makedirs(OUT, exist_ok=True)
FPS = 30

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = FPS

def impor(path):
    sebelum = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=path, forward_axis='NEGATIVE_Z', up_axis='Y', use_split_objects=True, use_split_groups=True)
    return [o for o in bpy.data.objects if o not in sebelum]

def pusat(o):
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return sum(bb, Vector()) / 8

def koleksi(nama, induk=None):
    c = bpy.data.collections.new(nama)
    (induk or sc.collection).children.link(c)
    return c

def pindah(o, kol):
    for c in list(o.users_collection): c.objects.unlink(o)
    kol.objects.link(o)

def kurva_buka_tutup(nilai_buka, k, f_buka=45, f_tahan=15, f_tutup=45):
    """nilai per frame: buka (eksponensial seperti Slerp di game), tahan, lalu tutup."""
    v = []
    for f in range(f_buka + 1): v.append(nilai_buka * (1 - math.exp(-k * f / FPS)))
    puncak = v[-1]
    for f in range(1, f_tahan + 1): v.append(puncak)
    for f in range(1, f_tutup + 1): v.append(puncak * math.exp(-k * f / FPS))
    v[-1] = 0.0
    return v

def kunci(obj, nama_aksi, data_path, indeks, nilai, dasar):
    obj.animation_data_create()
    act = bpy.data.actions.new(nama_aksi); act.use_fake_user = True
    obj.animation_data.action = act
    for i, x in enumerate(nilai):
        if data_path == 'rotation_euler': obj.rotation_euler[indeks] = dasar + x
        else:
            loc = dasar + x; obj.location = loc
        obj.keyframe_insert(data_path, index=indeks if data_path == 'rotation_euler' else -1, frame=i + 1)
    return act

# ------------------------------------------------------------------ gedung
baru = impor(SRC + '/GedungEF_ITK.obj')
print('objek diimpor', len(baru))
kol_gedung = koleksi('Gedung_EF_Statis'); kol_pintu = koleksi('Pintu_Beranimasi'); kol_loker = koleksi('Loker_Persembunyian')
penanda = {}
for o in list(baru):
    if o.name.startswith(('Engsel_', 'Geser_', 'Penanda_')):
        penanda[o.name.split('.')[0]] = pusat(o)
        bpy.data.objects.remove(o)
baru = [o for o in bpy.data.objects if o.type == 'MESH']

# kelompokkan bagian daun pintu: "Pintu_X__Kayu_Pintu" -> "Pintu_X"
bagian = {}
for o in baru:
    dasar = o.name.split('.')[0].split('__')[0]
    if dasar.startswith('Pintu') and ('Engsel_' + dasar in penanda or 'Geser_' + dasar in penanda):
        bagian.setdefault(dasar, []).append(o)

min_b = Vector((min(pusat(o).x for o in baru), min(pusat(o).y for o in baru), 0))
max_b = Vector((max(pusat(o).x for o in baru), max(pusat(o).y for o in baru), 0))
tengah_gedung = (min_b + max_b) / 2

sub_kol = {}
def kol_untuk(nama):
    p = nama.split('_')        # Pintu_E_L1_E101_A / PintuGeser_E_Utama_A
    kunci_k = 'Gedung_' + p[1] + ('_Lantai' + p[2][1:] if len(p) > 2 and p[2].startswith('L') else '_Utama')
    if kunci_k not in sub_kol: sub_kol[kunci_k] = koleksi(kunci_k, kol_pintu)
    return sub_kol[kunci_k]

pivot = {}; arah = {}
for dasar, objs in sorted(bagian.items()):
    c = sum((pusat(o) for o in objs), Vector()) / len(objs)
    e = bpy.data.objects.new(dasar + '_Pivot', None); e.empty_display_type = 'ARROWS'; e.empty_display_size = 0.3
    kol = kol_untuk(dasar); kol.objects.link(e)
    geser = 'Geser_' + dasar in penanda
    if geser: e.location = c
    else:
        h = penanda['Engsel_' + dasar]; e.location = Vector((h.x, h.y, c.z))
    bpy.context.view_layer.update()
    for o in objs:
        mw = o.matrix_world.copy(); o.parent = e; o.matrix_world = mw; pindah(o, kol)
    pivot[dasar] = (e, c, geser)

n_engsel = n_geser = 0
for dasar, (e, c, geser) in sorted(pivot.items()):
    if geser:
        d = penanda['Geser_' + dasar] - c; d.z = 0
        nilai = kurva_buka_tutup(1.0, 4.0)
        e.animation_data_create(); act = bpy.data.actions.new(dasar + '_BukaTutup'); act.use_fake_user = True
        e.animation_data.action = act; dasar_loc = e.location.copy()
        for i, x in enumerate(nilai):
            e.location = dasar_loc + d * x; e.keyframe_insert('location', frame=i + 1)
        e.location = dasar_loc
        n_geser += 1
        continue
    sudut = 90.0 if 'Bilik' in dasar else 95.0
    r = c - e.location; r.z = 0
    tegak = Vector((-r.y, r.x, 0))                       # arah gerak ujung daun untuk putaran +
    pasangan = dasar[:-2] + ('_A' if dasar.endswith('_B') else '_B')
    if dasar.endswith('_B') and pasangan in arah:
        tanda = 1 if tegak.dot(arah[pasangan]) > 0 else -1     # daun ganda membuka ke sisi yang sama
    else:
        ke_dalam = tengah_gedung - c; ke_dalam.z = 0
        tanda = 1 if tegak.dot(ke_dalam) > 0 else -1
    arah[dasar] = tegak * tanda
    nilai = [math.radians(v) * tanda for v in kurva_buka_tutup(sudut, 3.5)]
    e.animation_data_create(); act = bpy.data.actions.new(dasar + '_BukaTutup'); act.use_fake_user = True
    e.animation_data.action = act
    for i, x in enumerate(nilai):
        e.rotation_euler[2] = x; e.keyframe_insert('rotation_euler', index=2, frame=i + 1)
    e.rotation_euler[2] = 0
    n_engsel += 1

# sisanya: gedung statis digabung per objek besar (lebih ringan dibuka di Blender)
statis = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent is None]
for o in statis: pindah(o, kol_gedung)
bpy.ops.object.select_all(action='DESELECT')
for o in statis: o.select_set(True)
bpy.context.view_layer.objects.active = statis[0]
bpy.ops.object.join()
gedung = bpy.context.view_layer.objects.active; gedung.name = 'GedungEF_ITK_Statis'

# ------------------------------------------------------------------ loker (TataLetakHoror.json)
tata = json.load(open(SRC + '/TataLetakHoror.json'))
n_loker = 0
for lk in tata['loker']:
    objs = impor(SRC + '/Loker.obj')
    pen = {}
    for o in list(objs):
        if o.name.startswith(('Engsel_', 'Penanda_')):
            pen[o.name.split('.')[0]] = pusat(o); bpy.data.objects.remove(o); objs.remove(o)
    akar = bpy.data.objects.new(lk['nama'], None); akar.empty_display_size = 0.4
    kol_loker.objects.link(akar)
    for o in objs: o.parent = akar; pindah(o, kol_loker)
    piv = bpy.data.objects.new(lk['nama'] + '_PintuPivot', None); piv.empty_display_size = 0.2
    kol_loker.objects.link(piv); piv.parent = akar
    if 'Engsel_Loker' in pen: piv.location = pen['Engsel_Loker']
    for o in objs:
        if o.name.split('.')[0].startswith('Loker_Pintu'):
            o.parent = piv; o.location = o.location - piv.location
    # posisi Unity -> Blender: Unity (x,y,z) = OBJ(-x,y,z) -> Blender (-x, -z, y); yaw Unity -> rotZ = -yaw
    p = lk['pos']; akar.location = (-p['x'], -p['z'], p['y']); akar.rotation_euler[2] = math.radians(-lk['yaw'])
    # LokerAnimasi: target 105° selama 0,45 dtk (k = 14), lalu kembali 0
    piv.animation_data_create(); act = bpy.data.actions.new(lk['nama'] + '_BukaTutup'); act.use_fake_user = True
    piv.animation_data.action = act
    a = 0.0; nilai = []
    for f in range(0, 31):
        t = f / FPS; target = 105.0 if t < 0.45 else 0.0
        if f > 0: a = a + (target - a) * (1 - math.exp(-14 / FPS))
        nilai.append(a)
    nilai[-1] = 0.0
    for i, x in enumerate(nilai):
        piv.rotation_euler[2] = math.radians(x); piv.keyframe_insert('rotation_euler', index=2, frame=i + 1)
    piv.rotation_euler[2] = 0
    n_loker += 1

# ------------------------------------------------------------------ simpan
sc.frame_start = 1; sc.frame_end = 106
txt = bpy.data.texts.new('BACA_SAYA')
txt.write("Gedung E & F ITK - The Lab Nightmare\n"
          "Pintu engsel: %d daun (95°, bilik WC 90°, kecepatan 3,5 -> kurva eksponensial seperti PintuInteraktif.cs)\n"
          "Pintu kaca geser utama: %d daun (kecepatan 4, geser ke penanda Geser_)\n"
          "Loker persembunyian: %d buah (buka 105° 0,45 dtk, k=14 -> LokerAnimasi.cs)\n"
          "Timeline: frame 1-46 membuka, 47-61 tertahan, 62-106 menutup (30 fps).\n"
          "Setiap pintu punya Empty *_Pivot (engsel) yang dianimasikan; daunnya anak dari pivot.\n"
          "Di game, arah ayun dipilih menjauhi pemain; di sini dipilih satu arah (ubah tanda kunci Z bila perlu).\n" % (n_engsel, n_geser, n_loker))
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/Pintu_GedungEF.blend', compress=True)
print('SELESAI engsel', n_engsel, 'geser', n_geser, 'loker', n_loker, 'objek', len(bpy.data.objects))
