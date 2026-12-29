#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Dörfer aller Mitspieler im gemeinsamen Heimathafen: Plätze, Beitritt, Abschied, Bauen und öffentliche Daten.</summary>
public sealed class TestHarbours : SceneTree
{
	readonly SimSea raw=SimSea.New();
	Var sea;
	int fails,checks;

	public static TestHarbours New()=>new TestHarbours();

	void check(bool ok,string what,Var detail=default)
	{
		checks++;
		print((ok?"OK   ":"FAIL ")+what+"  "+str(detail));
		if(!ok)fails++;
	}

	Var join(int id,string uid)
	{
		Var u=sea.join(id,uid,"Pirat "+uid,A(2,2,1,1,id%8,3,1,1));
		{Var t=u.d;t.intro=false;}
		return u;
	}

	int home(Var u)=>(int)u["quarter"].I;

	public override Var _initialize()
	{
		sea=(Var)raw;
		foreach(Var seed in Iter(A(1877,1,77,123456)))_plots(SimChart.New(seed),seed);
		_people();
		_building();
		_shared();
		print("harbours: ",checks-fails,"/",checks);
		quit(fails);
		return default;
	}

	void _plots(Var w,Var seed)
	{
		Var a=w.islands[0];
		Var taken=D();
		double stuck=0,wide=0,near=99;
		bool own=true;
		taken[SimChart.inn(a)["hut"]]=true;
		foreach(Var k in Iter(a["lots"]))taken[k]=true;
		for(int q=1;q<SimChart.room(a);q++){
			Var middle=SimChart.quarter_point(a,q);
			foreach(Var i in Iter(SimBook.DISTRICTS.size())){
				Var hut=a["quarters"][q-1][i];
				if(T(taken.has(hut)))own=false;
				taken[hut]=true;
				Var door=SimChart.district_door(a,i,q);
				stuck=System.Math.Max(stuck,w.resolve(door,0.4).distance_to(door).R);
				wide=System.Math.Max(wide,SimChart.district_site(a,i,q).distance_to(middle).R);
				foreach(Var j in Iter(3))near=System.Math.Min(near,SimBook.doorstep(a,j).distance_to(SimChart.district_site(a,i,q)).R);
			}
		}
		print("     Karte ",seed," Dörfer ",SimChart.room(a)," weitestes Haus ",wide);
		check(T(SimChart.room(a)>=6),"Mindestens sechs Dörfer haben Platz",SimChart.room(a));
		check(own,"Jedes Haus gehört höchstens zu einem Dorf");
		check(stuck<0.3,"Jede Tür liegt in Reichweite",stuck);
		check(wide<34,"Die Häuser eines Dorfs liegen beieinander",wide);
		check(near>4.9,"Die drei Bekannten behalten ihren Platz",near);
	}

	void _people()
	{
		Var a=sea.world.islands[0];
		int room=(int)SimChart.room(a).I;
		var seen=new System.Collections.Generic.HashSet<int>();
		for(int i=1;i<=room;i++)seen.Add(home(join(i,"gast"+i)));
		check(home(sea.players[1])==0,"Wer zuerst da ist, wohnt am Fahnenmast");
		check(seen.Count==room,"Bis zur Grenze hat jeder einen eigenen Platz",seen.Count);
		int third=home(sea.players[3]);
		sea.leave(3);
		Var guest=join(50,"neu");
		check(home(guest)==third,"Ein voller Hafen gibt den freien Platz weiter",home(guest));
		Var back=join(51,"gast3");
		check(home(back)>=0&&home(back)<room,"Bei Überfüllung teilen sich zwei einen Platz",home(back));
		check(back.d["quarter"]==third,"Der alte Platz bleibt gemerkt");
		sea.leave(50);
		sea.leave(51);
		check(home(join(52,"gast3"))==third,"Wer wiederkommt, bekommt seinen Platz zurück");
		sea.leave(5);
		check(home(join(53,"gast5"))==home(sea.players[53])&&sea.players[53]["quarter"]==sea.profiles["gast5"]["quarter"],"Auch nach einer neuen Verbindung");
		for(int i=60;i<80;i++)join(i,"voll"+i);
		var load=new int[room];
		foreach(Var u in Iter(sea.players.values()))load[home(u)]++;
		check(System.Linq.Enumerable.Max(load)-System.Linq.Enumerable.Min(load)<=1,"Viele Spieler verteilen sich gleichmäßig",str(System.Linq.Enumerable.Max(load)));
		foreach(Var id in Iter(sea.players.keys()))if(id>2)sea.leave(id);
		check(sea.players.size()==2,"Zwei bleiben übrig");
	}

	void _building()
	{
		Var a=sea.world.islands[0];
		Var host=sea.players[1];
		Var guest=sea.players[2];
		int q=home(guest);
		check(q>0,"Der Gast hat ein eigenes Dorf",q);
		foreach(Var each in Iter(A(host,guest))){
			Var u=each;
			u.deck=0;
			u.room=-1;
			u.y=0.0;
			{Var t=u.d;t.gold=9999;}
			{Var t=u.d.bag;t[SimBook.building_cost(0,0)[1]]=20;}
		}
		Var door=SimChart.district_door(a,0,q);
		guest.p=door;
		host.p=door;
		check(raw.find_focus(guest).size()>0&&raw.find_focus(guest)[0]=="town","E am eigenen Bauplatz baut",raw.find_focus(guest));
		check(T(raw.find_focus(host).is_empty())||raw.find_focus(host)[0]!="town","Am fremden Bauplatz baut niemand",raw.find_focus(host));
		Var before=hash(NetWire.public_data(sea));
		raw.develop(guest,0);
		check(guest.d.village_[0]==1&&host.d.village_[0]==0,"Nur das eigene Dorf wächst");
		Var folk=bytes_to_var(var_to_bytes(NetWire.public_data(sea)));
		check(hash(folk)!=before,"Der Ausbau geht an alle Mitspieler");
		check(SimBook.built(folk[2],0)==1&&folk[2]["quarter"]==q&&SimBook.built(folk[1],0)==0,"Alle sehen Stufe und Platz",folk[2]["village"]);
	}

	void _shared()
	{
		Var folk=NetWire.public_data(sea).duplicate(true);
		Var owners=SimBook.residents(folk,1);
		check(owners[0]==1&&owners[folk[2]["quarter"]]==2,"Jedes Dorf hat seinen Bewohner",owners);
		folk[9]=folk[2].duplicate(true);
		{Var t=folk[9];t["village"]=A(3,3,3,0,0,0,0,0,0,0);}
		check(SimBook.residents(folk,1)[folk[2]["quarter"]]==9,"Auf geteiltem Platz steht das größere Dorf");
		check(SimBook.residents(folk,2)[folk[2]["quarter"]]==2,"Das eigene Dorf geht immer vor");
		Var mine=sea.players[1].d;
		check(SimBook.flags(3,mine,folk,1).size()==0,"Freier Hafen ohne Flagge");
		{Var t=folk[2];t["towns"]=A(3);}
		check(SimBook.flags(3,mine,folk,1)==A(folk[2].look_[4]),"Eroberter Hafen trägt die Farbe des Mitspielers",SimBook.flags(3,mine,folk,1));
		mine.towns.append(3);
		check(SimBook.flags(3,mine,folk,1)==A(mine.look_[4],folk[2].look_[4]),"Die eigene Flagge weht oben",SimBook.flags(3,mine,folk,1));
		check(SimBook.flags(0,mine,folk,1).size()==3,"Über Sonnenkai wehen die Flaggen aller, höchstens drei");
		check(SimBook.residents(D(),0).size()==0,"Ohne Mitspieler bleibt alles leer");
	}
}
}
