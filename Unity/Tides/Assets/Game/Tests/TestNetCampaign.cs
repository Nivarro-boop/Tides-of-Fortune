#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Two real ENet clients, a dedicated host and one restart. The server stages</summary>
public sealed class TestNetCampaign : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(2,2,1,1,3,3,1,1);
	public const long PORT=28331;
	public Var server;
	public Var a;
	public Var b;
	public Var prefix="";
	public Var checks=0;
	public Var bad=A();
	public Var elapsed=0.0;
	public Var key_mask=0;

	public TestNetCampaign()
	{
		hooks|=Hook.physics_process;
	}
	public static TestNetCampaign New()=>new TestNetCampaign();

	public override Var _initialize()
	{
		Engine.max_fps=100;
		prefix="qa-campaign-"+str(Time.get_ticks_usec())+"-";
		fn("run").call_deferred();
		return default;
	}

	public override Var _physics_process(Var dt)
	{
		elapsed+=dt;
		if(elapsed>35.0){
			check(false,"timeout");
			finish();
			return (Var)true;
		}
		if(T(server))server.update(dt);
		if(T(a)){
			a.input(Vector2.ZERO,0.0,key_mask);
			a.update(dt);
		}
		if(T(b))b.update(dt);
		return (Var)false;
	}

	public Var check(Var ok,Var label)
	{
		ok=tobool(ok);
		checks+=1;
		if(!T(ok)){
			bad.append(label);
			print("FAIL ",label);
		}
		return default;
	}

	public Var wait_steps()=>wait_steps(((Var)22));
	public Var wait_steps(Var n)=>Co.Run(wait_steps_co(n));
	async System.Threading.Tasks.Task<Var> wait_steps_co(Var n)
	{
		n=toint(n);
		foreach(Var i in Iter(n))await Co.Wait(physics_frame);
		return default;
	}

	public Var start()=>Co.Run(start_co());
	async System.Threading.Tasks.Task<Var> start_co()
	{
		server=(Var)NetChannel.New();
		if(!T(server.serve(D("port",PORT,"password","","slot",prefix+"world","listed",false,"bind","127.0.0.1","pvp",false,"seed",1877)))){
			return tobool(false);
		}
		a=(Var)NetChannel.New();
		b=(Var)NetChannel.New();
		a.connect_game("127.0.0.1",PORT,"","Juna",LOOK,prefix+"J");
		b.connect_game("127.0.0.1",PORT,"","Tom",LOOK,prefix+"T");
		for(long _i=0,_ie=420;_i<_ie;_i++){
			Var i=_i;
			await Co.Wait(physics_frame);
			if(T(a.linked)&&T(b.linked))return tobool(true);
		}
		return tobool(false);
	}

	public Var stop()
	{
		if(T(a))a.close();
		if(T(b))b.close();
		if(T(server))server.close();
		a=Nil;
		b=Nil;
		server=Nil;
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		if(!T(await Co.Wait(start()))){
			check(false,"first connect");
			return finish();
		}
		Var sea=server.sea;
		Var u=sea.players[a.who];
		Var v=sea.players[b.who];
		Var w=sea.world;
		a.@do("develop",0);
		await Co.Wait(wait_steps());
		check(a.d.village_[0]==1&&u.d.village_==a.d.village_,"home");
		check(SimBook.village(b.d)==0&&v.d.gold==80,"separate profiles");
		a.@do("assist");
		await Co.Wait(wait_steps());
		check(!T(a.d.assist)&&T(b.d.assist),"separate steering");
		a.@do("assist");
		Var chest=((w.islands[0].nodes_).filter(Lam(_q4=>{Var n=Arg(_q4,0);return (Var)(n[0]==6);})))[0];
		u.p=chest[1];
		u.y=w.ground(u.p);
		await Co.Wait(wait_steps());
		a.@do("interact");
		await Co.Wait(wait_steps());
		check(a.d.loot==1&&SimBook.count(a.d.prize)>0&&b.d.loot==0,"private loot");
		sea.finish_build(u.id);
		w.ensure(3);
		sea.spawn_boat(u,3);
		sea.board(u,u.id,true);
		await Co.Wait(wait_steps());
		check(a.view_.port==3&&T(a.info.moored_),"harbour");
		a.@do("trade",2,1,str(SimBook.trade_total(sea.offer(3,2,u.d),1)));
		await Co.Wait(wait_steps());
		check(a.d.hold_[2]==1,"trade");
		a.@do("duel");
		await Co.Wait(wait_steps());
		Var enemy=sea.mobs.values().filter(Lam(_q7=>{Var n2=Arg(_q7,0);return (Var)(T(n2.has("captain"))&&n2.home==3);}));
		if(T(enemy.is_empty())){
			check(false,"duel");
			return finish();
		}
		sea.hurt_mob(enemy[0],u,enemy[0].max_life);
		await Co.Wait(wait_steps());
		check(T(a.messages.has(A("victory","3")))&&!T(b.messages.has(A("victory","3"))),"victory message");
		check(In(3,a.d.captains)&&!In(3,b.d.captains),"port defender");
		sea.leave_deck(u);
		u.p=SimChart.flag_point(w.islands[3])+Vector2.DOWN*1.35;
		u.y=w.ground(u.p);
		v.p=u.p+Vector2.RIGHT;
		v.y=w.ground(v.p);
		await Co.Wait(wait_steps());
		a.@do("interact");
		b.@do("interact");
		await Co.Wait(wait_steps());
		check(a.d.towns==A(3)&&T(b.d.towns.is_empty()),"ownership");
		// Die vollständigen 15 Sekunden müssen beim Gast ankommen und eine Rettung vom Rad aus zulassen.
		a.@do("invite",b.who);
		await Co.Wait(wait_steps());
		b.@do("join",a.who);
		await Co.Wait(wait_steps());
		sea._fatal(v,"Kampfunfähig");
		await Co.Wait(wait_steps());
		check(T(b.view_.downed)&&b.view_.respawn>14.0&&b.view_.respawn<=15.0,"guest countdown after knockdown");
		check(a.view_.focus[0]=="revive","rescue has priority");
		a.@do("interact");
		await Co.Wait(wait_steps());
		check(!T(b.view_.downed)&&b.view_.respawn==0&&b.view_.me_.life>0,"guest revived");
		b.@do("leave");
		await Co.Wait(wait_steps());
		sea.spawn_boat(u,3);
		Var boat=sea.fleet[u.id];
		boat.p=Vec2(150.0,145.0);
		boat.yaw=0.0;
		sea.board(u,u.id,true);
		boat.anchor=false;
		boat.sail_=1;
		key_mask=SimSea.RUN;
		await Co.Wait(wait_steps());
		check(T(boat.body.rowing)&&T((a.view_.ships[u.id].rig).rowing),"rowing");
		key_mask=0;
		await Co.Wait(wait_steps());
		a.@do("battery");
		await Co.Wait(wait_steps());
		Var post=a.view_.me_.gun;
		check(post>0&&!T(a.view_.me_.helm_)&&post==u.gun,"battery");
		a.@do("battery");
		await Co.Wait(wait_steps());
		check(a.view_.me_.gun!=post&&a.view_.me_.gun>0,"opposite battery");
		a.@do("helm");
		await Co.Wait(wait_steps());
		check(T(a.view_.me_.helm_)&&a.view_.me_.gun==0,"back to helm");
		Var foe=sea._spawn(1,boat.p+Vec2(7.0,0.0),-1,4);
		foe.yaw=0.0;
		foe.stun=50.0;
		foe.life=roundi(foe.max_life*0.45);
		await Co.Wait(wait_steps());
		check(a.view_.focus[0]=="grapple","hook focus");
		a.@do("interact");
		await Co.Wait(wait_steps());
		check(a.view_.me_.deck==foe.id,"board");
		sea.surrender(foe);
		await Co.Wait(wait_steps());
		a.@do("interact");
		await Co.Wait(wait_steps());
		// Der Gast steht noch an Land, erst in Sichtweite bekommt er das Beuteschiff gemeldet.
		check(a.d["squad"].size()==1&&a.view_["escorts"].size()==1&&!T(b.d["squad"].size()>0),"prize ship joins "+str(A(a.d["squad"].size(),a.view_["escorts"].size(),b.view_["escorts"].size(),b.view_.me_.p.distance_to(boat.p),sea.escorts.size())));
		check(a.d.raids==1&&a.view_.me_.deck==a.who&&!T(b.d.raids),"plunder");
		boat.p=SimBook.DUCKS[2].p+Vec2(16,0);
		boat.anchor=true;
		{Var t1_=boat.body;t1_.vel=Vector2.ZERO;}
		await Co.Wait(wait_steps());
		a.@do("whistle");
		await Co.Wait(wait_steps());
		check(a.d.ducks==4&&!T(b.d.ducks),"personal duck rescue");
		Var paid=a.d.gold;
		a.@do("whistle");
		await Co.Wait(wait_steps());
		check(a.d.gold==paid,"no duplicate duck reward");
		Var loot=a.d.prize.duplicate();
		Var bag=a.d.bag.duplicate();
		Var gold=a.d.gold;
		check(server.save(),"save");
		stop();
		await Co.Wait(wait_steps(8));
		if(!T(await Co.Wait(start()))){
			check(false,"restart");
			return finish();
		}
		check(a.d.gold==gold&&a.d.prize==loot&&a.d.raids==1,"saved cargo");
		check(a.d.ducks==4&&!T(b.d.ducks),"saved ducks after restart");
		check(a.d.village_[0]==1&&a.d.towns==A(3)&&a.d.captains==A(3),"saved cities");
		check(T(b.d.towns.is_empty())&&!T(SimBook.count(b.d.prize)),"other profile");
		a.@do("prize",-1);
		a.@do("prize",-1);
		await Co.Wait(wait_steps());
		check(!T(SimBook.count(a.d.prize))&&SimBook.count(a.d.bag)==SimBook.count(bag)+SimBook.count(loot),"single claim");
		finish();
		return default;
	}

	public Var finish()
	{
		stop();
		Var dir=DirAccess.open("user://saves");
		if(T(dir)&&!T(prefix.is_empty())){
			foreach(Var name in Iter(dir.get_files())){
				if(T(name.begins_with(prefix)))dir.remove(name);
			}
		}
		print("NET CAMPAIGN ",checks," checks, failures ",bad.size());
		quit(bad.size());
		return default;
	}
}
}
