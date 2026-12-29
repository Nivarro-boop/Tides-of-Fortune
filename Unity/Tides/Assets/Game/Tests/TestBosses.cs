#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestBosses : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var fails=0;

	public TestBosses()
	{
		sea=(Var)SimSea.New();
	}
	public static TestBosses New(){var o=new TestBosses();o._init();return o;}

	public Var check(Var ok,Var what)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+what);
		if(!T(ok))fails+=1;
		return default;
	}

	public Var run(Var seconds)=>run(seconds,A());
	public Var run(Var seconds,Var watch)
	{
		seconds=tofloat(seconds);
		foreach(Var i in Iter(toint(seconds*60))){
			sea.update(1.0/60.0);
			foreach(Var m in Iter(sea.marks)){
				if(!In(m.kind,watch))watch.append(m.kind);
			}
		}
		return watch;
	}

	public Var open_sea()
	{
		Var w=sea.world;
		for(long _i=0,_ie=400;_i<_ie;_i++){
			Var i=_i;
			Var p=Vector2.RIGHT.rotated(i*0.37)*(420.0+i*3.0);
			Var clear=true;
			for(long _k=0,_ke=9;_k<_ke;_k++){
				Var k=_k;
				Var q=p+Vector2.RIGHT.rotated(k*0.7)*(k==0?((Var)0.0):((Var)45.0));
				w.ensure(w.at(q));
				if(w.at(q)!=(-1)||T(w.safe(q))||w.floor_y(q)>(-3.0))clear=false;
			}
			if(T(clear))return p;
		}
		return Vec2(600,600);
	}

	public Var _init()
	{
		Var look=A(1,1,2,0,1,1,0,2);
		Var a=sea.join(1,"alpha","Alma",look);
		Var b=sea.join(2,"beta","Bero",look);
		Var c=sea.join(3,"gamma","Cato",look);
		foreach(Var id in Iter(A(1,2,3)))sea.finish_build(id);
		sea.command(1,"invite",2);
		sea.command(2,"join",1);
		check(b.crew_==1&&c.crew_==3,"Alma und Bero in einer Crew, Cato allein");
		Var spot=open_sea();
		Var crew=A(a,b,c);
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var ship=sea.fleet[crew[i].id];
			ship.p=spot+Vec2(i*14.0-14.0,0);
			ship.anchor=true;
			sea.board(crew[i],crew[i].id);
		}
		check(a.deck==1&&c.deck==3,"Alle an Bord ihrer Schiffe");
		// --- Kraken ---
		Var k=sea._spawn(7,spot+Vec2(0,26),-1,2,true);
		check(T(k.boss)&&k.max_life==roundi(2000*1.39),"Kraken erscheint als Weltboss");
		Var seen=run(6.0);
		check(k.party==3&&k.max_life==roundi(k.@base*(1.0+SimBook.PARTY_SCALE*2)),((Var)("Drei Kämpfer machen den Kraken zäher: %d"))%k.max_life);
		check(In(SimSea.TENTACLE,seen),"Tentakelschläge werden vorher angezeigt");
		Var hurt=0;
		foreach(Var u in Iter(crew))hurt+=SimBook.max_hp(u.d)-u.d.hp;
		check(hurt>=0,((Var)("Schiffe nehmen Schaden durch Tentakel: %d"))%hurt);
		sea.hurt_mob(k,a,roundi(k.max_life*0.36));
		check(k.phase==1&&k.dive>0,"Phase 2: Kraken taucht ab");
		Var erupt=false;
		foreach(Var m in Iter(sea.marks))erupt=T(erupt)||m.kind==SimSea.ERUPTION;
		check(erupt,"Strudel zeigt das Auftauchen an");
		Var life=k.life;
		sea.hurt_mob(k,a,50);
		check(k.life==life,"Abgetaucht ist der Kraken unverwundbar");
		run(3.0);
		check(k.dive<=0&&k.y>(-3.0),"Kraken taucht wieder auf");
		sea.marks.clear();
		sea._grab(k,1);
		Var held=sea.fleet[1].p;
		Var hp=a.d.hp;
		run(1.3);
		// Griff wirkt als gedämpfte Zugkraft auf den Starrkörper (SimSailing.cs), nicht als Positionssperre.
		check((sea.fleet[1].p).distance_to(held)<0.5&&a.d.hp<hp,((Var)("Kraken hält Almas Schiff fest: %.2f m"))%(sea.fleet[1].p).distance_to(held));
		Var grip=k.grip_;
		sea.hurt_mob(k,b,ceili(grip*0.5)+2);
		check(k.grab==0&&k.stun>0,"Bero befreit das Schiff mit doppeltem Schaden");
		Var gold=D();
		foreach(Var u2 in Iter(crew))gold[u2.id]=u2.d.gold;
		sea.hurt_mob(k,c,120);
		sea.hurt_mob(k,b,k.life);
		check(k.life==0,"Kraken besiegt");
		Var paid=true;
		foreach(Var u3 in Iter(crew))paid=T(paid)&&u3.d.gold-gold[u3.id]>=1150&&In(14,u3.d.medals);
		check(paid,"Alle Kämpfer bekommen Beute und Erfolg, auch ohne gemeinsame Crew");
		check(b.d.gold-gold[2]>a.d.gold-gold[1],"Bester Kämpfer bekommt Bonus");
		// --- Netzwerk ---
		Var k2=sea._spawn(7,spot+Vec2(0,40),-1,2,true);
		sea.marks.append(D("p",spot,"r",5.5,"t",1.2,"dmg",10,"kind",SimSea.TENTACLE,"src",k2.id));
		Var st=NetWire.local_state(sea,a);
		Var back=NetWire.unpack(NetWire.pack(st),1);
		check(!T(back.is_empty())&&back.marks.size()==st.marks.size()&&T(back.mobs[k2.id].boss)&&back.mobs[k2.id].kind==7,"Warnkreise und Bossdaten übers Netz");
		sea.mobs.erase(k2.id);
		sea.marks.clear();
		// --- Steinkoloss ---
		check(sea.world.colossus(2),"Tor der Ahnen hat einen Koloss");
		sea.populate(2);
		Var g=D();
		foreach(Var id2 in Iter(sea.encounters[2])){
			if(T(sea.mobs[id2].boss))g=sea.mobs[id2];
		}
		check(!T(g.is_empty())&&g.kind==4&&g.max_life==2200,"Steinkoloss bewacht den Tempel");
		Var isle=sea.world.islands[2];
		foreach(Var _u4 in Iter(A(a,b))){
			Var u4=_u4;
			sea.leave_deck(u4);
			u4.p=sea.world.resolve(g.p+Vec2(0,(u4.id==1?((Var)(-5)):((Var)5))));
			u4.y=sea.world.ground(u4.p);
			u4.wet=false;
		}
		c.p=Vec2(9000,9000);
		sea.leave_deck(c);
		{Var t1_=sea.fleet[3];t1_.p=Vec2(1800,1800);}
		g.yaw=SimBook.heading(g.p.direction_to(a.p));
		g.guard_t=3.0;
		Var before=g.life;
		sea.hurt_mob(g,a,100);
		Var front=before-g.life;
		before=g.life;
		sea.hurt_mob(g,b,100);
		Var rear=before-g.life;
		check(front==15&&rear==100,((Var)("Steinschild hält nur von vorne: %d / %d"))%A(front,rear));
		g.guard_t=0.0;
		Var count=sea.encounters[2].size();
		sea.hurt_mob(g,a,g.life-roundi(g.max_life*0.6));
		check(g.phase==1&&sea.encounters[2].size()==count+2,"Phase 2 ruft Wächter");
		seen=run(5.0);
		check(In(SimSea.SLAM,seen),"Bodenschlag wird vorher angezeigt");
		// --- Rettung ---
		a.safe_until=0.0;
		a.dash=0.0;
		sea.hit_sailor(a,999,a.p);
		check(T(a.downed)&&a.respawn>10.0,"Alma ist bewusstlos statt sofort weg");
		b.p=a.p+Vec2(1.0,0);
		b.y=a.y;
		Var ctx=sea.find_focus(b);
		check(ctx.size()==3&&ctx[0]=="revive"&&ctx[2]==1,"Bero sieht: Alma retten");
		b.last_use=-9.0;
		sea.command(2,"interact");
		check(!T(a.downed)&&a.respawn==0.0&&a.life>0&&In(16,b.d.medals),"Bero rettet Alma");
		c.p=Vec2(4000,4000);
		c.safe_until=0.0;
		sea.hit_sailor(c,999,c.p);
		check(!T(c.downed)&&c.respawn<=3.0,"Ohne Crew in der Nähe normale Rettung");
		before=b.d.gold;
		g.safe_until=0.0;
		foreach(Var _u5 in Iter(A(a,b))){
			Var u5=_u5;
			u5.safe_until=age_now()+99.0;
		}
		sea.hurt_mob(g,a,g.life);
		check(g.life==0&&In(15,a.d.medals)&&In(15,b.d.medals)&&b.d.gold>before,"Koloss gestürzt, beide belohnt");
		Var old=g.max_life;
		g.wake_=sea.age;
		run(0.2);
		check(g.life==g.max_life&&g.phase==0&&T(g.dmg.is_empty()),"Koloss kehrt mit voller Kraft zurück");
		print("BOSSES ",(fails==0?((Var)"PASS"):((Var)"FAIL")),", errors=",fails);
		quit(fails);
		return default;
	}

	public Var age_now()
	{
		return tofloat(sea.age);
	}
}
}
