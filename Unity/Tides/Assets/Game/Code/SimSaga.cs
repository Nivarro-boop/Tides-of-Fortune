#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Ablauf der festen Geschichte (Kapitel in SimTale) und Nutzen der Bauwerke im Heimatdorf.</summary>
public class SimSaga : SimTavern
{
	// So lange bleibt ein erfülltes Kapitel stehen, bevor es sich abschließt.
	public const double PAUSE=1.6;

	public SimSaga()
	{
	}
	public static new SimSaga New()=>new SimSaga();

	// Ereignisse vom Typ des laufenden Kapitels zählen mit.
	public override Var track(Var u,Var kind,Var dst)
	{
		kind=toint(kind);dst=toint(dst);
		base.track(u,kind,dst);
		Var c=SimTale.now(u.d);
		if(!T(c.is_empty())&&c.kind==((Var)("track%d"))%kind)count(u,c);
		return default;
	}

	public override Var visit(Var u,Var what)
	{
		Var c=SimTale.now(u.d);
		if(!T(c.is_empty())&&c.kind=="meet"&&what=="inn"&&u.room==0)count(u,c);
		return default;
	}

	void count(Var u,Var c)
	{
		Var st=u.d.story_;
		if(st.count_>=c.need)return;
		st.count_+=1;
		mark(u);
	}

	/// Einmal je Sekunde und Spieler: Kapitel prüfen, Crew arbeiten lassen.
	public Var saga_step(Var u)
	{
		if(T(practice)||u.respawn>0)return default;
		_patch(u);
		if(!T(SimTale.ready(u.d))){
			u["saga_at"]=0.0;
			return default;
		}
		Var c=SimTale.now(u.d);
		Var where=c["where"];
		if(where==""){
			if(age-u.last_hit<5.0)return default;
		}
		else if(!T(inside(u))||(where=="home"&&u.room!=0)){
			u["saga_at"]=0.0;
			if(!T(u.d.story_["told"])){
				{Var t=u.d.story_;t["told"]=true;}
				mark(u);
				note(u.id,"Kapitel erfüllt · "+(where=="home"?"Corvin wartet in der Goldenen Möwe":"Erzähl davon in einem Gasthaus"),"award");
			}
			return default;
		}
		if(u.get("saga_at",0.0)==0.0){
			u["saga_at"]=age+PAUSE;
			return default;
		}
		if(age>=u["saga_at"])_finish(u,c);
		return default;
	}

	// Das Crewhaus: Auf See flickt die Crew den Rumpf bis auf vier Fünftel.
	void _patch(Var u)
	{
		Var level=SimBook.built(u.d,4);
		if(level==0||tick%240>=60||T(unfinished(u.id))||!In(u.id,fleet))return;
		Var limit=toint(SimBook.max_hp(u.d)*0.8);
		if(u.d.hp>=limit||age-fleet[u.id].last_hit<12.0)return;
		{Var d=u.d;d.hp=mini(limit,u.d.hp+3*level);}
		mark(u);
	}

	/// Knopf im Gasthaus: erfülltes Kapitel sofort abschließen.
	public Var story(Var u,Var step)
	{
		Var port=near_inn(u);
		if(port<0)return note(u.id,"Die Geschichte geht im Gasthaus weiter.");
		Var c=SimTale.now(u.d);
		if(T(c.is_empty()))return default;
		if(c["where"]=="home"&&port!=0)return note(u.id,"Corvin wartet in der Goldenen Möwe in Sonnenkai.");
		if(c.kind=="meet")count(u,c);
		if(!T(SimTale.ready(u.d)))return note(u.id,"Noch nicht erfüllt · "+c.goal);
		_finish(u,c);
		return default;
	}

	void _finish(Var u,Var c)
	{
		Var d=u.d;
		u["saga_at"]=0.0;
		if(c.kind=="fragments")put(u,19,-c.need);
		Var number=d.story_.chapter+1;
		SimTale.advance(d);
		reward(u,c.gold,c.xp,((Var)("Kapitel %d geschafft · %s"))%A(number,c.title_));
		Var part=c["gift"];
		if(part>=0)_gift(u,part);
		effect("level",u.p,u.y);
		if(c["id"]=="compass"){
			put(u,13,1);
			foreach(Var k in Iter(4))if(d.parts[k]<5)_gift(u,k);
			note(u.id,"Der Sternenkompass ist wieder ganz · Sternensäbel im Rucksack","award");
			announce(d.name_+" hat den Sternenkompass zusammengesetzt!");
		}
		mark(u);
	}

	// Geschenk der Geschichte: ein Bootsteil steigt um eine Stufe. Ist es schon fertig ausgebaut, gibt es Gold.
	void _gift(Var u,Var part)
	{
		Var d=u.d;
		if(d.parts[part]>=5){
			d.gold+=200;
			note(u.id,"Corvin legt 200 Gold drauf","loot");
			return;
		}
		Var before=SimBook.max_hp(d);
		{Var t=d.parts;t[part]+=1;}
		d.hp+=SimBook.max_hp(d)-before;
		_award(u,4);
		note(u.id,((Var)("Geschenk · %s jetzt Stufe %d"))%A(SimBook.PARTS[part],d.parts[part]),"award");
	}

	/// Planken und Proviant abholen. Ohne Nummer aus beiden Häusern.
	public Var harvest(Var u,Var index)
	{
		index=toint(index);
		if(world.port_at(u.p)!=0||T(practice))return default;
		Var d=u.d;
		if(!T(d.has("yields")))d["yields"]=D();
		Var found=A();
		foreach(Var i in Iter(SimBook.YIELDS.keys())){
			if(index>=0&&i!=index)continue;
			Var n=SimBook.stock(d,i,age);
			if(n<=0)continue;
			{Var t=d["yields"];t[i]=age-(n>=SimBook.YIELD_STORE*SimBook.built(d,i)?0.0:fposmod(age-d["yields"].get(i,age),SimBook.YIELD_TIME));}
			put(u,SimBook.YIELDS[i],n);
			found.append(((Var)("%d %s"))%A(n,SimBook.GOODS[SimBook.YIELDS[i]]));
		}
		if(T(found.is_empty()))return note(u.id,"Hier liegt noch nichts bereit.");
		note(u.id,((Var)(" und ")).join(found)+" abgeholt","loot");
		effect("wood",u.p,u.y+0.6);
		mark(u);
		return default;
	}

	// Bauplätze im Heimatdorf: abholen, bauen oder ausbauen.
	public override Var find_focus(Var u)
	{
		Var focus=base.find_focus(u);
		if(T(practice)||u.deck!=0||u.respawn>0||!(T(focus.is_empty())||In(focus[0],A("talk","node")))||T(inside(u))||world.at(u.p)!=0)return focus;
		Var a=world.islands[0];
		foreach(Var i in Iter(SimBook.DISTRICTS.size())){
			Var gap=u.p.distance_to(SimChart.district_door(a,i,u.get("quarter",0)));
			if(gap>1.9)continue;
			Var n=SimBook.stock(u.d,i,age);
			if(n>0)return A("harvest",((Var)("%d %s abholen"))%A(n,SimBook.GOODS[SimBook.YIELDS[i]]),i);
			// Wer direkt vor der Tür steht, meint das Haus und nicht die Leute daneben.
			if(!T(focus.is_empty())&&gap>0.9)return focus;
			Var level=SimBook.built(u.d,i);
			if(level>=SimBook.GRADES)return focus;
			if(!T(SimBook.unlocked(u.d,i)))return focus;
			return A("town",SimBook.DISTRICTS[i]+(level==0?" bauen":" ausbauen"),i);
		}
		return focus;
	}
}
}
