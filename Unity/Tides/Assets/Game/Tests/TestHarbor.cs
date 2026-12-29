#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestHarbor : SceneTree
{
	public Var look;
	public Var c;
	public Var sea;
	public Var s;
	public Var u;
	public Var errors=0;

	public TestHarbor()
	{
		look=A(1,1,4,0,0,1,0,2);
		c=(Var)NetChannel.New();
	}
	public static TestHarbor New(){var o=new TestHarbor();o._init();return o;}

	public Var check(Var ok,Var label)
	{
		if(!T(ok))errors+=1;
		print((T(ok)?((Var)("OK ")):((Var)("FAIL "))),label);
		return default;
	}

	public Var advance(Var n)=>advance(n,Vector2.ZERO);
	public Var advance(Var n,Var dir)
	{
		foreach(Var i in Iter(n)){
			sea.set_input(1,dir,0,0);
			sea.update(1.0/60);
		}
		return default;
	}

	// Wartet bis cond erfüllt ist (höchstens n Schritte), mit konstanter Eingabe.
	public Var until(Var n,Var cond)=>until(n,cond,Vector2.ZERO,((Var)0));
	public Var until(Var n,Var cond,Var dir)=>until(n,cond,dir,((Var)0));
	public Var until(Var n,Var cond,Var dir,Var mask)
	{
		n=toint(n);mask=toint(mask);
		foreach(Var i in Iter(n)){
			if(T(cond.call()))return tobool(true);
			sea.set_input(1,dir,0,mask);
			sea.update(1.0/60);
		}
		return tobool(cond.call());
	}

	// Normale Steuerung wie ein Spieler: Kurs halten, rechtzeitig Segel bergen, langsam längsseits.
	public Var approach()
	{
		Var r=s.body;
		for(long _i=0,_ie=2400;_i<_ie;_i++){
			Var i=_i;
			Var delta=sea.training_goal()-s.p;
			if(absf(delta.y)<5.5&&r.vel.length()<=1.19)return tobool(true);
			Var target=(sea.lesson==2&&delta.y<(-6)?clampf(atan2(delta.x,maxf(9.0,-delta.y)),0.0,0.30):((Var)0.0));
			Var turn=clampf(angle_difference(s.yaw,target)*1.6-r.omega*2.4,-0.45,0.45);
			Var x=(absf(turn-r.order)>0.012?signi(roundi((turn-r.order)*100.0)):((Var)0));
			Var y=(delta.y>(-23)&&s.sail_>0?((Var)1):((Var)0));
			sea.set_input(1,Vec2(x,y),0,0);
			sea.update(1.0/60);
		}
		return tobool(false);
	}

	public Var depart()
	{
		Var count=sea.drills;
		sea.command(1,"rig",0);
		return tobool(until(2400,Lam(_q1=>tobool(sea.drills>count)),Vector2.DOWN));
	}

	public Var _init()
	{
		c.train("Mara",look);
		sea=c.sea;
		s=sea.fleet[1];
		u=sea.players[1];
		for(long _attempt=0,_attempte=2;_attempt<_attempte;_attempt++){
			Var attempt=_attempt;
			sea.command(1,"drill");
			sea.command(1,"lines");
			check(!T(s.line_),"distance");
			until(1800,Lam(_q2=>(Var)(s.p.y<=51)));
			sea.command(1,"lines");
			check(!T(s.line_)&&s.body.vel.length()>1.2,"speed");
			check(approach(),"approach");
			Var heading=s.yaw;
			s.yaw=0.5;
			sea.command(1,"lines");
			check(!T(s.line_),"angle");
			s.yaw=heading;
			sea.command(1,"lines");
			Var pos=s.p;
			advance(120,Vector2.UP);
			check(T(s.line_)&&pos.distance_to(s.p)<0.6&&absf(s.speed)<0.3&&s.sail_==0,"lines hold "+str(pos.distance_to(s.p)));
			Var state=NetWire.unpack(NetWire.pack(NetWire.local_state(sea,u)),1);
			check(state.ships[1].line_,"wire");
			for(long _j=0,_je=5;_j<_je;_j++){
				Var j=_j;
				sea.command(1,"lines");
			}
			check(sea.drills==attempt&&!T(s.line_),"no duplicate");
			check(T(depart())&&sea.drills==attempt+1,"depart");
		}
		check(!T(c.save())&&T(sea.mobs.is_empty()),"isolated training");
		sea.command(1,"anchor");
		check(until(1800,Lam(_q8=>(Var)(T(s.anchor)&&s.winch==0&&s.body.secure>1.0))),"anchor bites");
		Var stop=s.p;
		advance(80,Vector2.RIGHT);
		check(T(s.anchor)&&stop.distance_to(s.p)<0.8&&absf(s.speed)<0.3,"anchor holds "+str(stop.distance_to(s.p)));
		sea.command(1,"anchor");
		advance(10);
		check(s.winch<0,"lifting");
		check(until(600,Lam(_q10=>(Var)(!T(s.anchor)&&s.winch==0))),"free");
		foreach(Var course in Iter(A(1,2))){
			sea.command(1,"drill",course);
			Var total=sea.drills;
			Var docked=approach();
			print("APPROACH ",course," offset=",s.p-sea.training_goal()," angle=",rad_to_deg(s.yaw)," v=",s.body.vel.length());
			sea.command(1,"lines");
			check(T(docked)&&T(s.line_),"normal controls dock "+str(course));
			sea.command(1,"lines");
			check(T(depart())&&sea.drills==total+1,"normal controls depart "+str(course));
		}
		sea.command(1,"drill",3);
		Var before_anchor=sea.drills;
		advance(90);
		sea.command(1,"anchor");
		advance(480);
		check(sea.drill_stage==5&&sea.drills==before_anchor,"missed circle");
		sea.command(1,"drill");
		until(2000,Lam(_q15=>(Var)(s.p.distance_to(sea.training_goal())<3.5)));
		advance(3,Vector2.DOWN);
		check(s.sail_==0&&s.body.vel.length()>1.2&&s.p.distance_to(sea.training_goal())<4,"fast inside circle");
		sea.command(1,"anchor");
		advance(420);
		check(sea.drill_stage==5&&sea.drills==before_anchor,"fast throw rejected despite holding in circle");
		sea.command(1,"drill");
		until(2000,Lam(_q16=>(Var)(sea.training_goal().y-s.p.y>(-23))));
		advance(4,Vector2.DOWN);
		until(2400,Lam(_q17=>(Var)(s.p.distance_to(sea.training_goal())<3.9||s.p.y<sea.training_goal().y)));
		check(s.sail_==0&&s.speed>0&&s.body.vel.length()<1.2&&s.p.distance_to(sea.training_goal())<4,"coasting inside");
		sea.command(1,"anchor");
		until(600,Lam(_q18=>(Var)(T(s.anchor)&&s.winch==0&&s.body.secure>0.5)));
		print("ANCHOR ",sea.result);
		sea.command(1,"anchor");
		check(sea.drill_stage==1&&s.winch==0,"cannot lift early");
		check(T(until(900,Lam(_q19=>(Var)(sea.drill_stage==2))))&&sea.drills==before_anchor,"four seconds hold");
		sea.command(1,"anchor");
		check(T(until(600,Lam(_q20=>(Var)(sea.drill_stage==3))))&&!T(s.anchor)&&sea.drills==before_anchor+1,"lifted");
		c.close();
		sea=(Var)SimSea.New();
		u=sea.join(1,"pilot","Mara",look);
		s=sea.fleet[1];
		sea.finish_build(1);
		{Var t1_=u.d;t1_.gold=500;}
		for(long _j2=0,_j2e=4;_j2<_j2e;_j2++){
			Var j2=_j2;
			u.p=(sea.world.islands[0].stalls)[j2];
			Var ctx=sea.find_focus(u);
			check(ctx[0]=="menu"&&ctx[2]==j2,"dialog "+str(j2));
			sea.command(1,"hire",j2);
			sea.command(1,"hire",j2);
		}
		check(u.d.gold==150&&u.d.hands.size()==4,"hiring");
		foreach(Var port in Iter(A(3,sea.world.ports[2],sea.world.ports[3]))){
			if(T(u.deck))sea.leave_deck(u);
			u.respawn=0;
			sea.spawn_boat(u,port);
			sea.board(u,1,true);
			sea.command(1,"duel");
			sea.command(1,"duel");
			if(T(sea.mobs.is_empty())){
				check(false,"boss missing");
				break;
			}
			Var rival=sea.mobs.values().back();
			check(rival.home==port&&!T(sea.world.safe(rival.p)),"challenge");
			sea.fire(u);
			check(sea.rounds.is_empty(),"safe port");
			s.p=sea.world.dock(port)+Vec2(0,51);
			u.p=s.p;
			u.shot_=0;
			{Var t2_=u.d;t2_.hp=130;}
			Var cash=u.d.gold;
			for(long _i=0,_ie=1800;_i<_ie;_i++){
				Var i=_i;
				sea.age+=1.0/60;
				s.fire_=maxf(0,s.fire_-1.0/60);
				for(long _k=0,_ke=2;_k<_ke;_k++){
					Var k=_k;
					{Var t3_=s.reload;t3_[k]=maxf(0,s.reload[k]-1.0/60);}
				}
				u.shot_=s.fire_;
				u.yaw_input=sea.B.heading(s.p.direction_to(rival.p));
				// Breitseiten: Gegner querab halten und die Batterie direkt abfeuern (wie ein bemanntes Geschütz).
				s.yaw=wrapf(u.yaw_input-PI*0.5,-PI,PI);
				sea.fire(u);
				sea.think(1.0/60);
				sea.shots(1.0/60);
				if(rival.life<=0||!T(u.helm_))break;
			}
			check(rival.life==0&&In(port,u.d.captains)&&u.d.gold>cash,"salvos "+str(port)+" hp="+str(u.d.hp)+" enemy="+str(rival.life));
			sea.think(0.1);
			sea.rounds.clear();
		}
		sea.spawn_boat(u,3);
		u.p=s.p;
		s.line_=true;
		s.anchor=false;
		Var vault=(Var)NetVault.New("qa-harbor-"+str(Time.get_ticks_usec()));
		check(vault.save(sea),"save");
		Var restored=(Var)SimSea.New();
		vault.restore(restored,vault.read());
		Var player=restored.join(1,"pilot","Mara",look);
		check(player.d.captains.size()==3&&player.d.mates.size()==4&&T(restored.fleet[1].line_),"reload");
		Var old=vault.read();
		old.erase("sea_scale");
		old.erase("isle_size");
		Var point=Vec2(218,74)+Vec2(5,44);
		foreach(Var k2 in Iter(A(0,3))){
			{Var t4_=old.profiles.pilot.voyage;t4_[k2]=point.x;}
			{Var t5_=old.profiles.pilot.voyage;t5_[k2+1]=point.y;}
		}
		Var migrated=(Var)SimSea.New();
		vault.restore(migrated,old);
		migrated.join(1,"pilot","Mara",look);
		check((migrated.fleet[1].p).distance_to(migrated.world.dock(3))<6,"legacy offset");
		print("HARBOR errors=",errors);
		quit(errors);
		return default;
	}
}
}
