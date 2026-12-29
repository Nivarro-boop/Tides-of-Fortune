#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestComfort : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,4,0,0,1,0,2);
	public Var prefix="";
	public Var checks=0;
	public Var bad=A();
	public Var sea;
	public Var u;
	public Var ship;

	public TestComfort()
	{
	}
	public static TestComfort New(){var o=new TestComfort();o._init();return o;}

	public Var check(Var ok,Var label)
	{
		ok=tobool(ok);
		checks+=1;
		if(!T(ok)){
			bad.append(label);
			print("FAIL ",label);
		}
		return default;
	}

	public Var setup(Var easy)
	{
		easy=tobool(easy);
		sea=(Var)SimSea.New(1877);
		sea.relaxed=easy;
		u=sea.join(1,"local","Mara",LOOK);
		ship=sea.fleet[1];
		return default;
	}

	public Var step(Var n)
	{
		n=toint(n);
		foreach(Var j in Iter(n)){
			sea.set_input(1,Vector2.ZERO,ship.yaw,SimSea.COMFORT);
			sea.update(1.0/60);
			sea.notices.clear();
			sea.pulses.clear();
		}
		return default;
	}

	public Var mode(Var easy)
	{
		easy=tobool(easy);
		setup(easy);
		Var style=(T(easy)?((Var)"Entspannt"):((Var)"Klassisch"));
		sea.command(1,"launch_help");
		Var orig=ship.p;
		ship.p=Vec2(12.0,144.0);
		u.safe_until=0.0;
		sea.hit_sailor(u,24,ship.p);
		sea.hit_ship(ship,26);
		check(u.life==(T(easy)?((Var)88):((Var)76)),style+" Spielerschaden");
		check(u.d.hp==(T(easy)?((Var)117):((Var)104)),style+" Rumpfschaden");
		Var lost=u.d.hp;
		{Var t1_=u.d;t1_.hunger=0.0;}
		sea.hunger_step(u,3.2);
		check(u.life==(T(easy)?((Var)88):((Var)75)),style+" ohne Proviant");
		{Var t2_=u.d;t2_.hunger=100.0;}
		sea.hunger_step(u,32.0);
		Var drain=100.0-u.d.hunger;
		sea.relaxed=!T(easy);
		{Var t3_=u.d;t3_.hunger=100.0;}
		sea.hunger_step(u,32.0);
		check(is_equal_approx(drain,(100.0-u.d.hunger)*(T(easy)?((Var)0.5):((Var)2.0))),style+" Hunger");
		sea.relaxed=easy;
		step(240);
		check(u.d.hp==lost&&u.life==(T(easy)?((Var)88):((Var)75)),style+" keine sofortige Heilung");
		step(240);
		check(u.d.hp==lost,style+" keine Reparatur auf See");
		check((T(easy)?((Var)(u.life>88)):((Var)(u.life==75))),style+" Heilfrist");
		ship.p=orig;
		{Var t4_=ship.body;t4_.vel=Vector2.ZERO;}
		ship.anchor=true;
		ship.winch=-0.5;
		check(!T(sea.moored(u)),style+" laufende Winde");
		sea.spawn_boat(u,0);
		{Var t5_=ship.body.damage_;t5_[0]=0.86;}
		{Var t6_=ship.body;t6_.broken=0.72;}
		{Var t7_=ship.body;t7_.water=3.0;}
		step(360);
		check(u.d.hp==(T(easy)?SimBook.max_hp(u.d):lost),style+" Reparatur im Hafen");
		if(T(easy))check(ship.body.damage_.max()==0.0&&ship.body.broken==0.0&&ship.body.water==0.0,"Segel und Ruder repariert");
		check(u.life<=SimBook.vitality(u.d),style+" Leben begrenzt");
		{Var t8_=u.d.quest;t8_.now=1;}
		u.p=ship.p+Vec2(17.0,0.0);
		sea.command(1,"helm");
		check(u.helm_==easy,style+" erster Rückweg ans Ruder");
		return default;
	}

	public Var building()
	{
		setup(true);
		{Var t9_=u.d;t9_.build_=2;}
		{Var t10_=u.d.bag;t10_[0]=1;}
		{Var t11_=u.d.hold_;t11_[0]=2;}
		{Var t12_=u.d.hold_;t12_[1]=2;}
		{Var t13_=u.d.bag;t13_[9]=2;}
		sea.construct(u,1);
		check(u.d.build_==3&&u.d.hold_[1]==0,"Planken aus Vorräten in Rucksack und Laderaum");
		check(u.d.hold_[0]==0&&u.d.bag[0]==0&&u.d.bag[9]==0,"Holz nur einmal verbraucht");
		sea.command(1,"launch_help");
		check(u.d.build_==3,"Eigenbau nicht überschrieben");
		return default;
	}

	public Var rescue()
	{
		setup(true);
		// Belohnungen der Geschichte würden die Zählung der Entengelder stören.
		{Var t=u.d.story_;t.chapter=SimTale.STORY.size();}
		check(SimBook.duck_count(SimBook.FLOCK)==SimBook.DUCKS.size(),"Profilmaske vollständig");
		Var coins=u.d.gold;
		sea.command(1,"whistle");
		check(!T(u.d.ducks)&&coins==u.d.gold,"Keine Rettung vom Startsteg");
		sea.command(1,"launch_help");
		sea.board(u,1,true);
		ship.p=SimBook.DUCKS[0].p-Vec2(0.0,36.0);
		step(72);
		sea.command(1,"whistle");
		check(!T(u.d.ducks),"Pfiff außer Reichweite");
		ship.p=SimBook.DUCKS[0].p;
		sea.practice=true;
		sea.command(1,"whistle");
		sea.rescue_duck(u,false);
		check(!T(u.d.ducks),"Keine Enten in Segelübungen");
		sea.practice=false;
		coins=u.d.gold;
		Var xp=u.d.xp;
		step(81);
		check(u.d.ducks==1&&u.d.gold==coins+10,"Erste Rettung im Vorbeifahren");
		ship.p=SimBook.DUCKS[2].p-Vec2(0.0,31.0);
		sea.command(1,"whistle",123);
		check(u.d.ducks==5,"Enten in beliebiger Reihenfolge");
		ship.p=SimBook.DUCKS[1].p-Vec2(0.0,20.0);
		sea.command(1,"whistle");
		check(u.d.ducks==5,"Doppelter Pfiff abgefangen");
		step(76);
		sea.command(1,"whistle");
		check(u.d.ducks==SimBook.FLOCK&&u.d.gold==coins+80&&u.d.xp==xp+60,"Flottenbonus einmalig");
		step(72);
		sea.command(1,"whistle");
		check(u.d.gold==coins+80&&sea.notices.get(1,A(A(""))).back()[0]=="chorus","Chor ohne neue Belohnung");
		check(T(u.helm_)&&u.d.quest.now==0,"Kurs und Hauptauftrag bleiben erhalten");
		return default;
	}

	public Var events()
	{
		setup(false);
		sea.begin_event(4);
		Var id=sea.@event.ids[0];
		sea.age=sea.next_event+0.5;
		sea._cycle();
		check(sea.@event.kind==4&&In(id,sea.@event.ids),"Aktiver Krake bleibt erreichbar");
		sea.age=sea.@event.until_+1.0;
		{Var t14_=sea.mobs[id];t14_.fight=sea.age;}
		sea._cycle();
		check(T(sea.@event.ids.has(id))&&sea.@event.until_>sea.age,"Kampf verlängert das Ereignis");
		sea.age=sea.@event.until_+0.1;
		sea._cycle();
		check(!T(sea.@event.ids.has(id))&&!In(id,sea.mobs),"Abgelaufenes Ereignis räumt Gegner auf");
		return default;
	}

	public Var gust_run(Var with_wind)
	{
		with_wind=tobool(with_wind);
		setup(true);
		sea.command(1,"launch_help");
		{Var t15_=u.d;t15_.ducks=SimBook.FLOCK;}
		ship.p=Vec2(160.0,190.0);
		ship.yaw=PI;
		ship.anchor=false;
		ship.sail_=3;
		ship.body.set_area(3);
		sea.board(u,1,true);
		{Var t16_=ship.body;t16_.vel=Vec2(0.0,3.0);}
		step(90);
		check(sea.can_catch_wind(u),"Schub bei voller Fahrt möglich");
		sea.relaxed=false;
		check(!T(sea.can_catch_wind(u)),"Kein Bonus im klassischen Modus");
		sea.relaxed=true;
		{Var t17_=u.d;t17_.ducks=3;}
		check(!T(sea.can_catch_wind(u)),"Erst drei Enten geben Rückenwind");
		{Var t18_=u.d;t18_.ducks=SimBook.FLOCK;}
		Var origin=ship.p;
		if(T(with_wind))sea.command(1,"whistle");
		step(90);
		if(T(with_wind)){
			check(ship.body.tailwind,"Rückenwind aktiv");
			Var ready=u.gust_ready;
			sea.command(1,"whistle");
			check(u.gust_ready==ready,"Kein doppelter Schub");
		}
		step(216);
		check(!T(ship.body.tailwind),"Schub läuft nach fünf Sekunden aus");
		Var travelled=ship.p.distance_to(origin);
		if(T(with_wind)){
			check(!T(sea.can_catch_wind(u)),"Wartezeit nach dem Schub");
			sea.age+=16.0;
			check(sea.can_catch_wind(u),"Schub erneut bereit");
			sea.command(1,"whistle");
			sea.set_input(1,Vector2.DOWN,ship.yaw,SimSea.COMFORT);
			sea.update(1.0/60);
			check(!T(ship.body.tailwind),"Bremsen beendet den Schub");
		}
		return tofloat(travelled);
	}

	public Var save_cycle()
	{
		setup(true);
		Var vault=(Var)NetVault.New(prefix+"solo-1");
		{Var t19_=u.d;t19_.seals=sea.world.landmarks.duplicate();}
		{Var t20_=u.d;t20_.story_=D("chapter",4,"active",true,"count",0,"base",u.d.seals.size());}
		u.d.erase("ducks");
		check(vault.save(sea),"Alten Stand anlegen");
		{Var t21_=u.d;t21_.ducks=SimBook.FLOCK;}
		check(vault.save(sea),"Aktuellen Stand anlegen");
		Var channel=(Var)NetChannel.New();
		check(channel.solo("Mara",LOOK,vault.slot,11,true),"Laden in entspanntem Solo");
		check(channel.d.get("ducks",-1)==SimBook.FLOCK&&T(channel.sea.relaxed),"Enten und Modus nach dem Laden");
		check(channel.d.story_["v"]==SimTale.FORMAT&&T(In("black",channel.d.story_["past"]))&&!T(In("tide",channel.d.story_["past"])),"Alte Geschichte geht in der neuen weiter");
		// Die vorherige Generation dieser isolierten Testdatei bleibt für die Rücksicherung stehen.
		channel.sea=Nil;
		channel.close();
		DirAccess.remove_absolute(vault.path_);
		Var older=vault.read();
		check(!T(older.is_empty())&&T(vault.source_.ends_with(".bak")),"Sicherung als einzige Datei erkannt");
		Var client=(Var)GameClient.New();
		client.qa=prefix;
		check(client.slots()[0].get("date","").contains("Sicherung"),"Datum und Hinweis für Sicherung");
		client.free();
		Var recovered=(Var)NetChannel.New();
		check(recovered.solo("Mara",LOOK,vault.slot),"Stand ohne Entenfeld laden");
		check(recovered.d.get("ducks",-1)==0&&!T(recovered.sea.relaxed),"Kompatibler Standard im alten Stand");
		recovered.close();
		check(!T(vault.read().is_empty())&&T(vault.last_error.is_empty()),"Wiederherstellung erneut speicherbar");
		foreach(Var target in Iter(A(vault.path_,vault.path_+".bak"))){
			Var file=FileAccess.open(target,FileAccess.WRITE);
			file.store_string("qa");
			file.close();
		}
		DirAccess.remove_absolute(vault.path_);
		Var broken=(Var)NetChannel.New();
		check(!T(broken.solo("Mara",LOOK,vault.slot))&&T(broken.bad_profiles),"Beschädigte einzelne Sicherung sperrt den Platz");
		broken.close();
		check(!T(FileAccess.file_exists(vault.path_))&&FileAccess.get_file_as_string(vault.path_+".bak")=="qa","Defekte Sicherung nicht überschrieben");
		return default;
	}

	public Var _init()
	{
		prefix=((Var)("qa-comfort-%d-%d-"))%A(OS.get_process_id(),Time.get_ticks_usec());
		mode(true);
		mode(false);
		building();
		rescue();
		Var normal=gust_run(false);
		Var faster=gust_run(true);
		print(((Var)("Freie See in 5,1 s   %.1f m ohne / %.1f m mit Rückenwind"))%A(normal,faster));
		check(faster>normal+3.0,"Messbarer Rückenwind");
		events();
		save_cycle();
		print(((Var)("COMFORT %s checks=%d errors=%s"))%A((T(bad.is_empty())?((Var)"PASS"):((Var)"FAIL")),checks,str(bad)));
		quit(bad.size());
		return default;
	}

	public override Var _finalize()
	{
		if(T(prefix.is_empty()))return default;
		foreach(Var file in Iter(DirAccess.get_files_at("user://saves"))){
			if(T(file.begins_with(prefix)))DirAccess.remove_absolute("user://saves/"+file);
		}
		return default;
	}
}
}
