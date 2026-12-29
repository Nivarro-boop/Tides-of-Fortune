#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtShip : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public const double Y=SimBook.DECK;
	public static readonly Var UP=Vector3.UP;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var DARK=Col("362331",ArtMatter.BEAM/255.0);
	public static readonly Var KEEL=Col("48272a",ArtMatter.BEAM/255.0);
	public static readonly Var WOOD=Col("82402b",ArtMatter.BEAM/255.0);
	public static readonly Var OAK=Col("ae6338",ArtMatter.BEAM/255.0);
	public static readonly Var PLANK=Col("cb884c",ArtMatter.PLANK/255.0);
	public static readonly Var LIGHT=Col("e7a761",ArtMatter.BEAM/255.0);
	public static readonly Var METAL=Col("26333d",ArtMatter.IRON/255.0);
	public static readonly Var ROPE=Col("624638",ArtMatter.ROPE/255.0);
	public static readonly Var GOLD=Col("ecb64e",ArtMatter.BRASS/255.0);
	public static readonly Var BONE=Col("ffe2a1",ArtMatter.PAINT/255.0);
	public static readonly Var EMBER=Col("ffb749");
	public static readonly Var CANVAS=Col("ffe7b0",ArtMatter.CANVAS/255.0);
	public static readonly Var ZS=A(-0.545,-0.51,-0.45,-0.39,-0.32,-0.23,-0.12,0.0,0.12,0.225,0.30,0.37,0.425,0.475);
	public static readonly Var WS=A(0.018,0.16,0.439,0.687,0.844,0.953,0.998,1.01,1.0,0.976,0.932,0.876,0.78,0.69);
	public static readonly Var HEEL=A(0.63,0.45,0.278,0.157,0.086,0.049,0.035,0.024,0.035,0.059,0.092,0.14,0.223,0.32);
	// Baustellen schweben auf einem Floß. Actors hebt sie um LIFT an.
	public const double LIFT=1.05;
	public Var kind=0;
	public Var length_m=0.0;
	public Var width=0.0;
	public Var flag=0;
	public Var trim=Col();
	public Var dye=Col();
	public Var accent=Col();
	public Var @base=Col();
	public Var suit=0;
	public Var lod=0;
	public Var h;
	public Var sails;
	public Var banners;
	public Var pivots;
	public Var rolls;
	public Var stage;

	public ArtShip()
	{
		h=(Var)ArtForge.New();
		sails=(Var)ArtForge.New();
		banners=(Var)ArtForge.New();
		pivots=Pack2();
		rolls=Pack2();
		stage=toint(SimBook.BUILT);
	}
	public static ArtShip New(Var p0,Var p1){var o=new ArtShip();o._init(p0,p1);return o;}
	public static ArtShip New(Var p0,Var p1,Var p2){var o=new ArtShip();o._init(p0,p1,p2);return o;}
	public static ArtShip New(Var p0,Var p1,Var p2,Var p3){var o=new ArtShip();o._init(p0,p1,p2,p3);return o;}

	public Var _init(Var index,Var design)=>_init(index,design,((Var)0),((Var)SimBook.BUILT));
	public Var _init(Var index,Var design,Var detail)=>_init(index,design,detail,((Var)SimBook.BUILT));
	public Var _init(Var index,Var design,Var detail,Var progress)
	{
		index=toint(index);detail=toint(detail);progress=toint(progress);
		stage=toint(clampi(progress,0,SimBook.BUILT));
		kind=toint(clampi(index,0,5));
		length_m=tofloat(SimBook.LENGTH[kind]);
		width=tofloat(SimBook.WIDTH[kind]*0.5);
		suit=toint(design[1]);
		flag=toint(design[2]);
		@base=ArtMatter.dye(Col(SimBook.COLORS[design[0]]),ArtMatter.PAINT);
		trim=Col(SimBook.COLORS[design[3]]);
		accent=(suit!=3?GOLD:BONE);
		dye=A(CANVAS,Col("ffe9c2"),Col("354259"),Col("bf4732"))[suit];
		lod=toint(detail);
		return default;
	}

	public Var build()
	{
		if(stage<SimBook.BUILT){
			_yard();
			return A(h.arrays(),sails.arrays(),banners.arrays());
		}
		_hull();
		if(lod<2)_deck();
		_rig();
		if(lod<2){
			_beak();
			_galleries();
		}
		if(lod==0)_outfit();
		Var canvas=sails.arrays();
		canvas[Mesh.ARRAY_TEX_UV2]=rolls;
		Var hull=h.arrays();
		pivots.resize(h.verts.size());
		hull[Mesh.ARRAY_TEX_UV2]=pivots;
		return A(hull,canvas,banners.arrays());
	}

	// Bauplatz mit Floß, Stapelblöcken und Gerüst. Je Bauphase wächst das Boot.
	public Var _yard()
	{
		Var water=-LIFT;
		Var half=width+0.45;
		Var reach=length_m*0.78;
		Var logs=maxi(5,roundi(half*2.0/0.44));
		foreach(Var i in Iter(logs)){
			Var x=lerpf(-half+0.2,half-0.2,tofloat(i)/(logs-1));
			Var col=A(WOOD,KEEL,OAK)[i%3];
			h.tube(Vec3(x,water+0.13,-reach),Vec3(x,water+0.13,reach),0.22,0.22,col,7);
		}
		foreach(Var z in Iter(A(-0.9,-0.3,0.3,0.9)))h.box(Vec3(0,water+0.37,z*reach),Vec3(half*2.0,0.1,0.3),PLANK);
		Var deck_top=water+0.43;
		foreach(Var i2 in Iter(A(2,5,8,11))){
			Var z2=ZS[i2]*length_m;
			Var bottom=_chine(i2,1,0).y;
			h.box(Vec3(0,(deck_top+bottom)*0.5,z2),Vec3(0.62,bottom-deck_top,0.5),KEEL);
			h.box(Vec3(0,bottom-0.05,z2),Vec3(1.1,0.1,0.6),OAK);
		}
		// Holzstapel am Heck, Sägebock am Bug, Kiste und Fass in den Ecken.
		Var pile=Vec3(0,deck_top,reach*0.9);
		for(long _row=0,_rowe=3;_row<_rowe;_row++){
			Var row=_row;
			foreach(Var j in Iter(4-row)){
				Var z3=pile.z+(j-(3-row)*0.5)*0.3-0.15;
				h.tube(Vec3(-half*0.62,pile.y+0.15+row*0.27,z3),Vec3(half*0.62,pile.y+0.15+row*0.27,z3),0.14,0.14,A(OAK,WOOD,LIGHT)[(j+row)%3],7);
			}
		}
		Var saw=Vec3(0,deck_top,-reach*0.9);
		foreach(Var side in Iter(A(-1,1))){
			foreach(Var e in Iter(A(-1,1)))h.beam(saw+Vec3(e*0.45,0,side*0.3),saw+Vec3(e*0.45,0.72,side*0.1),0.08,WOOD);
		}
		h.box(saw+Vec3(0,0.74,0),Vec3(1.2,0.12,0.42),OAK);
		ArtGarden.crate(h,Vec3(-half*0.62,deck_top,-reach*0.9),0.8);
		ArtGarden.barrel(h,Vec3(half*0.65,deck_top,-reach*0.9),0.75);
		if(stage>=1){
			Var prev=Vector3.ZERO;
			foreach(Var i3 in Iter(ZS.size())){
				Var k=Vec3(0,_chine(i3,1,0).y-0.02,ZS[i3]*length_m*0.9);
				if(i3>0)h.beam(prev,k,0.24,KEEL);
				prev=k;
			}
			h.beam(Vec3(0,_chine(0,1,0).y,ZS[0]*length_m*0.9),Vec3(0,Y+0.57,-length_m*0.545),0.2,OAK);
			h.beam(Vec3(0,_chine(13,1,0).y,ZS[13]*length_m*0.9),Vec3(0,Y-0.1,length_m*0.489),0.2,OAK);
			// Gerüst links und rechts.
			foreach(Var side2 in Iter(A(-1,1))){
				Var x2=side2*(width+0.32);
				Var posts=A(-0.36,-0.08,0.2,0.42);
				foreach(Var z4 in Iter(posts))h.beam(Vec3(x2,deck_top,z4*length_m),Vec3(x2,Y+1.25,z4*length_m),0.1,WOOD);
				h.box(Vec3(x2-side2*0.05,Y-0.35,0.03*length_m),Vec3(0.36,0.07,length_m*0.8),PLANK);
				h.beam(Vec3(x2,Y+0.9,-0.36*length_m),Vec3(x2,Y+0.9,0.42*length_m),0.07,WOOD);
			}
		}
		if(stage>=2){
			for(long _i4=1,_i4e=L(ZS.size()-1);_i4<_i4e;_i4++){
				Var i4=_i4;
				foreach(Var side3 in Iter(A(-1,1))){
					for(long _j2=0,_j2e=7;_j2<_j2e;_j2++){
						Var j2=_j2;
						h.beam(_chine(i4,side3,j2),_chine(i4,side3,j2+1),0.11,(j2%2==0?OAK:WOOD));
					}
				}
				h.beam(_chine(i4,-1,7),_chine(i4,1,7),0.08,WOOD);
			}
			foreach(Var side4 in Iter(A(-1,1))){
				foreach(Var level in Iter(A(3,7))){
					for(long _i5=1,_i5e=L(ZS.size()-2);_i5<_i5e;_i5++){
						Var i5=_i5;
						h.beam(_chine(i5,side4,level),_chine(i5+1,side4,level),0.07,LIGHT);
					}
				}
			}
		}
		if(stage>=3){
			_hull();
			// Mastbaum und Segeltuchrollen liegen schon an Deck bereit.
			h.tube(Vec3(-0.35,Y+0.16,-length_m*0.3),Vec3(-0.35,Y+0.16,length_m*0.3),0.12,0.09,WOOD,8);
			for(long _k2=0,_k2e=2;_k2<_k2e;_k2++){
				Var k2=_k2;
				Var roll=Vec3(0.35+k2*0.36,Y+0.2,length_m*0.05);
				h.tube(roll-BK*0.6,roll+BK*0.6,0.17,0.17,CANVAS,9);
			}
		}
		return default;
	}

	public Var _width(Var t)
	{
		t=tofloat(t);
		for(long _i=1,_ie=L(ZS.size());_i<_ie;_i++){
			Var i=_i;
			if(t<=ZS[i])return tofloat(width*lerpf(WS[i-1],WS[i],inverse_lerp(ZS[i-1],ZS[i],t)));
		}
		return tofloat(width*WS[-1]);
	}

	public Var _chine(Var i,Var side,Var level)
	{
		i=toint(i);side=tofloat(side);level=toint(level);
		Var z=ZS[i]*length_m;
		Var y=Y;
		Var w=WS[i]*width*side;
		Var f=HEEL[i]*(1.0+0.082*kind);
		if(In(level,A(4,5,6,7,8))&&i>=10)f+=0.074*kind*(i-10)/3.0;
		{
			Var t1_=level;
			if(t1_==0)return Vec3(w*0.18,-0.84+f,z*0.86);
			else if(t1_==1)return Vec3(w*0.69,-0.29+f*0.86,z*0.93);
			else if(t1_==2)return Vec3(w*0.86,0.19+f*0.45,z*0.96);
			else if(t1_==3)return Vec3(w*0.92,0.36+f*0.7,z*0.973);
			else if(t1_==4)return Vec3(w*1.012,y-0.47+f*0.68,z*0.988);
			else if(t1_==5)return Vec3(w*1.014,y-0.36+f*0.68,z*0.99);
			else if(t1_==6)return Vec3(w*1.015,y-0.12+f*0.58,z*0.999);
			else if(t1_==7)return Vec3(w,y+f,z);
			else if(t1_==8)return Vec3(w*1.012,y+f+0.105,z);
		}
		return Vec3(w,y,z);
	}

	public Var _hull()
	{
		Var fine=lod==0;
		if(T(fine))ArtAtelier.stamp(h,((Var)("Carvel%d"))%kind,D("Lacquer",@base,"Stripe",accent));
		Var colors=A(KEEL,Col("953b27",ArtMatter.PAINT/255.0),GOLD,@base.darkened(0.13),GOLD,WOOD,@base,accent);
		foreach(Var side in Iter(A(-1,1))){
			for(long _i=0,_ie=L(ZS.size()-1);_i<_ie;_i++){
				Var i=_i;
				if(!T(fine)){
					for(long _j=0,_je=8;_j<_je;_j++){
						Var j=_j;
						Var p=_chine(i,side,j);
						Var q=_chine(i+1,side,j);
						Var col=colors[j];
						if(i%2==1&&In(j,A(3,5)))col=col.lightened(0.045);
						h.quad(p,q,_chine(i+1,side,j+1),_chine(i,side,j+1),col,RT*side);
					}
				}
				Var a=_chine(i,side,8);
				Var b=_chine(i+1,side,8);
				Var aa=_chine(i,side,9);
				Var bb=_chine(i+1,side,9);
				if(!T(fine))h.quad(a,b,bb,aa,WOOD,-RT*side);
				if(lod<2){
					h.beam(a,b,0.1,KEEL);
					if(i<4||i>=9||(kind>=2&&i!=7)){
						Var rail=0.37+0.04*kind;
						h.beam(a+UP*rail,b+UP*rail,0.103,OAK);
						h.beam(a,a+UP*(rail+0.1),0.127,WOOD);
						h.box(a+UP*(rail+0.12),Vec3(0.15,0.1,0.15),GOLD);
						if(i==ZS.size()-2)h.beam(b,b+UP*(rail+0.1),0.127,WOOD);
						if(lod==0){
							h.beam(a+UP*rail*0.39,b+UP*rail*0.39,0.048,@base);
							h.beam(a+UP*(rail+0.05),b+UP*(rail+0.05),0.037,accent);
							Var n=ceili(a.distance_to(b)/0.67);
							for(long _j2=1,_j2e=L(n);_j2<_j2e;_j2++){
								Var j2=_j2;
								Var t=a.lerp(b,tofloat(j2)/n);
								h.beam(t,t+UP*rail,0.069,KEEL);
							}
						}
					}
					Var lip=RT*side*0.028;
					h.beam(_chine(i,side,5)+lip,_chine(i+1,side,5)+lip,0.066,KEEL);
					h.beam(_chine(i,side,6)+lip,_chine(i+1,side,6)+lip,0.051,GOLD);
					if(In(i,A(3,5,7,9,11,12))&&lod==0){
						h.beam(_chine(i,side,3)+lip,a+lip,0.143,WOOD);
						h.beam(_chine(i,side,3)+lip*3,a+lip*3,0.049,GOLD);
					}
				}
			}
			if(!T(fine)){
				for(long _j3=0,_j3e=8;_j3<_j3e;_j3++){
					Var j3=_j3;
					Var idx=(side==1?ZS.size()-1:((Var)0));
					h.quad(_chine(idx,-1,j3),_chine(idx,1,j3),_chine(idx,1,j3+1),_chine(idx,-1,j3+1),colors[j3],BK*side);
				}
			}
		}
		if(!T(fine)){
			for(long _i2=0,_i2e=L(ZS.size()-1);_i2<_i2e;_i2++){
				Var i2=_i2;
				Var a2=Vec3(0,Y,ZS[i2]*length_m);
				Var b2=Vec3(0,Y,ZS[i2+1]*length_m);
				h.quad(a2-RT*width*WS[i2],a2+RT*width*WS[i2],b2+RT*width*WS[i2+1],b2-RT*width*WS[i2+1],PLANK,UP);
			}
		}
		Var bowsprit=Vec3(0,Y+0.91+0.2*kind,-length_m*(0.62+kind*0.016));
		h.tube(Vec3(0,Y+0.03,-length_m*0.32),bowsprit,0.12+kind*0.02,0.077,WOOD,8);
		h.tube(bowsprit,bowsprit+Vec3(0,0.06,-0.22),0.095,0.072,accent,7);
		h.beam(Vec3(0,-0.3,-length_m*0.465),Vec3(0,Y+0.57,-length_m*0.545),0.15,OAK);
		h.beam(Vec3(0,-0.42,length_m*0.48),Vec3(0,Y-0.26,length_m*0.489),0.14,DARK,0.42);
		if(lod<2){
			foreach(Var side2 in Iter(A(-1,1))){
				h.rope(bowsprit,Vec3(side2*width*0.7,Y+0.25,-length_m*0.35),0.027,0.08,ROPE,4);
				for(long _i3=1,_i3e=4;_i3<_i3e;_i3++){
					Var i3=_i3;
					Var t2=-0.42+i3*0.045;
					Var p2=Vec3(side2*_width(t2),Y-0.04,t2*length_m);
					h.beam(p2,p2+Vec3(0,0.45,-0.09),0.07,accent);
				}
			}
		}
		return default;
	}

	public Var _wheel_vertices(Var start,Var y)
	{
		start=toint(start);y=tofloat(y);
		pivots.resize(h.verts.size());
		for(long _i=L(start),_ie=L(h.verts.size());_i<_ie;_i++){
			Var i=_i;
			pivots[i]=Vec2(3.0,y);
		}
		return default;
	}

	public Var _deck()
	{
		Var s=length_m;
		foreach(Var side in Iter(A(-1,1))){
			Var count=SimBook.GUNS[kind];
			foreach(Var i in Iter(count)){
				Var t=(count==1?((Var)(-0.1)):lerpf(-0.255,0.25,tofloat(i)/(count-1)));
				Var w=_width(t);
				Var p=Vec3(side*(w-0.21),Y+0.18,s*t);
				if(lod==0){
					Var gun_start=h.verts.size();
					h.push(p-UP*0.18,UP*(side<0?PI:((Var)0.0)));
					ArtAtelier.stamp(h,"Tidecaller",D("Gilt",accent));
					h.pop();
					// UV2 der Geschütze: x = 4 + Abstand des Schildzapfens von der Mittellinie / 10, y = Seite × (50 + Lage
					// längs). Daraus schwenkt carpentry.shader jedes Rohr um seinen eigenen Zapfen (Zielansicht).
					pivots.resize(h.verts.size());
					for(long _k=L(gun_start),_ke=L(h.verts.size());_k<_ke;_k++){
						Var k=_k;
						pivots[k]=Vec2(4.0+absf(w-0.275)*0.1,side*(50.0+s*t));
					}
				}
				else{
					h.box(p,Vec3(0.68,0.26,0.44),WOOD);
					Var dir=Vec3(side,0.08,0);
					h.tube(p-dir*0.43+UP*0.23,p+dir*0.76+UP*0.23,0.195,0.14,METAL,8);
					h.tube(p+dir*0.66+UP*0.23,p+dir*0.79+UP*0.23,0.163,0.16,DARK,8);
				}
				if(kind>=2){
					Var port=Vec3(w*side,Y-0.22,t*s);
					h.box(port,Vec3(0.12,0.32,0.42),DARK);
					h.box(port+RT*side*0.048,Vec3(0.054,0.18,0.28),EMBER);
				}
			}
			Var bitt=Vec3(side*width*0.63,Y+0.38,0.412*s);
			h.tube(bitt-UP*0.35,bitt+UP*0.89,0.065,0.048,KEEL,6);
			_lamp(bitt+UP*0.82);
		}
		if(kind>=2){
			Var ext=kind*0.11;
			Var p2=Vec3(0,Y+0.58+ext*0.32,s*0.388);
			h.box(p2,Vec3(width*1.37,1.16+ext*0.64,s*0.12),@base.darkened(0.25));
			Var roof=p2+UP*(0.6+ext*0.32);
			h.box(roof,Vec3(width*1.51,0.14,s*0.15),GOLD);
			h.box(roof+UP*0.1,Vec3(width*1.47,0.123,s*0.149),WOOD);
			for(long _i2=L(-kind),_i2e=L(kind+1);_i2<_i2e;_i2++){
				Var i2=_i2;
				Var q=p2+Vec3(i2*width*0.56/kind,0.046,s*0.062);
				h.box(q,Vec3(0.355,0.61,0.096),DARK);
				h.box(q+BK*0.054,Vec3(0.26,0.46,0.05),EMBER);
				if(lod==0)h.box(q+BK*0.093,Vec3(0.035,0.47,0.018),WOOD);
			}
			foreach(Var side2 in Iter(A(-1,1))){
				h.box(p2+Vec3(side2*width*0.662,0,s*0.059),Vec3(0.12,1.42+ext*0.6,0.11),GOLD);
				h.box(p2+RT*width*0.688*side2,Vec3(0.12,0.45,s*0.071),EMBER);
			}
			h.box(p2-BK*s*0.061,Vec3(0.69,1.16,0.12),WOOD);
			h.box(p2-BK*s*0.061+RT*0.23,Vec3(0.115,0.13,0.18),GOLD);
			if(kind>=4){
				foreach(Var side3 in Iter(A(-1,1))){
					Var p1=roof+Vec3(width*0.67*side3,0.12,s*0.06);
					_lamp(p1+UP*0.15);
					h.beam(p1,p1-BK*s*0.12,0.088,OAK);
				}
			}
		}
		Var helm=Vec3(0,Y+0.94,s*0.184);
		h.beam(helm-UP*0.94,helm,0.178,KEEL);
		Var wheel_start=h.verts.size();
		h.ring(helm,BK,0.34,0.046,OAK,32);
		for(long _i3=0,_i3e=8;_i3<_i3e;_i3++){
			Var i3=_i3;
			Var angle=i3*TAU/8;
			h.tube(helm,helm+Vec3(cos(angle),sin(angle),0)*0.46,0.024,0.029,LIGHT,5);
		}
		h.tube(helm-BK*0.097,helm+BK*0.097,0.107,0.107,GOLD,16);
		_wheel_vertices(wheel_start,helm.y);
		if(kind>=1&&lod==0){
			foreach(Var side4 in Iter(A(-1,1))){
				Var p3=Vec3(side4*0.45*width,Y+0.04,-s*0.32);
				h.box(p3,Vec3(0.48,0.067,0.86),KEEL);
				for(long _j=0,_je=5;_j<_je;_j++){
					Var j=_j;
					h.box(p3+BK*(j-2)*0.16+UP*0.057,Vec3(0.45,0.06,0.066),OAK);
				}
			}
		}
		return default;
	}

	public Var _lamp(Var pos)
	{
		h.tube(pos,pos+UP*0.32,0.11,0.16,Col("ffcc67"),6);
		h.tube(pos-UP*0.06,pos+UP*0.02,0.16,0.13,METAL,6);
		h.tube(pos+UP*0.31,pos+UP*0.49,0.21,0.03,METAL,6);
		if(lod==0){
			for(long _i=0,_ie=4;_i<_ie;_i++){
				Var i=_i;
				Var v=Vec3(cos(i*PI*0.5),0,sin(i*PI*0.5));
				h.beam(pos+v*0.105,pos+v*0.159+UP*0.34,0.026,METAL);
			}
		}
		return default;
	}

	public Var _rig()
	{
		Var masts=A(A(A(-0.09,1.0)),A(A(-0.078,1.0)),A(A(-0.20,0.82),A(0.103,1.0)),A(A(-0.22,0.91),A(0.092,1.0)),A(A(-0.264,0.89),A(0.0,1.0),A(0.262,0.74)),A(A(-0.26,0.92),A(0.0,1.0),A(0.265,0.79)))[kind];
		Var height=A(5.55,7.53,9.4,11.56,13.2,15.2)[kind];
		Var prev=Vec3(0,Y+0.86+kind*0.21,-length_m*(0.62+kind*0.016));
		foreach(Var i in Iter(masts.size())){
			Var pair=masts[i];
			Var z=pair[0]*length_m;
			Var mast=Vec3(0,Y,z);
			Var size=height*pair[1];
			Var top=mast+UP*size;
			Var main_mast=pair[1]>0.99;
			h.tube(mast,top,0.107+0.022*kind,0.062+0.014*kind,WOOD,8);
			if(lod<2){
				h.cylinder(mast,0.33,0.195+kind*0.035,KEEL,8);
				h.cylinder(mast+UP*0.24,0.068,0.211+kind*0.036,GOLD,8);
				h.tube(top-UP*0.32,top+UP*0.03,0.093,0.093,accent,7);
				h.rope(prev,top-UP*0.37,0.026,0.18,ROPE,5);
				foreach(Var side in Iter(A(-1,1))){
					Var base_pos=Vec3(width*side*0.92,Y+0.18,z+length_m*0.086);
					Var pt=top-UP*size*0.27;
					h.rope(base_pos,pt,0.031,0.082,ROPE,4);
					if(kind>=1&&lod==0){
						Var b=base_pos-BK*(0.76+kind*0.15);
						h.rope(b,pt,0.028,0.082,ROPE,5);
						for(long _j=1,_je=L(8+kind*2);_j<_je;_j++){
							Var j=_j;
							Var f=j*0.74/(8+kind*2);
							h.tube(b.lerp(pt,f)-UP*0.06,base_pos.lerp(pt,f)-UP*0.06,0.016,0.016,ROPE,4,false);
						}
					}
				}
			}
			if(i==0&&kind>=1){
				Var a=prev+Vec3(0,0.13,0.4);
				Var b2=top-UP*size*0.25;
				Var c=mast+Vec3(0,0.97,-0.43);
				Var start=sails.verts.size();
				_jib(a,b2,c);
				if(kind>=4)_jib(a.lerp(c,0.42)-UP*0.15,b2-UP*size*0.14,c+Vec3(0,-0.23,0.16));
				for(long _k=L(start),_ke=L(sails.tex.size());_k<_ke;_k++){
					Var k=_k;
					{Var t2_=sails.tex;t2_[k]=Vec2(2,a.z);}
				}
			}
			if(T(main_mast)){
				Var start2=sails.verts.size();
				Var clew=mast+Vec3(0,1.72,length_m*(0.39-pair[0]));
				_jib(mast+UP*1.85,mast+UP*size*0.68,clew);
				for(long _k2=L(start2),_k2e=L(sails.tex.size());_k2<_k2e;_k2++){
					Var k2=_k2;
					{Var t3_=sails.tex;t3_[k2]=Vec2(3,z);}
					rolls[k2]=Vec2(sails.verts[k2].y,z);
				}
			}
			Var panels=(kind==0||(kind==2&&i==0)?((Var)1):(kind>=4&&i<2?((Var)3):((Var)2)));
			Var low=1.88+0.07*kind;
			Var high=size-0.82;
			Var span=(high-low)/panels;
			foreach(Var j2 in Iter(panels)){
				Var half=width*(T(main_mast)?((Var)1.12):((Var)0.974))*(1.0-j2*0.165);
				Var offset=(i%2==0?((Var)(-0.19)):((Var)(-0.07)));
				Var base_pos2=mast+UP*(low+span*j2)-BK*0.11;
				Var first=sails.tex.size();
				Var yard=h.verts.size();
				Var index=(T(main_mast)?((Var)1):((Var)0));
				_cloth(base_pos2,span*0.91,half,offset,T(main_mast)&&j2==0);
				for(long _k3=L(first),_k3e=L(sails.tex.size());_k3<_k3e;_k3++){
					Var k3=_k3;
					{Var t4_=sails.tex;t4_[k3]=Vec2(index,base_pos2.z);}
				}
				pivots.resize(h.verts.size());
				for(long _k4=L(yard),_k4e=L(h.verts.size());_k4<_k4e;_k4++){
					Var k4=_k4;
					pivots[k4]=Vec2(index+1,base_pos2.z);
				}
				if(lod==0){
					Var spur=base_pos2+UP*span*0.909;
					Var rad=(0.136+0.026*kind)*(1.0-0.31*tofloat(j2)/panels);
					foreach(Var v in Iter(A(-0.133,-0.048,0.03)))h.cylinder(spur+UP*v+BK*0.11,0.051,rad,Col("d4a871",ArtMatter.ROPE/255.0),8);
					foreach(Var side2 in Iter(A(-1,1))){
						Var tie=spur+Vec3(side2*half*0.89,0,-0.19).rotated(UP,offset);
						h.rope(tie,top-UP*0.22,0.016,0.09,ROPE,5);
						Var endp=Vec3(side2*_width(z/length_m+0.109)*0.82,Y+0.08,z+0.121*length_m);
						h.rope(tie,endp,0.018,0.07,Col("765333",ArtMatter.ROPE/255.0),5);
						h.ball(tie-UP*0.145,Vec3(0.075,0.139,0.089),WOOD,6,3);
					}
				}
			}
			if(T(main_mast)&&kind>0){
				Var nest=top-UP*(size*0.285);
				Var rad2=0.44+kind*0.079;
				h.tube(nest-UP*0.28,nest+UP*0.16,rad2*0.59,rad2,WOOD,10);
				h.cylinder(nest+UP*0.13,0.105,rad2*1.04,GOLD);
				if(lod==0){
					for(long _n=0,_ne=10;_n<_ne;_n++){
						Var n=_n;
						Var pt2=nest+Vec3(cos(TAU*n/10),0,sin(TAU*n/10))*rad2;
						h.beam(pt2+UP*0.15,pt2+UP*0.51,0.05,WOOD);
					}
					h.ring(nest+UP*0.51,UP,rad2,0.048,WOOD);
				}
			}
			_flag(top,0.92+kind*0.14,main_mast);
			prev=top;
		}
		if(lod<2){
			Var stern=Vec3(0,Y+0.22,length_m*0.45);
			h.rope(prev,stern,0.023,0.13,ROPE,5);
			h.tube(stern,stern+Vec3(0,3.3+kind*0.33,0.48),0.065,0.042,WOOD,7);
			_flag(stern+Vec3(0,3.26+kind*0.33,0.48),1.04+kind*0.13,true);
		}
		return default;
	}

	public Var _fabric(Var u,Var v,Var w,Var height)
	{
		u=tofloat(u);v=tofloat(v);w=tofloat(w);height=tofloat(height);
		Var bevel=0.019*sin(u*PI*5.0)*sin(PI*v);
		return Vec3(u*w*(1.0-v*0.074),height*v+0.089*height*(1.0-u*u)*(1.0-v),-height*(0.066+0.192*sin(v*PI*0.92)+bevel)*(1-0.3*u*u));
	}

	public Var _jib(Var a,Var b,Var c)
	{
		Var steps=(lod==0?((Var)11):((Var)4));
		Var top=a;
		Var low=a;
		for(long _i=1,_ie=L(steps+1);_i<_ie;_i++){
			Var i=_i;
			Var t=tofloat(i)/steps;
			Var next=a.lerp(b,t);
			Var bottom=a.lerp(c,t)+UP*(sin(t*PI)*0.31)+RT*(sin(t*PI)*0.46);
			Var col=(T(i%2)?dye.lerp(Col("ebca8b"),0.043*i/steps):dye.darkened(0.041));
			Var mid=top.lerp(low,0.51)+RT*sin((t-1.0/steps)*PI)*0.409;
			Var center=next.lerp(bottom,0.51)+RT*sin(t*PI)*0.409;
			sails.quad(top,next,center,mid,col,RT);
			sails.quad(mid,center,bottom,low,col.darkened(0.042),RT);
			foreach(Var side in Iter(A(-1,1))){
				Var q=RT*side*0.015;
				sails.quad(low+q,bottom+q,bottom.lerp(center,0.092)+q,low.lerp(mid,0.092)+q,@base,RT*side);
			}
			if(lod==0){
				h.tube(top,next,0.032,0.032,Col("966a41",ArtMatter.ROPE/255.0),4,false);
				h.tube(low,bottom,0.025,0.025,ROPE,4,false);
			}
			low=bottom;
			top=next;
		}
		h.tube(a,b,0.026,0.026,ROPE,5);
		h.rope(b,c,0.024,0.088,ROPE,6);
		while(rolls.size()<sails.verts.size()){
			Var v=sails.verts[rolls.size()];
			rolls.append(Vec2(lerpf(a.y,b.y,clampf((a.z!=b.z?inverse_lerp(a.z,b.z,v.z):((Var)0.0)),0.0,1.0)),v.x));
		}
		return default;
	}

	public Var _cloth(Var origin,Var height,Var half,Var twist,Var crest)
	{
		height=tofloat(height);half=tofloat(half);twist=tofloat(twist);crest=tobool(crest);
		Var rot=Vec3(0,twist,0);
		sails.push(origin,rot);
		h.push(origin,rot);
		Var cols=(lod==0?((Var)14):((Var)6));
		Var rows=(lod==0?((Var)9):(lod==1?((Var)6):((Var)3)));
		foreach(Var row in Iter(rows)){
			Var v=tofloat(row)/rows;
			Var t=tofloat(row+1)/rows;
			foreach(Var i in Iter(cols)){
				Var x=2.0*i/cols-1.0;
				Var r=2.0*(i+1)/cols-1.0;
				Var a=_fabric(x,v,half,height);
				Var b=_fabric(r,v,half,height);
				Var c=_fabric(r,t,half,height);
				Var d=_fabric(x,t,half,height);
				Var pigment=dye;
				if(suit==1&&(i%2==1))pigment=@base.lightened(0.05);
				if(suit==0&&(i==0||i==cols-1))pigment=@base;
				if(i%2==0)pigment=pigment.darkened(0.042);
				sails.quad(a,b,c,d,pigment.darkened(0.085*(1-v)),BK,pigment);
				if(lod==0&&In(i,A(1,cols-2))){
					foreach(Var sign_z in Iter(A(-1,1))){
						Var @out=BK*sign_z*0.009;
						Var l=(i==1?((Var)0.19):((Var)0.648));
						sails.quad(a.lerp(b,l)+@out,a.lerp(b,l+0.164)+@out,d.lerp(c,l+0.164)+@out,d.lerp(c,l)+@out,accent,BK*sign_z);
					}
				}
				if(lod==0&&i>1&&i<cols-1&&i%2==0){
					foreach(Var sign_z2 in Iter(A(-1,1))){
						Var out2=BK*sign_z2*0.007;
						sails.quad(a+out2,a+out2+RT*0.014,d+out2+RT*0.014,d+out2,pigment.darkened(0.17),BK*sign_z2);
					}
				}
				if(row==0||row==rows-1){
					Var low=(row==0?((Var)0.0):((Var)0.952));
					Var hi=(row==0?((Var)0.077):((Var)1.0));
					foreach(Var sign_z3 in Iter(A(-1,1))){
						Var out3=BK*sign_z3*0.018;
						sails.quad(_fabric(x,low,half,height)+out3,_fabric(r,low,half,height)+out3,_fabric(r,hi,half,height)+out3,_fabric(x,hi,half,height)+out3,(suit==0?@base:accent),BK*sign_z3);
						if(lod==2)break;
					}
				}
			}
		}
		Var left=_fabric(-1,1,half,height)-RT*0.23;
		Var right=_fabric(1,1,half,height)+RT*0.23;
		h.tube(left,right,0.062+kind*0.012,0.062+kind*0.012,WOOD,7);
		if(lod<2){
			h.tube(left,left+RT*0.175,0.082+kind*0.01,0.082+kind*0.01,accent,6);
			h.tube(right,right-RT*0.175,0.082+kind*0.01,0.082+kind*0.01,accent,6);
			foreach(Var side in Iter(A(-1,1))){
				Var x2=_fabric(side,0,half,height);
				h.rope(x2,_fabric(side,1,half,height),0.025,0.054,ROPE,4);
			}
		}
		if(T(crest)&&suit!=1){
			Var paint=(suit==0?@base:accent);
			_medallion(height,half,paint);
		}
		sails.pop();
		h.pop();
		while(rolls.size()<sails.verts.size()){
			Var v2=sails.verts[rolls.size()];
			rolls.append(Vec2(origin.y+height,origin.z-sin(twist)*v2.x));
		}
		return default;
	}

	public Var _medallion(Var height,Var w,Var col)
	{
		height=tofloat(height);w=tofloat(w);
		Var size=minf(height*0.345,w*0.44);
		foreach(Var side in Iter(A(-1,1))){
			Var bias=BK*side*0.052;
			Var prev=Vec2(0,size);
			Var middle=_fabric(0,0.52,w,height)+bias;
			for(long _i=1,_ie=17;_i<_ie;_i++){
				Var i=_i;
				Var t=i*TAU/16;
				Var next=Vec2(sin(t),cos(t))*size*(T(i%2)?((Var)0.30):(i%4==0?((Var)1.0):((Var)0.66)));
				Var a=_fabric(prev.x/w,0.52+prev.y/height,w,height)+bias;
				Var b=_fabric(next.x/w,0.52+next.y/height,w,height)+bias;
				sails.tri(middle,a,b,col,BK*side);
				prev=next;
			}
			sails.plane_disc(middle+BK*side*0.016,RT*size*0.135,UP*size*0.135,accent,10);
			for(long _i2=0,_i2e=24;_i2<_i2e;_i2++){
				Var i2=_i2;
				Var t2=i2*TAU/24;
				Var r=t2+TAU/24;
				Var a2=_fabric(sin(t2)*size*0.73/w,0.52+cos(t2)*size*0.73/height,w,height)+bias;
				Var b2=_fabric(sin(r)*size*0.73/w,0.52+cos(r)*size*0.73/height,w,height)+bias;
				Var c=_fabric(sin(r)*size*0.663/w,0.52+cos(r)*size*0.663/height,w,height)+bias;
				Var d=_fabric(sin(t2)*size*0.663/w,0.52+cos(t2)*size*0.663/height,w,height)+bias;
				sails.quad(a2,b2,c,d,col,side*BK);
			}
		}
		return default;
	}

	public Var _flag(Var pos,Var size,Var wide)
	{
		size=tofloat(size);wide=tobool(wide);
		Var first=banners.tex.size();
		Var length_flag=size*(T(wide)?((Var)1.67):((Var)1.39));
		Var high=size*(T(wide)?((Var)0.88):((Var)0.36));
		Var x=Vec3(-0.49,0,0.87);
		Var normal=x.cross(UP);
		for(long _j=0,_je=6;_j<_je;_j++){
			Var j=_j;
			Var v=tofloat(j)/6;
			Var t=tofloat(j+1)/6;
			Var a=pos+x*length_flag*v-UP*size*0.072*sin(v*PI);
			Var b=pos+x*length_flag*t-UP*size*0.072*sin(t*PI);
			Var c=b-UP*high*(T(wide)?((Var)1):1-t);
			Var d=a-UP*high*(T(wide)?((Var)1):1-v);
			banners.quad(a,b,c,d,trim,normal);
		}
		for(long _k=L(first),_ke=L(banners.tex.size());_k<_ke;_k++){
			Var k=_k;
			{Var t5_=banners.tex;t5_[k]=Vec2(pos.z,1);}
		}
		if(!T(wide))return default;
		Var center=pos+x*length_flag*0.44-UP*high*0.55;
		Var ink=(trim.get_luminance()<0.59?Col("fff0bd"):Col("273039"));
		foreach(Var k2 in Iter(A(-1,1))){
			Var c2=center+normal*0.018*k2;
			{
				Var t6_=flag;
				if(t6_==0||t6_==2||t6_==3)banners.star(c2,x*high*0.414,UP*high*0.404,A(8,5,5,4)[flag],ink,(flag!=3?((Var)0.46):((Var)0.6)));
				else if(t6_==1){
					banners.plane_disc(c2,x*high*0.313,UP*high*0.313,ink,14);
					banners.plane_disc(c2+normal*0.014*k2+x*high*0.13+UP*high*0.052,x*high*0.275,UP*high*0.275,trim,14);
				}
				else if(t6_==4){
					foreach(Var j2 in Iter(A(-1,0,1))){
						Var p=c2+UP*j2*high*0.19;
						banners.beam(p-x*high*0.39,p+x*high*0.39,high*0.062,ink);
					}
				}
				else if(t6_==5){
					foreach(Var e in Iter(A(-1,1)))banners.beam(c2-(UP+x*e)*high*0.26,c2+(UP+x*e)*high*0.26,high*0.115,ink);
				}
			}
		}
		for(long _k3=L(first),_k3e=L(banners.tex.size());_k3<_k3e;_k3++){
			Var k3=_k3;
			{Var t7_=banners.tex;t7_[k3]=Vec2(pos.z,1);}
		}
		return default;
	}

	public Var _beak()
	{
		Var prow=Vec3(0,Y+0.12,-length_m*0.531);
		Var scale_m=0.76+kind*0.127;
		h.push(prow,Vector3.ZERO,Vector3.ONE*scale_m);
		// Carved storm petrel takes flight on the stem.
		Var breast=Vec3(0,0.16,-0.39);
		Var head=Vec3(0,0.626,-0.856);
		h.tube(Vec3(0,-0.56,0.27),breast,0.114,0.254,WOOD,8);
		h.ball(breast,Vec3(0.242,0.41,0.34),GOLD,8,4,Vec3(-0.49,0,0));
		h.tube(breast,head,0.219,0.132,BONE,8);
		h.ball(head,Vec3(0.192,0.171,0.205),GOLD,9,5);
		h.tube(head+Vec3(0,0.017,-0.103),head+Vec3(0,-0.081,-0.405),0.127,0.007,Col("d28424",ArtMatter.BRASS/255.0),6);
		foreach(Var s in Iter(A(-1,1))){
			Var wingtip=Vec3(0.74*s,0.82,0.576);
			Var elbow=Vec3(0.532*s,0.69,0.073);
			Var edge=Vec3(0.217*s,-0.12,0.872);
			h.tri(breast,elbow,edge,Col("ac6429",ArtMatter.BEAM/255.0));
			h.tri(wingtip,elbow,edge,GOLD);
			h.beam(breast,elbow,0.104,BONE);
			h.beam(elbow,wingtip,0.086,BONE);
			for(long _j=0,_je=6;_j<_je;_j++){
				Var j=_j;
				Var a=breast.lerp(elbow,0.18+j*0.158);
				Var b=a+Vec3(s*(0.2-0.017*j),-0.269+0.088*j,0.62);
				h.tube(a,b,0.093,0.017,(j%2==0?GOLD:BONE),6);
			}
			Var eye=head+Vec3(s*0.155,0.04,-0.094);
			h.ball(eye,Vector3.ONE*0.055,METAL,6,3);
			h.ball(eye+RT*s*0.023,Vector3.ONE*0.032,Col("39e4ca"),6,3);
		}
		h.pop();
		foreach(Var side in Iter(A(-1,1))){
			Var last=prow+UP*0.22;
			for(long _i=1,_ie=6;_i<_ie;_i++){
				Var i=_i;
				Var t=0.2*i;
				Var x=lerpf(-0.53,-0.346,t);
				Var p=Vec3(side*(_width(x)+0.097),Y-0.033+0.39*(1-t)*(1-t)-0.07*sin(PI*t),x*length_m);
				h.beam(last,p,0.083,GOLD);
				if(In(i,A(3,5)))h.ball(p,Vector3.ONE*0.079,BONE,6,3);
				last=p;
			}
		}
		if(lod==0){
			Var az=-0.26;
			Var point=Vec3(-_width(az)-0.092,Y+0.076,length_m*az);
			h.push(point,Vec3(0.0,PI*0.5,-0.21),Vector3.ONE*(0.65+0.068*kind));
			h.ring(Vec3(0,0.226,0),BK,0.128,0.041,METAL,10);
			h.tube(Vec3(0,0.12,0),Vec3(0,-0.927,0),0.072,0.098,METAL,7);
			h.beam(Vec3(-0.39,-0.09,0),Vec3(0.39,-0.09,0),0.106,OAK);
			foreach(Var side2 in Iter(A(-1,1))){
				Var end=Vec3(side2*0.471,-0.571,0);
				h.tube(Vec3(0,-0.930,0),end,0.091,0.06,METAL,6);
				h.tri(end+Vec3(-0.18*side2,0.07,0),end+Vec3(0.106*side2,0.204,0),end-UP*0.18,METAL);
			}
			h.pop();
		}
		return default;
	}

	public Var _galleries()
	{
		Var s=length_m;
		Var end=Vec3(0,Y+0.21,s*0.478);
		Var w=width*0.704;
		h.beam(end-RT*w,end+RT*w,0.226,KEEL);
		foreach(Var j in Iter(A(-1,1))){
			Var q=end+RT*j*(w-0.119);
			h.beam(q+UP*0.143,q-UP*0.94,0.133,WOOD);
			h.beam(q+UP*0.225+BK*0.042,q-UP*0.82+BK*0.042,0.085,accent);
			h.beam(q+UP*0.21,end+UP*0.098,0.08,GOLD);
			h.beam(q-UP*0.617,end-UP*0.72,0.086,accent);
			if(lod==0){
				for(long _i=0,_ie=4;_i<_ie;_i++){
					Var i=_i;
					Var p=end+Vec3(j*(0.376+0.151*i),-0.334+0.039*i,0.133);
					h.tri(p+UP*0.104,p-UP*0.083,p+RT*j*0.232+UP*0.072,GOLD,BK);
				}
			}
		}
		h.plane_disc(end+Vec3(0,-0.283,0.114),RT*0.378,UP*0.39,@base,14);
		h.star(end+Vec3(0,-0.283,0.133),RT*0.341,UP*0.368,8,accent);
		if(kind<2)return default;
		Var y=Y+1.328+kind*0.068;
		Var aft=Vec3(0,y,s*0.455);
		h.box(aft,Vec3(w*2.15,0.135,0.49),KEEL);
		h.box(aft+Vec3(0,0.076,0),Vec3(w*2.19,0.074,0.526),accent);
		h.box(aft+UP*0.232,Vec3(w*2.08,0.216,0.328),@base);
		h.beam(aft+Vec3(-w,0.358,0),aft+Vec3(w,0.358,0),0.084,accent);
		for(long _i2=L(-kind),_i2e=L(kind+1);_i2<_i2e;_i2++){
			Var i2=_i2;
			Var x=i2*width*0.56/kind;
			Var q2=Vec3(x,Y+0.733+0.033*kind,s*0.458);
			h.box(q2+UP*0.269,Vec3(0.37,0.061,0.073),accent);
			h.box(q2-UP*0.328,Vec3(0.37,0.076,0.069),accent);
			if(lod==0){
				h.box(q2-UP*0.046,Vec3(0.311,0.037,0.088),DARK);
				h.box(q2,Vec3(0.032,0.63,0.081),DARK);
				foreach(Var side in Iter(A(-1,1)))h.beam(q2+RT*side*0.158+UP*0.25,q2+RT*side*0.158-UP*0.31,0.038,GOLD);
			}
		}
		foreach(Var side2 in Iter(A(-1,1))){
			Var q3=aft+Vec3(side2*w*0.972,0,0.12);
			h.tube(q3-UP*1.29,q3+UP*0.468,0.22,0.136,WOOD,8);
			for(long _j2=0,_j2e=5;_j2<_j2e;_j2++){
				Var j2=_j2;
				h.cylinder(q3-UP*1.02+UP*j2*0.338,0.066,0.217,accent,8);
			}
			_lamp(q3+UP*0.421);
			Var st=Vec3(w*side2*1.026,Y+0.21,s*0.288);
			for(long _j3=0,_j3e=5;_j3<_j3e;_j3++){
				Var j3=_j3;
				h.box(st+Vec3(0,j3*0.233,j3*0.196),Vec3(width*0.384,0.112,0.239),OAK);
			}
			foreach(Var k in Iter(A(-1,1))){
				Var a=st+Vec3(k*width*0.184,-0.069,0);
				h.beam(a,a+Vec3(0,0.997,0.851),0.103,DARK);
			}
		}
		if(kind>=4){
			Var up=Vec3(0,y+0.22,0.389*s);
			h.box(up,Vec3(width*0.938,0.339,1.19),@base.darkened(0.27));
			for(long _i3=0,_i3e=6;_i3<_i3e;_i3++){
				Var i3=_i3;
				Var q4=up+RT*(i3-2.5)*width*0.153+UP*0.216;
				h.box(q4,Vec3(width*0.121,0.09,0.99),Col("47757d",ArtMatter.PAINT/255.0));
				h.box(q4+RT*0.071*width,Vec3(0.061,0.126,1.153),GOLD);
			}
		}
		return default;
	}

	// Sichtbare Umbauten der Werft: Wimpel, Eisenbänder, Kugeln am Lukenrand und verzurrte Ladung.
	public Var refit(Var parts)
	{
		var gear=(Var)ArtForge.New();
		Var s=length_m;
		double k=kind.R;
		Var masts=A(-0.09,-0.078,0.103,0.092,0.0,0.0);
		Var heights=A(5.55,7.53,9.4,11.56,13.2,15.2);
		Var top=Vec3(0,Y+heights[kind],masts[kind]*s);
		foreach(Var i in Iter(mini(parts[0],3)))_flag(top-UP*heights[kind]*(0.13+0.075*i),0.62+0.1*k,false);
		if(parts[0]>3)_flag(Vec3(0,Y+1.02+0.2*k,-s*(0.62+k*0.016)),0.6+0.08*k,false);
		foreach(Var i in Iter(mini(parts[1],5))){
			Var rib=A(6,8,4,10,2)[i];
			foreach(Var side in Iter(A(-1,1))){
				Var lift=RT*side*0.05;
				foreach(Var j in Iter(6)){
					Var a=_chine(rib,side,j+2)+lift;
					gear.beam(a,_chine(rib,side,j+3)+lift,0.09+0.012*k,METAL,0.05);
					gear.ball(a+RT*side*0.03,Vector3.ONE*(0.032+0.004*k),GOLD,6,4);
				}
			}
		}
		Var hatch=Vec3(0,Y+0.021,s*(kind<=3?((Var)0.022):((Var)(-0.126))));
		double w=0.386+k*0.086,deep=0.456+k*0.086,r=0.066+0.007*k;
		foreach(Var i in Iter(mini(parts[2],5))){
			int row=(int)i.I;
			int n=row<4?6:4;
			for(int q=0;q<n;q++){
				double t=(q-(n-1)*0.5)*r*2.05;
				Var at=row<2||row==4?Vec3((row==1?-1:1)*(w+0.1+r),r+(row==4?r*1.6:0),t+(row==4?0:0)):Vec3(t,r,(row==2?1:-1)*(deep+0.09+r));
				gear.ball(hatch+at,Vector3.ONE*r,METAL,8,5);
			}
		}
		double big=0.5+k*0.05;
		foreach(Var i in Iter(mini(parts[3],5))){
			int n=(int)i.I;
			Var at=Vec3(width*A(0.5,-0.5,0.52,-0.5,0.5)[n],Y+0.01+(n<2?0:(n==4?big*0.95:0)),-s*A(0.295,0.295,0.19,0.19,0.295)[n]);
			if(n%2==0)ArtGarden.crate(gear,at,big*(n==4?0.75:0.94));
			else ArtGarden.barrel(gear,at,big);
		}
		return A(gear.arrays(),banners.arrays());
	}

	public Var _outfit()
	{
		Var s=length_m;
		Var hatch=Vec3(0,Y+0.021,s*(kind<=3?((Var)0.022):((Var)(-0.126))));
		Var w=0.386+kind*0.086;
		Var d=0.456+kind*0.086;
		h.box(hatch,Vec3(2*w,0.041,2*d),DARK);
		foreach(Var side in Iter(A(-1,1))){
			h.box(hatch+RT*side*w,Vec3(0.089,0.097,2*d+0.18),WOOD);
			h.box(hatch+BK*side*d,Vec3(w*2,0.094,0.085),WOOD);
		}
		for(long _j=-3,_je=4;_j<_je;_j++){
			Var j=_j;
			h.box(hatch+RT*j*w*0.257+UP*0.029,Vec3(0.047,0.034,2*d),OAK);
			h.box(hatch+BK*j*d*0.257+UP*0.027,Vec3(w*2,0.034,0.04),OAK);
		}
		foreach(Var side2 in Iter(A(-1,1))){
			Var coil=Vec3(side2*width*0.626,Y+0.053,s*0.125);
			for(long _j2=0,_j2e=3;_j2<_j2e;_j2++){
				Var j2=_j2;
				h.ring(coil,UP,0.144+j2*0.059,0.033,Col("d0a56b",ArtMatter.ROPE/255.0),11);
			}
			Var cleat=Vec3(side2*width*0.854,Y+0.118,0.307*s);
			h.box(cleat,Vec3(0.231,0.23,0.22),WOOD);
			h.beam(cleat+UP*0.163-BK*0.234,cleat+UP*0.163+BK*0.234,0.09,METAL);
			Var rail=Vec3(side2*width*0.971,Y+0.204,0);
			h.box(rail,Vec3(0.239,0.089,0.95),WOOD);
			for(long _i=-2,_ie=3;_i<_ie;_i++){
				Var i=_i;
				Var p=rail+BK*i*0.177;
				h.tube(p-UP*0.18,p+UP*0.173,0.028,0.036,LIGHT,5);
				h.ball(p+UP*0.17,Vector3.ONE*0.037,GOLD,5,3);
			}
			Var p2=Vec3(side2*width*0.56,Y+0.01,-s*0.239);
			if(side2==1)ArtGarden.barrel(h,p2,0.67+kind*0.044);
			else {ArtGarden.crate(h,p2,0.586+kind*0.049);}
			if(kind>=1){
				Var q=Vec3(side2*0.397*width,Y+0.128,-s*0.281);
				h.ring(q,UP,0.249,0.033,ROPE,11);
			}
			if(kind>=3){
				for(long _i2=0,_i2e=4;_i2<_i2e;_i2++){
					Var i2=_i2;
					Var p0=Vec3(side2*width*0.69,Y+0.11,0.183*s+i2*0.19);
					h.ball(p0,Vector3.ONE*0.123,METAL,6,4);
				}
			}
		}
		Var helm=Vec3(0,Y+0.94,s*0.184);
		Var wheel_start=h.verts.size();
		h.ring(helm-BK*0.037,BK,0.34,0.018,accent,32);
		h.ring(helm+BK*0.038,BK,0.34,0.009,accent,40);
		Var hub=helm+BK*0.101;
		h.tube(hub,hub+BK*0.014,0.091,0.086,OAK,24);
		h.tube(hub+BK*0.014,hub+BK*0.021,0.074,0.069,@base.darkened(0.28),24);
		h.star(hub+BK*0.023,RT*0.064,UP*0.064,8,BONE,0.34);
		h.ball(hub+BK*0.025,Vector3.ONE*0.016,GOLD,12,6);
		for(long _i3=0,_i3e=8;_i3<_i3e;_i3++){
			Var i3=_i3;
			Var direction=Vec3(cos(i3*PI*0.25),sin(i3*PI*0.25),0);
			h.tube(helm+direction*0.376,helm+direction*0.5,0.039,0.043,WOOD,12);
			foreach(Var v in Iter(A(0.134,0.266,0.386,0.468))){
				Var r=(v>0.35?((Var)0.047):((Var)0.033));
				h.tube(helm+direction*v,helm+direction*(v+0.014),r,r,accent,10);
			}
			h.ball(helm+direction*0.34+BK*0.052,Vector3.ONE*0.014,BONE,8,4);
			h.ball(helm+direction*0.5,Vector3.ONE*0.046,GOLD,12,6);
		}
		_wheel_vertices(wheel_start,helm.y);
		h.beam(helm-RT*0.299-UP*0.89,helm-UP*0.36,0.104,WOOD);
		h.beam(helm+RT*0.299-UP*0.89,helm-UP*0.36,0.104,WOOD);
		return default;
	}
}
}
