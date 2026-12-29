#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Begehbarer Schankraum: Eintreten und Hinausgehen, Wände und Möbel, freie Wege, Gäste, Hocker, Gespräche, Zimmer,</summary>
public sealed class TestTaproom : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public const double DT=1.0/60.0;
	public Var sea;
	public Var fails=0;
	public Var checks=0;

	public TestTaproom()
	{
		sea=(Var)SimSea.New();
	}
	public static TestTaproom New(){var o=new TestTaproom();o._init();return o;}

	public Var check(Var ok,Var what)=>check(ok,what,((Var)""));
	public Var check(Var ok,Var what,Var detail)
	{
		ok=tobool(ok);
		checks+=1;
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+what+"  "+str(detail));
		if(!T(ok))fails+=1;
		return default;
	}

	public Var local(Var u)
	{
		return u.p-SimChart.inn(sea.world.islands[u.room]).p;
	}

	public Var put(Var u,Var q)
	{
		u.p=SimChart.inn(sea.world.islands[u.room]).p+q;
		u.y=SimTaproom.floor_at(q);
		u.v=Vector2.ZERO;
		u.vy=0.0;
		u.stool=A();
		u.stamina=100.0;
		return default;
	}

	public Var walk(Var u,Var dir,Var seconds)=>walk(u,dir,seconds,((Var)0));
	public Var walk(Var u,Var dir,Var seconds,Var mask)
	{
		seconds=tofloat(seconds);mask=toint(mask);
		u.input_=dir;
		u.mask=mask;
		foreach(Var i in Iter(roundi(seconds/DT))){
			sea.age+=DT;
			sea._walk(u,DT);
		}
		u.input_=Vector2.ZERO;
		u.mask=0;
		return default;
	}

	// Ein Spieler am Fass. skill: wie weit neben der Mitte er noch drückt; 0 = drückt nie.
	public Var bout(Var u,Var skill)
	{
		skill=tofloat(skill);
		put(u,SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.5,0));
		sea.age+=5.0;
		sea.command(1,"interact");
		Var seconds=0.0;
		while(!T(u.get("bout",D()).is_empty())&&seconds<60.0){
			Var gap=absf(SimTavern.needle(u.bout.t+DT)-0.5);
			walk(u,Vector2.ZERO,DT,(skill>0.0&&u.bout.t>SimTavern.BOUT_LEAD&&gap<skill&&(u.previous&SimVoyage.JUMP)==0?SimVoyage.JUMP:((Var)0)));
			seconds+=DT;
		}
		return seconds;
	}

	public Var _wrestling(Var u)
	{
		{Var t3_=u.d;t3_.gold=500;}
		u.wrist=0;
		put(u,SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.5,0));
		sea.age+=5.0;
		Var focus=sea.find_focus(u);
		check(focus.size()>1&&focus[0]=="wrestle","Fokus Armdrücken",focus);
		sea.pulses.clear();
		sea.notices.clear();
		sea.command(1,"interact");
		check(!T(u.bout.is_empty())&&T(sea.notices.get(1,A()).any(Lam(_q3=>{Var n=Arg(_q3,0);return (Var)(n[0]=="bout"&&T(n[1].begins_with("start|")));}))),"E am Fass beginnt das Armdrücken",sea.notices.get(1,A()));
		walk(u,Vector2.ZERO,0.5);
		check(u.state_==SimTavern.POSE_WRESTLE&&local(u).distance_to(SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT,0))<0.02,"Man sitzt am Fass",A(u.state_,local(u)));
		check(SimTaproom.spot(0,SimTaproom.CHALLENGER,sea.age)[0].distance_to(local(u))>0.9,"Der Herausforderer macht Platz");
		Var back=NetWire.unpack(NetWire.pack(NetWire.local_state(sea,u)),1);
		check(back.me_.state_==SimTavern.POSE_WRESTLE&&absf(back.me_.elev-u.elev)<0.01,"Haltung und Stand im Netzpaket",A(back.me_.state_,back.me_.elev));
		check(sea.find_focus(u).size()==0,"Beim Armdrücken stört kein anderer Hinweis");
		walk(u,Vector2.RIGHT,1.0);
		check(T(u.bout.is_empty())&&u.d.gold==500,"Aufstehen vor dem Start");
		Var time=bout(u,0.0);
		check(u.d.gold==500&&time>5.0&&time<30.0,"Freies Training",A(u.d.gold,time));
		for(int step=1;step<=4;step++){
			time=bout(u,0.05);
			check(u.d.gold==500&&u.wrist==System.Math.Min(step,3)&&time<32.0,"Takt und Schwierigkeit",A(u.wrist,time));
		}
		time=bout(u,0.0);
		check(u.d.gold==500&&u.wrist==0,"Nach einer Niederlage beginnt das Training von vorn");
		check(sea.pulses.any(Lam(_q3=>{Var fx=Arg(_q3,0);return (Var)(fx[0]=="cheer");})),"Die Gäste jubeln");
		put(u,SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.5,0));
		sea.age+=5.0;
		sea.command(1,"interact");
		for(long i=0;i<3000&&!T(u.bout.is_empty());i++)walk(u,Vector2.ZERO,DT,(i%8<4?SimVoyage.JUMP:((Var)0)));
		check(u.d.gold==500&&u.wrist==0&&T(u.bout.is_empty()),"Blindes Hämmern gewinnt nicht");
		put(u,SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.5,0));
		{Var t4_=u.d;t4_.gold=5;}
		sea.age+=5.0;
		sea.command(1,"interact");
		check(!T(u.bout.is_empty())&&u.d.gold==5,"Training ohne Startgebühr");
		walk(u,Vector2.ZERO,3.0);
		sea.step_out(u);
		check(T(u.bout.is_empty()),"Hinausgehen beendet die Runde");
		sea.step_in(u,0);
		return default;
	}

	public Var _dance(Var u)
	{
		u.feast=0.0;
		put(u,SimTaproom.DANCE+Vec2(-1.4,0.2));
		sea.age+=5.0;
		Var focus=sea.find_focus(u);
		check(focus.size()>0&&focus[0]=="jig","Fokus Mittanzen",focus);
		sea.command(1,"interact");
		walk(u,Vector2.ZERO,1.0);
		check(u.state_==SimTavern.POSE_DANCE&&local(u).distance_to(SimTaproom.DANCE)<1.5,"Tanzen",A(u.state_,local(u)));
		Var back=NetWire.unpack(NetWire.pack(NetWire.local_state(sea,u)),1);
		check(back.me_.state_==SimTavern.POSE_DANCE,"Tanz im Netzpaket",back.me_.state_);
		walk(u,Vector2.ZERO,10.0);
		check(u.feast>sea.age+100.0,"Zehn Sekunden Tanz heben die Laune",u.feast-sea.age);
		walk(u,Vector2.LEFT,0.5);
		check(u.state_!=SimTavern.POSE_DANCE,"Loslaufen beendet den Tanz",u.state_);
		return default;
	}

	public Var _round(Var u)
	{
		Var mate=sea.join(2,"guest2","Tom",A(2,2,2,2,2,2,1,1));
		sea.finish_build(2);
		if(mate.deck!=0)sea.leave_deck(mate);
		sea.step_in(mate,0);
		u.feast=0.0;
		mate.feast=0.0;
		{Var t6_=u.d;t6_.gold=100;}
		sea.age+=100.0;
		sea.notices.clear();
		sea.command(1,"round");
		check(u.d.gold==100-SimTavern.ROUND_PRICE&&u.feast>sea.age+290.0&&mate.feast>sea.age+290.0,"Lokalrunde stärkt alle im Raum",A(u.d.gold,mate.feast-sea.age));
		check(sea.notices.get(2,A()).any(Lam(_q3=>{Var n=Arg(_q3,0);return (Var)(T(str(n[1]).contains("serviert Ingwertee")));})),"Der Mitspieler erfährt, wer zahlt",sea.notices.get(2,A()));
		sea.age+=2.0;
		sea.command(1,"round");
		check(u.d.gold==100-SimTavern.ROUND_PRICE,"Keine zweite Runde sofort danach");
		sea.age+=100.0;
		sea.command(1,"round");
		check(u.d.gold==100-SimTavern.ROUND_PRICE,"Ohne Gold keine Runde");
		// Zwei am Fass geht nicht.
		{Var t7_=mate.d;t7_.gold=100;}
		put(mate,SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.5,0));
		sea.command(2,"interact");
		put(u,SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.7,0));
		sea.wrestle(u);
		check(!T(mate.bout.is_empty())&&T(u.get("bout",D()).is_empty()),"Nur einer sitzt am Fass");
		sea.leave(2);
		return default;
	}

	public Var _init()
	{
		Var u=sea.join(1,"guest","Hanne",A(2,2,2,2,2,2,1,1));
		sea.finish_build(1);
		if(u.deck!=0)sea.leave_deck(u);
		Var inn=SimChart.inn(sea.world.islands[0]);
		u.p=inn.door;
		u.y=maxf(sea.world.ground(u.p),0.0);
		sea.command(1,"interact");
		check(sea.inside(u),"E an der Tür führt hinein",u.y);
		check(local(u).distance_to(SimTaproom.ENTRY)<0.01,"Man steht am Eingang",local(u));
		check(sea.world.port_at(u.p)==0&&T(sea.world.safe(u.p)),"Drinnen gilt der Hafen weiter als sicher");
		// Wände: in jede Richtung laufen, nie hinaus und nie durch Möbel.
		Var worst=-INF;
		Var inside_block=false;
		for(long _i=0,_ie=24;_i<_ie;_i++){
			Var i=_i;
			put(u,Vec2(0.8,2.6));
			walk(u,Vector2.RIGHT.rotated(TAU*i/24.0),4.0,1);
			Var q=local(u);
			worst=maxf(worst,maxf(absf(q.x)-SimTaproom.HALF.x,absf(q.y)-SimTaproom.HALF.y));
			foreach(Var box in Iter(SimTaproom.BLOCKS)){
				if(T(box.grow(-0.02).has_point(q)))inside_block=true;
			}
			foreach(Var t in Iter(SimTaproom.TABLES)){
				if(q.distance_to(t)<SimTaproom.TABLE_R)inside_block=true;
			}
			if(q.distance_to(SimTaproom.CASK)<SimTaproom.CASK_R)inside_block=true;
		}
		check(worst<=(-0.33),"Wände halten",worst);
		check(!T(inside_block),"Tresen, Kamin und Tische sind fest");
		// Erreichbarkeit: Rasterfüllung vom Eingang aus zu Tresen, Bühne, Kamin, Spieltisch und Treppe.
		Var goals=D("Tresen",Vec2(0,-2.4),"Bühne",Vec2(6.4,-3.0),"Navigator",Vec2(-6.2,0.4),"Spieltisch",SimTaproom.TABLES[0]+Vec2(1.5,0),"Treppe",SimTaproom.STAIR_FOOT,"Fass",SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.6,0),"Tanzfläche",SimTaproom.DANCE,"Zweiter Tisch",SimTaproom.TABLES[1]+Vec2(-1.3,0),"Dritter Tisch",SimTaproom.TABLES[2]+Vec2(0,1.4));
		Var open=A(Vector2i.ZERO);
		Var seen=D(Vector2i.ZERO,true);
		while(!T(open.is_empty())){
			Var c=open.pop_back();
			foreach(Var step in Iter(A(Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN))){
				Var n=c+step;
				Var q2=SimTaproom.ENTRY+Vec2(n)*0.2;
				if(T(seen.has(n))||absf(q2.x)>SimTaproom.HALF.x||absf(q2.y)>SimTaproom.HALF.y)continue;
				if(SimTaproom.resolve(0,q2,0.0).distance_to(q2)>0.01)continue;
				seen[n]=true;
				open.append(n);
			}
		}
		foreach(Var k in Iter(goals)){
			Var best=INF;
			foreach(Var n2 in Iter(seen))best=minf(best,((SimTaproom.ENTRY+Vec2(n2)*0.2)).distance_to(goals[k]));
			check(best<0.75,"Freier Weg: "+k,((Var)("%.2f m"))%best);
		}
		// Sprung im Raum und Podest.
		put(u,Vec2(0.8,2.6));
		walk(u,Vector2.ZERO,0.05,64);
		check(u.y>SimTaproom.DEPTH||u.vy>0.0,"Springen geht auch drinnen",u.y-SimTaproom.DEPTH);
		walk(u,Vector2.ZERO,1.5);
		check(absf(u.y-SimTaproom.DEPTH)<0.001&&T(u.on_floor),"Landung auf dem Boden",u.y);
		put(u,Vec2(6.6,-3.0));
		walk(u,Vector2.UP,1.0);
		check(u.y>SimTaproom.DEPTH+0.2,"Auf die Bühne steigen",u.y-SimTaproom.DEPTH);
		// Gäste: alle an erlaubten Orten, ansprechbar, benannt; in jedem Hafen gleich viele.
		Var bad=A();
		foreach(Var port in Iter(sea.world.ports)){
			Var cast=SimTaproom.people(port);
			foreach(Var k2 in Iter(cast.size())){
				if((cast[k2].name_).length()<2||T(SimGossip.partner(sea.world.islands[port],SimFolk.GUEST+k2).is_empty()))bad.append(A(port,k2));
				for(long _t2=0,_t2e=30;_t2<_t2e;_t2++){
					Var t2=_t2;
					Var q3=SimTaproom.spot(port,k2,t2*7.3)[0];
					// Niemand steht in einem Möbel. Oben auf der Galerie und hinter dem Tresen gelten eigene Regeln.
					if(k2!=SimTaproom.WATCHER&&T(SimTaproom.BLOCKS.any(Lam(_q3=>{Var box=Arg(_q3,0);return (Var)(T(box.has_point(q3)));}))))bad.append(A(port,k2,"im Möbel",q3));
					if(absf(q3.x)>SimTaproom.HALF.x||absf(q3.y)>SimTaproom.HALF.y)bad.append(A(port,k2,q3));
				}
			}
		}
		check(bad.is_empty(),"Achtzehn Gäste je Schankraum",str(bad).left(120));
		check(SimBook.innkeeper(0).ends_with(SimTaproom.person(0,SimTaproom.KEEPER).name_),"Am Tresen steht der richtige Wirt",SimTaproom.person(0,SimTaproom.KEEPER).name_);
		// Fokus: Tür, Tresen, Navigator, Spieltisch, Treppe.
		put(u,Vec2(0,5.4));
		check(sea.find_focus(u)[0]=="leave","Fokus Tür",sea.find_focus(u));
		put(u,Vec2(0,-2.6));
		check(sea.find_focus(u)[0]=="bar","Fokus Tresen",sea.find_focus(u));
		sea.notices.clear();
		sea.command(1,"interact");
		check(sea.notices.get(1,A()).any(Lam(_q26=>{Var n3=Arg(_q26,0);return (Var)(n3==A("inn","0"));})),"E am Tresen öffnet die Speisekarte",sea.notices.get(1,A()));
		put(u,SimTaproom.ARMCHAIR+Vec2(0.9,-0.6));
		Var focus=sea.find_focus(u);
		check(focus[0]=="talk"&&focus[2]==SimFolk.GUEST+SimTaproom.NAVIGATOR,"Fokus Navigator",focus);
		sea.age+=1.0;
		sea.notices.clear();
		sea.command(1,"interact");
		check(sea.notices.get(1,A()).any(Lam(_q29=>{Var n4=Arg(_q29,0);return (Var)(n4==A("talk",((Var)("0|%d"))%(SimFolk.GUEST+SimTaproom.NAVIGATOR)));})),"E am Navigator beginnt das Gespräch",sea.notices.get(1,A()));
		// Hocker: hinsetzen, aufstehen.
		Var free_=A();
		foreach(Var s in Iter(SimTaproom.stools())){
			if(!In(A(s[2],s[3]),SimTaproom.SITTING.values())&&s[2]==1)free_=s;
		}
		put(u,SimTaproom.resolve(0,free_[0]+((free_[0]-SimTaproom.TABLES[1])).normalized()*0.35,sea.age));
		focus=sea.find_focus(u);
		check(focus.size()>0&&In(focus[0],A("sit","talk")),"Fokus Hocker",focus);
		sea.age+=1.0;
		sea.room_use(u,A("sit","",0));
		walk(u,Vector2.ZERO,0.5);
		check(u.state_==12&&local(u).distance_to(free_[0])<0.01,"Sitzen",u.state_);
		Var back=NetWire.unpack(NetWire.pack(NetWire.local_state(sea,u)),1);
		check(back.me_.state_==12&&absf(back.me_.y-SimTaproom.DEPTH)<0.1,"Sitzen und Tiefe im Netzpaket",A(back.me_.state_,back.me_.y));
		walk(u,Vector2.RIGHT,0.4);
		check(T(u.stool.is_empty())&&u.state_!=12,"Loslaufen steht auf");
		// Zimmer: heilt, kostet Gold, allein wird es Morgen.
		u.life=5;
		{Var t2_=u.d;t2_.gold=100;}
		sea.clock=1300.0;
		sea.age+=60.0;
		sea.rent(u);
		check(u.life==SimBook.vitality(u.d)&&u.d.gold==100-sea.ROOM_PRICE&&sea.clock<500.0,"Zimmer: geheilt und Morgen",A(u.life,u.d.gold,sea.clock));
		sea.rent(u);
		check(u.d.gold==100-sea.ROOM_PRICE,"Kein zweites Zimmer sofort danach");
		_wrestling(u);
		_dance(u);
		_round(u);
		// Kein Kampf, kein Wasser, keine Werkzeuge drinnen.
		u.mask=8;
		sea.update(DT);
		check(T(sea.inside(u))&&u.state_!=5&&u.state_!=6,"Ein voller Schritt der Welt lässt den Gast drinnen",u.state_);
		u.mask=0;
		// Speichern: im Spielstand steht der Platz vor der Tür.
		sea.save_player(u);
		Var saved=Vec2(u.d.voyage[0],u.d.voyage[1]);
		check(saved.distance_to(inn.door)<2.0&&T(sea.inside(u)),"Gespeichert wird vor der Tür",((Var)("%.2f m"))%saved.distance_to(inn.door));
		// Hinaus.
		put(u,Vec2(0,5.4));
		sea.age+=1.0;
		sea.command(1,"interact");
		check(!T(sea.inside(u))&&u.y>(-1.0)&&u.p.distance_to(inn.door)<2.0,"E an der Tür führt hinaus",A(u.y,u.p.distance_to(inn.door)));
		for(long _i3=0,_i3e=120;_i3<_i3e;_i3++){
			Var i3=_i3;
			sea.update(DT);
		}
		check(u.y>(-0.5)&&u.state_==0,"Steht danach ruhig auf der Straße",A(u.y,u.state_));
		// Rettung und Rückruf holen den Spieler sauber heraus.
		sea.step_in(u,0);
		sea.revive(u);
		check(!T(sea.inside(u))&&u.room==(-1),"Nach der Rettung ist man draußen",u.y);
		print(((Var)("taproom: %d/%d"))%A(checks-fails,checks));
		quit(fails);
		return default;
	}
}
}
