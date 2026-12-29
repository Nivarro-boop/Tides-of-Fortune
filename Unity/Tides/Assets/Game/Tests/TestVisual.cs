#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestVisual : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var env;
	public Var stage;
	public Var studio;
	public Var ship;
	public Var args;
	public Var t=0.0;
	public Var frames=0;
	public Var start=0;
	public Var center;
	public Var start_cam;
	public Var chart;
	public Var renderer;
	public Var hero;
	public Var stop=false;
	public Var dawn=582.0;

	public TestVisual()
	{
		hooks|=Hook.process;
		center=Vec3(0,4.0,0);
		start_cam=Vec3(16,11,19);
	}
	public static TestVisual New()=>new TestVisual();

	public override Var _initialize()
	{
		fn("_setup").call_deferred();
		return default;
	}

	public Var _setup()
	{
		stage=(Var)new Node3D();
		root.add_child(stage);
		args=NetServer.arguments();
		studio=(Var)ArtStudio.New();
		env=(Var)WorldSkyline.New();
		stage.add_child(env);
		env.setup(toint(args.get("quality","2")),args.has("menu"));
		Var index=clampi(toint(args.get("kind","3")),0,5);
		Var before=Time.get_ticks_msec();
		ship=studio.ship(stage,index,A(0,0,0,1));
		print("Ship ",index," creation ",Time.get_ticks_msec()-before," ms");
		env.wake(Vector2.ZERO,0,5.0,index);
		center=Vec3(0,3.8+0.35*index,0);
		start_cam=Vec3(13.0+index*2,9.0+index*1.6,12.0+index*2.7);
		if(T(args.has("front")))start_cam.z*=-1;
		if(T(args.has("hero"))){
			hero=(Var)ArtSailor.New();
			stage.add_child(hero);
			hero.setup(studio,A(1,1,toint(args.get("hat","4")),0,0,1,toint(args.get("beard","1")),1));
			{Var t1_=hero.rotation;t1_.y=PI+0.38;hero.rotation=t1_;}
			hero.position_=Vec3(0,1.18,1.4);
			center=hero.position_+Vector3.UP*1.04;
			start_cam=center+Vec3(-0.2,0.65,3.8);
		}
		if(T(args.has("port"))){
			chart=(Var)SimChart.New();
			renderer=(Var)WorldStream.New();
			stage.add_child(renderer);
			renderer.setup(chart,studio,toint(args.get("quality","2")));
			center=Vec3(0,1.3,36);
			start_cam=Vec3(12,19,58);
			ship.position_=Vec3(5,0,47);
			{Var t2_=ship.rotation;t2_.y=PI;ship.rotation=t2_;}
			if(T(args.has("region"))){
				Var z=toint(args.region_);
				foreach(Var isle_id in Iter(chart.landmarks)){
					Var a=chart.islands[isle_id];
					if(a.region_!=z)continue;
					Var p=SimBook.vec(a.p,0);
					center=p+Vector3.UP*24;
					start_cam=p+Vec3(0.34*a.r,0.69*a.r,1.39*a.r);
					ship.position_=p+Vec3(0.21*a.r,0,1.15*a.r);
					print("Showing ",a.name_," radius=",a.r);
					break;
				}
			}
		}
		if(T(args.has("target")))center=_vec(args.target_);
		if(T(args.has("hero_pos")))hero.position_=_vec(args.hero_pos);
		if(T(args.has("eye")))start_cam=_vec(args.eye);
		if(T(args.has("ship")))ship.position_=_vec(args.ship_);
		if(T(args.has("yaw"))){{Var t3_=ship.rotation;t3_.y=tofloat(args.yaw);ship.rotation=t3_;}}
		if(T(args.has("fov"))){{Var t4_=env.cam;t4_.fov=tofloat(args.fov);}}
		dawn=tofloat(args.get("clock","582"));
		env.cam.look_at_from_position(start_cam,center,Vector3.UP);
		start=Time.get_ticks_msec();
		return default;
	}

	public Var _vec(Var txt)
	{
		Var parts=txt.split(",");
		return Vec3(tofloat(parts[0]),tofloat(parts[1]),tofloat(parts[2]));
	}

	public override Var _process(Var dt)
	{
		if(T(stop)||env==Nil)return (Var)false;
		t+=dt;
		frames+=1;
		env.animate(minf(dt,0.04),center,dawn,toint(args.get("weather","0")));
		if(T(args.has("energy"))){{Var t5_=env.sun;t5_.light_energy=tofloat(args.energy_);}}
		if(T(args.has("ambient"))){{Var t6_=env.environment_;t6_.ambient_light_energy=tofloat(args.ambient);}}
		if(T(args.has("tone"))){{Var t7_=env.environment_;t7_.tonemap_mode=toint(args.tone);}}
		if(T(args.has("fog"))){{Var t8_=env.environment_;t8_.fog_density=tofloat(args.fog);}}
		if(T(args.has("srgb"))){
			{Var t9_=studio.wood;t9_.vertex_color_is_srgb=false;}
			{Var t10_=studio.cloth;t10_.vertex_color_is_srgb=false;}
		}
		if(T(renderer))renderer.update(dt,center,env.cam,D(),0.0);
		if(T(hero))hero.pose(dt,toint(args.get("state","0")),0.0,0,true,true);
		Var wanted=toint(args.get("frames","38"));
		if(frames==wanted){
			stop=true;
			_capture();
		}
		return (Var)false;
	}

	public Var _capture()=>Co.Run(_capture_co());
	async System.Threading.Tasks.Task<Var> _capture_co()
	{
		await Co.Wait(RenderingServer.frame_post_draw);
		Var filename="res://.work/"+args.get("out","scene")+".png";
		Var im=root.get_texture().get_image();
		im.save_png(filename);
		print("CAPTURE ",filename," size=",im.get_size()," fps=",Engine.get_frames_per_second()," draw=",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)," tris=",Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)," vram=",Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)," static=",OS.get_static_memory_usage()," ms=",Time.get_ticks_msec()-start);
		quit();
		return default;
	}
}
}
