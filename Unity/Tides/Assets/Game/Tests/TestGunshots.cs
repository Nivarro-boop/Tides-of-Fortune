#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Sichtprüfung Zielansicht am Geschütz und ruhiger Ego-Gang (Fenstertest mit dem echten Client). Zielansicht: Kamera über dem Rohr nach Backbord, Zielhilfe erfasst einen Korsaren, Salve trifft. Ego-Gang: Auge und Unterarme pendeln beim Gehen kaum vor und zurück (kein DJ-Nicken). Bilder: .work/gun_*.png · Start: python Unity/Tools/Test.py gunshots</summary>
public sealed class TestGunshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var age=0.0;
	public Var prefix="";
	public Var errors=A();
	public Var checks=0;
	public Var held=D();
	public Var hold_ship=Nil;
	public Var hold_yaw=0.0;
	public Var foe=Nil;
	public Var foe_at;

	public TestGunshots()
	{
		hooks|=Hook.process;
		hooks|=Hook.physics_process;
		foe_at=Vector2.ZERO;
	}
	public static TestGunshots New()=>new TestGunshots();

	// Bildaufbau festhalten: Schiff schwoit nicht am Anker, der Korsar liegt still querab.
	public override Var _physics_process(Var _dt)
	{
		if(hold_ship!=Nil){
			hold_ship.yaw=hold_yaw;
			{Var t1_=hold_ship.body;t1_.omega=0.0;}
			{Var t2_=hold_ship.body;t2_.vel=Vector2.ZERO;}
		}
		if(foe!=Nil){
			foe.p=foe_at;
			foe.speed=0.0;
			foe.yaw=hold_yaw;
		}
		return (Var)false;
	}

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>150){
			print("GUNSHOTS FAIL Zeitüberschreitung");
			quit(9);
		}
		return (Var)false;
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

	public Var delay(Var seconds)=>Co.Run(delay_co(seconds));
	async System.Threading.Tasks.Task<Var> delay_co(Var seconds)
	{
		seconds=tofloat(seconds);
		Var until=age+seconds;
		while(age<until)await Co.Wait(process_frame);
		return default;
	}

	public Var press(Var k)=>press(k,((Var)true));
	public Var press(Var k,Var down)
	{
		down=tobool(down);
		if(T(down)&&!T(app.focused))app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN);
		Var e=(Var)new InputEventKey();
		e.pressed=down;
		e.keycode=k;
		e.physical_keycode=k;
		Input.parse_input_event(e);
		held[k]=down;
		return default;
	}

	public Var capture(Var which)=>Co.Run(capture_co(which));
	async System.Threading.Tasks.Task<Var> capture_co(Var which)
	{
		app.toast.clear();
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/gun_"+which+".png"));
		print("BILD gun_",which);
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

	// Ego-Gang über n Bilder: Spanne des Auges entlang der Blickrichtung (relativ zum Körper) und der Unterarme.
	public Var walk_sway(Var seconds)=>Co.Run(walk_sway_co(seconds));
	async System.Threading.Tasks.Task<Var> walk_sway_co(Var seconds)
	{
		seconds=tofloat(seconds);
		Var stage=app.stage;
		Var me_id=app.net.who;
		Var eye_min=INF;
		Var eye_max=-INF;
		Var arm_min=INF;
		Var arm_max=-INF;
		Var until=age+seconds;
		Var settle=age+0.6;
		while(age<until){
			await Co.Wait(process_frame);
			if(age<settle||!T(stage.actors.sailors.has(me_id)))continue;
			Var body=stage.actors.sailors[me_id].node_;
			Var cam=stage.camera.camera;
			Var ahead=-cam.global_transform.basis.z;
			ahead.y=0.0;
			ahead=ahead.normalized();
			Var rel=((cam.global_position-body.global_position)).dot(ahead);
			eye_min=minf(eye_min,rel);
			eye_max=maxf(eye_max,rel);
			if(T(stage.hands)){
				foreach(Var arm in Iter(stage.hands.arms)){
					Var z=((arm.O_ is Node3D)?arm.position_.z:((Var)0.0));
					arm_min=minf(arm_min,z);
					arm_max=maxf(arm_max,z);
				}
			}
		}
		return A(eye_max-eye_min,(arm_max>arm_min?arm_max-arm_min:((Var)0.0)));
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		prefix="qa-gunshots-"+str(Time.get_ticks_usec())+"-";
		app.qa=prefix;
		root.add_child(app);
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		Var sea=app.net.sea;
		Var id=app.net.who;
		sea.finish_build(id);
		Var u=sea.players[id];
		{Var t3_=u.d;t3_.hull_=2;}
		{Var t4_=u.d;t4_.hp=SimBook.max_hp(u.d);}
		sea.mark(u);
		sea.next_weather=sea.age+9999.0;
		sea.weather=1;
		sea.clock=600.0;
		await Co.Wait(frames(10));
		// --- Ego-Gang an Land: Auge und Arme ruhig ---------------------------------------------------
		{Var t5_=app.options;t5_.ego=true;}
		{Var t6_=app.stage.camera;t6_.tilt=0.065;}
		await Co.Wait(frames(20));
		Var start=u.p;
		press(K.KEY_W);
		Var sway=await Co.Wait(walk_sway(2.4));
		press(K.KEY_W,false);
		check("Ego-Gang: Figur läuft",u.p.distance_to(start)>2.0,((Var)("%.1f m"))%u.p.distance_to(start));
		check("Ego-Gang: Auge pendelt nicht vor und zurück",sway[0]<0.035,((Var)("Spanne %.3f m"))%sway[0]);
		check("Ego-Gang: Unterarme pendeln nur leicht",sway[1]<0.03,((Var)("Spanne %.3f m"))%sway[1]);
		await Co.Wait(capture("ego_walk"));
		{Var t7_=app.options;t7_.ego=false;}
		await Co.Wait(frames(10));
		// --- Zielansicht am Geschütz --------------------------------------------------------------
		Var ship=sea.fleet[id];
		ship.p=open_sea(sea);
		ship.yaw=0.0;
		ship.anchor=false;
		ship.sail_=0;
		{Var t8_=ship.body;t8_.vel=Vector2.ZERO;}
		sea.board(u,id);
		u.safe_until=sea.age+9999.0;
		await Co.Wait(frames(30));
		hold_ship=ship;
		hold_yaw=0.0;
		foe_at=ship.p+Vec2(-50,4);
		foe=sea._spawn(1,foe_at,-1,2);
		foe.delay_=99.0;
		sea.man_gun(u,1);
		await Co.Wait(frames(40));
		Var cam=app.stage.camera;
		check("Zielansicht aktiv",T(cam.gunnery)&&app.net.view_.me_.get("gun",0)==1,((Var)("gunnery=%s gun=%s"))%A(cam.gunnery,app.net.view_.me_.get("gun",0)));
		check("Blick nach Backbord",absf(angle_difference(cam.yaw,ship.yaw-PI/2))<0.9,((Var)("%.2f rad"))%cam.yaw);
		check("Flugbahn sichtbar",app.stage.aim_mesh!=Nil&&T(app.stage.aim_mesh.visible));
		check("Freies Sichtfeld am Geschütz",((app.stage.actors.sailors[id].node_).mesh_instance).cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY);
		await Co.Wait(capture("aim"));
		for(long _j=0,_je=30;_j<_je;_j++){
			Var j=_j;
			cam.desired_yaw=SimBook.heading(ship.p.direction_to(foe.p));
			cam.elevation=SimBook.gun_elevation(SimBook.gun_muzzle(2,0,ship.p,ship.yaw).distance_to(foe.p)/SimBook.BALL_SPEED);
			await Co.Wait(process_frame);
		}
		check("Zielhilfe erfasst den Korsaren",cam.lock_!=Vector2.INF,((Var)("Abstand %.1f m"))%ship.p.distance_to(foe.p));
		check("Netz trägt die Rohrerhöhung",absf(u.elev-cam.elevation)<0.02,((Var)("Server %.2f, Kamera %.2f"))%A(u.elev,cam.elevation));
		await Co.Wait(capture("lock"));
		app.photo=true;
		await Co.Wait(frames(4));
		check("Fotomodus ohne Zielhilfe",!T(app.stage.aim_mesh.visible)&&!T(app.hud.visible));
		app.photo=false;
		await Co.Wait(frames(4));
		check("Flugbahn nach dem Foto wieder sichtbar",app.stage.aim_mesh.visible);
		Var life=foe.life;
		ship.reload=A(0.0,0.0);
		u.shot_=0.0;
		sea.fire(u);
		await Co.Wait(frames(6));
		await Co.Wait(capture("fire"));
		await Co.Wait(delay(2.2));
		check("Salve trifft",foe.life<life,((Var)("Leben %d von %d"))%A(foe.life,life));
		await Co.Wait(capture("after"));
		foe=Nil;
		// Laufen verlässt das Geschütz, die normale Kamera kehrt zurück.
		press(K.KEY_D);
		await Co.Wait(delay(0.4));
		press(K.KEY_D,false);
		await Co.Wait(frames(10));
		check("Laufen verlässt das Geschütz",u.gun==0&&!T(cam.gunnery),((Var)("gun=%d"))%u.gun);
		check("Eigene Figur wieder sichtbar",((app.stage.actors.sailors[id].node_).mesh_instance).cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_ON);
		// --- Entern: Seilschwung, Enterleinen, Deckmannschaft, weiße Flagge --------------------------------
		Var prize=sea._spawn(1,ship.p+Vec2(-7.5,0.5),-1,3);
		prize.yaw=0.0;
		prize.delay_=99.0;
		prize.life=roundi(prize.max_life*0.5);
		foe=prize;
		foe_at=prize.p;
		sea.leave_gun(u);
		await Co.Wait(frames(10));
		cam.desired_yaw=-PI/2-0.35;
		cam.manual=60.0;
		sea.command(id,"grapple");
		await Co.Wait(delay(0.32));
		await Co.Wait(capture("swing"));
		await Co.Wait(delay(1.2));
		check("An Deck des Gegners",u.deck==prize.id,((Var)("deck=%d"))%u.deck);
		check("Deckmannschaft steht",T(prize.has("crew"))&&sea.crew_alive(prize)>=3,((Var)("%d"))%sea.crew_alive(prize));
		Var hands=app.stage.actors.enemies.get(prize.id,D()).get("hands",A());
		check("Matrosen sichtbar",hands.filter(Lam(_q12=>{Var h=Arg(_q12,0);return h.node_.visible;})).size()>=3,((Var)("%d"))%hands.size());
		check("Enterleinen gespannt",app.stage.actors.rope_mesh!=Nil&&T(app.stage.actors.rope_mesh.visible));
		await Co.Wait(capture("deck"));
		foreach(Var _h2 in Iter(prize.crew_)){
			Var h2=_h2;
			h2.hp=0;
		}
		prize.life=roundi(prize.max_life*0.3);
		sea.surrender(prize);
		await Co.Wait(delay(0.6));
		check("Flagge gestrichen",prize.get("struck",false));
		Var white=app.stage.actors.enemies.get(prize.id,D()).get("white",Nil);
		check("Weiße Flagge sichtbar",white!=Nil&&T(white.visible));
		await Co.Wait(capture("struck"));
		foe=Nil;
		hold_ship=Nil;
		print(((Var)("GUNSHOTS %s checks=%d errors=%s"))%A((T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL")),checks,str(errors)));
		await Co.Wait(app.quit_game());
		quit(errors.size());
		return default;
	}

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
