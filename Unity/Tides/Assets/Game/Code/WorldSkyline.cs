#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class WorldSkyline : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static Var ATLAS=>load("res://assets/tide.png");
	public static Var CLOUDS=>load("res://assets/world/clouds.png");
	public static Var RIPPLE=>load("res://assets/world/sea.png");
	// OpenGL cuts off everything brighter than white. It exposes lower, and its film curve lifts the picture again.
	public const double HEADROOM=0.68;
	public Var cam=(Var)new Camera3D();
	public Var environment=(Var)new Environment();
	public Var clouds=(Var)new ShaderMaterial();
	public Var water=(Var)new ShaderMaterial();
	public Var sun=(Var)new DirectionalLight3D();
	public Var sea=(Var)new MeshInstance3D();
	public Var ocean_floor=(Var)new MeshInstance3D();
	public Var waterline=(Var)new MeshInstance3D();
	public Var pool;
	public Var mirror;
	public Var rain;
	public Var grade=2;
	public Var runtime=0.0;
	public Var frame=0;
	public Var light_timer=0.0;
	public Var storms=0.0;
	public Var humid=0.0;
	public Var day=1.0;
	public Var brightness=1.0;
	public Var dark=0.0;
	public Var sun_vec;
	public Var under=false;
	public Var menu=false;
	public Var calm=1.0;
	public Var flash=0.0;
	public Var surface_size=0.0;
	public Var rain_volume=0.0;
	public Var current_clock=575.0;
	public Var time_scale=1.0;
	public Var reflect_enabled=true;
	public Var force_shadows=true;
	public Var desktop=true;
	// Im Schankraum: kein Himmel, kein Meer, kein Regen. Das Licht kommt aus WorldInterior.cs.
	public Var indoors=false;

	public WorldSkyline()
	{
		sun_vec=Vector3.UP;
	}
	public static WorldSkyline New()=>new WorldSkyline();

	public Var setup()=>setup(((Var)2),((Var)false));
	public Var setup(Var q)=>setup(q,((Var)false));
	public Var setup(Var q,Var showcase)
	{
		q=toint(q);showcase=tobool(showcase);
		menu=showcase;
		name="Atmosphere";
		Var env=(Var)new WorldEnvironment();
		environment.background_mode=Environment.BG_SKY;
		environment.sky=(Var)new Sky();
		{Var t1_=environment.sky;t1_.process_mode_=Sky.PROCESS_MODE_REALTIME;}
		{Var t2_=environment.sky;t2_.radiance_size=Sky.RADIANCE_SIZE_256;}
		clouds.shader=load("res://shaders/sky.shader");
		clouds.set_shader_parameter("clouds_map",CLOUDS);
		{Var t3_=environment.sky;t3_.sky_material=clouds;}
		// Light comes from the sky itself, a plain colour only lifts the deepest shade.
		environment.ambient_light_source=Environment.AMBIENT_SOURCE_SKY;
		environment.ambient_light_sky_contribution=0.72;
		environment.reflected_light_source=Environment.REFLECTION_SOURCE_SKY;
		environment.fog_enabled=true;
		environment.fog_sky_affect=0.0;
		environment.fog_aerial_perspective=0.55;
		environment.glow_blend_mode=Environment.GLOW_BLEND_MODE_SOFTLIGHT;
		environment.glow_strength=0.9;
		environment.glow_bloom=0.0;
		environment.adjustment_enabled=true;
		// Contact shadows in corners, under eaves and between planks (desktop renderer only).
		environment.ssao_radius=1.1;
		environment.ssao_intensity=2.2;
		environment.ssao_power=1.6;
		environment.ssao_detail=0.7;
		environment.ssao_light_affect=0.12;
		environment.ssao_ao_channel_affect=0.35;
		environment.ssil_radius=4.0;
		environment.ssil_intensity=0.7;
		env.environment_=environment;
		add_child(env);
		add_child(sun);
		sun.name_="Sun";
		sun.shadow_enabled=true;
		sun.directional_shadow_fade_start=0.86;
		sun.shadow_bias=0.045;
		sun.shadow_normal_bias=1.3;
		add_child(cam);
		cam.fov=43;
		cam.far=455;
		cam.near=0.12;
		cam.current=true;
		sea.name_="Ocean";
		water.shader=load("res://shaders/water.shader");
		water.set_shader_parameter("ripple",RIPPLE);
		water.set_shader_parameter("clouds_map",CLOUDS);
		sea.material_override=water;
		sea.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		sea.layers=2;
		sea.extra_cull_margin=6.0;
		sea.ignore_occlusion_culling=true;
		add_child(sea);
		foreach(Var _surface in Iter(A(ocean_floor,waterline))){
			Var surface=_surface;
			Var sheet=(Var)new PlaneMesh();
			sheet.size_=Vec2(490,490);
			Var mat=(Var)new ShaderMaterial();
			mat.shader=load("res://shaders/abyss.shader");
			mat.set_shader_parameter("tide_noise",ATLAS);
			mat.set_shader_parameter("ceiling",surface==waterline);
			surface.mesh_=sheet;
			surface.material_override=mat;
			surface.layers=4;
			surface.visible=false;
			surface.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			add_child(surface);
		}
		quality(q);
		_light(575.0,0,false,true);
		return default;
	}

	public Var quality(Var q)
	{
		q=toint(q);
		grade=q;
		desktop=RenderingServer.get_current_rendering_method()!="gl_compatibility";
		environment.tonemap_mode=(T(desktop)?((Var)Environment.TONE_MAPPER_AGX):((Var)Environment.TONE_MAPPER_FILMIC));
		environment.tonemap_white=(T(desktop)?((Var)1.0):((Var)2.4));
		environment.glow_enabled=q>=1;
		environment.ssao_enabled=q>=1&&T(desktop);
		environment.ssil_enabled=q>=3&&T(desktop);
		if(T(desktop)){
			RenderingServer.environment_set_ssao_quality(A(0,1,2,3)[q],q<3,0.5,2,50,300);
			RenderingServer.directional_soft_shadow_filter_set_quality(A(1,2,2,4)[q]);
		}
		sun.shadow_enabled=q>0&&T(force_shadows);
		sun.directional_shadow_mode=(q<3?((Var)DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS):((Var)DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS));
		// Überblendete Stufen zeichnen jeden Schattenwerfer doppelt. Das lohnt sich nur auf der höchsten Stufe.
		sun.directional_shadow_blend_splits=q>=3;
		sun.directional_shadow_max_distance=A(40.0,62.0,96.0,130.0)[q];
		sun.directional_shadow_split_1=(q<3?((Var)0.22):((Var)0.09));
		sun.directional_shadow_split_2=0.24;
		sun.directional_shadow_split_3=0.5;
		sun.light_angular_distance=(q>=3?((Var)0.4):((Var)0.0));
		// Größere Schattenkarte ab Hoch: glattere Kanten an Masten und Takelage.
		RenderingServer.directional_shadow_atlas_set_size(A(1024,2048,4096,4096)[q],true);
		cam.far=A(320,460,620,780)[q];
		water.set_shader_parameter("reach",cam.far);
		water.set_shader_parameter("detail",q>=1);
		Var m=(Var)new PlaneMesh();
		surface_size=A(168.0,222.0,284.0,318.0)[q];
		m.size_=Vector2.ONE*surface_size;
		m.subdivide_depth=A(68,116,174,222)[q];
		m.subdivide_width=m.subdivide_depth;
		sea.mesh_=m;
		if(q>=2&&T(reflect_enabled)&&pool==Nil){
			pool=(Var)new SubViewport();
			pool.name_="Reflection";
			pool.disable_3d=false;
			pool.world_3d_=get_world_3d();
			pool.render_target_update_mode=SubViewport.UPDATE_ONCE;
			pool.handle_input_locally=false;
			pool.gui_disable_input=true;
			pool.positional_shadow_atlas_size=0;
			pool.msaa_3d=Viewport.MSAA_DISABLED;
			add_child(pool);
			mirror=(Var)new Camera3D();
			mirror.cull_mask=1;
			mirror.current=true;
			mirror.far=175;
			pool.add_child(mirror);
			water.set_shader_parameter("mirror_map",pool.get_texture());
		}
		if(pool!=Nil){
			pool.render_target_update_mode=SubViewport.UPDATE_DISABLED;
			pool.size_=(q>=3?Vec2i(640,360):Vec2i(448,252));
		}
		water.set_shader_parameter("mirror",q>=2&&T(reflect_enabled));
		_rain();
		return default;
	}

	public Var _rain()
	{
		if(T(rain))rain.queue_free();
		rain=(Var)new GPUParticles3D();
		rain.name_="Squall";
		add_child(rain);
		rain.layers=4;
		rain.amount=A(130,325,600,910)[grade];
		rain.lifetime=1.24;
		rain.preprocess=0.3;
		rain.emitting=false;
		rain.visibility_aabb=Box3(Vec3(-48,-35,-48),Vec3(96,80,96));
		Var proc=(Var)new ParticleProcessMaterial();
		proc.emission_shape=ParticleProcessMaterial.EMISSION_SHAPE_BOX;
		proc.emission_box_extents=Vec3(23,1,23);
		proc.direction=Vec3(0.17,-1,0.02);
		proc.spread=3.0;
		proc.gravity=Vec3(1,-9.8,0);
		proc.initial_velocity_min=17;
		proc.initial_velocity_max=24;
		proc.scale_min=0.45;
		proc.scale_max=1.14;
		rain.process_material=proc;
		Var mesh=(Var)new BoxMesh();
		mesh.size_=Vec3(0.032,0.95,0.032);
		Var mat=(Var)new StandardMaterial3D();
		mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
		mat.albedo_color=Col(0.76,0.91,1.0,0.48);
		mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA;
		mesh.material=mat;
		rain.draw_pass_1=mesh;
		rain.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		return default;
	}

	public Var _light(Var clock,Var weather,Var submerged)=>_light(clock,weather,submerged,((Var)false));
	public Var _light(Var clock,Var weather,Var submerged,Var force)
	{
		clock=tofloat(clock);weather=toint(weather);submerged=tobool(submerged);force=tobool(force);
		Var angle=clock/SimBook.DAY*TAU-PI*0.5;
		Var elevation=sin(angle);
		day=clampf(smoothstep(-0.2,0.255,elevation),0.0,1.0);
		dark=1.0-day;
		RenderingServer.global_shader_parameter_set("dusk",(!T(menu)?maxf(dark,1.0-smoothstep(0.05,0.32,elevation)):((Var)0.75)));
		Var sunset=1.0-smoothstep(0.02,0.5,absf(elevation));
		Var aim=Vec3(-cos(angle),maxf(0.17,absf(elevation)),0.48).normalized();
		if(T(menu))aim=Vec3(-0.68,0.42,0.44).normalized();
		sun_vec=aim;
		sun.look_at(sun.global_position-aim,Vector3.UP);
		Var golden=(T(menu)?((Var)0.0):sunset*day*(1.0-storms));
		// Colour temperature of the sun: white at noon, amber near the horizon, blue moonlight.
		Var warm=Col("ffefda").lerp(Col("ff8345"),pow(sunset,1.3));
		Var bright=Col("9db8ea").lerp(warm,day).lerp(Col("cfd8df"),storms*0.8);
		Var sky=Col("050b18").lerp(Col("1458ac").lerp(Col("604f87"),sunset*0.8),day);
		Var horizon=Col("16243a").lerp(Col("b5e2ed").lerp(Col("ff9966"),sunset*0.9),day);
		horizon=horizon.lerp(Col("7c8890").darkened(dark*0.7),storms*0.86);
		sky=sky.lerp(Col("4b5862").darkened(dark*0.7),storms*0.92);
		if(T(menu)){
			horizon=Col("ffad72");
			sky=Col("394d80");
			bright=Col("ffc58a");
		}
		Var mist=horizon.lerp(Col("a9c3d2"),0.25*day*(1.0-storms)*(1.0-sunset));
		if(T(submerged))mist=Col("096376").lerp(Col("041e2b"),dark);
		Var fog=(A(0.0026,0.00155,0.00097,0.00082)[grade]+humid*0.017+storms*0.0046);
		if(T(menu))fog=0.0034;
		if(T(submerged))fog=0.059;
		sun.light_color=bright;
		// Full night gets extra moonlight: streets, decks and waves stay readable without lamps.
		Var moonlight=(T(menu)?((Var)0.0):smoothstep(0.5,1.0,dark));
		sun.light_energy=(0.42+moonlight*0.38+day*2.5-golden*0.5)*(1.0-storms*0.82)+flash*2.4;
		if(T(menu))sun.light_energy=2.0;
		environment.ambient_light_color=Col("617db0").lerp(Col("97baca"),day).lerp(Col("c99a86"),golden*0.5).lerp(Col("2f8f98"),(T(submerged)?((Var)0.7):((Var)0.0)));
		environment.ambient_light_energy=0.5+moonlight*0.4+day*0.12+storms*0.25+flash*0.5;
		environment.adjustment_saturation=lerpf(0.97,1.11,day)-storms*0.2;
		environment.adjustment_contrast=1.09;
		environment.adjustment_brightness=1.0;
		Var exposure=(!T(menu)?(1.12+0.25*moonlight-0.08*day):((Var)1.05));
		// The film curve compresses exposure. The power makes the slider act like a display brightness again.
		Var room=(T(desktop)?((Var)1.0):((Var)HEADROOM));
		environment.tonemap_exposure=exposure*pow(brightness,1.8)*room;
		environment.glow_intensity=lerpf(0.75,0.32,day);
		environment.glow_hdr_threshold=lerpf(0.85,1.25,day)*room;
		environment.glow_hdr_scale=2.0*room;
		environment.fog_light_color=mist;
		environment.background_mode=(T(submerged)?((Var)Environment.BG_COLOR):((Var)Environment.BG_SKY));
		environment.background_color=mist;
		environment.fog_density=fog;
		environment.fog_light_energy=1.0;
		Var sky_sun=(T(menu)?Vec3(-0.436,0.089,-0.895).normalized():aim);
		// The sea mirrors the same sky.
		Var shade=Col("131b2c").lerp(Col("fbfaf6"),day).lerp(Col("ffc9a4"),golden*0.6).lerp(Col("6f7a82").darkened(dark*0.72),storms*0.86);
		shade=shade.darkened((1.0-smoothstep(-0.05,0.3,elevation))*0.42);
		Var skyLight=_radiance(sky),horizonLight=_radiance(horizon),brightLight=_radiance(bright),shadeLight=_radiance(shade);
		for(int i=0;i<2;i++){
			Var mat=i==0?clouds:water;
			mat.set_shader_parameter("top",skyLight);
			mat.set_shader_parameter("horizon",horizonLight);
			mat.set_shader_parameter("daylight",brightLight);
			mat.set_shader_parameter("sun_dir",sky_sun);
			mat.set_shader_parameter("evening",(T(menu)?((Var)0.9):sunset*0.85));
			mat.set_shader_parameter("cloud",shadeLight);
			mat.set_shader_parameter("night",dark);
			mat.set_shader_parameter("overcast",storms);
			mat.set_shader_parameter("sky_time",runtime);
		}
		Var beam=brightLight*sun.light_energy;
		Var dome=(horizonLight+skyLight)*(0.42+0.2*storms);
		water.set_shader_parameter("sun",sky_sun);
		water.set_shader_parameter("sunlight",beam);
		water.set_shader_parameter("skylight",dome);
		water.set_shader_parameter("low_sun",(T(menu)?((Var)0.0):sunset*day*(1.0-storms)));
		water.set_shader_parameter("storm",storms);
		water.set_shader_parameter("mist",_radiance(mist));
		water.set_shader_parameter("gain",(T(desktop)?((Var)1.0):environment.tonemap_exposure));
		water.set_shader_parameter("fog_power",fog);
		water.set_shader_parameter("mirror",grade>=2&&T(reflect_enabled)&&!T(submerged));
		if(!T(desktop)&&T(sun.shadow_enabled)){
			Var ambient=environment.ambient_light_energy*lerpf(_strength(_radiance(environment.ambient_light_color)),_strength(dome),environment.ambient_light_sky_contribution);
			sun.light_energy*=_second_pass(ambient,_strength(beam));
		}
		return default;
	}

	public static Var _radiance(Var c)
	{
		c=c.srgb_to_linear();
		return Vec3(c.r,c.g,c.b);
	}

	public static Var _strength(Var light)
	{
		return tofloat(light.dot(Vec3(0.2126,0.7152,0.0722)));
	}

	// OpenGL draws sunlight with shadows in a second pass and adds it to the finished sRGB picture, which is far too much.
	// Returns the share of the sun that gives the right sum on a surface turned halfway towards it.
	public static Var _second_pass(Var ambient,Var direct)
	{
		ambient=tofloat(ambient);direct=tofloat(direct);
		direct*=0.7;
		if(direct<0.001)return tofloat(1.0);
		return tofloat(pow(pow(ambient+direct,1.0/2.2)-pow(ambient,1.0/2.2),2.2)/direct);
	}

	public Var wake(Var p,Var yaw,Var speed,Var kind)
	{
		yaw=tofloat(yaw);speed=tofloat(speed);kind=toint(kind);
		water.set_shader_parameter("wake",p);
		water.set_shader_parameter("heading",SimBook.fwd(yaw));
		water.set_shader_parameter("wake_range",absf(speed)*0.84);
		water.set_shader_parameter("beam",SimBook.WIDTH[kind]*0.5);
		water.set_shader_parameter("stern",SimBook.LENGTH[kind]*0.46);
		return default;
	}

	public Var _room_light()
	{
		sun.visible=false;
		environment.background_mode=Environment.BG_COLOR;
		environment.background_color=Col("0b0705");
		environment.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR;
		environment.ambient_light_color=Col("c2a282").lerp(Col("c4b8a6"),day*0.6);
		environment.ambient_light_energy=0.50+0.12*day;
		environment.fog_density=0.0;
		environment.adjustment_saturation=1.04;
		environment.tonemap_exposure=1.28*pow(brightness,1.8)*(T(desktop)?((Var)1.0):((Var)HEADROOM));
		environment.glow_intensity=0.5;
		environment.glow_hdr_threshold=0.95;
		return default;
	}

	public Var animate(Var dt,Var center,Var clock,Var weather)=>animate(dt,center,clock,weather,((Var)false),((Var)false));
	public Var animate(Var dt,Var center,Var clock,Var weather,Var submerged)=>animate(dt,center,clock,weather,submerged,((Var)false));
	public Var animate(Var dt,Var center,Var clock,Var weather,Var submerged,Var room)
	{
		dt=tofloat(dt);clock=tofloat(clock);weather=toint(weather);submerged=tobool(submerged);room=tobool(room);
		frame+=1;
		runtime+=dt;
		Var changed=under!=submerged||indoors!=room;
		if(indoors!=room){
			indoors=room;
			if(!T(room)){
				sun.visible=true;
				environment.ambient_light_source=Environment.AMBIENT_SOURCE_SKY;
			}
		}
		under=submerged;
		current_clock=clock;
		Var storm_target=A(0.0,0.21,0.67,1.0,0.35)[weather];
		storms=move_toward(storms,storm_target,dt*0.18);
		humid=move_toward(humid,(weather==4?((Var)1.0):((Var)0.0)),dt*0.1);
		rain_volume=(In(weather,A(2,3))?clampf((storms-0.31)*1.7,0,1):((Var)0.0));
		rain.emitting=rain_volume>0.1&&!T(under);
		rain.position_=center+Vec3(-2,17,0);
		flash=maxf(0.0,flash-dt*4.2);
		if(weather==3&&sin(runtime*0.62)>0.99989)flash=0.94;
		light_timer-=dt;
		if(light_timer<=0||T(changed)||flash>0.0){
			light_timer=0.1;
			_light(clock,weather,submerged);
			if(T(indoors))_room_light();
		}
		if(T(indoors)){
			rain.emitting=false;
			sea.visible=false;
			return default;
		}
		calm=0.96+storms*1.14;
		water.set_shader_parameter("water_time",runtime);
		water.set_shader_parameter("swell",calm);
		Var snap=surface_size/tofloat(sea.mesh_.subdivide_width+1);
		sea.position_=Vec3(snappedf(center.x,snap),0,snappedf(center.z,snap));
		sea.visible=!T(under);
		foreach(Var _surface in Iter(A(ocean_floor,waterline))){
			Var surface=_surface;
			surface.visible=under;
			if(T(under)){
				surface.position_=Vec3(center.x,(surface==ocean_floor?((Var)(-6.018)):((Var)0.06)),center.z);
				surface.material_override.set_shader_parameter("time_value",runtime);
				surface.material_override.set_shader_parameter("daylight",day);
			}
		}
		if(T(pool)&&T(reflect_enabled)&&grade>=2&&!T(submerged)&&frame%(grade==3?((Var)2):((Var)3))==1){
			Var flip=Vec3(1,-1,1);
			Var eye=cam.global_position*flip;
			Var forward=-cam.global_basis.z*flip;
			mirror.fov=cam.fov;
			mirror.near=maxf(0.12,absf(eye.y)*0.715);
			mirror.look_at_from_position(eye,eye+forward,cam.global_basis.y*flip);
			pool.render_target_update_mode=SubViewport.UPDATE_ONCE;
		}
		return default;
	}
}
}
