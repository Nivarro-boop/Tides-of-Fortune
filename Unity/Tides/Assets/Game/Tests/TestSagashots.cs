#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Heimatdorf in allen Stufen, Kapitelkarte, Corvins Erzählfeld und die Seiten der Geschichte im Bild.</summary>
public sealed class TestSagashots : SceneTree
{
	Var app;
	int fails,checks;

	public static TestSagashots New()=>new TestSagashots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	async System.Threading.Tasks.Task step(int n)
	{
		for(int i=0;i<n;i++)await Co.Wait(process_frame);
	}

	void check(bool ok,string what,Var detail=default)
	{
		checks++;
		print((ok?"OK   ":"FAIL ")+what+"  "+str(detail));
		if(!ok)fails++;
	}

	async System.Threading.Tasks.Task shot(string label)
	{
		app.toast.clear();
		await step(2);
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/saga_"+label+".png");
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-saga-"+str(Time.get_ticks_usec())+"-";
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		var client=(GameClient)app.O_;
		Var cam=app.stage.camera;
		Var sea=app.net.sea;
		Var u=sea.players[1];
		Var w=sea.world;
		Var d=u.d;
		Var a=w.islands[0];
		sea.next_weather=99999.0;
		sea.clock=617.0;
		sea.weather=0;
		{Var t=app.options;t.ego=true;}
		// Neues Spiel: Corvin erzählt das erste Kapitel.
		for(int i=0;i<400&&T(client.tale.shown.is_empty());i++)await step(1);
		check(!T(client.tale.shown.is_empty()),"Corvin erzählt am Anfang");
		for(int i=0;i<60&&!T(app.parley.voice.player.playing);i++)await step(1);
		check(T(app.parley.voice.player.playing)&&app.parley.voice.player.stream.get_length()>8,"Corvins Aufnahme läuft");
		Var takes=A("end");
		foreach(Var c in Iter(SimTale.STORY))takes.append(c["id"]);
		foreach(Var id in Iter(takes)){
			string file="res://assets/audio/corvin/"+id.Str+".ogg";
			if(!T(ResourceLoader.exists(file))||load(file).get_length()<6)check(false,"Aufnahme fehlt",id);
		}
		await step(30);
		await shot("intro");
		// Boot und erste Fahrt erledigt: Die Geschichte läuft von selbst weiter.
		sea.finish_build(1);
		{Var t=d;t.intro=false;}
		for(int i=0;i<900&&d.story_.chapter<2;i++)await step(1);
		check(d.story_.chapter==2,"Bau und erste Fahrt schließen ihre Kapitel ab",d.story_.chapter);
		await step(130);
		await shot("meet");
		check(!T(UiNavigation.tale(app.net).is_empty()),"Kompass zeigt zu Corvin",UiNavigation.tale(app.net));
		u.safe_until=sea.age+9999.0;
		{Var t=d.story_;t.chapter=3;}
		client.tale.clear();
		await step(140);
		client.tale.clear();
		app.front_.open("port",5);
		await step(12);
		await shot("home_start");
		app.front_.open("quests",5);
		await step(12);
		await shot("journal");
		app.front_.close();
		// Bauplätze, erste und letzte Stufe.
		{Var t=app.layer;t.visible=false;}
		foreach(Var g in Iter(A(0,1,3))){
			{Var t=d.village_;t.fill(g);}
			sea.mark(u);
			foreach(Var i in Iter(SimBook.DISTRICTS.size())){
				if(g==0&&!T(In(i,A(0,3))))continue;
				Var yaw=SimChart.district_yaw(a,i);
				Var site=SimChart.district_site(a,i);
				Var back=i<3?6.4:9.5;
				double skew=i==0?-0.5:(i==1?0.75:0.42);
				Var from=site+Vec2(sin(yaw+skew),cos(yaw+skew))*back;
				u.p=from;
				u.y=w.ground(from);
				cam.desired_yaw=-(yaw+skew);
				cam.tilt=i==5||i==7||i==9?0.16:0.06;
				await step(g==0?20:14);
				await shot("works"+str(g).Str+"_"+str(i).Str);
			}
		}
		// Ganzes Dorf von oben.
		{Var t=app.options;t.ego=false;}
		cam.zoom=1.73;
		cam.desired_yaw=0.0;
		cam.orbit_pitch=0.35;
		u.p=SimChart.flag_point(a)+Vec2(0,7);
		u.y=w.ground(u.p);
		await step(40);
		await shot("village");
		{Var t=app.layer;t.visible=true;}
		d.gold=2500;
		{Var t=d.village_;t.fill(1);t[8]=0;t[9]=0;}
		{Var t=d.bag;t[9]=9;t[11]=4;}
		{Var t=d.story_;t.chapter=16;}
		sea.mark(u);
		await step(6);
		client.tale.clear();
		app.front_.open("port",5);
		await step(12);
		await shot("home_mid");
		app.front_.open("quests",5);
		await step(12);
		await shot("journal_mid");
		app.front_.open("ledger",3);
		await step(12);
		await shot("domain");
		app.front_.open("port",1);
		await step(12);
		await shot("yard");
		app.front_.close();
		// Am Sägewerk Planken holen.
		sea.age+=2000;
		u.p=SimChart.district_door(a,5);
		u.y=w.ground(u.p);
		{Var t=app.options;t.ego=true;}
		cam.desired_yaw=-SimChart.district_yaw(a,5);
		await step(30);
		await shot("harvest");
		// Gasthaus: Kapitel fertig, Knopf bereit.
		{Var t=d.story_;t.chapter=9;t["count"]=1;t["told"]=true;}
		sea.mark(u);
		Var inn=SimChart.inn(a);
		u.p=inn["door"];
		u.y=w.ground(u.p);
		await step(10);
		app.front_.open("inn");
		await step(12);
		await shot("inn");
		app.front_.close();
		{Var t=d.story_;t.chapter=SimTale.STORY.size();}
		sea.mark(u);
		await step(8);
		app.front_.open("quests",5);
		await step(12);
		await shot("journal_end");
		app.front_.close();
		// Umbauten am eigenen Schiff, Stufe 0, 2 und 5.
		{Var t=app.layer;t.visible=false;}
		{Var t=app.options;t.ego=false;}
		sea.age+=5;
		u.room=-1;
		Var ship=sea.fleet[1];
		foreach(Var hull in Iter(A(0,2)))foreach(Var grade in Iter(A(0,2,5))){
			d.hull_=hull;
			d.parts=A(grade,grade,grade,grade);
			d.hp=SimBook.max_hp(d);
			sea.mark(u);
			ship.p=Vec2(150,145);
			ship.yaw=0.0;
			ship.anchor=true;
			sea.board(u,1,true);
			cam.zoom=0.45;
			cam.desired_yaw=PI*0.68;
			cam.manual=50.0;
			cam.orbit_pitch=0.12;
			await step(26);
			await shot("ship"+str(hull).Str+"_"+str(grade).Str);
		}
		print("sagashots: ",checks-fails,"/",checks);
		quit(fails);
		return default;
	}
}
}
