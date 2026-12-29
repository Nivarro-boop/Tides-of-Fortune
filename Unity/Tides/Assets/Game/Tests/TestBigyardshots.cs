#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestBigyardshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var age=0.0;

	public TestBigyardshots()
	{
		hooks|=Hook.process;
	}
	public static TestBigyardshots New()=>new TestBigyardshots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>120)quit(3);
		return (Var)false;
	}

	public Var frames(Var n)=>Co.Run(frames_co(n));
	async System.Threading.Tasks.Task<Var> frames_co(Var n)
	{
		n=toint(n);
		foreach(Var j in Iter(n))await Co.Wait(process_frame);
		return default;
	}

	public Var capture(Var which)=>Co.Run(capture_co(which));
	async System.Threading.Tasks.Task<Var> capture_co(Var which)
	{
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/bigyard_"+which+".png"));
		print("SHOT ",which);
		return default;
	}

	public Var look(Var target,Var from,Var zoom)=>look(target,from,zoom,((Var)0.0));
	public Var look(Var target,Var from,Var zoom,Var tilt)
	{
		zoom=tofloat(zoom);tilt=tofloat(tilt);
		Var cam=app.stage.camera;
		Var yaw=SimBook.heading(target-from);
		cam.desired_yaw=yaw;
		cam.yaw=yaw;
		cam.manual=999.0;
		cam.zoom=zoom;
		cam.orbit_pitch=tilt;
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-bigyard-"+str(OS.get_process_id())+"-";
		root.add_child(app);
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		await Co.Wait(frames(30));
		Var sea=app.net.sea;
		Var id=app.net.who;
		sea.finish_build(id);
		Var u=sea.players[id];
		{Var t1_=u.d;t1_.gold+=40000;}
		Var a=sea.world.islands[sea.world.port_at(u.p)];
		sea.command(id,"order",5);
		Var mate=sea.join(2,"helper","Ole",A(1,1,4,0,0,1,0,2));
		sea.finish_build(2);
		{Var t2_=mate.d;t2_.gold+=5000;}
		sea.command(2,"order",3);
		Var axis=SimChart.yard_axis();
		Var stand=a.p+axis*(a.r+5.0);
		u.p=stand;
		u.y=SimBook.PIERY;
		mate.p=a.p+axis*(a.r+16.0);
		mate.y=SimBook.PIERY;
		Var berth=SimChart.berth(a,0,5);
		for(long _stage=0,_stagee=4;_stage<_stagee;_stage++){
			Var stage=_stage;
			{Var t3_=u.d.order;t3_.stage=stage;}
			{Var t4_=u.d.order;t4_.yard=(stage==1?D(9,4):D());}
			{Var t5_=mate.d.order;t5_.stage=mini(stage+1,3);}
			sea.mark(u);
			sea.mark(mate);
			look(berth,stand,2.1,-0.12);
			await Co.Wait(frames(50));
			app.toast.clear();
			await Co.Wait(capture(str(stage)));
		}
		look(a.p+axis*(a.r+24.0),stand,2.38,0.25);
		await Co.Wait(frames(50));
		app.toast.clear();
		await Co.Wait(capture("overview"));
		sea._launch(u);
		{Var t6_=mate.d;t6_.order=D();}
		sea.mark(mate);
		u.p=a.p+axis*(a.r+30.0);
		look(SimChart.launch(a,5),u.p,2.2,-0.1);
		await Co.Wait(frames(60));
		app.toast.clear();
		await Co.Wait(capture("launch"));
		app.quitting=true;
		app.sound_.finish();
		await Co.Wait(create_timer(0.2).timeout_);
		quit(0);
		return default;
	}
}
}
