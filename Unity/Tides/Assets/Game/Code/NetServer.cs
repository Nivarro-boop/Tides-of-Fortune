#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class NetServer : Node
{
	public Var channel;
	public Var limit=0.0;
	public Var next_stats=5.0;
	public Var peak=0;
	public Var config=D();
	public Var verbose=false;
	public Var control_path="";
	public Var start_ms=0;

	public NetServer()
	{
		hooks|=Hook.physics_process;
		channel=(Var)NetChannel.New();
	}
	public static NetServer New()=>new NetServer();

	public static Var arguments()
	{
		Var result=D();
		foreach(Var arg in Iter(OS.get_cmdline_user_args())){
			if(!T(arg.begins_with("--")))continue;
			Var bits=arg.trim_prefix("--").split("=",true,1);
			result[bits[0]]=(bits.size()>1?bits[1]:((Var)"true"));
		}
		return result;
	}

	public override Var _ready()
	{
		Engine.max_fps=60;
		OS.low_processor_usage_mode=false;
		{Var t1_=get_tree();t1_.auto_accept_quit=false;}
		Var args=arguments();
		Var cfg=(Var)new ConfigFile();
		Var path=args.get("config",OS.get_executable_path().get_base_dir().path_join("server.cfg"));
		if(T(args.has("config"))&&!T(FileAccess.file_exists(path))){
			push_error("Server configuration not found: "+path);
			get_tree().quit(2);
			return default;
		}
		if(T(FileAccess.file_exists(path))&&cfg.load(path)!=K.OK){
			push_error("Server configuration unreadable: "+path);
			get_tree().quit(2);
			return default;
		}
		foreach(Var k in Iter(A("port","seed","max","bind","title","password","listed","pvp","slot"))){
			Var value=args.get(k,(T(cfg.has_section_key("server",k))?cfg.get_value("server",k):Nil));
			if(value==Nil)continue;
			if(In(k,A("port","seed","max")))value=toint(value);
			else if(In(k,A("listed","pvp")))value=In(str(value).to_lower(),A("yes","1","true","on"));
			else {value=str(value);}
			config[k]=value;
		}
		if(T(OS.has_environment("TIDES_PASSWORD")))config.password=OS.get_environment("TIDES_PASSWORD");
		limit=tofloat(args.get("duration","0"));
		verbose=args.has("stats");
		if(!T(channel.serve(config))){
			push_error(channel.error_);
			get_tree().quit(2);
			return default;
		}
		control_path="user://saves/"+channel.vault.slot+".stop";
		if(T(FileAccess.file_exists(control_path)))DirAccess.remove_absolute(control_path);
		print("Data folder: ",ProjectSettings.globalize_path("user://saves"));
		start_ms=Time.get_ticks_msec();
		return default;
	}

	public override Var _physics_process(Var dt)
	{
		if(channel.role==NetChannel.OFF)return default;
		channel.update(dt);
		peak=maxi(peak,channel.sea.players.size());
		Var age=(Time.get_ticks_msec()-start_ms)/1000.0;
		if(age>=next_stats){
			next_stats+=5.0;
			if(T(verbose)){
				print("SERVER_STATS ",JSON.stringify(D("age",snappedf(age,0.1),"connected",channel.sea.players.size(),"peak",peak,"tick",channel.sea.tick_,"enet_tx",channel.stats.send_,"enet_rx",channel.stats.receive,"ticks_per_s",snappedf(channel.elapsed*60.0/maxf(0.1,age),0.1),"memory",OS.get_static_memory_usage())));
			}
			if(T(FileAccess.file_exists(control_path))){
				DirAccess.remove_absolute(control_path);
				stop();
				return default;
			}
		}
		if(limit>0&&age>=limit)stop();
		return default;
	}

	public Var stop()
	{
		print("SERVER_EXIT ",JSON.stringify(D("peak",peak,"profiles",channel.sea.profiles.size(),"stats",channel.stats,"tick",channel.sea.tick_,"age",channel.elapsed)));
		channel.close();
		get_tree().quit();
		return default;
	}

	public override Var _notification(Var what)
	{
		if(what==NOTIFICATION_WM_CLOSE_REQUEST||what==NOTIFICATION_CRASH){
			if(channel.role!=NetChannel.OFF)stop();
		}
		return default;
	}

	public override Var _exit_tree()
	{
		if(channel.role!=NetChannel.OFF)channel.close();
		return default;
	}
}
}
