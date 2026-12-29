#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Werfthafen im Bild: Gelände vor dem Ausbau, jede Stufe, Arbeiter bei der Arbeit, Nacht, Menü und Gespräch.</summary>
public sealed class TestWharfshots : SceneTree
{
	Var app;
	int fails;

	public static TestWharfshots New()=>new TestWharfshots();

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
		print((ok?"OK   ":"FAIL ")+what+"  "+str(detail));
		if(!ok)fails++;
	}

	async System.Threading.Tasks.Task shot(string label)
	{
		app.toast.clear();
		await step(2);
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/wharf_"+label+".png");
	}

	// Freie Kamera im Lageplan der Werft: Auge und Ziel als k, s, Höhe über dem Boden.
	async System.Threading.Tasks.Task view(string label,Var a,double k,double s,double up,double tk,double ts,double tup)
	{
		{Var t=app.layer;t.visible=false;}
		app.set_process(false);
		Var eye=SimStaff.at(a,k,s),target=SimStaff.at(a,tk,ts);
		app.stage.env.cam.look_at_from_position(SimBook.vec(eye,maxf(0.3,SimChart.land(a,eye))+up),SimBook.vec(target,maxf(0.0,SimChart.land(a,target))+tup),Vector3.UP);
		await step(4);
		await shot(label);
		app.set_process(true);
		{Var t=app.layer;t.visible=true;}
	}

	// Die Welt frischt nach der Uhr auf, nicht nach Bildern: höchstens zwei Sekunden warten.
	async System.Threading.Tasks.Task until(System.Func<bool> ready)
	{
		double end=Time.get_ticks_usec().R+2.0e6;
		while(!ready()&&Time.get_ticks_usec().R<end)await step(1);
	}

	int models(string key)
	{
		int n=0;
		foreach(Var node in Iter(app.stage.land_.live[0]["yard"][1].get_children()))if(T(str(node.name_)==key))n++;
		return n;
	}

	int crew(bool mine)
	{
		int n=0;
		foreach(Var i in Iter(app.stage.actors.people_.cast))if(mine?T(i>=300)&&T(i<400):T(i>=1000))n++;
		return n;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-wharf-"+str(Time.get_ticks_usec())+"-";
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
		Var ui=app.front_;
		sea.next_weather=99999.0;
		sea.clock=640.0;
		sea.weather=0;
		{Var t=app.options;t.ego=false;}
		u.p=SimStaff.at(a,-9.3,1.6);
		u.y=w.ground(u.p);
		await step(80);
		client.tale.clear();
		check(models("YardLot1")==1&&models("YardLot2")==1&&models("YardLot3")==1&&models("Yard1")==0,"Vor dem Ausbau stehen nur die Bauplätze");
		await view("0_old",a,-31,-2,5.5,-8,1,0.5);
		ui.open("ship",4);
		await step(30);
		await shot("menu_boat");
		sea.finish_build(1);
		{Var t=d;t.intro=false;}
		d.gold=9000;
		{Var t=d.bag;t[9]=60;}
		sea.mark(u);
		await step(20);
		await shot("menu_0");
		app.net.@do("wharf",0);
		await step(20);
		for(int i=0;i<2;i++)app.net.@do("staff",0,1);
		app.net.@do("staff",1,1);
		app.net.@do("staff",5,1);
		await step(30);
		check(SimStaff.crew(d)==4,"Vier Leute über das Menü angeheuert");
		await shot("menu_1");
		ui.close();
		await step(40);
		await until(()=>models("Yard1")==1&&crew(true)==4);
		check(models("Yard1")==1&&models("YardLot1")==0&&models("YardLot2")==1&&models("YardGate")==1,"Stufe 1: Halle und Tor");
		check(crew(true)==4,"Vier Leute zu sehen",crew(true));
		await view("1_gate",a,-31,-2,5.5,-8,1,0.5);
		{Var t=d;t["wharf"]=2;}
		sea.mark(u);
		await until(()=>models("Yard2")==1);
		check(models("Yard2")==1&&models("YardLot3")==1,"Stufe 2: Kran");
		await view("2_pier",a,14,-5,6.5,-10,1,1.0);
		// Voll ausgebaut mit Neubau und Mitspieler.
		{Var t=d;t["wharf"]=3;t["staff"]=A(3,2,2,1,1,3);t["depot"]=A(33,17,24,9,45);}
		sea.commission(u,2);
		{Var t=d.order;t.stage=1;}
		sea.mark(u);
		double worst=0;
		for(int i=0;i<90;i++){
			double before=Time.get_ticks_usec().R;
			await step(1);
			if(i>2)worst=System.Math.Max(worst,(Time.get_ticks_usec().R-before)/1000);
		}
		print("     längstes Bild beim Umbau ",worst," ms");
		int limit=(int)WorldVillagers.TEAM[app.stage.actors.grade].I;
		await until(()=>models("Yard3")==1&&crew(true)==System.Math.Min(12,limit));
		check(models("Yard3")==1&&models("Goods0")==3&&models("Goods4")==4&&models("Goods3")==2,"Stufe 3: Helgen und gestapelte Ware");
		check(crew(true)==System.Math.Min(12,limit),"Alle Leute, die die Grafikstufe erlaubt",A(crew(true),limit));
		await view("3_gate",a,-31,-2,5.5,-8,1,0.5);
		await view("3_all",a,12,-24,17,-10,2,0.0);
		await view("3_hall",a,-13,-2.2,2.2,-17,9,1.4);
		await view("3_saw",a,-8.6,-0.6,2.0,-9.6,-6,0.9);
		await view("3_ore",a,-18.4,-1.6,2.0,-20.2,-6.4,0.8);
		await view("3_rope",a,-9.0,-4.6,2.6,-14,-9.5,0.9);
		await view("3_sail",a,-13.4,-1.4,2.0,-15.6,-6,1.0);
		await view("3_powder",a,-8.2,-8.8,2.2,-4.4,-12.4,0.9);
		await view("3_slip",a,8,20,6.5,-5,9.6,1.6);
		await view("3_build",a,1.5,3.4,2.6,9.5,-2.4,1.4);
		// Im Lauf der Zeit wird getragen, gehämmert und abgelegt.
		// Der Spieler wartet vor dem Tor, sonst weichen ihm die Leute aus.
		u.p=SimStaff.at(a,-26,0);
		u.y=w.ground(u.p);
		await step(60);
		var acts=new System.Collections.Generic.HashSet<string>();
		double gap=0;
		for(int i=0;i<700;i++){
			await step(1);
			foreach(Var item in Iter(app.stage.actors.people_.cast.values())){
				if(item.person_.i<300)continue;
				acts.Add(str(item.act).ToString());
				if(T(item.node_.carrying))acts.Add("carry");
				// Schiffbauer laufen zur Werkbank zurück, sobald Material fehlt, und holen ihren Weg erst danach wieder ein.
				if(item.person_["trade"]!=SimStaff.BUILDER)gap=System.Math.Max(gap,item.p.distance_to(SimFolk.where(a,item.person_,0.0,app.stage.actors.people_.age)[0]).R);
			}
			if(i==350)await view("3_carry",a,-16,0.4,1.9,-10,-3.5,0.9);
		}
		check(acts.Contains("carry")&&acts.Contains("1")&&acts.Contains("11")&&acts.Contains("14"),"Arbeiten, tragen, ablegen",string.Join(" ",acts));
		check(gap<2.5,"Figuren folgen der Rechnung",gap);
		ui.open("ship",4);
		await step(30);
		await shot("menu_3");
		ui.close();
		await step(20);
		cam.zoom=1.5;
		cam.orbit_pitch=0.28;
		cam.desired_yaw=SimBook.heading(SimChart.yard_axis());
		u.p=SimStaff.at(a,-9.3,2.2);
		u.y=w.ground(u.p);
		await step(50);
		await shot("hud");
		Var focus=app.net.view_.focus;
		check(focus.size()==3&&focus[0]=="wharf","Hinweis am Tisch",focus);
		// Gespräch mit einem Holzfäller.
		Var one=SimStaff.own(a,d)[0];
		u.p=SimStaff.where(one,sea.age)[0]+SimChart.yard_axis().orthogonal()*1.1;
		u.y=w.ground(u.p);
		ui.converse(0,300);
		await step(40);
		check(T(app.parley.open())&&T(app.parley.person_.name_==one.name_),"Gespräch mit "+one.name_.Str);
		app.parley.tell("Wie läuft die Arbeit?");
		for(int i=0;i<600&&app.parley.said=="";i++)await step(1);
		await step(20);
		await shot("talk");
		check(T(app.parley.said.contains("Planken"))||T(app.parley.said.contains("Depot")),"Auskunft über die Arbeit",app.parley.said);
		ui.close();
		// Mitspieler mit eigenen Leuten.
		Var v=sea.join(2,"gast-werft","Tom",A(2,2,1,1,6,3,1,1));
		{Var t=v.d;t["wharf"]=2;t["staff"]=A(2,2,1,1,1,1);t.intro=false;}
		v.p=SimStaff.at(a,-12,0);
		v.y=w.ground(v.p);
		{Var t=d;t["staff"]=A(1,0,0,0,0,0);}
		u.p=SimStaff.at(a,-6,0.8);
		u.y=w.ground(u.p);
		await step(80);
		await until(()=>crew(false)>0&&crew(true)==1);
		check(crew(false)>0&&crew(true)==1,"Leute des Mitspielers arbeiten mit",A(crew(true),crew(false)));
		sea.clock=1380.0;
		{Var t=d;t["staff"]=A(3,2,2,1,1,3);}
		await step(60);
		await view("night",a,-29,-1.4,4.0,-8,1,1.0);
		sea.clock=640.0;
		// Auf See bleibt das Menü lesbar, aber die Knöpfe ruhen.
		u.p=a.p+Vec2(700,0);
		u.y=0.0;
		await step(20);
		ui.open("ship",4);
		await step(30);
		await shot("menu_away");
		app.quitting=true;
		app.sound_.finish();
		print(fails," Fehler");
		await Co.Wait(create_timer(0.2).timeout_);
		quit(fails);
		return default;
	}
}
}
