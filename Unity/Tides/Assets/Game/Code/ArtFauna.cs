#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtFauna : RefCounted
{
	public static readonly Var Z=Vector3.ZERO;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var UP=Vector3.UP;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var DARK=Col("213344");
	public static readonly Var INK=Col("152335");
	public static readonly Var HORN=Col("f7de99");
	public static readonly Var JADE=Col("147078");
	public static readonly Var RED=Col("e25130");
	public static readonly Var CYAN=Col("51ddcf");
	public static readonly Var EYE=Col("ffd151");
	// Weltboss auf See: Mantel mit großen Augen und acht Tentakeln aus Gliederketten.
	public static readonly Var KRAKEN_SKIN=Col("8a3157");
	public static readonly Var KRAKEN_BELLY=Col("e3858a");
	public static readonly Var KRAKEN_SPOT=Col("5a1c43");
	public const long ARMS=8;
	public const long JOINTS=6;
	// Landboss: wandelnder Ruinenkoloss aus Stein mit leuchtenden Runen.
	public static readonly Var STONE=Col("928b7b");
	public static readonly Var SLATE=Col("635d54");
	public static readonly Var MOSS=Col("5f8a45");
	public static readonly Var RUNE=Col("5ff2e0");

	public ArtFauna()
	{
	}
	public static ArtFauna New()=>new ArtFauna();

	public static Var cached(Var studio,Var key,Var make)=>cached(studio,key,make,((Var)false));
	public static Var cached(Var studio,Var key,Var make,Var lit)
	{
		lit=tobool(lit);
		if(!T(studio.cache.has(key))){
			Var m=(Var)ArtForge.New();
			make.call(m);
			{Var t1_=studio.cache;t1_[key]=m.mesh((T(lit)?studio.unlit:studio.wood));}
		}
		return studio.cache[key];
	}

	public static Var crab(Var parent,Var studio)
	{
		Var root=(Var)new Node3D();
		parent.add_child(root);
		Var shell=cached(studio,"crab",Lam(_q3=>{Var m=Arg(_q3,0);
			m.ball(UP*0.49,Vec3(0.65,0.42,0.54),RED,10,5);
			m.ball(UP*0.37,Vec3(0.61,0.23,0.49),Col("ffb762"),9,4);
			foreach(Var s in Iter(A(-1,1))){
				for(long _i=0,_ie=4;_i<_ie;_i++){
					Var i=_i;
					Var p=Vec3(0.75*s,0.41,i*0.25-0.31);
					Var end=p+Vec3(s*0.29,-0.394,(i-1)*0.32);
					m.tube(UP*0.4,p,0.107,0.112,Col("d9462d"),6);
					m.tube(p,end,0.118,0.018,RED,6);
				}
				Var q=Vec3(s*0.21,0.86,-0.313);
				m.tube(q-UP*0.27,q,0.053,0.053,DARK,5);
				m.ball(q,Vector3.ONE*0.12,Col("ffedcb"),7,4);
				m.ball(q-BK*0.091,Vector3.ONE*0.063,INK,7,4);
			}
			for(long _i2=0,_i2e=5;_i2<_i2e;_i2++){
				Var i2=_i2;
				Var p2=Vec3(0.51*sin(i2*1.1),0.76,0.2*cos(i2*1.1));
				m.tube(p2-UP*0.24,p2+UP*0.21,0.12,0,Col("ff8a45"),5);
			}
			return default;}));
		ArtForge.render(root,shell,"Carapace");
		Var claw=cached(studio,"claws",Lam(_q15=>{Var m2=Arg(_q15,0);
			foreach(Var s2 in Iter(A(-1,1))){
				Var p3=Vec3(s2*0.672,0.071,-0.53);
				m2.tube(Z,p3,0.082,0.115,RED,7);
				m2.ball(p3,Vec3(0.28,0.28,0.26),RED,8,4);
				m2.tube(p3+UP*0.117,p3+Vec3(-0.2*s2,0.17,-0.405),0.163,0.02,Col("f88636"),6);
				m2.tube(p3-UP*0.09,p3+Vec3(0.15*s2,-0.17,-0.394),0.157,0.01,Col("ef6334"),6);
			}
			return default;}));
		Var claws=ArtForge.render(root,claw,"Claws");
		claws.position_=Vec3(0,0.53,-0.19);
		return root;
	}

	public static Var leviathan(Var parent,Var studio)
	{
		Var root=(Var)new Node3D();
		parent.add_child(root);
		Var head=cached(studio,"wyrm",Lam(_q3=>{Var m=Arg(_q3,0);
			m.ball(Z,Vec3(1.69,1.56,2.01),JADE,11,6);
			m.ball(Vec3(0,-0.25,-1.47),Vec3(1.32,0.77,1.35),Col("238585"),9,5);
			m.ball(Vec3(0,-0.64,-1.58),Vec3(1.34,0.43,1.22),INK,10,5);
			for(long _i=-4,_ie=5;_i<_ie;_i++){
				Var i=_i;
				Var p=Vec3(i*0.291,-0.42,-2.61+0.065*i*i);
				m.tube(p,p-UP*(T(i%2)?((Var)0.47):((Var)0.67)),0.16,0,HORN,5);
			}
			foreach(Var s in Iter(A(-1,1))){
				Var e=Vec3(1.16*s,0.33,-1.39);
				m.ball(e,Vec3(0.42,0.39,0.43),INK,9,5);
				m.ball(e+Vec3(0.13*s,0,-0.121),Vec3(0.357,0.32,0.367),EYE,9,5);
				m.ball(e+Vec3(0.23*s,0.01,-0.43),Vec3(0.097,0.253,0.094),INK,7,4);
				m.beam(e+Vec3(-0.51*s,0.156,-0.37),e+Vec3(0.55*s,0.68,0.05),0.273,DARK);
				Var horn=Vec3(1.36*s,1.88,1.17);
				m.tube(Vec3(0.711*s,0.69,0.07),horn,0.528,0.27,HORN,8);
				m.tube(horn,horn+Vec3(0.56*s,0.98,1.22),0.294,0.0,Col("fdbe66"),7);
				for(long _j=0,_je=4;_j<_je;_j++){
					Var j=_j;
					Var p2=Vec3(1.16*s,0.42-j*0.34,0.05);
					m.tri(p2+UP*0.38,p2-UP*0.377,p2+Vec3(1.76*s,0.436-j*0.38,1.5),Col("27b8a8"));
					m.tube(p2,p2+Vec3(1.76*s,0.436-j*0.38,1.5),0.15,0,HORN,6);
				}
				m.ball(Vec3(0.53*s,0.32,-2.36),Vec3(0.171,0.11,0.232),DARK,7,4);
			}
			m.tube(UP*0.9,UP*2.35+BK*0.35,0.38,0,CYAN,7);
			return default;}));
		Var crown=ArtForge.render(root,head,"Crown");
		Var lower=cached(studio,"jaw",Lam(_q16=>{Var m2=Arg(_q16,0);
			m2.ball(Vec3(0,0,-0.94),Vec3(1.23,0.34,1.48),Col("8ac9a5"),10,5);
			for(long _i2=-3,_i2e=4;_i2<_i2e;_i2++){
				Var i2=_i2;
				Var p3=Vec3(i2*0.332,0.033,-2.31+i2*i2*0.075);
				m2.tube(p3,p3+UP*0.38,0.102,0,HORN,5);
			}
			return default;}));
		Var jaw=ArtForge.render(crown,lower,"Jaw");
		jaw.position_=Vec3(0,-1.08,-0.21);
		Var scale_mesh=cached(studio,"scales",Lam(_q23=>{Var m3=Arg(_q23,0);
			m3.ball(Z,Vec3(1.39,1.42,1.38),Col("156469"),10,5);
			m3.tube(UP*0.92,UP*2.49+BK*0.71,0.384,0.0,CYAN,6);
			foreach(Var s2 in Iter(A(-1,1))){
				m3.ball(Vec3(0.9*s2,0.32,0),Vec3(0.47,0.93,0.92),JADE,7,4);
				m3.tube(Vec3(s2*1.19,0.53,0),Vec3(s2*1.93,0.7,0.36),0.212,0,HORN,5);
			}
			return default;}));
		for(long _i3=0,_i3e=11;_i3<_i3e;_i3++){
			Var i3=_i3;
			ArtForge.render(root,scale_mesh,"Spine"+str(i3));
		}
		return root;
	}

	public static Var pose_wyrm(Var root,Var t,Var action)
	{
		t=tofloat(t);action=tofloat(action);
		Var strike=sin(clampf(action*1.82,0,1)*PI);
		Var head=root.get_child(0);
		head.position_=Vec3(0.37*sin(1.38*t),3.12+0.57*sin(2.4*t)-strike,-0.48-1.42*strike);
		{Var t2_=head.rotation;t2_.z=0.15*sin(t*1.17);head.rotation=t2_;}
		{Var t3_=head.rotation;t3_.x=0.053*sin(t*2.61)-0.25*strike;head.rotation=t3_;}
		{Var t5_=head.get_child(0);Var t4_=t5_.rotation;t4_.x=-0.177-0.16*sin(t*3.1)-0.72*strike;t5_.rotation=t4_;}
		for(long _i=0,_ie=11;_i<_ie;_i++){
			Var i=_i;
			Var seg=root.get_child(i+1);
			Var x=tofloat(i);
			Var s=1.0-x*0.055;
			Var wave=1.16*sin(1.78*t-x*0.8);
			seg.scale_=Vector3.ONE*s;
			seg.position_=Vec3(sin(t*1.4-x*0.54)*(0.4+x*0.19),maxf(-0.9,2.2-x*1.22)+wave*(0.38+0.12*x),1.0+x*1.21);
			{Var t6_=seg.rotation;t6_.x=-0.36*cos(t*1.78-x*0.8);seg.rotation=t6_;}
		}
		return default;
	}

	public static Var gull(Var studio)
	{
		return cached(studio,"seagull",Lam(_q1=>{Var m=Arg(_q1,0);
			m.ball(Z,Vec3(0.11,0.105,0.39),Col("fbf6e2"),6,3);
			m.tube(Vec3(0,0.03,-0.27),Vec3(0,0.015,-0.55),0.067,0,EYE,5);
			foreach(Var s in Iter(A(-1,1))){
				Var a=Vec3(0.56*s,0.22,-0.04);
				Var b=Vec3(0.59*s,0.21,0.19);
				Var c=Vec3(1.08*s,0.10,0.29);
				m.quad(BK*0.2,-BK*0.21,a,b,Col("eeeede"),UP);
				m.tri(a,b,c,Col("d8e6e5"),UP);
				m.tri(a.lerp(c,0.69),b.lerp(c,0.62),c+RT*0.127*s,INK,UP);
			}
			m.tri(BK*0.24,Vec3(-0.17,0.08,0.55),Vec3(0.17,0.08,0.55),Col("fffff1"),UP);
			return default;}));
	}

	public static Var kraken(Var parent,Var studio)
	{
		Var root=(Var)new Node3D();
		parent.add_child(root);
		Var body=cached(studio,"kraken",Lam(_q3=>{Var m=Arg(_q3,0);
			m.ball(UP*1.7,Vec3(3.0,3.4,3.2),KRAKEN_SKIN,14,8);
			m.ball(Vec3(0,4.3,1.3),Vec3(2.3,2.5,2.6),KRAKEN_SKIN,12,7);
			m.ball(Vec3(0,0.4,-1.3),Vec3(2.7,1.5,2.3),KRAKEN_BELLY,12,6);
			for(long _i=0,_ie=11;_i<_ie;_i++){
				Var i=_i;
				Var a=i*0.83+0.4;
				Var h=1.6+(i%4)*0.95;
				m.ball(Vec3(sin(a)*2.75,h,cos(a)*2.85+0.4),Vector3.ONE*(0.34+0.1*(i%3)),KRAKEN_SPOT,7,4);
			}
			foreach(Var s in Iter(A(-1,1))){
				Var e=Vec3(1.75*s,2.2,-2.05);
				m.ball(e,Vec3(1.0,0.95,0.75),Col("f3e2b0"),10,6);
				m.ball(e+Vec3(0.16*s,0,-0.4),Vec3(0.66,0.64,0.44),EYE,10,5);
				m.ball(e+Vec3(0.26*s,0,-0.7),Vec3(0.15,0.52,0.12),INK,6,4);
				m.beam(e+Vec3(-0.95*s,0.8,-0.15),e+Vec3(0.95*s,1.15,0.35),0.38,KRAKEN_SPOT);
			}
			m.tube(Vec3(0,0.6,-3.1),Vec3(0,0.35,-3.8),0.55,0.25,KRAKEN_SPOT,9);
			return default;}));
		ArtForge.render(root,body,"Mantle");
		foreach(Var k in Iter(ARMS)){
			Var a2=TAU*k/ARMS+PI/ARMS;
			Var dir=Vec3(sin(a2),0,cos(a2));
			Var @base=(Var)new Node3D();
			@base.name_="Arm"+str(k);
			@base.position_=dir*3.1+UP*(-0.4);
			{Var t7_=@base.rotation;t7_.y=atan2(dir.x,dir.z);@base.rotation=t7_;}
			root.add_child(@base);
			_chain(@base,studio,JOINTS);
		}
		return root;
	}

	public static Var _chain(Var @base,Var studio,Var count)
	{
		count=toint(count);
		Var piece=cached(studio,"tentacle",Lam(_q3=>{Var m=Arg(_q3,0);
			m.tube(Z,UP*1.55,0.62,0.52,KRAKEN_SKIN,9);
			for(long _j=0,_je=3;_j<_je;_j++){
				Var j=_j;
				m.ball(Vec3(0,0.3+j*0.48,-0.5),Vec3(0.2,0.17,0.12),KRAKEN_BELLY,6,3);
			}
			return default;}));
		Var link=@base;
		foreach(Var j2 in Iter(count)){
			Var seg=ArtForge.render(link,piece,"Joint",j2<3);
			if(j2>0){
				seg.position_=UP*1.55;
				seg.scale_=Vector3.ONE*0.86;
			}
			link=seg;
		}
		return default;
	}

	// Zwei Tentakel tauchen neben einem gehaltenen Schiff auf und greifen über das Deck.
	public static Var grip(Var parent,Var studio)
	{
		Var root=(Var)new Node3D();
		parent.add_child(root);
		foreach(Var s in Iter(A(-1,1))){
			Var @base=(Var)new Node3D();
			@base.position_=Vec3(s,-0.6,0);
			{Var t8_=@base.rotation;t8_.y=PI*0.5*s;@base.rotation=t8_;}
			@base.scale_=Vector3.ONE*0.62;
			root.add_child(@base);
			_chain(@base,studio,5);
		}
		return root;
	}

	public static Var pose_grip(Var root,Var t)
	{
		t=tofloat(t);
		for(long _k=0,_ke=2;_k<_ke;_k++){
			Var k=_k;
			Var link=root.get_child(k).get_child(0);
			Var j=0;
			while(T(link)){
				{Var t9_=link.rotation;t9_.x=(j==0?((Var)0.25):((Var)(-0.62)))+0.1*sin(t*4.0+j+k*1.7);link.rotation=t9_;}
				j+=1;
				link=(link.get_child_count()>0?link.get_child(0):Nil);
			}
		}
		return default;
	}

	public static Var pose_kraken(Var root,Var t,Var action,Var grab)
	{
		t=tofloat(t);action=tofloat(action);grab=tobool(grab);
		Var mantle=root.get_child(0);
		{Var t10_=mantle.position_;t10_.y=0.3*sin(t*1.1);mantle.position_=t10_;}
		{Var t11_=mantle.rotation;t11_.z=0.05*sin(t*0.7);mantle.rotation=t11_;}
		{Var t12_=mantle.rotation;t12_.x=0.06*sin(t*0.9)-0.2*sin(clampf(action*1.7,0,1)*PI);mantle.rotation=t12_;}
		Var strike=sin(clampf(action*1.7,0,1)*PI);
		foreach(Var k in Iter(ARMS)){
			Var link=root.get_child(k+1).get_child(0);
			Var front=In(k,A(3,4));
			Var reach=T(grab)&&T(front);
			foreach(Var j in Iter(JOINTS)){
				Var wave=0.28*sin(t*1.7-j*0.75+k*1.31);
				Var bend=-0.3+wave;
				if(j==0)bend=1.05+0.12*sin(t*1.2+k)-(T(front)?0.85*strike:0.25*strike);
				if(T(reach))bend=(j==0?((Var)0.55):((Var)(-0.42)))+0.08*sin(t*5+j);
				{Var t13_=link.rotation;t13_.x=bend;link.rotation=t13_;}
				if(link.get_child_count()==0)break;
				link=link.get_child(0);
			}
		}
		return default;
	}

	public static Var colossus(Var parent,Var studio)
	{
		Var root=(Var)new Node3D();
		parent.add_child(root);
		Var body=cached(studio,"colossus",Lam(_q3=>{Var m=Arg(_q3,0);
			foreach(Var s in Iter(A(-1,1))){
				m.box(Vec3(0.78*s,0.95,0),Vec3(0.98,1.6,1.02),SLATE);
				m.box(Vec3(0.78*s,0.2,-0.15),Vec3(1.2,0.4,1.4),STONE);
				m.box(Vec3(0.78*s,1.2,-0.53),Vec3(0.5,0.12,0.06),RUNE);
			}
			m.box(Vec3(0,1.95,0),Vec3(2.3,0.62,1.35),STONE);
			m.box(Vec3(0,3.1,0),Vec3(2.9,1.95,1.75),STONE,Vec3(0.08,0,0));
			m.box(Vec3(0,3.25,-0.92),Vec3(1.65,1.15,0.16),SLATE);
			m.ball(Vec3(0,3.28,-1.02),Vec3(0.38,0.38,0.18),RUNE,8,4);
			foreach(Var s2 in Iter(A(-1,1))){
				m.box(Vec3(0.55*s2,3.28,-1.02),Vec3(0.5,0.09,0.05),RUNE);
				m.ball(Vec3(1.68*s2,3.85,0),Vec3(0.78,0.66,0.8),SLATE,8,5);
				m.ball(Vec3(1.55*s2,4.35,0.15),Vec3(0.45,0.16,0.45),MOSS,7,3);
			}
			m.box(Vec3(0,4.45,-0.18),Vec3(1.05,0.88,0.98),STONE);
			m.box(Vec3(0,4.95,-0.1),Vec3(1.2,0.18,1.1),SLATE);
			foreach(Var s3 in Iter(A(-1,1)))m.box(Vec3(0.25*s3,4.5,-0.69),Vec3(0.24,0.1,0.06),RUNE);
			m.ball(Vec3(-0.5,4.15,0.45),Vec3(0.95,0.28,0.7),MOSS,7,3);
			m.ball(Vec3(0.7,2.5,0.88),Vec3(0.6,0.5,0.2),MOSS,7,3);
			return default;}));
		ArtForge.render(root,body,"Body");
		Var limb=cached(studio,"stone_arm",Lam(_q9=>{Var m2=Arg(_q9,0);
			m2.box(Vec3(0,-0.7,0),Vec3(0.78,1.4,0.78),STONE);
			m2.ball(Vec3(0,-1.45,0),Vec3(0.52,0.46,0.52),SLATE,8,4);
			m2.box(Vec3(0,-2.15,0),Vec3(0.88,1.2,0.88),STONE);
			m2.box(Vec3(0,-2.05,0),Vec3(0.93,0.12,0.93),RUNE);
			m2.box(Vec3(0,-3.0,0),Vec3(1.18,0.98,1.12),SLATE);
			return default;}));
		foreach(Var s4 in Iter(A(-1,1))){
			Var arm=ArtForge.render(root,limb,(s4<0?((Var)"ArmL"):((Var)"ArmR")));
			arm.position_=Vec3(1.78*s4,3.75,0);
		}
		Var slab=cached(studio,"stone_shield",Lam(_q14=>{Var m3=Arg(_q14,0);
			m3.box(Z,Vec3(2.6,2.9,0.38),SLATE);
			m3.box(BK*(-0.2),Vec3(2.2,2.5,0.06),STONE);
			m3.star(Vec3(0,0,-0.24),RT*0.75,UP*0.75,4,RUNE);
			return default;}));
		Var shield=ArtForge.render(root,slab,"Shield");
		shield.position_=Vec3(0,2.9,-1.75);
		shield.visible=false;
		return root;
	}

	public static Var pose_colossus(Var root,Var t,Var action,Var speed,Var guard)
	{
		t=tofloat(t);action=tofloat(action);speed=tofloat(speed);guard=tobool(guard);
		Var body=root.get_node("Body");
		Var walk=clampf(speed/2.5,0,1);
		{Var t14_=body.position_;t14_.y=0.07*absf(sin(t*2.6))*walk;body.position_=t14_;}
		{Var t15_=body.rotation;t15_.z=0.045*sin(t*2.6)*walk;body.rotation=t15_;}
		Var swing=0.3*sin(t*2.6)*walk;
		Var lift=0.0;
		if(action>0.45)lift=-2.7*clampf((1.0-action)/0.35,0,1);
		else if(action>0.3)lift=lerpf(0.85,-2.7,(action-0.3)/0.15);
		else if(action>0.0)lift=lerpf(0.0,0.85,action/0.3);
		foreach(Var s in Iter(A(-1,1))){
			Var arm=root.get_node((s<0?((Var)"ArmL"):((Var)"ArmR")));
			if(T(guard))arm.rotation=Vec3(1.45,0,-0.35*s);
			else {arm.rotation=Vec3((action<=0.0?swing*s:lift),0,0.12*s);}
		}
		{Var t16_=root.get_node("Shield");t16_.visible=guard;}
		return default;
	}
}
}
