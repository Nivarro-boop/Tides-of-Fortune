#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtArms : Node3D
{
	// Camera-space forearms. The helm uses the same world pivot as the hull shader.
	public static Var MODEL=>load("res://assets/captain/arms.glb");
	public static Var B=>script(typeof(SimBook));
	public static readonly Var MAPS=D("Hide","brown_leather","Wool","denim_fabric","Steel","metal_plate");
	public Var arms=A();
	public Var metalwork;
	public Var signature=0;
	public Var sway;
	public Var last_angles;
	public Var fresh=true;
	public Var blade;
	public Var pistol;
	public Var cloth=D();
	public Var guarding=0.0;
	public Var last_helm=false;

	public ArtArms()
	{
		sway=Vector2.ZERO;
		last_angles=Vector2.ZERO;
	}
	public static ArtArms New()=>new ArtArms();

	public override Var _ready()
	{
		Var model=MODEL.instantiate();
		foreach(Var side in Iter(A(-1,1))){
			Var root=(Var)new Node3D();
			add_child(root);
			Var mirror=(Var)new Node3D();
			root.add_child(mirror);
			{Var t1_=mirror.scale_;t1_.x=side;mirror.scale_=t1_;}
			foreach(Var part in Iter(A("Sleeve","Grip","Reach","Cutlass"))){
				if(part=="Cutlass"&&side<0)continue;
				Var obj=model.get_node(part).duplicate();
				mirror.add_child(obj);
				obj.position_=Vector3.ZERO;
				obj.layers=8;
				obj.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
				foreach(Var i in Iter(obj.mesh_.get_surface_count())){
					Var source=obj.mesh_.surface_get_material(i);
					Var key=source.resource_name.get_slice(".",0);
					if(!T(cloth.has(key))){
						Var mat=source.duplicate();
						mat.cull_mode=BaseMaterial3D.CULL_BACK;
						if(In(key,MAPS)){
							Var path="res://assets/materials/"+MAPS[key];
							mat.albedo_texture=load(path+"_Diffuse.jpg");
							mat.normal_enabled=true;
							mat.normal_texture=load(path+"_nor_gl.jpg");
							mat.normal_scale=0.52;
							mat.roughness_texture=load(path+"_Rough.jpg");
							mat.roughness=0.94;
							mat.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC;
							mat.albedo_color=(key=="Hide"?Col("f9d6c6"):Color.WHITE);
						}
						cloth[key]=mat;
					}
					obj.set_surface_override_material(i,cloth[key]);
				}
			}
			if(side>0){
				blade=mirror.get_node("Cutlass");
				Var gun=(Var)ArtForge.New();
				ArtAtelier.stamp(gun,"Northstar",D());
				pistol=ArtForge.render(mirror,gun.mesh(metalwork),"Northstar",false);
				pistol.layers=8;
				pistol.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			}
			arms.append(root);
		}
		model.free();
		return default;
	}

	public Var update(Var dt,Var body,Var me,Var info,Var cam,Var helm,Var turn)
	{
		dt=tofloat(dt);turn=tofloat(turn);
		Var key=hash(A(info.look_,info.gear));
		if(key!=signature){
			signature=key;
			{Var t2_=cloth.Skin;t2_.albedo_color=Col(SimBook.SKINS[info.look_[0]]);}
			{Var t3_=cloth.Wool;t3_.albedo_color=(info.look_[3]!=1?Col(SimBook.COLORS[info.look_[4]]).lightened(0.35):Col("fff3dc"));}
			{Var t4_=cloth.Piping;t4_.albedo_color=Col(SimBook.COLORS[info.look_[5]]);}
			{Var t5_=cloth.Steel;t5_.albedo_color=(info.gear[0]==13?Col("61ffe7"):Col("d2edff"));}
			{Var t6_=cloth.Steel;t6_.albedo_texture=Nil;}
			{Var t7_=cloth.Steel;t7_.metallic=0.23;}
			{Var t8_=cloth.Steel;t8_.emission_enabled=info.gear[0]==13;}
			{Var t9_=cloth.Steel;t9_.emission=Col("164e46");}
			{Var t10_=cloth.Edge;t10_.metallic=0.17;}
		}
		Var a=Vec2(cam.yaw,cam.tilt);
		if(T(fresh))last_angles=a;
		Var delta=Vec2(angle_difference(last_angles.x,a.x),a.y-last_angles.y);
		last_angles=a;
		sway=((sway*exp(-dt*11.0)+delta*0.045)).limit_length(0.029);
		Var water=In(me.state_,A(5,6));
		Var block=me.state_==7;
		guarding=move_toward(guarding,(T(block)?((Var)1.0):((Var)0.0)),dt*7.5);
		if(me.helm_!=last_helm){
			fresh=true;
			last_helm=me.helm_;
		}
		// Keep the normal perspective, but bring free hands inside the collision radius.
		scale=Vector3.ONE*(T(me.helm_)?((Var)1.0):((Var)0.43));
		Var hit=me.act>0&&me.deck<=0&&!T(water);
		Var armed=(info.gear[0]>=0||T(hit)||T(block)||me.deck<0)&&!((T(water)||T(me.helm_)||In(me.state_,A(9,10))));
		Var gun=T(me.get("handgun",false))&&me.deck==0&&!T(water)&&!In(me.state_,A(7,9,10));
		pistol.visible=gun;
		blade.visible=T(armed)&&!T(gun);
		Var phase=body.stride;
		Var walk=body.gait;
		Var t=body.play_time;
		Var aspect=(get_viewport().get_visible_rect().size_).aspect();
		Var framing=tan(deg_to_rad(cam.camera.fov)*0.5)/0.727;
		for(long _i=0,_ie=2;_i<_ie;_i++){
			Var i=_i;
			Var arm=arms[i];
			Var side=i*2-1;
			Var grip=T(me.helm_)||((T(gun)||T(armed))&&i==1)||In(me.state_,A(2,8));
			Var mirror=arm.get_child(0);
			{Var t11_=mirror.get_node("Grip");t11_.visible=grip;}
			{Var t12_=mirror.get_node("Reach");t12_.visible=!T(grip);}
			// Gehen: beide Hände schwingen gemeinsam in einer flachen Acht wie eine ruhig getragene Waffe.
			// Kein gegenläufiges Vor und Zurück der Unterarme mehr (sah aus wie ein DJ am Plattenteller).
			Var beat=side*sin(phase)*walk;
			Var pos=Vec3(side*0.298,-0.225,-0.442);
			Var rot=Vec3(0.29,side*0.31,-side*0.16);
			pos+=Vec3(-sway.x+sin(phase)*walk*0.008,sway.y+0.003*sin(t*2.35+i)-0.009*walk*absf(sin(phase)),0);
			pos+=Vec3(0.0,0.005*beat,-0.008*beat);
			rot.x+=0.02*beat;
			if(me.state_==2){
				pos.x-=side*0.054;
				rot.z-=side*0.57;
			}
			if(In(me.state_,A(3,8))){
				pos.y+=0.052;
				rot.z+=side*0.34;
			}
			if(T(water)){
				Var cycle=body.stroke+(me.state_==5?PI*i:((Var)0.0));
				Var pull=0.5-0.5*cos(cycle);
				Var power=body.paddle;
				pos=Vec3(side*(0.255+power*(0.128*sin(cycle)-0.046)+0.035*sin(cycle*2.0)),-0.19+0.045*cos(cycle)-0.025*pull,-0.46-power*(0.13-0.245*pull));
				rot=Vec3(0.22+0.24*cos(cycle),side*(0.36-0.23*sin(cycle)),side*(0.26+sin(cycle)*0.39));
			}
			if(i==1&&T(gun)){
				Var recoil=pow(clampf(me.act/0.29,0.0,1.0),2.0);
				pos=Vec3(0.229-sway.x,-0.245+sway.y+0.011*beat+0.036*recoil,-0.478+0.075*recoil);
				rot=Vec3(0.31,0.22,-1.24);
				Var angle=Basis.from_euler(Vec3(0.026+0.26*recoil,0.177,-0.06));
				pistol.transform=Xform(Basis.from_euler(rot).inverse()*angle,Vec3(0,-0.05,-0.093));
			}
			else if(i==1&&T(armed)){
				pos+=Vec3(-0.028,0.039,-0.018);
				rot.z=-1.24;
				Var sword=Vec3(-0.69,0.12,-0.07);
				Var guard=smoothstep(0.0,1.0,guarding);
				pos=pos.lerp(Vec3(0.225,-0.125,-0.435),guard);
				sword=sword.lerp(Vec3(-0.46,0.09,1.21),guard);
				if(T(hit)){
					Var k=clampf(1.0-me.act/0.29,0,1);
					Var arc=sin(PI*k);
					Var dir=(T(me.swing%2)?((Var)1.0):((Var)(-1.0)));
					rot.x+=0.34*arc;
					pos+=Vec3(-0.31*arc,0.093*arc,-0.137*arc);
					sword+=Vec3(-0.58*arc,dir*1.47*sin(TAU*k)*arc+0.38*arc,dir*arc*0.65);
				}
				blade.transform=Xform(Basis.from_euler(rot).inverse()*Basis.from_euler(sword)*Frame3(Vector3.UP,-0.94),Vec3(0,-0.05,-0.093));
			}
			pos.y*=framing;
			pos.x*=clampf(framing*aspect/1.53,0.55,1.0);
			Var target=Xform(Basis.from_euler(rot),pos);
			if(T(me.helm_)){
				Var angle2=side*(-0.785)+turn;
				Var point=Vec3(-sin(angle2)*0.34,cos(angle2)*0.34,0.0);
				Var wrist=Basis.from_euler(Vec3(0.52,side*0.23,angle2));
				target=helm*Xform(wrist,point-wrist*Vec3(0,-0.049,-0.096));
			}
			arm.transform=(T(fresh)||T(me.helm_)?target:arm.transform.interpolate_with(target,1.0-exp(-dt*(T(hit)?((Var)38.0):((Var)21.0)))));
		}
		fresh=false;
		return default;
	}
}
}
