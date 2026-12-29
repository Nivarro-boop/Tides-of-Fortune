#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestTrials : SceneTree
{
	public Var c;

	public TestTrials()
	{
		c=(Var)NetChannel.New();
	}
	public static TestTrials New(){var o=new TestTrials();o._init();return o;}

	public Var _init()
	{
		c.train("Mara",A(1,1,4,0,0,1,0,2));
		Var sea=c.sea;
		Var s=sea.fleet[1];
		foreach(Var i in Iter(sea.world.near_islands(Vec2(50,460),520))){
			Var a=sea.world.islands[i];
			print(i," ",a.name_," ",a.p," r=",a.r);
		}
		foreach(Var k in Iter(A(1,2,3))){
			sea.command(1,"drill",k);
			Var reef=false;
			for(long _i2=0,_i2e=3000;_i2<_i2e;_i2++){
				Var i2=_i2;
				Var delta=sea.training_goal()-s.p;
				Var dir=Vector2.ZERO;
				if(!T(reef)&&absf(delta.y)<15){
					dir.y=1;
					reef=true;
				}
				sea.set_input(1,dir,0,0);
				sea.update(SimSailing.STEP);
				if(i2%240==0)print(k," t=",i2/60," offset=",delta,((Var)(" v=%.2f yaw=%.1f"))%A(s.speed,rad_to_deg(s.yaw)));
			}
		}
		c.close();
		quit();
		return default;
	}
}
}
