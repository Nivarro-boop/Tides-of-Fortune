#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class UiShell : Control
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var M=Vec2(1240,722);
	public static readonly Var PAPER=Vec2(1440,810);
	public static readonly Var NAVS=A(A("inventory","Rucksack","bag","I"),A("ship","Schiff","ship","H"),A("quests","Logbuch","book","J"),A("map","Karte","map","M"),A("crew","Crew","crew","P"),A("ledger","Chronik","trophy","L"));
	public Var app;
	public Var net;
	public Var page="main";
	public Var previous="";
	public Var tab=0;
	public Var focus=-1;
	public Var sheet=0;
	public Var ui;
	public Var panel;
	public Var background;
	public Var holder;
	public Var preview;
	public Var map_area;
	public Var waiting=false;
	public Var requested=false;
	public Var age=0.0;
	public Var changes=0;
	// Bis zu diesem Zeitpunkt wird ein Knopf gedrückt gehalten (höchstens 0,6 s, falls er verschwindet).
	public Var press_hold=0.0;
	public Var old_hash=0;
	public Var text_fields=D();
	public Var temp=D();
	public Var first_name="";
	public Var model_spin=0.0;
	public Var quantity=1;
	public Var finder;
	public Var modal="";
	public Var confirmation=callable();
	public Var return_to="";
	public Var wallet_label;
	public Var menu_size;
	public Var last_scene="";
	public Var pending_sound=true;
	public Var fix_focus="";
	public Var old_y=0;
	public Var page_timer=0.0;
	public Var appearance=A();
	public Var new_name="";
	public Var save_data=A();
	public Var active_page="";
	public Var map_zoom=0;
	public Var chart_point;
	public Var map_scroll;
	public Var preview_key="";
	public Var old_preview_yaw=0.0;
	public Var cards=D();
	public Var has_trade=false;
	public Var area_hash=0;
	public Var warning="";
	public Var content_start=0;
	public Var pending_action=0.0;
	public Var return_page="";
	public Var home_page="";
	public Var last_refresh=0.0;
	public Var overlay;
	public Var tip_text="";
	public Var changing=false;

	public UiShell()
	{
		finder=(Var)NetFinder.New();
		menu_size=Vector2.ZERO;
		chart_point=Vector2.ZERO;
		map_scroll=Vector2.ZERO;
	}
	public static UiShell New()=>new UiShell();

	public Var setup(Var owner_node)
	{
		UiInk.fonts();
		app=owner_node;
		mouse_filter=Control.MOUSE_FILTER_IGNORE;
		set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT);
		resized.connect(fn("_fit"));
		return default;
	}

	public Var _fit()
	{
		if(!T(is_instance_valid(ui))||!T(is_instance_valid(panel)))return default;
		Var bounds=get_viewport_rect().size_;
		menu_size=bounds;
		ui.size_=bounds;
		if(T(background))background.size_=bounds;
		Var ratio=minf(bounds.x/PAPER.x,bounds.y/PAPER.y);
		ratio=clampf(ratio,0.6,1.4);
		panel.scale_=Vector2.ONE*ratio;
		panel.position_=(((bounds-panel.size_*ratio)*0.5)).round();
		return default;
	}

	public Var close()
	{
		if(T(current_input())){
			Var own=get_viewport().gui_get_focus_owner();
			if(T(own))own.release_focus();
		}
		if(page=="map"&&this is UiJournal journal)journal.EndSearch(false);
		if(page=="browser")finder.close();
		if(T(ui)){
			ui.hide();
			ui.queue_free();
			ui=Nil;
		}
		page="";
		modal="";
		panel=Nil;
		preview=Nil;
		map_area=Nil;
		wallet_label=Nil;
		visible=false;
		if(app.net!=Nil){{Var t1_=app.net;t1_.paused=false;}}
		return default;
	}

	public Var current_input()
	{
		return tobool(T(is_inside_tree())&&(get_viewport().gui_get_focus_owner().O_ is LineEdit));
	}

	public Var is_open()
	{
		return tobool(T(visible)&&page!="");
	}

	public Var sound()=>sound(((Var)"tap"));
	public Var sound(Var code)
	{
		if(T(app)&&T(app.sound_))app.sound_.play(code);
		return default;
	}

	public Var open(Var which)=>open(which,((Var)0),((Var)(-1)));
	public Var open(Var which,Var section)=>open(which,section,((Var)(-1)));
	public Var open(Var which,Var section,Var pick)
	{
		section=toint(section);pick=toint(pick);
		if(which==""){
			close();
			return default;
		}
		if(page=="map"&&this is UiJournal journal)journal.EndSearch(false);
		if(page=="browser"&&which!="browser")finder.close();
		if(page=="archive"&&which!=page&&this is UiHome home)home.ForgetArchive();
		if(which!=page){
			if((which=="saves"||which=="main")&&app.O_ is GameClient client)client.slot_cache.clear();
			previous=page;
			quantity=1;
			model_spin=0.0;
			if(which=="editor"){
				if(page=="saves")temp["edit_slot"]=focus;
				appearance=app.options.look_.duplicate();
				new_name=app.options.name_;
			}
			if(which=="browser"){
				finder.refresh(app.options.recent);
				temp.server=app.options.server;
				temp.port=str(app.options.port);
				temp.password="";
				temp.title_=app.options.world_name;
				temp.seed="1877";
				temp.mode_=app.options.pvp;
				temp.listed=true;
				temp.slots_=32;
			}
			if(which=="ship")temp.boat=app.net.d.boat;
			if(which=="crew"){
				temp.channel=0;
				temp.chat="";
				temp.ask_="10";
				temp.reason="";
				temp.offer_item=0;
				temp.guild="";
			}
			if(which=="map"){
				Var place=app.net.view_.me_.p;
				chart_point=place;
				map_scroll=place;
				map_zoom=4;
				if(pick>=0){
					chart_point=app.net.world.islands[pick].p;
					map_scroll=chart_point;
				}
			}
		}
		modal="";
		page=which;
		tab=section;
		focus=pick;
		sheet=0;
		warning="";
		visible=true;
		net=app.net;
		// Allein an Bord führt P direkt zum Anheuern.
		if(which=="crew"&&section==0&&T(net)&&net.role==NetChannel.SOLO)tab=UiSocial.HIRE;
		hold();
		refresh();
		return default;
	}

	// Allein hält das Spiel in Pause, Einstellungen und bei verlassenem Fenster an, im entspannten Modus auch in Menüs
	// an Land. An Bord fährt das Schiff hinter jedem anderen Menü weiter.
	public Var hold()=>hold(((Var)false));
	public Var hold(Var away)
	{
		if(!T(net)||!T(net.linked)||net.role!=NetChannel.SOLO)return default;
		if(!T(is_open())){
			net.paused=false;
			return default;
		}
		bool still=In(page,A("pause","settings","credits"))||page=="help"&&previous=="pause";
		bool ashore=!T(net.view_.is_empty())&&net.view_.me_.deck==0;
		net.paused=T(away)||still||page!="talk"&&T(app.options.relaxed)&&ashore;
		return default;
	}

	public Var back()
	{
		if(modal!=""){
			modal="";
			refresh();
			return default;
		}
		{
			if(page=="map"&&this is UiJournal journal&&journal.EndSearch())return default;
			Var t2_=page;
			if(t2_=="main")open("exit");
			else if(t2_=="archive")open("saves",0,tab);
			else if(t2_=="editor"&&previous=="saves")open("saves",0,temp.get("edit_slot",0));
			else if(t2_=="exit"||t2_=="editor"||t2_=="browser"||t2_=="saves")open("main");
			else if(t2_=="settings"||t2_=="help"||t2_=="credits"){
				if(page=="credits")_=(previous=="settings"?open("settings",3):open("main"));
				else if(T(app.playing)){
					if(previous=="pause"||page=="settings")open("pause");
					else {close();}
				}
				else {open("main");}
			}
			else if(t2_=="joining")app.go_home();
			else if(t2_=="pause")close();
			else if(t2_=="fail")app.go_home();
			else if(t2_=="port")close();
			else {close();}
		}
		sound("back");
		return default;
	}

	public Var confirm(Var question,Var action)
	{
		modal=question;
		confirmation=action;
		refresh();
		return default;
	}

	public Var _execute()
	{
		modal="";
		if(T(confirmation.is_valid()))confirmation.call();
		if(T(is_open()))refresh();
		return default;
	}

	public Var refresh()
	{
		if(!T(requested)){
			requested=true;
			fn("_build").call_deferred();
		}
		return default;
	}

	public Var _build()
	{
		requested=false;
		if(!T(is_open()))return default;
		Var is_new=active_page!=page;
		active_page=page;
		Var input_name="";
		Var previous_caret=0;
		if(T(current_input())){
			foreach(Var k in Iter(text_fields)){
				if(T(is_instance_valid(text_fields[k]))&&T(text_fields[k].has_focus())){
					input_name=k;
					previous_caret=text_fields[k].caret_column;
				}
			}
		}
		if(!T(is_new)&&T(preview)&&T(is_instance_valid(preview)))model_spin=preview.yaw;
		if(T(ui)){
			ui.hide();
			ui.queue_free();
		}
		ui=(Var)new Control();
		add_child(ui);
		ui.mouse_filter=Control.MOUSE_FILTER_STOP;
		text_fields.clear();
		cards.clear();
		map_area=Nil;
		preview=Nil;
		wallet_label=Nil;
		background=(Var)new ColorRect();
		ui.add_child(background);
		Var mat=(Var)new ShaderMaterial();
		mat.shader=load("res://shaders/menu.shader");
		mat.set_shader_parameter("title",page=="main");
		background.material=mat;
		background.mouse_filter=Control.MOUSE_FILTER_IGNORE;
		// Beim Gespräch bleibt die Welt sichtbar.
		background.visible=page!="talk";
		// Läuft die Fahrt weiter, bleibt die See hinter dem Menü zu sehen.
		if(T(app.playing)&&T(net)&&!T(net.paused)){
			background.material=Nil;
			background.color=Col("04121a8c");
		}
		panel=(Var)new Control();
		panel.size_=(page=="main"?PAPER:M);
		ui.add_child(panel);
		panel.mouse_filter=Control.MOUSE_FILTER_IGNORE;
		_fit();
		net=app.net;
		if(page=="map"&&focus<0&&T(is_new))focus=net.world.at(chart_point);
		draw_page();
		if(modal!=""){
			Var shade=(Var)new ColorRect();
			shade.position_=-Vec2(500,500);
			shade.size_=panel.size_+Vec2(1000,1000);
			shade.color=Col("031019c8");
			panel.add_child(shade);
			Var x=panel.size_.x*0.5-275;
			Var y=panel.size_.y*0.5-121;
			box(x,y,550,242,true);
			txt("Bestätigen",x+27,y+33,496,37,25,UiInk.GOLD,UiInk.title_font,1);
			txt(modal,x+36,y+75,478,68,18,UiInk.CREAM,UiInk.TEXT,1,true);
			btn(x+46,y+165,213,45,"Abbrechen","cross",fn("back"));
			btn(x+289,y+165,213,45,"Bestätigen","tick",fn("_execute"),"primary");
		}
		if(T(is_new)){
			{Var t3_=panel.modulate;t3_.a=0.0;panel.modulate=t3_;}
			Var center=panel.position_;
			{Var t4_=panel.position_;t4_.y+=9;panel.position_=t4_;}
			Var fade=panel.create_tween().set_parallel(true);
			fade.set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT);
			fade.tween_property(panel,"modulate:a",1.0,0.196);
			fade.tween_property(panel,"position",center,0.198);
		}
		if(In(input_name,text_fields)&&modal==""&&!T(is_new)){
			Var field=text_fields[input_name];
			field.grab_focus();
			field.caret_column=previous_caret;
		}
		changes+=1;
		last_refresh=age;
		if(T(net))old_hash=net.info_version;
		return default;
	}

	public virtual Var draw_page()
	{
		return default;
	}

	public Var go_tab(Var idx)=>go_tab(idx,((Var)(-1)));
	public Var go_tab(Var idx,Var pick)
	{
		idx=toint(idx);pick=toint(pick);
		tab=idx;
		focus=pick;
		sheet=0;
		quantity=1;
		refresh();
		return default;
	}

	public Var choose(Var idx)
	{
		idx=toint(idx);
		focus=idx;
		quantity=1;
		refresh();
		return default;
	}

	public Var command(Var op)=>command(op,((Var)0),((Var)0),((Var)""),((Var)true));
	public Var command(Var op,Var a)=>command(op,a,((Var)0),((Var)""),((Var)true));
	public Var command(Var op,Var a,Var b)=>command(op,a,b,((Var)""),((Var)true));
	public Var command(Var op,Var a,Var b,Var s)=>command(op,a,b,s,((Var)true));
	public Var command(Var op,Var a,Var b,Var s,Var redraw)
	{
		a=toint(a);b=toint(b);redraw=tobool(redraw);
		if(T(net)&&T(net.linked)){
			net.@do(op,a,b,s);
			pending_action=age+0.09;
			if(T(redraw)&&net.role!=NetChannel.CLIENT){
				net._home();
				refresh();
			}
		}
		return default;
	}

	public Var drawing(Var x,Var y,Var w,Var h,Var action)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);
		Var c=(Var)UiSurface.New();
		c.position_=Vec2(x,y);
		c.size_=Vec2(w,h);
		c.painter=action;
		c.mouse_filter=Control.MOUSE_FILTER_IGNORE;
		panel.add_child(c);
		return c;
	}

	public Var txt(Var text,Var x,Var y,Var w,Var h)=>txt(text,x,y,w,h,((Var)18),UiInk.CREAM,UiInk.BOLD,((Var)0),((Var)false));
	public Var txt(Var text,Var x,Var y,Var w,Var h,Var fs)=>txt(text,x,y,w,h,fs,UiInk.CREAM,UiInk.BOLD,((Var)0),((Var)false));
	public Var txt(Var text,Var x,Var y,Var w,Var h,Var fs,Var color)=>txt(text,x,y,w,h,fs,color,UiInk.BOLD,((Var)0),((Var)false));
	public Var txt(Var text,Var x,Var y,Var w,Var h,Var fs,Var color,Var font)=>txt(text,x,y,w,h,fs,color,font,((Var)0),((Var)false));
	public Var txt(Var text,Var x,Var y,Var w,Var h,Var fs,Var color,Var font,Var align)=>txt(text,x,y,w,h,fs,color,font,align,((Var)false));
	public Var txt(Var text,Var x,Var y,Var w,Var h,Var fs,Var color,Var font,Var align,Var wrap)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);fs=toint(fs);align=toint(align);wrap=tobool(wrap);
		Var c=(Var)new Label();
		c.position_=Vec2(x,y);
		c.size_=Vec2(w,h);
		c.add_theme_font_override("font",font);
		c.add_theme_font_size_override("font_size",fs);
		c.add_theme_color_override("font_color",color);
		c.add_theme_constant_override("line_spacing",3);
		c.vertical_alignment=K.VERTICAL_ALIGNMENT_CENTER;
		c.horizontal_alignment=align;
		c.clip_text=true;
		c.mouse_filter=Control.MOUSE_FILTER_IGNORE;
		if(T(wrap))c.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART;
		else {c.text_overrun_behavior=TextServer.OVERRUN_TRIM_ELLIPSIS;}
		c.text=text;
		panel.add_child(c);
		return c;
	}

	public Var cap(Var text,Var x,Var y,Var w)=>cap(text,x,y,w,UiInk.GOLD,((Var)0));
	public Var cap(Var text,Var x,Var y,Var w,Var color)=>cap(text,x,y,w,color,((Var)0));
	public Var cap(Var text,Var x,Var y,Var w,Var color,Var align)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);align=toint(align);
		return txt(text.to_upper(),x,y,w,24,13,color,UiInk.small_font,align);
	}

	public Var paragraph(Var text,Var x,Var y,Var w)=>paragraph(text,x,y,w,((Var)58),((Var)17),UiInk.SUB);
	public Var paragraph(Var text,Var x,Var y,Var w,Var h)=>paragraph(text,x,y,w,h,((Var)17),UiInk.SUB);
	public Var paragraph(Var text,Var x,Var y,Var w,Var h,Var fs)=>paragraph(text,x,y,w,h,fs,UiInk.SUB);
	public Var paragraph(Var text,Var x,Var y,Var w,Var h,Var fs,Var color)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);fs=toint(fs);
		return txt(text,x,y,w,h,fs,color,UiInk.TEXT,0,true);
	}

	public Var box(Var x,Var y,Var w,Var h)=>box(x,y,w,h,((Var)false),Color.TRANSPARENT);
	public Var box(Var x,Var y,Var w,Var h,Var main)=>box(x,y,w,h,main,Color.TRANSPARENT);
	public Var box(Var x,Var y,Var w,Var h,Var main,Var color)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);main=tobool(main);
		return drawing(x,y,w,h,Lam(_q6=>{Var c=Arg(_q6,0);
			if(T(main))UiInk.panel(c,Box2(Vec2(1,1),c.size_-Vec2(2,2)),true,(!T(color.a)?Col("071f2afc"):color));
			else {UiInk.plate(c,Box2(Vec2(1,1),c.size_-Vec2(2,2)),(!T(color.a)?Col("102e39d4"):color),UiInk.alpha(UiInk.GOLD,0.205),6);}
			return default;}));
	}

	public Var sym(Var icon_name,Var x,Var y)=>sym(icon_name,x,y,((Var)22),UiInk.GOLD);
	public Var sym(Var icon_name,Var x,Var y,Var diam)=>sym(icon_name,x,y,diam,UiInk.GOLD);
	public Var sym(Var icon_name,Var x,Var y,Var diam,Var col)
	{
		x=tofloat(x);y=tofloat(y);diam=tofloat(diam);
		drawing(x,y,diam,diam,Lam(_q5=>{Var c=Arg(_q5,0);UiInk.icon(c,icon_name,c.size_*0.5,diam,col);return default;}));
		return default;
	}

	public Var line(Var x,Var y,Var w)=>line(x,y,w,Col("8568417d"));
	public Var line(Var x,Var y,Var w,Var color)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);
		drawing(x,y,w,1,Lam(_q4=>{Var c=Arg(_q4,0);c.draw_line(Vector2.ZERO,Vec2(w,0),color,1.0,true);return default;}));
		return default;
	}

	public Var pip(Var x,Var y,Var w,Var h,Var value)=>pip(x,y,w,h,value,UiInk.AQUA);
	public Var pip(Var x,Var y,Var w,Var h,Var value,Var hue)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);value=tofloat(value);
		drawing(x,y,w,h,Lam(_q6=>{Var c=Arg(_q6,0);UiInk.bar(c,Box2(Vector2.ZERO,c.size_),value,hue);return default;}));
		return default;
	}

	public Var btn(Var x,Var y,Var w,Var h,Var label,Var icon_name,Var action)=>btn(x,y,w,h,label,icon_name,action,((Var)"base"),((Var)false),((Var)true),((Var)""),((Var)""));
	public Var btn(Var x,Var y,Var w,Var h,Var label,Var icon_name,Var action,Var kind)=>btn(x,y,w,h,label,icon_name,action,kind,((Var)false),((Var)true),((Var)""),((Var)""));
	public Var btn(Var x,Var y,Var w,Var h,Var label,Var icon_name,Var action,Var kind,Var active)=>btn(x,y,w,h,label,icon_name,action,kind,active,((Var)true),((Var)""),((Var)""));
	public Var btn(Var x,Var y,Var w,Var h,Var label,Var icon_name,Var action,Var kind,Var active,Var available)=>btn(x,y,w,h,label,icon_name,action,kind,active,available,((Var)""),((Var)""));
	public Var btn(Var x,Var y,Var w,Var h,Var label,Var icon_name,Var action,Var kind,Var active,Var available,Var key)=>btn(x,y,w,h,label,icon_name,action,kind,active,available,key,((Var)""));
	public Var btn(Var x,Var y,Var w,Var h,Var label,Var icon_name,Var action,Var kind,Var active,Var available,Var key,Var tip)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);active=tobool(active);available=tobool(available);
		Var c=(Var)UiButton.New();
		c.position_=Vec2(x,y);
		c.size_=Vec2(w,h);
		c.caption=label;
		c.name_=((label+" "+str(panel.get_child_count()))).validate_node_name();
		c.pic=icon_name;
		c.skin=kind;
		c.selected=active;
		c.disabled=!T(available);
		c.key_=key;
		c.tooltip_text=tip;
		c.pressed.connect(Lam(_q13=>{
			if(T(c.disabled)||!T(c.is_visible_in_tree()))return default;
			sound("tap");
			if(T(action.is_valid()))action.call();
			return default;}));
		c.button_down.connect(Lam(_q14=>{press_hold=age+0.6;return default;}));
		c.button_up.connect(Lam(_q15=>{press_hold=0.0;return default;}));
		c.mouse_entered.connect(Lam(_q16=>{if(!T(c.disabled)&&age-last_refresh>0.16)sound("hover");return default;}));
		panel.add_child(c);
		return c;
	}

	public Var row(Var x,Var y,Var w,Var h,Var label,Var description,Var icon_name,Var action)=>row(x,y,w,h,label,description,icon_name,action,((Var)false),((Var)""));
	public Var row(Var x,Var y,Var w,Var h,Var label,Var description,Var icon_name,Var action,Var active)=>row(x,y,w,h,label,description,icon_name,action,active,((Var)""));
	public Var row(Var x,Var y,Var w,Var h,Var label,Var description,Var icon_name,Var action,Var active,Var key)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);active=tobool(active);
		Var c=btn(x,y,w,h,label,icon_name,action,"entry",active,true,key);
		c.blurb=description;
		return c;
	}

	public Var edit(Var k,Var x,Var y,Var w,Var content,Var placeholder)=>edit(k,x,y,w,content,placeholder,((Var)32),((Var)false));
	public Var edit(Var k,Var x,Var y,Var w,Var content,Var placeholder,Var limit)=>edit(k,x,y,w,content,placeholder,limit,((Var)false));
	public Var edit(Var k,Var x,Var y,Var w,Var content,Var placeholder,Var limit,Var secret)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);limit=toint(limit);secret=tobool(secret);
		Var field=(Var)new LineEdit();
		field.position_=Vec2(x,y);
		field.size_=Vec2(w,43);
		field.add_theme_font_override("font",UiInk.BOLD);
		field.add_theme_font_size_override("font_size",17);
		field.add_theme_color_override("font_color",UiInk.CREAM);
		field.add_theme_color_override("font_placeholder_color",UiInk.alpha(UiInk.SUB,0.66));
		field.add_theme_color_override("caret_color",UiInk.GOLD);
		foreach(Var t in Iter(A("normal","focus","read_only"))){
			Var style=(Var)new StyleBoxFlat();
			style.bg_color=Col("061a22");
			style.border_color=(t=="focus"?UiInk.GOLD:Col("43606a"));
			style.set_border_width_all(1);
			style.set_corner_radius_all(4);
			style.content_margin_left=12;
			style.content_margin_right=12;
			field.add_theme_stylebox_override(t,style);
		}
		field.max_length=limit;
		field.text=content;
		field.secret_=secret;
		field.placeholder_text=placeholder;
		field.text_changed.connect(Lam(_q11=>{Var value=Arg(_q11,0);temp[k]=value;return default;}));
		temp[k]=content;
		panel.add_child(field);
		text_fields[k]=field;
		return field;
	}

	public Var tabs(Var names,Var x,Var y,Var width)
	{
		x=toint(x);y=toint(y);width=toint(width);
		Var w=(width-5.0*(names.size()-1))/names.size();
		foreach(Var i in Iter(names.size())){
			Var c=btn(x+i*(w+5),y,w,41,names[i],"",fn("go_tab").bind(i),"tab",tab==i);
			c.text_size=16;
		}
		return default;
	}

	public Var cycle(Var x,Var y,Var w,Var label,Var entry,Var action)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);
		txt(label,x,y,w*0.36,41,16,UiInk.SUB);
		btn(x+w*0.36,y,41,41,"","left",action.bind(-1),"icon",false,true,"","Zurück");
		txt(entry,x+w*0.36+43,y,w*0.64-86,41,17,UiInk.CREAM,UiInk.BOLD,1);
		btn(x+w-41,y,41,41,"","right",action.bind(1),"icon",false,true,"","Weiter");
		return default;
	}

	public Var toggle(Var x,Var y,Var w,Var b,Var action)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);b=tobool(b);
		btn(x,y,w,39,(T(b)?((Var)"An"):((Var)"Aus")),(T(b)?((Var)"tick"):((Var)"cross")),action,"toggle",b);
		return default;
	}

	public Var preview_at(Var x,Var y,Var w,Var h,Var what,Var data)=>preview_at(x,y,w,h,what,data,A());
	public Var preview_at(Var x,Var y,Var w,Var h,Var what,Var data,Var equip)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);h=tofloat(h);
		drawing(x,y,w,h,Lam(_q7=>{Var c=Arg(_q7,0);
			Var mid=c.size_*0.5;
			Var r=minf(c.size_.y,c.size_.x)*0.438;
			for(long _j=0,_je=5;_j<_je;_j++){
				Var j=_j;
				c.draw_circle(mid,r*(1.0-0.154*j),UiInk.alpha(Col("346361"),0.064),true,-1,true);
			}
			for(long _j2=0,_j2e=2;_j2<_j2e;_j2++){
				Var j2=_j2;
				c.draw_arc(mid,r+7*j2,0,TAU,92,UiInk.alpha(UiInk.GOLD,0.083),1.4,true);
			}
			UiInk.rose(c,mid,r*1.044,UiInk.alpha(UiInk.GOLD,0.057));
			return default;}));
		preview=(Var)UiPreview.New();
		preview.position_=Vec2(x,y);
		preview.size_=Vec2(w,h);
		panel.add_child(preview);
		preview.setup(app.studio,what,data,equip,model_spin);
		return default;
	}

	public Var frame(Var title,Var pic)=>frame(title,pic,((Var)true));
	public Var frame(Var title,Var pic,Var nav)
	{
		nav=tobool(nav);
		box(0,0,M.x,M.y,true);
		sym(pic,32,26,32);
		txt(title,81,18,625,47,29,UiInk.PALE,UiInk.title_font);
		if(T(app.playing)&&T(net)&&!T(net.d.is_empty())){
			sym("gold",915,30,24);
			wallet_label=txt(str(net.d.gold)+" Gold",948,17,180,51,19,UiInk.PALE);
		}
		btn(1172,21,44,43,"","close",fn("back"),"icon",false,true,"","Zurück  [Esc]");
		line(29,79,M.x-58);
		if(T(nav)){
			Var w=194;
			foreach(Var i in Iter(NAVS.size())){
				Var n=NAVS[i];
				Var c=btn(28+i*(w+5),93,w,46,n[1],n[2],fn("open").bind(n[0]),"tab",page==n[0],true,n[3]);
				c.text_size=16;
			}
		}
		if(warning!="")txt(warning,180,660,880,35,16,UiInk.RED,UiInk.BOLD,1);
		return default;
	}

	public Var steps(Var x,Var y,Var w,Var n,Var unit)
	{
		x=tofloat(x);y=tofloat(y);w=tofloat(w);n=toint(n);unit=toint(unit);
		Var total=ceili(tofloat(n)/unit);
		if(total<=1)return default;
		btn(x,y,41,35,"","left",fn("_flip").bind(-1),"icon",false,sheet>0,"","Vorherige Seite");
		btn(x+w-41,y,41,35,"","right",fn("_flip").bind(1),"icon",false,sheet+1<total,"","Nächste Seite");
		txt(((Var)("Seite %d / %d"))%A(sheet+1,total),x+47,y,w-94,35,15,UiInk.SUB,UiInk.BOLD,1);
		return default;
	}

	public Var _flip(Var direction)
	{
		direction=toint(direction);
		sheet=maxi(0,sheet+direction);
		refresh();
		return default;
	}

	public override Var _exit_tree()
	{
		finder.close();
		return default;
	}
}
}
