# Satpam (SkelMesh_Bodyguard_03) - animasi Blender hasil "bake" dari animasi prosedural di game:
# GedungE.SatpamGerakHalus.AnimasiHumanoid() (model humanoid tanpa Animator Controller).
# Rumus (fase, amp, lari, otot) disalin dari script game; animasi di tempat (in-place) seperti di Unity
# (perpindahan dilakukan NavMeshAgent).
import bpy, math, os
from mathutils import Vector, Quaternion, Matrix

OUT = '/home/claude/blend/out/Satpam'
os.makedirs(OUT, exist_ok=True)
SRC = '/mnt/user-data/uploads/Assets/BodyGuards'

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.fps = 30
bpy.ops.import_scene.fbx(filepath=SRC + '/Meshes/SkelMesh_Bodyguard_03.fbx', automatic_bone_orientation=False)
rig = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
rig.name = 'Rig_Satpam'; rig.data.name = 'Rig_Satpam'

# ---- material: tekstur asli Bodyguard 03 (salinan PNG dari TGA, file asli tidak diubah)
img_d = bpy.data.images.load(OUT + '/Boduguard_03_D.png'); img_d.name = 'Boduguard_03_D'
img_n = bpy.data.images.load(OUT + '/Boduguard_03_N.png'); img_n.name = 'Boduguard_03_N'
img_n.colorspace_settings.name = 'Non-Color'
for m in bpy.data.materials:
    m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); bs = nt.nodes.new('ShaderNodeBsdfPrincipled')
    td = nt.nodes.new('ShaderNodeTexImage'); td.image = img_d
    tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = img_n
    nm = nt.nodes.new('ShaderNodeNormalMap')
    nt.links.new(td.outputs['Color'], bs.inputs['Base Color'])
    nt.links.new(tn.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], bs.inputs['Normal'])
    nt.links.new(bs.outputs['BSDF'], out.inputs['Surface'])
    bs.inputs['Roughness'].default_value = 0.7
    m.name = 'Satpam_Bodyguard_03'

# ---- sumbu tubuh (ruang armature): depan = arah jari kaki, kiri = +X
B = rig.data.bones
def h(n): return B[n].head_local.copy()
maju = (h('LeftToeBase') - h('LeftFoot'))
# bone rest dalam ruang armature: Armature object diputar 90° (FBX Y-up); hitung di ruang armature (data bone)
atas = (h('Head') - h('Hips')).normalized()
maju = maju - atas * maju.dot(atas); maju.normalize()
samping = atas.cross(maju).normalized()          # sumbu kiri-kanan

pose = rig.pose.bones
for pb in pose: pb.rotation_mode = 'QUATERNION'

def rot_lokal(nama, q_arm):
    r = B[nama].matrix_local.to_quaternion()
    return r.inverted() @ q_arm @ r

def ujung(nama_a, nama_b): return h(nama_b) - h(nama_a)

def tanda(nama_a, nama_b, sumbu, target):
    """pilih arah putar (+1/-1) supaya ujung tulang bergerak ke arah 'target'."""
    v = ujung(nama_a, nama_b)
    q = Quaternion(sumbu, math.radians(5))
    return 1 if (q @ v - v).dot(target) > 0 else -1

S_PAHA = tanda('LeftUpLeg', 'LeftLeg', samping, maju)          # + = paha ke depan
S_LUTUT = tanda('LeftLeg', 'LeftFoot', samping, -maju)          # + = lutut menekuk (kaki ke belakang)
S_LENGAN_L = tanda('LeftArm', 'LeftForeArm', maju, -atas)       # + = lengan kiri turun
S_LENGAN_R = tanda('RightArm', 'RightForeArm', maju, -atas)
S_AYUN = tanda('LeftArm', 'LeftForeArm', samping, maju)          # + = lengan ke depan (setelah turun kira-kira sama)
S_SIKU_L = tanda('LeftForeArm', 'LeftHand', atas, maju)          # + = siku menekuk ke depan (pose-T)
S_SIKU_R = tanda('RightForeArm', 'RightHand', atas, maju)
S_BADAN = tanda('Spine', 'Head', samping, maju)                  # + = badan condong ke depan
S_TOLEH = 1

def Qa(sumbu, derajat): return Quaternion(sumbu, math.radians(derajat))

# rentang otot Unity (derajat) untuk mengubah nilai otot (-1..1) ke sudut
def otot(v, mn, mx): return v * (mx if v > 0 else -mn)

LENGAN_TURUN = 0.62                       # lenganTurunHumanoid di SatpamGerakHalus
def pose_satpam(fase, amp, lari):
    s = math.sin(fase)
    a = amp * (0.55 + 0.3 * lari)
    rot = {}
    # kaki: "Upper Leg Front-Back" (-90..50), "Lower Leg Stretch" (-80..10)
    rot['LeftUpLeg'] = Qa(samping, S_PAHA * (s * a) * 60)
    rot['RightUpLeg'] = Qa(samping, S_PAHA * (-s * a) * 60)
    rot['LeftLeg'] = Qa(samping, S_LUTUT * max(0.0, math.sin(fase + 1.3)) * a * 0.9 * 80)
    rot['RightLeg'] = Qa(samping, S_LUTUT * max(0.0, math.sin(fase + 1.3 + math.pi)) * a * 0.9 * 80)
    # lengan: turun dari pose ikat (Arm Down-Up -0.62 x 60°), ayun depan-belakang (Arm Front-Back x 100° x 0.6)
    turun = LENGAN_TURUN * 60
    ayunL = -s * a * 0.6 * 100 * 0.55     # dikecilkan: rentang efektif lengan yang sudah turun
    ayunR = s * a * 0.6 * 100 * 0.55
    rot['LeftArm'] = Qa(samping, S_AYUN * ayunL) @ Qa(maju, S_LENGAN_L * turun)
    rot['RightArm'] = Qa(samping, S_AYUN * ayunR) @ Qa(maju, S_LENGAN_R * turun)
    # siku: "Forearm Stretch" 0.25 + 0.2*lari  -> tekuk ringan
    siku = 12 + 18 * lari
    rot['LeftForeArm'] = Qa(atas, S_SIKU_L * siku)
    rot['RightForeArm'] = Qa(atas, S_SIKU_R * siku)
    # badan condong: "Spine Front-Back" 0.05 + 0.15*lari (x 40°)
    rot['Spine'] = Qa(samping, S_BADAN * (0.05 + 0.15 * lari) * 40)
    return rot

def buat_aksi(nama, n_frame, laju):
    """laju (m/s) tetap -> amp & lari dalam kondisi stabil seperti di game."""
    amp = min(1.0, laju / 1.1)
    lari = min(1.0, max(0.0, (laju - 2.0) / 1.5))
    act = bpy.data.actions.new(nama)
    rig.animation_data_create(); rig.animation_data.action = act
    for f in range(0, n_frame + 1):
        fase = 2 * math.pi * f / n_frame if laju > 0 else 0.0
        for pb in pose: pb.rotation_quaternion = Quaternion()
        for nm, q in pose_satpam(fase, amp, lari).items():
            pose[nm].rotation_quaternion = rot_lokal(nm, q)
        for nm in ('LeftUpLeg', 'RightUpLeg', 'LeftLeg', 'RightLeg', 'LeftArm', 'RightArm', 'LeftForeArm', 'RightForeArm', 'Spine'):
            pose[nm].keyframe_insert('rotation_quaternion', frame=f + 1, group=nm)
    act.use_fake_user = True
    tr = rig.animation_data.nla_tracks.new(); tr.name = nama
    tr.strips.new(nama, 1, act)
    rig.animation_data.action = None
    return act

def frame_siklus(laju):
    langkah = 0.68 * (1 + 0.55 * min(1.0, max(0.0, (laju - 2.0) / 1.5)))   # panjangLangkah
    return max(8, round(2 * langkah / laju * 30))                          # satu siklus fase = 2 langkah

aksi = [('Idle', 60, 0.0),                                   # berhenti / menoleh di titik patroli
        ('Patroli_Jalan', frame_siklus(1.25), 1.25),         # kecepatanPatroli
        ('Cari_JalanCepat', frame_siklus(2.1), 2.1),         # kecepatanCari
        ('Kejar_Lari', frame_siklus(3.7), 3.7)]              # kecepatanKejar
for nm, n, laju in aksi: buat_aksi(nm, n, laju)
print('AKSI', [(a.name, int(a.frame_range[1])) for a in bpy.data.actions])

# aksi aktif untuk diputar di Blender
for t in rig.animation_data.nla_tracks: t.mute = t.name != 'Patroli_Jalan'
sc.frame_start = 1; sc.frame_end = frame_siklus(1.25) + 1

# teks catatan di file
txt = bpy.data.texts.new('BACA_SAYA')
txt.write("Satpam The Lab Nightmare (model SkelMesh_Bodyguard_03, paket Bodyguards Unity Asset Store).\n"
          "Animasi di-bake dari animasi prosedural di game (SatpamGerakHalus.cs, mode humanoid):\n"
          "  Idle            - satpam berhenti di titik patroli\n"
          "  Patroli_Jalan   - 1,25 m/s (kecepatanPatroli)\n"
          "  Cari_JalanCepat - 2,1 m/s (kecepatanCari)\n"
          "  Kejar_Lari      - 3,7 m/s (kecepatanKejar)\n"
          "Ganti aksi: Nonlinear Animation (NLA) -> nyalakan/matikan track, atau pilih di Action Editor.\n"
          "Animasi di tempat (in-place), sama seperti di game (gerak maju oleh NavMeshAgent).\n")

for im in list(bpy.data.images):
    if im.name not in ('Boduguard_03_D', 'Boduguard_03_N'): bpy.data.images.remove(im)
    else: im.pack()
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/Satpam_Bodyguard.blend')
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT + '/Satpam_Bodyguard_Animasi.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'},
    add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP')
print('SIGN', S_PAHA, S_LUTUT, S_LENGAN_L, S_LENGAN_R, S_AYUN, S_SIKU_L, S_SIKU_R, S_BADAN)
