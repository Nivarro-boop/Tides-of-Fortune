#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class SimPorts : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public Var world;
	public Var players=D();
	public Var fleet=D();
	public Var mobs=D();
	public Var goods=D();
	public Var profiles=D();
	public Var guilds=D();
	public Var pulses=A();
	public Var notices=D();
	public Var trade_offers=D();
	public Var dirty=D();
	public Var complaints=A();
	public Var @event=D();
	public Var rng=(Var)new RandomNumberGenerator();
	public Var clock=530.0;
	public Var age=0.0;
	public Var weather=0;
	public Var wind=0.24;
	public Var strain=0.0;
	public Var pvp=true;
	// Nur die lokale Abenteuerwelt setzt diese Option, nie Training, Host oder Server.
	public Var relaxed=false;
	public Var tick=0;
	public Var market_time=0.0;
	public Var next_event=90.0;
	public Var next_weather=240.0;
	public Var sequence=0;
	public Var boss_ports=D();
	public Var hunting_grounds=D();

	public SimPorts()
	{
	}
	public static SimPorts New()=>new SimPorts();

	public Var note(Var id,Var msg)=>note(id,msg,((Var)"info"));
	public Var note(Var id,Var msg,Var kind)
	{
		id=toint(id);
		if(!T(notices.has(id)))notices[id]=A();
		if(notices[id].size()<15)notices[id].append(A(kind,msg));
		return default;
	}

	public Var announce(Var msg)=>announce(msg,((Var)"info"));
	public Var announce(Var msg,Var kind)
	{
		foreach(Var id in Iter(players))note(id,msg,kind);
		return default;
	}

	public Var effect(Var kind,Var pos,Var y)=>effect(kind,pos,y,((Var)0.0),((Var)""));
	public Var effect(Var kind,Var pos,Var y,Var arg)=>effect(kind,pos,y,arg,((Var)""));
	public Var effect(Var kind,Var pos,Var y,Var arg,Var text)
	{
		y=tofloat(y);arg=tofloat(arg);
		if(pulses.size()<144)pulses.append(A(kind,pos,y,arg,text));
		return default;
	}

	public Var mark(Var u)
	{
		dirty[u.id]=true;
		return default;
	}

	public Var _award(Var u,Var nr)
	{
		nr=toint(nr);
		if(In(nr,u.d.medals))return default;
		u.d.medals.append(nr);
		{Var t1_=u.d;t1_.gold+=25;}
		note(u.id,"Erfolg · "+SimBook.ACH[nr]+"   +25 Gold","award");
		mark(u);
		return default;
	}

	public Var tutorial(Var u,Var nr)
	{
		nr=toint(nr);
		if(u.d.tutorial_==nr){
			{Var t2_=u.d;t2_.tutorial_+=1;}
			mark(u);
		}
		return default;
	}

	public Var reward(Var u,Var gold,Var xp)=>reward(u,gold,xp,((Var)""));
	public Var reward(Var u,Var gold,Var xp,Var msg)
	{
		gold=toint(gold);xp=toint(xp);
		Var old=SimBook.level(u.d.xp);
		{Var t3_=u.d;t3_.gold+=gold;}
		{Var t4_=u.d;t4_.xp+=xp;}
		if(u.d.gold>=5000)_award(u,5);
		if(SimBook.level(u.d.xp)>old){
			note(u.id,((Var)("Stufe %d erreicht · Fähigkeitspunkt verfügbar"))%SimBook.level(u.d.xp),"award");
			effect("level",u.p,u.y);
		}
		if(msg!="")note(u.id,msg+(T(gold)?((Var)("   +%d Gold"))%gold:((Var)""))+(T(xp)?((Var)("   +%d EP"))%xp:((Var)"")),"loot");
		mark(u);
		return default;
	}

	// Crewmitglieder in der Nähe teilen Fortschritt und Beute.
	public Var crew_near(Var u)=>crew_near(u,((Var)140.0));
	public Var crew_near(Var u,Var radius)
	{
		radius=tofloat(radius);
		Var @out=A();
		foreach(Var other in Iter(players.values())){
			if(other.id!=u.id&&other.crew_==u.crew_&&other.respawn<=0&&other.p.distance_to(u.p)<radius)@out.append(other);
		}
		return @out;
	}

	public Var put(Var u,Var item,Var quantity)
	{
		item=toint(item);quantity=toint(quantity);
		{Var t5_=u.d.bag;t5_[item]+=quantity;}
		mark(u);
		return default;
	}

	public Var available(Var d,Var item)
	{
		item=toint(item);
		return toint(d.bag[item]-(In(item,d.gear)?((Var)1):((Var)0)));
	}

	public Var learn(Var u,Var skill)
	{
		skill=toint(skill);
		if(skill<0||skill>=3||SimBook.points(u.d)<1||u.d.skills[skill]>=12)return default;
		{Var t6_=u.d.skills;t6_[skill]+=1;}
		note(u.id,SimBook.TRAITS[skill]+" verbessert","loot");
		mark(u);
		return default;
	}

	public Var make(Var u,Var idx)
	{
		idx=toint(idx);
		if(idx<0||idx>=SimBook.RECIPES.size())return default;
		Var recipe=SimBook.RECIPES[idx];
		foreach(Var item in Iter(recipe[2])){
			if(available(u.d,item)<recipe[2][item]){
				note(u.id,"Es fehlt: "+SimBook.GOODS[item]+" (ausgerüstete Stücke sind geschützt).");
				return default;
			}
		}
		foreach(Var item2 in Iter(recipe[2]))put(u,item2,-recipe[2][item2]);
		put(u,recipe[0],recipe[1]);
		{Var t7_=u.d;t7_.crafted+=1;}
		if(u.d.crafted>=5)_award(u,6);
		reward(u,0,9,((Var)("Hergestellt · %d × %s"))%A(recipe[1],SimBook.GOODS[recipe[0]]));
		return default;
	}

	public Var use_item(Var u,Var i)
	{
		i=toint(i);
		if(i<0||i>=SimBook.GOODS.size()||u.d.bag[i]<=0){
			note(u.id,"Davon ist nichts mehr im Rucksack.");
			return default;
		}
		if(In(i,SimBook.EQUIP)){
			Var slot=SimBook.EQUIP[i];
			Var equip=u.d.gear[slot]!=i;
			{Var t8_=u.d.gear;t8_[slot]=(T(equip)?i:((Var)(-1)));}
			u.life=mini(u.life,SimBook.vitality(u.d));
			note(u.id,(T(equip)?((Var)("Ausgerüstet · ")):((Var)("Abgelegt · ")))+SimBook.GOODS[i]);
			mark(u);
		}
		else if(In(i,A(3,8,18))){
			if(u.eat>0)return default;
			Var hunger=u.d.get("hunger",100.0);
			if(u.life>=SimBook.vitality(u.d)&&(i!=18||u.stamina>=100)&&hunger>=90.0){
				note(u.id,"Du bist satt und bei voller Gesundheit.");
				return default;
			}
			u.eat=2.2;
			{Var t9_=u.d;t9_.hunger=minf(100.0,hunger+D(3,12,8,35,18,50)[i]);}
			u.life=mini(SimBook.vitality(u.d),u.life+D(3,16,8,52,18,85)[i]);
			if(i==18)u.stamina=100.0;
			put(u,i,-1);
			effect("heal",u.p,u.y);
		}
		else if(i==9){
			if(!T(fleet.has(u.deck))){
				note(u.id,"Geh zur Reparatur an Bord.");
				return default;
			}
			Var ship=fleet[u.deck];
			Var target=players[ship.id];
			if((target.d.hp>=SimBook.max_hp(target.d)&&ship.body.damage_.max()==0.0&&ship.body.broken==0.0)||u.repair>0){
				note(u.id,"Rumpf intakt oder Reparatur läuft.");
				return default;
			}
			u.repair=3.0;
			for(long _j=0,_je=4;_j<_je;_j++){
				Var j=_j;
				{Var t10_=ship.body.damage_;t10_[j]=maxf(0,ship.body.damage_[j]-0.24);}
			}
			{Var t11_=ship.body;t11_.broken=maxf(0,ship.body.broken-0.18);}
			{Var t12_=target.d;t12_.hp=mini(SimBook.max_hp(target.d),target.d.hp+55);}
			mark(target);
			put(u,9,-1);
			effect("heal",u.p,u.y);
			note(u.id,"Eine Planke verbaut · Rumpf repariert","loot");
		}
		else if(i==15){
			if(u.d.map_>=0){
				note(u.id,"Die offene Karte führt nach "+world.islands[u.d.map_].name_+".");
				return default;
			}
			Var dest=destination(u.p,false,u.d.done,1);
			{Var t13_=u.d;t13_.map_=dest;}
			put(u,i,-1);
			note(u.id,"Geheime Karte · "+world.islands[dest].name_+"   [M]","award");
		}
		else if(i==16){
			if(!T(fleet.has(u.deck)))return note(u.id,"Zum Laden musst du an Bord sein.");
			if(T(u.powder))return note(u.id,"Pulver ist bereits geladen.");
			put(u,i,-1);
			u.powder=true;
			note(u.id,"Nächste Salve verstärkt","loot");
		}
		return default;
	}

	public Var offer(Var port,Var item,Var d)
	{
		port=toint(port);item=toint(item);
		Var factor=1.0+sin(floorf(age/15.0)*15.0/153.0+port+item*3.0)*0.132;
		if(item<8)factor*=0.63+0.19*posmod(port*3+item,5);
		else {factor*=1.08;}
		Var rep=minf(0.1,d.rep[world.islands[port].faction]*0.0007);
		Var discount=0.03*d.get("village",A(0,0,0))[1]+(In(port,d.get("towns",A()))?((Var)0.04):((Var)0.0));
		Var ask=snappedf(SimBook.VALUE[item]*factor*(1.15-rep)*(1.0-discount),0.001);
		Var bid=snappedf(SimBook.VALUE[item]*factor*(0.78+rep),0.001);
		Var result=A(0,0,ask,bid,goods.get(port*100+item,0));
		result[0]=SimBook.trade_total(result,1);
		result[1]=SimBook.trade_total(result,-1);
		return result;
	}

	public Var prices(Var port,Var d)
	{
		port=toint(port);
		Var @out=A();
		if(port>=0){
			foreach(Var i in Iter(SimBook.GOODS.size()))@out.append(offer(port,i,d));
		}
		return @out;
	}

	public Var moored(Var u)
	{
		Var port=world.port_at(u.p);
		Var ship=fleet[u.id];
		return tobool(port>=0&&world.port_at(ship.p)==port&&(T(ship.line_)||T(ship.anchor))&&ship.winch==0&&ship.body.vel.length()<0.45);
	}

	public Var port_trade(Var u,Var item,Var amount)=>port_trade(u,item,amount,((Var)""));
	public Var port_trade(Var u,Var item,Var amount,Var agreed)
	{
		item=toint(item);amount=toint(amount);
		if(item<0||item>=SimBook.GOODS.size()||amount==0||amount>25||amount<(-25))return default;
		Var port=world.port_at(u.p);
		if(port<0)return note(u.id,"Handel ist nur im Hafen möglich.");
		if(amount>0&&!In(item,A(0,1,2,3,4,5,6,7,8,9,15,16,18)))return default;
		Var key=port*100+item;
		Var price=SimBook.trade_total(offer(port,item,u.d),amount);
		if(agreed!=""&&agreed!=str(price))return note(u.id,"Preis geändert · Prüfe das neue Angebot.");
		Var aboard=moored(u);
		if(amount>0){
			if(u.d.gold<price)return note(u.id,"Zu wenig Gold.");
			if(T(aboard)&&SimBook.count(u.d.hold_)+amount>SimBook.capacity(u.d))return note(u.id,"Laderaum voll · Frachtraum im Inventar öffnen.");
			if(T(aboard)){{Var t14_=u.d.hold_;t14_[item]+=amount;}}
			else {{Var t15_=u.d.bag;t15_[item]+=amount;}}
		}
		else{
			Var in_hold=(T(moored(u))?u.d.hold_[item]:((Var)0));
			if(in_hold+available(u.d,item)<(-amount))return note(u.id,"Nicht genug Ware verfügbar.");
			Var take=mini(-amount,in_hold);
			{Var t16_=u.d.hold_;t16_[item]-=take;}
			{Var t17_=u.d.bag;t17_[item]+=amount+take;}
		}
		{Var t18_=u.d;t18_.gold-=signi(amount)*price;}
		goods[key]=clampi(goods.get(key,0)+amount,-16,16);
		mark(u);
		note(u.id,(((Var)("%d × "))%absi(amount))+SimBook.GOODS[item]+(amount>0?(T(aboard)?((Var)(" im Laderaum · ")):((Var)(" im Rucksack · "))):((Var)(" verkauft · +")))+str(-signi(amount)*price)+" Gold","loot");
		return default;
	}

	public Var store(Var u,Var item,Var amount)
	{
		item=toint(item);amount=toint(amount);
		if(item<0||item>=SimBook.GOODS.size()||amount==0||amount>200||amount<(-200))return default;
		if(u.deck!=u.id&&!T(moored(u)))return note(u.id,"Geh an Bord oder zurück in deinen Hafen.");
		if(amount>available(u.d,item)||-amount>u.d.hold_[item])return default;
		if(amount>0&&SimBook.count(u.d.hold_)+amount>SimBook.capacity(u.d))return note(u.id,"Kein Platz im Laderaum.");
		{Var t19_=u.d.hold_;t19_[item]+=amount;}
		put(u,item,-amount);
		return default;
	}

	public Var buy_hull(Var u,Var idx)
	{
		idx=toint(idx);
		if(idx<0||idx>=SimBook.HULLS.size()||idx==u.d.hull_||!T(moored(u)))return default;
		Var d=u.d;
		if(SimBook.count(d.hold_)>SimBook.capacity(d,idx))return note(u.id,"Zu viel Fracht für dieses Schiff.");
		if(!In(idx,d.bought)){
			if(d.get("order",D()).get("hull",-1)==idx)return note(u.id,"Diese Klasse entsteht schon auf deiner Helling.");
			Var cost=SimBook.hull_price(d,idx);
			if(d.gold<cost)return note(u.id,"Zu wenig Gold.");
			d.gold-=cost;
			d.bought.append(idx);
		}
		Var ratio=tofloat(d.hp)/SimBook.max_hp(d);
		d.hull_=idx;
		d.hp=clampi(roundi(ratio*SimBook.max_hp(d)),1,SimBook.max_hp(d));
		Var ship=fleet[u.id];
		ship.body=(Var)SimSailing.New(idx);
		ship.p=world.dock(world.port_at(u.p))+Vec2((SimBook.WIDTH[idx]*0.5+2.35)*(ship.p.x>=(world.islands[world.port_at(u.p)].p).x?((Var)1):((Var)(-1))),1.0);
		ship.yaw=PI;
		ship.speed=0.0;
		ship.sail_=0;
		foreach(Var _other in Iter(players.values())){
			Var other=_other;
			if(other.deck==u.id){
				other.local_=(T(other.helm_)?Vec2(0,SimBook.LENGTH[idx]*0.245):Vec2(-0.74,SimBook.LENGTH[idx]*0.21));
				other.p=ship.p+other.local_.rotated(ship.yaw);
			}
		}
		if(idx==5)_award(u,9);
		mark(u);
		note(u.id,SimBook.HULLS[idx]+" läuft aus · "+d.boat,"award");
		return default;
	}

	public Var refit(Var u,Var part)
	{
		part=toint(part);
		if(!T(moored(u)))return note(u.id,"Ankere im Hafen, um umzubauen.");
		Var d=u.d;
		if(part==4){
			Var bill=SimBook.repair_price(d);
			if(bill==0)return default;
			if(d.gold<bill)return note(u.id,"Zu wenig Gold.");
			d.gold-=bill;
			d.hp=SimBook.max_hp(d);
			mark(u);
			return note(u.id,"Rumpf wiederhergestellt","loot");
		}
		if(part<0||part>3||d.parts[part]>=5)return default;
		Var price=SimBook.upgrade(d,part);
		if(d.gold<price[0]||d.bag[price[1]]<price[2])return note(u.id,"Gold oder Material im Rucksack fehlt.");
		d.gold-=price[0];
		put(u,price[1],-price[2]);
		Var before=SimBook.max_hp(d);
		{Var t20_=d.parts;t20_[part]+=1;}
		d.hp+=SimBook.max_hp(d)-before;
		_award(u,4);
		note(u.id,SimBook.PARTS[part]+" auf Stufe "+str(d.parts[part]),"loot");
		return default;
	}

	public Var repaint(Var u,Var index,Var value,Var boat)
	{
		index=toint(index);value=toint(value);
		if(!T(moored(u)))return default;
		if(index==4){
			Var clean=SimBook.clean(boat,20);
			if(clean.length()<2)return default;
			{Var t21_=u.d;t21_.boat=clean;}
		}
		else if(index>=0&&index<4&&value>=0&&value<A(8,4,6,8)[index]){{Var t22_=u.d.style;t22_[index]=value;}}
		else {return default;}
		mark(u);
		return default;
	}

	public Var destination(Var pos,Var port,Var rotation,Var offset)
	{
		port=tobool(port);rotation=toint(rotation);offset=toint(offset);
		Var key=Vec3i(roundi(pos.x),roundi(pos.y),toint(port));
		if(T(world.planned.has(key))){
			Var nearby=world.planned[key];
			return toint(nearby[posmod(rotation+offset,mini(3+toint(rotation/3.0),nearby.size()))]);
		}
		Var list=A();
		foreach(Var a in Iter(world.islands)){
			if(((Var)((a.kind==0)))!=port)continue;
			if(pos.distance_squared_to(a.p)<85*85)continue;
			list.append(a);
		}
		list.sort_custom(Lam(_q8=>{Var a2=Arg(_q8,0);Var b=Arg(_q8,1);return toint(pos.distance_squared_to(a2.p)<pos.distance_squared_to(b.p));}));
		Var top=list.slice(0,40).map(Lam(_q11=>{Var a3=Arg(_q11,0);return toint(a3.id);}));
		if(world.planned.size()>256)world.planned.clear();
		{Var t23_=world.planned;t23_[key]=top;}
		return toint(top[posmod(rotation+offset,mini(3+toint(rotation/3.0),top.size()))]);
	}

	public Var contract(Var d,Var port,Var quest_type)=>contract(d,port,quest_type,((Var)false));
	public Var contract(Var d,Var port,Var quest_type,Var intro)
	{
		port=toint(port);quest_type=toint(quest_type);intro=tobool(intro);
		Var src=world.islands[port];
		Var to=destination(src.p,quest_type==1,d.done,quest_type%3);
		// Short deliveries for new captains. Later routes still rotate.
		if(quest_type==1&&d.done<3)to=world.nearest_port(src.p,port);
		if(quest_type==2&&!T(hunting_grounds.has(port))){
			Var nearest=INF;
			foreach(Var isle in Iter(world.islands)){
				if(!In(world.patrol_kind(isle.id),A(1,6)))continue;
				Var patrol=world.patrol_point(isle.id);
				Var gap=src.p.distance_squared_to(patrol);
				if(gap>=nearest||T(world.safe(patrol)))continue;
				nearest=gap;
				to=isle.id;
			}
			hunting_grounds[port]=to;
		}
		if(quest_type==2)to=hunting_grounds[port];
		if(quest_type==6)to=port;
		if(quest_type==5&&!T(boss_ports.has(port))){
			Var nearest2=INF;
			foreach(Var isle2 in Iter(world.islands)){
				if(!T(world.colossus(isle2.id)))continue;
				Var dist=src.p.distance_squared_to(isle2.p);
				if(dist<nearest2){
					nearest2=dist;
					to=isle2.id;
				}
			}
			boss_ports[port]=to;
		}
		if(quest_type==5)to=boss_ports[port];
		if(T(intro))to=1;
		Var dest=world.islands[to];
		Var rank=dest.risk;
		Var gold=A(140,105,260,175,155,720,135)[quest_type]+rank*38+toint(src.p.distance_to(dest.p)*0.13);
		return D("type",quest_type,"amount",A(1,1,1,1,2,1,4)[quest_type],"now",0,"target",to,"source",port,"item",d.done%3,"rep",quest_type%3,"gold",(T(intro)?((Var)255):gold),"xp",(T(intro)?((Var)110):toint(gold*0.51)),"intro",intro);
	}

	public Var objective(Var q)
	{
		if(T(q.is_empty()))return (Var)("Nimm im Hafen einen Auftrag an.");
		if(q.now>=q.amount)return (Var)("Belohnung in einem Hafen abholen.");
		Var dest=world.islands[q.target_].name_;
		return A("Truhe bergen · "+dest,"Depesche abliefern · "+dest,((Var)("%d Korsaren auf See besiegen"))%q.amount,"Wrack durchsuchen · "+dest,((Var)("%d Gegner an Land besiegen"))%q.amount,"Einen Leviathan oder Weltboss erlegen",((Var)("%d × %s im Hafen abliefern"))%A(q.amount,SimBook.GOODS[q.item_]))[q.type];
	}

	public Var track(Var u,Var kind)=>track(u,kind,((Var)(-1)));
	public virtual Var track(Var u,Var kind,Var dst)
	{
		kind=toint(kind);dst=toint(dst);
		Var q=u.d.quest;
		if(T(q.is_empty())||q.type!=kind||(dst!=(-1)&&dst!=q.target_)||q.now>=q.amount)return default;
		q.now+=1;
		if(q.now==q.amount)note(u.id,"Auftrag erfüllt · Im Hafen mit N abgeben","award");
		mark(u);
		return default;
	}

	public Var accept(Var u,Var kind)
	{
		kind=toint(kind);
		Var home=world.port_at(u.p);
		if(home<0||!T(u.d.quest.is_empty())||kind<0||kind>=SimBook.QUEST.size())return default;
		{Var t24_=u.d;t24_.quest=contract(u.d,home,kind);}
		note(u.id,objective(u.d.quest),"award");
		mark(u);
		return default;
	}

	public Var deliver(Var u)
	{
		Var home=world.port_at(u.p);
		if(home<0||T(u.d.quest.is_empty()))return default;
		Var q=u.d.quest;
		if(q.type==6&&q.now<q.amount){
			Var bag=mini(u.d.bag[q.item_],q.amount);
			Var cargo=q.amount-bag;
			if(cargo>0&&(!T(moored(u))||u.d.hold_[q.item_]<cargo)){
				return note(u.id,((Var)("Noch %d × %s im Rucksack nötig."))%A(cargo,SimBook.GOODS[q.item_]));
			}
			put(u,q.item_,-bag);
			{Var t25_=u.d.hold_;t25_[q.item_]-=cargo;}
			q.now=q.amount;
		}
		if(q.now<q.amount)return note(u.id,objective(q));
		{Var t26_=u.d.rep;t26_[q.rep]+=12;}
		{Var t27_=u.d;t27_.done+=1;}
		if(T(q.intro)){
			{Var t28_=u.d;t28_.intro=false;}
			{Var t29_=u.d;t29_.tutorial_=maxi(6,u.d.tutorial_);}
		}
		{Var t30_=u.d;t30_.quest=D();}
		reward(u,q.gold,q.xp,"Auftrag abgeschlossen");
		if(u.d.done>=10)_award(u,10);
		if(u.d.done%3==0)put(u,15,1);
		return default;
	}

	// Local campaign holdings are part of the authenticated player profile, just like captain victories.
	public Var develop(Var u,Var index)
	{
		index=toint(index);
		if(index<0||index>=SimBook.DISTRICTS.size()||world.port_at(u.p)!=0)return default;
		Var d=u.d;
		Var level=d.village_[index];
		if(level>=SimBook.GRADES)return default;
		if(!T(SimBook.unlocked(d,index)))return note(u.id,((Var)("Dafür muss Sonnenkai Stufe %d haben."))%SimBook.DISTRICT_NEED[index]);
		Var cost=SimBook.building_cost(index,level);
		Var supply=cost[1];
		Var carried=available(d,supply);
		Var cargo=(T(moored(u))?d.hold_[supply]:((Var)0));
		if(d.gold<cost[0]||carried+cargo<cost[2])return note(u.id,"Gold oder Baumaterial fehlt.");
		Var use=mini(carried,cost[2]);
		{Var t31_=d.bag;t31_[supply]-=use;}
		{Var t32_=d.hold_;t32_[supply]-=cost[2]-use;}
		d.gold-=cost[0];
		Var hull=SimBook.max_hp(d);
		if(T(SimBook.YIELDS.has(index))){
			// Was schon bereitliegt, zählt nicht rückwirkend mit der neuen Stufe.
			if(!T(d.has("yields")))d["yields"]=D();
			Var due=SimBook.stock(d,index,age);
			if(due>0)put(u,SimBook.YIELDS[index],due);
			{Var t=d["yields"];t[index]=age;}
		}
		{Var t33_=d.village_;t33_[index]+=1;}
		d.hp+=SimBook.max_hp(d)-hull;
		reward(u,0,30,SimBook.DISTRICTS[index]+" · Stufe "+str(level+1));
		effect("level",u.p,u.y);
		return default;
	}

	public Var collect_tax(Var u)
	{
		if(!In(world.port_at(u.p),A(0)+u.d.towns))return default;
		Var gold=SimBook.tribute(u.d,age);
		if(gold<=0)return default;
		{Var t34_=u.d;t34_.tax_time=age-fposmod(age-u.d.tax_time,120.0);}
		reward(u,gold,0,"Hafenzölle abgeholt");
		return default;
	}

	public Var claim(Var u)
	{
		Var id=world.port_at(u.p);
		if(id<=0||u.deck!=0||In(id,u.d.towns)||!In(id,u.d.captains))return default;
		Var a=world.islands[id];
		if(u.p.distance_to(SimChart.flag_point(a))>3.6)return default;
		Var needed=SimBook.required_village(u.d);
		if(SimBook.village(u.d)<needed)return note(u.id,((Var)("Erst Sonnenkai auf Stufe %d ausbauen · B im Heimatdorf"))%needed);
		Var due=SimBook.tribute(u.d,age);
		u.d.towns.append(id);
		{Var t35_=u.d;t35_.tax_time=age;}
		reward(u,180+due,140,a.name_+" eingenommen · 35 Gold je zwei Minuten");
		effect("level",u.p,u.y);
		return default;
	}

	public Var take_prize(Var u,Var item)
	{
		item=toint(item);
		if(item<(-1)||item>=SimBook.GOODS.size())return default;
		Var count=0;
		foreach(Var i in Iter(SimBook.GOODS.size())){
			if(item!=(-1)&&i!=item)continue;
			Var amount=u.d.prize[i];
			if(amount<=0)continue;
			count+=amount;
			{Var t36_=u.d.bag;t36_[i]+=amount;}
			{Var t37_=u.d.prize;t37_[i]=0;}
		}
		if(T(count))reward(u,0,0,SimBook.plural(count,"Beutestück","Beutestücke")+" im Rucksack");
		return default;
	}

	public Var camp_watch(Var id)
	{
		id=toint(id);
		Var count=0;
		Var seen=false;
		foreach(Var n in Iter(mobs.values())){
			if(n.home!=id||!T(n.has("sentry")))continue;
			seen=true;
			if(n.life>0)count+=1;
		}
		return toint((T(seen)?count:((Var)2)));
	}

	public Var collect(Var u,Var a,Var index)
	{
		index=toint(index);
		if(index==(-2)){
			if(u.d.map_!=a.id||u.p.distance_to(world.marker(a.id))>2.7)return default;
			{Var t38_=u.d;t38_.map_=-1;}
			{Var t39_=u.d;t39_.maps+=1;}
			put(u,12,1);
			put(u,7,2);
			if(u.d.maps>=3)_award(u,2);
			effect("treasure",u.p,u.y);
			reward(u,roundi((190+40*a.risk)*(1+u.d.skills[2]*0.1)),130,"Geheimversteck · Gezeitenopal");
			return default;
		}
		if(index<0||index>=a.nodes_.size())return default;
		Var n=a.nodes_[index];
		Var code=a.id*100+index;
		Var kind=n[0];
		if(u.p.distance_to(n[1])>4.0||u.d.looted.get(code,-1)>age)return default;
		if(kind==7){
			if(u.deck!=0||T(u.wet)||absf(u.y-world.ground(n[1]))>2.65)return default;
			if(camp_watch(a.id)>0)return note(u.id,"Besiege zuerst die Wachen am roten Wimpel.");
		}
		if(In(kind,A(4,5))&&u.y>world.floor_y(n[1])+2.5)return note(u.id,"Mit Strg zum Wrack abtauchen.");
		{Var t40_=u.d.looted;t40_[code]=age+(A(85,100,75,70,165,240,SimBook.CHEST_COOLDOWN,SimBook.CHEST_COOLDOWN)[kind]);}
		mark(u);
		if(kind==7){
			{Var t41_=u.d;t41_.camps+=1;}
			{Var t42_=u.d.prize;t42_[16]+=a.risk+1;}
			{Var t43_=u.d.prize;t43_[5]+=a.risk+2;}
			{Var t44_=u.d.prize;t44_[19]+=1;}
			reward(u,125+a.risk*43,82,"Schmugglerlager geplündert");
			note(u.id,"Gewürze, Pulver und Kompassfragment · I → Beute","loot");
			effect("treasure",n[1],u.y);
		}
		else if(kind==6){
			{Var t45_=u.d;t45_.loot+=1;}
			{Var t46_=u.d.prize;t46_[(a.risk<=2?((Var)6):((Var)7))]+=1+a.risk;}
			note(u.id,"Zusatzfund · I → Beute","loot");
			Var value=roundi((92+27*a.risk+rng.randi_range(0,32))*(1+u.d.skills[2]*0.1));
			put(u,19,1);
			put(u,rng.randi_range(4,7),2);
			if(rng.randf()<0.13)put(u,12,1);
			reward(u,value,67,"Schatz geborgen");
			_award(u,1);
			track(u,0,a.id);
			foreach(Var mate in Iter(crew_near(u))){
				reward(mate,roundi(value*0.5),40,"Crewanteil · Schatz von "+u.d.name_);
				track(mate,0,a.id);
			}
			if(u.d.tutorial_<5){{Var t47_=u.d;t47_.tutorial_=5;}}
			effect("treasure",n[1],u.y);
		}
		else if(kind==5){
			put(u,4,2);
			put(u,1,3);
			put(u,19,1);
			reward(u,80+a.risk*19,78,"Wrack · 2 Perlen, 3 Erz, 1 Fragment");
			track(u,3,a.id);
			foreach(Var mate2 in Iter(crew_near(u))){
				reward(mate2,40+a.risk*10,45,"Crewanteil · Wrack geborgen");
				track(mate2,3,a.id);
			}
			effect("treasure",n[1],u.y);
		}
		else{
			Var count=(kind<4?(u.d.build_<SimBook.BUILT&&kind<3?rng.randi_range(3,5):rng.randi_range(2,4)):((Var)1));
			put(u,kind,count);
			reward(u,0,6,((Var)("%d × %s"))%A(count,SimBook.GOODS[kind]));
			effect("gather",n[1],u.y);
		}
		return default;
	}
}
}
