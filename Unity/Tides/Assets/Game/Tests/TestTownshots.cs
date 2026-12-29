#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestTownshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var prefix="";
	public Var bad=A();
	public Var count=0;

	public TestTownshots()
	{
	}
	public static TestTownshots New()=>new TestTownshots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var step(Var n)=>Co.Run(step_co(n));
	async System.Threading.Tasks.Task<Var> step_co(Var n)
	{
		n=toint(n);
		foreach(Var i in Iter(n))await Co.Wait(process_frame);
		return default;
	}

	public Var verify(Var ok,Var label)
	{
		ok=tobool(ok);
		count+=1;
		if(!T(ok)){
			print("FAIL ",label);
			bad.append(label);
		}
		return default;
	}

	public Var shot(Var label)=>Co.Run(shot_co(label));
	async System.Threading.Tasks.Task<Var> shot_co(Var label)
	{
		app.toast.clear();
		await Co.Wait(step(2));
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/town_"+label+".png");
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		prefix="qa-towns-"+str(Time.get_ticks_usec())+"-";
		app=(Var)GameClient.New();
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var cam=app.stage.camera;
		Var sea=app.net.sea;
		Var u=sea.players[1];
		Var w=sea.world;
		Var d=u.d;
		sea.next_weather=99999.0;
		sea.finish_build(1);
		u.safe_until=sea.age+100.0;
		sea.clock=617.0;
		sea.weather=0;
		{Var t1_=app.options;t1_.ego=true;}
		cam.desired_yaw=0.0;
		cam.tilt=0.075;
		await Co.Wait(step(42));
		await Co.Wait(shot("start"));
		{Var t2_=app.layer;t2_.visible=false;}
		verify(app.stage.actors.townsfolk.size()>=3,"walking citizens");
		verify(app.stage.actors.vendors.size()==4,"market");
		Var a=w.islands[0];
		u.p=a.p+Vec2(0,a.r*0.68);
		u.y=w.ground(u.p);
		await Co.Wait(step(27));
		await Co.Wait(shot("street"));
		u.p=SimChart.flag_point(a)+Vec2(0,9);
		u.y=w.ground(u.p);
		await Co.Wait(step(22));
		await Co.Wait(shot("village0"));
		d.gold=6000;
		for(long _j=0,_je=3;_j<_je;_j++){
			Var j=_j;
			{Var t3_=d.bag;t3_[SimBook.DISTRICT_SUPPLY[j]]=32;}
			for(long _i=0,_ie=3;_i<_ie;_i++){
				Var i=_i;
				sea.command(1,"develop",j);
			}
		}
		await Co.Wait(step(32));
		await Co.Wait(shot("village9"));
		{Var t4_=app.layer;t4_.visible=true;}
		u.p=SimChart.flag_point(a)+Vec2(0,1.9);
		u.y=w.ground(u.p);
		await Co.Wait(step(5));
		app.net.@do("interact");
		await Co.Wait(step(12));
		verify(app.front_.page=="port"&&app.front_.tab==5,"E opens town");
		await Co.Wait(shot("upgrades"));
		app.front_.close();
		foreach(Var n in Iter(a.nodes_)){
			if(n[0]==6){
				u.p=n[1]+Vec2(0,2.1);
				u.y=w.ground(u.p);
				cam.tilt=0.38;
				await Co.Wait(step(33));
				await Co.Wait(shot("chest"));
				app.net.@do("interact");
				Var chest=(((app.stage.land_.live[0].nodes_).filter(Lam(_q11=>{Var item=Arg(_q11,0);return (Var)(item[2]=="chest");})))[0])[1];
				// Lid and coins animate in real time: the coins sink about 2 s after opening.
				// Wait for the open lid, then a fixed time, so the check also holds at low frame rates.
				Var since=Time.get_ticks_msec();
				while(!((d.loot==1&&T(chest.opened)&&chest.lid.rotation.x<(-1.6)))&&Time.get_ticks_msec()-since<5000)await Co.Wait(process_frame);
				verify(d.loot==1,"chest");
				await Co.Wait(create_timer(0.55).timeout_);
				await Co.Wait(shot("open"));
				verify(T(chest.opened)&&chest.lid.rotation.x<(-1.6)&&T(chest.hoard.visible),"open lid and coins");
				break;
			}
		}
		{Var t5_=app.options;t5_.ego=false;}
		cam.zoom=1.73;
		cam.desired_yaw=0.63;
		cam.orbit_pitch=0.05;
		u.p=a.p+Vec2(0,7);
		u.y=w.ground(u.p);
		await Co.Wait(step(50));
		await Co.Wait(shot("avenue"));
		w.ensure(3);
		sea.spawn_boat(u,3);
		u.p=w.spawn(3);
		u.y=SimBook.PIERY;
		cam.zoom=1.0;
		cam.orbit_pitch=0.0;
		await Co.Wait(step(56));
		verify(app.stage.actors.vendor_port==3,"vendor change");
		app.front_.open("port",5);
		await Co.Wait(step(12));
		await Co.Wait(shot("defender"));
		app.front_.close();
		app.front_._challenge(3);
		verify(app.pin_.get("title","")=="Schwarze Flagge","challenge pin");
		Var boss=sea.mobs.values().back();
		verify(boss.has("captain"),"challenge");
		sea.hurt_mob(boss,u,boss.max_life);
		await Co.Wait(step(6));
		verify(T(app.pin_.get("title","").contains("Stadtflagge"))&&app.pin_.p==SimChart.flag_point(w.islands[3]),"capture pin");
		u.p=SimChart.flag_point(w.islands[3])+Vec2(0,1.55);
		u.y=w.ground(u.p);
		await Co.Wait(step(31));
		app.net.@do("interact");
		await Co.Wait(step(16));
		verify(d.towns==A(3),"capture");
		app.front_.open("port",5);
		await Co.Wait(step(12));
		await Co.Wait(shot("captured"));
		app.front_.open("ledger",3);
		await Co.Wait(step(6));
		await Co.Wait(shot("cities"));
		app.front_.close();
		Var ship=sea.fleet[1];
		d.hull_=2;
		d.hp=SimBook.max_hp(d);
		sea.mark(u);
		ship.p=Vec2(150,145);
		ship.yaw=0.0;
		sea.board(u,1,true);
		await Co.Wait(step(19));
		Var foe=sea._spawn(1,ship.p+Vec2(36,0),-1,4);
		foe.yaw=0;
		foe.delay_=100.0;
		foe.stun=100.0;
		cam.desired_yaw=PI*0.5;
		cam.manual=50.0;
		cam.tilt=0.11;
		await Co.Wait(step(41));
		await Co.Wait(shot("broadside"));
		ship.anchor=false;
		ship.sail_=1;
		// Läuft daneben ein anderes Fenster, nimmt das Spiel ohne Fokus keine Tasten an.
		if(!T(app.focused))app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN);
		Var sprint=(Var)new InputEventKey();
		sprint.keycode=K.KEY_SHIFT;
		sprint.physical_keycode=K.KEY_SHIFT;
		sprint.pressed=true;
		Input.parse_input_event(sprint);
		await Co.Wait(step(36));
		Var model=app.stage.actors.ships[1];
		verify(T(ship.body.rowing)&&u.stamina<99.0,"rowing key");
		verify(model.get("oars",A()).size()==6&&T(model.oars[0][0].visible),"oars out");
		await Co.Wait(shot("sweeps"));
		sprint.pressed=false;
		Input.parse_input_event(sprint);
		// The sweeps retract over 0.25 s of real time: 24 frames are too short at 144 Hz.
		Var stowing=Time.get_ticks_msec();
		while((T(ship.body.rowing)||T(model.get("oars",A()).any(Lam(_q21=>{Var o=Arg(_q21,0);return o[0].visible;}))))&&Time.get_ticks_msec()-stowing<1500){
			await Co.Wait(process_frame);
		}
		verify(!T(ship.body.rowing)&&!T(model.get("oars",A()).any(Lam(_q23=>{Var o2=Arg(_q23,0);return o2[0].visible;}))),"oars in");
		ship.sail_=0;
		ship.anchor=true;
		u.yaw_input=PI*0.5;
		ship.reload=A(0.0,0.0);
		sea.fire(u);
		await Co.Wait(step(8));
		await Co.Wait(shot("fire"));
		// Wait in simulation time: 36 m at 42 m/s takes longer than 62 frames at 144 Hz.
		for(long _i2=0,_i2e=100;_i2<_i2e;_i2++){
			Var i2=_i2;
			if(foe.life<foe.max_life)break;
			await Co.Wait(physics_frame);
		}
		verify(foe.life<foe.max_life,"hit");
		foe.p=ship.p+Vec2(8,0);
		foe.life=roundi(foe.max_life*0.48);
		await Co.Wait(step(26));
		verify(app.net.view_.focus[0]=="grapple","hook offered");
		await Co.Wait(shot("hook"));
		{Var t6_=app.options;t6_.ego=true;}
		Var e=(Var)new InputEventKey();
		e.keycode=K.KEY_E;
		e.pressed=true;
		app._input(e);
		await Co.Wait(step(45));
		verify(u.deck==foe.id&&foe.boarded==1,"E hook");
		verify(absf(angle_difference(cam.yaw,SimBook.heading(u.p.direction_to(SimBook.captain_at(foe)))))<0.02,"camera faces captain");
		await Co.Wait(shot("duel"));
		{Var t7_=app.options;t7_.ego=false;}
		await Co.Wait(step(33));
		await Co.Wait(shot("duel3"));
		foreach(Var _h in Iter(foe.crew_)){Var h=_h;h.hp=0;}
		sea.surrender(foe);
		await Co.Wait(step(20));
		await Co.Wait(shot("plunder"));
		app._input(e);
		await Co.Wait(step(50));
		verify(u.deck==1&&d.raids==1,"return from raid");
		app.front_.open("inventory",5);
		await Co.Wait(step(12));
		await Co.Wait(shot("loot"));
		verify(SimBook.count(d.prize)>0,"cargo");
		app.front_._raid_course();
		await Co.Wait(step(5));
		verify(!T(app.pin_.is_empty())&&T(app.pin_.title_.contains("Schmugglerlager")),"camp marker");
		Var hideout=w.islands[app.pin_.id];
		sea.leave_deck(u);
		u.p=hideout.camp+Vec2(0,7.2);
		u.y=w.ground(u.p);
		cam.desired_yaw=0.0;
		cam.tilt=0.114;
		{Var t8_=app.options;t8_.ego=true;}
		{Var t9_=d.gear;t9_[0]=10;}
		sea.mark(u);
		await Co.Wait(step(48));
		await Co.Wait(shot("camp"));
		await Co.Wait(step(40));
		await Co.Wait(shot("fight"));
		print("TOWN VIEW ",count," checks, failures ",bad.size());
		await Co.Wait(app.quit_game());
		quit(bad.size());
		return default;
	}

	public override Var _finalize()
	{
		if(T(prefix.is_empty()))return default;
		foreach(Var f in Iter(DirAccess.get_files_at("user://saves"))){
			if(T(f.begins_with(prefix)))DirAccess.remove_absolute("user://saves/"+f);
		}
		return default;
	}
}
}
