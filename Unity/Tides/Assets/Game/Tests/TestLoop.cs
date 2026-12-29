#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestLoop : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var u;
	public Var s;
	public Var fails=0;

	public TestLoop()
	{
		sea=(Var)SimSea.New();
	}
	public static TestLoop New(){var o=new TestLoop();o._init();return o;}

	public Var check(Var condition,Var what)
	{
		condition=tobool(condition);
		if(!T(condition)){
			print("FAIL ",what," at ",u.p," y=",u.y," ctx=",sea.find_focus(u)," boat=",s.p," yaw=",s.yaw," age=",sea.age);
			fails+=1;
		}
		else {print("OK   ",what);}
		return default;
	}

	public Var step(Var xz)=>step(xz,((Var)0));
	public Var step(Var xz,Var mask)
	{
		mask=toint(mask);
		sea.set_input(1,xz,(xz==Vector2.ZERO?((Var)0.0):SimBook.heading(xz)),mask);
		sea.update(1.0/60);
		sea.pulses.clear();
		sea.notices.clear();
		return default;
	}

	public Var walk(Var target)
	{
		for(long _i=0,_ie=950;_i<_ie;_i++){
			Var i=_i;
			if(u.p.distance_to(target)<1.55)break;
			step(u.p.direction_to(target),SimSea.RUN);
		}
		for(long _i2=0,_i2e=22;_i2<_i2e;_i2++){
			Var i2=_i2;
			step(Vector2.ZERO);
		}
		return default;
	}

	// Segelt mit den normalen Ruder- und Segeltasten zum Ziel. Festes Wetter: Wind weht in Zielrichtung.
	// A/D verstellen den Ruder-Sollwinkel, W/S die Segelstufe; vor dem Ziel bergen, ausgleiten, ankern.
	public Var sail(Var target,Var stop)
	{
		stop=tofloat(stop);
		sea.next_weather=1e9;
		sea.wind=SimBook.heading(target-s.p);
		sea.target_wind=sea.wind;
		if(T(s.anchor)){
			sea.command(1,"anchor");
			for(long _i=0,_ie=300;_i<_ie;_i++){
				Var i=_i;
				step(Vector2.ZERO);
			}
		}
		Var r=s.body;
		Var strike=false;
		for(long _i2=0,_i2e=7200;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var dist=s.p.distance_to(target);
			Var want=SimBook.heading(s.p.direction_to(target));
			Var turn=clampf(angle_difference(s.yaw,want)*2.0-r.omega*2.7,-0.5,0.5);
			Var x=0;
			if(absf(turn-r.order)>0.012)x=signi(roundi((turn-r.order)*100.0));
			strike=T(strike)||dist<stop+maxf(0.0,s.speed)*16.0;
			Var level=(T(strike)?((Var)0):((Var)3));
			Var y=0;
			if(s.sail_<level)y=-1;
			else if(s.sail_>level)y=1;
			step(Vec2(x,y));
			if(T(strike)&&s.sail_==0&&(absf(s.speed)<0.6||dist<=stop*0.5))break;
		}
		sea.command(1,"anchor");
		for(long _i3=0,_i3e=2400;_i3<_i3e;_i3++){
			Var i3=_i3;
			step(Vector2.ZERO);
			if(i3>120&&T(s.anchor)&&s.body.secure>1.0)break;
		}
		print("  sail ",target,((Var)(" Abstand %.1f m · Restfahrt %.2f m/s · Anker=%s"))%A(s.p.distance_to(target),s.body.vel.length(),s.anchor));
		return default;
	}

	public Var _init()
	{
		Var look=A(2,2,2,2,2,2,1,1);
		u=sea.join(1,"pilot","Elena",look);
		s=sea.fleet[1];
		sea.finish_build(1);
		check(!T(u.is_empty())&&u.d.quest.target_==1,"Anfängerauftrag");
		sea.command(1,"helm");
		check(u.helm_,"Vom Kai direkt ans Ruder");
		Var a=sea.world.islands[1];
		sail(a.cache,18);
		check(s.p.distance_to(a.cache)<24+a.r-a.r0,"Sichelbucht erreicht");
		sea.command(1,"land");
		walk(a.cache);
		check(sea.find_focus(u).size()==3&&sea.find_focus(u)[0]=="node","Truhe erreichbar");
		sea.command(1,"interact");
		check(u.d.quest.now==1,"Schatz geborgen");
		Var gold=u.d.gold;
		sea.command(1,"interact");
		check(u.d.gold==gold,"Doppelte Auszahlung gesperrt");
		walk(s.p);
		sea.command(1,"helm");
		check(u.helm_,"Schiff erneut betreten");
		sail(Vec2(5,45),12);
		check(sea.moored(u),"Heimkehr");
		sea.command(1,"deliver");
		check(u.d.done==1&&T(u.d.quest.is_empty()),"Auftrag abgegeben");
		sea.command(1,"hull",1);
		check(u.d.hull_==1,"Schaluppe gekauft");
		sea.command(1,"craft",0);
		check(u.d.bag[9]==4,"Planken gefertigt");
		Var v=sea.join(2,"guest","Piet",look);
		v.p=u.p;
		sea.hit_sailor(u,999,v.p,2);
		check(u.life>0&&u.respawn==0,"Hafenschutz");
		sea.command(1,"offer",2,3,"10");
		sea.command(2,"deal",1);
		check(v.d.gold==70&&v.d.bag[3]==4,"Tausch im Hafen");
		sea.command(1,"offer",2,3,"10");
		Var before=u.d.bag[3];
		sea.command(1,"trade",3,-before);
		sea.command(2,"deal",1);
		check(v.d.gold==70&&v.d.bag[3]==4,"Veraltetes Angebot abgewiesen");
		sea.command(1,"invite",2);
		sea.command(2,"join",1);
		check(v.crew_==1,"Crew");
		sea.command(2,"guild",0,0,"Sturmtaucher");
		sea.command(2,"guild_invite",1);
		sea.command(1,"guild_join",2);
		check(u.d.guild=="Sturmtaucher","Gilde");
		sea.command(2,"block",1);
		sea.command(1,"invite",2);
		check(v.crew_==2&&v.invite==0,"Blockierung");
		sea.command(2,"block",1);
		sea.command(1,"invite",2);
		sea.command(2,"join",1);
		s.p=Vec2(112,111);
		u.p=s.p;
		v.p=s.p;
		Var npc=sea._spawn(1,s.p+Vec2(0,-29),1,1);
		Var old=u.d.gold;
		// Kanonen feuern nur bemannt: Gegner querab an Backbord, Ruder loslassen, Geschütz 1 (Backbord) bemannen.
		s.yaw=PI*0.5;
		sea.release(u);
		check(T(sea.find_focus(u).is_empty())||sea.near_gun(u)>=0,"Fokus an Deck");
		sea.man_gun(u,1);
		check(u.gun==1&&!T(u.helm_),"Geschütz bemannt");
		for(long _i=0,_ie=165;_i<_ie;_i++){
			Var i=_i;
			step(Vector2.ZERO,SimSea.ATTACK);
		}
		check(npc.life<=npc.max_life*0.52,"Kanonen treffen");
		sea.leave_gun(u);
		s.p=npc.p+Vec2(3.0,0.0);
		u.p=s.p;
		sea.command(1,"interact");
		check(u.deck==npc.id,"Gegner entern");
		for(long _i2=0,_i2e=280;_i2<_i2e;_i2++){
			Var i2=_i2;
			step(Vector2.ZERO,SimSea.ATTACK);
		}
		// Kapitän besiegt: E übernimmt das Schiff.
		sea.surrender(npc);
		sea.age+=1.0;
		sea.command(1,"interact");
		check(npc.life==0&&u.d.gold>old&&v.d.sea_wins==1,"Schiff besiegt, Beute geteilt");
		sea.begin_event(2);
		check(sea.@event.ids.size()==1,"Leviathan erschienen");
		for(long _i3=0,_i3e=3;_i3<_i3e;_i3++){
			Var i3=_i3;
			sea.command(1,"trade",0,-200000000);
		}
		check(u.d.gold>=0,"Ungültige Eingaben abgewiesen");
		print("LOOP ",(fails==0?((Var)"PASS"):((Var)"FAIL")),", errors=",fails);
		quit(fails);
		return default;
	}
}
}
