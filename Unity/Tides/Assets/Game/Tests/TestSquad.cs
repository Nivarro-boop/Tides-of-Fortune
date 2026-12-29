#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Eroberte Schiffe: Übernahme, Kommandant, eigene Fahrten, Geschwader, verlorenes Duell, Rückeroberung, Lösegeld und Spielstand.</summary>
public sealed class TestSquad : SceneTree
{
	Var sea;
	int fails,checks;

	public static TestSquad New(){var o=new TestSquad();o.Run();return o;}

	void Check(bool ok,string what,string detail="")
	{
		checks++;
		if(!ok)fails++;
		print((ok?"OK   ":"FAIL ")+what+(detail==""?"":"  ·  "+detail));
	}

	static readonly Var LOOK=A(2,2,2,2,2,2,1,1);

	Var Sea(int seed=1877)
	{
		sea=(Var)SimSea.New(seed);
		Var u=sea.join(1,"raider","Ines",LOOK);
		sea.finish_build(1);
		sea.next_event=1e9;
		sea.next_weather=1e9;
		return u;
	}

	// Freies Wasser ringsum, weit weg von Häfen.
	Var Water()
	{
		for(int r=0;r<60;r++)for(int j=0;j<16;j++){
			Var q=sea.world.dock(0)+Vector2.RIGHT.rotated(TAU*j/16.0)*(220+r*40);
			bool clear=!T(sea.world.safe(q));
			for(int k=0;k<20&&clear;k++)foreach(int far in new[]{60,150,260})clear&=sea.world.at(q+Vector2.RIGHT.rotated(TAU*k/20.0)*far)==(-1);
			if(clear)return q;
		}
		return sea.world.dock(0);
	}

	// Gegner längsseits entern und das Duell gewinnen.
	Var Win(Var u,int kind,int rank)
	{
		Var s=sea.fleet[u.id];
		Var n=sea._spawn(kind,s.p+Vec2(8,0),-1,rank);
		n.yaw=0.0;
		n.life=roundi(n.max_life*0.5);
		sea.age+=1.0;
		if(u.deck!=u.id)sea.board(u,u.id);
		sea.command(u.id,"grapple");
		sea.surrender(n);
		sea.age+=1.0;
		sea.command(u.id,"interact");
		return n;
	}

	void Go(double seconds,System.Action each=null)
	{
		for(int i=0;i<seconds*30;i++){each?.Invoke();sea.update(1.0/30);}
	}

	void Run()
	{
		Var u=Sea();
		Var d=u.d,s=sea.fleet[1];
		s.p=Water();
		s.yaw=0.0;
		s.anchor=true;
		sea.board(u,1,true);

		// ---- Sieg: das Schiff wechselt den Besitzer
		Var n=Win(u,1,3);
		Check(n.life==0&&d["squad"].size()==1&&sea.escorts.size()==1,"Sieger bekommt das fremde Schiff");
		Var r=d["squad"][0];
		Check(r["task"]==SimSquad.FLEET&&r["hull"]==2&&r["chief"]=="","Es folgt zuerst im Geschwader",str(r).Str);
		Check(T(sea.notices[1].any(Lam(q=>(Var)(Arg(q,0)[0]=="squad")))),"Die Schiffsseite öffnet sich");

		// ---- Kommandant und eigene Fahrten
		sea.command(1,"squad",r["id"],SimSquad.TRIPS);
		Check(r["task"]==SimSquad.FLEET,"Ohne Kommandant keine eigene Fahrt");
		sea.command(1,"squad",r["id"],10);
		Check(r["chief"]!=""&&r["skill"]==0,"Kommandant eingesetzt",r["chief"].Str);
		sea.command(1,"squad",r["id"],SimSquad.TRIPS);
		Check(r["task"]==SimSquad.TRIPS&&r["t"]>200,"Eigene Fahrt beginnt",SimSquad.status(r));
		Go(60);
		Check(sea.escorts.size()==0,"Das Schiff segelt davon");
		long gold=d.gold.I,goods=SimBook.count(d.prize).I;
		for(int i=0;i<240;i++)sea.squad_step(u);
		Check(r["trips"]>=1&&d.gold>gold&&SimBook.count(d.prize)>goods,"Beute kommt an",(d.gold.I-gold)+" Gold, "+(SimBook.count(d.prize).I-goods)+" Ware");
		// Genau die Hälfte: gleiche Fahrt mit bekannter Beute nachrechnen.
		bool half=true;
		Var dice=sea.rng;
		for(int i=0;i<40;i++){
			Var before=d.gold;
			dice.seed=500+i;
			r["trip"]=0;
			r["t"]=1.0;
			dice.seed=500+i;
			int all=(int)System.Math.Round((70+35*2)*dice.randf_range(0.8,1.25).R*1.3);
			dice.seed=500+i;
			sea.squad_step(u);
			half&=T(d.gold-before==(all+1)/2);
		}
		Check(half,"Der Anteil ist immer die Hälfte");

		// ---- Geschwader hält Anschluss
		sea.command(1,"squad",r["id"],SimSquad.FLEET);
		s.anchor=false;
		s.sail_=3;
		s.body.set_area(3);
		sea.command(1,"helm");
		double worst=0,near=1e9;
		int step=0;
		Go(75,()=>{
			u.stamp_=sea.age;
			u.mask=SimSea.COMFORT;
			if(++step>30*40&&sea.escorts.size()>0){
				double gap=sea.escorts.values()[0].p.distance_to(s.p).R;
				worst=System.Math.Max(worst,gap);
				near=System.Math.Min(near,gap);
			}
		});
		Check(sea.escorts.size()==1&&worst<75&&near>7,"Begleiter bleibt beim Schiff",$"{near:F0} bis {worst:F0} m, Fahrt {s.speed.R:F1} m/s");

		// ---- Netzformat
		Var st=NetWire.local_state(sea,u);
		Var back=NetWire.unpack(NetWire.pack(st),1);
		Var e=sea.escorts.values()[0],f=back["escorts"].get(e.id,D());
		Check(!T(f.is_empty())&&f.p.distance_to(e.p)<0.02&&f["unit"]==r["id"]&&f.owner_==1&&f.hull_==2,"Begleiter im Netzformat",str(f).Str);

		// ---- Begleiter kämpft mit und schont enterbare Schiffe
		Var foe=sea._spawn(1,e.p+Vec2(30,0),-1,2);
		foe.rage=1;
		foe.stun=99.0;
		Go(14,()=>{u.stamp_=sea.age;foe.stun=99.0;foe.p=e.p+Vec2(30,0);});
		Check(foe.life<foe.max_life&&foe.life>0,"Begleiter trifft den Gegner",foe.life.I+" / "+foe.max_life.I);
		foe.life=roundi(foe.max_life*0.5);
		long left=foe.life.I;
		Go(12,()=>{u.stamp_=sea.age;foe.stun=99.0;foe.p=e.p+Vec2(30,0);});
		Check(foe.life==left,"Enterbare Schiffe bleiben für den Kapitän");
		sea.mobs.erase(foe.id);

		// ---- Schwere Schäden: das Schiff geht nicht verloren
		sea.hurt_escort(e,9999);
		Check(d["squad"].size()==1&&r["task"]==SimSquad.HARBOUR&&!SimSquad.fit(r)&&sea.escorts.size()==0,"Beschädigtes Schiff läuft den Hafen an",SimSquad.status(r));
		sea.command(1,"squad",r["id"],SimSquad.FLEET);
		Check(r["task"]==SimSquad.HARBOUR,"Erst flicken, dann segeln");
		for(int i=0;i<90;i++)sea.squad_step(u);
		Check(SimSquad.fit(r),"Die Mannschaft flickt es");

		// ---- Flotte voll: plündern statt übernehmen
		while(d["squad"].size()<SimSquad.MOST)Win(u,2,1);
		int full=(int)d["squad"].size().I;
		Win(u,2,1);
		Check(full==SimSquad.MOST&&d["squad"].size()==full,"Höchstens fünf eroberte Schiffe");

		Lost();
		Saved();
		print("SQUAD ",(fails==0?"PASS":"FAIL")," checks=",checks," fails=",fails);
		quit(fails);
	}

	// Verlorenes Duell: beide Schiffe weg, Rückeroberung, Lösegeld.
	void Lost()
	{
		Var u=Sea();
		Var d=u.d,s=sea.fleet[1];
		d.bought=A(0,1,3);
		d.hull_=3;
		d.boat="Albatros";
		d.hp=SimBook.max_hp(d);
		{Var t=d.hold_;t[0]=SimBook.capacity(d)-2;}
		long cargo=d.hold_[0].I;
		sea.spawn_boat(u,0);
		Var place=Water();
		s.p=place;
		s.yaw=0.0;
		s.anchor=true;
		sea.board(u,1,true);
		Var n=sea._spawn(1,s.p+Vec2(9,0),-1,2);
		n.yaw=0.0;
		n.life=roundi(n.max_life*0.5);
		sea.age+=9.0;
		sea.command(1,"grapple");
		foreach(Var h_ in Iter(n.crew_)){Var h=h_;h.hp=0;}
		sea.think(0.066);
		Check(T(n.has("duel")),"Duell läuft");
		sea.leave_deck(u);
		sea.think(0.066);
		Check(!T(n.has("duel"))&&d.hull_==3,"Rückzug kostet kein Schiff");
		sea.board(u,1);
		sea.board(u,n.id);
		u.safe_until=0.0;
		sea.think(0.066);
		sea.hit_sailor(u,999,n.p,n.id);
		Check(u.respawn>0&&d["stolen"].size()==1&&d.hull_==1&&!In(3,d.bought),"Verloren: Der Sieger nimmt das Schiff mit",str(d["stolen"]).Str);
		Check(d.hold_[0]+d["stolen"][0]["hold"][0]==cargo&&SimBook.count(d.hold_)<=SimBook.capacity(d),"Ladung geteilt, nichts verschwindet");
		Var thief=Nil;
		foreach(Var m in Iter(sea.mobs.values()))if(T(m.has("debt")))thief=m;
		Check(thief!=Nil&&thief.hull_==3&&thief.p.distance_to(place)<30,"Das verlorene Schiff fährt unter fremder Flagge");
		Go(4);
		Check(u.respawn<=0&&u.life>0&&sea.fleet[1].p.distance_to(sea.world.dock(0))<60,"Weiter geht es im Heimathafen");
		// Weit weg verschwindet der Dieb, in der Nähe kreuzt er wieder dort.
		sea.mobs.clear();
		sea.encounters.clear();
		s=sea.fleet[1];
		s.p=place+Vec2(120,0);
		s.anchor=true;
		if(u.deck!=0)sea.leave_deck(u);
		sea.board(u,1,true);
		sea.squad_step(u);
		thief=sea.mobs.values()[0];
		Check(T(thief.has("debt"))&&thief.p.distance_to(place)<30,"Der Dieb kreuzt am alten Ort");
		thief.p=s.p+Vec2(8,0);
		thief.yaw=0.0;
		thief.life=roundi(thief.max_life*0.5);
		s.yaw=0.0;
		sea.age+=1.0;
		sea.command(1,"grapple");
		Check(u.deck==thief.id,"Dieb geentert");
		sea.surrender(thief);
		sea.age+=1.0;
		sea.command(1,"interact");
		Check(d["stolen"].size()==0&&In(3,d.bought)&&d["squad"].size()==0,"Schiff zurückerobert",str(d.bought).Str);
		Check(d.prize[0]>0,"Mit der Ladung, die an Bord blieb");
		// Lösegeld im Hafen.
		d.hull_=3;
		n=sea._spawn(1,s.p+Vec2(9,0),-1,2);
		u.return_ship=1;
		sea.forfeit(u,n);
		int price=SimSquad.ransom(d["stolen"][0]);
		if(u.deck!=0)sea.leave_deck(u);
		u.p=sea.world.dock(0);
		d.gold=price-1;
		sea.command(1,"squad",d["stolen"][0]["id"],30);
		Check(d["stolen"].size()==1,"Zu wenig Gold für das Lösegeld");
		d.gold=price+5;
		sea.command(1,"squad",d["stolen"][0]["id"],30);
		Check(d["stolen"].size()==0&&d.gold==5&&In(3,d.bought),"Gegen Lösegeld ausgelöst",price+" Gold");
		// Die Jolle ersetzt die Werft.
		d.hull_=0;
		sea.forfeit(u,n);
		Check(d.hull_==0&&d["stolen"].size()==0&&In(0,d.bought),"Die Jolle gibt es neu");
	}

	// Spielstand behält Schiffe und Aufträge, alte Stände bekommen leere Listen.
	void Saved()
	{
		Var u=Sea();
		Var d=u.d;
		{Var b=sea.fleet[1];b.p=Water();}
		{Var b=sea.fleet[1];b.yaw=0.0;}
		{Var b=sea.fleet[1];b.anchor=true;}
		sea.board(u,1,true);
		Win(u,1,2);
		sea.command(1,"squad",d["squad"][0]["id"],12);
		sea.command(1,"squad",d["squad"][0]["id"],SimSquad.TRIPS);
		Var vault=(Var)NetVault.New("qa-squad-"+str(Time.get_ticks_usec()));
		bool kept=T(vault.save(sea));
		Var next=(Var)SimSea.New();
		vault.restore(next,vault.read());
		Var v=next.join(1,"raider","Ines",LOOK);
		Var r=v.d["squad"][0];
		Check(kept&&r["chief"]==d["squad"][0]["chief"]&&r["task"]==SimSquad.TRIPS&&r["t"]<=SimSquad.TRIP*0.75+1,"Spielstand behält Schiff und Kommandant",SimSquad.status(r));
		foreach(string end in new[]{".tide",".tide.bak",".key"})DirAccess.remove_absolute("user://saves/"+vault.slot.Str+end);
		Var old=D("name","x");
		SimSquad.adopt(old);
		Check(old["squad"].size()==0&&old["stolen"].size()==0,"Alte Spielstände werden ergänzt");
		// Selbst übernehmen und verkaufen, nur im Hafen.
		sea.command(1,"squad",d["squad"][0]["id"],20);
		Check(d["squad"].size()==1,"Übernehmen nur im Hafen");
		sea.leave_deck(u);
		sea.spawn_boat(u,0);
		{Var b=sea.fleet[1];b.anchor=true;}
		u.p=sea.world.dock(0);
		Var hull=d["squad"][0]["hull"];
		sea.command(1,"squad",d["squad"][0]["id"],20);
		Check(d["squad"].size()==0&&In(hull,d.bought),"Schiff in die eigene Flotte übernommen");
	}
}
}
