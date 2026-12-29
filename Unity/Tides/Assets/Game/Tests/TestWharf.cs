#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Regeln des Werfthafens: Gelände, Ausbau, Anheuern, Lohn, Depot, Neubau durch Schiffbauer, Gespräche, Netzdaten.</summary>
public sealed class TestWharf : SceneTree
{
	int fails;
	SimSea sea;

	public static TestWharf New()=>new TestWharf();

	void check(bool ok,Var what)
	{
		print((ok?"OK   ":"FAIL ")+what);
		if(!ok)fails++;
	}

	void seconds(int n)
	{
		// Die Regeln zählen ganze Sekunden, alles andere darf stillstehen.
		for(int i=0;i<n;i++)foreach(Var u in Iter(sea.players.values()))sea.wharf_step(u);
	}

	string said(Var id)
	{
		string all="";
		foreach(Var n in Iter(sea.notices.get(id,A())))all+=str(n[1]).ToString()+"\n";
		sea.notices.erase(id);
		return all;
	}

	static int num(Var v)=>(int)toint(v).I;

	static string spot(Var a,Var p)
	{
		var d=SimChart.yard_axis();
		return $"k {(p-a.p).dot(d).R-a.r.R:0.0} s {(p-a.p).dot(d.orthogonal()).R:0.0}";
	}

	void ground()
	{
		var bad=new System.Collections.Generic.SortedSet<string>();
		foreach(Var seed in Iter(A(1877,1,77,123456,9001,42))){
			var w=SimChart.New(seed);
			Var a=w.islands[0];
			w.ensure(0);
			foreach(Var hut in Iter(a.huts))foreach(var p in new[]{(-17.0,10.6),(-4.0,9.6),(-3.5,-5.6),(-14.0,-10.0),(-19.9,-6.5)})
				if(hut[0].distance_to(SimStaff.at(a,p.Item1,p.Item2))<6.5)bad.Add($"{seed} Haus {hut[0]}");
			foreach(var p in new[]{(-20.9,7.6),(-12.6,7.6),(-20.9,13.4),(-12.6,13.4),(-9.5,9.6),(-3.5,-5.6),(-21.9,2.6),(-21.9,-2.6),(-18.0,-10.0),(-10.0,-10.0),(-4.5,-13.0)}){
				double h=SimChart.land(a,SimStaff.at(a,p.Item1,p.Item2)).R;
				if(h<1.0||h>3.9)bad.Add($"{seed} Höhe {h:0.0} bei {p}");
			}
			// Alle Wege der Arbeiter, eigene und fremde Plätze, mit und ohne Neubau, sind begehbar.
			foreach(Var order in Iter(A(D(),D("hull",1,"port",0,"slot",0,"stage",1,"yard",D()),D("hull",5,"port",0,"slot",1,"stage",1,"yard",D())))){
				Var d=D("name","Lina","gold",900,"wharf",3,"staff",A(3,3,3,3,3,3),"depot",A(5,5,5,5,5),"shift",A(0,0,0,0,0,0),"order",order);
				Var q=D("name","Tom","wharf",3,"staff",A(3,3,3,3,3,3),"order",T(order.is_empty())?A():A(order.hull_,0,1-order.slot,1));
				foreach(Var one in Iter(SimStaff.all(a,d,D(1,d,2,q),1))){
					Var path=one["haul"].path;
					for(int i=1;i<num(path.size());i++){
						Var from=path[i-1],to=path[i];
						int steps=num(ceili(from.distance_to(to)/0.4));
						for(int j=0;j<=steps;j++){
							Var p=from.lerp(to,(double)j/System.Math.Max(1,steps));
							double off=w.resolve(p,0.3).distance_to(p).R;
							bool pier=T(SimChart.yard_pier(a,p));
							if(off>0.02||(!pier&&SimChart.land(a,p).R<0.5))bad.Add($"{seed} {one["trade"]} {one.i} Abschnitt {i} weg {off:0.00} Höhe {SimChart.land(a,p)} bei {spot(a,p)}");
						}
					}
				}
			}
			Var front=SimStaff.desk(a);
			if(w.resolve(front,0.4)!=front)bad.Add($"{seed} Platz am Tisch");
			for(int k=-23;k<=2;k++)foreach(double s in new[]{-1.4,0.0,1.4}){
				Var p=SimStaff.at(a,k,s);
				if(w.resolve(p,0.4)!=p)bad.Add($"{seed} Werftstraße {k} {s}");
			}
			print($"seed {seed} Häuser {a.huts.size()} Dörfer {SimChart.room(a)}");
			if(num(SimChart.room(a))<6)bad.Add($"{seed} zu wenig Dörfer {SimChart.room(a)}");
		}
		int n=0;
		foreach(string line in bad)if(n++<40)print(line);
		check(bad.Count==0,"Gelände: eben, frei von Häusern, alle Wege begehbar");
	}

	public override Var _initialize()
	{
		ground();
		Var look=A(1,1,4,0,0,1,0,2);
		sea=SimSea.New(1877);
		Var u=sea.join(1,"chef-1","Lina",look);
		Var d=u.d;
		Var a=sea.world.islands[0];
		check(num(d["wharf"])==0&&num(d["staff"].size())==6&&num(d["depot"].size())==5,"Neues Profil hat die Felder");
		foreach(string k in new[]{"wharf","staff","depot","shift"})d.erase(k);
		sea.leave(1);
		u=sea.join(1,"chef-1","Lina",look);
		d=u.d;
		check(num(d["wharf"])==0&&num(d["staff"].size())==6,"Alter Spielstand bekommt die Felder");
		u.p=SimStaff.desk(a);
		d.gold=5000;
		{Var t=d.bag;t[9]=60;}
		said(1);
		sea.command(1,"wharf",0);
		check(num(d["wharf"])==0&&said(1).Contains("erstes Boot"),"Erst das eigene Boot, dann der Werfthafen");
		d.build_=SimBook.BUILT;
		Var focus=sea.find_focus(u);
		check(focus.size()==3&&focus[0]=="wharf","Tisch mit den Plänen ist erreichbar: "+str(focus));
		sea.command(1,"staff",0,1);
		check(SimStaff.crew(d)==0,"Ohne Werfthafen keine Mitarbeiter");
		sea.command(1,"interact");
		bool opens=false;
		foreach(Var n in Iter(sea.notices.get(1,A())))opens|=T(n[0]=="wharf");
		check(opens,"E am Tisch öffnet das Menü");
		sea.command(1,"wharf",0);
		check(num(d["wharf"])==1&&num(d.gold)==4880&&num(d.bag[9])==54,"Stufe 1 kostet 120 Gold und 6 Planken");
		d.gold=100;
		sea.command(1,"wharf",0);
		check(num(d["wharf"])==1&&num(d.gold)==100,"Ohne Gold kein Ausbau");
		d.gold=5000;
		for(int i=0;i<4;i++)sea.command(1,"staff",0,1);
		check(SimStaff.count(d,0)==3&&num(d.gold)==4820,"Höchstens drei Holzfäller, 60 Gold Handgeld");
		sea.command(1,"staff",1,1);
		said(1);
		sea.command(1,"staff",2,1);
		check(SimStaff.crew(d)==4&&said(1).Contains("besetzt"),"Stufe 1 hat vier Plätze");
		sea.command(1,"staff",9,1);
		sea.command(1,"staff",-1,1);
		sea.command(1,"wharf",7);
		check(SimStaff.crew(d)==4,"Unsinnige Befehle ändern nichts");
		// Lohn nur für fertige Stücke.
		int gold=num(d.gold);
		seconds(19);
		check(SimStaff.stored(d,0)==0&&num(d.gold)==gold,"Vor dem ersten Stück kein Lohn");
		seconds(1);
		check(SimStaff.stored(d,0)==1&&num(d.gold)==gold-8,"Drei Holzfäller: erste Planke nach 20 Sekunden, 8 Gold Lohn");
		seconds(55);
		check(SimStaff.stored(d,1)==1,"Ein Erzgräber: erstes Erz nach 75 Sekunden");
		seconds(500);
		check(SimStaff.stored(d,0)==20&&SimStaff.halt(d,0)=="Depot voll","Depot fasst 20 Stück");
		gold=num(d.gold);
		int ore=SimStaff.stored(d,1);
		seconds(150);
		check(num(d.gold)==gold-6*(SimStaff.stored(d,1)-ore),"Wer pausiert, kostet nichts");
		int bag=num(d.bag[9]);
		sea.command(1,"wharf",1);
		check(num(d.bag[9])==bag+20&&SimStaff.stored(d,0)==0&&SimStaff.stored(d,1)==0,"Depot in die Tasche geholt");
		{Var t=d["staff"];t[1]=0;}
		d.gold=57;
		seconds(60);
		check(num(d.gold)==57&&SimStaff.stored(d,0)==0&&SimStaff.halt(d,0)=="Gold fehlt","50 Gold bleiben immer in der Kasse");
		d.gold=58;
		seconds(20);
		check(num(d.gold)==50&&SimStaff.stored(d,0)==1,"Mit 58 Gold gibt es noch ein Stück");
		// Einlagern.
		d.gold=5000;
		{Var t=d.bag;t[9]=70;}
		sea.command(1,"wharf",0);
		sea.command(1,"wharf",0);
		check(num(d["wharf"])==3&&SimStaff.places(d)==12&&SimStaff.room(d)==60&&num(d.bag[9])==32,"Stufe 3: zwölf Plätze, 60 Stück je Ware");
		sea.command(1,"wharf",0);
		check(num(d["wharf"])==3,"Mehr Stufen gibt es nicht");
		check(System.Math.Abs(SimStaff.pace(d,0)-60/(3*1.5))<0.01,"Stufe 3 arbeitet anderthalbmal so schnell");
		int kept=SimStaff.stored(d,0);
		sea.command(1,"wharf",2);
		check(num(d.bag[9])==0&&SimStaff.stored(d,0)==kept+32,"Material eingelagert");
		// Neubau durch Schiffbauer.
		for(int t=0;t<5;t++){Var s=d["depot"];s[t]=0;}
		sea.command(1,"staff",5,1);
		sea.command(1,"staff",5,1);
		sea.command(1,"staff",5,1);
		check(SimStaff.count(d,5)==3&&SimStaff.halt(d,5)=="Kein Neubau","Schiffbauer warten auf einen Neubau");
		for(int i=0;i<4;i++)sea.command(1,"staff",0,-1);
		sea.command(1,"staff",1,-1);
		check(SimStaff.crew(d)==3,"Entlassen");
		d.gold=20;
		said(1);
		sea.command(1,"staff",3,1);
		check(SimStaff.crew(d)==3&&said(1).Contains("fehlen 90 Gold"),"Ohne Handgeld kommt niemand");
		d.gold=60000;
		sea.commission(u,2);
		check(!T(d.order.is_empty()),"Neubau bestellt");
		said(1);
		seconds(30);
		string wait=said(1);
		check(wait.Contains("Schiffbauer warten")&&wait.IndexOf("Schiffbauer")==wait.LastIndexOf("Schiffbauer"),"Fehlendes Material wird genau einmal gemeldet");
		Var ship=sea.fleet[1];
		Var where=ship.p;
		{Var s=d["depot"];foreach(int t in new[]{0,1,2,3,4})s[t]=60;}
		gold=num(d.gold);
		seconds(4);
		check(num(d.order.yard.get(9,0))==1&&num(d.gold)==gold-4,"Ein Teil nach gut drei Sekunden, 4 Gold Lohn");
		// Der Eigner segelt weg. Gebaut wird trotzdem, sein Schiff bleibt bei ihm.
		ship.p=a.p+Vec2(4000,0);
		where=ship.p;
		int need=0;
		for(int s=0;s<4;s++)foreach(Var item in Iter(SimBook.yard_need(2,s)))need+=num(SimBook.yard_need(2,s)[item]);
		int took=4;
		while(!T(d.order.is_empty())&&took<4000){seconds(1);took++;}
		check(T(In(2,d.bought))&&T(d.order.is_empty()),"Schiffbauer vollenden das Schiff in "+took+" Sekunden, "+need+" Teile");
		check(System.Math.Abs(took-need*15/4.5)<8,"Bauzeit stimmt mit der Anzeige überein");
		check(ship.p==where&&num(d.hull_)==0,"Das Schiff des Eigners bleibt auf See");
		int left=0;
		for(int t=0;t<5;t++)left+=SimStaff.stored(d,t);
		check(left==300-need,"Genau das nötige Material ist verbraucht");
		// Gespräche.
		said(1);
		d["staff"]=A(2,2,2,2,2,2);
		d["wharf"]=3;
		Var talk="";
		foreach(Var order in Iter(A(D(),D("hull",3,"port",0,"slot",0,"stage",2,"yard",D()))))foreach(Var money in Iter(A(10,5000)))foreach(int full in new[]{0,7,60}){
			d.order=order;
			d.gold=money;
			for(int t=0;t<5;t++){Var s=d["depot"];s[t]=full;}
			foreach(Var one in Iter(SimStaff.own(a,d))){
				Var person=SimGossip.partner(a,one.i,d);
				if(T(person.is_empty())||person.name_!=one.name_)talk="Nummer "+str(one.i);
				Var ctx=D("clock",700.0,"age",50.0,"weather",0,"d",d,"act",SimFolk.CHOP,"event",-1,"wish",D(),"done",false,"have",0);
				Var lines=A(SimGossip.greeting(a,person,ctx),SimGossip.shout(person,700.0,3),SimGossip.mutter(person,SimFolk.CHOP,2));
				for(int topic=0;topic<5;topic++)for(int turn=0;turn<4;turn++)lines.append(SimGossip.answer(sea.world,a,person,topic,turn,ctx));
				foreach(Var line in Iter(lines))if(line.length()<3||line.length()>235||T(line.contains("{"))||T(line.contains("%")))talk=line;
				ctx.turn=0;
				Var said_=VoiceWits.understand(sea.world,a,person,"Wie läuft die Arbeit?",ctx);
				if(said_.say_!=SimStaff.report(d,num(one["trade"])))talk="Antwort: "+said_.say_;
			}
		}
		check(talk=="","Alle Mitarbeiter reden verständlich "+talk);
		check(T(SimGossip.partner(a,303,d).is_empty())&&T(SimGossip.partner(a,302,d).is_empty())&&T(SimGossip.partner(a,300).is_empty())&&T(SimGossip.partner(a,399,d).is_empty()),"Unbekannte Nummern bleiben leer");
		d.order=D();
		d.gold=5000;
		for(int t=0;t<5;t++){Var s=d["depot"];s[t]=0;}
		Var first=SimStaff.own(a,d)[0];
		double hour=0;
		while(SimStaff.where(first,hour)[2]!=SimFolk.CHOP)hour++;
		sea.age=hour;
		u.p=SimStaff.where(first,hour)[0]+SimChart.yard_axis().orthogonal()*0.9;
		focus=sea.find_focus(u);
		check(focus.size()==3&&focus[0]=="talk"&&focus[2]>=300&&focus[2]<400,"Mitarbeiter ansprechbar: "+str(focus));
		// Vier Tätigkeiten im Takt, mit und ohne Last.
		var seen=new System.Collections.Generic.HashSet<string>();
		for(int s=0;s<200;s++)foreach(Var one in Iter(SimStaff.own(a,d))){
			Var spot=SimFolk.where(a,one,600.0,s);
			seen.Add(num(one["trade"])+":"+num(spot[2])+":"+(T(spot[4])?"true":"false"));
		}
		bool all=true;
		for(int t=0;t<5;t++)all&=seen.Contains(t+":"+SimFolk.WALK+":true")&&seen.Contains(t+":"+SimFolk.WALK+":false");
		check(all,"Alle Gewerke tragen Ware zum Depot");
		// Netz: öffentliche Daten und Darstellung bei Mitspielern.
		Var v=sea.join(2,"gast-2","Tom",look);
		Var folk=NetWire.public_data(sea);
		check(num(folk[1]["wharf"])==3&&num(folk[1]["staff"].size())==6&&num(SimBook.VERSION)==24,"Öffentliche Daten enthalten Stufe und Leute");
		check(SimStaff.shown(v.d,folk)==3,"Der Gast sieht den Werfthafen des Freundes");
		Var guests=SimStaff.all(a,v.d,folk,2);
		check(num(guests.size())==12&&guests[0].i>=1000,"Der Gast sieht alle zwölf Leute, aber nicht als eigene");
		check(guests[0].name_==first.name_,"Namen sind bei allen gleich");
		string save=JSON.stringify(D("staff",d["staff"],"shift",d["shift"])).ToString();
		check(save.Length>10,"Speicherbar: "+save);
		var watch=System.Diagnostics.Stopwatch.StartNew();
		for(int i=0;i<200;i++)SimStaff.all(a,d,folk,1);
		print("all "+watch.Elapsed.TotalMilliseconds/200+" ms");
		print(fails," Fehler");
		quit(fails);
		return default;
	}
}
}
