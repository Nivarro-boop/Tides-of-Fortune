#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestHarborView : SceneTree
{
	public Var app;

	public TestHarborView()
	{
	}
	public static TestHarborView New()=>new TestHarborView();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var shot(Var label)=>Co.Run(shot_co(label));
	async System.Threading.Tasks.Task<Var> shot_co(Var label)
	{
		for(long _i=0,_ie=28;_i<_ie;_i++){
			Var i=_i;
			await Co.Wait(process_frame);
		}
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/Harbor-"+label+".png");
		print("SHOT ",label);
		return default;
	}

	public Var hold_anchor()=>Co.Run(hold_anchor_co());
	async System.Threading.Tasks.Task<Var> hold_anchor_co()
	{
		foreach(Var pressed in Iter(A(true,false))){
			Var e=(Var)new InputEventKey();
			e.pressed=pressed;
			e.keycode=K.KEY_SPACE;
			e.physical_keycode=K.KEY_SPACE;
			Input.parse_input_event(e);
			await Co.Wait(create_timer((T(pressed)?((Var)0.76):((Var)0.06))).timeout_);
		}
		return default;
	}

	public Var key(Var code)
	{
		Var e=(Var)new InputEventKey();
		e.keycode=code;
		e.pressed=true;
		app._input(e);
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-harbor-"+str(OS.get_process_id());
		root.add_child(app);
		app.manage_window=true;
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		await Co.Wait(shot("main"));
		app.front_.open("settings",1);
		await Co.Wait(shot("settings"));
		foreach(Var _child in Iter(app.front_.panel_.get_children())){
			Var child=_child;
			if((child.O_ is HSlider))child.value_=67;
		}
		assert(app.options.fov==67);
		app._request(D("kind","training"));
		while(!T(app.playing))await Co.Wait(process_frame);
		app.toast.clear();
		await Co.Wait(shot("approach"));
		assert(T(app.cam_lock)&&Input.mouse_mode==Input.MOUSE_MODE_CAPTURED);
		assert(app.stage.env.cam.fov==67);
		{Var t1_=app.options;t1_.fov=55;}
		key(K.KEY_Z);
		assert(!T(app.cam_lock));
		key(K.KEY_Z);
		key(K.KEY_F5);
		await Co.Wait(shot("helm"));
		assert(app.stage.env.cam.fov==74);
		assert(T(app.stage.hands.visible)&&app.stage.hands.arms.size()==2);
		assert(((app.stage.actors.sailors[1].node_).mesh_instance).cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY);
		key(K.KEY_F5);
		key(K.KEY_2);
		await Co.Wait(shot("wind"));
		key(K.KEY_3);
		await Co.Wait(create_timer(6.6).timeout_);
		await Co.Wait(shot("target"));
		while((app.net.sea.fleet[1].p).distance_to(app.net.sea.training_goal())>22.7)await Co.Wait(process_frame);
		Var slow=(Var)new InputEventKey();
		slow.keycode=K.KEY_S;
		slow.physical_keycode=K.KEY_S;
		slow.pressed=true;
		Input.parse_input_event(slow);
		await Co.Wait(create_timer(0.1).timeout_);
		slow.pressed=false;
		Input.parse_input_event(slow);
		for(long _i=0,_ie=1800;_i<_ie;_i++){
			Var i=_i;
			Var s0=app.net.sea.fleet[1];
			if(s0.p.distance_to(app.net.sea.training_goal())<3.92||s0.p.y<app.net.sea.training_goal().y)break;
			await Co.Wait(physics_frame);
		}
		await Co.Wait(shot("coast"));
		await Co.Wait(hold_anchor());
		await Co.Wait(create_timer(2.6).timeout_);
		await Co.Wait(shot("hold"));
		for(long _i2=0,_i2e=720;_i2<_i2e;_i2++){
			Var i2=_i2;
			if(app.net.sea.drill_stage==2)break;
			await Co.Wait(physics_frame);
		}
		await Co.Wait(hold_anchor());
		for(long _i3=0,_i3e=400;_i3<_i3e;_i3++){
			Var i3=_i3;
			if(app.net.sea.drill_stage==3)break;
			await Co.Wait(physics_frame);
		}
		assert(app.net.sea.drill_stage==3);
		await Co.Wait(shot("success"));
		key(K.KEY_1);
		key(K.KEY_ESCAPE);
		await Co.Wait(shot("pause"));
		assert(!T(app.cam_lock)&&Input.mouse_mode==Input.MOUSE_MODE_VISIBLE);
		key(K.KEY_ESCAPE);
		Var sea=app.net.sea;
		Var s=sea.fleet[1];
		Var u=sea.players[1];
		s.p=sea.world.dock(0)+Vec2(5,1);
		s.speed=0;
		s.sail_=0;
		{Var t2_=s.body;t2_.vel=Vector2.ZERO;}
		s.body.set_area(0);
		s.body.area_.fill(0.0);
		key(K.KEY_X);
		{Var t3_=app.stage.camera;t3_.zoom=0.58;}
		app.stage.camera.rotate(115,37);
		await Co.Wait(shot("lines"));
		assert(T(s.line_)&&T((app.stage.actors.sailors[1].node_).visible));
		key(K.KEY_X);
		await Co.Wait(hold_anchor());
		await Co.Wait(create_timer(0.9).timeout_);
		app.toast.clear();
		await Co.Wait(shot("chain"));
		app.go_home();
		await Co.Wait(create_timer(0.5).timeout_);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		sea=app.net.sea;
		sea.finish_build(1);
		u=sea.players[1];
		s=sea.fleet[1];
		sea.world.ensure(3);
		sea.spawn_boat(u,3);
		u.p=sea.world.spawn(3);
		{Var t4_=u.d;t4_.gold=500;}
		sea.board(u,1,true);
		await Co.Wait(create_timer(0.5).timeout_);
		app.toast.clear();
		key(K.KEY_B);
		await Co.Wait(shot("village"));
		app.front_.open("port",3);
		await Co.Wait(shot("dialog"));
		app.front_.open("port",3,1);
		await Co.Wait(shot("answer"));
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			app.front_.command("hire",j);
		}
		app.front_.close();
		{Var t5_=app.stage.camera;t5_.zoom=0.52;}
		app.toast.clear();
		app.stage.camera.rotate(139,35);
		await Co.Wait(shot("crew"));
		app.net.@do("duel");
		s.p=sea.world.dock(3)+Vec2(5,52);
		{Var t6_=app.stage.camera;t6_.zoom=1.15;}
		{Var t7_=app.stage.camera;t7_.desired_yaw=PI;}
		{Var t8_=app.stage.camera;t8_.orbit_pitch=-0.26;}
		app.toast.clear();
		await Co.Wait(create_timer(0.4).timeout_);
		app.toast.clear();
		await Co.Wait(shot("boss"));
		print("HARBOR VIEW PASS");
		app.quit_game();
		return default;
	}
}
}
