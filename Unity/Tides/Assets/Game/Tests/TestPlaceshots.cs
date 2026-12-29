#pragma warning disable
using System.Threading.Tasks;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Pictures of the special places and of a large island (window test).</summary>
public sealed class TestPlaceshots : SceneTree
{
	Var app;
	int fails;
	public static TestPlaceshots New()=>new TestPlaceshots();
	public override Var _initialize(){fn("run").call_deferred();return default;}
	public Var run()=>Co.Run(Go());
	async Task step(int n){for(int i=0;i<n;i++)await Co.Wait(process_frame);}
	void check(bool ok,string what,string info=""){print((ok?"OK   ":"FAIL ")+what+"  "+info);if(!ok)fails++;}
	async Task shot(string label)
	{
		app.toast.clear();
		await step(2);
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/place_"+label+".png");
	}
	async Task Start()
	{
		app=(Var)GameClient.New();
		app.qa="qa-place-"+str(Time.get_ticks_usec()).Str+"-";
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		var sea=app.net.sea;
		sea.next_weather=99999.0;sea.next_event=99999.0;sea.clock=640.0;sea.weather=0;
		sea.finish_build(1);
		((GameClient)app.O_).tale.clear();
	}
	// Work per picture, so that a large island can be compared with the home harbour.
	async Task<double> Cost(string where)
	{
		double cpu=0,gpu=0;
		await step(40);
		for(int i=0;i<60;i++){
			await Co.Wait(process_frame);
			cpu+=RenderingServer.viewport_get_measured_render_time_cpu(Nil).R/60;
			gpu+=RenderingServer.viewport_get_measured_render_time_gpu(Nil).R/60;
		}
		print("COST "+where+"  cpu "+snappedf(cpu,0.01).Str+" ms  gpu "+snappedf(gpu,0.01).Str+" ms  draws "+Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME).Str+"  triangles "+Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME).Str);
		return cpu+gpu;
	}

	// From the top of the tower: the chart knows every place of the island. Then the whole sea.
	async Task Chart(Var sea,Var u,Var a)
	{
		int k=SimPlaces.Near(u,a);
		SimPlaces.Use((SimSea)sea.O_,u,a,k);
		await step(20);
		check(SimPlaces.Known(app.net.d,a,k)&&SimPlaces.Seen(app.net.d)==1,"Besuchter Turm ist bekannt",SimPlaces.Seen(app.net.d)+" Ort");
		var ui=app.front;
		ui.open("map");
		await step(30);
		ui._jump_map(D("p",a.p,"id",a.id));
		await step(20);
		await shot("chart_isle");
		ui._zoom_world();
		await step(20);
		await shot("chart_sea");
		ui._zoom(2);
		await step(20);
		await shot("chart_part");
		ui.open("ledger");
		await step(40);
		await shot("ledger");
		ui.close();
		await step(20);
	}

	async Task<Var> Go()
	{
		await Start();
		var sea=app.net.sea;var u=sea.players[1];var w=sea.world;var cam=app.stage.env.cam;
		var done=new bool[SimPlaces.KINDS];int left=SimPlaces.KINDS;
		double home=await Cost("Heimathafen"),isle=0;
		// Few islands with many places: choose the ones that still have something new.
		for(int id=4;id<w.islands.size()&&left>0;id++){
			var a=w.islands[id];
			if(a.kind==0||SimPlaces.Count(a.r.R)<5)continue;
			w.ensure(id);
			bool fresh=false;
			foreach(Var p in Iter(a.places))if(!done[(int)p[0].I])fresh=true;
			if(!fresh)continue;
			u.p=a.plaza;u.y=w.ground(u.p);u.deck=0;
			double end=Time.get_ticks_msec().R+25000;
			while(Time.get_ticks_msec().R<end&&!(T(app.stage.land_.live.has(id))&&app.stage.land_.live[id].lod==0))await step(5);
			await step(20);
			isle=maxf(isle,await Cost(a.name_.Str+", Radius "+roundi(a.r).Str+" m")).R;
			if(left==SimPlaces.KINDS){
				{var t=app.layer;t.visible=false;}
				app.set_process(false);
				var far=a.p+Vec2(0.75,0.75)*a.r*1.25;
				cam.look_at_from_position(SimBook.vec(far,a.r*0.62),SimBook.vec(a.p,2.0),Vector3.UP);
				await step(4);
				await shot("island");
				var ship=a.p+Vec2(0.6,0.8)*(a.r+75);
				cam.look_at_from_position(SimBook.vec(ship,7.0),SimBook.vec(a.p,11.0),Vector3.UP);
				await step(4);
				await shot("coast");
				app.set_process(true);
				{var t=app.layer;t.visible=true;}
			}
			foreach(Var p in Iter(a.places)){
				int kind=(int)p[0].I;
				if(done[kind])continue;
				done[kind]=true;left--;
				Var foot=p[1];
				bool stands=false;
				foreach(double far in new[]{3.7,3.0,2.4,1.6})for(int s=0;s<24&&!stands;s++){
					var q=p[1]+Vector2.RIGHT.rotated(p[2]*-1+PI/2+s*PI/12)*far;
					if(w.resolve(q,0.4).distance_to(q)>0.02)continue;
					u.p=q;u.y=w.ground(q);u.wet=false;
					var focus=sea.find_focus(u);
					if(focus.size()==3&&focus[0]=="place"){foot=q;stands=true;}
				}
				u.p=foot;u.y=w.ground(foot);
				await step(12);
				check(app.net.view_.focus.size()==3&&app.net.view_.focus[0]=="place","Einladung am Ort: "+SimPlaces.NAMES[kind],str(app.net.view_.focus).Str);
				{var t=app.layer;t.visible=false;}
				app.set_process(false);
				double wide=kind==SimPlaces.TOWER?15:kind==SimPlaces.STONES||kind==SimPlaces.GROVE||kind==SimPlaces.HULK?11:7.5;
				Var eye=p[1]+(foot-p[1]).normalized().rotated(0.5)*wide;
				cam.look_at_from_position(SimBook.vec(eye,maxf(w.ground(eye),w.ground(p[1]))+wide*0.36),SimBook.vec(p[1],w.ground(p[1])+(kind==SimPlaces.TOWER?5.0:1.2)),Vector3.UP);
				await step(4);
				await shot(kind+"_"+SimPlaces.NAMES[kind].Replace(' ','_').Replace("ä","ae").Replace("ü","ue"));
				app.set_process(true);
				{var t=app.layer;t.visible=true;}
				if(kind==SimPlaces.HULK||kind==SimPlaces.TOWER){await step(6);await shot("hud_"+kind);}
				if(kind==SimPlaces.TOWER)await Chart(sea,u,a);
			}
		}
		check(left==0,"Alle Orte gezeigt",left+" fehlen");
		check(isle<home*1.5+4,"Große Insel kostet nicht viel mehr als der Heimathafen",snappedf(home,0.1).Str+" ms, "+snappedf(isle,0.1).Str+" ms");
		print("PLACESHOTS "+(fails==0?"PASS":"FAIL")+" "+fails);
		quit(fails);
		return default;
	}
}
}
