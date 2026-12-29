#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestEasy : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var u;
	public Var s;
	public Var fails=0;

	public TestEasy()
	{
	}
	public static TestEasy New()=>new TestEasy();

	public Var check(Var ok,Var msg)
	{
		if(!T(ok)){
			fails+=1;
			print("FAIL ",msg," ",s.p," speed ",s.speed," hull ",u.d.hull_);
		}
		return default;
	}

	public Var tick()=>tick(Vector2.ZERO,((Var)SimSea.COMFORT));
	public Var tick(Var dir)=>tick(dir,((Var)SimSea.COMFORT));
	public Var tick(Var dir,Var mask)
	{
		sea.set_input(1,dir,0.0,mask);
		sea.update(1.0/60);
		sea.notices.clear();
		sea.pulses.clear();
		return default;
	}

	public Var route(Var goal)
	{
		Var pilot=(Var)SimPilot.New();
		pilot.start(sea.world,s,goal);
		Var frame=0;
		for(long _i=0,_ie=9000;_i<_ie;_i++){
			Var i=_i;
			frame=i;
			Var view=D("p",s.p,"rig",D("omega",s.body.omega),"winch",s.winch,"yaw",s.yaw,"sail",s.sail_,"line",s.line_,"anchor",s.anchor,"speed",s.speed);
			Var dir=pilot.input(sea.world,view,u.d.hull_,1.0/60);
			if(!T(pilot.active_)){
				sea.command(1,"anchor");
				break;
			}
			tick(dir);
		}
		for(long _j=0,_je=340;_j<_je;_j++){
			Var j=_j;
			tick();
		}
		print("Route ",goal.title_," ",frame/60.0," s ",s.p," dist ",s.p.distance_to(goal.p)," ",pilot.reason);
		check(T(s.anchor)&&!T(pilot.active_)&&T(pilot.reason.begins_with("Ziel")),"arrival");
		return default;
	}

	public Var setup(Var hull)
	{
		sea=(Var)SimSea.New(1877);
		sea.next_weather=1e9;
		u=sea.join(1,"qa-pilot","Mara",A(1,1,4,0,0,1,0,2));
		{Var t1_=u.d;t1_.hull_=hull;}
		s=sea.fleet[1];
		sea.command(1,"launch_help");
		check(!T(sea.unfinished(1)),"starter");
		sea.command(1,"helm");
		check(u.helm_,"helm");
		return default;
	}

	public override Var _initialize()
	{
		foreach(Var h in Iter(A(0,2,5))){
			setup(h);
			sea.wind=(h!=2?PI:((Var)0.0));
			sea.target_wind=sea.wind;
			for(long _i=0,_ie=90;_i<_ie;_i++){
				Var i=_i;
				tick();
			}
			route(UiNavigation.marker(sea.world,u.d.quest,s.p));
			check(s.p.distance_to(sea.world.islands[1].p)<sea.world.islands[1].r+28.0,"island");
			if(h==0){
				sea.command(1,"land");
				Var chest=sea.world.islands[1].cache;
				for(long _i2=0,_i2e=1000;_i2<_i2e;_i2++){
					Var i2=_i2;
					if(u.p.distance_to(chest)<1.5)break;
					tick(u.p.direction_to(chest),SimSea.RUN);
				}
				sea.command(1,"interact");
				check(u.d.quest.now==1,"treasure");
				for(long _i3=0,_i3e=1100;_i3<_i3e;_i3++){
					Var i3=_i3;
					if(sea.near_ship(u)==1)break;
					tick(u.p.direction_to(s.p),SimSea.RUN);
				}
				sea.command(1,"helm");
				check(u.helm_,"boarding");
			}
			route(UiNavigation.target(sea.world.dock(0),"Heimkehr"));
			check(sea.moored(u),"home");
			if(h==0){
				sea.command(1,"deliver");
				check(u.d.done==1,"payout");
			}
		}
		setup(0);
		for(long _i4=0,_i4e=450;_i4<_i4e;_i4++){
			Var i4=_i4;
			tick(Vector2.UP);
		}
		check(s.speed>2.0&&!T(s.anchor),"departure");
		for(long _i5=0,_i5e=90;_i5<_i5e;_i5++){
			Var i5=_i5;
			tick(Vector2.DOWN);
		}
		check(s.speed<0.7,"braking");
		for(long _i6=0,_i6e=70;_i6<_i6e;_i6++){
			Var i6=_i6;
			tick(Vector2.RIGHT);
		}
		for(long _i7=0,_i7e=40;_i7<_i7e;_i7++){
			Var i7=_i7;
			tick();
		}
		check(absf(s.body.omega)<0.05,"centering");
		print("EASY failures ",fails);
		quit(toint(fails>0));
		return default;
	}
}
}
