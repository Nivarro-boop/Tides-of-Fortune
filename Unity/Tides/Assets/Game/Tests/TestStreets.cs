#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestStreets : SceneTree
{
	public Var prefix="";
	public Var app;
	public Var bad=A();
	public Var count=0;

	public TestStreets()
	{
	}
	public static TestStreets New()=>new TestStreets();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var see(Var label,Var spot,Var angle)=>Co.Run(see_co(label,spot,angle));
	async System.Threading.Tasks.Task<Var> see_co(Var label,Var spot,Var angle)
	{
		angle=tofloat(angle);
		Var sea=app.net.sea;
		Var u=sea.players[1];
		Var cam=app.stage.camera;
		u.p=sea.world.resolve(spot);
		u.v=Vector2.ZERO;
		u.y=sea.world.ground(u.p);
		cam.desired_yaw=angle;
		cam.active_=false;
		for(long _i=0,_ie=28;_i<_ie;_i++){
			Var i=_i;
			await Co.Wait(process_frame);
		}
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/lane_"+label+".png");
		print(label," center ",cam.center_," eye ",cam.camera.position_," sight ",cam.camera.position_.distance_to(cam.center_));
		count+=1;
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		prefix="qa-streets-"+str(Time.get_ticks_usec())+"-";
		app=(Var)GameClient.New();
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var a=sea.world.islands[0];
		sea.clock=740.0;
		sea.weather=0;
		{Var t1_=app.options;t1_.ego=false;}
		{Var t2_=app.layer;t2_.visible=false;}
		await Co.Wait(see("road",a.p+Vec2(0,a.r*0.68),0));
		await Co.Wait(see("side",a.huts[0][0]+Vec2(5.0,0.0),PI*0.5));
		await Co.Wait(see("corner",a.huts[0][0]+Vec2(3.55,-0.7),PI*0.5));
		await Co.Wait(see("tower",SimChart.flag_point(a)+Vec2(0,1.5),PI));
		await Co.Wait(see("stall",a.stalls[0]+Vec2(2.5,0),PI*0.5));
		await Co.Wait(see("clear",a.p+Vec2(0,a.r*0.68),0));
		print("STREETS ",count," checks, failures ",bad.size());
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
