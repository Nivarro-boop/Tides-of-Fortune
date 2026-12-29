#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class SimSailing : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public const double KN=1852.0/3600.0;
	public const double G=9.81;
	public const double WATER=1025.0;
	public const double STEP=1.0/60.0;
	public Var spec;
	public Var mass=0.0;
	public Var draft=0.0;
	public Var cg;
	public Var inertia;
	public Var vel;
	public Var omega=0.0;
	public Var height=0.0;
	public Var roll=0.0;
	public Var pitch=0.0;
	public Var vertical;
	public Var air;
	public Var current;
	public Var apparent;
	public Var swell=0.0;
	public Var depth=6.0;
	public Var steering_help=false;
	public Var braking=false;
	public Var comfort=false;
	public Var easy_cruise=false;
	public Var tailwind=false;
	public Var rowing=false;
	public Var rudder=0.0;
	public Var order=0.0;
	public Var group=4;
	public Var auto=true;
	public Var task=0;
	public Var phase=0;
	public Var side=1.0;
	public Var task_time=0.0;
	public Var manual=0.0;
	public Var trim_input=0;
	public Var desired;
	public Var area;
	public Var trim;
	public Var wanted;
	public Var pressure;
	public Var shadow;
	public Var load=0.0;
	public Var water=0.0;
	public Var damage;
	public Var broken=0.0;
	public Var line_length=0.0;
	public Var bottom;
	public Var anchor_depth=0.0;
	public Var tension=0.0;
	public Var dragging=false;
	public Var slipping=false;
	public Var secure=0.0;
	public Var moor;
	public Var moor_yaw=0.0;
	public Var arrows=A();
	public Var net_force;
	public Var moment=0.0;
	public Var heeling;
	public Var last_hp=0;
	public Var way=0.0;
	public Var elapsed=0.0;
	public Var neighbours=A();
	public Var last_scan;
	public Var wave_hit=0.0;
	public Var last_sail=-9;
	public Var orders;
	public Var workload=0.0;
	public Var hold=0.0;
	// Kurs, den die Wache ohne Rudergänger hält (NAN = keiner).
	public Var keep;
	public Var impulse;
	public Var show_forces=false;
	// Weight of the crew away from the middle of the deck (kg·m, x to starboard, y aft).
	public Var ballast;
	// Speed at which the bow just hit a wave (0 = no blow in this step).
	public Var slam=0.0;
	public const double CREW_WEIGHT=120.0;
	bool bow_out,floating;
	double lean;
	readonly double[] sea=new double[6];

	public SimSailing()
	{
		cg=Vector2.ZERO;
		inertia=Vector3.ZERO;
		vel=Vector2.ZERO;
		vertical=Vector3.ZERO;
		air=Vector2.ZERO;
		current=Vector2.ZERO;
		apparent=Vector2.ZERO;
		desired=A(0.0,0.0,0.0,0.0);
		area=A(0.0,0.0,0.0,0.0);
		trim=A(PI/2,PI/2,0.0,0.0);
		wanted=A(PI/2,PI/2,0.0,0.0);
		pressure=A(0.0,0.0,0.0,0.0);
		shadow=A(0.0,0.0,0.0,0.0);
		damage=A(0.0,0.0,0.0,0.0);
		bottom=Vector2.ZERO;
		moor=Vector2.ZERO;
		net_force=Vector2.ZERO;
		heeling=Vector2.ZERO;
		last_scan=Vector2.INF;
		orders=A(0.0,0.0,0.0,0.0);
		keep=NAN;
		impulse=Vector2.ZERO;
		ballast=Vector2.ZERO;
	}
	public static SimSailing New(Var p0){var o=new SimSailing();o._init(p0);return o;}

	public Var _init(Var kind)
	{
		kind=toint(kind);
		spec=SimRigProfile.make(kind);
		mass=spec.mass;
		draft=spec.draft;
		return default;
	}

	public static Var wave(Var p,Var t)
	{
		t=tofloat(t);
		return tofloat(0.085*sin(p.x*0.58+p.y*0.41-1.61*t)+0.058*sin(-p.x*0.2+p.y*0.91-1.47*t)+0.093*sin(p.x*0.22-p.y*0.27-0.88*t)+0.025*sin(p.x*1.3+p.y*1.2-1.92*t));
	}

	// Height of the water. Short chop is everywhere, the long swell only builds up on open sea (swell above 0.3).
	// Its crests are a little steeper than its troughs. Water.shader uses the same formula.
	public static double Level(double x,double z,double t,double swell)
	{
		double chop=0.085*System.Math.Sin(x*0.58+z*0.41-1.61*t)+0.058*System.Math.Sin(-x*0.2+z*0.91-1.47*t)+0.093*System.Math.Sin(x*0.22-z*0.27-0.88*t)+0.025*System.Math.Sin(x*1.3+z*1.2-1.92*t);
		double size=(swell-0.3)*0.4;
		if(size<=0)return chop*swell;
		double r=0.46*System.Math.Sin(x*0.17+z*0.12-1.4286*t)+0.34*System.Math.Sin(x*0.06+z*0.145-1.241*t)+0.2*System.Math.Sin(-x*0.11+z*0.26-1.664*t);
		return chop*swell+size*(r+0.28*r*r);
	}

	public static Var surface(Var p,Var t,Var swell)=>Level(p.x.R,p.y.R,t.R,swell.R);

	public static readonly double[] ROUGH={0.95,1.05,0.75,2.2,0.55};

	// How rough the sea is at a place: calm between the islands, full waves from 80 m off the coast.
	public static Var shelter(Var world,Var p,Var weather,Var isles)
	{
		Var open=1.0;
		foreach(Var id in Iter(isles)){
			Var a=world.islands[id];
			open=minf(open,smoothstep(a.r+12,a.r+80,p.distance_to(a.p)));
		}
		return (0.2+0.76*open)*ROUGH[System.Math.Clamp((int)L(weather),0,4)];
	}

	// A sudden change of speed dv (m/s, world) at height h above the centre of mass makes the hull roll and pitch.
	public Var jolt(Var dv,Var yaw,Var h)
	{
		Var d=dv.rotated(-yaw);
		vertical+=Vec3(clampf(d.x*h/(spec.width_*spec.width_*0.2),-0.34,0.34),clampf(d.y*h/(spec.length_*spec.length_*0.098),-0.14,0.14),0.0);
		return default;
	}

	// Blow against something that does not move. Returns the speed at which the hull hit it.
	public Var rebound(Var s,Var point,Var normal,Var bounce,Var grip)
	{
		Var r=point-s.p;
		Var v=point_velocity(vel,omega,r);
		Var into=-v.dot(normal);
		if(into<=0.0)return 0.0;
		Var tangent=Vec2(-normal.y,normal.x);
		Var c=r.cross(normal);
		Var e=r.cross(tangent);
		// Resting against the shore must not bounce.
		Var j=(into>0.4?1.0+bounce:((Var)1.0))*into/(1.0/mass+c*c/inertia.z);
		Var k=clampf(-v.dot(tangent)/(1.0/mass+e*e/inertia.z),-grip*j,grip*j);
		Var blow=normal*j+tangent*k;
		vel+=blow/mass;
		omega+=r.cross(blow)/inertia.z;
		if(into>0.4)jolt(blow/mass,s.yaw,-draft*0.6);
		return into;
	}

	public static Var source(Var flow)
	{
		return tofloat((flow.length_squared()>0.000001?SimBook.heading(-flow):((Var)0.0)));
	}

	public static Var point_velocity(Var v,Var w,Var r)
	{
		w=tofloat(w);
		return v+Vec2(-r.y,r.x)*w;
	}

	public static Var polar_force(Var d,Var a,Var sail)
	{
		a=tofloat(a);
		// alpha = atan2(flow.normal, flow.chord). sin(alpha) is signed on both faces.
		Var n=Vec2(cos(a),-sin(a));
		Var t=d.dot(n);
		Var separation=t*t;
		Var cd=lerpf(sail.cd,sail.stall,separation);
		Var lift=(n-d*t)*t*sail.cl*(1.0-0.51*separation);
		return d*cd+lift;
	}

	public Var prepare(Var s,Var d)
	{
		Var cargo=SimBook.count(d.hold_)*28.0;
		mass=spec.mass+cargo+water+spec.mass*d.parts[1]*0.035;
		draft=spec.draft*mass/spec.mass;
		cg=Vec2(0.0,spec.length_*(cargo*0.08-water*0.05)/mass);
		inertia=Vec3(spec.width_*spec.width_*0.20,spec.length_*spec.length_*0.098,spec.length_*spec.length_*0.091)*mass;
		if(last_hp>0&&d.hp<last_hp){
			Var ratio=tofloat(last_hp-d.hp)/SimBook.max_hp(d);
			Var j=posmod(toint(elapsed*13),4);
			damage[j]=minf(0.92,damage[j]+ratio*1.6);
			broken=minf(0.83,broken+ratio*0.75);
		}
		else if(last_hp>0&&d.hp>last_hp){
			for(long _j2=0,_j2e=4;_j2<_j2e;_j2++){
				Var j2=_j2;
				damage[j2]=maxf(0.0,damage[j2]-0.34);
			}
			broken=maxf(0.0,broken-0.32);
			water*=0.4;
		}
		last_hp=d.hp;
		if(d.hp<SimBook.max_hp(d)*0.46)water=minf(spec.mass*0.22,water+spec.mass*0.0012*STEP);
		if(T(s.line_)&&moor==Vector2.ZERO){
			moor=s.p;
			moor_yaw=s.yaw;
		}
		else if(!T(s.line_))moor=Vector2.ZERO;
		return default;
	}

	public Var field(Var world,Var p,Var t,Var heading,Var weather)
	{
		t=tofloat(t);heading=tofloat(heading);weather=toint(weather);
		depth=maxf(0.0,-world.floor_y(p));
		Var stream=SimBook.fwd(heading);
		Var strength=A(8.9,10.0,6.1,14.4,4.2)[weather];
		Var shade=0.0;
		Var exposure=1.0;
		if(p.distance_squared_to(last_scan)>1600){
			last_scan=p;
			neighbours=world.near_islands(p,410);
		}
		foreach(Var id in Iter(neighbours)){
			Var island=world.islands[id];
			Var diff=p-island.p;
			Var along=diff.dot(stream);
			Var across=absf(diff.cross(stream));
			Var r=island.r;
			shade=maxf(shade,smoothstep(0.0,r,along)*(1.0-smoothstep(r,r+125,along))*(1.0-smoothstep(r*0.4,r*1.35,across)));
			exposure=minf(exposure,smoothstep(r+12,r+80,diff.length()));
		}
		Var gust=sin(p.dot(Vec2(0.021,0.008))-t*0.43);
		Var slow=sin(t*0.046+p.y*0.004-p.x*0.003);
		Var lull=smoothstep(0.86,1.0,slow)*smoothstep(0.3,1.0,-gust);
		air=stream.rotated(0.11*slow+0.047*gust)*strength*(1.0+0.17*gust)*(1.0-shade*0.58)*(1.0-lull*0.92);
		current=Vec2(0.23*cos(t*0.014+p.y*0.002),0.17*sin(t*0.018+p.x*0.002))*exposure;
		swell=lerpf(swell,(0.2+0.76*exposure)*ROUGH[System.Math.Clamp((int)L(weather),0,4)],0.015);
		return default;
	}

	public Var set_area(Var level)=>set_area(level,((Var)4));
	public Var set_area(Var level,Var which)
	{
		level=toint(level);which=toint(which);
		last_sail=level;
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			if(which==4||j==which)orders[j]=A(0.0,0.30,0.63,1.0)[maxi(0,level)];
		}
		return default;
	}

	public Var maneuver(Var cmd,Var yaw)
	{
		cmd=toint(cmd);yaw=tofloat(yaw);
		task=cmd;
		phase=0;
		task_time=0.0;
		side=signf(wrapf(yaw-source(air-current),-PI,PI));
		if(side==0)side=1.0;
		auto=true;
		return default;
	}

	public Var crew(Var s,Var d,Var dt)
	{
		dt=tofloat(dt);
		Var a=apparent.rotated(-s.yaw);
		Var beta=(a.length_squared()>0.0001?atan2(a.x,a.y):((Var)0.0));
		Var true_angle=wrapf(s.yaw-source(air-current),-PI,PI);
		Var sign_wind=(beta>=0?((Var)1.0):((Var)(-1.0)));
		Var capacity=(1.0+0.18*d.hands.size()+0.16*toint(In(0,d.hands)))/(1.0+0.35*load);
		manual=maxf(0.0,manual-dt);
		task_time+=dt;
		if(In(task,A(1,2))){
			Var crossing=(task==1?absf(true_angle):PI-absf(true_angle));
			if(phase==0&&crossing<1.10)phase=1;
			if(phase==1&&true_angle*side<0&&crossing<1.38)phase=2;
			if(phase==2&&crossing>0.85)task=0;
			if(task_time>42||(task_time>5&&s.speed<0.24&&phase==0)){
				task=(task==1?((Var)4):((Var)0));
				task_time=0;
			}
		}
		if(task==4&&task_time>6)task=0;
		Var total=0.0;
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var g=spec.sails[j];
			desired[j]=orders[j];
			if(g.area_==0){
				desired[j]=0.0;
				area[j]=0.0;
				orders[j]=0.0;
				continue;
			}
			Var active=group==4||group==j;
			if(trim_input!=0&&T(active)){
				manual=3.0;
				wanted[j]+=trim_input*dt*0.85;
			}
			else if(T(auto)&&(manual<=0||!T(active))){
				Var ideal=clampf(absf(beta)-0.37,g.lo,PI/2);
				if(absf(beta)>1.95)ideal=PI/2;
				if(absf(beta)<0.001)ideal=(T(g.square_)?PI/2:((Var)0.0));
				// Platt vor dem Laken bleibt der Baum auf seiner Seite (bis 22° „vor dem Laken“), sonst schlägt er hin und her.
				Var boom=(!T(g.square_)&&absf(beta)>2.75&&absf(trim[j])>0.3&&task==0?signf(trim[j]):sign_wind);
				wanted[j]=(T(g.square_)?(sign_wind>0?ideal:PI-ideal):boom*minf(g.hi,ideal));
				if(task==1){
					if(j==2)desired[j]*=0.02;
					if(phase==0&&j==0)desired[j]*=0.15;
					if(phase==1&&j==3)desired[j]=0.0;
					if(phase==1&&j==0)desired[j]=(absf(true_angle)>0.22?((Var)0.18):((Var)1.0));
					if(phase==2&&absf(true_angle)<0.48){
						if(j==0)wanted[j]=(side>0?g.lo:PI-g.lo);
						if(j==3)desired[j]=0.0;
					}
					if(j==1&&phase==1)desired[j]=0.08;
					if(j==1&&phase==1)wanted[j]=(side>0?PI-g.lo:g.lo);
					if(j==0&&phase==1)wanted[j]=(side>0?g.lo:PI-g.lo);
					if(j==3&&phase==0)wanted[j]=side*0.42;
				}
				if(task==2&&phase==1)wanted[j]=(T(g.square_)?PI/2:((Var)0.0));
				if(In(task,A(3,4))){
					if(j==0||(j==1&&spec.kind<2))wanted[j]=(side>0?PI-g.lo:g.lo);
					if(j==2)desired[j]=0.0;
					if(j==3)desired[j]=0.28;
					// Gaffelschoner: Großsegel ganz auffieren, es killt und treibt kaum noch.
					if(j==1&&spec.kind==2&&task==3)wanted[j]=-side*g.hi;
				}
			}
			wanted[j]=(T(g.square_)?clampf(wanted[j],g.lo,g.hi):clampf(wanted[j],-g.hi,g.hi));
			if(absf(area[j]-desired[j])>0.001||absf(trim[j]-wanted[j])>0.015)total+=1.0;
		}
		workload=total;
		for(long _j2=0,_j2e=4;_j2<_j2e;_j2++){
			Var j2=_j2;
			Var g2=spec.sails[j2];
			if(g2.area_==0)continue;
			Var work=dt*capacity*(1.0-damage[j2]*0.52)/((0.7+sqrt(g2.area_)*0.045)*maxf(1.0,total/2.1));
			area[j2]=move_toward(area[j2],desired[j2],work*0.65);
			trim[j2]=move_toward(trim[j2],wanted[j2],work*1.48);
		}
		return default;
	}

	public Var apply(Var force,Var r,Var h,Var kind)
	{
		h=tofloat(h);kind=toint(kind);
		net_force+=force;
		moment+=r.cross(force);
		heeling+=force*h;
		if(T(show_forces))arrows.append(A(r,force,h,kind));
		return default;
	}

	public Var wind_forces(Var s,Var d,Var dt)
	{
		dt=tofloat(dt);
		Var peak=0.0;
		Var a=apparent.rotated(-s.yaw);
		Var n=a.normalized();
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var g=spec.sails[j];
			if(g.area_==0)continue;
			Var arm=Vec2(0,g.z)-cg;
			Var flow=point_velocity(a,-omega,arm)-Vec2(vertical.x,vertical.y)*g.height_;
			Var speed2=flow.length_squared();
			Var cover=0.0;
			for(long _k=0,_ke=4;_k<_ke;_k++){
				Var k=_k;
				if(j==k||area[k]<=0)continue;
				Var other=spec.sails[k];
				Var dz=g.z-other.z;
				Var width=sqrt(other.area_)*0.8;
				cover=maxf(cover,area[k]*smoothstep(0.0,2.0,dz*n.y)*(1.0-smoothstep(0.0,width+0.01,absf(dz*n.x))));
			}
			shadow[j]=lerpf(shadow[j],cover,dt*2.7);
			Var unit=flow.normalized();
			Var t=unit.dot(Vec2(cos(trim[j]),-sin(trim[j])));
			Var fill=(T(g.square_)?((Var)1.0):smoothstep(0.065,0.34,t*signf(trim[j])));
			Var q=0.6125*speed2*(1.0-0.64*shadow[j]);
			pressure[j]=lerpf(pressure[j],clampf(t*q/13.0,-1.0,1.0)*fill,dt*5.0);
			Var factor=area[j]*(1.0-damage[j])*fill*(1.0+d.parts[0]*0.09+0.04*d.skills[1]);
			Var force=polar_force(unit,trim[j],g)*q*g.area_*factor;
			apply(force,arm,g.height_,0);
			Var stress=force.length()/(g.area_*122.0);
			peak=maxf(peak,stress);
			if(stress>1.3)damage[j]=minf(0.85,damage[j]+(stress-1.3)*dt*0.014);
		}
		load=peak;
		apply(a*a.length()*spec.width_*0.41,Vector2.ZERO,0.75,0);
		// Backstehende Segel ziehen nach Luv. Das Schiff soll sich trotzdem immer vom Wind weg neigen.
		// Nur der langsame Anteil wird umgekehrt, damit die Segel das Rollen weiter dämpfen.
		double push=heeling.x.R,lee=System.Math.Clamp(n.x.R*6.0,-1.0,1.0)*System.Math.Abs(push);
		lean+=(lee-push-lean)*System.Math.Min(1.0,dt.R*0.9);
		heeling+=Vec2(lean,0.0);
		return default;
	}

	public Var hydro(Var s,Var dt)
	{
		dt=tofloat(dt);
		Var flow=((vel-current)).rotated(-s.yaw);
		Var k=spec.drag*(1.0+water/mass);
		Var fn_=absf(flow.y)/sqrt(G*spec.length_);
		// Bei voller Fahrt auf freier See gleitet das Boot im entspannten Abenteuer früher.
		if(T(easy_cruise))fn_*=0.73;
		// Wellenwiderstand: flacher Anstieg bis Fn 0,35, ab Rumpfgeschwindigkeit (Fn ≈ 0,4) steile Wand.
		Var drag=-flow.y*(k*(0.39+absf(flow.y)*(1.0+pow(fn_/0.55,4)+pow(fn_/0.4,8)))+mass*0.018);
		Var side_force=-flow.x*mass*(0.38+0.71*absf(flow.x));
		Var pivot=Vec2(0,-spec.length_*0.04);
		Var keel=-(point_velocity(flow,omega,pivot).x)*mass*absf(flow.y)*0.37;
		apply(Vec2(keel,0),pivot,-draft,1);
		apply(Vec2(side_force,drag),Vector2.ZERO,-draft*0.52,1);
		moment-=inertia.z*omega*(0.049+absf(omega)*0.23+absf(flow.y)*0.015);
		Var arm=Vec2(0,spec.length_*0.446)-cg;
		Var inflow=-point_velocity(flow,omega,arm);
		Var direction=inflow.normalized();
		Var norm=Vec2(cos(rudder),-sin(rudder));
		Var t=direction.dot(norm);
		Var wet=clampf(1.0-(height-pitch*arm.y)/draft,0.0,1.0);
		Var lift=(norm-direction*t)*t*4.3/(1.0+8.0*pow(t,4));
		Var resistance=direction*(0.018+0.67*t*t);
		apply((lift+resistance)*512.5*spec.rudder*inflow.length_squared()*wet*(1.0-broken),arm,-draft*0.6,2);
		_float(s,dt);
		return default;
	}

	// Six points of the waterplane carry the hull. In balance they displace its mass; each one is damped against the
	// moving water. The slope of the wave pushes the hull downhill, more so at the end that lies on the steeper part.
	void _float(Var s,Var step)
	{
		double dt=step.R,m=mass.R,deep=draft.R,w=spec.width_.R,l=spec.length_.R,yaw=s.yaw.R,x=s.p.x.R,z=s.p.y.R;
		double c=System.Math.Cos(yaw),n=System.Math.Sin(yaw),t=elapsed.R,rough=swell.R;
		double h=height.R,ro=roll.R,pi=pitch.R,vx=vertical.x.R,vy=vertical.y.R,vz=vertical.z.R;
		double lift=-G*m,hit=0,bow=0,close=0;
		double tx=heeling.x.R+G*ballast.x.R,ty=heeling.y.R+G*ballast.y.R;
		// Water in the hull runs to the lower side.
		double wet=water.R;
		if(wet>0)tx+=G*wet*w*0.3*System.Math.Clamp(ro*5.0,-1.0,1.0);
		double fore=0,aft=0,port=0,star=0,slope_fore=0,slope_aft=0;
		for(int i=0;i<6;i++){
			double rx=(i<3?-0.31:0.31)*w,rz=(i%3-1)*0.34*l;
			double level=Level(x+rx*c-rz*n,z+rx*n+rz*c,t,rough);
			double climb=floating?System.Math.Clamp((level-sea[i])/dt,-4.0,4.0):0.0;
			sea[i]=level;
			double under=deep+level-h+ro*rx+pi*rz;
			double rate=vz-vx*rx-vy*rz-climb;
			double push=System.Math.Max(0.0,G*m/6.0*System.Math.Clamp(under/deep,0.0,2.2)-rate*m*0.64);
			lift+=push;
			tx-=rx*push;
			ty-=rz*push;
			hit=System.Math.Max(hit,System.Math.Abs(rate));
			if(i<3)port+=level;else star+=level;
			double side=i<3?-level:level;
			if(i%3==0){fore+=level;slope_fore+=side;bow+=under*0.5;close-=rate*0.5;}
			if(i%3==2){aft+=level;slope_aft+=side;}
		}
		floating=true;
		slam=0.0;
		if(bow<deep*0.5)bow_out=true;
		else if(bow_out&&bow>deep*1.15){
			bow_out=false;
			if(close>1.0){
				slam=close;
				vel*=1.0-System.Math.Min(0.07,close*0.02);
			}
		}
		if(rough>0){
			double slide=-m*G*0.42,ax=(star-port)/(3.0*0.62*w),az=(aft-fore)/(2.0*0.68*l);
			apply(Vec2(slide*ax,slide*az),Vector2.ZERO,0.0,1);
			moment+=slide*(slope_fore-slope_aft)/(0.62*w)*0.34*l/3.0;
		}
		wave_hit=hit;
		vx+=(tx/inertia.x.R-vx*0.8)*dt;
		vy+=ty/inertia.y.R*dt;
		vz+=lift/m*dt;
		vertical=Vec3(vx,vy,vz);
		roll=System.Math.Clamp(ro+vx*dt,-0.69,0.69);
		pitch=System.Math.Clamp(pi+vy*dt,-0.42,0.42);
		height=h+vz*dt;
	}

	public Var start_winch(Var s)
	{
		if(s.winch!=0)return default;
		if(T(s.anchor))s.winch=-1.0;
		else{
			s.winch=1.0;
			anchor_depth=depth;
			line_length=0.0;
			secure=0.0;
			slipping=false;
			bottom=s.p+SimBook.fwd(s.yaw)*spec.length_*0.42;
		}
		return default;
	}

	public Var tether(Var s,Var d,Var dt)
	{
		dt=tofloat(dt);
		Var bow=Vec2(0,-spec.length_*0.42)-cg;
		Var offset=bow.rotated(s.yaw);
		Var eye=s.p+offset;
		Var rate=dt*(In(1,d.hands)?((Var)4.7):((Var)3.2));
		tension=0.0;
		dragging=false;
		if(T(s.line_)){
			Var spring=(moor-s.p)*5.5-vel*4.6;
			apply(spring.rotated(-s.yaw)*mass,Vector2.ZERO,0.0,3);
			moment+=inertia.z*(angle_difference(s.yaw,moor_yaw)*5.0-omega*4.0);
			return default;
		}
		if(T(s.anchor)&&anchor_depth==0){
			// Schiff liegt schon vor Anker (Spawn, Spielstand): Leinenzustand nachtragen, bevor die Winde läuft.
			anchor_depth=maxf(depth,0.5);
			bottom=eye;
			line_length=minf(spec.rode,anchor_depth+0.24);
		}
		if(s.winch>0){
			line_length=minf(spec.rode,line_length+rate);
			if(line_length>=anchor_depth){
				s.anchor=true;
				s.winch=0.0;
				line_length=minf(spec.rode,anchor_depth+0.38);
			}
			else if(line_length>=spec.rode)s.winch=-1.0;
		}
		if(s.winch<0){
			line_length=maxf(0.0,line_length-rate);
			if(line_length<anchor_depth)s.anchor=false;
			if(line_length<=0)s.winch=0.0;
		}
		if(!T(s.anchor)){
			secure=0.0;
			return default;
		}
		Var delta=bottom-eye;
		Var dir=delta.normalized();
		Var slack=sqrt(maxf(0.0,line_length*line_length-anchor_depth*anchor_depth));
		Var stretch=delta.length()-slack;
		// Haltekraft geschätzt: 2,7 g × Masse. Ein ausgebrochener Anker gleitet mit 65 % davon,
		// bis der Zug unter die Hälfte fällt und er wieder eingräbt.
		Var limit=mass*2.7*(T(slipping)?((Var)0.65):((Var)1.0));
		if(stretch>0){
			Var speed=point_velocity(vel,omega,offset).dot(dir);
			Var pull=maxf(0.0,mass*(stretch*3.4-speed*3.1));
			tension=minf(limit,pull);
			dragging=pull>limit;
			if(T(dragging)){
				slipping=true;
				bottom-=dir*minf(1.4*dt,(pull-limit)/(mass*3.4));
			}
			else if(pull<mass*1.35)slipping=false;
			apply(((dir*tension)).rotated(-s.yaw),bow,0.6,3);
		}
		else {slipping=false;}
		secure=(!T(dragging)&&vel.length()<0.23&&s.winch==0?secure+dt:((Var)0.0));
		return default;
	}

	public Var step(Var s,Var d,Var dt,Var t)
	{
		dt=tofloat(dt);t=tofloat(t);
		elapsed=t;
		prepare(s,d);
		apparent=air-vel;
		net_force=Vector2.ZERO;
		moment=0.0;
		heeling=Vector2.ZERO;
		arrows.clear();
		rudder=move_toward(rudder,order*(1.0-broken*0.52),dt*(T(comfort)?((Var)3.9):(T(steering_help)?((Var)1.68):((Var)0.93)))*(1.0-broken*0.7));
		s.steer_=rudder/0.61;
		if(last_sail!=s.sail_)set_area(s.sail_);
		crew(s,d,dt);
		wind_forces(s,d,dt);
		if(T(comfort)&&s.sail_>0){
			// Back the helm with oars when leaving a berth in a crosswind.
			Var aid=1.0-smoothstep(1.2,3.8,vel.length());
			Var counter=Vec2(-net_force.x*0.87,-maxf(0.0,net_force.y)*0.76);
			apply(counter*aid,Vector2.ZERO,0.0,4);
		}
		hydro(s,dt);
		if(T(comfort)){
			// Crew backs the turn with sweeps at low speed. Larger hulls turn more slowly.
			Var forward=((vel-current)).dot(SimBook.fwd(s.yaw));
			// The crew rows into a headwind and counters sideways drift at the helm.
			Var cruise=(T(easy_cruise)?((Var)6.15):maxf(0.0,s.sail_)*1.48);
			if(s.sail_>0&&forward<cruise&&!T(braking)){
				Var thrust=mass*minf(1.48,(cruise-forward)*0.88);
				apply(Vec2(0,-thrust),Vector2.ZERO,0.0,4);
			}
			if(T(tailwind)&&forward<8.0&&!T(braking))apply(Vec2(0,-mass*minf(2.15,(8.0-forward)*1.25)),Vector2.ZERO,0.0,4);
			Var leeway=vel.rotated(-s.yaw).x;
			apply(Vec2(-mass*leeway*2.7,0.0),Vector2.ZERO,0.0,4);
			if(T(braking))apply(Vec2(0,mass*minf(5.0,maxf(0.0,s.speed)*4.0)),Vector2.ZERO,0.0,4);
			if(T(rowing)){
				// Short strokes instead of a velocity override. The sweeps lose bite at high speed.
				Var stroke=0.72+0.28*sin(5.2*t);
				Var push=0.89*stroke*(1.0-smoothstep(3.0,6.5,forward))*sqrt(7.6/spec.length_);
				apply(Vec2(0,-mass*push),Vector2.ZERO,0.0,4);
			}
			Var drive=smoothstep(0.04,1.1,absf(forward));
			Var helm=clampf(rudder/0.61,-1.0,1.0);
			// Sweeps can pivot away from the beach, even when the wind has stopped the hull.
			Var target=helm*lerpf(0.72,0.93,drive)*pow(7.6/spec.length_,0.28);
			// A/D turn the bow in the same direction even when backing up.
			moment=moment*0.09+inertia.z*(target-omega)*lerpf(6.0,10.0,1.0-absf(helm))*(1.0-broken*0.52);
		}
		else if(T(steering_help)){
			// Crew backs the turn with sweeps at low speed. Larger hulls turn more slowly.
			Var forward2=((vel-current)).dot(SimBook.fwd(s.yaw));
			if(s.sail_>0&&forward2<1.15){
				// Short rowing assist when starting or crossing the wind. No thrust with furled sails.
				Var thrust2=mass*0.32*(1.0-smoothstep(0.15,1.15,forward2))*clampf(area.max()*3.0,0.0,1.0);
				apply(Vec2(0,-thrust2),Vector2.ZERO,0.0,4);
			}
			if(T(rowing)){
				// Short strokes instead of a velocity override. The sweeps lose bite at high speed.
				Var stroke2=0.72+0.28*sin(5.2*t);
				Var push2=0.89*stroke2*(1.0-smoothstep(3.0,6.5,forward2))*sqrt(7.6/spec.length_);
				apply(Vec2(0,-mass*push2),Vector2.ZERO,0.0,4);
			}
			Var drive2=smoothstep(0.04,1.1,absf(forward2));
			Var helm2=clampf(rudder/0.61,-1.0,1.0);
			// Sweeps can pivot away from the beach, even when the wind has stopped the hull.
			Var direction=(s.sail_==(-1)||forward2<(-0.52)?((Var)(-1.0)):((Var)1.0));
			Var target2=helm2*direction*lerpf(0.36,0.56,drive2)*sqrt(7.6/spec.length_);
			moment+=inertia.z*(target2-omega)*lerpf(1.23,2.4,1.0-absf(helm2))*(1.0-broken);
		}
		tether(s,d,dt);
		if(s.sail_==(-1)&&!T(s.anchor)&&!T(s.line_)&&s.winch==0){
			// Virtual crew sweeps astern, including on a becalmed lee shore.
			apply(Vec2(0,mass*(T(comfort)&&s.speed>(-1.65)?((Var)1.12):((Var)0.33))),Vector2.ZERO,0.0,4);
		}
		vel+=(net_force.rotated(s.yaw)/mass)*dt+impulse;
		impulse=Vector2.ZERO;
		omega+=moment/inertia.z*dt;
		s.yaw=wrapf(s.yaw+omega*dt,-PI,PI);
		s.p+=vel*dt;
		s.speed=vel.dot(SimBook.fwd(s.yaw));
		way=((vel-current)).length();
		return default;
	}

	public Var snapshot()
	{
		return D("rowing",rowing,"vel",vel,"omega",omega,"roll",roll,"pitch",pitch,"height",height,"air",air,"current",current,"depth",depth,"trim",trim.duplicate(),"area",area.duplicate(),"pressure",pressure.duplicate(),"orders",orders.duplicate(),"wanted",wanted.duplicate(),"damage",damage.duplicate(),"load",load,"rudder",rudder,"order",order,"auto",auto,"group",group,"task",task,"phase",phase,"line_length",line_length,"tension",tension,"dragging",dragging,"secure",secure,"broken",broken,"water",water,"swell",swell,"wave_hit",wave_hit,"hold",hold,"workload",workload,"bottom",bottom);
	}
}
}
