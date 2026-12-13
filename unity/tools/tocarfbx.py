# 게임 일반 차 (car/out: 차체 + 유리) → 유니티용 FBX · 기본 도색을 색 텍스처에 구워 넣음 · 높이맵 → 노멀맵
import bpy, json, os, sys, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'pylib312'))
import numpy as np
from PIL import Image
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'car/out'); DST = os.environ['DST']; TMP = os.path.join(DST, '_tmp'); os.makedirs(TMP, exist_ok=True)
PAINT = {'sedan': '#a9adb1', 'taxi': '#f6c21c', 'police': '#ffffff', 'sport': '#c0392b', 'muscle': '#1f3554', 'classic': '#7fd3c8', 'kestrel': '#2e86de', 'spyder': '#f1c40f', 'vortex': '#e67e22', 'zephyr': '#16a085', 'suv': '#5e6266', 'van': '#eceeef'}
lin = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]) ** 2.2
for T in sorted(PAINT):
    if not os.path.exists(f'{D}/{T}.json'): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    meta = json.load(open(f'{D}/{T}.json')); blob = open(f'{D}/{T}.bin', 'rb').read()
    d = np.asarray(Image.open(f'{D}/{T}_d.jpg').convert('RGB')).astype(np.float32) / 255
    alb = (d ** 2.2) * lin(PAINT[T]); Image.fromarray(np.clip(alb ** (1 / 2.2) * 255 + .5, 0, 255).astype(np.uint8)).save(f'{TMP}/{T}_albedo.png')
    h = np.asarray(Image.open(f'{D}/{T}_b.png').convert('L')).astype(np.float32) / 255; s = 6.0
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * s; gy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * s
    n = np.stack([-gx, -gy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray(np.clip((n * .5 + .5) * 255 + .5, 0, 255).astype(np.uint8)).save(f'{TMP}/{T}_normal.png')
    V, N, UV, F, FM = [], [], [], [], []
    for pi, k in enumerate(('paint', 'glass')):
        if k not in meta['parts']: continue
        P = meta['parts'][k]; nv, ni, o = P['nv'], P['ni'], P['o']; base = len(V)
        pos = np.frombuffer(blob, np.int16, nv * 3, o).reshape(-1, 3) / 1000; o += nv * 6
        nrm = np.frombuffer(blob, np.int8, nv * 3, o).reshape(-1, 3) / 127; o += nv * 3; o += (-(nv * 9)) % 2
        uv = np.frombuffer(blob, np.uint16, nv * 2, o).reshape(-1, 2) / 65535; o += nv * 4
        I = np.frombuffer(blob, np.uint16 if nv < 65536 else np.uint32, ni, o)
        V += [(x, -z, y) for x, y, z in pos]; N += [(x, -z, y) for x, y, z in nrm]; UV += [tuple(u) for u in uv]
        F += [tuple(base + int(i) for i in I[t:t + 3]) for t in range(0, ni, 3)]; FM += [pi] * (ni // 3)
    me = bpy.data.meshes.new(T); me.from_pydata(V, [], F); me.update()
    pm = bpy.data.materials.new(T + '_paint'); pm.use_nodes = True; nt = pm.node_tree; b = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{TMP}/{T}_albedo.png'); t.image.pack(); nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
    tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = bpy.data.images.load(f'{TMP}/{T}_normal.png'); tn.image.colorspace_settings.name = 'Non-Color'; tn.image.pack()
    nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tn.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
    b.inputs['Roughness'].default_value = .3; b.inputs['Metallic'].default_value = .1
    gm = bpy.data.materials.new(T + '_glass'); gm.use_nodes = True; g = gm.node_tree.nodes['Principled BSDF']
    g.inputs['Base Color'].default_value = (.01, .014, .02, 1); g.inputs['Roughness'].default_value = .05; g.inputs['Metallic'].default_value = .6; g.inputs['Alpha'].default_value = .75; gm.blend_method = 'BLEND'
    me.materials.append(pm); me.materials.append(gm)
    for i, p in enumerate(me.polygons): p.material_index = FM[i]; p.use_smooth = True
    ul = me.uv_layers.new(name='UVMap')
    for l in me.loops: ul.data[l.index].uv = UV[l.vertex_index]
    me.normals_split_custom_set_from_vertices(N)
    ob = bpy.data.objects.new('car_' + T, me); bpy.context.scene.collection.objects.link(ob)
    od = os.path.join(DST, '01_Vehicles', 'Cars'); os.makedirs(od, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(od, 'car_' + T + '.fbx'), object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='OFF', use_tspace=True, path_mode='COPY', embed_textures=True)
    print('CARFBX', T, len(V), len(F))
import shutil; shutil.rmtree(TMP)
