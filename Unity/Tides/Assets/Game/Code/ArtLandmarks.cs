#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtLandmarks : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var Z=Vector3.ZERO;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var UP=Vector3.UP;
	public static readonly Var ONE=Vector3.ONE;
	public static readonly Var TEAK=Col("734531",ArtMatter.BEAM/255.0);
	public static readonly Var WARM=Col("c97b39",ArtMatter.BEAM/255.0);
	public static readonly Var STONE=Col("82786b",ArtMatter.MASONRY/255.0);
	public static readonly Var PALE=Col("d4c197",ArtMatter.ASHLAR/255.0);
	public static readonly Var CHALK=Col("f3d09a",ArtMatter.CANVAS/255.0);
	public static readonly Var WHITE=Col("ffe7bd",ArtMatter.PAINT/255.0);
	public static readonly Var RED=Col("bc432b",ArtMatter.TILES/255.0);
	public static readonly Var IRON=Col("25353c",ArtMatter.IRON/255.0);
	public static readonly Var DARK=Col("392e2b",ArtMatter.BEAM/255.0);
	public static readonly Var BRASS=Col("df9339",ArtMatter.BRASS/255.0);
	public static readonly Var GOLD=Col("ffd068",ArtMatter.BRASS/255.0);
	public static readonly Var COPPER=Col("317c76",ArtMatter.PAINT/255.0);
	public static readonly Var GREEN=Col("2d754d",ArtMatter.MOSS/255.0);
	public static readonly Var LAPIS=Col("195b6a",ArtMatter.PAINT/255.0);
	public static readonly Var EMERALD=Col("42e4bf");
	public Var m;
	public Var g;
	public Var flags;
	public Var a;
	public Var tier;
	public Var rng=(Var)new RandomNumberGenerator();
	public Var lamps;
	public Var shadow;
	public Var host;

	public ArtLandmarks()
	{
	}
	public static ArtLandmarks New(Var p0){var o=new ArtLandmarks();o._init(p0);return o;}

	public Var _init(Var parent)
	{
		host=parent;
		m=parent.m;
		g=parent.glow;
		a=parent.a;
		flags=parent.flags;
		tier=parent.detail;
		lamps=parent.lamps;
		shadow=parent.occlude;
		rng.seed=a.id*20981+919;
		return default;
	}

	public Var at(Var x,Var z)
	{
		x=tofloat(x);z=tofloat(z);
		return Vec3(x,SimChart.land(a,a.p+Vec2(x,z)),z);
	}

	public Var form()
	{
		if(a.kind==0){
			_watchhouse();
			if(tier<2){
				_crane();
				_jetty_goods();
				if(tier==0)_paths();
			}
			return default;
		}
		if(T(a.landmark))_temple();
		else if(a.kind==1)_monument();
		else if(a.kind==4)_arch();
		else if(a.kind==5)_watch_ruins();
		else if(a.kind==3)_caldera();
		else if(a.kind==2&&tier==0)_camp();
		if(T(a.has("places")))foreach(Var place in Iter(a.places))_place((int)place[0].I,place[1],place[2].R);
		return default;
	}

	public Var _pennant(Var p,Var h,Var col)=>_pennant(p,h,col,((Var)1.0));
	public Var _pennant(Var p,Var h,Var col,Var sign_x)
	{
		h=tofloat(h);sign_x=tofloat(sign_x);
		m.tube(p-UP*(h*1.6),p+UP*0.135,0.062*h,0.044*h,TEAK,6);
		m.ball(p+UP*0.13,Vector3.ONE*h*0.087,GOLD,6,3);
		Var prev=p;
		for(long _j=0,_je=6;_j<_je;_j++){
			Var j=_j;
			Var t=(j+1.0)/6;
			Var point=p+Vec3(sign_x*t*1.76*h,0.096*sin(PI*t)*h,t*0.47*h+0.12*sin(t*PI*2));
			flags.quad(prev,point,point-UP*h,prev-UP*h,col);
			flags.quad(prev+BK*0.036,point+BK*0.036,point+BK*0.036-UP*h*0.057,prev+BK*0.036-UP*h*0.057,GOLD);
			prev=point;
		}
		flags.star(p+Vec3(0.784*sign_x,-0.419,0.403)*h,RT*h*0.351,UP*h*0.346,8,WHITE);
		flags.tri(prev,prev-UP*h*0.451,prev+RT*0.468*h*sign_x,col);
		flags.tri(prev-UP*h*0.49,prev-UP*h,prev+RT*0.381*h*sign_x-UP*h*0.952,col);
		return default;
	}

	public Var _watchhouse()
	{
		Var p=at(0.7,-a.r*0.184);
		Var crest=A(Col("a8573a"),Col("3f6b66"),Col("4c6078"))[a.faction];
		Var h=(a.id==0?((Var)8.86):8.2+a.id%5);
		m.cylinder(p-UP*2.7,3.3,2.86,STONE,(tier==0?((Var)40):((Var)16)),2.66);
		m.cylinder(p+UP*0.6,h-0.6,2.52,PALE,(tier==0?((Var)40):((Var)16)),2.24);
		foreach(Var i in Iter((tier<2?((Var)4):((Var)0)))){
			Var angle=TAU*(i+0.5)/4+0.35;
			Var dir=BK.rotated(UP,angle);
			for(long _j=0,_je=3;_j<_je;_j++){
				Var j=_j;
				Var pos=p+UP*(2.1+2.35*j)+dir*(2.45-0.08*j);
				m.box(pos+UP*0.7,Vec3(0.86,0.17,0.3),PALE.lightened(0.06),UP*angle);
				m.box(pos-UP*0.66,Vec3(0.9,0.14,0.34),PALE.lightened(0.06),UP*angle);
				g.box(pos+dir*0.02,Vec3(0.46,1.2,0.1),Col("ffc059"),UP*angle);
				foreach(Var s in Iter(A(-1,1)))m.box(pos+Vec3(s*0.31,0,0).rotated(UP,angle),Vec3(0.16,1.24,0.28),PALE.lightened(0.03),UP*angle);
				m.box(pos+dir*0.08,Vec3(0.05,1.2,0.04),TEAK,UP*angle);
				m.box(pos+dir*0.08,Vec3(0.46,0.05,0.04),TEAK,UP*angle);
			}
		}
		host.props.append(A("TowerTop",Xform(Basis.IDENTITY,p+UP*h),Color.WHITE,crest,Color.WHITE));
		_pennant(p+UP*(h+8.23),1.75,Col(crest,ArtMatter.LINEN/255.0));
		shadow.append(A(p+UP*h*0.46,Vec3(2.42,h*0.91,2.42)));
		foreach(Var s2 in Iter(A(-1,1))){
			Var loc=at(s2*a.r*0.36,-a.r*0.46);
			host.prop("Turret",loc);
			_pennant(loc+UP*7.25,1.21,COPPER,s2);
		}
		return default;
	}

	public Var _crane()
	{
		Var p=at(-6.97,a.r*0.83);
		if(p.y>=0.24)host.prop("Crane",p);
		return default;
	}

	public Var _jetty_goods()
	{
		foreach(Var side in Iter(A(-1,1))){
			Var p=at(side*4.05,a.r*0.788);
			m.push(p,UP*(side*0.135));
			host.prop("Barrel",Vec3(-0.541,0,-0.454),0.898*9.0,0.898);
			host.prop("Crate",Vec3(0.48,-0.09,-0.31),0.0,1.106*1.06);
			host.prop("Crate",Vec3(0.36,0.936,-0.319),0.0,0.774*1.06);
			host.prop("Barrel",Vec3(-0.34,-0.16,0.699),0.839*9.0,0.839);
			m.pop();
		}
		if(tier>0)return default;
		host.prop("Cart",at(-3.7,a.r*0.71),2.2);
		host.prop("Sacks",at(3.75,a.r*0.7),0.6);
		host.prop("Rowboat",at(9.4,a.r*0.93),0.7);
		Var p2=at(7.43,a.r*0.832);
		m.push(p2,UP*0.284);
		for(long _i=-2,_ie=3;_i<_ie;_i++){
			Var i=_i;
			m.tube(Vec3(i*0.39,0.174,-1.5),Vec3(i*0.39,0.174,1.5),0.174,0.152,TEAK,6);
		}
		foreach(Var s in Iter(A(-1,1))){
			m.ring(BK*1.05*s+UP*0.15,BK,0.797,0.053,Col("deb077",ArtMatter.ROPE/255.0),11);
			m.tube(Vec3(0,0.46,-1.4),Vec3(s*0.45,0.46,1.5),0.091,0.084,WARM,7);
		}
		m.pop();
		return default;
	}

	public Var _paths()
	{
		foreach(Var s in Iter(A(-1,1))){
			for(long _j=0,_je=6;_j<_je;_j++){
				Var j=_j;
				Var p=at(s*3.95,a.r*0.02+2.1*j);
				if(j==5){
					m.box(p+UP*0.42,Vec3(0.13,1.26,0.13),TEAK);
					continue;
				}
				Var next=at(s*3.95,a.r*0.02+2.1*(j+1));
				Var run=next-p;
				host.props.append(A("Fence",Xform(Frame3(RT,UP+BK*0.0,run/2.1),p)));
			}
		}
		host.prop("Well",at(-5.1,a.r*0.3),0.4);
		return default;
	}

	public Var _arch()
	{
		Var p=at(a.r*0.331,a.r*0.307);
		Var tint=Col("b79366",ArtMatter.ASHLAR/255.0);
		for(long _i=0,_ie=12;_i<_ie;_i++){
			Var i=_i;
			Var angle=PI*i/11;
			Var q=p+Vec3(cos(angle)*4.311,sin(angle)*5.032,0);
			Var col=tint.lerp(PALE,rng.randf());
			m.box(q,Vec3(1.562,1.944,1.941),col,Vec3(0,0,angle));
			if(i<2||i>9)m.cylinder(q-UP*2.54,2.791,1.012,STONE,6);
			else if(tier==0){
				m.box(q+BK*1.081,Vec3(0.921,0.146,0.143),GOLD,Vec3(0,0,angle));
				m.box(q-BK*1.081,Vec3(0.821,0.151,0.153),COPPER,Vec3(0,0,angle));
			}
		}
		Var top=p+UP*5.283;
		m.box(top,Vec3(1.763,2.139,2.61),COPPER,Vec3(0,0,PI*0.25));
		foreach(Var s in Iter(A(-1,1))){
			g.star(top+BK*1.331*s,RT*0.84,UP*0.84,8,GOLD);
			for(long _j=0,_je=4;_j<_je;_j++){
				Var j=_j;
				Var origin=p+RT*4.21*s+UP*3.167+BK*(j*0.491-0.75);
				m.rope(origin,origin+RT*0.47*s-UP*rng.randf_range(1.1,2.5),0.054,0.351,GREEN,4);
			}
		}
		return default;
	}

	public Var _temple()
	{
		Var h=at(0,0);
		Var rock=A(STONE,PALE,Col("b56740",ArtMatter.ASHLAR/255.0),Col("446e54",ArtMatter.ASHLAR/255.0),STONE,COPPER,Col("403e4c",ArtMatter.ROCK/255.0),PALE,STONE)[a.region_];
		for(long _i=0,_ie=8;_i<_ie;_i++){
			Var i=_i;
			Var w=31-i*2.97;
			m.box(h+UP*(i*1.49-1.18),Vec3(w,1.511,w),Col(rock.lerp(PALE,0.111*(i%3)),rock.a));
			m.box(h+UP*(i*1.49-0.532),Vec3(w+0.36,0.166,w+0.36),BRASS);
		}
		for(long _i2=0,_i2e=4;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var dir=BK.rotated(UP,i2*PI/2);
			for(long _j=0,_je=26;_j<_je;_j++){
				Var j=_j;
				Var p=h+dir*(18.0-j*0.493)+UP*(j*0.475-2.37);
				m.box(p,Vec3(4.01,0.525,0.58),PALE.darkened(0.13*(j%2)),UP*i2*PI/2);
			}
		}
		Var peak=h+UP*10.15;
		foreach(Var s in Iter(A(-1,1))){
			foreach(Var z in Iter(A(-1,1))){
				Var loc=peak+Vec3(3.43*s,0,3.43*z);
				m.cylinder(loc,8.52,0.749,PALE,8,0.591);
				for(long _j2=0,_j2e=4;_j2<_j2e;_j2++){
					Var j2=_j2;
					m.cylinder(loc+UP*(0.78+j2*2.23),0.235,0.821,GOLD,8);
				}
				_pennant(loc+UP*12.56,1.88,LAPIS,s);
			}
		}
		m.box(peak+UP*8.46,Vec3(10,0.94,10),TEAK);
		m.cylinder(peak+UP*8.85,4.14,7.26,COPPER,4,0.73);
		g.ball(peak+UP*4.3,Vec3(1.87,3.665,1.87),EMERALD,6,4);
		lamps.append(peak+UP*3.86);
		shadow.append(A(h+UP*2.88,Vec3(11.9,7.4,11.9)));
		return default;
	}

	public Var _monument()
	{
		Var p=at(-a.r*0.39,-a.r*0.15);
		m.cylinder(p-UP*2.23,3.43,2.23,STONE,6,1.89);
		m.box(p+UP*3.866,Vec3(2.831,5.644,2.24),Col("5c8274",ArtMatter.ASHLAR/255.0));
		foreach(Var s in Iter(A(-1,1))){
			g.box(p+Vec3(s*0.61,4.6,1.163),Vec3(0.687,0.228,0.25),EMERALD);
			m.box(p+Vec3(s*0.682,5.044,1.29),Vec3(1.31,0.366,0.57),PALE,Vec3(0,0,s*0.226));
		}
		m.box(p+Vec3(0,3.78,1.39),Vec3(0.612,1.84,0.582),PALE);
		m.cylinder(p+UP*6.46,0.645,2.69,BRASS,6,2.29);
		m.cylinder(p+UP*7.07,1.026,2.28,PALE,6,1.71);
		return default;
	}

	public Var _watch_ruins()
	{
		for(long _j=0,_je=3;_j<_je;_j++){
			Var j=_j;
			Var angle=a.phase+j*1.3;
			Var p=at(cos(angle)*a.r*0.54,sin(angle)*a.r*0.54);
			Var height=4.664+1.694*j;
			m.tube(p-UP*2.6,p+UP*height,1.59,1.286,STONE,7);
			for(long _k=0,_ke=6;_k<_ke;_k++){
				Var k=_k;
				Var v=RT.rotated(UP,TAU*k/6);
				Var q=p+UP*height+v;
				m.box(q,Vec3(0.48,rng.randf_range(0.6,2.1),0.932),PALE,UP*k*TAU/6);
			}
		}
		return default;
	}

	public Var _caldera()
	{
		for(long _j=0,_je=20;_j<_je;_j++){
			Var j=_j;
			Var v=RT.rotated(UP,j*TAU/20);
			Var p=at(v.x*a.r*0.147,v.z*a.r*0.147);
			Var q=at(v.x*a.r*0.055,v.z*a.r*0.055);
			Var r=rng.randf_range(0.58,1.87);
			m.tube(p-UP*1.86,p+UP*rng.randf_range(1,4.5),r,r*0.81,Col("423a43",ArtMatter.ROCK/255.0),6);
			g.beam(q+UP*0.432,p-UP*0.04,0.287,Col("ff742a"));
		}
		return default;
	}

	// Besondere Orte im Inneren (SimPlaces). Aus der Ferne steht nur der Turm.
	static readonly Var WATER=Col("2f839180"),FALL=Col("6fb9c480"),RUNE=Col("42e4bf80"),OLD=Col("6b5a48",ArtMatter.BEAM/255.0),STRAW=Col("b59a5c",ArtMatter.ROPE/255.0);
	// Früchte am Rand der Krone von „fig“ (Maße des Modells).
	static readonly double[] FRUIT={3.13,3.16,0.22,-2.23,4.04,2.19,-0.75,3.82,-2.88,1.26,5.02,2.81,-3.32,4.2,-0.59,2.63,3.38,-1.42,-0.34,4.55,3.06,-1.73,3.99,-2.97,2.75,4.83,0.86,-2.74,4.58,1.01,0.44,3.6,-2.81,1.7,5.54,2.46};

	// Ein Naturmodell mit eigener Drehung und Größe.
	void Model(string key,Var pos,Var rot,Var size)
	{
		m.push(pos,rot,size);
		host.props.append(A(key,m.transform));
		m.pop();
	}

	// Punkt im Rahmen des Orts auf Bodenhöhe.
	Var Foot(double x,double z)
	{
		Var w=m.transform*Vec3(x,0,z);
		return Vec3(x,SimChart.land(a,a.p+Vec2(w.x,w.z))-m.transform.origin_.y,z);
	}

	void _place(int kind,Var spot,double yaw)
	{
		if(tier==2&&kind!=SimPlaces.TOWER)return;
		bool near=tier==0;
		Var rel=spot-a.p,p=at(rel.x,rel.y);
		foreach(Var part in Iter(A(m,g,flags)))part.push(p,UP*yaw);
		if(kind==SimPlaces.TOWER)_tower(p,near);
		else if(kind==SimPlaces.SPRING)_spring(near);
		else if(kind==SimPlaces.STONES)_stones(near);
		else if(kind==SimPlaces.HULK)_hulk(near);
		else if(kind==SimPlaces.GROVE)_grove(spot,near);
		else if(kind==SimPlaces.GRAVE)_grave(near);
		else _hut(near);
		foreach(Var part in Iter(A(m,g,flags)))part.pop();
	}

	void _tower(Var p,bool near)
	{
		foreach(Var x in Iter(A(-1,1)))foreach(Var z in Iter(A(-1,1)))m.beam(Vec3(x*1.6,-0.9,z*1.6),Vec3(x*1.05,7.2,z*1.05),0.26,TEAK);
		for(int i=0;i<4;i++){
			Var side=Vec3(1.45,1.0,1.45).rotated(UP,i*PI/2),next=Vec3(1.2,4.6,1.2).rotated(UP,(i+1)*PI/2);
			m.beam(side,next,0.13,OLD);
		}
		m.box(UP*7.25,Vec3(3.1,0.2,3.1),TEAK);
		for(int i=0;i<4;i++){
			Var way=BK.rotated(UP,i*PI/2);
			m.box(UP*8.25+way*1.45,Vec3(3.0,0.12,0.12),TEAK,UP*i*PI/2);
			m.beam(Vec3(1.4,7.2,1.4).rotated(UP,i*PI/2),Vec3(1.4,9.7,1.4).rotated(UP,i*PI/2),0.15,TEAK);
		}
		m.cylinder(UP*9.65,1.5,2.5,STRAW,4,0.12);
		_pennant(UP*12.4,1.1,RED);
		if(!near)return;
		for(int i=0;i<16;i++)m.box(Vec3(0,0.2+i*0.44,1.86-i*0.032),Vec3(0.75,0.08,0.1),PALE);
		foreach(Var x in Iter(A(-1,1)))m.beam(Vec3(x*0.38,-0.5,1.9),Vec3(x*0.38,7.4,1.36),0.09,TEAK);
		lamps.append(p+UP*8.0);
	}

	// Felsbecken. Das Wasser liegt im Leuchtnetz, weil es dort glänzt und spiegelt.
	void _spring(bool near)
	{
		g.cylinder(-UP*0.7,0.92,1.55,WATER,16);
		for(int i=0;i<10;i++){
			double turn=i*TAU/10+0.15;
			double size=0.42+0.16*rng.randf().R;
			Model(i%3==1?"rock2":"rock",Vec3(1.72*Math.Cos(turn),i%3==1?0.12:0.02,1.72*Math.Sin(turn)),Vec3(0.1,i*2.1,0),Vec3(size,size*1.15,size));
		}
		Model("rock",Vec3(0,0.45,-2.1),Vec3(0,0.6,0),Vec3(1.1,1.5,0.85));
		Model("rock",Vec3(-1.25,0.1,-1.75),Vec3(0,2.2,0),Vec3(0.75,0.95,0.7));
		Model("rock",Vec3(1.2,0.05,-1.8),Vec3(0,4.0,0),Vec3(0.7,0.85,0.75));
		for(int strand=0;strand<4;strand++){
			double x=(strand-1.5)*0.15,wide=0.045+0.02*(strand%2);
			Var last=Vec3(x*0.7,1.42,-1.42);
			for(int k=1;k<6;k++){
				double t=k/5.0;
				Var next=Vec3(x*(0.7+0.5*t),1.42-1.2*t*t,-1.42+0.62*t);
				g.quad(last-RT*wide,last+RT*wide,next+RT*wide,next-RT*wide,FALL);
				last=next;
			}
		}
		if(!near)return;
		foreach(double r in new[]{0.26,0.46})g.ring(Vec3(0,0.225,-0.78),UP,r,0.012,FALL,14);
		for(int i=0;i<7;i++){
			double turn=i*TAU/7+0.5;
			Model(i%2==0?"fern":"broadleaf",Foot(2.45*Math.Cos(turn),2.45*Math.Sin(turn)),UP*i*1.7,ONE*(0.45+0.25*rng.randf()));
		}
	}

	// Alte Steine. Je zwei Nachbarn tragen einen Deckstein, die übrigen stehen allein und schief.
	void _stones(bool near)
	{
		string[] shape={"spire8","spire3","spire0","spire1"};
		double[] full={3.02,2.6,3.44,2.25};
		Var rock=Col("7d776c",ArtMatter.ROCK/255.0);
		for(int i=0;i<8;i++){
			Var dir=RT.rotated(UP,i*TAU/8),next=RT.rotated(UP,(i%3==0?i+1:i-1)*TAU/8);
			Var foot=Foot(dir.x.R*3.6,dir.z.R*3.6);
			bool pair=i%3!=2;
			double top=foot.y.R+1.5+0.8*rng.randf().R;
			if(pair)top=Math.Max(foot.y.R,Foot(next.x.R*3.6,next.z.R*3.6).y.R)+2.5;
			int k=(i+(int)a.id.I)%4;
			Model(shape[k],foot,pair?UP*i*1.7:Vec3(0.11,i*1.7,0.08),Vec3(1.2,(top-foot.y.R)/full[k],1.15));
			if(i%3!=0)continue;
			Var way=(next-dir).normalized();
			m.box((dir+next)*1.8+UP*(top+0.13),Vec3(0.85,0.46,3.5),rock,Vec3(0.02,atan2(way.x,way.z),0.03));
		}
		Model("rock2",UP*0.02,UP,Vec3(0.95,0.42,0.95));
		g.star(UP*0.2,RT*0.62,BK*0.62,8,RUNE);
		if(near)g.ring(UP*0.14,UP,0.86,0.02,RUNE,20);
	}

	// Kiel, Spanten und Reste der Beplankung, halb im Sand und zur Seite geneigt.
	void _hulk(bool near)
	{
		double half(double q)=>1.95*Math.Sqrt(Math.Max(0.12,1-Math.Pow(q/6.2,2)));
		m.push(-UP*0.35,Vec3(0.05,0,0.24));
		m.beam(-BK*5.6,BK*5.4,0.42,OLD);
		for(int i=0;i<9;i++){
			double z=-4.8+i*1.2;
			foreach(Var s in Iter(A(-1,1))){
				double tall=(s==1?2.5:1.55)-0.45*(i%3);
				m.beam(BK*z,Vec3(s*half(z)*0.8,0.75,z),0.2,OLD);
				m.beam(Vec3(s*half(z)*0.8,0.7,z),Vec3(s*half(z),tall,z),0.18,OLD);
			}
		}
		for(int row=0;row<4;row++)for(int i=0;i<8;i++){
			if((i*5+row*3)%7<2)continue;
			double z=-4.2+i*1.2,wide=0.8+0.07*row,y=0.55+row*0.42;
			m.beam(Vec3(half(z-0.6)*wide,y,z-0.6),Vec3(half(z+0.6)*wide,y,z+0.6),0.36,(row==2?Col("7d3b30",TEAK.a):OLD),0.09);
			if(row<2)m.beam(Vec3(-half(z-0.6)*wide,y,z-0.6),Vec3(-half(z+0.6)*wide,y,z+0.6),0.36,OLD,0.09);
		}
		m.tube(Vec3(0,0,-1.0),Vec3(1.1,4.6,-1.7),0.2,0.14,TEAK,7);
		m.pop();
		if(!near)return;
		host.prop("Barrel",Foot(-2.7,1.2),0.7);
		host.prop("Crate",Foot(-2.9,-0.9),0.4,0.9);
	}

	void _grove(Var spot,bool near)
	{
		for(int k=0;k<6;k++){
			Var tree=SimPlaces.Tree(spot,k)-a.p;
			Var q=m.transform.affine_inverse()*at(tree.x,tree.y);
			double size=0.5+0.1*rng.randf().R,turn=k*1.9;
			Model("fig",q,UP*turn,ONE*size);
			if(near)for(int f=0;f<FRUIT.Length;f+=3)m.ball(q+Vec3(FRUIT[f]*0.78,FRUIT[f+1]-0.15,FRUIT[f+2]*0.78).rotated(UP,turn)*size,ONE*0.1,Col(f%2==0?"f39a2b":"e8602c",0.0),7,5);
		}
		if(!near)return;
		host.prop("Barrel",Foot(0.5,0.3),0.3,0.8);
		host.prop("Crate",Foot(-0.6,-0.3),0.5,0.8);
	}

	void _grave(bool near)
	{
		Var felt=Col("2b2523",ArtMatter.LEATHER/255.0);
		m.ball(UP*0.02,Vec3(1.0,0.4,1.6),Col("7b6a4e",ArtMatter.EARTH/255.0),9,5);
		for(int i=0;i<12;i++){
			Var q=Foot(1.12*Math.Cos(i*TAU/12),1.75*Math.Sin(i*TAU/12));
			Model("rock",q,UP*i*1.3,ONE*(0.17+0.05*(i%3)));
		}
		m.beam(Vec3(0,-0.6,-1.6),Vec3(0,2.2,-1.75),0.19,OLD);
		m.beam(Vec3(-0.7,1.5,-1.7),Vec3(0.7,1.62,-1.7),0.17,OLD);
		m.ball(Vec3(0,2.3,-1.75),Vec3(0.34,0.11,0.3),felt,10,4);
		m.ball(Vec3(0,2.42,-1.75),Vec3(0.2,0.17,0.2),felt,8,4);
		m.tube(Vec3(0.5,0.45,0.35),Vec3(0.22,1.55,0.2),0.03,0.03,WARM,6);
		m.box(Vec3(0.55,0.27,0.375),Vec3(0.26,0.4,0.04),IRON,Vec3(0.1,0,0.25));
		m.box(Vec3(0.21,1.57,0.195),Vec3(0.24,0.05,0.05),WARM,Vec3(0,0,0.25));
		_pennant(Vec3(-1.35,2.5,-1.5),0.7,Col("2b2523",0.0),-1);
	}

	void _hut(bool near)
	{
		m.box(-UP*0.65,Vec3(4.0,1.8,3.6),STONE);
		foreach(Var s in Iter(A(-1,1))){
			m.box(Vec3(s*1.85,1.35,0),Vec3(0.18,2.3,3.4),OLD);
			m.quad(Vec3(0,3.75,-2.05),Vec3(0,3.75,2.05),Vec3(s*2.35,2.25,2.05),Vec3(s*2.35,2.25,-2.05),STRAW,UP);
			m.quad(Vec3(0,3.62,-2.05),Vec3(0,3.62,2.05),Vec3(s*2.35,2.12,2.05),Vec3(s*2.35,2.12,-2.05),STRAW.darkened(0.35),-UP);
			m.box(Vec3(s*1.25,1.35,1.65),Vec3(1.2,2.3,0.16),OLD);
			m.tri(Vec3(-1.9,2.45,s*1.66),Vec3(1.9,2.45,s*1.66),Vec3(0,3.66,s*1.66),OLD);
			m.tri(Vec3(1.9,2.45,s*1.66),Vec3(-1.9,2.45,s*1.66),Vec3(0,3.66,s*1.66),OLD);
		}
		m.box(Vec3(0,1.35,-1.65),Vec3(3.8,2.3,0.16),OLD);
		// Die Tür hängt schief in einer Angel.
		m.box(Vec3(0.35,1.2,2.0),Vec3(1.15,2.0,0.1),TEAK,Vec3(0,0.75,0.07));
		if(!near)return;
		host.prop("Crate",Vec3(-1.1,0.25,-0.9),0.3,0.9);
		host.prop("Sacks",Vec3(0.9,0.25,-1.0),1.9);
		host.prop("Barrel",Foot(2.5,1.1),0.2);
		host.prop("Firewood",Foot(-2.6,-0.4),PI/2);
	}

	public Var _camp()
	{
		Var p=at(a.r*0.26,0);
		m.push(p);
		foreach(Var s in Iter(A(-1,1))){
			m.quad(RT*s*1.79-BK*2,RT*s*1.79+BK*2,UP*2.81+BK*2,UP*2.81-BK*2,(s<0?RED:CHALK),UP);
			m.beam(BK*2*s-UP*0.55,BK*2*s+UP*3.07,0.163,TEAK);
		}
		host.prop("Barrel",Vec3(2.07,0.07,1.82),0.849*9.0,0.849);
		host.prop("Crate",Vec3(2.87,-0.15,1.98),0.0,0.75*1.06);
		m.pop();
		return default;
	}
}
}
