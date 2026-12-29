#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiHud : Control
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var BG=Col("061c28e9");
	public static readonly Var EDGE=Col("cfad70c2");
	public static readonly Var MUTED=Col("b1c9ca");
	public static readonly Var GLASS=Col("061a24b9");
	public static readonly Var OVER_ISLAND=Col("eac580");
	public static readonly Var INNER_SEA=Col("17505e");
	public static readonly Var MENU=A(A("inventory","bag","I"),A("ship","sail","H"),A("quests","book","J"),A("map","map","M"),A("crew","crew","P"),A("ledger","trophy","L"),A("pause","settings","Esc"));
	public static readonly Var HOT=A(A("food","food",0,"1"),A("plank","use",9,"2"),A("cannon","use",16,"3"),A("map","use",15,"4"),A("pistol","northstar",0,"5"),A("duck","whistle",0,"6"),A("mic","",0,"7"));
	public const double BOAT_PANEL_W=320.0;
	public const double BOAT_GUIDE_W=286.0;
	public static readonly Var BOAT_GUIDE_HELM="%s/%s Rad · %s Mitte · %s Trimm · %s Details";
	public static readonly Var BOAT_GUIDE_DECK="E / F Rad   ·   G Von Bord   ·   R Reparatur";
	public const double MINI_R=85.0;
	public static readonly Var SELF_SENTINEL=A("init");
	// Deutsche Namen der Tasten ohne eigenen Buchstaben. Der Ziffernblock hat keine Namen aus dem System.
	public static readonly Var KEY_NAMES=D(K.KEY_SPACE,"Leertaste",K.KEY_SHIFT,"Umschalt",K.KEY_CTRL,"Strg",K.KEY_ALT,"Alt",K.KEY_COMMA,"Komma",K.KEY_PERIOD,"Punkt",K.KEY_MINUS,"Minus",
		K.KEY_ENTER,"Eingabe",K.KEY_BACKSPACE,"Rücktaste",K.KEY_CAPSLOCK,"Feststell",K.KEY_INSERT,"Einfg",K.KEY_DELETE,"Entf",K.KEY_HOME,"Pos 1",K.KEY_END,"Ende",K.KEY_PAGEUP,"Bild auf",K.KEY_PAGEDOWN,"Bild ab",
		K.KEY_LEFT,"Pfeil links",K.KEY_RIGHT,"Pfeil rechts",K.KEY_UP,"Pfeil hoch",K.KEY_DOWN,"Pfeil runter",K.KEY_KP_ENTER,"Num Eingabe",4194433,"Num ×",4194434,"Num ÷",4194435,"Num −",4194436,"Num ,",4194437,"Num +");
	public Var app;
	public Var net;
	public Var v;
	public Var d;
	public Var me;
	public Var stage;
	public Var center=Vec2();
	public Var screen=Box2();
	public Var age=0.0;
	public Var save_until=0.0;
	public Var pace=0.0;
	public Var goal=D();
	public Var mini_ids=A();
	public Var last_check=0.0;
	public Var last_point;
	public Var disc;
	public Var mini_at;
	/// <summary>Fläche der Instrumente am Ruder im letzten Bild, leer ohne Instrumente. Corvins Tafel weicht ihr aus.</summary>
	public Var gauges=Box2();
	public Var last_life=-1.0;
	public Var hurt_at=-99.0;
	public Var self_layer;
	public Var mini_layer;
	public Var journal_layer;
	public Var shortcuts_layer;
	public Var boat_layer;
	public Var overlay_layer;
	public Var self_key=A();
	public Var journal_key=A();
	public Var shortcut_key=A();
	public Var boat_key=A();
	public Var overlay_on=false;
	public Var mini_world;
	public Var mini_center;
	public Var mini_scale=0.0;
	public Var mini_ids_key=A();
	public Var mini_shape=D();
	public Var mini_ticks=A();
	public Var prof_n=0;
	public Var prof_parent=0;
	public Var prof_sync=0;

	public UiHud()
	{
		hooks|=Hook.process;
		hooks|=Hook.draw;
		last_point=Vector2.INF;
		disc=Pack2();
		mini_at=Vector2.ZERO;
		mini_center=Vector2.INF;
	}
	public static UiHud New()=>new UiHud();

	// Name der Taste, die in den Einstellungen für eine Funktion am Ruder gewählt ist (GameClient.cs SAIL_NAMES).
	public Var _key(Var i)
	{
		return key_name(app.options.sail_keys[toint(i)]);
	}

	public static Var key_name(Var k)
	{
		k=toint(k);
		if(k>=4194438&&k<=4194447)return "Num "+str(k-4194438);
		return KEY_NAMES.get(k,OS.get_keycode_string(k));
	}

	public Var _wheel_keys()
	{
		Var names=A(_key(2),_key(0),_key(3),_key(1));
		return (T(names.all(Lam(_q1=>{Var n=Arg(_q1,0);return (Var)(n.length()==1);})))?((Var)"").join(names):((Var)("/")).join(names));
	}

	public Var setup(Var game)
	{
		app=game;
		UiInk.fonts();
		mouse_filter=Control.MOUSE_FILTER_IGNORE;
		set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT);
		for(long _i=0,_ie=64;_i<_ie;_i++){
			Var i=_i;
			disc.append(Vector2.UP.rotated(TAU*i/64.0)*MINI_R);
		}
		for(long _j=0,_je=40;_j<_je;_j++){
			Var j=_j;
			Var dir=Vector2.UP.rotated(TAU*j/40.0);
			mini_ticks.append(A(dir*88.0,dir*(j%5==0?((Var)95.0):((Var)91.0))));
		}
		self_layer=_layer("Self",fn("_self"));
		mini_layer=_layer("Minimap",fn("_mini"));
		journal_layer=_layer("Journal",fn("_journal"));
		shortcuts_layer=_layer("Shortcuts",fn("_shortcuts"));
		boat_layer=_layer("Boat",fn("_boat"));
		overlay_layer=_layer("Overlay",fn("_overlay"));
		return default;
	}

	public Var _layer(Var node_name,Var artist)
	{
		Var l=(Var)UiHud_Layer.New();
		l.name_=node_name;
		l.artist=artist;
		l.mouse_filter=Control.MOUSE_FILTER_IGNORE;
		add_child(l);
		l.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT);
		return l;
	}

	public Var _live()
	{
		return tobool(app!=Nil&&T(app.playing)&&net!=Nil&&T(net.linked)&&!T(v.is_empty())&&!T(d.is_empty()));
	}

	public Var _invalidate()
	{
		self_key=Nil;
		journal_key=Nil;
		shortcut_key=Nil;
		boat_key=Nil;
		mini_world=Nil;
		overlay_on=true;
		foreach(Var l in Iter(A(self_layer,mini_layer,journal_layer,shortcuts_layer,boat_layer,overlay_layer))){
			if(T(l))l.queue_redraw();
		}
		return default;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(!T(app)||!T(app.front_))return default;
		Var live=T(app.playing)&&T(app.net)&&T(app.net.linked)&&!T(app.front_.is_open())&&!T(app.get("photo"));
		if(!T(live)){
			if(T(visible))hide();
			return default;
		}
		if(!T(visible)){
			show();
			last_check=0;
			pace=0;
			_invalidate();
		}
		pace-=dt;
		if(pace>0)return default;
		pace=0.016;
		net=app.net;
		v=net.view_;
		d=net.d;
		me=v.me_;
		stage=app.stage;
		goal=UiNavigation.active(app);
		center=size*0.5;
		screen=Box2(Vector2.ZERO,size);
		mini_at=Vec2(size.x-132,129);
		if(last_life>=0.0&&me.life<last_life-0.5)hurt_at=age;
		last_life=me.life;
		if(age>last_check||me.p.distance_to(last_point)>71){
			last_point=me.p;
			mini_ids=net.world.near_islands(me.p,600);
			last_check=age+1.24;
		}
		Var st=Time.get_ticks_usec();
		_sync_layers();
		prof_sync+=Time.get_ticks_usec()-st;
		queue_redraw();
		prof_n+=1;
		if(prof_n>=240&&T(OS.has_environment("TIDES_PROFILE"))){
			Var parts=A();
			foreach(Var l in Iter(A(self_layer,mini_layer,journal_layer,shortcuts_layer,boat_layer,overlay_layer))){
				parts.append(((Var)("%s=%.2f/%d"))%A(l.name_,tofloat(l.spent)/1000.0,l.calls));
			}
			print(((Var)("HP n=%d parent=%.2f sync=%.2f %s"))%A(prof_n,prof_parent/1000.0,prof_sync/1000.0,((Var)(" ")).join(parts)));
			prof_n=0;
			prof_parent=0;
			prof_sync=0;
			foreach(Var _l2 in Iter(A(self_layer,mini_layer,journal_layer,shortcuts_layer,boat_layer,overlay_layer))){
				Var l2=_l2;
				l2.spent=0;
				l2.calls=0;
			}
		}
		return default;
	}

	// Entscheidet je Fläche, ob sich seit dem letzten Zeichnen etwas geändert hat.
	bool compact;

	public Var _sync_layers()
	{
		// With the pointer free, every button is visible and clickable again.
		bool nextCompact=!T(net.training)&&T(app.options.get("compact_hud",false))&&T(app.cam_lock);
		if(compact!=nextCompact){
			compact=nextCompact;
			self_layer.visible=!compact;
			mini_layer.visible=!compact;
			journal_layer.visible=!compact;
			shortcuts_layer.visible=!compact;
			boat_layer.visible=!compact;
			_invalidate();
		}
		if(compact){
			_overlay_sync();
			return default;
		}
		mini_layer.queue_redraw();
		Var hp=maxi(1,SimBook.vitality(d));
		Var life=toint(me.life);
		Var lv=SimBook.level(d.xp);
		Var prog=54;
		if(lv<50)prog=clampi(roundi(tofloat(d.xp-SimBook.threshold(lv))/maxf(1.0,SimBook.threshold(lv+1)-SimBook.threshold(lv))*54.0),0,54);
		Var air=tofloat(v.air);
		Var air_on=air<99.5;
		Var pts=SimBook.points(d);
		Var sk=A(life,hp,clampi(roundi(tofloat(me.life)/hp*192.0),0,192),me.life>hp*0.32,clampi(roundi(tofloat(v.stamina)/100.0*192.0),0,192),lv,prog,d.name_,d.gold,air_on,(T(air_on)?clampi(roundi(air/100.0*103.0),0,103):((Var)0)),(!T(air_on))&&T(tobool(v.safe_)),(!T(air_on))&&!T(v.safe_)&&pts>0,pts);
		sk.append(roundi(v.get("hunger",100.0)*1.72));
		sk.append(v.get("hunger",100.0)<=30.0);
		if(sk!=self_key){
			self_key=sk;
			self_layer.queue_redraw();
		}
		Var jk=(T(net.training)?A(net.sea.lesson,net.sea.drills,app.aids):A());
		if(T(UiNavigation.building(d)))jk=A("b",d.build_,d.yard.duplicate(),UiNavigation.build_tip(net),app.options.tutorial_,v.port);
		else{
			Var q=d.quest;
			Var tips=T(app.options.tutorial_)&&(T(d.intro)||!T(d.quest.is_empty()));
			Var active=!T(q.is_empty());
			if(T(active)||T(tips)||v.port>=0){
				jk.append_array(A("q",q.get("type",-1),q.get("now",0),q.get("amount",0),q.get("target",-1),q.get("item",-1),active,tips,d.intro,v.port>=0,str(q)));
				if(T(tips))jk.append_array(_tip());
				jk.append(IntroStep());
			}
			else {jk.append("none");}
			Var ev=v.@event;
			if(!T(ev.is_empty())&&!T(ev.claimed))jk.append_array(A("e",ev.kind,SimBook.format_distance(me.p.distance_to(ev.p))));
			if(T(_tale_shown()))jk.append_array(A("t",d.story_.chapter,SimTale.progress(d)));
			Var o=d.get("order",D());
			if(!T(o.is_empty()))jk.append_array(A("o",o.get("hull",-1),o.get("stage",-1),str(o.get("yard",D()))));
		}
		if(jk!=journal_key){
			journal_key=jk;
			journal_layer.queue_redraw();
		}
		Var counts=A(d.bag[8]+d.bag[3]+d.bag[18],d.bag[9],d.bag[16],d.bag[15]);
		Var ck=A(_shortcut_hover(),me.get("handgun",false),toint(v.get("attack",0.0)*25),counts[0],counts[1],counts[2],counts[3],clampi(toint(v.get("eat",0.0)*30.0),0,9999),clampi(toint(v.get("repair",0.0)*30.0),0,9999),size.x,size.y);
		ck.append(me.deck);
		ck.append(me.gun);
		ck.append_array(A(_hot_count(),d.get("ducks",0),v.get("gust_ready",false),ceili(v.get("gust",0.0)*10.0),ceili(v.get("gust_wait",0.0)*4.0)));
		if(ck!=shortcut_key){
			shortcut_key=ck;
			shortcuts_layer.queue_redraw();
		}
		Var bk=A();
		if(In(me.deck,v.ships)){
			Var s=v.ships[me.deck];
			Var meta=net.meta_.get(s.id,D());
			if(!T(meta.is_empty())){
				Var wind_pct=roundi(cos(s.yaw-v.get("wind",0.0))*12.0);
				bk=A("b",meta.boat,meta.max_hp_,s.hp,clampi(roundi(clampf(1.0-s.fire_/1.62,0.0,1.0)*106.0),0,106),tobool(v.get("powder",false)),s.sail_,s.anchor,s.line_,s.winch,((Var)("%.1f"))%absf(s.speed),wind_pct,me.helm_,d.assist,size.y);
				bk.append_array(A(me.gun,roundi(s.reload[0]*80),roundi(s.reload[1]*80),roundi(((s.rig.vel-s.rig.current)).length()/SimSailing.KN*10.0)));
			}
		}
		if(bk!=boat_key){
			boat_key=bk;
			boat_layer.queue_redraw();
		}
		_overlay_sync();
		return default;
	}

	void _overlay_sync()
	{
		Var ov=T(tobool(app.options.stats))||app.time<save_until||v.respawn>0;
		if(T(ov)||T(overlay_on)){
			overlay_on=ov;
			overlay_layer.queue_redraw();
		}
	}

	public Var _hot_count()
	{
		return toint((me.deck>0?HOT.size():(In(me.state_,A(5,6))?HOT.size()-1:HOT.size()-2)));
	}

	public Var _hot_left()
	{
		return tofloat(center.x-32*_hot_count()+4);
	}

	public Var _shortcut_hover()
	{
		if(T(app.cam_lock))return toint(-1);
		Var mouse=get_local_mouse_position();
		Var y=size.y-90;
		foreach(Var j in Iter(_hot_count())){
			if(T(Box2(_hot_left()+j*64,y,56,58).has_point(mouse)))return toint(j);
		}
		Var @base=Vec2(size.x-378,size.y-89);
		foreach(Var i in Iter(MENU.size())){
			if(T(Box2(@base+Vec2(6+i*48,3),Vec2(46,55)).has_point(mouse)))return toint(HOT.size()+i);
		}
		return toint(-1);
	}

	public Var clicked(Var pt)
	{
		if(compact||!T(visible)||!T(_live()))return tobool(false);
		if(pt.distance_to(mini_at)<96){
			app.front_.open("map");
			app.sound_.play("tap");
			return tobool(true);
		}
		if(T(net.training))return tobool(false);
		Var x=_hot_left();
		Var y=size.y-90;
		foreach(Var j in Iter(_hot_count())){
			if(T(Box2(Vec2(x+j*64,y),Vec2(56,58)).has_point(pt))){
				app.sound_.play("tap");
				if(j==6&&app.O_ is GameClient caller)caller.crew_ears.Press(!caller.crew_ears.down);
				else if(j==4&&me.deck>0)net.@do("battery");
				else {net.@do(HOT[j][1],HOT[j][2]);}
				return tobool(true);
			}
		}
		Var @base=Vec2(size.x-378,size.y-89);
		foreach(Var i in Iter(MENU.size())){
			if(T(Box2(@base+Vec2(6+i*48,3),Vec2(46,55)).has_point(pt))){
				app.sound_.play("tap");
				app.front_.open(MENU[i][0],0);
				return tobool(true);
			}
		}
		Var info=_action_info();
		if(!T(info.is_empty())){
			Var w=tofloat(info.w);
			if(T(Box2(center.x-w*0.5,size.y-163,w,48).has_point(pt))){
				app.sound_.play("tap");
				if(info.op=="navigator")app._navigator();
				else if(info.op=="board_jobs")app.front_.open("quests",1);
				else {net.@do(info.op,0);}
				return tobool(true);
			}
		}
		if(T(UiNavigation.building(d))){
			if(T(Box2(33,178,294,150).has_point(pt))){
				app.sound_.play("tap");
				app.front_.open("quests",0);
				return tobool(true);
			}
		}
		else{
			Var q=d.quest;
			Var tips=T(app.options.tutorial_)&&(T(d.intro)||!T(d.quest.is_empty()));
			Var active=!T(q.is_empty());
			if((T(active)||T(tips)||v.port>=0)&&T(Box2(33,178,294,(T(tips)?((Var)150):((Var)84))).has_point(pt))){
				app.sound_.play("tap");
				app.front_.open("quests",0);
				return tobool(true);
			}
			Var under=_quest_bottom(tips,active);
			if(T(_tale_shown())){
				if(T(Box2(33,under,294,TALE_H).has_point(pt))){
					app.sound_.play("tap");
					app.front_.open("quests",5);
					return tobool(true);
				}
				under+=TALE_H+13.0;
			}
			if(!T(d.get("order",D()).is_empty())&&T(Box2(33,under,294,96).has_point(pt))){
				app.sound_.play("tap");
				app.front_.open("ship",3);
				return tobool(true);
			}
		}
		if(me.deck>=0&&!((In(me.deck,v.ships)))&&v.port>=0&&T(Box2(34,size.y-84,212,51).has_point(pt))){
			app.sound_.play("tap");
			app.front_.open("port",0);
			return tobool(true);
		}
		return tobool(false);
	}

	public override Var _draw()
	{
		if(!T(_live()))return default;
		Var st=Time.get_ticks_usec();
		center=size*0.5;
		screen=Box2(Vector2.ZERO,size);
		mini_at=Vec2(size.x-132,129);
		gauges=Box2();
		if(T(net.training)&&In(net.sea.lesson,A(3,8))&&T(app.aids)){
			Var goal_pos=net.sea.training_goal();
			for(long _j=0,_je=40;_j<_je;_j++){
				Var j=_j;
				Var p=stage.screen_pos(goal_pos+Vector2.RIGHT.rotated(TAU*j/40)*(net.sea.lesson==8?((Var)7):((Var)4)),0.23);
				Var q=stage.screen_pos(goal_pos+Vector2.RIGHT.rotated(TAU*(j+0.74)/40)*(net.sea.lesson==8?((Var)7):((Var)4)),0.23);
				if(T(screen.has_point(p))&&T(screen.has_point(q)))draw_line(p,q,UiInk.GOLD,3,true);
			}
		}
		_world_labels(Me);
		if(!T(net.training))_duck_label(Me);
		_course(Me);
		_boss(Me);
		_vignette(Me);
		_action(Me);
		if(compact)DrawCompact(Me);
		else _guide(Me);
		_bout(Me);
		_calls(Me);
		if(In(me.deck,v.ships))_instruments(Me,v.ships[me.deck]);
		if(T(net.training)&&net.sea.lesson>=4)_lesson(Me);
		else if(!compact&&(!T(net.training)||T(app.aids)))_cam_label(Me);
		if(v.respawn<=0){
			if(In(me.deck,v.ships)&&!T(net.training))_gunsight(Me,v.ships[me.deck]);
			else if(T(me.get("handgun",false))&&me.deck==0&&!In(me.state_,A(5,6,7,9,10))){
				Var aim=(T(app.cam_lock)?stage.camera.yaw:stage.aim(get_viewport().get_mouse_position(),v));
				Var victim=SimBook.northstar(net.world,v.mobs,me.p,me.y,SimBook.fwd(aim));
				if(!T(victim.is_empty())&&!T(v.safe_)){
					Var pos=stage.screen_pos(victim.p,victim.y+1.12);
					if(T(screen.has_point(pos))){
						draw_circle(pos,17.0,UiInk.INK,false,4.0,true);
						draw_arc(pos,17.0,-PI*0.5,-PI*0.5+TAU*(1.0-v.attack_/1.18),40,UiInk.GOLD,2.0,true);
						draw_circle(pos,2.4,UiInk.AQUA);
					}
				}
				else if(T(app.cam_lock))_crosshair(Me);
			}
			else if(T(app.options.ego)&&T(app.cam_lock)&&!T(me.helm_))_crosshair(Me);
		}
		prof_parent+=Time.get_ticks_usec()-st;
		return default;
	}

	// Ego-Perspektive: kleines Fadenkreuz, beim Angriff kurz geweitet.
	public Var _crosshair(Var c)
	{
		Var gap=3.0+4.0*clampf(me.act/0.3,0.0,1.0);
		Var col=Col(1,1,1,0.82);
		Var dark=Col(0,0,0,0.45);
		foreach(Var d in Iter(A(Vector2.RIGHT,Vector2.LEFT,Vector2.UP,Vector2.DOWN))){
			c.draw_line(center+d*gap,center+d*(gap+6.0),dark,3.0,true);
			c.draw_line(center+d*gap,center+d*(gap+6.0),col,1.4,true);
		}
		c.draw_circle(center,1.6,col);
		return default;
	}

	// Genau dieselbe Seite, Weite und Zielhilfe wie die sichtbare Geschützbahn.
	public Var _gunsight(Var c,Var ship)
	{
		Var cam=stage.camera;
		if(!T(cam.gunnery)||me.get("gun",0)<=0){
			if(T(app.options.ego)&&T(app.cam_lock)&&!T(me.helm_))_crosshair(c);
			return default;
		}
		Var locked=cam.lock_!=Vector2.INF;
		Var target=(T(locked)?cam.lock_:cam.impact_);
		Var point=stage.screen_pos(target,1.35);
		if(!T(screen.grow(-32).has_point(point)))return default;
		Var reload=ship.reload[(cam.gun_side<0?((Var)0):((Var)1))];
		Var charge=clampf(1.0-reload/SimBook.GUN_RELOAD,0.0,1.0);
		Var safe=net.world.safe(ship.p);
		Var color=(T(safe)||reload>0?MUTED:(T(locked)?UiInk.AQUA:UiInk.GOLD));
		Var radius=15.0+(1.0-charge)*6.0;
		c.draw_arc(point,radius,0.0,TAU,48,UiInk.alpha(UiInk.INK,0.86),5.0,true);
		c.draw_arc(point,radius,-PI*0.5,-PI*0.5+TAU*charge,48,color,2.3,true);
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var axis=Vector2.RIGHT.rotated(j*PI*0.5);
			c.draw_line(point+axis*(radius-4.0),point+axis*(radius+5.0),UiInk.INK,4.0,true);
			c.draw_line(point+axis*(radius-4.0),point+axis*(radius+5.0),color,1.65,true);
		}
		c.draw_circle(point,2.3,color);
		Var text=(cam.gun_side<0?((Var)"Backbord"):((Var)"Steuerbord"))+"  ·  "+SimBook.format_distance(cam.muzzle_.distance_to(target));
		if(T(safe))text+="  ·  Gesichert";
		else if(reload>0.0)text+=SimBook.figures("  ·  %.1f s",reload);
		else if(T(locked))text+="  ·  Im Visier";
		Var w=UiInk.BOLD.get_string_size(text,0,-1,14).x+18.0;
		Var rect=Box2(point+Vec2(-w*0.5,radius+8.0),Vec2(w,24.0));
		UiInk.plate(c,rect,BG,UiInk.alpha(color,0.5),5.0);
		UiInk.lettering(c,text,rect.get_center(),14,color,UiInk.BOLD,1);
		return default;
	}

	public Var _cam_label(Var c)
	{
		if(v.respawn>0||!T(_action_info().is_empty()))return default;
		if(T(me.helm_)&&(!In(me.deck,v.ships)||!In(me.deck,net.meta_)))return default;
		Var label=(T(app.cam_lock)?((Var)("Z  Maus freigeben   ·   F5  Ansicht")):((Var)("Z  Umschauen   ·   F5  Ansicht")));
		if(me.deck==0&&T(app.options.tutorial_)&&T(d.quest.get("intro",false))&&T(UiNavigation.ongoing(d.quest))&&net.world.at(me.p)==d.quest.target_&&!In(me.state_,A(5,6))){
			label=((Var)("WASD   Zur Truhe   ·   %s"))%SimBook.format_distance(me.p.distance_to(net.world.islands[d.quest.target_].cache));
		}
		if(T(me.helm_)&&In(me.deck,v.ships)){
			Var s=v.ships[me.deck];
			if(T(s.line_))label=((Var)("Festgemacht   ·   %s  Leinen los   ·   G  An Land"))%_key(8);
			else if(s.winch!=0)label=(s.winch<0?((Var)("Anker wird gelichtet …")):((Var)("Kette läuft aus …")));
			else if(T(s.anchor))label=(absf(s.speed)>0.01?((Var)("Anker greift …")):((Var)("Anker hält   ·   %s halten"))%_key(6));
			else{
				Var port=(T(net.training)?((Var)0):v.port);
				if(port>=0){
					Var off=s.p-net.world.dock(port);
					Var gap=absf(off.x)-1.85-SimBook.WIDTH[net.meta_[me.deck].hull_]*0.5;
					Var angle=rad_to_deg(asin(absf(sin(s.yaw))));
					label=SimBook.figures("%s  Festmachen   ·   Kai %.1f m   ·   quer %.1f m   ·   %.0f°   ·   Segel %d",A(_key(8),absf(off.y),maxf(0,gap),angle,s.sail_));
				}
			}
			if(!T(net.training)&&T(d.assist)&&s.sail_>0&&s.winch==0&&!T(s.line_)&&!T(s.anchor)){
				if(T(s.rig.get("rowing",false)))label=((Var)("Crew rudert   ·   Ausdauer %d %%"))%ceili(v.stamina);
				else if(v.port<0)label=(v.stamina>24?((Var)("Umschalt   Ruderschub   ·   F5   Ansicht")):((Var)("Crew erholt sich …")));
			}
		}
		if(!T(net.training)&&T(me.helm_)&&T(d.assist)&&T(v.ships.has(me.deck))){
			if(T(app.pilot.active_))label="Lotse  ·  "+UiInk.fit(app.pilot.name_,UiInk.BOLD,14,230)+((Var)("  ·  N oder %s zum Übernehmen"))%_wheel_keys();
			else if(T(UiNavigation.can_deliver(net)))label="N   Belohnung abholen";
			else if(T(v.ships[me.deck].anchor)&&!T(goal.is_empty())&&goal.p.distance_to(me.p)<36)label="Anker liegt   ·   G   An Land gehen";
			else if(!T(goal.is_empty())&&v.ships[me.deck].winch==0&&!T((v.ships[me.deck].rig).rowing)){
				if(T(goal.get("duel",false))||T(goal.get("at_sea",false))&&me.p.distance_to(goal.p)<85.0)label="5   Zum Geschütz    ·    F   Zurück ans Ruder";
				else if(v.port<0)label=((Var)("N   Lotse zum Ziel    ·    %s   Bremsen    ·    Umschalt   Rudern"))%_key(3);
			}
		}
		if(T(me.helm_)&&!T(v.focus.is_empty())&&v.focus[0]=="grapple")label=_key(7)+"   Enterhaken werfen";
		if(T(net.training)&&T(me.helm_)){
			Var sim=net.sea;
			Var ship=v.ships[me.deck];
			Var tip=((Var)("Steg links lassen   ·   %s bei 23 m antippen   ·   %s zum Festmachen"))%A(_key(3),_key(8));
			Var delta=sim.training_goal()-ship.p;
			if(sim.lesson==3){
				Var dist=delta.length();
				label=SimBook.figures("Zum Ziel %.1f m   ·   Fahrt %.1f m/s   ·   Radius 4 m",A(dist,absf(ship.speed)));
				Var ahead=delta.dot(SimBook.fwd(ship.yaw));
				tip="Segel 1 halten   ·   Bei 23 m mit S auf 0 gehen";
				if(ship.sail_>1)tip="S antippen   ·   Auf Segel 1 reduzieren";
				else if(ship.sail_<0)tip="W antippen   ·   Rückwärtsfahrt beenden";
				else if(ship.sail_==1&&dist<=24)tip="Jetzt S kurz antippen   ·   Segel bergen";
				else if(ship.sail_==0){
					if(absf(ship.speed)>1.2)tip="Auslaufen lassen   ·   Erst unter 1,2 m/s ankern";
					else if(dist<=4)tip=((Var)("Im Kreis   ·   %s halten"))%_key(6);
					else if(ship.speed==0)tip="Noch zu weit   ·   Mit W vorsichtig Fahrt aufnehmen";
					else {tip="Auslaufen lassen   ·   Bis in den Kreis warten";}
				}
				if(ahead<(-4))tip="Ziel passiert   ·   N für neuen Anlauf";
				if(ship.winch>0||T(ship.anchor))tip="Kette läuft aus   ·   Restfahrt beobachten";
				if(sim.result!="")label=sim.result;
				{
					Var t1_=sim.drill_stage;
					if(t1_==1)tip=SimBook.figures("Anker hält   ·   %.1f / 4 s",sim.hold_time);
					else if(t1_==2)tip=((Var)("Halt bestätigt   ·   %s halten"))%_key(6);
					else if(t1_==3)tip="Anker frei   ·   Übung bestanden   ·   N für neuen Anlauf";
					else if(t1_==4)tip="Außerhalb des Zielkreises   ·   N für neuen Anlauf";
					else if(t1_==5)tip="Fehlversuch   ·   Im Kreis bei Segel 0 und ≤ 1,2 m/s werfen   ·   N";
				}
				if(ship.winch<0)tip="Anker wird gelichtet …";
			}
			else{
				if(sim.lesson==2){
					Var estimate=delta.x-(sin(ship.yaw)*ship.speed+0.03)*maxf(0,-delta.y)/maxf(0.5,cos(ship.yaw)*ship.speed);
					tip="Wind aus SW · C mittschiffs   ·   "+(estimate>1?((Var)("D kurz nach rechts")):(estimate<(-1)?((Var)("A kurz nach links")):((Var)("Kurs halten"))));
				}
				if(absf(delta.y)<(sim.lesson==2?((Var)28):((Var)23))){
					tip=(ship.sail_>0?((Var)("S auf Segel 0   ·   X unter 1,2 m/s")):((Var)("X zum Festmachen   ·   Winkel und Abstand prüfen")));
				}
				if(delta.y>6)tip="Liegeplatz passiert   ·   Rückwärts korrigieren oder N";
				{
					Var t2_=sim.drill_stage;
					if(t2_==1)tip=sim.result;
					else if(t2_==2)tip=SimBook.figures("Rückwärts nach Süden   ·   noch %.1f m bis frei",maxf(0,23+delta.y));
					else if(t2_==3)tip="Fahrwasser frei   ·   "+sim.result;
				}
				if(ship.winch!=0||T(ship.anchor))tip="Anlegen nur mit freiem Anker";
				if(sim.drill_stage==2)label=((Var)("%s   Rückwärtsfahrt   ·   N   Neuer Anlauf"))%_key(3);
				if(sim.drill_stage==3)label="N   Wiederholen   ·   1 / 2 / 3   Übung wählen";
			}
			UiInk.plate(c,Box2(center.x-293,size.y-164,586,31),BG,UiInk.GOLD,6);
			UiInk.lettering(c,tip,Vec2(center.x,size.y-149),15,UiInk.PALE,UiInk.BOLD,1);
		}
		Var lw=UiInk.BOLD.get_string_size(label,0,-1,14).x+28;
		Var lr=Box2(center.x-lw*0.5,size.y-128,lw,28);
		UiInk.plate(c,lr,GLASS,UiInk.alpha(UiInk.AQUA,0.7),6);
		UiInk.lettering(c,label,lr.get_center(),14,UiInk.AQUA,UiInk.BOLD,1);
		return default;
	}

	public Var _overlay(Var c)
	{
		if(!T(_live()))return default;
		if(T(app.options.stats)){
			Var fps=Engine.get_frames_per_second();
			Var status=SimBook.figures("%d FPS  ·  %d ms  ·  ↑ %.1f  ↓ %.1f kB/s",A(fps,net.stats.ping,net.stats.send_/1000.0,net.stats.receive/1000.0));
			UiInk.lettering(c,status,Vec2(size.x-35,size.y-113),15,UiInk.CREAM,UiInk.BOLD,2,-1,1.0);
		}
		if(app.time<save_until)UiInk.icon(c,"save",Vec2(size.x-50,39),23,UiInk.AQUA);
		if(v.respawn>0&&T(v.get("downed",false))){
			c.draw_rect(screen,Col("2a060a6e"));
			UiInk.lettering(c,"Bewusstlos",center-Vec2(0,52),34,UiInk.RED,UiInk.title_font,1,-1,0.95);
			UiInk.lettering(c,"Deine Crew kann dich mit E retten",center-Vec2(0,10),19,UiInk.CREAM,UiInk.BOLD,1,-1,0.95);
			UiInk.lettering(c,"Rettung am Heimathafen in "+str(ceili(v.respawn))+" s",center+Vec2(0,26),16,MUTED,UiInk.BOLD,1,-1,0.9);
		}
		else if(v.respawn>0){
			c.draw_rect(screen,Col("06182592"));
			UiInk.lettering(c,"Rettung am Heimathafen",center-Vec2(0,40),31,UiInk.PALE,UiInk.title_font,1,-1,0.95);
			UiInk.lettering(c,str(ceili(v.respawn)),center+Vec2(0,31),46,UiInk.CREAM,UiInk.title_font,1,-1,0.89);
		}
		return default;
	}

	public Var _self(Var c)
	{
		if(!T(_live()))return default;
		Var p=Vec2(71,73);
		Var r=Box2(69,34,258,79);
		UiInk.plate(c,r,BG,EDGE,8.0,1.32);
		c.draw_circle(p,46.0,BG,true,-1,true);
		for(long _j=0,_je=2;_j<_je;_j++){
			Var j=_j;
			c.draw_circle(p,43.0-j*4,(!T(j)?UiInk.GOLD:UiInk.BRASS),false,1.23,true);
		}
		Var lv=SimBook.level(d.xp);
		Var progress=(lv<50?tofloat(d.xp-SimBook.threshold(lv))/(SimBook.threshold(lv+1)-SimBook.threshold(lv)):((Var)1.0));
		if(progress>0.004)c.draw_arc(p,41,-PI*0.5,-PI*0.5+TAU*progress,54,UiInk.AQUA,2.64,true);
		UiInk.icon(c,"pirate",p-Vec2(0,7),37,UiInk.PALE);
		UiInk.lettering(c,str(lv),p+Vec2(0,21),17,UiInk.PALE,UiInk.BOLD,1);
		Var hp=SimBook.vitality(d);
		Var main_col=(me.life>hp*0.32?Col("ce554c"):Col("f37a5a"));
		UiInk.lettering(c,UiInk.fit(d.name_,UiInk.BOLD,18,119),Vec2(122,53),18,UiInk.CREAM);
		UiInk.lettering(c,((Var)("%d / %d"))%A(me.life,hp),Vec2(311,53),14,MUTED,UiInk.BOLD,2);
		UiInk.bar(c,Box2(120,66,192,14),tofloat(me.life)/hp,main_col);
		UiInk.bar(c,Box2(120,83,192,10),v.stamina/100.0,UiInk.AQUA);
		if(!T(net.training)){
			Var satiety=v.get("hunger",100.0);
			Var food_color=(satiety<=30.0?UiInk.RED:UiInk.GOLD);
			UiInk.icon(c,"food",Vec2(127,102),13,food_color);
			UiInk.bar(c,Box2(140,97,172,10),satiety/100.0,food_color);
		}
		UiInk.plate(c,Box2(39,122,128,34),BG,UiInk.alpha(UiInk.GOLD,0.48),6);
		UiInk.icon(c,"gold",Vec2(59,139),21,UiInk.GOLD);
		UiInk.lettering(c,str(d.gold),Vec2(78,139),17,UiInk.PALE);
		if(v.air<99.5){
			UiInk.plate(c,Box2(176,122,151,34),BG,UiInk.COOL,5);
			UiInk.icon(c,"wave",Vec2(195,139),19,UiInk.COOL);
			UiInk.bar(c,Box2(212,134,103,10),v.air/100.0,UiInk.COOL);
		}
		else if(T(v.safe_)){
			UiInk.plate(c,Box2(174,122,153,34),BG,UiInk.alpha(UiInk.AQUA,0.55),6);
			UiInk.icon(c,"shield",Vec2(193,139),19,UiInk.AQUA);
			UiInk.lettering(c,"Schutzzone",Vec2(213,139),15,UiInk.AQUA);
		}
		else if(SimBook.points(d)>0){
			UiInk.plate(c,Box2(174,122,153,34),BG,EDGE,6);
			UiInk.lettering(c,"+"+SimBook.plural(SimBook.points(d),"Talent","Talente")+"   [I]",Vec2(193,139),15,UiInk.PALE);
		}
		return default;
	}

	// Randglühen: roter Puls bei wenig Leben oder Treffer, blaue Tiefe unter Wasser.
	public Var _vignette(Var c)
	{
		Var hp=maxf(1.0,SimBook.vitality(d));
		Var ratio=tofloat(me.life)/hp;
		Var low=clampf((0.34-ratio)/0.34,0.0,1.0);
		Var flash=clampf(1.0-(age-hurt_at)/0.4,0.0,1.0);
		Var pain=maxf(low*(0.55+0.45*sin(age*5.2)),flash);
		if(pain>0.01){
			for(long _i=0,_ie=8;_i<_ie;_i++){
				Var i=_i;
				c.draw_rect(screen.grow(-i*11.0),UiInk.alpha(UiInk.RED,pain*0.4*(1.0-i/8.0)),false,12.0);
			}
		}
		if(v.air<99.5){
			Var depth=clampf((99.5-v.air)/99.5,0.0,1.0);
			for(long _i2=0,_i2e=6;_i2<_i2e;_i2++){
				Var i2=_i2;
				c.draw_rect(screen.grow(-i2*12.0),UiInk.alpha(UiInk.COOL,(0.14+depth*0.22)*(1.0-i2/6.0)),false,13.0);
			}
		}
		return default;
	}

	// Keep life, stamina, hunger, air, position and the ship's condition readable at sea.
	void DrawCompact(Var c)
	{
		Var hp=maxi(1,SimBook.vitality(d));
		Var food=v.get("hunger",100.0);
		Var air=v.get("air",100.0);
		Var status=Vec2(29,25);
		UiInk.plate(c,Box2(status,Vec2(237,air<99.5?89:65)),GLASS,EDGE,8);
		UiInk.icon(c,"heart",status+Vec2(24,22),20,UiInk.RED);
		UiInk.bar(c,Box2(status+Vec2(43,15),Vec2(132,12)),me.life/hp,UiInk.RED);
		UiInk.lettering(c,str(ceili(me.life)),status+Vec2(220,21),15,UiInk.CREAM,UiInk.BOLD,2);
		UiInk.icon(c,"food",status+Vec2(24,45),16,food<=30?UiInk.RED:UiInk.GOLD);
		UiInk.bar(c,Box2(status+Vec2(43,40),Vec2(83,9)),food/100.0,food<=30?UiInk.RED:UiInk.GOLD);
		UiInk.bar(c,Box2(status+Vec2(135,40),Vec2(85,9)),v.stamina/100.0,UiInk.AQUA);
		if(air<99.5){
			UiInk.icon(c,"wave",status+Vec2(24,68),18,UiInk.COOL);
			UiInk.bar(c,Box2(status+Vec2(43,63),Vec2(177,10)),air/100.0,UiInk.COOL);
		}
		Var place=Vec2(size.x-288,25);
		UiInk.plate(c,Box2(place,Vec2(234,65)),GLASS,EDGE,8);
		UiInk.lettering(c,UiInk.fit(net.world.location(me.p),UiInk.BOLD,17,210),place+Vec2(117,21),17,UiInk.PALE,UiInk.BOLD,1);
		Var sky=SimBook.hm(v.clock)+"  ·  "+SimBook.WEATHERS[v.weather];
		UiInk.lettering(c,sky,place+Vec2(117,45),15,UiInk.SUB,UiInk.TEXT,1);
		if(!In(me.deck,v.ships))return;
		Var boat=v.ships[me.deck];
		Var meta=net.meta_.get(boat.id,D());
		if(T(meta.is_empty()))return;
		Var panel=Vec2(29,size.y-94);
		UiInk.plate(c,Box2(panel,Vec2(260,66)),GLASS,EDGE,8);
		UiInk.icon(c,"sail",panel+Vec2(24,22),23,UiInk.GOLD);
		Var state=boat.winch!=0?((Var)"Ankerwinde"):T(boat.anchor)?((Var)"Anker"):T(boat.line_)?((Var)"Leinen"):boat.sail_<0?((Var)"Rückwärts"):"Segel "+str(boat.sail_)+"/3";
		UiInk.lettering(c,state,panel+Vec2(45,22),16,UiInk.CREAM);
		UiInk.lettering(c,SimBook.figures("%.1f kn",(boat.rig.vel-boat.rig.current).length()/SimSailing.KN),panel+Vec2(242,22),17,UiInk.AQUA,UiInk.BOLD,2);
		UiInk.bar(c,Box2(panel+Vec2(16,43),Vec2(146,10)),tofloat(boat.hp)/meta.max_hp_,boat.hp<meta.max_hp_*0.3?UiInk.RED:Col("de934b"));
		for(int k=0;k<2;k++)UiInk.bar(c,Box2(panel+Vec2(173+37*k,43),Vec2(34,10)),1.0-boat.reload[k]/SimBook.GUN_RELOAD,UiInk.GOLD);
	}

	public Var _course(Var c)
	{
		Var mid=Vec2(center.x,46);
		Var half=207.0;
		Var heading=stage.camera.yaw;
		UiInk.plate(c,Box2(mid-Vec2(half+10,23),Vec2(2*half+20,46)),GLASS,UiInk.alpha(UiInk.BRASS,0.71),13,1.15);
		Var step=TAU/48.0;
		Var first=ceili((heading-half/155.0)/step);
		Var last=floori((heading+half/155.0)/step);
		for(long _kk=L(first),_kke=L(last+1);_kk<_kke;_kk++){
			Var kk=_kk;
			Var k=posmod(kk,48);
			Var theta=kk*step;
			Var x=(theta-heading)*155.0;
			Var loc=mid+Vec2(x,0);
			if(k%6==0)UiInk.lettering(c,SimBook.compass(theta),loc-Vec2(0,3),17,(k==0?UiInk.GOLD:UiInk.CREAM),UiInk.BOLD,1,-1,0.74);
			else {c.draw_line(loc+Vector2.UP*(k%3==0?((Var)7):((Var)3)),loc+Vector2.DOWN*3,UiInk.alpha(MUTED,0.89),1.3,true);}
		}
		UiInk.diamond(c,mid+Vector2.UP*22,5.8,UiInk.PALE);
		if(T(goal.is_empty()))return default;
		Var origin=(T(me.helm_)&&In(me.deck,v.ships)?v.ships[me.deck].p:me.p);
		Var gap=wrapf(SimBook.heading(goal.p-origin)-heading,-PI,PI);
		Var dx=clampf(gap*155.0,-half,half);
		Var col=goal.col;
		Var top=mid+Vec2(dx,19.5);
		UiNavigation.place(c,top,(gap<(-1.35)?((Var)"left"):(gap>1.35?((Var)"right"):goal.icon_)),col,11);
		if(origin.distance_to(goal.p)>5){
			Var dist=SimBook.format_distance(goal.p.distance_to(origin));
			Var label=UiInk.fit(goal.title_,UiInk.BOLD,15,222)+"   ·   "+dist;
			// Only estimate a time while actually making headway towards a fixed destination.
			if(T(app.pilot.active_)&&!T(goal.get("at_sea",false))&&T(me.helm_)&&In(me.deck,v.ships)){
				Var boat=v.ships[me.deck];
				Var approach=boat.rig.vel.dot(origin.direction_to(goal.p));
				Var remaining=goal.p.distance_to(origin);
				if(remaining>50&&approach>1.3&&approach>boat.rig.vel.length()*0.8){
					int secs=5*(int)roundi(remaining/approach/5.0).I;
					if(secs>=5&&secs<=5400)label+="   ·   ca. "+(secs<60?secs+" s":secs/60+":"+(secs%60).ToString("00")+" min");
				}
			}
			Var w=UiInk.BOLD.get_string_size(label,0,-1,15).x+27;
			Var p=mid+Vec2(0,43);
			UiInk.plate(c,Box2(p-Vec2(w*0.5,13),Vec2(w,26)),BG,UiInk.alpha(col,0.54),5);
			UiInk.lettering(c,label,p,15,col,UiInk.BOLD,1);
		}
		return default;
	}

	public Var _mini(Var c)
	{
		if(!T(_live()))return default;
		Var p=mini_at;
		Var scale_m=(T(me.helm_)?((Var)0.38):((Var)0.63));
		if(me.state_==6)scale_m=1.28;
		Var heading=stage.camera.yaw;
		c.draw_circle(p,100,BG,true,-1,true);
		c.draw_circle(p,85,INNER_SEA,true,-1,true);
		UiInk.rose(c,p,79,UiInk.alpha(UiInk.CREAM,0.11),-heading);
		if(mini_world!=net.world||mini_ids!=mini_ids_key||scale_m!=mini_scale||me.p.distance_to(mini_center)>1.1)_build_mini(scale_m);
		foreach(Var id in Iter(mini_ids)){
			Var a=net.world.islands[id];
			Var rel=((a.p-me.p)).rotated(-heading)*scale_m;
			Var dist=rel.length();
			Var r=a.r*scale_m;
			if(dist>r*1.35+86)continue;
			Var entry=mini_shape.get(id);
			if(entry!=Nil&&!T(entry.is_empty())){
				c.draw_set_transform(p+rel,-heading,Vector2.ONE);
				foreach(Var poly in Iter(entry))c.draw_colored_polygon(poly[1],poly[0]);
				c.draw_set_transform(Vector2.ZERO,0.0,Vector2.ONE);
			}
			if(dist<72&&(a.kind==0||T(a.landmark)))UiNavigation.place(c,p+rel,(a.kind==0?((Var)"anchor"):((Var)"star")),UiInk.GOLD,9.3);
		}
		foreach(Var other in Iter(v.players.values())){
			if(me.id==other.id)continue;
			Var rel2=((other.p-me.p)).rotated(-heading)*scale_m;
			if(rel2.length()<78)c.draw_circle(p+rel2,3.8,UiInk.AQUA,true,-1,true);
		}
		foreach(Var npc in Iter(v.mobs.values())){
			Var rel3=((npc.p-me.p)).rotated(-heading)*scale_m;
			if(rel3.length()<79)UiInk.diamond(c,p+rel3,(In(npc.kind,A(0,4,5))?((Var)3):((Var)4.7)),(npc.kind!=2?UiInk.RED:UiInk.PALE));
		}
		foreach(Var e in Iter(v.get("escorts",D()).values())){
			Var rel6=((e.p-me.p)).rotated(-heading)*scale_m;
			if(rel6.length()<79)UiInk.diamond(c,p+rel6,4.7,e.owner_==me.id?UiInk.AQUA:UiInk.PALE);
		}
		if(In(me.id,v.ships)&&me.deck!=me.id){
			Var delta=((v.ships[me.id].p-me.p)).rotated(-heading)*scale_m;
			if(delta.length()>8)UiNavigation.place(c,p+delta.limit_length(75),"sail",UiInk.PALE,8.7);
		}
		if(!T(net.training)&&me.deck>0&&d.get("ducks",0)!=SimBook.FLOCK){
			foreach(Var i in Iter(SimBook.DUCKS.size())){
				if(T(d.get("ducks",0)&(Shl(1,i)))||goal.get("duck",-1)==i)continue;
				Var rel4=((SimBook.DUCKS[i].p-me.p)).rotated(-heading)*scale_m;
				if(rel4.length()>15.0&&rel4.length()<70.0)UiNavigation.place(c,p+rel4,"duck",UiInk.GOLD,8.0);
			}
		}
		if(!T(goal.is_empty())){
			Var rel5=((goal.p-me.p)).rotated(-heading)*scale_m;
			if(rel5.length()>3)UiNavigation.place(c,p+rel5.limit_length(76),goal.icon_,goal.col,9.6);
		}
		UiNavigation.arrow(c,p,me.yaw-heading,8,Color.WHITE);
		foreach(Var j in Iter(A(85.5,96.0,99.0)))c.draw_circle(p,j,(j!=96.0?EDGE:UiInk.GOLD),false,1.12,true);
		c.draw_set_transform(p,-heading,Vector2.ONE);
		foreach(Var seg in Iter(mini_ticks))c.draw_line(seg[0],seg[1],UiInk.GOLD,1.35,true);
		c.draw_set_transform(Vector2.ZERO,0.0,Vector2.ONE);
		Var north=p+Vector2.UP.rotated(-heading)*93.0;
		c.draw_circle(north,11,UiInk.INK,true,-1,true);
		UiInk.lettering(c,"N",north,15,UiInk.PALE,UiInk.BOLD,1);
		// Windrichtungspfeil am Kompassrand (zeigt wohin der Wind treibt).
		Var wind_dir=Vector2.UP.rotated(v.get("wind",0.0)-heading);
		Var wp=p+wind_dir*77.0;
		Var ws=wind_dir.orthogonal();
		c.draw_colored_polygon(Pack2(A(wp+wind_dir*6.5,wp-wind_dir*3.5+ws*4.5,wp-wind_dir*3.5-ws*4.5)),UiInk.alpha(UiInk.AQUA,0.9));
		UiInk.keycap(c,"M",p+Vec2(73,72),26,24);
		Var name=net.world.location(me.p);
		Var w=clampf(UiInk.BOLD.get_string_size(name,0,-1,17).x+46,180,244);
		UiInk.plate(c,Box2(p+Vec2(-w*0.5,109),Vec2(w,57)),BG,EDGE,8);
		UiInk.lettering(c,UiInk.fit(name,UiInk.BOLD,17,w-15),p+Vec2(0,126),17,UiInk.PALE,UiInk.BOLD,1);
		Var desc=SimBook.hm(v.clock)+"   ·   "+SimBook.WEATHERS[v.weather];
		UiInk.lettering(c,desc,p+Vec2(0,150),15,MUTED,UiInk.TEXT,1);
		if(v.players.size()>1){
			Var crews=D();
			Var downed=0;
			foreach(Var other2 in Iter(v.players.values())){
				crews[(other2.id==me.id?net.info.crew_:net.meta_.get(other2.id,D()).get("crew",-1))]=true;
				if(other2.life<=0&&other2.state_==10)downed+=1;
			}
			Var tally=((Var)("%s   ·   %s   ·   %d K.O."))%A(SimBook.plural(crews.size(),"CREW","CREWS"),SimBook.plural(v.players.size(),"PIRAT","PIRATEN"),downed);
			UiInk.plate(c,Box2(p+Vec2(-w*0.5,174),Vec2(w,25)),GLASS,UiInk.alpha(UiInk.BRASS,0.34),5);
			UiInk.lettering(c,UiInk.fit(tally,UiInk.BOLD,12,w-8),p+Vec2(0,187),12,MUTED,UiInk.BOLD,1);
		}
		return default;
	}

	// Aufbereitete Inselpolygone der Minikarte (Küstenlinie, Zuschnitt, Triangulierung).
	public Var _build_mini(Var scale_m)
	{
		scale_m=tofloat(scale_m);
		mini_world=net.world;
		mini_ids_key=mini_ids.duplicate();
		mini_scale=scale_m;
		mini_center=me.p;
		mini_shape.clear();
		foreach(Var id in Iter(mini_ids)){
			Var a=net.world.islands[id];
			Var rel=(a.p-mini_center)*scale_m;
			Var dist=rel.length();
			Var r=a.r*scale_m;
			if(dist>r*1.35+86.0)continue;
			Var entry=A();
			for(long _i=0,_ie=2;_i<_ie;_i++){
				Var i=_i;
				Var pts=UiNavigation.coastline(a,rel,r*(i==0?((Var)1.0):((Var)0.81)),32);
				Var color=(i==0?OVER_ISLAND:Col(UiNavigation.HUES[a.region_]));
				Var polys=(dist+r*1.35>85.0?Geometry2D.intersect_polygons(pts,disc):A(pts));
				foreach(Var _poly in Iter(polys)){
					Var poly=_poly;
					if(poly.size()<3)continue;
					if(T(Geometry2D.triangulate_polygon(poly).is_empty()))continue;
					foreach(Var k in Iter(poly.size()))poly[k]-=rel;
					entry.append(A(color,poly));
				}
			}
			if(!T(entry.is_empty()))mini_shape[id]=entry;
		}
		return default;
	}

	public Var _journal(Var c)
	{
		if(!T(_live()))return default;
		if(T(net.training)){
			Var lesson=net.sea.lesson;
			if(lesson>=4||!T(app.aids))return default;
			UiInk.plate(c,Box2(33,178,301,218),GLASS,UiInk.alpha(UiInk.GOLD,0.64),7);
			UiInk.lettering(c,"Manöver   /   "+str(net.sea.drills)+" geschafft",Vec2(50,203),18,UiInk.PALE,UiInk.title_font);
			Var choices=A("1   Ostseite ohne Seitenwind","2   Westseite mit Seitenwind","3   Ankern im Zielkreis");
			for(long _i=0,_ie=3;_i<_ie;_i++){
				Var i=_i;
				UiInk.lettering(c,choices[i],Vec2(52,237+i*25),16,(lesson==i+1?UiInk.GOLD:UiInk.CREAM));
			}
			c.draw_line(Vec2(51,310),Vec2(312,310),EDGE,1);
			Var help=(lesson!=3?A("Quer ≤ 2,55 m   ·   Winkel ≤ 18°","Segel 0   ·   X bei ≤ 1,2 m/s"):A("Segel 0   ·   Fahrt ≤ 1,2 m/s","Leer   ·   4 s halten, dann lichten"));
			for(long _i2=0,_i2e=2;_i2<_i2e;_i2++){
				Var i2=_i2;
				UiInk.lettering(c,help[i2],Vec2(52,329+i2*23),16,UiInk.AQUA);
			}
			UiInk.lettering(c,"N   Neustart     ·     F5   Ansicht",Vec2(52,377),15,UiInk.CREAM);
			return default;
		}
		if(T(UiNavigation.building(d))){
			_build_journal(c);
			return default;
		}
		Var y=_quest_box(c);
		if(T(_tale_shown()))y=_tale_box(c,y);
		if(!T(d.get("order",D()).is_empty()))_order_box(c,y);
		return default;
	}

	public Var _quest_bottom(Var tips,Var active)
	{
		tips=tobool(tips);active=tobool(active);
		if(!T(active)&&!T(tips)&&!(v.port>=0))return tofloat(178.0);
		Var bottom=178.0+(T(tips)?((Var)150.0):((Var)84.0))+13.0;
		if(!T(v.@event.is_empty())&&!T(v.@event.claimed))bottom+=52.0;
		return tofloat(bottom);
	}

	public const double TALE_H=78.0;

	// Solange die Karten für Bootsbau und erste Schatzfahrt führen, wäre die Kapitelkarte doppelt.
	public Var _tale_shown()
	{
		Var c=SimTale.now(d);
		return tobool(!T(c.is_empty())&&!T(In(c.kind,A("boat","intro"))));
	}

	// Laufendes Kapitel der Geschichte mit Ziel und Stand.
	public Var _tale_box(Var c,Var y)
	{
		Var now=SimTale.now(d);
		Var got=SimTale.progress(d);
		Var done=got>=now.need;
		UiInk.plate(c,Box2(33,y,294,TALE_H),GLASS,UiInk.alpha(UiInk.GOLD,0.64),7);
		UiInk.icon(c,"compass",Vec2(57,y+22),21,UiInk.GOLD);
		UiInk.lettering(c,now.title_,Vec2(77,y+22),UiTale.room(now.title_,UiInk.BOLD,16,184),UiInk.PALE);
		UiInk.lettering(c,((Var)("%d / %d"))%A(d.story_.chapter+1,SimTale.STORY.size()),Vec2(309,y+22),14,MUTED,UiInk.BOLD,2);
		Var goal=(T(done)?(now["where"]=="home"?"Zu Corvin in die Goldene Möwe":(now["where"]==""?"Geschafft":"Erzähl davon im Gasthaus")):now.goal);
		UiInk.lettering(c,UiInk.fit(goal,UiInk.BOLD,15,265),Vec2(49,y+46),15,(T(done)?UiInk.GOLD:UiInk.CREAM));
		c.draw_rect(Box2(Vec2(49,y+62),Vec2(262,4)),Col("2f4a55"));
		if(got>0)c.draw_rect(Box2(Vec2(49,y+62),Vec2(262*tofloat(got)/now.need,4)),(T(done)?UiInk.GOLD:UiInk.AQUA));
		return tofloat(y+TALE_H+13.0);
	}

	// Fortschritt des Neubaus auf der Helling, unter dem Auftrag.
	public Var _order_box(Var c,Var y)
	{
		y=tofloat(y);
		Var o=d.order;
		Var box=Box2(33,y,294,96);
		UiInk.plate(c,box,GLASS,UiInk.alpha(UiInk.GOLD,0.64),7);
		UiInk.icon(c,"hammer",Vec2(57,y+22),20,UiInk.GOLD);
		UiInk.lettering(c,UiInk.fit("Neubau · "+SimBook.HULLS[o.hull_],UiInk.BOLD,16,190),Vec2(77,y+22),16,UiInk.PALE);
		UiInk.lettering(c,((Var)("%d / %d"))%A(o.stage+1,SimBook.BUILT),Vec2(309,y+22),15,MUTED,UiInk.BOLD,2);
		UiInk.lettering(c,UiInk.fit(SimBook.YARD[o.stage],UiInk.BOLD,15,265),Vec2(49,y+47),15,UiInk.CREAM);
		Var need=SimBook.yard_need(o.hull_,o.stage);
		Var x=49.0;
		foreach(Var item in Iter(need)){
			Var have=mini(toint(o.yard.get(item,0)),need[item]);
			Var label=((Var)("%s %d/%d"))%A(SimBook.GOODS[item],have,need[item]);
			Var w=UiInk.TEXT.get_string_size(label,0,-1,13).x;
			if(x+w>318)break;
			UiInk.lettering(c,label,Vec2(x,y+69),13,(have>=need[item]?UiInk.AQUA:MUTED),UiInk.TEXT);
			x+=w+12;
		}
		foreach(Var i in Iter(SimBook.BUILT)){
			c.draw_rect(Box2(Vec2(52+i*66,y+83),Vec2(60,4)),(i<o.stage?UiInk.GOLD:(i==o.stage?UiInk.AQUA:Col("2f4a55"))));
		}
		return default;
	}

	int IntroStep()
	{
		if(!T(d.quest.get("intro",false)))return 0;
		if(!T(UiNavigation.ongoing(d.quest)))return T(UiNavigation.can_deliver(net))?4:3;
		if(net.world.at(me.p)!=d.quest.target_)return 1;
		return me.deck==0||In(me.deck,v.ships)&&T(v.ships[me.deck].anchor)?2:1;
	}

	public Var _quest_box(Var c)
	{
		Var q=d.quest;
		Var tips=T(app.options.tutorial_)&&(T(d.intro)||!T(d.quest.is_empty()));
		Var active=!T(q.is_empty());
		if(!T(active)&&!T(tips)&&!(v.port>=0))return tofloat(178.0);
		Var h=(T(tips)?((Var)150):((Var)84));
		Var box=Box2(33,178,294,h);
		UiInk.plate(c,box,GLASS,UiInk.alpha(UiInk.GOLD,0.64),7);
		UiInk.icon(c,"book",Vec2(57,202),22,UiInk.GOLD);
		Var title=(T(d.intro)?((Var)("Erste Schatzfahrt")):(!T(active)?((Var)"Auftragstafel"):SimBook.QUEST[q.type]));
		int step=IntroStep();
		if(step>0)UiInk.lettering(c,step+" / 4",Vec2(280,202),15,UiInk.AQUA,UiInk.BOLD,2);
		UiInk.lettering(c,title,Vec2(77,202),17,UiInk.PALE);
		UiInk.keycap(c,"J",Vec2(304,202),22,21);
		Var action=UiNavigation.description(net.world,q);
		if(step==1)action="Zur Sichelbucht segeln";
		if(step==2)action="Die Truhe am Strand bergen";
		if(step==3)action=me.deck==0?"Mit der Truhe zurück zum Boot":"Den Schatz zum Hafen bringen";
		if(step==4)action="Belohnung abholen";
		UiInk.lettering(c,UiInk.fit(action,UiInk.BOLD,16,265),Vec2(49,239),16,UiInk.CREAM);
		if(T(tips)){
			if(step>0){
				for(int k=0;k<4;k++){
					Var color=k<step-1?UiInk.GOLD:k==step-1?UiInk.AQUA:Col("3b5961");
					c.draw_rect(Box2(49+k*67,257,61,4),color);
				}
			}
			else c.draw_line(Vec2(51,259),Vec2(308,259),UiInk.alpha(UiInk.BRASS,0.62),1);
			Var tip=_tip();
			for(long _i=0,_ie=2;_i<_ie;_i++){
				Var i=_i;
				UiInk.lettering(c,UiInk.fit(tip[i],UiInk.TEXT,16,264),Vec2(49,279+i*23),16,(i==0?UiInk.AQUA:UiInk.CREAM),UiInk.TEXT);
			}
		}
		Var bottom=box.end_.y+13;
		if(!T(v.@event.is_empty())&&!T(v.@event.claimed)){
			Var y=box.end_.y+13;
			UiInk.plate(c,Box2(33,y,294,39),BG,UiInk.alpha(UiInk.RED,0.76),6);
			UiInk.icon(c,"lightning",Vec2(56,y+20),19,UiInk.RED);
			UiInk.lettering(c,SimBook.EVENTS[v.@event.kind],Vec2(77,y+20),16,UiInk.CREAM);
			UiInk.lettering(c,SimBook.format_distance(me.p.distance_to(v.@event.p)),Vec2(309,y+20),15,MUTED,UiInk.BOLD,2);
			bottom=y+52;
		}
		return tofloat(bottom);
	}

	public Var _build_journal(Var c)
	{
		Var box=Box2(33,178,294,150);
		UiInk.plate(c,box,GLASS,UiInk.alpha(UiInk.GOLD,0.64),7);
		if(T(UiNavigation.free_boat(d))&&T(app.options.tutorial_)&&v.port==0){
			UiInk.icon(c,"sail",Vec2(57,202),22,UiInk.GOLD);
			UiInk.lettering(c,"Dein erstes Boot",Vec2(77,202),18,UiInk.PALE);
			UiInk.keycap(c,"J",Vec2(304,202),22,21);
			UiInk.lettering(c,"N   Kostenlose Jolle",Vec2(49,239),17,UiInk.AQUA);
			UiInk.lettering(c,"F   Ans Ruder    ·    N   Losfahren",Vec2(49,263),16,UiInk.CREAM,UiInk.TEXT);
			c.draw_line(Vec2(51,283),Vec2(308,283),UiInk.alpha(UiInk.BRASS,0.62),1);
			UiInk.lettering(c,"E   Am Steg selbst bauen",Vec2(49,305),16,UiInk.GOLD);
			return default;
		}
		UiInk.icon(c,"hammer",Vec2(57,202),22,UiInk.GOLD);
		UiInk.lettering(c,"Dein eigenes Boot",Vec2(77,202),17,UiInk.PALE);
		UiInk.lettering(c,((Var)("%d / %d"))%A(d.build_+1,SimBook.BUILT),Vec2(309,202),15,MUTED,UiInk.BOLD,2);
		UiInk.lettering(c,UiInk.fit(SimBook.BUILD[d.build_][0],UiInk.BOLD,16,265),Vec2(49,233),16,UiInk.CREAM);
		Var need=SimBook.BUILD[d.build_][1];
		Var x=49.0;
		foreach(Var item in Iter(need)){
			Var have=mini(toint(d.yard.get(item,0)),need[item]);
			Var label=((Var)("%s %d/%d"))%A(SimBook.GOODS[item],have,need[item]);
			Var w=UiInk.TEXT.get_string_size(label,0,-1,14).x;
			UiInk.lettering(c,label,Vec2(x,256),14,(have>=need[item]?UiInk.AQUA:MUTED),UiInk.TEXT);
			x+=w+16;
		}
		foreach(Var i in Iter(SimBook.BUILT)){
			Var p=Vec2(52+i*66,276);
			c.draw_rect(Box2(p,Vec2(60,5)),(i<d.build_?UiInk.GOLD:(i==d.build_?UiInk.AQUA:Col("2f4a55"))));
		}
		c.draw_line(Vec2(51,291),Vec2(308,291),UiInk.alpha(UiInk.BRASS,0.62),1);
		UiInk.lettering(c,UiInk.fit(UiNavigation.build_tip(net),UiInk.TEXT,16,265),Vec2(49,310),16,UiInk.AQUA,UiInk.TEXT);
		return default;
	}

	public Var _tip()
	{
		if(me.deck<0)return A("Linksklick   Säbel    Q   Block","E   Plündern   ·   G   Fliehen");
		if(me.get("gun",0)>0)return A("Linksklick   Breitseite feuern","5   Seite wechseln   ·   F   Ruder");
		if(T(app.pilot.active_))return A("Der Lotse steuert.",((Var)("N oder %s   Selbst steuern"))%_wheel_keys());
		if(!T(app.pin_.is_empty())&&T(app.pin_.title_.begins_with("Schmugglerlager"))){
			return (me.deck==0?A("Beim roten Wimpel plündern","Linksklick   Säbel    Q   Block"):A("Zum roten Wimpel","E   Nach dem Kampf plündern"));
		}
		Var q=d.quest;
		if(T(q.is_empty()))return A("J   Auftrag auswählen","B   Hafenübersicht");
		if(T(UiNavigation.can_deliver(net)))return A("N   Belohnung abholen","J   Weitere Aufträge ansehen");
		Var ship=v.ships.get(me.deck,D());
		if(T(me.helm_)&&!T(ship.is_empty())&&ship.winch!=0){
			return (ship.winch>0?A("Der Anker fällt …","Warte kurz, bis er hält."):A("Der Anker wird gelichtet …",_key(2)+"   Segel setzen"));
		}
		if(!T(UiNavigation.ongoing(q))){
			if(T(_intro_return()))return A("F   Direkt zurück ans Ruder","N   Lotse zum Hafen");
			if(me.deck==0)return A("WASD   Zurück zum Boot","F   In der Nähe ans Ruder");
			if(!T(me.helm_))return A("F   Ruder übernehmen","N   Lotse zum Hafen");
			return A((T(d.assist)?((Var)("N   Lotse zum Hafen")):((Var)("Zum goldenen Ziel segeln"))),"N   Im Hafen abgeben");
		}
		if(q.type==6){
			Var stock=UiNavigation.material_stock(net);
			return A(((Var)("%s   %d/%d"))%A(SimBook.GOODS[q.item_],mini(stock,q.amount),q.amount),(stock<q.amount?((Var)("E   Sammeln")):((Var)("N   Im Hafen abgeben"))));
		}
		if(T(me.helm_)&&(q.type==2||q.type==5&&T(goal.get("at_sea",false))))return A("5   Zum Geschütz wechseln","Linksklick   Breitseite feuern");
		if(me.deck==0){
			if(q.type==3&&net.world.at(me.p)==q.target_)return A("Strg   Zum Wrack tauchen","E   Wrack durchsuchen");
			if(In(q.type,A(4,5))&&v.port<0)return A("5   Handkanone ziehen","Linksklick   Angreifen");
			if(q.type==0&&net.world.at(me.p)==q.target_){
				if(In(me.state_,A(5,6)))return A("WASD   Zum Strand schwimmen","Leertaste   Auftauchen");
				return A("WASD   Zur goldenen Truhe","E   Schatz bergen");
			}
			return A("F   Am Steg ans Ruder",(T(d.assist)?((Var)("N   Lotse zum Ziel")):((Var)("F9   Direktruder einschalten"))));
		}
		if(!T(me.helm_))return A("F   Ruder übernehmen","G   Zum Strand oder ins Wasser");
		if(!T(ship.is_empty())){
			if(T(ship.anchor)&&v.port<0&&net.world.at(me.p)==q.target_){
				return (q.type==3?A("G   Zum Wrack ins Wasser","Strg   Tauchen"):A("G   Von Bord gehen","Folge der goldenen Markierung."));
			}
			if(T(ship.line_))return A(_key(8)+"   Leinen los","G   An Land gehen");
			if(T(ship.anchor)){
				return (T(d.assist)&&T(app.options.comfort)?A("N   Lotse zum Ziel",_key(2)+"   Selbst ablegen"):A(_key(6)+"   Anker lichten",_key(2)+"   Segel setzen"));
			}
		}
		if(net.world.at(me.p)==q.target_&&me.p.distance_to(net.world.islands[q.target_].p)<net.world.islands[q.target_].r+29)return A(_key(6)+" halten · Ankern","G   Von Bord gehen");
		return A(((Var)("%s   Segel setzen    %s/%s   Lenken"))%A(_key(2),_key(0),_key(1)),(T(d.assist)?((Var)("N   Lotse zum Ziel")):((Var)("Folge dem goldenen Kompass."))));
	}

	public Var _prompt(Var key,Var op,Var label)
	{
		Var width=clampf(UiInk.BOLD.get_string_size(key,0,-1,13).x+16,29,130);
		Var title=UiInk.fit(label,UiInk.BOLD,18,536-width);
		return D("key",key,"op",op,"label",title,"kw",width,"w",UiInk.BOLD.get_string_size(title,0,-1,18).x+width+53);
	}

	public Var _duck_info(Var reach)
	{
		reach=tofloat(reach);
		if(T(net.training)||me.deck<0||me.get("gun",0)>0||v.respawn>0)return D();
		if(me.deck==0&&!In(me.state_,A(5,6)))return D();
		Var found=d.get("ducks",0);
		if(found==SimBook.FLOCK)return D();
		Var origin=(In(me.deck,v.ships)?v.ships[me.deck].p:me.p);
		Var i=SimBook.nearest_duck(origin,found,reach);
		if(i<0)return D();
		Var duck=SimBook.DUCKS[i];
		return D("p",duck.p,"name",duck.name_,"gap",origin.distance_to(duck.p));
	}

	public Var _duck_label(Var c)
	{
		Var duck=_duck_info(52.0);
		if(T(duck.is_empty()))return default;
		Var p=stage.screen_pos(duck.p,1.77);
		if(p.y<154||p.y>size.y-186||p.x<150||p.x>size.x-150)return default;
		if((p.x<430||p.x>size.x-352)&&p.y<367)return default;
		Var col=(duck.gap<=SimBook.WHISTLE_RANGE?UiInk.GOLD:UiInk.CREAM);
		Var label=duck.name_+"   ·   "+SimBook.format_distance(duck.gap);
		Var w=UiInk.BOLD.get_string_size(label,0,-1,15).x+57;
		Var r=Box2(p-Vec2(w*0.5,37),Vec2(w,30));
		UiInk.plate(c,r,BG,UiInk.alpha(col,0.82),7);
		UiInk.icon(c,"duck",r.position_+Vec2(18,15),22,UiInk.GOLD);
		UiInk.lettering(c,label,r.position_+Vec2(37,15),15,col);
		UiInk.diamond(c,p,4.4,col);
		return default;
	}

	public Var _intro_return()
	{
		return tobool(me.deck==0&&net.role==net.SOLO&&!T(net.training)&&T(app.options.relaxed)&&T(SimBook.intro_return(d,me.p,v.ships.get(net.who,D()))));
	}

	public Var _action_info()
	{
		if(v.respawn>0||(T(net.training)&&T(me.helm_)))return D();
		Var kind=(!T(v.focus.is_empty())?v.focus[0]:((Var)""));
		Var use=(T(me.helm_)?_key(7):((Var)"E"));
		if(kind=="revive")return _prompt(use,"interact",v.focus[1]);
		if(kind=="grapple")return _prompt(use,"grapple",v.focus[1]);
		Var guided=T(app.options.tutorial_)&&!T(net.training);
		if(T(guided)&&T(_intro_return())&&In(kind,A("","board","ferry","approach")))return _prompt("F","helm","Mit dem Schatz zurück ans Ruder");
		if(T(guided)&&!T(app.pilot.active_)&&T(UiNavigation.can_deliver(net))&&(T(me.helm_)||In(kind,A("","board","ferry","release")))){
			return _prompt("N","navigator",((Var)("Belohnung abholen · %d Gold"))%d.quest.gold);
		}
		Var duck=_duck_info(SimBook.WHISTLE_RANGE);
		if(!T(duck.is_empty())&&(T(me.helm_)||In(kind,A("","approach","helm","gun")))){
			return _prompt("6","whistle",duck.name_+((Var)(" herbeipfeifen   ·   %d/3 gerettet"))%SimBook.duck_count(d.get("ducks",0)));
		}
		if(T(guided)&&T(d.quest.is_empty())&&v.port>=0&&T(me.helm_)&&T(app.pin_.is_empty())&&T(net.info.moored_)){
			return _prompt("J","board_jobs","Nächsten Auftrag wählen");
		}
		if(T(me.helm_)){
			Var ship=v.ships.get(me.deck,D());
			if(T(ship.is_empty())||T(app.pilot.active_)||ship.winch!=0)return D();
			// Der Ankerplatz kann bei großen Inseln weit vom Ziel im Landesinneren entfernt liegen.
			Var targetIsland=T(goal.is_empty())?((Var)(-1)):net.world.at(goal.p);
			if(T(ship.anchor)&&v.port<0&&targetIsland>=0&&!T(goal.get("at_sea",false))&&
				(goal.p.distance_to(ship.p)<42||(net.world.at(ship.p)==targetIsland&&SimChart.land(net.world.islands[targetIsland],ship.p)>(-5.8)))){
				return _prompt("G","land",(!T(d.quest.is_empty())&&d.quest.type==3?((Var)("Ins Wasser springen")):((Var)("Von Bord gehen"))));
			}
			if(T(guided)&&T(d.assist)&&!T(goal.is_empty())&&!T(goal.get("duel",false))&&(T(ship.anchor)||T(ship.line_))&&ship.p.distance_to(goal.p)>42.0){
				return _prompt("N","navigator",(In(goal.icon_,A("treasure","anchor"))?"Lotse nach "+goal.title_:((Var)("Lotse zum Ziel"))));
			}
			return D();
		}
		if(kind==""||kind=="approach")return D();
		if(kind=="build"&&v.focus[2]==net.who&&T(guided)&&T(UiNavigation.free_boat(d))&&v.port==0){
			return _prompt("N","navigator","Kostenlose Jolle nehmen");
		}
		if(kind=="helm")return _prompt("F","helm",v.focus[1]);
		if(T(guided)&&In(kind,A("board","ferry"))&&v.focus[2]==net.who&&T(d.intro)){
			if(T(UiNavigation.ongoing(d.quest))&&d.quest.type==0&&net.world.at(me.p)==d.quest.target_)return D();
			return _prompt("F","helm","Direkt ans Ruder");
		}
		if(kind=="fight")return _prompt("E","interact","Angreifen  ·  auch Linksklick");
		if(kind=="gun"&&me.get("gun",0)>0)return _prompt("E","interact","Geschütz verlassen     ·     5   Seite wechseln");
		return _prompt("E","interact",v.focus[1]);
	}

	public Var _action(Var c)
	{
		Var info=_action_info();
		if(T(info.is_empty()))return default;
		Var w=tofloat(info.w);
		Var rect=Box2(center.x-w*0.5,size.y-(compact?92:163),w,48);
		UiInk.plate(c,rect,BG,UiInk.GOLD,9.0,1.6);
		UiInk.keycap(c,info.key_,rect.position_+Vec2(13+info.kw*0.5,24),info.kw,28,true);
		UiInk.lettering(c,info.label,rect.position_+Vec2(26+info.kw,24),18,UiInk.CREAM);
		return default;
	}

	// Armdrücken: oben, wie weit der Arm schon liegt, darunter der Zeiger mit dem grünen Feld.
	// Zuruf an die Crew: hören, verstehen, Antwort.
	public Var _calls(Var c)
	{
		if(!(app.O_ is GameClient game)||game.crew_ears==null||!game.crew_ears.Visible)return default;
		var ears=game.crew_ears;
		bool open=ears.Listening,busy=ears.Thinking;
		if(!open&&!busy&&ears.heard==""&&ears.answer=="")return default;
		string first=open?"Ich höre …":busy?"Moment …":ears.heard!=""?"Du: „"+ears.heard+"“":ears.answer;
		string second=open||busy||ears.heard==""?"":ears.answer==""?"":(ears.who!=""?ears.who+":  ":"")+ears.answer;
		Var w=clampf(maxf(UiInk.BOLD.get_string_size(first,K.HORIZONTAL_ALIGNMENT_LEFT,-1,16).x,UiInk.BOLD.get_string_size(second,K.HORIZONTAL_ALIGNMENT_LEFT,-1,18).x)+84,280,760);
		Var h=second!=""?70.0:44.0;
		Var at=Vec2(center.x-w*0.5,size.y-232-h);
		UiInk.plate(c,Box2(at,Vec2(w,h)),BG,(open?UiInk.AQUA:UiInk.GOLD),9.0,1.4);
		if(open){
			for(int i=0;i<5;i++){
				double tall=5+18*clampf(app.parley.voice.level_*(0.7+0.5*sin(age*9+i*1.3)),0,1).R;
				c.draw_line(Vec2(at.x+18+i*6,at.y+h*0.5-tall*0.5),Vec2(at.x+18+i*6,at.y+h*0.5+tall*0.5),UiInk.AQUA,3.0);
			}
			UiInk.lettering(c,first,at+Vec2(58,22),16,UiInk.CREAM,UiInk.BOLD);
		}
		else UiInk.lettering(c,UiInk.fit(first,UiInk.BOLD,16,w-32),at+Vec2(w*0.5,22),16,(second!=""?UiInk.SUB:UiInk.CREAM),UiInk.BOLD,1);
		if(second!="")UiInk.lettering(c,UiInk.fit(second,UiInk.BOLD,18,w-32),at+Vec2(w*0.5,49),18,UiInk.PALE,UiInk.BOLD,1);
		return default;
	}

	public Var bout=D();
	public Var _bout(Var c)
	{
		if(T(bout.is_empty()))return default;
		if(me.state_!=SimTavern.POSE_WRESTLE||!T(stage.indoors())){
			if(v.age-bout.began>1.5)bout=D();
			return default;
		}
		Var t=stage.room.age-bout.began;
		// Übers Netz kommt der Tastendruck später an. Der Zeiger läuft um diese Zeit vor.
		if(net.role==NetChannel.CLIENT)t+=minf(0.25,net.stats.ping*0.001)+0.05;
		Var w=430.0;
		Var at=Vec2(center.x-w*0.5,size.y-296);
		UiInk.plate(c,Box2(at,Vec2(w,150)),BG,UiInk.GOLD,9.0,1.6);
		Var foe=SimTaproom.person(stage.room.port,SimTaproom.CHAMPION).name_;
		UiInk.lettering(c,"Du",at+Vec2(20,24),17,UiInk.CREAM,UiInk.BOLD);
		UiInk.lettering(c,foe,at+Vec2(w-20,24),17,UiInk.CREAM,UiInk.BOLD,2);
		UiInk.lettering(c,((Var)("Stufe %d / 4"))%bout["level"],at+Vec2(w*0.5,24),17,UiInk.GOLD,UiInk.BOLD,1);
		var push=clampf(me.get("elev",0.5),0.0,1.0);
		Var bar=Box2(at+Vec2(20,42),Vec2(w-40,16));
		UiInk.bar(c,bar,push,(push>=0.5?UiInk.AQUA:UiInk.RED));
		c.draw_line(bar.position_+Vec2(bar.size_.x*0.5,-3),bar.position_+Vec2(bar.size_.x*0.5,19),UiInk.PALE,1.6);
		if(t<SimTavern.BOUT_LEAD){
			Var left=ceili((SimTavern.BOUT_LEAD-t)/0.8);
			UiInk.lettering(c,(left>2?((Var)"Arm auf das Fass …"):(left>1?((Var)"Achtung …"):((Var)"Los!"))),at+Vec2(w*0.5,86),24,UiInk.GOLD,UiInk.title_font,1);
		}
		else{
			Var lane=Box2(at+Vec2(20,72),Vec2(w-40,28));
			UiInk.plate(c,lane,Col("031319e9"),UiInk.alpha(UiInk.PALE,0.34),4.0);
			Var zone=SimTavern.BOUT_ZONE;
			UiInk.plate(c,Box2(lane.position_+Vec2(lane.size_.x*(0.5-zone),2),Vec2(lane.size_.x*zone*2.0,24)),Col("2f9a62"),Color.TRANSPARENT,3.0);
			UiInk.plate(c,Box2(lane.position_+Vec2(lane.size_.x*0.5-9.0,2),Vec2(18,24)),Col("6fe0a0"),Color.TRANSPARENT,3.0);
			Var x=lane.position_.x+lane.size_.x*SimTavern.needle(t);
			c.draw_line(Vec2(x,lane.position_.y-4),Vec2(x,lane.position_.y+32),UiInk.INK,7.0);
			c.draw_line(Vec2(x,lane.position_.y-4),Vec2(x,lane.position_.y+32),UiInk.GOLD,4.0);
		}
		UiInk.keycap(c,"Leertaste",at+Vec2(62,126),84,25,true);
		UiInk.lettering(c,"im grünen Feld drücken  ·  Laufen gibt auf",at+Vec2(114,126),14,UiInk.CREAM);
		return default;
	}

	public Var _guide_text(Var c,Var text)
	{
		Var w=UiInk.BOLD.get_string_size(text,0,-1,15).x+30;
		Var p=Vec2(30,size.y-72);
		UiInk.plate(c,Box2(p,Vec2(w,42)),GLASS,UiInk.alpha(UiInk.BRASS,0.32),6);
		UiInk.lettering(c,text,p+Vec2(15,21),15,UiInk.CREAM);
		return default;
	}

	public Var _guide(Var c)
	{
		if(In(me.deck,v.ships))return default;
		if(T(net.training)){
			_guide_text(c,"N   Zurück zur Anfahrt");
			return default;
		}
		if(me.deck<0)_guide_text(c,"An Bord des Gegners   ·   Besiege den Kapitän");
		else if(v.port>=0){
			Var spot=Box2(34,size.y-84,212,51);
			UiInk.plate(c,spot,BG,EDGE,7.2);
			UiInk.keycap(c,"B",spot.position_+Vec2(28,26));
			UiInk.lettering(c,"Hafenübersicht",spot.position_+Vec2(56,25),17,UiInk.CREAM);
		}
		else{
			Var note=(T(me.get("handgun",false))?((Var)("Nordstern   ·   Linksklick schießen   ·   5 wegstecken")):((Var)("Umschalt   Sprinten     ·     5   Handkanone     ·     Q   Blocken")));
			if(In(me.state_,A(5,6))){
				note=(T(app.options.ego)?((Var)("Blick nach unten + W   Abtauchen     ·     Leertaste   Auftauchen")):((Var)("Strg   Abtauchen     ·     Leertaste   Auftauchen")));
			}
			_guide_text(c,note);
		}
		return default;
	}

	public Var _boat(Var c)
	{
		if(!T(_live()))return default;
		Var s=v.ships.get(me.deck);
		if(s==Nil)return default;
		Var @base=Vec2(33,size.y-158);
		Var meta=net.meta_.get(s.id,D());
		if(T(meta.is_empty()))return default;
		UiInk.plate(c,Box2(@base,Vec2(BOAT_PANEL_W,130)),BG,EDGE,8);
		UiInk.icon(c,"sail",@base+Vec2(25,24),25);
		UiInk.lettering(c,UiInk.fit(meta.boat,UiInk.BOLD,18,167),@base+Vec2(48,24),18,UiInk.PALE);
		UiInk.lettering(c,SimBook.figures("%.1f kn",((s.rig.vel-s.rig.current)).length()/SimSailing.KN),@base+Vec2(301,24),16,UiInk.AQUA,UiInk.BOLD,2);
		UiInk.bar(c,Box2(@base+Vec2(17,48),Vec2(216,13)),tofloat(s.hp)/meta.max_hp_,Col("de934b"));
		UiInk.lettering(c,((Var)("%d / %d"))%A(s.hp,meta.max_hp_),@base+Vec2(302,54),14,MUTED,UiInk.BOLD,2);
		Var stat=(T(s.line_)?((Var)"Leinen"):(s.winch!=0?(s.winch<0?((Var)"Hieven"):((Var)"Fällt")):(T(s.anchor)?((Var)"Anker"):(s.sail_<0?((Var)"Zurück"):((Var)"Segel")))));
		UiInk.lettering(c,stat,@base+Vec2(17,82),15,UiInk.CREAM);
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var p=@base+Vec2(84+i*19,87);
			c.draw_colored_polygon(Pack2(A(p,p+Vec2(15,0),p+Vec2(15,-13))),(i<s.sail_?UiInk.GOLD:Col("446169")));
		}
		UiInk.icon(c,"cannon",@base+Vec2(174,79),21,UiInk.GOLD);
		for(long _side=0,_sidee=2;_side<_sidee;_side++){
			Var side=_side;
			UiInk.bar(c,Box2(@base+Vec2(195+55*side,76),Vec2(51,9)),1.0-s.reload[side]/SimBook.GUN_RELOAD,(T(v.powder)?UiInk.RED:UiInk.GOLD));
		}
		Var guide=BOAT_GUIDE_DECK;
		if(T(me.helm_)){
			guide=(T(d.assist)&&!T(net.training)?((Var)("%s/%s Fahrt · %s/%s Kurs · 5 Geschütz · %s Details"))%A(_key(2),_key(3),_key(0),_key(1),_key(17)):BOAT_GUIDE_HELM%A(_key(0),_key(1),_key(9),_key(11),_key(17)));
		}
		else if(me.gun>0)guide="Linksklick Feuer   ·   5 Seite   ·   F Ruder";
		UiInk.lettering(c,UiInk.fit(guide,UiInk.TEXT,13,BOAT_GUIDE_W),@base+Vec2(17,111),13,MUTED,UiInk.TEXT);
		return default;
	}

	// Kurzes Namensschild über einem Knopf.
	public Var _hover_label(Var c,Var label,Var at)
	{
		Var tw=UiInk.BOLD.get_string_size(label,0,-1,13).x+18;
		Var r=Box2(at-Vec2(tw*0.5,0),Vec2(tw,21));
		UiInk.plate(c,r,BG,UiInk.alpha(UiInk.BRASS,0.66),4);
		UiInk.lettering(c,label,r.get_center(),13,UiInk.PALE,UiInk.BOLD,1);
		return default;
	}

	public Var _shortcuts(Var c)
	{
		if(!T(_live())||T(net.training))return default;
		Var x=_hot_left();
		Var y=size.y-90;
		Var counts=A(d.bag[8]+d.bag[3]+d.bag[18],d.bag[9],d.bag[16],d.bag[15]);
		Var count=SimBook.duck_count(d.get("ducks",0));
		Var gust=v.get("gust",0.0);
		Var ready=v.get("gust_ready",false);
		Var wait=v.get("gust_wait",0.0);
		Var whistle=(count<3?((Var)("Enten herbeipfeifen")):((Var)"Entenchor"));
		if(T(ready))whistle="Rückenwind holen";
		else if(wait>0.0)whistle=((Var)("Rückenwind in %d s"))%ceili(wait);
		Var names=A("Proviant","Planken","Pulver","Schatzkarte",(me.gun>0?((Var)("Seite wechseln")):(me.deck>0?((Var)("Zum Geschütz")):((Var)("Nordstern · Handkanone an Land")))),whistle,(T(app.options.mic)?((Var)"7 halten und der Crew zurufen"):((Var)"Mikrofon ist aus · Einstellungen")));
		Var hov=_shortcut_hover();
		foreach(Var j in Iter(_hot_count())){
			Var a=HOT[j];
			Var p=Vec2(x+j*64,y);
			Var col=UiInk.CREAM;
			if(j<4)col=(counts[j]>0?UiInk.GOLD:UiInk.SUB);
			else if(j==4&&(T(me.get("handgun",false))||me.gun>0))col=UiInk.AQUA;
			else if(j==5)col=(T(ready)||gust>0.0?UiInk.AQUA:(T(count)?UiInk.GOLD:UiInk.SUB));
			else if(j==6)col=(app.O_ is GameClient shouting&&shouting.crew_ears.down?UiInk.AQUA:(T(app.options.mic)?UiInk.GOLD:UiInk.SUB));
			Var rect=Box2(p,Vec2(56,58));
			Var over=hov==j;
			UiInk.plate(c,rect,(T(over)?UiInk.TEAL:BG),(T(over)||(j==5&&T(ready))?col:EDGE),6.0);
			UiInk.icon(c,a[0],p+Vec2(28,25),27,col);
			UiInk.keycap(c,a[3],p+Vec2(8,4),20,20);
			if(j==6)UiInk.lettering(c,(T(app.options.mic)?((Var)"Crew"):((Var)"aus")),p+Vec2(28,46),13,col,UiInk.BOLD,1);
			if(j<4)UiInk.lettering(c,str(counts[j]),p+Vec2(48,46),14,UiInk.CREAM,UiInk.BOLD,2);
			else if(j==5){
				Var label=((Var)("%d/3"))%count;
				if(T(ready))label="Wind";
				else if(gust>0.0)label=SimBook.figures("%.1f s",gust);
				else if(wait>0.0)label=((Var)("%d s"))%ceili(wait);
				UiInk.lettering(c,label,p+Vec2(28,46),13,col,UiInk.BOLD,1);
				if(gust>0.0||wait>0.0){
					UiInk.bar(c,Box2(p+Vec2(3,53),Vec2(50,5)),(gust>0.0?gust/SimBook.TAILWIND:1.0-wait/SimBook.TAILWIND_INTERVAL),(gust>0.0?UiInk.AQUA:UiInk.GOLD));
				}
			}
			if(T(over))_hover_label(c,names[j],p+Vec2(28,-15));
			Var cd=(j==0?v.get("eat",0.0):(j==1?v.get("repair",0.0):((Var)0.0)));
			if(j==4&&T(me.get("handgun",false)))cd=v.get("attack",0.0)*3.0/1.18;
			if(cd>0.0)UiInk.bar(c,Box2(p+Vec2(3,53),Vec2(50,5)),1.0-cd/(j==0?((Var)2.2):((Var)3.0)),UiInk.AQUA);
		}
		Var @base=Vec2(size.x-378,size.y-89);
		UiInk.plate(c,Box2(@base,Vec2(348,61)),BG,EDGE,6);
		Var titles=A("Rucksack","Schiff","Logbuch","Karte","Crew","Chronik","Pause");
		foreach(Var i in Iter(MENU.size())){
			Var a2=MENU[i];
			Var p2=@base+Vec2(6+i*48,3);
			Var rect2=Box2(p2,Vec2(46,55));
			Var active=hov==HOT.size()+i;
			if(T(active)){
				UiInk.plate(c,rect2,UiInk.TEAL,UiInk.BRASS,5);
				_hover_label(c,titles[i],p2+Vec2(23,-15));
			}
			UiInk.icon(c,a2[1],p2+Vec2(23,18),23,UiInk.PALE);
			UiInk.lettering(c,a2[2],p2+Vec2(23,42),13,(T(active)?UiInk.CREAM:MUTED),UiInk.BOLD,1);
		}
		return default;
	}

	// Dörfer im Heimathafen: Marke in der Dorfmitte, bei Mitspielern dazu der Name an jedem fertigen Bauwerk.
	void _villages(Var c,Var a,Var screen)
	{
		Var world=net.world;
		Var owners=SimBook.residents(net.meta_,net.who);
		int yard=SimStaff.shown(d,net.meta_);
		Var desk=SimStaff.desk(a);
		Var sign=stage.screen_pos(desk,world.ground(desk)+3.4);
		if(yard>0&&desk.distance_to(me.p)<48.0&&T(screen.grow(-32).has_point(sign))&&!Covered(sign)){
			UiNavigation.place(c,sign,"hammer",UiInk.GOLD);
			UiInk.lettering(c,"Werfthafen · Stufe "+yard,sign-Vec2(0,22),14,UiInk.PALE,UiInk.BOLD,1,-1,0.95);
		}
		foreach(Var q in Iter(owners.keys())){
			Var owner=net.meta_[owners[q]];
			bool mine=T(owners[q]==net.who);
			Var level=SimBook.village(mine?d:owner);
			if(!mine&&level==0&&q>0)continue;
			Var point=SimChart.quarter_point(a,q);
			Var marker=stage.screen_pos(point,world.ground(point)+(q==0?4.65:7.4));
			if(point.distance_to(me.p)<(mine||q==0?58.0:40.0)&&T(screen.grow(-32).has_point(marker))&&!Covered(marker)){
				UiNavigation.place(c,marker,"flag",mine?UiInk.GOLD:UiInk.AQUA);
				UiInk.lettering(c,(mine?(Var)"Heimat":"Dorf von "+owner.name_)+((Var)(" · Stufe %d"))%level,marker-Vec2(0,22),14,UiInk.PALE,UiInk.BOLD,1,-1,0.95);
			}
			if(mine)continue;
			foreach(Var i in Iter(SimBook.DISTRICTS.size())){
				Var door=SimChart.district_door(a,i,q);
				if(SimBook.built(owner,i)==0||door.distance_to(me.p)>5.5)continue;
				// Über dem Namen eines Spielers, der gerade vor der Tür steht.
				Var spot=stage.screen_pos(door,world.ground(door)+3.7);
				if(T(screen.grow(-45).has_point(spot))&&!Covered(spot))UiInk.lettering(c,SimBook.DISTRICTS[i]+" · "+owner.name_,spot,15,UiInk.CREAM,UiInk.BOLD,1,-1,0.98);
			}
		}
	}

	/// <summary>Liegt der Punkt unter Kompass, Minikarte oder der Statustafel? Beschriftungen aus der Welt bleiben dort weg.</summary>
	bool Covered(Var p)=>System.Math.Abs(p.x.R-center.x.R)<232&&p.y.R<112||p.distance_to(mini_at).R<126||!compact&&p.x.R<345&&p.y.R<350;

	/// <summary>Rückt eine Sprechblase ins Bild und neben die festen Anzeigen in den oberen Ecken.</summary>
	Var Beside(Var rect)
	{
		double wide=size.x.R,w=rect.size_.x.R,y=rect.position_.y.R,left=!compact&&y<350?353:10,right=wide-w-(y<255?268:10);
		rect.position_=Vec2(System.Math.Max(left,System.Math.Min(rect.position_.x.R,right)),y);
		return rect;
	}

	public Var _world_labels(Var c)
	{
		if(!T(_live()))return default;
		Var boss_near=false;
		foreach(Var mob in Iter(v.mobs.values())){
			if((T(mob.get("boss",false))||mob.kind==7)&&mob.p.distance_to(me.p)<150.0){
				boss_near=true;
				break;
			}
		}
		Var boss_safe=(T(boss_near)?Box2(center.x-292,102,584,108):Box2());
		if(T(app.options.nodes_)||v.port>=0){
			Var world=net.world;
			Var id=world.at(me.p);
			if(id>=0&&me.deck==0){
				Var a=world.islands[id];
				Var building=UiNavigation.building(d);
				Var needed=(T(building)?SimBook.build_missing(d):D());
				Var max_node_dist=(T(building)?((Var)46.0):((Var)18.0));
				foreach(Var j in Iter(a.nodes_.size())){
					if(!T(app.options.nodes_))break;
					Var n=a.nodes_[j];
					Var dist=n[1].distance_to(me.p);
					if(dist>(In(n[0],A(6,7))?((Var)44.0):max_node_dist)||d.looted.get(id*100+j,-1.0)>v.age)continue;
					if(n[0]==6&&!T(goal.is_empty())&&goal.p.distance_to(n[1])<2)continue;
					Var wanted=T(building)&&(T(needed.has(n[0]))||(n[0]==0&&T(needed.has(9))));
					if(T(building)&&!T(wanted)&&dist>16.0)continue;
					Var p=stage.screen_pos(n[1],world.floor_y(n[1])+1.62);
					if(!T(screen.grow(-23).has_point(p))||Covered(p))continue;
					if(n[0]==7){
						UiNavigation.place(c,p,"combat",UiInk.RED);
						if(dist<27.0)UiInk.lettering(c,"Schmugglerlager",p-Vec2(0,22),14,UiInk.PALE,UiInk.BOLD,1,-1,0.95);
					}
					else if(n[0]==6){
						UiNavigation.place(c,p,"crate",UiInk.GOLD);
						if(dist<15)UiInk.lettering(c,"Schatztruhe",p-Vec2(0,21),14,UiInk.PALE,UiInk.BOLD,1,-1,0.95);
					}
					else if(T(wanted)){
						Var pulse=1.0+sin(age*5.0+j)*0.16;
						UiInk.diamond(c,p,8.4*pulse,Col("071f2be0"));
						UiInk.diamond(c,p,5.6*pulse,UiInk.GOLD);
						if(dist<28.0&&T(screen.grow(-43).has_point(p)))UiInk.lettering(c,SimBook.GOODS[n[0]],p-Vec2(0,15),13,UiInk.GOLD,UiInk.BOLD,1,-1,0.92);
					}
					else{
						UiInk.diamond(c,p,6.3,Col("071f2bcc"));
						UiInk.diamond(c,p,4.0,UiInk.PALE);
					}
				}
				if(T(a.has("places")))foreach(Var place in Iter(a.places)){
					Var gap=place[1].distance_to(me.p);
					if(gap>48.0||gap<4.0)continue;
					Var mark=stage.screen_pos(place[1],world.ground(place[1])+(place[0]==SimPlaces.TOWER?6.0:3.2));
					if(!T(screen.grow(-43).has_point(mark))||Covered(mark))continue;
					Var shine=clampf((48.0-gap)/10.0,0.0,1.0);
					UiInk.diamond(c,mark,6.3,UiInk.alpha(Col("071f2b"),0.8*shine));
					UiInk.diamond(c,mark,4.0,UiInk.alpha(UiInk.AQUA,shine));
					UiInk.lettering(c,SimPlaces.NAMES[(int)place[0].I],mark-Vec2(0,15),14,UiInk.alpha(UiInk.PALE,shine),UiInk.BOLD,1,-1,0.92*shine);
				}
				if(a.kind==0&&!T(net.training)){
					Var step=SimBook.errand(d,id);
					for(long _j2=0,_j2e=3;_j2<_j2e;_j2++){
						Var j2=_j2;
						Var here=SimBook.doorstep(a,j2);
						Var range_m=here.distance_to(me.p);
						if(range_m>10.0&&(step!=j2||range_m>46.0))continue;
						Var spot=stage.screen_pos(here,world.ground(here)+2.69);
						if(!T(screen.grow(-45).has_point(spot))||Covered(spot))continue;
						Var color=(step==j2?UiInk.AQUA:UiInk.CREAM);
						if(j2==step)UiNavigation.place(c,spot,"letter",color,13.0);
						Var label=(range_m<9.0?SimBook.neighbor(id,j2)+" · "+SimBook.CALLINGS[j2]:SimBook.neighbor(id,j2)+((Var)(" · %d m"))%roundi(range_m));
						UiInk.lettering(c,label,spot-Vec2(0,25),15,color,UiInk.BOLD,1,-1,0.98);
					}
					Var point=net.world.flag_point(a);
					Var marker=stage.screen_pos(point,world.ground(point)+4.65);
					if(id==0)_villages(c,a,screen);
					if(id!=0&&T(screen.grow(-32).has_point(marker))&&!Covered(marker)&&point.distance_to(me.p)<58){
						UiNavigation.place(c,marker,"flag",UiInk.GOLD);
						Var holder=Nil;
						foreach(Var other in Iter(net.meta_.values())){
							if(holder==Nil&&T(In(id,other.get("towns",A()))))holder=other.name_;
						}
						Var caption=(In(id,d.towns)?((Var)("Deine Stadt")):(In(id,d.captains)?((Var)("Flagge hissen")):(holder!=Nil?"Stadt von "+holder:((Var)"Wachturm"))));
						UiInk.lettering(c,caption,marker-Vec2(0,22),14,UiInk.PALE,UiInk.BOLD,1,-1,0.95);
					}
				}
				foreach(Var j3 in Iter(a.stalls.size())){
					Var pt=a.stalls[j3];
					if(pt.distance_to(me.p)>17)continue;
					Var p2=stage.screen_pos(pt,world.ground(pt)+3.6);
					if(T(screen.has_point(p2))&&!Covered(p2))UiNavigation.place(c,p2,A("trade","hammer","book","crew")[j3],UiInk.GOLD);
				}
			}
		}
		if(!T(goal.is_empty())&&!T(goal.has("duck"))&&goal.p.distance_to(me.p)<115){
			Var p3=stage.screen_pos(goal.p,maxf(net.world.floor_y(goal.p),0.25)+2.22);
			if(T(screen.grow(-75).has_point(p3))&&p3.distance_to(center)>43){
				p3.y+=sin(age*3)*3;
				UiNavigation.place(c,p3,goal.icon_,goal.col,14);
				UiInk.diamond(c,p3+Vector2.DOWN*21,4.5,goal.col);
			}
		}
		_folk_labels(c,screen);
		foreach(Var mob2 in Iter(v.mobs.values())){
			if(T(mob2.get("boss",false))||mob2.kind==7)continue;
			Var dist2=mob2.p.distance_to(me.p);
			Var naval=In(mob2.kind,A(1,2,6));
			if(dist2>(T(naval)||mob2.kind==3?((Var)69):((Var)14)))continue;
			Var h=mob2.y+2.55;
			if(T(naval))h=4+mob2.hull_*0.71;
			if(me.deck==mob2.id)continue;
			if(mob2.kind==3)h=6.9;
			Var p4=stage.screen_pos(mob2.p,h);
			if(!T(screen.grow(-22).has_point(p4)))continue;
			if(Covered(p4)||(T(boss_near)&&T(boss_safe.has_point(p4))))continue;
			Var color2=(mob2.kind==2?UiInk.GOLD:UiInk.RED);
			if(dist2<31||mob2.life<mob2.max_life){
				Var title=SimBook.ENEMIES[mob2.kind];
				if(T(naval)&&mob2.life<=mob2.max_life*SimBook.GRAPPLE_RATIO&&dist2<32)title=((Var)("Enterbar · %d m"))%roundi(dist2);
				UiInk.lettering(c,title,p4-Vec2(0,18),14,UiInk.CREAM,UiInk.BOLD,1,-1,1.0);
			}
			Var w=(T(naval)||mob2.kind==3?((Var)92):((Var)54));
			UiInk.bar(c,Box2(p4-Vec2(w*0.5,1),Vec2(w,8)),tofloat(mob2.life)/mob2.max_life,color2);
		}
		foreach(Var e in Iter(v.get("escorts",D()).values())){
			Var span=e.p.distance_to(me.p);
			if(span>90)continue;
			Var top=stage.screen_pos(e.p,4+e.hull_*0.71);
			if(!T(screen.grow(-22).has_point(top))||Covered(top)||(T(boss_near)&&T(boss_safe.has_point(top))))continue;
			bool mine=e.owner_==net.who;
			Var rec=mine?SimSquad.find(net.d.get("squad",A()),e["unit"]):D();
			UiInk.lettering(c,!T(rec.is_empty())?rec["boat"]:"Begleitschiff",top-Vec2(0,18),14,UiInk.AQUA,UiInk.BOLD,1,-1,1.0);
			if(mine||e.life<e.max_life)UiInk.bar(c,Box2(top-Vec2(40,1),Vec2(80,6)),tofloat(e.life)/e.max_life,UiInk.AQUA);
		}
		foreach(Var other in Iter(v.players.values())){
			if(other.id==net.who||!In(other.id,net.meta_)||other.p.distance_to(me.p)>45||((Var)((other.y<(-20.0))))!=(me.y<(-20.0)))continue;
			Var meta=net.meta_[other.id];
			Var p5=stage.screen_pos(other.p,other.y+2.68);
			if(!T(screen.has_point(p5))||Covered(p5)||(T(boss_near)&&T(boss_safe.has_point(p5))))continue;
			Var good=meta.crew_==net.info.crew_;
			if(T(good)&&other.life==0&&other.state_==10){
				p5.y+=sin(age*4.0)*3.0;
				UiInk.icon(c,"heart",p5-Vec2(0,30),26,UiInk.RED);
				UiInk.lettering(c,meta.name_+" · Bewusstlos",p5-Vec2(0,4),15,UiInk.CREAM,UiInk.BOLD,1,-1,0.94);
				continue;
			}
			Var color3=(T(good)?UiInk.AQUA:(T(net.info.pvp)&&!T(v.safe_)?UiInk.RED:UiInk.PALE));
			if(T(app.options.names)){
				Var text=(meta.guild!=""?meta.guild+"  ·  ":((Var)""))+meta.name_;
				UiInk.lettering(c,text,p5-Vec2(0,17),16,UiInk.CREAM,UiInk.BOLD,1,-1,0.94);
			}
			UiInk.bar(c,Box2(p5-Vec2(36,2),Vec2(72,7)),tofloat(other.life)/meta.max_life,color3);
		}
		if(T(app.options.numbers)){
			foreach(Var f in Iter(stage.sparks.floating_)){
				Var p6=stage.screen_pos(Vec2(f[0].x,f[0].z),f[0].y+2.9-f[1]*1.82);
				if(!T(screen.has_point(p6)))continue;
				Var dmg_val=absi(toint(f[2]));
				Var pop=1.0+maxf(0.0,(f[1]-0.74)/0.2)*0.32;
				Var fsize=roundi((dmg_val>=45?((Var)25):((Var)21))*pop);
				Var fcol=(T(f[3])?UiInk.RED:(dmg_val>=45?UiInk.GOLD:UiInk.PALE));
				UiInk.lettering(c,f[2],p6,fsize,UiInk.alpha(fcol,minf(1,f[1]*2)),UiInk.BOLD,1,-1,0.92);
			}
		}
		return default;
	}

	// Namen, Sprechblasen und offene Wünsche der Bewohner.
	public Var _folk_labels(Var c,Var screen)
	{
		if(me.deck!=0)return default;
		Var home=(T(stage.indoors())?stage.room:stage.actors.people_);
		Var crowd=home.cast.values().filter(Lam(_q4=>{Var item=Arg(_q4,0);return (Var)(T(item.node_.visible)&&item.far<24.0);}));
		crowd.sort_custom(Lam(_q7=>{Var x=Arg(_q7,0);Var y=Arg(_q7,1);return (Var)(x.far<y.far);}));
		Var used=A();
		foreach(Var item2 in Iter(crowd)){
			Var top=item2.node_.global_position.y+(item2.act==12?((Var)1.62):((Var)2.08))*item2.person_.size_;
			Var p=stage.screen_pos(item2.p,top);
			if(!T(screen.grow(-30).has_point(p))||Covered(p))continue;
			if(item2.words!=""&&item2.far<16.0){
				Var fade=clampf((item2.until_-home.age)*3.0,0.0,1.0);
				Var w=UiInk.BOLD.get_string_size(item2.words,K.HORIZONTAL_ALIGNMENT_LEFT,-1,15).x+24.0;
				Var bubble=Beside(Box2(p-Vec2(w*0.5,46),Vec2(w,28)));
				while(T(used.any(Lam(_q17=>{Var r=Arg(_q17,0);return r.intersects(bubble);})))){{Var t3_=bubble.position_;t3_.y-=6.0;bubble.position_=t3_;}}
				used.append(bubble);
				UiInk.plate(c,bubble,UiInk.alpha(BG,0.88*fade),UiInk.alpha(EDGE,fade),6.0);
				UiInk.lettering(c,item2.words,bubble.get_center(),15,UiInk.alpha(UiInk.CREAM,fade),UiInk.BOLD,1);
			}
			if(item2.far<6.0){
				Var name_text=item2.person_.name_+" · "+item2.person_.title_;
				Var half=UiInk.BOLD.get_string_size(name_text,K.HORIZONTAL_ALIGNMENT_LEFT,-1,14).x*0.5;
				Var plate=Box2(p-Vec2(half,12),Vec2(half*2.0,16));
				if(T(used.any(Lam(_q22=>{Var r2=Arg(_q22,0);return r2.intersects(plate);}))))continue;
				used.append(plate);
				UiInk.lettering(c,name_text,p-Vec2(0,4),14,UiInk.PALE,UiInk.BOLD,1,-1,0.95);
			}
			else if(T(item2.wish_)&&item2.words=="")UiNavigation.place(c,p-Vec2(0,8),"letter",UiInk.GOLD,11.0);
		}
		return default;
	}

	// Große Lebensleiste für Weltbosse mit Phase, Kämpferzahl und Hinweis.
	public Var _boss(Var c)
	{
		if(!T(_live()))return default;
		Var boss=D();
		Var best=150.0;
		foreach(Var mob in Iter(v.mobs.values())){
			if(!((T(mob.get("boss",false))||mob.kind==7)))continue;
			Var dist=mob.p.distance_to(me.p);
			if(dist<best){
				best=dist;
				boss=mob;
			}
		}
		if(me.deck<0&&In(me.deck,v.mobs)){
			Var enemy=v.mobs[me.deck];
			Var title=(T(enemy.get("boss",false))?SimBook.CAPTAINS[enemy.rank-1]:"Kapitän · "+SimBook.ENEMIES[enemy.kind]);
			Var rect=Box2(center.x-213,108,426,60);
			UiInk.plate(c,rect,BG,UiInk.alpha(UiInk.GOLD,0.85),8,1.4);
			Var percent=tofloat(enemy.life)/maxf(1.0,enemy.max_life);
			// Erst fällt die Mannschaft, dann zeigt der Balken das Leben des Kapitäns im Duell.
			int bits=(int)toint(enemy.get("crew",0)).I,hands=0,stance=NetWire.stance(bits);
			for(int k=0;k<4;k++)hands+=bits>>k&1;
			bool yielded=(bits&128)!=0;
			if(stance>=0)title="Duell · "+title;
			UiInk.lettering(c,title,rect.position_+Vec2(15,21),17,UiInk.CREAM,UiInk.BOLD);
			UiInk.lettering(c,(yielded?"Ergeben":stance<0&&hands>0?SimBook.plural(hands,"Matrose","Matrosen"):((Var)("%d %%"))%ceili(100.0*percent)),rect.position_+Vec2(411,21),16,UiInk.GOLD,UiInk.BOLD,2);
			Var meter=Box2(rect.position_+Vec2(15,37),Vec2(396,11));
			UiInk.bar(c,meter,percent,(stance==SimBattle.OPEN||yielded?UiInk.GOLD:UiInk.RED));
			if(stance>=0){
				string[] say={"Der Sieger bekommt beide Schiffe","Q   Blocken     C   Ausweichen","Deckung offen · Jetzt zuschlagen!","Er pariert · Abwarten"};
				Var tone=stance==SimBattle.WIND?UiInk.RED:stance==SimBattle.OPEN?UiInk.GOLD:stance==SimBattle.PARRY?UiInk.AQUA:UiInk.PALE;
				double wide=UiInk.BOLD.get_string_size(say[stance],0,-1,18).x.R+34;
				Var tip=Box2(center.x-wide*0.5,175,wide,33);
				UiInk.plate(c,tip,BG,UiInk.alpha(tone,0.75),7,1.3);
				UiInk.lettering(c,say[stance],tip.get_center(),18,tone,UiInk.BOLD,1);
			}
			else if(!T(v.focus.is_empty())&&v.focus[0]=="approach"){
				UiInk.lettering(c,"Zum Kapitän gehen",Vec2(center.x,190),17,UiInk.GOLD,UiInk.BOLD,1,-1,1.0);
			}
			return default;
		}
		if(T(boss.is_empty()))return default;
		Var fighters=0;
		foreach(Var other in Iter(v.players.values())){
			if(other.p.distance_to(boss.p)<120.0)fighters+=1;
		}
		Var ratio=clampf(tofloat(boss.life)/maxf(1.0,boss.max_life),0.0,1.0);
		Var phase=(ratio>0.66?((Var)0):(ratio>0.33?((Var)1):((Var)2)));
		Var w=560.0;
		Var r=Box2(center.x-w*0.5,108,w,62);
		UiInk.plate(c,r,BG,UiInk.alpha(UiInk.RED,0.85),8,1.4);
		UiInk.icon(c,"combat",r.position_+Vec2(26,21),21,UiInk.RED);
		UiInk.lettering(c,(boss.kind==6?SimBook.CAPTAINS[boss.rank-1]:SimBook.enemy_name(boss.kind,boss.get("boss",false))),r.position_+Vec2(46,21),19,UiInk.PALE,UiInk.title_font,0,-1,0.9);
		Var info=((Var)("Phase %d / 3   ·   %s"))%A(phase+1,(fighters<=1?((Var)"allein"):((Var)("%d Kämpfer"))%fighters));
		UiInk.lettering(c,info,r.position_+Vec2(w-18,21),15,MUTED,UiInk.BOLD,2);
		Var bar=Box2(r.position_+Vec2(18,38),Vec2(w-36,13));
		UiInk.bar(c,bar,ratio,UiInk.RED);
		foreach(Var cut in Iter(A(0.33,0.66))){
			Var x=bar.position_.x+bar.size_.x*cut;
			c.draw_line(Vec2(x,bar.position_.y-2),Vec2(x,bar.end_.y+2),UiInk.alpha(UiInk.CREAM,0.8),1.5);
		}
		Var hint="";
		Var col=UiInk.PALE;
		if(boss.kind==7&&boss.y<(-2.5))hint="Der Kraken ist abgetaucht · Weicht dem lila Strudel aus";
		else if(boss.kind==7&&T(boss.boarded)){
			hint="Der Kraken hält ein Schiff · Feuert auf ihn, um es zu befreien";
			col=UiInk.AQUA;
		}
		else if(boss.kind==4&&T(boss.boarded))hint="Steinschild · Greift den Koloss von hinten an";
		else if(boss.kind==6)hint="Kopfgeld · Breitseite ausweichen, ab halber Stärke entern";
		else if(fighters<=1)hint="Weltboss · Mit deiner Crew geht es leichter";
		foreach(Var m in Iter(v.get("marks",A()))){
			if(m.kind==3)continue;
			Var spot=me.p;
			if(In(me.deck,v.ships))spot=v.ships[me.deck].p;
			if(spot.distance_to(m.p)<m.r+2.0){
				hint="Ausweichen!";
				col=UiInk.RED;
				break;
			}
		}
		if(hint!=""){
			Var tw=UiInk.BOLD.get_string_size(hint,0,-1,16).x+30;
			Var hr=Box2(center.x-tw*0.5,r.end_.y+6,tw,30);
			UiInk.plate(c,hr,BG,UiInk.alpha(col,0.6),6);
			UiInk.lettering(c,hint,hr.get_center(),16,col,UiInk.BOLD,1);
		}
		return default;
	}

	public Var _lesson(Var c)
	{
		Var course=net.sea.course_;
		Var i=course.leg;
		Var ship=v.ships[net.who];
		Var title=((Var)("%d / 5   ·   "))%(i+1)+course.TITLES[i];
		Var texts=A(A("Bug vorn, Heck hinten.","Backbord links, Steuerbord rechts.","Wind aus Nord · 12 kn","Mit Fahrt greift das Ruder."),A("120° raumschots · 180° vor Wind","Erst bei ruhiger Fahrt vergleichen.","Rahen mit Q oder R bewegen.","Gleicher Segelplan · Stufe 3"),A("Anluven heißt zum Wind drehen.","Abfallen führt vom Wind weg.","Wende · Bug durch den Wind","Ohne Anlauf droht Stillstand."),A("Erst auf 120° Fahrt aufnehmen.","Halse · Heck durch den Wind","Rahen gehen quer, Gaffel wechselt.","Mit C früh mittschiffs legen."),A("Segel bergen, Fahrt auslaufen.","Erst im Kreis Anker halten.","Vier Sekunden Halt erforderlich.","Die Leine lässt Schwojen zu."))[i];
		if(T(app.aids)){
			UiInk.plate(c,Box2(33,178,327,236),BG,EDGE,8);
			UiInk.lettering(c,title,Vec2(50,206),19,UiInk.GOLD,UiInk.title_font);
			for(long _j=0,_je=4;_j<_je;_j++){
				Var j=_j;
				UiInk.lettering(c,texts[j],Vec2(50,242+j*25),16,UiInk.CREAM);
			}
			Var status="N  Neustart   ·   4–8  Abschnitt";
			if(i==1&&T(course.data.size())){
				status=SimBook.figures("120°  %.1f kn",course.data[0]);
				if(course.data.size()>1)status+=SimBook.figures("   ·   180°  %.1f kn",course.data[1]);
			}
			UiInk.lettering(c,status,Vec2(50,361),16,UiInk.AQUA);
			UiInk.lettering(c,"F8  Hilfen     ·     Esc  Pause",Vec2(50,389),14,MUTED);
			if(i==2){
				Var map=Box2(34,422,326,142);
				UiInk.plate(c,map,BG,EDGE,6);
				Var origin=map.position_+Vec2(70,118);
				Var plan=Pack2(A(origin,origin+Vec2(185,-50),origin+Vec2(0,-100)));
				c.draw_polyline(plan,UiInk.GOLD,1.8,true);
				Var track=Pack2();
				foreach(Var p in Iter(course.trail_)){
					Var pos=origin+(p-course.start_)*1.6;
					if(T(map.has_point(pos)))track.append(pos);
				}
				if(track.size()>1){
					c.draw_polyline(track,UiInk.AQUA,2.4,true);
					c.draw_circle(track[-1],4,UiInk.PALE);
				}
				UiInk.lettering(c,"Plan  /  Spur",map.position_+Vec2(215,20),14,UiInk.PALE);
			}
		}
		Var line=course.hint;
		if(!T(app.aids))line="";
		if(T(course.success))line="Geschafft   ·   "+(i<4?"Weiter mit "+str(i+5):((Var)("Kurs beendet")))+"   ·   N wiederholen";
		if(course.fault!="")line=course.fault+"   ·   N erneut versuchen";
		if(line!=""&&T(me.helm_)){
			Var y=size.y-151;
			Var progress=ship.rig.vel.dot(ship.p.direction_to(course.goal))/SimSailing.KN;
			Var score=SimBook.figures("Fahrt zum Ziel  %+.1f kn   ·   Abstand %.1f m",A(progress,ship.p.distance_to(course.goal)));
			if(i==4&&course.arrival>=0){
				score=SimBook.figures("Wurf %.1f kn   ·   Abstand %.1f m   ·   Halt %.1f s",A(course.arrival/SimSailing.KN,ship.p.distance_to(course.goal),ship.rig.secure));
			}
			UiInk.plate(c,Box2(center.x-278,y-25,556,63),BG,EDGE,6);
			UiInk.lettering(c,line,Vec2(center.x,y-5),16,UiInk.PALE,UiInk.BOLD,1);
			UiInk.lettering(c,score,Vec2(center.x,y+19),15,UiInk.AQUA,UiInk.TEXT,1);
		}
		return default;
	}

	public Var _degrees(Var angle)
	{
		return ((Var)("%03d°"))%posmod(roundi(rad_to_deg(angle)),360);
	}

	public Var _instruments(Var c,Var s)
	{
		if(!T(net.meta_.has(s.id))||me.gun>0)return default;
		Var r=s.rig;
		Var wind=r.air-r.current;
		Var apparent=r.air-r.vel;
		Var depth=r.depth;
		Var available=24+4*net.meta_[s.id].hull_;
		Var extra=app.options.instruments;
		if(!T(extra)&&!T(net.training)&&T(d.assist)&&T(app.options.comfort)&&!T(app.forces)){
			if(r.hold_<=0.0&&!T(r.dragging)&&r.task==0&&r.load_<0.85)return default;
		}
		Var high=(T(extra)?((Var)367):((Var)133));
		// Unter Kompass und Ortsangabe (mit Crew-Zeile im Mehrspieler); reicht der Platz bis zur Leiste
		// unten rechts nicht, links neben Kompass und Ortsangabe.
		Var top=mini_at.y+176+(net.view_.players.size()>1?((Var)33):((Var)0));
		Var p=Vec2(size.x-338,top);
		if(top+high>size.y-96)p=Vec2(mini_at.x-430,mini_at.y+121);
		gauges=Box2(p,Vec2(297,high));
		UiInk.plate(c,gauges,BG,EDGE,8);
		Var hdg=_degrees(s.yaw);
		Var wind_label=(wind.length()>0.03?_degrees(SimSailing.source(wind)):((Var)("—")));
		UiInk.lettering(c,"Bug "+hdg+"    ·    Wind aus "+wind_label,p+Vec2(15,21),16,UiInk.PALE);
		Var actual=roundi(rad_to_deg(r.rudder));
		Var target=roundi(rad_to_deg(r.order));
		UiInk.lettering(c,((Var)("Rad  %+d° → %+d°    ·    %s"))%A(actual,target,(T(r.auto)?((Var)("Trimm A")):((Var)("Trimm M")))),p+Vec2(15,46),16,UiInk.AQUA);
		Var surface=0.0;
		Var desired=0.0;
		Var profile=SimRigProfile.AREA[net.meta_[s.id].hull_];
		Var kind=net.meta_[s.id].hull_;
		Var parts=(kind<2?(kind==0?A(0.0,0.78,0.0,0.22):A(0.0,0.62,0.22,0.16)):A());
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var weight=(kind<2?parts[j]:(kind==2?SimRigProfile.SCHOONER[j][0]:SimRigProfile.BRIG[j][0]));
			surface+=weight*r.area_[j]*(1.0-r.damage_[j]);
			desired+=weight*r.orders[j];
		}
		UiInk.lettering(c,((Var)("%s   ·   Tuch %d → %d %%"))%A(SimRigProfile.NAMES[r.group],roundi(surface*100),roundi(desired*100)),p+Vec2(15,71),16,UiInk.CREAM);
		Var info=SimBook.figures("Tiefe %.1f m   ·   Leine %.0f / %d m",A(depth,r.line_length,available));
		if(r.hold_>0&&r.hold_<0.7){
			info=SimBook.figures("Anker %d%% · %.1f m tief · %.1f kn · %d m",A(roundi(r.hold_/0.7*100),depth,((r.vel-r.current)).length()/SimSailing.KN,available));
		}
		else if(T(r.dragging))info=SimBook.figures("Anker schleppt · %.1f kN",r.tension/1000);
		else if(r.load_>0.85)info="Hohe Last · mit S reffen";
		else if(r.task!=0)info=A("","Wende","Halse","Beigedreht","Backbrassen")[r.task]+"   ·   "+A("Vorbereiten","Rahen drehen","Neuer Bug")[r.phase];
		UiInk.lettering(c,UiInk.fit(info,UiInk.BOLD,15,267),p+Vec2(15,105),15,(r.load_>0.85||T(r.dragging)||depth>available?UiInk.RED:UiInk.GOLD));
		if(T(extra)){
			Var track=(r.vel.length()>0.035?SimBook.heading(r.vel):s.yaw);
			Var rows=A(SimBook.figures("KüG %s   ·   Versatz %+.1f°",A(_degrees(track),rad_to_deg(angle_difference(s.yaw,track)))),SimBook.figures("Wahr %.1f kn   ·   Krängung %+.1f°",A(wind.length()/SimSailing.KN,rad_to_deg(r.roll_))),SimBook.figures("Scheinbar %s   ·   %.1f kn",A(_degrees(SimSailing.source(apparent)),apparent.length()/SimSailing.KN)));
			for(long _j2=0,_j2e=4;_j2<_j2e;_j2++){
				Var j2=_j2;
				rows.append(((Var)("%s   %d° → %d°   ·   %d / %d %%"))%A(SimRigProfile.NAMES[j2],roundi(rad_to_deg(r.trim[j2])),roundi(rad_to_deg(r.wanted[j2])),roundi(r.area_[j2]*100),roundi(r.orders[j2]*100)));
			}
			rows.append(((Var)("Wasser %d kg   ·   Ruder −%d %%"))%A(r.water,r.broken*100));
			rows.append((absf(angle_difference(s.yaw,SimSailing.source(wind)))<1.04?((Var)("Vom Wind abfallen")):(T(r.workload)?"Crew arbeitet an "+SimBook.plural(r.workload,"Gruppe","Gruppen"):((Var)("Y Gruppe · Q/R trimmen")))));
			foreach(Var i in Iter(rows.size()))UiInk.lettering(c,rows[i],p+Vec2(15,143+i*25),15,(i<8?MUTED:UiInk.AQUA));
		}
		if(T(app.forces)&&T(net.sea)&&In(s.id,net.sea.fleet)){
			Var real=net.sea.fleet[s.id].body;
			real.show_forces=true;
			foreach(Var arrow in Iter(real.arrows)){
				Var a=s.p+arrow[0].rotated(s.yaw);
				Var f=arrow[1].rotated(s.yaw);
				Var start=stage.screen_pos(a,arrow[2]);
				Var end=stage.screen_pos(a+f.normalized()*minf(f.length()/real.mass*22.0,10.0),arrow[2]);
				if(T(screen.has_point(start))&&T(screen.has_point(end))&&start.distance_to(end)>2){
					Var col=A(UiInk.GOLD,UiInk.AQUA,UiInk.RED,UiInk.PALE,UiInk.CREAM)[arrow[3]];
					c.draw_line(start,end,col,2.5,true);
					UiNavigation.arrow(c,end,((end-start)).angle()+PI/2,6,col);
				}
			}
		}
		return default;
	}
}

public sealed class UiHud_Layer : Control
{
	public Var artist=callable();
	public Var spent=0;
	public Var calls=0;

	public UiHud_Layer()
	{
		hooks|=Hook.draw;
	}
	public static UiHud_Layer New()=>new UiHud_Layer();

	public override Var _draw()
	{
		Var t=Time.get_ticks_usec();
		if(T(artist.is_valid()))artist.call(Me);
		spent+=Time.get_ticks_usec()-t;
		calls+=1;
		return default;
	}
}
}
