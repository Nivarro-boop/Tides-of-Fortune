#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Heimathafen mit den Dörfern von vier Spielern im Bild: Aufbau, Umbau, Abschied und Flaggen.</summary>
public sealed class TestHarbourshots : SceneTree
{
	Var app;
	int fails,checks;

	public static TestHarbourshots New()=>new TestHarbourshots();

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
		root.get_texture().get_image().save_png("res://.work/harbour_"+label+".png");
	}

	// Sichtbare Häuser der Stadt auf den Grundstücken eines Dorfs.
	int houses(Var a,Var q)
	{
		Var ch=app.stage.land_.live[0];
		int n=0;
		foreach(Var i in Iter(SimBook.DISTRICTS.size())){
			foreach(Var h in Iter(ch["houses"]))if(h[0].distance_to(SimChart.district_site(a,i,q))<0.2&&T(h[1].visible))n++;
		}
		return n;
	}

	// Gebaute Stufen eines Dorfs, ohne die einfachen Modelle für die Ferne.
	int works(Var q)
	{
		int n=0;
		foreach(Var node in Iter(app.stage.land_.live[0]["villages"][q][1].get_children()))if(T(str(node.name_).begins_with("Works"))&&!T(str(node.name_).contains("_")))n++;
		return n;
	}

	// Blick von oben auf die ganze Stadt.
	async System.Threading.Tasks.Task above(string label,Var a,Var target,double height,double back)
	{
		Var shown=app.layer.visible;
		{Var t=app.layer;t.visible=false;}
		app.set_process(false);
		Var eye=SimBook.vec(target,0.0)+Vec3(0.0,height,back);
		app.stage.env.cam.look_at_from_position(eye,SimBook.vec(target,2.0),Vector3.UP);
		await step(4);
		await shot(label);
		app.set_process(true);
		{Var t=app.layer;t.visible=shown;}
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-harbour-"+str(Time.get_ticks_usec())+"-";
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
		sea.finish_build(1);
		{Var t=d;t.intro=false;}
		{Var t=d.village_;t[0]=2;t[1]=1;t[5]=1;}
		{Var t=app.options;t.ego=false;}
		cam.zoom=1.73;
		cam.desired_yaw=0.0;
		cam.orbit_pitch=0.35;
		u.p=SimChart.flag_point(a)+Vec2(0,7);
		u.y=w.ground(u.p);
		await step(90);
		client.tale.clear();
		check(houses(a,1)==10&&houses(a,2)==10,"Allein stehen alle Häuser der Stadt");
		{Var t=app.layer;t.visible=false;}
		await shot("alone");
		await above("top_alone",a,a.p-Vec2(0,8),62,58);
		// Drei Mitspieler kommen dazu.
		Var levels=A(A(3,2,1,2,1,3,1,1,0,1),A(1,1,0,1,0,2,0,0,0,0),A(3,3,3,3,3,3,3,3,3,3));
		foreach(Var i in Iter(3)){
			Var v=sea.join(2+i,"gast"+str(i),A("Tom","Mia","Ben")[i],A(2,2,1,1,1+i*2,3,1,1));
			Var levels_i=levels[i];
			{Var t=v.d;t.village_=levels_i.duplicate();t.intro=false;}
			v.p=SimChart.district_door(a,0,v["quarter"]);
			v.y=w.ground(v.p);
		}
		double worst=0;
		for(int i=0;i<120;i++){
			double before=Time.get_ticks_usec().R;
			await step(1);
			if(i>2)worst=System.Math.Max(worst,(Time.get_ticks_usec().R-before)/1000);
		}
		print("     längstes Bild beim Aufbau von drei Dörfern ",worst," ms");
		check(app.net.meta_.size()==4,"Alle vier Spieler sind bekannt");
		foreach(Var i in Iter(3)){
			Var q=sea.players[2+i]["quarter"];
			int built=0,sum=0;
			foreach(Var n in Iter(levels[i])){
				if(n>0)built++;
				sum+=(int)n.I;
			}
			check(houses(a,q)==10-built,"Bauwerke ersetzen genau ihre Häuser",A(q,houses(a,q),built));
			check(works(q)==sum,"Jede Stufe steht da",A(works(q),sum));
		}
		await shot("four");
		await above("top_four",a,a.p-Vec2(0,8),62,58);
		foreach(Var i in Iter(3)){
			Var q=sea.players[2+i]["quarter"];
			await above("top_"+str(i).Str,a,SimChart.quarter_point(a,q),24,24);
		}
		{Var t=app.layer;t.visible=true;}
		await step(20);
		await shot("four_hud");
		foreach(Var i in Iter(3)){
			Var q=sea.players[2+i]["quarter"];
			Var door=SimChart.district_door(a,0,q);
			Var yaw=SimChart.district_yaw(a,0,q);
			u.p=door+Vec2(sin(yaw),cos(yaw))*2.2;
			u.y=w.ground(u.p);
			cam.zoom=1.2;
			cam.orbit_pitch=0.2;
			cam.desired_yaw=-yaw+0.5;
			await step(45);
			await shot("village_"+str(i).Str);
		}
		// Ein Mitspieler baut weiter, ein anderer geht.
		Var mia=sea.players[3];
		Var old=app.stage.land_.live[0]["villages"][mia["quarter"]][1];
		Var kept=app.stage.land_.live[0]["villages"][sea.players[4]["quarter"]][1];
		{Var t=mia.d.village_;t[2]=1;}
		await step(80);
		check(houses(a,mia["quarter"])==5,"Neuer Bau erscheint von selbst",houses(a,mia["quarter"]));
		check(app.stage.land_.live[0]["villages"][sea.players[4]["quarter"]][1]==kept,"Unveränderte Dörfer bleiben stehen");
		Var gone=sea.players[4]["quarter"];
		sea.leave(4);
		await step(80);
		check(houses(a,gone)==10&&works(gone)==0,"Nach dem Abschied stehen dort wieder Häuser");
		// Als Gast auf einem fremden Server: Das eigene Dorf steht nicht am Fahnenmast.
		{Var t=mia;t["quarter"]=0;}
		int mine=5;
		u["quarter"]=mine;
		await step(80);
		check(houses(a,mine)==0,"Der Gast sieht seine Bauplätze",houses(a,mine));
		check(works(0)==6,"Am Fahnenmast steht das Dorf des Gastgebers",works(0));
		int c=0;
		while(c<SimTale.STORY.size()&&SimTale.STORY[c].kind!="build")c++;
		{Var t=d.story_;t.chapter=c;t["count"]=0;}
		{Var t=d.village_;t.fill(0);}
		Var lot=SimChart.district_door(a,SimTale.STORY[c]["of"],mine);
		u.deck=0;
		u.p=lot;
		u.y=w.ground(lot);
		sea.mark(u);
		cam.zoom=1.6;
		cam.orbit_pitch=0.3;
		await step(80);
		client.tale.clear();
		check(!T(UiNavigation.tale(app.net).is_empty())&&UiNavigation.tale(app.net).p==lot,"Der Kompass führt zum eigenen Bauplatz",UiNavigation.tale(app.net));
		check(app.net.view_.focus.size()>0&&app.net.view_.focus[0]=="town","E baut am eigenen Platz",app.net.view_.focus);
		await shot("guest");
		await above("top_guest",a,SimChart.quarter_point(a,mine),24,24);
		// Flagge eines Mitspielers über Port Azura.
		sea.players[2].d.towns.append(3);
		Var port=w.islands[3];
		w.ensure(3);
		u.p=SimChart.flag_point(port)+Vec2(2,9);
		u.y=w.ground(u.p);
		cam.zoom=1.3;
		cam.orbit_pitch=0.12;
		cam.desired_yaw=0.0;
		for(int i=0;i<600&&!(T(app.stage.land_.live.has(3))&&app.stage.land_.live[3].lod==0);i++)await step(1);
		await step(60);
		check(T(app.stage.land_.live[3].has("district")),"Port Azura ist geladen");
		await shot("azura");
		print("HARBOURSHOTS ",(fails==0?"PASS":"FAIL")," ",checks-fails,"/",checks);
		quit(fails);
		return default;
	}
}
}
