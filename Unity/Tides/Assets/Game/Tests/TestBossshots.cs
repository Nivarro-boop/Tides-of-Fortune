#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestBossshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var age=0.0;

	public TestBossshots()
	{
		hooks|=Hook.process;
	}
	public static TestBossshots New()=>new TestBossshots();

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
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/boss_"+which+".png"));
		print("SHOT ",which);
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-boss-"+str(OS.get_process_id())+"-";
		root.add_child(app);
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var id=app.net.who;
		sea.finish_build(id);
		await Co.Wait(frames(10));
		Var u=sea.players[id];
		Var spot=Vec2(520,-260);
		for(long _i=0,_ie=200;_i<_ie;_i++){
			Var i=_i;
			Var q=Vector2.RIGHT.rotated(i*0.41)*(430.0+i*2.0);
			sea.world.ensure(sea.world.at(q));
			if(sea.world.at(q)==(-1)&&!T(sea.world.safe(q))&&sea.world.floor_y(q)<(-3.0)&&sea.world.at(q+Vec2(0,30))==(-1)){
				spot=q;
				break;
			}
		}
		Var ship=sea.fleet[id];
		ship.p=spot;
		ship.yaw=0.0;
		sea.board(u,id);
		u.safe_until=sea.age+999.0;
		await Co.Wait(frames(30));
		Var basis=app.stage.camera.camera.global_transform.basis;
		Var ahead=Vec2(-basis.z.x,-basis.z.z).normalized();
		Var side=ahead.orthogonal();
		app.stage.camera.change_zoom(5.0);
		sea.take_helm(u);
		Var k=sea._spawn(7,spot+ahead*18,-1,2,true);
		k.delay_=99.0;
		k.yaw=SimBook.heading(-ahead);
		await Co.Wait(frames(60));
		sea.marks.append(D("p",spot+ahead*8+side*9,"r",5.5,"t",0.6,"dmg",0,"kind",1,"src",k.id));
		sea.marks.append(D("p",spot+ahead*14-side*14,"r",8.5,"t",1.4,"dmg",0,"kind",2,"src",k.id));
		k.life=roundi(k.max_life*0.58);
		k.phase=1;
		app.toast.clear();
		await Co.Wait(frames(20));
		app.toast.clear();
		await Co.Wait(capture("kraken"));
		sea.marks.clear();
		sea._grab(k,id);
		k.action_=0.5;
		await Co.Wait(frames(30));
		app.toast.clear();
		await Co.Wait(capture("grab"));
		sea.mobs.erase(k.id);
		sea.marks.clear();
		sea.populate(2);
		Var g=D();
		foreach(Var m in Iter(sea.encounters[2])){
			if(T(sea.mobs[m].boss))g=sea.mobs[m];
		}
		sea.leave_deck(u);
		u.p=sea.world.resolve(g.p+Vec2(0,-7));
		u.y=sea.world.ground(u.p);
		g.yaw=SimBook.heading(g.p.direction_to(u.p));
		g.delay_=99.0;
		g.guard_t=60.0;
		sea.marks.append(D("p",u.p+Vec2(3,2),"r",3.4,"t",0.7,"dmg",0,"kind",0,"src",g.id));
		await Co.Wait(frames(70));
		app.toast.clear();
		await Co.Wait(capture("colossus"));
		g.guard_t=0.0;
		g.action_=0.8;
		await Co.Wait(frames(8));
		await Co.Wait(capture("slam"));
		app.quitting=true;
		app.sound_.finish();
		await Co.Wait(create_timer(0.2).timeout_);
		quit(0);
		return default;
	}
}
}
