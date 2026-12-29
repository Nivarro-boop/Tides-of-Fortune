#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestShipyard : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var fails=0;

	public TestShipyard()
	{
		sea=(Var)SimSea.New();
	}
	public static TestShipyard New(){var o=new TestShipyard();o._init();return o;}

	public Var check(Var ok,Var what)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+what);
		if(!T(ok))fails+=1;
		return default;
	}

	public Var step(Var u)=>step(u,Vector2.ZERO);
	public Var step(Var u,Var dir)
	{
		sea.set_input(u.id,dir,0.0,0);
		sea.update(1.0/60.0);
		return default;
	}

	public Var walk(Var u,Var target)=>walk(u,target,((Var)1.2));
	public Var walk(Var u,Var target,Var stop)
	{
		stop=tofloat(stop);
		for(long _i=0,_ie=1400;_i<_ie;_i++){
			Var i=_i;
			if(u.p.distance_to(target)<=stop)break;
			step(u,u.p.direction_to(target));
		}
		for(long _i2=0,_i2e=10;_i2<_i2e;_i2++){
			Var i2=_i2;
			step(u);
		}
		return default;
	}

	public Var use(Var u)
	{
		sea.command(u.id,"interact");
		u.last_use=-9.0;
		return default;
	}

	public Var _init()
	{
		Var look=A(1,1,4,0,0,1,0,2);
		Var u=sea.join(1,"builder","Lina",look);
		Var d=u.d;
		check(d.build_==0&&T(sea.unfinished(1)),"Neues Profil startet ohne fertiges Boot");
		check(!T(sea.can_board(u,1)),"Unfertiges Boot ist nicht betretbar");
		sea.command(1,"helm");
		check(!T(u.helm_)&&u.deck==0,"Kein Ruder vor dem Stapellauf");
		Var ctx=sea.find_focus(u);
		check(ctx.size()==3&&ctx[0]=="build"&&ctx[2]==1,"Bauplatz direkt am Start erreichbar");
		use(u);
		check(d.build_==1&&d.bag[0]==1,"Kiel aus Start-Treibholz gelegt");
		use(u);
		check(d.build_==1&&d.yard.get(0,0)==1&&d.bag[0]==0,"Restholz wird teilweise eingebaut");
		Var gold=d.gold;
		use(u);
		check(d.build_==1&&d.yard.get(0,0)==1&&d.gold==gold,"Ohne Material passiert nichts");
		// Strandgut sammeln: Treibholz am Hafen.
		Var home=sea.world.islands[0];
		Var wood=0;
		foreach(Var j in Iter(home.nodes_.size())){
			Var n=home.nodes_[j];
			if(n[0]!=0)continue;
			walk(u,n[1],1.5);
			Var before=d.bag[0];
			use(u);
			wood+=d.bag[0]-before;
		}
		check(wood>=8,"Treibholz am Strand gesammelt: "+str(wood));
		Var fibers=0;
		foreach(Var j2 in Iter(home.nodes_.size())){
			Var n2=home.nodes_[j2];
			if(n2[0]!=2)continue;
			walk(u,n2[1],1.5);
			Var before2=d.bag[2];
			use(u);
			fibers+=d.bag[2]-before2;
		}
		check(fibers>=4,"Fasern gesammelt: "+str(fibers));
		walk(u,sea.fleet[1].p,4.4);
		check(sea.find_focus(u)[0]=="build","Zurück am Bauplatz");
		use(u);
		check(d.build_==2,"Spanten gesetzt");
		// Koop: Freund tritt der Crew bei und liefert Erz.
		Var v=sea.join(2,"friend","Tomas",A(2,2,1,1,3,3,1,1));
		sea.command(1,"invite",2);
		sea.command(2,"join",1);
		check(v.crew_==1,"Freund in der Crew");
		v.p=u.p;
		{Var t1_=v.d.bag;t1_[1]=5;}
		Var friend_ctx=sea.find_focus(v);
		check(friend_ctx.size()==3&&friend_ctx[0]=="build"&&friend_ctx[2]==1,"Freund sieht den fremden Bauplatz");
		use(v);
		check(d.yard.get(1,0)==2&&v.d.bag[1]==3&&In(13,v.d.medals),"Freund liefert Erz und erhält Erfolg");
		sea.command(1,"craft",0);
		sea.command(1,"craft",0);
		check(d.bag[9]>=4,"Planken hergestellt");
		use(u);
		check(d.build_==3,"Rumpf beplankt");
		Var stranger=sea.join(3,"stranger","Fremd",look);
		stranger.p=u.p;
		{Var t2_=stranger.d.bag;t2_[0]=9;}
		{Var t3_=stranger.d.bag;t3_[2]=9;}
		use(stranger);
		check(d.build_==3&&T(d.yard.is_empty()),"Fremde ohne Crew können nicht mitbauen");
		{Var t4_=d.bag;t4_[0]=maxi(d.bag[0],2);}
		{Var t5_=d.bag;t5_[2]=maxi(d.bag[2],3);}
		use(u);
		check(d.build_==SimBook.BUILT&&In(12,d.medals),"Stapellauf und Erfolg");
		check(sea.can_board(u,1),"Fertiges Boot ist betretbar");
		sea.command(1,"helm");
		check(u.helm_,"Ruder übernommen");
		// Alte Spielstände ohne Bauphase bleiben segelbereit.
		Var old=SimBook.hero("Alt",look);
		old.erase("build");
		old.erase("yard");
		{Var t6_=sea.profiles;t6_["oldtimer"]=old;}
		Var w=sea.join(4,"oldtimer","Alt",look);
		check(w.d.build_==SimBook.BUILT&&T(sea.can_board(w,4)),"Alte Spielstände behalten ihr Boot");
		print("SHIPYARD ",(fails==0?((Var)"PASS"):((Var)"FAIL")),", errors=",fails);
		quit(fails);
		return default;
	}
}
}
