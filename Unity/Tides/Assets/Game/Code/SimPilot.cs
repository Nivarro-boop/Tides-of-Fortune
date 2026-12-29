#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class SimPilot : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public Var active=false;
	public Var destination;
	public Var name="";
	public Var island=-1;
	public Var arriving=false;
	public Var wait=0.0;
	public Var bearing=0.0;
	public Var side=0;
	public Var blocked=0.0;
	public Var elapsed=0.0;
	public Var last;
	public Var reason="";
	public Var leaving=-1;
	public Var at_sea=false;
	public Var hunt=false;
	public Var line_up=false;
	public Var turning=false;
	public Var turn_time=0.0;
	public Var bank=0;

	public SimPilot()
	{
		destination=Vector2.ZERO;
		last=Vector2.ZERO;
	}
	public static SimPilot New()=>new SimPilot();

	public Var start(Var world,Var s,Var goal)
	{
		active=true;
		hunt=goal.get("hunt",false);
		retarget(world,goal);
		leaving=world.port_at(s.p);
		if(leaving==island||leaving<0)leaving=-1;
		else if(s.p.distance_to(world.dock(leaving))>25.0)leaving=-1;
		arriving=false;
		wait=0.0;
		side=0;
		turning=false;
		turn_time=0.0;
		bank=0;
		blocked=0.0;
		elapsed=0.0;
		last=s.p;
		reason="";
		return default;
	}

	public Var retarget(Var world,Var goal)
	{
		destination=goal.p;
		name=goal.title_;
		at_sea=goal.get("at_sea",false);
		island=(T(at_sea)?((Var)(-1)):world.at(destination));
		return default;
	}

	public Var _room(Var world,Var p,Var heading,Var margin)
	{
		Var dir=SimBook.fwd(heading);
		for(long _j=2,_je=65;_j<_je;_j+=2){
			Var j=_j;
			Var q=p+dir*j;
			Var id=world.at(q);
			if(id<0)continue;
			Var a=world.islands[id];
			if(T(SimChart.pier(a,q,margin))||T(SimChart.slip(a,q,margin))||SimChart.land(a,q)>(-0.95))return tofloat(j);
		}
		return (Var)(66.0);
	}

	public Var _plan(Var world,Var s,Var hull)
	{
		Var p=s.p;
		Var dist=p.distance_to(destination);
		Var want=SimBook.heading(destination-p);
		turning=false;
		if(T(at_sea)&&dist<(T(bank)?((Var)65.0):((Var)52.0))&&!T(world.safe(p))){
			// Unter Segeln kommt der Gegner oft genau von vorn. Der Lotse dreht
			// das Schiff über normale Rudereingaben, der Spieler schießt selbst.
			if(T(line_up)&&turn_time<5.0&&dist>6.0){
				if(bank==0)bank=(angle_difference(s.yaw,want)>=0.0?((Var)1):((Var)(-1)));
				bearing=want-bank*PI/2;
				if(absf(angle_difference(s.yaw,bearing))>0.24||absf(s.rig.omega)>0.28){
					turning=true;
					return default;
				}
			}
			arriving=true;
			reason="In Schussweite · 5 ans Geschütz, dann Linksklick";
			return default;
		}
		bank=0;
		turn_time=0.0;
		Var margin=SimBook.WIDTH[hull]*0.44;
		if(leaving>=0){
			Var dock=world.dock(leaving);
			Var offset=p-dock;
			if(absf(offset.x)<margin+7.0&&offset.y<12.0+SimBook.LENGTH[hull]*0.52&&absf(angle_difference(s.yaw,PI))<0.38){
				Var keep_clear=clampf((margin+3.4-absf(offset.x))*0.097,0.0,0.11);
				bearing=PI-signf(offset.x)*keep_clear;
				return default;
			}
			// Leave enough room to turn past the long shipyard on the east side.
			Var dir=dock.direction_to(destination);
			if(dir.x<=0.12&&dir.y<(-0.4)&&offset.x>(-(world.islands[leaving].r)-margin-10.0)){
				bearing=SimBook.heading(dock+Vec2(-(world.islands[leaving].r)-margin-18.0,14.0)-p);
				return default;
			}
			if(dir.x>0.12&&dir.y<0.52){
				Var a=world.islands[leaving];
				Var axis=SimChart.yard_axis();
				Var extra=14.0+SimBook.LENGTH[hull]*0.52;
				Var outer=a.p+axis*(a.r+SimChart.SLIP_FAR+extra)-axis.orthogonal()*(SimChart.YARD_HALF+SimChart.SLIP_WIDE+extra);
				if(((p-a.p)).dot(axis)<a.r+SimChart.SLIP_FAR+extra*0.68&&p.distance_to(outer)>7.0){
					bearing=SimBook.heading(outer-p);
					return default;
				}
				if(dir.y<0.0&&((p-a.p)).dot(axis.orthogonal())<SimChart.SLIP_WIDE+extra*0.65){
					bearing=SimBook.heading(a.p+axis*(a.r+SimChart.SLIP_FAR+extra)+axis.orthogonal()*(SimChart.SLIP_WIDE+extra)-p);
					return default;
				}
			}
			leaving=-1;
		}
		Var room=_room(world,p,want,margin);
		Var halt=3.7+SimBook.LENGTH[hull]*0.39+maxf(s.speed,0.0)*0.63;
		Var close_to_land=island>=0&&p.distance_to(world.islands[island].p)<world.islands[island].r*1.33+24.0;
		if(dist<halt||(T(close_to_land)&&room<halt&&world.at(p+SimBook.fwd(want)*room)==island)){
			arriving=true;
			return default;
		}
		// Stay on the chosen side of a headland until the direct passage opens.
		if(room>minf(44.0,dist)||T(close_to_land)||room>35.0){
			bearing=want;
			if(room>55.0)side=0;
			return default;
		}
		Var score=-INF;
		for(long _k=-10,_ke=11;_k<_ke;_k++){
			Var k=_k;
			Var course=want+k*PI/12.0;
			Var free_=_room(world,p,course,margin);
			Var value=minf(42.0,free_)-absf(k)*2.1-absf(angle_difference(s.yaw,course))*2.0;
			if(side!=0&&signi(k)!=side)value-=14.0;
			if(value>score){
				score=value;
				bearing=course;
			}
		}
		side=signi(roundi(angle_difference(want,bearing)*10.0));
		return default;
	}

	public Var input(Var world,Var s,Var hull,Var dt)
	{
		if(!T(active))return Vector2.ZERO;
		if(s.winch!=0)return Vector2.ZERO;
		if(T(s.line_)||T(s.anchor)){
			_plan(world,s,hull);
			if(!T(arriving))return Vector2.UP;
		}
		wait-=dt;
		elapsed+=dt;
		if(wait<=0){
			_plan(world,s,hull);
			wait=(T(turning)?((Var)0.08):((Var)0.24));
		}
		if(T(turning))turn_time+=dt;
		if(elapsed>5.0){
			blocked=(last.distance_to(s.p)<1.5?blocked+elapsed:((Var)0.0));
			last=s.p;
			elapsed=0.0;
			if(blocked>10.0){
				reason="Fahrweg versperrt · bitte selbst steuern";
				arriving=true;
			}
		}
		if(T(arriving)){
			active=false;
			if(reason=="")reason=(!T(s.anchor)&&!T(s.line_)?((Var)("Ziel erreicht · Anker fällt")):((Var)("Ziel erreicht")));
			return Vector2.ZERO;
		}
		Var error=angle_difference(s.yaw,bearing);
		Var turn=clampf(error*2.35-s.rig.omega*0.48,-1.0,1.0);
		Var level=(absf(error)<0.55?((Var)3):(absf(error)<1.25?((Var)1):((Var)0)));
		if(T(turning))level=0;
		return Vec2(turn,signi(s.sail_-level));
	}
}
}
