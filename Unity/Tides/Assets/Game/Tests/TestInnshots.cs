#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Sichtprüfung Gasthaus (Fenstertest mit dem echten Client): Modell steht anstelle des Hauses am Markt, E an der Tür führt in den Schankraum, E am Tresen öffnet die Gasthaus-Seite, die Hunger-Leiste im HUD wird bei Hunger rot. Bilder: .work/inn_*.png · Start: python Unity/Tools/Test.py innshots</summary>
public sealed class TestInnshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var age=0.0;
	public Var prefix="";
	public Var errors=A();
	public Var checks=0;

	public TestInnshots()
	{
		hooks|=Hook.process;
	}
	public static TestInnshots New()=>new TestInnshots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>120){
			print("INNSHOTS FAIL Zeitüberschreitung");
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
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/inn_"+which+".png"));
		print("BILD inn_",which);
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		prefix="qa-inn-"+str(Time.get_ticks_usec())+"-";
		app=(Var)GameClient.New();
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var u=sea.players[1];
		Var w=sea.world;
		sea.next_weather=99999.0;
		sea.weather=0;
		sea.finish_build(1);
		u.safe_until=sea.age+100.0;
		{Var t1_=app.options;t1_.ego=true;}
		Var a=w.islands[0];
		Var inn=SimChart.inn(a);
		check("Sonnenkai hat ein Gasthaus",!T(inn.is_empty()));
		Var front=Vec2(sin(inn.yaw),cos(inn.yaw));
		// Tagansicht von der Straße.
		sea.clock=SimBook.DAY*0.42;
		u.p=inn.door+front*8.5;
		u.y=w.ground(u.p);
		Var cam=app.stage.camera;
		cam.desired_yaw=SimBook.heading(inn.p-u.p);
		cam.tilt=-0.16;
		await Co.Wait(delay(4.0));
		Var chunk=app.stage.land_.live.get(0,D());
		Var house=(!T(chunk.is_empty())?chunk.get("root",Nil).get_node_or_null("Inn"):Nil);
		check("Gasthaus-Modell geladen",house!=Nil&&house.get_child_count()>0);
		check("Gasthaus steht am Haus",house!=Nil&&Vec2(house.global_position.x,house.global_position.z).distance_to(inn.p)<0.05);
		{Var t2_=app.layer;t2_.visible=false;}
		await Co.Wait(capture("day"));
		// Abendansicht: Fenster und Laternen leuchten.
		sea.clock=SimBook.DAY*0.86;
		await Co.Wait(delay(1.5));
		await Co.Wait(capture("night"));
		{Var t3_=app.layer;t3_.visible=true;}
		sea.clock=SimBook.DAY*0.42;
		// E an der Tür führt hinein, am Tresen öffnet E die Gasthaus-Seite.
		u.p=inn.door;
		u.y=w.ground(u.p);
		await Co.Wait(delay(0.6));
		app.net.@do("interact");
		await Co.Wait(delay(1.6));
		check("E an der Tür führt in den Schankraum",u.room==0&&T(app.stage.indoors()),u.room);
		u.p=inn.p+SimTaproom.BAR;
		u.v=Vector2.ZERO;
		await Co.Wait(delay(0.6));
		app.net.@do("interact");
		await Co.Wait(delay(0.6));
		check("E am Tresen öffnet die Gasthaus-Seite",T(app.front_.is_open())&&app.front_.page=="inn",app.front_.page);
		await Co.Wait(capture("page"));
		check("Die Geschichte wartet im Gasthaus",!T(SimTale.over(u.d)));
		app.front_.close();
		sea.step_out(u);
		await Co.Wait(delay(1.6));
		check("Wieder draußen",u.room<0&&!T(app.stage.indoors()));
		// Hunger im HUD.
		{Var t4_=u.d;t4_.hunger=18.0;}
		u.p=inn.door+front*4.0;
		u.y=w.ground(u.p);
		await Co.Wait(delay(1.0));
		check("Hunger im Client",absf(tofloat(app.net.view_.get("hunger",100))-18.0)<1.0,app.net.view_.get("hunger",-1));
		await Co.Wait(capture("hud"));
		app.front_.open("quests",5);
		await Co.Wait(delay(0.5));
		check("Logbuch zeigt die Geschichte",app.front_.page=="quests"&&app.front_.tab==5);
		await Co.Wait(capture("story"));
		app.front_.close();
		// F1 öffnet das Handbuch beim passenden Reiter: hungrig an Land → Gasthaus und Hunger.
		Var key=(Var)new InputEventKey();
		key.pressed=true;
		key.keycode=K.KEY_F1;
		key.physical_keycode=K.KEY_F1;
		Input.parse_input_event(key);
		await Co.Wait(delay(0.5));
		check("F1 zeigt Gasthaus und Hunger",app.front_.page=="help"&&app.front_.tab==3,((Var)("%s %d"))%A(app.front_.page,app.front_.tab));
		await Co.Wait(capture("help_hunger"));
		app.front_.go_tab(2);
		await Co.Wait(delay(0.3));
		await Co.Wait(capture("help_guns"));
		app.front_.close();
		print(((Var)("INNSHOTS %s checks=%d errors=%s"))%A((T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL")),checks,str(errors)));
		await Co.Wait(app.quit_game());
		quit(errors.size());
		return default;
	}

	public override Var _finalize()
	{
		if(T(prefix.is_empty()))return default;
		Var removed=0;
		foreach(Var f in Iter(DirAccess.get_files_at("user://saves"))){
			if(T(f.begins_with(prefix))){
				DirAccess.remove_absolute("user://saves/"+f);
				removed+=1;
			}
		}
		print("Testspielstände entfernt: ",removed);
		return default;
	}
}
}
