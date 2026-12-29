#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtBiomes : RefCounted
{
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var UP=Vector3.UP;
	public static readonly Var Z=Vector3.ZERO;
	public static readonly Var BARK=Col("724435");
	public static readonly Var COLORS=A(Col("616b72"),Col("c3b594"),Col("a4664a"),Col("62675c"),Col("7a7063"),Col("76806f"),Col("453e45"),Col("c2a078"),Col("615f66"));
	public static readonly Var TREES=A("cedar","palm","yucca","fig","palm","banyan","charred","palm2","cedar");
	public static readonly Var GRASS=A(Col("5f7b5c"),Col("7d9449"),Col("a38d58"),Col("4d7335"),Col("6a873b"),Col("5b7847"),Col("6a5a46"),Col("7b9145"),Col("5d7356"));
	public static readonly Var SHORES=A(Col("b3b0a3"),Col("ddcda8"),Col("c39565"),Col("cbb084"),Col("d3b98d"),Col("b8ae86"),Col("6b5852"),Col("dcc095"),Col("9b8f7e"));
	// Buildings with their own level of detail nodes.
	public static readonly Var LARGE=A("Lighthouse","Turret","Stall0","Stall1","Stall2","Stall3","Crane","TowerTop");
	// Low growth: no shadows, not mirrored in the sea, hidden beyond a few dozen metres.
	public static readonly Var LOW=A("grass","coral","orchid","bush","fern","broadleaf","coral_tree","rock2","reed","mushroom","drift");
	public static readonly Var EXTRA=A("cedar","yucca","fig","banyan","charred","fern","broadleaf","reed","mushroom","coral_tree","drift");

	public ArtBiomes()
	{
	}
	public static ArtBiomes New()=>new ArtBiomes();

	public static Var form(Var key,Var lod)
	{
		lod=toint(lod);
		Var m=(Var)ArtForge.New();
		Var rng=(Var)new RandomNumberGenerator();
		rng.seed=key.hash();
		{
			Var t1_=key;
			if(t1_=="cedar"){
				m.tube(UP*(-0.39),UP*7.16,0.468,0.088,BARK,7);
				foreach(Var i in Iter((lod==0?((Var)6):((Var)4)))){
					Var t=i/(lod==0?((Var)5.0):((Var)3.0));
					Var h=1.48+t*4.8;
					Var w=2.08-1.11*t;
					Var col=Col("125652").lerp(Col("408d69"),t);
					Var ring=A();
					for(long _j=0,_je=12;_j<_je;_j++){
						Var j=_j;
						Var v=RT.rotated(UP,j*TAU/12+0.35*i);
						ring.append(UP*(h+0.414*(j%2))+v*w*(1-0.18*(j%2)));
					}
					for(long _j2=0,_j2e=12;_j2<_j2e;_j2++){
						Var j2=_j2;
						Var k=(j2+1)%12;
						m.face(ring[j2],ring[k],UP*(h+2.611),col.darkened(0.097),col.lerp(Col("9bb184"),0.094),col.lightened(0.191),ring[j2]-UP*h);
						if(lod==0)m.tri(ring[j2],ring[k],UP*(h+0.271),col.darkened(0.28),-UP);
					}
				}
			}
			else if(t1_=="yucca"||t1_=="charred"){
				Var bare=key=="charred";
				Var c=(T(bare)?Col("473432"):Col("8a673b"));
				m.tube(UP*(-0.35),UP*1.63,0.31,0.25,c,7);
				for(long _j3=0,_j3e=4;_j3<_j3e;_j3++){
					Var j3=_j3;
					Var p=RT.rotated(UP,j3*2.39)*(0.4+0.31*j3)+UP*(1.9+0.61*j3);
					Var q=p+UP*0.716+RT*0.14;
					m.tube(UP*(0.78+j3*0.23),p,0.182,0.131,c,7);
					m.tube(p,q,0.135,0.079,c,7);
					if(T(bare)){
						m.tube(p,p+Vec3(-0.73,0.89,0.03),0.087,0.013,c,5);
						continue;
					}
					foreach(Var i2 in Iter((lod==0?((Var)11):((Var)6)))){
						Var d=RT.rotated(UP,i2*2.39);
						Var w2=d.cross(UP);
						Var tip=q+d*0.913+UP*rng.randf_range(-0.373,1.267);
						m.face(q-w2*0.19,q+w2*0.19,tip,Col("526e39"),Col("778442"),Col("bbba4f"),UP);
					}
				}
			}
			else if(t1_=="fig"||t1_=="banyan"){
				Var tint=(key=="fig"?Col("24763f"):Col("187561"));
				m.tube(-UP*0.47,UP*3.47,0.522,0.358,BARK,8);
				for(long _i3=0,_i3e=6;_i3<_i3e;_i3++){
					Var i3=_i3;
					Var v2=RT.rotated(UP,i3*2.39);
					Var p2=UP*2.4+v2*0.318;
					Var k2=p2+v2*1.391+UP*rng.randf_range(0.65,1.691);
					Var head=k2+v2*0.711+UP*0.816;
					m.tube(UP*1.576,p2,0.221,0.196,BARK,6);
					m.tube(p2,k2,0.203,0.136,BARK,6);
					m.tube(k2,head,0.136,0.066,BARK,6);
					m.tube(p2-UP*1.131,v2*1.29-UP*0.27,0.212,0.187,BARK,6);
					Var leaf=tint.lerp(Col("9fc549"),rng.randf_range(0.03,0.57));
					m.ball(head,Vec3(1.571,1.041,1.32),leaf,(lod==0?((Var)7):((Var)5)),(lod==0?((Var)4):((Var)3)));
					if(lod==0){
						m.ball(k2+UP*0.657,Vec3(1.151,1.14,1.48),leaf.darkened(0.21),7,4);
						if(i3%2==1){
							m.rope(head,head+Vec3(-0.583,-2.641,0.03),0.042,0.377,tint.darkened(0.28),5);
							for(long _j4=0,_j4e=4;_j4<_j4e;_j4++){
								Var j4=_j4;
								Var spot=head-UP*(0.47+j4*0.239);
								m.ball(spot,Vec3(0.152,0.187,0.116),Col("ffb034"),6,3);
							}
						}
					}
				}
				m.ball(UP*5.79,Vec3(2.086,1.599,2.1),tint.lightened(0.184),8,5);
			}
			else if(t1_=="broadleaf"||t1_=="fern"||t1_=="reed"){
				foreach(Var j5 in Iter((lod==0?((Var)11):((Var)6)))){
					Var v3=RT.rotated(UP,j5*2.393);
					Var normal=v3.cross(UP);
					Var pts=A(Z,v3*0.284+UP*0.81,v3*0.847+UP*1.251,v3*1.67+UP*rng.randf_range(0.639,1.54));
					Var w3=(key=="broadleaf"?((Var)0.262):(key=="fern"?((Var)0.214):((Var)0.087)));
					Var tint2=Col("13845d").lerp(Col("9abe47"),rng.randf_range(0.07,0.8));
					for(long _i4=0,_i4e=3;_i4<_i4e;_i4++){
						Var i4=_i4;
						Var n0=(i4==1?((Var)0.784):((Var)0.31))*w3;
						Var n1=(i4==1?((Var)1.03):(i4==0?((Var)0.926):((Var)0.031)))*w3;
						foreach(Var sign_ in Iter(A(-1,1))){
							Var col2=(sign_>0?tint2:tint2.darkened(0.155));
							m.quad(pts[i4],pts[i4]+normal*n0*sign_-UP*n0*0.28,pts[i4+1]+normal*n1*sign_-UP*n1*0.28,pts[i4+1],col2,UP);
						}
					}
					if(key=="reed"){
						Var spike=UP*rng.randf_range(1.38,1.83)+v3*0.42;
						m.tube(Z,spike,0.027,0.019,tint2,4);
						m.tube(spike-UP*0.28,spike+UP*0.116,0.086,0.019,Col("c39855"),5);
					}
				}
			}
			else if(t1_=="mushroom"){
				for(long _i5=0,_i5e=4;_i5<_i5e;_i5++){
					Var i5=_i5;
					Var p3=RT.rotated(UP,i5*2.35)*0.34;
					Var top=p3+UP*(0.28+i5*0.09);
					m.tube(p3,top,0.104,0.071,Col("dcbe8b",ArtMatter.PLAIN/255.0),6);
					m.tube(top-UP*0.02,top+UP*0.184,0.231+i5*0.037,0.098,Col("e55732",ArtMatter.PLAIN/255.0),7);
				}
			}
			else if(t1_=="drift"){
				m.tube(Vec3(-0.71,0.094,-0.23),Vec3(0.76,0.137,0.193),0.119,0.063,Col("b58f67",ArtMatter.BARK/255.0),6);
				m.tube(Z,Vec3(0.277,0.261,-0.36),0.089,0.019,Col("987349",ArtMatter.BARK/255.0),6);
			}
			else if(t1_=="coral_tree"){
				Var col3=Col("ee6e61",ArtMatter.CORAL/255.0);
				for(long _i6=0,_i6e=7;_i6<_i6e;_i6++){
					Var i6=_i6;
					Var v4=RT.rotated(UP,i6*2.41);
					Var end=UP*rng.randf_range(0.81,1.93)+v4*0.655;
					Var p4=v4*0.62+UP*0.58;
					m.tube(Z,p4,0.119,0.099,col3,6);
					m.tube(p4,end,0.104,0.074,col3,6);
					m.tube(p4,v4*1.072+UP*1.339,0.088,0.051,col3.lightened(0.194),5);
					m.ball(end,Vector3.ONE*0.119,Col("fed379",ArtMatter.CORAL/255.0),6,3);
				}
			}
			else{
				if(T(key.begins_with("spire")))_spire(m,rng,clampi(toint(key.right(1)),0,8),lod);
			}
		}
		return m;
	}

	public static Var _spire(Var m,Var rng,Var zone,Var lod)
	{
		zone=toint(zone);lod=toint(lod);
		Var col=COLORS[zone];
		Var moss=GRASS[zone];
		Var scale_y=A(1.29,0.791,1.491,0.981,0.715,1.729,1.685,0.649,1.55)[zone];
		Var layers=(lod==0?((Var)4):((Var)2));
		Var end=Vec3(0.21,2.79*scale_y,0.159);
		Var count=(lod==0?((Var)7):((Var)5));
		Var prev=A();
		for(long _j=0,_je=L(layers+1);_j<_je;_j++){
			Var j=_j;
			Var t=tofloat(j)/layers;
			Var center=end*t;
			Var radius=1.0-0.438*t+0.181*sin(PI*t);
			Var ring=A();
			foreach(Var i in Iter(count)){
				Var v=RT.rotated(UP,i*TAU/count+0.091*j);
				ring.append(center+v*radius*rng.randf_range(0.86,1.18)+UP*rng.randf_range(-0.17,0.08));
			}
			if(j>0){
				foreach(Var i2 in Iter(count)){
					Var k=(i2+1)%count;
					Var shade=col.lerp(col.lightened(0.121),rng.randf()).darkened(0.156*(1-t));
					m.quad(prev[i2],prev[k],ring[k],ring[i2],shade,ring[i2]-center,shade.lightened(0.04));
					if(j==layers)m.tri(ring[i2],ring[k],end+UP*0.14,(In(zone,A(0,1,3,4,5,7))?moss:col.lightened(0.17)),UP);
				}
			}
			prev=ring;
		}
		if(lod==0&&In(zone,A(2,6))){
			for(long _i3=0,_i3e=4;_i3<_i3e;_i3++){
				Var i3=_i3;
				Var v2=RT.rotated(UP,i3*2.39);
				Var pos=v2*0.932-UP*0.171;
				m.tube(pos,pos+UP*rng.randf_range(0.94,2.61),0.374,0.352,col.darkened(rng.randf_range(0.041,0.214)),6);
			}
		}
		return default;
	}
}
}
