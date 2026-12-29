#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestInputs : SceneTree
{
	public Var app;
	public Var ui;
	public Var errors=A();
	public Var assertions=0;
	public Var prefix="";
	public Var age=0.0;

	public TestInputs()
	{
		hooks|=Hook.process;
	}
	public static TestInputs New()=>new TestInputs();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>60)quit(3);
		return (Var)false;
	}

	public Var validate(Var ok,Var what)
	{
		ok=tobool(ok);
		assertions+=1;
		if(!T(ok)){
			errors.append(what);
			print("FAIL ",what," page=",ui.page," tab=",ui.tab);
		}
		else {print("OK ",what);}
		return default;
	}

	public Var delay(Var seconds)=>Co.Run(delay_co(seconds));
	async System.Threading.Tasks.Task<Var> delay_co(Var seconds)
	{
		seconds=tofloat(seconds);
		await Co.Wait(create_timer(seconds).timeout_);
		await Co.Wait(process_frame);
		await Co.Wait(process_frame);
		return default;
	}

	public Var key(Var k)=>key(k,((Var)0.045));
	public Var key(Var k,Var hold)=>Co.Run(key_co(k,hold));
	async System.Threading.Tasks.Task<Var> key_co(Var k,Var hold)
	{
		hold=tofloat(hold);
		foreach(Var down in Iter(A(true,false))){
			Var e=(Var)new InputEventKey();
			e.pressed=down;
			e.keycode=k;
			e.physical_keycode=k;
			Input.parse_input_event(e);
			await Co.Wait(delay((T(down)?hold:((Var)0.1))));
		}
		return default;
	}

	public Var mouse(Var point)=>Co.Run(mouse_co(point));
	async System.Threading.Tasks.Task<Var> mouse_co(Var point)
	{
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
			root.push_input(motion,true);
			root.push_input(@event,true);
			await Co.Wait(process_frame);
		}
		await Co.Wait(delay(0.24));
		return default;
	}

	public Var click(Var label)=>Co.Run(click_co(label));
	async System.Threading.Tasks.Task<Var> click_co(Var label)
	{
		if(!T(ui.panel_)){
			validate(false,label+" page absent");
			return default;
		}
		foreach(Var node in Iter(ui.panel_.get_children())){
			if((node.O_ is UiButton)&&node.caption==label){
				validate(!T(node.disabled),"Ready "+label);
				Var bounds=node.get_global_rect();
				await Co.Wait(mouse(bounds.get_center()));
				if(In(label,A("Spiel speichern","Reise beenden","Bestätigen"))){
					print(" CLICK ",label," bounds=",bounds," modal=",ui.modal," page=",ui.page," changes=",ui.changes," gold=",(T(app.playing)?app.net.d.gold:((Var)0))," hovered=",root.gui_get_hovered_control());
					await Co.Wait(RenderingServer.frame_post_draw);
					root.get_texture().get_image().save_png(ProjectSettings.globalize_path("res://.work/click"+str(assertions)+".png"));
				}
				return default;
			}
		}
		validate(false,"Missing "+label);
		return default;
	}

	public Var _screenshot_files()
	{
		Var d=DirAccess.open("user://screenshots/");
		if(d==Nil)return A();
		Var @out=A();
		d.list_dir_begin();
		Var f=d.get_next();
		while(f!=""){
			if(!T(prefix.is_empty())&&T(f.begins_with(prefix)))@out.append(f);
			f=d.get_next();
		}
		d.list_dir_end();
		return @out;
	}

	public Var game()=>Co.Run(game_co());
	async System.Threading.Tasks.Task<Var> game_co()
	{
		await Co.Wait(delay(1.05));
		await Co.Wait(click("Pirat gestalten"));
		validate(ui.page=="editor","Open pirate");
		await Co.Wait(click("Zufälliges Aussehen"));
		Var selected=ui.appearance.duplicate();
		await Co.Wait(click("Übernehmen"));
		validate(app.options.look_==selected&&ui.page=="main","Character saved");
		await Co.Wait(delay(0.4));
		await Co.Wait(click("In See stechen"));
		await Co.Wait(click("Klassisch"));
		validate(!T(app.options.relaxed),"Klassisches Abenteuer wählbar");
		await Co.Wait(click("Entspannt"));
		validate(app.options.relaxed,"Entspanntes Abenteuer wählbar");
		await Co.Wait(click("Neue Reise beginnen"));
		await Co.Wait(delay(1.7));
		validate(T(app.playing)&&!T(ui.is_open()),"Game lives");
		if(!T(app.playing))return default;
		await Co.Wait(key(K.KEY_I));
		await Co.Wait(delay(0.21));
		validate(ui.page=="inventory","Inventory hotkey");
		await Co.Wait(click("Handwerk"));
		Var old=app.net.d.bag[0];
		await Co.Wait(click("Herstellen"));
		validate(app.net.d.bag[9]==4&&app.net.d.bag[0]==old-3,"Recipe consumed");
		await Co.Wait(click("Markt"));
		validate(ui.tab==3&&ui.page=="inventory","Market tab");
		Var before=app.net.d.gold;
		Var price=app.net.info.prices_[0][0];
		await Co.Wait(click(((Var)("Kaufen    %d G"))%price));
		validate(app.net.d.hold_[0]==1&&app.net.d.gold==before-price,"Paid from wallet");
		await Co.Wait(click("Laderaum"));
		await Co.Wait(click("In den Rucksack"));
		validate(app.net.d.hold_[0]==0&&app.net.d.bag[0]==2,"Cargo transfer");
		await Co.Wait(click("Schiff"));
		await Co.Wait(click("Gestaltung"));
		validate(ui.page=="ship"&&ui.tab==2,"Ship designer");
		foreach(Var c in Iter(ui.panel_.get_children())){
			if((c.O_ is UiButton)&&c.skin=="color"&&c.tooltip_text=="Lapislazuli"){
				await Co.Wait(mouse(c.get_global_rect().get_center()));
				break;
			}
		}
		validate(app.net.d.style[0]==2,"Ship color");
		await Co.Wait(click("Karte"));
		await Co.Wait(click("Welt"));
		validate(ui.map_zoom==0,"Zoom world");
		Var world_ui=ui.map_area;
		await Co.Wait(mouse(world_ui.get_global_rect().get_center()+Vec2(45,34)));
		await Co.Wait(click("Wegpunkt setzen"));
		validate(!T(app.pin_.is_empty())&&app.pin_.p.length()>18,"Set point on map");
		await Co.Wait(click("Wegpunkt löschen"));
		validate(app.pin_.is_empty(),"Clear point");
		await Co.Wait(click("Insel suchen"));
		validate(T(ui.current_input())&&In("island",((UiShell)ui.O_).text_fields),"Island search receives keyboard focus");
		await Co.Wait(click("Entdeckt"));
		await Co.Wait(click("Sonnenkai"));
		validate(ui.focus==0&&ui.chart_point==app.net.world.dock(0),"Search centers the real berth");
		await Co.Wait(click("Insel suchen"));
		await Co.Wait(click("Häfen"));
		((UiShell)ui.O_).text_fields["island"].text_changed.emit("azura");
		await Co.Wait(delay(0.23));
		validate(((UiShell)ui.O_).text_fields["island"].text=="azura"&&T(ui.current_input()),"Filter preserves query and focus");
		await Co.Wait(click("Port Azura"));
		validate(ui.focus>0&&ui.chart_point==app.net.world.dock(ui.focus),"Found secondary harbor");
		await Co.Wait(click("Wegpunkt setzen"));
		validate(app.pin_.p==ui.chart_point&&app.pin_.id==ui.focus,"Course to selected berth");
		await Co.Wait(click("Wegpunkt löschen"));
		await Co.Wait(click("Insel suchen"));
		((UiShell)ui.O_).text_fields["island"].text_changed.emit("sichel");
		await Co.Wait(delay(0.17));
		await Co.Wait(key(K.KEY_ENTER));
		validate(ui.focus==1&&ui.map_zoom==5&&!T(ui.current_input()),"Enter chooses best island");
		await Co.Wait(click("Insel suchen"));
		await Co.Wait(key(K.KEY_ESCAPE));
		validate(ui.page=="map"&&!T(ui.current_input()),"Escape closes search before chart");
		await Co.Wait(key(K.KEY_ESCAPE));
		await Co.Wait(delay(0.33));
		Var sim=app.net.sea.players[app.net.who].d;
		validate(app.net.d.build_==0&&app.net.view_.focus[0]=="build","Bauplatz am Start");
		{Var t1_=sim.bag;t1_[0]+=9;}
		{Var t2_=sim.bag;t2_[2]+=5;}
		{Var t3_=sim.bag;t3_[1]+=2;}
		{Var t4_=sim.bag;t4_[9]+=4;}
		for(long _i=0,_ie=4;_i<_ie;_i++){
			Var i=_i;
			await Co.Wait(key(K.KEY_E));
			await Co.Wait(delay(0.3));
		}
		validate(app.net.d.build_==4,"Boot mit E gebaut");
		await Co.Wait(delay(0.5));
		await Co.Wait(key(K.KEY_E));
		validate(app.net.view_.me_.deck==1&&!T(app.net.view_.me_.helm_),"Board");
		await Co.Wait(key(K.KEY_F));
		validate(app.net.view_.me_.helm_,"Helm");
		await Co.Wait(key(K.KEY_F2));
		validate(T(app.options["compact_hud"])&&!T(((UiHud)app.hud.O_).mini_layer.visible),"Compact HUD");
		await Co.Wait(key(K.KEY_Z));
		validate(T(((UiHud)app.hud.O_).mini_layer.visible),"Free pointer restores clickable HUD");
		await Co.Wait(key(K.KEY_Z));
		await Co.Wait(key(K.KEY_F2));
		validate(!T(app.options["compact_hud"])&&T(((UiHud)app.hud.O_).mini_layer.visible),"Full HUD");
		// Anker per gehaltener Leertaste (0,7 s Schutz gegen versehentliches Auslösen) lichten.
		await Co.Wait(key(K.KEY_SPACE));
		validate(app.net.view_.ships[1].anchor,"Anchor tap ignored");
		await Co.Wait(key(K.KEY_SPACE,0.9));
		await Co.Wait(delay(2.6));
		validate(!T(app.net.view_.ships[1].anchor),"Anchor lifted");
		await Co.Wait(key(K.KEY_W,1.35));
		validate(app.net.view_.ships[1].sail_==3,"Full speed");
		await Co.Wait(key(K.KEY_SPACE,1.8));
		validate(app.net.view_.ships[1].sail_==0&&(T(app.net.view_.ships[1].anchor)||app.net.view_.ships[1].winch>0),"Anchor");
		await Co.Wait(key(K.KEY_F));
		await Co.Wait(delay(0.15));
		Var p=app.net.view_.me_.p;
		await Co.Wait(key(K.KEY_W,0.33));
		validate(app.net.view_.me_.deck==1&&app.net.view_.me_.p.distance_to(p)>0.62,"Walk on deck");
		await Co.Wait(key(K.KEY_SPACE));
		validate(app.net.view_.me_.y>1.3,"Jump");
		await Co.Wait(delay(0.88));
		await Co.Wait(key(K.KEY_ESCAPE));
		await Co.Wait(delay(0.19));
		Var t=app.net.view_.age;
		await Co.Wait(delay(0.2));
		validate(app.net.view_.age==t&&T(app.net.paused),"Pause stops solo simulation");
		Var saved_gold=app.net.d.gold;
		await Co.Wait(click("Spiel speichern"));
		await Co.Wait(click("Reise beenden"));
		await Co.Wait(click("Bestätigen"));
		validate(ui.page=="main"&&!T(app.playing),"Back home");
		await Co.Wait(delay(0.4));
		await Co.Wait(click("Weitersegeln"));
		for(long _i2=0,_i2e=200;_i2<_i2e;_i2++){
			Var i2=_i2;
			if(T(app.playing))break;
			await Co.Wait(process_frame);
		}
		await Co.Wait(delay(0.2));
		if(T(app.playing)){
			validate(saved_gold>=before-price&&app.net.d.gold==saved_gold&&app.net.d.bag[9]==4&&app.net.d.look_==selected,"Resume state");
			validate(app.net.d.style[0]==2&&app.net.view_.me_.deck==app.net.who,"Resume ship");
			await Co.Wait(key(K.KEY_F10));
			validate(!T(app.hud.visible),"F10 Fotomodus HUD ausgeblendet");
			validate(app.toast.list.is_empty(),"F10 alte Hinweise entfernt");
			Var before_burst=_screenshot_files().size();
			app.screenshot();
			app.screenshot();
			await Co.Wait(delay(0.36));
			validate(_screenshot_files().size()==before_burst+2,"Zwei Aufnahmen im selben Frame");
			await Co.Wait(key(K.KEY_F10));
			validate(app.hud.visible,"F10 Fotomodus HUD eingeblendet");
			Var shots_before=_screenshot_files().size();
			await Co.Wait(key(K.KEY_F12));
			await Co.Wait(delay(0.8));
			validate(_screenshot_files().size()>shots_before,"F12 schreibt Screenshot-Datei");
			foreach(Var f in Iter(_screenshot_files())){
				if(T(f.begins_with(app.qa))){
					Var rem=DirAccess.open("user://screenshots/");
					if(T(rem))rem.remove("user://screenshots/"+f);
				}
			}
			app.go_home();
		}
		else {validate(false,"Continue game");}
		await Co.Wait(delay(0.44));
		await Co.Wait(delay(0.4));
		await Co.Wait(click("Reisen verwalten"));
		await Co.Wait(click("Archivieren"));
		await Co.Wait(click("Bestätigen"));
		validate(app.slots()[0].is_empty(),"Archive save");
		await Co.Wait(click("Reise-Archiv"));
		validate(ui.page=="archive","Archiv geöffnet");
		await Co.Wait(click("Auf Platz 01 wiederherstellen"));
		validate(ui.page=="saves"&&app.slots()[0].get("gold",-1)==saved_gold,"Archiv wiederhergestellt");
		await Co.Wait(click("Pirat gestalten"));
		await Co.Wait(click("Verwerfen"));
		validate(ui.page=="saves"&&ui.focus==0,"Zurück zur Reiseauswahl");
		await Co.Wait(click("Weitersegeln"));
		for(int i=0;i<350&&!T(app.playing);i++)await Co.Wait(process_frame);
		validate(T(app.playing)&&app.net.d.gold==saved_gold,"Reise aus dem Archiv fortgesetzt");
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		prefix=((Var)("qa-inputs-%d-%d-"))%A(OS.get_process_id(),Time.get_ticks_usec());
		app.qa=prefix;
		root.add_child(app);
		ui=app.front_;
		await Co.Wait(game());
		print("INPUTS ",(T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL"))," checks=",assertions," errors=",errors);
		app.quit_game(errors.size());
		return default;
	}

	public override Var _finalize()
	{
		if(T(prefix.is_empty()))return default;
		foreach(Var folder in Iter(A("user://saves/","user://saves/archiv/","user://screenshots/"))){
			if(!T(DirAccess.dir_exists_absolute(folder)))continue;
			foreach(Var file in Iter(DirAccess.get_files_at(folder))){
				if(T(file.begins_with(prefix)))DirAccess.remove_absolute(folder+file);
			}
		}
		return default;
	}
}
}
