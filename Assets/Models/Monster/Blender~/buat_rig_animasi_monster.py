# Rig + animasi monster "The Shepbird" untuk The Lab Nightmare.
# Sumber: source/Character_Lowpoly_UVs.fbx (tidak diubah) -> salinan turunan: Monster_Shepbird.blend + Monster_Shepbird.fbx
# Aksi: Idle, Jalan, Lari, Lumpuh (kena APAR), Serang.
import bpy, math, numpy as np
from mathutils import Vector, Matrix, Quaternion, Euler

SRC = '/mnt/user-data/uploads/the-shepbird/source/Character_Lowpoly_UVs.fbx'
OUT = '/home/claude/monster/out'
import os; os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
sc = bpy.context.scene
sc.render.fps = 30

ZMIN, YC, TINGGI = -0.19584, 0.02, 2.1
K = TINGGI / (0.0245 - ZMIN)
T = Matrix.Scale(K, 4) @ Matrix.Translation((0, -YC, -ZMIN))
def P(x, y, z): return T @ Vector((x, y, z))          # koordinat asli -> koordinat akhir (meter, alas z=0, depan -Y)

# ---- meshes: terapkan transform, lepas induk, gabung jadi satu objek
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
bagian = {}
for o in meshes:
    mw = o.matrix_world.copy()
    o.parent = None
    o.data.transform(T @ mw)
    o.matrix_world = Matrix.Identity(4)
    bagian[o.name] = len(o.data.vertices)
for o in list(bpy.data.objects):
    if o.type == 'EMPTY': bpy.data.objects.remove(o)
# catat rentang verteks per bagian sebelum digabung
urut = [o.name for o in meshes]
for o in bpy.data.objects: o.select_set(False)
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
# tandai bagian lewat vertex group sementara
for o in meshes:
    vg = o.vertex_groups.new(name='BAGIAN_' + o.name)
    vg.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
bpy.ops.object.join()
mon = bpy.context.view_layer.objects.active
mon.name = 'Monster_Shepbird'; mon.data.name = 'Monster_Shepbird'

# ---- armature
arm_data = bpy.data.armatures.new('Rig_Monster')
rig = bpy.data.objects.new('Rig_Monster', arm_data)
sc.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
for o in bpy.data.objects: o.select_set(False)
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones
def tulang(nama, a, b, induk=None, sambung=False):
    t = eb.new(nama); t.head = P(*a); t.tail = P(*b)
    if induk: t.parent = eb[induk]; t.use_connect = sambung
    return t
tulang('Root', (0, 0.02, -0.196), (0, 0.02, -0.17))
tulang('Hips', (0, 0.02, -0.13), (0, 0.02, -0.08), 'Root')
tulang('Spine', (0, 0.02, -0.08), (0, 0.02, -0.055), 'Hips', True)
tulang('Chest', (0, 0.02, -0.055), (0, 0.02, -0.036), 'Spine', True)
tulang('Neck', (0, 0.018, -0.036), (0, 0.006, -0.02), 'Chest')
tulang('Head', (0, 0.006, -0.02), (0, -0.004, 0.02), 'Neck', True)
for s, n in ((1, 'L'), (-1, 'R')):
    tulang('Bahu.' + n, (s * 0.008, 0.02, -0.042), (s * 0.03, 0.02, -0.046), 'Chest')
    tulang('LenganAtas.' + n, (s * 0.03, 0.02, -0.046), (s * 0.052, 0.02, -0.068), 'Bahu.' + n, True)
    tulang('LenganBawah.' + n, (s * 0.052, 0.02, -0.068), (s * 0.064, 0.02, -0.088), 'LenganAtas.' + n, True)
    tulang('Tangan.' + n, (s * 0.064, 0.02, -0.088), (s * 0.092, 0.02, -0.103), 'LenganBawah.' + n, True)
tulang('Jubah.Depan', (0, 0.0, -0.13), (0, -0.045, -0.192), 'Hips')
tulang('Jubah.Belakang', (0, 0.04, -0.13), (0, 0.10, -0.192), 'Hips')
tulang('Jubah.L', (0.025, 0.02, -0.13), (0.052, 0.02, -0.192), 'Hips')
tulang('Jubah.R', (-0.025, 0.02, -0.13), (-0.052, 0.02, -0.192), 'Hips')
bpy.ops.object.mode_set(mode='OBJECT')

# ---- bobot (jarak ke ruas tulang, per bagian model)
seg = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in arm_data.bones}
V = np.array([tuple(v.co) for v in mon.data.vertices])
def jarak(p, nm):
    a, b = seg[nm]; ab = b - a
    t = np.clip(((p - a) @ ab) / (ab @ ab), 0, 1)
    return np.linalg.norm(p - (a[None, :] + t[:, None] * ab[None, :]), axis=1)
bagian_v = {}
for vg in mon.vertex_groups:
    if vg.name.startswith('BAGIAN_'):
        nm = vg.name[7:]
        bagian_v[nm] = np.array([v.index for v in mon.data.vertices if any(g.group == vg.index for g in v.groups)])
lengan = lambda n: ['Bahu.' + n, 'LenganAtas.' + n, 'LenganBawah.' + n, 'Tangan.' + n]
aturan = {
    'Skull_low': ['Head'], 'Eyes_low': ['Head'], 'Ears_low': ['Head'], 'EarFur_low': ['Head'],
    'Head_low': ['Head', 'Neck'],
    'Feathers_low': ['Head', 'Neck', 'Chest'], 'BackFur_low': ['Head', 'Neck', 'Chest'],
    'Belt_low': ['Hips', 'Spine'], 'BeltTie_low': ['Hips', 'Jubah.Depan', 'Jubah.L'],
    'BagBody_low': ['Hips'], 'BagClip_low': ['Hips'], 'BagClipStrip_low': ['Hips'], 'BagStrips_low': ['Hips'], 'BagTop_low': ['Hips'],
}
semua = ['Hips', 'Spine', 'Chest', 'Neck', 'Jubah.Depan', 'Jubah.Belakang', 'Jubah.L', 'Jubah.R']
bobot = {}   # tulang -> (idx, w)
for nm, idx in bagian_v.items():
    P_ = V[idx]
    for sisi_tanda, sisi in ((1, 'L'), (-1, 'R')):
        if nm == 'Hands_low':
            sel = idx[(P_[:, 0] * sisi_tanda) > 0]; kand = ['LenganBawah.' + sisi, 'Tangan.' + sisi]
        elif nm == 'Body_low':
            sel = idx[(P_[:, 0] * sisi_tanda) >= 0] if sisi == 'L' else idx[(P_[:, 0] * sisi_tanda) > 0]
            kand = semua + lengan(sisi)
        else:
            if sisi == 'R': continue
            sel = idx; kand = aturan.get(nm, ['Chest'])
        if len(sel) == 0: continue
        Q = V[sel]
        D = np.stack([jarak(Q, b) for b in kand], 1)
        W = 1.0 / (D * D + (0.02 * K * 0.05) ** 2) ** 2
        # hanya 3 tulang terdekat
        if W.shape[1] > 3:
            ambang = -np.sort(-W, 1)[:, 2:3]; W[W < ambang] = 0
        W /= W.sum(1, keepdims=True)
        for j, b in enumerate(kand):
            m = W[:, j] > 0.01
            if m.any(): bobot.setdefault(b, []).append((sel[m], W[m, j]))
for vg in list(mon.vertex_groups):
    if vg.name.startswith('BAGIAN_'): mon.vertex_groups.remove(vg)
for b in arm_data.bones:
    vg = mon.vertex_groups.new(name=b.name)
    for idx, w in bobot.get(b.name, []):
        for i, ww in zip(idx.tolist(), w.tolist()): vg.add([i], ww, 'REPLACE')
mon.parent = rig
mod = mon.modifiers.new('Armature', 'ARMATURE'); mod.object = rig

# ---- animasi: rotasi dalam ruang armature (sumbu dunia) -> rotasi lokal tulang
def rot_lokal(pb, q_dunia):
    r = pb.bone.matrix_local.to_quaternion()
    return r.inverted() @ q_dunia @ r
def Q(rx=0, ry=0, rz=0): return Euler((math.radians(rx), math.radians(ry), math.radians(rz)), 'XYZ').to_quaternion()
pose = rig.pose.bones
for pb in pose: pb.rotation_mode = 'QUATERNION'

def buat_aksi(nama, n_frame, fungsi, loop=True):
    act = bpy.data.actions.new(nama)
    rig.animation_data_create(); rig.animation_data.action = act
    langkah = 2 if n_frame > 30 else 1
    frames = list(range(0, n_frame + 1, langkah))
    if frames[-1] != n_frame: frames.append(n_frame)
    for f in frames:
        t = (f / n_frame) if loop else f / n_frame
        for pb in pose: pb.rotation_quaternion = Quaternion(); pb.location = Vector()
        rots, root_loc = fungsi(t)
        for nm, q in rots.items(): pose[nm].rotation_quaternion = rot_lokal(pose[nm], q)
        if root_loc is not None:
            # lokasi Root dalam ruang lokal tulang (sumbu tulang Root: Y ke atas dunia)
            pose['Root'].location = pose['Root'].bone.matrix_local.to_3x3().inverted() @ Vector(root_loc)
        for pb in pose:
            pb.keyframe_insert('rotation_quaternion', frame=f + 1, group=pb.name)
            if pb.name == 'Root': pb.keyframe_insert('location', frame=f + 1, group=pb.name)
    act.use_fake_user = True
    # simpan di NLA supaya setiap aksi ikut diekspor & mudah diputar di Blender
    tr = rig.animation_data.nla_tracks.new(); tr.name = nama
    st = tr.strips.new(nama, 1, act); st.mute = False
    rig.animation_data.action = None
    return act

S = math.sin; C = math.cos; TAU = 2 * math.pi
def idle(t):
    a = TAU * t
    return ({'Chest': Q(3 * S(a)), 'Spine': Q(2 + 1.5 * S(a)), 'Neck': Q(-2 * S(a), 0, 4 * S(a / 1)),
             'Head': Q(4 * S(a + 0.8), 10 * S(a), 0),
             'LenganAtas.L': Q(4 * S(a), 0, 6 + 3 * S(a)), 'LenganAtas.R': Q(4 * S(a + 0.5), 0, -6 - 3 * S(a + 0.5)),
             'LenganBawah.L': Q(-8 - 4 * S(a)), 'LenganBawah.R': Q(-8 - 4 * S(a + 0.5)),
             'Tangan.L': Q(0, 0, 10 * S(a * 2)), 'Tangan.R': Q(0, 0, -10 * S(a * 2)),
             'Jubah.Depan': Q(-2 * S(a)), 'Jubah.Belakang': Q(2 * S(a))},
            (0, 0, 0.015 * S(a)))
def jalan(t):
    a = TAU * t
    return ({'Hips': Q(0, 0, 6 * S(a)), 'Spine': Q(6, 0, -3 * S(a)), 'Chest': Q(3, 0, -4 * S(a)),
             'Neck': Q(-4, 0, 3 * S(a)), 'Head': Q(-3 + 4 * S(2 * a), 0, 2 * S(a)),
             'LenganAtas.L': Q(28 * S(a), 0, 4), 'LenganAtas.R': Q(-28 * S(a), 0, -4),
             'LenganBawah.L': Q(-15 - 10 * S(a)), 'LenganBawah.R': Q(-15 + 10 * S(a)),
             'Tangan.L': Q(-10 * S(a)), 'Tangan.R': Q(10 * S(a)),
             'Jubah.Depan': Q(-12 * S(2 * a)), 'Jubah.Belakang': Q(10 * S(2 * a)),
             'Jubah.L': Q(0, 8 * S(a), 0), 'Jubah.R': Q(0, -8 * S(a), 0)},
            (0, 0, 0.05 * abs(S(a))))
def lari(t):
    a = TAU * t
    return ({'Hips': Q(8, 0, 8 * S(a)), 'Spine': Q(14, 0, -5 * S(a)), 'Chest': Q(10, 0, -6 * S(a)),
             'Neck': Q(-14, 0, 4 * S(a)), 'Head': Q(-10 + 6 * S(2 * a), 0, 3 * S(a)),
             # cakar terulur ke depan mengejar pemain
             'LenganAtas.L': Q(-70 + 18 * S(a), 0, 25), 'LenganAtas.R': Q(-70 - 18 * S(a), 0, -25),
             'LenganBawah.L': Q(-20 + 15 * S(a)), 'LenganBawah.R': Q(-20 - 15 * S(a)),
             'Tangan.L': Q(-25 + 20 * S(2 * a)), 'Tangan.R': Q(-25 - 20 * S(2 * a)),
             'Jubah.Depan': Q(-28 + 12 * S(2 * a)), 'Jubah.Belakang': Q(32 + 12 * S(2 * a)),
             'Jubah.L': Q(0, 14 * S(a), 0), 'Jubah.R': Q(0, -14 * S(a), 0)},
            (0, 0, 0.09 * abs(S(a))))
def lumpuh(t):
    a = TAU * t
    return ({'Spine': Q(22, 0, 6 * S(a)), 'Chest': Q(12, 0, 0), 'Neck': Q(18), 'Head': Q(10, 0, 18 * S(4 * a)),
             # tangan menutupi wajah (kena semprotan APAR)
             'LenganAtas.L': Q(-95, -20, 35), 'LenganAtas.R': Q(-95, 20, -35),
             'LenganBawah.L': Q(-60, 0, 20 + 6 * S(6 * a)), 'LenganBawah.R': Q(-60, 0, -20 - 6 * S(6 * a)),
             'Tangan.L': Q(-30), 'Tangan.R': Q(-30),
             'Hips': Q(0, 0, 5 * S(a)), 'Jubah.Depan': Q(-5), 'Jubah.Belakang': Q(8)},
            (0.04 * S(a), 0, -0.06))
def serang(t):
    # tarik ke belakang lalu menerkam ke depan
    k = math.sin(math.pi * min(1, t / 0.35)) if t < 0.35 else 0
    m = max(0.0, math.sin(math.pi * (t - 0.35) / 0.65)) if t >= 0.35 else 0
    return ({'Spine': Q(-12 * k + 30 * m), 'Chest': Q(-8 * k + 15 * m), 'Neck': Q(10 * k - 20 * m), 'Head': Q(-15 * m),
             'LenganAtas.L': Q(40 * k - 100 * m, 0, 40 * k + 20 * m), 'LenganAtas.R': Q(40 * k - 100 * m, 0, -40 * k - 20 * m),
             'LenganBawah.L': Q(-30 * k - 10 * m), 'LenganBawah.R': Q(-30 * k - 10 * m),
             'Tangan.L': Q(-40 * m), 'Tangan.R': Q(-40 * m),
             'Jubah.Depan': Q(-20 * m), 'Jubah.Belakang': Q(25 * m)},
            (0, -0.35 * m, 0.04 * k))

AKSI = [('Idle', 60, idle, True), ('Jalan', 40, jalan, True), ('Lari', 24, lari, True), ('Lumpuh', 40, lumpuh, True), ('Serang', 30, serang, False)]
for a in AKSI: buat_aksi(*a)
rig.animation_data.action = bpy.data.actions['Idle']
sc.frame_start, sc.frame_end = 1, 61

# ---- material dengan tekstur (path relatif ke folder Textures di sebelah file .blend)
for m in mon.data.materials:
    if not m: continue
    m.use_nodes = True
    nt = m.node_tree; b = nt.nodes.get('Principled BSDF')
    def tex(akhir, non_color=False):
        f = OUT + '/Textures/' + m.name + '_' + akhir + '.png'
        img = bpy.data.images.load(f, check_existing=True) if os.path.exists(f) else bpy.data.images.new(m.name + '_' + akhir, 4, 4)
        if non_color: img.colorspace_settings.name = 'Non-Color'
        n = nt.nodes.new('ShaderNodeTexImage'); n.image = img; return n
    nt.links.new(tex('Base_color').outputs['Color'], b.inputs['Base Color'])
    nt.links.new(tex('Roughness', True).outputs['Color'], b.inputs['Roughness'])
    nt.links.new(tex('Metallic', True).outputs['Color'], b.inputs['Metallic'])
    nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tex('Normal', True).outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
    if m.name == 'Mat_Feathers': nt.links.new(tex('Opacity', True).outputs['Alpha'], b.inputs['Alpha'])
    if m.name == 'Mat_Eyes':
        nt.links.new(tex('Emissive').outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3.0

bpy.ops.wm.save_as_mainfile(filepath=OUT + '/Blender~/Monster_Shepbird.blend')
bpy.ops.file.make_paths_relative()
bpy.ops.wm.save_mainfile()

# ---- FBX untuk Unity (mesh + rig + 5 klip animasi)
for o in bpy.data.objects: o.select_set(o.name in ('Monster_Shepbird', 'Rig_Monster'))
bpy.ops.export_scene.fbx(filepath=OUT + '/Monster_Shepbird.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'},
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=False,
    axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
    path_mode='STRIP', mesh_smooth_type='FACE', use_armature_deform_only=True, armature_nodetype='NULL')
print('SELESAI', len(mon.data.vertices), 'verteks', len(mon.data.polygons), 'poligon', [a.name for a in bpy.data.actions])
