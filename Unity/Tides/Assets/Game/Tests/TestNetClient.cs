#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestNetClient : SceneTree
{
	public Var channels=A();
	public Var begin=0;
	public Var duration=11;
	public Var args=D();
	public Var fails=0;
	public Var count=0;
	public Var done=false;

	public TestNetClient()
	{
		hooks|=Hook.physics_process;
	}
	public static TestNetClient New()=>new TestNetClient();

	public override Var _initialize()
	{
		Engine.max_fps=60;
		args=NetServer.arguments();
		duration=tofloat(args.get("duration","11"));
		Var @base=toint(args.get("index","1"));
		foreach(Var index in Iter(toint(args.get("clients","1")))){
			Var j=@base+index;
			Var c=(Var)NetChannel.New();
			Var look=A(2,2,1,1,j%8,3,1,1);
			Var ok=c.connect_game("127.0.0.1",toint(args.get("port","28140")),args.get("password",""),"QA "+str(j),look,"qa-profile-"+str(j));
			if(!T(ok)){
				print("FAIL CONNECT: ",c.error_);
				fails+=1;
			}
			channels.append(D("c",c,"n",j,"first",-1.0,"status",0,"max",0,"moved",false,"frame",0,"old",Vector2.ZERO,"crew",false,"trade",false,"reconnected",false,"start_gold",0,"bad",false,"id",-1,"frames",0));
		}
		begin=Time.get_ticks_msec();
		return default;
	}

	public override Var _physics_process(Var dt)
	{
		dt=tofloat(dt);
		if(T(done))return (Var)true;
		Var t=(Time.get_ticks_msec()-begin)/1000.0;
		foreach(Var _bot in Iter(channels)){
			Var bot=_bot;
			Var c=bot.c;
			c.update(dt);
			foreach(Var n in Iter(c.messages))if(T(str(n[1]).contains("erstes Boot fertig")))bot["foreman"]=true;
			c.messages.clear();
			c.effects.clear();
			if(c.error_!=""){
				if(!T(bot.bad)){
					print("REJECTED ",bot.n," ",c.error_);
					bot.bad=true;
				}
				continue;
			}
			if(!T(c.linked))continue;
			if(bot.first<0){
				// Der Beitritt baut die Seekarte auf und dauert. Die Zeit zum Laufen beginnt erst danach.
				bot.first=(Time.get_ticks_msec()-begin)/1000.0;
				bot.old=c.view_.me_.p;
				bot.start_gold=c.d.gold;
				bot.id=c.who;
				print("CONNECTED ",bot.n," as ",bot.id," ",c.title_);
			}
			if(bot.id!=c.who)bot.reconnected=true;
			bot.max_=maxi(bot.max_,c.meta_.size());
			if(bot.frame_!=c.server_tick)bot.frames_+=1;
			bot.frame_=c.server_tick;
			if(bot.old.distance_to(c.view_.me_.p)>0.4)bot.moved=true;
			Var delta=t-bot.first;
			Var dir=(delta<0.7?Vector2.UP:Vector2.ZERO);
			if(T(args.has("stress"))){
				dir=Vector2.RIGHT.rotated(delta+bot.n*0.49);
				if(bot.status_==0){
					c.@do("helm");
					bot.status_+=1;
				}
				c.input(dir,delta,(sin(delta)>0.85?((Var)8):((Var)0)));
				continue;
			}
			c.input(dir,0.0,0);
			if(c.info.crew_!=c.who)bot.crew_=true;
			if(bot.n==1&&delta>1.3&&bot.status_==0){
				foreach(Var id in Iter(c.meta_)){
					if(c.meta_[id].name_=="QA 2"){
						c.@do("invite",id);
						c.@do("offer",id,3,"10");
						bot.status_=1;
					}
				}
			}
			if(bot.n==2){
				if(c.info.invite!=0&&bot.status_==0){
					c.@do("join",c.info.invite);
					bot.status_=1;
				}
				if(!T(c.info.trade.is_empty())&&bot.status_<=1){
					c.@do("deal",c.info.trade.from_);
					bot.status_=2;
				}
				if(T(args.has("reconnect"))&&delta>4.0&&bot.status_==2){
					c.link.peer_disconnect_now();
					c._disconnect_client("Test reconnect",true);
					bot.status_=3;
				}
			}
			if(c.d.gold!=bot.start_gold)bot.trade=true;
			// Werfthafen: Der Server nimmt die Befehle an und antwortet, und die Leute der anderen kommen mit.
			if(delta>1.0&&!T(bot.get("asked",false))){
				bot["asked"]=true;
				c.@do("wharf",0);
				c.@do("staff",2,1);
			}
			foreach(Var id in Iter(c.meta_))if(id!=c.who&&T(c.meta_[id].has("wharf"))&&c.meta_[id].get("staff",A()).size()==SimStaff.KINDS)bot["staff"]=T(bot.get("foreman",false));
			// Dörfer der anderen: Stufen und ein eigener Platz für jeden.
			foreach(Var id in Iter(c.meta_)){
				if(id!=c.who&&In(c.who,c.meta_)&&c.meta_[id]["village"].size()==SimBook.DISTRICTS.size()&&c.meta_[id]["quarter"]!=c.meta_[c.who]["quarter"])bot["neighbours"]=true;
			}
		}
		if(t>=duration){
			foreach(Var bot2 in Iter(channels)){
				Var c2=bot2.c;
				Var ok=bot2.frames_>20&&bot2.max_>=toint(args.get("min","2"))&&T(bot2.moved);
				if(!T(args.has("stress"))&&!T(args.has("reject"))){
					ok=T(ok)&&T(bot2.trade)&&(bot2.n!=2||T(bot2.crew_))&&(!T(args.has("reconnect"))||bot2.n!=2||T(bot2.reconnected))&&T(bot2.get("neighbours",false))&&T(bot2.get("staff",false));
				}
				if(T(args.has("reject")))ok=T(bot2.bad)&&!T(c2.linked);
				if(!T(ok))fails+=1;
				print("BOT_RESULT ",JSON.stringify(D("id",bot2.n,"pass",ok,"peers",bot2.max_,"movement",bot2.moved,"crew",bot2.crew_,"traded",bot2.trade,"frames",bot2.frames_,"reconnect",bot2.reconnected,"stats",c2.stats)));
				c2.close();
			}
			done=true;
			print("NET ",(fails==0?((Var)"PASS"):((Var)"FAIL")),", errors=",fails);
			quit(fails);
		}
		return (Var)false;
	}
}
}
