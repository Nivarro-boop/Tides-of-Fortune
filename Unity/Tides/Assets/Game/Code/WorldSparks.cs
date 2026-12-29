#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class WorldSparks : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var PALETTE=D("splash",A("c4fff9","47cede"),"blast",A("ffdb63","ea6928"),"smoke",A("b1b8b2","cbc6ae"),"strike",A("ffe5a0","ffb74c"),"wood",A("743825","c17d3d"),"heal",A("63dfaf","baff93"),"block",A("b1def5","ffffff"),"treasure",A("ffdc60","f6a22b"),"gather",A("add583","f7ce75"),"sink",A("4f3932","ffb847"),"slash",A("ffecb3","bfcfca"),"hurt",A("ffb559","f78d39"));
	public Var pool=A();
	public Var cursor=0;
	public Var grade=2;
	public Var mat;
	public Var fragment;
	public Var floating=A();

	public WorldSparks()
	{
	}
	public static WorldSparks New()=>new WorldSparks();

	public Var setup(Var q)
	{
		q=toint(q);
		grade=q;
		Var f=(Var)ArtForge.New();
		f.ball(Vector3.ZERO,Vector3.ONE,Color.WHITE,5,3);
		mat=ArtForge.matte(true);
		mat.vertex_color_use_as_albedo=true;
		fragment=f.mesh(mat);
		for(long _i=0,_ie=28;_i<_ie;_i++){
			Var i=_i;
			Var mm=(Var)new MultiMesh();
			mm.transform_format=MultiMesh.TRANSFORM_3D;
			mm.use_colors=true;
			mm.mesh_=fragment;
			mm.instance_count=28;
			Var m=(Var)new MultiMeshInstance3D();
			m.multimesh=mm;
			m.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			m.layers=4;
			m.visible=false;
			add_child(m);
			pool.append(D("obj",m,"mm",mm,"remaining",0.0,"duration",0.0,"count",0,"kind","","particles",A()));
		}
		return default;
	}

	public Var add(Var fx)
	{
		Var kind=fx[0];
		if(!T(PALETTE.has(kind)))return default;
		Var p=SimBook.vec(fx[1],fx[2]);
		Var amount=fx[3];
		if(In(kind,A("wood","hurt","strike"))&&amount>0){
			floating.append(A(p,0.94,"-"+str(toint(amount)),kind=="hurt"));
			if(floating.size()>24)floating.pop_front();
		}
		Var slot=pool[cursor];
		cursor=(cursor+1)%pool.size();
		slot.remaining=(In(kind,A("treasure","sink","splash","smoke"))?((Var)0.74):(kind=="slash"?((Var)0.23):((Var)0.41)));
		slot.duration=slot.remaining;
		{Var t1_=slot.obj;t1_.position_=p;slot.obj=t1_;}
		{Var t2_=slot.obj;t2_.visible=true;}
		slot.kind=kind;
		Var n=(In(kind,A("blast","treasure","sink","splash","slash"))?(8+grade*4):5+grade*2);
		slot.count_=n;
		{Var t3_=slot.mm;t3_.visible_instance_count=n;}
		slot.particles.clear();
		foreach(Var i in Iter(n)){
			Var angle=TAU*i/n;
			Var v=Vec3(cos(angle),randf_range(0.2,1.25),sin(angle));
			Var velocity=randf_range(1.36,4.44);
			Var scale0=randf_range(0.049,0.146);
			Var gravity=6.0;
			if(kind=="slash"){
				v=SimBook.vec(SimBook.fwd(amount-1.09+2.18*i/n),0.23-0.48*i/n);
				velocity=1.72;
				scale0=0.08;
				gravity=0.0;
			}
			else if(In(kind,A("heal","treasure","gather"))){
				v.y=randf_range(1.2,2.06);
				velocity=randf_range(0.55,2.27);
				gravity=2.24;
			}
			else if(In(kind,A("smoke","sink"))){
				scale0*=2.38;
				v.y*=1.22;
				gravity=1.4;
			}
			slot.particles.append(A(v*velocity,scale0,gravity));
			slot.mm.set_instance_color(i,Col(PALETTE[kind][i%2]));
			slot.mm.set_instance_transform(i,Xform(Basis.IDENTITY.scaled(Vector3.ONE*0.02),Vector3.ZERO));
		}
		return default;
	}

	public Var animate(Var dt)
	{
		dt=tofloat(dt);
		for(long _i=L(floating.size()-1),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			{Var t4_=floating[i];t4_[1]-=dt;}
			if(floating[i][1]<=0.0)floating.remove_at(i);
		}
		foreach(Var _slot in Iter(pool)){
			Var slot=_slot;
			if(slot.remaining<=0)continue;
			slot.remaining-=dt;
			if(slot.remaining<=0){
				{Var t5_=slot.obj;t5_.visible=false;}
				continue;
			}
			Var t=slot.duration-slot.remaining;
			Var ratio=slot.remaining/slot.duration;
			foreach(Var i2 in Iter(slot.count_)){
				Var entry=slot.particles[i2];
				Var pos=entry[0]*t-Vector3.UP*entry[2]*t*t*0.7;
				if(slot.kind=="slash")pos=entry[0]*(0.807+0.34*t);
				Var scale_fac=entry[1]*pow(ratio,0.65);
				Var size=Vec3(1.33,0.67,1)*scale_fac;
				slot.mm.set_instance_transform(i2,Xform(Frame3(Vector3.UP,t*5.31+i2).scaled(size),pos));
			}
		}
		return default;
	}
}
}
