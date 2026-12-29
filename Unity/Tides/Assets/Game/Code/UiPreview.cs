#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiPreview : SubViewportContainer
{
	public static Var B=>script(typeof(SimBook));
	public Var view=(Var)new SubViewport();
	public Var camera=(Var)new Camera3D();
	public Var actor;
	public Var art;
	public Var hero=false;
	public Var yaw=0.0;
	public Var timer=0.0;
	public Var grabbed=false;
	public Var idle=0.0;
	public Var spin=0.13;
	public Var scale_factor=1.0;
	public Var focus;
	public Var distance=4.0;
	public Var pitch=0.19;
	public Var plinth;
	public Var last=0.0;
	// Gesprächspartner: ohne Säbel, spricht so lange wie sein Satz.
	public Var villager=false;
	public Var chatter=0.0;

	public UiPreview()
	{
		hooks|=Hook.process;
		hooks|=Hook.gui_input;
		focus=Vector3.ZERO;
	}
	public static UiPreview New()=>new UiPreview();

	public Var setup(Var studio,Var what,Var data)=>setup(studio,what,data,A(),((Var)0.0));
	public Var setup(Var studio,Var what,Var data,Var equip)=>setup(studio,what,data,equip,((Var)0.0));
	public Var setup(Var studio,Var what,Var data,Var equip,Var turn)
	{
		turn=tofloat(turn);
		art=studio;
		villager=what=="villager";
		hero=what=="pirate"||T(villager);
		stretch=true;
		view.size_=Vec2i(size);
		view.transparent_bg=true;
		view.own_world_3d=true;
		view.gui_disable_input=true;
		view.msaa_3d=Viewport.MSAA_4X;
		view.render_target_update_mode=SubViewport.UPDATE_ALWAYS;
		add_child(view);
		view.add_child(camera);
		camera.current=true;
		Var environment=(Var)new Environment();
		environment.background_mode=Environment.BG_COLOR;
		environment.background_color=Col(0,0,0,0);
		environment.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR;
		environment.ambient_light_color=Col("cfdfec");
		environment.ambient_light_energy=0.72;
		environment.reflected_light_source=Environment.REFLECTION_SOURCE_DISABLED;
		// Same film curve as the world, so colours here match the colours outside.
		environment.tonemap_mode=Environment.TONE_MAPPER_AGX;
		environment.tonemap_exposure=1.08;
		camera.environment_=environment;
		for(long _i=0,_ie=2;_i<_ie;_i++){
			Var i=_i;
			Var key=(Var)new DirectionalLight3D();
			view.add_child(key);
			key.light_energy=(i==0?((Var)2.35):((Var)1.3));
			key.light_color=(i==0?Col("ffdda3"):Col("68dded"));
			key.rotation_degrees=Vec3((i==0?((Var)(-36.0)):((Var)(-13))),(i==0?((Var)(-27)):((Var)143)),0);
		}
		yaw=(turn!=0.0?turn:(T(hero)?PI+0.29:((Var)2.0)));
		model(data,equip);
		mouse_filter=Control.MOUSE_FILTER_STOP;
		mouse_default_cursor_shape=Control.CURSOR_DRAG;
		tooltip_text="Mit der Maus drehen · Mausrad zum Zoomen";
		return default;
	}

	public Var model(Var data)=>model(data,A());
	public Var model(Var data,Var equip)
	{
		if(T(actor)){
			actor.visible=false;
			actor.queue_free();
		}
		if(T(hero)){
			actor=(Var)ArtSailor.New();
			view.add_child(actor);
			actor.setup(art,data,(equip.size()==3?equip:A(-1,-1,-1)));
			camera.fov=31.0;
			distance=5.61;
			pitch=0.086;
			focus=Vec3(0,1.11,0);
			if(!T(plinth)){
				Var m=(Var)ArtForge.New();
				m.cylinder(Vec3(0,-0.147,0),0.073,0.861,Col("372626"),32);
				m.cylinder(Vec3(0,-0.077,0),0.031,0.862,Col("da9741"),32);
				m.cylinder(Vec3(0,-0.046,0),0.049,0.811,Col("6d3e2d"),32);
				m.star(Vector3.UP*0.008,Vector3.RIGHT*0.79,Vector3.BACK*0.79,8,Col("d9a564"));
				plinth=ArtForge.render(view,m.mesh(art.wood),"Pedestal");
			}
		}
		else{
			Var hull=data[0];
			actor=art.ship(view,hull,data[1],0,(data.size()>2?data[2]:((Var)SimBook.BUILT)));
			camera.fov=34.0;
			pitch=0.28;
			focus=Vec3(0,A(2.73,3.61,4.33,5.06,5.84,6.51)[hull],-SimBook.LENGTH[hull]*0.065);
			distance=A(15.8,19.7,24.6,29.8,34.9,39.0)[hull]*maxf(1.0,size.y/size.x*1.56);
		}
		_sync();
		return default;
	}

	public Var _sync()
	{
		if(!T(actor))return default;
		{Var t1_=actor.rotation;t1_.y=yaw;actor.rotation=t1_;}
		Var target=focus.rotated(Vector3.UP,yaw);
		Var correction=(T(hero)?((Var)1.0):1.0+pow(absf(cos(yaw)),3)*0.147);
		Var eye=target+Vec3(0,sin(pitch),cos(pitch))*distance*scale_factor*correction;
		camera.look_at_from_position(eye,target,Vector3.UP);
		return default;
	}

	public override Var _process(Var dt)
	{
		timer+=dt;
		idle+=dt;
		if(T(villager)&&T(actor)){
			chatter=maxf(0.0,chatter-dt);
			actor.pose(dt,(chatter>0.0?((Var)15):((Var)0)),0,0,false);
		}
		else if(T(hero)&&T(actor))actor.pose(dt,0,0,0,true,true);
		if(!T(grabbed)&&idle>2.76)yaw+=dt*spin*(T(hero)?((Var)0.39):((Var)1.0));
		_sync();
		return default;
	}

	public override Var _gui_input(Var e)
	{
		if((e.O_ is InputEventMouseButton)){
			if(e.button_index==K.MOUSE_BUTTON_LEFT)grabbed=e.pressed;
			if(T(e.pressed)&&In(e.button_index,A(K.MOUSE_BUTTON_WHEEL_UP,K.MOUSE_BUTTON_WHEEL_DOWN))){
				scale_factor=clampf(scale_factor*(e.button_index==K.MOUSE_BUTTON_WHEEL_UP?((Var)0.92):((Var)1.091)),0.54,1.61);
				idle=0.0;
			}
		}
		if((e.O_ is InputEventMouseMotion)&&T(grabbed)){
			if(!T(e.button_mask&K.MOUSE_BUTTON_MASK_LEFT)){
				grabbed=false;
				return default;
			}
			yaw+=e.relative.x*0.012;
			pitch=clampf(pitch+e.relative.y*0.007,-0.14,0.832);
			idle=0.0;
		}
		accept_event();
		return default;
	}
}
}
