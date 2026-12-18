import bpy, bmesh, math
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene; sc.render.fps=30; sc.frame_start=1; sc.frame_end=90
def mat(nama,warna,metal,rough):
    m=bpy.data.materials.new(nama); m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*warna,1); b.inputs['Metallic'].default_value=metal; b.inputs['Roughness'].default_value=rough
    m.diffuse_color=(*warna,1); return m
M_CAT=mat('CatBaja',(0.70,0.72,0.74),0.35,0.45)
M_KROM=mat('GagangKrom',(0.80,0.81,0.83),1.0,0.22)
M_GELAP=mat('Gelap',(0.06,0.06,0.07),0.2,0.6)
def kotak(bm,x0,x1,y0,y1,z0,z1,mi):
    x0,x1=min(x0,x1),max(x0,x1); y0,y1=min(y0,y1),max(y0,y1)
    vs=[bm.verts.new((x,y,z)) for x in (x0,x1) for y in (y0,y1) for z in (z0,z1)]
    q=lambda a,b,c: vs[a*4+b*2+c]
    for f in [(q(0,0,0),q(0,1,0),q(0,1,1),q(0,0,1)),(q(1,0,0),q(1,0,1),q(1,1,1),q(1,1,0)),
       (q(0,0,0),q(0,0,1),q(1,0,1),q(1,0,0)),(q(0,1,0),q(1,1,0),q(1,1,1),q(0,1,1)),
       (q(0,0,0),q(1,0,0),q(1,1,0),q(0,1,0)),(q(0,0,1),q(0,1,1),q(1,1,1),q(1,0,1))]:
        bm.faces.new(f).material_index=mi
def silinder(bm,cx,cy,z0,z1,r,mi,n=12):
    bot=[bm.verts.new((cx+r*math.cos(2*math.pi*i/n),cy+r*math.sin(2*math.pi*i/n),z0)) for i in range(n)]
    top=[bm.verts.new((cx+r*math.cos(2*math.pi*i/n),cy+r*math.sin(2*math.pi*i/n),z1)) for i in range(n)]
    for i in range(n):
        j=(i+1)%n; bm.faces.new((bot[i],bot[j],top[j],top[i])).material_index=mi
    bm.faces.new(list(reversed(bot))).material_index=mi; bm.faces.new(top).material_index=mi
w,h,t=0.91,2.08,0.045; T=t/2
bm=bmesh.new()
kotak(bm,0.003,w,-T,T,0,h,0)
for s in (1,-1):
    Y=lambda d:(T+d)*s
    # kisi ventilasi bawah (bilah gelap miring) + bingkai
    vx0,vx1,vz0,vz1=0.20,w-0.20,0.18,0.58
    kotak(bm,vx0-0.02,vx1+0.02,Y(0),Y(0.006),vz0-0.02,vz0,0); kotak(bm,vx0-0.02,vx1+0.02,Y(0),Y(0.006),vz1,vz1+0.02,0)
    kotak(bm,vx0-0.02,vx0,Y(0),Y(0.006),vz0,vz1,0); kotak(bm,vx1,vx1+0.02,Y(0),Y(0.006),vz0,vz1,0)
    kotak(bm,vx0,vx1,Y(0),Y(0.002),vz0,vz1,2)
    z=vz0+0.03
    while z<vz1-0.02:
        kotak(bm,vx0,vx1,Y(0.002),Y(0.012),z,z+0.012,0); z+=0.045
    # plat tanda "RUANG SERVER" (gelap) di tengah atas
    kotak(bm,w/2-0.30,w/2+0.30,Y(0),Y(0.004),1.57,1.73,2)
    # gagang tuas + plat + lubang kunci
    gx=w-0.08; gz=1.0
    kotak(bm,gx-0.025,gx+0.025,Y(0),Y(0.008),gz-0.15,gz+0.10,1)
    kotak(bm,gx-0.010,gx+0.010,Y(0.008),Y(0.045),gz-0.010,gz+0.010,1)
    kotak(bm,gx-0.140,gx+0.010,Y(0.040),Y(0.058),gz-0.010,gz+0.010,1)
    kotak(bm,gx-0.008,gx+0.008,Y(0.008),Y(0.014),gz-0.10,gz-0.08,2)
    # pelat tendang bawah (krom)
    kotak(bm,0.02,w-0.02,Y(0),Y(0.003),0.02,0.14,1)
for z in (0.25,h/2,h-0.25): silinder(bm,0,0,z-0.06,z+0.06,0.009,1)
me=bpy.data.meshes.new('PintuServer_95'); bm.to_mesh(me); bm.free()
for m in (M_CAT,M_KROM,M_GELAP): me.materials.append(m)
ob=bpy.data.objects.new('PintuServer_95',me); sc.collection.objects.link(ob)
# tulisan "RUANG SERVER" (teks -> mesh) di kedua sisi, menempel di plat tanda
for s in (1,-1):
    cu=bpy.data.curves.new('Teks','FONT'); cu.body='RUANG SERVER'; cu.size=0.065; cu.extrude=0.002; cu.align_x='CENTER'; cu.align_y='CENTER'
    tx=bpy.data.objects.new('Teks',cu); sc.collection.objects.link(tx)
    tx.rotation_euler=(math.radians(90),0,0 if s<0 else math.pi)
    tx.location=(w/2,(T+0.0065)*s*-1*-1 if s>0 else -(T+0.0065),1.65)
    bpy.context.view_layer.objects.active=tx; tx.select_set(True)
    bpy.ops.object.convert(target='MESH')
    tx.data.materials.clear(); tx.data.materials.append(M_CAT)
    for o in bpy.data.objects: o.select_set(False)
    # gabung ke daun pintu, material slot 0 (cat terang di atas plat gelap)
    tx.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active=ob
    bpy.ops.object.join()
ob.rotation_mode='XYZ'
for f,a in ((1,0),(30,100),(60,100),(90,0)):
    ob.rotation_euler=(0,0,math.radians(a)); ob.keyframe_insert('rotation_euler',index=2,frame=f)
ob.animation_data.action.name='PintuServer_95_BukaTutup'
sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/pintu_server/PintuServer.blend')
for o in bpy.data.objects: o.select_set(False)
ob.select_set(True); bpy.context.view_layer.objects.active=ob
bpy.ops.export_scene.fbx(filepath='/home/claude/pintu_server/PintuServer_95.fbx', use_selection=True, object_types={'MESH'},
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
    axis_forward='-Z', axis_up='Y', bake_anim=False, mesh_smooth_type='FACE', add_leaf_bones=False)
print('OK',len(ob.data.vertices),[m.name for m in ob.data.materials])
