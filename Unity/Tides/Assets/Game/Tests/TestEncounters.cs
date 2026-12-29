#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Begegnungen: Rückkehr besiegter Gegner, Reaktion auf Beschuss, Enterkampf bis zum Ende, Kraken und Sinken,</summary>
public sealed class TestEncounters : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,2,0,1,1,0,2);
	public const double DT=1.0/60.0;
	public Var fails=0;

	public TestEncounters()
	{
	}
	public static TestEncounters New(){var o=new TestEncounters();o._init();return o;}

	public Var check(Var ok,Var what)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+what);
		if(!T(ok))fails+=1;
		return default;
	}

	public Var fresh()=>fresh(((Var)1));
	public Var fresh(Var count)
	{
		count=toint(count);
		Var sea=(Var)SimSea.New();
		sea.next_event=1e9;
		sea.next_weather=1e9;
		for(long _id=1,_ide=L(count+1);_id<_ide;_id++){
			Var id=_id;
			sea.join(id,((Var)("crew-%d"))%id,((Var)("Maat %d"))%id,LOOK);
			sea.finish_build(id);
		}
		return sea;
	}

	public Var pass_time(Var sea,Var seconds)=>pass_time(sea,seconds,A());
	public Var pass_time(Var sea,Var seconds,Var said)
	{
		seconds=tofloat(seconds);
		foreach(Var i in Iter(roundi(seconds/DT))){
			sea.update(DT);
			foreach(Var list in Iter(sea.notices.values())){
				foreach(Var m in Iter(list))said.append(m[1]);
			}
			sea.notices.clear();
			sea.pulses.clear();
		}
		return said;
	}

	public Var stand(Var sea,Var u,Var p)
	{
		u.deck=0;
		u.p=p;
		u.y=sea.world.ground(p);
		u.v=Vector2.ZERO;
		u.wet=false;
		return default;
	}

	public Var boss_of(Var sea,Var home)
	{
		home=toint(home);
		foreach(Var id in Iter(sea.encounters[home])){
			if(T(sea.mobs[id].boss))return sea.mobs[id];
		}
		return D();
	}

	public Var _init()
	{
		returning();
		unloading();
		sniping();
		duel();
		convoy();
		kraken();
		homeward();
		prices();
		hosting();
		reunion();
		print("ENCOUNTERS ",(fails==0?((Var)"PASS"):((Var)"FAIL")),", errors=",fails);
		quit(fails);
		return default;
	}

	// Kurzer Verbindungsabbruch: Gast und Kapitän finden wieder zusammen, nach langer Zeit nicht mehr.
	public Var reunion()
	{
		Var sea=fresh(3);
		Var gang=Lam(_q1=>{
			foreach(Var id in Iter(sea.players)){
				if(sea.players[id].uid=="crew-2")return sea.players[id];
			}
			return default;});
		Var captain=sea.players[1];
		{Var t1_=sea.players[2];t1_.crew_=1;}
		{Var t2_=sea.fleet[1];t2_.p=Vec2(320,300);}
		sea.board(captain,1);
		sea.board(sea.players[2],1);
		pass_time(sea,0.5);
		sea.leave(2);
		pass_time(sea,7.0);
		sea.join(12,"crew-2","Maat 2",LOOK);
		check(gang.call().crew_==1&&gang.call().deck==1,"Gast kehrt nach Verbindungsabbruch an Bord zurück");
		sea.leave(1);
		check(gang.call().crew_==12&&gang.call().deck==0,"Ohne Kapitän steht der Gast für sich");
		pass_time(sea,7.0);
		sea.join(13,"crew-1","Maat 1",LOOK);
		check(gang.call().crew_==13&&gang.call().deck==13,"Kapitän kehrt zurück und nimmt die Crew wieder auf");
		check(sea.players[3].crew_==3,"Unbeteiligte bleiben allein");
		sea.leave(12);
		pass_time(sea,95.0);
		sea.join(14,"crew-2","Maat 2",LOOK);
		check(gang.call().crew_==14,"Nach langer Abwesenheit braucht es eine neue Einladung");
		{Var t3_=sea.players[14];t3_.crew_=13;}
		sea.leave(14);
		{Var t4_=sea.players[13].d;t4_.blocked=A("crew-2");}
		sea.join(15,"crew-2","Maat 2",LOOK);
		check(gang.call().crew_==15,"Gesperrte Spieler kehren nicht in die Crew zurück");
		return default;
	}

	// Wer weit vom Startplatz fällt, steht nach der Rückkehr trotzdem auf dem Boden und kann laufen.
	public Var returning()
	{
		Var sea=fresh();
		Var u=sea.players[1];
		Var seen=0;
		Var wrong=0;
		Var slope=0.0;
		for(long _home=1,_homee=30;_home<_homee;_home++){
			Var home=_home;
			Var a=sea.world.islands[home];
			if(a.kind==0)continue;
			stand(sea,u,a.p);
			sea.stream_encounters();
			foreach(Var id in Iter(sea.encounters[home].duplicate())){
				Var n=sea.mobs[id];
				if(!In(n.kind,A(0,4,5)))continue;
				// Fundort mit dem größten Höhenunterschied in der Nähe des Starts
				Var far=n.start_;
				for(long _k=0,_ke=16;_k<_ke;_k++){
					Var k=_k;
					Var q=sea.world.resolve(n.start_+Vector2.RIGHT.rotated(TAU*k/16.0)*14.0);
					if(absf(SimChart.land(a,q)-SimChart.land(a,n.start_))>absf(SimChart.land(a,far)-SimChart.land(a,n.start_)))far=q;
				}
				slope=maxf(slope,absf(SimChart.land(a,far)-SimChart.land(a,n.start_)));
				n.p=far;
				n.y=SimChart.land(a,far);
				sea.hurt_mob(n,u,n.life+9999);
				n.wake_=sea.age;
				sea.think(0.001);
				seen+=1;
				if(n.life<=0||absf(n.y-SimChart.land(a,n.p))>0.35||n.p.distance_to(n.start_)>1.0)wrong+=1;
			}
		}
		check(seen>40&&slope>1.5,((Var)("%d Landgegner, bis %.1f m Höhenunterschied"))%A(seen,slope));
		check(wrong==0,((Var)("Alle stehen nach der Rückkehr am Start auf dem Boden (falsch: %d)"))%wrong);
		return default;
	}

	// Wegsegeln und Wiederkommen verkürzt die Wartezeit nicht, danach kehrt der Boss aber zurück.
	public Var unloading()
	{
		Var sea=fresh();
		Var u=sea.players[1];
		Var a=sea.world.islands[2];
		stand(sea,u,a.p);
		sea.stream_encounters();
		Var g=boss_of(sea,2);
		sea.hurt_mob(g,u,g.life+9999);
		Var due=g.wake_;
		check(due-sea.age>299.0,"Besiegter Koloss bleibt 300 s fort");
		u.p=a.p+Vec2(-900,0);
		sea.stream_encounters();
		check(!T(sea.encounters.has(2)),"Insel wird aus der Ferne entladen");
		stand(sea,u,a.p);
		sea.stream_encounters();
		g=boss_of(sea,2);
		check(g.life==0&&T(is_equal_approx(g.wake_,due)),"Nach der Rückfahrt gilt die alte Wartezeit");
		sea.age=due+1.0;
		sea.think(0.001);
		check(g.life==g.max_life,"Danach steht der Koloss wieder");
		return default;
	}

	// Die Handkanone trifft auf 32 m. Der Koloss und einfache Gegner stellen den Schützen.
	public Var sniping()
	{
		Var sea=fresh();
		Var u=sea.players[1];
		Var a=sea.world.islands[2];
		stand(sea,u,a.p);
		sea.stream_encounters();
		Var g=boss_of(sea,2);
		foreach(Var id in Iter(sea.encounters[2])){
			if(id!=g.id){
				{Var t5_=sea.mobs[id];t5_.life=0;}
				{Var t6_=sea.mobs[id];t6_.wake_=1e9;}
			}
		}
		Var spot=Vector2.INF;
		for(long _k=0,_ke=72;_k<_ke;_k++){
			Var k=_k;
			Var q=sea.world.resolve(g.start_+Vector2.RIGHT.rotated(TAU*k/72.0)*30.0);
			Var h=sea.world.ground(q);
			if(h>0.6&&q.distance_to(g.start_)>28.4&&!T(SimBook.northstar(sea.world,D(g.id,g),q,h,q.direction_to(g.start_)).is_empty())){
				spot=q;
				break;
			}
		}
		check(spot!=Vector2.INF,"Schussplatz in 30 m Entfernung");
		stand(sea,u,spot);
		u.safe_until=sea.age+999.0;
		pass_time(sea,3.0);
		check(g.p.distance_to(g.start_)<1.6,"Ungestört bleibt der Koloss auf seinem Platz");
		sea.hurt_mob(g,u,40);
		Var gap=g.p.distance_to(u.p);
		for(long _i=0,_ie=4;_i<_ie;_i++){
			Var i=_i;
			pass_time(sea,1.0);
			u.p=spot;
			sea.hurt_mob(g,u,40);
		}
		check(g.p.distance_to(u.p)<gap-4.0,((Var)("Beschossen geht er auf den Schützen los: %.1f m statt %.1f m"))%A(g.p.distance_to(u.p),gap));
		u.p=a.p+Vec2(0,-900);
		g.fight=sea.age-20.0;
		g.hurt_at=-99.0;
		sea._colossus_ai(g,u,900.0,0.1);
		check(g.life==g.max_life&&absf(g.y-SimChart.land(a,g.p))<0.35,"Ohne Gegner heilt er dort, wo er steht");
		return default;
	}

	// Der Hafenverteidiger verschwindet nicht, solange jemand mit ihm kämpft oder auf seinem Deck steht.
	public Var duel()
	{
		Var sea=fresh();
		Var u=sea.players[1];
		{Var t7_=u.d;t7_.hull_=3;}
		{Var t8_=u.d;t8_.hp=SimBook.max_hp(u.d);}
		sea.spawn_boat(u,3);
		u.p=sea.world.spawn(3);
		sea.command(1,"duel");
		Var foe=D();
		foreach(Var n in Iter(sea.mobs.values())){
			if(T(n.has("captain")))foe=n;
		}
		check(!T(foe.is_empty()),"Hafenverteidiger nimmt die Forderung an");
		foe.p=foe.start_+Vec2(0,320);
		foe.life=toint(foe.max_life*0.5);
		Var ship=sea.fleet[1];
		ship.p=foe.p+Vec2(9,0);
		ship.anchor=true;
		sea.board(u,1);
		sea.board(u,foe.id);
		u.safe_until=sea.age+99.0;
		pass_time(sea,1.0);
		check(T(sea.mobs.has(foe.id))&&u.deck==foe.id,"320 m vom Start entfernt bleibt er da");
		sea.leave_deck(u);
		u.p=foe.start_+Vec2(0,-900);
		ship.p=u.p;
		sea.think(0.001);
		check(!T(sea.mobs.has(foe.id)),"Ohne Gegner in der Nähe segelt er davon");
		return default;
	}

	// Ein Weltereignis endet nicht unter den Füßen der Enterer.
	public Var convoy()
	{
		Var sea=fresh();
		Var u=sea.players[1];
		u.p=Vec2(420,0);
		sea.begin_event(1);
		Var n=sea.mobs[sea.@event.ids[0]];
		n.life=toint(n.max_life*0.5);
		Var ship=sea.fleet[1];
		ship.p=n.p+Vec2(9,0);
		ship.anchor=true;
		sea.board(u,1);
		sea.board(u,n.id);
		{Var t9_=sea.@event;t9_.until_=sea.age+2.0;}
		for(long _i=0,_ie=5;_i<_ie;_i++){
			Var i=_i;
			u.safe_until=sea.age+5.0;
			pass_time(sea,1.0);
		}
		check(T(sea.mobs.has(n.id))&&u.deck==n.id,"Konvoi bleibt, solange an Deck gekämpft wird");
		n.struck=true;
		n.fight=sea.age-20.0;
		{Var t10_=sea.@event;t10_.until_=sea.age+0.5;}
		Var said=pass_time(sea,1.5);
		check(!T(sea.mobs.has(n.id))&&u.deck==1,"Nach der Kapitulation endet es, der Enterer steht wieder auf dem eigenen Schiff");
		check(In("Das fremde Schiff ist davongesegelt.",said),"Der Enterer erfährt, warum");
		return default;
	}

	// Ein gesunkenes Schiff liegt in der Werft und wird nicht mehr festgehalten.
	public Var kraken()
	{
		Var sea=fresh();
		Var u=sea.players[1];
		Var spot=Vec2(600,600);
		for(long _i=0,_ie=400;_i<_ie;_i++){
			Var i=_i;
			Var p=Vector2.RIGHT.rotated(i*0.37)*(420.0+i*3.0);
			sea.world.ensure(sea.world.at(p));
			if(sea.world.at(p)==(-1)&&!T(sea.world.safe(p))){
				spot=p;
				break;
			}
		}
		Var ship=sea.fleet[1];
		ship.p=spot;
		ship.anchor=false;
		sea.board(u,1,true);
		Var k=sea._spawn(7,spot+Vec2(0,26),-1,2,true);
		k.phase=1;
		sea._grab(k,1);
		pass_time(sea,0.5);
		check(k.grab==1,"Kraken hält das Schiff");
		sea.hit_ship(ship,99999);
		Var berth=ship.p;
		pass_time(sea,4.0);
		check(k.grab==0&&ship.p.distance_to(berth)<1.0,((Var)("Geborgenes Schiff liegt ruhig im Hafen (%.2f m)"))%ship.p.distance_to(berth));
		check(sea.marks.all(Lam(_q9=>{Var m=Arg(_q9,0);return (Var)(m.kind!=SimSea.GRIP);})),"Der Griff verschwindet auch von der Anzeige");
		return default;
	}

	// „Zum Heimathafen“ ist eine Reise, kein Notfall: keine Erfahrung für die Crew, kein Warten.
	public Var homeward()
	{
		Var sea=fresh(2);
		sea.command(1,"invite",2);
		sea.command(2,"join",1);
		Var u=sea.players[1];
		Var mate=sea.players[2];
		mate.p=u.p+Vec2(1,0);
		sea.command(1,"rescue");
		check(!T(u.downed)&&u.respawn<=3.0,"Heimreise dauert auch neben der Crew 3 Sekunden");
		Var before=mate.d.xp;
		sea.rescue(mate,1);
		check(mate.d.xp==before,"Keine Erfahrung für eine Rettung ohne Notfall");
		return default;
	}

	// Verbesserungen gelten für die ganze Flotte: Der Umweg über die Jolle spart nichts.
	public Var prices()
	{
		Var d=SimBook.hero("Maat",LOOK);
		Var small=SimBook.upgrade(d,2);
		d.bought=A(0,5);
		d.hull_=5;
		Var big=SimBook.upgrade(d,2);
		d.hull_=0;
		check(small[0]==55&&big[0]==330&&SimBook.upgrade(d,2)==big,((Var)("Preis folgt dem größten eigenen Schiff: %d / %d Gold"))%A(small[0],big[0]));
		return default;
	}

	// Der Gastgeber sieht und hört jeden Effekt genau einmal, wie ein Einzelspieler.
	public Var hosting()
	{
		Var h=(Var)NetChannel.New();
		Var ok=h.serve(D("port",28291,"slot","encounters-host","max",4,"bind","127.0.0.1","listed",false,"seed",1877,"pvp",false),true,"Wirt",LOOK);
		check(ok,"Gastgeber startet");
		if(!T(ok))return default;
		for(long _i=0,_ie=30;_i<_ie;_i++){
			Var i=_i;
			h.update(DT);
		}
		Var copies=A();
		for(long _k=0,_ke=12;_k<_ke;_k++){
			Var k=_k;
			h.effects.clear();
			h.sea.effect("wood",h.sea.players[1].p,1.0,12.0,"probe");
			for(long _i2=0,_i2e=7;_i2<_i2e;_i2++){
				Var i2=_i2;
				h.update(DT);
			}
			copies.append(h.effects.filter(Lam(_q9=>{Var fx=Arg(_q9,0);return (Var)(fx[4]=="probe");})).size());
		}
		check(copies.all(Lam(_q11=>{Var n=Arg(_q11,0);return (Var)(n==1);})),((Var)("Jeder Effekt kommt beim Gastgeber einmal an: %s"))%str(copies));
		h.close();
		return default;
	}
}
}
