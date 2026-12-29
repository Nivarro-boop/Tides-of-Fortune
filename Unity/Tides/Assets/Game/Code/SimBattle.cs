#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public partial class SimBattle : SimVoyage
{
	public static readonly Var SAILING=A(1,2,6);
	public const long SLAM=0;
	public const long TENTACLE=1;
	public const long ERUPTION=2;
	public const long GRIP=3;
	// Umriss-Stützstellen entlang des Rumpfs (Anteil der Länge, Bug negativ).
	public static readonly Var HULL_SAMPLES=A(-0.468,-0.40,-0.32,-0.24,-0.15,-0.05,0.05,0.15,0.25,0.34,0.425);
	public const double RAM_RESTITUTION=0.25;
	public const double RAM_FRICTION=0.35;
	// Schiff gegen Schiff (fester Schritt, nach dem Segelschritt). Spielerschiffe sind Starrkörper mit Masse und
	// Trägheit aus der Simulation; NPC-Segler fahren gesteuert und erhalten den Stoß als Versatz, der abklingt.
	// Grobtest: Abstand, dann Hüllquader (Trennachsen), erst danach der Umrissvergleich.
	public const double RAM_DRAG=1.2;
	// PvE and PvP resolve on the host. Clients send an aim angle and button states only.
	public Var rounds=A();
	public Var encounters=D();
	public Var respawns=D();
	public Var mob_seq=0;
	public Var active_zones=D();
	public Var last_mob_step=0.0;
	// Warnkreise der Bosse: Schlag, Tentakel, Strudel und Griff.
	public Var marks=A();
	public Var _outlines=D();
	public Var contact_count=0;
	public Var _near_npcs=A();
	public Var _near_timer=0.0;
	public Var _pushed=D();

	public SimBattle()
	{
	}
	public static new SimBattle New()=>new SimBattle();

	public Var _spawn(Var kind,Var pos,Var home,Var rank)=>_spawn(kind,pos,home,rank,((Var)false),((Var)false));
	public Var _spawn(Var kind,Var pos,Var home,Var rank,Var special)=>_spawn(kind,pos,home,rank,special,((Var)false));
	public Var _spawn(Var kind,Var pos,Var home,Var rank,Var special,Var boss)
	{
		kind=toint(kind);home=toint(home);rank=toint(rank);special=tobool(special);boss=tobool(boss);
		mob_seq+=1;
		boss=T(boss)||kind==7;
		Var hull=clampi(rank-1+(kind==6?((Var)1):((Var)0)),0,5);
		Var hp=roundi(A(54,124,91,460,115,42,270,2000)[kind]*(1.0+(rank-1)*0.39));
		if(kind==3&&T(special))hp=roundi(hp*1.35);
		if(T(boss)&&kind==4)hp=roundi(2200*(1.0+(rank-1)*0.39));
		Var npc=D("id",-mob_seq,"p",pos,"y",0.0,"yaw",rng.randf()*TAU,"kind",kind,"hull",hull,"life",hp,"max_life",hp,"home",home,"start",pos,"rank",rank,"special",special,"last",age,"dest",pos,"danger",0,"delay",0.8,"action",0.0,"speed",0.0,"boarded",0,"hit",0.0,"t",0.0,"rage",0,"stun",0.0,"lock",0,"counter",0.0,"wander",0.0,"cool",0.0,"wake",age,"boss",boss,"base",hp,"party",1,"dmg",D(),"phase",0,"grab",0,"grip",0.0,"grab_t",0.0,"hold",Vector2.ZERO,"guard_t",0.0,"dive",0.0,"surface",pos,"turns",0,"tick",0.0,"fight",-99.0);
		_settle(npc);
		mobs[npc.id]=npc;
		return npc;
	}

	// Höhe am aktuellen Ort: Schiffe und Seeungeheuer auf dem Wasserspiegel, alle anderen auf dem Boden.
	public Var _settle(Var n)
	{
		n.y=(In(n.kind,A(1,2,3,6,7))?((Var)0.0):world.ground(n.p));
		return default;
	}

	public Var populate(Var home)
	{
		home=toint(home);
		world.ensure(home);
		Var a=world.islands[home];
		Var rank=a.risk;
		Var ids=A();
		if(a.kind!=0){
			Var count=2+toint(rank/2.0);
			foreach(Var i in Iter(count)){
				Var angle=a.phase+i*2.7;
				// Abstand zum Dorf halten.
				for(long _k=0,_ke=12;_k<_ke;_k++){
					Var k=_k;
					if(((a.p+Vector2.RIGHT.rotated(angle)*a.r*0.43)).distance_to(a.plaza)>SimChart.VILLAGE_EDGE+6.0)break;
					angle+=0.5;
				}
				Var start=a.p+Vector2.RIGHT.rotated(angle)*a.r*0.43;
				Var kind=(a.kind==4?((Var)5):(i==0&&In(a.kind,A(1,3,5))?((Var)4):((Var)0)));
				Var guarding=T(a.has("camp"))&&i<2;
				if(T(guarding)){
					start=a.camp+Vec2((i==0?((Var)(-1.91)):((Var)1.91)),0.54);
					kind=0;
				}
				Var enemy=_spawn(kind,world.resolve(start),home,rank);
				if(T(guarding))enemy.sentry=true;
				ids.append(enemy.id);
			}
			if(T(colossus_home(home))){
				Var spot=world.resolve(a.p+Vector2.RIGHT.rotated(a.phase+PI)*a.r*0.3);
				ids.append(_spawn(4,spot,home,rank,false,true).id);
			}
		}
		Var loc=world.patrol_point(home);
		if(home==0||!T(world.safe(loc)))ids.append(_spawn(world.patrol_kind(home),loc,home,rank).id);
		foreach(Var i2 in Iter(ids.size())){
			Var due=respawns.get(home*100+i2,0.0);
			respawns.erase(home*100+i2);
			if(due>age){
				{Var t1_=mobs[ids[i2]];t1_.life=0;}
				{Var t2_=mobs[ids[i2]];t2_.wake_=due;}
			}
		}
		encounters[home]=ids;
		return default;
	}

	public Var stream_encounters()
	{
		Var current=D();
		foreach(Var u in Iter(players.values())){
			foreach(Var i in Iter(world.near_islands(u.p,368.0))){
				current[i]=true;
				if(!T(encounters.has(i))&&T(world.ready(i)))populate(i);
			}
		}
		foreach(Var zone in Iter(encounters.keys())){
			if(In(zone,current))continue;
			Var active=false;
			foreach(Var i2 in Iter(encounters[zone])){
				Var n=mobs[i2];
				foreach(Var u2 in Iter(players.values())){
					if(u2.p.distance_squared_to(n.p)<210*210){
						active=true;
						break;
					}
				}
				if(T(active))break;
			}
			if(T(active))continue;
			// Besiegte Gegner bleiben besiegt, auch wenn die Insel zwischendurch entladen wird.
			foreach(Var i3 in Iter(encounters[zone].size())){
				Var n2=mobs[encounters[zone][i3]];
				if(n2.life<=0&&n2.wake_>age&&!T(n2.special))respawns[zone*100+i3]=n2.wake_;
				mobs.erase(n2.id);
			}
			encounters.erase(zone);
		}
		return default;
	}

	public Var colossus_home(Var home)
	{
		home=toint(home);
		return tobool(world.colossus(home));
	}

	public Var _fatal(Var u,Var msg)=>_fatal(u,msg,((Var)false));
	public Var _fatal(Var u,Var msg,Var homeward)
	{
		homeward=tobool(homeward);
		Var sunk=msg=="Das Schiff ist gesunken";
		if(u.respawn>0){
			if(T(sunk)&&T(u.downed)){
				u.downed=false;
				u.respawn=minf(u.respawn,3.0);
				leave_deck(u);
			}
			return default;
		}
		Var helpers=(T(sunk)||T(homeward)?A():crew_near(u,70.0));
		Var rescue_=!T(helpers.is_empty());
		u.gun=0;
		Var arena=(In(u.deck,mobs)?mobs[u.deck]:D());
		if(T(rescue_)&&In(u.deck,fleet)&&T(friendly(u.id,u.deck))){
			if(T(u.helm_))release(u);
		}
		else {leave_deck(u);}
		u.downed=rescue_;
		u.respawn=(T(rescue_)?((Var)15.0):((Var)3.0));
		u.life=0;
		{Var t3_=u.d;t3_.scars+=1;}
		u.input_=Vector2.ZERO;
		u.mask=0;
		u.powder=false;
		u.state_=10;
		u.v=Vector2.ZERO;
		u.vy=0;
		u.guard=false;
		u.wet=false;
		u.depth=false;
		mark(u);
		effect("smoke",u.p,u.y);
		if(T(rescue_)){
			note(u.id,msg+" · Deine Crew kann dich mit E retten","hurt");
			foreach(Var mate in Iter(helpers))note(mate.id,u.d.name_+" ist bewusstlos · Hilf mit E!","hurt");
		}
		else {note(u.id,msg+" · Rettung in 3 Sekunden","hurt");}
		_duel_fallen(u,arena);
		return default;
	}

	// Crewmitglied am Boden wieder auf die Beine bringen.
	public Var rescue(Var u,Var id)
	{
		id=toint(id);
		Var v=players.get(id,D());
		if(T(v.is_empty())||!T(v.downed)||v.respawn<=0||!T(friendly(u.id,id))||u.p.distance_to(v.p)>3.0)return default;
		v.downed=false;
		v.respawn=0.0;
		v.life=roundi(SimBook.vitality(v.d)*0.45);
		v.stamina=60.0;
		v.air=100.0;
		v.state_=0;
		v.safe_until=age+2.5;
		v.last_hit=age;
		effect("heal",v.p,v.y+0.5);
		_award(u,16);
		reward(u,0,40,v.d.name_+" gerettet");
		note(v.id,u.d.name_+" hat dich gerettet!","award");
		mark(v);
		return default;
	}

	public Var revive(Var u)
	{
		u.respawn=0.0;
		u.downed=false;
		if(u.deck!=0)leave_deck(u);
		u.life=SimBook.vitality(u.d);
		u.stamina=100.0;
		u.air=100.0;
		u.p=world.spawn(u.d.home);
		u.y=SimBook.PIERY;
		u.state_=0;
		u.safe_until=age+7.0;
		u.on_floor=true;
		u.last_hit=age;
		mark(u);
		return default;
	}

	public Var hit_sailor(Var u,Var damage,Var origin)=>hit_sailor(u,damage,origin,((Var)0));
	public Var hit_sailor(Var u,Var damage,Var origin,Var source)
	{
		damage=toint(damage);source=toint(source);
		if(u.respawn>0||u.safe_until>age||u.dash>0)return default;
		if(source>0&&(!T(pvp)||T(allied(u.id,source))||T(world.safe(players[source].p))))return default;
		if(source!=0&&T(world.safe(u.p)))return default;
		Var n=(T(relaxed)?ceili(damage*0.5):damage);
		if(u.d.gear[1]==11)n=roundi(n*0.72);
		if(T(u.guard)&&u.stamina>=8&&SimBook.fwd(u.yaw).dot(u.p.direction_to(origin))>0.1){
			u.stamina=maxf(0,u.stamina-8.0);
			n=ceili(n*0.18);
			effect("block",u.p,u.y+1);
		}
		u.life=maxi(0,u.life-n);
		u.last_hit=age;
		effect("hurt",u.p,u.y+1,n);
		if(u.life<=0){
			_fatal(u,"Kampfunfähig");
			if(source>0&&In(source,players))note(source,"Du hast "+u.d.name_+" besiegt.","award");
		}
		return default;
	}

	public Var hit_ship(Var ship,Var damage)=>hit_ship(ship,damage,((Var)0));
	public Var hit_ship(Var ship,Var damage,Var source)
	{
		damage=toint(damage);source=toint(source);
		Var owner=players[ship.id];
		if(T(world.safe(ship.p))||(source>0&&(!T(pvp)||T(allied(ship.id,source))||T(world.safe(players[source].p)))))return default;
		if(T(relaxed))damage=ceili(damage*0.5);
		ship.last_hit=age;
		{Var t4_=owner.d;t4_.hp=maxi(0,owner.d.hp-damage);}
		effect("wood",ship.p,1,damage);
		mark(owner);
		if(owner.d.hp>0)return default;
		{Var t5_=owner.d;t5_.sunk+=1;}
		Var sunk_at=ship.p;
		effect("sink",sunk_at,0.2);
		foreach(Var u in Iter(players.values())){
			if(u.deck==ship.id)_fatal(u,"Das Schiff ist gesunken");
		}
		{Var t6_=owner.d;t6_.hp=maxi(35,toint(SimBook.max_hp(owner.d)*0.63));}
		spawn_boat(owner,owner.d.home);
		note(owner.id,"Die Werft hat dein Schiff geborgen.","hurt");
		if(In(source,players))note(source,"Schiff versenkt.","award");
		return default;
	}

	public Var grapple(Var u)
	{
		Var target=grapple_target(u);
		if(target>=0)return default;
		Var boat=fleet[u.deck];
		boat.sail_=0;
		boat.body.set_area(0);
		{Var t7_=boat.body;t7_.order=0;}
		if(!T(boat.anchor)&&!T(boat.line_)&&boat.winch==0)anchor_order(boat);
		board(u,target);
		return default;
	}

	// Vom gegnerischen Deck zurück aufs eigene Schiff, wenn es noch in der Nähe liegt.
	public Var _back_aboard(Var f)
	{
		leave_deck(f);
		Var back=(T(can_board(f,f.return_ship))&&In(f.return_ship,fleet)?f.return_ship:f.id);
		if(T(can_board(f,back))&&f.p.distance_to(fleet[back].p)<42.0)board(f,back);
		f.return_ship=0;
		return default;
	}

	public virtual Var defeat(Var n,Var u)
	{
		n.life=0;
		Var taken=T(n.get("struck",false))&&u.deck==n.id&&T(capture(n,u));
		if(T(n.boss)){
			_boss_down(n,u);
			return default;
		}
		n.wake_=age+(In(n.kind,A(3,6))?((Var)170.0):((Var)70.0));
		Var ship=In(n.kind,SAILING);
		Var boarded=T(ship)&&u.deck==n.id;
		if(T(boarded)){
			Var prize=u.d.prize;
			prize[9]+=2+n.rank;
			prize[(n.kind==2?((Var)5):((Var)16))]+=2+n.rank;
			prize[(n.kind==2?((Var)6):((Var)7))]+=1+n.rank;
			if(n.kind==6)prize[12]+=1;
			{Var t8_=u.d;t8_.raids+=1;}
			mark(u);
			note(u.id,"Laderaum übernommen · Ladung unter I → Beute","award");
		}
		// Kapitulation: Die gestrichene Flagge bringt ein Viertel mehr Beute und eine Kiste extra.
		Var struck=T(boarded)&&T(n.get("struck",false));
		if(T(struck)){{Var t9_=u.d.prize;t9_[9]+=1+n.rank;}}
		n.erase("crew");
		n.erase("duel");
		n.erase("cap");
		n.struck=false;
		Var amount=roundi(A(24,127,68,580,59,17,290)[n.kind]*(1.0+n.rank*0.23)*(T(boarded)?((Var)1.55):((Var)1.0))*(T(struck)?((Var)1.25):((Var)1.0)));
		Var gain=roundi(A(23,90,35,390,48,16,175)[n.kind]*(1.0+n.rank*0.20));
		foreach(Var _f in Iter(players.values())){
			Var f=_f;
			if(f.deck==n.id)_back_aboard(f);
			if(!T(friendly(f.id,u.id))||f.p.distance_to(n.p)>100)continue;
			if(T(n.has("captain"))&&!In(n.home,f.d.captains)){
				f.d.captains.append(n.home);
				note(f.id,str(n.home),"victory");
				{Var t10_=f.d;t10_.boss+=1;}
				reward(f,220,130,"Kopfgeld · "+SimBook.CAPTAINS[n.captain]);
			}
			{Var t11_=f.d;t11_.kills+=1;}
			if(n.kind==3){
				{Var t12_=f.d;t12_.boss+=1;}
				track(f,5);
				put(f,12,2);
				_award(f,7);
			}
			else if(T(ship)){
				{Var t13_=f.d;t13_.sea_wins+=1;}
				_award(f,3);
				if(n.kind==2){
					{Var t14_=f.d.rep;t14_[0]=maxi(0,f.d.rep[0]-8);}
					note(f.id,"Handelsschiff angegriffen · Ruf bei der Korallengilde gesunken");
				}
				else {track(f,2);}
				put(f,1,2+n.rank);
				put(f,9,2);
				if(T(boarded))put(f,15,1);
				if(n.kind==6)put(f,12,1);
			}
			else{
				track(f,4);
				put(f,rng.randi_range(0,3),2);
			}
			reward(f,amount,gain,SimBook.ENEMIES[n.kind]+(T(taken)?((Var)(" erobert")):T(struck)?((Var)(" ergibt sich")):(T(boarded)?((Var)(" geentert")):((Var)(" besiegt")))));
			if(T(n.has("sentry"))&&camp_watch(n.home)==0)note(f.id,"Das Schmugglerlager ist frei · Mit E ausrauben","award");
		}
		if(!T(taken))effect((T(ship)||n.kind==3?((Var)"sink"):((Var)"smoke")),n.p,n.y);
		return default;
	}

	public Var hurt_mob(Var n,Var u,Var damage)
	{
		damage=toint(damage);
		if(n.life<=0||(T(world.safe(n.p))&&In(n.kind,SAILING)))return default;
		if(T(n.boss)){
			if(n.dive>0)return default;
			if(n.kind==4&&n.guard_t>0&&SimBook.fwd(n.yaw).dot(n.p.direction_to(u.p))>0.15){
				damage=maxi(1,roundi(damage*0.15));
				effect("block",n.p,n.y+2.6);
				if(age-u.get("hint",-99.0)>5.0){
					u.hint=age;
					note(u.id,"Steinschild! Greif den Koloss von hinten an.","hurt");
				}
			}
			{Var t15_=n.dmg;t15_[u.uid]=n.dmg.get(u.uid,0)+damage;}
			if(n.grab!=0){
				n.grip_-=damage*(u.deck==n.grab?((Var)1.0):((Var)2.0));
				if(n.grip_<=0)_release(n,true);
			}
		}
		n.life=maxi(0,n.life-damage);
		n.hit=0.22;
		n.fight=age;
		n.hurt_at=age;
		n.danger=u.id;
		if(!T(n.boss))n.stun=0.12;
		n.rage=1;
		effect((In(n.kind,SAILING)?((Var)"wood"):((Var)"strike")),n.p,n.y+(T(n.boss)?((Var)2.4):((Var)1.1)),damage);
		if(n.life==0)defeat(n,u);
		else if(T(n.boss))_boss_phase(n);
		else if(In(n.kind,SAILING)&&n.life<=n.max_life*SimBook.GRAPPLE_RATIO){
			if(n.life+damage>n.max_life*SimBook.GRAPPLE_RATIO)note(u.id,"Gegner manövrierunfähig · Nähere dich zum Entern!","award");
			n.speed=0;
		}
		return default;
	}

	public Var attack(Var u)
	{
		if(u.respawn>0||T(u.guard)||u.dash>0)return default;
		if(In(u.deck,fleet)){
			// Kanonen feuern nur bemannt: erst an ein Geschütz gehen (E).
			if(u.gun>0)fire(u);
			else if(u.shot_<=0&&age-u.get("gun_nag",-99.0)>4.0){
				u.gun_nag=age;
				note(u.id,"5   Zum Geschütz wechseln   ·   Dann mit Linksklick feuern");
			}
			return default;
		}
		if(u.attack_>0||u.stamina<4)return default;
		if(T(u.handgun)&&u.deck==0){
			if(T(u.wet)||In(u.state_,A(5,6,9,10)))return default;
			if(T(world.safe(u.p))){
				u.attack_=0.9;
				return note(u.id,"Sicherer Hafen · Die Handkanone bleibt gesichert.");
			}
			u.attack_=1.18;
			u.act=0.29;
			u.stamina-=4.0;
			Var aim=SimBook.fwd(u.yaw_input);
			Var victim=SimBook.northstar(world,mobs,u.p,u.y,aim);
			if(!T(victim.is_empty()))aim=u.p.direction_to(victim.p);
			effect("northstar",u.p+aim*1.12,u.y+1.34,SimBook.heading(aim));
			if(!T(victim.is_empty()))hurt_mob(victim,u,34+u.d.skills[0]*3);
			return default;
		}
		u.attack_=0.45;
		u.act=0.29;
		u.stamina=maxf(0,u.stamina-3.0);
		u.swing=(u.swing+1)%3;
		u.emote=0.0;
		Var hit=SimBook.melee(u.d)+(u.swing==2?((Var)8):((Var)0));
		Var dir=SimBook.fwd(u.yaw_input);
		effect("slash",u.p,u.y+1.0,u.yaw_input);
		if(u.deck<0&&T(mobs.has(u.deck))){
			Var n=mobs[u.deck];
			// Ziel an Deck: wer am besten in Schlagrichtung steht. Matrosen bis 2,3 m, der Kapitän bis 3,7 m
			// (ohne Matrosen in Reichweite trifft jeder Hieb in seiner Nähe den Kapitän).
			Var best=-0.3;
			Var pick=-2;
			if(T(n.has("crew"))&&!T(n.get("struck",false))){
				foreach(Var i in Iter(n.crew_.size())){
					if(n.crew_[i].hp<=0)continue;
					Var spot=SimBook.hand_at(n,i);
					Var gap=u.p.distance_to(spot);
					if(gap>2.3)continue;
					Var score=(gap>0.3?dir.dot(u.p.direction_to(spot)):((Var)1.0));
					if(score>best){
						best=score;
						pick=i;
					}
				}
			}
			if(pick>=0){
				_hit_hand(n,pick,u,hit);
				return default;
			}
			// Solange die Mannschaft steht, hält sich der Kapitän zurück. Danach entscheidet das Duell.
			Var cap=SimBook.captain_at(n);
			Var reach2=u.p.distance_to(cap);
			if(T(n.has("duel"))&&reach2<2.9&&(reach2<0.5||dir.dot(u.p.direction_to(cap))>0.1)){
				_duel_hit(n,u,(int)hit.I);
				return default;
			}
		}
		Var targets=0;
		foreach(Var n2 in Iter(mobs.values())){
			if(n2.life<=0||In(n2.kind,SAILING))continue;
			Var diff=n2.p-u.p;
			Var reach=(n2.kind==3?((Var)24.0):(n2.kind==7?((Var)44.0):(T(n2.boss)?((Var)15.0):((Var)9.0))));
			if(diff.length_squared()>reach||absf(u.y-n2.y)>(T(n2.boss)?((Var)4.0):((Var)2.6)))continue;
			if(diff.length_squared()<1.9||diff.normalized().dot(dir)>(-0.18)){
				hurt_mob(n2,u,hit);
				targets+=1;
			}
			if(targets>=3)break;
		}
		if(T(pvp)&&!T(world.safe(u.p))){
			foreach(Var other in Iter(players.values())){
				if(other.id==u.id||other.p.distance_squared_to(u.p)>8||absf(other.y-u.y)>2.1)continue;
				if(dir.dot(u.p.direction_to(other.p))>=(-0.1))hit_sailor(other,hit,u.p,u.id);
			}
		}
		return default;
	}

	// Batterie einer Seite abfeuern. Am Geschütz (u.gun) die Seite dieses Geschützes, sonst die Seite, die dem
	// Zielkurs am nächsten liegt. Rohrerhöhung u.elev bestimmt Flugzeit und Weite; ein Ziel nahe dem Fadenkreuz wird
	// vorgehalten und auf seine Entfernung eingestellt (milde Zielhilfe).
	public Var fire(Var u)
	{
		Var ship=fleet[u.deck];
		Var owner=players[ship.id];
		Var hull=owner.d.hull_;
		Var side=1;
		Var origin=ship.p;
		if(u.gun>0&&u.gun<=SimBook.gun_stations(hull).size()){
			side=SimBook.gun_stations(hull)[u.gun-1][0];
			origin=SimBook.gun_muzzle(hull,u.gun-1,ship.p,ship.yaw);
		}
		else {side=(angle_difference(ship.yaw,u.yaw_input)>=0.0?((Var)1):((Var)(-1)));}
		Var slot=(side<0?((Var)0):((Var)1));
		if(ship.reload[slot]>0||u.shot_>0)return default;
		if(T(world.safe(ship.p))){
			if(u.shot_<=0)note(u.id,"Sicherer Hafen · Kanonen ruhen.");
			u.shot_=1.5;
			return default;
		}
		Var heading=SimBook.gun_aim(ship.yaw,side,u.yaw_input);
		// Alle Rohre der Breitseite laufen auf einen Einschlagpunkt zusammen: Rohrerhöhung bestimmt die Weite,
		// eine milde Zielhilfe übernimmt den Vorhalt, wenn ein Ziel nahe am Visier liegt.
		Var impact=origin+SimBook.fwd(heading)*SimBook.BALL_SPEED*SimBook.gun_time(u.elev);
		Var @lock=SimBook.gun_lock(world,mobs,ship.p,ship.yaw,side,heading);
		if(@lock!=Vector2.INF)impact=@lock;
		{Var t16_=ship.reload;t16_[slot]=SimBook.GUN_RELOAD*(In(2,owner.d.hands)?((Var)0.8):((Var)1.0));}
		ship.fire_=maxf(ship.fire_,ship.reload[slot]);
		u.shot_=0.25;
		u.act=0.3;
		Var amount=roundi(SimBook.damage(owner.d)*(T(u.powder)?((Var)1.7):((Var)1.0)));
		u.powder=false;
		Var stations=SimBook.gun_stations(hull).filter(Lam(_q11=>{Var g=Arg(_q11,0);return (Var)(g[0]==side);}));
		Var barrels=stations.size();
		foreach(Var i in Iter(barrels)){
			Var muzzle=ship.p+((stations[i][1]+Vec2(side*0.75,0.0))).rotated(ship.yaw);
			Var power=floori(tofloat(amount)/barrels)+toint(i<amount%barrels);
			Var path=impact-muzzle;
			Var time=maxf(path.length(),6.0)/SimBook.BALL_SPEED;
			Var dir=path.normalized().rotated((i-0.5*(barrels-1))*0.004);
			if(path.length()<0.5)dir=SimBook.fwd(heading);
			_round(u.id,muzzle,dir,maxi(1,power),SimBook.BALL_SPEED,time,SimBook.arc_height(time));
			effect("blast",muzzle,1.35,SimBook.heading(dir),(i==0?str(ship.id):((Var)"")));
		}
		if(T(ship.has("body"))){
			// The guns kick back: the hull heels away from the broadside.
			Var rig=ship.body;
			rig.vertical-=Vec3(side*(0.07+0.025*barrels),0.0,0.0);
			rig.vel-=SimBook.fwd(heading)*(0.12*barrels/SimBook.LENGTH[hull]);
		}
		return default;
	}

	public Var _round(Var owner,Var pos,Var dir,Var damage,Var speed,Var duration)=>_round(owner,pos,dir,damage,speed,duration,((Var)1.5));
	public Var _round(Var owner,Var pos,Var dir,Var damage,Var speed,Var duration,Var arc)
	{
		owner=toint(owner);damage=toint(damage);speed=tofloat(speed);duration=tofloat(duration);arc=tofloat(arc);
		if(rounds.size()>=256)return default;
		sequence+=1;
		rounds.append(D("id",sequence,"owner",owner,"p",pos,"v",dir*speed,"d",damage,"ttl",duration,"max",duration,"y",1.5,"h",arc));
		return default;
	}

	public Var shots(Var dt)
	{
		dt=tofloat(dt);
		for(long _i=L(rounds.size()-1),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			Var ball=rounds[i];
			ball.ttl-=dt;
			ball.p+=ball.v*dt;
			ball.y=1.35+sin((1.0-ball.ttl/ball.max_)*PI)*ball.get("h",1.5);
			Var stop=false;
			Var source=players.get(ball.owner_,D());
			// Hohe Bögen fliegen über Rümpfe hinweg: getroffen wird nur nahe Abschuss und Einschlag.
			if(!T(source.is_empty())&&ball.y<3.4){
				foreach(Var n in Iter(mobs.values())){
					if(n.life<=0||!In(n.kind,A(1,2,3,6,7))||n.dive>0)continue;
					Var d2=n.p.distance_squared_to(ball.p);
					if(d2>210.0)continue;
					Var impact=(In(n.kind,SAILING)?((Var)(distance_to_deck(ball.p,n.id)<0.37)):((Var)(d2<(n.kind==3?((Var)(3.9*3.9)):((Var)(6.4*6.4))))));
					if(T(impact)){
						hurt_mob(n,source,ball.d);
						stop=true;
						break;
					}
				}
			}
			if(!T(stop)&&(ball.owner_<0||(T(pvp)&&!T(source.is_empty())&&ball.y<3.4))){
				foreach(Var boat in Iter(fleet.values())){
					if(T(allied(ball.owner_,boat.id)))continue;
					if(boat.p.distance_squared_to(ball.p)>210)continue;
					if(distance_to_deck(ball.p,boat.id)<0.37){
						if(T(boat.has("body")))boat.body.jolt(ball.v*0.05,boat.yaw,0.7);
						hit_ship(boat,ball.d,ball.owner_);
						stop=true;
						break;
					}
				}
				if(!T(stop)&&ball.owner_<0&&ball.y<3.4){
					foreach(Var e in Iter(escorts.values())){
						if(e.p.distance_squared_to(ball.p)>210||deck_edge((ball.p-e.p).rotated(-e.yaw),e.hull_)>=0.37)continue;
						hurt_escort(e,ball.d);
						stop=true;
						break;
					}
				}
				if(!T(stop)){
					foreach(Var u in Iter(players.values())){
						if(u.deck==0&&u.p.distance_squared_to(ball.p)<1.9&&u.y>=(-1.0)&&!T(allied(ball.owner_,u.id))){
							hit_sailor(u,ball.d,ball.p,ball.owner_);
							stop=true;
							break;
						}
					}
				}
			}
			if(T(stop)||world.floor_y(ball.p)>ball.y||ball.ttl<=0){
				effect((T(stop)?((Var)"blast"):((Var)"splash")),ball.p,0.55);
				rounds.remove_at(i);
			}
		}
		return default;
	}

	public Var think(Var dt)
	{
		dt=tofloat(dt);
		foreach(Var _n in Iter(mobs.values())){
			Var n=_n;
			if(T(n.has("captain"))){
				if(n.life<=0){
					mobs.erase(n.id);
					continue;
				}
				Var nearby=false;
				foreach(Var member in Iter(players.values())){
					if(member.p.distance_to(n.start_)<270||member.p.distance_to(n.p)<270)nearby=true;
				}
				if(!T(nearby)){
					mobs.erase(n.id);
					continue;
				}
			}
			if(n.life<=0){
				if(n.wake_<=age&&!T(n.special)){
					n.p=n.start_;
					_settle(n);
					if(T(n.boss))_boss_reset(n);
					n.life=n.max_life;
					n.rage=0;
					n.boarded=0;
					n.dest=n.p;
					n.delay_=2.0;
				}
				continue;
			}
			Var target=D();
			Var best=195.0*195.0;
			foreach(Var u in Iter(players.values())){
				Var d=n.p.distance_squared_to(u.p);
				if(d<best&&u.respawn<=0){
					best=d;
					target=u;
				}
			}
			if(T(target.is_empty()))continue;
			n.t+=dt;
			n.action_=maxf(n.action_-dt,0);
			n.delay_=maxf(n.delay_-dt,0);
			n.wander-=dt;
			n.hit=maxf(n.hit-dt,0);
			n.stun=maxf(n.stun-dt,0);
			n.counter=maxf(n.counter-dt,0);
			if(T(n.boss)){
				_rally(n);
				n.guard_t=maxf(0.0,n.guard_t-dt);
			}
			if(n.stun>0)continue;
			if(n.kind==7)_kraken_ai(n,target,sqrt(best),dt);
			else if(T(n.boss))_colossus_ai(n,target,sqrt(best),dt);
			else if(In(n.kind,SAILING)||n.kind==3)_naval_ai(n,target,sqrt(best),dt);
			else {_land_ai(n,target,sqrt(best),dt);}
		}
		return default;
	}

	// Wer beschossen wird, sieht weiter: Die Handkanone trifft auf 32 m, die übliche Sicht reicht 14 bis 28 m.
	public Var _sight(Var n,Var usual)
	{
		usual=tofloat(usual);
		return tofloat((age-n.get("hurt_at",-99.0)<8.0?((Var)46.0):usual));
	}

	// Dorffrieden: Auf dem Dorfplatz greifen Räuber nur an, wenn man sie zuvor beschossen hat.
	public Var in_village(Var p,Var a)
	{
		return tobool(p.distance_squared_to(a.plaza)<256.0);
	}

	public Var _land_ai(Var n,Var u,Var dist,Var dt)
	{
		dist=tofloat(dist);dt=tofloat(dt);
		Var a=world.islands[n.home];
		Var chase=dist<_sight(n,(n.kind==5?((Var)14.0):((Var)20.0)))&&u.deck==0&&!T(u.wet)&&!T(world.safe(u.p))&&u.p.distance_to(a.p)<a.r*1.1;
		if(T(in_village(u.p,a))&&age-n.get("hurt_at",-99.0)>8.0)chase=false;
		if(T(n.has("sentry")))chase=T(chase)&&u.p.distance_to(a.camp)<_sight(n,11.5);
		if(T(chase)){
			n.dest=u.p;
			if(dist<=1.94&&absf(n.y-u.y)<2.5){
				n.speed=0;
				n.yaw=SimBook.heading(n.p.direction_to(u.p));
				if(n.delay_<=0){
					n.delay_=(n.kind==4?((Var)1.75):((Var)1.36));
					n.action_=0.57;
					n.lock_=u.id;
				}
				if(n.action_>0.0&&n.action_<=0.28&&n.lock_==u.id){
					n.lock_=0;
					hit_sailor(u,(A(7,0,0,0,13,5)[n.kind]+2*n.rank),n.p,n.id);
				}
				return default;
			}
		}
		else if(n.wander<=0.0||n.p.distance_to(n.dest)<1.0){
			n.dest=n.start_+Vector2.RIGHT.rotated(rng.randf()*TAU)*(T(n.has("sentry"))?((Var)1.12):rng.randf_range(1.0,6.0));
			n.wander=rng.randf_range(4.0,10.0);
		}
		Var v=n.p.direction_to(n.dest);
		n.yaw=lerp_angle(n.yaw,SimBook.heading(v),minf(1,dt*6));
		n.speed=(T(chase)?(n.kind==4?((Var)2.65):((Var)3.32)):((Var)0.87));
		Var p=world.resolve(n.p+v*dt*n.speed);
		Var h=SimChart.land(a,p);
		if(h>0.15&&absf(h-n.y)<1.4){
			n.p=p;
			n.y=h;
		}
		else {n.wander=0.0;}
		return default;
	}

	public Var _naval_ai(Var n,Var u,Var dist,Var dt)
	{
		dist=tofloat(dist);dt=tofloat(dt);
		Var sea_monster=n.kind==3;
		if(n.boarded!=0){
			Var who=players.get(n.boarded,D());
			if(!T(who.is_empty())&&who.deck==n.id){
				_crew_fight(n,dt);
				// Gestrichene Flagge: Der Kapitän ergibt sich und wartet auf die Plünderung.
				if(T(n.get("struck",false))){
					n.action_=0.0;
					n.lock_=0;
					return default;
				}
				if(crew_alive(n)>0)n.action_=0.0;
				else if(!T(n.has("duel")))duel_begin(n,who);
				else _duel_step(n,who,dt.R);
				return default;
			}
			n.boarded=0;
		}
		if(T(n.has("duel")))_duel_over(n);
		Var hostile=n.kind!=2||n.rage>0;
		// The corsair patrolling the tutorial island retaliates but lets a new crew bring its first chest home.
		if(n.kind==1&&n.home==1&&n.rage==0&&T(u.d.intro))hostile=false;
		Var chase=T(hostile)&&dist<(T(sea_monster)?((Var)82):((Var)65))&&!T(world.safe(u.p))&&(u.deck!=0||T(u.wet))&&u.y>(-1.35);
		if(T(chase)){
			n.dest=u.p;
			if(In(u.deck,fleet))n.dest=fleet[u.deck].p;
			// Segelt ein Geschwader mit, gilt ein Teil der Salven den Begleitern.
			if(n.delay_<=0&&escorts.size()>0&&rng.randf()<0.4){
				foreach(Var e in Iter(escorts.values()))if(e.p.distance_to(n.p)<52.0){n.dest=e.p;break;}
			}
			if(dist<52&&n.delay_<=0&&!T(world.safe(n.p))){
				n.delay_=(T(sea_monster)?(n.life<n.max_life*0.45?((Var)2.2):((Var)3.9)):(n.kind!=6?((Var)4.4):((Var)3.4)));
				if(T(n.has("captain")))n.delay_=(n.life>n.max_life*0.66?((Var)4.2):(n.life>n.max_life*0.33?((Var)3.2):((Var)2.45)));
				n.action_=0.58;
				Var dir=n.p.direction_to(n.dest);
				Var damage=(T(sea_monster)?((Var)15):((Var)10))+3*n.rank;
				if(T(n.has("captain")))damage=5+n.rank;
				if(T(sea_monster)&&dist<11){
					effect("splash",n.p,1);
					if(In(u.deck,fleet))hit_ship(fleet[u.deck],damage+8,n.id);
					else {hit_sailor(u,damage,n.p,n.id);}
				}
				else{
					Var count=(T(sea_monster)||n.kind==6?((Var)3):((Var)1));
					if(T(n.has("captain")))count=(n.life>n.max_life*0.66?((Var)1):(n.life>n.max_life*0.33?((Var)3):((Var)5)));
					foreach(Var i in Iter(count)){
						Var v=dir.rotated(0.145*(i-(count-1)*0.5));
						_round(n.id,n.p+v*2.2,v,damage,19.5,3.8);
					}
					effect("blast",n.p,1.4,SimBook.heading(dir));
				}
			}
		}
		else if(n.wander<=0.0||n.p.distance_to(n.dest)<6.0){
			n.dest=n.start_+Vector2.RIGHT.rotated(rng.randf()*TAU)*(T(n.has("captain"))?((Var)9):rng.randf_range(28,85));
			n.wander=rng.randf_range(8,21);
		}
		Var dir2=n.p.direction_to(n.dest);
		Var desired=SimBook.heading(dir2);
		if(T(chase)&&dist<24&&!T(sea_monster))desired+=PI*0.52;
		if(!T(sea_monster)&&n.life<=n.max_life*SimBook.GRAPPLE_RATIO){
			n.speed=0;
			return default;
		}
		_steer(n,desired,T(hostile),(T(chase)?((Var)8.3):((Var)3.6)),dt);
		return default;
	}

	/// <summary>Freies Wasser für dieses Schiff. Angriffslustige halten sich auch aus Schutzzonen heraus.</summary>
	protected bool Open(Var n,Var pos,Var yaw,bool hostile)=>T(_ship_clear(pos,yaw,n.hull_))&&!(hostile&&T(world.safe(pos)));

	/// <summary>Fährt ein Gegnerschiff in die gewünschte Richtung. Es schaut voraus, umfährt Land auf einer Seite und dreht nie sprunghaft.</summary>
	protected void _steer(Var n,Var desired,bool hostile,Var pace,Var dt)
	{
		Var turn=minf(1,dt*1.5);
		if(!Open(n,n.p,n.yaw,hostile)){
			// Aufgelaufen oder in die Schutzzone geraten: ruhig vom Ufer weg treiben und dabei nach außen drehen.
			Var isle=world.at(n.p);
			if(isle<0)foreach(Var id in Iter(world.near_islands(n.p,260)))if(isle<0||n.p.distance_squared_to(world.islands[id].p)<n.p.distance_squared_to(world.islands[isle].p))isle=id;
			Var away=isle<0?SimBook.fwd(n.yaw):world.islands[isle].p.direction_to(n.p);
			n.yaw=lerp_angle(n.yaw,SimBook.heading(away),turn);
			n.speed=move_toward(n.speed,2.2,dt*8);
			n.p+=away*n.speed*dt;
			n.dest=n.start_;
			n.wander=1.0;
			return;
		}
		Var way=_course(n,desired,hostile,dt);
		n.yaw=lerp_angle(n.yaw,way,turn);
		// Vor einer scharfen Wende Fahrt wegnehmen, sonst reicht der Bogen bis ans Ufer.
		n.speed=move_toward(n.speed,pace*(1.0-0.6*smoothstep(0.5,1.6,absf(angle_difference(n.yaw,way)))),dt*2.4);
		Var pos=n.p+SimBook.fwd(n.yaw)*n.speed*dt;
		if(Open(n,pos,n.yaw,hostile))n.p=pos;
		else n.speed=move_toward(n.speed,0.0,dt*12);
	}

	/// <summary>Der freie Kurs, der dem Wunsch am nächsten kommt. Wer ein Hindernis umfährt, bleibt dabei auf derselben Seite.</summary>
	Var _course(Var n,Var desired,bool hostile,Var dt)
	{
		double reach=SimBook.LENGTH[n.hull_].R*0.5+3+n.speed.R*1.6,want=desired.R;
		bool free(double way)
		{
			Var dir=SimBook.fwd(way);
			return Open(n,n.p+dir*(reach*0.5),way,hostile)&&Open(n,n.p+dir*reach,way,hostile);
		}
		double hold=n.get("round",0.0).R;
		if(hold>0)n["round"]=hold-dt.R;
		if(free(want))return want;
		double side=hold>0?n["side"].R:0;
		n["round"]=4.0;
		for(int i=1;i<9;i++){
			double by=i*0.37;
			if(side!=0){
				if(free(want+side*by))return want+side*by;
				continue;
			}
			bool right=free(want+by),left=free(want-by);
			if(!right&&!left)continue;
			// Beide Seiten frei: die nehmen, zu der der Bug schon zeigt.
			side=right&&left?(angle_difference(desired,n.yaw)>=0?1:-1):right?1:-1;
			n["side"]=side;
			return want+side*by;
		}
		n["side"]=side==0?1.0:-side;
		return want+PI;
	}

	// --- Enterkampf ---------------------------------------------------------------
	// Deckmannschaft eines geenterten Schiffs: zwei bis vier Matrosen auf festen Posten rund um den Kapitän.
	// Sie holen aus und schlagen Enterer in Reichweite. Liegt die Mannschaft am Boden und ist der Kapitän
	// unter 40 %, streicht das Schiff die Flagge: sofort plündern, mehr Beute.
	public Var _crew_fight(Var n,Var dt)
	{
		dt=tofloat(dt);
		if(!T(n.has("crew"))||T(n.get("struck",false)))return default;
		Var foes=players.values().filter(Lam(_q2=>{Var p=Arg(_q2,0);return (Var)(p.deck==n.id&&p.respawn<=0&&p.life>0);}));
		foreach(Var i in Iter(n.crew_.size())){
			Var h=n.crew_[i];
			if(h.hp<=0)continue;
			h.cool-=dt;
			Var spot=SimBook.hand_at(n,i);
			Var near=D();
			Var best=SimBook.HAND_REACH;
			foreach(Var p2 in Iter(foes)){
				Var gap=spot.distance_to(p2.p);
				if(gap<best){
					best=gap;
					near=p2;
				}
			}
			if(h.act>0.0){
				Var before=h.act;
				h.act=maxf(0.0,h.act-dt);
				if(before>0.25&&h.act<=0.25&&!T(near.is_empty()))hit_sailor(near,5+2*n.rank,spot,n.id);
			}
			else if(h.cool<=0.0&&!T(near.is_empty())){
				h.act=0.5;
				h.cool=rng.randf_range(1.5,2.2);
			}
		}
		return default;
	}

	public Var _hit_hand(Var n,Var i,Var u,Var damage)
	{
		i=toint(i);damage=toint(damage);
		Var h=n.crew_[i];
		h.hp=maxi(0,h.hp-damage);
		n.fight=age;
		h.act=0.0;
		h.cool=maxf(h.cool,0.55);
		Var spot=SimBook.hand_at(n,i);
		effect("hurt",spot,SimBook.DECK+1.0,damage);
		if(h.hp>0)return default;
		effect("strike",spot,SimBook.DECK+0.6);
		reward(u,0,6+2*n.rank);
		if(crew_alive(n)==0){
			foreach(Var p in Iter(players.values())){
				if(p.deck==n.id)note(p.id,"Mannschaft überwältigt · Der Kapitän zieht seinen Säbel!","award");
			}
		}
		return default;
	}

	public Var boss_name(Var n)
	{
		return SimBook.enemy_name(n.kind,n.boss);
	}

	public Var _boss_reset(Var n)
	{
		n.max_life=n.@base;
		n.life=n.@base;
		n.party=1;
		n.dmg=D();
		n.phase=0;
		n.guard_t=0.0;
		n.dive=0.0;
		n.turns=0;
		_settle(n);
		if(n.grab!=0)_release(n,false);
		return default;
	}

	// Mehr Kämpfer in der Nähe machen den Boss zäher. Im Kampf wird er nie schwächer.
	public Var _rally(Var n)
	{
		Var k=0;
		foreach(Var f in Iter(players.values())){
			if(f.p.distance_to(n.p)<120.0)k+=1;
		}
		k=clampi(k,1,8);
		if(k<=n.party)return default;
		Var old=tofloat(n.max_life);
		n.max_life=mini(65000,roundi(n.@base*(1.0+SimBook.PARTY_SCALE*(k-1))));
		n.life=mini(n.max_life,roundi(n.life*n.max_life/old));
		n.party=k;
		foreach(Var f2 in Iter(players.values())){
			if(f2.p.distance_to(n.p)<120.0)note(f2.id,boss_name(n)+((Var)(" wird stärker · %d Kämpfer"))%k);
		}
		return default;
	}

	public Var _boss_phase(Var n)
	{
		Var p=(n.life>n.max_life*0.66?((Var)0):(n.life>n.max_life*0.33?((Var)1):((Var)2)));
		if(p<=n.phase)return default;
		n.phase=p;
		Var text="";
		if(n.kind==7){
			text=A("","Der Kraken taucht ab · Weicht dem Strudel aus!","Der Kraken rast · Tentakel überall!")[p];
			_dive(n);
		}
		else{
			text=A("","Steinschild · Greift den Koloss von hinten an!","Der Koloss tobt · Wächter eilen herbei!")[p];
			Var home=n.home;
			for(long _i=0,_ie=2;_i<_ie;_i++){
				Var i=_i;
				Var spot=world.resolve(n.p+Vector2.RIGHT.rotated(n.yaw+i*PI+PI*0.5)*4.0);
				Var add=_spawn(0,spot,home,n.rank,true);
				add.rage=1;
				if(T(encounters.has(home)))encounters[home].append(add.id);
			}
			effect("smoke",n.p,n.y+0.5);
		}
		foreach(Var f in Iter(players.values())){
			if(f.p.distance_to(n.p)<150.0)note(f.id,text,"hurt");
		}
		return default;
	}

	public Var _boss_down(Var n,Var u)
	{
		n.wake_=age+300.0;
		n.dive=0.0;
		if(n.grab!=0)_release(n,false);
		for(long _i=L(marks.size()-1),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			if(marks[i].src==n.id)marks.remove_at(i);
		}
		Var crowd=A();
		foreach(Var f in Iter(players.values())){
			if(T(n.dmg.has(f.uid))&&f.p.distance_to(n.p)<260.0)crowd.append(f);
		}
		if(T(crowd.is_empty()))crowd=A(u);
		Var total=0.0;
		Var best=crowd[0];
		foreach(Var f2 in Iter(crowd)){
			total+=n.dmg.get(f2.uid,0);
			if(n.dmg.get(f2.uid,0)>n.dmg.get(best.uid,0))best=f2;
		}
		Var kraken=n.kind==7;
		Var scale=1.0+n.rank*0.2;
		Var gold=roundi((T(kraken)?((Var)1150):((Var)680))*scale);
		Var gain=roundi((T(kraken)?((Var)640):((Var)420))*scale);
		Var label=boss_name(n);
		foreach(Var _f3 in Iter(crowd)){
			Var f3=_f3;
			{Var t17_=f3.d;t17_.kills+=1;}
			{Var t18_=f3.d;t18_.boss+=1;}
			track(f3,5);
			if(T(kraken)){
				put(f3,4,4);
				put(f3,12,2);
				put(f3,19,1);
				_award(f3,14);
				if(rng.randf()<0.2){
					put(f3,17,1);
					note(f3.id,"Seltener Fund · Smaragdring","award");
				}
			}
			else{
				track(f3,4);
				put(f3,7,3);
				put(f3,1,6);
				put(f3,12,1);
				_award(f3,15);
				if(rng.randf()<0.25){
					put(f3,11,1);
					note(f3.id,"Seltener Fund · Lotuspanzer","award");
				}
			}
			Var bonus=(f3.id==best.id&&crowd.size()>1?gold/4:((Var)0));
			reward(f3,gold+bonus,gain,label+" besiegt"+(bonus>0?((Var)(" · Bester Kämpfer")):((Var)"")));
		}
		Var share=roundi(100.0*n.dmg.get(best.uid,0)/maxf(1.0,total));
		if(crowd.size()>1)announce(((Var)("%s besiegt · %d Kämpfer · Bester: %s (%d %%)"))%A(label,crowd.size(),best.d.name_,share),"award");
		else {announce(((Var)("%s besiegt von %s"))%A(label,best.d.name_),"award");}
		effect((T(kraken)?((Var)"sink"):((Var)"smoke")),n.p,n.y);
		effect("treasure",n.p,n.y+1.5);
		if(T(kraken)&&!T(@event.is_empty())&&In(n.id,@event.ids))@event.until_=minf(@event.until_,age+20.0);
		return default;
	}

	// Ziele des Kraken: Schiffe mit Spielern an Bord und Schwimmende.
	public Var _prey(Var n,Var radius)
	{
		radius=tofloat(radius);
		Var @out=A();
		Var seen=D();
		foreach(Var f in Iter(players.values())){
			if(f.respawn>0||T(world.safe(f.p))||f.p.distance_to(n.p)>radius)continue;
			if(In(f.deck,fleet)){
				if(T(seen.has(f.deck)))continue;
				seen[f.deck]=true;
				Var ship=fleet[f.deck];
				@out.append(ship.p+SimBook.fwd(ship.yaw)*ship.speed*0.9);
			}
			else if(f.y<0.4)@out.append(f.p+f.v*0.5);
		}
		@out.sort_custom(Lam(_q6=>{Var a=Arg(_q6,0);Var b=Arg(_q6,1);return (Var)(a.distance_squared_to(n.p)<b.distance_squared_to(n.p));}));
		return @out;
	}

	public Var _open_water(Var p)
	{
		return tobool(world.at(p)==(-1)||world.floor_y(p)<(-2.2));
	}

	public Var _kraken_ai(Var n,Var u,Var dist,Var dt)
	{
		dist=tofloat(dist);dt=tofloat(dt);
		if(n.dive>0){
			n.dive-=dt;
			n.y=move_toward(n.y,-7.0,dt*7.0);
			if(n.dive<=0){
				n.p=n.surface;
				n.y=-2.0;
				n.delay_=1.0;
			}
			return default;
		}
		n.y=move_toward(n.y,0.0,dt*4.0);
		if(dist>95.0||T(world.safe(u.p))){
			if(n.p.distance_to(n.start_)>4.0)n.p+=n.p.direction_to(n.start_)*dt*2.0;
			return default;
		}
		n.fight=age;
		Var goal=(In(u.deck,fleet)?fleet[u.deck].p:u.p);
		n.yaw=lerp_angle(n.yaw,SimBook.heading(n.p.direction_to(goal)),minf(1,dt*1.2));
		Var step=n.p+n.p.direction_to(goal)*dt*(2.4+n.phase*0.8);
		if(n.p.distance_to(goal)>17.0&&step.distance_to(n.start_)<70.0&&T(_open_water(step)))n.p=step;
		if(n.delay_>0)return default;
		n.turns+=1;
		n.action_=0.6;
		Var rank=n.rank;
		if(n.phase>=1&&n.turns%4==0){
			Var count=10+n.phase*2;
			foreach(Var i in Iter(count)){
				Var v=Vector2.RIGHT.rotated(TAU*i/count+n.t);
				_round(n.id,n.p+v*4.5,v,13+3*rank,16.5,3.8);
			}
			effect("smoke",n.p,1.5);
			n.delay_=2.6;
			return default;
		}
		if(n.phase>=1&&n.grab==0&&n.turns%5==2){
			Var best=34.0;
			Var pick=0;
			foreach(Var id in Iter(fleet)){
				Var ship=fleet[id];
				Var d=ship.p.distance_to(n.p);
				if(d<best&&!T(world.safe(ship.p))){
					foreach(Var f in Iter(players.values())){
						if(f.deck==id&&f.respawn<=0){
							best=d;
							pick=id;
							break;
						}
					}
				}
			}
			if(pick!=0){
				_grab(n,pick);
				n.delay_=2.2;
				return default;
			}
		}
		Var prey=_prey(n,60.0);
		Var count2=mini(prey.size(),1+n.phase);
		foreach(Var i2 in Iter(count2))marks.append(D("p",prey[i2],"r",5.5,"t",1.5-0.15*n.phase,"dmg",24+4*rank,"kind",TENTACLE,"src",n.id));
		n.delay_=A(3.4,2.8,2.1)[n.phase];
		return default;
	}

	public Var _dive(Var n)
	{
		if(n.grab!=0)_release(n,false);
		Var prey=_prey(n,90.0);
		Var target=(!T(prey.is_empty())?prey[0]:n.p);
		Var spot=n.p;
		for(long _i=0,_ie=16;_i<_ie;_i++){
			Var i=_i;
			Var c=target+Vector2.RIGHT.rotated(rng.randf()*TAU)*rng.randf_range(9.0,15.0);
			if(T(_open_water(c))&&c.distance_to(n.start_)<75.0){
				spot=c;
				break;
			}
		}
		n.dive=2.6;
		n.surface=spot;
		effect("splash",n.p,0.5);
		marks.append(D("p",spot,"r",8.5,"t",2.6,"dmg",32+4*n.rank,"kind",ERUPTION,"src",n.id));
		return default;
	}

	public Var _grab(Var n,Var id)
	{
		id=toint(id);
		Var ship=fleet[id];
		n.grab=id;
		n.grip_=n.max_life*0.05;
		n.grab_t=9.0;
		n.hold_=ship.p;
		n.tick_=0.0;
		marks.append(D("p",ship.p,"r",SimBook.WIDTH[(players[id].d).hull_]*0.9,"t",9.0,"dmg",0,"kind",GRIP,"src",n.id,"ship",id));
		Var owner=(players[id].d).boat;
		foreach(Var f in Iter(players.values())){
			if(f.p.distance_to(n.p)>150.0)continue;
			if(f.deck==id)note(f.id,"Der Kraken hält euer Schiff! Feuert auf ihn!","hurt");
			else {note(f.id,"Der Kraken hält die "+owner+" · Hilf mit!","hurt");}
		}
		return default;
	}

	public Var _release(Var n,Var freed)
	{
		freed=tobool(freed);
		Var id=n.grab;
		n.grab=0;
		for(long _i=L(marks.size()-1),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			if(marks[i].kind==GRIP&&marks[i].src==n.id)marks.remove_at(i);
		}
		if(T(freed)&&In(id,fleet)){
			n.stun=2.4;
			effect("splash",fleet[id].p,0.8);
			foreach(Var f in Iter(players.values())){
				if(f.p.distance_to(n.p)<150.0)note(f.id,"Schiff befreit · Der Kraken ist benommen!","award");
			}
		}
		return default;
	}

	public Var _hold(Var n,Var dt)
	{
		dt=tofloat(dt);
		Var ship=fleet.get(n.grab,D());
		if(T(ship.is_empty())||T(world.safe(ship.p))){
			_release(n,false);
			return default;
		}
		{Var t19_=ship.body;t19_.impulse+=(((n.hold_-ship.p)*4.0-ship.body.vel*4.0)).limit_length(10.0)*dt;}
		n.grab_t-=dt;
		n.tick_+=dt;
		if(n.tick_>=1.0){
			n.tick_=0.0;
			hit_ship(ship,6+2*n.rank,n.id);
		}
		if(n.grab!=0&&(n.grab_t<=0||T(world.safe(ship.p))))_release(n,false);
		return default;
	}

	public Var _colossus_ai(Var n,Var u,Var dist,Var dt)
	{
		dist=tofloat(dist);dt=tofloat(dt);
		Var a=world.islands[n.home];
		Var engaged=dist<_sight(n,28.0)&&(!T(in_village(u.p,a))||age-n.get("hurt_at",-99.0)<=8.0)&&u.deck==0&&!T(u.wet)&&!T(world.safe(u.p))&&u.p.distance_to(a.p)<a.r*1.15;
		if(!T(engaged)){
			if(age-n.fight>12.0&&n.life<n.max_life)_boss_reset(n);
			Var back=n.p.distance_to(n.start_);
			n.speed=(back>1.5?((Var)1.2):((Var)0.0));
			if(back>1.5){
				n.yaw=lerp_angle(n.yaw,SimBook.heading(n.p.direction_to(n.start_)),minf(1,dt*3));
				_stride(n,a,n.p.direction_to(n.start_),dt);
			}
			return default;
		}
		n.fight=age;
		Var face=SimBook.heading(n.p.direction_to(u.p));
		n.yaw=lerp_angle(n.yaw,face,minf(1,dt*(n.guard_t>0?((Var)1.1):((Var)3.2))));
		if(n.lock_==u.id&&n.action_>0&&n.action_<=0.28){
			n.lock_=0;
			if(dist<4.2)hit_sailor(u,16+3*n.rank,n.p,n.id);
		}
		if(n.delay_<=0){
			n.turns+=1;
			if(n.phase>=1&&n.guard_t<=0&&n.turns%5==0){
				n.guard_t=4.5;
				n.delay_=1.0;
			}
			else if(dist<3.7&&n.turns%3!=0){
				n.action_=0.55;
				n.lock_=u.id;
				n.delay_=1.5;
			}
			else if(n.turns%3==0||dist>9.0){
				n.action_=1.0;
				Var near=dist<7.0;
				marks.append(D("p",(T(near)?n.p:u.p),"r",(T(near)?((Var)6.2):((Var)3.4)),"t",1.35,"dmg",30+4*n.rank,"kind",SLAM,"src",n.id));
				if(n.phase>=2){
					foreach(Var f in Iter(players.values())){
						if(f.id!=u.id&&f.respawn<=0&&f.deck==0&&f.p.distance_to(n.p)<24.0){
							marks.append(D("p",f.p,"r",3.4,"t",1.6,"dmg",26+4*n.rank,"kind",SLAM,"src",n.id));
							break;
						}
					}
				}
				n.delay_=A(3.0,2.6,2.0)[n.phase];
			}
			else {n.delay_=0.4;}
		}
		n.speed=0.0;
		if(dist>3.0&&n.action_<=0.0){
			n.speed=2.3+n.phase*0.45;
			_stride(n,a,n.p.direction_to(u.p),dt);
		}
		return default;
	}

	public Var _stride(Var n,Var a,Var dir,Var dt)
	{
		dt=tofloat(dt);
		Var p=world.resolve(n.p+dir*dt*maxf(n.speed,1.2));
		Var h=SimChart.land(a,p);
		if(h>0.15&&absf(h-n.y)<1.6){
			n.p=p;
			n.y=h;
		}
		return default;
	}

	// Warnkreise lösen nach Ablauf aus. Läuft jedes Bild, damit gehaltene Schiffe ruhig liegen.
	public Var strikes(Var dt)
	{
		dt=tofloat(dt);
		foreach(Var n in Iter(mobs.values())){
			if(n.life>0&&n.get("grab",0)!=0)_hold(n,dt);
		}
		for(long _i=L(marks.size()-1),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			Var m=marks[i];
			m.t-=dt;
			if(m.kind==GRIP){
				Var n2=mobs.get(m.src,D());
				if(m.t<=0||T(n2.is_empty())||n2.grab!=m.ship_||!In(m.ship_,fleet))marks.remove_at(i);
				else {m.p=fleet[m.ship_].p;}
				continue;
			}
			if(m.t>0)continue;
			marks.remove_at(i);
			Var land=m.kind==SLAM;
			effect((T(land)?((Var)"smoke"):((Var)"splash")),m.p,(T(land)?world.ground(m.p):((Var)0.4)));
			if(!T(land)){
				foreach(Var f in Iter(fleet.values())){
					if(f.p.distance_to(m.p)<m.r+SimBook.WIDTH[(players[f.id].d).hull_]*0.3)hit_ship(f,m.dmg,m.src);
				}
			}
			foreach(Var f2 in Iter(players.values())){
				if(f2.respawn>0||f2.p.distance_to(m.p)>m.r)continue;
				if(In(f2.deck,fleet)&&!T(land))continue;
				if(T(land)&&f2.deck!=0)continue;
				hit_sailor(f2,m.dmg,m.p,m.src);
			}
		}
		return default;
	}

	public Var _outline(Var kind)
	{
		kind=toint(kind);
		if(In(kind,_outlines))return Pack2(_outlines[kind]);
		Var pts=Pack2();
		Var length=SimBook.LENGTH[kind];
		foreach(Var t in Iter(HULL_SAMPLES)){
			Var w=SimBook.WIDTH[kind]*0.49*(1.0-0.82*smoothstep(0.18,0.51,-t)-0.25*smoothstep(0.29,0.47,t));
			pts.append(Vec2(w,t*length));
			pts.append(Vec2(-w,t*length));
		}
		pts.append(Vec2(0,-0.468*length));
		pts.append(Vec2(0,0.425*length));
		_outlines[kind]=pts;
		return Pack2(pts);
	}

	// Außennormale des Rumpfumrisses im Schiffssystem (Gradient von deck_edge).
	public Var _edge_normal(Var loc,Var kind)
	{
		kind=toint(kind);
		Var h=0.05;
		Var g=Vec2(deck_edge(loc+Vec2(h,0),kind)-deck_edge(loc-Vec2(h,0),kind),deck_edge(loc+Vec2(0,h),kind)-deck_edge(loc-Vec2(0,h),kind));
		if(g.length_squared()<0.0000001)return Vec2((loc.x>=0?((Var)1.0):((Var)(-1.0))),0);
		return g.normalized();
	}

	public Var ship_contacts(Var dt)
	{
		dt=tofloat(dt);
		foreach(Var id in Iter(_pushed.keys())){
			Var n=mobs.get(id,escorts.get(id,D()));
			if(T(n.is_empty())||n.life<=0){
				_pushed.erase(id);
				continue;
			}
			Var drift=n.get("push",Vector2.ZERO);
			Var pos=n.p+drift*dt;
			if(T(_ship_clear(pos,n.yaw,n.hull_)))n.p=pos;
			Var spin=n.get("spin",0.0);
			if(spin!=0.0){
				Var swung=wrapf(n.yaw+spin*dt,-PI,PI);
				if(T(_ship_clear(n.p,swung,n.hull_)))n.yaw=swung;
				n.spin=(absf(spin)>0.01?spin*exp(-dt*RAM_DRAG):((Var)0.0));
			}
			if(drift.length_squared()>0.0004||n.get("spin",0.0)!=0.0)n.push_=drift*exp(-dt*RAM_DRAG);
			else{
				n.push_=Vector2.ZERO;
				_pushed.erase(id);
			}
		}
		Var ships=A();
		Var kinds=A();
		foreach(Var s in Iter(fleet.values())){
			if(T(s.has("body"))&&In(s.id,players)&&!T(unfinished(s.id))){
				ships.append(s);
				kinds.append((players[s.id].d).hull_);
			}
		}
		if(T(ships.is_empty()))return default;
		_near_timer-=dt;
		if(_near_timer<=0.0){
			_near_timer=0.25;
			_near_npcs=_npcs_near(ships);
		}
		Var total=ships.size();
		foreach(Var i in Iter(total)){
			Var a=ships[i];
			Var ka=kinds[i];
			for(long _j=L(i+1),_je=L(total);_j<_je;_j++){
				Var j=_j;
				Var b=ships[j];
				Var kb=kinds[j];
				Var reach=(SimBook.LENGTH[ka]+SimBook.LENGTH[kb])*0.5;
				if(a.p.distance_squared_to(b.p)<reach*reach&&T(_box_overlap(a.p,a.yaw,ka,b.p,b.yaw,kb)))_contact(a,b,ka,kb);
			}
			foreach(Var n2 in Iter(_near_npcs)){
				if(n2.life<=0)continue;
				Var reach2=(SimBook.LENGTH[ka]+SimBook.LENGTH[n2.hull_])*0.5;
				if(a.p.distance_squared_to(n2.p)<reach2*reach2&&T(_box_overlap(a.p,a.yaw,ka,n2.p,n2.yaw,n2.hull_)))_contact(a,n2,ka,n2.hull_);
			}
		}
		return default;
	}

	// NPC-Segler in den 64-m-Zellen um Spielerschiffe (4-mal je Sekunde neu bestimmt).
	public Var _npcs_near(Var ships)
	{
		Var cells=D();
		foreach(Var s in Iter(ships))cells[Vec2i(floori(s.p.x/64.0),floori(s.p.y/64.0))]=true;
		Var @out=A();
		foreach(Var n in Iter(escorts.size()>0?mobs.values()+escorts.values():mobs.values())){
			if(!In(n.kind,NPC_SHIPS)||n.life<=0)continue;
			Var cx=floori(n.p.x/64.0);
			Var cy=floori(n.p.y/64.0);
			for(long _k=0,_ke=9;_k<_ke;_k++){
				Var k=_k;
				if(T(cells.has(Vec2i(cx+k%3-1,cy+floori(k/3.0)-1)))){
					@out.append(n);
					break;
				}
			}
		}
		return @out;
	}

	// Hüllquader des Rumpfs: Mitte 0,0215·L vor Mittschiffs, halbe Länge 0,4465·L, halbe Breite 0,49·W (+5 cm).
	public Var _box_overlap(Var pa,Var ya,Var ka,Var pb,Var yb,Var kb)
	{
		ya=tofloat(ya);ka=toint(ka);yb=tofloat(yb);kb=toint(kb);
		Var xa=Vector2.RIGHT.rotated(ya);
		Var za=Vector2.DOWN.rotated(ya);
		Var xb=Vector2.RIGHT.rotated(yb);
		Var zb=Vector2.DOWN.rotated(yb);
		Var ha=Vec2(SimBook.WIDTH[ka]*0.49+0.05,SimBook.LENGTH[ka]*0.4465+0.05);
		Var hb=Vec2(SimBook.WIDTH[kb]*0.49+0.05,SimBook.LENGTH[kb]*0.4465+0.05);
		Var gap=(pb-zb*SimBook.LENGTH[kb]*0.0215)-(pa-za*SimBook.LENGTH[ka]*0.0215);
		foreach(Var axis in Iter(A(xa,za,xb,zb))){
			Var ra=ha.x*absf(xa.dot(axis))+ha.y*absf(za.dot(axis));
			Var rb=hb.x*absf(xb.dot(axis))+hb.y*absf(zb.dot(axis));
			if(absf(gap.dot(axis))>ra+rb)return tobool(false);
		}
		return tobool(true);
	}

	public Var _contact(Var a,Var b,Var ka,Var kb)
	{
		ka=toint(ka);kb=toint(kb);
		Var npc=!T(b.has("body"));
		Var depth=0.0;
		Var weight=0.0;
		Var point=Vector2.ZERO;
		Var normal=Vector2.ZERO;
		// Punkte von A im Rumpf B schieben A entlang der Außennormale von B; umgekehrt entgegen der Normale von A.
		foreach(Var q in Iter(_outline(ka))){
			Var w=a.p+q.rotated(a.yaw);
			Var loc=((w-b.p)).rotated(-b.yaw);
			Var e=deck_edge(loc,kb);
			if(e<0.0){
				depth=maxf(depth,-e);
				weight-=e;
				point-=w*e;
				normal-=_edge_normal(loc,kb).rotated(b.yaw)*e;
			}
		}
		foreach(Var q2 in Iter(_outline(kb))){
			Var w2=b.p+q2.rotated(b.yaw);
			Var loc2=((w2-a.p)).rotated(-a.yaw);
			Var e2=deck_edge(loc2,ka);
			if(e2<0.0){
				depth=maxf(depth,-e2);
				weight-=e2;
				point-=w2*e2;
				normal+=_edge_normal(loc2,ka).rotated(a.yaw)*e2;
			}
		}
		if(weight<=0.0||normal.length_squared()<0.0000001)return default;
		contact_count+=1;
		point/=weight;
		normal=normal.normalized();
		Var ra=point-a.p;
		Var rb=point-b.p;
		Var ma=a.body.mass;
		Var inv_ia=1.0/a.body.inertia.z;
		Var mb=(T(npc)?SimRigProfile.MASS[kb]:b.body.mass);
		Var inv_ib=1.0/(T(npc)?mb*SimBook.LENGTH[kb]*SimBook.LENGTH[kb]*0.091:b.body.inertia.z);
		Var vb=(T(npc)?SimSailing.point_velocity(SimBook.fwd(b.yaw)*b.speed+b.get("push",Vector2.ZERO),b.get("spin",0.0),rb):SimSailing.point_velocity(b.body.vel,b.body.omega,rb));
		Var rel=SimSailing.point_velocity(a.body.vel,a.body.omega,ra)-vb;
		Var vn=rel.dot(normal);
		if(vn<0.0){
			Var ca=ra.x*normal.y-ra.y*normal.x;
			Var cb=rb.x*normal.y-rb.y*normal.x;
			Var j=-((1.0+RAM_RESTITUTION))*vn/(1.0/ma+1.0/mb+ca*ca*inv_ia+cb*cb*inv_ib);
			Var tangent=Vec2(-normal.y,normal.x);
			Var ta=ra.x*tangent.y-ra.y*tangent.x;
			Var tb=rb.x*tangent.y-rb.y*tangent.x;
			Var jt=clampf(-rel.dot(tangent)/(1.0/ma+1.0/mb+ta*ta*inv_ia+tb*tb*inv_ib),-RAM_FRICTION*j,RAM_FRICTION*j);
			Var impulse=normal*j+tangent*jt;
			{Var t20_=a.body;t20_.vel+=impulse/ma;}
			{Var t21_=a.body;t21_.omega+=(ra.x*impulse.y-ra.y*impulse.x)*inv_ia;}
			if(-vn>0.4)a.body.jolt(impulse/ma,a.yaw,0.6);
			_scrape(a,point,absf(rel.dot(tangent)),1.0);
			if(T(npc)){
				_shove(b,-impulse/mb);
				b.spin=clampf(b.get("spin",0.0)-(rb.x*impulse.y-rb.y*impulse.x)*inv_ib,-0.9,0.9);
			}
			else{
				if(-vn>0.4)b.body.jolt(-impulse/mb,b.yaw,0.6);
				{Var t22_=b.body;t22_.vel-=impulse/mb;}
				{Var t23_=b.body;t23_.omega-=(rb.x*impulse.y-rb.y*impulse.x)*inv_ib;}
			}
			_ram(a,b,npc,-vn,ma,mb,point);
		}
		// Überlappung abbauen, nach Masse verteilt, höchstens 0,15 m je Schritt.
		if(T(npc)&&(b.get("push",Vector2.ZERO)!=Vector2.ZERO||b.get("spin",0.0)!=0.0))_pushed[b.id]=true;
		Var push=minf(maxf(depth-0.03,0.0)*0.5,0.15);
		if(push<=0.0)return default;
		Var share=mb/(ma+mb);
		Var pa=a.p+normal*push*share;
		if(T(_ship_clear(pa,a.yaw,ka,a.body.draft)))a.p=pa;
		Var pb=b.p-normal*push*(1.0-share);
		if(T(_ship_clear(pb,b.yaw,kb,(T(npc)?((Var)0.0):b.body.draft))))b.p=pb;
		return default;
	}

	public Var _shove(Var n,Var dv)
	{
		Var ahead=SimBook.fwd(n.yaw);
		Var along=dv.dot(ahead);
		Var speed=n.speed+along;
		n.speed=maxf(speed,0.0);
		n.push_=n.get("push",Vector2.ZERO)+dv-ahead*along+ahead*minf(speed,0.0);
		return default;
	}

	// Rammstoß: ab 1,6 m/s Annäherung nehmen beide Rümpfe Schaden, jeder nach dem Massenanteil des anderen.
	// Zwischen Spielern nur mit PvP und nicht unter Verbündeten; in der Schutzzone nie (hit_ship).
	public Var _ram(Var a,Var b,Var npc,Var impact,Var ma,Var mb,Var point)
	{
		npc=tobool(npc);impact=tofloat(impact);ma=tofloat(ma);mb=tofloat(mb);
		if(impact<1.6||T(practice)||age-a.get("last_ram",-99.0)<1.2||T(npc)&&T(b.has("owner")))return default;
		a.last_ram=age;
		if(!T(npc))b.last_ram=age;
		Var hurt=impact*impact*1.36;
		effect("wood",point,1);
		if(T(npc)){
			hit_ship(a,roundi(hurt*mb/(ma+mb)),b.id);
			hurt_mob(b,players[a.id],roundi(hurt*ma/(ma+mb)));
		}
		else if(T(pvp)&&!T(allied(a.id,b.id))){
			hit_ship(a,roundi(hurt*mb/(ma+mb)));
			hit_ship(b,roundi(hurt*ma/(ma+mb)));
		}
		foreach(Var s in Iter(A(a,b))){
			if(T(s.get("pilot",0)))note(s.pilot,(impact>3.0?((Var)("Kollision! Rumpf beschädigt.")):((Var)("Schiffe berühren sich."))));
		}
		return default;
	}
}
}
