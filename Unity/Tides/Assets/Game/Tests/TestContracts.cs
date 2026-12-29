#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestContracts : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var bad=A();
	public Var checks=0;

	public TestContracts()
	{
	}
	public static TestContracts New()=>new TestContracts();

	public Var check(Var ok,Var msg)
	{
		checks+=1;
		if(!T(ok)){
			bad.append(msg);
			print("FAIL ",msg);
		}
		return default;
	}

	public override Var _initialize()
	{
		foreach(Var key in Iter(A(1877,7613,153))){
			Var sea=(Var)SimSea.New(key);
			Var u=sea.join(1,"contracts","Mara",A(1,1,4,0,0,1,0,2));
			Var w=sea.world;
			Var d=u.d;
			Var s=sea.fleet[1];
			sea.command(1,"launch_help");
			sea.command(1,"abandon");
			for(long _i=0,_ie=7;_i<_ie;_i++){
				Var i=_i;
				sea.command(1,"accept",i);
				Var net=D("d",d,"world",w,"view",NetWire.local_state(sea,u),"info",sea.manifest(u));
				Var goal=UiNavigation.mission(net);
				check(!T(goal.is_empty()),((Var)("guide %d"))%i);
				if(i==1)check(goal.id==w.nearest_port(w.islands[0].p,0),"first courier");
				if(i==2)check(In(w.patrol_kind(goal.id),A(1,6))&&!T(w.safe(goal.p)),"pirate area");
				if(i==5)check(w.colossus(goal.id),"reachable boss");
				if(i==6){
					Var resource=d.quest.item_;
					{Var t1_=d.bag;t1_[resource]=2;}
					{Var t2_=d.hold_;t2_[resource]=1;}
					check(!T(UiNavigation.can_deliver(net)),"incomplete materials");
					sea.command(1,"deliver");
					check(d.bag[resource]==2&&d.hold_[resource]==1,"atomic delivery");
					{Var t3_=d.hold_;t3_[resource]=2;}
					check(UiNavigation.can_deliver(net),"ready materials");
					sea.command(1,"deliver");
					check(T(d.quest.is_empty())&&d.bag[resource]==0&&d.hold_[resource]==0,"combined materials");
				}
				else {sea.command(1,"abandon");}
			}
			for(long _far=0,_fare=3;_far<_fare;_far++){
				Var far=_far;
				d.done=(T(far)?((Var)4):((Var)1));
				sea.spawn_boat(u,0);
				u.p=w.spawn(0);
				if(T(u.deck))sea.leave_deck(u);
				sea.command(1,"abandon");
				sea.command(1,"accept",1);
				if(T(far)){{Var t4_=d.quest;t4_.target_=sea.destination(w.islands[0].p,true,0,far);}}
				sea.board(u,1,true);
				Var started=sea.age;
				Var pilot=(Var)SimPilot.New();
				Var goal2=UiNavigation.marker(w,d.quest,u.p);
				pilot.start(w,s,goal2);
				sea.next_weather=99999.0;
				sea.next_event=99999.0;
				u.safe_until=99999.0;
				Var old=s.p;
				for(long _i2=0,_i2e=36000;_i2<_i2e;_i2++){
					Var i2=_i2;
					Var view=D("p",s.p,"rig",D("omega",s.body.omega),"winch",s.winch,"yaw",s.yaw,"sail",s.sail_,"line",s.line_,"anchor",s.anchor,"speed",s.speed);
					Var dir=pilot.input(w,view,0,1.0/60);
					if(!T(pilot.active_)){
						sea.command(1,"anchor");
						break;
					}
					sea.set_input(1,dir,0.0,SimSea.COMFORT);
					sea.steer(s,1.0/60);
					sea._walk(u,1.0/60);
					sea.age+=1.0/60;
				}
				sea.discover(u);
				print("Courier ",key," ",old," -> ",goal2.p," stopped ",s.p," time ",sea.age-started," ",pilot.reason);
				check(d.quest.now==1&&w.port_at(u.p)==goal2.id,((Var)("courier %d"))%key);
			}
		}
		print("CONTRACTS ",checks," checks, failures ",bad.size());
		quit(toint(!T(bad.is_empty())));
		return default;
	}
}
}
