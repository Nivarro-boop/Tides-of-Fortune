#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestServer : SceneTree
{

	public TestServer()
	{
	}
	public static TestServer New()=>new TestServer();

	public override Var _initialize()
	{
		root.add_child((Var)NetServer.New());
		return default;
	}
}
}
