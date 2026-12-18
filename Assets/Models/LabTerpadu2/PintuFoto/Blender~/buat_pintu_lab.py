# Daun pintu lab bertekstur foto (sama dengan PintuLab_Depan/Belakang.png) + animasi buka/tutup.
# Konvensi: engsel di x=0, daun ke +X (0..w), alas z=0, tebal 4 cm di y=-0.02..0.02. Sisi depan (+Y) = foto dengan papan nama.
import bpy, bmesh, math, os
D=os.path.dirname(os.path.abspath(__file__)) if '__file__' in dir() else '/home/claude/pintu_foto'
D='/home/claude/pintu_foto'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene; sc.render.fps=30; sc.frame_start=1; sc.frame_end=90
KACA_U0,KACA_U1,KACA_V0,KACA_V1=0.1435,0.3333,0.4521,0.9837
GAGANG_U,GAGANG_V=0.114,0.378
UKURAN=[(0.77,2.18),(0.81,2.08),(0.87,2.08),(0.91,2.08),(0.96,2.28)]

def mat_foto(nama,file):
    m=bpy.data.materials.new(nama); m.use_nodes=True
    nt=m.node_tree; b=nt.nodes.get('Principled BSDF')
    img=bpy.data.images.load(os.path.join(D,file)); img.pack()
    tx=nt.nodes.new('ShaderNodeTexImage'); tx.image=img; tx.extension='CLIP'
    nt.links.new(tx.outputs['Color'],b.inputs['Base Color']); nt.links.new(tx.outputs['Alpha'],b.inputs['Alpha'])
    b.inputs['Roughness'].default_value=0.55
    try: m.surface_render_method='DITHERED'
    except Exception: pass
    return m
def mat(nama,warna,metal,rough,alpha=1.0):
    m=bpy.data.materials.new(nama); m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*warna,1); b.inputs['Metallic'].default_value=metal; b.inputs['Roughness'].default_value=rough
    b.inputs['Alpha'].default_value=alpha; m.diffuse_color=(*warna,alpha); return m
M_DEPAN=mat_foto('PintuLab_Depan','PintuLab_Depan.png')
M_BELAKANG=mat_foto('PintuLab_Belakang','PintuLab_Belakang.png')
M_TEPI=mat('Kayu_Tepi',(0.30,0.17,0.09),0.0,0.6)
M_KACA=mat('Kaca',(0.75,0.85,0.9),0.0,0.05,0.25)
M_KROM=mat('GagangKrom',(0.80,0.81,0.83),1.0,0.22)

def buat(w,h):
    t=0.04; T=t/2
    bm=bmesh.new(); uvl=bm.loops.layers.uv.new('UVMap')
    def quad(pts,uvs,mi):
        vs=[bm.verts.new(p) for p in pts]; f=bm.faces.new(vs); f.material_index=mi
        for lp,uv in zip(f.loops,uvs): lp[uvl].uv=uv
        return f
    def arah(pts,n):
        import mathutils
        a=mathutils.Vector(pts[1])-mathutils.Vector(pts[0]); b=mathutils.Vector(pts[2])-mathutils.Vector(pts[0])
        return a.cross(b).dot(mathutils.Vector(n))>0
    def q(pts,uvs,n,mi):
        if not arah(pts,n): pts=pts[::-1]; uvs=uvs[::-1]
        quad(pts,uvs,mi)
    # depan (+Y): u=(w-x)/w ; belakang (-Y): u=x/w
    q([(0,T,0),(w,T,0),(w,T,h),(0,T,h)],[(1,0),(0,0),(0,1),(1,1)],(0,1,0),0)
    q([(0,-T,0),(w,-T,0),(w,-T,h),(0,-T,h)],[(0,0),(1,0),(1,1),(0,1)],(0,-1,0),1)
    ut=[(0.97,0.02),(0.99,0.02),(0.99,0.3),(0.97,0.3)]
    q([(0,-T,0),(0,T,0),(0,T,h),(0,-T,h)],ut,(-1,0,0),2)
    q([(w,-T,0),(w,T,0),(w,T,h),(w,-T,h)],ut,(1,0,0),2)
    q([(0,-T,h),(w,-T,h),(w,T,h),(0,T,h)],ut,(0,0,1),2)
    q([(0,-T,0),(w,-T,0),(w,T,0),(0,T,0)],ut,(0,0,-1),2)
    # dinding dalam celah kaca intip (lubang di tekstur = alpha)
    kx0,kx1,kz0,kz1=w*(1-KACA_U1),w*(1-KACA_U0),h*KACA_V0,h*KACA_V1
    q([(kx0,-T,kz0),(kx0,T,kz0),(kx0,T,kz1),(kx0,-T,kz1)],ut,(1,0,0),2)
    q([(kx1,-T,kz0),(kx1,T,kz0),(kx1,T,kz1),(kx1,-T,kz1)],ut,(-1,0,0),2)
    q([(kx0,-T,kz0),(kx1,-T,kz0),(kx1,T,kz0),(kx0,T,kz0)],ut,(0,0,1),2)
    q([(kx0,-T,kz1),(kx1,-T,kz1),(kx1,T,kz1),(kx0,T,kz1)],ut,(0,0,-1),2)
    def kotak(cx,cy,cz,sx,sy,sz,mi):
        x0,x1,y0,y1,z0,z1=cx-sx/2,cx+sx/2,cy-sy/2,cy+sy/2,cz-sz/2,cz+sz/2
        z4=[(0,0)]*4
        q([(x0,y0,z0),(x0,y1,z0),(x0,y1,z1),(x0,y0,z1)],z4,(-1,0,0),mi); q([(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)],z4,(1,0,0),mi)
        q([(x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)],z4,(0,-1,0),mi); q([(x0,y1,z0),(x1,y1,z0),(x1,y1,z1),(x0,y1,z1)],z4,(0,1,0),mi)
        q([(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0)],z4,(0,0,-1),mi); q([(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],z4,(0,0,1),mi)
    kotak((kx0+kx1)/2,0,(kz0+kz1)/2,kx1-kx0,0.006,kz1-kz0,3)          # kaca bening
    gx,gz=w*(1-GAGANG_U),h*GAGANG_V
    for s in (1,-1):                                                    # gagang tuas di kedua sisi
        kotak(gx,s*(T+0.004),gz-0.03,0.045,0.008,0.16,4)
        kotak(gx-0.055,s*(T+0.035),gz,0.13,0.02,0.02,4)
        kotak(gx,s*(T+0.02),gz,0.02,0.03,0.02,4)
    nama='PintuLab_%dx%d'%(round(w*100),round(h*100))
    me=bpy.data.meshes.new(nama); bm.to_mesh(me); bm.free()
    for m in (M_DEPAN,M_BELAKANG,M_TEPI,M_KACA,M_KROM): me.materials.append(m)
    ob=bpy.data.objects.new(nama,me); sc.collection.objects.link(ob)
    ob.rotation_mode='XYZ'
    for f,a in ((1,0),(30,100),(60,100),(90,0)):
        ob.rotation_euler=(0,0,math.radians(a)); ob.keyframe_insert('rotation_euler',index=2,frame=f)
    ob.animation_data.action.name=nama+'_BukaTutup'
    return ob
obs=[]
for i,(w,h) in enumerate(UKURAN):
    ob=buat(w,h); ob.location=(i*1.4,0,0); obs.append(ob)
sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(D,'PintuLab.blend'))
for ob in obs:
    loc=ob.location.copy(); ob.location=(0,0,0)
    for o in bpy.data.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active=ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(D,ob.name+'.fbx'), use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', bake_anim=False, mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
    ob.location=loc
print('OK',[o.name for o in obs])
