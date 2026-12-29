#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestRuntime : SceneTree
{
	public Var session;
	public Var stage;
	public Var args;
	public Var t=0.0;
	public Var step=0;
	public Var frames=0;
	public Var ready=false;
	public Var taking=false;
	public Var samples=A();
	public Var checkpoints;

	public TestRuntime()
	{
		hooks|=Hook.process;
		hooks|=Hook.physics_process;
		session=(Var)NetChannel.New();
		checkpoints=A(1.6,3.8,6.6,9.4,11.6,14.4);
	}
	public static TestRuntime New()=>new TestRuntime();

	public override Var _initialize()
	{
		fn("_boot").call_deferred();
		return default;
	}

	public Var _boot()
	{
		args=NetServer.arguments();
		Var look=A(1,1,4,0,0,1,1,1);
		session.solo("Finn",look,"runtime-"+str(Time.get_ticks_usec()));
		session.sea.finish_build(session.who);
		session._home();
		stage=(Var)WorldStage.New();
		root.add_child(stage);
		stage.setup((Var)ArtStudio.New(),session.world,D("quality",toint(args.get("quality","2")),"reflections",true,"shadows",true,"follow",true,"shake",0.4,"sensitivity",1.0));
		ready=true;
		return default;
	}

	public override Var _physics_process(Var dt)
	{
		if(!T(ready))return (Var)false;
		t+=dt;
		frames+=1;
		Var input=Vector2.ZERO;
		Var flags=0;
		Var u=session.sea.players[1];
		if(t>2.0&&step==0){
			session.@do("helm");
			session.@do("anchor");
			step=1;
		}
		if(t>2.2&&t<7.6)input=Vec2(0,-1);
		if(t>7.6)flags=16;
		if(t>8.3&&step==1){
			session.@do("helm");
			step=2;
		}
		if(t>10&&step==2){
			Var s=session.sea.fleet[1];
			session.sea._spawn(3,s.p+Vec2(-7,1),1,1);
			{Var t1_=stage.camera;t1_.desired_yaw=PI;}
			step=3;
		}
		if(t>12&&step==3){
			session.@do("land");
			Var pos=session.world.islands[1].wreck;
			u.p=pos;
			u.y=-4.5;
			u.wet=true;
			{Var t2_=session.sea;t2_.weather=2;}
			step=4;
		}
		if(t>12)flags=2;
		session.input(input,PI,flags);
		session.update(dt);
		return (Var)false;
	}

	public override Var _process(Var dt)
	{
		if(!T(ready))return (Var)false;
		stage.drive(dt,session,false);
		session.effects.clear();
		session.messages.clear();
		if(t>1)samples.append(dt);
		if(!T(checkpoints.is_empty())&&!T(taking)&&t>=checkpoints[0]){
			checkpoints.pop_front();
			_capture();
		}
		if(T(checkpoints.is_empty())&&!T(taking)&&t>=15){
			Var total=0.0;
			foreach(Var delta in Iter(samples))total+=delta;
			print("RENDER DONE mean ",samples.size()/max(0.01,total)," fps");
			session.close();
			quit();
		}
		return (Var)false;
	}

	public Var _capture()=>Co.Run(_capture_co());
	async System.Threading.Tasks.Task<Var> _capture_co()
	{
		taking=true;
		await Co.Wait(RenderingServer.frame_post_draw);
		Var filename="res://.work/runtime"+str(step)+"-"+str(checkpoints.size())+".png";
		root.get_texture().get_image().save_png(filename);
		print("CAPTURE ",filename," fps=",Engine.get_frames_per_second()," draw=",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)," tris=",Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)," mem=",OS.get_static_memory_usage()," gpu=",Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED));
		taking=false;
		return default;
	}
}
}
