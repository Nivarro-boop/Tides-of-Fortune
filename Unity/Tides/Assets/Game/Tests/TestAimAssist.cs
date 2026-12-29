#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestAimAssist : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var errors=A();
	public Var checks=0;
	public Var sea;
	public Var u;
	public Var ship;

	public TestAimAssist()
	{
	}
	public static TestAimAssist New()=>new TestAimAssist();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var check(Var ok,Var label)
	{
		ok=tobool(ok);
		checks+=1;
		if(!T(ok)){
			errors.append(label);
			print("FAIL ",label);
		}
		return default;
	}

	public Var tick()=>tick(Vector2.ZERO,((Var)0.0),((Var)SimSea.COMFORT));
	public Var tick(Var dir)=>tick(dir,((Var)0.0),((Var)SimSea.COMFORT));
	public Var tick(Var dir,Var aim)=>tick(dir,aim,((Var)SimSea.COMFORT));
	public Var tick(Var dir,Var aim,Var flags)
	{
		sea.set_input(1,dir,aim,flags);
		sea.update(1.0/60);
		sea.notices.clear();
		sea.pulses.clear();
		return default;
	}

	public Var trial(Var h,Var angle,Var heading)
	{
		h=toint(h);angle=tofloat(angle);heading=tofloat(heading);
		Var label=((Var)("Rumpf %d / %d°"))%A(h,toint(rad_to_deg(angle)));
		sea=(Var)SimSea.New(1877);
		sea.relaxed=true;
		sea.next_weather=9999.0;
		u=sea.join(1,"qa-sight","Mara",A(1,1,4,0,0,1,0,2));
		{Var t1_=u.d;t1_.hull_=h;}
		{Var t2_=u.d;t2_.hp=SimBook.max_hp(u.d);}
		sea.command(1,"launch_help");
		ship=sea.fleet[1];
		ship.p=Vec2(170.0,-40.0);
		ship.yaw=heading;
		ship.anchor=false;
		sea.board(u,1,true);
		{Var t3_=ship.body;t3_.vel=SimBook.fwd(ship.yaw)*3.0;}
		ship.speed=3.0;
		ship.sail_=3;
		ship.body.set_area(3);
		Var to=ship.p+SimBook.fwd(ship.yaw+angle)*49.0;
		Var pilot=(Var)SimPilot.New();
		pilot.start(sea.world,ship,D("title","Ziel","p",to,"at_sea",true));
		pilot.line_up=true;
		Var start=sea.age;
		for(long _k=0,_ke=540;_k<_ke;_k++){
			Var k=_k;
			Var s=D("p",ship.p,"rig",D("omega",ship.body.omega),"winch",ship.winch,"yaw",ship.yaw,"sail",ship.sail_,"line",ship.line_,"anchor",ship.anchor,"speed",ship.speed);
			Var dir=pilot.input(sea.world,s,h,1.0/60);
			if(!T(pilot.active_)){
				sea.command(1,"anchor");
				break;
			}
			tick(dir);
		}
		Var elapsed=sea.age-start;
		for(long _k2=0,_k2e=220;_k2<_k2e;_k2++){
			Var k2=_k2;
			tick();
		}
		Var diff=absf(absf(angle_difference(ship.yaw,SimBook.heading(to-ship.p)))-PI/2.0);
		print(label,((Var)("   Ausrichtung %.1f s   Abweichung %.1f°"))%A(elapsed,rad_to_deg(diff)));
		check(!T(pilot.active_)&&diff<SimBook.GUN_ARC&&T(ship.anchor),label+" freie Schussbahn");
		check(T(sea.rounds.is_empty())&&T(u.helm_),label+" kein selbsttätiger Schuss");
		Var neutral=sea._spawn(2,ship.p+SimBook.fwd(ship.yaw-PI/2.0)*21.0,-1,1);
		Var only_trader=D(neutral.id,neutral);
		check(SimBook.broadside_target(sea.world,only_trader,ship.p,ship.yaw).is_empty(),label+" kein Autoziel für Händler");
		sea.mobs.erase(neutral.id);
		Var foe=sea._spawn(1,to,-1,2);
		foe.delay_=999.0;
		foe.stun=12.0;
		Var opposite=sea._spawn(1,ship.p+SimBook.fwd(ship.yaw)*15.0,-1,1);
		Var pick=SimBook.broadside_target(sea.world,sea.mobs,ship.p,ship.yaw);
		check(pick.get("p",Vector2.INF)==foe.p,label+" erreichbares Ziel hat Vorrang");
		sea.mobs.erase(opposite.id);
		sea.command(1,"battery");
		check(u.gun>0&&!T(u.helm_),label+" Geschütz bemannt");
		if(u.gun<=0)return default;
		Var camera=(Var)new Camera3D();
		root.add_child(camera);
		Var view=(Var)WorldCamera.New();
		view.setup(camera);
		view.easy_guns=true;
		view.step(0.016,NetWire.local_state(sea,u),NetWire.public_data(sea),sea.world);
		check(T(view.gunnery)&&view.lock_!=Vector2.INF,label+" Gegner beim Einstieg im Visier");
		Var health=foe.life;
		sea.set_input(1,Vector2.ZERO,view.yaw,SimSea.ATTACK,false,view.elevation);
		sea.update(1.0/60);
		check(!T(sea.rounds.is_empty()),label+" eigene Salve abgefeuert");
		for(long _k3=0,_k3e=150;_k3<_k3e;_k3++){
			Var k3=_k3;
			tick(Vector2.ZERO,view.yaw,0);
		}
		check(foe.life<health,label+" Treffer");
		camera.free();
		return default;
	}

	public Var run()
	{
		foreach(Var h in Iter(A(0,2,5))){
			foreach(Var angle in Iter(A(0.0,-0.23,0.48,2.99)))trial(h,angle,(h!=2?PI:((Var)0.0)));
		}
		print(((Var)("AIM ASSIST %s checks=%d errors=%s"))%A((T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL")),checks,str(errors)));
		quit(errors.size());
		return default;
	}
}
}
