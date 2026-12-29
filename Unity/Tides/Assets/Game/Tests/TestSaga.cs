#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Feste Geschichte vom ersten bis zum letzten Kapitel, Bauwerke im Heimatdorf und alte Spielstände.</summary>
public sealed class TestSaga : SceneTree
{
	readonly SimSea raw=SimSea.New();
	Var sea;
	public Var u,d;
	int fails,checks;

	public TestSaga(){}
	public static TestSaga New(){var o=new TestSaga();o._init();return o;}

	void check(bool ok,string what,Var detail=default)
	{
		checks++;
		print((ok?"OK   ":"FAIL ")+what+"  "+str(detail));
		if(!ok)fails++;
	}

	string id=>T(SimTale.now(d).is_empty())?"":SimTale.now(d)["id"].Str;

	// So lange wie im Spiel: einmal je Sekunde prüfen.
	void wait(double seconds)
	{
		for(int i=0;i<seconds;i++){
			sea.age+=1.0;
			raw.saga_step(u);
		}
	}

	void ashore(Var p)
	{
		u.room=-1;
		u.deck=0;
		u.p=p;
		u.y=maxf(sea.world.ground(p),0.0);
		u.v=Vector2.ZERO;
	}

	void inn(Var port)
	{
		sea.world.ensure(port);
		ashore(SimChart.inn(sea.world.islands[port])["door"]);
		sea.step_in(u,port);
	}

	void harbour()
	{
		sea.spawn_boat(u,0);
		ashore(sea.world.spawn(0));
	}

	bool build(int i)
	{
		harbour();
		int before=(int)SimBook.built(d,i).I;
		Var cost=SimBook.building_cost(i,before);
		d.gold+=cost[0];
		{Var t=d.bag;t[cost[1]]+=cost[2];}
		sea.command(1,"develop",i);
		sea.age+=1;
		return SimBook.built(d,i)==before+1;
	}

	void upgrade(int part)
	{
		harbour();
		Var price=SimBook.upgrade(d,part);
		d.gold+=price[0];
		{Var t=d.bag;t[price[1]]+=price[2];}
		sea.command(1,"upgrade",part);
	}

	public Var _init()
	{
		sea=(Var)raw;
		u=sea.join(1,"saga","Hanne",A(2,2,2,2,2,2,1,1));
		d=u.d;
		u.safe_until=0.0;
		_lots();
		_tables();
		_play();
		_works();
		_old();
		print("saga: ",checks-fails,"/",checks);
		quit(fails);
		return default;
	}

	void _lots()
	{
		Var a=sea.world.islands[0];
		sea.world.ensure(0);
		check(a["lots"].size()==SimBook.DISTRICTS.size()-3,"Jedes Bauwerk hat ein Grundstück",a["lots"]);
		Var tavern=SimChart.inn(a);
		check(!T(In(tavern["hut"],a["lots"])),"Das Gasthaus bleibt stehen");
		double near=99,far=0,stuck=0;
		foreach(Var i in Iter(SimBook.DISTRICTS.size())){
			Var p=SimChart.district_site(a,i);
			Var door=SimChart.district_door(a,i);
			print("     ",SimBook.DISTRICTS[i]," ",p-a.p," Tür ",door-a.p);
			foreach(Var j in Iter(i))near=System.Math.Min(near,p.distance_to(SimChart.district_site(a,j)).R);
			far=System.Math.Max(far,p.distance_to(SimChart.flag_point(a)).R);
			stuck=System.Math.Max(stuck,sea.world.resolve(door,0.4).distance_to(door).R);
		}
		check(near>5,"Bauwerke stehen einander nicht im Weg",near);
		check(far<45,"Alle Bauwerke liegen nahe am Fahnenmast",far);
		check(stuck<1.7,"Jede Tür liegt in Reichweite",stuck);
	}

	void _tables()
	{
		Var ids=A();
		bool sound=true;
		Var act=0;
		foreach(Var c in Iter(SimTale.STORY)){
			if(T(In(c["id"],ids))||c["act"]<act||c.tell_.length()<60||c.tell_.length()>230||c.goal.length()>36||c.gold<=0)sound=false;
			ids.append(c["id"]);
			act=c["act"];
		}
		check(sound&&ids.size()==21&&act==SimTale.ACTS.size()-1,"21 Kapitel in vier Akten, Texte passen in ihre Felder",ids.size());
		bool full=true;
		foreach(Var list in Iter(A(SimBook.DISTRICT_ICON,SimBook.DISTRICT_BONUS,SimBook.DISTRICT_SUPPLY,SimBook.DISTRICT_PRICE,SimBook.DISTRICT_NEED)))full&=list.size()==SimBook.DISTRICTS.size();
		check(full,"Alle Bauwerke haben Preis, Ware und Nutzen");
	}

	void _play()
	{
		check(id=="boat"&&SimTale.progress(d)==0,"Die Geschichte beginnt mit dem ersten Boot");
		wait(5);
		check(id=="boat","Ohne Boot geht es nicht weiter");
		Var gold=d.gold;
		sea.finish_build(1);
		wait(4);
		check(id=="intro"&&d.gold==gold+SimTale.STORY[0].gold,"Boot fertig, Kapitel 2 läuft von selbst",d.gold-gold);
		{Var t=d.quest;t.now=t.amount;}
		harbour();
		sea.command(1,"deliver");
		wait(4);
		check(id=="meet","Schatz abgegeben, weiter zu Corvin");
		inn(sea.world.ports[1]);
		wait(5);
		check(id=="meet","Corvin sitzt nur in Sonnenkai");
		inn(0);
		wait(4);
		check(id=="store","Corvin getroffen");
		check(build(0),"Speicher gebaut");
		wait(4);
		check(id=="sail","Speicher schließt sein Kapitel ab");
		upgrade(0);
		wait(4);
		check(id=="teeth"&&d.parts[0]==1,"Neues Segeltuch");
		sea.track(u,3);
		sea.track(u,2);
		check(SimTale.progress(d)==1,"Nur passende Siege zählen");
		sea.track(u,2);
		sea.track(u,2);
		wait(5);
		check(id=="teeth"&&T(d.story_["told"]),"Seesiege erzählt man im Gasthaus");
		Var guns=d.parts[2];
		inn(sea.world.ports[2]);
		wait(4);
		check(id=="splinter"&&d.parts[2]==guns+1,"Corvin bezahlt bessere Geschütze",d.parts);
		{Var t=d.bag;t[19]=4;}
		inn(0);
		sea.command(1,"story",1);
		check(id=="saw"&&d.bag[19]==1,"Knopf im Gasthaus gibt drei Fragmente ab",d.bag[19]);
		check(build(5),"Sägewerk gebaut");
		wait(4);
		upgrade(1);
		wait(4);
		check(id=="wreck","Spanten verstärkt");
		sea.track(u,3);
		inn(0);
		wait(4);
		check(id=="sloop"&&d.parts[3]==1,"Das Wrack bringt mehr Laderaum");
		harbour();
		d.gold+=SimBook.hull_price(d,1);
		sea.command(1,"hull",1);
		wait(4);
		check(id=="crew"&&d.hull_==1,"Schaluppe gekauft",d.hull_);
		{Var t=d.hands;t.append(0);}
		wait(4);
		check(id=="dock","Crew angeheuert");
		check(build(3),"Werfthalle gebaut");
		wait(4);
		check(id=="black","Weiter zur Schwarzen Flagge");
		{Var t=d.captains;t.append(sea.world.ports[1]);}
		inn(0);
		wait(4);
		check(id=="colours","Hafenverteidiger gemeldet");
		{Var t=d.towns;t.append(sea.world.ports[1]);}
		ashore(sea.world.spawn(0));
		wait(4);
		check(id=="wall","Flagge gehisst");
		Var hull=SimBook.max_hp(d);
		check(build(8)&&SimBook.max_hp(d)>hull,"Bastion macht den Rumpf stärker",SimBook.max_hp(d)-hull);
		wait(4);
		check(id=="tide","Bastion schließt Akt 3 ab");
		{Var t=d.seals;t.append(sea.world.landmarks[0]);}
		inn(0);
		wait(4);
		check(id=="town","Siegel gemeldet");
		foreach(Var i in Iter(A(0,1,2,4,6,7)))check(build((int)i.I),"Gebaut: "+SimBook.DISTRICTS[i].Str);
		wait(4);
		check(id=="schooner","Sonnenkai ist eine Stadt",SimBook.village(d));
		harbour();
		d.gold+=SimBook.hull_price(d,2);
		sea.command(1,"hull",2);
		wait(4);
		check(id=="deep","Schoner gekauft");
		sea.track(u,5);
		inn(0);
		wait(4);
		check(id=="compass","Der Herr der Tiefe ist besiegt");
		{Var t=d.bag;t[19]=5;}
		inn(sea.world.ports[1]);
		sea.command(1,"story",1);
		wait(5);
		check(id=="compass","Das Ende spielt nur in Sonnenkai");
		Var blades=d.bag[13];
		inn(0);
		wait(4);
		check(T(SimTale.over(d))&&d.bag[13]==blades+1&&d.bag[19]==0,"Sternenkompass vollendet",d.story_);
		wait(5);
		sea.command(1,"story",1);
		check(d.bag[13]==blades+1,"Die Belohnung gibt es nur einmal");
	}

	void _works()
	{
		// Reihenfolge und Grenzen.
		Var fresh=sea.join(2,"neuling","Ole",A(2,2,2,2,2,2,1,1));
		Var e=fresh.d;
		e.gold=9999;
		e.bag.fill(60);
		fresh.p=sea.world.spawn(0);
		sea.command(2,"develop",9);
		sea.command(2,"develop",-1);
		sea.command(2,"develop",10);
		check(SimBook.village(fresh.d)==0,"Das Kapitänshaus ist noch gesperrt");
		sea.command(2,"develop",0);
		check(SimBook.village(fresh.d)==1&&fresh.d.gold<9999,"Der Speicher ist sofort möglich",fresh.d.gold);
		// Vorräte wachsen nach und haben eine Grenze.
		harbour();
		sea.command(1,"harvest",-1);
		sea.age+=1;
		Var planks=d.bag[9];
		sea.age+=SimBook.YIELD_TIME*2+1;
		Var ready=SimBook.stock(d,5,sea.age);
		check(ready==2*SimBook.built(d,5),"Das Sägewerk arbeitet allein",ready);
		ashore(SimChart.district_door(sea.world.islands[0],5));
		Var focus=sea.find_focus(u);
		check(!T(focus.is_empty())&&focus[0]=="harvest","E am Sägewerk holt Planken ab",focus);
		sea.command(1,"interact");
		check(d.bag[9]==planks+ready&&SimBook.stock(d,5,sea.age)==0,"Planken im Rucksack",d.bag[9]-planks);
		focus=sea.find_focus(u);
		check(!T(focus.is_empty())&&focus[0]=="town","Danach lässt sich das Sägewerk ausbauen",focus);
		sea.age+=9999;
		check(SimBook.stock(d,5,sea.age)==SimBook.YIELD_STORE*SimBook.built(d,5),"Der Vorrat ist begrenzt");
		// Preise und Zölle.
		Var full=SimBook.upgrade(fresh.d,1)[0];
		{Var t=fresh.d.village_;t[3]=3;t[7]=2;t[9]=3;}
		check(SimBook.upgrade(fresh.d,1)[0]<full,"Die Werfthalle senkt Preise",SimBook.upgrade(fresh.d,1)[0]);
		e.towns=A(3);
		check(SimBook.toll(fresh.d)==49,"Das Zollhaus hebt die Zölle",SimBook.toll(fresh.d));
		check(SimBook.vitality(fresh.d)==130,"Das Kapitänshaus gibt Leben");
		// Die Crew flickt auf See, aber nicht im Gefecht.
		{Var t=fresh.d.village_;t[4]=2;}
		sea.finish_build(2);
		e.hp=40;
		Var ship=sea.fleet[2];
		ship.last_hit=sea.age;
		sea.tick_=240;
		raw.saga_step(fresh);
		check(fresh.d.hp==40,"Im Gefecht flickt niemand");
		ship.last_hit=sea.age-60;
		raw.saga_step(fresh);
		check(fresh.d.hp==46,"Die Crew flickt den Rumpf",fresh.d.hp);
	}

	void _old()
	{
		// Alte Fassung: sieben Kapitel, drei Bauwerke.
		foreach(Var done in Iter(8)){
			Var p=SimBook.hero("Alt",A(2,2,2,2,2,2,1,1));
			p.build_=SimBook.BUILT;
			p.intro=false;
			p.village_=A(1,0,2);
			p.erase("yields");
			p.story_=D("chapter",done,"active",done<7,"count",1,"base",0);
			{Var t=sea.profiles;t["alt"+str(done)]=p;}
			Var w=sea.join(20+done,"alt"+str(done),"Alt",A(2,2,2,2,2,2,1,1));
			Var c=SimTale.now(w.d);
			string at=T(c.is_empty())?"":c["id"].Str;
			check(at=="sail"&&w.d.village_.size()==SimBook.DISTRICTS.size()&&SimBook.village(w.d)==3,"Alter Stand nach Kapitel "+str(done).Str,at);
			// Wer alles Übrige nachholt, trifft kein altes Kapitel noch einmal.
			Var seen=A();
			while(!T(SimTale.over(w.d))){
				seen.append(SimTale.now(w.d)["id"]);
				SimTale.advance(w.d);
			}
			check(seen.size()==21-4-done,"Erledigte Kapitel kommen nicht wieder",seen.size());
			sea.leave(20+done);
		}
		Var twice=SimBook.hero("Neu",A(2,2,2,2,2,2,1,1));
		SimTale.adopt(twice);
		check(twice.story_.chapter==0,"Neue Spieler beginnen vorn");
	}
}
}
