"""Run via tools/blender_session.py in a fresh Blender session. Dimensions in metres."""
import bpy, math, os
from mathutils import Vector
from math import pi, sin, cos, tau
from pathlib import Path
out=Path(ROOT)/'assets'/'captain'
out.mkdir(exist_ok=True)
source=Path(ROOT)/'tools'/'captain.blend'
if bpy.data.filepath and Path(bpy.data.filepath)!=source:
    raise RuntimeError("Use a fresh Blender scene")
if any(o.name not in ['Cube','Camera','Light','Sleeve','Grip','Reach','Cutlass'] for o in bpy.context.scene.objects):
    raise RuntimeError("Scene is in use")
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
mats={}
for k,h,metal,rough in [
    ('Wool','196666',0,.83),('Piping','a1322b',0,.7),('Hide','562e21',0,.57),
    ('Shadow','28191c',0,.68),('Brass','e4a344',.62,.31),('Gold','ffdb83',.55,.29),
    ('Skin','da925b',0,.74),('Linen','edd5a1',0,.86),('Steel','bbd3db',.56,.29),
    ('Edge','f4ffff',.45,.21),('Enamel','148484',.34,.27)]:
    m=bpy.data.materials.new(k)
    m.diffuse_color=tuple((c/255)**2.2 for c in bytes.fromhex(h))+(1,)
    m.metallic=metal
    m.roughness=rough
    bsdf=m.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value=m.diffuse_color
    bsdf.inputs['Roughness'].default_value=rough
    bsdf.inputs['Metallic'].default_value=metal
    mats[k]=m
def start():
    global vertices,polys,materials,uvs
    vertices=[]; polys=[]; materials=[]; uvs=[]
def face(ids,key,uv):
    polys.append(ids); materials.append(key); uvs.append(uv)
def tube(path,key,n=16,ref=(1,0,0),twist=0):
    # Elliptical sections transported along the centre line.
    pts=[Vector(p[:3]) for p in path]
    dist=0
    side=Vector(ref)
    for j,p in enumerate(pts):
        tangent=(pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]).normalized()
        if abs(tangent.dot(side))>.999:side=tangent.orthogonal()
        up=tangent.cross(side).normalized()
        side=up.cross(tangent).normalized()
        a=path[j][3]; b=path[j][-1]
        base=len(vertices)
        prev=dist
        if j:dist+=(p-pts[j-1]).length
        for i in range(n):
            t=tau*i/n+twist
            q=p+side*(a*cos(t))+up*(b*sin(t))
            vertices.append((q.x,-q.z,q.y))
        if j:
            for i in range(n):
                x=base+i; y=base+(i+1)%n
                face([x-n,y-n,y,x],key,[(i/n,prev*2),((i+1)/n,prev*2),((i+1)/n,dist*2),(i/n,dist*2)])
        if j==0 or j==len(pts)-1:
            ids=list(range(n))
            if not j:ids.reverse()
            face([base+i for i in ids],key,[(.5+.45*cos(i*tau/n),.5+.45*sin(i*tau/n)) for i in ids])
def finish(name,offset):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],polys)
    keys=list(dict.fromkeys(materials))
    for k in keys:mesh.materials.append(mats[k])
    layer=mesh.uv_layers.new()
    for poly,k,uv in zip(mesh.polygons,materials,uvs):
        poly.material_index=keys.index(k)
        poly.use_smooth=len(poly.vertices)==4 and k not in ['Steel','Edge']
        for idx,t in zip(poly.loop_indices,uv):layer.data[idx].uv=t
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    obj.modifiers.new("Triangles","TRIANGULATE")
    obj.location.x=offset
    return obj
def ring(z,r,w,key):
    tube([(0,0,z-w/2,r-.002),(0,0,z-w*.36,r),(0,0,z+w*.36,r),(0,0,z+w/2,r-.002)],key,32)
start()
tube([(0,0,z,r,r*.96) for z,r in [(0,.048),(.035,.052),(.105,.066),(.135,.075),(.158,.082),(.18,.078),(.196,.088),(.205,.087),(.214,.083),(.248,.092),(.31,.094),(.46,.101),(.57,.094)]],'Wool',32)
tube([(0,0,z,r) for z,r in [(.008,.053),(.018,.056),(.084,.071),(.118,.079),(.133,.078)]],'Hide',32)
for z,r,w,k in [(.007,.055,.022,'Linen'),(.023,.061,.012,'Shadow'),(.031,.062,.007,'Brass'),(.105,.079,.013,'Shadow'),(.116,.081,.013,'Brass'),(.132,.082,.021,'Piping'),(.144,.083,.005,'Gold'),(.16,.085,.009,'Brass'),(.171,.083,.004,'Gold')]:ring(z,r,w,k)
# Brass bezel and a raised compass rose on the back of the cuff.
for y,r,k in [(.058,.034,'Shadow'),(.064,.031,'Brass'),(.07,.027,'Gold'),(.072,.024,'Enamel')]:
    tube([(0,y-.006,.07,r),(0,y,.07,r),(0,y+.001,.07,r-.002)],k,32)
for i in range(8):
    a=tau*i/8
    length=.024 if i%2==0 else .015
    tube([(0,.074,.07,.004),(cos(a)*length,.074,.07+sin(a)*length,.00025)],'Gold',4,(0,1,0))
for i in range(26):
    a=tau*i/26
    tube([(.069*cos(t),.069*sin(t),.07,.0009) for t in (a,a+.123)],'Linen',5)
finish('Sleeve',0)
for tight in (False,True):
    start()
    tube([(0,0,.033,.044,.036),(0,0,-.015,.049,.036),(-.003,0,-.054,.06,.038),(0,-.004,-.091,.058,.032),(0,-.008,-.104,.05,.024)],'Shadow',24)
    tube([(0,.002,-.009,.05,.036),(-.003,.003,-.041,.061,.038),(0,.003,-.076,.061,.035),(0,.002,-.087,.058,.032)],'Hide',24)
    for i in range(4):
        x=(i-1.5)*.029; length=[.091,.1,.093,.076][i]
        z=-.086+.007*abs(i-1)
        path=[(x,0,z+.023,.015),(x,.001,z-.011,.016)]
        for t,bend,r in [(.38,.008,.014),(.63,.024,.013),(.90,.047,.012),(1,.054,.009),(1.04,.057,.003)]:
            if tight:
                p=(x,-.049+.051*cos(2.85*t),z-.055*sin(2.85*t)-.008,r)
            else:p=(x*(1+.18*t),-bend,z-length*t,r)
            path.append(p)
        tube(path,'Skin',12)
        tube([(a,b,c,r+.0017) for a,b,c,r in path[:3]],'Hide',12)
        tube([(x,.016,z,.007),(x,.019,z,.005)],'Brass',10)
    thumb=[(-.029,-.004,-.023,.024),(-.055,-.015,-.05,.023),(-.069,-.032,-.078,.019)]
    thumb+= [(-.058,-.05,-.109,.017),(-.038,-.057,-.122,.013),(-.031,-.059,-.124,.005)] if tight else [(-.084,-.044,-.094,.016),(-.088,-.051,-.111,.012),(-.088,-.053,-.116,.005)]
    tube(thumb,'Skin')
    tube([(a,b,c,r+.003) for a,b,c,r in thumb[:3]],'Hide')
    finish('Grip' if tight else 'Reach',.48 if tight else .24)
start()
def bar(y,z,r,key):
    tube([(0,y,0,r),(0,z,0,r)],key,24)
bar(-.135,.121,.019,'Shadow')
for i in range(14):bar(-.122+i*.016,-.11+i*.016,.021,'Hide')
for a,b,r,k in [(-.155,-.129,.032,'Brass'),(-.13,-.12,.025,'Gold'),(.107,.135,.029,'Brass'),(.134,.146,.094,'Brass'),(.146,.151,.096,'Gold'),(.151,.168,.042,'Shadow')]:bar(a,b,r,k)
tube([(.003,-.14+.278*i/24,-.119*sin(pi*i/24)**.6,.01+.006*sin(pi*i/24)) for i in range(25)],'Brass')
for i in range(21):
    t=i/20
    y=.167+.77*t
    z=.114*t**3
    w=.037*(1+.16*t)*min(1,(1-t)*6+.006)
    r=.008*(1-.9*t)
    b=len(vertices)
    for x,d in [(0,-w),(r,-w*.72),(r*1.35,0),(r,w*.91),(0,w),(-r,w*.91),(-r*1.35,0),(-r,-w*.72)]:vertices.append((x,-z-d,y))
    if i:
        for j in range(8):
            x=b+j; q=b+(j+1)%8
            face([x-8,x,q,q-8],'Edge' if j in [0,7,3,4] else 'Steel',[(0,t-.05),(0,t),(1,t),(1,t-.05)])
finish('Cutlass',.72)
bpy.ops.wm.save_as_mainfile(filepath=str(source))
bpy.ops.export_scene.gltf(filepath=str(out/'arms.glb'),export_format='GLB',export_apply=True,export_tangents=True,export_yup=True)
print('Captain exported',len(bpy.context.scene.objects))

