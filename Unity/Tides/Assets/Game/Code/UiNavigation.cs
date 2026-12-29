#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiNavigation : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var HUES=A("a5c9c4","6cb494","d69953","499064","75ab71","74ab88","985e4c","a8cd87","779597");
	public static readonly Var SYMBOLS=A("treasure","letter","cannon","anchor","sword","combat","crate");
	public static readonly Var INSTRUCTIONS=A("Finde die Truhe auf der Insel und öffne sie mit E.","Erreiche den Zielhafen mit der Depesche.","Folge dem Kanonensymbol. Lass mit F das Ruder los, geh an ein Geschütz und drücke E. Die Maus richtet das Rohr, Linksklick feuert. Handelsschiffe zählen nicht.","Steige beim Wrack ins Wasser. Halte Strg zum Tauchen und durchsuche es mit E.","Auf ungeschützten Inseln zeigt dir der Kompass den nächsten Gegner. Mit 5 ziehst du die Handkanone und schießt mit Linksklick.","Folge dem Kompass zum Leviathan oder zu einem Weltboss. Für den Steinkoloss gehst du an Land.","Sammle die markierten Rohstoffe mit E. N gibt sie im Hafen ab. Dort zählt auch die Fracht deines gesicherten Schiffs.");

	public UiNavigation()
	{
	}
	public static UiNavigation New()=>new UiNavigation();

	public static Var coastline(Var a,Var p,Var r,Var count)
	{
		r=tofloat(r);count=toint(count);
		Var pts=Pack2();
		foreach(Var j in Iter(count)){
			Var az=TAU*j/count;
			Var dir=Vector2.RIGHT.rotated(az);
			pts.append(p+dir*r*SimChart.shore(a,az,dir.x*a.r,dir.y*a.r));
		}
		return Pack2(pts);
	}

	public static Var arrow(Var c,Var p,Var angle,Var r,Var color)
	{
		angle=tofloat(angle);r=tofloat(r);
		Var v=SimBook.fwd(angle);
		Var n=v.orthogonal();
		Var pts=Pack2(A(p+v*r*1.3,p-v*r*0.91+n*r*0.81,p-v*r*0.52,p-v*r*0.91-n*r*0.81));
		c.draw_colored_polygon(pts,color);
		pts.append(pts[0]);
		c.draw_polyline(pts,UiInk.INK,1.66,true);
		return default;
	}

	public static Var place(Var c,Var p,Var icon,Var hue)=>place(c,p,icon,hue,((Var)12));
	public static Var place(Var c,Var p,Var icon,Var hue,Var r)
	{
		r=tofloat(r);
		c.draw_circle(p,r,UiInk.INK,true,-1,true);
		c.draw_circle(p,r,hue,false,1.43,true);
		UiInk.icon(c,icon,p,r*1.42,hue);
		return default;
	}

	public static Var ongoing(Var q)
	{
		return tobool(!T(q.is_empty())&&q.now<q.amount);
	}

	public static Var description(Var world,Var q)
	{
		if(T(q.is_empty()))return (Var)("Nimm im Hafen einen Auftrag an.");
		if(!T(ongoing(q)))return (Var)("Belohnung im Hafen abholen");
		Var dest=world.islands[q.target_].name_;
		return A("Truhe bergen · "+dest,"Depesche · "+dest,((Var)("Korsaren bezwingen · %d/%d"))%A(q.now,q.amount),"Wrack bergen · "+dest,((Var)("Gegner an Land · %d/%d"))%A(q.now,q.amount),"Leviathan oder Weltboss",((Var)("%d × %s abgeben"))%A(q.amount,SimBook.GOODS[q.item_]))[q.type];
	}

	public static Var marker(Var world,Var q,Var p)
	{
		if(T(q.is_empty()))return D();
		if(!T(ongoing(q))||q.type==6){
			Var i=world.nearest_port(p);
			return target(world.dock(i),world.islands[i].name_,"anchor",UiInk.GOLD,i);
		}
		Var a=world.islands[q.target_];
		Var pt=a.p;
		{
			Var t1_=q.type;
			if(t1_==0)pt=a.cache;
			else if(t1_==1)pt=world.dock(a.id);
			else if(t1_==3)pt=a.wreck;
			else if(t1_==2)return target(world.patrol_point(a.id),"Korsaren · "+a.name_,SYMBOLS[2],UiInk.GOLD,a.id);
			else if(t1_==4||t1_==5)return target(a.p,"Suchgebiet · "+a.name_,SYMBOLS[q.type],UiInk.GOLD,a.id);
			else {return D();}
		}
		return target(pt,a.name_,SYMBOLS[q.type],UiInk.GOLD,a.id);
	}

	public static Var target(Var p,Var label)=>target(p,label,((Var)"pin"),UiInk.AQUA,((Var)(-1)));
	public static Var target(Var p,Var label,Var icon)=>target(p,label,icon,UiInk.AQUA,((Var)(-1)));
	public static Var target(Var p,Var label,Var icon,Var col)=>target(p,label,icon,col,((Var)(-1)));
	public static Var target(Var p,Var label,Var icon,Var col,Var id)
	{
		id=toint(id);
		return D("p",p,"title",label,"icon",icon,"col",col,"id",id);
	}

	public static Var secret(Var net)
	{
		Var i=net.d.map_;
		if(i<0)return D();
		return target(net.world.marker(i),net.world.islands[i].name_,"gem",UiInk.VIOLET,i);
	}

	public static Var building(Var d)
	{
		return tobool(d.get("build",SimBook.BUILT)<SimBook.BUILT);
	}

	public static Var free_boat(Var d)
	{
		return tobool(d.get("build",SimBook.BUILT)==0&&T(d.yard.is_empty()));
	}

	// Ziel während des Bootsbaus: Bauplatz oder die nächste passende Sammelstelle.
	public static Var build_goal(Var net)
	{
		Var d=net.d;
		if(!T(building(d))||!T(net.view_.ships.has(net.who)))return D();
		Var yard=target(net.view_.ships[net.who].p,"Bauplatz · "+SimBook.BUILD[d.build_][0],"hammer",UiInk.GOLD);
		Var missing=SimBook.build_missing(d);
		Var wanted=A();
		foreach(Var item in Iter(missing)){
			if(d.bag[item]+d.hold_[item]>0)return yard;
			if(item==9){
				if(d.bag[0]+d.hold_[0]>=3)return yard;
				wanted.append(0);
			}
			else if(item<3)wanted.append(item);
		}
		Var me=net.view_.me_.p;
		Var id=net.world.at(me);
		if(id<0)return yard;
		Var a=net.world.islands[id];
		Var best=INF;
		Var found=D();
		foreach(Var j in Iter(a.nodes_.size())){
			Var n=a.nodes_[j];
			if(!In(n[0],wanted)||d.looted.get(id*100+j,-1.0)>net.view_.age)continue;
			Var dist=me.distance_squared_to(n[1]);
			if(dist<best){
				best=dist;
				found=target(n[1],SimBook.GOODS[n[0]]+" sammeln","craft",UiInk.GOLD);
			}
		}
		return (T(found.is_empty())?yard:found);
	}

	// Kurzer Hinweis, was als Nächstes beim Bootsbau zu tun ist.
	public static Var build_tip(Var net)
	{
		Var d=net.d;
		Var missing=SimBook.build_missing(d);
		Var at_yard=net.view_.focus.size()>0&&net.view_.focus[0]=="build"&&net.view_.focus[2]==net.who;
		foreach(Var item in Iter(missing)){
			if(d.bag[item]+d.hold_[item]>0)return (T(at_yard)?((Var)("E   Material einbauen")):((Var)("Zum Bauplatz am Steg")));
		}
		if(In(9,missing)&&d.bag[0]+d.hold_[0]>=3)return (T(at_yard)?((Var)("E   Planken sägen und einbauen")):((Var)("Zum Bauplatz am Steg")));
		Var names=A();
		foreach(Var item2 in Iter(missing))names.append(SimBook.GOODS[(item2==9?((Var)0):item2)]);
		return (!T(names.is_empty())?"E   "+names[0]+" sammeln":((Var)("Zum Bauplatz am Steg")));
	}

	// Ziel beim Neubau: die Helling, sobald das Material für die aktuelle Phase dabei ist.
	public static Var order_goal(Var net)
	{
		Var d=net.d;
		Var o=d.get("order",D());
		if(T(o.is_empty())||o.port<0||o.port>=net.world.islands.size())return D();
		Var missing=SimBook.order_missing(d);
		if(T(missing.is_empty()))return D();
		foreach(Var item in Iter(missing)){
			if(d.bag[item]+d.hold_[item]<missing[item])return D();
		}
		Var a=net.world.islands[o.port];
		return target(SimChart.berth(a,o.slot,o.hull_),"Helling · "+SimBook.HULLS[o.hull_],"hammer",UiInk.GOLD,o.port);
	}

	public static Var material_stock(Var net)
	{
		Var q=net.d.quest;
		if(T(q.is_empty())||q.type!=6)return toint(0);
		return toint(net.d.bag[q.item_]+(T(net.info.get("moored",false))?net.d.hold_[q.item_]:((Var)0)));
	}

	public static Var can_deliver(Var net)
	{
		Var q=net.d.quest;
		return tobool(net.view_.port>=0&&!T(q.is_empty())&&(!T(ongoing(q))||q.type==6&&material_stock(net)>=q.amount));
	}

	public static Var mission(Var net)
	{
		Var q=net.d.quest;
		Var v=net.view_;
		Var p=v.me_.p;
		if(!T(ongoing(q)))return marker(net.world,q,p);
		if(q.type==6&&material_stock(net)<q.amount){
			Var id=net.world.at(p);
			if(id>=0){
				Var a=net.world.islands[id];
				Var nearest=INF;
				Var point=D();
				foreach(Var j in Iter(a.nodes_.size())){
					Var n=a.nodes_[j];
					if(n[0]!=q.item_||net.d.looted.get(id*100+j,-1.0)>v.age)continue;
					Var distance=p.distance_squared_to(n[1]);
					if(distance<nearest){
						nearest=distance;
						point=target(n[1],SimBook.GOODS[q.item_]+" sammeln","craft",UiInk.GOLD,id);
					}
				}
				if(!T(point.is_empty()))return point;
			}
		}
		if(In(q.type,A(2,4,5))){
			Var best=INF;
			Var goal=D();
			foreach(Var n2 in Iter(v.mobs.values())){
				Var valid=(q.type==2?((Var)(In(n2.kind,A(1,6)))):(q.type==4?((Var)(In(n2.kind,A(0,4,5)))):((Var)(In(n2.kind,A(3,7))||T(n2.get("boss",false))&&n2.kind==4))));
				if(!T(valid)||n2.life<=0||(q.type==2&&(T(net.world.safe(n2.p))||n2.get("boarded",0)!=0)))continue;
				Var dist=p.distance_squared_to(n2.p);
				if(dist>=best)continue;
				best=dist;
				goal=target(n2.p,SimBook.ENEMIES[n2.kind],SYMBOLS[q.type],UiInk.GOLD,net.world.at(n2.p));
				if(In(n2.kind,A(1,3,6,7)))goal.at_sea=true;
			}
			if(!T(goal.is_empty()))return goal;
			Var @event=v.@event;
			if(!T(@event.is_empty())&&((q.type==2&&@event.kind==1)||(q.type==5&&In(@event.kind,A(2,4))))){
				return target(@event.p,SimBook.EVENTS[@event.kind],"lightning",UiInk.GOLD);
			}
		}
		return marker(net.world,q,p);
	}

	public static Var active(Var app)
	{
		Var net=app.net;
		if(T(net.training)&&net.sea.lesson>=4){
			return target(net.sea.course_.goal,A("Ost","Süd","Schatzinsel","Halse","Ankerplatz")[net.sea.lesson-4],"anchor",UiInk.AQUA,1);
		}
		if(T(net.training))return target(net.sea.training_goal(),(net.sea.lesson==3?((Var)"Ankerkreis"):((Var)"Liegeplatz")),"anchor",UiInk.AQUA,0);
		if(!T(app.pin_.is_empty())&&!T(app.pin_.has("challenge")))return app.pin_;
		foreach(Var rival in Iter(net.view_.mobs.values())){
			if(rival.kind==6&&T(rival.get("boss",false))){
				Var duel=target(rival.p,SimBook.CAPTAINS[rival.rank-1],"combat",UiInk.RED,-1);
				duel.duel_=true;
				return duel;
			}
		}
		if(!T(app.pin_.is_empty()))return app.pin_;
		Var build=build_goal(net);
		if(!T(build.is_empty()))return build;
		Var order=order_goal(net);
		if(!T(order.is_empty()))return order;
		// Nach dem Fund zeigt der Kompass zuerst auf das Boot, dann auf den Hafen.
		Var me=net.view_.me_;
		if(me.deck==0&&net.view_.port<0&&!T(net.d.quest.is_empty())&&!T(ongoing(net.d.quest))&&In(net.who,net.view_.ships)){
			return target(net.view_.ships[net.who].p,"Zum Boot · "+net.d.boat,"sail",UiInk.GOLD);
		}
		Var q=mission(net);
		if(!T(q.is_empty())){
			if(T(ongoing(net.d.quest))&&In(net.d.quest.type,A(2,4,5)))q.hunt=true;
			return q;
		}
		q=tale(net);
		if(!T(q.is_empty()))return q;
		if(net.d.map_>=0)return secret(net);
		return D();
	}

	static int tale_key;
	static Var tale_goal=D();

	// Ziel des laufenden Kapitels. Die Suche über alle Inseln läuft nur, wenn sich Ort oder Kapitel ändern.
	public static Var tale(Var net)
	{
		Var d=net.d;
		Var c=SimTale.now(d);
		if(T(c.is_empty())||T(net.training)||T(building(d)))return D();
		Var v=net.view_;
		Var p=v.me_.p;
		if(c.kind=="track2"&&!T(SimTale.ready(d))){
			Var best=INF;
			Var foe=D();
			foreach(Var n in Iter(v.mobs.values())){
				if(!T(In(n.kind,A(1,6)))||n.life<=0||T(net.world.safe(n.p))||n.get("boarded",0)!=0)continue;
				Var gap=p.distance_squared_to(n.p);
				if(gap>=best)continue;
				best=gap;
				foe=target(n.p,SimBook.ENEMIES[n.kind],"cannon",UiInk.GOLD);
				foe["at_sea"]=true;
				foe["hunt"]=true;
			}
			if(!T(foe.is_empty()))return foe;
		}
		int key=(int)hash(A(net.world.world_seed,d.story_,((p/60.0)).floor(),v.port,floori(v.age/15.0),d.village_,d.captains,d.towns,d.seals.size(),d.bag[19],d.parts,d.bought,quarter(net))).I;
		if(key!=tale_key){
			tale_key=key;
			tale_goal=_tale_goal(net.world,d,c,p,v.port,v.age,quarter(net));
		}
		return tale_goal;
	}

	/// Platz des eigenen Dorfs im Heimathafen.
	public static Var quarter(Var net)=>net.meta_.get(net.who,D()).get("quarter",0);

	static Var _tale_goal(Var world,Var d,Var c,Var p,Var port,Var age,Var home_q)
	{
		Var where=c["where"];
		if(T(SimTale.ready(d))||c.kind=="meet"){
			if(where=="")return D();
			Var home=where=="home"?0:world.nearest_port(p);
			if(port!=home)return _harbour(world,home);
			world.ensure(home);
			return target(SimChart.inn(world.islands[home])["door"],SimBook.inn_name(home),"food",UiInk.GOLD,home);
		}
		string kind=c.kind.Str;
		if(kind=="build"||kind=="village"){
			if(port!=0)return _harbour(world,0);
			world.ensure(0);
			Var a=world.islands[0];
			return kind=="build"?target(SimChart.district_door(a,c["of"],home_q),"Bauplatz · "+SimBook.DISTRICTS[c["of"]],"hammer",UiInk.GOLD,0):target(SimChart.quarter_point(a,home_q),"Heimatdorf","hammer",UiInk.GOLD,0);
		}
		if(kind=="part"||kind=="hull")return port>=0?D():_harbour(world,world.nearest_port(p));
		if(kind=="hands"){
			if(port<0)return _harbour(world,world.nearest_port(p));
			world.ensure(port);
			return target(world.islands[port].stalls[0],"Marktstände","crew",UiInk.GOLD,port);
		}
		if(kind=="captains"||kind=="towns"){
			Var best=-1;
			foreach(Var won in Iter(A(true,false))){
				if(T(won)&&kind!="towns")continue;
				foreach(Var id in Iter(world.ports)){
					if(id==0||T(In(id,d.towns))||T(In(id,d.captains))!=T(won))continue;
					if(best<0||p.distance_squared_to(world.islands[id].p)<p.distance_squared_to(world.islands[best].p))best=id;
				}
				if(best>=0)break;
			}
			if(best<0)return D();
			if(port!=best)return _harbour(world,best);
			return T(In(best,d.captains))?target(SimChart.flag_point(world.islands[best]),"Stadtflagge","flag",UiInk.GOLD,best):D();
		}
		Var near=INF;
		Var found=D();
		foreach(Var a in Iter(world.islands)){
			Var gap=p.distance_squared_to(a.p);
			if(gap>=near)continue;
			switch(kind){
				case "seals":
					if(!T(a["landmark"])||T(In(a.id,d.seals)))continue;
					found=target(a.p,a.name_,"gem",UiInk.GOLD,a.id);
					break;
				case "fragments":
					if(a.kind==0||T(_emptied(d,a,6,age)))continue;
					found=target(a.cache,a.name_,"treasure",UiInk.GOLD,a.id);
					break;
				case "track3":
					if(T(_emptied(d,a,5,age)))continue;
					found=target(a.wreck,"Wrack · "+a.name_,"anchor",UiInk.GOLD,a.id);
					break;
				case "track5":
					if(!T(world.colossus(a.id)))continue;
					found=target(a.p,SimBook.COLOSSUS+" · "+a.name_,"combat",UiInk.GOLD,a.id);
					break;
				case "track2":
					if(!T(In(world.patrol_kind(a.id),A(1,6)))||T(world.safe(world.patrol_point(a.id))))continue;
					found=target(world.patrol_point(a.id),"Korsaren · "+a.name_,"cannon",UiInk.GOLD,a.id);
					break;
				default:return D();
			}
			near=gap;
		}
		return found;
	}

	static Var _harbour(Var world,Var id)=>target(world.dock(id),world.islands[id].name_,"anchor",UiInk.GOLD,id);

	// Erste Fundstelle dieser Art schon geplündert und noch nicht wieder gefüllt?
	static bool _emptied(Var d,Var a,int kind,Var age)
	{
		long i=0;
		foreach(Var n in Iter(a.nodes_)){
			if(n[0]==kind)return d.looted.get(a.id*100+i,-1.0)>age;
			i++;
		}
		return false;
	}

	public static Var seal_ids(Var world)
	{
		Var result=world.landmarks.duplicate();
		result.sort_custom(Lam(_q2=>{Var a=Arg(_q2,0);Var b=Arg(_q2,1);return (Var)(world.islands[a].region_<world.islands[b].region_);}));
		return result;
	}
}
}
