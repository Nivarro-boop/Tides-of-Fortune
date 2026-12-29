#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtGarden : RefCounted
{
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var UP=Vector3.UP;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var Z=Vector3.ZERO;
	public static readonly Var BARK=Col("805037",ArtMatter.BEAM/255.0);
	public static readonly Var WOOD=Col("a35d32",ArtMatter.BEAM/255.0);
	public static readonly Var HONEY=Col("db9150",ArtMatter.BEAM/255.0);
	public static readonly Var IRON=Col("334351",ArtMatter.IRON/255.0);
	public static readonly Var BRASS=Col("ffbb42",ArtMatter.BRASS/255.0);
	public static readonly Var PALE=Col("ffdf91",ArtMatter.BEAM/255.0);
	public static readonly Var ROPE=Col("b39365",ArtMatter.ROPE/255.0);
	public static readonly Var DARK=Col("4e3332",ArtMatter.BEAM/255.0);

	public ArtGarden()
	{
	}
	public static ArtGarden New()=>new ArtGarden();

	public static Var mesh_for(Var code,Var detail)
	{
		detail=toint(detail);
		Var m=(Var)ArtForge.New();
		Var rng=(Var)new RandomNumberGenerator();
		rng.seed=code.hash();
		{
			Var t1_=code;
			if(t1_=="palm"||t1_=="palm2"||t1_=="coconut")_palm(m,rng,detail,code=="coconut");
			else if(t1_=="bush"||t1_=="orchid")_fronds(m,rng,detail,code=="orchid");
			else if(t1_=="rock"||t1_=="rock2")_stone(m,rng,detail);
			else if(t1_=="basalt")_stone(m,rng,detail,true);
			else if(t1_=="wood"){
				for(long _i=0,_ie=4;_i<_ie;_i++){
					Var i=_i;
					Var p=Vec3(0,0.12+i*0.104,0.4-i*0.21);
					Var dir=Vec3(1,0.04,rng.randf_range(-0.4,0.4));
					m.tube(p-dir*0.71,p+dir*0.65,0.13,0.09,WOOD,6);
					m.tube(p-dir*0.716,p-dir*0.706,0.094,0.094,PALE,6);
				}
				foreach(Var side in Iter(A(-1,1)))m.ring(RT*side*0.32+UP*0.26,RT,0.357,0.035,ROPE,8);
			}
			else if(t1_=="ore"){
				_stone(m,rng,detail,true);
				for(long _i2=0,_i2e=7;_i2<_i2e;_i2++){
					Var i2=_i2;
					Var dir2=Vec3(rng.randf_range(-0.72,0.72),rng.randf_range(0.33,1.0),rng.randf_range(-0.62,0.62));
					Var p2=dir2*0.93+UP*0.32;
					m.tube(dir2*0.3,p2,0.18,0.13,Col("80afb8",ArtMatter.ROCK/255.0),5);
					m.tube(p2,p2+dir2*0.34,0.135,0,Col("b6d2d3",ArtMatter.PLAIN/255.0),5);
				}
			}
			else if(t1_=="sisal"){
				for(long _i3=0,_i3e=14;_i3<_i3e;_i3++){
					Var i3=_i3;
					Var d=Vector3.RIGHT.rotated(UP,i3*2.39);
					Var peak=d*rng.randf_range(0.25,0.86)+UP*rng.randf_range(0.48,1.44);
					Var normal=d.cross(UP);
					m.face(-normal*0.17,normal*0.17,peak,Col("287064"),Col("348065"),Col("b3e264"),d);
				}
				m.cylinder(Z,1.16,0.042,Col("8da940"),6);
				m.ball(UP*1.22,Vec3(0.146,0.24,0.146),Col("ff8c35"),6,3);
			}
			else if(t1_=="pearl"){
				m.ball(Z,Vec3(0.44,0.14,0.48),Col("ab5f8c",ArtMatter.CORAL/255.0),9,4);
				m.ball(Vec3(0,0.36,-0.27),Vec3(0.47,0.11,0.52),Col("f1b6c4",ArtMatter.CORAL/255.0),9,4,Vec3(0.78,0,0));
				m.ball(UP*0.23,Vector3.ONE*0.165,Col("fff5d5",ArtMatter.PLAIN/255.0),9,5);
			}
			else if(t1_=="chest")chest(m,Z,1.0);
			else if(t1_=="barrel")barrel(m,Z,1.0);
			else if(t1_=="crate")crate(m,Z,1.0);
			else if(t1_=="coral"){
				for(long _arm=0,_arme=6;_arm<_arme;_arm++){
					Var arm=_arm;
					Var dir3=Vector3.RIGHT.rotated(UP,arm*2.39);
					Var a=dir3*0.25+UP*0.42;
					Var b=a+dir3*rng.randf_range(0.2,0.58)+UP*rng.randf_range(0.36,0.89);
					Var c=A(Col("f56658",ArtMatter.CORAL/255.0),Col("ffad47",ArtMatter.CORAL/255.0),Col("e27e96",ArtMatter.CORAL/255.0))[arm%3];
					m.tube(Z,a,0.112,0.095,c,5);
					m.tube(a,b,0.095,0.061,c,5);
					m.tube(a.lerp(b,0.54),b+dir3.cross(UP)*0.28,0.067,0.046,c,5);
				}
			}
			else if(t1_=="grass"){
				for(long _i4=0,_i4e=9;_i4<_i4e;_i4++){
					Var i4=_i4;
					Var dir4=Vector3.RIGHT.rotated(UP,i4*2.39);
					Var center=dir4*rng.randf_range(0.08,0.52);
					Var side2=dir4.cross(UP);
					m.face(center-side2*0.09,center+side2*0.09,center+UP*rng.randf_range(0.13,0.5)+dir4*0.15,Col("477e37"),Col("669e39"),Col("b2cf54"),dir4);
				}
			}
			else if(t1_=="fish"){
				m.ball(Z,Vec3(0.14,0.221,0.42),Col("efa738",ArtMatter.SCALES/255.0),7,4);
				m.tri(BK*0.27,BK*0.64+UP*0.26,BK*0.64-UP*0.25,Col("f87541",ArtMatter.SCALES/255.0));
				foreach(Var side3 in Iter(A(-1,1)))m.ball(Vec3(0.087*side3,0.035,-0.27),Vector3.ONE*0.042,IRON,5,3);
			}
		}
		return m;
	}

	public static Var _palm(Var m,Var rng,Var detail,Var coconut)
	{
		detail=toint(detail);coconut=tobool(coconut);
		Var tall=(!T(coconut)?rng.randf_range(4.5,6.8):((Var)4.65));
		Var bend=rng.randf_range(0.81,1.54);
		Var steps=(detail==0?((Var)8):((Var)4));
		Var last=Vec3(0,-0.36,0);
		Var pos=Z;
		for(long _j=1,_je=L(steps+1);_j<_je;_j++){
			Var j=_j;
			Var t=tofloat(j)/steps;
			pos=Vec3(bend*t*t+0.29*sin(PI*t),t*tall,-0.43*t);
			Var rad=lerpf(0.34,0.149,t);
			Var color=BARK.lerp(Col("bd8751"),t);
			m.tube(last,pos,rad+0.036,rad,color,(detail==0?((Var)7):((Var)5)),false);
			if(detail==0)m.tube(last.lerp(pos,0.79),pos,rad+0.061,rad+0.044,Col("724129").lerp(Col("ac7141"),t),7,false);
			last=pos;
		}
		if(detail==0){
			for(long _j2=0,_j2e=6;_j2<_j2e;_j2++){
				Var j2=_j2;
				Var dir=RT.rotated(UP,TAU*j2/6.0);
				m.tube(UP*0.54,dir*0.64-UP*0.18,0.19,0.13,BARK,5);
			}
		}
		Var fronds=(detail==0?((Var)13):((Var)8));
		foreach(Var j3 in Iter(fronds)){
			Var az=j3*2.4+rng.randf_range(-0.22,0.22);
			Var dir2=RT.rotated(UP,az);
			Var side=dir2.cross(UP);
			Var low=tofloat(j3%3)/2.0;
			Var deep=Col("167756").lerp(Col("76af37"),low*0.58+rng.randf()*0.16);
			Var tip=Col("44ad4d").lerp(Col("b7d94c"),low);
			Var dist=rng.randf_range(2.42,3.8)*(1-low*0.29);
			Var count=(detail==0?((Var)6):((Var)3));
			Var a=pos;
			Var w0=0.07;
			for(long _i=1,_ie=L(count+1);_i<_ie;_i++){
				Var i=_i;
				Var t2=tofloat(i)/count;
				Var b=pos+dir2*dist*t2+UP*(sin(t2*PI)*0.85+t2*(low*2.78-1.42))+side*0.19*t2*t2;
				Var w1=pow(sin(t2*PI*0.989),0.63)*(0.58-low*0.11);
				Var col=deep.lerp(tip,t2*0.85);
				foreach(Var k in Iter(A(-1,1))){
					Var p=a+side*w0*k-UP*w0*0.39;
					Var q=b+side*w1*k-UP*w1*0.53;
					Var shade=(k==1?col:col.darkened(0.115));
					if(detail==0&&In(i,A(3,5))){
						Var split=a.lerp(b,0.44)+side*0.091*k-UP*0.1;
						m.tri(a,b,split,shade,UP);
						m.tri(a,p,split,shade,UP);
						m.tri(split,q,b,shade,UP);
					}
					else {m.quad(a,p,q,b,shade,UP);}
				}
				a=b;
				w0=w1;
			}
		}
		if(detail==0){
			for(long _j4=0,_j4e=5;_j4<_j4e;_j4++){
				Var j4=_j4;
				Var fruit=pos+RT.rotated(UP,j4*2.4)*0.27-UP*rng.randf_range(0.22,0.48);
				m.ball(fruit,Vec3(0.22,0.28,0.22),(T(coconut)?Col("e18d24"):Col("965e2a")),6,3);
			}
			if(T(coconut)){
				for(long _i2=0,_i2e=3;_i2<_i2e;_i2++){
					Var i2=_i2;
					m.ball(Vec3(0.47+i2*0.24,0.16,0.29+i2*0.15),Vec3(0.235,0.23,0.22),Col("df9336"),7,4);
				}
			}
		}
		return default;
	}

	public static Var _fronds(Var m,Var rng,Var detail,Var flower)
	{
		detail=toint(detail);flower=tobool(flower);
		foreach(Var j in Iter((detail==0?((Var)14):((Var)7)))){
			Var dir=RT.rotated(UP,j*2.39);
			Var side=dir.cross(UP);
			Var b=dir*rng.randf_range(0.32,1.08)+UP*rng.randf_range(0.24,1.36);
			Var c=b*0.58+UP*0.17;
			Var col=Col("168348").lerp(Col("a3c633"),rng.randf()*0.72);
			foreach(Var k in Iter(A(-1,1))){
				Var q=c+side*k*rng.randf_range(0.17,0.298)-UP*0.084;
				m.face(Z,c,q,Col("176646"),col,col,UP);
				m.face(c,q,b,col,col,col.lightened(0.19),UP);
			}
		}
		if(detail==0&&T(flower)){
			for(long _i=0,_ie=4;_i<_ie;_i++){
				Var i=_i;
				Var p=RT.rotated(UP,i*2.4)*0.52+UP*rng.randf_range(0.75,1.17);
				m.tube(Z,p,0.028,0.016,Col("518837"),4);
				for(long _k2=0,_k2e=5;_k2<_k2e;_k2++){
					Var k2=_k2;
					Var v=RT.rotated(UP,k2*TAU/5.0);
					m.tri(p,p+v*0.24,p+v.cross(UP)*0.17+UP*0.11,Col("fa4e36"),UP);
				}
				m.ball(p+UP*0.04,Vector3.ONE*0.066,Col("ffbf30"),5,3);
			}
		}
		return default;
	}

	public static Var _stone(Var m,Var rng,Var detail)=>_stone(m,rng,detail,((Var)false));
	public static Var _stone(Var m,Var rng,Var detail,Var dark)
	{
		detail=toint(detail);dark=tobool(dark);
		Var @base=(!T(dark)?Col("72686a"):Col("414255"));
		Var top=(!T(dark)?Col("b6aea2"):Col("646577"));
		Var count=(detail==0?((Var)8):((Var)6));
		Var peak=rng.randf_range(0.66,1.37);
		Var ring=A();
		Var head=Vec3(0.13,peak,-0.09);
		for(long _k=0,_ke=3;_k<_ke;_k++){
			Var k=_k;
			Var next=A();
			foreach(Var i in Iter(count)){
				Var dir=RT.rotated(UP,i*TAU/count+0.26*k);
				Var p=dir*rng.randf_range(0.78,1.12)*A(1.0,0.97,0.63)[k];
				p.y=A(-0.31,peak*0.44,peak*0.88)[k]+rng.randf_range(-0.14,0.13);
				next.append(p);
			}
			foreach(Var i2 in Iter(count)){
				Var j=(i2+1)%count;
				Var col=@base.lerp(top,rng.randf_range(0.03,0.37)*k);
				if(k>0){
					m.tri(ring[i2],ring[j],next[j],col.darkened(0.05),next[i2]-UP*0.44);
					m.tri(ring[i2],next[j],next[i2],col,next[i2]-UP*0.44);
				}
				if(k==2)m.tri(head,next[i2],next[j],top.darkened(rng.randf()*0.08),UP);
			}
			ring=next;
		}
		return default;
	}

	public static Var chest(Var m,Var p,Var s)
	{
		s=tofloat(s);
		m.push(p,Z,Vector3.ONE*s);
		m.box(Vec3(0,0.31,0),Vec3(1.37,0.59,0.76),Col("8d4324"));
		m.box(Vec3(0,0.13,0),Vec3(1.43,0.13,0.79),DARK);
		m.tube(Vec3(-0.67,0.61,0),Vec3(0.67,0.61,0),0.384,0.384,WOOD,10);
		foreach(Var side in Iter(A(-1,1))){
			Var x=side*0.49;
			m.box(Vec3(x,0.31,0),Vec3(0.119,0.63,0.83),BRASS);
			m.tube(Vec3(x-0.059,0.61,0),Vec3(x+0.059,0.61,0),0.413,0.413,BRASS,10);
			m.box(Vec3(0,0.56,side*0.403),Vec3(1.41,0.106,0.047),PALE);
		}
		m.box(Vec3(0,0.535,0.43),Vec3(0.27,0.27,0.106),BRASS,Vec3(0,0,PI*0.25));
		m.box(Vec3(0,0.53,0.49),Vec3(0.066,0.109,0.041),IRON);
		m.pop();
		return default;
	}

	public static Var barrel(Var m,Var p,Var s)
	{
		s=tofloat(s);
		m.push(p,Z,Vector3.ONE*s);
		Var rings=A(Z,UP*0.24,UP*0.58,UP*0.91,UP*1.1);
		Var radii=A(Vector2.ONE*0.4,Vector2.ONE*0.466,Vector2.ONE*0.49,Vector2.ONE*0.458,Vector2.ONE*0.396);
		m.hoops(rings,radii,A(BARK,WOOD,WOOD,HONEY),10);
		foreach(Var j in Iter(A(0.12,0.84)))m.tube(UP*j,UP*(j+0.1),0.47,0.47,IRON,10);
		m.cylinder(UP*1.098,0.035,0.388,BARK,10);
		m.cylinder(UP*1.13,0.018,0.322,HONEY,10);
		m.pop();
		return default;
	}

	public static Var crate(Var m,Var p,Var s)
	{
		s=tofloat(s);
		m.push(p,Z,Vector3.ONE*s);
		m.box(UP*0.49,Vec3(0.92,0.95,0.92),WOOD);
		foreach(Var side in Iter(A(-1,1))){
			m.box(UP*0.51+UP*0.43*side,Vec3(1.04,0.12,1.04),HONEY);
			foreach(Var x in Iter(A(-1,1)))m.box(UP*0.48+RT*x*0.445+BK*0.456*side,Vec3(0.112,0.81,0.098),BARK);
			m.beam(UP*0.13-RT*0.38+BK*0.49*side,UP*0.87+RT*0.38+BK*0.49*side,0.105,HONEY);
		}
		m.pop();
		return default;
	}
}
}
