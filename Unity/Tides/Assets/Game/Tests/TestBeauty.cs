#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestBeauty : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var age=0.0;
	public Var prefix="look_";

	public TestBeauty()
	{
		hooks|=Hook.process;
	}
	public static TestBeauty New()=>new TestBeauty();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>160)quit(3);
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
		app.toast.clear();
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/"+prefix+which+".png"));
		print("SHOT ",which," fps=",Engine.get_frames_per_second());
		return default;
	}

	public Var open_sea(Var sea)
	{
		for(long _i=0,_ie=300;_i<_ie;_i++){
			Var i=_i;
			Var q=Vector2.RIGHT.rotated(i*0.41)*(380.0+i*2.0);
			sea.world.ensure(sea.world.at(q));
			Var clear=true;
			for(long _k=0,_ke=8;_k<_ke;_k++){
				Var k=_k;
				Var s=q+Vector2.RIGHT.rotated(k*TAU/8.0)*60.0;
				if(sea.world.at(s)!=(-1)||T(sea.world.safe(s)))clear=false;
			}
			if(T(clear)&&sea.world.at(q)==(-1))return q;
		}
		return Vec2(600,600);
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		foreach(Var arg in Iter(OS.get_cmdline_user_args())){
			if(T(arg.begins_with("--prefix=")))prefix=arg.substr(9);
		}
		app=(Var)GameClient.New();
		app.qa="qa-look-"+str(OS.get_process_id())+"-";
		root.add_child(app);
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var id=app.net.who;
		sea.finish_build(id);
		Var u=sea.players[id];
		Var d=u.d;
		d.bought=A(0,1,2,3,4);
		d.hull_=4;
		d.hp=SimBook.max_hp(d);
		d.style=A(2,0,3,1);
		sea.mark(u);
		sea.next_weather=sea.age+9999.0;
		sea.weather=0;
		sea.clock=610.0;
		await Co.Wait(frames(10));
		Var spot=open_sea(sea);
		Var ship=sea.fleet[id];
		ship.p=spot;
		ship.yaw=0.6;
		sea.board(u,id);
		u.safe_until=sea.age+9999.0;
		await Co.Wait(frames(20));
		sea.take_helm(u);
		ship.sail_=3;
		ship.anchor=false;
		// Raumschots bei frischem Wind, damit das Schiff echte Fahrt macht.
		sea.weather=1;
		Var r=ship.body;
		r.auto=true;
		r.group=4;
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			{Var t1_=r.orders;t1_[j]=1.0;}
		}
		ship.yaw=wrapf(SimSailing.source(r.air-r.current)-deg_to_rad(120.0),-PI,PI);
		r.vel=SimBook.fwd(ship.yaw)*4.5;
		for(long _i=0,_ie=150;_i<_ie;_i++){
			Var i=_i;
			sea.set_input(id,Vector2.ZERO,0.0,0);
			await Co.Wait(process_frame);
		}
		print(((Var)("FAHRT %.1f kn"))%(((r.vel-r.current)).length()/SimSailing.KN));
		await Co.Wait(capture("sail"));
		{Var t2_=app.stage.pod;t2_.wait_=0.0;}
		await Co.Wait(frames(100));
		await Co.Wait(capture("dolphins"));
		await Co.Wait(frames(37));
		await Co.Wait(capture("dolphins2"));
		sea.clock=1062.0;
		await Co.Wait(frames(90));
		await Co.Wait(capture("sunset"));
		sea.clock=610.0;
		sea.weather=3;
		await Co.Wait(frames(420));
		await Co.Wait(capture("storm"));
		sea.weather=0;
		await Co.Wait(frames(30));
		// Seeschlacht gegen einen Korsaren auf Steuerbord.
		{Var t3_=app.stage.env;t3_.storms=0.0;}
		Var side=SimBook.fwd(ship.yaw).orthogonal();
		Var foe=sea._spawn(1,ship.p+side*26.0,-1,2);
		foe.yaw=ship.yaw;
		foe.delay_=99.0;
		ship.sail_=1;
		await Co.Wait(frames(30));
		u.yaw_input=SimBook.heading(side);
		Var cam=app.stage.camera;
		cam.desired_yaw=wrapf(SimBook.heading(side)-0.75,-PI,PI);
		cam.manual=60.0;
		await Co.Wait(frames(60));
		ship.reload=A(0.0,0.0);
		sea.fire(u);
		await Co.Wait(frames(7));
		await Co.Wait(capture("broadside"));
		await Co.Wait(frames(30));
		await Co.Wait(capture("impact"));
		await Co.Wait(frames(60));
		await Co.Wait(capture("smoke"));
		cam.manual=0.0;
		sea.clock=1335.0;
		await Co.Wait(frames(150));
		await Co.Wait(capture("nightsail"));
		sea.clock=610.0;
		sea.mobs.erase(foe.id);
		// Hafen bei Nacht.
		sea.leave_deck(u);
		ship.speed=0.0;
		ship.sail_=0;
		sea.spawn_boat(u,d.home);
		u.p=sea.world.spawn(d.home);
		u.y=SimBook.PIERY;
		sea.clock=1330.0;
		await Co.Wait(frames(120));
		await Co.Wait(capture("night"));
		sea.effect("treasure",u.p+Vec2(1.5,-1.0),u.y+0.5);
		sea.effect("level",u.p,u.y);
		await Co.Wait(frames(24));
		await Co.Wait(capture("loot"));
		sea.clock=330.0;
		await Co.Wait(frames(60));
		await Co.Wait(capture("dawn"));
		app.quitting=true;
		app.sound_.finish();
		await Co.Wait(create_timer(0.2).timeout_);
		quit(0);
		return default;
	}
}
}
