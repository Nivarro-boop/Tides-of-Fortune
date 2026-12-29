#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestYardshots : SceneTree
{
	public Var app;
	public Var age=0.0;

	public TestYardshots()
	{
		hooks|=Hook.process;
	}
	public static TestYardshots New()=>new TestYardshots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>90)quit(3);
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
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/yard_"+which+".png"));
		print("SHOT ",which);
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-yard-"+str(OS.get_process_id())+"-";
		root.add_child(app);
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		await Co.Wait(frames(40));
		Var sea=app.net.sea;
		Var u=sea.players[app.net.who];
		app.toast.clear();
		app.stage.camera.rotate(-260,40);
		for(long _stage=0,_stagee=5;_stage<_stagee;_stage++){
			Var stage=_stage;
			{Var t1_=u.d;t1_.build_=stage;}
			{Var t2_=u.d;t2_.yard=D();}
			sea.mark(u);
			await Co.Wait(frames(45));
			app.toast.clear();
			await Co.Wait(capture(str(stage)));
			if(stage==2){
				{Var t3_=u.d;t3_.yard=D(9,2);}
				sea.mark(u);
				await Co.Wait(frames(20));
				app.front_.open("quests");
				await Co.Wait(frames(30));
				await Co.Wait(capture("journal"));
				app.front_.open("ledger",1);
				await Co.Wait(frames(30));
				await Co.Wait(capture("ledger"));
				app.front_.close();
			}
		}
		app.quitting=true;
		app.sound_.finish();
		await Co.Wait(create_timer(0.2).timeout_);
		quit(0);
		return default;
	}
}
}
