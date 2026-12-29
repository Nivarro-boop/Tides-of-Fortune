#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Delfine begleiten schnelle Schiffe auf offener See und springen neben dem Bug.</summary>
public sealed class WorldPod : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var SKIN=Col("466b85");
	public static readonly Var BELLY=Col("b2c4cc");
	public static readonly Var DARK=Col("223648");
	public Var studio;
	public Var world;
	public Var flair;
	public Var swimmers=A();
	public Var wait=14.0;
	public Var left=0.0;
	public Var runtime=0.0;
	public Var grade=2;

	public WorldPod()
	{
	}
	public static WorldPod New()=>new WorldPod();

	public Var setup(Var art,Var chart,Var effects,Var q)
	{
		q=toint(q);
		name="Dolphins";
		studio=art;
		world=chart;
		flair=effects;
		grade=q;
		Var mesh=ArtFauna.cached(studio,"dolphin",sfn(typeof(WorldPod),"_model"));
		for(long _i=0,_ie=4;_i<_ie;_i++){
			Var i=_i;
			Var node=(Var)new MeshInstance3D();
			node.name_="Dolphin";
			node.mesh_=mesh;
			node.visible=false;
			node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			add_child(node);
			swimmers.append(D("node",node,"side",1.0,"lat",3.0,"ahead",2.0,"period",2.2,"phase",0.0,"above",false,"size",1.0,"active",false));
		}
		return default;
	}

	public static Var _model(Var m)
	{
		// Stromlinienförmiger Körper mit spitzer Schnauze, geschwungener Rückenfinne und V-Fluke.
		m.ball(Vec3(0,0.02,-0.08),Vec3(0.26,0.29,0.92),SKIN,10,6);
		m.ball(Vec3(0,-0.09,-0.06),Vec3(0.22,0.19,0.78),BELLY,9,5);
		// Stirn (Melone) und schmale Schnauze (Rostrum)
		m.ball(Vec3(0,0.05,-0.68),Vec3(0.21,0.22,0.34),SKIN,8,5);
		m.tube(Vec3(0,-0.02,-0.88),Vec3(0,-0.05,-1.42),0.11,0.036,SKIN,8);
		m.tube(Vec3(0,-0.06,-0.88),Vec3(0,-0.07,-1.36),0.085,0.026,BELLY,7);
		// Verjüngter Schwanzstiel
		m.tube(Vec3(0,0.02,0.58),Vec3(0,0.01,1.18),0.2,0.085,SKIN,8);
		m.tube(Vec3(0,0.01,1.14),Vec3(0,0.0,1.46),0.085,0.042,DARK,7);
		// Zweiteilige V-Schwanzflosse statt Kasten
		foreach(Var s in Iter(A(-1,1))){
			m.beam(Vec3(0.03*s,0.0,1.38),Vec3(0.46*s,0.01,1.62),0.032,DARK,0.21);
			m.beam(Vec3(0.22*s,0.0,1.46),Vec3(0.56*s,0.01,1.76),0.024,DARK,0.12);
		}
		// Geschwungene Rückenfinne
		m.beam(Vec3(0,0.24,-0.1),Vec3(0,0.52,0.18),0.044,DARK,0.26);
		m.beam(Vec3(0,0.44,0.12),Vec3(0,0.62,0.36),0.028,DARK,0.14);
		// Elegante Brustflossen und Augen
		foreach(Var s2 in Iter(A(-1,1))){
			m.beam(Vec3(0.19*s2,-0.12,-0.34),Vec3(0.46*s2,-0.28,-0.08),0.032,SKIN,0.16);
			m.beam(Vec3(0.36*s2,-0.22,-0.16),Vec3(0.58*s2,-0.34,0.06),0.02,DARK,0.09);
			m.ball(Vec3(0.19*s2,0.02,-0.78),Vec3(0.03,0.03,0.03),Col("101820"),5,3);
		}
		return default;
	}

	public Var quality(Var q)
	{
		q=toint(q);
		grade=q;
		return default;
	}

	public Var update(Var dt,Var v,Var meta)
	{
		dt=tofloat(dt);
		runtime+=dt;
		Var me=v.me_;
		Var ship=v.ships.get(me.deck,D());
		Var hull=meta.get(me.deck,D()).get("hull",0);
		// Fahrt durchs Wasser: ab etwa 4 Knoten kommen Delfine an den Bug.
		Var pace=0.0;
		if(!T(ship.is_empty()))pace=(T(ship.has("rig"))?((ship.rig.vel-ship.rig.current)).length():absf(ship.speed));
		Var open=pace>2.1&&world.at(ship.p)==(-1)&&!T(v.get("safe",false));
		if(!T(open)||grade==0){
			left=0.0;
			wait=maxf(wait,6.0);
		}
		if(left<=0.0){
			foreach(Var _s in Iter(swimmers)){
				Var s=_s;
				{Var t1_=s.node_;t1_.visible=false;}
				s.active_=false;
			}
			if(T(open)&&grade>0){
				wait-=dt;
				if(wait<=0.0)_gather();
			}
			return default;
		}
		left-=dt;
		Var ahead=SimBook.fwd(ship.yaw);
		Var side=ahead.orthogonal();
		Var bow=ship.p+ahead*SimBook.LENGTH[hull]*0.5;
		Var half=SimBook.WIDTH[hull]*0.5;
		Var fade=clampf(left/2.5,0.0,1.0);
		foreach(Var _s2 in Iter(swimmers)){
			Var s2=_s2;
			if(!T(s2.active_))continue;
			s2.phase+=dt/s2.period;
			Var u=fmod(s2.phase,1.0);
			// Kurz vor Ende fallen die Delfine zurück und tauchen ab.
			Var lag=(1.0-fade)*12.0;
			Var spot=bow+ahead*(s2.ahead+sin(runtime*0.7+s2.lat)*0.8-lag)+side*s2.side*(half+s2.lat);
			Var jump=u<0.46&&fade>0.05;
			Var y=-1.15;
			Var pitch=0.0;
			if(T(jump)){
				Var k=u/0.46;
				Var arc=sin(PI*k);
				y=-0.38+1.32*s2.size_*arc;
				pitch=cos(PI*k)*0.42;
			}
			else{
				// Leichte Welle direkt unter/knapp an der Wasseroberfläche zwischen den Sprüngen.
				Var swim_k=(u-0.46)/0.54;
				y=-0.62+0.26*sin(swim_k*TAU);
				pitch=cos(swim_k*TAU)*0.12;
			}
			Var was=s2.above;
			s2.above=y>(-0.08);
			if(s2.above!=was&&fade>0.05){
				if(!T(s2.above)){
					flair.ripple(SimBook.vec(spot,0.0));
					if(randf()<0.55)flair.spray(SimBook.vec(spot,0.2+flair.lift(spot)),SimBook.vec(ahead*3.0+side*s2.side*1.2,2.2),0.55);
				}
				else {flair.ripple(SimBook.vec(spot,0.0));}
			}
			Var node=s2.node_;
			node.visible=y>(-0.85);
			node.position_=SimBook.vec(spot,y+flair.lift(spot));
			Var roll=sin(runtime*2.6+s2.lat)*0.16*s2.side;
			node.rotation=Vec3(pitch,-ship.yaw,roll);
			node.scale_=Vector3.ONE*s2.size_;
		}
		if(left<=0.0)wait=randf_range(35.0,75.0);
		return default;
	}

	public Var _gather()
	{
		left=randf_range(14.0,22.0);
		Var count=(grade>=2?randi_range(2,4):((Var)2));
		foreach(Var i in Iter(swimmers.size())){
			Var s=swimmers[i];
			s.active_=i<count;
			s.side=(i%2==0?((Var)1.0):((Var)(-1.0)));
			s.lat=randf_range(2.6,6.0);
			s.ahead=randf_range(-2.5,5.5);
			s.period=randf_range(2.1,2.9);
			s.phase=randf();
			s.size_=randf_range(1.0,1.28);
			s.above=false;
		}
		return default;
	}
}
}
