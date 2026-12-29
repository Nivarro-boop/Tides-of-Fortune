#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class WorldStage : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static Var VEIL=>load("res://shaders/veil.shader");
	public Var env;
	public Var flair;
	public Var pod;
	public Var flotilla;
	public Var veil;
	// Schankraum und die kurze Abblende beim Eintreten und Hinausgehen.
	public Var room;
	public Var tussling=false;
	public Var curtain;
	public Var fade=0.0;
	public Var spray_clock=D();
	public Var trail_clock=0.0;
	public Var bolt_armed=false;
	public Var land;
	public Var actors;
	public Var camera;
	public Var hands;
	public Var sparks;
	public Var studio;
	public Var title_ship;
	public Var cast=A();
	public Var world;
	public Var rough=0.2;
	public Var rough_goal=0.2;
	public Var rough_wait=0.0;
	public Var rough_at=Vec2(1e9,0.0);
	public Var menu=true;
	public Var runtime=0.0;
	public Var loaded=false;
	public Var conf=D();
	public Var rotations=0.0;
	public Var last_fx=0.0;
	public Var last_pos;
	public Var ship_wake=0.0;
	public Var camera_ready=false;
	// Ego-Perspektive: Kamera sitzt in den Augen des eigenen Körpers (Kopf ausgeblendet), Blick aus Maus.
	// Über Wasser bleibt das Auge über den Wellen, getaucht darunter; an Deck rollt der Horizont halb mit.
	// Ego-Auge. Schwimmend ohne das seitliche Schwanken des Kraulzugs und leicht geglättet; beim Ab- und Auftauchen
	// gleitet das Auge in 0,35 s durch die Wasserfläche statt zu springen. Unterwasserbild nach der wahren Augenhöhe.
	public Var ego_local;
	public Var ego_state=-1;
	public Var ego_y=0.0;
	public Var ego_shift=0.0;
	// Zielansicht: gestrichelte Flugbahn vom Rohr zum Einschlag und ein Ring auf dem Wasser.
	public Var aim_mesh;

	public WorldStage()
	{
		env=(Var)WorldSkyline.New();
		land=(Var)WorldStream.New();
		actors=(Var)WorldActors.New();
		camera=(Var)WorldCamera.New();
		sparks=(Var)WorldSparks.New();
		last_pos=Vector2.ZERO;
		ego_local=Vector3.ZERO;
	}
	public static WorldStage New()=>new WorldStage();

	public Var setup(Var art,Var chart,Var options)=>setup(art,chart,options,((Var)false));
	public Var setup(Var art,Var chart,Var options,Var showcase)
	{
		showcase=tobool(showcase);
		studio=art;
		menu=showcase;
		name="Bernsteinsee";
		conf=options;
		world=chart;
		Var q=conf.quality_;
		add_child(env);
		env.reflect_enabled=conf.reflections;
		env.force_shadows=conf.shadows;
		env.setup(q,showcase);
		camera.setup(env.cam);
		((WorldCamera)camera.O_).sight=((ArtWorks)studio.works.O_).sight;
		add_child(land);
		land.setup(world,studio,q,menu);
		add_child(actors);
		actors.setup(studio,world,q,menu);
		add_child(sparks);
		if(!T(menu)){
			sparks.setup(q);
			flair=(Var)WorldFlair.New();
			add_child(flair);
			flair.setup(q);
			pod=(Var)WorldPod.New();
			add_child(pod);
			pod.setup(studio,world,flair,q);
			flotilla=(Var)WorldFlotilla.New();
			flotilla.name_="Entenflotte";
			add_child(flotilla);
			Var layer=(Var)new CanvasLayer();
			layer.layer=1;
			layer.name_="Veil";
			add_child(layer);
			veil=(Var)new ColorRect();
			veil.set_anchors_preset(Control.PRESET_FULL_RECT);
			veil.mouse_filter=Control.MOUSE_FILTER_IGNORE;
			veil.material=(Var)new ShaderMaterial();
			{Var t1_=veil.material;t1_.shader=VEIL;}
			layer.add_child(veil);
			curtain=(Var)new ColorRect();
			curtain.set_anchors_preset(Control.PRESET_FULL_RECT);
			curtain.mouse_filter=Control.MOUSE_FILTER_IGNORE;
			curtain.color=Col(0.02,0.012,0.008,0.0);
			curtain.visible=false;
			layer.add_child(curtain);
			room=(Var)WorldInterior.New();
			add_child(room);
			room.setup(studio,world,q);
			actors.room=room;
		}
		else{
			title_ship=studio.ship(Me,3,A(0,0,0,1));
			// Das Hafenbecken wandert beim Ausbau der Insel mit. Die Brigg braucht auch am Bug Tiefgang.
			title_ship.position_=SimBook.vec(world.dock(0)+Vec2(18.5,15.5),0);
			{Var t2_=title_ship.rotation;t2_.y=2.31;title_ship.rotation=t2_;}
			{Var t3_=env.cam;t3_.fov=43.0;}
			_title(0.0);
		}
		return default;
	}

	public Var settings(Var options)
	{
		conf=options;
		env.reflect_enabled=conf.reflections;
		env.force_shadows=conf.shadows;
		env.quality(conf.quality_);
		if(land.grade!=conf.quality_)land.quality(conf.quality_);
		actors.grade=conf.quality_;
		sparks.grade=conf.quality_;
		if(flair!=Nil&&flair.grade!=conf.quality_)flair.quality(conf.quality_);
		if(pod!=Nil)pod.quality(conf.quality_);
		return default;
	}

	// Without the own ship near by the place decides about the waves, as in SimVoyage._roughness.
	public Var _shelter(Var me,Var v,Var dt,Var training)
	{
		rough_wait-=dt;
		if(rough_wait<=0.0||me.p.distance_squared_to(rough_at)>3600.0){
			if(rough_wait<=0.0&&me.p.distance_squared_to(rough_at)<=3600.0)rough_goal=SimSailing.shelter(world,me.p,v.weather,world.near_islands(me.p,410));
			else{
				rough_goal=SimSailing.shelter(world,me.p,v.weather,world.near_islands(me.p,410));
				rough=rough_goal;
			}
			rough_at=me.p;
			rough_wait=0.5;
		}
		rough=(T(training)?((Var)0.0):move_toward(rough,rough_goal,dt*0.24));
		return default;
	}

	public Var _title(Var dt)
	{
		dt=tofloat(dt);
		Var mooring=title_ship.position_;
		Var eye=Vec3(mooring.x+3.0+sin(runtime*0.075)*1.69,10.45+sin(runtime*0.17)*0.36,mooring.z+29.0+sin(runtime*0.083)*1.1);
		Var center=Vec3(mooring.x-11.4,5.15,mooring.z-4.1);
		env.cam.look_at_from_position(eye,center,Vector3.UP);
		land.update(dt,center,env.cam,D(),0.0);
		actors.birds(dt,center,false);
		{Var t4_=title_ship.rotation;t4_.x=sin(runtime*1.41)*0.016;title_ship.rotation=t4_;}
		{Var t5_=title_ship.rotation;t5_.z=cos(runtime*1.12)*0.024;title_ship.rotation=t5_;}
		{Var t6_=title_ship.position_;t6_.y=sin(runtime*1.62)*0.075;title_ship.position_=t6_;}
		env.animate(dt,center,566,0);
		env.water.set_shader_parameter("swell",0.36);
		loaded=land.ready_near;
		if(T(loaded)&&T(cast.is_empty())){
			for(long _i=0,_ie=3;_i<_ie;_i++){
				Var i=_i;
				Var npc=(Var)ArtSailor.New();
				title_ship.add_child(npc);
				npc.setup(studio,A(A(2,1,4,0,0,1,1,1),A(3,0,1,2,2,3,0,0),A(1,1,2,1,6,1,0,2))[i]);
				npc.position_=Vec3(A(0.0,-1.7,-1.3)[i],SimBook.DECK,A(3.98,-0.83,-4.78)[i]);
				{Var t7_=npc.rotation;t7_.y=A(0.0,1.486,-0.736)[i];npc.rotation=t7_;}
				cast.append(npc);
			}
		}
		foreach(Var i2 in Iter(cast.size()))cast[i2].pose(dt,(i2==0?((Var)4):(i2==1&&fmod(runtime,12.0)<1.9?((Var)9):((Var)0))),0,0,false);
		return default;
	}

	public Var indoors()
	{
		return tobool(room!=Nil&&T(room.live));
	}

	// Betreten und Verlassen des Schankraums. Er liegt unter der Insel, darum ruht draußen alles Sichtbare.
	public Var _threshold(Var dt,Var v)
	{
		dt=tofloat(dt);
		Var me=v.me_;
		Var inside=me.deck==0&&me.y<SimTaproom.BELOW&&v.port>=0;
		if(T(inside)&&(!T(room.live)||room.port!=v.port)){
			room.grade=conf.quality_;
			room.enter(v.port);
			fade=1.0;
			camera.active_=false;
			camera.room_reach=0.2;
			camera.desired_yaw=0.0;
			camera.orbit_pitch=0.0;
			camera.tilt=0.05;
		}
		else if(!T(inside)&&T(room.live)){
			room.leave();
			fade=1.0;
			camera.active_=false;
			// Schräg die Straße hinunter statt vom Dach des Gasthauses.
			camera.desired_yaw=wrapf(me.yaw+PI*0.62,-PI,PI);
		}
		// Zu Beginn des Armdrückens schaut die Kamera von der Seite auf das Fass.
		if(T(room.live)&&me.state_==SimTavern.POSE_WRESTLE&&!T(tussling))camera.desired_yaw=0.45;
		tussling=T(room.live)&&me.state_==SimTavern.POSE_WRESTLE;
		camera.room=(T(room.live)?Vec2(room.position_.x,room.position_.z):Vector2.INF);
		foreach(Var _node in Iter(A(land,sparks,flair,pod,flotilla))){
			Var node=_node;
			node.visible=!T(room.live);
		}
		sparks.visible=true;
		fade=maxf(0.0,fade-dt*2.6);
		curtain.visible=fade>0.0;
		{Var t8_=curtain.color;t8_.a=smoothstep(0.0,0.75,fade);curtain.color=t8_;}
		return default;
	}

	public Var drive(Var dt,Var session,Var blocked)=>drive(dt,session,blocked,((Var)false));
	public Var drive(Var dt,Var session,Var blocked,Var photo)
	{
		dt=tofloat(dt);blocked=tobool(blocked);photo=tobool(photo);
		dt=minf(dt,0.077);
		runtime+=dt;
		env.brightness=conf.get("brightness",1.0);
		if(T(menu)){
			_title(dt);
			return default;
		}
		if(session==Nil||T(session.view_.is_empty())||T(session.meta_.is_empty()))return default;
		Var v=session.view_;
		Var me=v.me_;
		if(!T(session.meta_.has(me.id)))return default;
		Var swivel=0;
		if(!T(blocked)){
			if(!T(session.view_.me_.helm_))swivel+=toint(Input.is_physical_key_pressed(K.KEY_RIGHT))-toint(Input.is_physical_key_pressed(K.KEY_LEFT));
			swivel=clampi(swivel,-1,1);
		}
		camera.ego=conf.get("ego",false);
		actors.ego=camera.ego;
		camera.fov=conf.get("fov",55);
		camera.auto_follow=conf.follow;
		camera.shake_power=conf.shake;
		camera.sensitivity=conf.sensitivity;
		camera.easy_guns=session.role==session.SOLO&&!T(session.training)&&T(conf.get("relaxed",false));
		_threshold(dt,v);
		camera.step(dt,v,session.meta_,world,swivel);
		actors.ego=T(camera.ego)&&!T(camera.gunnery);
		((WorldActors)actors.O_).hide_me=((WorldCamera)camera.O_).close;
		_aim_arc(v,photo);
		Var s=(In(me.deck,v.ships)?me.deck:me.id);
		if(In(s,v.ships)&&In(s,session.meta_)){
			Var ship=v.ships[s];
			env.wake(ship.p,ship.yaw,((ship.rig.vel-ship.rig.current)).length()*2.0,session.meta_[s].hull_);
		}
		// Ego: Unterwasserbild aus der Augenhöhe des letzten Bildes (_ego_eye), sonst aus camera.step.
		env.animate(dt,camera.center_,v.clock,v.weather,camera.cam_under,room.live);
		env.water.set_shader_parameter("water_time",fposmod(v.age,TAU*5000.0));
		if(In(s,v.ships)){
			if(v.ships[s].p.distance_squared_to(me.p)<3600.0)rough=(v.ships[s].rig).get("swell",0.2);
			else {_shelter(me,v,dt,session.training);}
		}
		else {_shelter(me,v,dt,session.training);}
		env.calm_=rough;
		env.water.set_shader_parameter("swell",env.calm_);
		if(flair!=Nil){
			flair.tide=v.age;
			flair.rough=rough;
		}
		land.dark=env.dark;
		land.update(dt,SimBook.vec(me.p,0),env.cam,session.d,v.age,session.meta_,session.who);
		actors.ego_yaw=camera.yaw;
		{Var t9_=actors.people_;t9_.dark=env.dark;}
		actors.update(dt,v,session.meta_,session.d,env.calm_,session.role==session.CLIENT);
		if(T(room.live))room.update(dt,v,env);
		studio.leaf.set_shader_parameter("gust",env.calm_);
		if(T(camera.ego)&&!T(camera.gunnery)&&T(actors.sailors.has(me.id))){
			if(!T(hands)){
				hands=(Var)ArtArms.New();
				hands.metalwork=studio.timber;
				env.cam.add_child(hands);
			}
			Var wheel=Transform3D.IDENTITY;
			Var turn=0.0;
			if(T(me.helm_)&&In(me.deck,actors.ships)&&In(me.deck,session.meta_)){
				Var ship2=actors.ships[me.deck].node_;
				wheel=ship2.global_transform.translated_local(Vec3(0,SimBook.DECK+0.94,SimBook.LENGTH[session.meta_[me.deck].hull_]*0.184));
				turn=-((v.ships[me.deck].rig).rudder)*0.68;
			}
			_ego_eye(me,v,dt,wheel);
			hands.visible=me.state_!=10&&v.get("respawn",0)<=0;
			hands.update(dt,actors.sailors[me.id].node_,me,session.meta_[me.id],camera,env.cam.global_transform.affine_inverse()*wheel,turn);
		}
		else{
			ego_state=-1;
			if(T(hands)){
				hands.visible=false;
				hands.fresh_=true;
			}
		}
		loaded=T(land.ready_near)&&T(actors.sailors.has(me.id));
		foreach(Var fx in Iter(session.effects)){
			sparks.add(fx);
			if(In(fx[0],A("toast","cheer"))&&T(room.live)&&fx[1].distance_to(Vec2(room.position_.x,room.position_.z))<12.0)room.revel(fx[0],toint(fx[3]));
			if(fx[0]=="blast"&&fx.size()>4&&fx[4]!=""){
				Var id=toint(fx[4]);
				if(T(actors.ships.has(id))&&T(v.ships.has(id))){
					Var model=actors.ships[id];
					model.discharge=actors.runtime;
					model.bank=signf(sin(fx[3]-v.ships[id].yaw));
				}
			}
			if(fx[0]=="slam"&&fx[1].distance_to(me.p)<14.0)camera.kick(0.16*fx[2]);
			if(fx[0]=="northstar"&&fx[1].distance_to(me.p)<2.0)camera.kick(0.095);
			if(fx[1].distance_to(me.p)<150.0){
				Var ride=(In(fx[0],A("blast","wood","scrape"))?_carrier(fx[1],v,session.meta_):A(Vector3.ZERO,0.0));
				flair.fx(fx[0],fx[1],fx[2],fx[3],ride[0],ride[1]);
			}
			if(In(fx[0],A("blast","wood","hurt","sink","strike"))&&fx[1].distance_to(me.p)<8.0){
				camera.kick((In(fx[0],A("blast","sink"))?((Var)0.43):((Var)0.17)));
			}
			else if(In(fx[0],A("blast","sink"))&&fx[1].distance_to(me.p)<30.0)camera.kick(0.12);
		}
		sparks.animate(dt);
		if(me.state_==5&&me.p.distance_to(last_pos)>0.88){
			sparks.add(A("splash",me.p,0.0,0.0));
			flair.ripple(SimBook.vec(me.p,0.0));
			last_pos=me.p;
		}
		_spray(dt,v,session.meta_);
		_trails(dt,v);
		pod.update(dt,v,session.meta_);
		if(!T(session.training))flotilla.update(dt,session,world,flair,env.calm_,conf.get("flotilla",true));
		_lightning();
		flair.animate(dt,SimBook.vec(SimBook.fwd(v.get("wind",0.0)),0.0)*1.3,env.day,env.environment_.ambient_light_color);
		_veil(dt,v,session.meta_);
		return default;
	}

	// Fahrt und Länge des Schiffs, an dem ein Effekt entsteht.
	public Var _carrier(Var at,Var v,Var meta)
	{
		Var best=A(Vector3.ZERO,0.0);
		Var near=144.0;
		foreach(Var id in Iter(v.ships)){
			Var s=v.ships[id];
			Var gap=s.p.distance_squared_to(at);
			if(gap<near&&In(id,meta)){
				near=gap;
				best=A(SimBook.vec(s.rig.vel,0.0),SimBook.LENGTH[clampi(meta[id].hull_,0,5)]);
			}
		}
		foreach(Var id2 in Iter(v.mobs)){
			Var n=v.mobs[id2];
			if(!In(n.kind,A(1,2,6)))continue;
			Var gap2=n.p.distance_squared_to(at);
			if(gap2<near){
				near=gap2;
				best=A(SimBook.vec(SimBook.fwd(n.yaw)*n.get("speed",0.0),0.0),SimBook.LENGTH[clampi(n.get("hull",1),0,5)]);
			}
		}
		foreach(Var e in Iter(v.get("escorts",D()).values())){
			Var gap3=e.p.distance_squared_to(at);
			if(gap3<near){
				near=gap3;
				best=A(SimBook.vec(SimBook.fwd(e.yaw)*e.speed,0.0),SimBook.LENGTH[clampi(e.hull_,0,5)]);
			}
		}
		return best;
	}

	// Gischt am Bug schneller Schiffe, eigene und fremde.
	public Var _spray(Var dt,Var v,Var meta)
	{
		dt=tofloat(dt);
		Var eye=v.me_.p;
		Var boats=A();
		foreach(Var id in Iter(v.ships)){
			Var s=v.ships[id];
			if(((s.rig.vel-s.rig.current)).length()+s.rig.wave_hit>2.5&&In(id,meta)&&s.p.distance_squared_to(eye)<8100.0){
				boats.append(A(id,s,meta[id].hull_));
			}
		}
		foreach(Var id2 in Iter(v.mobs)){
			Var n=v.mobs[id2];
			if(In(n.kind,A(1,2,6))&&n.get("speed",0.0)>5.0&&n.p.distance_squared_to(eye)<8100.0)boats.append(A(id2,n,n.get("hull",1)));
		}
		foreach(Var e in Iter(v.get("escorts",D()).values()))if(e.speed>3.5&&e.p.distance_squared_to(eye)<8100.0)boats.append(A(e.id,e,e.hull_));
		Var rate_scale=A(0.35,0.6,1.0,1.3)[clampi(conf.quality_,0,3)];
		foreach(Var entry in Iter(boats)){
			Var s2=entry[1];
			Var hull=clampi(entry[2],0,5);
			Var speed=(!T(s2.has("rig"))?absf(s2.speed):2.0*(((s2.rig.vel-s2.rig.current)).length()+s2.rig.wave_hit));
			Var acc=spray_clock.get(entry[0],0.0)+(speed-5.0)*(entry[0]==v.me_.deck?((Var)1.8):((Var)0.9))*rate_scale*dt;
			Var ahead=SimBook.fwd(s2.yaw);
			Var side=ahead.orthogonal();
			Var strength=clampf((speed-5.0)/10.0,0.3,1.0);
			while(acc>=1.0){
				acc-=1.0;
				Var k=(randf()<0.5?((Var)1.0):((Var)(-1.0)));
				Var bow=s2.p+ahead*SimBook.LENGTH[hull]*randf_range(0.3,0.42)+side*k*SimBook.WIDTH[hull]*0.42;
				Var @out=SimBook.vec(side*k*(2.2+speed*0.16)+ahead*speed*0.4,1.5+speed*0.09);
				flair.spray(SimBook.vec(bow,0.45+flair.lift(bow)),@out,strength);
			}
			spray_clock[entry[0]]=acc;
		}
		if(spray_clock.size()>40)spray_clock.clear();
		return default;
	}

	// Rauchfahnen hinter fliegenden Kanonenkugeln.
	public Var _trails(Var dt,Var v)
	{
		dt=tofloat(dt);
		trail_clock+=dt;
		if(trail_clock<0.032)return default;
		trail_clock=0.0;
		Var count=0;
		foreach(Var ball in Iter(v.balls.values())){
			if(ball.p.distance_squared_to(v.me_.p)>6400.0)continue;
			flair.trail(SimBook.vec(ball.p,ball.y));
			count+=1;
			if(count>=16)break;
		}
		return default;
	}

	// Blitz beim Gewitter: gezackt am Horizont vor der Kamera.
	public Var _lightning()
	{
		if(env.flash>0.9&&!T(bolt_armed)){
			bolt_armed=true;
			Var ahead=-env.cam.global_basis.z;
			Var flat=Vec3(ahead.x,0,ahead.z).normalized().rotated(Vector3.UP,randf_range(-0.55,0.55));
			Var ground=camera.center_+flat*randf_range(95.0,150.0);
			ground.y=0.0;
			flair.strike(ground,env.cam.global_basis.x);
		}
		else if(env.flash<0.5)bolt_armed=false;
		return default;
	}

	// Bildrand: leichte Vignette, unter Wasser blaugrün, bei wenig Leben rot pulsierend.
	public Var _veil(Var dt,Var v,Var meta)
	{
		dt=tofloat(dt);
		if(veil==Nil)return default;
		Var me=v.me_;
		Var info=meta.get(me.id,D());
		Var low=0.0;
		if(!T(info.is_empty())&&info.max_life>0)low=1.0-clampf(tofloat(me.life)/info.max_life/0.35,0.0,1.0);
		if(T(v.get("downed",false)))low=1.0;
		Var mat=veil.material;
		Var pulse=0.5+0.5*sin(runtime*(5.0+low*3.0));
		Var under=camera.cam_under;
		mat.set_shader_parameter("strength",0.26+(T(under)?((Var)0.3):((Var)0.0))+low*(0.25+0.2*pulse));
		mat.set_shader_parameter("tint",(!T(under)?Col("6e0b0b").lerp(Color.BLACK,1.0-low):Col("02303a")));
		mat.set_shader_parameter("reach",0.42-low*0.1-(T(under)?((Var)0.08):((Var)0.0)));
		return default;
	}

	public Var aim(Var point,Var v)
	{
		Var me=v.me_;
		if(T(me.helm_)&&In(me.deck,v.ships))return tofloat(camera.world_aim(point,v.ships[me.deck].p,1.0));
		return tofloat(camera.world_aim(point,me.p,me.y+0.97));
	}

	public Var screen_pos(Var p,Var y)
	{
		y=tofloat(y);
		Var pos=SimBook.vec(p,y);
		if(T(env.cam.is_position_behind(pos)))return Vec2(-9000,-9000);
		return env.cam.unproject_position(pos);
	}

	public Var _ego_eye(Var me,Var v,Var dt,Var wheel)
	{
		dt=tofloat(dt);
		Var body=actors.sailors[me.id].node_;
		body.visible=true;
		// Kopfknochen ist ausgeblendet (Skalierung 0,001): Augenversatz mit unskalierter Basis rechnen.
		Var head=body.rig.get_bone_global_pose(2);
		Var local=Vec3(0,1.63+0.004*sin(body.play_time*2.35)-0.009*cos(body.stride*2.0)*body.gait,-0.12);
		if(In(me.state_,A(5,6))){
			// Waagerechter Körper: Auge über und vor dem Kopfansatz, damit die Arme beim Zug vor dem Blick erscheinen.
			local=head.origin_+Vec3(0,0.2,-0.26);
			local.x=0.0;
			if(In(ego_state,A(5,6)))local=ego_local.lerp(local,1.0-exp(-dt*6.0));
		}
		ego_local=local;
		Var eye=body.global_transform*local;
		if(T(me.helm_)&&wheel!=Transform3D.IDENTITY)eye=wheel*Vec3(0,0.49,0.69);
		Var hull=(me.deck!=0&&T(actors.ships.has(me.deck))?actors.ships[me.deck].node_:Nil);
		if(T(hull)&&!In(me.state_,A(5,6)))eye=_steady(hull,eye);
		Var water=SimSailing.surface(Vec2(eye.x,eye.z),v.age,env.calm_);
		Var y=eye.y;
		if(me.state_==5)y=maxf(y,water+0.24);
		else if(me.state_==6)y=minf(y,water-0.35);
		if((me.state_==5&&ego_state==6)||(me.state_==6&&ego_state==5))ego_shift=0.35;
		ego_shift=maxf(0.0,ego_shift-dt);
		eye.y=(ego_shift>0.0?lerpf(ego_y,y,1.0-exp(-dt*16.0)):y);
		ego_y=eye.y;
		ego_state=me.state_;
		Var up=Vector3.UP;
		if(T(hull))up=hull.global_transform.basis.y.lerp(Vector3.UP,0.7).normalized();
		camera.place_ego(eye,up);
		// Nach dem Wackeln (Treffer, Platscher) zählt die wahre Kameralage.
		Var cam=camera.camera.global_position;
		camera.cam_under=!T(room.live)&&cam.y<SimSailing.surface(Vec2(cam.x,cam.z),v.age,env.calm_);
		return default;
	}

	// Ego-Auge an Deck: Stampfen und Rollen heben und senken das Auge wie den Decksplatz darunter,
	// schieben es aber nicht vor und zurück. Sonst nickt der Blick im Takt der Wellen.
	public Var _steady(Var hull,Var point)
	{
		Var frame=hull.global_transform;
		Var flat=Xform(Frame3(Vector3.UP,hull.global_rotation.y),frame.origin_)*(frame.affine_inverse()*point);
		return Vec3(flat.x,point.y,flat.z);
	}

	public Var _aim_arc(Var v)=>_aim_arc(v,((Var)false));
	public Var _aim_arc(Var v,Var photo)
	{
		photo=tobool(photo);
		if(T(photo)||!T(camera.gunnery)){
			if(T(aim_mesh))aim_mesh.visible=false;
			return default;
		}
		if(!T(aim_mesh)){
			aim_mesh=(Var)new MeshInstance3D();
			aim_mesh.mesh_=(Var)new ImmediateMesh();
			aim_mesh.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			Var mat=(Var)new StandardMaterial3D();
			mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
			mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA;
			mat.cull_mode=BaseMaterial3D.CULL_DISABLED;
			mat.render_priority=2;
			mat.vertex_color_use_as_albedo=true;
			aim_mesh.material_override=mat;
			add_child(aim_mesh);
		}
		aim_mesh.visible=true;
		Var mesh=aim_mesh.mesh_;
		mesh.clear_surfaces();
		Var ready=true;
		if(In(v.me_.deck,v.ships)){
			Var ship=v.ships[v.me_.deck];
			ready=ship.get("reload",A(0.0,0.0))[(camera.gun_side<0?((Var)0):((Var)1))]<=0.0;
		}
		Var tint=(T(ready)?Col(1.0,0.78,0.3,0.78):Col(0.75,0.8,0.85,0.5));
		if(T(ready)&&camera.lock_!=Vector2.INF)tint=Col(0.22,1.0,0.83,0.92);
		// Mit Zielhilfe zeigt die Bahn auf den Vorhaltepunkt, sonst auf den Einschlag der eingestellten Weite.
		Var goal=(camera.lock_==Vector2.INF?camera.impact_:camera.lock_);
		Var time=maxf(camera.muzzle_.distance_to(goal),6.0)/SimBook.BALL_SPEED;
		Var arc=SimBook.arc_height(time);
		Var side=SimBook.fwd(camera.yaw).orthogonal()*0.07;
		mesh.surface_begin(Mesh.PRIMITIVE_TRIANGLES);
		Var steps=34;
		foreach(Var i in Iter(steps)){
			if(T(i%2))continue;
			Var a=tofloat(i)/steps;
			Var b=tofloat(i+1)/steps;
			Var pa=SimBook.vec(camera.muzzle_.lerp(goal,a),1.35+sin(PI*a)*arc);
			Var pb=SimBook.vec(camera.muzzle_.lerp(goal,b),1.35+sin(PI*b)*arc);
			Var w=Vec3(side.x,0,side.y)*(1.0+a*2.2);
			foreach(Var q in Iter(A(pa-w,pa+w,pb+w,pa-w,pb+w,pb-w))){
				mesh.surface_set_color(tint);
				mesh.surface_add_vertex(q);
			}
		}
		Var ring=SimBook.vec(goal,0.12+maxf(0.0,flair.lift(goal)));
		Var r=1.6+camera.elevation*2.4;
		for(long _j=0,_je=28;_j<_je;_j++){
			Var j=_j;
			Var t0=TAU*j/28.0;
			Var t1=TAU*(j+1)/28.0;
			Var o0=Vec3(cos(t0),0,sin(t0));
			Var o1=Vec3(cos(t1),0,sin(t1));
			foreach(Var q2 in Iter(A(ring+o0*r,ring+o0*(r+0.28),ring+o1*(r+0.28),ring+o0*r,ring+o1*(r+0.28),ring+o1*r))){
				mesh.surface_set_color(tint);
				mesh.surface_add_vertex(q2);
			}
		}
		mesh.surface_end();
		return default;
	}
}
}
