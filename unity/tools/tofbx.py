# 게임용 모델 (out/*.json + .bin + 구운 텍스처) → 유니티용 FBX (텍스처 포함)
import bpy, json, struct, os, sys, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'pylib312'))
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out'); DST = os.environ.get('DST', '/tmp/fbx')
def cat(n):
    if n.startswith('veh_') or n in ('cbus', 'ccar', 'ferry', 'taxi_kit', 'pol_kit'): return '01_Vehicles'
    if n.startswith('mil_'): return '02_Military'
    if n.startswith('air_') or n == 'jet': return '03_Airport'
    if n.startswith(('tw_', 'mal_')) or n in ('alcatraz', 'capitol', 'chinese', 'cityhall', 'coaster', 'coaster_path', 'coliseum', 'disney', 'gettyc', 'gettyv', 'ggtower', 'griffith', 'lacma', 'pepp', 'pfa', 'stadium', 'theme', 'union', 'zoo', 'hospital', 'wheelbase', 'wheelring', 'gondola'): return '04_Landmarks'
    if n.startswith(('sb_', 'hhouse', 'hs_', 'fu', 'fg', 'rf_')) or n == 'signbox': return '05_Buildings'
    if n in ('cypress', 'grass', 'oak', 'palmdate', 'palmfan', 'shrub'): return '06_Plants'
    if n in ('bench', 'bin', 'busstop', 'hydrant', 'lamp', 'sighead', 'sigpole', 'ac'): return '07_StreetProps'
    return '08_Furniture'
def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]
def img(path):
    i = bpy.data.images.load(path); i.pack(); return i
names = sorted(f[:-5] for f in os.listdir(OUT) if f.endswith('.json') and not f.endswith('_v1.json') and os.path.exists(os.path.join(OUT, f[:-5] + '.bin')))
if os.environ.get('ONLY'): names = [n for n in names if n in os.environ['ONLY'].split(',')]
for name in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    meta = json.load(open(os.path.join(OUT, name + '.json'))); blob = open(os.path.join(OUT, name + '.bin'), 'rb').read()
    tex = meta.get('tex') and os.path.exists(os.path.join(OUT, name + '_c.png'))
    TC = img(os.path.join(OUT, name + '_c.png')) if tex else None; TN = img(os.path.join(OUT, name + '_n.png')) if tex else None
    V, N, C, UV, F, FM = [], [], [], [], [], []; mats = []
    for pi, p in enumerate(meta['parts']):
        n = p['n']; base = len(V); q = struct.unpack_from('<%dH' % (n * 3), blob, p['p']); no = struct.unpack_from('<%db' % (n * 3), blob, p['no']); co = blob[p['c']:p['c'] + n]
        ix = struct.unpack_from(('<%dI' if p['big'] else '<%dH') % p['ni'], blob, p['ix'])
        uv = struct.unpack_from('<%dH' % (n * 2), blob, p['uv']) if p.get('uv') is not None else None
        for k in range(n):
            gx, gy, gz = (p['lo'][a] + q[k * 3 + a] * p['sc'][a] for a in range(3)); V.append((gx, -gz, gy))
            nx, ny, nz = (no[k * 3 + a] / 127 for a in range(3)); N.append((nx, -nz, ny))
            a = (co[k] / 255) ** 2.2; C.append((a, a, a, 1)); UV.append((uv[k * 2] / 65535, uv[k * 2 + 1] / 65535) if uv else (0, 0))
        for t in range(0, len(ix), 3): F.append((base + ix[t], base + ix[t + 1], base + ix[t + 2])); FM.append(pi)
        m = p['m']; mt = bpy.data.materials.new('%s_%d' % (name, pi)); mt.use_nodes = True; nt = mt.node_tree; b = nt.nodes['Principled BSDF']
        b.inputs['Roughness'].default_value = m['rough']; b.inputs['Metallic'].default_value = m['metal']
        if tex and uv:
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = TC; nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
            tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = TN; tn.image.colorspace_settings.name = 'Non-Color'; nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tn.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
        else: b.inputs['Base Color'].default_value = (*lin(m['col']), 1)
        if m.get('glow'):
            k = 'Emission Color' if 'Emission Color' in b.inputs else 'Emission'; b.inputs[k].default_value = (*lin(m['glow']), 1)
        mt.use_backface_culling = not m.get('ds'); mats.append(mt)
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F); me.update()
    for mt in mats: me.materials.append(mt)
    for i, poly in enumerate(me.polygons): poly.material_index = FM[i]; poly.use_smooth = True
    ul = me.uv_layers.new(name='UVMap'); ca = me.color_attributes.new('AO', 'BYTE_COLOR', 'POINT')
    for i, c in enumerate(C): ca.data[i].color = c
    for l in me.loops: ul.data[l.index].uv = UV[l.vertex_index]
    me.normals_split_custom_set_from_vertices(N)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    d = os.path.join(DST, cat(name)); os.makedirs(d, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(d, name + '.fbx'), use_selection=False, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='OFF', use_tspace=bool(tex), path_mode='COPY', embed_textures=True, colors_type='SRGB')
    print('FBX', cat(name), name, len(V), len(F), 'tex' if tex else 'col')
