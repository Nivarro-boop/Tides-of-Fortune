#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class SimSea : SimSquad
{
	// Authoritative game clock and command dispatcher. The same instance drives local play.
	public Var course;
	public Var target_wind=0.7;
	public Var discovery_timer=0.0;
	public Var social_timer=0.0;
	public Var last_ai=0.0;
	public Var climate_timer=0.0;
	public Var standings=A();
	public Var leaderboard_timer=0.0;

	public SimSea()
	{
	}
	public static new SimSea New(){var o=new SimSea();o._init();return o;}
	public static new SimSea New(Var p0){var o=new SimSea();o._init(p0);return o;}

	public Var _init()=>_init(((Var)1877));
	public Var _init(Var seed_value)
	{
		seed_value=toint(seed_value);
		world=(Var)SimChart.New(seed_value);
		rng.seed=seed_value;
		wind=0.7;
		clock=553.0;
		return default;
	}

	public Var update(Var dt)
	{
		dt=tofloat(dt);
		if(T(players.is_empty()))return default;
		age+=dt;
		if(!T(practice))wind=rotate_toward(wind,target_wind,dt*0.035);
		clock=fposmod(clock+dt,SimBook.DAY);
		tick+=1;
		last_ai+=dt;
		discovery_timer-=dt;
		leaderboard_timer-=dt;
		if(discovery_timer<=0.0){
			discovery_timer=0.44;
			if(!T(practice)){
				stream_encounters();
				_cycle();
			}
			foreach(Var u in Iter(players.values())){
				discover(u);
				if(!T(practice)&&u.respawn<=0&&u.d.ducks!=SimBook.FLOCK)rescue_duck(u,false);
			}
		}
		if(leaderboard_timer<=0){
			leaderboard_timer=5.0;
			standings=ranks();
		}
		foreach(Var _u2 in Iter(players.values())){
			Var u2=_u2;
			if(age-u2.stamp_>0.45){
				u2.input_=Vector2.ZERO;
				u2.mask=0;
			}
		}
		foreach(Var _s in Iter(fleet.values())){
			Var s=_s;
			s.fire_=maxf(0.0,s.fire_-dt);
			for(long _slot=0,_slote=2;_slot<_slote;_slot++){
				Var slot=_slot;
				{Var t1_=s.reload;t1_[slot]=maxf(0.0,s.reload[slot]-dt);}
			}
			SimOrders.Tend(this,s);
			steer(s,dt);
			if(T(practice)&&lesson==3)assess_anchor(s,dt);
			if(T(practice)&&lesson>=4)course.step(s,dt);
		}
		ship_contacts(dt);
		foreach(Var _u3 in Iter(players.values())){
			Var u3=_u3;
			if(u3.respawn>0.0){
				u3.respawn-=dt;
				if(T(u3.downed)&&In(u3.deck,fleet)){
					Var hull=fleet[u3.deck];
					u3.p=hull.p+u3.local_.rotated(hull.yaw);
					u3.y=SimBook.DECK;
				}
				if(u3.respawn<=0.0)revive(u3);
				continue;
			}
			u3.attack_=maxf(0,u3.attack_-dt);
			u3.shot_=maxf(0,u3.shot_-dt);
			u3.act=maxf(0,u3.act-dt);
			u3.eat=maxf(0,u3.eat-dt);
			u3.repair=maxf(0,u3.repair-dt);
			u3.dodge=maxf(0,u3.dodge-dt);
			u3.dash=maxf(0,u3.dash-dt);
			u3.jump=maxf(0,u3.jump-dt);
			u3.emote=maxf(0,u3.emote-dt);
			SimOrders.Mind(this,u3);
			_walk(u3,dt);
			hunger_step(u3,dt);
			if(!T(practice)&&T(u3.mask&ATTACK)&&u3.room<0)attack(u3);
			if(u3.air<=0&&age-u3.last_hit>1.0)hit_sailor(u3,12,u3.p);
			if(tick%60==0){
				saga_step(u3);
				wharf_step(u3);
				squad_step(u3);
				if(age-u3.last_hit>(T(relaxed)?((Var)5.0):((Var)16.0))&&u3.life<SimBook.vitality(u3.d)&&(T(relaxed)||u3.d.hunger>0.0)){
					Var recovery=(T(relaxed)?((Var)3):((Var)1));
					u3.life=mini(SimBook.vitality(u3.d),u3.life+recovery*(In(3,u3.d.hands)?((Var)2):((Var)1)));
				}
				if(T(relaxed)&&age-fleet[u3.id].last_hit>6.0&&T(moored(u3))&&!T(unfinished(u3.id))){
					Var full=SimBook.max_hp(u3.d);
					if(u3.d.hp<full){
						{Var t2_=u3.d;t2_.hp=mini(full,u3.d.hp+ceili(full*0.08));}
						mark(u3);
					}
					// Auch nach vollständiger Rumpfreparatur können Wasser und
					// Takelageschäden übrig sein, etwa nach einem Sturm.
					if(u3.d.hp==full){
						Var rig=fleet[u3.id].body;
						rig.broken=0.0;
						rig.water=0.0;
						rig.damage_.fill(0.0);
					}
				}
			}
		}
		if(last_ai>=0.066-0.0001){
			think(last_ai);
			convoy(last_ai);
			last_ai=0;
		}
		shots(dt);
		strikes(dt);
		return default;
	}

	public Var can_catch_wind(Var u)
	{
		if(!T(relaxed)||T(practice)||u.d.ducks!=SimBook.FLOCK||!T(u.helm_)||!In(u.deck,fleet))return tobool(false);
		Var ship=fleet[u.deck];
		return tobool(T(ship.body.easy_cruise)&&!T(ship.body.braking)&&!T(ship.anchor)&&!T(ship.line_)&&ship.winch==0&&ship.sail_==3&&age>=u.get("gust_ready",0.0));
	}

	// Persönliche Fundstücke. Der Server wählt die Ente und prüft die Entfernung,
	// auch bei Mitfahrern. Ein Pfiff verbraucht weder Vorräte noch den Auftrag.
	public Var rescue_duck(Var u,Var whistle)
	{
		whistle=tobool(whistle);
		if(T(practice)||u.respawn>0)return default;
		if(T(whistle)){
			if(age-u.get("last_whistle",-2.0)<0.85)return default;
			u.last_whistle=age;
		}
		Var aboard=In(u.deck,fleet);
		if(!T(aboard)&&!((u.deck==0&&T(u.wet)))){
			if(T(whistle))note(u.id,"Geh an Bord oder schwimm zu einer Ente · J öffnet das Logbuch");
			return default;
		}
		Var origin=(T(aboard)?fleet[u.deck].p:u.p);
		Var idx=SimBook.nearest_duck(origin,u.d.ducks,(T(whistle)?((Var)SimBook.WHISTLE_RANGE):((Var)SimBook.DUCK_REACH)));
		if(idx<0){
			if(T(whistle)){
				if(T(u.d.ducks)){
					note(u.id,"","chorus");
					if(T(can_catch_wind(u))){
						u.gust_until=age+SimBook.TAILWIND;
						u.gust_ready=age+SimBook.TAILWIND_INTERVAL;
						note(u.id,"Die Enten geben Rückenwind!","gust");
					}
				}
				else {note(u.id,"Noch zu weit weg · Auf der Strecke zur Sichelbucht ab 34 m pfeifen");}
			}
			return default;
		}
		Var duck=SimBook.DUCKS[idx];
		{Var t3_=u.d;t3_.ducks|=Shl(1,idx);}
		Var done=u.d.ducks==SimBook.FLOCK;
		Var gold=(T(done)?((Var)60):((Var)10));
		Var xp=(T(done)?((Var)40):((Var)10));
		reward(u,gold,xp);
		effect("splash",duck.p,0.18);
		note(u.id,duck.line_,"duck");
		Var msg=(T(done)?((Var)("Entenflotte komplett · 6 für den Entenchor")):((Var)("Entenflotte  %d/3 · Logbuch mit J"))%SimBook.duck_count(u.d.ducks));
		if(T(done)&&T(relaxed))msg="Flotte komplett · 6 für Rückenwind auf See";
		note(u.id,msg+((Var)("   +%d Gold   +%d EP"))%A(gold,xp),"loot");
		return default;
	}

	public Var discover(Var u)
	{
		if(u.respawn>0)return default;
		Var id=world.at(u.p);
		if(id==(-1))return default;
		Var a=world.islands[id];
		if(u.p.distance_to(a.p)>a.r+26)return default;
		if(!In(id,u.d.found)){
			u.d.found.append(id);
			reward(u,0,20,"Entdeckt · "+a.name_);
			if(u.d.found.size()>=25)_award(u,8);
			if(u.d.found.size()==world.islands.size())_award(u,11);
		}
		if(a.kind==0){
			if(u.d.home!=id){
				{Var t4_=u.d;t4_.home=id;}
				mark(u);
			}
			track(u,1,id);
		}
		return default;
	}

	public Var _cycle()
	{
		if(age>=next_weather){
			Var old=weather;
			weather=A(0,0,1,1,2,3,4)[rng.randi()%7];
			target_wind=rng.randf()*TAU;
			next_weather=age+rng.randf_range(105,265);
			if(weather!=old)announce("Wetterwechsel · "+SimBook.WEATHERS[weather]);
		}
		if(age>=market_time){
			market_time=age+28;
			foreach(Var i in Iter(goods.keys())){
				goods[i]-=signi(goods[i]);
				if(goods[i]==0)goods.erase(i);
			}
			foreach(Var p in Iter(players.values())){
				foreach(Var code in Iter(p.d.looted.keys())){
					if(p.d.looted[code]<age)p.d.looted.erase(code);
				}
			}
		}
		if(!T(@event.is_empty())&&@event.until_<age+25.0){
			foreach(Var id in Iter(@event.ids)){
				Var foe=mobs.get(id,D());
				if(T(foe.is_empty())||foe.life<=0)continue;
				if(age-foe.fight<15.0||(foe.boarded!=0&&!T(foe.get("struck",false))))@event.until_=age+25.0;
			}
		}
		if(!T(@event.is_empty())&&@event.until_<=age){
			foreach(Var id2 in Iter(@event.ids)){
				if(In(id2,mobs)){
					foreach(Var u in Iter(players.values())){
						if(u.deck!=id2)continue;
						_back_aboard(u);
						note(u.id,"Das fremde Schiff ist davongesegelt.");
					}
					mobs.erase(id2);
				}
			}
			@event=D();
		}
		// Ein noch kämpfender Kraken darf nicht durch das nächste Ereignis verwaisen.
		if(T(@event.is_empty())&&age>=next_event){
			// Wer noch die erste Fahrt macht, trifft auf Treibgut, nicht auf Kraken und Flotten.
			bool fresh=true;
			foreach(Var one in Iter(players.values()))if(one.d.done>0)fresh=false;
			begin_event((fresh?A(0,3,0,3,0,3):A(0,1,2,3,4,4))[rng.randi()%6]);
		}
		foreach(Var id3 in Iter(trade_offers.keys())){
			if(trade_offers[id3].until_<=age)trade_offers.erase(id3);
		}
		return default;
	}

	public Var begin_event(Var kind)
	{
		kind=toint(kind);
		if(T(players.is_empty()))return default;
		Var pos=players.values()[rng.randi()%players.size()].p;
		Var dest=pos;
		for(long _i=0,_ie=64;_i<_ie;_i++){
			Var i=_i;
			dest=pos+Vector2.RIGHT.rotated(rng.randf()*TAU)*rng.randf_range(96,255);
			if(world.at(dest)==(-1)&&maxf(absf(dest.x),absf(dest.y))<SimBook.EDGE-30)break;
		}
		@event=D("kind",kind,"p",dest,"until",age+196,"ids",A(),"claimed",A());
		if(kind==1){
			for(long _i2=0,_i2e=2;_i2<_i2e;_i2++){
				Var i2=_i2;
				@event.ids.append(_spawn((T(i2)?((Var)1):((Var)6)),dest+Vec2(i2*15,0),-1,2,true).id);
			}
		}
		if(kind==2)@event.ids.append(_spawn(3,dest,-1,2,true).id);
		if(kind==4){
			@event.until_=age+300;
			@event.ids.append(_spawn(7,dest,-1,clampi(toint(dest.length()/1180.0)+2,2,5),true).id);
		}
		next_event=age+235.0;
		if(kind==4)announce("Weltboss · Der Kraken ist erwacht! Sammelt eure Crew   [M]","award");
		else {announce("Weltereignis · "+SimBook.EVENTS[kind]+"   [M]","award");}
		return default;
	}

	public Var ranks()
	{
		Var result=A();
		foreach(Var profile_ in Iter(profiles.values()))result.append(A(profile_.name_,profile_.xp,profile_.kills,profile_.done,profile_.guild));
		result.sort_custom(Lam(_q2=>{Var a=Arg(_q2,0);Var b=Arg(_q2,1);return (Var)(a[1]>b[1]);}));
		return result.slice(0,20);
	}

	public Var _interact(Var u)
	{
		Var ctx=find_focus(u);
		if(T(ctx.is_empty())){
			if(!T(practice)&&world.port_at(u.p)>=0)note(u.id,"Hafenübersicht","port");
			return default;
		}
		if(T(room_use(u,ctx)))return default;
		{
			Var t5_=ctx[0];
			if(t5_=="claim")claim(u);
			else if(t5_=="neighbor"){
				_errand(u,ctx[2]);
				if(!T(practice))note(u.id,((Var)("%d|%d"))%A(world.port_at(u.p),SimFolk.NEIGHBOR+ctx[2]),"talk");
			}
			else if(t5_=="talk")note(u.id,((Var)("%d|%d"))%A(world.at(u.p),ctx[2]),"talk");
			else if(t5_=="town")note(u.id,"5","port");
			else if(t5_=="wharf")note(u.id,"","wharf");
			else if(t5_=="harvest")harvest(u,ctx[2]);
			else if(t5_=="fight")attack(u);
			else if(t5_=="approach")note(u.id,"Geh zum Kapitän oder verlasse das Deck mit G.");
			else if(t5_=="grapple")grapple(u);
			else if(t5_=="plunder"){
				Var foe=mobs.get(u.deck,D());
				if(!T(foe.is_empty())&&foe.life>0&&T(foe.get("struck",false))&&!T(world.safe(foe.p))){
					defeat(foe,u);
				}
			}
			else if(t5_=="seal"){
				Var id=ctx[2];
				if(In(id,u.d.seals))return default;
				u.d.seals.append(id);
				Var n=u.d.seals.size();
				put(u,12,1);
				put(u,19,3);
				reward(u,400+n*92,380,((Var)("Gezeitensiegel %d von 9"))%n);
				if(n==9){
					put(u,13,1);
					put(u,17,1);
					reward(u,4900,1100,"Alle Siegel vereint · Sternensäbel und Smaragdring");
				}
				effect("treasure",u.p,u.y);
			}
			else if(t5_=="place")SimPlaces.Use(this,u,world.islands[world.at(u.p)],(int)ctx[2].I);
			else if(t5_=="node")collect(u,world.islands[world.at(u.p)],ctx[2]);
			else if(t5_=="build")construct(u,ctx[2]);
			else if(t5_=="revive")rescue(u,ctx[2]);
			else if(t5_=="yard")supply(u,ctx[2]);
			else if(t5_=="release")release(u);
			else if(t5_=="board"||t5_=="ferry")board(u,ctx[2]);
			else if(t5_=="land")ashore(u);
			else if(t5_=="call")recall(u);
			else if(t5_=="helm")take_helm(u);
			else if(t5_=="gun"){
				if(u.gun>0)leave_gun(u);
				else {man_gun(u,ctx[2]);}
			}
			else if(t5_=="menu"){
				if(!T(practice))note(u.id,str(ctx[2]),"menu");
			}
			else if(t5_=="inn")step_in(u,ctx[2]);
			else if(t5_=="event"){
				@event.claimed.append(u.uid);
				put(u,9,3);
				put(u,7,2);
				effect("treasure",u.p,u.y);
				reward(u,(@event.kind==3?((Var)285):((Var)126)),74,"Treibgut geborgen");
			}
		}
		return default;
	}

	// Wunsch eines Bewohners erfüllen. Jeder Wunsch gilt einen Tag, der dritte auf einer Insel bringt eine Schatzkarte.
	public Var favor(Var u,Var id,Var i)
	{
		id=toint(id);i=toint(i);
		if(T(practice)||u.deck!=0||id<0||id!=world.at(u.p)||!In(id,world.loaded))return default;
		Var a=world.islands[id];
		Var person=SimGossip.partner(a,i);
		if(T(person.is_empty())||i>=SimFolk.NEIGHBOR)return default;
		if(a.kind!=0&&u.p.distance_to(a.plaza)>80.0||a.kind==0&&world.port_at(u.p)!=id)return default;
		Var day=SimGossip.today(age);
		Var wish=SimGossip.wish(world,a,person,day);
		if(T(wish.is_empty()))return default;
		Var done=u.d.get("favors",D());
		Var code=SimGossip.key(id,i);
		if(done.get(code,-1)==day)return note(u.id,person.name_+" hat heute alles.");
		if(available(u.d,wish.item_)<wish.n){
			return note(u.id,((Var)("Dir fehlen noch %d × %s"))%A(wish.n-available(u.d,wish.item_),SimBook.GOODS[wish.item_]));
		}
		foreach(Var old in Iter(done.keys())){
			if(done[old]<day)done.erase(old);
		}
		done[code]=day;
		{Var t6_=u.d;t6_.favors=done;}
		Var friends=u.d.get("friends",D());
		friends[id]=toint(friends.get(id,0))+1;
		{Var t7_=u.d;t7_.friends=friends;}
		put(u,wish.item_,-wish.n);
		reward(u,wish.gold,wish.xp,person.name_+" geholfen");
		if(friends[id]==3){
			put(u,15,1);
			note(u.id,((Var)("%s schenkt dir eine Schatzkarte · Inventar oder Taste 4"))%a.name_,"award");
		}
		return default;
	}

	public Var _access(Var u,Var v)
	{
		return tobool(!T(v.is_empty())&&u.id!=v.id&&!In(u.uid,v.d.blocked)&&!In(v.uid,u.d.blocked));
	}

	public Var _crew_leave(Var u)
	{
		if(u.crew_==u.id){
			foreach(Var _other in Iter(players.values())){
				Var other=_other;
				if(other.crew_==u.id&&other.id!=u.id){
					other.crew_=other.id;
					note(other.id,"Crew aufgelöst.");
				}
			}
		}
		else {u.crew_=u.id;}
		u.invite=0;
		note(u.id,"Du segelst wieder allein.");
		return default;
	}

	public Var _crew_size(Var captain)
	{
		captain=toint(captain);
		Var size=0;
		foreach(Var sailor in Iter(players.values())){
			if(sailor.crew_==captain)size+=1;
		}
		return toint(size);
	}

	public Var _guild_leave(Var u)
	{
		Var g=u.d.guild;
		if(g=="")return default;
		{Var t8_=u.d;t8_.guild="";}
		mark(u);
		if(guilds.get(g,"")==u.uid){
			guilds.erase(g);
			foreach(Var uid in Iter(profiles)){
				if(profiles[uid].guild==g){
					guilds[g]=uid;
					break;
				}
			}
		}
		note(u.id,"Gilde verlassen.");
		return default;
	}

	public Var _can_trade(Var u,Var v)
	{
		return tobool(T(_access(u,v))&&u.respawn<=0&&v.respawn<=0&&u.p.distance_to(v.p)<12.0&&world.port_at(u.p)>=0&&world.port_at(v.p)>=0);
	}

	public Var _social(Var u,Var op,Var a,Var b,Var s)
	{
		a=toint(a);b=toint(b);
		Var id=u.id;
		Var v=players.get(a,D());
		{
			Var t9_=op;
			if(t9_=="invite"){
				if(!T(_access(u,v))||u.crew_!=id||_crew_size(id)>=8||u.crew_==v.crew_)return default;
				v.invite=id;
				note(a,u.d.name_+" lädt dich in die Crew ein.   [P]","award");
				note(id,"Einladung gesendet.");
			}
			else if(t9_=="join"){
				if(u.invite!=a||!T(_access(u,v))||v.crew_!=a||_crew_size(a)>=8)return default;
				_crew_leave(u);
				u.crew_=a;
				u.invite=0;
				note(id,"Jetzt in der Crew von "+v.d.name_,"award");
				note(a,u.d.name_+" ist beigetreten.");
			}
			else if(t9_=="leave")_crew_leave(u);
			else if(t9_=="decline"){
				u.invite=0;
				u.ginvite=0;
				trade_offers.erase(id);
			}
			else if(t9_=="guild"){
				if(u.d.guild!="")return default;
				Var tag=SimBook.clean(s,18);
				if(tag.length()<3)return note(id,"Mindestens 3 Buchstaben.");
				foreach(Var t in Iter(guilds)){
					if(t.nocasecmp_to(tag)==0)return note(id,"Dieser Gildenname ist vergeben.");
				}
				guilds[tag]=u.uid;
				{Var t10_=u.d;t10_.guild=tag;}
				mark(u);
				note(id,"Gilde gegründet · "+tag,"award");
			}
			else if(t9_=="guild_leave")_guild_leave(u);
			else if(t9_=="guild_invite"){
				if(!T(_access(u,v))||u.d.guild==""||v.d.guild!="")return default;
				v.ginvite=id;
				note(a,"Gildeneinladung · "+u.d.guild+"   [P]","award");
				note(id,"Einladung gesendet.");
			}
			else if(t9_=="guild_join"){
				if(u.ginvite!=a||!T(_access(u,v))||u.d.guild!=""||v.d.guild=="")return default;
				u.ginvite=0;
				{Var t11_=u.d;t11_.guild=v.d.guild;}
				mark(u);
				note(id,"Willkommen bei "+u.d.guild,"award");
			}
			else if(t9_=="offer"){
				if(!T(_can_trade(u,v)))return note(id,"Handel erfordert Nähe im selben Hafen.");
				if(b<0||b>=SimBook.GOODS.size()||!T(s.is_valid_int())||s.length()>5||toint(s)<0||available(u.d,b)<1)return default;
				if(In(a,trade_offers))return note(id,"Diese Person prüft noch ein Angebot.");
				trade_offers[a]=D("from",id,"item",b,"price",toint(s),"until",age+30.0);
				note(a,u.d.name_+" bietet "+SimBook.GOODS[b]+" an.   [P]","award");
				note(id,"Angebot übermittelt · 30 Sekunden gültig");
			}
			else if(t9_=="deal"){
				if(!In(id,trade_offers)||trade_offers[id].from_!=a)return default;
				Var offer_=trade_offers[id];
				trade_offers.erase(id);
				if(!T(_can_trade(u,v))||age>offer_.until_||available(v.d,offer_.item_)<1)return note(id,"Angebot nicht mehr verfügbar.");
				if(u.d.gold<offer_.price)return note(id,"Zu wenig Gold.");
				{Var t12_=u.d;t12_.gold-=offer_.price;}
				{Var t13_=v.d;t13_.gold+=offer_.price;}
				put(v,offer_.item_,-1);
				put(u,offer_.item_,1);
				note(id,"Handel abgeschlossen · "+SimBook.GOODS[offer_.item_],"loot");
				note(a,((Var)("Verkauft · +%d Gold"))%offer_.price,"loot");
			}
			else if(t9_=="block"){
				if(a==id||T(v.is_empty()))return default;
				if(In(v.uid,u.d.blocked)){
					u.d.blocked.erase(v.uid);
					note(id,"Blockierung aufgehoben.");
				}
				else if(u.d.blocked.size()<128){
					u.d.blocked.append(v.uid);
					if(T(friendly(id,a)))_crew_leave(u);
					if(u.invite==a)u.invite=0;
					if(u.ginvite==a)u.ginvite=0;
					if(In(id,trade_offers)&&trade_offers[id].from_==a)trade_offers.erase(id);
					note(id,"Blockiert · Nachrichten und Einladungen deaktiviert.");
				}
				mark(u);
			}
			else if(t9_=="report"){
				if(T(v.is_empty())||id==a||age-u.last_report<15.0)return default;
				u.last_report=age;
				complaints.append(D("utc",Time.get_datetime_string_from_system(true),"by",u.uid,"reported",v.uid,"name",v.d.name_,"reason",SimBook.clean_text(s,100)));
				note(id,"Meldung beim Server hinterlegt.");
			}
			else if(t9_=="chat"){
				if(age-u.last_msg<1.1)return default;
				Var msg=SimBook.clean_text(s);
				if(msg=="")return default;
				u.last_msg=age;
				foreach(Var r in Iter(players.values())){
					if(r.id!=id&&!T(_access(u,r)))continue;
					if(a==1&&!T(friendly(id,r.id)))continue;
					if(a==2&&(u.d.guild==""||u.d.guild!=r.d.guild))continue;
					note(r.id,A("Welt","Crew","Gilde")[clampi(a,0,2)]+" · "+u.d.name_+"  "+msg,"chat");
				}
			}
		}
		return default;
	}

	public Var command(Var id,Var op)=>command(id,op,((Var)0),((Var)0),((Var)""));
	public Var command(Var id,Var op,Var a)=>command(id,op,a,((Var)0),((Var)""));
	public Var command(Var id,Var op,Var a,Var b)=>command(id,op,a,b,((Var)""));
	public Var command(Var id,Var op,Var a,Var b,Var s)
	{
		id=toint(id);a=toint(a);b=toint(b);
		if(!In(id,players)||s.length()>160||op.length()>18)return default;
		Var u=players[id];
		// Wer bewusstlos ist, kann um Hilfe rufen, melden und blockieren, sonst aber nichts tun.
		if(u.respawn>0&&!In(op,A("chat","report","block","decline")))return default;
		if(T(practice)&&!In(op,A("rig","drill","lines","helm","land","interact","anchor")))return default;
		{
			Var t14_=op;
			if(t14_=="eat")dine(u,a);
			else if(t14_=="round")treat(u);
			else if(t14_=="story")story(u,a);
			else if(t14_=="favor")favor(u,a,b);
			else if(t14_=="battery")quick_gun(u);
			else if(t14_=="whistle")rescue_duck(u,true);
			else if(t14_=="northstar"){
				if(u.deck!=0)return note(id,"An Bord schießt du mit den Schiffskanonen.");
				u.handgun=!T(u.handgun);
				note(id,(T(u.handgun)?((Var)("Nordstern · Linksklick zum Schießen · 5 zum Wegstecken")):((Var)("Säbel bereit"))));
			}
			else if(t14_=="launch_help"){
				if(!T(unfinished(id))||u.deck!=0||world.port_at(u.p)!=0)return default;
				if(u.d.build_!=0||!T(u.d.yard.is_empty()))return note(id,"Der Bau läuft schon. Mit E weiterbauen.");
				finish_build(id);
				spawn_boat(u,0);
				effect("splash",fleet[id].p,0.3);
				note(id,"Die Werft stellt dir eine Jolle · F ans Ruder","award");
			}
			else if(t14_=="assist"){
				{Var t15_=u.d;t15_.assist=!T(u.d.assist);}
				mark(u);
				note(id,(T(u.d.assist)?((Var)("Direktruder · A/D loslassen zum Zentrieren")):((Var)("Handruder · C zum Zentrieren"))));
			}
			else if(t14_=="develop")develop(u,a);
			else if(t14_=="harvest")harvest(u,a);
			else if(t14_=="wharf")wharf(u,a);
			else if(t14_=="squad")squad(u,a,b);
			else if(t14_=="staff")staff(u,a,b);
			else if(t14_=="tax")collect_tax(u);
			else if(t14_=="prize")take_prize(u,a);
			else if(t14_=="grapple")grapple(u);
			else if(t14_=="claim")claim(u);
			else if(t14_=="interact"){
				if(age-u.last_use<0.24)return default;
				u.last_use=age;
				_interact(u);
			}
			else if(t14_=="helm"){
				if(In(u.deck,fleet))take_helm(u);
				else if(u.deck==0){
					if(T(relaxed)&&T(SimBook.intro_return(u.d,u.p,fleet[id]))){
						board(u,id,true);
						return default;
					}
					Var found=near_ship(u);
					if(found>0)board(u,found,true);
					else if(T(unfinished(id)))note(id,"Dein Boot ist noch im Bau · Bauplatz am Steg");
					else if(world.port_at(u.p)>=0&&world.dock(world.port_at(u.p)).distance_to(u.p)<12&&u.p.distance_to(fleet[id].p)<100)board(u,id,true);
					else {note(id,"Gehe zu einem eigenen oder befreundeten Schiff.");}
				}
			}
			else if(t14_=="land"){
				if(u.deck!=0)ashore(u);
				else if(u.deck==0){
					Var target=near_ship(u);
					if(target!=0)board(u,target);
				}
			}
			else if(t14_=="rig"){
				if(!T(u.helm_)||!In(u.deck,fleet)||fleet[u.deck].pilot!=id)return default;
				Var r=fleet[u.deck].body;
				{
					Var t16_=a;
					if(t16_==0)r.order=0.0;
					else if(t16_==1)r.group=posmod(r.group+1,5);
					else if(t16_==2){
						r.auto=!T(r.auto);
						r.task=0;
					}
					else if(t16_==3||t16_==4||t16_==5)r.maneuver(a-2,fleet[u.deck].yaw);
					else if(t16_==6)r.task=0;
					else if(t16_==7||t16_==8){
						if(T(fleet[u.deck].anchor)||T(fleet[u.deck].line_))return default;
						for(long _j=0,_je=4;_j<_je;_j++){
							Var j=_j;
							if(r.group==4||j==r.group){{Var t17_=r.orders;t17_[j]=clampf(r.orders[j]+(a==7?((Var)0.25):((Var)(-0.25))),0,1);}}
						}
						{Var t18_=fleet[u.deck];t18_.sail_=ceili(r.orders.max()*3.0);}
						r.last_sail=fleet[u.deck].sail_;
					}
				}
			}
			else if(t14_=="lines"){
				if(T(u.helm_))lines_order(fleet[u.deck]);
			}
			else if(t14_=="anchor"){
				// Direktbefehl (Menü, Benchmark, Tests). Die Haltetaste am Ruder ruft dieselbe Funktion.
				if(T(u.helm_)&&In(u.deck,fleet)&&fleet[u.deck].pilot==id)anchor_order(fleet[u.deck]);
			}
			else if(t14_=="hire"){
				if(T(practice)||world.port_at(u.p)<0||a<0||a>3||In(a,u.d.hands))return default;
				if(u.d.gold<SimBook.WAGES[a])return note(id,"Zu wenig Gold.");
				{Var t19_=u.d;t19_.gold-=SimBook.WAGES[a];}
				u.d.hands.append(a);
				{Var t20_=u.d.mates;t20_[a]=SimBook.resident(world.port_at(u.p),a);}
				mark(u);
				note(id,SimBook.HANDS[a]+" angeheuert · "+SimBook.BENEFITS[a],"award");
			}
			else if(t14_=="duel"){
				Var port=world.port_at(u.p);
				if(T(practice)||port<=0||In(port,u.d.captains)||T(unfinished(id))||!T(moored(u)))return note(id,"Erst das Schiff im fremden Hafen sichern.");
				foreach(Var rival in Iter(mobs.values())){
					if(T(rival.has("captain"))&&rival.home==port&&rival.life>0)return note(id,"Die schwarze Flagge wartet südlich des Stegs.");
				}
				Var rank=1+world.ports.find(port)%3;
				Var p=duel_spot(port,rank+1);
				Var foe=_spawn(6,p,port,rank,true);
				foe.captain=rank-1;
				foe.life=260+75*rank;
				foe.max_life=foe.life;
				foe.hull_=rank+1;
				foe.yaw=0;
				note(id,SimBook.CAPTAINS[foe.captain]+" wartet südlich vom Kai. Feuer erst außerhalb des Hafens!","award");
			}
			else if(t14_=="drill"){
				if(T(practice)){
					if(a>=1&&a<=8)lesson=a;
					reset_drill(u);
				}
			}
			else if(t14_=="recall")recall(u);
			else if(t14_=="rescue"){
				if(age-u.last_hit<16||age-fleet[id].last_hit<16)return note(id,"Rettung erst außerhalb des Kampfes möglich.");
				_fatal(u,"Rückkehr zum Heimathafen",true);
			}
			else if(t14_=="shout")SimOrders.give(this,u,a,b);
			else if(t14_=="use")use_item(u,a);
			else if(t14_=="food"){
				foreach(Var i in Iter(A(8,3,18))){
					if(u.d.bag[i]>0)return use_item(u,i);
				}
				note(id,"Kein Proviant vorhanden.");
			}
			else if(t14_=="craft")make(u,a);
			else if(t14_=="skill")learn(u,a);
			else if(t14_=="store")store(u,a,b);
			else if(t14_=="trade")port_trade(u,a,b,s);
			else if(t14_=="hull")buy_hull(u,a);
			else if(t14_=="order"){
				if(a>0)commission(u,a);
				else {cancel_order(u);}
			}
			else if(t14_=="supply")supply(u,id);
			else if(t14_=="upgrade")refit(u,a);
			else if(t14_=="style")repaint(u,a,b,s);
			else if(t14_=="accept")accept(u,a);
			else if(t14_=="deliver")deliver(u);
			else if(t14_=="abandon"){
				{Var t21_=u.d;t21_.quest=D();}
				{Var t22_=u.d;t22_.intro=false;}
				mark(u);
			}
			else if(t14_=="tutorial"){
				{Var t23_=u.d;t23_.tutorial_=clampi(a,0,7);}
				mark(u);
			}
			else if(t14_=="wave")u.emote=2.2;
			else {_social(u,op,a,b,s);}
		}
		return default;
	}

	// Freies Wasser südlich des Kais, außerhalb der Schutzzone, für den Hafenverteidiger.
	public Var duel_spot(Var port,Var hull)
	{
		port=toint(port);hull=toint(hull);
		Var kai=world.dock(port);
		foreach(Var dist in Iter(A(89.0,104.0,120.0,140.0))){
			foreach(Var dx in Iter(A(0.0,24.0,-24.0,48.0,-48.0))){
				Var p=kai+Vec2(dx,dist);
				if(!T(world.safe(p))&&T(_ship_clear(p,0.0,hull)))return p;
			}
		}
		// Häfen am Rand der Karte haben im Süden kein Wasser.
		Var a=world.islands[port];
		foreach(Var ring in Iter(A(14.0,30.0,50.0))){
			for(long _i=0,_ie=24;_i<_ie;_i++){
				Var i=_i;
				Var p2=a.p+Vector2.DOWN.rotated(TAU*i/24.0)*(a.safe_+ring);
				if(!T(world.safe(p2))&&T(_ship_clear(p2,0.0,hull)))return p2;
			}
		}
		return kai+Vec2(0,89);
	}

	public Var manifest(Var u)
	{
		Var port=world.port_at(u.p);
		Var table=A();
		if(port>=0){
			foreach(Var kind in Iter(SimBook.QUEST.size()))table.append(contract(u.d,port,kind));
		}
		Var others=A();
		foreach(Var other in Iter(players.values())){
			others.append(A(other.id,other.d.name_,SimBook.level(other.d.xp),other.d.guild,other.crew_,In(other.uid,u.d.blocked),other.p.distance_to(u.p)<12));
		}
		return D("tax",SimBook.tribute(u.d,age),"prices",prices(port,u.d),"board",table,"people",others,"trade",trade_offers.get(u.id,D()),"rank",standings,"invite",u.invite,"ginvite",u.ginvite,"crew",u.crew_,"pvp",pvp,"moored",moored(u));
	}

	public Var profile(Var u)
	{
		Var result=u.d.duplicate(true);
		result.erase("voyage");
		result.erase("blocked");
		return result;
	}

	public Var reset_drill(Var u)
	{
		drill_stage=0;
		result="";
		hold_time=0.0;
		wind=(lesson==2?PI/2:(lesson==3?((Var)0.0):((Var)0.7)));
		if(u.deck!=0)leave_deck(u);
		{Var t24_=u.d;t24_.build_=SimBook.BUILT;}
		{Var t25_=u.d;t25_.hull_=(lesson>=4?((Var)3):((Var)0));}
		{Var t26_=u.d;t26_.tutorial_=10;}
		{Var t27_=u.d;t27_.quest=D();}
		{Var t28_=u.d;t28_.hp=SimBook.max_hp(u.d);}
		u.respawn=0;
		Var ship=fleet[u.id];
		spawn_boat(u,0);
		ship.p=world.dock(0)+Vec2(4.5,49);
		ship.yaw=0;
		ship.anchor=false;
		ship.throttle=0;
		ship.sail_=1;
		ship.speed=1.95;
		if(lesson==2){
			ship.p=world.dock(0)+Vec2(-16,49);
			ship.yaw=-0.08;
		}
		else if(lesson==3){
			ship.p=training_goal()+Vec2(0,35);
			ship.speed=2.18;
			ship.sail_=1;
		}
		{Var t29_=ship.body;t29_.vel=SimBook.fwd(ship.yaw)*ship.speed;}
		ship.body.set_area(1);
		{Var t30_=ship.body;t30_.area_=ship.body.orders.duplicate();}
		if(lesson>=4){
			course=(Var)SimSchool.New();
			course.setup(lesson-4,ship,world);
			ship.body=(Var)SimSailing.New(3);
			wind=PI;
			{Var t31_=ship.body;t31_.air=Vector2.DOWN*12*SimSailing.KN;}
		}
		else {course=Nil;}
		board(u,u.id,lesson!=4);
		notices[u.id]=A();
		{Var t32_=u.d;t32_.intro=false;}
		mark(u);
		return default;
	}

	public Var _errand(Var u,Var i)
	{
		i=toint(i);
		Var id=world.port_at(u.p);
		if(id<0||T(practice))return default;
		Var stage=SimBook.errand(u.d,id);
		Var speaker=SimBook.neighbor(id,i)+" · ";
		Var names=A(SimBook.neighbor(id,0),SimBook.neighbor(id,1),SimBook.neighbor(id,2));
		// Hinweise und Dank stehen im Gespräch (Gossip.errand_line).
		if(i!=stage)return default;
		{Var t33_=u.d.beacons;t33_[id]=stage+1;}
		mark(u);
		effect("treasure",u.p,u.y+1.0);
		if(i==0)note(u.id,speaker+"Das Leuchtfeuer ist zerbrochen! Bring die Scherben zu "+names[1]+".","pin");
		else if(i==1)note(u.id,speaker+"Die neue Linse ist fertig. Bring sie zu "+names[2]+"!","pin");
		else{
			put(u,8,2);
			reward(u,65,40,"Leuchtfeuer gerettet · 2 Proviant");
		}
		return default;
	}
}
}
