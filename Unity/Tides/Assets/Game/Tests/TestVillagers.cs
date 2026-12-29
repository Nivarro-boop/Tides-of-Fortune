#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestVillagers : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var errors=0;
	public Var count=0;
	// Bricht ein Abschnitt mit einem Skriptfehler ab, fehlt er hier.
	public Var finished=0;

	public TestVillagers()
	{
	}
	public static TestVillagers New(){var o=new TestVillagers();o._init();return o;}

	public Var check(Var ok,Var label)
	{
		ok=tobool(ok);
		count+=1;
		if(!T(ok)){
			errors+=1;
			printerr("FAIL ",label);
		}
		return default;
	}

	public Var _init()
	{
		Var sea=(Var)SimSea.New(1877);
		Var world=sea.world;
		Var look=A(1,1,4,0,0,1,0,2);
		Var u=sea.join(1,"qa-folk","Mara",look);
		_people(world);
		_words(world);
		_talk(sea,world,u);
		_favor(sea,world,u);
		_saves(look);
		check(finished==5,"all sections ran");
		print("VILLAGERS ",count," checks, failures ",errors);
		quit(errors);
		return default;
	}

	public Var _people(Var world)
	{
		for(long _id=0,_ide=841;_id<_ide;_id+=7){
			Var id=_id;
			world.ensure(id);
			Var a=world.islands[id];
			check(a.folk.size()>=(a.kind==0?((Var)12):((Var)5)),"people on "+a.name_);
			check(a.r>a.r0||T(a.landmark),"grown "+a.name_);
			if(a.kind!=0)check(a.homes.size()>=3&&world.land(a,a.plaza)>0.5,"village "+a.name_);
			Var awake=0;
			foreach(Var person in Iter(a.folk)){
				if(!T(SimFolk.where(a,person,120.0,120.0)[3]))awake+=1;
			}
			check(awake>0,"somebody awake at night on "+a.name_);
			if(id>120)continue;
			foreach(Var person2 in Iter(a.folk)){
				Var last=Nil;
				Var good=true;
				for(long _step=0,_stepe=2880;_step<_stepe;_step++){
					Var step=_step;
					Var clock=step*0.5;
					Var spot=SimFolk.where(a,person2,clock,clock);
					if(last!=Nil&&last.distance_to(spot[0])>1.55)good=false;
					if(step%8==0&&!T(spot[3])&&world.resolve(spot[0],0.2).distance_to(spot[0])>0.12)good=false;
					last=spot[0];
				}
				check(good,"steady path "+a.name_+" "+person2.name_);
			}
		}
		finished+=1;
		return default;
	}

	public Var _words(Var world)
	{
		Var d=D("name","Mara","friends",D(),"towns",A(),"map",-1);
		Var bad="";
		foreach(Var id in Iter(A(0,1,2,3,5,9,14,40,world.landmarks[0]))){
			world.ensure(id);
			Var a=world.islands[id];
			foreach(Var i in Iter(range(a.folk.size())+(a.kind==0?A(100,101,102,200,201,202,203):A()))){
				Var person=SimGossip.partner(a,i);
				if(T(person.is_empty())){
					bad=((Var)("partner %d %d"))%A(id,i);
					continue;
				}
				foreach(Var clock in Iter(A(100.0,700.0))){
					Var ctx=D("clock",clock,"weather",id%5,"d",d,"act",person.i%18,"event",2);
					Var lines=A(SimGossip.greeting(a,person,ctx),SimGossip.shout(person,clock,3));
					for(long _topic=0,_topice=5;_topic<_topice;_topic++){
						Var topic=_topic;
						for(long _turn=0,_turne=7;_turn<_turne;_turn++){
							Var turn=_turn;
							lines.append(SimGossip.answer(world,a,person,topic,turn,ctx));
						}
					}
					foreach(Var line in Iter(lines)){
						if(line.length()<3||line.length()>235||T(line.contains("{"))||T(line.contains("%")))bad=line;
					}
				}
			}
		}
		check(bad=="","dialogue text: "+bad);
		check(T(SimGossip.partner(world.islands[1],100).is_empty())&&T(SimGossip.partner(world.islands[0],999).is_empty())&&T(SimGossip.partner(world.islands[0],-1).is_empty()),"unknown partners");
		finished+=1;
		return default;
	}

	public Var _place(Var sea,Var u,Var p)
	{
		u.deck=0;
		u.p=sea.world.resolve(p);
		u.y=sea.world.ground(u.p);
		sea.notices.clear();
		return default;
	}

	public Var _talk(Var sea,Var world,Var u)
	{
		world.ensure(1);
		Var a=world.islands[1];
		sea.clock=740.0;
		Var spoke=0;
		foreach(Var person in Iter(a.folk)){
			Var spot=SimFolk.where(a,person,sea.clock,sea.age);
			if(T(spot[3]))continue;
			_place(sea,u,spot[0]+a.plaza.direction_to(spot[0])*1.1);
			Var ctx=sea.find_focus(u);
			sea.age+=1.0;
			if(ctx.size()==3&&ctx[0]=="talk"){
				sea.command(1,"interact");
				if(In(A("talk",((Var)("1|%d"))%ctx[2]),sea.notices.get(1,A())))spoke+=1;
			}
		}
		check(spoke>=3,((Var)("talk to villagers: %d"))%spoke);
		finished+=1;
		return default;
	}

	public Var _favor(Var sea,Var world,Var u)
	{
		Var a=world.islands[1];
		_place(sea,u,a.plaza+Vec2(4,0));
		Var done=0;
		for(long _day=0,_daye=12;_day<_daye;_day++){
			Var day=_day;
			sea.age=day*SimBook.DAY+30.0;
			foreach(Var person in Iter(a.folk)){
				Var wish=SimGossip.wish(world,a,person,day);
				if(T(wish.is_empty()))continue;
				{Var t1_=u.d.bag;t1_[wish.item_]=0;}
				Var gold=u.d.gold;
				sea.command(1,"favor",1,person.i);
				check(u.d.gold==gold,"no goods, no reward");
				{Var t2_=u.d.bag;t2_[wish.item_]=wish.n+1;}
				sea.command(1,"favor",1,person.i);
				check(u.d.gold==gold+wish.gold&&u.d.bag[wish.item_]==1,"reward");
				{Var t3_=u.d.bag;t3_[wish.item_]=wish.n;}
				sea.command(1,"favor",1,person.i);
				check(u.d.gold==gold+wish.gold&&u.d.bag[wish.item_]==wish.n,"once a day");
				done+=1;
			}
		}
		check(done>=3&&u.d.friends[1]==done&&u.d.bag[15]>0,"friend of the island");
		check(u.d.favors.size()<=a.folk.size(),"old favors are dropped");
		Var gold2=u.d.gold;
		foreach(Var bad in Iter(A(A(-1,0),A(9999,0),A(1,-5),A(1,500),A(2,0),A(1,100))))sea.command(1,"favor",bad[0],bad[1]);
		check(u.d.gold==gold2,"invalid favors");
		finished+=1;
		return default;
	}

	public Var _saves(Var look)
	{
		Var sea=(Var)SimSea.New(1877);
		Var u=sea.join(1,"pilot","Mara",look);
		sea.finish_build(1);
		Var vault=(Var)NetVault.New("qa-folk-"+str(Time.get_ticks_usec()));
		check(vault.save(sea),"save");
		Var old=vault.read();
		old.erase("isle_size");
		Var a=sea.world.islands[1];
		Var dir=Vec2(0.6,0.8);
		Var v=old.profiles.pilot.voyage;
		foreach(Var pair in Iter(A(A(0,a.p+dir*a.r0*0.5),A(3,a.p+dir*(a.r0+30.0))))){
			v[pair[0]]=pair[1].x;
			v[pair[0]+1]=pair[1].y;
		}
		v[6]=0;
		Var fresh=(Var)SimSea.New(1877);
		vault.restore(fresh,old);
		Var moved=fresh.profiles.pilot.voyage;
		check(Vec2(moved[0],moved[1]).distance_to(a.p+dir*a.r*0.5)<0.1,"old save: player stays on land");
		check(Vec2(moved[3],moved[4]).distance_to(a.p+dir*(a.r+30.0))<0.1,"old save: ship stays off the coast");
		Var again=(Var)SimSea.New(1877);
		Var same=vault.read();
		Var before=same.profiles.pilot.voyage.duplicate();
		vault.restore(again,same);
		check(again.profiles.pilot.voyage==before,"new save is not moved");
		foreach(Var name in Iter(DirAccess.get_files_at(vault.path_.get_base_dir()))){
			if(T(name.begins_with(vault.path_.get_file())))DirAccess.remove_absolute(vault.path_.get_base_dir()+"/"+name);
		}
		finished+=1;
		return default;
	}
}
}
