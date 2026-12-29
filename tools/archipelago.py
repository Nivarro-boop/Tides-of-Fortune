"""Blender 5.3 • editable kit for Tides of Fortune. Run in a fresh background session."""
import bpy, bmesh
from math import sin,cos,tau,pi,sqrt
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
palette=dict(Gilt='f1b949',Sun='ffdf82',Brass='b46a32',Night='172336',Iron='354656',
             Bore='090f18',Oak='a35530',Teak='c5844f',Honey='d99c60',Chestnut='67322a',
             Seam='39222a',Copper='a8462a',Lacquer='146877',Stripe='f4c055',
             Skin='d98e5a',Lip='874235',Hair='633621',Cloth='157577',Silk='c43732',
             Linen='ffe9be',Pants='344052',Boot='392529',Sleeve='157577',Wrist='157577',Eye='298887',
             Felt='1c2433',Ivory='fff7dc')
mats={}
for k,v in palette.items():
    m=bpy.data.materials.new(k)
    m.diffuse_color=tuple((int(v[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    m.metallic=.55 if k in ('Gilt','Sun','Brass','Iron','Copper') else 0
    m.roughness=.29 if m.metallic else .68
    if not m.node_tree:m.use_nodes=True
    shader=m.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=m.diffuse_color
    shader.inputs['Metallic'].default_value=m.metallic
    shader.inputs['Roughness'].default_value=m.roughness
    mats[k]=m
def xyz(p):return (p[0],-p[2],p[1])
def group(name):
    global collection
    collection=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
verts=[]; faces=[]; labels=[]
def face(ids,col,soft=False):
    faces.append(tuple(ids));labels.append((col,soft))
def finish(name,offset=(0,0,0)):
    data=bpy.data.meshes.new(name)
    data.from_pydata([xyz(v) for v in verts],[],faces)
    keys=list(dict.fromkeys(k for k,_ in labels))
    for k in keys:data.materials.append(mats[k])
    for f,(k,smooth) in zip(data.polygons,labels):
        f.material_index=keys.index(k); f.use_smooth=smooth
    bm=bmesh.new();bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(data);bm.free();data.update()
    obj=bpy.data.objects.new(name,data)
    collection.objects.link(obj)
    obj.location=xyz(offset)
    verts.clear();faces.clear();labels.clear()
    return obj
def loft(rings,c,soft=True,caps=True):
    n=len(rings[0]); start=len(verts)
    for i,ring in enumerate(rings):
        verts.extend(ring)
        if i:
            a=start+(i-1)*n
            for j in range(n):
                b=a+(j+1)%n
                face([a+j,b,b+n,a+j+n],c if isinstance(c,str) else c[i-1],soft)
    if caps:
        face(reversed(range(start,start+n)),c if isinstance(c,str) else c[0])
        face(range(len(verts)-n,len(verts)),c if isinstance(c,str) else c[-1])
def lathe(p,profile,c,n=16,axis=1):
    def point(a,h,r):
        x,y,z=p
        if axis==0:return (x+h,y+r*cos(a),z+r*sin(a))
        if axis==2:return (x+r*cos(a),y+r*sin(a),z+h)
        return (x+r*sin(a),y+h,z+r*cos(a))
    loft([[point(tau*j/n,h,r) for j in range(n)] for h,r in profile],c)
def oval(p,profiles,c,n=20,twist=0):
    rings=[]
    for y,rx,rz,*shift in profiles:
        ring=[]
        for i in range(n):
            t=tau*i/n
            x=rx*sin(t);z=rz*cos(t)+(shift[0] if shift else 0)
            ring.append((p[0]+x*cos(twist)-y*sin(twist),p[1]+y*cos(twist)+x*sin(twist),p[2]+z))
        rings.append(ring)
    loft(rings,c)
def ball(p,r,c,n=12,steps=7,tilt=0):
    angles=[pi*(i/steps-.5)*.977 for i in range(steps+1)]
    oval(p,[(r[1]*sin(t),r[0]*cos(t),r[2]*cos(t)) for t in angles],c,n,tilt)
def block(p,r,c,b=.01):
    x,y,z=p;w,h,d=[v/2 for v in r];b=min(w*.4,h*.4,d*.4,b)
    def ring(v,k):
        a=w-k;e=d-k
        return [(x+u,y+v,z+l) for u,l in [(-a+b,-e),(a-b,-e),(a,-e+b),(a,e-b),(a-b,e),(-a+b,e),(-a,e-b),(-a,-e+b)]]
    loft([ring(-h,b),ring(-h+b,0),ring(h-b,0),ring(h,b)],c,False)
def cord(path,r,c,n=6):
    pts=list(map(Vector,path));rings=[]
    for i,p in enumerate(pts):
        d=(pts[min(len(pts)-1,i+1)]-pts[max(i-1,0)]).normalized()
        u=d.cross(Vector((0,0,1) if abs(d.z)<.91 else (1,0,0))).normalized()
        v=d.cross(u)
        rings.append([tuple(p+r*(u*cos(tau*j/n)+v*sin(tau*j/n))) for j in range(n)])
    loft(rings,c)
group('01 • Tidecaller | Bronze and blued steel')
# Hollow muzzle, tapered chase, raised reinforcing bands and cascabel.
lathe((0,.445,0),[(-.61,.045),(-.57,.087),(-.525,.08),(-.496,.047),(-.463,.148),(-.41,.2),(-.34,.213),(-.09,.202),(.13,.185),(.51,.148),(.63,.144),(.71,.175),(.758,.173),(.785,.151),(.785,.105),(.742,.099),(.30,.094)],
      ['Brass','Gilt','Brass','Iron','Iron','Iron','Night','Iron','Night','Iron','Iron','Gilt','Brass','Gilt','Iron','Bore'],24,0)
for x,r,w in [(-.405,.22,.043),(-.31,.221,.018),(-.094,.213,.055),(.16,.192,.025),(.595,.158,.03)]:
    lathe((x,.445,0),[(-w,r-.012),(-w*.6,r),(w*.6,r),(w,r-.012)],'Gilt',20,0)
block((-.11,.166,0),(.93,.145,.49),'Chestnut',.022)
for s in (-1,1):
    block((-.064,.265,s*.212),(.76,.19,.085),'Oak',.023)
    block((-.075,.378,s*.212),(.473,.116,.088),'Teak',.016)
    lathe((-.065,.426,s*.22),[(-.086,.072),(.086,.072)],'Iron',12,2)
    lathe((-.065,.426,s*.309),[(-.012,.051),(.012,.051)],'Gilt',12,2)
    for x in (-.39,.19):
        lathe((x,.13,s*.288),[(-.055,.111),(-.04,.13),(.04,.13),(.055,.111)],'Seam',14,2)
        lathe((x,.13,s*.344),[(-.009,.095),(.009,.095)],'Oak',14,2)
        lathe((x,.13,s*.36),[(-.015,.043),(.015,.043)],'Gilt',10,2)
        block((x,.269,s*.251),(.046,.167,.024),'Iron')
    for j in range(5 if s==1 else 0):
        a=j*pi/2.5
        ball((.027+.058*cos(a),.633,.058*sin(a)),(.021,.012,.021),'Sun',6,3)
# Twin cheeks, rope handles and chased collars catch light along the barrel.
for s in (-1,1):
    cord([(-.41,.295,.25*s),(-.443,.212,.374*s),(-.2,.162,.39*s),(.022,.272,.256*s)],.019,'Honey')
    for x in [-.359,-.192,.166]:
        ball((x,.304,.265*s),(.024,.024,.016),'Sun',8,4)
for x,r in [(-.185,.211),(.565,.157)]:
    lathe((x,.445,0),[(-.009,r-.008),(-.007,r),(.007,r),(.009,r-.008)],'Brass',20,0)
gun=finish('Tidecaller',(3,0,0))
group('02 • Mariner | Animation pivots')
zero=(0,0,0)
rests=[(0,.764,0),(0,.861,0),(0,1.389,0),(-.339,1.265,0),(-.339,.956,0),(.339,1.265,0),(.339,.956,0),(-.154,.774,0),(-.154,.43,0),(.154,.774,0),(.154,.43,0),(0,1.642,-.245)]
for i,p in enumerate(rests):
    s=-1 if i in (3,4,7,8) else 1
    if i==0:
        oval(zero,[(-.126,.236,.153),(-.084,.3,.203),(.04,.314,.213),(.137,.287,.189)],'Pants')
        oval(zero,[(.028,.324,.228),(.047,.326,.228),(.129,.312,.213),(.143,.303,.21)],['Brass','Boot','Brass'])
        block((0,.09,-.229),(.163,.114,.035),'Gilt')
        block((0,.09,-.248),(.106,.066,.012),'Chestnut')
        for j in range(4):ball((.118+j*.043,.087,-.216+j*.019),(.011,.011,.011),'Gilt',6,3)
    if i==1:
        oval(zero,[(.015,.268,.181),(.067,.277,.189),(.11,.268,.178),(.18,.281,.187),(.286,.328,.197),(.35,.34,.197),(.407,.324,.179),(.457,.253,.163),(.48,.174,.133)],'Cloth',28)
        lathe(zero,[(.392,.127),(.562,.131)],'Skin')
        oval(zero,[(.404,.184,.198),(.43,.227,.221),(.451,.219,.213),(.462,.231,.215),(.497,.207,.19),(.531,.172,.17)],'Silk')
        for side in (-1,1):
            loft([[(side*(x+k*w),y,z+v) for k,v in [(-1,0),(1,0),(1,.024),(-1,.024)]] for x,y,z,w in [(.048,.059,-.211,.026),(.115,.286,-.218,.06),(.179,.412,-.19,.079),(.197,.455,-.136,.043)]],'Night',False)
            for j in range(4):
                ball((side*(.104+.023*j),.103+j*.076,-.221),(.017,.017,.011),'Sun',8,4)
        cord([(-.218,.063,-.149),(-.08,.183,-.214),(.104,.324,-.222),(.245,.446,-.136)],.037,'Chestnut',8)
        block((.107,.327,-.254),(.091,.059,.014),'Gilt')
    if i==2:
        oval(zero,[(.011,.092,.098,-.06),(.03,.143,.134,-.047),(.065,.19,.17,-.03),(.108,.224,.198,-.013),(.17,.254,.221,-.006),(.207,.265,.232),(.258,.264,.235),(.314,.267,.239),(.387,.261,.231),(.453,.221,.204),(.498,.155,.145),(.518,.073,.083)],'Skin',36)
        oval(zero,[(.15,.026,.027,-.224),(.174,.044,.047,-.237),(.199,.038,.041,-.24),(.238,.022,.024,-.223),(.273,.018,.02,-.22)],'Skin',16)
        cord([(-.064,.126,-.208),(-.036,.115,-.217),(.004,.112,-.222),(.043,.119,-.216),(.068,.135,-.211)],.0065,'Lip')
        ball((0,.353,.132),(.281,.208,.169),'Hair',20,10)
        for side in (-1,1):
            ball((side*.262,.205,0),(.061,.08,.048),'Skin')
            ball((side*.237,.317,.055),(.072,.148,.156),'Hair')
            for j in range(3):
                ball((side*(.041+j*.065),.394+.017*j,-.193+j*.018),(.057,.092,.051),'Hair',10,6,-.84*side)
    if i in (3,5):
        oval(zero,[(-.344,.097,.097),(-.299,.105,.109),(-.26,.111,.117),(-.237,.106,.114),(-.168,.126,.136),(-.119,.143,.153),(-.057,.154,.157),(.004,.14,.148),(.044,.109,.114),(.063,.061,.071)],'Sleeve',16)
    if i in (4,6):
        oval(zero,[(-.213,.082,.084),(-.148,.094,.1),(-.088,.103,.106),(-.018,.096,.097),(.043,.09,.089)],'Wrist',16)
        oval(zero,[(-.273,.101,.102),(-.252,.111,.113),(-.163,.118,.121),(-.137,.128,.129),(-.124,.124,.126)],['Brass','Boot','Gilt','Sun'])
        ball((0,-.294,-.026),(.088,.098,.1),'Skin')
        ball((-s*.057,-.258,-.096),(.045,.054,.051),'Skin')
    if i in (7,9):
        oval(zero,[(-.395,.094,.097),(-.322,.121,.126),(-.286,.129,.135),(-.246,.118,.129),(-.143,.137,.144),(-.053,.151,.154),(.056,.136,.14)],'Pants',16)
    if i in (8,10):
        oval(zero,[(-.342,.111,.124),(-.265,.098,.098),(-.221,.105,.109),(-.127,.131,.13),(-.082,.139,.141),(.019,.122,.129)],'Boot')
        oval(zero,[(-.135,.145,.147),(-.116,.15,.152),(-.03,.158,.16),(-.019,.15,.154)],['Brass','Chestnut','Gilt'])
        oval(zero,[(-.429,.122,.191,-.062),(-.399,.131,.2,-.062),(-.376,.13,.201,-.063),(-.34,.127,.195,-.06),(-.298,.115,.161,-.04),(-.259,.098,.115,-.005)],['Bore','Brass','Boot','Boot','Boot'])
        block((0,-.239,-.126),(.095,.064,.021),'Gilt')
    if i==11:
        for side in (-1,1):
            x=.103*side
            ball((x,0,.03),(.057,.053,.025),'Ivory',16,8)
            ball((x,0,.011),(.038,.046,.017),'Eye',16,8)
            ball((x,.001,-.002),(.026,.036,.012),'Bore',12,7)
            ball((x+.012,.018,-.015),(.011,.011,.008),'Ivory',8,4)
            cord([(x+.056*cos(a),.049*sin(a),.01+.014*side*cos(a)) for a in [j*pi/8 for j in range(9)]],.006,'Hair')
    finish('Mariner%02d'%i,p)

group('03 • Carvel hulls | Six classes')
zs=[-.545,-.51,-.45,-.39,-.32,-.23,-.12,0,.12,.225,.30,.37,.425,.475]
ws=[.018,.16,.439,.687,.844,.953,.998,1.01,1,.976,.932,.876,.78,.69]
sheer=[.63,.45,.278,.157,.086,.049,.035,.024,.035,.059,.092,.14,.223,.32]
for k,(length,width) in enumerate(zip([7.6,10.2,13.4,16.4,19.8,24],[3.1,4.1,5.2,6,7,8.3])):
    def section(i):
        w=width*.5*ws[i];z=zs[i]*length;f=sheer[i]*(1+.082*k);g=f+.074*k*max(0,i-10)/3
        return [(.065*w,-.94+f,z*.86),(.38*w,-.717+f,z*.89),(.69*w,-.29+f*.86,z*.93),
                (.86*w,.19+f*.45,z*.96),(.92*w,.36+f*.7,z*.973),(.986*w,.578+g*.67,z*.982),
                (1.012*w,.71+g*.68,z*.988),(1.014*w,.82+g*.68,z*.99),(1.015*w,1.06+g*.58,z*.999),
                (w,1.18+g,z),(1.012*w,1.285+g,z),(.945*w,1.285+g,z),(.946*w,1.151,z)]
    # Each longitudinal strake has its own bevel, caulking shadow and paint.
    stations=[section(i) for i in range(len(zs))]
    for s in (-1,1):
        for j,c in enumerate(['Seam','Chestnut','Copper','Brass','Lacquer','Lacquer','Stripe','Oak','Lacquer','Stripe','Chestnut','Oak']):
            rings=[]
            for row in stations:
                a=Vector(row[j]);b=Vector(row[j+1]);e=Vector((.018,0,0)) if j<10 else Vector((0,.018,0))
                rings.append([(v.x*s,v.y,v.z) for v in [a-e,a,a.lerp(b,.07)+e,a.lerp(b,.91)+e,b,b-e]])
            loft(rings,c,False)
        for t in ((0,-1) if s==1 else ()):
            row=stations[t]
            for j in range(10):
                a=row[j];b=row[j+1];idx=len(verts)
                verts.extend([(x*sign,y,z) for (x,y,z),sign in [(a,-1),(a,1),(b,1),(b,-1)]])
                face(range(idx,idx+4),'Chestnut' if j<4 else 'Lacquer')
        for i in range(2,len(zs)-1):
            a=stations[i][7]
            lathe((s*(a[0]+.021),a[1]-.052,a[2]),[(-.013,.028),(.013,.028)],'Sun',8,0)
    # Continuous plank beds clipped to the waterplane outline.
    def beam(t):
        j=next((i for i in range(1,len(zs)) if zs[i]>=t),len(zs)-1)
        return width*.5*(ws[j-1]+(ws[j]-ws[j-1])*(t-zs[j-1])/(zs[j]-zs[j-1]))
    planks=round(length*3.1)
    for i in range(planks):
        a=zs[0]+1.02*i/planks;b=zs[0]+1.02*(i+1)/planks
        loft([[(-beam(t),1.142,t*length),(beam(t),1.142,t*length),(beam(t),1.18,t*length),(-beam(t),1.18,t*length)] for t in (a,b)],['Teak','Honey','Teak','Teak','Honey'][i%5],False)
        block((0,1.18,a*length),(beam(a)*1.95,.004,.014),'Seam',.001)
    # Follow the full station width so the keel closes even under the galleon.
    loft([[(x,y+h,z) for x,h in [(-w-.015,-.029),(-.064,-.09),(.064,-.09),(w+.015,-.029),(w+.015,.044),(-w-.015,.044)]] for w,y,z in [row[0] for row in stations]],'Seam',False)
    for s in (-1,1):
        for i in [3,5,7,9,11]:
            x,y,z=stations[i][8]
            for j in [-1,1]:
                lathe((s*(x+.021),y-.113,z+j*.052),[(-.012,.013),(.012,.013)],'Sun',7,0)
    finish('Carvel%d'%k,(k*9,0,20))
# Compact personal swivel gun with a flared muzzle and a walnut grip.
group('04 • Northstar | Personal cannon')
lathe((0,.091,0),[(-.524,.043),(-.555,.048),(-.555,.076),(-.539,.085),(-.492,.082),(-.477,.065),(-.32,.059),(-.209,.072),(-.187,.083),(-.14,.083),(-.128,.078),(.032,.086),(.08,.074),(.109,.041),(.135,.033)],
 ['Bore','Gilt','Sun','Brass','Gilt','Iron','Night','Brass','Gilt','Brass','Iron','Night','Brass','Gilt'],24,2)
lathe((0,.091,0),[(-.559,.042),(-.558,.042)],'Bore',20,2)
block((0,.012,-.083),(.127,.091,.406),'Chestnut',.021)
oval((0,0,0),[(-.156,.064,.066,.059),(-.139,.067,.067,.059),(-.084,.05,.055,.03),(.012,.051,.056),(.045,.052,.059)],['Gilt','Chestnut','Oak','Brass'],12)
for side in [-1,1]:
    block((.063*side,.028,-.043),(.022,.048,.22),'Gilt')
    for j in range(3):ball((side*.076,.03,.036-j*.071),(.007,.012,.012),'Bore',8,4)
    cord([(side*.027,.158,.057),(side*.03,.209,.081),(side*.026,.22,.038)],.012,'Brass')
block((0,.183,-.51),(.015,.021,.036),'Sun')
ball((0,.162,.055),(.038,.032,.045),'Eye')
# A small compass rose and enamel jewel on the butt, plus gold wire inlay.
lathe((0,.091,0),[(.11,.03),(.116,.042),(.136,.04),(.14,.036)],['Brass','Gilt','Sun'],24,2)
lathe((0,.091,0),[(.14,.033),(.143,.032)],'Lacquer',24,2)
for i in range(8):
    a=tau*i/8
    for side in (-1,1):
        start=len(verts)
        for t,r in [(a,.003),(a,.03 if i%2==0 else .024),(a+side*pi/5,.0078)]:
            verts.append((cos(t)*r,.091+sin(t)*r,.144))
        face((start,start+1,start+2),'Sun' if side>0 else 'Brass')
ball((0,.091,.145),(.006,.006,.003),'Ivory',10,4)
for z,r in [(-.435,.066),(-.335,.062),(-.103,.082),(-.091,.082),(.018,.087),(.031,.088)]:
    lathe((0,.091,z),[(-.004,r-.003),(-.002,r+.001),(.002,r+.001),(.004,r-.003)],'Gilt',24,2)
for s in (-1,1):
    cord([(s*.065,.019,.109),(s*.066,.014,.124),(.039*s,-.013,.126),(.018*s,-.016,.126),(s*.008,.005,.126),(s*.022,.011,.126)],.0037,'Sun',5)
    cord([(s*.053,.151,-.087),(s*.073,.128,-.072),(s*.082,.117,-.044),(s*.073,.134,-.014),(s*.052,.157,.011)],.003,'Gilt',5)
    lathe((s*.064,.032,.066),[(-.016,.013),(.016,.013)],'Brass',9,0)
    block((s*.033,.206,.039),(.021,.017,.024),'Gilt',.004)
cord([(.013,-.009,-.045),(.013,-.07,-.057),(.013,-.071,-.142),(.013,-.018,-.179)],.009,'Brass')
lathe((0,.165,.056),[(-.005,.046),(.012,.046),(.016,.038)],'Gilt',16)
ball((0,.178,.057),(.034,.024,.035),'Eye',16,8)
finish('Northstar',(-.339,.689,-.043))
group('05 • Captains tricorn')
oval(zero,[(-.071,.316,.311),(.02,.31,.294),(.143,.267,.243),(.188,.231,.202),(.204,.167,.153)],['Silk','Felt','Felt','Felt'],32)
def brim(t,a):
    crest=(.5+.5*cos(3*a))**1.25
    r=.292+t*(.054+.198*crest)
    return (sin(a)*r,-.048+t*t*(.254-.174*crest),cos(a)*r)
for i in range(5):
    for j in range(54):
        start=len(verts)
        verts.extend(brim(t/5,a*tau/54) for t,a in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)])
        face(range(start,start+4),'Felt')
for t,r,c in [(1,.016,'Gilt'),(.91,.006,'Sun')]:cord([brim(t,tau*i/54) for i in range(55)],r,c)
lathe((0,.087,-.36),[(-.014,.078),(.021,.078)],'Brass',16,2)
lathe((0,.087,-.378),[(-.012,.052),(.005,.063)],'Eye',12,2)
finish('Tricorn',(0,1.842,0))
group('06 • Jolle | Fore-and-aft rig study')
# In Unity the team uses animated cloth and rigging. This assembled study
# stays in the source file to show the relationship between the parts.
for s in (-1,1):
    copy=gun.copy()
    collection.objects.link(copy)
    copy.location=xyz((s*1.32,1.18,-.76))
    if s<0:copy.rotation_euler.z=pi
lathe((0,0,-.55),[(1.18,.122),(1.43,.144),(1.52,.113),(6.9,.079),(7.13,.052)],['Chestnut','Gilt','Oak','Sun'],16)
for y in [2.67,6.51]:
    lathe((0,y,-.55),[(-1.99,.049),(0,.074),(1.99,.049)],'Chestnut',12,0)
for side in [-1,1]:
    for z in [1.01,1.45,1.89]:
        cord([(0,6.46,-.55),(1.46*side,1.29,z)],.017,'Seam')
    cord([(0,6.71,-.55),(side*.12,1.83,-4.08)],.02,'Seam')
    for i in range(3,12):
        t=i/14
        cord([(1.46*t*side,6.46-5.17*t,-.55+t*(.55+z)) for z in [1.01,1.89]],.014,'Oak')
for i in range(20):
    for j in range(16):
        start=len(verts)
        for a,b in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]:
            x=a/10-1;t=b/16
            verts.append((x*(1.93-.18*t),2.71+t*3.74+.18*(1-t)*(1-x*x),-.59-.83*sin(pi*t)*(1-x*x)))
        face(range(start,start+4),'Lacquer' if i in (0,19) or j in (0,15) else 'Linen',True)
# Running rigging, lanterns and the helmsman's wheel in the Blender assembly.
for side in [-1,1]:
    def rail(i):return (1.55*ws[i]*side,1.30+sheer[i],7.6*zs[i])
    for strip in [(0,1,2,3,4),(9,10,11,12,13)]:
        path=[rail(i) for i in strip]
        for x,y,z in path:
            lathe((x,y,z),[(-.013,.064),(.33,.041),(.38,.063),(.413,.053)],['Chestnut','Brass','Gilt'],8)
        cord([(x,y+.334,z) for x,y,z in path],.054,'Oak',8)
        cord([(x,y+.382,z) for x,y,z in path],.017,'Gilt',6)
        cord([(x,y+.117,z) for x,y,z in path],.022,'Lacquer',6)
    p=(side*.96,1.18,3.05)
    lathe(p,[(0,.066),(1.11,.048),(1.15,.151),(1.2,.14),(1.53,.168),(1.56,.203),(1.71,.033)],['Oak','Iron','Gilt','Sun','Iron','Iron'],8)
    for i in range(4):
        t=tau*i/4
        cord([(p[0]+.14*cos(t),1.18+y,p[2]+.14*sin(t)) for y in [1.18,1.54]],.015,'Iron',5)
block((0,1.228,.45),(.94,.094,.89),'Chestnut')
for i in [-3,-2,-1,0,1,2,3]:
    for j in [-3,-2,-1,0,1,2,3]:
        block((.114*i,1.276,.45+.109*j),(.08,.013,.067),'Seam',.003)
block((0,1.582,1.413),(.22,.824,.157),'Oak')
for i in range(8):
    t=tau*i/8
    cord([(r*cos(t),2.02+r*sin(t),1.552) for r in [.083,.447]],.025,'Oak')
    ball((.439*cos(t),2.02+.439*sin(t),1.552),(.038,.038,.038),'Brass',8,4)
for r,c in [(.337,'Chestnut'),(.359,'Gilt')]:
    cord([(r*cos(tau*i/32),2.02+r*sin(tau*i/32),1.552) for i in range(33)],.026,c)
lathe((0,2.02,1.551),[(-.186,.104),(.058,.093),(.114,.077)],['Iron','Gilt'],16,2)
for z in [2.717,-3.424]:
    lathe((0,1.18,z),[(0,.264),(.3,.305),(.613,.264)],'Oak')
    for y in [.07,.293,.516]:
        lathe((0,1.18+y,z),[(-.014,.297),(.014,.297)],'Iron')
for i in range(12):
    a=tau*i/12
    start=len(verts)
    for t,r in [(a,.11),(a-.19,.28),(a,.75 if i%3==0 else .44),(a+.19,.28)]:
        x=r*cos(t); y=4.66+r*sin(t)
        z=-.648-.83*sin(pi*(y-2.71)/3.74)*(1-(x/1.84)**2)
        verts.append((x,y,z))
    face(range(start,start+4),'Lacquer')
for z,h,scale in [(-.55,7.18,.74),(3.36,3.83,.87)]:
    if z>0:lathe((0,0,z),[(1.18,.055),(h,.041)],"Chestnut",9)
    ball((0,h,z),(.078,.082,.078),'Gilt')
    for j in range(10):
        start=len(verts)
        for k,r in [(j,0),(j+1,0),(j+1,1),(j,1)]:
            v=k*.1
            verts.append((scale*(v*1.41+.034),h-.059-.71*scale*r+.067*sin(5*v),z+.142*sin(v*6)))
        face(range(start,start+4),"Silk" if j not in (0,9) else "Gilt",True)
    for i in range(8):
        start=len(verts);t=tau*i/8
        for a,r in [(t,0),(t-.41,.12),(t,.29 if i%2==0 else .19),(t+.41,.12)]:
            x=.67+r*cos(a)
            verts.append((x*scale,h-.4*scale+r*sin(a)*scale,z+.14*sin(x*4.25)-.05))
        face(range(start,start+4),'Linen')
finish('StudyRig',(0,0,20))
for o in collection.objects:
    if o!=gun and o.name.startswith('Tidecaller'):o.location.y-=20


# Export mesh-local parts before adding Blender-only rig controls and cameras.
for obj in collection.objects:obj.hide_render=True
bpy.ops.export_scene.gltf(use_renderable=True,filepath=str(root/'assets/captain/archipelago.glb'),export_format='GLB',export_yup=True,export_normals=True,export_materials='EXPORT')
for obj in collection.objects:obj.hide_render=False

group("07 • Captain | Pose controls")
bpy.context.view_layer.update()
data=bpy.data.armatures.new('MarinerRig')
rig=bpy.data.objects.new('MarinerRig',data)
collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
labels=['Pelvis','Chest','Head','UpperArm.R','Forearm.R','UpperArm.L','Forearm.L','Thigh.R','Boot.R','Thigh.L','Boot.L','Eyes','Tricorn','Northstar']
parents=[-1,0,1,1,3,1,5,0,7,0,9,2,2,4]
origins=rests+[(0,1.842,0),(-.339,.689,-.043)]
tails=[1,2,12,4,13,6,None,8,None,10,None,None,None,None]
bones=[]
for i,label in enumerate(labels):
    bone=data.edit_bones.new(label)
    bone.head=xyz(origins[i])
    if tails[i] is not None:bone.tail=xyz(origins[tails[i]])
    else:
        delta={6:(0,-.267,-.043),8:(0,-.35,-.118),10:(0,-.35,-.118),11:(0,.06,0),12:(0,.21,0),13:(0,.075,-.48)}[i]
        bone.tail=bone.head+Vector(xyz(delta))
    if parents[i]>=0:bone.parent=bones[parents[i]]
    bones.append(bone)
bpy.ops.object.mode_set(mode='OBJECT')
rig.select_set(False)
data.display_type='STICK'
rig.show_in_front=False
rig.hide_render=True
bpy.context.view_layer.update()
for i,label in enumerate(labels):
    obj=bpy.data.objects['Mariner%02d'%i if i<12 else label]
    before=obj.matrix_world.copy()
    obj.parent=rig
    obj.parent_type='BONE'
    obj.parent_bone=label
    obj.matrix_world=before
bpy.context.view_layer.update()
for i,label in enumerate(labels):
    obj=bpy.data.objects['Mariner%02d'%i if i<12 else label]
    assert (obj.matrix_world.translation-Vector(xyz(origins[i]))).length<.001,label

# Blender counterparts for the costume layers added at runtime by Unity.
group("07b • Captain | Dress uniform")
def prop(name,bone):
    obj=finish(name)
    obj.parent=rig
    obj.parent_type='BONE'
    obj.parent_bone=bone
    obj.matrix_world=rig.matrix_world.copy()
    return obj
for s in (-1,1):
    cord([(s*.046,1.708,-.218),(s*.122,1.736,-.211),(s*.175,1.719,-.179)],.012,'Hair',7)
    if s<0:cord([(s*.279+.041*cos(i*tau/16),1.526+.062*sin(i*tau/16),-.031) for i in range(17)],.009,'Gilt',8)
prop("Look","Head")
for s in (-1,1):
    x=s*.357
    oval((x,1.3,0),[(-.019,.148,.165),(.008,.165,.173),(.039,.145,.151),(.045,.126,.136)],["Brass","Gilt","Sun"],20)
    for j in range(10):
        t=-1.52+j*.335
        a=(x+s*.161*cos(t),1.317,.169*sin(t))
        cord([a,(a[0]+s*.013,1.214,a[2])],.011,"Gilt",6)
    prop("Epaulette"+str(s),"UpperArm.R" if s<0 else "UpperArm.L")
oval((0,.776,0),[(-.028,.324,.231),(.012,.342,.235),(.039,.325,.226)],['Silk','Silk'],28)
block((.303,.841,-.077),(.134,.186,.253),'Chestnut')
block((.352,.868,-.077),(.052,.109,.274),'Oak')
ball((.384,.841,-.077),(.014,.028,.028),'Gilt')
prop("Sash","Pelvis")
base=Vector((.203,1.929,.025))
axis=Vector((.43,.9,0))
for i in range(14):
    t=(i+1)/15
    p=base+axis*t*.59
    r=.085*sin(pi*t)**.63
    for s in (-1,1):
        a=p+axis*.029
        b=p-axis*.025
        u=Vector((.9,-.43,0))*s
        start=len(verts)
        verts.extend([tuple(a),tuple(a+u*r+axis*.066),tuple(b+u*r*.87+axis*.081),tuple(b)])
        face(range(start,start+4),'Silk' if i%3!=1 else 'Copper')
cord([tuple(base),tuple(base+axis*.61)],.008,'Sun')
prop("Plume","Tricorn")
# Independent linked copy for the object inspection camera.
study=bpy.data.objects['Northstar'].copy()
study.parent=None
study.name='Northstar · closeup'
study.location=(-4,-2,1)
study.rotation_euler=(0,0,0)
collection.objects.link(study)
# Keep spare hulls in the modelling area and outside the Jolle portrait.
for k in range(1,6):bpy.data.objects['Carvel%d'%k].location.x+=17
# Soft grain and fabric relief in Blender. Unity supplies its own surface maps.
for k,m in mats.items():
    if k in ('Bore','Eye','Ivory','Lip','Skin','Hair'):continue
    nodes=m.node_tree.nodes;links=m.node_tree.links
    bs=nodes.get('Principled BSDF')
    wood=k in ('Oak','Teak','Honey','Chestnut','Seam')
    noise=nodes.new("ShaderNodeTexNoise")
    noise.inputs['Scale'].default_value=34 if wood else 176
    noise.inputs['Detail'].default_value=3.5
    noise.inputs['Roughness'].default_value=.67
    noise.location=(-675,295)
    coords=nodes.new('ShaderNodeTexCoord');coords.location=(-1160,275)
    scale=nodes.new('ShaderNodeVectorMath')
    scale.operation='MULTIPLY';scale.location=(-922,275)
    scale.inputs[1].default_value=(.24,2.4,1.4) if wood else (1,1,1)
    links.new(coords.outputs['Object'],scale.inputs[0])
    links.new(scale.outputs[0],noise.inputs[0])
    ramp=nodes.new('ShaderNodeValToRGB');ramp.location=(-415,382)
    color=bs.inputs['Base Color'].default_value[:3]
    ramp.color_ramp.elements[0].color=tuple(v*(.49 if wood else .76) for v in color)+(1,)
    ramp.color_ramp.elements[1].color=tuple(v*1.19 for v in color)+(1,)
    links.new(noise.outputs['Fac'],ramp.inputs[0])
    links.new(ramp.outputs[0],bs.inputs['Base Color'])
    bump=nodes.new('ShaderNodeBump');bump.location=(-190,-43)
    bump.inputs['Strength'].default_value=.34 if wood else .13
    bump.inputs['Distance'].default_value=.004 if wood else .002
    links.new(noise.outputs['Fac'],bump.inputs['Height'])
    links.new(bump.outputs['Normal'],bs.inputs['Normal'])
# Reusable studio lights and named cameras for inspecting all four builds.
group('08 • Studio')
scene=bpy.context.scene
scene.world=bpy.data.worlds.new("Sky")
scene.world.color=(.07,.136,.185)
if not scene.world.node_tree:scene.world.use_nodes=True
bg=scene.world.node_tree.nodes.get('Background')
bg.inputs[0].default_value=(.084,.166,.228,1)
bg.inputs[1].default_value=.65
def look_at(obj,pt):
    obj.rotation_euler=(Vector(pt)-obj.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,eye,center,power,size,rgb):
    light=bpy.data.lights.new(name,'AREA')
    light.energy=power
    light.shape='DISK'
    light.size=size
    light.color=rgb
    obj=bpy.data.objects.new(name,light);collection.objects.link(obj)
    obj.location=eye;look_at(obj,center)
def camera(name,eye,center,focal):
    cam=bpy.data.cameras.new(name)
    cam.lens=focal;cam.display_size=.16
    obj=bpy.data.objects.new(name,cam);collection.objects.link(obj)
    obj.location=eye;look_at(obj,center)
    return obj
lamp('Northstar key',(-4.4,.1,3.1),(-4,-2,1),108,1.5,(1,.91,.76))
lamp('Key',(-3,4,5),(0,0,1),480,4,(1,.82,.62))
lamp('Fill',(5,2,3),(1.5,0,1),290,3,(.6,.81,1))
lamp('Rim',(1,-2,4),(1,0,1),630,3,(1,.83,.66))
lamp('Deck light',(-5,-15,10),(0,-20,2),2900,7,(1,.85,.67))
lamp('Sail rim',(4,-24,8),(0,-20,2),2300,8,(.48,.78,1))
camera('Bordkanone',(5.1,2.37,1.16),(3.1,0,.33),69)
camera('Jolle',(-9,-8,6),(0,-20,3),39)
camera('Nordstern',(-5.18,-.98,1.419),(-4,-1.79,1.034),69)
scene.camera=camera('Kapitän',(-1.7,5.25,2.15),(0,0,1.09),58)
scene.camera.data.clip_end=10
scene.render.engine='CYCLES' 
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.resolution_x=1440;scene.render.resolution_y=1080
scene.render.resolution_percentage=100
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        view=area.spaces.active
        view.shading.color_type='MATERIAL'
        view.shading.show_cavity=True
        view.overlay.show_extras=False
        view.overlay.show_relationship_lines=False
        view.overlay.show_bones=False
        view.region_3d.view_distance=5.9
        view.region_3d.view_location=(1.,0.,1.02)
        view.region_3d.view_rotation=(Vector((1,0,1.02))-Vector((-1,7,2.9))).to_track_quat('-Z','Y')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'tools/archipelago.blend'),compress=True)
print("ARCHIPELAGO STUDIO",len(bpy.data.meshes),"meshes",len(data.bones),"bones",len(bpy.data.cameras),"cameras")
