#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class WorldCamera : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public const double MOUSE_RAD=0.0026;
	public Var camera;
	public Var center;
	public Var yaw=0.0;
	public Var desired_yaw=0.0;
	public Var ego=false;
	public Var fov=55;
	public Var tilt=0.07;
	public Var zoom=1.0;
	public Var orbit_pitch=0.0;
	public Var pitch=0.80;
	public Var distance=16.5;
	public Var active=false;
	public Var hull_clearance=1.0;
	public Var helm=false;
	public Var last_deck=0;
	public Var manual=0.0;
	public Var shake=0.0;
	public Var shake_power=0.6;
	public Var auto_follow=true;
	public Var sensitivity=1.0;
	public Var rowing_blend=0.0;
	public Var bank=0.0;
	public Var height=0.0;
	public Var time=0.0;
	public Var cam_under=false;
	// Raummitte im Schankraum, INF im Freien. Setzt die Bühne.
	public Var room;
	public Var room_reach=1.0;
	// Häuser, Buden und Felsen, die im Weg stehen können. Setzt die Bühne.
	public WorldSight sight;
	public Var clearance=1.0;
	// Zielansicht am Geschütz: Blick über das Rohr auf den Einschlagpunkt. Maus seitlich = Richtung,
	// Maus hoch/runter oder Mausrad = Rohrerhöhung (Weite).
	public Var gunnery=false;
	public Var easy_guns=false;
	public Var gun_post=0;
	public Var gun_side=1;
	public Var elevation=0.45;
	public Var muzzle;
	public Var impact;
	public Var @lock;
	// Mund des Gesprächspartners. INF ohne Gespräch.
	public Var partner;
	public Var closeness=0.0;
	double shoulder=0.42;
	// An Land: wie schnell das Auge heranrückt und zurückfährt, wie lange es damit wartet, und wie weit es dem Weg der Figur
	// vorausschaut. Der Blickpunkt hinkt der Figur um 1/11 s nach, LEAD zählt in diesem Maß.
	const double NEAR=12.0,AWAY=2.4,HOLD=0.8,LEAD=3.0;
	Var lead=Vector2.ZERO;
	// Die Figur ist gerade erst hier erschienen, etwa nach einer Reise.
	bool fresh;
	double wait;
	// Das Auge ist der Figur so nah, dass sie nur im Weg wäre.
	public bool close;
	bool talking;

	public WorldCamera()
	{
		center=Vector3.ZERO;
		room=Vector2.INF;
		muzzle=Vector2.ZERO;
		impact=Vector2.ZERO;
		@lock=Vector2.INF;
		partner=Vector3.INF;
	}
	public static WorldCamera New()=>new WorldCamera();

	public Var setup(Var cam)
	{
		camera=cam;
		camera.fov=43.0;
		return default;
	}

	public Var rotate(Var dx,Var dy)
	{
		dx=tofloat(dx);dy=tofloat(dy);
		desired_yaw=wrapf(desired_yaw+dx*MOUSE_RAD*sensitivity,-PI,PI);
		if(T(gunnery)){
			elevation=clampf(elevation-dy*MOUSE_RAD*sensitivity*0.85,0.0,1.0);
			manual=2.6;
			return default;
		}
		if(T(ego)){
			tilt=clampf(tilt+dy*MOUSE_RAD*sensitivity,-1.23,1.35);
			manual=2.6;
			return default;
		}
		orbit_pitch=clampf(orbit_pitch+dy*MOUSE_RAD*sensitivity,-0.36,0.42);
		manual=2.6;
		return default;
	}

	public Var change_zoom(Var n)
	{
		n=tofloat(n);
		if(T(gunnery)){
			elevation=clampf(elevation-n*0.06,0.0,1.0);
			return default;
		}
		zoom=clampf(zoom*pow(1.121,n),0.44,2.38);
		return default;
	}

	public Var reset()
	{
		desired_yaw=0.0;
		zoom=1.0;
		orbit_pitch=0;
		tilt=0.07;
		manual=2.6;
		return default;
	}

	public Var kick(Var amount)
	{
		amount=tofloat(amount);
		shake=maxf(shake,amount);
		return default;
	}

	public Var world_aim(Var screen_pos,Var origin,Var y)
	{
		y=tofloat(y);
		Var ray=camera.project_ray_normal(screen_pos);
		Var eye=camera.project_ray_origin(screen_pos);
		if(ray.y>(-0.018))return tofloat(yaw);
		Var pos=eye+ray*((y-eye.y)/ray.y);
		Var dir=Vec2(pos.x,pos.z)-origin;
		return tofloat((dir.length_squared()>0.03?SimBook.heading(dir):yaw));
	}

	public Var step(Var dt,Var v,Var meta,Var world)=>step(dt,v,meta,world,((Var)0.0));
	public Var step(Var dt,Var v,Var meta,Var world,Var rotate_keys)
	{
		dt=tofloat(dt);rotate_keys=tofloat(rotate_keys);
		time+=dt;
		manual-=dt;
		shake=maxf(0,shake-dt*1.79);
		Var me=v.me_;
		gunnery=me.get("gun",0)>0&&In(me.deck,v.ships);
		if(T(gunnery)){
			_gun_view(dt,v,meta,world);
			return default;
		}
		gun_post=0;
		close=false;
		Var target=SimBook.vec(me.p,me.y+0.97);
		Var desired_distance=7.65;
		Var angle=0.39;
		Var rowing=false;
		Var lean=0.0;
		if(rotate_keys!=0){
			desired_yaw=wrapf(desired_yaw+rotate_keys*dt*1.75,-PI,PI);
			manual=4.5;
		}
		if(me.deck<0&&last_deck!=me.deck&&In(me.deck,v.mobs)){
			desired_yaw=SimBook.heading(me.p.direction_to(SimBook.captain_at(v.mobs[me.deck])));
			tilt=0.1;
			orbit_pitch=0.0;
			manual=2.6;
		}
		last_deck=me.deck;
		if(T(me.helm_)&&In(me.deck,v.ships)){
			Var s=v.ships[me.deck];
			if(s.fire_>0.04&&T(helm))manual=maxf(manual,1.8);
			rowing=s.rig.get("rowing",false);
			lean=clampf(-s.rig.omega*0.083,-0.042,0.042)*smoothstep(0.7,3.8,absf(s.speed))*shake_power;
			Var i=meta.get(s.id,D()).get("hull",0);
			if(T(auto_follow)&&(!T(helm)||manual<=0.0)){
				desired_yaw=s.yaw;
				if(!T(helm)){
					manual=0.0;
					if(T(ego))yaw=s.yaw;
				}
			}
			target=SimBook.vec(s.p+SimBook.fwd(s.yaw)*(1.8+maxf(0.0,s.speed)*0.24),2.45+i*0.62+s.rig.height_*0.5);
			desired_distance=17.4+i*3.9+absf(s.speed)*0.29;
			angle=0.49;
		}
		else if(me.deck<0){
			desired_distance=7.15;
			angle=0.56;
			if(In(me.deck,v.mobs))target=target.lerp(SimBook.vec(SimBook.captain_at(v.mobs[me.deck]),SimBook.DECK+1.05),0.37);
		}
		else if(me.deck!=0){
			desired_distance=9.6;
			angle=0.844;
		}
		else if(me.state_==6){
			desired_distance=9.6;
			angle=0.323;
		}
		else if(me.state_==5){
			target.y=me.y+1.17;
			angle=0.596;
		}
		if(room!=Vector2.INF){
			desired_distance=4.7;
			angle=0.27;
			if(me.state_==12||me.state_==SimTavern.POSE_WRESTLE)target.y-=0.28;
		}
		Var chatting=partner!=Vector3.INF&&me.deck==0&&partner.distance_to(target)<9.0;
		closeness=move_toward(closeness,tofloat(chatting),dt*2.4);
		if(T(chatting)){
			// Über die Schulter auf den Gesprächspartner. Er steht über den Untertiteln in der oberen Bildhälfte.
			target=target.lerp(partner,0.62)-Vec3(0,0.62,0);
			desired_distance=(room==Vector2.INF?((Var)3.9):((Var)2.7))/zoom;
			angle=0.30-orbit_pitch;
			Var side=SimBook.heading(me.p.direction_to(Vec2(partner.x,partner.z)));
			if(!talking)shoulder=(room==Vector2.INF?_shoulder(target,side,3.9):0.86);
			desired_yaw=side+shoulder;
		}
		talking=T(chatting);
		rowing_blend=lerpf(rowing_blend,tofloat(rowing),1.0-exp(-dt*3.1));
		bank=lerpf(bank,lean,1.0-exp(-dt*4.5));
		if(T(me.helm_))angle-=0.035*rowing_blend;
		if(!T(active)||target.distance_squared_to(center)>1600){
			active=true;
			fresh=true;
			center=target;
			distance=desired_distance*zoom;
			yaw=desired_yaw;
			pitch=angle+orbit_pitch;
		}
		Var blend=1-exp(-11.0*dt);
		camera.fov=(T(ego)?SimBook.ego_fov(fov):fov)+3.6*rowing_blend*shake_power;
		camera.near=(T(ego)?((Var)0.06):((Var)0.05));
		helm=me.helm_;
		if(T(ego)&&(!T(helm)||manual>0.0||!T(auto_follow)))yaw=desired_yaw;
		else {yaw=lerp_angle(yaw,desired_yaw,1-exp(-dt*(T(helm)&&manual<=0?((Var)6.5):((Var)24.0))));}
		pitch=lerpf(pitch,clampf(angle+orbit_pitch,0.24,1.31),blend);
		distance=lerpf(distance,desired_distance*zoom,blend);
		center.x=lerpf(center.x,target.x,blend);
		center.z=lerpf(center.z,target.z,blend);
		center.y=lerpf(center.y,target.y,1-exp(-dt*(me.state_==3?((Var)3.25):((Var)7.1))));
		lead=Vec2(target.x-center.x,target.z-center.z)*LEAD;
		if(T(ego)){
			center=SimBook.vec(me.p,me.y+1.62);
			if(In(me.deck,v.ships)){
				Var hull=v.ships[me.deck];
				Var offset=((me.p-hull.p)).rotated(-hull.yaw);
				center.y+=hull.rig.height_-offset.y*hull.rig.pitch-offset.x*hull.rig.roll_;
			}
			if(T(me.helm_)&&In(me.deck,v.ships)){
				Var ship=v.ships[me.deck];
				center+=SimBook.vec(Vec2(0.61,0).rotated(ship.yaw),0.19);
			}
			// cam_under setzt die Bühne nach der wahren Augenhöhe (stage._ego_eye).
			if(me.state_==5)center.y=0.53;
			else if(me.state_==12||me.state_==SimTavern.POSE_WRESTLE&&room!=Vector2.INF)center.y-=0.34;
			camera.look_at_from_position(center,center+SimBook.vec(SimBook.fwd(yaw)*cos(tilt),-sin(tilt)),Vector3.UP);
			return default;
		}
		Var back=-SimBook.fwd(yaw);
		Var eye=center+SimBook.vec(back*cos(pitch)*distance,sin(pitch)*distance);
		Var loc=Vec2(eye.x,eye.z);
		if(room!=Vector2.INF){
			cam_under=false;
			eye=_room_view(eye,dt);
			if(shake>0.0&&shake_power>0.0)eye+=Vec3(sin(72*time),sin(56.4*time),cos(42*time))*shake*shake_power*0.5;
			camera.look_at_from_position(eye,center,Vector3.UP);
			return default;
		}
		cam_under=me.state_==6&&me.y<(-1.72);
		if(T(cam_under)){
			eye.y=clampf(eye.y,minf(center.y+0.01,-0.53),-0.44);
			if(world.floor_y(loc)>eye.y-0.3){
				for(long _i2=1,_i2e=10;_i2<_i2e;_i2++){
					Var i2=_i2;
					eye=eye.lerp(center,0.242);
					eye.y=minf(eye.y,-0.27);
					if(world.floor_y(Vec2(eye.x,eye.z))<eye.y-0.3)break;
				}
			}
		}
		else{
			Var check=world.ground(loc);
			eye.y=maxf(eye.y,maxf(check,0.0)+0.91);
			foreach(Var t in Iter(A(0.37,0.63,0.78))){
				Var sample=center.lerp(eye,t);
				Var ground=world.ground(Vec2(sample.x,sample.z));
				if(ground+0.42>sample.y)eye.y+=(ground+0.42-sample.y)/t;
			}
		}
		if(me.deck==0&&!In(me.state_,A(5,6))){
			eye=_street_view(eye,back,dt);
			eye=_waterfront_view(eye,back,dt,v.ships,meta);
			fresh=false;
		}
		else{
			clearance=1.0;
			hull_clearance=1.0;
		}
		if(shake>0.0&&shake_power>0.0)eye+=Vec3(sin(72*time),sin(56.4*time),cos(42*time))*shake*shake_power;
		// Mit dem Rücken zur Wand bleibt nur der Blick aus den Augen der Figur.
		Var look=center;
		if(clearance<WorldSight.TIGHT)look+=(SimBook.vec(SimBook.fwd(yaw)*3.0,0.3))*(1.0-smoothstep(0.03,WorldSight.TIGHT,clearance));
		close=T(eye.distance_squared_to(center)<1.1);
		camera.look_at_from_position(eye,look,Vector3.UP);
		if(absf(bank)>0.0001)camera.rotate_object_local(Vector3.BACK,bank);
		return default;
	}

	// Im Schankraum bleibt das Auge vor Wänden, Decke, Kamin und Tresenrückwand. Es rückt sofort heran und langsam ab.
	public Var _room_view(Var eye,Var dt)
	{
		dt=tofloat(dt);
		Var from=Vec3(center.x-room.x,center.y-SimTaproom.DEPTH,center.z-room.y);
		Var to=Vec3(eye.x-room.x,eye.y-SimTaproom.DEPTH,eye.z-room.y);
		Var lo=Vec3(minf(-8.55,from.x),0.35,minf(-6.15,from.z));
		Var hi=Vec3(maxf(8.55,from.x),SimTaproom.EYE,maxf(6.15,from.z));
		Var limit=1.0;
		for(long _axis=0,_axise=3;_axis<_axise;_axis++){
			Var axis=_axis;
			Var way=to[axis]-from[axis];
			if(way>0.0001)limit=minf(limit,(hi[axis]-from[axis])/way);
			else if(way<(-0.0001))limit=minf(limit,(lo[axis]-from[axis])/way);
		}
		// Hohe Einbauten: Kamin mit Rauchfang, Treppe, Regal hinter dem Tresen.
		foreach(Var box in Iter(A(Box2(-9.0,-2.45,1.65,3.7),Box2(-7.8,-6.6,3.9,1.75),Box2(-3.3,-6.6,6.6,0.7)))){
			Var a=Vec2(from.x,from.z);
			if(T(box.has_point(a)))continue;
			for(long _k=1,_ke=17;_k<_ke;_k++){
				Var k=_k;
				Var f=k/16.0;
				if(f>=limit)break;
				// Unter der Galerie bleiben, nicht durch ihren Boden steigen.
				if(lerpf(from.y,to.y,f)>SimTaproom.LOFT-0.6&&T(SimTaproom.GALLERY.has_point(a.lerp(Vec2(to.x,to.z),f)))){
					limit=maxf(0.16,f-0.07);
					break;
				}
				if(T(box.has_point(a.lerp(Vec2(to.x,to.z),f)))){
					limit=maxf(0.16,f-0.07);
					break;
				}
			}
		}
		limit=clampf(limit,0.16,1.0);
		room_reach=minf(limit,lerpf(room_reach,limit,1.0-exp(-dt*4.5)));
		Var spot=center.lerp(eye,room_reach);
		// Mit dem Rücken zur Wand schaut die Kamera über den Kopf hinweg.
		Var near=1.0-smoothstep(1.3,3.0,spot.distance_to(center));
		spot.y=minf(spot.y+near*1.15,SimTaproom.DEPTH+(spot.z-room.y<SimTaproom.GALLERY.end_.y+0.25&&T(SimTaproom.GALLERY.grow(0.2).has_point(Vec2(spot.x-room.x,spot.z-room.y)))?((Var)(SimTaproom.LOFT-0.62)):((Var)SimTaproom.EYE)));
		return spot;
	}

	// Am Strand vor Bug, Wanten und Masten bleiben. Die Kamera kann dabei
	// einholen und beim Weglaufen sanft bis zum eingestellten Zoom ausfahren.
	public Var _waterfront_view(Var eye,Var back,Var dt,Var ships,Var meta)
	{
		dt=tofloat(dt);
		Var flat=Vec2(center.x,center.z);
		Var span=flat.distance_to(Vec2(eye.x,eye.z));
		Var limit=1.0;
		if(span>2.65){
			foreach(Var ship in Iter(ships.values())){
				if(!T(meta.has(ship.id))||flat.distance_squared_to(ship.p)>pow(span+18.0,2))continue;
				Var hull=meta[ship.id].hull_;
				Var origin=((flat-ship.p)).rotated(-ship.yaw);
				Var ray=back.rotated(-ship.yaw);
				Var width=SimBook.WIDTH[hull]*0.54+0.26;
				Var length=SimBook.LENGTH[hull];
				Var lo=Vec2(-width,-length*0.69);
				Var hi=Vec2(width,length*0.58);
				Var start=0.0;
				Var end=span+0.23;
				for(long _j=0,_je=2;_j<_je;_j++){
					Var j=_j;
					if(absf(ray[j])<0.00001){
						if(origin[j]<lo[j]||origin[j]>hi[j])end=-1.0;
						continue;
					}
					Var a=(lo[j]-origin[j])/ray[j];
					Var b=(hi[j]-origin[j])/ray[j];
					start=maxf(start,minf(a,b));
					end=minf(end,maxf(a,b));
				}
				if(end<start||end<=0.0)continue;
				limit=minf(limit,maxf(2.65,start-0.23)/span);
			}
		}
		hull_clearance=minf(limit,lerpf(hull_clearance,1.0,1.0-exp(-dt*5.7)));
		if(hull_clearance>0.999)return eye;
		return center.lerp(eye,hull_clearance);
	}

	public Var _gun_view(Var dt,Var v,Var meta,Var world)
	{
		dt=tofloat(dt);
		Var me=v.me_;
		Var s=v.ships[me.deck];
		Var hull=meta.get(s.id,D()).get("hull",0);
		Var stations=SimBook.gun_stations(hull);
		Var k=clampi(me.gun-1,0,stations.size()-1);
		gun_side=stations[k][0];
		muzzle=SimBook.gun_muzzle(hull,k,s.p,s.yaw);
		if(gun_post!=me.gun){
			gun_post=me.gun;
			desired_yaw=s.yaw+gun_side*PI/2;
			elevation=0.42;
			// Nur beim Wechsel vorsortieren. Danach hat die Maus volle Kontrolle.
			if(T(easy_guns)&&!T(v.safe_)){
				Var start=SimBook.broadside_target(world,v.mobs,s.p,s.yaw,gun_side);
				if(T(start.get("valid",false))&&SimBook.gun_lock(world,v.mobs,s.p,s.yaw,gun_side,start.aim_)==start.p){
					desired_yaw=start.aim_;
					elevation=SimBook.gun_elevation(muzzle.distance_to(start.p)/SimBook.BALL_SPEED);
				}
			}
			yaw=desired_yaw;
		}
		desired_yaw=SimBook.gun_aim(s.yaw,gun_side,desired_yaw);
		yaw=lerp_angle(yaw,desired_yaw,1.0-exp(-dt*26.0));
		impact=muzzle+SimBook.fwd(yaw)*SimBook.BALL_SPEED*SimBook.gun_time(elevation);
		@lock=(T(v.safe_)?Vector2.INF:SimBook.gun_lock(world,v.mobs,s.p,s.yaw,gun_side,yaw));
		// Schräg hinter dem Rohr. Die lokale Figur wirft in dieser Ansicht nur Schatten.
		Var spot=s.p+SimBook.gunner_spot(hull,k).rotated(s.yaw);
		Var ahead=SimBook.fwd(yaw);
		Var eye=SimBook.vec(spot-ahead*1.75-ahead.orthogonal()*0.78,SimBook.DECK+2.4+s.rig.height_);
		center=eye;
		camera.fov=lerpf(48.0,31.0,elevation);
		camera.near=0.05;
		cam_under=false;
		if(shake>0.0&&shake_power>0.0)eye+=Vec3(sin(72*time),sin(56.4*time),cos(42*time))*shake*shake_power*0.5;
		camera.look_at_from_position(eye,SimBook.vec(impact,0.9),Vector3.UP);
		return default;
	}

	// Vor Hauswänden, Vordächern und Felsen rückt das Auge heran. In engen Gassen bleibt es über Kopf, danach fährt es
	// ruhig bis zum eingestellten Zoom wieder aus.
	public Var _street_view(Var eye,Var back,Var dt)
	{
		dt=tofloat(dt);
		if(sight==null)return eye;
		double span=System.Math.Max(0.01,Vec2(eye.x,eye.z).distance_to(Vec2(center.x,center.z)).R),height=(eye.y-center.y).R;
		double open=sight.Reach(center,back,span,height,lead);
		double step=dt.R,now=clearance.R;
		// Heran geht es zügig. Zurück erst, wenn der Weg eine Weile frei war, sonst pendelt das Auge an jeder Hausecke.
		if(fresh){
			clearance=open;
			wait=0.0;
		}
		else if(open<now){
			if(now-open>0.004)wait=HOLD;
			clearance=now-open>0.004?now+(open-now)*(1.0-System.Math.Exp(-step*NEAR)):open;
		}
		else if((wait-=step)<=0.0)clearance=now+(open-now)*(1.0-System.Math.Exp(-step*AWAY*System.Math.Min(1.0,0.15-wait*1.6)));
		if(clearance>0.999)return eye;
		return center+SimBook.vec(back*span*clearance,WorldSight.Lift(height,clearance.R));
	}

	// Für ein Gespräch schaut die Kamera über die Schulter, auf der nichts im Weg steht.
	double _shoulder(Var target,Var side,double far)
	{
		double best=0.42,most=-1.0;
		if(sight==null)return best;
		foreach(double turn in new[]{0.42,-0.42,0.95,-0.95,1.5,-1.5}){
			double open=sight.Reach(target,-SimBook.fwd(side+turn),far*System.Math.Cos(0.3),far*System.Math.Sin(0.3),Vector2.ZERO);
			if(open>most+0.05){
				most=open;
				best=turn;
			}
			if(open>=1.0)break;
		}
		return best;
	}

	public Var place_ego(Var eye,Var up)
	{
		Var look=SimBook.vec(SimBook.fwd(yaw)*cos(tilt),-sin(tilt));
		if(shake>0.0&&shake_power>0.0)eye+=Vec3(sin(72*time),sin(56.4*time),cos(42*time))*shake*shake_power*0.25;
		camera.look_at_from_position(eye,eye+look,up);
		return default;
	}
}
}
