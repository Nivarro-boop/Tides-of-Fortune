#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Spieltest mit echten Eingabeereignissen im laufenden Client (Tastatur und Mausbewegung, keine Direktaufrufe): Boot bauen, an Bord gehen, Ego-Perspektive (F5), Blick drehen, über Bord springen, kraulen, per Blick abtauchen und auftauchen, zurückschwimmen, mit E an Bord, Ruder, zurück in die Außenansicht. Misst Bildzeiten, Ruhe der Ego-Kamera beim Schwimmen und den Abstand des Auges zur Welle. Start: python Unity/Tools/Test.py playtest   · Bilder: .work/play_*.png</summary>
public sealed class TestPlaytest : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var app;
	public Var ui;
	public Var errors=A();
	public Var assertions=0;
	public Var age=0.0;
	public Var held=D();
	public Var recording=false;
	// Je Bild (aufgenommen unmittelbar vor dem Zeichnen): Zeit, dt, Kameraposition, Zustand, Auge über Welle, W gedrückt,
	// Unterwasserbild an
	public Var frames=A();
	public Var last_usec=0;
	public Var process_dt=0.0;
	public Var prefix="";

	public TestPlaytest()
	{
		hooks|=Hook.process;
	}
	public static TestPlaytest New()=>new TestPlaytest();

	public override Var _initialize()
	{
		RenderingServer.frame_pre_draw.connect(fn("_record"));
		fn("run").call_deferred();
		return default;
	}

	public Var _record()
	{
		// Bildzeit wie im Spiel (Prozess-Delta), nicht die schwankende Wanduhr beim Zeichnen.
		Var dt=process_dt;
		if(!T(recording)||!T(app)||!T(app.playing)||!T(app.net)||!T(app.net.linked))return default;
		Var cam=app.stage.camera.camera.global_position;
		Var v=app.net.view_;
		Var water=SimSailing.surface(Vec2(cam.x,cam.z),v.age,app.stage.env.calm_);
		frames.append(A(age,dt,cam,v.me_.state_,cam.y-water,held.get(K.KEY_W,false),app.stage.camera.cam_under));
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		process_dt=dt;
		if(age>170){
			print("PLAYTEST TIMEOUT");
			_release_all();
			quit(9);
		}
		if(T(recording)&&T(app)&&T(app.playing)&&T(app.net)&&T(app.net.linked)){
			if(T(OS.has_environment("PLAYTEST_DEBUG"))&&frames.size()%60==0){
				Var u=app.net.sea.players[app.net.who];
				Var s=app.net.sea.fleet[app.net.who];
				print(((Var)("DBG t=%.1f st=%d deck=%d p=%s v=%s in=%s mask=%d wet=%s ship=%s anchor=%s camyaw=%.2f desired=%.2f tilt=%.2f lock=%s want=%s front=%s/%s after=%.2f focused=%s"))%A(age,u.state_,u.deck,u.p,u.v,u.input_,u.mask,u.wet,s.p,s.anchor,app.stage.camera.yaw,app.stage.camera.desired_yaw,app.stage.camera.tilt,app.cam_lock,app.capture_wanted,app.front_.is_open(),app.front_.page,app.time-app.capture_after,app.focused));
			}
		}
		return (Var)false;
	}

	public Var validate(Var ok,Var what)=>validate(ok,what,((Var)""));
	public Var validate(Var ok,Var what,Var info)
	{
		ok=tobool(ok);
		assertions+=1;
		if(!T(ok))errors.append(what);
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+what+"   "+str(info));
		return default;
	}

	public Var delay(Var seconds)=>Co.Run(delay_co(seconds));
	async System.Threading.Tasks.Task<Var> delay_co(Var seconds)
	{
		seconds=tofloat(seconds);
		await Co.Wait(create_timer(seconds).timeout_);
		await Co.Wait(process_frame);
		return default;
	}

	public Var press(Var k)=>press(k,((Var)true));
	public Var press(Var k,Var down)
	{
		down=tobool(down);
		// Hintergrundfenster bekommen beim Wechsel zwischen Tests gelegentlich FOCUS_OUT.
		if(T(down)&&!T(app.focused))app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN);
		Var e=(Var)new InputEventKey();
		e.pressed=down;
		e.keycode=k;
		e.physical_keycode=k;
		Input.parse_input_event(e);
		held[k]=down;
		return default;
	}

	public Var tap(Var k)=>tap(k,((Var)0.06));
	public Var tap(Var k,Var hold)=>Co.Run(tap_co(k,hold));
	async System.Threading.Tasks.Task<Var> tap_co(Var k,Var hold)
	{
		hold=tofloat(hold);
		press(k);
		await Co.Wait(delay(hold));
		press(k,false);
		await Co.Wait(delay(0.12));
		return default;
	}

	public Var _release_all()
	{
		foreach(Var k in Iter(held.keys())){
			if(T(held[k]))press(k,false);
		}
		return default;
	}

	// Relative Mausbewegung wie bei eingefangenem Zeiger. Unskalierte Gerätebewegung.
	public Var look(Var dx,Var dy)=>Co.Run(look_co(dx,dy));
	async System.Threading.Tasks.Task<Var> look_co(Var dx,Var dy)
	{
		dx=tofloat(dx);dy=tofloat(dy);
		if(!T(app.focused))app._notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN);
		Var m=(Var)new InputEventMouseMotion();
		m.relative=Vec2(dx,dy);
		m.screen_relative=m.relative;
		m.position_=Vec2(640,360);
		m.global_position=m.position_;
		Input.parse_input_event(m);
		await Co.Wait(process_frame);
		return default;
	}

	// Kamera per Mausbewegung auf Kurs (und Neigung) drehen.
	public Var face(Var target)=>face(target,NAN);
	public Var face(Var target,Var tilt)=>Co.Run(face_co(target,tilt));
	async System.Threading.Tasks.Task<Var> face_co(Var target,Var tilt)
	{
		target=tofloat(target);tilt=tofloat(tilt);
		Var cam=app.stage.camera;
		for(long _i=0,_ie=60;_i<_ie;_i++){
			Var i=_i;
			Var d=wrapf(target-cam.desired_yaw,-PI,PI);
			Var dt=(T(is_nan(tilt))?((Var)0.0):tilt-cam.tilt);
			if(absf(d)<0.004&&absf(dt)<0.004)break;
			await Co.Wait(look(clampf(d/(cam.MOUSE_RAD*cam.sensitivity),-120,120),clampf(dt/(cam.MOUSE_RAD*cam.sensitivity),-120,120)));
		}
		await Co.Wait(delay(0.3));
		return default;
	}

	public Var click(Var label)=>Co.Run(click_co(label));
	async System.Threading.Tasks.Task<Var> click_co(Var label)
	{
		if(!T(ui.panel_)){
			validate(false,label+" fehlt");
			return default;
		}
		foreach(Var node in Iter(ui.panel_.get_children())){
			if((node.O_ is UiButton)&&node.caption==label){
				Var point=node.get_global_rect().get_center();
				Var motion=(Var)new InputEventMouseMotion();
				motion.position_=point;
				motion.global_position=point;
				root.push_input(motion,true);
				await Co.Wait(process_frame);
				foreach(Var state in Iter(A(true,false))){
					Var @event=(Var)new InputEventMouseButton();
					@event.button_index=K.MOUSE_BUTTON_LEFT;
					@event.pressed=state;
					@event.position_=point;
					@event.global_position=point;
					root.push_input(@event,true);
					await Co.Wait(process_frame);
				}
				await Co.Wait(delay(0.3));
				return default;
			}
		}
		validate(false,label+" nicht gefunden");
		return default;
	}

	public Var shot(Var name)=>Co.Run(shot_co(name));
	async System.Threading.Tasks.Task<Var> shot_co(Var name)
	{
		await Co.Wait(process_frame);
		await Co.Wait(process_frame);
		root.get_texture().get_image().save_png("res://.work/play_"+name+".png");
		print("BILD .work/play_"+name+".png");
		return default;
	}

	public Var me()
	{
		return app.net.view_.me_;
	}

	public Var sim()
	{
		return app.net.sea.players[app.net.who];
	}

	public Var wait_for(Var cond,Var seconds)=>Co.Run(wait_for_co(cond,seconds));
	async System.Threading.Tasks.Task<Var> wait_for_co(Var cond,Var seconds)
	{
		seconds=tofloat(seconds);
		Var until=age+seconds;
		while(age<until){
			if(T(cond.call()))return tobool(true);
			await Co.Wait(process_frame);
		}
		return tobool(cond.call());
	}

	public Var play()=>Co.Run(play_co());
	async System.Threading.Tasks.Task<Var> play_co()
	{
		await Co.Wait(delay(1.0));
		await Co.Wait(click("In See stechen"));
		await Co.Wait(click("Neue Reise beginnen"));
		await Co.Wait(wait_for(Lam(_q0=>app.playing),8.0));
		validate(T(app.playing)&&!T(ui.is_open()),"Spiel läuft");
		if(!T(app.playing))return default;
		Var d=sim().d;
		{Var t1_=d.bag;t1_[0]+=9;}
		{Var t2_=d.bag;t2_[2]+=5;}
		{Var t3_=d.bag;t3_[1]+=2;}
		{Var t4_=d.bag;t4_[9]+=4;}
		for(long _i=0,_ie=4;_i<_ie;_i++){
			Var i=_i;
			await Co.Wait(tap(K.KEY_E));
			await Co.Wait(delay(0.3));
		}
		validate(app.net.d.build_==4,"Boot mit E gebaut");
		if(app.net.d.build_!=SimBook.BUILT)return default;
		await Co.Wait(delay(0.5));
		await Co.Wait(tap(K.KEY_E));
		validate(me().deck==app.net.who,"An Bord mit E");
		if(me().deck!=app.net.who)return default;
		// --- Ego-Perspektive -------------------------------------------------------
		await Co.Wait(tap(K.KEY_F5));
		await Co.Wait(delay(0.3));
		Var body=app.stage.actors.sailors[app.net.who].node_;
		Var head=body.rig.get_bone_pose_scale(2);
		validate(T(app.options.ego)&&T(app.cam_lock)&&T(app.stage.camera.ego)&&T(body.ego)&&head.x<0.01,"F5: Ego-Ansicht, Maus eingefangen, Kopf ausgeblendet",((Var)("Kopfskalierung %s"))%head);
		recording=true;
		Var ship=app.net.sea.fleet[app.net.who];
		Var start_yaw=app.stage.camera.yaw;
		await Co.Wait(face(wrapf(start_yaw+1.2,-PI,PI)));
		await Co.Wait(delay(0.4));
		Var turned=absf(wrapf(app.stage.camera.yaw-start_yaw-1.2,-PI,PI));
		Var body_yaw=absf(wrapf(sim().yaw-app.stage.camera.yaw,-PI,PI));
		validate(turned<0.08&&body_yaw<0.12,"Mausbewegung dreht Blick, Figur folgt dem Blick (Server)",((Var)("Blickfehler %.3f rad, Figur %.3f rad"))%A(turned,body_yaw));
		await Co.Wait(shot("deck"));
		// Über die Seite mit freiem, tiefem Wasser springen: Blick quer zum Schiff, laufen mit Umschalt.
		// Die Seite mit der größten Mindesttiefe gewinnt. Ein fester Grenzwert reicht nicht: das frisch gebaute
		// Boot schwingt am Anker, die freie Seite lag dabei einige Sekunden knapp über -4 m, und der Rückfall
		// auf die andere Seite führte über die Kaimauer an Land.
		Var @out=0.0;
		Var deepest=INF;
		foreach(Var side in Iter(A(PI/2,-PI/2))){
			Var shallowest=-INF;
			foreach(Var r in Iter(A(6.0,14.0,24.0,34.0))){
				Var q=ship.p+SimBook.fwd(ship.yaw+side)*r;
				shallowest=maxf(shallowest,maxf(app.net.world.ground(q),app.net.world.floor_y(q)));
			}
			if(shallowest<deepest){
				deepest=shallowest;
				@out=wrapf(ship.yaw+side,-PI,PI);
			}
		}
		print(((Var)("Sprungseite: Kurs %.2f rad, flachste Stelle %.2f m"))%A(@out,deepest));
		await Co.Wait(face(@out,0.1));
		press(K.KEY_SHIFT);
		press(K.KEY_W);
		Var overboard=await Co.Wait(wait_for(Lam(_q16=>(Var)(me().deck==0)),4.0));
		press(K.KEY_SHIFT,false);
		press(K.KEY_W,false);
		validate(overboard,"Über Bord gesprungen");
		Var swimming=await Co.Wait(wait_for(Lam(_q18=>(Var)(me().state_==5)),4.0));
		validate(swimming,"Im Wasser: schwimmen");
		await Co.Wait(delay(1.4));
		await Co.Wait(shot("surface"));
		// --- Kraulen geradeaus ------------------------------------------------------
		await Co.Wait(face(@out,0.05));
		Var from=frames.size();
		press(K.KEY_W);
		await Co.Wait(delay(3.0));
		Var swim_from=frames.size();
		await Co.Wait(delay(2.0));
		Var swim_to=frames.size();
		await Co.Wait(shot("crawl"));
		press(K.KEY_W,false);
		// --- Per Blick abtauchen und wieder auftauchen ------------------------------
		await Co.Wait(face(app.stage.camera.desired_yaw,0.75));
		press(K.KEY_W);
		Var dived=await Co.Wait(wait_for(Lam(_q23=>(Var)(me().state_==6&&me().y<(-2.5))),5.0));
		validate(dived,"Blick nach unten + W: abgetaucht",((Var)("y %.2f m"))%me().y);
		await Co.Wait(delay(0.6));
		await Co.Wait(shot("under"));
		await Co.Wait(face(app.stage.camera.desired_yaw,-0.7));
		Var surfaced=await Co.Wait(wait_for(Lam(_q25=>(Var)(me().state_==5)),8.0));
		press(K.KEY_W,false);
		validate(surfaced,"Blick nach oben + W: aufgetaucht");
		await Co.Wait(delay(0.8));
		// --- Zurück an Bord ------------------------------------------------------------
		Var reached=false;
		press(K.KEY_W);
		for(long _i2=0,_i2e=120;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var to=ship.p-sim().p;
			await Co.Wait(face(SimBook.heading(to),0.05));
			await Co.Wait(delay(0.15));
			if(app.net.sea.distance_to_deck(sim().p,app.net.who)<1.2){
				reached=true;
				break;
			}
		}
		press(K.KEY_W,false);
		validate(reached,"Zum eigenen Schiff zurückgeschwommen",((Var)("Abstand Bordwand %.2f m"))%app.net.sea.distance_to_deck(sim().p,app.net.who));
		await Co.Wait(tap(K.KEY_E));
		Var aboard=await Co.Wait(wait_for(Lam(_q31=>(Var)(me().deck==app.net.who)),1.5));
		validate(aboard,"Mit E aus dem Wasser an Bord");
		await Co.Wait(tap(K.KEY_F));
		await Co.Wait(delay(0.6));
		validate(me().helm_,"Ruder übernommen (Ego)");
		await Co.Wait(shot("helm"));
		recording=false;
		await Co.Wait(tap(K.KEY_F5));
		await Co.Wait(delay(0.4));
		head=body.rig.get_bone_pose_scale(2);
		validate(!T(app.options.ego)&&!T(body.ego)&&head.x>0.9,"F5: zurück in die Außenansicht, Kopf sichtbar",((Var)("Kopfskalierung %s"))%head);
		await Co.Wait(shot("third"));
		await Co.Wait(tap(K.KEY_F));
		report(from,swim_from,swim_to);
		return default;
	}

	// Auswertung der Bildfolge.
	public Var report(Var from,Var swim_from,Var swim_to)
	{
		from=toint(from);swim_from=toint(swim_from);swim_to=toint(swim_to);
		Var times=A();
		foreach(Var f in Iter(frames))times.append(f[1]*1000.0);
		times.sort();
		Var mean=0.0;
		foreach(Var t in Iter(times))mean+=t;
		mean/=maxf(1,times.size());
		Var p95=(times.size()>0?times[toint(times.size()*0.95)]:((Var)0.0));
		print(((Var)("Bildzeiten: %d Bilder, Mittel %.1f ms, 95 %% unter %.1f ms, max %.1f ms"))%A(times.size(),mean,p95,(times.size()>0?times.back():((Var)0.0))));
		validate(p95<50.0,"Bildzeit 95 % unter 50 ms",((Var)("%.1f ms"))%p95);
		// Kameraruhe beim Kraulen: Geschwindigkeit des Auges von Bild zu Bild (waagerecht).
		Var speeds=A();
		Var still=0;
		for(long _i=L(swim_from+1),_ie=L(swim_to);_i<_ie;_i++){
			Var i=_i;
			Var a=frames[i-1];
			Var b=frames[i];
			if(b[3]!=5||!T(b[5]))continue;
			Var step=Vec2(b[2].x-a[2].x,b[2].z-a[2].z).length();
			if(step<0.0005)still+=1;
			speeds.append(step/maxf(b[1],0.0001));
		}
		Var avg=0.0;
		foreach(Var s in Iter(speeds))avg+=s;
		avg/=maxf(1,speeds.size());
		Var spread=0.0;
		foreach(Var s2 in Iter(speeds))spread+=(s2-avg)*(s2-avg);
		spread=sqrt(spread/maxf(1,speeds.size()))/maxf(avg,0.001);
		print(((Var)("Ego-Kraulen: %d Bilder, Augengeschwindigkeit %.2f m/s, Schwankung %.0f %%, Bilder ohne Bewegung %d"))%A(speeds.size(),avg,spread*100,still));
		validate(speeds.size()>30&&avg>3.0&&avg<4.6,"Ego-Kraulen: Reisetempo",((Var)("%.2f m/s"))%avg);
		validate(spread<0.2&&still==0,"Ego-Kraulen: Kamera läuft gleichmäßig",((Var)("Schwankung %.0f %%, Standbilder %d"))%A(spread*100,still));
		// Auge zur Welle: an der Oberfläche darüber, getaucht darunter. Nach einem Wechsel 0,4 s Übergang.
		Var low=INF;
		Var high=-INF;
		Var changed=-9.0;
		Var line=0.0;
		Var wrong=0;
		for(long _i2=L(from),_i2e=L(frames.size());_i2<_i2e;_i2++){
			Var i2=_i2;
			Var f2=frames[i2];
			if(i2>from&&((Var)((f2[3]==5)))!=(frames[i2-1][3]==5)&&In(f2[3],A(5,6))&&In(frames[i2-1][3],A(5,6)))changed=f2[0];
			if(f2[6]!=((Var)((f2[4]<0.0)))){
				wrong+=1;
				print(((Var)("  Unterwasserbild falsch: t=%.2f Zustand %d Auge %.3f m zur Welle, Unterwasser=%s"))%A(f2[0],f2[3],f2[4],f2[6]));
			}
			if(In(f2[3],A(5,6))&&absf(f2[4])<0.1)line+=f2[1];
			if(f2[0]-changed<0.4)continue;
			if(f2[3]==5)low=minf(low,f2[4]);
			if(f2[3]==6)high=maxf(high,f2[4]);
		}
		validate(T(is_finite(low))&&T(is_finite(high))&&low>0.1&&high<(-0.2),"Auge über der Welle beim Schwimmen, darunter beim Tauchen",((Var)("niedrigstes Auge %.2f m über, höchstes %.2f m unter Wasser"))%A(low,-high));
		validate(wrong==0&&line<0.3,"Unterwasserbild passt zur Augenhöhe, kurzer Übergang an der Wasserlinie",((Var)("falsch %d Bilder, an der Wasserlinie %.2f s"))%A(wrong,line));
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		prefix="qa-playtest-"+str(Time.get_ticks_usec())+"-";
		app.qa=prefix;
		root.add_child(app);
		ui=app.front_;
		await Co.Wait(play());
		_release_all();
		print("PLAYTEST ",(T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL"))," checks=",assertions," errors=",errors);
		await Co.Wait(app.quit_game());
		quit(errors.size());
		return default;
	}

	// Erst nach dem Beenden (der Client ist dann schon freigegeben): quit_game schreibt den Spielstand noch einmal.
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
