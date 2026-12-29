#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestDiagnose : SceneTree
{
	public static Var B=>script(typeof(SimBook));

	public TestDiagnose()
	{
	}
	public static TestDiagnose New(){var o=new TestDiagnose();o._init();return o;}

	public Var _init()
	{
		foreach(Var arg in Iter(OS.get_cmdline_user_args())){
			if(!((T(arg.begins_with("bench-world-"))||T(arg.begins_with("qa-inputs-")))))continue;
			Var save=((Var)NetVault.New(arg)).read();
			Var sea=(Var)SimSea.New();
			foreach(Var profile in Iter(save.profiles.values())){
				Var v=profile.voyage;
				Var pos=Vec2(v[3],v[4]);
				Var goal=sea.world.dock(0)+Vec2(7,0);
				print(profile.name_," ",v," money=",profile.gold," bags=",profile.bag," look=",profile.look_," desired=",SimBook.heading(pos.direction_to(goal))," here=",sea.world.location(pos));
				foreach(Var az in Iter(A(0,-0.021,0.021,-0.11,0.11,0.5,-0.5)))print("  yaw ",v[5]+az," free=",sea._ship_clear(pos,v[5]+az,profile.hull_));
			}
		}
		quit();
		return default;
	}
}
}
