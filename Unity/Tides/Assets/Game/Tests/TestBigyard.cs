#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestBigyard : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var fails=0;

	public TestBigyard()
	{
		sea=(Var)SimSea.New();
	}
	public static TestBigyard New(){var o=new TestBigyard();o._init();return o;}

	public Var check(Var ok,Var what)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+what);
		if(!T(ok))fails+=1;
		return default;
	}

	public Var step(Var u)=>step(u,Vector2.ZERO);
	public Var step(Var u,Var dir)
	{
		sea.set_input(u.id,dir,0.0,0);
		sea.update(1.0/60.0);
		return default;
	}

	public Var use(Var u)
	{
		sea.command(u.id,"interact");
		u.last_use=-9.0;
		return default;
	}

	public Var heard(Var id,Var text)
	{
		id=toint(id);
		foreach(Var n in Iter(sea.notices.get(id,A()))){
			if(In(text,n[1]))return tobool(true);
		}
		return tobool(false);
	}

	public Var fill(Var d,Var need)=>fill(d,need,((Var)"bag"));
	public Var fill(Var d,Var need,Var into)
	{
		foreach(Var item in Iter(need)){{Var t1_=d[into];t1_[item]+=need[item];}}
		return default;
	}

	public Var _init()
	{
		Var look=A(1,1,4,0,0,1,0,2);
		Var u=sea.join(1,"captain","Mara",look);
		Var v=sea.join(2,"mate","Ole",look);
		Var w=sea.join(3,"rival","Rike",look);
		foreach(Var id in Iter(A(1,2,3))){
			sea.finish_build(id);
			foreach(Var item in Iter(A(1,2,6,9,16))){
				{Var t2_=(sea.players[id].d).bag;t2_[item]=0;}
				{Var t3_=(sea.players[id].d).hold_;t3_[item]=0;}
			}
		}
		sea.command(1,"invite",2);
		sea.command(2,"join",1);
		check(v.crew_==1&&w.crew_==3,"Mara und Ole in einer Crew, Rike allein");
		Var d=u.d;
		Var port=sea.world.port_at(u.p);
		check(port==d.home,"Start im Heimathafen");
		Var a=sea.world.islands[port];
		// Werftsteg und Hellingbecken.
		Var pier=a.p+SimChart.yard_axis()*(a.r+20.0);
		check(T(SimChart.pier(a,pier))&&sea.world.ground(pier)>=SimBook.PIERY-0.01,"Werftsteg ist begehbar");
		Var basin=SimChart.berth(a,0,3);
		check(T(SimChart.slip(a,basin))&&!T(sea._ship_clear(basin,SimChart.berth_yaw(),1)),"Schiffe fahren nicht ins Hellingbecken");
		check(sea.world.floor_y(SimChart.berth(a,0,5))<(-0.8)&&sea.world.floor_y(SimChart.berth(a,1,5))<(-0.8),"Hellinge liegen im Wasser");
		check(sea.world.safe(SimChart.berth(a,1,5)+SimChart.yard_axis()*18.0),"Werft liegt in der Schutzzone");
		// Kiel legen.
		d.gold=100;
		sea.command(1,"order",0);
		sea.command(1,"order",3);
		check(T(d.order.is_empty())&&T(heard(1,"Anzahlung fehlen")),"Zu wenig Gold für die Anzahlung");
		d.gold=5000;
		sea.command(1,"order",0);
		check(d.order.is_empty(),"Ohne Neubau gibt es nichts abzubrechen");
		sea.command(1,"order",3);
		Var fee=SimBook.yard_fee(3);
		check(!T(d.order.is_empty())&&d.order.hull_==3&&d.order.port==port&&d.order.slot==0&&d.order.stage==0,"Kiel für eine Brigg gelegt");
		check(d.gold==5000-fee&&fee<SimBook.COST[3]/2,((Var)("Anzahlung %d Gold bezahlt"))%fee);
		sea.command(1,"order",4);
		check(d.order.hull_==3&&d.gold==5000-fee,"Nur ein Neubau gleichzeitig");
		sea.command(1,"hull",3);
		check(!In(3,d.bought)&&d.hull_==0&&T(heard(1,"entsteht schon")),"Bauklasse nicht zusätzlich kaufbar");
		check(NetWire.public_data(sea)[1].order==A(3,port,0,0),"Neubau steht in den öffentlichen Daten");
		// Zweite Helling, dann ist die Werft voll.
		{Var t4_=v.d;t4_.gold=5000;}
		{Var t5_=w.d;t5_.gold=5000;}
		sea.command(2,"order",1);
		check(v.d.order.get("slot",-1)==1,"Ole bekommt die zweite Helling");
		sea.command(3,"order",2);
		check(T(w.d.order.is_empty())&&T(heard(3,"belegt")),"Beide Hellinge belegt");
		Var before=v.d.gold;
		sea.command(2,"order",0);
		check(T(v.d.order.is_empty())&&v.d.gold==before+SimBook.yard_fee(1)/2,"Abbruch erstattet die halbe Anzahlung");
		sea.command(3,"order",2);
		check(w.d.order.get("slot",-1)==1,"Freie Helling wird wieder vergeben");
		// Phase 1 aus dem Rucksack, in zwei Lieferungen.
		sea.command(1,"supply");
		check(d.order.stage==0&&T(heard(1,"Es fehlt noch")),"Ohne Material wird nichts verbaut");
		Var need=SimBook.yard_need(3,0);
		{Var t6_=d.bag;t6_[9]+=5;}
		sea.command(1,"supply");
		check(d.order.stage==0&&d.order.yard.get(9,0)==5&&d.bag[9]==0,"Teillieferung wird angerechnet");
		{Var t7_=d.bag;t7_[9]+=need[9]-5;}
		{Var t8_=d.bag;t8_[1]+=need[1]+2;}
		Var xp=d.xp;
		sea.command(1,"supply");
		check(d.order.stage==1&&T(d.order.yard.is_empty())&&d.bag[1]==2&&d.xp>xp,"Phase 1 · "+SimBook.YARD[0]+" geschafft");
		// Phase 2: Ole hilft an der Helling, Mara liefert den Rest aus dem Laderaum.
		need=SimBook.yard_need(3,1);
		Var berth=SimChart.berth(a,0,3);
		Var spot=a.p+SimChart.yard_axis()*((berth-a.p)).dot(SimChart.yard_axis());
		v.p=spot;
		v.y=SimBook.PIERY;
		for(long _i=0,_ie=20;_i<_ie;_i++){
			Var i=_i;
			step(v);
		}
		Var ctx=sea.find_focus(v);
		check(ctx.size()==3&&ctx[0]=="yard"&&ctx[2]==1,"Ole steht am Werftsteg neben Maras Neubau");
		check(In("Material fehlt",ctx[1]),"Ohne Material zeigt der Hinweis das an");
		{Var t9_=v.d.bag;t9_[9]+=10;}
		{Var t10_=v.d.bag;t10_[2]+=need[2];}
		Var help=v.d.xp;
		use(v);
		check(d.order.yard.get(9,0)==10&&d.order.yard.get(2,0)==need[2]&&v.d.bag[9]==0,"Ole verbaut sein Material");
		check(v.d.xp>help&&In(13,v.d.medals)&&T(heard(1,"bringt Material")),"Helfer bekommt Erfahrung und Erfolg");
		w.p=spot;
		w.y=SimBook.PIERY;
		for(long _i2=0,_i2e=20;_i2<_i2e;_i2++){
			Var i2=_i2;
			step(w);
		}
		ctx=sea.find_focus(w);
		check(T(ctx.is_empty())||ctx[0]!="yard"||ctx[2]!=1,"Fremde Crew kann nicht helfen");
		{Var t11_=d.hold_;t11_[9]+=need[9]-10;}
		sea.command(1,"supply");
		check(d.order.stage==2&&d.hold_[9]==0,"Phase 2 aus dem Laderaum fertig");
		// Phase 3 und 4 aus dem Rucksack, dann Stapellauf.
		fill(d,SimBook.yard_need(3,2));
		sea.command(1,"supply");
		check(d.order.stage==3&&(NetWire.public_data(sea)[1].order)[3]==3,"Phase 3 · "+SimBook.YARD[2]+" geschafft");
		fill(d,SimBook.yard_need(3,3));
		sea.command(1,"supply");
		Var ship=sea.fleet[1];
		check(T(d.order.is_empty())&&In(3,d.bought)&&d.hull_==3,"Stapellauf · Brigg gehört zur Flotte");
		check(In(17,d.medals),"Erfolg Schiffbaumeister");
		check(ship.p.distance_to(SimChart.launch(a,3))<0.01&&T(sea._ship_clear(ship.p,ship.yaw,3)),"Neue Brigg liegt frei am Ende des Werftstegs");
		check(d.hp==SimBook.max_hp(d),"Neue Brigg mit vollem Rumpf");
		check(NetWire.public_data(sea)[1].order==A(),"Helling danach frei");
		sea.command(1,"order",3);
		check(d.order.is_empty(),"Eigene Klasse nicht neu bauen");
		// Wiedereinstieg: Ist die Helling belegt, zieht der Neubau um.
		sea.command(2,"order",1);
		check(v.d.order.get("slot",-1)==0,"Ole baut auf der freien Helling");
		sea.leave(3);
		sea.command(2,"order",0);
		sea.command(2,"order",2);
		check(v.d.order.get("slot",-1)==0,"Ole startet neu");
		Var r=sea.join(3,"rival","Rike",look);
		check(r.d.order.get("slot",-1)==1,"Rikes Neubau behält die Helling");
		sea.leave(2);
		sea.command(3,"order",0);
		Var o2=sea.join(2,"mate","Ole",look);
		check(o2.d.order.get("slot",-1)==0,"Oles Neubau liegt nach dem Wiedereinstieg auf Helling 1");
		// Alle Häfen: Hellinge im Wasser, Stapellauf frei, keine Kollision mit Liegeplätzen.
		Var bad=A();
		foreach(Var id2 in Iter(sea.world.ports)){
			sea.world.ensure(id2);
			Var isle=sea.world.islands[id2];
			for(long _hull=1,_hulle=6;_hull<_hulle;_hull++){
				Var hull=_hull;
				if(!T(sea._ship_clear(SimChart.launch(isle,hull),SimChart.berth_yaw(),hull)))bad.append(A(id2,hull,"launch"));
				foreach(Var slot in Iter(SimBook.BERTHS)){
					Var c=SimChart.berth(isle,slot,hull);
					if(sea.world.floor_y(c)>(-0.8))bad.append(A(id2,hull,slot,"dry"));
				}
			}
			if(T(SimChart.slip(isle,sea.world.dock(id2),8.0)))bad.append(A(id2,"dock"));
		}
		check(bad.is_empty(),((Var)("Werften in allen %d Häfen gültig %s"))%A(sea.world.ports.size(),str(bad.slice(0,6))));
		print("RESULT ",(fails==0?((Var)"PASS"):((Var)("FAIL %d"))%fails));
		quit(fails);
		return default;
	}
}
}
