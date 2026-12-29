#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestCaptain : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var bad=A();
	public Var checks=0;
	public Var prefix="";

	public TestCaptain()
	{
	}
	public static TestCaptain New()=>new TestCaptain();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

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

	public Var wait_frames(Var n)=>Co.Run(wait_frames_co(n));
	async System.Threading.Tasks.Task<Var> wait_frames_co(Var n)
	{
		n=toint(n);
		foreach(Var i in Iter(n))await Co.Wait(process_frame);
		return default;
	}

	public Var shot(Var label)=>Co.Run(shot_co(label));
	async System.Threading.Tasks.Task<Var> shot_co(Var label)
	{
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/captain_"+label+".png");
		return default;
	}

	public Var motion(Var displacement)
	{
		Var @event=(Var)new InputEventMouseMotion();
		@event.relative=displacement*1.7;
		@event.screen_relative=displacement;
		app._input(@event);
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		prefix="qa-captain-"+str(Time.get_ticks_usec())+"-";
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var stage=app.stage;
		Var cam=stage.camera;
		{Var t1_=app.options;t1_.ego=true;}
		{Var t2_=app.layer;t2_.visible=false;}
		await Co.Wait(wait_frames(25));
		Var hands=stage.hands;
		check(T(hands.visible)&&hands.arms.size()==2,"two arms");
		Var yaw=cam.yaw;
		motion(Vec2(640,16));
		await Co.Wait(wait_frames(2));
		check(absf(angle_difference(yaw,cam.yaw)-640*cam.MOUSE_RAD)<0.001,"fast raw motion");
		app._toggle_pointer();
		yaw=cam.yaw;
		motion(Vec2(-260,5));
		await Co.Wait(wait_frames(2));
		check(!T(app.cam_lock)&&T(is_equal_approx(yaw,cam.yaw)),"free cursor");
		app._toggle_pointer();
		motion(Vec2(20,0));
		await Co.Wait(wait_frames(2));
		check(absf(angle_difference(yaw,cam.yaw)-20*cam.MOUSE_RAD)<0.001,"reacquire without dead time");
		app.front_.open("pause");
		await Co.Wait(wait_frames(2));
		check(!T(app.cam_lock),"pause unlock");
		app.front_.close();
		await Co.Wait(wait_frames(3));
		check(app.cam_lock,"resume lock");
		app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT);
		motion(Vec2(35,0));
		await Co.Wait(wait_frames(2));
		check(!T(app.cam_lock)&&!T(app.focused),"lost focus");
		app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN);
		await Co.Wait(wait_frames(2));
		check(T(app.cam_lock)&&T(app.focused),"focus recovered");
		cam.tilt=0.075;
		cam.desired_yaw=0;
		Var sea=app.net.sea;
		Var u=sea.players[1];
		{Var t3_=u.d.gear;t3_[0]=13;}
		sea.mark(u);
		await Co.Wait(wait_frames(22));
		check(hands.blade.visible,"equipped blade");
		await Co.Wait(shot("sabre"));
		app.set_process(false);
		Var p=app.net.view_.me_.duplicate();
		p.state_=7;
		for(long _i=0,_ie=12;_i<_ie;_i++){
			Var i=_i;
			hands.update(0.016,stage.actors.sailors[1].node_,p,app.net.meta_[1],cam,Transform3D.IDENTITY,0);
		}
		await Co.Wait(shot("guard"));
		p.state_=0;
		p.act=0.14;
		for(long _i2=0,_i2e=5;_i2<_i2e;_i2++){
			Var i2=_i2;
			hands.update(0.016,stage.actors.sailors[1].node_,p,app.net.meta_[1],cam,Transform3D.IDENTITY,0);
		}
		await Co.Wait(shot("swing"));
		app.set_process(true);
		{Var t4_=u.d.gear;t4_[0]=-1;}
		sea.mark(u);
		foreach(Var fov in Iter(A(35,55,100))){
			{Var t5_=app.options;t5_.fov=fov;}
			await Co.Wait(wait_frames(20));
			foreach(Var hand in Iter(hands.arms))check(cam.camera.is_position_in_frustum(hand.global_position),((Var)("hand in view at %d"))%fov);
			await Co.Wait(shot("fov"+str(fov)));
		}
		{Var t6_=app.options;t6_.fov=55;}
		sea.finish_build(1);
		sea.board(u,1);
		sea.take_helm(u);
		Var boat=sea.fleet[1];
		cam.tilt=0.16;
		for(long _hull=0,_hulle=6;_hull<_hulle;_hull++){
			Var hull=_hull;
			{Var t7_=u.d;t7_.hull_=hull;}
			sea.mark(u);
			u.local_=Vec2(0,SimBook.LENGTH[hull]*0.245);
			cam.desired_yaw=boat.yaw;
			await Co.Wait(wait_frames(16));
			check(!T(hands.blade.visible),"no blade at helm");
			Var ship=stage.actors.ships[1].node_;
			Var pivot=Vec3(0,SimBook.DECK+0.94,SimBook.LENGTH[hull]*0.184);
			foreach(Var arm in Iter(hands.arms)){
				Var contact=ship.to_local(arm.global_transform*Vec3(0,-0.049,-0.096))-pivot;
				check(absf(contact.length()-0.34)<0.005&&absf(contact.z)<0.005,((Var)("wheel contact hull %d"))%hull);
			}
			await Co.Wait(shot("helm"+str(hull)));
		}
		{Var t8_=app.options;t8_.ego=false;}
		await Co.Wait(wait_frames(2));
		check(!T(hands.visible),"external camera");
		{Var t9_=app.options;t9_.brightness=0.7;}
		await Co.Wait(wait_frames(16));
		check(stage.env.environment_.tonemap_exposure<0.8,"exposure");
		{Var t10_=app.options;t10_.waves=0.0;}
		for(long _i3=0,_i3e=120;_i3<_i3e;_i3++){
			Var i3=_i3;
			app.sound_.step(0.05,app);
		}
		check(!T(app.sound_.layers[0].playing),"surf mute");
		print("CAPTAIN ",checks," checks, errors=",bad);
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
