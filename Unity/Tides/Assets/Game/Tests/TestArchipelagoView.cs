#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestArchipelagoView : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var prefix="";
	public Var failures=A();

	public TestArchipelagoView()
	{
	}
	public static TestArchipelagoView New()=>new TestArchipelagoView();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var verify(Var ok,Var label)
	{
		if(!T(ok)){
			failures.append(label);
			print("FAIL ",label);
		}
		return default;
	}

	public Var key(Var code)
	{
		Var e=(Var)new InputEventKey();
		e.keycode=code;
		e.physical_keycode=code;
		e.pressed=true;
		app._input(e);
		return default;
	}

	public Var frames(Var count)=>Co.Run(frames_co(count));
	async System.Threading.Tasks.Task<Var> frames_co(Var count)
	{
		foreach(Var i in Iter(count))await Co.Wait(process_frame);
		return default;
	}

	public Var snap(Var label)=>Co.Run(snap_co(label));
	async System.Threading.Tasks.Task<Var> snap_co(Var label)
	{
		app.toast.clear();
		await Co.Wait(frames(9));
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/new14-"+label+".png");
		print("SHOT ",label);
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		prefix="qa-archipelago-"+str(Time.get_ticks_usec())+"-";
		app=(Var)GameClient.New();
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var u=sea.players[1];
		Var s=sea.fleet[1];
		Var a=sea.world.islands[0];
		Var cam=app.stage.camera;
		sea.next_weather=99999.0;
		sea.clock=583.0;
		{Var t1_=app.options;t1_.ego=false;}
		{Var t2_=app.options;t2_.comfort=true;}
		cam.desired_yaw=0.0;
		cam.active_=false;
		await Co.Wait(frames(44));
		await Co.Wait(snap("start"));
		key(K.KEY_N);
		await Co.Wait(frames(22));
		verify(u.d.build_==4,"N launch");
		key(K.KEY_F);
		await Co.Wait(frames(22));
		verify(u.helm_,"helm");
		key(K.KEY_N);
		await Co.Wait(frames(22));
		verify(T(app.pilot.active_)&&(s.winch<0.0||!T(s.anchor)),"pilot raises anchor");
		await Co.Wait(create_timer(3.2).timeout_);
		await Co.Wait(snap("pilot"));
		key(K.KEY_D);
		verify(!T(app.pilot.active_),"manual takeover");
		cam.auto_follow=false;
		cam.manual=50.0;
		cam.desired_yaw=s.yaw-1.11;
		cam.orbit_pitch=-0.225;
		cam.zoom=0.71;
		{Var t3_=app.layer;t3_.visible=false;}
		await Co.Wait(frames(40));
		await Co.Wait(snap("ship"));
		cam.desired_yaw=s.yaw+0.66;
		cam.orbit_pitch=0.024;
		cam.zoom=0.44;
		await Co.Wait(frames(42));
		await Co.Wait(snap("guns"));
		sea.command(1,"land");
		sea.spawn_boat(u,0);
		cam.desired_yaw=0.0;
		cam.orbit_pitch=0.0;
		cam.zoom=0.87;
		{Var t4_=app.layer;t4_.visible=true;}
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			u.p=SimBook.doorstep(a,i)+Vec2((i!=1?((Var)(-1.11)):((Var)1.11)),1.04);
			u.yaw=(i==1?((Var)(-0.73)):((Var)0.73));
			u.y=sea.world.ground(u.p);
			u.v=Vector2.ZERO;
			cam.active_=false;
			await Co.Wait(frames(26));
			await Co.Wait(snap("favor"+str(i)));
			key(K.KEY_E);
			await Co.Wait(create_timer(0.41).timeout_);
			verify(SimBook.errand(u.d,0)==i+1,"step "+str(i));
			verify(app.front_.page=="talk","Nachbar im Gespräch "+str(i));
			key(K.KEY_ESCAPE);
			await Co.Wait(frames(8));
			verify(!T(app.front_.is_open()),"Gespräch geschlossen "+str(i));
		}
		u.p=Vec2(0,28);
		u.y=sea.world.ground(u.p);
		cam.active_=false;
		await Co.Wait(frames(30));
		{Var t5_=app.layer;t5_.visible=false;}
		await Co.Wait(snap("lane"));
		sea.clock=1154.0;
		cam.desired_yaw=-1.24;
		cam.orbit_pitch=-0.25;
		cam.active_=false;
		await Co.Wait(frames(65));
		await Co.Wait(snap("evening"));
		{Var t6_=app.layer;t6_.visible=true;}
		sea.clock=590.0;
		Var island=sea.world.islands[1];
		u.p=island.cache+Vec2(-1.3,5.15);
		u.y=sea.world.ground(u.p);
		u.safe_until=sea.age+100.0;
		u.yaw=0.0;
		cam.desired_yaw=-1.98;
		cam.zoom=0.62;
		cam.orbit_pitch=-0.118;
		cam.active_=false;
		key(K.KEY_5);
		await Co.Wait(frames(29));
		verify(T(u.handgun)&&T((app.stage.actors.sailors[1].node_).handgun),"handgun");
		await Co.Wait(snap("hand"));
		key(K.KEY_F5);
		cam.desired_yaw=0.29;
		cam.tilt=0.19;
		await Co.Wait(frames(19));
		verify(T(app.stage.hands.pistol.visible)&&!T(app.stage.hands.blade.visible),"first person pistol");
		await Co.Wait(snap("first"));
		key(K.KEY_5);
		await Co.Wait(frames(15));
		verify(!T(app.stage.hands.pistol.visible),"stow");
		print("ARCHIPELAGO VIEW failures ",failures);
		await Co.Wait(app.quit_game());
		quit(toint(!T(failures.is_empty())));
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
