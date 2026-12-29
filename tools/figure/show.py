"""Quick look: blender -b --disable-autoexec -P show.py -- out.png sex y span outfit..."""
import sys, os, math, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from wardrobe import *
OUT = {'captain': 'bust hands eyes brows lids trousers boots shirt sash belt coat baldric_coat sheath hilt hat0 hair2_hat beard2 ring',
       'admiral': 'bust hands eyes brows trousers boots shirt sash belt admiral hat4 hair1_hat beard1', 'vest': 'bust hands eyes brows trousers boots shirt rolled forearms sash belt vest baldric_coat hat1 hair2_hat ring charm',
       'sailor': 'bust hands eyes brows trousers boots jersey jersey_sleeves belt hair0 beard1', 'top': 'bust hands eyes brows trousers boots shirt sleeves plate pauldron belt hat3 hair1_hat', 'plain': 'bust hands eyes brows trousers boots shirt sleeves belt hair2', 'cook': 'bust hands eyes brows trousers boots jersey jersey_rolled forearms belt hat6 hair0_hat', 'straw': 'bust hands eyes brows trousers boots shirt rolled forearms sash hat5 hair1_hat', 'arms': 'cutlass cutlass_fine pistol'}
PAL = {0: (.35, .22, .12), 1: (.80, .52, .36), 2: (.06, .035, .03), 3: (.02, .19, .20), 4: (.55, .05, .04), 5: (.85, .80, .68), 6: (.10, .085, .08), 7: (.16, .07, .035), 8: (.95, .62, .20), 9: (.62, .66, .70), 10: (.035, .03, .035), 11: (.50, .06, .05), 12: (.72, .55, .28)}
def pictures():
    P = os.path.dirname(file('wear', 'x')); return {'m': BODY + '/T_Superhero_Male_Dark.png', 'f': BODY + '/T_Superhero_Female_Dark_BaseColor.png', 'w': P + '/T_Peasant_BaseColor.png', 'e': BODY + '/T_Eye_Brown.png'}
def material(slot, mat, sex, name):
    key = f'{slot}_{mat}_{name if mat == ATLAS else ""}'
    if key in bpy.data.materials: return bpy.data.materials[key]
    m = bpy.data.materials.new(key); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = PAL[int(slot)] + (1,); b.inputs['Roughness'].default_value = .3 if mat == METAL else .75; b.inputs['Metallic'].default_value = 1. if mat == METAL else 0.
    if mat == ATLAS:
        i = m.node_tree.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(ROOT + '/Unity/Tides/Assets/Resources/assets/figure/figure_c.png', check_existing=True); i.image.alpha_mode = 'CHANNEL_PACKED'
        x = m.node_tree.nodes.new('ShaderNodeVectorMath'); x.operation = 'MULTIPLY'; k = PAL[int(slot)] if slot else (.25, .25, .25); x.inputs[1].default_value = [4 * c for c in k]; m.node_tree.links.new(i.outputs[0], x.inputs[0]); m.node_tree.links.new(x.outputs[0], b.inputs['Base Color'])
    pic = None and {'eyes': 'e', 'trousers': 'w', 'boots': 'w'}.get(name, ('m' if sex == 'Male' else 'f') if slot == SKIN else None) if mat == ATLAS else None
    if pic: i = m.node_tree.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(pictures()[pic], check_existing=True); m.node_tree.links.new(i.outputs[0], b.inputs['Base Color'])
    return m
def put(part, name, sex, shift):
    a = part.done(); me = bpy.data.meshes.new(name); q = (a.at + shift); me.from_pydata([(p[0], -p[2], p[1]) for p in q], [], a.tri.tolist()); u = me.uv_layers.new()
    li = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', li); uv = a.uv[li].copy(); uv[:, 1] = 1 - uv[:, 1]; u.data.foreach_set('uv', uv.ravel())
    ids = [int(k) for k in a.slot * 100 + a.mat]; kinds = sorted(set(ids)); 
    for k in kinds: me.materials.append(material(k // 100, k % 100, sex, name))
    me.polygons.foreach_set('material_index', [kinds.index(ids[t[0]]) for t in a.tri]); me.polygons.foreach_set('use_smooth', [True] * len(a.tri)); me.normals_split_custom_set_from_vertices([(n[0], -n[2], n[1]) for n in a.normal]); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); t = time.time(); W = Wardrobe(a[1]); print('built %.1f s' % (time.time() - t)); y, span = float(a[2]), float(a[3]); s = bpy.context.scene; x = 0
    for name in a[4:]:
        for turn in (.45, math.pi - .5) if span > .8 else (.0, .7, 1.57, math.pi):
            r = bpy.data.objects.new('r', None); s.collection.objects.link(r)
            for k in OUT[name].split():
                if k in W.parts:
                    o = put(W.parts[k], k, a[1], np.zeros(3)); o.parent = r
                    if k == 'hilt' : o.location = (W.hilt_at[0][0], -W.hilt_at[0][2], W.hilt_at[0][1] + .06)
            r.location = (x, 0, 0); r.rotation_euler.z = math.pi + turn; x += span
    print({k: len(v.done().tri) for k, v in W.parts.items()})
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = x; cam.location = ((x - span) / 2, -8, y); cam.rotation_euler = (math.pi / 2, 0, 0)
    for e, r in ((3.2, (.9, .2, .5)), (1.8, (1.1, 0, -.9)), (1.5, (-1.0, 0, 2.6))): l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = e; l.rotation_euler = r; s.collection.objects.link(l)
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.5, .55, .6, 1); s.render.engine = 'BLENDER_EEVEE'; s.render.resolution_x = 2000; s.render.resolution_y = int(2000 * (2.0 if span > .8 else span) / x); s.render.filepath = a[0]; s.view_settings.view_transform = 'Standard'; bpy.ops.render.render(write_still=True)
