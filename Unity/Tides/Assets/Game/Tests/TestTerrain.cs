#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestTerrain : SceneTree
{

	public TestTerrain()
	{
	}
	public static TestTerrain New(){var o=new TestTerrain();o._init();return o;}

	public Var _init()
	{
		Var start=Time.get_ticks_msec();
		Var world=(Var)SimChart.New();
		print("Archipelago: ",world.islands.size()," islands, ",world.ports.size()," ports. Generated in ",Time.get_ticks_msec()-start," ms");
		foreach(Var a in Iter(world.islands)){
			world.ensure(a.id);
			assert(a.nodes_.size()>=7);
			assert(world.at(a.p)==a.id);
			assert(world.at(a.wreck)==a.id);
			if(a.kind==0){
				assert(world.ground(world.spawn(a.id))>0.8);
				assert(world.ground(world.dock(a.id)+Vec2(5,0))<(-1.0));
			}
			else{
				assert(world.ground(a.cache)>0.0);
				assert(world.ground(world.marker(a.id))>0.0);
			}
			foreach(Var node in Iter(a.nodes_)){
				if(In(node[0],A(4,5)))assert(world.floor_y(node[1])<(-1.0));
			}
		}
		print("TERRAIN PASS");
		quit();
		return default;
	}
}
}
