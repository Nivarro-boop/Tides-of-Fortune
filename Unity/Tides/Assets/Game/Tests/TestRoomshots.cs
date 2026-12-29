#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Sichtprüfung Schankraum (Fenstertest mit dem echten Client): Eintreten, Rundblick, Tresen, Bühne, Kamin,</summary>
public sealed class TestRoomshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var age=0.0;
	public Var prefix="";
	public Var errors=A();
	public Var checks=0;

	public TestRoomshots()
	{
		hooks|=Hook.process;
	}
	public static TestRoomshots New()=>new TestRoomshots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>210){
			print("ROOMSHOTS FAIL Zeitüberschreitung");
			quit(9);
		}
		return (Var)false;
	}

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		checks+=1;
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+name+"   "+str(info));
		if(!T(ok))errors.append(name);
		return default;
	}

	public Var delay(Var seconds)=>Co.Run(delay_co(seconds));
	async System.Threading.Tasks.Task<Var> delay_co(Var seconds)
	{
		seconds=tofloat(seconds);
		Var until=age+seconds;
		while(age<until)await Co.Wait(process_frame);
		return default;
	}

	public Var capture(Var which)=>Co.Run(capture_co(which));
	async System.Threading.Tasks.Task<Var> capture_co(Var which)
	{
		app.toast.clear();
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/room_"+which+".png"));
		print("BILD room_",which);
		return default;
	}

	public Var at(Var q,Var yaw)=>at(q,yaw,((Var)0.0));
	public Var at(Var q,Var yaw,Var tilt)
	{
		yaw=tofloat(yaw);tilt=tofloat(tilt);
		Var u=app.net.sea.players[1];
		u.p=SimChart.inn(app.net.world.islands[u.room]).p+q;
		u.y=SimTaproom.floor_at(q);
		u.v=Vector2.ZERO;
		app.net.sea._calm(u);
		{Var t1_=app.stage.camera;t1_.desired_yaw=yaw;}
		{Var t2_=app.stage.camera;t2_.orbit_pitch=tilt;}
		{Var t3_=app.stage.camera;t3_.tilt=tilt;}
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		prefix="qa-room-"+str(Time.get_ticks_usec())+"-";
		app=(Var)GameClient.New();
		app.qa=prefix;
		root.add_child(app);
		{Var t4_=app.options;t4_.names=true;}
		{Var t5_=app.options;t5_.quality_=2;}
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var u=sea.players[1];
		sea.next_weather=99999.0;
		sea.weather=0;
		sea.finish_build(1);
		u.safe_until=sea.age+500.0;
		{Var t6_=u.d;t6_.gold=500;}
		{Var t7_=app.options;t7_.voices=false;}
		Var inn=SimChart.inn(sea.world.islands[0]);
		u.p=inn.door;
		u.y=sea.world.ground(u.p);
		await Co.Wait(delay(1.2));
		app.net.@do("interact");
		Var t0=Time.get_ticks_msec();
		while(!T(app.stage.indoors()))await Co.Wait(process_frame);
		print("Aufbau ",Time.get_ticks_msec()-t0," ms");
		check("Im Schankraum",T(sea.inside(u))&&T(app.stage.indoors()));
		await Co.Wait(delay(1.6));
		check("Alle Gäste da",app.stage.room.cast.size()==SimTaproom.CAST,app.stage.room.cast.size());
		{Var t8_=app.layer;t8_.visible=false;}
		await Co.Wait(capture("door"));
		at(Vec2(1.7,1.9),0.35);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("bar"));
		at(Vec2(-3.0,1.2),-1.25);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("hearth"));
		at(Vec2(4.6,-1.9),0.55);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("stage"));
		at(Vec2(0.9,-1.6),PI-0.35);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("back"));
		at(Vec2(-2.6,2.2),-0.9,0.35);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("pilots"));
		at(Vec2(3.4,2.4),0.1);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("dance"));
		at(Vec2(-0.8,2.6),0.0,0.1);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("cask"));
		at(Vec2(-6.6,-3.6),-0.5,0.0);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("stairs"));
		at(Vec2(1.4,2.4),0.15,-0.25);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("gallery"));
		{Var t9_=app.layer;t9_.visible=true;}
		// Lokalrunde: alle Krüge hoch.
		at(Vec2(1.7,2.2),0.35,0.05);
		await Co.Wait(delay(0.6));
		app.net.@do("round");
		await Co.Wait(delay(2.3));
		check("Runde kommt im Raum an",app.stage.room.age-app.stage.room.toast_at<4.0,app.stage.room.toast_at);
		await Co.Wait(capture("round"));
		// Mittanzen.
		at(SimTaproom.DANCE+Vec2(-0.5,1.5),0.1);
		await Co.Wait(delay(0.6));
		app.net.@do("interact");
		await Co.Wait(delay(1.4));
		check("Tanzt mit",u.state_==SimTavern.POSE_DANCE,u.state_);
		await Co.Wait(capture("jig"));
		// Armdrücken.
		at(SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.55,0.0),0.0);
		await Co.Wait(delay(0.6));
		app.net.@do("interact");
		await Co.Wait(delay(4.2));
		check("Sitzt am Fass",u.state_==SimTavern.POSE_WRESTLE&&!T(app.hud.bout.is_empty()),A(u.state_,app.hud.bout));
		await Co.Wait(capture("wrestle"));
		Var until=age+30.0;
		while(!T(u.bout.is_empty())&&age<until)await Co.Wait(process_frame);
		await Co.Wait(delay(0.6));
		check("Die Runde endet und die Anzeige verschwindet",T(u.bout.is_empty())&&T(app.hud.bout.is_empty()),app.hud.bout);
		await Co.Wait(capture("wrestled"));
		at(SimTaproom.ARMCHAIR+Vec2(1.2,-0.7),-1.6);
		await Co.Wait(delay(0.5));
		app.net.@do("interact");
		await Co.Wait(delay(1.6));
		check("Gespräch mit dem Navigator",T(app.front_.is_open())&&app.front_.page=="talk",app.front_.page);
		await Co.Wait(capture("talk"));
		app.front_.close();
		{Var t10_=app.options;t10_.ego=true;}
		at(Vec2(0.6,3.4),0.0,-0.02);
		await Co.Wait(delay(1.0));
		await Co.Wait(capture("ego"));
		{Var t11_=app.options;t11_.ego=false;}
		Var fps=A();
		for(long _i=0,_ie=90;_i<_ie;_i++){
			Var i=_i;
			await Co.Wait(process_frame);
			fps.append(Engine.get_frames_per_second());
		}
		print("Bilder je Sekunde ",fps[-1]);
		at(Vec2(0,5.4),PI);
		await Co.Wait(delay(0.6));
		app.net.@do("interact");
		await Co.Wait(delay(1.2));
		check("Wieder draußen",!T(sea.inside(u))&&!T(app.stage.indoors())&&T(app.stage.env.sun.visible));
		await Co.Wait(capture("street"));
		print(((Var)("ROOMSHOTS %s checks=%d errors=%s"))%A((T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL")),checks,str(errors)));
		await Co.Wait(app.quit_game());
		quit(errors.size());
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
