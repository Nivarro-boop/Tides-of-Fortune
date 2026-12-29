"""Create the game chest in its own Blender scene. Coordinates and hinge in metres."""
import bpy, bmesh, math, random
from math import sin, cos, pi, tau
from mathutils import Vector, Matrix
from pathlib import Path
src=Path(ROOT)/'tools'/'treasure.blend'
target=Path(ROOT)/'assets'/'captain'/'treasure.glb'
target.parent.mkdir(exist_ok=True)
original=bpy.context.window.scene
scene=bpy.data.scenes.new("Sonnenkai")
bpy.context.window.scene=scene
mats={}
for k,h,metal,rough in [
        ("Mahogany","994528",0,.66),("Teak","c2743e",0,.69),("Ebony","301d20",0,.78),
        ("Forged","2c3941",.29,.5),("Orichalcum","ce8230",.42,.39),("Gilt","f8c560",.38,.29),
        ("Turquoise","1b9984",.12,.24),("Bullion","ffb72f",.36,.34),("Ruby","b61b39",.24,.23)]:
    mat=bpy.data.materials.new(k)
    mat.diffuse_color=tuple((c/255.)**2.2 for c in bytes.fromhex(h))+(1.,)
    mat.roughness=rough
    mat.metallic=metal
    mat.use_nodes=True
    node=mat.node_tree.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value=mat.diffuse_color
    node.inputs['Roughness'].default_value=rough
    node.inputs['Metallic'].default_value=metal
    mats[k]=mat

def start():
    global vertices,faces,slots
    vertices=[];faces=[];slots=[]
def part(coords,sides,k):
    base=len(vertices)
    vertices.extend(coords)
    for indices in sides:
        faces.append(tuple(base+i for i in indices))
        slots.append(k)
def box(center,dims,k,rot=0.,axis='X'):
    mat=Matrix.Rotation(rot,3,axis)
    vs=[Vector(center)+mat@Vector((x*dims[0]*.5,y*dims[1]*.5,z*dims[2]*.5))
        for z in [-1,1] for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    part(vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],k)
def rod(a,b,r,k,n=10,r2=None):
    if r2 is None:r2=r
    a,b=Vector(a),Vector(b)
    axis=(b-a).normalized()
    x=axis.orthogonal().normalized()
    y=axis.cross(x)
    coords=[p+(x*cos(tau*j/n)+y*sin(tau*j/n))*d for p,d in [(a,r),(b,r2)] for j in range(n)]
    part(coords,[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],k)
def finish(name,pivot=(0.,0.,0.),bevel=.005):
    data=bpy.data.meshes.new(name)
    data.from_pydata([Vector(x)-Vector(pivot) for x in vertices],[],faces)
    keys=list(dict.fromkeys(slots))
    for k in keys:data.materials.append(mats[k])
    for f,k in zip(data.polygons,slots):f.material_index=keys.index(k)
    bm=bmesh.new()
    bm.from_mesh(data)
    if bevel:
        bmesh.ops.bevel(bm,geom=[e for e in bm.edges if e.calc_face_angle(0)>1.11],offset=bevel,segments=1,affect='EDGES',clamp_overlap=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts)>4])
    bm.to_mesh(data);bm.free()
    data.update()
    uv=data.uv_layers.new(name='Woodgrain')
    for f in data.polygons:
        axis=max(range(3),key=lambda j:abs(f.normal[j]))
        for i in f.loop_indices:
            p=data.vertices[data.loops[i].vertex_index].co
            u,v=[(p.y,p.z),(p.x,p.z),(p.x,p.y)][axis]
            uv.data[i].uv=(u*.74+.48,v*.72+.16)
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=pivot
    return obj

start()
box((0,0,.061),(1.4,.84,.105),'Ebony')
for side in [-1,1]:
    for row in range(4):
        h=.124+.126*row
        key='Mahogany' if row%2 else 'Teak'
        box((0,side*.364,h),(1.31,.068,.123),key)
        box((side*.664,0,h),(.076,.803,.123),key)
    for h in [.11,.563]:
        box((0,side*.398,h),(1.428,.042,.084),'Forged')
        box((0,side*.422,h+.021),(1.43,.012,.014),'Gilt')
        box((side*.698,0,h),(.042,.86,.077),'Forged')
    for x in [-.509,.509]:
        box((x,side*.414,.337),(.117,.052,.542),'Orichalcum')
        box((x,side*.443,.337),(.069,.016,.542),'Forged')
        for h in [.122,.267,.41,.553]:
            rod((x,side*.449,h),(x,side*.473,h),.025,'Gilt',8,.016)
    for y in [-.374,.374]:
        box((side*.678,y,.102),(.113,.17,.245),'Orichalcum')
        box((side*.694,y,.334),(.063,.088,.49),'Orichalcum')
    for y in [-.118,.118]:
        rod((side*.663,y,.371),(side*.785,y,.371),.051,'Orichalcum')
        rod((side*.775,y,.371),(side*.775,y,.249),.021,'Forged')
    rod((side*.775,-.131,.249),(side*.775,.131,.249),.032,'Gilt')
box((0,-.415,.414),(.29,.048,.29),'Forged',pi/4,'Y')
box((0,-.447,.414),(.236,.027,.236),'Orichalcum',pi/4,'Y')
rod((0,-.458,.414),(0,-.498,.414),.113,'Gilt',12,.089)
rod((0,-.49,.435),(0,-.506,.435),.031,'Ebony',12)
box((0,-.506,.38),(.034,.009,.067),'Ebony')
for s in [-1,1]:
    rod((s*.44,.415,.617),(s*.58,.415,.617),.046,'Forged')
    box((s*.6,0,.583),(.067,.711,.05),'Gilt')
box((0,0,.41),(1.265,.689,.048),'Ebony')
finish("Coffer")
start()
# Curved panels split into narrow staves and two bands of riveted metal.
for j in range(14):
    a=pi*(j+.5)/14.
    v=-cos(a);h=sin(a)
    box((0,.388*v,.608+.388*h),(1.374,.09,.054),'Mahogany' if j%2 else 'Teak',pi/2.-a)
    for x in [-.51,.51]:
        box((x,.423*v,.608+.423*h),(.117,.098,.029),'Orichalcum',pi/2.-a)
        box((x,.44*v,.608+.44*h),(.069,.1,.015),'Forged',pi/2.-a)
        if j%2==0:
            rod((x,.44*v,.608+.44*h),(x,.464*v,.608+.464*h),.024,'Gilt',8,.013)
for s in [-1,1]:
    for j in range(6):
        z=.032+.063*j
        box((s*.674,0,.606+z),(.057,2*math.sqrt(.39**2-z*z),.065),'Ebony')
    for j in range(14):
        a=pi*(j+.5)/14.
        box((s*.69,-.385*cos(a),.608+.385*sin(a)),(.062,.092,.069),'Orichalcum',pi/2.-a)
    box((0,s*.412,.641),(1.433,.047,.067),'Orichalcum')
    box((0,s*.443,.626),(1.443,.016,.022),'Gilt')
    box((0,s*.411,.765),(.16,.049,.16),'Gilt',pi/4,'Y')
    box((0,s*.442,.765),(.11,.031,.11),'Turquoise',pi/4,'Y')
finish("Lid",(0,.413,.608))
start()
rng=random.Random(1877)
box((0,0,.453),(1.24,.653,.062),'Orichalcum')
for i in range(8):
    for j in range(4):
        x=-.521+.147*i+rng.uniform(-.015,.015)
        y=-.231+.15*j+rng.uniform(-.017,.017)
        count=rng.randint(2,7)
        for t in range(count):
            z=.477+t*.027
            rod((x,y,z),(x,y,z+.024),.069,'Gilt' if t%2 else 'Bullion',12)
        if (j*8+i)%6==0:
            rod((x,y,z+.03),(x,y,z+.077),.033,'Ruby' if i%2 else 'Turquoise',7,.069)
            rod((x,y,z+.077),(x,y,z+.105),.069,'Ruby' if i%2 else 'Turquoise',7,.035)
finish("Hoard",bevel=0)
bpy.context.view_layer.update()
try:
    bpy.data.libraries.write(str(src),{scene},compress=True)
    bpy.ops.export_scene.gltf(filepath=str(target),export_format='GLB',use_active_scene=True,export_yup=True,export_tangents=True)
    print("Treasure exported",[(o.name,len(o.data.polygons)) for o in scene.objects])
finally:
    bpy.context.window.scene=original
    temp=list(scene.objects)
    bpy.data.scenes.remove(scene)
    for o in temp:
        data=o.data
        bpy.data.objects.remove(o,do_unlink=True)
        bpy.data.meshes.remove(data)
    for material in mats.values():bpy.data.materials.remove(material)
