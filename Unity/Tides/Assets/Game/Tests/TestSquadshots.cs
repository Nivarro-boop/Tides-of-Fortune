#pragma warning disable
using System;
using System.Threading.Tasks;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Im Fenster: Kapitänsduell, Seite „Erobert“, Geschwader, Anheuern, Inselplan, Menüs während der Fahrt und Warnungen.</summary>
public sealed class TestSquadshots : SceneTree
{
	Var app,sea,u,held_ship=Nil,foe=Nil,foe_at;
	double age;
	int fails,checks;

	public TestSquadshots()
	{
		hooks|=Hook.process;
		hooks|=Hook.physics_process;
		foe_at=Vector2.ZERO;
	}
	public static TestSquadshots New()=>new TestSquadshots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt.R;
		if(age>170){
			print("SQUADSHOTS FAIL Zeitüberschreitung");
			quit(9);
		}
		return (Var)false;
	}

	public override Var _physics_process(Var dt)
	{
		if(held_ship!=Nil){
			held_ship.yaw=0.0;
			{Var b=held_ship.body;b.omega=0.0;b.vel=Vector2.ZERO;}
		}
		if(foe!=Nil){
			foe.p=foe_at;
			foe.speed=0.0;
			foe.yaw=0.0;
		}
		return (Var)false;
	}

	void Check(bool ok,string what,string info="")
	{
		checks++;
		if(!ok)fails++;
		print((ok?"OK   ":"FAIL ")+what+"   "+info);
	}

	async Task<Var> Wait(double seconds)
	{
		double until=age+seconds;
		while(age<until)await Co.Wait(process_frame);
		return default;
	}

	async Task<Var> Shot(string name)
	{
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/squad_"+name+".png"));
		return default;
	}

	void Press(Var key,bool down=true)
	{
		if(down&&!T(app.focused))app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN);
		Var e=(Var)new InputEventKey();
		e.pressed=down;
		e.keycode=key;
		e.physical_keycode=key;
		Input.parse_input_event(e);
	}

	void Place(double back)
	{
		u.local_=foe["cap"]+Vec2(0,back);
		u.p=foe.p+u.local_.rotated(foe.yaw);
	}

	Var Water()
	{
		for(int i=0;i<900;i++){
			Var q=Vector2.RIGHT.rotated(i*0.41)*(380.0+i*3.0);
			bool clear=sea.world.at(q)==(-1);
			for(int k=0;k<12&&clear;k++)foreach(int far in new[]{70,150,240})clear&=sea.world.at(q+Vector2.RIGHT.rotated(k*TAU/12.0)*far)==(-1);
			if(clear&&!T(sea.world.safe(q)))return q;
		}
		return Vec2(600,600);
	}

	public Var run()=>Co.Run(Run());
	async Task<Var> Run()
	{
		app=(Var)GameClient.New();
		app.qa="qa-squadshots-"+str(Time.get_ticks_usec())+"-";
		root.add_child(app);
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		sea=app.net.sea;
		Var id=app.net.who;
		sea.finish_build(id);
		u=sea.players[id];
		{Var d0=u.d;d0.bought=A(0,3);d0.hull_=3;d0.hp=SimBook.max_hp(u.d);d0.gold=3000;}
		sea.mark(u);
		sea.next_weather=1e9;
		sea.next_event=1e9;
		sea.weather=1;
		sea.clock=600.0;
		await Wait(0.4);
		Var front=app.front_;
		var journal=(UiJournal)front.O_;
		var watch=(UiWatch)app.watch.O_;

		// ---- Anheuern und Inselplan im Hafen
		Press(K.KEY_P);
		await Wait(0.6);
		Check(front.page=="crew"&&front.tab==UiSocial.HIRE,"P zeigt allein das Anheuern");
		await Shot("hire");
		front.command("hire",1);
		await Wait(0.4);
		Check(In(1,u.d.hands),"Bootsmann angeheuert");
		front.close();
		front.open("map");
		await Wait(0.3);
		journal.OpenPlan(0);
		await Wait(0.6);
		await Shot("plan");
		Var places=UiPlan.Places(app.net,app.net.world.islands[0]);
		string all="";
		foreach(Var s in Iter(places))all+=s["title"].Str+" ";
		Check(all.Contains("Gasthaus")&&all.Contains("Händler")&&all.Contains("Werft")&&all.Contains("Auftragstafel"),"Inselplan nennt Gasthaus und Händler",all);
		journal.OpenPlan(3);
		await Wait(0.6);
		await Shot("plan2");
		journal.TogglePlan();
		front.close();

		// ---- Duell
		Var ship=sea.fleet[id];
		ship.p=Water();
		ship.yaw=0.0;
		ship.anchor=false;
		ship.line_=false;
		ship.sail_=0;
		sea.board(u,id);
		u.safe_until=sea.age+9999.0;
		held_ship=ship;
		foe_at=ship.p+Vec2(-10,0.5);
		foe=sea._spawn(1,foe_at,-1,3);
		foe.life=roundi(foe.max_life*0.5);
		await Wait(0.5);
		sea.command(id,"grapple");
		await Wait(1.2);
		Check(u.deck==foe.id,"Geentert");
		await Shot("crew");
		foreach(Var h_ in Iter(foe.crew_)){Var h=h_;h.hp=0;}
		await Wait(0.3);
		Check(T(foe.has("duel")),"Duell läuft");
		// Er holt aus: Der Hinweis Q erscheint, der Block öffnet seine Deckung.
		u.safe_until=0.0;
		double wait=age+14;
		while(age<wait&&T(foe.has("duel"))&&foe["duel"]["mode"]!=SimBattle.WIND){
			await Co.Wait(process_frame);
			Place(1.7);
			u.life=SimBook.vitality(u.d);
		}
		Check(foe["duel"]["mode"]==SimBattle.WIND,"Kapitän holt sichtbar aus");
		await Wait(0.12);
		await Shot("wind");
		{Var cam=app.stage.camera;cam.desired_yaw=SimBook.heading(u.p.direction_to(SimBook.captain_at(foe)));cam.yaw=cam.desired_yaw;}
		Press(K.KEY_Q);
		wait=age+3;
		while(age<wait&&T(foe.has("duel"))&&foe["duel"]["mode"]==SimBattle.WIND)await Co.Wait(process_frame);
		Press(K.KEY_Q,false);
		Check(T(foe.has("duel"))&&foe["duel"]["mode"]==SimBattle.OPEN,"Block mit Q öffnet die Deckung",str(foe.get("duel",D())).Str);
		await Wait(0.1);
		await Shot("open");
		u.safe_until=sea.age+9999.0;
		{Var due=foe["duel"];due["hp"]=1;}
		u.yaw=SimBook.heading(u.p.direction_to(SimBook.captain_at(foe)));
		Place(1.5);
		u.attack_=0.0;
		sea.attack(u);
		await Wait(0.4);
		Check(T(foe.get("struck",false)),"Kapitän besiegt",str(foe.get("duel",D())).Str);
		await Shot("won");
		sea.command(id,"interact");
		foe=Nil;
		await Wait(1.0);
		Check(u.d["squad"].size()==1&&front.page=="ship"&&front.tab==UiShipyard.CONQUERED,"Sieger bekommt das Schiff, die Seite öffnet sich");
		await Shot("prize");
		front.command("squad",u.d["squad"][0]["id"],11);
		await Wait(0.5);
		await Shot("chief");
		Check(u.d["squad"][0]["chief"]!="","Kommandant eingesetzt");
		front.close();

		// ---- Geschwader unter Segeln
		held_ship=Nil;
		ship.anchor=false;
		ship.yaw=app.net.view_.get("wind",0.0)+0.6;
		if(!T(u.helm_))sea.command(id,"helm");
		ship.sail_=3;
		ship.body.set_area(3);
		await Wait(9);
		Check(app.net.view_["escorts"].size()==1&&app.stage.actors.escorts.size()==1,"Begleiter ist zu sehen");
		await Shot("fleet");

		// ---- Menüs während der Fahrt
		Var from=ship.p;
		Press(K.KEY_M);
		await Wait(2.5);
		Check(front.page=="map"&&!T(app.net.paused)&&ship.p.distance_to(from)>3,"Karte offen, das Schiff fährt weiter",ship.p.distance_to(from).Str);
		await Shot("map");
		// Feind in Sicht: Warnung über dem Menü.
		Var pirate=sea._spawn(1,ship.p+Vec2(70,-40),-1,2);
		pirate.stun=99.0;
		await Wait(0.9);
		Check(watch.log.size()>0&&T(watch.log.back().contains("Feindliches Schiff")),"Warnung vor dem Gegner",str(watch.log).Str);
		await Shot("alarm");
		sea.mobs.erase(pirate.id);
		front.open("inventory");
		Var worm=sea._spawn(3,ship.p+Vec2(-70,-30),-1,2);
		worm.stun=99.0;
		await Wait(0.9);
		Check(T(watch.log.back().contains(SimBook.ENEMIES[3])),"Warnung vor dem Ungeheuer",watch.log.back().Str);
		await Shot("beast");
		sea.mobs.erase(worm.id);
		app.set_pin(ship.p+SimBook.fwd(ship.yaw)*85,"Testboje");
		await Wait(0.9);
		Check(T(watch.log.back().contains("Testboje")),"Ziel in Sicht",watch.log.back().Str);
		{Var d1=u.d;d1.hp-=20;}
		await Wait(0.7);
		Check(T(watch.log.back().contains("Rumpf")),"Schaden wird gemeldet",watch.log.back().Str);
		front.open("pause");
		Check(T(app.net.paused),"Pause hält weiter an");
		front.close();
		front.open("inventory");
		front.hold(true);
		Check(T(app.net.paused),"Verlassenes Fenster hält an");
		front.hold();
		Check(!T(app.net.paused),"Zurück im Fenster geht es weiter");
		front.close();
		// ---- Verlorenes Schiff auf der Seite
		held_ship=ship;
		Var rival=sea._spawn(1,ship.p+Vec2(12,0),-1,2);
		u.return_ship=id;
		sea.forfeit(u,rival);
		front.open("ship",UiShipyard.CONQUERED,1);
		await Wait(0.7);
		await Shot("lost");
		Check(u.d["stolen"].size()==1&&journal._prizes(u.d).size()==2,"Verlorenes Schiff steht in der Liste");
		print("SQUADSHOTS ",(fails==0?"PASS":"FAIL")," checks=",checks," fails=",fails);
		await Co.Wait(app.quit_game());
		quit(fails);
		return default;
	}
}
}
