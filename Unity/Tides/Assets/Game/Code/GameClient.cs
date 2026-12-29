#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class GameClient : Node
{
	public static Var B=>script(typeof(SimBook));
	public static Var Updates=>script(typeof(GameUpdates));
	public static readonly Var KEYS=D(K.KEY_I,"inventory",K.KEY_TAB,"inventory",K.KEY_K,"inventory",K.KEY_H,"ship",K.KEY_J,"quests",K.KEY_M,"map",K.KEY_P,"crew",K.KEY_L,"ledger",K.KEY_T,"crew",K.KEY_F1,"help",K.KEY_B,"port");
	public static readonly Var THINGS=D(K.KEY_5,A("northstar",0),K.KEY_1,A("food",0),K.KEY_2,A("use",9),K.KEY_R,A("use",9),K.KEY_3,A("use",16),K.KEY_4,A("use",15),K.KEY_V,A("wave",0),K.KEY_E,A("interact",0),K.KEY_F,A("helm",0),K.KEY_G,A("land",0));
	public static readonly Var SAIL_KEYS=A(K.KEY_A,K.KEY_D,K.KEY_W,K.KEY_S,K.KEY_Q,K.KEY_R,K.KEY_SPACE,K.KEY_E,K.KEY_X,K.KEY_C,K.KEY_Y,K.KEY_T,K.KEY_U,K.KEY_O,K.KEY_V,K.KEY_COMMA,K.KEY_PERIOD,K.KEY_F6,K.KEY_F7,K.KEY_F8);
	public static readonly Var SAIL_NAMES=A("Backbord","Steuerbord","Segel setzen","Reffen / bergen","Trimm −","Trimm +","Anker halten","Rad / benutzen","Leinen","Mittschiffs","Gruppe","Autotrimm","Wende","Halse","Beidrehen","Gruppe reffen","Gruppe setzen","Instrumente","Kraftpfeile","Hilfe im Kurs");
	public static readonly Var RIG_ACTIONS=D(9,0,10,1,11,2,12,3,13,4,14,5,15,8,16,7);
	// Anzeigemodi: Fenster, randloses Fenster (nicht exklusiv) und exklusives Vollbild.
	public static readonly Var DISPLAY_NAMES=A("Fenster","Randloses Fenster","Vollbild");
	public static readonly Var WINDOW_SIZES=A(Vec2i(1024,576),Vec2i(1280,720),Vec2i(1366,768),Vec2i(1440,810),Vec2i(1600,900),Vec2i(1920,1080),Vec2i(2560,1440),Vec2i(3200,1800),Vec2i(3840,2160));
	public static readonly Var RENDER_SCALES=A(50,67,75,85,100);
	public static readonly Var MIN_WINDOW=Vec2i(960,540);
	public Var net;
	public Var studio;
	public Var stage;
	public Var front;
	public Var hud;
	public UiTale tale;
	public Var toast;
	public Var watch;
	public Var updates;
	public Var sound;
	public Var layer;
	public Var rebind=-1;
	public Var forces=false;
	public Var aids=true;
	public Var options;
	public Var last_full=2;
	public Var display_lock=0.0;
	public Var window_dirty=-1.0;
	public Var focused=true;
	public Var manage_window=true;
	public Var playing=false;
	public Var entering=false;
	public Var time=0.0;
	public Var pin=D();
	public Var pilot;
	public Var parley;
	public VoiceCrew crew_ears;
	public Var chat_log=A();
	public Var last_chat=-30.0;
	public Var failure="";
	public Var slot_cache=A();
	public Var selected_slot=0;
	public Var cam_lock=false;
	public Var capture_wanted=true;
	public Var capture_after=0.0;
	public Var was_pressed=false;
	public Var attack_hold=0.0;
	public Var mask_tap=0;
	public Var action_lock=0.0;
	public Var block_until_up=false;
	public Var qa="";
	public Var photo=false;
	public Var was_linked=false;
	public Var quitting=false;
	public Var pending=D();
	public Var start_time=0.0;
	public Var old_helm=false;
	public Var old_quest_done=0;
	public Var old_map=-1;
	public Var old_save=0;
	public Var old_seals=0;
	public Var pinned_name="";
	public Var click_count=0;
	public Var aim_mode=false;
	public Var benchmark;

	public GameClient()
	{
		hooks|=Hook.process;
		hooks|=Hook.physics_process;
		hooks|=Hook.input;
		options=D("auto_updates",true,"compact_hud",false,"sail_keys",SAIL_KEYS.duplicate(),"instruments",false,"comfort",true,"relaxed",true,"ego",false,"fov",55,"flotilla",true,"quality",2,"aa",1,"reflections",true,"shadows",true,"follow",true,"sensitivity",1.0,"shake",0.55,"name","Mara","look",A(1,1,0,0,0,1,2,2,0),"recent",A(),"server","127.0.0.1","port",27640,"world_name","Bernsteinsee","pvp",false,"volume",0.7,"music",0.5,"effects",0.8,"ambience",0.7,"waves",0.5,"brightness",1.0,"display",0,"window","1440x810","screen",-1,"render",100,"idle_saver",true,"vsync",false,"fps_limit",144,"tutorial",true,"nodes",true,"numbers",true,"names",true,"stats",false,"chat",true,"last_slot",0,"mic",false,"handsfree",true,"voices",true,"speech",0.9,"brain",true);
		pilot=(Var)SimPilot.New();
	}
	public static GameClient New()=>new GameClient();

	public override Var _ready()
	{
		name="Seefahrt";
		{Var t1_=get_tree();t1_.auto_accept_quit=false;}
		manage_window=qa.is_empty();
		if(T(qa.is_empty()))_load_config();
		if(options.display_>0)last_full=options.display_;
		if(T(qa.is_empty())){
			{Var t2_=get_window();t2_.min_size=MIN_WINDOW;}
			(get_window().size_changed).connect(fn("_window_resized"));
		}
		apply_option("");
		studio=(Var)ArtStudio.New();
		sound=(Var)GameSound.New();
		add_child(sound);
		sound.setup(options);
		_make_stage((Var)SimChart.New(1877),true);
		layer=(Var)new CanvasLayer();
		layer.layer=2;
		add_child(layer);
		hud=(Var)UiHud.New();
		layer.add_child(hud);
		hud.setup(Me);
		tale=UiTale.New();
		layer.add_child(tale);
		tale.setup(Me);
		front=(Var)UiInterface.New();
		layer.add_child(front);
		front.setup(Me);
		watch=(Var)UiWatch.New();
		layer.add_child(watch);
		watch.setup(Me);
		toast=(Var)UiToast.New();
		layer.add_child(toast);
		toast.setup(Me);
		parley=(Var)VoiceParley.New();
		parley.setup(Me);
		add_child(parley);
		crew_ears=VoiceCrew.New();
		crew_ears.setup(Me);
		add_child((Var)crew_ears);
		updates=(Var)GameUpdates.New();
		add_child(updates);
		updates.changed.connect(fn("_update_status"));
		if(T(qa.is_empty()))updates.configure(options.auto_updates);
		else {updates.status_="Automatische Updates sind im Testbetrieb deaktiviert.";}
		front.open("main");
		if(T(benchmark))benchmark.start(Me);
		return default;
	}

	public Var _update_status()
	{
		if(T(quitting))return default;
		if(front.page=="settings"&&front.tab==5||In(front.page,A("main","exit")))front.refresh();
		if(updates.state_==GameUpdates.State.READY&&T(playing))tell("info","Update "+updates.candidate.version+" bereit · Installation nach dem Beenden");
		return default;
	}

	public Var restart_for_update()
	{
		if(T(playing)||T(entering)||T(quitting))return default;
		if(T(updates.install(true)))quit_game();
		else {tell("hurt",updates.status_);}
		return default;
	}

	public Var _make_stage(Var chart,Var menu)
	{
		menu=tobool(menu);
		if(T(is_instance_valid(stage))){
			stage.hide();
			remove_child(stage);
			stage.queue_free();
		}
		stage=(Var)WorldStage.New();
		add_child(stage);
		stage.setup(studio,chart,options,menu);
		return default;
	}

	public Var _load_config()
	{
		Var file=(Var)new ConfigFile();
		if(file.load("user://settings.cfg")!=K.OK)return default;
		foreach(Var k in Iter(options)){
			Var value=file.get_value("game",k,options[k]);
			if(type_of(value)==type_of(options[k]))options[k]=value;
		}
		if(!T(SimBook.allowed_look(options.look_)))options.look_=A(1,1,0,0,0,1,2,2,0);
		if(!T(file.has_section_key("game","display"))&&file.get_value("game","fullscreen",false)==((Var)true))options.display_=1;
		options.display_=clampi(options.display_,0,DISPLAY_NAMES.size()-1);
		options.screen=clampi(options.screen,-1,63);
		if(!In(options.render_,RENDER_SCALES))options.render_=100;
		if(parse_size(options.window_)==Vector2i.ZERO)options.window_="1440x810";
		options.quality_=clampi(options.quality_,0,3);
		options.aa=clampi(options.aa,0,3);
		options.port=clampi(options.port,1024,65534);
		options.last_slot=clampi(options.last_slot,0,2);
		if(!In(options.fps_limit,A(0,30,60,90,120,144,165,240)))options.fps_limit=144;
		foreach(Var k2 in Iter(A("volume","music","effects","ambience","waves","speech","shake")))options[k2]=clampf(options[k2],0,1);
		if(options.sail_keys.size()!=SAIL_KEYS.size()||!T(options.sail_keys.all(Lam(_q4=>{Var k3=Arg(_q4,0);return (Var)(type_of(k3)==K.TYPE_INT);})))){
			options.sail_keys=SAIL_KEYS.duplicate();
		}
		options.fov=clampi(options.fov,35,100);
		options.brightness=clampf(options.brightness,0.6,1.3);
		options.sensitivity=clampf(options.sensitivity,0.2,2.0);
		options.recent=options.recent.filter(Lam(_q6=>{Var e=Arg(_q6,0);return (Var)(type_of(e)==K.TYPE_ARRAY&&e.size()==2&&type_of(e[0])==K.TYPE_STRING&&type_of(e[1])==K.TYPE_INT);})).slice(0,12);
		options.name_=SimBook.clean(options.name_);
		if(options.name_.length()<2)options.name_="Mara";
		return default;
	}

	public Var save_config()
	{
		if(!T(qa.is_empty()))return default;
		Var file=(Var)new ConfigFile();
		foreach(Var k in Iter(options))file.set_value("game",k,options[k]);
		if(file.save("user://settings.cfg")!=K.OK&&T(toast))tell("hurt","Einstellungen konnten nicht gespeichert werden.");
		return default;
	}

	public Var apply_option(Var k)
	{
		if(k=="auto_updates"&&T(updates)){
			if(T(options.auto_updates))updates.check();
			else {updates.cancel();}
		}
		if(k=="relaxed"&&T(net)&&net.role==NetChannel.SOLO&&!T(net.training)){{Var t3_=net.sea;t3_.relaxed=options.relaxed;}}
		if(In(k,A("","aa"))){{Var t4_=get_viewport();t4_.msaa_3d=options.aa;}}
		if(In(k,A("","fps_limit","idle_saver")))_apply_fps();
		if(In(k,A("","display","window","screen"))&&T(manage_window))apply_display();
		if(In(k,A("","render"))){
			{Var t5_=get_viewport();t5_.scaling_3d_mode=Viewport.SCALING_3D_MODE_BILINEAR;}
			{Var t6_=get_viewport();t6_.scaling_3d_scale=options.render_/100.0;}
		}
		if(In(k,A("","vsync"))){
			DisplayServer.window_set_vsync_mode((T(options.vsync)?((Var)DisplayServer.VSYNC_ENABLED):((Var)DisplayServer.VSYNC_DISABLED)));
		}
		if(k=="ego"&&T(options.ego))capture_wanted=true;
		if(In(k,A("shadows","reflections","quality"))&&T(stage))stage.settings(options);
		return default;
	}

	// Drosselt die Bildrate, solange das Spielfenster im Hintergrund liegt.
	public Var _apply_fps()
	{
		Var limit=options.fps_limit;
		if(!T(focused)&&T(options.idle_saver)&&qa==""&&benchmark==Nil)limit=(limit==0?((Var)30):mini(limit,30));
		Engine.max_fps=limit;
		return default;
	}

	public static Var parse_size(Var text)
	{
		Var parts=text.split("x");
		if(parts.size()!=2||!T(parts[0].is_valid_int())||!T(parts[1].is_valid_int()))return Vector2i.ZERO;
		Var size=Vec2i(toint(parts[0]),toint(parts[1]));
		if(size.x<MIN_WINDOW.x||size.y<MIN_WINDOW.y||size.x>16384||size.y>16384)return Vector2i.ZERO;
		return size;
	}

	public static Var size_text(Var size)
	{
		return ((Var)("%dx%d"))%A(size.x,size.y);
	}

	public Var screen_index()
	{
		if(options.screen>=0&&options.screen<DisplayServer.get_screen_count())return toint(options.screen);
		return toint(DisplayServer.window_get_current_screen());
	}

	// Fenstergrößen, die auf den gewählten Bildschirm passen (Titelleiste eingerechnet).
	public Var window_sizes()
	{
		Var usable=DisplayServer.screen_get_usable_rect(screen_index()).size_-Vec2i(0,32);
		Var list=WINDOW_SIZES.filter(Lam(_q1=>{Var s=Arg(_q1,0);return (Var)(s.x<=usable.x&&s.y<=usable.y);}));
		if(T(list.is_empty()))list=A(WINDOW_SIZES[0]);
		Var own=parse_size(options.window_);
		if(own!=Vector2i.ZERO&&!In(own,list)&&own.x<=usable.x+8&&own.y<=usable.y+40)list.append(own);
		list.sort_custom(Lam(_q5=>{Var a=Arg(_q5,0);Var b=Arg(_q5,1);return (Var)(a.x*a.y<b.x*b.y);}));
		return list;
	}

	// Wendet Anzeigemodus, Bildschirm und Fenstergröße an.
	public Var apply_display()
	{
		if(!T(manage_window))return default;
		display_lock=time+0.8;
		window_dirty=-1.0;
		Var screen=screen_index();
		Var mode=DisplayServer.window_get_mode();
		if(options.display_==0){
			if(mode!=DisplayServer.WINDOW_MODE_WINDOWED)DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED);
			DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_BORDERLESS,false);
			if(DisplayServer.window_get_current_screen()!=screen)DisplayServer.window_set_current_screen(screen);
			Var size=parse_size(options.window_);
			Var fits=window_sizes();
			if(!In(size,fits))size=fits[-1];
			DisplayServer.window_set_size(size);
			get_window().move_to_center();
			return default;
		}
		// Randloses Fenster nutzt das nicht-exklusive Vollbild von Unity (ohne Rahmen, schnelles Alt+Tab).
		Var target=(options.display_==1?((Var)DisplayServer.WINDOW_MODE_FULLSCREEN):((Var)DisplayServer.WINDOW_MODE_EXCLUSIVE_FULLSCREEN));
		if(In(mode,A(DisplayServer.WINDOW_MODE_FULLSCREEN,DisplayServer.WINDOW_MODE_EXCLUSIVE_FULLSCREEN))&&mode!=target){
			DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED);
		}
		if(DisplayServer.window_get_current_screen()!=screen)DisplayServer.window_set_current_screen(screen);
		DisplayServer.window_set_mode(target);
		return default;
	}

	// Merkt sich eine von Hand gezogene Fenstergröße.
	public Var _window_resized()
	{
		if(!T(manage_window)||options.display_!=0||time<display_lock)return default;
		if(DisplayServer.window_get_mode()!=DisplayServer.WINDOW_MODE_WINDOWED)return default;
		Var size=DisplayServer.window_get_size();
		if(size.x<MIN_WINDOW.x||size.y<MIN_WINDOW.y||size_text(size)==options.window_)return default;
		options.window_=size_text(size);
		window_dirty=time+0.7;
		return default;
	}

	// F11 und Alt+Eingabe wechseln zwischen Fenster und dem zuletzt genutzten Vollbildmodus.
	public Var toggle_fullscreen()
	{
		if(options.display_==0)options.display_=last_full;
		else{
			last_full=options.display_;
			options.display_=0;
		}
		apply_option("display");
		save_config();
		if(T(front)&&front.page=="settings")front.refresh();
		return default;
	}

	public Var set_display(Var value)
	{
		value=toint(value);
		if(value>0)last_full=value;
		options.display_=value;
		return default;
	}

	public Var _slot(Var i)
	{
		i=toint(i);
		return qa+"solo-"+str(i+1);
	}

	public Var slots()
	{
		if(slot_cache.size()==3)return slot_cache;
		slot_cache=A();
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var archive=(Var)NetVault.New(_slot(i));
			Var save=archive.read();
			if(T(save.is_empty())||!In("local",save.profiles)){
				slot_cache.append((archive.last_error==""&&T(save.is_empty())?D():D("error",true)));
				continue;
			}
			Var d=save.profiles.local_;
			d.world_key=save.seed;
			d["saved_at"]=FileAccess.get_modified_time(archive.source_);
			// Frühere Spielstände enthalten nicht alle Anzeigen der Reiseauswahl.
			if(!T(d.has("style")))d.style=A(0,0,0,1);
			if(!T(d.has("boat")))d.boat="Morgenstern";
			if(!T(d.has("found")))d.found=A();
			if(!T(d.has("done")))d.done=0;
			Var modified=FileAccess.get_modified_time(archive.source_);
			Var date=Time.get_datetime_dict_from_unix_time(modified+Time.get_time_zone_from_system().bias*60);
			d.date=((Var)("%02d.%02d.%d   %02d:%02d"))%A(date.day,date.month,date.year,date.hour,date.minute);
			if(archive.source_!=archive.path_)d.date+="   ·   Sicherung";
			slot_cache.append(d);
		}
		return slot_cache;
	}

	public Var archive_slot(Var i)
	{
		i=toint(i);
		if(i<0||i>2||T(playing)||net!=Nil)return tobool(false);
		bool done=VoyageArchive.Store(_slot(i).Str);
		slot_cache.clear();
		return done;
	}

	public bool RestoreTrip(string entry,int target)
	{
		if(target<0||target>2||T(playing)||net!=Nil)return false;
		bool done=VoyageArchive.Restore(qa.Str,entry,_slot(target).Str);
		slot_cache.clear();
		return done;
	}

	public Var start_solo(Var i,Var key)
	{
		i=toint(i);key=toint(key);
		if(T(entering)||T(playing))return default;
		selected_slot=clampi(i,0,2);
		options.last_slot=selected_slot;
		_request(D("kind","solo","slot",_slot(selected_slot),"seed",key));
		return default;
	}

	public Var host_game(Var config)
	{
		if(T(entering)||T(playing))return default;
		options.port=config.port;
		options.world_name=config.title_;
		options.pvp=config.pvp;
		if(qa!="")config.slot=qa+"host-"+str(config.port);
		_request(D("kind","host","config",config));
		return default;
	}

	public Var join_game(Var server,Var port,Var password)
	{
		port=toint(port);
		if(T(entering)||T(playing))return default;
		options.server=server;
		options.port=port;
		_request(D("kind","peer","password",password));
		return default;
	}

	public Var _request(Var data)
	{
		if(net!=Nil)net.close();
		photo=false;
		pilot.active_=false;
		forces=false;
		aids=true;
		save_config();
		start_time=time;
		pending=data;
		failure="";
		entering=true;
		net=Nil;
		was_linked=false;
		pin=D();
		slot_cache.clear();
		chat_log.clear();
		front.open("joining");
		return default;
	}

	public Var _connect_world()
	{
		net=(Var)NetChannel.New();
		{
			Var t7_=pending.kind;
			if(t7_=="course")net.train(options.name_,options.look_,4);
			else if(t7_=="training")net.train(options.name_,options.look_);
			else if(t7_=="solo")net.solo(options.name_,options.look_,pending.slot,pending.seed,options.relaxed);
			else if(t7_=="host")net.serve(pending.config,true,options.name_,options.look_);
			else if(t7_=="peer")net.connect_game(options.server,options.port,pending.password,options.name_,options.look_,qa+"player");
		}
		pending.clear();
		front.net=net;
		return default;
	}

	public Var progress_text()
	{
		if(!T(net))return (Var)("Karten werden vorbereitet …");
		if(!T(net.linked)&&net.status_!="")return net.status_;
		return (Var)("Die Inseln tauchen am Horizont auf …");
	}

	public Var _connected()
	{
		pilot.active_=false;
		if(!T(net)||!T(net.linked))return default;
		if(T(stage.menu)||net.world!=stage.world)_make_stage(net.world,false);
		if(T(net.training)){{Var t8_=stage.camera;t8_.desired_yaw=net.sea.fleet[1].yaw;}}
		if(net.role==NetChannel.CLIENT){
			Var pair=A(options.server,options.port);
			options.recent.erase(pair);
			options.recent.push_front(pair);
			if(options.recent.size()>12)options.recent.resize(12);
			save_config();
		}
		old_map=net.d.map_;
		old_quest_done=net.d.done;
		old_seals=net.d.seals.size();
		old_save=net.last_save;
		was_linked=true;
		return default;
	}

	public Var _fail(Var reason)
	{
		failure=reason;
		playing=false;
		entering=false;
		was_linked=false;
		if(T(net))net.close();
		net=Nil;
		front.open("fail");
		return default;
	}

	// Bei einem Schreibfehler bleibt die aktuelle Welt verfügbar. Der Spieler kann
	// Platz schaffen und erneut speichern oder das Verwerfen ausdrücklich bestätigen.
	bool ReadyToLeave(bool exit)
	{
		if(!T(net)||!T(playing)||T(net.training)||net.role==NetChannel.CLIENT)return true;
		if(T(net.save())){
			((NetChannel)net.O_).Finish(false);
			net=Nil;
			return true;
		}
		front.open("pause");
		((UiShell)front.O_).confirm("Speichern fehlgeschlagen. Abbrechen behält die Reise offen. Trotzdem ohne Speichern beenden?",Lam(_=>{
			if(T(net))((NetChannel)net.O_).Finish(false);
			net=Nil;
			if(exit)quit_game();else go_home();
			return default;
		}));
		return false;
	}

	public Var go_home()
	{
		if(!ReadyToLeave(false))return default;
		photo=false;
		pilot.active_=false;
		if(T(net))net.close();
		net=Nil;
		playing=false;
		entering=false;
		pending=D();
		was_linked=false;
		_set_cam_lock(false);
		pin=D();
		slot_cache.clear();
		chat_log.clear();
		if(T(toast))toast.clear();
		if(!T(stage.menu))_make_stage((Var)SimChart.New(),true);
		front.open("main");
		return default;
	}

	public Var tell(Var kind,Var msg)
	{
		if(T(toast))toast.add(kind,msg);
		if(T(sound)&&In(kind,A("save","award","loot","pin","chat")))sound.play(kind);
		if(T(sound)&&kind=="duck")sound.play("quack");
		return default;
	}

	public Var set_pin(Var point,Var label)
	{
		pilot.active_=false;
		pin=UiNavigation.target(point,label,"pin",UiInk.AQUA,net.world.at(point));
		tell("pin",label+"  ·  "+SimBook.format_distance(point.distance_to(net.view_.me_.p)));
		return default;
	}

	// Passender Reiter im Seefahrerhandbuch (F1) für die aktuelle Lage.
	public Var _help_topic()
	{
		if(net==Nil||!T(net.linked)||T(net.view_.is_empty()))return toint(0);
		Var me=net.view_.me_;
		if(me.get("gun",0)>0||me.deck<0)return toint(2);
		if(T(me.get("helm",false))||me.deck>0)return toint(1);
		if(tofloat(net.view_.get("hunger",100.0))<=30.0)return toint(3);
		return toint(0);
	}

	public Var _messages()
	{
		foreach(Var entry in Iter(net.messages)){
			Var kind=entry[0];
			Var msg=entry[1];
			if(kind=="chat"){
				chat_log.append(msg);
				if(chat_log.size()>64)chat_log.pop_front();
				if(!T(options.chat)||front.page=="crew")continue;
			}
			if(kind=="chorus"){
				if(T(stage.flotilla)){{Var t9_=stage.flotilla;t9_.chorus_at=net.view_.age;}}
				sound.play("chorus");
			}
			else if(kind=="menu")front.open("port",1+clampi(toint(msg),0,3));
			else if(kind=="inn")front.open("inn");
			else if(kind=="wharf")front.open("ship",4);
			else if(kind=="squad")front.show_prize(msg);
			else if(kind=="room"){
				if(msg!=""){
					toast.add("info",msg);
					sound.play("deck",1.0);
				}
				else {sound.play("deck",0.8);}
			}
			else if(kind=="bout"){
				Var part=msg.split("|");
				if(part[0]=="start"&&part.size()==3)hud.bout=D("began",tofloat(part[1]),"level",clampi(toint(part[2]),1,4),"beat",-1);
				else{
					hud.bout=D();
					if(part.size()>1)tell((T(part[1].contains("+"))?((Var)"loot"):((Var)"info")),part[1]);
				}
			}
			else if(kind=="sleep"){
				if(T(stage.room))stage.fade=1.9;
				tell("award",msg);
			}
			else if(kind=="talk"){
				Var who=msg.split("|");
				if(who.size()==2)front.converse(toint(who[0]),toint(who[1]));
			}
			else if(kind=="spot"){
				Var mark=msg.split("|");
				if(mark.size()==3&&T(pin.is_empty()))set_pin(Vec2(tofloat(mark[0]),tofloat(mark[1])),mark[2]);
			}
			else if(kind=="crew")crew_ears.Reply(msg.Str);
			else if(kind=="port")front.open("port",(msg=="5"?((Var)5):((Var)0)));
			else if(kind=="victory"){
				Var id=toint(msg);
				if(id<=0||!In(id,net.world.ports)||In(id,net.d.towns))continue;
				Var need=SimBook.required_village(net.d);
				Var a=net.world.islands[id];
				if(SimBook.village(net.d)<need)set_pin(net.world.dock(0),((Var)("Sonnenkai auf Stufe %d ausbauen · B"))%need);
				else {set_pin(SimChart.flag_point(a),"Stadtflagge · "+a.name_+" · E");}
			}
			else if(kind!="hurt"||msg.length()>3)tell(kind,msg);
		}
		net.messages.clear();
		return default;
	}

	public override Var _process(Var dt)
	{
		time+=dt;
		if(T(quitting))return default;
		if(window_dirty>0&&time>window_dirty){
			window_dirty=-1.0;
			save_config();
			if(T(front)&&front.page=="settings")front.refresh();
		}
		if(T(benchmark)){
			benchmark.frame(Me);
			if(T(quitting))return default;
		}
		if(T(entering)&&pending.size()>0&&time-start_time>0.098)_connect_world();
		if(T(net)&&net.error_!="")_fail(net.error_);
		if(T(net)&&T(net.linked)&&!T(was_linked))_connected();
		if(T(net)&&!T(net.linked)&&T(was_linked)){
			was_linked=false;
			entering=true;
			playing=false;
			front.open("joining");
		}
		{Var t10_=stage.camera;t10_.partner_=(T(playing)&&front.page=="talk"&&T(parley.open())?stage.actors.mouth_of(parley.i):Vector3.INF);}
		{Var t11_=stage.actors.people_;t11_.parley=parley;}
		if(T(stage.room)){{Var t12_=stage.room;t12_.parley=parley;}}
		stage.drive(dt,net,front.is_open(),photo);
		if(T(net)&&T(net.linked)&&T(entering)&&T(stage.loaded)&&!T(stage.menu)){
			entering=false;
			playing=true;
			capture_wanted=true;
			front.close();
			action_lock=time+0.29;
			block_until_up=true;
			tell("anchor",net.world.location(net.view_.me_.p)+"   ·   "+SimBook.hm(net.view_.clock));
		}
		sound.step(dt,Me);
		if(T(playing)&&T(net)&&T(net.linked)){
			if(T(pin.has("duck"))&&T(net.d.get("ducks",0)&(Shl(1,pin.duck))))pin=D();
			// The pilot anchors short of the boardwalk, including on larger hulls.
			bool berthed=!T(pin.is_empty())&&pin.id>=0&&net.view_.port==pin.id&&net.view_.me_.deck==net.who
				&&T(net.info.get("moored",false))&&pin.p.distance_to(net.world.dock(pin.id))<0.5
				&&net.view_.me_.p.distance_to(pin.p)<36;
			if(!T(pin.is_empty())&&(berthed||net.view_.me_.p.distance_to(pin.p)<3.15||net.d.seals.size()>old_seals&&In(pin.id,net.d.seals)||old_map>=0&&net.d.map_<0&&pin.id==old_map)){
				pin=D();
				tell("info","Wegpunkt erreicht");
			}
			old_seals=net.d.seals.size();
			old_map=net.d.map_;
			_messages();
			net.effects.clear();
			if(net.last_save>old_save){
				old_save=net.last_save;
				hud.save_until=time+1.66;
			}
		}
		if(T(playing)&&T(focused)&&!T(front.is_open()))_set_cam_lock(capture_wanted);
		if(T(front.is_open())){
			_set_cam_lock(false);
			mask_tap=0;
			attack_hold=0;
			block_until_up=true;
		}
		if(T(block_until_up)&&!T(Input.is_mouse_button_pressed(K.MOUSE_BUTTON_LEFT)))block_until_up=false;
		return default;
	}

	public Var _navigator()
	{
		if(T(pilot.active_)){
			pilot.active_=false;
			tell("info","Du hast wieder das Ruder");
			return default;
		}
		Var v=net.view_;
		if(T(UiNavigation.building(net.d))){
			if(!T(UiNavigation.free_boat(net.d)))tell("info","Der Eigenbau läuft · "+UiNavigation.build_tip(net));
			else if(v.port!=0||v.me_.deck!=0)tell("info","Geh in Sonnenkai an Land, um die Jolle abzuholen.");
			else {net.@do("launch_help");}
			return default;
		}
		if(T(UiNavigation.can_deliver(net))){
			net.@do("deliver");
			return default;
		}
		if(!T(v.me_.helm_)){
			net.@do("helm");
			return default;
		}
		if(!In(v.me_.deck,v.ships)||!In(v.me_.deck,net.meta_))return default;
		if(!T(net.d.assist))return tell("info","Für den Lotsen mit F9 das Direktruder wählen.");
		Var goal=UiNavigation.active(Me);
		if(T(goal.is_empty()))return tell("info","Auf M mit Rechtsklick ein Ziel setzen.");
		if(T(goal.get("duel",false)))return tell("info","Im Duell selbst steuern oder einen Wegpunkt wählen.");
		pilot.start(net.world,v.ships[v.me_.deck],goal);
		pilot.line_up=net.role==NetChannel.SOLO&&T(options.relaxed);
		tell("pin","Lotse übernimmt · "+pilot.name_);
		return default;
	}

	public override Var _physics_process(Var dt)
	{
		if(!T(net)||T(quitting))return default;
		if(T(playing)&&T(net.linked)){
			if(!T(net.view_.me_.helm_)||!T(net.d.assist)||T(net.training))pilot.active_=false;
			Var dir=Vector2.ZERO;
			Var mask=0;
			Var aim=net.view_.me_.yaw;
			if(T(net.view_.me_.helm_)&&!T(net.training)&&T(options.comfort))mask|=SimSea.COMFORT;
			if(T(focused)&&!T(front.is_open())&&time>action_lock&&net.view_.respawn<=0){
				Var steer_x=toint(held(K.KEY_D))-toint(held(K.KEY_A));
				Var sail_y=toint(held(K.KEY_S))-toint(held(K.KEY_W));
				if(T(net.view_.me_.helm_)){
					Var keys=options.sail_keys;
					steer_x=toint(held(keys[1]))-toint(held(keys[0]));
					sail_y=toint(held(keys[3]))-toint(held(keys[2]));
					if(T(held(keys[4])))mask|=SimSea.GUARD;
					if(T(held(keys[5])))mask|=SimSea.DODGE;
					if(T(held(keys[6])))mask|=SimSea.BRAKE;
					steer_x=clampi(steer_x+toint(held(K.KEY_RIGHT))-toint(held(K.KEY_LEFT)),-1,1);
					sail_y=clampi(sail_y+toint(held(K.KEY_DOWN))-toint(held(K.KEY_UP)),-1,1);
				}
				dir=Vec2(steer_x,sail_y);
				if(T(pilot.active_)&&(!T(dir.is_zero_approx())||T(mask&(SimSea.BRAKE|SimSea.GUARD|SimSea.DODGE)))){
					pilot.active_=false;
					tell("info","Du hast wieder das Ruder");
				}
				if(!T(net.view_.me_.helm_))dir=dir.limit_length().rotated(stage.camera.yaw);
				if(T(held(K.KEY_SHIFT)))mask|=SimSea.RUN;
				if(T(held(K.KEY_CTRL)))mask|=SimSea.DIVE;
				if(T(held(K.KEY_SPACE))&&!T(net.view_.me_.helm_))mask|=SimSea.RISE|SimSea.JUMP;
				// Ego-Perspektive: Beim Schwimmen nach vorn folgt die Tiefe dem Blick (nach unten schauen = abtauchen).
				if(T(options.ego)&&In(net.view_.me_.state_,A(5,6))&&sail_y<0&&!T(net.view_.me_.helm_)&&(mask&(SimSea.DIVE|SimSea.RISE))==0){
					if(stage.camera.tilt>0.42)mask|=SimSea.DIVE;
					else if(stage.camera.tilt<(-0.3)&&net.view_.me_.state_==6)mask|=SimSea.RISE;
				}
				if(!T(net.view_.me_.helm_)&&T(held(K.KEY_Q)))mask|=SimSea.GUARD;
				if(!T(net.view_.me_.helm_)&&T(held(K.KEY_C)))mask|=SimSea.DODGE;
				if(!T(block_until_up)&&(attack_hold>time||T(Input.is_mouse_button_pressed(K.MOUSE_BUTTON_LEFT))))mask|=SimSea.ATTACK;
				mask|=mask_tap;
				aim=(T(cam_lock)?stage.camera.yaw:stage.aim(get_viewport().get_mouse_position(),net.view_));
			}
			// Der Lotse steuert auch hinter einem offenen Menü und ohne Fensterfokus weiter.
			if(T(pilot.active_)&&net.view_.respawn<=0&&!((T(net.paused)&&net.role==NetChannel.SOLO))){
				Var boat=net.view_.ships.get(net.view_.me_.deck,D());
				if(T(boat.is_empty())||!In(boat.id,net.meta_))pilot.active_=false;
				else{
					mask|=SimSea.COMFORT;
					pilot.line_up=net.role==NetChannel.SOLO&&T(options.relaxed);
					if(T(pilot.hunt)&&pilot.wait_<=dt){
						Var goal=UiNavigation.active(Me);
						if(T(goal.get("hunt",false)))pilot.retarget(net.world,goal);
						else {pilot.active_=false;}
					}
					dir=pilot.input(net.world,boat,net.meta_[boat.id].hull_,dt);
					if(T(pilot.arriving)){
						if(!T(boat.anchor)&&!T(boat.line_)&&boat.winch==0)net.@do("anchor");
						tell("anchor",pilot.reason);
					}
				}
			}
			mask_tap=0;
			if(T(benchmark)){
				Var data=benchmark.controls(Me,dt);
				net.input(data[0],data[1],data[2]);
			}
			else{
				// Am Geschütz zielt die Zielansicht: Kurs aus der Kamera, Weite aus der Rohrerhöhung.
				Var gunner=net.view_.me_.get("gun",0)>0;
				if(T(gunner))aim=stage.camera.yaw;
				net.input(dir,aim,mask,T(options.ego)&&!T(net.view_.me_.helm_)&&!T(gunner),(T(gunner)?stage.camera.elevation:((Var)(-1.0))));
			}
		}
		net.update(dt);
		return default;
	}

	public Var held(Var key)
	{
		return tobool(T(Input.is_physical_key_pressed(key))||T(Input.is_key_pressed(key)));
	}

	public override Var _input(Var e)
	{
		if(!T(front)||T(quitting))return default;
		// Sprechtaste im Gespräch: halten und reden. Im Textfeld bleibt die Leertaste ein Leerzeichen.
		if((e.O_ is InputEventKey)&&e.keycode==K.KEY_SPACE&&front.page=="talk"&&!T(e.echo)&&(!T(e.pressed)||!T(front.current_input()))){
			parley.voice.hold(e.pressed);
			get_viewport().set_input_as_handled();
			return default;
		}
		// Befehl rufen: 7 halten und sprechen. Loslassen zählt immer.
		if((e.O_ is InputEventKey)&&e.keycode==K.KEY_7&&!T(e.echo)&&T(playing)&&T(net)&&!T(net.training)&&(!T(e.pressed)&&crew_ears.down||T(e.pressed)&&T(net.linked)&&T(focused)&&!T(front.is_open()))){
			crew_ears.Press(T(e.pressed));
			get_viewport().set_input_as_handled();
			return default;
		}
		if((e.O_ is InputEventKey)&&T(e.pressed)&&!T(e.echo)){
			if(rebind>=0&&front.page=="settings"&&front.tab==4){
				Var k=toint(e.keycode);
				if(k!=K.KEY_ESCAPE){
					if(In(k,options.sail_keys)){
						Var was=options.sail_keys.find(k);
						{Var t13_=options.sail_keys;t13_[was]=options.sail_keys[rebind];}
					}
					else if(In(k,KEYS)||In(k,A(K.KEY_F,K.KEY_G,K.KEY_N,K.KEY_Z,K.KEY_SHIFT,K.KEY_F5,K.KEY_F2,K.KEY_F3,K.KEY_F9,K.KEY_F10,K.KEY_F11,K.KEY_F12,K.KEY_HOME,K.KEY_LEFT,K.KEY_RIGHT,K.KEY_UP,K.KEY_DOWN))||(k>=K.KEY_0&&k<=K.KEY_9)||k==0){
						tell("info","Diese Taste ist bereits für Menüs oder Navigation reserviert.");
						return default;
					}
					{Var t14_=options.sail_keys;t14_[rebind]=k;}
					save_config();
				}
				rebind=-1;
				front.refresh();
				get_viewport().set_input_as_handled();
				return default;
			}
			rebind=-1;
			if(e.keycode==K.KEY_ESCAPE){
				if(T(front.is_open()))front.back();
				else if(T(playing))front.open("pause");
				get_viewport().set_input_as_handled();
				return default;
			}
			if(e.keycode==K.KEY_F11||In(e.keycode,A(K.KEY_ENTER,K.KEY_KP_ENTER))&&T(e.alt_pressed)){
				toggle_fullscreen();
				get_viewport().set_input_as_handled();
				return default;
			}
			if(T(front.current_input())||front.modal!="")return default;
			if(e.keycode==K.KEY_F1&&!T(playing)&&front.page=="main"){
				front.open("help");
				return default;
			}
		}
		if(!T(playing)||!T(net)||!T(net.linked)||!T(focused))return default;
		if((e.O_ is InputEventKey)&&T(e.pressed)&&!T(e.echo)){
			Var k2=e.keycode;
			if(!T(front.is_open())&&T(net.view_.me_.helm_)){
				Var action=options.sail_keys.find(toint(k2));
				if(action>=0){
					if(action<=16)pilot.active_=false;
					if(In(action,RIG_ACTIONS))net.@do("rig",RIG_ACTIONS[action]);
					else if(action==7){
						net.@do((!T(net.view_.focus.is_empty())&&net.view_.focus[0]=="revive"?((Var)"interact"):(!T(net.view_.focus.is_empty())&&net.view_.focus[0]=="grapple"?((Var)"grapple"):((Var)"helm"))));
					}
					else if(action==8)net.@do("lines");
					else if(action==17){
						options.instruments=!T(options.instruments);
						save_config();
					}
					else if(action==18){
						forces=!T(forces);
						if(T(net.sea)){{Var t15_=net.sea.fleet[net.view_.me_.deck].body;t15_.show_forces=forces;}}
					}
					else if(action==19)aids=!T(aids);
					get_viewport().set_input_as_handled();
					return default;
				}
			}
			if(T(net.training)&&In(k2,KEYS)&&!In(k2,A(K.KEY_F1,K.KEY_M))){
				tell("info","Hafenübung · N Neustart · Abenteuer über das Hauptmenü");
				return default;
			}
			if(In(k2,KEYS)&&(!T(front.is_open())||In(front.page,A("inventory","ship","ledger","map","quests","crew","help","port","inn","talk","pause")))){
				Var dest=KEYS[k2];
				Var sub=(k2==K.KEY_K?((Var)2):(k2==K.KEY_T?((Var)4):((Var)0)));
				if(k2==K.KEY_F1)sub=_help_topic();
				if(k2==K.KEY_J&&T(net.d.quest.is_empty())&&!T(UiNavigation.building(net.d))&&net.view_.port>=0)sub=1;
				if(dest==front.page&&(!In(k2,A(K.KEY_K,K.KEY_T))||front.tab==sub)){
					front.close();
					action_lock=time+0.14;
				}
				else if(k2==K.KEY_B&&net.view_.port<0)tell("info","Die Hafenübersicht ist in einem Freihafen erreichbar.");
				else{
					front.open(dest,sub);
					if(k2==K.KEY_T){{Var t16_=front.temp;t16_.focus_chat=true;}}
				}
				get_viewport().set_input_as_handled();
				return default;
			}
		}
		if(T(front.is_open()))return default;
		if((e.O_ is InputEventKey)&&T(e.pressed)&&!T(e.echo)){
			if(T(net.training)&&(e.keycode==K.KEY_N||e.keycode>=K.KEY_1&&e.keycode<=K.KEY_8)){
				toast.clear();
				net.@do("drill",(e.keycode==K.KEY_N?((Var)0):e.keycode-K.KEY_1+1));
				stage.camera.reset();
				{Var t17_=stage.camera;t17_.desired_yaw=net.sea.fleet[1].yaw;}
				{Var t18_=stage.camera;t18_.manual=0;}
			}
			else if(!T(net.training)&&e.keycode==K.KEY_N)_navigator();
			else if(!T(net.training)&&e.keycode==K.KEY_5&&net.view_.me_.deck>0)net.@do("battery");
			else if(!T(net.training)&&e.keycode==K.KEY_6)net.@do("whistle");
			else if(In(e.keycode,THINGS)){
				Var action2=THINGS[e.keycode];
				net.@do(action2[0],action2[1]);
			}
			else if(e.keycode==K.KEY_HOME)stage.camera.reset();
			else if(e.keycode==K.KEY_SPACE){
				if(!T(net.view_.me_.helm_))mask_tap|=SimSea.JUMP|SimSea.RISE;
			}
			else if(e.keycode==K.KEY_X){
			}
			else if(e.keycode==K.KEY_Z)_toggle_pointer();
			else if(e.keycode==K.KEY_F2&&!T(net.training)){
				bool compact=!T(options.get("compact_hud",false));
				options["compact_hud"]=compact;
				save_config();
				tell("info",compact?"Kompakte Anzeige   ·   Z für die Maus   ·   F2 für alle Anzeigen":"Vollständige Anzeige   ·   F2 für die kompakte Ansicht");
				get_viewport().set_input_as_handled();
			}
			else if(e.keycode==K.KEY_F9&&!T(net.training))net.@do("assist");
			else if(e.keycode==K.KEY_F5){
				options.ego=!T(options.ego);
				{Var t19_=stage.camera;t19_.tilt=0.065;}
				// Ego-Perspektive fängt die Maus sofort ein (Z gibt sie wieder frei).
				if(T(options.ego)&&!T(cam_lock)){
					capture_wanted=true;
					_set_cam_lock(true);
				}
				save_config();
			}
			else if(e.keycode==K.KEY_C&&!T(net.view_.me_.helm_))mask_tap|=SimSea.DODGE;
			else if(e.keycode==K.KEY_F3){
				options.stats=!T(options.stats);
				save_config();
			}
			else if(e.keycode==K.KEY_F10){
				photo=!T(photo);
				toast.clear();
				if(!T(photo))tell("info","Fotomodus aus · Anzeigen wieder sichtbar");
				get_viewport().set_input_as_handled();
				return default;
			}
			else if(e.keycode==K.KEY_F12){
				screenshot();
				get_viewport().set_input_as_handled();
				return default;
			}
		}
		else if((e.O_ is InputEventMouseButton)){
			if(In(e.button_index,A(K.MOUSE_BUTTON_MIDDLE,K.MOUSE_BUTTON_RIGHT))&&T(e.pressed)){
				_toggle_pointer();
				get_viewport().set_input_as_handled();
			}
			if(T(e.pressed)){
				{
					Var t20_=e.button_index;
					if(t20_==K.MOUSE_BUTTON_WHEEL_UP)stage.camera.change_zoom(-1);
					else if(t20_==K.MOUSE_BUTTON_WHEEL_DOWN)stage.camera.change_zoom(1);
					else if(t20_==K.MOUSE_BUTTON_LEFT){
						if(T(cam_lock))attack_hold=time+0.085;
						else if(T(hud.clicked(e.position_))){
							block_until_up=true;
							get_viewport().set_input_as_handled();
						}
						else {attack_hold=time+0.085;}
					}
				}
			}
		}
		else if((e.O_ is InputEventMouseMotion)&&T(cam_lock)){
			// Raw device pixels are independent of canvas stretch and render scale.
			Var delta=e.screen_relative;
			if(T(delta.is_zero_approx()))delta=e.relative;
			if(time<=capture_after&&delta.length()>360.0)return default;
			if(T(delta.is_finite()))stage.camera.rotate(delta.x,delta.y);
		}
		return default;
	}

	public Var _toggle_pointer()
	{
		capture_wanted=!T(cam_lock);
		_set_cam_lock(capture_wanted);
		return default;
	}

	public Var _set_cam_lock(Var on)
	{
		on=tobool(on);
		on=T(on)&&T(focused)&&T(playing)&&!T(quitting);
		Var target=(T(on)?((Var)Input.MOUSE_MODE_CAPTURED):((Var)Input.MOUSE_MODE_VISIBLE));
		if(cam_lock==on&&(!T(manage_window)||Input.mouse_mode==target))return default;
		cam_lock=on;
		capture_after=time+0.025;
		attack_hold=0.0;
		block_until_up=true;
		if(T(manage_window))Input.mouse_mode=target;
		return default;
	}

	// Speichert ein Bildschirmfoto nach user://screenshots/.
	// Bei gesetztem qa-Prefix wird der Dateiname damit vorangestellt (für Test-Aufräumung).
	public Var screenshot()=>Co.Run(screenshot_co());
	async System.Threading.Tasks.Task<Var> screenshot_co()
	{
		Var dir="user://screenshots/";
		if(DirAccess.make_dir_recursive_absolute(dir)!=K.OK){
			tell("hurt","Screenshot-Ordner konnte nicht angelegt werden.");
			return default;
		}
		Var stamp=Time.get_datetime_dict_from_unix_time(toint(Time.get_unix_time_from_system())+Time.get_time_zone_from_system().bias*60);
		Var name=((Var)("%04d%02d%02d_%02d%02d%02d"))%A(stamp.year,stamp.month,stamp.day,stamp.hour,stamp.minute,stamp.second);
		await Co.Wait(RenderingServer.frame_post_draw);
		// Auch zwei Aufnahmen im selben Frame dürfen einander nicht überschreiben.
		Var stem=dir+qa+"shot-"+name;
		Var path=stem+".png";
		Var suffix=1;
		while(T(FileAccess.file_exists(path))){
			suffix+=1;
			path=stem+"-"+str(suffix)+".png";
		}
		Var img=get_viewport().get_texture().get_image();
		Var err=img.save_png(path);
		if(err==K.OK)tell("save","Screenshot gespeichert: "+path);
		else {tell("hurt","Screenshot fehlgeschlagen ("+str(err)+")");}
		return default;
	}

	public Var quit_game()=>quit_game(((Var)0));
	public Var quit_game(Var exit_code)=>Co.Run(quit_game_co(exit_code));
	async System.Threading.Tasks.Task<Var> quit_game_co(Var exit_code)
	{
		exit_code=toint(exit_code);
		if(T(quitting)||!ReadyToLeave(true))return default;
		quitting=true;
		_set_cam_lock(false);
		if(T(parley)){
			parley.end();
			parley.mind.shutdown();
			parley.voice.shutdown();
		}
		if(T(net))net.close();
		net=Nil;
		playing=false;
		if(T(front))front.close();
		Var sounding=(T(sound)?sound.finish():A());
		if(T(stage)&&T(is_instance_valid(stage)))stage.queue_free();
		// Allow the audio mixer to release queued playback and stream references.
		await Co.Wait(get_tree().create_timer(0.42,true,false,true).timeout_);
		Var limit=Time.get_ticks_msec()+2000;
		while(Time.get_ticks_msec()<limit&&T(sounding.any(Lam(_q3=>{Var r=Arg(_q3,0);return (Var)(r.get_ref()!=Nil);})))){
			await Co.Wait(get_tree().process_frame);
		}
		if(exit_code==0&&T(updates)&&updates.state_==GameUpdates.State.READY&&!T(updates.handed_off))updates.install(false);
		get_tree().quit(exit_code);
		return default;
	}

	public override Var _notification(Var what)
	{
		if(what==NOTIFICATION_WM_CLOSE_REQUEST)quit_game();
		if(what==NOTIFICATION_APPLICATION_FOCUS_IN){
			focused=true;
			_apply_fps();
			if(T(front))front.hold();
		}
		if(what==NOTIFICATION_APPLICATION_FOCUS_OUT){
			mask_tap=0;
			attack_hold=0.0;
			focused=false;
			_apply_fps();
			_set_cam_lock(false);
			block_until_up=true;
			if(qa==""&&T(playing)&&T(net)&&net.role==NetChannel.SOLO&&T(front)){
				if(!T(front.is_open()))front.open("pause");
				else front.hold(true);
			}
		}
		return default;
	}

	public override Var _exit_tree()
	{
		if(T(manage_window)&&T(cam_lock))Input.mouse_mode=Input.MOUSE_MODE_VISIBLE;
		if(T(net))net.close();
		return default;
	}
}
}
