#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class WorldChunk : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var UP=Vector3.UP;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var BK=Vector3.BACK;
	// Instances per model and cell, already packed for the multimesh. Cells let the renderer drop far undergrowth.
	public const double CELL=26.0;
	public Var island=D();
	public Var quality=0;
	public Var lod=0;
	public Var task=-1;
	public Var ground=A();
	public Var structures=A();
	public Var scatter=D();
	public Var sites=A();
	public Var rng=(Var)new RandomNumberGenerator();
	public Var done=false;
	// Shares of the ground surfaces at the last painted point: grass, rock, cobbles, trodden earth. The rest is sand.
	public Var cover;

	public WorldChunk()
	{
		cover=A(0.0,0.0,0.0,0.0);
	}
	public static WorldChunk New(Var p0,Var p1,Var p2){var o=new WorldChunk();o._init(p0,p1,p2);return o;}

	public Var _init(Var isle,Var tier,Var q)
	{
		tier=toint(tier);q=toint(q);
		island=isle;
		lod=toint(tier);
		quality=toint(q);
		rng.seed=isle.id*13579+1278;
		return default;
	}

	public Var build()
	{
		ground=terrain();
		structures=((Var)ArtHarbor.New()).make(island,lod);
		// Plain props share one multimesh per model. Houses keep their own nodes because of their colours.
		foreach(Var entry in Iter(structures[5])){
			if(entry.size()==2&&!In(entry[0],ArtBiomes.LARGE))put(entry[0],entry[1]);
		}
		arrange();
		done=true;
		return default;
	}

	public Var _paint(Var x,Var z,Var h,Var grain)
	{
		x=tofloat(x);z=tofloat(z);h=tofloat(h);grain=tofloat(grain);
		Var k=island.kind;
		Var lava=k==3;
		cover=A(0.0,0.0,0.0,0.0);
		Var sand=ArtBiomes.SHORES[island.region_].lightened(grain*0.06);
		if(T(lava))sand=Col("5d4a44").lerp(Col("7d6354"),grain*0.64);
		if(h<0.24){
			// Wet sand first, then the dim floor of the lagoon.
			Var floor_col=sand.lerp(Col("8f9a7c"),smoothstep(-1.2,-4.5,h));
			cover[1]=smoothstep(0.62,0.8,grain)*smoothstep(-2.0,-4.0,h)*0.6;
			return floor_col;
		}
		Var intensity=sin(x*0.31+sin(z*0.43))*0.5+cos(z*0.4+x*0.2)*0.46;
		Var limit=1.28+intensity*0.44+grain*0.18;
		if(T(island.landmark)&&minf(absf(x),absf(z))<2.1+grain*0.48&&maxf(absf(x),absf(z))<41){
			cover[2]=1.0;
			return Col("a39880");
		}
		if(k==0){
			limit=1.24;
			Var street=minf(absf(x+sin(z*0.31)*0.5),absf(z-island.r*0.44+sin(x*0.47)*0.46));
			if(z<(-island.r*0.3))street+=(-z-island.r*0.3)*0.7;
			if(z>island.r*0.44)street=minf(street,absf(x)*0.8);
			if(absf(x)>island.r*0.62)street+=absf(x)-island.r*0.62;
			cover[2]=smoothstep(3.1+grain*0.5,2.2,street);
			Var lane=street+0.6;
			if(absf(x)>5.0&&Vec2(x,z).length()<island.r*0.87)lane=minf(lane,minf(absf(fposmod(x,7.65)-3.825),absf(fposmod(z-1.5,7.6)-3.8))+1.16);
			cover[3]=smoothstep(3.6+grain,2.0+grain*0.6,lane)*(1.0-cover[2]);
		}
		else{
			// Festgetretene Erde auf dem Dorfplatz, vor den Türen und auf dem Pfad zum Strand.
			Var hub=Vec2(x,z)-(island.plaza-island.p);
			Var far=hub.length();
			if(far<27.0){
				Var trodden=smoothstep(8.6+grain*1.5,6.2,far);
				Var @out=((island.plaza-island.p)).normalized();
				if(hub.dot(@out)>0.0)trodden=maxf(trodden,smoothstep(1.9+grain*0.5,1.0,absf(hub.cross(@out)+sin(far*0.35)*0.5)));
				cover[3]=trodden;
			}
		}
		if(T(lava))cover[1]=clampf(0.25+intensity*0.4+(h-1.2)*0.12,0.0,0.85);
		Var free_=1.0-cover[2]-cover[3];
		Var lawn=smoothstep(limit-0.12,limit+0.42+grain*0.25,h);
		cover[0]=lawn*free_*(1.0-cover[1]);
		Var grass=ArtBiomes.GRASS[island.region_].lerp(Col("8b9a55"),clampf(0.3+intensity*0.28+(grain-0.5)*0.3,0,0.8));
		if(k==2)grass=grass.lerp(Col("55773a"),0.4);
		if(T(lava))grass=grass.lerp(Col("5b5145"),0.6);
		Var head=6.9+intensity*1.14+maxf(0.0,island.r-52)*0.18;
		if(In(k,A(3,5)))head=4.35+0.86*intensity+maxf(0.0,island.r-52)*0.112;
		Var stone=smoothstep(head-0.7,head+0.9,h);
		Var cliff=((!T(lava)?ArtBiomes.COLORS[island.region_]:Col("423d42"))).lerp((!T(lava)?Col("8d8474"):Col("5a5256")),grain*0.7);
		if(T(lava)&&h>10.9)cliff=cliff.lerp(Col("4a2f30"),0.5);
		cover[1]=maxf(cover[1],stone);
		cover[0]*=1.0-stone;
		Var bare=maxf(0.0,1.0-cover[0]-cover[1]-cover[2]-cover[3]);
		Var mixed=sand*bare+grass*cover[0]+cliff*cover[1]+Col("9d9280")*cover[2]+Col("a58c69")*cover[3];
		mixed.a=1.0;
		return mixed;
	}

	// Smooth indexed height field. UV and UV2 carry the surface shares for Shaders/shore.shader.
	public Var terrain()
	{
		Var a=island;
		Var extent=a.r*1.31+(lod==0?((Var)27.0):((Var)9.0));
		Var unit=(lod==0?A(1.9,1.5,1.2,1.0)[quality]:(lod==1?((Var)3.2):((Var)5.6)));
		// Mehr als 1,6 m je Zelle lassen Figuren auf großen Inseln sichtbar schweben oder einsinken.
		Var resolution=mini(ceili(extent*2.0/unit),A((T(a.landmark)?((Var)420):((Var)440)),120,60)[lod]);
		Var step=extent*2.0/resolution;
		Var wide=resolution+1;
		Var verts=Pack3();
		Var colors=PackC();
		Var first=Pack2();
		Var second=Pack2();
		Var index=PackI();
		Var normals=Pack3();
		verts.resize(wide*wide);
		colors.resize(wide*wide);
		first.resize(wide*wide);
		second.resize(wide*wide);
		normals.resize(wide*wide);
		foreach(Var j in Iter(wide)){
			foreach(Var i in Iter(wide)){
				Var x=-extent+i*step+rng.randf_range(-0.2,0.2)*step;
				Var z=-extent+j*step+rng.randf_range(-0.2,0.2)*step;
				Var rel=Vec2(x,z);
				Var y=SimChart.land(a,a.p+rel);
				if(y<(-5.9))y-=smoothstep(a.r+11,a.r+31,rel.length())*8;
				if(In(i,A(0,resolution))||In(j,A(0,resolution)))y=-14.0;
				Var at=j*wide+i;
				verts[at]=Vec3(x,y,z);
				colors[at]=_paint(x,z,y,rng.randf());
				first[at]=Vec2(cover[0],cover[1]);
				second[at]=Vec2(cover[2],cover[3]);
			}
		}
		foreach(Var j2 in Iter(resolution)){
			foreach(Var i2 in Iter(resolution)){
				Var p=j2*wide+i2;
				Var q=p+1;
				Var s=p+wide;
				Var r=s+1;
				if(verts[p].y<(-13)&&verts[q].y<(-13)&&verts[r].y<(-13)&&verts[s].y<(-13))continue;
				Var order=(absf(verts[p].y-verts[r].y)<absf(verts[q].y-verts[s].y)?A(p,q,r,p,r,s):A(p,q,s,q,r,s));
				foreach(Var k in Iter(A(0,3))){
					Var u=order[k];
					Var v=order[k+1];
					Var w=order[k+2];
					Var n=((verts[w]-verts[u])).cross(verts[v]-verts[u]);
					normals[u]+=n;
					normals[v]+=n;
					normals[w]+=n;
					index.append(u);
					index.append(v);
					index.append(w);
				}
			}
		}
		foreach(Var i3 in Iter(normals.size()))normals[i3]=(normals[i3].length_squared()>0.0?normals[i3].normalized():UP);
		Var arr=A();
		arr.resize(Mesh.ARRAY_MAX);
		arr[Mesh.ARRAY_VERTEX]=verts;
		arr[Mesh.ARRAY_NORMAL]=normals;
		arr[Mesh.ARRAY_COLOR]=colors;
		arr[Mesh.ARRAY_TEX_UV]=first;
		arr[Mesh.ARRAY_TEX_UV2]=second;
		arr[Mesh.ARRAY_INDEX]=index;
		return arr;
	}

	public Var add_prop(Var key,Var p,Var s,Var yaw)
	{
		s=tofloat(s);yaw=tofloat(yaw);
		put(key,Xform(Frame3(UP,yaw).scaled(Vector3.ONE*s),p));
		return default;
	}

	public Var put(Var key,Var t)
	{
		Var cell=(lod==0?Vec2i(floori(t.origin_.x/CELL),floori(t.origin_.z/CELL)):Vector2i.ZERO);
		Var id=A(key,cell);
		if(!T(scatter.has(id)))scatter[id]=PackF();
		Var b=t.basis;
		scatter[id].append_array(A(b.x.x,b.y.x,b.z.x,t.origin_.x,b.x.y,b.y.y,b.z.y,t.origin_.y,b.x.z,b.y.z,b.z.z,t.origin_.z));
		return default;
	}

	public Var arrange()
	{
		Var a=island;
		Var id=a.id;
		foreach(Var i in Iter(a.props.size())){
			Var entry=a.props[i];
			Var code=entry[0];
			if(lod==2&&(!In(code,A(0,3))||(i%2==1&&code!=3)))continue;
			if(lod==1&&code==2)continue;
			Var loc=entry[1]-a.p;
			Var p=SimBook.vec(loc,SimChart.land(a,entry[1])-0.058);
			Var key="";
			{
				Var t1_=code;
				if(t1_==0){
					key=(i%2==0?((Var)"palm"):((Var)"palm2"));
					if(i%6!=1&&!In(a.region_,A(1,4,7)))key=ArtBiomes.TREES[a.region_];
				}
				else if(t1_==1)key=(a.kind==3?((Var)"basalt"):(i%2==0?((Var)"rock"):((Var)"rock2")));
				else if(t1_==2)key=A("orchid","bush","broadleaf","fern")[i%4];
				else if(t1_==3){
					key="spire"+str(a.region_);
					p.y-=entry[2]*0.341;
				}
			}
			add_prop(key,p,entry[2],entry[3]);
			if(lod==0&&In(code,A(0,3))){
				Var count=(code==3?((Var)4):((Var)3));
				foreach(Var j in Iter(count)){
					Var posi=entry[1]+Vector2.RIGHT.rotated(j*2.39+entry[3])*entry[2]*(0.68+0.59*rng.randf());
					Var h=SimChart.land(a,posi);
					if(h<0.17)continue;
					Var label=A("fern","broadleaf","bush","orchid","rock2")[rng.randi()%5];
					if(In(a.region_,A(2,6)))label=(j!=1?((Var)"rock2"):((Var)"grass"));
					add_prop(label,SimBook.vec(posi-a.p,h-0.086),rng.randf_range(0.436,1.136),rng.randf()*TAU);
				}
			}
		}
		if(lod>0)return default;
		foreach(Var i2 in Iter(a.nodes_.size())){
			Var n=a.nodes_[i2];
			Var p2=SimBook.vec(n[1]-a.p,SimChart.land(a,n[1]));
			if(n[0]==5)continue;
			Var key2=A("wood","ore","sisal","coconut","pearl","","chest","chest")[n[0]];
			sites.append(A(id*100+i2,key2,p2,(key2!="chest"?rng.randf()*TAU:((Var)(-0.18)))));
		}
		Var count2=roundi(a.r*A(1.8,4.7,6.6,8.0)[quality]);
		foreach(Var i3 in Iter(count2)){
			Var pos=Vector2.RIGHT.rotated(rng.randf()*TAU)*sqrt(rng.randf())*a.r*1.28;
			Var h2=SimChart.land(a,a.p+pos);
			Var p3=SimBook.vec(pos,h2-0.034);
			if(h2>1.31&&h2<6.45){
				if(a.kind==0&&(absf(pos.x)<3.54||absf(pos.y-a.r*0.44)<3))continue;
				Var yard=a.p+pos-a.plaza;
				if(absf(yard.x)<15.0&&absf(yard.y)<15.0&&(yard.length()<7.4||T(a.homes.any(Lam(_q23=>{Var home=Arg(_q23,0);return (Var)(home[0].distance_squared_to(a.p+pos)<8.0);}))))){
					continue;
				}
				add_prop("grass",p3,rng.randf_range(0.51,1.44),rng.randf()*TAU);
				if(i3%6==0)add_prop("orchid",p3,rng.randf_range(0.41,0.74),rng.randf()*TAU);
			}
			else if(h2<(-1.38)&&h2>(-5.9)&&i3%3==0)add_prop("coral",p3,rng.randf_range(0.61,1.09),rng.randf()*TAU);
			else if(h2>0.1&&h2<1.36&&i3%2==0)add_prop((T(i3%6)?((Var)"rock2"):((Var)"drift")),p3,rng.randf_range(0.24,0.66),rng.randf()*TAU);
		}
		for(long _i4=0,_i4e=16;_i4<_i4e;_i4++){
			Var i4=_i4;
			Var p4=a.wreck+Vector2.RIGHT.rotated(i4*2.449)*rng.randf_range(3,10);
			Var pt=SimBook.vec(p4-a.p,SimChart.land(a,p4)-0.07);
			add_prop(A("rock","coral_tree","coral","coral_tree")[i4%4],pt,rng.randf_range(0.67,1.38),rng.randf()*TAU);
		}
		return default;
	}
}
}
