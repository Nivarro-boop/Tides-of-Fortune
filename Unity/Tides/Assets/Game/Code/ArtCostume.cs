#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtCostume : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var UP=Vector3.UP;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var Z=Vector3.ZERO;
	public static readonly Var GOLD=Col("fbc757");
	public static readonly Var METAL=Col("b8772e");
	public static readonly Var BLACK=Col("201d26");
	public static readonly Var BRASS=Col("ed9e39");
	public static readonly Var HONEY=Col("eaaa63");
	public static readonly Var SILK=Col("ffe7bb");
	public static readonly Var LEATHER=Col("632f23");
	public static readonly Var CORD=Col("ad7949");
	public static readonly Var INK=Col("1b2634");
	public static readonly Var ROSE=Col("ae312b");

	public ArtCostume()
	{
	}
	public static ArtCostume New()=>new ArtCostume();

	public static Var decorate(Var m,Var index,Var l,Var gear)
	{
		index=toint(index);
		Var skin=Col(SimBook.SKINS[l[0]]);
		Var hair=Col(SimBook.HAIR[l[1]]);
		Var hat=l[2];
		Var outfit=l[3];
		Var coat=Col(SimBook.COLORS[l[4]]);
		Var accent=Col(SimBook.COLORS[l[5]]);
		Var face=l[6];
		Var hairdo=l[7];
		Var side=(In(index,A(3,4,7,8,12))?((Var)(-1)):((Var)1));
		Var cloth=(outfit!=1?coat:Col("f4dbae"));
		Var piping=(In(outfit,A(0,3))?GOLD:accent.lightened(0.13));
		{
			Var t1_=index;
			if(t1_==0){
				// Tied sash and hanging ends, worn leather satchel and brass corners.
				for(long _i=0,_ie=3;_i<_ie;_i++){
					Var i=_i;
					Var p=UP*(-0.059+0.026*i);
					m.hoops(A(p,p+UP*0.029),A(Vec2(0.319+i*0.004,0.235),Vec2(0.318+i*0.004,0.239)),A(accent.darkened(i*0.069)),14);
				}
				Var knot=Vec3(-0.277,-0.032,-0.114);
				m.ball(knot,Vec3(0.084,0.081,0.104),accent.lightened(0.075),8,4);
				Var pouch=Vec3(0.258,0.052,0.134);
				m.box(pouch,Vec3(0.194,0.214,0.183),LEATHER,UP*(-0.39));
				m.box(pouch+UP*0.063,Vec3(0.218,0.106,0.201),Col("884928"),UP*(-0.39));
				m.ball(pouch+Vec3(0.086,0.008,0.062),Vector3.ONE*0.031,BRASS,6,3);
			}
			else if(t1_==1){
				Var seam=Vec3(0.216,0.451,0.172);
				for(long _i2=0,_i2e=3;_i2<_i2e;_i2++){
					Var i2=_i2;
					Var collar=Vec3(0,0.43-i2*0.049,-0.209-i2*0.01);
					m.tri(collar-RT*(0.092-i2*0.016),collar+RT*(0.092-i2*0.016),collar+Vec3(-0.013,-0.106,-0.011),SILK.darkened(0.047*i2),-BK);
				}
				foreach(Var s in Iter(A(-1,1))){
					Var edge=Vec3(s*0.221,0.483,-0.145);
					Var middle=Vec3(s*0.139,0.341,-0.214);
					Var bottom=Vec3(s*0.041,0.046,-0.218);
					m.beam(edge,middle,0.017,piping);
					m.beam(middle,bottom,0.016,piping);
					Var side0=Vec3(s*0.254,0.088,0.043);
					Var side1=Vec3(s*0.299,0.353,0.106);
					m.beam(side0,side1,0.017,cloth.darkened(0.28));
					m.beam(side1,Vec3(s*0.128,0.455,0.135),0.018,piping);
					if(outfit==3){
						for(long _j=0,_je=3;_j<_je;_j++){
							Var j=_j;
							m.rope(Vec3(s*0.152,0.289-j*0.064,-0.195),Vec3(s*0.282,0.33-j*0.045,-0.106),0.012,0.036,GOLD,4);
						}
					}
				}
				if(outfit!=1){
					m.beam(seam,Vec3(-0.21,0.033,0.182),0.102,LEATHER,0.045);
					m.beam(Vec3(0.177,0.423,0.207),Vec3(-0.113,0.121,0.219),0.023,CORD);
					Var med=Vec3(-0.172,0.284,-0.201);
					m.tube(med,med-BK*0.02,0.057,0.054,METAL,9);
					m.star(med-BK*0.026,RT*0.05,UP*0.053,5,GOLD);
				}
				if(gear[1]==11){
					for(long _i3=0,_i3e=3;_i3<_i3e;_i3++){
						Var i3=_i3;
						Var v=Vec3(0,0.097+i3*0.084,-0.208);
						m.box(v,Vec3(0.343+i3*0.051,0.077,0.06),Col("458888"));
						m.box(v-UP*0.03,Vec3(0.348+i3*0.051,0.015,0.064),GOLD);
					}
				}
			}
			else if(t1_==2){
				foreach(Var s2 in Iter(A(-1,1))){
					Var brow=Vec3(s2*0.105,0.313,-0.227);
					m.tube(brow-RT*s2*0.065-UP*0.013,brow+RT*s2*0.069+UP*0.013+BK*0.022,0.018,0.009,hair.darkened(0.2),5);
					Var ear=Vec3(0.264*s2,0.205,-0.048);
					m.ball(ear,Vec3(0.036,0.045,0.015),skin.darkened(0.29),6,4);
					for(long _k=0,_ke=3;_k<_ke;_k++){
						Var k=_k;
						Var p2=Vec3(s2*(0.199+k*0.024),0.343,0.014-k*0.047);
						m.ball(p2,Vec3(0.061,0.114+0.019*k,0.071),hair.lerp(Col("482d22"),k*0.05),7,4,Vec3(-0.21,0,0.12*s2));
					}
					Var cheek=Vec3(s2*0.158,0.182,-0.19);
					if(face==0){
						for(long _j2=0,_j2e=3;_j2<_j2e;_j2++){
							Var j2=_j2;
							m.ball(cheek+Vec3(s2*(j2-1)*0.024,(j2%2)*0.017,(j2-1)*0.018),Vector3.ONE*0.006,skin.darkened(0.245),4,2);
						}
					}
				}
				if(face==0){
					m.beam(Vec3(-0.057,0.125,-0.208),Vec3(0.019,0.114,-0.222),0.012,Col("824031"));
					m.beam(Vec3(0.018,0.114,-0.222),Vec3(0.061,0.128,-0.212),0.011,Col("824031"));
				}
			}
			else if(t1_==3||t1_==5){
				if(In(outfit,A(0,3))){
					Var p3=Vec3(side*0.014,0.039,0);
					m.ball(p3,Vec3(0.167,0.05,0.162),piping,8,3);
					Var n=(outfit==3?((Var)7):((Var)5));
					foreach(Var j3 in Iter(n)){
						Var a=(j3/(n-1.0)-0.5)*2.12;
						Var q=p3+Vec3(cos(a)*0.149*side,-0.015,sin(a)*0.144);
						m.tube(q,q+Vec3(side*0.025,-0.083-0.017*(j3%2),0),0.018,0.021,GOLD,5);
					}
				}
				else{
					for(long _k2=0,_k2e=2;_k2<_k2e;_k2++){
						Var k2=_k2;
						m.cylinder(UP*(-0.19-k2*0.067),0.034,0.124,accent,8,0.12);
					}
				}
			}
			else if(t1_==4||t1_==6){
				for(long _j4=0,_j4e=2;_j4<_j4e;_j4++){
					Var j4=_j4;
					m.cylinder(UP*(-0.218+j4*0.044),0.017,0.115+j4*0.007,(j4==0?HONEY:METAL),8);
				}
				for(long _j5=0,_j5e=3;_j5<_j5e;_j5++){
					Var j5=_j5;
					Var f=Vec3(0.023*side,-0.322+j5*0.038,-0.081);
					m.ball(f,Vec3(0.068,0.026,0.043),skin,6,3);
				}
				if(gear[2]==17&&index==6)m.ball(Vec3(0.11,-0.184,0),Vector3.ONE*0.056,Col("28d796"),6,3);
			}
			else if(t1_==7||t1_==9){
				m.tube(UP*(-0.086),UP*(-0.132),0.146,0.141,LEATHER.darkened(0.136),8);
				m.tube(UP*(-0.119),UP*(-0.134),0.143,0.142,BRASS,8);
			}
			else if(t1_==8||t1_==10){
				Var p4=UP*(-0.261);
				m.cylinder(p4,0.048,0.126,LEATHER,8);
				m.box(p4+Vec3(0,0.022,-0.143),Vec3(0.055,0.044,0.022),LEATHER);
				m.cylinder(UP*(-0.014),0.026,0.163,HONEY,9);
				m.tube(Vec3(0,-0.155,-0.105),Vec3(0,-0.181,-0.117),0.042,0.036,METAL,6);
			}
			else if(t1_==11){
				foreach(Var s3 in Iter(A(-1,1))){
					Var center=Vec3(s3*0.105,0,0.012);
					m.ball(center+Vec3(0,0.001,0.011),Vec3(0.043,0.053,0.017),SILK,8,5);
					m.ball(center,Vec3(0.034,0.046,0.018),Col("704225"),8,4);
					m.ball(center+Vec3(0.003,0.001,-0.014),Vec3(0.024,0.039,0.013),BLACK,7,4);
					m.ball(center+Vec3(0.012,0.019,-0.023),Vector3.ONE*0.011,Color.WHITE,6,4);
				}
			}
			else if(t1_==12){
				for(long _i4=0,_i4e=6;_i4<_i4e;_i4++){
					Var i4=_i4;
					m.tube(Vec3(0,0,i4*0.035-0.091),Vec3(0,0,i4*0.035-0.074),0.041,0.041,CORD,6);
				}
				foreach(Var s4 in Iter(A(-1,1)))m.tube(Vec3(s4*0.018,0,-0.146),Vec3(s4*0.023,0,-0.211),0.046,0.037,BRASS,6);
				if(gear[0]==13)m.ball(Vec3(0,0.118,-0.125),Vector3.ONE*0.064,Col("72f5d0"),6,4);
			}
			else if(t1_==14){
				if(In(hat,A(0,4))){
					for(long _i5=0,_i5e=2;_i5<_i5e;_i5++){
						Var i5=_i5;
						Var prev=Z;
						for(long _j6=0,_j6e=25;_j6<_j6e;_j6++){
							Var j6=_j6;
							Var az=TAU*j6/24;
							Var f2=pow(0.5+0.5*cos(az*3),1.25);
							Var r=0.335+0.211*f2;
							Var p5=Vec3(sin(az)*r,0.156-0.175*f2-0.022*i5,cos(az)*r);
							if(T(j6))m.tube(prev,p5,0.008,0.008,(i5==0?METAL:GOLD),4,false);
							prev=p5;
						}
					}
					m.cylinder(UP*(-0.077),0.049,0.291,accent,14,0.304);
					m.plane_disc(Vec3(0,0.096,-0.369),RT*0.074,UP*0.081,METAL,10);
					m.star(Vec3(0,0.099,-0.375),RT*0.069,UP*0.078,6,GOLD,0.534);
				}
				if(hat==1){
					foreach(Var s5 in Iter(A(-1,1))){
						Var start=Vec3(0.132*s5,-0.082,-0.274);
						m.tube(start,start+Vec3(0.079*s5,0.02,0.032),0.012,0.011,GOLD,5);
					}
				}
				if(hat==3){
					m.ring(Vec3(0,0.101,-0.283),BK,0.068,0.018,GOLD,10);
					m.star(Vec3(0,0.105,-0.289),RT*0.048,UP*0.047,5,HONEY);
				}
			}
		}
		return default;
	}
}
}
