"""GLB pratinjau: gedung (normal datar) + kendaraan ditempatkan di penanda (normal halus)."""
import numpy as np, math, sys, os
sys.path.insert(0, '/home/claude')
from PIL import Image

WARNA = {'Putih': (0.92, 0.92, 0.91), 'Silver': (0.60, 0.62, 0.65), 'Hitam': (0.035, 0.035, 0.04), 'Merah': (0.55, 0.04, 0.04),
         'Biru': (0.08, 0.18, 0.48), 'AbuGelap': (0.22, 0.23, 0.25)}

def _pbr(G, mname, folder, imgs, warna=None):
    from trimesh.visual.material import PBRMaterial
    m = G.MATS[mname]
    kd = warna if warna is not None else m['kd']
    lin = [c ** 2.2 if m['tex'] is None else c for c in kd] + [m['d']]
    kw = dict(baseColorFactor=[int(round(c * 255)) for c in lin], metallicFactor=m['me'], roughnessFactor=1 - m['sm'], name=mname)
    if m['d'] < 1: kw['alphaMode'] = 'BLEND'
    if m['tex']:
        if m['tex'] not in imgs:
            im = Image.open(f'{folder}/{m["tex"]}')
            imgs[m['tex']] = im.convert('RGBA') if im.mode == 'RGBA' else im.convert('RGB')
        kw['baseColorTexture'] = imgs[m['tex']]
    if m['em']: kw['emissiveFactor'] = [c ** 2.2 for c in m['kd']]
    return PBRMaterial(**kw)

def tambah(scene, G, D, folder, imgs, nama, M4=None, normal=None, ganti=None, lewati=('Penanda_', 'Engsel_', 'Geser_')):
    import trimesh
    from trimesh.visual import TextureVisuals
    for g in sorted(D):
        if g.startswith(lewati): continue
        for m in sorted(D[g]):
            if m == 'Penanda': continue
            Vs, Ts, Fs, Ns = [], [], [], []
            for fi, (pts, uvs, n) in enumerate(D[g][m]):
                b = len(Vs)
                nn = normal[(g, m, fi)] if normal else [n] * len(pts)
                for p, uv, q in zip(pts, uvs, nn): Vs.append(p); Ts.append(uv); Ns.append(q)
                for i in range(1, len(pts) - 1): Fs.append([b, b + i, b + i + 1])
            V = np.array(Vs, float); N = np.array(Ns, float)
            if M4 is not None:
                V = (M4[:3, :3] @ V.T).T + M4[:3, 3]; N = (M4[:3, :3] @ N.T).T
            mesh = trimesh.Trimesh(vertices=V, faces=np.array(Fs), vertex_normals=N, process=False)
            w = ganti.get(m) if ganti else None
            mesh.visual = TextureVisuals(uv=np.array(Ts), material=_pbr(G, m, folder, imgs, w))
            scene.add_geometry(mesh, node_name=f'{nama}__{g}__{m}', geom_name=f'{nama}__{g}__{m}')

def pose(pos, arah, miring=0.0):
    d = np.array(arah, float) - np.array(pos, float); d[1] = 0; d /= np.linalg.norm(d)
    yaw = math.atan2(d[0], d[2])
    c, s = math.cos(yaw), math.sin(yaw)
    R = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    if miring:
        cm, sm = math.cos(miring), math.sin(miring)
        R = R @ np.array([[cm, -sm, 0], [sm, cm, 0], [0, 0, 1]])
    M4 = np.eye(4); M4[:3, :3] = R; M4[:3, 3] = pos
    return M4
