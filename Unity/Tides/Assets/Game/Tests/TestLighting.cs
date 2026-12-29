#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestLighting : SceneTree
{
	public Var app;
	public Var prefix="";

	public TestLighting()
	{
	}
	public static TestLighting New()=>new TestLighting();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var frames(Var n)=>Co.Run(frames_co(n));
	async System.Threading.Tasks.Task<Var> frames_co(Var n)
	{
		n=toint(n);
		foreach(Var i in Iter(n))await Co.Wait(process_frame);
		return default;
	}

	public Var shot(Var label)=>Co.Run(shot_co(label));
	async System.Threading.Tasks.Task<Var> shot_co(Var label)
	{
		await Co.Wait(frames(12));
		await Co.Wait(RenderingServer.frame_post_draw);
		Var pic=root.get_texture().get_image();
		pic.save_png("res://.work/light_"+label+".png");
		Var total=0.0;
		Var count=0;
		for(long _y=0,_ye=L(pic.get_height());_y<_ye;_y+=12){
			Var y=_y;
			for(long _x=0,_xe=L(pic.get_width());_x<_xe;_x+=12){
				Var x=_x;
				total+=pic.get_pixel(x,y).get_luminance();
				count+=1;
			}
		}
		print(label," brightness ",snappedf(total/count,0.001));
		return tofloat(total/count);
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		prefix="qa-light-"+str(Time.get_ticks_usec())+"-";
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var cam=app.stage.camera;
		Var sea=app.net.sea;
		Var env=app.stage.env;
		Var u=sea.players[1];
		sea.next_weather=99999.0;
		sea.clock=485.0;
		sea.weather=0;
		await Co.Wait(frames(25));
		await Co.Wait(shot("onboarding"));
		{Var t1_=app.layer;t1_.visible=false;}
		cam.desired_yaw=0.29;
		cam.orbit_pitch=-0.21;
		cam.zoom=0.88;
		u.p=Vec2(0,13);
		u.y=sea.world.ground(u.p);
		await Co.Wait(frames(42));
		app.set_process(false);
		print("Shadows ",env.sun.shadow_enabled," camera ",env.cam.global_position," light ",env.sun.global_basis.z);
		Var daylight=await Co.Wait(shot("lit"));
		{Var t2_=env.sun;t2_.shadow_opacity=0.0;}
		Var flat=await Co.Wait(shot("flat"));
		{Var t3_=env.sun;t3_.shadow_opacity=0.82;}
		env.brightness=0.65;
		env._light(485.0,0,false,true);
		Var muted=await Co.Wait(shot("dim"));
		env.brightness=1.0;
		env._light(720.0,0,false,true);
		await Co.Wait(shot("noon"));
		env._light(1030.0,0,false,true);
		await Co.Wait(shot("sunset"));
		env._light(1320.0,0,false,true);
		{Var t4_=app.stage.land_;t4_.dark=env.dark;}
		app.stage.land_._sites(u.d,sea.age,cam.center_,D(),0);
		await Co.Wait(shot("moon"));
		app.set_process(true);
		print("LIGHT TEST ",(flat>daylight+0.001&&daylight>muted+0.05?((Var)"PASS"):((Var)"FAIL")));
		await Co.Wait(app.quit_game());
		quit((flat>daylight+0.001&&daylight>muted+0.05?((Var)0):((Var)1)));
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
