#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Gasthäuser und Hunger. Hunger (d.hunger, 100 = satt) sinkt beim Spielen in rund einer Stunde auf null. Hungrig regeneriert die Ausdauer langsamer, am Verhungern heilt nichts mehr und das Leben sinkt bis auf ein Zehntel. Essen aus dem Rucksack und die Speisen im Gasthaus stillen den Hunger. Jede Hafenstadt hat ein Gasthaus am Markt: Essen, Gerüchte und die Kapitel der Geschichte. Fortschritt der Geschichte steht in d.story (siehe B.STORY).</summary>
public class SimTavern : SimBattle
{
	public const double HUNGER_TIME=3600.0;
	public const double INN_REACH=7.0;
	public const long ROOM_PRICE=15;
	// Armdrücken: Vorlauf, Dauer eines Hin und Her des Zeigers, halbe Breite des grünen Felds, längste Runde.
	public const double BOUT_LEAD=2.4,BOUT_SWING=1.9,BOUT_ZONE=0.13,BOUT_LIMIT=32.0;
	// Haltungen im Netz (vier Bit). Die Anzeige macht daraus SimTaproom.WRESTLE und SimFolk.CHEER.
	public const long POSE_WRESTLE=14,POSE_DANCE=15;
	public const long ROUND_PRICE=60;
	public Var rounds=D();

	public SimTavern()
	{
	}
	public static new SimTavern New()=>new SimTavern();

	// Ausdauer-Erholung je nach Hunger; die Kapitänsplatte stärkt zehn Minuten lang.
	public override Var fed(Var u)
	{
		Var h=u.d.get("hunger",100.0);
		Var boost=(u.get("feast",0.0)>age?((Var)1.3):((Var)1.0));
		if(h<=0.0)return tofloat((T(relaxed)?((Var)0.6):((Var)0.35)));
		if(h<=30.0)return tofloat(0.6*boost);
		return tofloat(boost);
	}

	public Var hunger_step(Var u,Var dt)
	{
		dt=tofloat(dt);
		if(T(practice)||u.respawn>0)return default;
		Var d=u.d;
		Var rate=100.0/HUNGER_TIME;
		if(T(relaxed))rate*=0.5;
		if(In(u.state_,A(5,6))||(T(u.mask&RUN)&&u.v.length()>0.5))rate*=1.6;
		else if(T(world.safe(u.p))&&u.v.length()<0.2)rate*=0.5;
		d.hunger=maxf(0.0,d.get("hunger",100.0)-rate*dt);
		Var level=(d.hunger<=0.0?((Var)0):(d.hunger<=30.0?((Var)1):((Var)2)));
		Var old=u.get("hunger_level",2);
		if(level<old){
			if(level==1)note(u.id,"Du wirst hungrig · Iss etwas (Taste 1) oder kehr in ein Gasthaus ein.","hurt");
			else {note(u.id,(T(relaxed)?((Var)("Hunger bremst deine Ausdauer · 1 zum Essen")):((Var)("Du hungerst! Ohne Essen sinkt dein Leben."))),"hurt");}
		}
		u.hunger_level=level;
		if(level==0&&!T(relaxed)){
			u.starve=u.get("starve",0.0)+dt;
			if(u.starve>=3.0){
				u.starve=0.0;
				if(u.life>ceili(SimBook.vitality(d)*0.1))u.life-=1;
			}
		}
		else {u.starve=0.0;}
		return default;
	}

	// Gasthaus der Insel, auf der der Spieler steht, wenn er nahe der Tür ist; sonst -1.
	public Var near_inn(Var u)=>near_inn(u,((Var)INN_REACH));
	public Var near_inn(Var u,Var reach)
	{
		reach=tofloat(reach);
		if(T(practice)||u.deck!=0)return toint(-1);
		if(T(inside(u)))return toint(u.room);
		Var id=world.at(u.p);
		if(id<0||!In(id,world.ports))return toint(-1);
		world.ensure(id);
		Var inn=SimChart.inn(world.islands[id]);
		if(T(inn.is_empty())||u.p.distance_to(inn.door)>reach)return toint(-1);
		return toint(id);
	}

	// Speise im Gasthaus bestellen (B.DISHES).
	public Var dine(Var u,Var dish)
	{
		dish=toint(dish);
		if(dish<0||dish>=SimBook.DISHES.size())return default;
		Var port=near_inn(u);
		if(port<0)return note(u.id,"Bestellen kannst du nur im Gasthaus.");
		Var meal=SimBook.DISHES[dish];
		Var d=u.d;
		if(d.gold<meal[1])return note(u.id,"Dafür reicht das Gold nicht.");
		if(u.eat>0)return default;
		d.gold-=meal[1];
		d.hunger=minf(100.0,d.get("hunger",100.0)+meal[2]);
		Var vit=SimBook.vitality(d);
		u.life=mini(vit,u.life+ceili(vit*meal[3]/100.0));
		if(dish==2)u.feast=age+600.0;
		if(dish==3)u.stamina=100.0;
		u.eat=1.2;
		u.hunger_level=(d.hunger>30.0?((Var)2):u.get("hunger_level",2));
		effect("heal",u.p,u.y);
		note(u.id,meal[0]+((Var)(" · Hunger %d %%"))%roundi(d.hunger)+(dish==2?((Var)("   ·   Gestärkt für 10 Minuten")):((Var)"")),"loot");
		mark(u);
		return default;
	}

	// Steht der Spieler im Schankraum? Wer durch Rettung, Einsteigen oder Neustart woanders hinkommt, ist draußen.
	public Var inside(Var u)
	{
		if(u.get("room",-1)<0)return tobool(false);
		if(u.deck==0&&u.y<SimTaproom.BELOW)return tobool(true);
		u.room=-1;
		_calm(u);
		return tobool(false);
	}

	// Beendet alles, was der Spieler im Schankraum gerade tut.
	public Var _calm(Var u)
	{
		u.stool=A();
		u.bout=D();
		u.jig=0.0;
		return default;
	}

	// Zeiger beim Armdrücken: wandert zwischen 0 und 1 hin und her, die Mitte ist das grüne Feld.
	public static Var needle(Var t)
	{
		return tofloat(absf(fposmod(tofloat(t)/BOUT_SWING+0.0,1.0)*2.0-1.0));
	}

	public Var _room_origin(Var port)
	{
		port=toint(port);
		world.ensure(port);
		return SimChart.inn(world.islands[port]).p;
	}

	public Var step_in(Var u,Var port)
	{
		port=toint(port);
		if(T(practice)||u.deck!=0||!In(port,world.ports))return default;
		u.room=port;
		_calm(u);
		u.p=_room_origin(port)+SimTaproom.ENTRY;
		u.y=SimTaproom.DEPTH;
		u.v=Vector2.ZERO;
		u.vy=0.0;
		u.yaw=0.0;
		u.yaw_input=0.0;
		u.on_floor=true;
		u.wet=false;
		u.depth=false;
		u.handgun=false;
		u.air=100.0;
		note(u.id,SimBook.inn_name(port),"room");
		visit(u,"inn");
		return default;
	}

	public Var step_out(Var u)
	{
		if(!T(inside(u)))return default;
		Var a=world.islands[u.room];
		Var inn=SimChart.inn(a);
		u.room=-1;
		_calm(u);
		Var away=inn.p.direction_to(inn.door);
		u.p=world.resolve(inn.door+away*0.9);
		u.y=maxf(world.ground(u.p),0.0);
		u.v=Vector2.ZERO;
		u.vy=0.0;
		u.yaw=SimBook.heading(away);
		u.on_floor=true;
		note(u.id,"","room");
		return default;
	}

	// Meldet der Geschichte, dass der Spieler jemanden oder etwas besucht hat (SimSaga).
	public virtual Var visit(Var _u,Var _what)
	{
		return default;
	}

	public override Var _walk(Var u,Var dt)
	{
		dt=tofloat(dt);
		if(T(inside(u)))_indoor(u,dt);
		else {base._walk(u,dt);}
		return default;
	}

	// Laufen im Schankraum: Wände, Tresen, Tische und Gäste halten auf, sonst dieselbe Bewegung wie draußen.
	public Var _indoor(Var u,Var dt)
	{
		dt=tofloat(dt);
		Var @base=_room_origin(u.room);
		Var dir=u.input_;
		u.wet=false;
		u.depth=false;
		u.guard=false;
		u.gun=0;
		u.air=100.0;
		if(!T(u.get("bout",D()).is_empty()))return _tug(u,dt);
		if(u.get("jig",0.0)>0.0){
			if(dir.length()>0.35||T(u.mask&JUMP))u.jig=0.0;
			else {return _jig(u,dt);}
		}
		if(!T(u.get("stool",A()).is_empty())){
			if(dir.length()>0.35||T(u.mask&JUMP))u.stool=A();
			else{
				u.p=@base+u.stool[0];
				u.v=Vector2.ZERO;
				u.yaw=lerp_angle(u.yaw,u.stool[1],minf(1.0,dt*10.0));
				u.y=SimTaproom.DEPTH;
				u.state_=(u.emote<=0?((Var)12):((Var)9));
				u.stamina=minf(100.0,u.stamina+dt*16.0*fed(u));
				u.previous=u.mask;
				return default;
			}
		}
		if(u.emote>0&&dir.length_squared()>0.01)u.emote=0;
		Var sprint=(u.mask&RUN)!=0&&u.stamina>1&&dir.length()>0.25;
		u.stamina=clampf(u.stamina+dt*(T(sprint)?((Var)(-8.0)):12.0*fed(u)),0.0,100.0);
		ground_run(u,dir*(T(sprint)?((Var)6.2):((Var)4.2)),dt);
		if(T(u.get("look",false)))u.yaw=lerp_angle(u.yaw,u.yaw_input,minf(1,dt*20));
		else if(dir.length()>0.05)u.yaw=lerp_angle(u.yaw,SimBook.heading(dir),minf(1,dt*14));
		Var local=u.p-@base+u.v*dt;
		Var free_=SimTaproom.resolve(u.room,local,age);
		if(free_.distance_squared_to(local)>0.000001){
			// An Tischen und Wänden entlanggleiten statt stehenbleiben.
			Var normal=local.direction_to(free_);
			Var push=u.v.dot(normal);
			if(push<0.0)u.v-=normal*push;
		}
		u.p=@base+free_;
		Var ground=SimTaproom.floor_at(free_);
		leap(u,ground,dt);
		u.state_=0;
		if(u.v.length_squared()>0.06)u.state_=(T(sprint)?((Var)2):((Var)1));
		if(!T(u.on_floor))u.state_=3;
		if(u.emote>0)u.state_=9;
		u.previous=u.mask;
		return default;
	}

	// Mittanzen: an den Rand der Tanzfläche, Blick zum Paar. Nach zehn Sekunden hebt es die Laune.
	public Var _jig(Var u,Var dt)
	{
		Var c=_room_origin(u.room)+SimTaproom.DANCE;
		Var side=(u.p.distance_to(c)>0.05?c.direction_to(u.p):Vector2.DOWN);
		u.p=u.p.lerp(c+side*1.3,minf(1.0,dt*5.0));
		u.v=Vector2.ZERO;
		u.y=SimTaproom.DEPTH;
		u.yaw=lerp_angle(u.yaw,SimBook.heading(-side),minf(1.0,dt*8.0));
		u.state_=POSE_DANCE;
		u.previous=u.mask;
		Var before=u.jig;
		u.jig+=dt;
		if(before<10.0&&u.jig>=10.0&&u.get("feast",0.0)<age+30.0){
			u.feast=age+180.0;
			note(u.id,"Beste Laune · Deine Ausdauer kommt drei Minuten lang schneller zurück","loot");
			visit(u,"dance");
		}
		return default;
	}

	// Sitzt schon ein anderer Spieler am Fass?
	public Var _cask_busy(Var u)
	{
		foreach(Var other in Iter(players.values())){
			if(other.id!=u.id&&other.get("room",-1)==u.room&&!T(other.get("bout",D()).is_empty()))return tobool(true);
		}
		return tobool(false);
	}

	// Vier Schwierigkeitsstufen. Ein Versuch kostet nichts.
	public Var wrestle(Var u)
	{
		if(!T(inside(u))||!T(u.get("bout",D()).is_empty()))return default;
		if((u.p-_room_origin(u.room)).distance_to(SimTaproom.CASK)>2.2)return note(u.id,"Setz dich zum Armdrücken ans Fass.");
		if(T(_cask_busy(u)))return note(u.id,"Am Fass drückt schon jemand. Gleich bist du dran.");
		Var difficulty=1+clampi(toint(u.get("wrist",0)),0,3);
		_calm(u);
		u.emote=0;
		u.previous=u.mask;
		u.bout=D("t",0.0,"force",0.0,"power",1.0+0.2*(difficulty-1),"lull",0.0,"giving",0.0,"elev",u.get("elev",0.45));
		note(u.id,((Var)("start|%.3f|%d"))%A(age,difficulty),"bout");
		return default;
	}

	// Ein Schritt Armdrücken. Leertaste im grünen Feld bringt Kraft, daneben kostet sie. Laufen gibt auf.
	public Var _tug(Var u,Var dt)
	{
		dt=tofloat(dt);
		Var b=u.bout;
		b.t+=dt;
		u.p=_room_origin(u.room)+SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT,0);
		u.v=Vector2.ZERO;
		u.y=SimTaproom.DEPTH;
		u.yaw=lerp_angle(u.yaw,SimBook.heading(Vector2.LEFT),minf(1.0,dt*10.0));
		u.state_=POSE_WRESTLE;
		SimTaproom.taken[u.room]=age+0.6;
		Var press=(u.mask&JUMP)!=0&&(u.previous&JUMP)==0;
		u.previous=u.mask;
		b.giving=(u.input_.length()>0.35?b.giving+dt:((Var)0.0));
		if(b.t<BOUT_LEAD){
			u.elev=0.5;
			if(b.giving>0.35){
				_bout_over(u,"Ein andermal.");
			}
			return default;
		}
		if(b.giving>0.5)return _settle(u,false);
		if(T(press)&&b.t>=b.lull){
			b.lull=b.t+0.2;
			Var gap=absf(needle(b.t)-0.5);
			if(gap<BOUT_ZONE)b.force+=0.17+0.08*(1.0-gap/BOUT_ZONE);
			else {b.force-=0.10;}
		}
		b.force-=dt*(0.055+0.004*(b.t-BOUT_LEAD))*b.power;
		u.elev=0.5+0.5*clampf(b.force,-1.0,1.0);
		if(b.force>=1.0)return _settle(u,true);
		if(b.force<=(-1.0)||b.t>BOUT_LIMIT)return _settle(u,b.force>0.0);
		return default;
	}

	public Var _bout_over(Var u,Var text)
	{
		u.elev=u.bout.elev;
		u.bout=D();
		u.stool=A();
		// Neben dem Hocker aufstehen, nicht auf ihm.
		u.p=_room_origin(u.room)+SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT+0.75,0.1);
		SimTaproom.taken[u.room]=age+2.5;
		note(u.id,"end|"+text,"bout");
		return default;
	}

	public Var _settle(Var u,Var won)
	{
		won=tobool(won);
		Var foe=SimTaproom.person(u.room,SimTaproom.CHAMPION).name_;
		u.wrist=T(won)?mini(toint(u.get("wrist",0))+1,3):((Var)0);
		effect("cheer",_room_origin(u.room)+SimTaproom.CASK,SimTaproom.DEPTH+1.0,(T(won)?((Var)1):((Var)0)));
		_bout_over(u,T(won)?"Gewonnen! "+foe+" reibt sich den Arm.":foe+" drückt deinen Arm aufs Fass.");
		if(T(won))visit(u,"wrestle");
		mark(u);
		return default;
	}

	// Eine Runde für alle: Jeder im Raum isst und trinkt sich warm, die Gäste stoßen an.
	public Var treat(Var u)
	{
		if(!T(inside(u)))return default;
		if(rounds.get(u.room,-999.0)>age-45.0)return note(u.id,"Die Krüge sind noch voll. Gib gleich die nächste Runde aus.");
		if(u.d.gold<ROUND_PRICE)return note(u.id,((Var)("Eine Runde Tee kostet %d Gold."))%ROUND_PRICE);
		rounds[u.room]=age;
		{Var t7_=u.d;t7_.gold-=ROUND_PRICE;}
		effect("toast",_room_origin(u.room),SimTaproom.DEPTH+1.0);
		foreach(Var guest in Iter(players.values())){
			Var other=guest;
			if(!T(inside(other))||other.room!=u.room)continue;
			other.feast=maxf(other.get("feast",0.0),age+300.0);
			note(other.id,(other.id==u.id?((Var)("Ingwertee für alle! 5 Minuten gestärkt   ·   -%d Gold"))%ROUND_PRICE:str(u.d.name_)+" serviert Ingwertee! 5 Minuten gestärkt"),"loot");
		}
		visit(u,"round");
		mark(u);
		return default;
	}

	public override Var find_focus(Var u)
	{
		if(u.respawn>0||!T(inside(u)))return base.find_focus(u);
		Var port=u.room;
		Var q=u.p-_room_origin(port);
		if(!T(u.get("bout",D()).is_empty())||u.get("jig",0.0)>0.0)return A();
		if(!T(u.get("stool",A()).is_empty())){
			return A("stand","Aufstehen",0);
		}
		if(q.distance_to(SimTaproom.DOOR)<1.7)return A("leave","Hinaus auf die Straße",port);
		if(absf(q.x)<3.7&&q.y<(-1.75)&&q.y>(-3.2))return A("bar","Bei "+SimBook.innkeeper(port)+" bestellen",port);
		if(q.distance_to(SimTaproom.CASK+Vec2(SimTaproom.CASK_SEAT,0))<1.05)return A("wrestle","Armdrücken gegen "+SimTaproom.person(port,SimTaproom.CHAMPION).name_,port);
		if(q.distance_to(SimTaproom.DANCE)<1.75)return A("jig","Mittanzen",port);
		Var chat=SimTaproom.nearest(port,q,age,2.0);
		if(!T(chat.is_empty())&&chat[1]<1.75){
			Var person=SimTaproom.person(port,chat[0]);
			return A("talk","Mit "+person.name_+" sprechen",person.i);
		}
		if(q.distance_to(SimTaproom.STAIR_FOOT)<1.5)return A("rest",((Var)("Zimmer nehmen · %d Gold"))%ROOM_PRICE,port);
		Var stool=SimTaproom.free_stool(q,_seated(u));
		if(!T(stool.is_empty()))return A("sit","Hinsetzen",stool[2]*8+stool[3]);
		return A();
	}

	// Belegte Hocker anderer Spieler im selben Raum.
	public Var _seated(Var u)
	{
		Var @out=A();
		foreach(Var other in Iter(players.values())){
			if(other.id!=u.id&&other.get("room",-1)==u.room&&!T(other.get("stool",A()).is_empty()))@out.append(other.stool[0]);
		}
		return @out;
	}

	// Aktionen im Schankraum. true, wenn die Eingabe verbraucht ist.
	public Var room_use(Var u,Var ctx)
	{
		{
			Var t1_=ctx[0];
			if(t1_=="leave")step_out(u);
			else if(t1_=="bar"){
				visit(u,"keeper");
				note(u.id,str(ctx[2]),"inn");
			}
			else if(t1_=="stand")u.stool=A();
			else if(t1_=="sit"){
				Var stool=(T(inside(u))?SimTaproom.free_stool(u.p-_room_origin(u.room),_seated(u)):A());
				if(!T(stool.is_empty()))u.stool=stool;
			}
			else if(t1_=="rest")rent(u);
			else if(t1_=="wrestle")wrestle(u);
			else if(t1_=="jig")u.jig=0.001;
			else {return tobool(false);}
		}
		return tobool(true);
	}

	// Zimmer im Gasthaus: heilt, füllt die Ausdauer und lässt allein auf See die Nacht vergehen.
	public Var rent(Var u)
	{
		if(!T(inside(u)))return default;
		if(u.d.gold<ROOM_PRICE)return note(u.id,((Var)("Das Zimmer kostet %d Gold."))%ROOM_PRICE);
		if(age-u.get("slept",-60.0)<20.0)return note(u.id,"Du bist hellwach.");
		u.slept=age;
		{Var t3_=u.d;t3_.gold-=ROOM_PRICE;}
		u.life=SimBook.vitality(u.d);
		u.stamina=100.0;
		u.feast=maxf(u.get("feast",0.0),age+300.0);
		if(players.size()==1){
			clock=420.0;
			note(u.id,"Gut geschlafen · Es ist 7 Uhr morgens","sleep");
		}
		else {note(u.id,"Gut geschlafen · Volle Kraft","sleep");}
		effect("heal",u.p,u.y);
		mark(u);
		return default;
	}

	// Gespeichert wird immer der Platz vor der Tür. Der Schankraum selbst steht in keinem Spielstand.
	public override Var save_player(Var u)
	{
		base.save_player(u);
		if(!T(inside(u)))return default;
		Var inn=SimChart.inn(world.islands[u.room]);
		Var @out=world.resolve(inn.door+inn.p.direction_to(inn.door)*0.9);
		{Var t4_=u.d.voyage;t4_[0]=@out.x;}
		{Var t5_=u.d.voyage;t5_[1]=@out.y;}
		return default;
	}
}
}
