#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class SimVoyage : SimPorts
{
	public const long RUN=1;
	public const long DIVE=2;
	public const long RISE=4;
	public const long COMFORT=RISE;
	public const long ATTACK=8;
	public const long BRAKE=16;
	public const long DODGE=32;
	public const long JUMP=64;
	public const long GUARD=128;
	// Wer die Verbindung kurz verliert, findet danach in seine Crew zurück: Profil -> [Profil des Kapitäns, an Bord, Ablauf].
	public const double REUNION=90.0;
	// NPC-Segler (Piraten, Händler, Kriegsschiff) haben denselben Rumpf wie Spielerschiffe.
	public static readonly Var NPC_SHIPS=A(1,2,6);
	// ---------- Laufen und Springen ----------
	// Am Boden greifen die Füße: zügig anlaufen, noch schneller bremsen, in Kurven kurz rutschen.
	// In der Luft bleibt der Schwung erhalten und lässt sich nur sanft lenken.
	public const double RUN_UP=34.0;
	public const double HALT=46.0;
	public const double TURN_GRIP=62.0;
	public const double AIR_GRIP=13.0;
	public const double JUMP_SPEED=7.6;
	public const double GRAVITY=20.8;
	// Kurz nach der Kante springt man noch, ein etwas zu früher Druck gilt bei der Landung.
	public const double COYOTE=0.11;
	public const double JUMP_BUFFER=0.13;
	// Schwimmen. Wasserlinie des Körpers (Fußpunkt) liegt 0,57 m unter dem mittleren Wasserspiegel und folgt
	// dem Seegang derselben Wellenformel wie Rümpfe und Wasser-Shader (Seegangstärke vom eigenen Schiff).
	public const double FLOAT=-0.57;
	public const double SWIM=3.9;
	public const double SWIM_DEEP=4.2;
	public Var parted=D();
	public Var practice=false;
	public Var drills=0;
	public Var drill_stage=0;
	public Var lesson=1;
	public Var hold_time=0.0;
	public Var result="";
	public Var dropped_at;

	// Platz des Dorfs im Heimathafen. Wer allein spielt, wohnt am Fahnenmast. Im Netz behält jeder seinen Platz, solange er
	// frei ist. Neue nehmen zuerst Plätze, die auch keinem abwesenden Spieler gehören.
	public Var _quarter(Var uid,Var d)
	{
		int room=(int)SimChart.room(world.islands[0]).I;
		var used=new int[room];
		var kept=new bool[room];
		foreach(Var other in Iter(players.values())){
			int q=(int)other.get("quarter",0).I;
			if(q>=0&&q<room)used[q]++;
		}
		foreach(Var key in Iter(profiles.keys())){
			int q=(int)profiles[key].get("quarter",-1).I;
			if(key!=uid&&q>=0&&q<room)kept[q]=true;
		}
		int mine=(int)d.get("quarter",-1).I;
		bool known=mine>=0&&mine<room;
		if(known&&used[mine]==0)return mine;
		int best=0;
		for(int q=1;q<room;q++)if(used[q]*2+(kept[q]?1:0)<used[best]*2+(kept[best]?1:0))best=q;
		if(!known)d["quarter"]=best;
		return best;
	}

	public SimVoyage()
	{
		dropped_at=Vector2.ZERO;
	}
	public static new SimVoyage New()=>new SimVoyage();

	public Var join(Var id,Var uid,Var alias,Var look)
	{
		id=toint(id);
		if(id<=0||uid.length()<3||In(id,players)||players.size()>=SimBook.LIMIT)return D();
		foreach(Var other in Iter(players.values())){
			if(other.uid==uid)return D();
		}
		Var name=SimBook.clean(alias);
		if(name.length()<2)name="Pirat "+str(id%1000);
		if(!T(SimBook.allowed_look(look)))return D();
		if(!T(profiles.has(uid))){
			profiles[uid]=SimBook.hero(name,look);
			{Var t1_=profiles[uid];t1_.quest=contract(profiles[uid],0,0,true);}
		}
		Var d=profiles[uid];
		if(!T(d.has("beacons")))d.beacons=D();
		if(!T(d.has("assist")))d.assist=true;
		d.ducks=toint(d.get("ducks",0))&SimBook.FLOCK;
		if(!T(d.has("hunger")))d.hunger=100.0;
		if(!T(d.has("village")))d.village_=A();
		while(d.village_.size()<SimBook.DISTRICTS.size())d.village_.append(0);
		if(!T(d.has("yields")))d["yields"]=D();
		if(!T(d.has("towns")))d.towns=A();
		if(!T(d.has("tax_time")))d.tax_time=age;
		if(!T(d.has("raids")))d.raids=0;
		if(!T(d.has("camps")))d.camps=0;
		if(!T(d.has("prize"))){
			d.prize=d.bag.duplicate();
			d.prize.fill(0);
		}
		if(!T(d.has("mates")))d.mates=D();
		if(!T(d.has("hands")))d.hands=A();
		if(!T(d.has("captains")))d.captains=A();
		if(!T(d.has("seals")))d.seals=A();
		if(!T(d.has("order")))d.order=D();
		if(!T(d.has("build"))){
			d.build_=SimBook.BUILT;
			d.yard=D();
			d.helped=0;
		}
		SimTale.adopt(d);
		SimStaff.adopt(d);
		SimSquad.adopt(d);
		world.ensure(d.home);
		d.name_=name;
		d.look_=look.duplicate();
		Var u=D("id",id,"uid",uid,"d",d,"p",world.spawn(d.home),"y",SimBook.PIERY,"yaw",0.0,"v",Vector2.ZERO,"vy",0.0,"life",SimBook.vitality(d),"air",100.0,"stamina",100.0,"last_hit",-20.0,"safe_until",age+5.0,"act",0.0,"attack",0.0,"shot",0.0,"eat",0.0,"repair",0.0,"powder",false,"guard",false,"dodge",0.0,"dash",0.0,"jump",0.0,"state",0,"emote",0.0,"swing",0,"handgun",false,"yaw_input",0.0,"input",Vector2.ZERO,"mask",0,"previous",0,"stamp",age,"last_use",-1.0,"crew",id,"invite",0,"ginvite",0,"deck",0,"helm",false,"local",Vector2.ZERO,"aboard",-1.0,"on_floor",true,"wet",false,"depth",false,"radar",0.0,"old_port",-1,"trade",0.0,"dealt",0.0,"last_msg",-20.0,"last_report",-20.0,"last_ping",-10.0,"respawn",0.0,"downed",false,"look",false,"return_ship",0,"gun",0,"elev",0.45,"room",-1,"stool",A());
		u["quarter"]=_quarter(uid,d);
		Var boat=D("id",id,"p",Vector2.ZERO,"yaw",PI,"speed",0.0,"sail",0,"pilot",0,"steer",0.0,"throttle",0.0,"fire",0.0,"last_hit",-99.0,"anchor",true,"line",false,"winch",0.0,"braking",false,"drift",0.0,"last_bump",-99.0,"last_ram",-99.0,"reload",A(0.0,0.0));
		if(!T(d.order.is_empty()))_settle_order(d,id);
		players[id]=u;
		fleet[id]=boat;
		spawn_boat(u,d.home);
		if(d.build_<SimBook.BUILT&&T(d.has("voyage"))){
			Var keep=d.voyage;
			keep[3]=boat.p.x;
			keep[4]=boat.p.y;
			keep[6]=0;
		}
		if(T(d.has("voyage"))){
			Var save=d.voyage;
			Var place=Vec2(save[0],save[1]);
			Var pos=Vec2(save[3],save[4]);
			if(place.abs().x<=SimBook.EDGE&&place.abs().y<=SimBook.EDGE&&pos.abs().x<=SimBook.EDGE&&pos.abs().y<=SimBook.EDGE){
				world.ensure(world.at(place));
				boat.p=pos;
				boat.yaw=save[5];
				boat.line_=T(d.get("tied",false))&&world.port_at(pos)>=0;
				boat.anchor=!T(boat.line_);
				Var near=world.at(pos);
				if(near>=0&&T(SimChart.slip(world.islands[near],pos,SimBook.WIDTH[d.hull_]*0.5)))spawn_boat(u,near);
				u.p=place;
				u.yaw=save[2];
				u.y=maxf(world.ground(place),-0.58);
				u.life=clampi(save[7],1,SimBook.vitality(d));
				if(save[6]==1||(u.p.distance_to(boat.p)<4.0&&u.y<0))board(u,id,false);
			}
			Var keep2=d.get("trim_state",D());
			if(!T(keep2.is_empty())){
				Var r=boat.body;
				r.water=keep2.water;
				r.damage_=keep2.damage_.duplicate();
				r.broken=keep2.broken;
				r.trim=keep2.trim.duplicate();
				r.wanted=keep2.wanted.duplicate();
				r.auto=keep2.auto;
				r.group=keep2.group;
			}
			d.erase("voyage");
		}
		if(d.build_<SimBook.BUILT){
			note(id,(d.build_==0&&T(d.yard.is_empty())?((Var)("N   Kostenlose Jolle   ·   E   Boot selbst bauen")):((Var)("J   Deinen Bootsbau fortsetzen"))),"award");
		}
		_reunite();
		mark(u);
		return u;
	}

	public virtual Var save_player(Var u)
	{
		Var s=fleet[u.id];
		Var r=s.body;
		{Var t3_=u.d;t3_.trim_state=D("damage",r.damage_.duplicate(),"water",r.water,"broken",r.broken,"trim",r.trim.duplicate(),"wanted",r.wanted.duplicate(),"auto",r.auto,"group",r.group);}
		{Var t4_=u.d;t4_.tied=s.line_;}
		{Var t5_=u.d;t5_.voyage=A(u.p.x,u.p.y,u.yaw,s.p.x,s.p.y,s.yaw,(u.deck==u.id?((Var)1):((Var)0)),u.life);}
		return default;
	}

	public Var leave_deck(Var u)
	{
		if(T(u.helm_))release(u);
		u.gun=0;
		if(In(u.deck,mobs)&&mobs[u.deck].boarded==u.id){
			{Var t6_=mobs[u.deck];t6_.boarded=0;}
			foreach(Var mate in Iter(players.values())){
				if(mate.id!=u.id&&mate.deck==u.deck){
					{Var t7_=mobs[u.deck];t7_.boarded=mate.id;}
					break;
				}
			}
		}
		u.deck=0;
		u.aboard=age+0.9;
		u.on_floor=false;
		return default;
	}

	public Var _part(Var u,Var captain)
	{
		parted[u.uid]=A(captain.uid,u.deck==captain.id,age+REUNION);
		return default;
	}

	// Führt nach der Rückkehr eines Mitglieds oder des Kapitäns die getrennten Leute wieder zusammen.
	public Var _reunite()
	{
		foreach(Var _u in Iter(players.values())){
			Var u=_u;
			if(!T(parted.has(u.uid)))continue;
			Var bond=parted[u.uid];
			if(bond[2]<age||u.crew_!=u.id){
				parted.erase(u.uid);
				continue;
			}
			foreach(Var captain in Iter(players.values())){
				if(captain.uid!=bond[0])continue;
				parted.erase(u.uid);
				Var size=0;
				Var followers=0;
				foreach(Var other in Iter(players.values())){
					if(other.crew_==captain.id)size+=1;
					if(other.crew_==u.id&&other.id!=u.id)followers+=1;
				}
				if(captain.crew_!=captain.id||size>=8||followers>0||In(captain.uid,u.d.blocked)||In(u.uid,captain.d.blocked))break;
				u.crew_=captain.id;
				u.invite=0;
				note(u.id,"Zurück in der Crew von "+captain.d.name_,"award");
				note(captain.id,u.d.name_+" ist zurück.");
				if(T(bond[1])&&u.respawn<=0&&(u.deck==0||u.deck==u.id))board(u,captain.id);
				break;
			}
		}
		return default;
	}

	public Var leave(Var id)
	{
		id=toint(id);
		if(!T(players.has(id)))return default;
		Var u=players[id];
		save_player(u);
		if(u.crew_!=id&&In(u.crew_,players))_part(u,players[u.crew_]);
		foreach(Var _other in Iter(players.values())){
			Var other=_other;
			if(other.crew_==id&&other.id!=id){
				_part(other,u);
				other.crew_=other.id;
			}
			if(other.invite==id)other.invite=0;
			if(other.ginvite==id)other.ginvite=0;
			if(other.deck==id)leave_deck(other);
			if(T(trade_offers.has(other.id))&&trade_offers[other.id].from_==id)trade_offers.erase(other.id);
		}
		leave_deck(u);
		trade_offers.erase(id);
		players.erase(id);
		fleet.erase(id);
		notices.erase(id);
		dirty.erase(id);
		return default;
	}

	public Var spawn_boat(Var u,Var port)
	{
		port=toint(port);
		Var boat=fleet[u.id];
		Var loc=world.dock(port);
		Var w=SimBook.WIDTH[u.d.hull_]*0.5;
		for(long _i=0,_ie=32;_i<_ie;_i++){
			Var i=_i;
			Var col=floori((i%8)/2.0);
			Var trial=loc+Vec2((2.3+w+col*9.5)*(i%2==0?((Var)1):((Var)(-1))),1+maxf(0,SimBook.LENGTH[u.d.hull_]*0.5-6.0)+floori(i/8.0)*26.0);
			Var valid=true;
			foreach(Var other in Iter(fleet.values())){
				if(other.id!=u.id&&absf(other.p.x-trial.x)<w+SimBook.WIDTH[(players[other.id].d).hull_]*0.5+0.5&&absf(other.p.y-trial.y)<21.0){
					valid=false;
					break;
				}
			}
			if(T(valid)&&world.floor_y(trial)<(-0.7)&&T(_ship_clear(trial,PI,u.d.hull_))){
				boat.p=trial;
				break;
			}
			boat.p=loc+Vec2(4,1);
		}
		boat.body=(Var)SimSailing.New(u.d.hull_);
		boat.speed=0.0;
		boat.sail_=0;
		boat.yaw=PI;
		boat.anchor=true;
		boat.line_=false;
		boat.winch=0.0;
		boat.steer_=0.0;
		boat.pilot=0;
		return default;
	}

	public Var recall(Var u)
	{
		Var port=world.port_at(u.p);
		if(port<0)return note(u.id,"Dein Schiff kannst du im Hafen rufen.");
		if(T(unfinished(u.id)))return note(u.id,"Dein Boot ist noch im Bau.");
		Var ship=fleet[u.id];
		if(age-ship.last_hit<16.0||age-u.last_hit<16.0)return note(u.id,"Im Kampf kannst du dein Schiff nicht rufen.");
		foreach(Var other in Iter(players.values())){
			if(other.deck==u.id)return note(u.id,"Dein Schiff ist noch bemannt.");
		}
		spawn_boat(u,port);
		note(u.id,"Schiff am Steg · E an Bord · F Ruder · W segeln","loot");
		return default;
	}

	public Var release(Var u)
	{
		if(In(u.deck,fleet)&&fleet[u.deck].pilot==u.id){
			Var ship=fleet[u.deck];
			ship.pilot=0;
			// Unter Segeln hält die Wache den letzten Kurs, bis wieder jemand das Ruder nimmt.
			{Var t8_=ship.body;t8_.keep=(ship.sail_>0&&!T(ship.anchor)&&!T(ship.line_)?ship.yaw:NAN);}
		}
		u.helm_=false;
		return default;
	}

	public Var take_helm(Var u)
	{
		if(T(u.helm_)){
			release(u);
			return default;
		}
		if(!In(u.deck,fleet))return note(u.id,"Geh zuerst an Bord.");
		Var ship=fleet[u.deck];
		if(ship.pilot!=0)return note(u.id,"Das Ruder ist besetzt.");
		if(!T(friendly(u.id,ship.id)))return default;
		u.gun=0;
		ship.pilot=u.id;
		u.helm_=true;
		u.local_=Vec2(0,SimBook.LENGTH[(players[ship.id].d).hull_]*0.245);
		u.yaw=ship.yaw;
		u.v=Vector2.ZERO;
		u.y=SimBook.DECK;
		u.p=ship.p+u.local_.rotated(ship.yaw);
		_award(u,0);
		{Var t9_=u.d;t9_.tutorial_=maxi(u.d.tutorial_,2);}
		mark(u);
		if(age-u.get("helm_hint",-90.0)>60.0){
			u.helm_hint=age;
			if(!T(practice)&&T(u.d.assist))note(u.id,"N   Lotse zum Ziel    ·    WASD   Selbst steuern    ·    7   Befehl rufen");
			else {note(u.id,"Leertaste  Anker   ·   X  Leinen   ·   W/S  Segel   ·   A/D  Kurs");}
		}
		return default;
	}

	public Var friendly(Var a,Var b)
	{
		a=toint(a);b=toint(b);
		return tobool(In(a,players)&&In(b,players)&&(a==b||players[a].crew_==players[b].crew_));
	}

	public Var allied(Var a,Var b)
	{
		a=toint(a);b=toint(b);
		return tobool(T(friendly(a,b))||(In(a,players)&&In(b,players)&&!T(((players[a].d).guild).is_empty())&&(players[a].d).guild==(players[b].d).guild));
	}

	public Var vessel(Var id)
	{
		id=toint(id);
		return fleet.get(id,mobs.get(id,D()));
	}

	public Var size_of(Var id)
	{
		id=toint(id);
		if(In(id,players))return toint((players[id].d).hull_);
		if(In(id,mobs))return toint(mobs[id].hull_);
		return toint(0);
	}

	public Var deck_edge(Var loc,Var kind)
	{
		kind=toint(kind);
		Var t=loc.y/SimBook.LENGTH[kind];
		Var w=SimBook.WIDTH[kind]*0.49;
		Var width=w*(1.0-0.82*smoothstep(0.18,0.51,-t)-0.25*smoothstep(0.29,0.47,t));
		return tofloat(maxf(absf(loc.x)-width,maxf(-t-0.468,t-0.425)*SimBook.LENGTH[kind]));
	}

	public Var distance_to_deck(Var p,Var id)
	{
		id=toint(id);
		Var boat=vessel(id);
		return tofloat(deck_edge(((p-boat.p)).rotated(-boat.yaw),size_of(id)));
	}

	// Kostenlose Startjolle ohne Baubelohnungen. Auch für Tests und Benchmarks.
	public Var finish_build(Var id)
	{
		id=toint(id);
		if(!In(id,players))return default;
		{Var t10_=players[id].d;t10_.build_=SimBook.BUILT;}
		{Var t11_=players[id].d;t11_.yard=D();}
		mark(players[id]);
		return default;
	}

	public Var unfinished(Var id)
	{
		id=toint(id);
		return tobool(In(id,players)&&(players[id].d).build_<SimBook.BUILT);
	}

	// Nächster Bauplatz eines eigenen oder befreundeten Boots in Reichweite.
	public Var near_yard(Var u)
	{
		if(u.deck!=0||u.y<(-1.0))return toint(0);
		Var found=0;
		Var best=4.4;
		foreach(Var boat in Iter(fleet.values())){
			if(!T(unfinished(boat.id))||!T(friendly(boat.id,u.id)))continue;
			if(boat.p.distance_squared_to(u.p)>256)continue;
			Var dist=distance_to_deck(u.p,boat.id);
			if(boat.id==u.id)dist-=0.5;
			if(dist<best){
				best=dist;
				found=boat.id;
			}
		}
		return toint(found);
	}

	// Liefert Material an einen Bauplatz. Crewmitglieder dürfen beim Bau helfen.
	public Var construct(Var u,Var owner_id)
	{
		owner_id=toint(owner_id);
		if(!T(unfinished(owner_id))||!T(friendly(owner_id,u.id))||u.deck!=0)return default;
		if(distance_to_deck(u.p,owner_id)>5.2)return default;
		Var owner=players[owner_id];
		Var d=owner.d;
		Var missing=SimBook.build_missing(d);
		Var given=A();
		// Planken automatisch aus Treibholz sägen, wenn der Eigner in Phase 3 am Bauplatz steht.
		if(u.id==owner_id&&T(missing.has(9))&&available(u.d,9)+u.d.hold_[9]<missing[9]){
			Var need_planks=missing[9]-(available(u.d,9)+(u.id==owner_id?u.d.hold_[9]:((Var)0)));
			Var batches=mini(ceili(need_planks/2.0),(available(u.d,0)+u.d.hold_[0])/3);
			if(batches>0){
				Var timber=mini(available(u.d,0),batches*3);
				{Var t12_=u.d.bag;t12_[0]-=timber;}
				{Var t13_=u.d.hold_;t13_[0]-=batches*3-timber;}
				{Var t14_=u.d.bag;t14_[9]+=batches*2;}
				{Var t15_=u.d;t15_.crafted+=batches;}
				if(u.d.crafted>=5)_award(u,6);
				note(u.id,((Var)("Direkt am Bauplatz gesägt · %d × Planken"))%A(batches*2),"loot");
			}
		}
		foreach(Var item in Iter(missing)){
			Var amount=missing[item];
			Var from_bag=clampi(available(u.d,item),0,amount);
			Var from_hold=(u.id==owner_id?clampi(u.d.hold_[item],0,amount-from_bag):((Var)0));
			if(from_bag+from_hold<=0)continue;
			{Var t16_=u.d.bag;t16_[item]-=from_bag;}
			{Var t17_=u.d.hold_;t17_[item]-=from_hold;}
			{Var t18_=d.yard;t18_[item]=toint(d.yard.get(item,0))+from_bag+from_hold;}
			given.append(((Var)("%d × %s"))%A(from_bag+from_hold,SimBook.GOODS[item]));
		}
		if(T(given.is_empty())){
			Var list=A();
			foreach(Var item2 in Iter(missing))list.append(((Var)("%d × %s"))%A(missing[item2],SimBook.GOODS[item2]));
			return note(u.id,"Es fehlt noch: "+((Var)(", ")).join(list));
		}
		mark(u);
		mark(owner);
		Var ship=fleet[owner_id];
		effect("wood",ship.p,1.4);
		Var text=((Var)(", ")).join(given);
		if(u.id!=owner_id){
			{Var t19_=u.d;t19_.helped=toint(u.d.get("helped",0))+1;}
			_award(u,13);
			reward(u,0,25,"Beim Bau geholfen · "+text);
			note(owner_id,u.d.name_+" hilft beim Bau · "+text,"loot");
		}
		if(!T(SimBook.build_missing(d).is_empty())){
			note(u.id,"Verbaut · "+text+"     Noch: "+SimBook.build_text(d),"loot");
			return default;
		}
		Var stage=SimBook.BUILD[d.build_][0];
		d.build_+=1;
		d.yard=D();
		foreach(Var mate in Iter(crew_near(owner,60.0)+A(owner))){
			if(mate.id!=u.id&&mate.id!=owner_id)note(mate.id,owner.d.name_+"s Boot · "+stage+" geschafft","award");
		}
		if(d.build_<SimBook.BUILT){
			effect("treasure",ship.p,1.6);
			reward(owner,15,45,stage+" geschafft");
			note(owner_id,"Nächste Bauphase · "+SimBook.BUILD[d.build_][0]+"   ·   "+SimBook.build_text(d),"award");
			return default;
		}
		ship.line_=false;
		ship.winch=0.0;
		ship.anchor=true;
		ship.sail_=0;
		ship.speed=0.0;
		d.hp=SimBook.max_hp(d);
		effect("splash",ship.p,0.3);
		effect("treasure",ship.p,2.2);
		_award(owner,12);
		reward(owner,60,150,"Stapellauf · Die "+d.boat+" ist seeklar");
		note(owner_id,"E   An Bord gehen   ·   Unter H gibst du deinem Boot einen Namen","award");
		foreach(Var mate2 in Iter(crew_near(owner,200.0)))note(mate2.id,"Stapellauf · "+SimBook.whose(owner.d.name_)+" "+d.boat+" ist seeklar!","award");
		return default;
	}

	public Var can_board(Var u,Var id)
	{
		id=toint(id);
		if(In(id,fleet))return tobool(T(friendly(id,u.id))&&!T(unfinished(id)));
		if(In(id,mobs)){
			Var npc=mobs[id];
			if(T(npc.boarded)&&!T(friendly(u.id,npc.boarded)))return tobool(false);
			return tobool(In(npc.kind,A(1,2,6))&&npc.life>0&&npc.life<=npc.max_life*SimBook.GRAPPLE_RATIO&&!T(world.safe(npc.p)));
		}
		return tobool(false);
	}

	public Var grapple_target(Var u)
	{
		if(!In(u.deck,fleet)||T(practice)||T(world.safe(u.p)))return toint(0);
		if(!In(fleet[u.deck].pilot,A(0,u.id)))return toint(0);
		Var best=7.0+SimBook.WIDTH[size_of(u.deck)]*0.5;
		Var target=0;
		foreach(Var n in Iter(mobs.values())){
			if(T(n.boarded)||n.p.distance_squared_to(u.p)>900.0||!T(can_board(u,n.id)))continue;
			Var distance=distance_to_deck(u.p,n.id);
			if(distance<best){
				best=distance;
				target=n.id;
			}
		}
		return toint(target);
	}

	public Var near_ship(Var u)
	{
		Var found=0;
		Var best=(!T(practice)&&T(u.d.assist)?((Var)5.1):((Var)3.45));
		if(u.y<(-2.0))return toint(0);
		foreach(Var boat in Iter(fleet.values())){
			if(boat.id==u.deck||!T(can_board(u,boat.id)))continue;
			if(boat.p.distance_squared_to(u.p)>324)continue;
			Var dist=distance_to_deck(u.p,boat.id);
			if(boat.id==u.id)dist-=0.5;
			if(dist<best){
				best=dist;
				found=boat.id;
			}
		}
		foreach(Var npc in Iter(mobs.values())){
			if(npc.id==u.deck||npc.p.distance_squared_to(u.p)>324||!T(can_board(u,npc.id)))continue;
			Var dist2=distance_to_deck(u.p,npc.id);
			if(dist2<best){
				best=dist2;
				found=npc.id;
			}
		}
		return toint(found);
	}

	public Var board(Var u,Var id)=>board(u,id,((Var)false));
	public Var board(Var u,Var id,Var command)
	{
		id=toint(id);command=tobool(command);
		if(!T(can_board(u,id)))return default;
		Var ship=vessel(id);
		if(id<0)u.return_ship=(In(u.deck,fleet)?u.deck:u.id);
		if(u.deck!=0)leave_deck(u);
		u.deck=id;
		Var length=SimBook.LENGTH[size_of(id)];
		u.local_=(id<0?Vec2(0.72,minf(2.3,length*0.206)):Vec2(-0.74,length*0.21));
		if(id<0&&T(ship.boarded)){{Var t20_=u.local_;t20_.x=-0.72;u.local_=t20_;}}
		u.p=ship.p+u.local_.rotated(ship.yaw);
		u.y=SimBook.DECK;
		u.v=Vector2.ZERO;
		u.vy=0;
		u.wet=false;
		u.depth=false;
		u.on_floor=true;
		u.aboard=age+0.3;
		tutorial(u,0);
		if(id<0){
			ship.speed=0.0;
			if(!T(ship.boarded)){
				ship.boarded=u.id;
				ship.delay_=maxf(1.2,ship.delay_);
			}
			muster(ship);
			u.yaw=SimBook.heading(u.p.direction_to(SimBook.captain_at(ship)));
			u.yaw_input=u.yaw;
			u.act=0;
			u.guard=false;
			Var hands=crew_alive(ship);
			if(hands>0)note(u.id,"Entern · "+SimBook.plural(hands,"Matrose verteidigt","Matrosen verteidigen")+" das Deck · Linksklick schlägt, wen du anvisierst · Q blockt","award");
			else if(T(ship.get("struck",false)))note(u.id,"Der Kapitän hat sich ergeben · E   Schiff übernehmen","award");
			else {note(u.id,"Entern · Der Kapitän stellt sich zum Duell!","award");}
		}
		else{
			if(T(command))take_helm(u);
			else {note(u.id,"An Bord · F zum Steuern, G zum Verlassen");}
		}
		return default;
	}

	// Ausdauer-Erholung (1 = normal). Hunger und Gasthaus-Speisen ändern sie in SimTavern.cs.
	public virtual Var fed(Var _u)
	{
		return tofloat(1.0);
	}

	// Deckmannschaft beim ersten Entern aufstellen (Kampf und Kapitulation in SimBattle.cs).
	public Var muster(Var n)
	{
		if(T(n.has("crew"))||!In(n.kind,A(1,2,6)))return default;
		Var count=(n.kind==2?((Var)2):clampi(1+n.rank,2,4));
		Var crew=A();
		foreach(Var i in Iter(count)){
			Var hp=roundi((24+8*n.rank)*(n.kind==2?((Var)0.7):(n.kind==6?((Var)1.3):((Var)1.0))));
			crew.append(D("hp",hp,"max",hp,"cool",rng.randf_range(0.9,1.7),"act",0.0));
		}
		n.crew_=crew;
		n.struck=false;
		return default;
	}

	public Var crew_alive(Var n)
	{
		Var count=0;
		foreach(Var h in Iter(n.get("crew",A()))){
			if(h.hp>0)count+=1;
		}
		return toint(count);
	}

	public Var ashore(Var u)
	{
		if(u.deck==0)return default;
		Var boat=vessel(u.deck);
		if(!T(boat))return default;
		Var target=u.p;
		Var best=INF;
		Var bearing=SimBook.fwd(u.yaw);
		for(long _j=0,_je=24;_j<_je;_j++){
			Var j=_j;
			Var dir=Vector2.UP.rotated(TAU*j/24.0);
			for(long _k=2,_ke=L((u.deck>0&&(u.mask&COMFORT)!=0&&T(u.d.assist)&&T(boat.anchor)&&!T(practice)?((Var)26):((Var)17)));_k<_ke;_k++){
				Var k=_k;
				Var spot=u.p+dir*k;
				if(distance_to_deck(spot,u.deck)<0.45)continue;
				Var h=world.ground(spot);
				Var score=tofloat(k)-dir.dot(bearing)*1.5;
				if(h>0&&h<3.0)score-=31.0;
				if(score<best){
					best=score;
					target=spot;
				}
				if(h>0)break;
			}
		}
		leave_deck(u);
		u.p=world.resolve(target);
		u.y=maxf(0.06,world.ground(u.p));
		u.vy=1.5;
		u.v=Vector2.ZERO;
		u.aboard=age+0.9;
		if(u.d.tutorial_==3)tutorial(u,3);
		return default;
	}

	public Var _ship_clear(Var pos,Var yaw,Var hull)=>_ship_clear(pos,yaw,hull,((Var)0.0));
	public Var _ship_clear(Var pos,Var yaw,Var hull,Var draft)
	{
		yaw=tofloat(yaw);hull=toint(hull);draft=tofloat(draft);
		if(absf(pos.x)>SimBook.EDGE-2||absf(pos.y)>SimBook.EDGE-2)return tobool(false);
		Var id=world.at(pos);
		if(id==(-1))return tobool(true);
		Var a=world.islands[id];
		Var r=SimBook.WIDTH[hull]*0.41;
		Var l=SimBook.LENGTH[hull]*0.33;
		Var dir=SimBook.fwd(yaw);
		foreach(Var point in Iter(A(pos-dir*l,pos,pos+dir*l))){
			if(T(SimChart.pier(a,point,r-0.18))||T(SimChart.slip(a,point,r-0.18)))return tobool(false);
			if(SimChart.land(a,point)>(-maxf(r*0.27,draft*0.72)))return tobool(false);
		}
		return tobool(true);
	}

	public Var _manned(Var id)
	{
		id=toint(id);
		foreach(Var u in Iter(players.values())){
			if(u.deck==id)return tobool(true);
		}
		return tobool(false);
	}

	// Wie tief der Rumpf aufsitzt (m). Über 0 = nicht frei, wie _ship_clear; Stege und Rampen zählen 1 m.
	public Var _grounding(Var pos,Var yaw,Var hull)=>_grounding(pos,yaw,hull,((Var)0.0));
	public Var _grounding(Var pos,Var yaw,Var hull,Var draft)
	{
		yaw=tofloat(yaw);hull=toint(hull);draft=tofloat(draft);
		if(absf(pos.x)>SimBook.EDGE-2||absf(pos.y)>SimBook.EDGE-2)return tofloat(9.0);
		Var id=world.at(pos);
		if(id==(-1))return tofloat(-9.0);
		Var a=world.islands[id];
		Var r=SimBook.WIDTH[hull]*0.41;
		Var l=SimBook.LENGTH[hull]*0.33;
		Var dir=SimBook.fwd(yaw);
		Var worst=-9.0;
		foreach(Var point in Iter(A(pos-dir*l,pos,pos+dir*l))){
			if(T(SimChart.pier(a,point,r-0.18))||T(SimChart.slip(a,point,r-0.18)))worst=maxf(worst,1.0);
			worst=maxf(worst,SimChart.land(a,point)+maxf(r*0.27,draft*0.72));
		}
		return tofloat(worst);
	}

	// Kleinster Versatz (höchstens step m, 8 Richtungen), mit dem die Lage frei wird; sonst INF.
	// Where the hull runs into land, a jetty or a slipway: contact point, direction to free water, built of timber.
	// Empty if it is free or lies at the edge of the world.
	public Var _shore_contact(Var pos,Var yaw,Var hull,Var draft)
	{
		yaw=tofloat(yaw);hull=toint(hull);draft=tofloat(draft);
		Var id=world.at(pos);
		if(id==(-1)||absf(pos.x)>SimBook.EDGE-2||absf(pos.y)>SimBook.EDGE-2)return A();
		Var a=world.islands[id];
		Var r=SimBook.WIDTH[hull]*0.41;
		Var limit=-maxf(r*0.27,draft*0.72);
		Var dir=SimBook.fwd(yaw)*SimBook.LENGTH[hull]*0.33;
		Var worst=0.0;
		Var spot=Vector2.INF;
		Var timber=false;
		foreach(Var point in Iter(A(pos-dir,pos,pos+dir))){
			Var wood=T(SimChart.pier(a,point,r-0.18))||T(SimChart.slip(a,point,r-0.18));
			Var depth=(T(wood)?((Var)1.0):SimChart.land(a,point)-limit);
			if(depth>worst){
				worst=depth;
				spot=point;
				timber=wood;
			}
		}
		if(spot==Vector2.INF)return A();
		foreach(Var ring in Iter(A(0.45,1.2,2.6))){
			Var free=Vector2.ZERO;
			for(long _i=0,_ie=16;_i<_ie;_i++){
				Var way=Vector2.RIGHT.rotated(TAU*_i/16.0);
				Var q=spot+way*ring;
				if(T(SimChart.pier(a,q,r-0.18))||T(SimChart.slip(a,q,r-0.18))||SimChart.land(a,q)>limit)free-=way;
				else {free+=way;}
			}
			if(free.length_squared()>0.5){
				free=free.normalized();
				return A(spot-free*r*0.8,free,timber);
			}
		}
		return A();
	}

	// Rubbing along: splinters or sand, at most three times a second.
	public Var _scrape(Var ship,Var point,Var speed,Var timber)
	{
		if(speed<1.1||age-ship.get("scraped",-9.0)<0.32)return default;
		ship.scraped=age;
		effect("scrape",point,0.35,(T(timber)?((Var)1.0):((Var)0.0)));
		return default;
	}

	public Var _nudge_free(Var pos,Var yaw,Var hull,Var draft,Var step)
	{
		yaw=tofloat(yaw);hull=toint(hull);draft=tofloat(draft);step=tofloat(step);
		Var best=Vector2.INF;
		Var deepest=0.0;
		for(long _i=0,_ie=8;_i<_ie;_i++){
			Var i=_i;
			Var trial=pos+Vector2.UP.rotated(TAU*i/8.0)*step;
			Var depth=_grounding(trial,yaw,hull,draft);
			if(depth<=0.0&&(best==Vector2.INF||depth<deepest)){
				best=trial;
				deepest=depth;
			}
		}
		return best;
	}

	// Festgefahrenen Rumpf ins nächste freie Wasser (bis 16 m) gleiten lassen, höchstens 1,6 m/s, ohne Sprung.
	// Fahrt aufs Ufer zu wird dabei aufgehoben. Findet sich in der Kurslage nichts, dreht der Rumpf langsam frei.
	public Var _ease_off(Var ship,Var hull,Var r,Var dt)
	{
		hull=toint(hull);dt=tofloat(dt);
		foreach(Var ring in Iter(A(0.8,1.6,2.6,4.0,6.0,9.0,12.0,16.0))){
			Var goal=Vector2.INF;
			Var best=0.0;
			for(long _i=0,_ie=16;_i<_ie;_i++){
				Var i=_i;
				Var trial=ship.p+Vector2.UP.rotated(TAU*i/16.0)*ring;
				Var depth=_grounding(trial,ship.yaw,hull,r.draft);
				if(depth<=0.0&&(goal==Vector2.INF||depth<best)){
					goal=trial;
					best=depth;
				}
			}
			if(goal!=Vector2.INF){
				Var dir=ship.p.direction_to(goal);
				ship.p=ship.p.move_toward(goal,1.6*dt);
				Var into=r.vel.dot(-dir);
				if(into>0.0)r.vel+=dir*into;
				return default;
			}
		}
		foreach(Var turn in Iter(A(0.4,-0.4,0.8,-0.8,1.6,-1.6))){
			if(T(_ship_clear(ship.p,ship.yaw+turn,hull,r.draft))){
				ship.yaw=wrapf(ship.yaw+signf(turn)*minf(absf(turn),0.5*dt),-PI,PI);
				return default;
			}
		}
		return default;
	}

	public Var training_goal()
	{
		if(lesson>=4)return get("course").goal;
		return world.dock(0)+A(Vector2.ZERO,Vec2(4.5,0),Vec2(-4.5,0),Vec2(25,62))[lesson];
	}

	public Var assess_anchor(Var ship,Var dt)
	{
		dt=tofloat(dt);
		if(In(drill_stage,A(3,5)))return default;
		if(ship.winch!=0)return default;
		if(T(ship.anchor)&&ship.body.secure>0){
			Var error=ship.p.distance_to(training_goal());
			result=SimBook.figures("Zielabweichung %.1f m   ·   Auslauf %.1f m",A(error,ship.p.distance_to(dropped_at)));
			if(error>4.0){
				drill_stage=4;
				return default;
			}
			hold_time=ship.body.secure;
			drill_stage=(hold_time>=4?((Var)2):((Var)1));
		}
		else if(drill_stage==2&&!T(ship.anchor)){
			drill_stage=3;
			drills+=1;
			note(ship.pilot,"Manöver geschafft · Anker frei","award");
		}
		return default;
	}

	public Var anchor_order(Var ship)
	{
		if(T(practice)&&lesson==3&&drill_stage==5)return note(ship.pilot,"Fehlversuch · N für Neustart");
		if(T(practice)&&lesson==3&&drill_stage==3)return note(ship.pilot,"Übung abgeschlossen · N für Neustart");
		if(T(practice)&&lesson==3&&T(ship.anchor)&&drill_stage==1)return note(ship.pilot,"Erst vier Sekunden Halt prüfen.");
		if(T(ship.line_))return note(ship.pilot,"Erst mit X die Leinen lösen.");
		if(ship.winch!=0)return default;
		ship.throttle=0;
		if(T(practice)&&lesson==3&&!T(ship.anchor)){
			dropped_at=ship.p;
			hold_time=0.0;
			result="";
			drill_stage=0;
			if(ship.sail_!=0||ship.body.area_.max()>0.05||ship.body.vel.length()>1.2||ship.p.distance_to(training_goal())>4.0){
				drill_stage=5;
				result=SimBook.figures("Wurf bei %.1f m/s   ·   Segel %d   ·   Abstand %.1f m",A(absf(ship.speed),ship.sail_,ship.p.distance_to(training_goal())));
			}
		}
		if(T(practice)&&lesson==8)get("course").anchor_check(ship);
		ship.sail_=0;
		ship.body.set_area(0);
		ship.body.start_winch(ship);
		if(!T(ship.pilot))return default;
		if(ship.body.depth>ship.body.spec.rode)return note(ship.pilot,"Zu tief · Leine reicht nicht, Winde holt zurück.");
		if(T(practice)&&lesson==3)return default;
		note(ship.pilot,(T(ship.anchor)?((Var)("Anker wird gelichtet …")):((Var)("Kette läuft aus · Schiff hat noch Fahrt"))),"anchor");
		return default;
	}

	public Var lines_order(Var ship)
	{
		if(T(practice)&&lesson>=3)return note(ship.pilot,"Ankerübung · Leertaste für die Winde");
		if(T(ship.line_)){
			ship.line_=false;
			if(T(practice))drill_stage=2;
			ship.throttle=0;
			return note(ship.pilot,"Leinen los · Fahrwasser prüfen, dann W oder S");
		}
		Var port=world.port_at(ship.p);
		if(port<0)return note(ship.pilot,"Zum Hauptsteg auf der Südseite fahren.");
		Var off=ship.p-world.dock(port);
		if(T(practice)&&(port!=0||off.x*training_goal().x<0))return note(ship.pilot,"Falsche Stegseite · folge dem Ankersymbol.");
		Var w=SimBook.WIDTH[(players[ship.id].d).hull_]*0.5;
		if(absf(off.y)>6||absf(off.x)>w+4.4)return note(ship.pilot,"Näher längsseits an den Hauptsteg fahren.");
		if(absf(sin(ship.yaw))>sin(deg_to_rad(18)))return note(ship.pilot,"Parallel zum Steg ausrichten · höchstens 18°");
		if(ship.body.vel.length()>1.2||ship.sail_!=0||ship.body.area_.max()>0.06)return note(ship.pilot,"Segel auf 0 · auf höchstens 1,2 m/s abbremsen");
		if(T(ship.anchor)||ship.winch!=0)return note(ship.pilot,"Zuerst den Anker lichten.");
		if(T(practice)){
			result=SimBook.figures("Fest bei %.1f m/s   ·   %.1f°   ·   %.1f m zum Steg",A(absf(ship.speed),rad_to_deg(asin(absf(sin(ship.yaw)))),maxf(0,absf(off.x)-w-1.85)));
		}
		{Var t21_=ship.body;t21_.order=0;}
		ship.line_=true;
		if(T(practice))drill_stage=1;
		note(ship.pilot,"Fest in "+world.islands[port].name_+" · G an Land · X ablegen","award");
		return default;
	}

	// Everybody on deck is weight: a small boat leans to the side the crew stands on.
	public Var _ballast(Var ship)
	{
		Var sum=Vector2.ZERO;
		foreach(Var u in Iter(players.values())){
			if(u.deck==ship.id&&u.life>0&&!T(u.helm_))sum+=u.local_*SimSailing.CREW_WEIGHT;
		}
		return sum;
	}

	public Var steer(Var ship,Var dt)
	{
		dt=tofloat(dt);
		Var d=players[ship.id].d;
		if(ship.body.spec.kind!=d.hull_)ship.body=(Var)SimSailing.New(d.hull_);
		Var r=ship.body;
		if(d.build_<SimBook.BUILT)return default;
		if(T(practice)){
			r.depth=maxf(0.0,-world.floor_y(ship.p));
			r.air=(lesson>=4?Vector2.DOWN*12*SimSailing.KN:(lesson==2?Vec2(3.0,-4.8):Vec2(0,-5.1)));
			r.current=Vector2.ZERO;
			r.swell=0.0;
		}
		else {r.field(world,ship.p,age,wind,weather);}
		Var control=players.get(ship.pilot,D());
		Var held=0.0;
		r.trim_input=0;
		if(!T(control.is_empty())){
			held=-control.input_.y;
			Var turn=control.input_.x;
			if(!T(practice)&&T(control.d.assist)&&r.task==0&&T(control.mask&COMFORT)){
				// Tap W to depart, even from the starting anchorage. The winch still
				// runs and can only be operated by the current pilot.
				if(held>0.42&&ship.winch==0&&!T(control.mask&BRAKE)){
					if(T(ship.line_))lines_order(ship);
					else if(T(ship.anchor))anchor_order(ship);
				}
				r.order=turn*0.61;
			}
			else if(!T(practice)&&T(control.d.assist)&&r.task==0){
				// Direct helm with graduated return and counter-rudder on release.
				Var correction=(absf(ship.speed)>0.8?clampf(-r.omega*0.48,-0.19,0.19):((Var)0.0));
				if(ship.speed<0)correction=-correction;
				r.order=move_toward(r.order,(absf(turn)>0.01?turn*0.61:correction),dt*(turn!=0?((Var)2.45):((Var)1.65)));
			}
			else {r.order=clampf(r.order+turn*dt*1.14,-0.61,0.61);}
			r.trim_input=toint(tobool(control.mask&DODGE))-toint(tobool(control.mask&GUARD));
			if(T(control.mask&BRAKE)){
				if(r.hold_<0.7){
					r.hold_+=dt;
					if(r.hold_>=0.7)anchor_order(ship);
				}
			}
			else {r.hold_=0.0;}
			r.keep=NAN;
		}
		else{
			r.hold_=0.0;
			if(!T(is_nan(r.keep))&&!T(practice)){
				// Steuer losgelassen (etwa um eine Kanone zu bemannen): die Wache hält den Kurs, solange jemand an Bord ist.
				if(T(ship.anchor)||T(ship.line_)||ship.winch!=0||!T(_manned(ship.id)))r.keep=NAN;
				else {r.order=clampf(angle_difference(ship.yaw,r.keep)*1.1-r.omega*0.6,-0.61,0.61);}
			}
		}
		if(T(ship.line_)||T(ship.anchor)||ship.winch!=0)held=0.0;
		if(absf(held)>0.42){
			if(ship.throttle<=0.0){
				ship.sail_=clampi(ship.sail_+signi(roundi(held)),-1,3);
				r.set_area(ship.sail_);
				ship.throttle=(!T(practice)&&T(control.d.assist)?(T(control.mask&COMFORT)?((Var)0.29):((Var)0.39)):((Var)0.56));
			}
			else {ship.throttle-=dt;}
		}
		else {ship.throttle=0;}
		Var old=ship.p;
		Var previous=ship.yaw;
		Var winch=ship.winch;
		Var watch=T(control.is_empty())&&!T(is_nan(r.keep))&&T(d.assist);
		r.steering_help=!T(practice)&&(T(watch)||(!T(control.is_empty())&&T(control.d.assist)))&&r.task==0&&!T(ship.anchor)&&!T(ship.line_)&&ship.winch==0;
		r.comfort=T(r.steering_help)&&(T(watch)||(control.mask&COMFORT)!=0);
		r.easy_cruise=T(relaxed)&&T(r.comfort)&&ship.sail_==3&&world.at(ship.p)<0;
		r.braking=T(r.comfort)&&held<(-0.42)&&ship.speed>0.1;
		r.tailwind=T(r.easy_cruise)&&!T(r.braking)&&!T(control.is_empty())&&age<control.get("gust_until",0.0);
		r.rowing=T(r.steering_help)&&!T(control.is_empty())&&ship.sail_>0&&(control.mask&RUN)!=0&&control.stamina>(T(r.rowing)?((Var)0.0):((Var)24.0))&&ship.speed<6.45;
		r.ballast=_ballast(ship);
		r.step(ship,d,dt,age);
		if(r.slam>0.0&&age-ship.get("slammed",-9.0)>0.7){
			ship.slammed=age;
			effect("slam",ship.p+SimBook.fwd(ship.yaw)*SimBook.LENGTH[d.hull_]*0.38,clampf(r.slam*0.4,0.35,1.4),ship.yaw);
		}
		if(!T(practice)&&!T(control.is_empty())&&T(control.d.assist)&&T(control.mask&COMFORT)){
			if(ship.winch>0||T(ship.anchor)){
				r.vel*=exp(-dt*3.1);
				r.omega*=exp(-dt*5.0);
				ship.speed=r.vel.dot(SimBook.fwd(ship.yaw));
			}
		}
		if(T(ship.pilot)&&winch!=0&&ship.winch==0&&!T(practice)){
			note(ship.pilot,(T(ship.anchor)?((Var)("Anker am Grund")):((Var)("Anker an Bord"))),"anchor");
		}
		if(!T(_ship_clear(ship.p,ship.yaw,d.hull_,r.draft))){
			Var impact=0.0;
			Var contact=ship.p;
			Var sitting=_grounding(old,previous,d.hull_,r.draft);
			if(sitting>0.0){
				// Festgefahren: schon die alte Lage sitzt auf (mehr Tiefgang durch Ladung oder Wassereinbruch,
				// Stoß eines anderen Schiffs, Ankerschwojen). Nicht einfrieren: jede Bewegung, die nicht tiefer
				// aufläuft, bleibt erlaubt, und der Rumpf gleitet sanft ins nächste freie Wasser.
				if(_grounding(contact,ship.yaw,d.hull_,r.draft)>sitting+0.005){
					ship.p=old;
					ship.yaw=previous;
					r.vel*=0.5;
					r.omega*=0.5;
				}
				_ease_off(ship,d.hull_,r,dt);
			}
			else if(T(_ship_clear(contact,previous,d.hull_,r.draft))){
				// Nur die Drehung lief auf: Bug ein Stück vom Ufer abstaken und weiterdrehen, sonst Drehung zurück.
				Var shove=absf(angle_difference(previous,ship.yaw))*SimBook.LENGTH[d.hull_]*0.5+0.01;
				Var pushed=_nudge_free(contact,ship.yaw,d.hull_,r.draft,shove);
				Var side=_shore_contact(contact,ship.yaw,d.hull_,r.draft);
				if(!T(side.is_empty()))impact=r.rebound(ship,side[0],side[1],0.1,0.2);
				if(pushed!=Vector2.INF)ship.p=pushed;
				else{
					ship.yaw=previous;
					r.omega*=-0.2;
				}
			}
			else{
				// The blow acts at the point that touches: the hull is thrown back, turns away and slides along the shore.
				// Timber is springy and smooth, sand swallows the blow.
				Var touch=_shore_contact(contact,ship.yaw,d.hull_,r.draft);
				Var slide=old;
				if(!T(touch.is_empty())){
					Var normal=touch[1];
					Var rub=SimSailing.point_velocity(r.vel,r.omega,touch[0]-ship.p).dot(Vec2(-normal.y,normal.x));
					impact=r.rebound(ship,touch[0],normal,(T(touch[2])?((Var)0.24):((Var)0.07)),(T(touch[2])?((Var)0.25):((Var)0.42)));
					_scrape(ship,touch[0],absf(rub),touch[2]);
					Var go=contact-old;
					slide=old+go-normal*(minf(0.0,go.dot(normal))-0.004);
				}
				else{
					impact=r.vel.length();
					r.vel*=-0.16;
				}
				if(T(_ship_clear(slide,ship.yaw,d.hull_,r.draft)))ship.p=slide;
				else{
					// The bow is pushed off with poles, so the ship turns around the point that touches instead of sticking.
					Var shove2=absf(angle_difference(previous,ship.yaw))*SimBook.LENGTH[d.hull_]*0.5+0.01;
					Var pushed2=_nudge_free(old,ship.yaw,d.hull_,r.draft,shove2);
					if(pushed2!=Vector2.INF)ship.p=pushed2;
					else{
						ship.p=(T(_ship_clear(slide,previous,d.hull_,r.draft))?slide:old);
						if(!T(_ship_clear(ship.p,ship.yaw,d.hull_,r.draft))){
							ship.yaw=previous;
							r.omega*=-0.2;
						}
					}
				}
				ship.speed=r.vel.dot(SimBook.fwd(ship.yaw));
			}
			if(age-ship.last_bump>2.5){
				if(impact>2.3&&!T(practice)&&!T(relaxed)){
					d.hp=maxi(1,d.hp-roundi(impact*impact*0.68));
					mark(players[ship.id]);
				}
				if(impact>1.5)effect("wood",ship.p+SimBook.fwd(ship.yaw)*SimBook.LENGTH[d.hull_]*0.4,0.8);
				if(T(ship.pilot))note(ship.pilot,"Grund oder Steg berührt · S zum Bremsen und Zurücksetzen.");
				ship.last_bump=age;
			}
		}
		if(T(practice)&&lesson<=2&&drill_stage==2&&ship.p.y>world.dock(0).y+23){
			drill_stage=3;
			drills+=1;
			note(ship.pilot,"Manöver geschafft · Fahrwasser frei! N für den nächsten Anlauf","award");
		}
		if(!T(control.is_empty())&&control.d.tutorial_==2&&world.port_at(ship.p)<0)tutorial(control,2);
		return default;
	}

	// look: Der Spieler schaut in Ego-Perspektive, der Körper folgt dem Blick (aim) statt der Laufrichtung.
	// pitch: Rohrerhöhung 0..1 am bemannten Geschütz (negativ = unverändert).
	public Var set_input(Var id,Var dir,Var aim,Var mask)=>set_input(id,dir,aim,mask,((Var)false),((Var)(-1.0)));
	public Var set_input(Var id,Var dir,Var aim,Var mask,Var look)=>set_input(id,dir,aim,mask,look,((Var)(-1.0)));
	public Var set_input(Var id,Var dir,Var aim,Var mask,Var look,Var pitch)
	{
		id=toint(id);aim=tofloat(aim);mask=toint(mask);look=tobool(look);pitch=tofloat(pitch);
		if(!In(id,players)||!T(dir.is_finite())||!T(is_finite(aim)))return default;
		Var u=players[id];
		if(T(is_finite(pitch))&&pitch>=0.0)u.elev=clampf(pitch,0.0,1.0);
		u.input_=dir.limit_length(1);
		u.mask=mask&255;
		u.yaw_input=wrapf(aim,-PI,PI);
		u.look_=look;
		u.stamp_=age;
		return default;
	}

	public virtual Var _walk(Var u,Var dt)
	{
		dt=tofloat(dt);
		Var dir=u.input_;
		Var foot=u.deck==0;
		Var boat=vessel(u.deck);
		if(!T(foot)&&(T(boat.is_empty())||(u.deck<0&&boat.life<=0)||(u.deck>0&&!T(friendly(u.id,u.deck))))){
			leave_deck(u);
			foot=true;
		}
		Var ground=(T(foot)?world.ground(u.p,u.y<(-1.1)):((Var)SimBook.DECK));
		if(T(u.helm_)){
			u.p=boat.p+u.local_.rotated(boat.yaw);
			u.y=SimBook.DECK;
			u.yaw=boat.yaw;
			u.state_=4;
			u.wet=false;
			u.stamina=clampf(u.stamina+dt*(T(boat.body.rowing)?((Var)(-13.0)):7.5*fed(u)),0.0,100.0);
			u.air=100.0;
			u.previous=u.mask;
			return default;
		}
		if(u.gun>0){
			// Am Geschütz: Laufen verlässt es, sonst steht der Kanonier hinter dem Rohr und folgt dem Zielkurs.
			Var stations=(In(u.deck,fleet)?SimBook.gun_stations(size_of(u.deck)):A());
			if(u.gun>stations.size()||dir.length()>0.4)leave_gun(u);
			else{
				Var side=stations[u.gun-1][0];
				u.local_=SimBook.gunner_spot(size_of(u.deck),u.gun-1);
				u.p=boat.p+u.local_.rotated(boat.yaw);
				u.y=SimBook.DECK;
				u.v=Vector2.ZERO;
				u.yaw=SimBook.gun_aim(boat.yaw,side,u.yaw_input);
				u.state_=0;
				u.wet=false;
				u.stamina=minf(100.0,u.stamina+dt*11.0*fed(u));
				u.air=100.0;
				u.previous=u.mask;
				return default;
			}
		}
		Var surf=swim_surface(u);
		// Einmal im Wasser bleibt man nass, solange der Körper die Wellen nicht verlässt.
		u.wet=T(foot)&&ground<(-0.56)&&(u.y<=(-0.46)||(T(u.wet)&&u.y<=surf+0.14));
		u.guard=(u.mask&GUARD)!=0&&!T(u.wet)&&u.stamina>4&&u.act<=0;
		if(u.emote>0&&dir.length_squared()>0.01)u.emote=0;
		Var sprint=(u.mask&RUN)!=0&&u.stamina>1&&dir.length()>0.25&&!T(u.guard);
		Var speed=(T(sprint)?((Var)8.7):((Var)5.0));
		if(T(u.wet))speed=(T(u.depth)?((Var)SWIM_DEEP):((Var)SWIM))*(T(sprint)?((Var)1.45):((Var)1.0));
		if(!T(foot))speed=minf(speed,5.0);
		if(T(u.guard))speed=2.3;
		if((u.mask&DODGE)!=0&&!T((u.previous&DODGE))&&u.dodge<=0&&u.stamina>23&&!T(u.wet)){
			u.stamina-=22;
			u.dash=0.22;
			u.dodge=1.1;
			u.v=(dir.length()>0.1?dir.normalized():SimBook.fwd(u.yaw))*11.5;
		}
		if(T(sprint))u.stamina=maxf(0,u.stamina-dt*15.0);
		else if(u.dash<=0)u.stamina=minf(100.0,u.stamina+dt*11.0*fed(u));
		if(T(u.wet))_paddle(u,dir*speed,dt);
		else if(!T(foot))u.v=u.v.move_toward(dir*speed,dt*48);
		else if(u.dash<=0)ground_run(u,dir*speed*_slope_pace(u,dir),dt);
		if((u.mask&ATTACK)!=0||T(u.guard))u.yaw=lerp_angle(u.yaw,u.yaw_input,minf(1,dt*18));
		else if(T(u.get("look",false)))u.yaw=lerp_angle(u.yaw,u.yaw_input,minf(1,dt*20));
		else if(dir.length()>0.05)u.yaw=lerp_angle(u.yaw,SimBook.heading(dir),minf(1,dt*16));
		Var pos=u.p+u.v*dt;
		if(!T(foot)){
			Var loc=u.local_+((u.v*dt)).rotated(-boat.yaw);
			Var edge=deck_edge(loc,size_of(u.deck));
			if(edge>0.0&&u.aboard<age&&(u.y>SimBook.DECK+0.25||(u.mask&RUN)!=0)){
				Var oldpos=boat.p+loc.rotated(boat.yaw);
				if(T(boat.has("body"))){
					u.v+=SimSailing.point_velocity(boat.body.vel,boat.body.omega,oldpos-boat.p);
					u.vy+=boat.body.vertical.z;
				}
				leave_deck(u);
				pos=oldpos;
				foot=true;
			}
			else{
				if(edge<=0.0)u.local_=loc;
				else{
					Var slide=Vec2(u.local_.x,loc.y);
					if(deck_edge(slide,size_of(u.deck))<=0.0)u.local_=slide;
					else {{Var t26_=u.local_;t26_.x=move_toward(u.local_.x,0,dt*1.6);u.local_=t26_;}}
				}
				u.p=boat.p+u.local_.rotated(boat.yaw);
			}
		}
		if(T(foot)){
			Var wish=pos;
			pos=world.resolve(pos);
			if(!T(u.wet))_scrape(u,wish,pos);
			Var h=_footing(u,pos,ground);
			if(T(is_nan(h))){
				// Steile Kante: an ihr entlanggleiten statt stehenbleiben. Erst längs, dann quer versuchen.
				Var slid=false;
				foreach(Var axis in Iter(A(Vec2(pos.x,u.p.y),Vec2(u.p.x,pos.y)))){
					Var spot=world.resolve(axis);
					Var level=_footing(u,spot,ground);
					if(T(is_nan(level))||spot.distance_squared_to(u.p)<0.0000001)continue;
					u.v=(axis.y==u.p.y?Vec2(u.v.x,u.v.y*0.4):Vec2(u.v.x*0.4,u.v.y));
					pos=spot;
					h=level;
					slid=true;
					break;
				}
				if(!T(slid))u.v*=0.5;
				else{
					u.p=pos;
					ground=h;
				}
			}
			else{
				u.p=pos;
				ground=h;
			}
		}
		if(T(u.wet)){
			if(ground<(-0.56)){
				_float(u,surf,ground,dt);
				_hull_push(u);
			}
			else{
				u.y=ground;
				u.vy=0.0;
			}
			u.on_floor=false;
		}
		else{
			leap(u,ground,dt);
			if(!T(u.on_floor)&&u.y<=surf-0.01&&T(foot)&&ground<(-0.56)){
				// Eintauchen mit Schwung: Der Körper taucht je nach Fallhöhe tiefer ein und treibt dann auf.
				u.wet=true;
				u.vy=maxf(u.vy*0.8,-7.5);
				effect("splash",u.p,0);
			}
		}
		u.depth=u.y<(-1.45);
		if(T(u.depth))u.air=maxf(0.0,u.air-3.3*dt*(u.d.gear[2]==14?((Var)0.5):((Var)1.0)));
		else {u.air=minf(100,u.air+dt*22);}
		u.state_=0;
		if(u.v.length_squared()>0.06)u.state_=(T(sprint)?((Var)2):((Var)1));
		if(!T(u.on_floor))u.state_=3;
		if(T(u.wet))u.state_=(T(u.depth)?((Var)6):((Var)5));
		if(T(u.guard))u.state_=7;
		if(u.dash>0)u.state_=8;
		if(u.emote>0)u.state_=9;
		u.previous=u.mask;
		return default;
	}

	public Var ground_run(Var u,Var want,Var dt)
	{
		dt=tofloat(dt);
		if(!T(u.on_floor)){
			if(want.length_squared()>0.01)u.v=u.v.move_toward(want.limit_length(maxf(want.length(),u.v.length())),dt*AIR_GRIP);
			return default;
		}
		if(want.length_squared()<0.01){
			u.v=u.v.move_toward(Vector2.ZERO,dt*HALT);
			return default;
		}
		Var speed=u.v.length();
		Var facing=(speed>0.3?u.v.normalized().dot(want.normalized()):((Var)1.0));
		// Der erste Schritt sitzt sofort, danach steigt das Tempo gleichmäßig.
		Var push=lerpf(TURN_GRIP,(speed<want.length()?((Var)RUN_UP):((Var)(HALT*0.6))),clampf(facing,0.0,1.0));
		if(speed<1.6)push=maxf(push,TURN_GRIP);
		u.v=u.v.move_toward(want,dt*push);
		return default;
	}

	// Bergauf kürzere, bergab etwas längere Schritte. Treppen und Stege zählen als eben.
	public Var _slope_pace(Var u,Var dir)
	{
		if(!T(u.on_floor)||dir.length()<0.1)return tofloat(1.0);
		Var id=world.at(u.p);
		if(id<0||T(SimChart.pier(world.islands[id],u.p)))return tofloat(1.0);
		Var a=world.islands[id];
		Var rise=(SimChart.land(a,u.p+dir.normalized()*0.7)-SimChart.land(a,u.p))/0.7;
		return tofloat(clampf(1.0-rise*0.42,0.62,1.08));
	}

	// Höhe des Bodens an pos oder NAN, wenn die Stufe zu hoch ist.
	public Var _footing(Var u,Var pos,Var ground)
	{
		ground=tofloat(ground);
		Var h=world.ground(pos,u.y<(-1.1)&&(u.mask&RISE)==0);
		Var id=world.at(pos);
		Var climb=id>=0&&T(SimChart.pier(world.islands[id],pos));
		return tofloat((h-u.y<0.92||T(climb)||(h<0.36&&T(u.wet))||h<ground?h:NAN));
	}

	// An Hauswänden und Bäumen nimmt das Hindernis nur den Anteil der Fahrt, der hineinzeigt.
	public Var _scrape(Var u,Var wish,Var got)
	{
		if(wish.distance_squared_to(got)<0.000004)return default;
		Var normal=wish.direction_to(got);
		Var push=u.v.dot(normal);
		if(push<0.0)u.v-=normal*push;
		return default;
	}

	// Senkrechte Bewegung: Sprung mit Nachlauf und Vormerkung, losgelassene Taste kürzt den Sprung.
	public Var leap(Var u,Var ground,Var dt)
	{
		ground=tofloat(ground);dt=tofloat(dt);
		u.air_time=(T(u.on_floor)?((Var)0.0):u.get("air_time",0.0)+dt);
		u.wish_jump=((u.mask&JUMP)!=0&&!T((u.previous&JUMP))?((Var)JUMP_BUFFER):maxf(0.0,u.get("wish_jump",0.0)-dt));
		if(u.wish_jump>0.0&&u.jump<=0.0&&u.stamina>6&&(T(u.on_floor)||u.air_time<COYOTE&&u.vy<=0.0)){
			u.vy=JUMP_SPEED;
			u.on_floor=false;
			u.jump=0.42;
			u.wish_jump=0.0;
			u.air_time=COYOTE;
			u.stamina-=5.0;
		}
		Var pull=GRAVITY;
		if(u.vy>0.0&&(u.mask&JUMP)==0)pull*=1.75;
		else if(u.vy<0.0)pull*=1.18;
		Var was_down=u.on_floor;
		u.vy=maxf(u.vy-dt*pull,-34.0);
		u.y+=u.vy*dt;
		if(u.y<=ground+0.03&&u.vy<=0.0){
			// Harte Landung bremst den Lauf kurz.
			if(!T(was_down)&&u.vy<(-9.0)){
				u.v*=0.55;
				effect("land",u.p,ground);
			}
			u.y=ground;
			u.on_floor=true;
			u.vy=0.0;
		}
		else if(T(was_down)&&u.vy<=0.0&&u.y-ground<0.45&&u.vy>(-1.2)){
			// Hangab und Treppe hinunter bleiben die Füße am Boden statt zu hüpfen.
			u.y=ground;
			u.vy=0.0;
		}
		else {u.on_floor=false;}
		return default;
	}

	// Swell around a swimmer: that of the own ship close by, otherwise that of the place. The picture uses the same rule.
	public Var _roughness(Var u)
	{
		Var ship=fleet.get(u.id,D());
		if(T(ship.has("body"))&&ship.p.distance_squared_to(u.p)<3600.0)return ship.body.swell;
		if(T(practice))return 0.0;
		Var wait=age-u.get("sea_age",-9.0);
		if(wait>0.5||wait<0.0){
			u.sea_age=age;
			u.sea_goal=SimSailing.shelter(world,u.p,weather,world.near_islands(u.p,410));
			if(wait>3.0||wait<0.0)u.sea_now=u.sea_goal;
		}
		u.sea_now=move_toward(u.sea_now,u.sea_goal,0.004);
		return u.sea_now;
	}

	public Var swim_surface(Var u)
	{
		return FLOAT+SimSailing.surface(u.p,age,_roughness(u));
	}

	// Waagerecht: Züge beschleunigen sanft, ohne Eingabe gleitet der Körper aus. Strömung versetzt Schwimmer.
	public Var _paddle(Var u,Var want,Var dt)
	{
		dt=tofloat(dt);
		if(want.length_squared()>0.01)u.v=u.v.move_toward(want,dt*(u.v.dot(want)>=0?((Var)7.5):((Var)12.0)));
		Var speed=u.v.length();
		u.v-=(want.length_squared()<=0.01?u.v*minf(1.0,dt*(1.3+0.35*speed)):u.v*minf(1.0,dt*0.12*maxf(0.0,speed-want.length())));
		Var drift=Vec2(0.23*cos(age*0.014+u.p.y*0.002),0.17*sin(age*0.018+u.p.x*0.002));
		Var open=smoothstep(1.5,5.5,-world.floor_y(u.p));
		u.p+=drift*open*dt;
		return default;
	}

	// Senkrecht: Kraulen nach unten (Strg) und oben (Leertaste) gegen quadratischen Wasserwiderstand,
	// gefüllte Lunge gibt leichten Auftrieb (höchstens 1,8 m/s²), an der Wasserlinie hebt und senkt der Seegang den Körper.
	public Var _float(Var u,Var surf,Var ground,Var dt)
	{
		surf=tofloat(surf);ground=tofloat(ground);dt=tofloat(dt);
		Var push=0.0;
		if((u.mask&DIVE)!=0)push=-7.5;
		else if((u.mask&RISE)!=0)push=8.5;
		else {push=clampf((surf-u.y)*9.0,-9.0,1.8);}
		push-=(0.45*absf(u.vy)+1.7)*u.vy;
		u.vy=clampf(u.vy+push*dt,-7.5,4.2);
		u.y+=u.vy*dt;
		if(u.y>surf+0.12){
			u.y=surf+0.12;
			u.vy=minf(u.vy,0.0);
		}
		if(u.y<ground+0.06){
			u.y=ground+0.06;
			u.vy=maxf(u.vy,0.0);
		}
		return default;
	}

	// Schwimmer gleiten an Bordwänden entlang statt durch Rümpfe zu schwimmen.
	// Rümpfe in Reichweite: Spielerschiffe und NPC-Segler. Einträge [Mitte, Kurs, Rumpfgröße, Tiefgang, id].
	public Var hulls_near(Var p,Var radius)
	{
		radius=tofloat(radius);
		Var @out=A();
		Var r2=radius*radius;
		foreach(Var boat in Iter(fleet.values())){
			if(boat.p.distance_squared_to(p)>r2||!T(boat.has("body"))||T(unfinished(boat.id)))continue;
			@out.append(A(boat.p,boat.yaw,size_of(boat.id),boat.body.draft,boat.id));
		}
		foreach(Var n in Iter(mobs.values())){
			if(!In(n.kind,NPC_SHIPS)||n.life<=0||n.p.distance_squared_to(p)>r2)continue;
			@out.append(A(n.p,n.yaw,n.hull_,SimRigProfile.DRAFT[n.hull_],n.id));
		}
		return @out;
	}

	// Bordwände schieben Schwimmer hinaus; tiefer als Tiefgang + 0,7 m taucht man unter dem Kiel durch.
	public Var _hull_push(Var u)
	{
		foreach(Var h in Iter(hulls_near(u.p,20.0))){
			Var kind=h[2];
			if(u.y<(-h[3]-0.7))continue;
			Var loc=((u.p-h[0])).rotated(-h[1]);
			if(deck_edge(loc,kind)>0.22)continue;
			Var t=loc.y/SimBook.LENGTH[kind];
			Var w=SimBook.WIDTH[kind]*0.49*(1.0-0.82*smoothstep(0.18,0.51,-t)-0.25*smoothstep(0.29,0.47,t));
			Var normal=Vector2.ZERO;
			if(absf(loc.x)-w>maxf(-t-0.468,t-0.425)*SimBook.LENGTH[kind]){
				loc.x=signf((loc.x!=0?loc.x:((Var)1.0)))*(w+0.24);
				normal=Vec2(signf(loc.x),0);
			}
			else{
				loc.y=(t>0?(0.425*SimBook.LENGTH[kind]+0.24):(-0.468*SimBook.LENGTH[kind]-0.24));
				normal=Vec2(0,signf((t!=0?t:((Var)1.0))));
			}
			u.p=h[0]+loc.rotated(h[1]);
			normal=normal.rotated(h[1]);
			Var push=u.v.dot(normal);
			if(push<0)u.v-=normal*push;
		}
		return default;
	}

	// Nächstes Geschütz (1-basiert) an Deck des eigenen oder befreundeten Schiffs, 0 = keins in Reichweite.
	public Var gun_free(Var u,Var k)
	{
		k=toint(k);
		foreach(Var other in Iter(players.values())){
			if(other.id!=u.id&&other.deck==u.deck&&other.gun==k)return tobool(false);
		}
		return tobool(true);
	}

	// Taste 5 wechselt vom eigenen Deck direkt ans freie Geschütz auf der Zielseite.
	// Geschossen wird weiter ausschließlich vom bemannten Geschütz.
	public Var quick_gun(Var u)
	{
		if(!In(u.deck,fleet)||T(practice)||!T(friendly(u.id,u.deck)))return default;
		Var ship=fleet[u.deck];
		Var hull=size_of(u.deck);
		Var stations=SimBook.gun_stations(hull);
		Var side=(angle_difference(ship.yaw,u.yaw_input)>=0.0?((Var)1):((Var)(-1)));
		if(u.gun>0&&u.gun<=stations.size())side=-stations[u.gun-1][0];
		else{
			Var target=SimBook.broadside_target(world,mobs,ship.p,ship.yaw);
			if(!T(target.is_empty()))side=target.side;
		}
		Var choice=0;
		Var closest=INF;
		foreach(Var i in Iter(stations.size())){
			if(!T(gun_free(u,i+1)))continue;
			if(stations[i][0]!=side&&u.gun>0)continue;
			Var cost=absf(stations[i][1].y)+(stations[i][0]!=side?((Var)100.0):((Var)0.0));
			if(cost<closest){
				closest=cost;
				choice=i+1;
			}
		}
		if(choice==0)return note(u.id,"Diese Seite ist besetzt.");
		man_gun(u,choice);
		return default;
	}

	public Var near_gun(Var u)
	{
		if(!In(u.deck,fleet)||T(u.helm_)||!T(friendly(u.id,u.deck)))return toint(0);
		Var hull=size_of(u.deck);
		// Eng gefasst: Wer nur an Deck steht oder zum Ruder will, soll nicht aus Versehen ein Geschütz bemannen.
		Var best=0.8;
		Var found=0;
		foreach(Var k in Iter(SimBook.gun_stations(hull).size())){
			Var dist=u.local_.distance_to(SimBook.gunner_spot(hull,k));
			if(dist<best){
				if(!T(gun_free(u,k+1)))continue;
				best=dist;
				found=k+1;
			}
		}
		return toint(found);
	}

	public Var man_gun(Var u,Var k)
	{
		k=toint(k);
		if(k<=0||!In(u.deck,fleet)||!T(friendly(u.id,u.deck)))return default;
		Var hull=size_of(u.deck);
		if(k>SimBook.gun_stations(hull).size())return default;
		if(!T(gun_free(u,k)))return note(u.id,"Das Geschütz ist besetzt.");
		if(T(u.helm_))release(u);
		Var ship=fleet[u.deck];
		Var side=SimBook.gun_stations(hull)[k-1][0];
		u.gun=k;
		u.local_=SimBook.gunner_spot(hull,k-1);
		u.yaw=ship.yaw+side*PI/2;
		u.yaw_input=u.yaw;
		u.v=Vector2.ZERO;
		u.act=0.0;
		if(age-u.get("gun_hint",-99.0)>60.0){
			u.gun_hint=age;
			note(u.id,"Maus zum Zielen · Linksklick feuert · 5 wechselt die Seite · F ans Ruder");
		}
		return default;
	}

	public Var leave_gun(Var u)
	{
		u.gun=0;
		return default;
	}

	// Nächster Bewohner zum Ansprechen: [Nummer, Abstand] oder leer.
	public Var near_folk(Var u,Var id,Var reach)
	{
		id=toint(id);reach=tofloat(reach);
		if(T(practice)||id<0||!In(id,world.loaded))return A();
		return SimFolk.nearest(world.islands[id],u.p,clock,age,reach);
	}

	public Var _talk_focus(Var id,Var chat)
	{
		id=toint(id);
		Var person=(world.islands[id].folk)[chat[0]];
		return A("talk","Mit "+person.name_+" sprechen",chat[0]);
	}

	public virtual Var find_focus(Var u)
	{
		if(u.respawn>0)return A();
		foreach(Var other in Iter(players.values())){
			if(T(other.downed)&&other.respawn>0&&other.id!=u.id&&T(friendly(u.id,other.id))&&u.p.distance_to(other.p)<2.6&&absf(u.y-other.y)<2.0){
				return A("revive",other.d.name_+" retten",other.id);
			}
		}
		if(T(u.helm_)){
			Var prize=grapple_target(u);
			if(prize<0)return A("grapple","Enterhaken werfen",prize);
			return A("release","Ruder loslassen",0);
		}
		Var id=world.at(u.p);
		world.ensure(id);
		if(u.deck!=0){
			if(In(u.deck,fleet)){
				Var ship=players[u.deck];
				Var hook=grapple_target(u);
				if(hook<0)return A("grapple","Enterhaken werfen",hook);
				Var other2=near_ship(u);
				if(other2<0)return A("board","Entern",other2);
				if(u.gun>0)return A("gun","Geschütz verlassen",0);
				Var post=near_gun(u);
				if(post>0)return A("gun",(SimBook.gun_stations(ship.d.hull_)[post-1][0]>0?((Var)"Steuerbord"):((Var)"Backbord"))+"-Geschütz bemannen",post);
				if(fleet[u.deck].pilot==0)return A("helm",ship.d.boat+" steuern",u.deck);
				return A("land","Von Bord gehen",0);
			}
			if(In(u.deck,mobs)){
				Var target=mobs[u.deck];
				if(!T(target.get("struck",false))&&crew_alive(target)>0)return A("fight","Mannschaft niederringen",u.deck);
				if(u.p.distance_to(SimBook.captain_at(target))>=3.7)return A("approach","Zum Kapitän gehen",u.deck);
				if(T(target.get("struck",false)))return A("plunder","Schiff übernehmen",u.deck);
				return A("fight","Kapitän angreifen",u.deck);
			}
			return A("land","Zurück ins Wasser",0);
		}
		if(!T(@event.is_empty())&&In(@event.kind,A(0,3))&&u.p.distance_to(@event.p)<4&&!T(@event.claimed.has(u.uid))){
			return A("event","Treibgut bergen",0);
		}
		Var yard=near_yard(u);
		if(yard!=0){
			Var owner=players[yard].d;
			Var label=SimBook.BUILD[owner.build_][0];
			if(yard!=u.id)label=owner.name_+" helfen · "+label;
			Var missing=SimBook.build_missing(owner);
			Var bring=false;
			foreach(Var item in Iter(missing)){
				if(available(u.d,item)+(yard==u.id?u.d.hold_[item]:((Var)0))>0)bring=true;
				else if(item==9&&(available(u.d,0)+(yard==u.id?u.d.hold_[0]:((Var)0)))>=3)bring=true;
			}
			if(!T(bring))label+=" · Material fehlt";
			return A("build",label,yard);
		}
		Var berth=near_berth(u);
		if(berth!=0){
			Var owner2=players[berth].d;
			Var label2=(berth==u.id?((Var)("Helling · ")):owner2.name_+" helfen · ")+SimBook.YARD[owner2.order.stage];
			Var bring2=false;
			foreach(Var item2 in Iter(SimBook.order_missing(owner2))){
				if(available(u.d,item2)>0||(berth==u.id&&u.d.hold_[item2]>0))bring2=true;
			}
			if(!T(bring2))label2+=" · Material fehlt";
			return A("yard",label2,berth);
		}
		if(id>=0){
			Var a=world.islands[id];
			if(a.kind==0&&!T(practice)&&u.p.distance_to(SimChart.flag_point(a))<3.6){
				if(id==0)return A("town","Heimatdorf ausbauen",0);
				if(In(id,u.d.towns))return A("town","Stadtkasse ansehen",id);
				if(In(id,u.d.captains))return A("claim","Stadt einnehmen",id);
				return A("town","Hafenverteidiger herausfordern",id);
			}
			if(a.kind==0&&!T(practice)){
				for(long _i=0,_ie=3;_i<_ie;_i++){
					Var i=_i;
					if(u.p.distance_to(SimBook.doorstep(a,i))<1.92)return A("neighbor","Mit "+SimBook.neighbor(id,i)+" sprechen",i);
				}
			}
			Var chat=near_folk(u,id,2.7);
			if(!T(chat.is_empty())&&chat[1]<(a.kind!=0?((Var)1.7):((Var)1.15)))return _talk_focus(id,chat);
			if(T(a.landmark)&&!In(id,u.d.seals)&&u.p.distance_to(a.p)<6.4&&u.y>=a.ruin_height+6.03)return A("seal","Siegel der Gezeiten bergen",id);
			if(u.d.map_==id&&u.p.distance_to(world.marker(id))<2.7)return A("node","Geheimversteck ausheben",-2);
			Var best=3.6;
			Var found=-1;
			foreach(Var i2 in Iter(a.nodes_.size())){
				Var n=a.nodes_[i2];
				if(u.d.looted.get(id*100+i2,-1.0)>age)continue;
				Var dist=u.p.distance_to(n[1]);
				if(dist<best){
					best=dist;
					found=i2;
				}
			}
			if(found>=0){
				Var type=a.nodes_[found][0];
				if(type==7){
					Var guards=camp_watch(id);
					if(guards>0)return A("node",((Var)("Lager bewacht · %d Gegner"))%guards,found);
				}
				return A("node",A("Holz sammeln","Erz abbauen","Fasern ernten","Kokosnüsse pflücken","Perle bergen","Wrack durchsuchen","Schatztruhe öffnen","Schmugglerlager ausrauben")[type],found);
			}
			Var sight=SimPlaces.Focus(this,u,a);
			if(!T(sight.is_empty()))return sight;
			if(a.kind==0&&!T(practice)){
				Var inn=SimChart.inn(a);
				if(!T(inn.is_empty())&&u.p.distance_to(inn.door)<2.2)return A("inn","Gasthaus „"+SimBook.inn_name(id)+"“ betreten",id);
			}
			foreach(Var i3 in Iter(a.stalls.size())){
				if(u.p.distance_to(a.stalls[i3])<3.9)return A("menu","Mit "+SimBook.resident(id,i3).get_slice("  ",0)+" sprechen",i3);
			}
			if(!T(chat.is_empty()))return _talk_focus(id,chat);
		}
		Var boat=near_ship(u);
		if(boat!=0)return A("board",(boat>0?("An Bord · "+(players[boat].d).boat):((Var)"Entern")),boat);
		if(In(id,world.ports)&&u.p.distance_to(world.dock(id))<12.0&&u.p.distance_to(fleet[u.id].p)<100&&!T(unfinished(u.id))){
			return A("ferry","Zum eigenen Schiff",u.id);
		}
		if(In(id,world.ports)&&u.p.distance_to(world.dock(id))<12.0&&!T(unfinished(u.id)))return A("call","Schiff zum Kai rufen",0);
		return A();
	}

	// Neubau eines größeren Schiffs auf einer freien Helling des aktuellen Hafens beginnen.
	public Var commission(Var u,Var hull)
	{
		hull=toint(hull);
		Var d=u.d;
		if(hull<1||hull>=SimBook.HULLS.size()||In(hull,d.bought))return default;
		Var port=world.port_at(u.p);
		if(port<0)return note(u.id,"Neubauten beginnst du in der Werft eines Hafens.");
		if(d.build_<SimBook.BUILT)return note(u.id,"Bau zuerst dein erstes Boot fertig.");
		if(!T(d.order.is_empty()))return note(u.id,"Auf deiner Helling liegt schon ein Neubau.");
		Var fee=SimBook.yard_fee(hull);
		if(d.gold<fee)return note(u.id,((Var)("Für die Anzahlung fehlen %d Gold."))%(fee-d.gold));
		Var used=_berths_used(port,u.id);
		Var slot=-1;
		foreach(Var i in Iter(SimBook.BERTHS)){
			if(!In(i,used)){
				slot=i;
				break;
			}
		}
		Var a=world.islands[port];
		if(slot<0)return note(u.id,"Beide Hellinge in "+a.name_+" sind belegt. Versuche einen anderen Hafen.");
		d.gold-=fee;
		d.order=D("hull",hull,"port",port,"slot",slot,"stage",0,"yard",D());
		mark(u);
		effect("wood",SimChart.berth(a,slot,hull),1.4);
		note(u.id,"Kiel für "+SimBook.hull_name(hull,"deine","deinen")+" bestellt · Helling am Werftsteg von "+a.name_,"award");
		note(u.id,"Erste Phase · "+SimBook.YARD[0]+"   ·   "+SimBook.order_text(d),"loot");
		return default;
	}

	// Belegte Hellinge eines Hafens. Nur Neubauten anwesender Spieler zählen.
	public Var _berths_used(Var port)=>_berths_used(port,((Var)0));
	public Var _berths_used(Var port,Var except)
	{
		port=toint(port);except=toint(except);
		Var used=A();
		foreach(Var other in Iter(players.values())){
			Var o=other.d.get("order",D());
			if(other.id!=except&&!T(o.is_empty())&&o.port==port)used.append(o.slot);
		}
		return used;
	}

	// Beim Wiedereinstieg: Ist die Helling inzwischen belegt, zieht der Neubau auf die freie um.
	public Var _settle_order(Var d,Var id)
	{
		id=toint(id);
		Var o=d.order;
		Var used=_berths_used(o.port,id);
		if(!In(o.slot,used))return default;
		foreach(Var i in Iter(SimBook.BERTHS)){
			if(!In(i,used)){
				o.slot=i;
				return default;
			}
		}
		return default;
	}

	public Var cancel_order(Var u)
	{
		Var o=u.d.order;
		if(T(o.is_empty()))return default;
		Var back=SimBook.yard_fee(o.hull_)/2;
		{Var t27_=u.d;t27_.gold+=back;}
		{Var t28_=u.d;t28_.order=D();}
		mark(u);
		note(u.id,((Var)("Neubau abgebrochen · %d Gold der Anzahlung zurück"))%back,"loot");
		return default;
	}

	// Eigener oder befreundeter Neubau in Reichweite.
	public Var near_berth(Var u)
	{
		if(u.deck!=0||u.y<(-1.0))return toint(0);
		Var found=0;
		Var best=2.6;
		foreach(Var other in Iter(players.values())){
			Var o=other.d.get("order",D());
			if(T(o.is_empty())||!T(friendly(other.id,u.id)))continue;
			Var a=world.islands[o.port];
			if(u.p.distance_squared_to(a.p)>(a.r+70.0)*(a.r+70.0))continue;
			Var gap=SimChart.berth_gap(a,o.slot,o.hull_,u.p);
			if(other.id==u.id)gap-=0.3;
			if(gap<best){
				best=gap;
				found=other.id;
			}
		}
		return toint(found);
	}

	// Material zum Neubau bringen. Die Crew hilft mit, der Eigner darf auch aus dem Laderaum liefern.
	public Var supply(Var u,Var owner_id)
	{
		owner_id=toint(owner_id);
		Var owner=players.get(owner_id,D());
		if(T(owner.is_empty())||!T(friendly(owner_id,u.id)))return default;
		Var d=owner.d;
		Var o=d.get("order",D());
		if(T(o.is_empty()))return default;
		Var a=world.islands[o.port];
		Var spot=SimChart.berth(a,o.slot,o.hull_);
		Var desk=u.id==owner_id&&world.port_at(u.p)==o.port;
		if(!T(desk)&&(u.deck!=0||SimChart.berth_gap(a,o.slot,o.hull_,u.p)>3.2))return default;
		Var hold=u.id==owner_id&&(fleet[u.id].p).distance_to(spot)<150.0;
		Var missing=SimBook.order_missing(d);
		Var given=A();
		Var total=0;
		foreach(Var item in Iter(missing)){
			Var amount=missing[item];
			Var from_bag=clampi(available(u.d,item),0,amount);
			Var from_hold=(T(hold)?clampi(u.d.hold_[item],0,amount-from_bag):((Var)0));
			if(from_bag+from_hold<=0)continue;
			{Var t29_=u.d.bag;t29_[item]-=from_bag;}
			{Var t30_=u.d.hold_;t30_[item]-=from_hold;}
			{Var t31_=o.yard;t31_[item]=toint(o.yard.get(item,0))+from_bag+from_hold;}
			total+=from_bag+from_hold;
			given.append(((Var)("%d × %s"))%A(from_bag+from_hold,SimBook.GOODS[item]));
		}
		if(T(given.is_empty())){
			Var list=A();
			foreach(Var item2 in Iter(missing))list.append(((Var)("%d × %s"))%A(missing[item2],SimBook.GOODS[item2]));
			return note(u.id,SimBook.YARD[o.stage]+" · Es fehlt noch: "+((Var)(", ")).join(list));
		}
		mark(u);
		mark(owner);
		effect("wood",spot,1.8);
		Var text=((Var)(", ")).join(given);
		if(u.id!=owner_id){
			{Var t32_=u.d;t32_.helped=toint(u.d.get("helped",0))+1;}
			_award(u,13);
			reward(u,0,clampi(total*3,6,30+10*o.hull_),"Beim Neubau geholfen · "+text);
			note(owner_id,u.d.name_+" bringt Material zur Helling · "+text,"loot");
		}
		if(!T(SimBook.order_missing(d).is_empty())){
			note(u.id,"Verbaut · "+text+"     Noch: "+SimBook.order_text(d),"loot");
			return default;
		}
		return _phase(owner);
	}

	// Alles Material einer Phase ist verbaut: nächste Phase oder Stapellauf.
	public Var _phase(Var owner)
	{
		Var owner_id=owner.id;
		Var d=owner.d;
		Var o=d.order;
		Var spot=SimChart.berth(world.islands[o.port],o.slot,o.hull_);
		Var stage=SimBook.YARD[o.stage];
		o.stage+=1;
		o.yard=D();
		effect("treasure",spot,2.2);
		foreach(Var mate in Iter(crew_near(owner,200.0)))note(mate.id,SimBook.whose(owner.d.name_)+" "+SimBook.HULLS[o.hull_]+" · "+stage+" geschafft","award");
		if(o.stage<SimBook.BUILT){
			reward(owner,0,30+15*o.hull_,stage+" geschafft");
			note(owner_id,"Nächste Phase · "+SimBook.YARD[o.stage]+"   ·   "+SimBook.order_text(d),"award");
			return default;
		}
		_launch(owner);
		return default;
	}

	// Stapellauf: Das neue Schiff gehört zur Flotte und liegt an der Helling bereit.
	public Var _launch(Var u)
	{
		Var d=u.d;
		Var o=d.order;
		Var hull=o.hull_;
		Var a=world.islands[o.port];
		Var spot=SimChart.berth(a,o.slot,hull);
		d.order=D();
		if(!In(hull,d.bought))d.bought.append(hull);
		_award(u,17);
		if(hull==5)_award(u,9);
		reward(u,0,120+60*hull,"Stapellauf · "+SimBook.hull_name(hull,"Die neue","Der neue")+" ist fertig");
		effect("splash",spot,0.3);
		effect("treasure",spot,2.6);
		Var ship=fleet[u.id];
		// Schiffbauer arbeiten auch, während der Eigner unterwegs ist. Dann bleibt sein Schiff, wo es liegt.
		Var busy=age-ship.last_hit<16.0||ship.p.distance_to(spot)>180.0||SimBook.count(d.hold_)>SimBook.capacity(d,hull);
		foreach(Var other in Iter(players.values())){
			if(other.deck==u.id)busy=true;
		}
		Var berth=SimChart.launch(a,hull);
		Var yaw=SimChart.berth_yaw();
		if(T(busy)||!T(_ship_clear(berth,yaw,hull)))note(u.id,"Wechsle in der Werft unter H auf "+SimBook.hull_name(hull,"deine neue","deinen neuen")+".","award");
		else{
			Var ratio=tofloat(d.hp)/SimBook.max_hp(d);
			d.hull_=hull;
			d.hp=clampi(roundi(ratio*SimBook.max_hp(d)),1,SimBook.max_hp(d));
			ship.body=(Var)SimSailing.New(hull);
			ship.p=berth;
			ship.yaw=yaw;
			ship.speed=0.0;
			ship.sail_=0;
			ship.steer_=0.0;
			ship.pilot=0;
			ship.line_=false;
			ship.winch=0.0;
			ship.anchor=true;
			note(u.id,SimBook.hull_name(hull,"Deine","Dein")+" liegt am Ende des Werftstegs von "+a.name_+" bereit","award");
		}
		foreach(Var mate in Iter(crew_near(u,250.0)))note(mate.id,"Stapellauf · "+SimBook.whose(d.name_)+" "+SimBook.hull_name(hull,"neue","neuer")+"!","award");
		mark(u);
		return default;
	}
}
}
