#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestTurn : SceneTree
{
	public static Var B=>script(typeof(SimBook));

	public TestTurn()
	{
	}
	public static TestTurn New(){var o=new TestTurn();o._init();return o;}

	public Var _init()
	{
		foreach(Var kind in Iter(A(1,2,3,4))){
			Var r=(Var)SimSailing.New(3);
			Var d=SimBook.hero("Mara",A(1,1,4,0,0,1,0,2));
			d.hull_=3;
			Var target=deg_to_rad((kind==2?((Var)120.0):((Var)75.0)));
			Var s=D("p",Vector2.ZERO,"yaw",target,"speed",0.0,"sail",3,"anchor",false,"line",false,"winch",0.0,"steer",0.0);
			r.air=Vector2.DOWN*12*SimSailing.KN;
			for(long _i=0,_ie=6600;_i<_ie;_i++){
				Var i=_i;
				Var e=angle_difference(s.yaw,target);
				if(i==2400){
					if(kind==4)r.vel=Vector2.ZERO;
					r.maneuver((kind==4?((Var)1):kind),s.yaw);
					target=-target;
				}
				r.order=clampf(angle_difference(s.yaw,target)*2.0-r.omega*2.7,-0.5,0.5);
				if(kind==1&&i>=2400&&s.speed<0.7)r.order=(s.speed<(-0.15)?((Var)0.46):((Var)0.0));
				if(kind==3&&i>=2400)r.order=-0.42;
				r.step(s,d,SimSailing.STEP,i*SimSailing.STEP);
				if(i>=2400&&i%240==0)print(kind," ",i/60,((Var)(" hdg %.1f speed %.1f yaw %.2f pos "))%A(rad_to_deg(s.yaw),s.speed,r.omega),s.p);
			}
		}
		quit();
		return default;
	}
}
}
