#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Gasthaus, Hunger und Geschichte: Lage der Gasthaustür in allen Hafenstädten, Hunger sinkt und schwächt,</summary>
public sealed class TestTavern : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var fails=0;
	public Var checks=0;

	public TestTavern()
	{
		sea=(Var)SimSea.New();
	}
	public static TestTavern New(){var o=new TestTavern();o._init();return o;}

	public Var check(Var ok,Var what)=>check(ok,what,((Var)""));
	public Var check(Var ok,Var what,Var detail)
	{
		ok=tobool(ok);
		checks+=1;
		if(T(ok))print("OK   ",what,"  ",detail);
		else{
			fails+=1;
			print("FAIL ",what,"  ",detail);
		}
		return default;
	}

	public Var last_note(Var id)
	{
		id=toint(id);
		Var list=sea.notices.get(id,A());
		return (!T(list.is_empty())?list[-1]:A("",""));
	}

	public Var stand_at_inn(Var u,Var port)
	{
		port=toint(port);
		Var inn=SimChart.inn(sea.world.islands[port]);
		u.p=inn.door;
		u.y=maxf(sea.world.ground(u.p),0.0);
		u.room=-1;
		u.v=Vector2.ZERO;
		u.deck=0;
		u.eat=0.0;
		sea.age+=1.0;
		sea.notices.clear();
		return default;
	}

	public Var _init()
	{
		Var u=sea.join(1,"glutton","Hanne",A(2,2,2,2,2,2,1,1));
		u.safe_until=0.0;
		check(u.d.hunger==100.0,"Neue Spieler sind satt");
		check(u.d.story_.chapter==0,"Geschichte beginnt bei Kapitel 1");
		// Gasthäuser: in jeder Hafenstadt eins, Tür auf festem Boden, frei begehbar und nicht von einem Stand verdeckt.
		Var worst_land=99.0;
		Var worst_free=0.0;
		Var worst_stall=99.0;
		Var missing=A();
		foreach(Var port in Iter(sea.world.ports)){
			Var a=sea.world.islands[port];
			sea.world.ensure(port);
			Var inn=SimChart.inn(a);
			if(T(inn.is_empty())){
				missing.append(port);
				continue;
			}
			worst_land=minf(worst_land,SimChart.land(a,inn.door));
			worst_free=maxf(worst_free,sea.world.resolve(inn.door).distance_to(inn.door));
			foreach(Var spot in Iter(a.stalls))worst_stall=minf(worst_stall,spot.distance_to(inn.door));
		}
		check(missing.is_empty(),"Jede Hafenstadt hat ein Gasthaus",((Var)("ohne: %s"))%str(missing));
		check(worst_land>0.3,"Gasthaustür liegt an Land",((Var)("tiefste Stelle %.2f m"))%worst_land);
		check(worst_free<0.05,"Vor der Tür steht kein Hindernis",((Var)("verschoben um %.2f m"))%worst_free);
		check(worst_stall>4.7,"Kein Marktstand vor der Gasthaustür",((Var)("nächster Stand %.1f m"))%worst_stall);
		check(SimBook.inn_name(0)=="Zur Goldenen Möwe","Sonnenkai hat die Goldene Möwe");
		// Fokus und E an der Tür öffnen das Gasthaus.
		stand_at_inn(u,0);
		Var focus=sea.find_focus(u);
		check(!T(focus.is_empty())&&focus[0]=="inn","Fokus an der Gasthaustür",str(focus));
		sea.command(1,"interact");
		check(T(sea.inside(u))&&u.room==0&&last_note(1)==A("room",SimBook.inn_name(0)),"E führt in den Schankraum",str(last_note(1)));
		check(sea.near_inn(u)==0,"Im Schankraum darf man bestellen");
		stand_at_inn(u,0);
		check(!T(sea.inside(u)),"Vor der Tür ist man draußen");
		// Hunger sinkt: im Hafen ruhig halb so schnell, beim Rennen schneller, nie in der Hafenübung.
		{Var t1_=u.d;t1_.hunger=80.0;}
		sea.hunger_step(u,600.0);
		Var calm=80.0-u.d.hunger;
		check(absf(calm-600.0/3600.0*100.0*0.5)<0.1,"Ruhig im Hafen: halbe Rate",((Var)("%.2f"))%calm);
		{Var t2_=u.d;t2_.hunger=80.0;}
		u.mask=1;
		u.v=Vec2(5,0);
		sea.hunger_step(u,600.0);
		Var run=80.0-u.d.hunger;
		check(run>calm*3.0,"Rennen macht hungriger",((Var)("%.2f gegen %.2f"))%A(run,calm));
		u.mask=0;
		u.v=Vector2.ZERO;
		// Hunger schwächt: Ausdauer erholt sich langsamer, am Verhungern sinkt das Leben bis auf ein Zehntel.
		{Var t3_=u.d;t3_.hunger=100.0;}
		check(sea.fed(u)==1.0,"Satt: volle Erholung");
		{Var t4_=u.d;t4_.hunger=20.0;}
		check(absf(sea.fed(u)-0.6)<0.001,"Hungrig: 60 % Erholung");
		{Var t5_=u.d;t5_.hunger=0.0;}
		check(absf(sea.fed(u)-0.35)<0.001,"Verhungernd: 35 % Erholung");
		sea.notices.clear();
		u.hunger_level=2;
		{Var t6_=u.d;t6_.hunger=0.2;}
		Var vit=SimBook.vitality(u.d);
		u.life=vit;
		sea.hunger_step(u,30.0);
		check(u.d.hunger==0.0&&u.life<vit,"Ohne Essen sinkt das Leben",((Var)("%d / %d"))%A(u.life,vit));
		check(last_note(1)[1].contains("hungerst"),"Warnung beim Verhungern",str(last_note(1)));
		for(long _i=0,_ie=2000;_i<_ie;_i++){
			Var i=_i;
			sea.hunger_step(u,3.0);
		}
		check(u.life==ceili(vit*0.1),"Hunger tötet nicht",((Var)("%d (Grenze %d)"))%A(u.life,ceili(vit*0.1)));
		// Essen aus dem Rucksack stillt Hunger, auch bei voller Gesundheit.
		u.life=vit;
		{Var t7_=u.d.bag;t7_[8]=2;}
		u.eat=0.0;
		sea.command(1,"use",8);
		check(u.d.hunger==35.0&&u.d.bag[8]==1,"Proviant stillt Hunger",((Var)("%.0f"))%u.d.hunger);
		{Var t8_=u.d;t8_.hunger=95.0;}
		u.eat=0.0;
		sea.age+=1.0;
		sea.command(1,"use",8);
		check(u.d.bag[8]==1,"Satt und gesund: kein Essen verschwendet");
		// Speisen im Gasthaus: nur an der Tür, kostet Gold, Kapitänsplatte stärkt.
		{Var t9_=u.d;t9_.hunger=10.0;}
		{Var t10_=u.d;t10_.gold=100;}
		u.p=sea.world.dock(0)+Vec2(0,30);
		sea.age+=1.0;
		sea.command(1,"eat",0);
		check(u.d.gold==100&&u.d.hunger==10.0,"Bestellen nur im Gasthaus");
		stand_at_inn(u,0);
		u.life=roundi(vit*0.5);
		sea.command(1,"eat",1);
		check(u.d.gold==100-SimBook.DISHES[1][1]&&u.d.hunger==70.0,"Fisch mit Brot",((Var)("Gold %d, Hunger %.0f"))%A(u.d.gold,u.d.hunger));
		check(u.life>roundi(vit*0.5),"Gasthausessen heilt",((Var)("%d / %d"))%A(u.life,vit));
		stand_at_inn(u,0);
		sea.command(1,"eat",2);
		check(u.d.hunger==100.0&&u.life==vit,"Kapitänsplatte: satt und geheilt");
		{Var t11_=u.d;t11_.hunger=100.0;}
		check(sea.fed(u)>1.2,"Kapitänsplatte stärkt die Ausdauer",((Var)("%.2f"))%sea.fed(u));
		{Var t12_=u.d;t12_.gold=3;}
		stand_at_inn(u,0);
		sea.command(1,"eat",3);
		check(u.d.gold==3,"Ohne Gold kein Ingwertee");
		// Netzformat: Hunger im Kopf des Zustandspakets.
		{Var t22_=u.d;t22_.hunger=42.4;}
		Var st=NetWire.local_state(sea,u);
		Var back=NetWire.unpack(NetWire.pack(st),1);
		check(toint(back.hunger)==42,"Hunger im Netzpaket",((Var)("%s"))%str(back.get("hunger")));
		// Hafenübung: kein Hunger.
		sea.practice=true;
		{Var t23_=u.d;t23_.hunger=50.0;}
		sea.hunger_step(u,600.0);
		check(u.d.hunger==50.0,"Kein Hunger in der Hafenübung");
		print(((Var)("tavern: %d/%d"))%A(checks-fails,checks));
		quit(fails);
		return default;
	}
}
}
