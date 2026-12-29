"""Gasthaus der Hafenstädte als eigene Blender-Szene. Maße in Metern, Vorderseite zeigt nach -Y (im Spiel +Z).
Teile: "Inn" (Haus, Veranda, Laternen), "Glow" (leuchtende Fenster und Laternen), "Sign" (Wirtshausschild,
Drehpunkt oben am Ausleger, schwingt im Spiel). Ausführen über tools/blender_session.py oder blender -b -P."""
import bpy, bmesh
from math import sin, cos, pi, tau
from mathutils import Vector, Matrix
from pathlib import Path
try:
    ROOT
except NameError:
    ROOT=str(Path(__file__).resolve().parents[1])
src=Path(ROOT)/'tools'/'inn.blend'
target=Path(ROOT)/'assets'/'captain'/'inn.glb'
target.parent.mkdir(exist_ok=True)
original=bpy.context.window.scene if bpy.context.window else bpy.context.scene
scene=bpy.data.scenes.new("Gasthaus")
if bpy.context.window:bpy.context.window.scene=scene
mats={}
for k,h,metal,rough in [
        ("Stone","8a8173",0,.86),("Plaster","f3dfb4",0,.9),("Wash","e8c48e",0,.9),("Timber","4b3024",0,.74),
        ("Oak","94603a",0,.7),("Roof","b0472e",0,.72),("Ridge","7e2f22",0,.7),("Iron","2a2e33",.45,.5),
        ("Gilt","f0b64f",.4,.32),("Glow","ffc768",0,.5),("Shutter","2c7f74",0,.62),("Cloth","d6453a",0,.82),
        ("Linen","f4e4c1",0,.85),("Moss","5f8a3f",0,.9)]:
    mat=bpy.data.materials.new(k)
    mat.diffuse_color=tuple((c/255.)**2.2 for c in bytes.fromhex(h))+(1.,)
    mat.roughness=rough
    mat.metallic=metal
    mat.use_nodes=True
    node=mat.node_tree.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value=mat.diffuse_color
    node.inputs['Roughness'].default_value=rough
    node.inputs['Metallic'].default_value=metal
    if k=="Glow":
        node.inputs['Emission Color'].default_value=mat.diffuse_color
        node.inputs['Emission Strength'].default_value=2.0
    mats[k]=mat

def start():
    global vertices,faces,slots
    vertices=[];faces=[];slots=[]
def part(coords,sides,k):
    base=len(vertices)
    vertices.extend([tuple(c) for c in coords])
    for indices in sides:
        faces.append(tuple(base+i for i in indices))
        slots.append(k)
def box(center,dims,k,rot=0.,axis='Z'):
    mat=Matrix.Rotation(rot,3,axis)
    vs=[Vector(center)+mat@Vector((x*dims[0]*.5,y*dims[1]*.5,z*dims[2]*.5))
        for z in [-1,1] for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    part(vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],k)
def rod(a,b,r,k,n=8,r2=None):
    if r2 is None:r2=r
    a,b=Vector(a),Vector(b)
    axis=(b-a).normalized()
    x=axis.orthogonal().normalized()
    y=axis.cross(x)
    coords=[p+(x*cos(tau*j/n)+y*sin(tau*j/n))*d for p,d in [(a,r),(b,r2)] for j in range(n)]
    part(coords,[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],k)
def beam(a,b,t,k):
    """Vierkantbalken von a nach b, Querschnitt t."""
    a,b=Vector(a),Vector(b)
    axis=(b-a)
    length=axis.length
    axis.normalize()
    up=Vector((0,0,1)) if abs(axis.z)<.95 else Vector((0,1,0))
    x=axis.cross(up).normalized()*t*.5
    y=axis.cross(x).normalized()*t*.5
    coords=[p+sx*x+sy*y for p in [a,b] for sx,sy in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    part(coords,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],k)
def slab(p0,p1,p2,p3,thick,k):
    """Platte über dem Viereck p0..p3 (gegen den Uhrzeigersinn von außen), nach innen verdickt."""
    q=[Vector(p) for p in (p0,p1,p2,p3)]
    n=(q[1]-q[0]).cross(q[3]-q[0]).normalized()
    inner=[p-n*thick for p in q]
    part(q+inner,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],k)
def tri(a,b,c,k):
    part([a,b,c],[(0,1,2)],k)
    part([a,c,b],[(0,1,2)],k)
def finish(name,pivot=(0.,0.,0.),bevel=.012):
    data=bpy.data.meshes.new(name)
    data.from_pydata([Vector(x)-Vector(pivot) for x in vertices],[],faces)
    keys=list(dict.fromkeys(slots))
    for k in keys:data.materials.append(mats[k])
    for f,k in zip(data.polygons,slots):f.material_index=keys.index(k)
    bm=bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0005)
    if bevel:
        bmesh.ops.bevel(bm,geom=[e for e in bm.edges if e.is_manifold and e.calc_face_angle(0)>1.2],offset=bevel,segments=1,affect='EDGES',clamp_overlap=True)
    bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4])
    bm.normal_update()
    bm.to_mesh(data);bm.free()
    data.update()
    uv=data.uv_layers.new(name='Grain')
    for f in data.polygons:
        axis=max(range(3),key=lambda j:abs(f.normal[j]))
        for i in f.loop_indices:
            p=data.vertices[data.loops[i].vertex_index].co
            u,v=[(p.y,p.z),(p.x,p.z),(p.x,p.y)][axis]
            uv.data[i].uv=(u*.5,v*.5)
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=pivot
    return obj

W,D=2.5,2.2          # halbe Breite (X) und halbe Tiefe (Y) des Erdgeschosses
G0,G1=.55,3.25       # Erdgeschoss von Sockel bis Balkenlage
U0,U1=3.35,5.75      # Obergeschoss
O=.28                # Auskragung des Obergeschosses
RIDGE=8.05
FRONT=-D
start()
# Sockel aus Bruchstein, leicht unregelmäßig gestuft.
box((0,0,G0*.5-.08),(2*W+.42,2*D+.42,G0+.16),'Stone')
for i in range(14):
    x=-W-.1+i*(2*W+.2)/13
    box((x,FRONT-.2,.2+(i%3)*.05),(.34,.08,.22),'Stone')
# Erdgeschoss: Putz mit Fachwerk.
box((0,0,(G0+G1)*.5),(2*W,2*D,G1-G0),'Plaster')
for x in [-W,-W*.48,W*.48,W]:
    for y in [FRONT,D]:beam((x,y,G0),(x,y,G1),.2,'Timber')
for y in [-D*.4,D*.4]:
    for x in [-W,W]:beam((x,y,G0),(x,y,G1),.2,'Timber')
for y in [FRONT,D]:beam((-W,y,G1),(W,y,G1),.24,'Timber')
for x in [-W,W]:beam((x,FRONT,G1),(x,D,G1),.24,'Timber')
for y in [FRONT,D]:beam((-W,y,G0+.05),(W,y,G0+.05),.2,'Timber')
# Obergeschoss kragt vorn und hinten aus, Balkenköpfe tragen es.
for x in [-W+.2+i*(2*W-.4)/7 for i in range(8)]:
    for side,y in [(-1,FRONT),(1,D)]:box((x,y+side*O*.5,G1+.05),(.16,O+.1,.16),'Timber')
box((0,0,(U0+U1)*.5),(2*W+.12,2*(D+O),U1-U0),'Wash')
UF=FRONT-O
for x in [-W-.06,-W*.34,W*.34,W+.06]:
    for y in [UF,D+O]:beam((x,y,U0),(x,y,U1),.19,'Timber')
for y in [UF,D+O]:
    beam((-W-.06,y,U0),(W+.06,y,U0),.2,'Timber')
    beam((-W-.06,y,U1),(W+.06,y,U1),.22,'Timber')
    beam((-W-.06,y,(U0+U1)*.5-.35),(W+.06,y,(U0+U1)*.5-.35),.13,'Timber')
    # Andreaskreuze zwischen den Fenstern.
    for a,b in [(-W-.06,-W*.34),(W*.34,W+.06)]:
        beam((a,y,U0),(b,y,(U0+U1)*.5-.35),.11,'Timber')
        beam((b,y,U0),(a,y,(U0+U1)*.5-.35),.11,'Timber')
for x in [-W-.06,W+.06]:
    beam((x,UF,U1),(x,D+O,U1),.22,'Timber')
    for y in [UF,0,D+O]:beam((x,y,U0),(x,y,U1),.19,'Timber')
# Satteldach, First parallel zur Straße, mit Überstand.
E=.55
for side in [-1,1]:
    y0=side*(D+O+E)
    slab((-W-.5,y0,U1-.32),(W+.5,y0,U1-.32),(W+.5,0,RIDGE),(-W-.5,0,RIDGE),.16,'Roof') if side<0 else \
        slab((W+.5,y0,U1-.32),(-W-.5,y0,U1-.32),(-W-.5,0,RIDGE),(W+.5,0,RIDGE),.16,'Roof')
    # Ziegelreihen als flache Leisten.
    for j in range(1,7):
        f=j/7
        z=U1-.32+(RIDGE-U1+.32)*f+.03
        y=y0*(1-f)
        beam((-W-.5,y,z),(W+.5,y,z),.07,'Ridge')
beam((-W-.55,0,RIDGE+.06),(W+.55,0,RIDGE+.06),.24,'Ridge')
for x in [-W-.06,W+.06]:
    tri(Vector((x,UF-.02,U1)),Vector((x,D+O+.02,U1)),Vector((x,0,RIDGE-.12)),'Wash')
    rod((x*1.002,0,U1+1.0),(x*1.03,0,U1+1.0),.36,'Timber',12)
    rod((x*1.004,0,U1+1.0),(x*1.035,0,U1+1.0),.27,'Glow',12)
    beam((x*1.01,UF,U1),(x*1.01,0,RIDGE-.1),.16,'Timber')
    beam((x*1.01,D+O,U1),(x*1.01,0,RIDGE-.1),.16,'Timber')
# Schornstein mit Kappe.
box((1.35,.9,RIDGE-.1),(.72,.72,2.6),'Stone')
box((1.35,.9,RIDGE+1.24),(.9,.9,.14),'Stone')
for dx,dy in [(-.22,0),(.22,0)]:box((1.35+dx,.9+dy,RIDGE+1.42),(.24,.5,.24),'Stone')
# Tür mit Rahmen, Sturzbalken, Beschlägen und Stufe; darüber eine Messingplakette mit Krug.
DOOR=FRONT-.03
box((0,DOOR,G0+1.06),(1.24,.12,2.12),'Oak')
for x in [-.7,.7]:box((x,DOOR-.04,G0+1.1),(.16,.16,2.2),'Timber')
box((0,DOOR-.05,G0+2.24),(1.72,.2,.2),'Timber')
rod((0,DOOR-.02,G0+2.62),(0,DOOR-.08,G0+2.62),.24,'Gilt',16)
rod((0,DOOR-.05,G0+2.62),(0,DOOR-.11,G0+2.62),.17,'Timber',16)
box((0,DOOR-.12,G0+2.6),(.12,.03,.16),'Gilt')
box((.09,DOOR-.12,G0+2.61),(.05,.03,.09),'Gilt')
for z in [G0+.45,G0+1.65]:
    box((-.25,DOOR-.08,z),(.62,.04,.07),'Iron')
for x in [-.3,0,.3]:box((x,DOOR-.065,G0+1.06),(.04,.03,2.0),'Timber')
box((.44,DOOR-.1,G0+1.05),(.06,.06,.18),'Gilt')
box((0,FRONT-.3,.38),(1.7,.5,.34),'Stone')
# Erdgeschossfenster: warm erleuchtet, Sprossenkreuz, Blumenkasten.
for x in [-W*.74,W*.74]:
    box((x,FRONT-.01,G0+1.45),(1.16,.07,1.22),'Glow')
    for dx in [-.6,.6]:box((x+dx,FRONT-.06,G0+1.45),(.12,.12,1.38),'Timber')
    for dz in [-.66,.66]:box((x,FRONT-.06,G0+1.45+dz),(1.3,.12,.12),'Timber')
    box((x,FRONT-.07,G0+1.45),(.06,.08,1.2),'Timber')
    box((x,FRONT-.07,G0+1.45),(1.16,.08,.06),'Timber')
    box((x,FRONT-.24,G0+.7),(1.2,.3,.22),'Oak')
    for i in range(5):
        p=Vector((x-.48+i*.24,FRONT-.24,G0+.92))
        box(p,(.18,.16,.2),'Moss')
        box(p+Vector((0,-.02,.14)),(.11,.11,.1),'Cloth' if i%2 else 'Gilt')
# Obergeschossfenster mit Klappläden.
for x in [-W*.67,0,W*.67]:
    box((x,UF-.01,(U0+U1)*.5+.15),(.82,.07,.96),'Glow')
    box((x,UF-.06,(U0+U1)*.5+.15),(.07,.08,.98),'Timber')
    box((x,UF-.06,(U0+U1)*.5+.15),(.82,.08,.07),'Timber')
    for side in [-1,1]:
        box((x+side*.7,UF-.07,(U0+U1)*.5+.15),(.5,.06,1.04),'Shutter')
        for dz in [-.3,0,.3]:box((x+side*.7,UF-.11,(U0+U1)*.5+.15+dz),(.42,.03,.05),'Timber')
    box((x,UF-.07,U0+.42),(.96,.16,.1),'Timber')
# Seiten- und Rückfenster (dunkel).
for x in [-W*.5,W*.5]:
    box((x,D+.01,G0+1.45),(.9,.06,1.0),'Glow')
    box((x,D+O+.01,(U0+U1)*.5+.15),(.8,.06,.9),'Glow')
for y in [-D*.2,D*.6]:
    for x in [-W-.01,W+.01]:box((x,y,G0+1.45),(.06,.86,.96),'Glow')
# Vordach über der Tür: gestreiftes Tuch auf zwei Stangen.
for i in range(6):
    x0=-1.2+i*.4
    slab((x0,FRONT-.02,G1-.12),(x0+.4,FRONT-.02,G1-.12),(x0+.4,FRONT-1.05,G1-.55),(x0,FRONT-1.05,G1-.55),.03,'Cloth' if i%2==0 else 'Linen')
for x in [-1.2,1.2]:
    rod((x,FRONT-1.02,G0),(x,FRONT-1.02,G1-.5),.045,'Timber')
    rod((x,FRONT-1.02,G1-.5),(x,FRONT-.02,G1-.06),.03,'Iron')
# Wandlaternen beiderseits der Tür.
for x in [-1.0,1.0]:
    rod((x,FRONT-.02,G0+1.95),(x,FRONT-.3,G0+1.95),.025,'Iron')
    box((x,FRONT-.34,G0+1.8),(.2,.2,.28),'Iron')
    box((x,FRONT-.34,G0+1.8),(.15,.22,.2),'Glow')
    box((x,FRONT-.34,G0+1.98),(.24,.24,.05),'Iron')
# Flacher Bohlensteg vor dem Haus (man steht beim Eintreten darauf).
box((0,FRONT-.65,.06),(2*W+.4,1.3,.16),'Oak')
for i in range(12):
    x=-W-.1+i*(2*W+.2)/11
    box((x,FRONT-.65,.145),(.035,1.28,.02),'Timber')
for x in [-W-.05,W+.05]:
    rod((x,FRONT-1.24,0),(x,FRONT-1.24,1.15),.06,'Timber')
    box((x,FRONT-1.24,1.2),(.18,.18,.1),'Gilt')
# Fässer an den Ecken, Bank links der Tür.
for x in [-W+.15,W-.15]:
    rod((x,FRONT-.7,.14),(x,FRONT-.7,.95),.3,'Oak',14,.3)
    rod((x,FRONT-.7,.52),(x,FRONT-.7,.58),.33,'Oak',14,.33)
    for z in [.3,.8]:rod((x,FRONT-.7,z),(x,FRONT-.7,z+.06),.315,'Iron',14)
box((-1.5,FRONT-.3,.58),(1.0,.36,.08),'Oak')
for dx in [-.42,.42]:box((-1.5+dx,FRONT-.3,.36),(.08,.32,.44),'Timber')
# Ausleger für das Schild.
SX,SZ=1.95,U0+.15
beam((SX,FRONT,SZ),(SX,FRONT-1.25,SZ),.09,'Iron')
beam((SX,FRONT,SZ-.6),(SX,FRONT-.9,SZ),.06,'Iron')
for f in [.35,.75]:rod((SX,FRONT-1.25*f,SZ+.06),(SX,FRONT-1.25*f,SZ+.2),.05,'Gilt',8)
inn=finish("Inn",bevel=.01)

# Wirtshausschild: Brett an zwei Ketten, Bierkrug in Gold. Drehpunkt am Ausleger (Schwingen um X).
start()
PY=FRONT-1.05
for dy in [-.32,.32]:
    for j in range(3):
        rod((SX,PY+dy,SZ-.02-j*.11),(SX,PY+dy,SZ-.12-j*.11),.016,'Iron',6)
box((SX,PY,SZ-.72),(.09,.92,.62),'Oak')
box((SX,PY,SZ-.72),(.1,.98,.07),'Gilt')
for dz in [-.31,.31]:box((SX,PY,SZ-.72+dz),(.1,.98,.05),'Gilt')
for dy in [-.47,.47]:box((SX,PY+dy,SZ-.72),(.1,.05,.66),'Gilt')
for sx in [-1,1]:
    x=SX+sx*.055
    rod((x,PY+.05,SZ-.9),(x,PY+.05,SZ-.58),.13,'Gilt',12)
    rod((x,PY+.05,SZ-.58),(x,PY+.05,SZ-.53),.15,'Linen',12)
    box((x,PY-.14,SZ-.74),(.02,.09,.06),'Gilt')
    box((x,PY-.2,SZ-.74),(.02,.04,.2),'Gilt')
sign=finish("Sign",pivot=(SX,PY,SZ),bevel=0)

bpy.context.view_layer.update()
try:
    bpy.data.libraries.write(str(src),{scene},compress=True)
    for o in scene.objects:o.select_set(True)
    with bpy.context.temp_override(scene=scene):
        bpy.ops.export_scene.gltf(filepath=str(target),export_format='GLB',use_active_scene=True,export_yup=True,export_tangents=True)
    print("Inn exported",[(o.name,len(o.data.polygons)) for o in scene.objects])
finally:
    if bpy.context.window:bpy.context.window.scene=original
    temp=list(scene.objects)
    bpy.data.scenes.remove(scene)
    for o in temp:
        data=o.data
        bpy.data.objects.remove(o,do_unlink=True)
        bpy.data.meshes.remove(data)
    for material in mats.values():bpy.data.materials.remove(material)
