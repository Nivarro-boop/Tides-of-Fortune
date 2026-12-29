#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestConquest : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,4,0,0,1,1,1);
	public Var checks=0;
	public Var bad=A();

	public TestConquest()
	{
	}
	public static TestConquest New()=>new TestConquest();

	public Var verify(Var ok,Var what)
	{
		ok=tobool(ok);
		checks+=1;
		if(!T(ok)){
			bad.append(what);
			print("FAIL ",what);
		}
		return default;
	}

	public override Var _initialize()
	{
		Var sea=(Var)SimSea.New();
		Var u=sea.join(1,"pilot","Mara",LOOK);
		Var d=u.d;
		Var ship=sea.fleet[1];
		Var w=sea.world;
		Var smallest=100;
		foreach(Var port in Iter(w.ports)){
			w.ensure(port);
			Var a=w.islands[port];
			smallest=mini(smallest,a.huts.size());
			verify(a.stalls.size()==4&&a.huts.size()>=24,"market and houses "+str(port)+" "+str(a.huts.size()));
			verify(a.nodes_.any(Lam(_q8=>{Var n=Arg(_q8,0);return (Var)(n[0]==6);})),"port treasure "+str(port));
			Var pt=SimChart.flag_point(a)+Vec2(0,1.3);
			verify(w.resolve(pt).distance_to(pt)<0.03,"flag accessible "+str(port));
		}
		Var flag_test=(Var)SimSea.New();
		Var walker=flag_test.join(1,"walker","June",LOOK);
		foreach(Var port2 in Iter(flag_test.world.ports)){
			flag_test.world.ensure(port2);
			walker.p=flag_test.world.spawn(port2);
			walker.y=SimBook.PIERY;
			walker.wet=false;
			walker.v=Vector2.ZERO;
			walker.input_=Vector2.UP;
			Var goal=SimChart.flag_point(flag_test.world.islands[port2]);
			foreach(Var i in Iter(toint((flag_test.world.islands[port2].r*1.3+40.0)*13.0))){
				flag_test._walk(walker,1.0/60.0);
				if(walker.p.distance_to(goal)<2.1)break;
			}
			verify(walker.p.distance_to(goal)<2.1,"road to watchtower "+str(port2));
		}
		print("Ports: ",w.ports.size()," min houses ",smallest," home ",(w.islands[0].huts).size());
		ship.anchor=false;
		sea.command(1,"trade",2,1);
		ship.anchor=true;
		verify(d.bag[2]==1,"buy on foot before building");
		Var old=d.bag[0];
		d.gold=0;
		sea.command(1,"develop",0);
		verify(d.village_[0]==0&&d.bag[0]==old,"cannot build without gold");
		d.gold=5000;
		Var capacity=SimBook.capacity(d);
		sea.command(1,"develop",0);
		verify(d.village_[0]==1&&SimBook.village(d)==1&&SimBook.capacity(d)==capacity+12&&d.bag[0]==old-3,"build storehouse");
		sea.finish_build(1);
		Var damage=SimBook.damage(d);
		for(long _j=0,_je=3;_j<_je;_j++){
			Var j=_j;
			{Var t1_=d.bag;t1_[SimBook.DISTRICT_SUPPLY[j]]=32;}
			for(long _i2=0,_i2e=4;_i2<_i2e;_i2++){
				Var i2=_i2;
				sea.command(1,"develop",j);
			}
		}
		verify(SimBook.village(d)==9&&SimBook.damage(d)>damage,"all buildings capped");
		Var cash=d.gold;
		sea.command(1,"develop",10);
		sea.command(1,"develop",-1);
		verify(d.gold==cash,"invalid slot");
		foreach(Var n2 in Iter(w.islands[0].nodes_)){
			if(n2[0]==6){
				u.p=n2[1];
				u.y=w.ground(u.p);
				sea.age+=1;
				sea.command(1,"interact");
				sea.age+=1;
				sea.command(1,"interact");
				verify(d.loot==1&&SimBook.count(d.prize)>0,"discover chest once");
				break;
			}
		}
		u.p=SimChart.flag_point(w.islands[3])+Vector2.DOWN*1.1;
		sea.command(1,"claim");
		verify(d.towns.is_empty(),"defender still active");
		sea.spawn_boat(u,3);
		sea.board(u,1,true);
		sea.command(1,"duel");
		Var boss=sea.mobs.values().back();
		verify(boss.home==3&&boss.kind==6,"duel");
		sea.hurt_mob(boss,u,boss.max_life);
		verify(In(3,d.captains),"victory");
		sea.command(1,"claim");
		verify(d.towns.is_empty(),"no remote capture");
		sea.leave_deck(u);
		u.p=SimChart.flag_point(w.islands[3])+Vector2.DOWN*1.1;
		u.y=w.ground(u.p);
		d.village_=A(0,0,0);
		sea.command(1,"claim");
		verify(d.towns.is_empty(),"village prerequisite");
		d.village_=A(3,3,3);
		sea.age+=1;
		sea.command(1,"interact");
		verify(d.towns==A(3),"capture");
		cash=d.gold;
		sea.command(1,"claim");
		sea.command(1,"tax");
		verify(d.gold==cash,"no repeat reward");
		sea.age+=260.0;
		sea.command(1,"tax");
		sea.command(1,"tax");
		verify(d.gold==cash+70&&SimBook.tribute(d,sea.age)==0,"two periods, no duplicate tax");
		ship.p=Vec2(124,130);
		ship.anchor=false;
		ship.line_=false;
		sea.board(u,1,true);
		Var merchant=sea._spawn(2,u.p+Vec2(6,0),-1,2);
		sea.command(1,"grapple");
		verify(T(u.helm_)&&u.deck==1,"undamaged target protected");
		sea.hurt_mob(merchant,u,ceili(merchant.max_life*0.51));
		verify(sea.find_focus(u)[0]=="grapple","boarding prompt");
		sea.command(1,"grapple");
		verify(u.deck==merchant.id&&!T(u.helm_)&&merchant.boarded==1,"grapple");
		u.attack_=0;
		sea.attack(u);
		verify(merchant.life>0&&sea.find_focus(u)[0]=="fight","crew first");
		sea.surrender(merchant);
		sea.age+=1;
		sea.command(1,"interact");
		verify(u.deck==1&&d.raids==1&&d.prize[5]>0&&merchant.life==0,"raid cargo and return");
		Var total=SimBook.count(d.prize)+SimBook.count(d.bag);
		sea.command(1,"prize",5);
		verify(d.prize[5]==0&&d.bag[5]>0,"take stack");
		Var vault=(Var)NetVault.New("qa-conquest-"+str(Time.get_ticks_usec()));
		verify(vault.save(sea),"saved");
		Var replica=(Var)SimSea.New();
		vault.restore(replica,vault.read());
		Var restored=replica.join(1,"pilot","Mara",LOOK);
		verify(restored.d.towns==A(3)&&SimBook.village(restored.d)==9&&restored.d.prize==d.prize&&restored.d.raids==1,"campaign persists");
		replica.command(1,"prize",-1);
		replica.command(1,"prize",-1);
		verify(SimBook.count(restored.d.prize)==0&&SimBook.count(restored.d.bag)==total,"no duplication");
		DirAccess.remove_absolute(vault.path_);
		for(long _hull=0,_hulle=6;_hull<_hulle;_hull++){
			Var hull=_hull;
			sea=(Var)SimSea.New();
			u=sea.join(1,"pilot","Mara",LOOK);
			sea.finish_build(1);
			{Var t2_=u.d;t2_.hull_=hull;}
			ship=sea.fleet[1];
			ship.p=Vec2(150,145);
			ship.yaw=0;
			ship.line_=false;
			ship.anchor=false;
			sea.board(u,1,true);
			sea.steer(ship,1.0/60.0);
			{Var t3_=ship.body;t3_.vel=Vector2.UP*3.0;}
			u.input_=Vector2.RIGHT;
			for(long _i3=0,_i3e=60;_i3<_i3e;_i3++){
				Var i3=_i3;
				sea.age+=1.0/60.0;
				sea.steer(ship,1.0/60.0);
			}
			Var turning=ship.body.omega;
			u.input_=Vector2.ZERO;
			for(long _i4=0,_i4e=90;_i4<_i4e;_i4++){
				Var i4=_i4;
				sea.age+=1.0/60.0;
				sea.steer(ship,1.0/60.0);
			}
			print("Helm ",hull," right ",turning," release ",ship.body.omega," yaw ",ship.yaw);
			verify(turning>0.025&&absf(ship.body.omega)<0.1,"helm response "+str(hull));
			sea.command(1,"assist");
			{Var t4_=ship.body;t4_.order=0.24;}
			sea.steer(ship,1.0/60.0);
			verify(!T(u.d.assist)&&T(is_equal_approx(ship.body.order,0.24)),"manual helm "+str(hull));
		}
		print("CAMPAIGN ",checks," checks, failures ",bad.size());
		quit(bad.size());
		return default;
	}
}
}
