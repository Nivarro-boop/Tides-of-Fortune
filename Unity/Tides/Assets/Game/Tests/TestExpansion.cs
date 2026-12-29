#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestExpansion : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,4,0,0,1,1,1);
	public Var checks=0;
	public Var bad=A();

	public TestExpansion()
	{
	}
	public static TestExpansion New()=>new TestExpansion();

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

	public override Var _initialize()
	{
		migration_and_market();
		naval();
		shore();
		raid();
		sweeps();
		print("EXPANSION ",checks," checks, failures ",bad.size());
		quit(bad.size());
		return default;
	}

	public Var migration_and_market()
	{
		Var sea=(Var)SimSea.New();
		Var old=SimBook.hero("Mara",LOOK);
		foreach(Var key in Iter(A("raids","prize","towns","village","tax_time","assist")))old.erase(key);
		old.gold=7500;
		{Var t1_=old.bag;t1_[6]=11;}
		{Var t2_=old.hold_;t2_[5]=12;}
		old.captains=A(3);
		{Var t3_=sea.profiles;t3_["before"]=old;}
		Var u=sea.join(1,"before","Mara",LOOK);
		Var d=u.d;
		check(T(d.assist)&&d.gold==7500&&SimBook.count(d.prize)==0&&d.bag[6]==11&&d.hold_[5]==12,"migrate inventory");
		check(SimBook.village(d)==0&&T(d.towns.is_empty())&&d.captains==A(3),"migrate towns");
		sea.finish_build(1);
		d.village_=A(3,3,3);
		d.bought=A(0,1);
		d.hull_=1;
		{Var t4_=d.hold_;t4_[0]=24;}
		sea.board(u,1,true);
		sea.command(1,"hull",0);
		check(d.hull_==0&&SimBook.count(d.hold_)<=SimBook.capacity(d),"capacity bonus after switch");
		check(u.local_.is_equal_approx(Vec2(0,SimBook.LENGTH[0]*0.245)),"pilot remains behind wheel");
		d.hold_.fill(0);
		d.rep=A(1000,1000,1000);
		d.towns=A(3);
		sea.spawn_boat(u,3);
		sea.board(u,1,true);
		Var before=d.gold;
		sea.command(1,"trade",2,4,"99999");
		check(d.gold==before&&d.hold_[2]==0,"stale quote rejected");
		Var total=SimBook.trade_total(sea.prices(3,d)[2],4);
		sea.command(1,"trade",2,4,str(total));
		check(d.gold==before-total&&d.hold_[2]==4,"bulk cost");
		sea.command(1,"trade",2,-4);
		check(d.gold<=before&&d.hold_[2]==0,"bulk bid");
		Var balanced=true;
		foreach(Var i in Iter(A(0,1,2,3,4,5,6,7,8,9,15,16,18))){
			for(long _stock=-16,_stocke=17;_stock<_stocke;_stock++){
				Var stock=_stock;
				Var key2=300+i;
				{Var t5_=sea.goods;t5_[key2]=stock;}
				Var ask=sea.offer(3,i,d);
				Var paid=0;
				for(long _count=1,_counte=26;_count<_counte;_count++){
					Var count=_count;
					{Var t6_=sea.goods;t6_[key2]=clampi(stock+count-1,-16,16);}
					paid+=sea.offer(3,i,d)[0];
					{Var t7_=sea.goods;t7_[key2]=clampi(stock+count,-16,16);}
					Var sale=SimBook.trade_total(sea.offer(3,i,d),-count);
					if(sale>paid||paid!=SimBook.trade_total(ask,count)){
						balanced=false;
						print("bad market ",i," ",stock," ",count);
						break;
					}
				}
			}
		}
		check(balanced,"max discounts, no same-market round trip profit");
		return default;
	}

	public Var naval()
	{
		for(long _hull=0,_hulle=6;_hull<_hulle;_hull++){
			Var hull=_hull;
			Var s=(Var)SimSea.New();
			Var u=s.join(1,"owner","Mara",LOOK);
			Var v=s.join(2,"crew","Finn",LOOK);
			s.finish_build(1);
			s.finish_build(2);
			Var boat=s.fleet[1];
			boat.p=Vec2(150,145);
			boat.anchor=false;
			boat.yaw=0.0;
			v.crew_=u.id;
			s.board(u,1,true);
			s.board(v,1);
			Var n=s._spawn(1,boat.p+Vec2(7,0),1,1);
			n.hull_=hull;
			n.yaw=0.0;
			n.life=roundi(n.max_life*0.5);
			s.command(2,"grapple");
			check(v.deck==1&&boat.winch==0&&T(u.helm_),"crew cannot seize helm "+str(hull));
			s.command(1,"helm");
			s.command(2,"grapple");
			check(v.deck==n.id&&s.distance_to_deck(v.p,n.id)<=0.0,"land on deck "+str(hull));
			check(v.p.distance_to(SimBook.captain_at(n))<3.7&&s.find_focus(v)[0]=="fight","fight "+str(hull));
			v.safe_until=0.0;
			foreach(Var _h in Iter(n.crew_)){Var h=_h;h.hp=0;}
			s._naval_ai(n,v,1.9,0.067);
			{Var duel=n["duel"];duel["t"]=0.0;}
			n["cap"]=v.local_-Vec2(0.0,1.6);
			v.yaw=SimBook.heading(v.p.direction_to(SimBook.captain_at(n)));
			v.yaw_input=v.yaw;
			s._naval_ai(n,v,1.9,0.067);
			check(n.action_>0.28&&v.life==100,"windup "+str(hull));
			v.guard=true;
			n.action_=0.21;
			s._naval_ai(n,v,1.9,0.067);
			check(v.life>=97&&v.life<100&&n["duel"]["mode"]==SimBattle.OPEN,"block "+str(hull));
			v.guard=false;
			s.command(2,"interact");
			s.age+=1.0;
			check(n["duel"]["hp"]<n["duel"]["max"],"attack captain "+str(hull));
			v.attack_=0.0;
			s.surrender(n);
			s.age+=1.0;
			check(s.find_focus(v)[0]=="plunder","plunder prompt "+str(hull));
			s.command(2,"interact");
			check(n.life==0&&v.deck==1&&v.d.raids==1&&u.d.sea_wins==1,"prize and crew return "+str(hull));
			s.mobs.clear();
			boat.fire_=0.0;
			boat.reload=A(0.0,0.0);
			s.board(u,1,true);
			u.shot_=0.0;
			// Breitseite querab: Bug nach Osten, das Ziel liegt im Norden an Backbord.
			boat.yaw=PI*0.5;
			Var crossed=s._spawn(1,boat.p+Vec2(0,-40),1,2);
			crossed.hull_=hull;
			crossed.speed=7.0;
			crossed.yaw=PI*0.5;
			u.yaw_input=0;
			s.fire(u);
			for(long _j=0,_je=128;_j<_je;_j++){
				Var j=_j;
				crossed.p+=SimBook.fwd(crossed.yaw)*crossed.speed/60.0;
				s.shots(1.0/60.0);
			}
			check(crossed.life<crossed.max_life,"lead moving ship "+str(hull));
			s.mobs.clear();
			boat.fire_=0.0;
			boat.reload=A(0.0,0.0);
			u.shot_=0.0;
			s.rounds.clear();
			Var edge=s._spawn(1,boat.p+Vec2(0,-35),1,2);
			edge.hull_=hull;
			edge.yaw=PI*0.5;
			s._round(1,boat.p+Vec2(SimBook.LENGTH[hull]*0.39,0),Vector2.UP,10,SimBook.BALL_SPEED,SimBook.SHOT_TIME);
			for(long _j2=0,_j2e=128;_j2<_j2e;_j2++){
				Var j2=_j2;
				s.shots(1.0/60.0);
			}
			check(edge.life==edge.max_life-10,"hit bow "+str(hull));
			s.mobs.clear();
			{Var t8_=u.d;t8_.hull_=hull;}
			boat.winch=0.0;
			boat.anchor=false;
			u.input_=Vector2.RIGHT;
			for(long _j3=0,_j3e=120;_j3<_j3e;_j3++){
				Var j3=_j3;
				s.age+=1.0/60.0;
				s.steer(boat,1.0/60.0);
			}
			check(boat.body.omega>0.10,"pivot at rest "+str(hull));
		}
		return default;
	}

	public Var sweeps()
	{
		Var wire=script(typeof(NetWire));
		for(long _i=0,_ie=6;_i<_ie;_i++){
			Var i=_i;
			Var times=A();
			foreach(Var pressing in Iter(A(false,true))){
				Var s=(Var)SimSea.New();
				Var u=s.join(1,"pilot","May",LOOK);
				s.finish_build(1);
				{Var t9_=u.d;t9_.hull_=i;}
				Var boat=s.fleet[1];
				boat.p=Vec2(150,145);
				boat.yaw=0.0;
				boat.anchor=false;
				boat.sail_=1;
				s.wind=PI;
				s.target_wind=PI;
				s.board(u,1,true);
				for(long _j=0,_je=240;_j<_je;_j++){
					Var j=_j;
					s.set_input(1,Vector2.ZERO,0.0,(T(pressing)?s.RUN:((Var)0)));
					s.update(1.0/60.0);
				}
				times.append(boat.speed);
				if(!T(pressing))continue;
				check(T(boat.body.rowing)&&u.stamina<60.0&&u.stamina>35.0,"rowing "+str(i));
				Var snapshot=wire.unpack(wire.pack(wire.local_state(s,u)),1);
				check((snapshot.ships[1].rig).rowing,"rowing network "+str(i));
				s.command(1,"assist");
				s.update(1.0/60.0);
				check(!T(boat.body.rowing),"manual rig "+str(i));
				s.command(1,"assist");
				boat.anchor=true;
				s.update(1.0/60.0);
				check(!T(boat.body.rowing),"anchored "+str(i));
			}
			print("Rowing ",SimBook.HULLS[i]," ",times);
			check(times[1]>times[0]+0.33,"speed gain "+str(i));
		}
		return default;
	}

	public Var raid()
	{
		Var s=(Var)SimSea.New();
		Var u=s.join(1,"raider","Mara",LOOK);
		s.world.ensure(5);
		Var a=s.world.islands[5];
		check(a.has("camp"),"Wilder Garten camp");
		if(!T(a.has("camp")))return default;
		u.p=a.camp+Vec2(0,1.1);
		u.y=s.world.ground(u.p);
		s.command(1,"interact");
		check(u.d.camps==0,"cannot loot before spawn");
		s.populate(5);
		s.age+=1.0;
		s.command(1,"interact");
		check(s.camp_watch(5)==2&&u.d.camps==0,"guarded cache");
		{Var t10_=u.d.bag;t10_[13]=1;}
		s.command(1,"use",13);
		u.safe_until=s.age+20.0;
		for(long _j=0,_je=400;_j<_je;_j++){
			Var j=_j;
			s.set_input(1,Vector2.ZERO,0.0,s.ATTACK,true);
			s.update(1.0/60.0);
			if(s.camp_watch(5)==0)break;
		}
		check(s.camp_watch(5)==0,"both sentries can be defeated");
		s.age+=1;
		s.command(1,"interact");
		check(u.d.camps==1&&u.d.prize[16]==a.risk+1,"stash loot after fight");
		Var before=u.d.gold;
		s.age+=1;
		s.command(1,"interact");
		check(before==u.d.gold&&u.d.camps==1,"cache cooling down");
		Var count=0;
		foreach(Var isle in Iter(s.world.islands)){
			if(!In(isle.kind,A(2,5))||T(isle.landmark))continue;
			s.world.ensure(isle.id);
			if(T(isle.has("camp"))){
				count+=1;
				if(s.world.ground(isle.camp)<0.75||s.world.resolve(isle.camp)!=isle.camp)print("bad camp ",isle.id);
			}
		}
		print("Accessible camps ",count);
		check(count>30,"smuggler camps distributed in world");
		return default;
	}

	public Var shore()
	{
		Var sea=(Var)SimSea.New();
		Var w=sea.world;
		Var valid=0;
		foreach(Var id in Iter(w.ports)){
			if(id==0)continue;
			w.ensure(id);
			Var p=sea.duel_spot(id,2+w.ports.find(id)%3);
			if(!T(w.safe(p))&&T(sea._ship_clear(p,0.0,2+w.ports.find(id)%3)))valid+=1;
			else {print("Blocked defender ",id," ",w.islands[id].name_," ",p);}
		}
		check(valid==w.ports.size()-1,"defenders have navigable water "+str(valid));
		return default;
	}
}
}
