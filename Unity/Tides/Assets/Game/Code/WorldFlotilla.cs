#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Kleine Seefahrer. Ein Körper, ein beweglicher Kopf und zwei Flügel pro Tier.</summary>
public sealed class WorldFlotilla : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var GOLD=Col("ffb329");
	public static readonly Var LEMON=Col("ffda41");
	public static readonly Var INK=Col("142239");
	public static readonly Var SCARLET=Col("de3740");
	public static readonly Var WHITE=Col("fff3cf");
	public static readonly Var ORANGE=Col("ff7622");
	public Var birds=D();
	public Var fabric;
	public Var last_mask=-1;
	public Var chorus_at=-5.0;

	public WorldFlotilla()
	{
		fabric=ArtForge.matte();
	}
	public static WorldFlotilla New()=>new WorldFlotilla();

	public Var _tricorn(Var f)
	{
		f.push(Vec3(0,0.229,0),Vec3(-0.06,0.04,-0.11));
		f.ball(Vec3(0,0.045,0),Vec3(0.32,0.23,0.31),INK,12,6);
		// Die Spitzen stehen über der Krempe. Ein Goldrand fasst beide Flächen ein.
		Var tips=A(Vec3(-0.459,0.205,0.135),Vec3(0.459,0.205,0.135),Vec3(0,0.14,-0.445));
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var a=tips[i];
			Var b=tips[(i+1)%3];
			Var mid=(a+b)*0.59;
			mid.y=0.025;
			Var @base=Vec3(0,-0.015,0);
			f.tri(a,mid,@base,INK);
			f.tri(b,@base,mid,INK);
			f.tri(a,b,mid,INK.lightened(0.05));
			f.tube(a,b,0.016,0.016,GOLD,6);
		}
		f.star(Vec3(0,0.154,-0.343),Vector3.RIGHT*0.075,Vector3.UP*0.075,5,WHITE,0.55);
		f.tube(Vec3(0.21,0.158,0.09),Vec3(0.40,0.427,0.25),0.054,0.003,SCARLET,6);
		f.pop();
		return default;
	}

	public Var _kerchief(Var f)
	{
		f.ball(Vec3(0,0.206,0),Vec3(0.325,0.157,0.316),SCARLET,12,6);
		f.ring(Vec3(0,0.167,0),Vector3.UP,0.303,0.028,SCARLET,14);
		for(long _k=0,_ke=9;_k<_ke;_k++){
			Var k=_k;
			Var tip=Vec3(sin(k*TAU/9.0)*0.291,0.266,cos(k*TAU/9.0)*0.287);
			f.ball(tip,Vector3.ONE*0.025,WHITE,6,3);
		}
		f.ball(Vec3(0.29,0.176,0.12),Vector3.ONE*0.085,SCARLET);
		foreach(Var j in Iter(A(-1,1)))f.tube(Vec3(0.312,0.176,0.127),Vec3(0.50,0.145+j*0.112,0.28),0.026,0.061,SCARLET,5);
		return default;
	}

	public Var _crown(Var f)
	{
		f.push(Vec3(0,0.21,0),Vec3(-0.06,0.18,0.18));
		f.cylinder(Vector3.ZERO,0.14,0.192,GOLD,12,0.213);
		f.ring(Vec3(0,0.038,0),Vector3.UP,0.204,0.023,Col("ffe881"),12);
		for(long _k=0,_ke=6;_k<_ke;_k++){
			Var k=_k;
			Var axis=Vec3(sin(k*PI/3.0),0,cos(k*PI/3.0));
			Var tip=axis*0.253+Vector3.UP*0.284;
			f.tri(axis.rotated(Vector3.UP,-PI/6.0)*0.209+Vector3.UP*0.12,axis.rotated(Vector3.UP,PI/6.0)*0.209+Vector3.UP*0.12,tip,GOLD);
			f.ball(tip,Vector3.ONE*0.029,Col("ffe881"),6,3);
			f.ball(axis*0.213+Vector3.UP*0.117,Vector3.ONE*0.046,(k%2==1?Col("00bfa7"):SCARLET),6,4);
		}
		f.pop();
		return default;
	}

	public Var _create(Var i)
	{
		i=toint(i);
		Var body=(Var)new Node3D();
		body.name_=((Var)("Ente%d"))%i;
		add_child(body);
		Var plumage=A(LEMON,Col("ffc036"),Col("fff0b8"))[i];
		Var trim=A(Col("009b95"),SCARLET,Col("9434ad"))[i];
		Var f=(Var)ArtForge.New();
		f.ball(Vec3(0,0.108,0.042),Vec3(0.41,0.332,0.547),plumage,12,8);
		f.ball(Vec3(0,0.15,-0.21),Vec3(0.353,0.283,0.329),WHITE,10,6);
		f.ball(Vec3(0,0.31,0.456),Vec3(0.208,0.10,0.245),plumage,8,4,Vec3(-0.63,0,0));
		f.ring(Vec3(0,0.361,-0.166),Vector3.UP,0.268,0.056,trim,12);
		f.tube(Vec3(0.09,0.351,-0.377),Vec3(0.248,0.18,-0.454),0.067,0.079,trim,5);
		ArtForge.render(body,f.mesh(fabric),"Federkleid");
		f=(Var)ArtForge.New();
		f.ball(Vector3.ZERO,Vec3(0.354,0.332,0.342),plumage,14,9);
		f.ball(Vec3(0,-0.099,-0.349),Vec3(0.202,0.068,0.175),Col("c44924"),10,5);
		f.ball(Vec3(0,-0.062,-0.36),Vec3(0.214,0.073,0.194),ORANGE,10,5);
		foreach(Var side in Iter(A(-1,1))){
			Var eye=Vec3(side*0.188,0.04,-0.278);
			f.ball(eye,Vec3(0.065,0.086,0.061),INK,10,6);
			f.ball(eye+Vec3(0,0.032,-0.051),Vector3.ONE*0.021,Color.WHITE,6,4);
			f.ball(Vec3(side*0.262,-0.082,-0.21),Vec3(0.052,0.031,0.045),Col("ff9c62"),8,4);
			f.ball(Vec3(side*0.066,0.002,-0.386),Vec3(0.013,0.009,0.023),Col("ad481a"),6,4);
		}
		{
			Var t1_=i;
			if(t1_==0)_tricorn(f);
			else if(t1_==1)_kerchief(f);
			else if(t1_==2)_crown(f);
		}
		Var head=ArtForge.render(body,f.mesh(fabric),"Kopf");
		Var wings=A();
		foreach(Var side2 in Iter(A(-1,1))){
			f=(Var)ArtForge.New();
			f.ball(Vec3(side2*0.128,-0.042,0.042),Vec3(0.122,0.171,0.296),plumage.lightened(0.11),10,6,Vec3(-0.17,0,side2*0.13));
			for(long _k=0,_ke=3;_k<_ke;_k++){
				Var k=_k;
				f.ball(Vec3(side2*0.183,0.034-0.063*k,0.126-0.031*k),Vec3(0.082,0.068,0.163),plumage,8,4,Vec3(-0.28,0,0));
			}
			Var wing=ArtForge.render(body,f.mesh(fabric),"Fluegel");
			wing.position_=Vec3(side2*0.295,0.25,0.034);
			wings.append(wing);
		}
		birds[i]=D("body",body,"head",head,"wings",wings,"p",SimBook.DUCKS[i].p,"yaw",0.0,"joined",-10.0,"start",SimBook.DUCKS[i].p,"splash",0.0,"fresh",true,"airborne",false);
		return default;
	}

	public Var _station(Var i,Var ship,Var hull,Var t)
	{
		i=toint(i);hull=toint(hull);t=tofloat(t);
		Var side=(i==1?((Var)1.0):((Var)(-1.0)));
		Var width=SimBook.WIDTH[hull]*0.5+1.77+0.24*cos(1.8*t)+(i==2?((Var)1.63):((Var)0.0));
		Var stern=SimBook.LENGTH[hull]*0.21+(i==0?((Var)0.13):(i==1?((Var)0.39):((Var)(-2.66))));
		return ship.p+Vec2(side*width,stern+0.39*sin(t*1.3)).rotated(ship.yaw);
	}

	public Var update(Var dt,Var session,Var world,Var flair,Var swell,Var follow)
	{
		dt=tofloat(dt);swell=tofloat(swell);follow=tobool(follow);
		Var v=session.view_;
		Var mask=session.d.get("ducks",0);
		Var me=v.me_;
		Var vessel=(In(me.deck,v.ships)?me.deck:me.id);
		Var ship=v.ships.get(vessel,D());
		Var hull=session.meta_.get(vessel,D()).get("hull",0);
		Var near_ship=!T(ship.is_empty())&&ship.p.distance_squared_to(me.p)<45.0*45.0;
		Var t=tofloat(v.age);
		foreach(Var i in Iter(SimBook.DUCKS.size())){
			Var saved=tobool(mask&(Shl(1,i)));
			Var spot=SimBook.DUCKS[i].p;
			Var show_bird=(T(saved)?((Var)((T(follow)&&T(near_ship)))):((Var)(me.p.distance_squared_to(spot)<93.0*93.0)));
			if(!T(show_bird)){
				if(In(i,birds)){
					(birds[i].body).hide();
					{Var t2_=birds[i];t2_.fresh_=true;}
				}
				continue;
			}
			if(!In(i,birds))_create(i);
			Var b=birds[i];
			Var phase=t+i*1.71;
			Var target=(T(saved)?_station(i,ship,hull,phase):spot+Vec2(0.44*cos(phase*0.73),0.37*sin(phase*0.91)));
			if(T(saved)&&last_mask>=0&&!T((last_mask&(Shl(1,i))))&&!T(b.fresh_)){
				b.joined=t;
				b.start_=b.p;
			}
			Var join_time=t-b.joined;
			Var approach=clampf(join_time/1.26,0.0,1.0);
			Var leap=sin(PI*approach);
			Var jump=clampf((t-chorus_at-i*0.16)/0.76,0.0,1.0);
			Var cheer=(T(saved)?sin(PI*jump):((Var)0.0));
			Var excited=maxf(cheer,leap);
			if(T(saved)&&approach<1.0)b.p=b.start_.lerp(target,smoothstep(0.0,1.0,approach));
			else if(T(b.fresh_)||b.p.distance_squared_to(target)>14.0*14.0)b.p=target;
			else {b.p=b.p.lerp(target,1.0-exp(-dt*6.0));}
			{Var t3_=b.body;t3_.visible=!T(saved)||world.ground(b.p)<(-0.06);}
			if(!T(b.body.visible)){
				b.fresh_=true;
				continue;
			}
			Var face=SimBook.heading(b.p.direction_to(me.p));
			if(T(saved)){
				face=lerp_angle(ship.yaw,face,maxf(cheer,1.0-smoothstep(0.2,2.4,absf(ship.speed))));
				if(approach<0.88)face=SimBook.heading(b.p.direction_to(target));
				if(jump>0.0&&jump<0.95)face=ship.yaw+PI+(i==1?((Var)0.24):((Var)(-0.24)));
			}
			b.yaw=(T(b.fresh_)?face:lerp_angle(b.yaw,face,1.0-exp(-dt*6.6)));
			b.fresh_=false;
			Var wave=SimSailing.surface(b.p,t,swell);
			Var bob=0.023*sin(phase*4.0);
			{Var t4_=b.body;t4_.position_=SimBook.vec(b.p,wave+0.015+bob+leap*2.7+cheer*1.38);b.body=t4_;}
			{Var t5_=b.body;t5_.rotation=Vec3(bob*2.4+leap*0.25,-b.yaw,0.07*sin(phase*3.1)+cheer*0.3);}
			{Var t6_=b.body;t6_.scale_=Vector3.ONE*(T(saved)?((Var)1.15):((Var)1.38));}
			{Var t7_=b.head;t7_.position_=Vec3(0,0.595+bob,-0.204);b.head=t7_;}
			{Var t8_=b.head;t8_.rotation=Vec3(0.09*sin(phase*3.5)+excited*0.42,0.38*sin(phase*2.25),0.11*sin(phase*2.7));}
			Var flap=0.055*cos(phase*5.2)+excited*(1.16+0.93*cos(phase*31.0));
			{Var t11_=b.wings;Var t12_=0;Var t10_=t11_[t12_];Var t9_=t10_.rotation;t9_.z=-flap;t10_.rotation=t9_;}
			{Var t15_=b.wings;Var t16_=1;Var t14_=t15_[t16_];Var t13_=t14_.rotation;t13_.z=flap;t14_.rotation=t13_;}
			Var flying=excited>0.035;
			if(!T(flying)&&T(b.airborne))flair.ripple(b.body.position_);
			b.airborne=flying;
		}
		last_mask=mask;
		return default;
	}
}
}
