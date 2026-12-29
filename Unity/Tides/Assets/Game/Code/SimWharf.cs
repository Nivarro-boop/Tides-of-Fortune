#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Regeln des Werfthafens: ausbauen, Leute anheuern, Ware ins Depot liefern und Neubauten weiterbauen.</summary>
public class SimWharf : SimSaga
{
	public SimWharf()
	{
	}
	public static new SimWharf New()=>new SimWharf();

	// Einmal je Sekunde für jeden anwesenden Spieler. Lohn gibt es nur für fertige Stücke.
	public void wharf_step(Var u)
	{
		Var d=u.d;
		if(T(practice)||SimStaff.level(d)<=0)return;
		double speed=1.0+SimStaff.HASTE*(SimStaff.level(d)-1);
		Var shift=d["shift"];
		for(int t=0;t<SimStaff.KINDS;t++){
			int n=SimStaff.count(d,t);
			if(n<=0)continue;
			string stop=SimStaff.halt(d,t);
			if(stop!=""){
				if(t==SimStaff.BUILDER&&stop=="Material fehlt")_wanting(u);
				continue;
			}
			double done=tofloat(shift[t]).R+speed*n;
			if(done>=SimStaff.TIME[t]){
				done-=SimStaff.TIME[t];
				d.gold-=SimStaff.WAGE[t];
				if(t==SimStaff.BUILDER)_install(u);
				else{Var store=d["depot"];store[t]+=1;}
				mark(u);
			}
			shift[t]=done;
		}
	}

	// Ein Teil aus dem Depot in den Neubau setzen, in welchem Hafen er auch liegt.
	void _install(Var u)
	{
		Var d=u.d;
		Var o=d.order;
		int item=SimStaff.next_good(d);
		{Var t=d["depot"];t[SimStaff.trade_of(item)]-=1;}
		{Var t=o.yard;t[item]=toint(o.yard.get(item,0))+1;}
		if(T(SimBook.order_missing(d).is_empty()))_phase(u);
	}

	// Einmal je Bauphase sagen, was den Schiffbauern fehlt.
	void _wanting(Var u)
	{
		Var o=u.d.order;
		int key=(int)toint(o.hull_).I*8+(int)toint(o.stage).I;
		if(T(u.get("yard_hint",-1)==key))return;
		u["yard_hint"]=key;
		note(u.id,"Schiffbauer warten auf Material   ·   "+SimBook.order_text(u.d));
	}

	// Nur in Sonnenkai und erst, wenn das erste Boot schwimmt.
	bool _foreman(Var u)
	{
		if(T(practice)||world.port_at(u.p)!=0)return false;
		if(u.d.build_>=SimBook.BUILT)return true;
		note(u.id,"Bau zuerst dein erstes Boot fertig.");
		return false;
	}

	public void wharf(Var u,Var what)
	{
		if(!_foreman(u))return;
		if(what==0)_enlarge(u);
		else if(what==1)_fetch(u);
		else if(what==2)_store(u);
	}

	void _enlarge(Var u)
	{
		Var d=u.d;
		int level=SimStaff.level(d);
		if(level>=SimStaff.GRADES)return;
		int gold=SimStaff.COST[level,0],planks=SimStaff.COST[level,1];
		Var carried=available(d,9);
		Var cargo=T(moored(u))?d.hold_[9]:(Var)0;
		if(d.gold<gold||carried+cargo<planks){note(u.id,"Gold oder Planken fehlen.");return;}
		Var use=mini(carried,planks);
		{Var t=d.bag;t[9]-=use;}
		{Var t=d.hold_;t[9]-=planks-use;}
		d.gold-=gold;
		d["wharf"]=level+1;
		reward(u,0,40,"Werfthafen · Stufe "+(level+1)+" · "+SimStaff.PARTS[level]);
		effect("level",u.p,u.y);
		effect("wood",SimStaff.desk(world.islands[0]),2.0);
		if(level==0)note(u.id,"Unter H kannst du jetzt Mitarbeiter anheuern.","award");
	}

	// Alles aus dem Depot in die Tasche.
	void _fetch(Var u)
	{
		Var d=u.d;
		Var found=A();
		for(int t=0;t<SimStaff.BUILDER;t++){
			int n=SimStaff.stored(d,t);
			if(n<=0)continue;
			{Var s=d["depot"];s[t]=0;}
			put(u,SimStaff.GOOD[t],n);
			found.append(n+" "+SimBook.GOODS[SimStaff.GOOD[t]]);
		}
		if(T(found.is_empty())){note(u.id,"Das Depot ist leer.");return;}
		note(u.id,((Var)", ").join(found)+" abgeholt","loot");
		effect("wood",u.p,u.y+0.6);
	}

	// Baumaterial aus Tasche und Laderaum einlagern, damit die Schiffbauer es verbauen.
	void _store(Var u)
	{
		Var d=u.d;
		if(SimStaff.level(d)<=0)return;
		bool ship=T(moored(u));
		Var given=A();
		for(int t=0;t<SimStaff.BUILDER;t++){
			int item=SimStaff.GOOD[t];
			Var space=maxi(0,SimStaff.room(d)-SimStaff.stored(d,t));
			Var from_bag=clampi(available(d,item),0,space);
			Var from_hold=ship?clampi(d.hold_[item],0,space-from_bag):(Var)0;
			if(from_bag+from_hold<=0)continue;
			{Var s=d.bag;s[item]-=from_bag;}
			{Var s=d.hold_;s[item]-=from_hold;}
			{Var s=d["depot"];s[t]+=from_bag+from_hold;}
			given.append(str(from_bag+from_hold)+" "+SimBook.GOODS[item]);
		}
		if(T(given.is_empty())){note(u.id,"Du hast kein Baumaterial dabei, das noch ins Depot passt.");return;}
		note(u.id,"Eingelagert · "+((Var)", ").join(given),"loot");
		effect("wood",u.p,u.y+0.6);
		mark(u);
	}

	// Anheuern (way > 0) und entlassen (way < 0).
	public void staff(Var u,Var trade,Var way)
	{
		int t=(int)toint(trade).I;
		if(t<0||t>=SimStaff.KINDS||!_foreman(u))return;
		Var d=u.d;
		int n=SimStaff.count(d,t);
		if(way<0){
			if(n<=0)return;
			Var gone=SimStaff.find(world.islands[0],d,SimFolk.STAFF+t*4+n-1);
			{Var s=d["staff"];s[t]=n-1;}
			if(n==1){Var s=d["shift"];s[t]=0.0;}
			note(u.id,(T(gone.is_empty())?(Var)SimStaff.TRADES[t]:gone.name_)+" verlässt den Werfthafen.");
			mark(u);
			return;
		}
		if(SimStaff.level(d)<=0){note(u.id,"Bau zuerst den Werfthafen auf.");return;}
		if(n>=SimStaff.MOST){note(u.id,"Mehr als "+SimStaff.MOST+" "+SimStaff.TRADES[t]+" finden hier keine Arbeit.");return;}
		if(SimStaff.crew(d)>=SimStaff.places(d)){note(u.id,SimStaff.level(d)<SimStaff.GRADES?"Alle Plätze sind besetzt. Bau den Werfthafen aus.":"Alle Plätze sind besetzt.");return;}
		if(d.gold<SimStaff.FEE[t]){note(u.id,"Für das Handgeld fehlen "+str(SimStaff.FEE[t]-d.gold)+" Gold.");return;}
		d.gold-=SimStaff.FEE[t];
		{Var s=d["staff"];s[t]=n+1;}
		Var one=SimStaff.find(world.islands[0],d,SimFolk.STAFF+t*4+n);
		note(u.id,one.name_+" · "+one.title_+" angeheuert","award");
		if(t==SimStaff.BUILDER&&T(d.get("order",D()).is_empty()))note(u.id,"Schiffbauer brauchen einen Neubau. Bestell ihn hier unter „Neubau“.");
		mark(u);
	}

	// Tisch mit den Plänen und eigene Leute ansprechen.
	public override Var find_focus(Var u)
	{
		Var focus=base.find_focus(u);
		if(T(practice)||u.deck!=0||u.respawn>0||!(T(focus.is_empty())||In(focus[0],A("talk","node","call","ferry","board")))||T(inside(u))||world.at(u.p)!=0)return focus;
		Var a=world.islands[0];
		if(u.p.distance_to(SimStaff.desk(a))<1.7)return A("wharf",SimStaff.level(u.d)<=0?"Werfthafen aufbauen":"Werfthafen leiten",0);
		Var near=SimStaff.nearest(a,u.d,u.p,age,2.4);
		if(T(near.is_empty()))return focus;
		if(!T(focus.is_empty())&&focus[0]=="talk"){
			Var other=near_folk(u,0,2.7);
			if(!T(other.is_empty())&&other[1]<near[1])return focus;
		}
		return A("talk","Mit "+SimStaff.find(a,u.d,near[0]).name_+" sprechen",near[0]);
	}
}
}
