#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestDepartures : SceneTree
{
	public Var bad=0;
	public Var count=0;

	public TestDepartures()
	{
	}
	public static TestDepartures New()=>new TestDepartures();

	public override Var _initialize()
	{
		Var sea=(Var)SimSea.New(1877);
		Var u=sea.join(1,"qa-depart","Mara",A(1,1,4,0,0,1,0,2));
		Var w=sea.world;
		sea.command(1,"launch_help");
		Var s=sea.fleet[1];
		for(long _h=0,_he=6;_h<_he;_h++){
			Var h=_h;
			{Var t1_=u.d;t1_.hull_=h;}
			for(long _k=0,_ke=12;_k<_ke;_k++){
				Var k=_k;
				if(T(u.deck))sea.leave_deck(u);
				sea.spawn_boat(u,0);
				sea.board(u,1,true);
				Var p=(Var)SimPilot.New();
				Var goal=UiNavigation.target(Vector2.UP.rotated(k*TAU/12.0)*149.0,"Tonne");
				p.start(w,s,goal);
				sea.wind=1.3*h;
				Var start=sea.age;
				s.last_bump=-99.0;
				for(long _i=0,_ie=4800;_i<_ie;_i++){
					Var i=_i;
					Var view=D("p",s.p,"rig",D("omega",s.body.omega),"winch",s.winch,"yaw",s.yaw,"sail",s.sail_,"line",s.line_,"anchor",s.anchor,"speed",s.speed);
					Var dir=p.input(w,view,h,1.0/30);
					if(!T(p.active_))break;
					sea.set_input(1,dir,0.0,SimSea.COMFORT);
					sea.steer(s,1.0/30);
					sea.age+=1.0/30;
				}
				count+=1;
				if(s.p.distance_to(goal.p)>21.0||T(p.active_)||s.last_bump>=start){
					bad+=1;
					print("FAIL h ",h," dir ",k*30," goal ",goal.p," stopped ",s.p," time ",snappedf(sea.age-start,0.1)," bump ",snappedf(s.last_bump-start,0.1)," ",p.reason);
				}
			}
		}
		print("DEPARTURES ",count," routes, failures ",bad);
		quit(toint(bad>0));
		return default;
	}
}
}
