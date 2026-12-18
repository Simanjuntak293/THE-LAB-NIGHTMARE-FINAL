import bpy, bmesh, math, sys
from mathutils import Vector, Matrix
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.fps=30; sc.frame_start=1; sc.frame_end=90
sc.unit_settings.system='METRIC'; sc.unit_settings.scale_length=1.0

def mat(nama,warna,metal,rough):
    m=bpy.data.materials.new(nama); m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*warna,1); b.inputs['Metallic'].default_value=metal; b.inputs['Roughness'].default_value=rough
    m.diffuse_color=(*warna,1)
    return m
M_PUTIH=mat('PintuPutih',(0.90,0.90,0.88),0.0,0.45)
M_KROM=mat('GagangKrom',(0.80,0.81,0.83),1.0,0.22)

def kotak(bm,x0,x1,y0,y1,z0,z1,mi):
    vs=[bm.verts.new((x,y,z)) for x in (x0,x1) for y in (y0,y1) for z in (z0,z1)]
    q=lambda a,b,c: vs[a*4+b*2+c]
    F=[(q(0,0,0),q(0,1,0),q(0,1,1),q(0,0,1)),(q(1,0,0),q(1,0,1),q(1,1,1),q(1,1,0)),
       (q(0,0,0),q(0,0,1),q(1,0,1),q(1,0,0)),(q(0,1,0),q(1,1,0),q(1,1,1),q(0,1,1)),
       (q(0,0,0),q(1,0,0),q(1,1,0),q(0,1,0)),(q(0,0,1),q(0,1,1),q(1,1,1),q(1,0,1))]
    for f in F:
        fc=bm.faces.new(f); fc.material_index=mi

def silinder(bm,cx,cy,z0,z1,r,mi,n=12):
    # silinder tegak (sumbu Z) untuk engsel
    bot=[bm.verts.new((cx+r*math.cos(2*math.pi*i/n),cy+r*math.sin(2*math.pi*i/n),z0)) for i in range(n)]
    top=[bm.verts.new((cx+r*math.cos(2*math.pi*i/n),cy+r*math.sin(2*math.pi*i/n),z1)) for i in range(n)]
    for i in range(n):
        j=(i+1)%n; f=bm.faces.new((bot[i],bot[j],top[j],top[i])); f.material_index=mi
    f=bm.faces.new(list(reversed(bot))); f.material_index=mi
    f=bm.faces.new(top); f.material_index=mi

def pintu(nama,w,h,offset_x):
    """Daun pintu putih berpanel. Engsel di x=0, daun memanjang ke +X (0..w), alas z=0, tebal 4 cm (y -0.02..0.02)."""
    t=0.04; T=t/2
    bm=bmesh.new()
    kotak(bm,0.003,w,-T,T,0,h,0)                      # daun
    # panel timbul (4 mm) di kedua sisi: 2 panel (atas & bawah) dengan bingkai list
    tepi=0.11; tengah=h*0.42
    panel=[(tepi,w-tepi,0.12,tengah-0.06),(tepi,w-tepi,tengah+0.06,h-0.12)]
    for s in (1,-1):
        for (a,b,c,d) in panel:
            lb=0.025   # lebar list
            for (x0,x1,z0,z1) in [(a,b,c,c+lb),(a,b,d-lb,d),(a,a+lb,c+lb,d-lb),(b-lb,b,c+lb,d-lb)]:
                y0,y1=(T,T+0.006) if s>0 else (-T-0.006,-T)
                kotak(bm,x0,x1,y0,y1,z0,z1,0)
            # bidang panel sedikit timbul (2 mm)
            y0,y1=(T,T+0.002) if s>0 else (-T-0.002,-T)
            kotak(bm,a+lb+0.01,b-lb-0.01,y0,y1,c+lb+0.01,d-lb-0.01,0)
    # gagang tuas + plat di kedua sisi, ujung bebas daun
    gx=w-0.075; gz=1.0
    for s in (1,-1):
        y=lambda d: (T+d) if s>0 else (-T-d)
        kotak(bm,gx-0.022,gx+0.022,min(y(0),y(0.008)),max(y(0),y(0.008)),gz-0.13,gz+0.10,1)      # plat
        kotak(bm,gx-0.010,gx+0.010,min(y(0.008),y(0.045)),max(y(0.008),y(0.045)),gz-0.010,gz+0.010,1)  # leher
        kotak(bm,gx-0.135,gx+0.010,min(y(0.040),y(0.058)),max(y(0.040),y(0.058)),gz-0.010,gz+0.010,1)  # tuas (mengarah ke engsel)
        kotak(bm,gx-0.008,gx+0.008,min(y(0.008),y(0.014)),max(y(0.008),y(0.014)),gz-0.085,gz-0.065,1)  # lubang kunci
    # tiga engsel di tepi engsel
    for z in (0.25,h/2,h-0.25):
        silinder(bm,0.0,0.0,z-0.05,z+0.05,0.008,1)
    me=bpy.data.meshes.new(nama); bm.to_mesh(me); bm.free()
    me.materials.append(M_PUTIH); me.materials.append(M_KROM)
    for p in me.polygons: p.use_smooth=False
    ob=bpy.data.objects.new(nama,me); sc.collection.objects.link(ob)
    ob.location=(offset_x,0,0)
    # animasi buka-tutup (seperti pintu Gedung E & F): putar di engsel 0 -> 100 derajat -> 0
    ob.rotation_mode='XYZ'
    for f,a in ((1,0),(30,100),(60,100),(90,0)):
        ob.rotation_euler=(0,0,math.radians(a)); ob.keyframe_insert('rotation_euler',index=2,frame=f)
    ob.animation_data.action.name=nama+'_BukaTutup'
    ob.rotation_euler=(0,0,0)
    return ob

d85=pintu('PintuPutih_85',0.81,2.08,0.0)
d95=pintu('PintuPutih_95',0.91,2.08,1.5)
# kusen pratinjau (hanya di file blend, tidak diekspor) supaya mudah dilihat
sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/pintu_putih/PintuPutih.blend')
for ob in (d85,d95):
    loc=ob.location.copy(); ob.location=(0,0,0)
    for o in bpy.data.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active=ob
    bpy.ops.export_scene.fbx(filepath='/home/claude/pintu_putih/%s.fbx'%ob.name, use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', bake_anim=False, mesh_smooth_type='FACE', add_leaf_bones=False)
    ob.location=loc
print('OK', [ (o.name, len(o.data.vertices)) for o in bpy.data.objects])
