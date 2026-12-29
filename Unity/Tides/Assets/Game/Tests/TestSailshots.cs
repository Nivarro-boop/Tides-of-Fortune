#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Sichtprüfung Segeln (Fenstertest mit dem echten Client): Schoner bei Halbwind, am Wind und vor dem Wind, Ansicht von Lee und Luv, Bug mit Gischt, Kraftpfeile (F7) und erweiterte Instrumente (F6). Prüft nebenbei die Zahlen hinter den Bildern: Segel stehen nach Lee, Wimpel zeigt mit dem scheinbaren Wind, Druck in allen Segeln bei Halbwind, Kraftpfeile vorhanden. Bilder: .work/sail_*.png</summary>
public sealed class TestSailshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var age=0.0;
	public Var prefix="";
	public Var errors=A();
	public Var checks=0;
	public Var ship;
	public Var target=0.0;
	public Var bow_cam=0.0;

	public TestSailshots()
	{
		hooks|=Hook.process;
		hooks|=Hook.physics_process;
	}
	public static TestSailshots New()=>new TestSailshots();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>150){
			print("SAILSHOTS FAIL Zeitüberschreitung");
			quit(9);
		}
		return (Var)false;
	}

	public override Var _physics_process(Var _dt)
	{
		// Kurs halten: Bilder sollen einen bestimmten Windwinkel zeigen, nicht das Steuern prüfen.
		if(ship!=Nil){
			ship.yaw=lerp_angle(ship.yaw,target,0.2);
			{Var t1_=ship.body;t1_.omega=0.0;}
		}
		return (Var)false;
	}

	// Nahaufnahme Bug (Gischt): Kamera knapp über dem Wasser auf der Leeseite, unmittelbar vor dem Zeichnen gesetzt.
	public Var _pre_draw()
	{
		if(bow_cam==0.0||ship==Nil)return default;
		Var item=app.stage.actors.ships.get(ship.id,D());
		if(T(item.is_empty()))return default;
		Var basis=Frame3(Vector3.UP,item.node_.rotation.y);
		Var origin=item.node_.global_position*Vec3(1,0,1);
		Var length=SimBook.LENGTH[2];
		Var eye=origin+basis*Vec3(bow_cam*6.5,1.5,-length*0.66);
		// Direkt an den RenderingServer: eine Knotenänderung käme erst im nächsten Bild an.
		Var view_=Xform(Frame3(),eye).looking_at(origin+basis*Vec3(0,0.7,-length*0.3),Vector3.UP);
		RenderingServer.camera_set_transform(app.stage.camera.camera.get_camera_rid(),view_);
		return default;
	}

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		checks+=1;
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+name+"   "+str(info));
		if(!T(ok))errors.append(name);
		return default;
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
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/sail_"+which+".png"));
		Var r=ship.body;
		Var apparent=r.air-r.vel;
		print(((Var)("BILD sail_%s · Fahrt %.1f kn · wahrer Wind %.0f° · scheinbar %.0f° %.1f kn · Druck %s"))%A(which,r.vel.length()/SimSailing.KN,rad_to_deg(absf(angle_difference(ship.yaw,SimSailing.source(r.air-r.current)))),rad_to_deg(absf(angle_difference(ship.yaw,SimSailing.source(apparent)))),apparent.length()/SimSailing.KN,str(r.pressure)));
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
				Var s=q+Vector2.RIGHT.rotated(k*TAU/8.0)*90.0;
				if(sea.world.at(s)!=(-1)||T(sea.world.safe(s)))clear=false;
			}
			if(T(clear)&&sea.world.at(q)==(-1))return q;
		}
		return Vec2(600,600);
	}

	// Kurs zum wahren Wind setzen (Grad, + = Wind von Steuerbord) und Fahrt aufnehmen lassen.
	public Var course(Var angle,Var wait)=>Co.Run(course_co(angle,wait));
	async System.Threading.Tasks.Task<Var> course_co(Var angle,Var wait)
	{
		angle=tofloat(angle);wait=toint(wait);
		Var r=ship.body;
		Var wind=r.air-r.current;
		target=wrapf(SimSailing.source(wind)-deg_to_rad(angle),-PI,PI);
		ship.yaw=target;
		r.vel=SimBook.fwd(target)*r.vel.length();
		await Co.Wait(frames(wait));
		return default;
	}

	// Kamera: Blickrichtung relativ zur Leeseite (0 = von Lee nach Luv schauen), Drehung in Richtung Bug positiv.
	public Var view(Var offset,Var zoom)=>view(offset,zoom,((Var)0.07));
	public Var view(Var offset,Var zoom,Var tilt)
	{
		offset=tofloat(offset);zoom=tofloat(zoom);tilt=tofloat(tilt);
		Var cam=app.stage.camera;
		Var a=((ship.body.air-ship.body.vel)).rotated(-ship.yaw);
		Var lee=Vec2(signf(a.x),0).rotated(ship.yaw);
		cam.desired_yaw=wrapf(SimBook.heading(-lee)+offset*signf(a.x),-PI,PI);
		cam.zoom=zoom;
		cam.tilt=tilt;
		cam.manual=60.0;
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		prefix="qa-sailshots-"+str(Time.get_ticks_usec())+"-";
		app.qa=prefix;
		root.add_child(app);
		RenderingServer.frame_pre_draw.connect(fn("_pre_draw"));
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var id=app.net.who;
		sea.finish_build(id);
		Var u=sea.players[id];
		{Var t2_=u.d;t2_.hull_=2;}
		{Var t3_=u.d;t3_.hp=SimBook.max_hp(u.d);}
		sea.mark(u);
		sea.next_weather=sea.age+9999.0;
		sea.weather=1;
		sea.clock=600.0;
		await Co.Wait(frames(10));
		ship=sea.fleet[id];
		ship.p=open_sea(sea);
		ship.anchor=false;
		sea.board(u,id);
		u.safe_until=sea.age+9999.0;
		await Co.Wait(frames(20));
		sea.take_helm(u);
		Var r=ship.body;
		r.auto=true;
		r.group=4;
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			{Var t4_=r.orders;t4_[j]=1.0;}
		}
		ship.sail_=3;
		r.vel=SimBook.fwd(ship.yaw)*3.0;
		await Co.Wait(course(95,360));
		// Scheinbarer Wind im Schiffsrahmen (x quer, y achteraus): er strömt nach Lee (Vorzeichen von x).
		Var apparent=((r.air-r.vel)).rotated(-ship.yaw);
		Var lee=signf(apparent.x);
		check("Halbwind: Fahrt aufgenommen",r.vel.length()/SimSailing.KN>4.0,((Var)("%.1f kn"))%(r.vel.length()/SimSailing.KN));
		Var filled=0;
		for(long _j2=0,_j2e=4;_j2<_j2e;_j2++){
			Var j2=_j2;
			// Vorzeichen des Drucks = Seite der Wölbung, muss zur Seite des Baums passen.
			if(r.area_[j2]>0.05&&r.pressure[j2]*signf(r.trim[j2])>0.1)filled+=1;
		}
		check("Halbwind: alle gesetzten Segel ziehen",filled==4,((Var)("Druck %s"))%str(r.pressure));
		Var leeward=0;
		for(long _j3=0,_j3e=4;_j3<_j3e;_j3++){
			Var j3=_j3;
			if(signf(sin(r.trim[j3]))==lee||absf(sin(r.trim[j3]))<0.05)leeward+=1;
		}
		check("Halbwind: Bäume und Rahen stehen nach Lee",leeward==4,((Var)("Trimm %s, Lee %+.0f"))%A(str(r.trim),lee));
		Var item=app.stage.actors.ships.get(id,D());
		Var turn=(T(item.has("flag"))?item.flag.get_shader_parameter("turn"):NAN);
		check("Wimpel folgt dem scheinbaren Wind",absf(angle_difference(turn-0.513,atan2(apparent.x,apparent.y)))<0.05,((Var)("Wimpel %.2f rad, Wind %.2f rad"))%A(turn-0.513,atan2(apparent.x,apparent.y)));
		view(-0.35,0.55);
		await Co.Wait(frames(50));
		await Co.Wait(capture("beam_lee"));
		view(PI+0.35,0.55);
		await Co.Wait(frames(50));
		await Co.Wait(capture("beam_luv"));
		bow_cam=lee;
		await Co.Wait(frames(20));
		await Co.Wait(capture("bow_spray"));
		bow_cam=0.0;
		await Co.Wait(frames(10));
		app.forces=true;
		r.show_forces=true;
		view(-0.5,0.7,0.2);
		await Co.Wait(frames(30));
		check("Kraftpfeile (F7) vorhanden",r.arrows.size()>=5,((Var)("%d Pfeile"))%r.arrows.size());
		await Co.Wait(capture("forces"));
		app.forces=false;
		r.show_forces=false;
		Var before=app.options.instruments;
		{Var t5_=app.options;t5_.instruments=true;}
		await Co.Wait(frames(10));
		await Co.Wait(capture("instruments"));
		{Var t6_=app.options;t6_.instruments=before;}
		await Co.Wait(course(48,360));
		view(-0.35,0.6);
		await Co.Wait(frames(40));
		await Co.Wait(capture("close_hauled"));
		await Co.Wait(course(168,420));
		view(-1.0,0.6);
		await Co.Wait(frames(40));
		check("Vor dem Wind: Fahrt",r.vel.length()/SimSailing.KN>2.5,((Var)("%.1f kn"))%(r.vel.length()/SimSailing.KN));
		await Co.Wait(capture("running"));
		// Storm: long swell, own ship and a foreign one ride on it, bow throws water.
		sea.weather=3;
		r.swell=2.1;
		var foe=sea._spawn(1,ship.p+SimBook.fwd(ship.yaw+0.7)*26.0,2,2);
		await Co.Wait(course(60,240));
		foe.p=ship.p+SimBook.fwd(ship.yaw+0.8)*24.0;foe.start_=foe.p;foe.dest=foe.p;foe.speed=0.0;
		view(0.5,0.9,0.05);
		await Co.Wait(frames(60));
		await Co.Wait(capture("storm1"));
		await Co.Wait(frames(50));
		await Co.Wait(capture("storm2"));
		sea.effect("slam",ship.p+SimBook.fwd(ship.yaw)*5.1,1.2,ship.yaw);
		await Co.Wait(frames(8));
		await Co.Wait(capture("storm3"));
		sea.weather=1;
		await Co.Wait(frames(240));
		await Co.Wait(capture("swell"));
		print(((Var)("SAILSHOTS %s checks=%d errors=%s"))%A((T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL")),checks,str(errors)));
		ship=Nil;
		// quit_game first: it waits until audio playback and the stage are released (same order as playtest.cs).
		await Co.Wait(app.quit_game());
		quit(errors.size());
		return default;
	}

	// Erst nach dem Beenden (quit_game schreibt den Spielstand noch einmal): eigene Testspielstände löschen.
	public override Var _finalize()
	{
		if(T(prefix.is_empty()))return default;
		Var removed=0;
		foreach(Var f in Iter(DirAccess.get_files_at("user://saves"))){
			if(T(f.begins_with(prefix))){
				DirAccess.remove_absolute("user://saves/"+f);
				removed+=1;
			}
		}
		print("Testspielstände entfernt: ",removed);
		return default;
	}
}
}
