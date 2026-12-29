#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestFirstTrip : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var prefix="";
	public Var errors=A();
	public Var assertions=0;
	public Var time=0.0;

	public TestFirstTrip()
	{
		hooks|=Hook.process;
	}
	public static TestFirstTrip New()=>new TestFirstTrip();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		time+=dt;
		if(time>205.0){
			print("FAIL Zeitüberschreitung");
			quit(3);
		}
		return (Var)false;
	}

	public Var check(Var ok,Var what)
	{
		ok=tobool(ok);
		assertions+=1;
		print((T(ok)?((Var)("OK ")):((Var)("FAIL ")))+what+((Var)("   %.1f s"))%time);
		if(!T(ok))errors.append(what);
		return default;
	}

	public Var delay(Var seconds)=>Co.Run(delay_co(seconds));
	async System.Threading.Tasks.Task<Var> delay_co(Var seconds)
	{
		seconds=tofloat(seconds);
		await Co.Wait(create_timer(seconds).timeout_);
		await Co.Wait(process_frame);
		await Co.Wait(process_frame);
		return default;
	}

	public Var key(Var code)=>key(code,((Var)true));
	public Var key(Var code,Var down)
	{
		if(!T(app.focused))app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN);
		Var ev=(Var)new InputEventKey();
		ev.keycode=code;
		ev.physical_keycode=code;
		ev.pressed=down;
		Input.parse_input_event(ev);
		return default;
	}

	public Var tap(Var code)=>Co.Run(tap_co(code));
	async System.Threading.Tasks.Task<Var> tap_co(Var code)
	{
		key(code);
		await Co.Wait(delay(0.072));
		key(code,false);
		await Co.Wait(delay(0.17));
		return default;
	}

	public Var snap(Var label)=>Co.Run(snap_co(label));
	async System.Threading.Tasks.Task<Var> snap_co(Var label)
	{
		await Co.Wait(RenderingServer.frame_post_draw);
		Var err=root.get_texture().get_image().save_png("res://.work/trip-"+label+".png");
		if(err!=K.OK)errors.append("Aufnahme "+label);
		print("BILD ",label);
		return default;
	}

	public Var action()
	{
		return app.hud._action_info().get("key","");
	}

	public Var walk_to(Var p,Var back)=>Co.Run(walk_to_co(p,back));
	async System.Threading.Tasks.Task<Var> walk_to_co(Var p,Var back)
	{
		back=tobool(back);
		Var cam=app.stage.camera;
		Var u=app.net.sea.players[1];
		Var until=time+8.0;
		cam.desired_yaw=SimBook.heading(u.p.direction_to(p));
		cam.manual=1.0;
		await Co.Wait(delay(0.31));
		key(K.KEY_W);
		while(time<until){
			if(T(back)&&app.net.sea.near_ship(u)==1)break;
			if(!T(back)&&u.p.distance_to(p)<2.4)break;
			cam.desired_yaw=SimBook.heading(u.p.direction_to(p));
			await Co.Wait(process_frame);
		}
		key(K.KEY_W,false);
		await Co.Wait(delay(0.29));
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		prefix=((Var)("qa-trip-%d-%d-"))%A(OS.get_process_id(),Time.get_ticks_usec());
		app=(Var)GameClient.New();
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var u=sea.players[1];
		Var ship=sea.fleet[1];
		Var intro=u.d.quest.duplicate(true);
		Var started=sea.age;
		await Co.Wait(delay(0.65));
		check(action()=="N","Kostenlose Jolle als erste Aktion");
		await Co.Wait(tap(K.KEY_N));
		check(action()=="F"&&u.d.build_==SimBook.BUILT,"Jolle bereit");
		await Co.Wait(tap(K.KEY_F));
		check(action()=="N"&&T(u.helm_),"Am Ruder mit Lotsenhinweis");
		await Co.Wait(tap(K.KEY_N));
		check(app.pilot.active_,"Lotse aktiv");
		Var caught=0;
		Var first=false;
		Var following=false;
		Var last_stop=sea.age;
		while(T(app.pilot.active_)&&sea.age-last_stop<95.0){
			if(action()=="6"&&!T(first)){
				first=true;
				await Co.Wait(delay(0.5));
				await Co.Wait(snap("pfeifen"));
			}
			if(u.d.ducks==1&&caught==0){
				check(true,"Erste Ente schwimmt automatisch mit");
				caught=1;
				await Co.Wait(delay(1.6));
				await Co.Wait(snap("quak"));
			}
			if(caught==1&&action()=="6"){
				await Co.Wait(tap(K.KEY_6));
				check(u.d.ducks==3,"Zweite Ente mit 6");
				caught=2;
				await Co.Wait(delay(1.45));
				await Co.Wait(snap("kruemel"));
			}
			if(caught==2&&action()=="6"){
				Var hud=app.hud;
				check(hud.clicked(Vec2(hud.size_.x*0.5,hud.size_.y-139)),"Aktion mit Maus erreichbar");
				await Co.Wait(delay(0.23));
				check(u.d.ducks==SimBook.FLOCK,"Dritte Ente per Schaltfläche");
				caught=3;
				await Co.Wait(delay(1.5));
				await Co.Wait(snap("alle"));
				await Co.Wait(tap(K.KEY_6));
				await Co.Wait(delay(0.18));
				await Co.Wait(snap("chor"));
				following=true;
				foreach(Var b in Iter(app.stage.flotilla.birds_.values()))following=T(following)&&T(b.body.visible);
				check(T(following)&&app.stage.flotilla.birds_.size()==3,"Alle drei Begleiter sichtbar");
				check(In("chorus",app.sound_.last)&&In("quack",app.sound_.last),"Einzelruf und Chor abgespielt");
				check(app.net.view_.get("gust",0.0)>0.0&&T(ship.body.tailwind),"Rückenwind bei voller Fahrt");
				check(T(app.pilot.active_)&&u.d.quest==intro,"Kurs und Schatzauftrag erhalten");
			}
			await Co.Wait(process_frame);
		}
		check(T(first)&&caught==3,"Entenflotte auf regulärer Route erreichbar");
		await Co.Wait(delay(3.0));
		print("Landung ",ship.p," Truhe ",sea.world.islands[1].cache," Abstand ",ship.p.distance_to(sea.world.islands[1].cache)," Aktion ",action());
		check(T(ship.anchor)&&action()=="G","Anker und Ausstieg an der Sichelbucht");
		await Co.Wait(snap("anker"));
		await Co.Wait(tap(K.KEY_G));
		await Co.Wait(delay(0.62));
		check(u.deck==0&&action()!="F","An Land zeigt der Hinweis zum Ziel");
		Var cam=app.stage.camera;
		Var camera_at=Vec2(cam.camera.global_position.x,cam.camera.global_position.z);
		Var local=((camera_at-ship.p)).rotated(-ship.yaw);
		check(absf(local.x)>SimBook.WIDTH[0]*0.5||local.y<(-SimBook.LENGTH[0]*0.68)||local.y>SimBook.LENGTH[0]*0.57,"Freie Sicht am Bug");
		await Co.Wait(snap("strand"));
		Var chest=sea.world.islands[1].cache;
		if(!T(app.pilot.active_)&&u.deck==0){
			await Co.Wait(walk_to(chest,false));
			print("Strand ",u.p," Abstand ",u.p.distance_to(chest)," Aktion ",action());
			check(action()=="E"&&u.p.distance_to(chest)<3.6,"Truhe zu Fuß erreicht");
			await Co.Wait(snap("truhe"));
			await Co.Wait(tap(K.KEY_E));
			check(u.d.quest.now==1&&UiNavigation.active(app).icon_=="sail","Truhe geborgen und Rückweg zum Boot");
			await Co.Wait(snap("rueckweg"));
			check(action()=="F"&&u.p.distance_to(ship.p)>12.0,"Direkt vom Fundort zurück zum Boot");
			check(action()=="F","Rückkehr ans Ruder");
			await Co.Wait(tap(K.KEY_F));
			check(T(u.helm_)&&UiNavigation.active(app).icon_=="anchor","Hafen als nächstes Ziel");
			await Co.Wait(tap(K.KEY_N));
			check(app.pilot.active_,"Lotse für Heimfahrt");
			last_stop=sea.age;
			while(T(app.pilot.active_)&&sea.age-last_stop<88.0)await Co.Wait(process_frame);
			await Co.Wait(delay(3.2));
			check(action()=="N"&&T(UiNavigation.can_deliver(app.net)),"Belohnung erreichbar");
			await Co.Wait(snap("heim"));
			await Co.Wait(tap(K.KEY_N));
			check(u.d.done==1&&T(u.d.quest.is_empty()),"Schatz abgegeben");
			check(action()=="J","Nächster Auftrag als Aktion");
			print(((Var)("REISE %.1f s   Gold %d   Leben %d   Rumpf %d"))%A(sea.age-started,u.d.gold,u.life,u.d.hp));
			await Co.Wait(tap(K.KEY_J));
			check(app.front_.page=="quests"&&app.front_.tab==1,"Auftragstafel direkt erreichbar");
			app.front_.go_tab(6);
			await Co.Wait(delay(0.4));
			await Co.Wait(snap("logbuch"));
			Var paused=sea.age;
			await Co.Wait(delay(0.42));
			check(sea.age>paused+0.2,"An Bord läuft die Fahrt hinter dem Logbuch weiter");
			app.front_._toggle_ducks();
			app.front_.close();
			await Co.Wait(delay(0.35));
			foreach(Var b2 in Iter(app.stage.flotilla.birds_.values()))check(!T(b2.body.visible),"Begleiter ausblendbar");
			check(u.d.ducks==SimBook.FLOCK,"Rettung weiter gespeichert");
		}
		else {check(false,"Schatzfahrt nicht fortsetzbar");}
		print(((Var)("FIRST TRIP %s checks=%d errors=%s"))%A((T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL")),assertions,str(errors)));
		await Co.Wait(app.quit_game());
		quit((T(errors.is_empty())?((Var)0):((Var)1)));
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
