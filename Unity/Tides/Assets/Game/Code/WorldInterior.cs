#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Schankraum: gebaute Stube, Kaminfeuer, Kronleuchter, Gäste, Katze und Papagei. Grundriss und Plätze: SimTaproom.cs.</summary>
public sealed class WorldInterior : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var UP=Vector3.UP;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var BK=Vector3.BACK;
	public const double H=SimTaproom.CEILING;
	public static readonly Var OAK=Col(0.29,0.18,0.11,ArtMatter.BEAM/255.0);
	public static readonly Var BRASS=Col(0.83,0.61,0.27,ArtMatter.BRASS/255.0);
	public static readonly Var IRON=Col(0.13,0.13,0.145,ArtMatter.IRON/255.0);
	public static readonly Var RED=Col(0.52,0.11,0.10,ArtMatter.WOOL/255.0);
	// Räder mit Kerzen unter den Dachbindern: Ort der Nabe.
	public static readonly Var WHEELS=A(Vec3(-5.4,4.3,2.4),Vec3(-0.2,4.3,0.9),Vec3(5.0,4.3,1.0));
	// Putz und Stoffe je Hafen, damit nicht jedes Gasthaus gleich aussieht.
	public static readonly Var PLASTERS=A(Col("e6d3ac"),Col("d9c7a6"),Col("dcb893"),Col("c9cdb4"),Col("d8c0a8"),Col("bccbc6"),Col("e2d2b6"));
	public static readonly Var CLOTHS=A(Col("23606b"),Col("8c2f2b"),Col("2f5a45"),Col("6b3a5c"),Col("9a6a24"),Col("34486f"));
	public static readonly Var LINES=D(SimTaproom.PLAYER_A,A("Wie viele Inseln hast du gezählt?","Das ist die Sichelbucht.","Den Leuchtturm siehst du schon von hier."),SimTaproom.PLAYER_B,A("Hier fehlt ein Riff!","Mein Kompass spinnt wieder.","Zeig mal deine Karte."),SimTaproom.DRINKER_A,A("Auf die Bernsteinsee!","Drei Monate Zwieback. Und jetzt das hier!","Hoch die Krüge!"),SimTaproom.DRINKER_B,A("So groß war der Fangarm. So groß!","Noch einen für den Heimweg.","Prost auf den Wind!"),SimTaproom.LEANER,A("Der Tee weckt selbst die Möwen.","Der Wirt schreibt an, sagt er.","Hörst du? Mein Lied."),SimTaproom.SERVER,A("Vorsicht, heiß und voll!","Wer hatte den Eintopf?","Bin gleich bei dir!"),SimTaproom.LONER,A("Nicht so laut …","Das Schiff kommt bei Neumond.","Ich war nie hier."),SimTaproom.CHAMPION,A("Drück doch! Oder streichelst du mich?","Wer will als Nächster?","Mein Arm schläft gleich ein."),SimTaproom.CHALLENGER,A("Gleich hab ich ihn. Gleich!","Der Tisch wackelt! Das gilt nicht!","Nur noch ein kleines Stück."),SimTaproom.FAN,A("Los, drück zu!","Komm, das schaffst du!","Hoch! Hoch! Hoch!"),SimTaproom.DANCER_A,A("Schneller, Spielmann!","Pass auf meine Füße auf!","Noch ein Lied!"),SimTaproom.WATCHER,A("He, da unten! Ich will schlafen!","Von hier oben sehe ich alle Karten.","Singt lauter, ich höre nichts!"),SimTaproom.COMER,A("Wirtschaft! Ein Krug vom Guten!","Nur einer. Ich muss gleich weiter.","Draußen pfeift der Wind. Schön hier."));
	public Var studio;
	public Var world;
	public Var grade=2;
	public Var port=-1;
	public Var live=false;
	// Gleiche Einträge wie villagers.cast, damit Namen und Sprechblasen im HUD ohne Sonderweg erscheinen.
	public Var cast=D();
	public Var busy=-1;
	public Var mouth=0.0;
	public Var parley;
	public Var age=-1.0;
	public Var seen=-1.0;
	public Var stale=0.0;
	public Var shell;
	public Var flames=A();
	public Var wheels=A();
	public Var lamps=A();
	public Var hearth;
	public Var panes;
	public Var daylight;
	public Var cat;
	public Var parrot;
	public Var ship;
	public Var crowd;
	public Var bout_push=0.0;
	public Var toast_at=-99.0;
	public Var cheer_at=-99.0;
	public Var walked=Vector2.INF;
	public Var tune;
	public Var talk_at=4.0;
	public Var said=0;
	public Var runtime=0.0;

	public WorldInterior()
	{
	}
	public static WorldInterior New()=>new WorldInterior();

	public Var setup(Var art,Var chart,Var q)
	{
		q=toint(q);
		studio=art;
		world=chart;
		grade=q;
		name="Schankraum";
		visible=false;
		return default;
	}

	public static Var origin(Var chart,Var id)
	{
		id=toint(id);
		return SimBook.vec(SimChart.inn(chart.islands[id]).p,SimTaproom.DEPTH);
	}

	public Var enter(Var id)
	{
		id=toint(id);
		if(port!=id){
			leave();
			port=id;
			position=origin(world,id);
			shell=(Var)new Node3D();
			add_child(shell);
			Var dyes=A(PLASTERS[id%PLASTERS.size()],Color.WHITE,CLOTHS[id%CLOTHS.size()]);
			_model("TavernHall",Vector3.ZERO,dyes);
			{Var glow=_model("TavernGlow",Vector3.ZERO);glow.material_override=_hot();}
			if(id==0){{Var gull=_model("TavernGull",Vec3(0,SimTaproom.LOFT+1.02,SimTaproom.GALLERY.end_.y-0.1));gull.scale_=Vector3.ONE*0.82;}}
			_dress();
		}
		live=true;
		visible=true;
		return default;
	}

	public Var leave()
	{
		live=false;
		visible=false;
		port=-1;
		busy=-1;
		if(T(tune))tune.stop();
		tune=Nil;
		if(T(crowd))crowd.stop();
		crowd=Nil;
		foreach(Var item in Iter(cast.values()))item.node_.queue_free();
		cast.clear();
		if(T(shell))shell.queue_free();
		shell=Nil;
		flames.clear();
		wheels.clear();
		lamps.clear();
		ship=Nil;
		return default;
	}

	// Ein Teil aus tools/world/tavern.py. Schatten werfen nur Figuren, die Ecken der Möbel sind schon dunkel gemalt.
	public Var _model(Var key,Var at)=>_model(key,at,A(),Nil);
	public Var _model(Var key,Var at,Var dyes)=>_model(key,at,dyes,Nil);
	public Var _model(Var key,Var at,Var dyes,Var parent)
	{
		Var node=(Var)new MeshInstance3D();
		node.name_=key;
		node.mesh_=studio.works.part(key);
		node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		node.position_=at;
		(T(parent)?parent:shell).add_child(node);
		foreach(Var i in Iter(dyes.size()))node.set_instance_shader_parameter(A("dye_wall","dye_roof","dye_trim")[i],dyes[i]);
		return node;
	}

	// Flammen und Laternenglas heller als Weiß, damit sie im Bild glühen.
	public Var _hot()
	{
		if(!T(studio.cache.has("room/hot"))){
			Var mat=ArtForge.matte(true);
			mat.vertex_color_use_as_albedo=true;
			mat.albedo_color=Col(2.3,2.0,1.6);
			{Var t1_=studio.cache;t1_["room/hot"]=mat;}
		}
		return studio.cache["room/hot"];
	}

	public Var _mug(Var m,Var at)=>_mug(m,at,((Var)true));
	public Var _mug(Var m,Var at,Var foam)
	{
		foam=tobool(foam);
		Var wood=Col(0.50,0.33,0.19,ArtMatter.BEAM/255.0);
		m.cylinder(at,0.145,0.062,wood,10,0.055);
		m.cylinder(at+UP*0.025,0.018,0.065,IRON,10);
		m.cylinder(at+UP*0.105,0.018,0.060,IRON,10);
		m.ring(at+Vec3(0.082,0.075,0),BK,0.042,0.011,wood,9);
		if(T(foam))m.ball(at+UP*0.145,Vec3(0.054,0.026,0.054),Col(0.95,0.91,0.80,0.0),9,4);
		return default;
	}

	public static Var _cat_body(Var m)
	{
		Var fur=Col(0.80,0.46,0.18,ArtMatter.HAIR/255.0);
		m.ball(Vec3(0,0.095,0),Vec3(0.21,0.10,0.15),fur,14,8);
		m.ball(Vec3(0.10,0.09,0.04),Vec3(0.12,0.085,0.115),fur.darkened(0.08),12,7);
		for(long _k=0,_ke=9;_k<_ke;_k++){
			Var k=_k;
			Var a=-0.4+k*0.27;
			m.ball(Vec3(cos(a)*0.20,0.045,0.02+sin(a)*0.17),Vector3.ONE*(0.042-0.002*k),fur.darkened(0.12*(k%2)),7,5);
		}
		return default;
	}

	public static Var _cat_head(Var m)
	{
		Var fur=Col(0.80,0.46,0.18,ArtMatter.HAIR/255.0);
		m.ball(Vector3.ZERO,Vec3(0.082,0.072,0.078),fur,12,8);
		m.ball(Vec3(0,-0.018,-0.062),Vec3(0.038,0.028,0.03),Col(0.95,0.88,0.76,0.0),8,5);
		m.ball(Vec3(0,-0.006,-0.092),Vec3(0.011,0.008,0.008),Col(0.78,0.36,0.36,0.0),6,4);
		foreach(Var s in Iter(A(-1,1))){
			m.tube(Vec3(s*0.045,0.045,0.0),Vec3(s*0.062,0.115,0.005),0.033,0.002,fur,6);
			m.beam(Vec3(s*0.022,0.014,-0.073),Vec3(s*0.050,0.018,-0.062),0.008,Col(0.10,0.06,0.04,0.0),0.006);
		}
		return default;
	}

	public static Var _parrot(Var m)
	{
		Var red=Col(0.78,0.13,0.10,ArtMatter.HAIR/255.0);
		m.ball(Vec3(0,0.16,0),Vec3(0.075,0.13,0.085),red,12,8);
		m.ball(Vec3(0,0.315,-0.02),Vec3(0.062,0.062,0.066),red,11,7);
		m.ball(Vec3(0,0.305,-0.085),Vec3(0.022,0.034,0.035),Col(0.13,0.12,0.12,0.0),8,5);
		foreach(Var s in Iter(A(-1,1))){
			m.ball(Vec3(s*0.052,0.32,-0.045),Vec3(0.012,0.02,0.02),Col(0.95,0.93,0.86,0.0),7,4);
			m.ball(Vec3(s*0.060,0.32,-0.048),Vec3(0.006,0.009,0.009),Col(0.03,0.03,0.03,0.0),6,4);
			m.ball(Vec3(s*0.072,0.16,0.015),Vec3(0.028,0.115,0.07),Col(0.13,0.33,0.68,ArtMatter.HAIR/255.0),9,6);
			m.ball(Vec3(s*0.074,0.12,0.03),Vec3(0.026,0.05,0.06),Col(0.93,0.70,0.16,ArtMatter.HAIR/255.0),8,5);
		}
		m.beam(Vec3(0,0.08,0.06),Vec3(0,-0.20,0.16),0.05,red,0.02);
		m.beam(Vec3(0,0.06,0.07),Vec3(0,-0.13,0.15),0.07,Col(0.13,0.33,0.68,ArtMatter.HAIR/255.0),0.018);
		return default;
	}

	public static Var _perch(Var m)
	{
		m.tube(Vector3.ZERO,UP*0.72,0.022,0.018,BRASS,8);
		m.cylinder(Vector3.ZERO,0.03,0.13,BRASS,14);
		m.tube(Vec3(-0.17,0.72,0),Vec3(0.17,0.72,0),0.016,0.016,OAK,8);
		m.cylinder(Vec3(0.17,0.70,0),0.05,0.035,BRASS,9,0.045);
		return default;
	}

	public Var _lamp(Var at,Var reach,Var power,Var shadow)=>_lamp(at,reach,power,shadow,Col("ffc387"));
	public Var _lamp(Var at,Var reach,Var power,Var shadow,Var color)
	{
		reach=tofloat(reach);power=tofloat(power);shadow=tobool(shadow);
		Var light=(Var)new OmniLight3D();
		light.position_=at;
		light.omni_range=reach;
		light.omni_attenuation=1.15;
		light.light_color=color;
		light.light_energy=power;
		light.light_specular=0.35;
		light.shadow_enabled=shadow;
		light.shadow_bias=0.04;
		light.shadow_normal_bias=1.4;
		light.set_meta("power",power);
		shell.add_child(light);
		return light;
	}

	public Var _part(Var key,Var maker)=>_part(key,maker,((Var)false),Nil);
	public Var _part(Var key,Var maker,Var lit)=>_part(key,maker,lit,Nil);
	public Var _part(Var key,Var maker,Var lit,Var parent)
	{
		lit=tobool(lit);
		return ArtForge.render((T(parent)?parent:shell),ArtFauna.cached(studio,"room/"+key,maker,lit),key,!T(lit)&&grade>1);
	}

	public Var _dress()
	{
		// Fensterscheiben: Himmelslicht am Tag, Mondblau in der Nacht.
		panes=(Var)new StandardMaterial3D();
		panes.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
		{Var pane=_model("TavernPane",Vector3.ZERO);pane.material_override=panes;}
		daylight=_lamp(Vec3(7.4,2.4,1.6),8.5,0.0,false,Col("bcd8ee"));
		foreach(Var at in Iter(WHEELS)){
			Var wheel=(Var)new Node3D();
			// Aufgehängt am Binder, das Rad pendelt um den Haken.
			wheel.position_=at+UP*1.45;
			shell.add_child(wheel);
			_model("TavernWheel",-UP*1.45,A(),wheel);
			{Var glow=_model("TavernWheelGlow",-UP*1.45,A(),wheel);glow.material_override=_hot();}
			wheels.append(wheel);
			lamps.append(_lamp(at-UP*0.35,9.0,1.9,grade>=2&&lamps.size()==1));
		}
		hearth=_lamp(Vec3(-7.2,1.05,-0.6),8.0,2.9,grade>=2,Col("ff9146"));
		// Unter der Galerie, auf der Bühne, oben vor den Zimmern, neben der Haustür.
		foreach(Var x in Iter(A(-2.3,2.3)))lamps.append(_lamp(Vec3(x,2.2,-4.0),5.2,1.25,false));
		lamps.append(_lamp(Vec3(6.9,2.6,-4.1),5.0,1.5,false,Col("ffc47c")));
		lamps.append(_lamp(Vec3(0.5,4.75,-5.4),5.0,1.1,false));
		if(grade>0)lamps.append(_lamp(Vec3(0,2.5,5.7),4.2,0.8,false));
		for(long _i=0,_ie=5;_i<_ie;_i++){
			Var i=_i;
			Var tongue=fire_card(studio);
			tongue.position_=Vec3(-8.42+0.12*(i%2),0.30,-1.08+i*0.25);
			tongue.scale_=Vec3(0.62,0.74+0.26*(In(i,A(1,2,3))?((Var)1):((Var)0)),1.0);
			shell.add_child(tongue);
			flames.append(tongue);
		}
		if(grade>0)shell.add_child(_embers());
		// Namen des Hauses über dem Tresen, Tagesgericht auf der Tafel.
		_label(SimBook.inn_name(port),Vec3(0,SimTaproom.LOFT+0.30,SimTaproom.GALLERY.end_.y+0.15),Vector3.ZERO,0.0031,Col("f3c66c"),92,UiInk.title_font);
		Var meal=SimBook.DISHES[port%2+1];
		_label(((Var)("HEUTE\n%s\n%d Gold\n\nZIMMER\n15 Gold"))%A(meal[0].replace(" ","\n"),meal[1]),Vec3(5.0,0.0,-2.95)+Basis.from_euler(Vec3(-0.14,0.35,0))*Vec3(0,0.87,0.045),Vec3(-0.14,0.35,0),0.0022,Col("e9e6d8"),50,UiInk.BOLD);
		// Schiffsmodell an Tauen über dem Raum.
		ship=(Var)new Node3D();
		ship.position_=Vec3(2.4,4.15,3.9);
		shell.add_child(ship);
		Var model=studio.ship(ship,3,A(1,3,0,2),1);
		model.scale_=Vector3.ONE*0.085;
		foreach(Var _child in Iter(model.find_children("*","GeometryInstance3D",true,false))){
			Var child=_child;
			child.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		}
		// Katze am Kamin, Papagei auf dem Tresen.
		cat=(Var)new Node3D();
		cat.position_=Vec3(-7.0,0.03,-1.15);
		{Var t5_=cat.rotation;t5_.y=0.9;cat.rotation=t5_;}
		shell.add_child(cat);
		_part("cat",sfn(typeof(WorldInterior),"_cat_body"),false,cat);
		{Var t6_=_part("cathead",sfn(typeof(WorldInterior),"_cat_head"),false,cat);t6_.position_=Vec3(-0.17,0.10,0.06);}
		Var perch=_part("perch",sfn(typeof(WorldInterior),"_perch"));
		perch.position_=Vec3(-2.25,1.12,-3.80);
		parrot=_part("parrot",sfn(typeof(WorldInterior),"_parrot"));
		parrot.position_=perch.position_+UP*0.74;
		{Var t7_=parrot.rotation;t7_.y=PI;parrot.rotation=t7_;}
		// Alle zusammen: anstoßen, jubeln, mitleiden.
		crowd=(Var)new AudioStreamPlayer3D();
		crowd.position_=Vec3(0,1.8,1.0);
		crowd.unit_size=9.0;
		shell.add_child(crowd);
		tune=(Var)new AudioStreamPlayer3D();
		tune.stream=(T(ResourceLoader.exists("res://assets/audio/tavern.ogg"))?load("res://assets/audio/tavern.ogg"):Nil);
		tune.position_=Vec3(5.5,2.0,-3.0);
		tune.unit_size=7.0;
		tune.attenuation_model=AudioStreamPlayer3D.ATTENUATION_LOGARITHMIC;
		shell.add_child(tune);
		if(T(tune.stream)){
			{Var t8_=tune.stream;t8_.loop=true;}
			tune.play(fmod(Time.get_ticks_msec()*0.001,maxf(1.0,tune.stream.get_length()-1.0)));
		}
		return default;
	}

	// Stehende Karte mit lebendigem Feuer (Shaders/flame.shader), Fußpunkt unten in der Mitte.
	public static Var fire_card(Var art)
	{
		if(!T(art.cache.has("fire/card"))){
			Var quad=(Var)new QuadMesh();
			quad.size_=Vector2.ONE;
			quad.center_offset=Vec3(0,0.5,0);
			Var mat=(Var)new ShaderMaterial();
			mat.shader=load("res://shaders/flame.shader");
			quad.material=mat;
			{Var t9_=art.cache;t9_["fire/card"]=quad;}
		}
		Var card=(Var)new MeshInstance3D();
		card.mesh_=art.cache["fire/card"];
		card.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		card.extra_cull_margin=1.0;
		return card;
	}

	public Var _embers()
	{
		Var sparks=(Var)new CPUParticles3D();
		sparks.position_=Vec3(-8.25,0.5,-0.55);
		sparks.amount=14;
		sparks.lifetime=1.5;
		sparks.direction=UP;
		sparks.spread=16.0;
		sparks.gravity=Vec3(0,0.5,0);
		sparks.initial_velocity_min=0.35;
		sparks.initial_velocity_max=0.9;
		sparks.emission_shape=CPUParticles3D.EMISSION_SHAPE_BOX;
		sparks.emission_box_extents=Vec3(0.12,0.05,0.45);
		Var dot=(Var)new SphereMesh();
		dot.radius=0.011;
		dot.height_=0.022;
		dot.radial_segments=6;
		dot.rings=3;
		Var hot=(Var)new StandardMaterial3D();
		hot.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
		hot.albedo_color=Col(2.2,0.95,0.32);
		dot.material=hot;
		sparks.mesh_=dot;
		return sparks;
	}

	public Var _label(Var text,Var at,Var turn,Var pixel,Var color,Var size,Var font)
	{
		pixel=tofloat(pixel);size=toint(size);
		Var plate=(Var)new Label3D();
		plate.text=text;
		plate.font=font;
		plate.font_size=size;
		plate.outline_size=6;
		plate.outline_modulate=Col(0.08,0.04,0.02,0.8);
		plate.pixel_size=pixel;
		plate.modulate=color;
		plate.position_=at;
		plate.rotation=turn;
		plate.shaded=false;
		plate.double_sided=false;
		plate.line_spacing=-6.0;
		shell.add_child(plate);
		return default;
	}

	public Var mouth_of(Var i)
	{
		i=toint(i);
		Var k=i-SimFolk.GUEST;
		if(!T(cast.has(k)))return Vector3.INF;
		Var item=cast[k];
		return item.node_.global_position+UP*1.55*item.person_.size_*(item.act==SimFolk.SIT?((Var)0.72):((Var)1.0));
	}

	public Var act_of(Var i)
	{
		i=toint(i);
		Var k=i-SimFolk.GUEST;
		return toint((T(cast.has(k))?cast[k].act:((Var)SimFolk.IDLE)));
	}

	public Var speak(Var i,Var span)
	{
		i=toint(i);span=tofloat(span);
		mouth=age+span;
		Var k=i-SimFolk.GUEST;
		if(T(cast.has(k))){
			{Var t10_=cast[k];t10_.words="";}
			{Var t11_=cast[k];t11_.until_=mouth;}
		}
		return default;
	}

	// Die ganze Stube reagiert. toast: Runde für alle. cheer: Armdrücken, gewonnen 1 oder verloren 0.
	public Var revel(Var what,Var won)
	{
		won=toint(won);
		Var sound="toast";
		if(what=="toast")toast_at=age;
		else{
			cheer_at=(won>0?age:cheer_at);
			sound=(won>0?((Var)"hooray"):((Var)"groan"));
		}
		var path="res://assets/audio/"+sound+".ogg";
		if(T(crowd)&&T(ResourceLoader.exists(path))){
			crowd.stream=load(path);
			crowd.play();
		}
		if(T(cast.has(SimTaproom.CHAMPION))&&what=="cheer"&&busy<0){
			_say(cast[SimTaproom.CHAMPION],(won>0?A("Respekt! Du hast Kraft im Arm.","Das zählt nicht. Meine Hand war nass!","Donnerwetter. Noch mal, um mehr Gold?")[randi()%3]:A("Ha! Komm wieder, wenn du groß bist.","Üb erst mal am Ruder, mein Freund.","Das war knapp. Für dich.")[randi()%3]),4.0);
		}
		else if(T(cast.has(SimTaproom.KEEPER))&&what=="toast"&&busy<0)_say(cast[SimTaproom.KEEPER],"Eine Runde für alle! Hoch die Krüge!",3.6);
		talk_at=6.0;
		return default;
	}

	public Var update(Var dt,Var v,Var env)
	{
		dt=tofloat(dt);
		runtime+=dt;
		if(v.age!=seen){
			seen=v.age;
			stale=0.0;
			age=(absf(age-v.age)>0.5?v.age:lerpf(age+dt,v.age,0.12));
		}
		else{
			stale+=dt;
			if(stale<0.16)age+=dt;
		}
		Var beat=1.0+0.10*sin(runtime*11.0)+0.07*sin(runtime*17.3)+0.05*sin(runtime*5.1);
		hearth.light_energy=hearth.get_meta("power")*beat;
		hearth.position_=Vec3(-7.35,1.05+0.04*sin(runtime*9.0),-0.6+0.05*sin(runtime*6.3));
		foreach(Var p in Iter(v.players.values())){
			// Sitzt ein Spieler am Fass, macht der Herausforderer Platz.
			if(p.state_==SimTavern.POSE_WRESTLE&&p.y<SimTaproom.BELOW&&p.p.distance_to(Vec2(position.x,position.z)+SimTaproom.CASK)<2.0){
				SimTaproom.taken[port]=age+0.5;
				bout_push=p.elev*2.0-1.0;
			}
		}
		foreach(Var i in Iter(lamps.size())){{Var t14_=lamps[i];t14_.light_energy=lamps[i].get_meta("power")*(1.0+0.03*sin(runtime*(7.0+i)+i*2.0));}}
		foreach(Var i2 in Iter(wheels.size())){
			{Var t15_=wheels[i2];t15_.rotation=Vec3(0.012*sin(runtime*0.9+i2),0.05*sin(runtime*0.23+i2*2.0),0.014*cos(runtime*0.8+i2));}
		}
		if(T(ship))ship.rotation=Vec3(0.03*sin(runtime*0.8),0.6+0.10*sin(runtime*0.21),0.04*sin(runtime*0.67));
		Var sky=Col("0d1728").lerp(Col("cfe6f2"),env.day).lerp(Col("8fa0aa"),env.storms*0.5*env.day);
		if(env.day>0.05&&env.day<0.95)sky=sky.lerp(Col("f2a15f"),0.45*sin(env.day*PI));
		panes.albedo_color=sky*(0.55+0.75*env.day);
		daylight.light_energy=0.12+1.35*env.day*(1.0-0.6*env.storms);
		{Var t16_=cat.get_child(0);t16_.scale_=Vec3(1.0,1.0+0.035*sin(runtime*1.7),1.0);}
		{Var t17_=cat.get_child(1);t17_.rotation=Vec3(0.22,0.35+0.06*sin(runtime*0.3),0.12);}
		parrot.rotation=Vec3(0.10*sin(runtime*1.3),PI+0.7*sin(runtime*0.37)*signf(sin(runtime*0.11)),0.16*sin(runtime*2.1)*maxf(0.0,sin(runtime*0.29)));
		_guests(dt,v);
		return default;
	}

	public Var _make(Var k)
	{
		k=toint(k);
		Var person=SimTaproom.person(port,k);
		Var actor=(Var)ArtSailor.New();
		add_child(actor);
		actor.setup(studio,person.look_,A(-1,-1,-1),(grade>=2?((Var)0):((Var)1)));
		actor.scale_=Vector3.ONE*person.size_;
		Var item=D("node",actor,"person",person,"p",Vector2.INF,"yaw",0.0,"act",SimFolk.IDLE,"far",999.0,"words","","until",-1.0,"wish",false,"hail",0.0,"mug",Nil);
		Var key=D(SimTaproom.MINSTREL,"lute",SimTaproom.DRINKER_A,"mug",SimTaproom.DRINKER_B,"mug",SimTaproom.LEANER,"mug",SimTaproom.LONER,"mug",SimTaproom.FAN,"mug",SimTaproom.WATCHER,"mug",SimTaproom.COMER,"mug",SimTaproom.SERVER,"tray",SimTaproom.KEEPER,"cloth").get(k,"");
		if(key!=""){
			Var mount=(Var)new BoneAttachment3D();
			mount.bone_name_=(key=="lute"?ArtSailor.CHEST:(key=="tray"?ArtSailor.LABELS[6]:ArtSailor.LABELS[4]));
			actor.rig.add_child(mount);
			Var mesh=default;
			if(key=="lute")mesh=ArtFauna.cached(studio,"held/lute",sfn(typeof(WorldVillagers),"_build").bind("lute"));
			else if(key=="mug"){mesh=ArtFauna.cached(studio,"held/mug",Lam(_q7=>{Var m=Arg(_q7,0);_mug(m,Vec3(0,-0.06,0));return default;}));}
			else if(key=="cloth"){
				mesh=ArtFauna.cached(studio,"held/cloth",Lam(_q9=>{Var m2=Arg(_q9,0);m2.ball(Vector3.ZERO,Vec3(0.085,0.035,0.07),Col(0.88,0.84,0.74,ArtMatter.LINEN/255.0),8,5);return default;}));
			}
			else {mesh=ArtFauna.cached(studio,"held/tray",fn("_tray"));}
			Var thing=ArtForge.render(mount,mesh,"Held",false);
			thing.position_=(key=="lute"?Vec3(0.02,0.02,-0.27):Vec3(0,-0.30,-0.075));
			if(key!="lute"){{Var t18_=thing.rotation;t18_.x=-PI*0.5;thing.rotation=t18_;}}
			item.mug=thing;
			item.kind=key;
			actor.holding=key;
		}
		return item;
	}

	public Var _tray(Var m)
	{
		m.cylinder(Vec3(0,0,0),0.018,0.25,Col(0.50,0.33,0.19,ArtMatter.BEAM/255.0),18);
		m.ring(UP*0.02,UP,0.25,0.012,BRASS,18);
		for(long _k=0,_ke=4;_k<_ke;_k++){
			Var k=_k;
			_mug(m,Vec3(cos(k*1.57)*0.13,0.018,sin(k*1.57)*0.13));
		}
		return default;
	}

	public Var _guests(Var dt,Var v)
	{
		dt=tofloat(dt);
		if(cast.size()<SimTaproom.CAST){
			Var k=0;
			while(T(cast.has(k)))k+=1;
			cast[k]=_make(k);
		}
		Var @base=Vec2(position.x,position.z);
		Var me=v.me_;
		foreach(Var k2 in Iter(cast)){
			Var item=cast[k2];
			Var node=item.node_;
			Var spot=SimTaproom.spot(port,k2,age);
			Var q=spot[0];
			// Beim Gespräch steht niemand zwischen Kamera und Gegenüber.
			Var away=spot[2]==SimTaproom.AWAY;
			if(k2==SimTaproom.CHALLENGER){
				// Er springt nicht, er steht auf und geht zur Seite.
				if(walked==Vector2.INF)walked=q;
				Var gap=walked.distance_to(q);
				if(gap>0.03){
					spot=A(q,SimBook.heading(walked.direction_to(q)),SimFolk.WALK);
					walked=walked.move_toward(q,dt*1.7);
					q=walked;
				}
			}
			node.visible=!T(away)&&(busy<0||busy==SimFolk.GUEST+k2||!T(_in_the_way(@base+q,me.p)));
			Var act=spot[2];
			Var yaw=spot[1];
			item.p=@base+q;
			item.far=item.p.distance_to(me.p);
			Var talking=busy==SimFolk.GUEST+k2;
			if(T(talking)&&act!=SimFolk.SIT&&act<SimTaproom.WRESTLE){
				yaw=SimBook.heading(item.p.direction_to(me.p));
				act=(item.until_>age?((Var)SimFolk.TALK):((Var)SimFolk.IDLE));
			}
			else if(k2==SimTaproom.KEEPER&&act!=SimFolk.WALK&&item.far<3.4)yaw=SimBook.heading(item.p.direction_to(me.p));
			Var seated=act==SimFolk.SIT||act>=SimTaproom.WRESTLE;
			// Nach einem Sieg tanzt, wer steht. Beim Trinkspruch gehen alle Krüge hoch.
			Var toasting=age-toast_at<4.5;
			if(!T(seated)&&!T(talking)&&act!=SimFolk.WALK&&age-cheer_at<4.0&&k2!=SimTaproom.MINSTREL&&k2!=SimTaproom.KEEPER)act=SimFolk.CHEER;
			// Das Gespräch und die Sprechblase kennen nur sitzende und stehende Leute.
			item.act=(T(seated)?((Var)SimFolk.SIT):act);
			item.yaw=(T(item.has("placed"))?lerp_angle(item.yaw,yaw,1.0-exp(-dt*7.0)):yaw);
			item.placed=true;
			node.position_=Vec3(q.x,(k2==SimTaproom.WATCHER?((Var)SimTaproom.LOFT):SimTaproom.floor_at(q)-SimTaproom.DEPTH)+(k2==SimTaproom.NAVIGATOR?((Var)0.10):(T(seated)&&k2!=SimTaproom.DRUMMER?((Var)0.06):((Var)0.0))),q.y);
			{Var t19_=node.rotation;t19_.y=-item.yaw;node.rotation=t19_;}
			// Blick: zum Spieler, wenn er nah ist, sonst zum Tisch.
			Var look=0.0;
			if((item.far<4.5&&act!=SimTaproom.WRESTLE)||T(talking)){
				look=angle_difference(-item.yaw,-SimBook.heading(item.p.direction_to(me.p)));
				if(absf(look)>1.7)look=0.0;
			}
			node.gaze=lerpf(node.gaze,clampf(look,-1.05,1.05),1.0-exp(-dt*5.0));
			node.watch=move_toward(node.watch,(look!=0.0?((Var)1.0):((Var)0.0)),dt*2.6);
			item.hail=maxf(0.0,item.hail-dt);
			if(k2==SimTaproom.KEEPER&&item.far<9.0&&age-item.get("met",-999.0)>90.0){
				item.met=age;
				item.hail=1.6;
				_say(item,((Var)("Willkommen in der „%s“!"))%SimBook.inn_name(port),3.4);
			}
			else if((me.state_==9&&item.far<8.0||(T(toasting)&&item.get("kind","")==""&&act<SimTaproom.WRESTLE))&&act!=SimFolk.CHEER)item.hail=0.8;
			node.hail=move_toward(node.hail,(item.hail>0.0&&k2!=SimTaproom.MINSTREL?((Var)1.0):((Var)0.0)),dt*5.0);
			// Trinken: ab und zu geht der Krug zum Mund.
			Var sip=0.0;
			if(item.get("kind","")=="mug"&&!T(talking))sip=maxf(smoothstep(0.90,0.97,sin(age*0.43+k2*2.3)),(T(toasting)&&age-toast_at>1.2?((Var)1.0):((Var)0.0)));
			node.sip=move_toward(node.sip,sip,dt*1.8);
			node.serving=item.get("kind","")=="tray";
			if(item.until_<age)item.words="";
			if(dt>0.0)node.pace=q.distance_to(item.get("trod",q))/dt;
			item.trod=q;
			if(act==SimTaproom.WRESTLE){
				Var share=(SimTaproom.Seated(port,age)?bout_push*-1.0:SimTaproom.tussle(age));
				node.strain=lerpf(node.strain,(k2==SimTaproom.CHAMPION?share:-share),1.0-exp(-dt*9.0));
			}
			node.pose(dt,(act!=SimFolk.TEND||k2!=SimTaproom.KEEPER?act:((Var)18)),0.0,0,false);
			if(T(item.mug)&&item.get("kind","")!="lute"){
				// Krüge und Tablett bleiben waagerecht, egal wie die Hand steht.
				{Var t20_=item.mug;t20_.global_basis=Frame3(UP,node.global_rotation.y).scaled(Vector3.ONE*item.person_.size_);}
			}
		}
		// Gemurmel an den Tischen.
		talk_at-=dt;
		if(talk_at<=0.0&&busy<0&&cast.size()==SimTaproom.CAST){
			talk_at=randf_range(5.0,8.5);
			Var k3=A(SimTaproom.PLAYER_A,SimTaproom.DRINKER_A,SimTaproom.DRINKER_B,SimTaproom.LEANER,SimTaproom.FAN,SimTaproom.PLAYER_B,SimTaproom.DANCER_A,SimTaproom.SERVER,SimTaproom.CHALLENGER,SimTaproom.LONER,SimTaproom.WATCHER,SimTaproom.CHAMPION,SimTaproom.COMER)[said%13];
			said+=1;
			if(cast[k3].far<9.0&&T(cast[k3].node_.visible))_say(cast[k3],LINES[k3][randi()%LINES[k3].size()],3.6);
		}
		return default;
	}

	public Var _in_the_way(Var p,Var player)
	{
		Var cam=get_viewport().get_camera_3d();
		Var k=busy-SimFolk.GUEST;
		if(!T(cam)||!T(cast.has(k)))return tobool(false);
		Var eye=Vec2(cam.global_position.x,cam.global_position.z);
		Var goal=cast[k].p;
		if(p.distance_to(eye)<1.35&&p.distance_to(goal)>0.9)return tobool(true);
		Var line=Geometry2D.get_closest_point_to_segment(p,eye,goal);
		return tobool(line.distance_to(p)<0.62&&line.distance_to(goal)>0.75&&line.distance_to(player)>0.2);
	}

	public Var _say(Var item,Var text,Var span)
	{
		span=tofloat(span);
		item.words=text;
		item.until_=age+span;
		if(T(parley)&&T(is_instance_valid(parley))&&item.far<11.0)parley.voice.shout(item.person_,text,item.node_.global_position+UP*1.5);
		return default;
	}
}
}
