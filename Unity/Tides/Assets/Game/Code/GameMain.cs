#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class GameMain : Node
{

	public GameMain()
	{
	}
	public static GameMain New()=>new GameMain();

	public override Var _ready()
	{
		if(T(OS.has_feature("dedicated_server"))||In("--server",OS.get_cmdline_user_args())){
			add_child((Var)NetServer.New());
			return default;
		}
		Var client=(Var)GameClient.New();
		Var args=NetServer.arguments();
		if(T(args.has("benchmark"))){
			client.benchmark=(Var)GameBenchmark.New();
			client.benchmark.configure(client,args);
		}
		add_child(client);
		return default;
	}
}
}
