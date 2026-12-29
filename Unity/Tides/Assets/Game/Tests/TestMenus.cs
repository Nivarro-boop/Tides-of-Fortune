#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestMenus : SceneTree
{
	public static readonly Var Screens=A(A("main",0),A("editor",0),A("saves",0),A("archive",0),A("settings",0),A("settings",1),A("settings",2),A("settings",3),A("settings",4),A("settings",5),A("settings",6),A("help",0),A("help",1),A("help",2),A("help",3),A("help",4),A("credits",0),A("browser",0),A("browser",1),A("exit",0));
	public static readonly Var Books=A(A("inventory",0),A("inventory",1),A("inventory",2),A("inventory",3),A("inventory",4),A("inventory",5),A("ship",0),A("ship",1,5),A("ship",2),A("ship",3),A("ship",4),A("ledger",0),A("ledger",1),A("ledger",2),A("ledger",3),A("quests",0),A("quests",1),A("quests",2),A("quests",3),A("quests",4),A("map",0),A("crew",0),A("crew",1),A("crew",2),A("crew",3),A("crew",4),A("crew",5),A("port",0),A("port",5),A("pause",0));
	public Var app;
	public Var ui;
	public Var names=A();
	public Var slot_prefix="";
	public Var prefix="menu_";
	public Var all=true;
	public Var @checked=0;
	public Var count=0;
	public Var errors=A();
	public Var age=0.0;

	public TestMenus()
	{
		hooks|=Hook.process;
	}
	public static TestMenus New()=>new TestMenus();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(age>120.0){
			print("FAIL timeout ",ui.page);
			quit(3);
		}
		return (Var)false;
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
		if(!T(all)&&!In(which,names))return default;
		await Co.Wait(RenderingServer.frame_post_draw);
		Var image=root.get_texture().get_image();
		Var err=image.save_png(ProjectSettings.globalize_path("res://.work/"+prefix+which+".png"));
		if(err!=K.OK)errors.append("capture failed");
		print("SHOT ",which," at ",age);
		return default;
	}

	public Var check_bounds()
	{
		if(!T(is_instance_valid(ui.panel_)))return default;
		Var bounds=ui.panel_.size_;
		foreach(Var c in Iter(ui.panel_.get_children())){
			if((c.O_ is Label)||(c.O_ is BaseButton)||(c.O_ is LineEdit)){
				if(c.position_.x<(-1)||c.position_.y<(-1)||((c.position_+c.size_)).x>bounds.x+1||((c.position_+c.size_)).y>bounds.y+1){
					errors.append(str(ui.page,"/",ui.tab," out of frame ",c.name_,c.position_,c.size_));
				}
				if((c.O_ is Label)){
					if(c.autowrap_mode==TextServer.AUTOWRAP_OFF){
						Var f=c.get_theme_font("font");
						Var width=f.get_string_size(c.text,0,-1,c.get_theme_font_size("font_size")).x;
						if(width>c.size_.x+1)errors.append(str(ui.page,"/",ui.tab," text wider than box: ",c.text," ",width," > ",c.size_.x));
					}
					else if(c.get_line_count()>c.get_visible_line_count())errors.append(str(ui.page,"/",ui.tab," wrapped text clipped: ",c.text));
				}
				@checked+=1;
			}
		}
		return default;
	}

	public Var show_screen(Var entry)=>Co.Run(show_screen_co(entry));
	async System.Threading.Tasks.Task<Var> show_screen_co(Var entry)
	{
		ui.open(entry[0],entry[1],(entry.size()>2?entry[2]:((Var)(-1))));
		Var desired=entry[0]+str(entry[1]);
		await Co.Wait(frames(4));
		if(T(all)||In(desired,names)){
			while(ui.panel_.modulate.a<0.999)await Co.Wait(process_frame);
			await Co.Wait(frames(4));
		}
		check_bounds();
		await Co.Wait(capture(desired));
		return default;
	}

	public Var toast_text()
	{
		return (!T(app.toast.list.is_empty())?app.toast.list.back()[1]:((Var)""));
	}

	public Var check_forms()=>Co.Run(check_forms_co());
	async System.Threading.Tasks.Task<Var> check_forms_co()
	{
		app.toast.clear();
		ui.open("browser",0);
		await Co.Wait(frames(4));
		{Var t1_=ui.temp;t1_.port="80";}
		ui._join();
		if(T(app.entering)||!T(toast_text().contains("1024")))errors.append("Ungültiger Beitritts-Port nicht abgefangen");
		app.toast.clear();
		{Var t2_=ui.temp;t2_.port="27640";}
		{Var t3_=ui.temp;t3_.server="   ";}
		ui._join();
		if(T(app.entering)||!T(toast_text().contains("Serveradresse")))errors.append("Leere Serveradresse nicht abgefangen");
		app.toast.clear();
		ui.open("browser",1);
		await Co.Wait(frames(4));
		{Var t4_=ui.temp;t4_.port="70000";}
		ui._launch_host();
		if(T(app.entering)||!T(toast_text().contains("1024")))errors.append("Ungültiger Host-Port nicht abgefangen");
		app.toast.clear();
		{Var t5_=ui.temp;t5_.port="27640";}
		{Var t6_=ui.temp;t6_.seed="0";}
		ui._launch_host();
		if(T(app.entering)||!T(toast_text().contains("positive Zahl")))errors.append("Ungültiger Weltenschlüssel nicht abgefangen");
		app.toast.clear();
		ui.open("settings",3);
		await Co.Wait(frames(4));
		Var tutorial=app.options.tutorial_;
		Var volume=app.options.volume;
		ui._setting("tutorial",!T(tutorial));
		ui._setting("volume",(volume!=0.2?((Var)0.2):((Var)0.7)));
		if(app.options.tutorial_==tutorial||T(is_equal_approx(app.options.volume,volume)))errors.append("Einstellungen nicht übernommen");
		ui._setting("tutorial",tutorial);
		ui._setting("volume",volume);
		app.toast.clear();
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		slot_prefix="qa-visual-"+str(OS.get_process_id())+"-"+str(Time.get_ticks_usec())+"-";
		app.qa=slot_prefix;
		{Var t7_=app.options;t7_.fps_limit=144;}
		foreach(Var arg in Iter(OS.get_cmdline_user_args())){
			if(T(arg.begins_with("--only="))){
				all=false;
				names=array_copy(arg.substr(7).split(","));
			}
			if(T(arg.begins_with("--prefix=")))prefix=arg.substr(9);
			if(T(arg.begins_with("--quality="))){{Var t8_=app.options;t8_.quality_=toint(arg.get_slice("=",1));}}
		}
		root.add_child(app);
		ui=app.front_;
		while(!T(app.stage.loaded)||age<0.85)await Co.Wait(process_frame);
		foreach(Var entry in Iter(Screens))await Co.Wait(show_screen(entry));
		await Co.Wait(show_screen(A("settings",4)));
		await Co.Wait(show_screen(A("settings",5)));
		Var normal_prefix=prefix;
		prefix+="installed-";
		{Var t9_=app.updates;t9_.installed=true;}
		{Var t10_=app.updates;t10_.status_="Deine Version ist aktuell.";}
		await Co.Wait(show_screen(A("settings",5)));
		prefix=normal_prefix+"ready-";
		{Var t11_=app.updates;t11_.candidate=D("version","10.12.345");}
		{Var t12_=app.updates;t12_.state_=app.Updates.State.READY;}
		{Var t13_=app.updates;t13_.status_="Version 10.12.345 ist bereit. Sie wird beim Beenden installiert.";}
		await Co.Wait(show_screen(A("main",0)));
		await Co.Wait(show_screen(A("settings",5)));
		app.updates.cancel();
		{Var t14_=app.updates;t14_.installed=false;}
		prefix=normal_prefix;
		for(long _i=1,_ie=L(ui.HELP_TABS.size());_i<_ie;_i++){
			Var i=_i;
			await Co.Wait(show_screen(A("help",i)));
		}
		await Co.Wait(check_forms());
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		await Co.Wait(frames(30));
		await Co.Wait(capture("yard"));
		app.net.sea.finish_build(app.net.who);
		await Co.Wait(frames(55));
		app.toast.clear();
		await Co.Wait(capture("pier"));
		await Co.Wait(show_screen(A("quests",5)));
		await Co.Wait(show_screen(A("quests",6)));
		foreach(Var entry2 in Iter(Books)){
			await Co.Wait(show_screen(entry2));
			if(entry2[0]=="map"){
				ui._zoom_world();
				await Co.Wait(frames(6));
				await Co.Wait(capture("atlas"));
				ui._center_me();
				ui._zoom(2);
				await Co.Wait(frames(6));
				await Co.Wait(capture("harbor"));
			}
		}
		// Neubau auf der Helling mit laufender Bauphase.
		Var me=app.net.sea.players[app.net.who];
		{Var t15_=me.d;t15_.gold+=5000;}
		app.net.sea.command(app.net.who,"order",4);
		{Var t16_=me.d.order;t16_.stage=2;}
		{Var t17_=me.d.order;t17_.yard=D(9,7,1,2);}
		app.net.sea.mark(me);
		await Co.Wait(frames(6));
		ui.open("ship",3);
		await Co.Wait(frames(4));
		while(ui.panel_.modulate.a<0.999)await Co.Wait(process_frame);
		await Co.Wait(frames(4));
		check_bounds();
		await Co.Wait(capture("newbuild"));
		ui.close();
		await Co.Wait(frames(15));
		app.net.@do("helm");
		await Co.Wait(frames(89));
		app.toast.clear();
		await Co.Wait(capture("helm"));
		assert(app.net.view_.me_.helm_);
		app.go_home();
		await Co.Wait(frames(36));
		app.quitting=true;
		app.sound_.finish();
		await Co.Wait(create_timer(0.19).timeout_);
		app.queue_free();
		await Co.Wait(frames(6));
		UiInk.fonts();
		foreach(Var text in Iter(A(UiHud.BOAT_GUIDE_HELM%A("A","D","C","T","F6"),UiHud.BOAT_GUIDE_DECK))){
			Var width=UiInk.TEXT.get_string_size(text,K.HORIZONTAL_ALIGNMENT_LEFT,-1,12).x;
			if(width>UiHud.BOAT_GUIDE_W)errors.append(((Var)("Bootshinweis zu breit: %d > %d"))%A(width,UiHud.BOAT_GUIDE_W));
		}
		if(Performance.get_monitor(Performance.OBJECT_ORPHAN_NODE_COUNT)>0){
			errors.append(((Var)("Verwaiste Szenenknoten: %d"))%toint(Performance.get_monitor(Performance.OBJECT_ORPHAN_NODE_COUNT)));
		}
		print("TEST MENUS ",(T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL"))," controls=",@checked," bounds=",errors);
		quit((T(errors.is_empty())?((Var)0):((Var)1)));
		return default;
	}

	public override Var _finalize()
	{
		if(T(slot_prefix.is_empty()))return default;
		foreach(Var file in Iter(DirAccess.get_files_at("user://saves"))){
			if(T(file.begins_with(slot_prefix)))DirAccess.remove_absolute("user://saves/"+file);
		}
		return default;
	}
}
}
