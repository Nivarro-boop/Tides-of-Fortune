#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Drei Rundreisen über dieselben Inseln. Danach darf das Spiel nicht mehr Netze, Materialien und Klänge halten als nach der ersten.</summary>
public sealed class TestVoyages : SceneTree
{
	public Var app;
	public Var prefix="";

	public TestVoyages()
	{
	}
	public static TestVoyages New()=>new TestVoyages();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var frames(Var count)=>Co.Run(frames_co(count));
	async System.Threading.Tasks.Task<Var> frames_co(Var count)
	{
		foreach(Var i in Iter(count))await Co.Wait(process_frame);
		return default;
	}

	// Vergessenes meldet erst die Speicherbereinigung, danach gibt Unity in jedem Bild etwas davon frei.
	public Var kept(Var label)=>Co.Run(kept_co(label));
	async System.Threading.Tasks.Task<Var> kept_co(Var label)
	{
		for(int i=0;i<3;i++){
			System.GC.Collect();
			System.GC.WaitForPendingFinalizers();
			await Co.Wait(frames(15));
		}
		Var n=Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT);
		print("KEPT ",label,"  objects ",n,"  graphics MB ",toint(Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)/1048576.0),"  rules MB ",toint(OS.get_static_memory_usage()/1048576.0));
		return n;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		prefix="qa-voyages-"+str(Time.get_ticks_usec())+"-";
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var u=sea.players[1];
		Var land=app.stage.land_;
		sea.next_weather=99999.0;
		var stops=new[]{0,3,8,13,21,30,38,45};
		Var first=0,last=0,late=0;
		for(int tour=0;tour<4;tour++){
			foreach(int stop in stops){
				if(stop>=sea.world.islands.size().I)continue;
				Var isle=sea.world.islands[stop];
				for(int i=0;i<400&&!T(sea.world.ready(stop));i++)await Co.Wait(process_frame);
				u.p=isle.p;
				u.y=sea.world.ground(u.p);
				u.v=Vector2.ZERO;
				u.safe_until=sea.age+100.0;
				int wait=0;
				for(;wait<500&&!(land.main_id==stop&&T(land.ready_near)&&T(land.jobs.is_empty()));wait++)await Co.Wait(process_frame);
				if(wait==500)late+=1;
				await Co.Wait(frames(3));
			}
			last=await Co.Wait(kept(((Var)"tour %d")%(tour+1)));
			if(tour==1)first=last;
		}
		bool good=last<=first+12&&late==0&&first>0;
		print("VOYAGES ",(good?((Var)"PASS"):((Var)"FAIL")),"  growth ",last-first,"  islands too late ",late);
		await Co.Wait(app.quit_game());
		quit(good?0:1);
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
