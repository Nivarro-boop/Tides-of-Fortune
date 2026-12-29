#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Kapitänsduell an Deck: Der gegnerische Kapitän umkreist seinen Gegner, holt sichtbar aus, pariert und lässt nach einem geblockten oder verfehlten Hieb die Deckung fallen.</summary>
public partial class SimBattle
{
	// Haltung des Kapitäns, so auch im Netzformat.
	public const int LURK=0,WIND=1,OPEN=2,PARRY=3;
	public const double DUEL_REACH=2.7,DUEL_STRIKE=0.28;
	// Schiffe, die im Geschwader eines Spielers mitsegeln (siehe SimSquad).
	public Var escorts=D();

	public static double Windup(Var n)=>n.rank>=4?0.74:0.86;

	public virtual Var forfeit(Var u,Var n)=>default;
	public virtual Var capture(Var n,Var u)=>false;
	public virtual Var hurt_escort(Var e,Var damage)=>default;

	public Var duel_begin(Var n,Var who)
	{
		double force=(110+40*n.rank.R)*(n.kind==2?0.7:n.kind==6?1.35:1.0);
		int hp=(int)System.Math.Round(force);
		n["duel"]=D("hp",hp,"max",hp,"mode",LURK,"t",1.4,"side",rng.randf()<0.5?-1.0:1.0);
		n["cap"]=SimBook.CAPTAIN_SPOT;
		n.action_=0.0;
		n.lock_=0;
		foreach(Var p in Iter(players.values()))if(p.deck==n.id)note(p.id,"Kapitänsduell! Der Sieger bekommt beide Schiffe · Q blockt · C weicht aus · G Rückzug","award");
		return default;
	}

	// Wer das Deck verlässt, beendet das Duell. Der Kapitän erholt sich.
	void _duel_over(Var n)
	{
		n.erase("duel");
		n.erase("cap");
	}

	void _duel_step(Var n,Var who,double dt)
	{
		Var duel=n["duel"];
		int mode=(int)duel["mode"].I;
		double t=duel["t"].R-dt;
		Var at=n["cap"],foe=who.local_;
		Var way=foe-at;
		double gap=way.length().R;
		way=gap>0.05?way/gap:Vec2(0,1);
		// Schritte: heran, zurück und seitlich um den Gegner herum.
		double ahead=0,aside=0;
		if(mode==LURK){
			ahead=gap>2.1?2.3:gap<1.35?-1.5:0;
			aside=0.75*duel["side"].R;
		}
		else if(mode==WIND)ahead=gap>1.6?1.9:0;
		else if(mode==OPEN)ahead=gap<2.4?-0.5:0;
		Var next=_footing(n,at+(way*ahead+way.orthogonal()*aside)*dt);
		if(mode==LURK&&next.distance_to(at)<0.2*dt)duel["side"]=-duel["side"].R;
		n["cap"]=next;
		if(mode==WIND){
			if(n.action_<=DUEL_STRIKE){
				bool near=gap<DUEL_REACH;
				bool blocked=near&&T(who.guard)&&who.stamina>=8&&SimBook.fwd(who.yaw).dot(who.p.direction_to(SimBook.captain_at(n)))>0.1;
				bool dodged=!near||who.dash>0;
				if(near&&!dodged)hit_sailor(who,11+3*n.rank,SimBook.captain_at(n),n.id);
				if(!n.has("duel").Ok)return;
				mode=blocked||dodged?OPEN:LURK;
				t=mode==OPEN?1.3:rng.randf_range(0.7,1.15).R;
			}
		}
		else if(t<=0){
			if(mode!=LURK){mode=LURK;t=0.55;}
			else if(gap<DUEL_REACH+0.3){
				if(duel["hp"].R<duel["max"].R*0.7&&rng.randf()<0.3){mode=PARRY;t=0.95;}
				else _wind(n,ref mode);
			}
		}
		duel["mode"]=mode;
		duel["t"]=t;
	}

	void _wind(Var n,ref int mode)
	{
		mode=WIND;
		n.action_=Windup(n);
	}

	// Fester Stand an Deck: auf dem Rumpf, weg von Masten und Ruder.
	Var _footing(Var n,Var spot)
	{
		double length=SimBook.LENGTH[n.hull_].R,half=SimBook.WIDTH[n.hull_].R*0.34;
		double x=System.Math.Clamp(spot.x.R,-half,half),y=System.Math.Clamp(spot.y.R,-length*0.2,length*0.2);
		double mast=n.hull_<=0?-0.09:n.hull_==1?-0.078:n.hull_==2?0.103:n.hull_==3?0.092:0.0;
		double dx=x,dy=y-mast*length,off=System.Math.Sqrt(dx*dx+dy*dy);
		if(off<0.6){
			if(off<0.01){dx=1;dy=0;off=1;}
			x=dx/off*0.6;
			y=mast*length+dy/off*0.6;
		}
		return Vec2(x,y);
	}

	// Hieb gegen den Kapitän. Ohne Deckung trifft er voll, in Parade prallt er ab und der Kapitän setzt nach.
	void _duel_hit(Var n,Var u,int hit)
	{
		Var duel=n["duel"];
		int mode=(int)duel["mode"].I;
		Var spot=SimBook.captain_at(n);
		double part=mode==OPEN?1.5:mode==PARRY?0.15:mode==WIND?0.8:0.6;
		int damage=System.Math.Max(1,(int)System.Math.Round(hit*part));
		duel["hp"]=System.Math.Max(0,duel["hp"].I-damage);
		n.hit=0.22;
		n.fight=age;
		effect(mode==PARRY?"block":"strike",spot,SimBook.DECK+1.1,damage);
		if(duel["hp"].I<=0){
			surrender(n);
			return;
		}
		if(mode==PARRY){
			_wind(n,ref mode);
			duel["mode"]=mode;
		}
	}

	// Der Kapitän gibt auf und bleibt dort knien, wo er unterlag.
	public Var surrender(Var n)
	{
		n.erase("duel");
		n.struck=true;
		n.action_=0.0;
		effect("treasure",SimBook.captain_at(n),SimBook.DECK+1.6);
		foreach(Var p in Iter(players.values()))if(p.deck==n.id)note(p.id,"Duell gewonnen! E   Beide Schiffe gehören dir","award");
		return default;
	}

	// Wer im Duell fällt, verliert sein eigenes Schiff an den Sieger. Übernimmt jemand aus der Crew den Kampf, geht er weiter.
	void _duel_fallen(Var u,Var n)
	{
		if(T(n.is_empty())||!T(n.has("duel"))||n.life<=0)return;
		foreach(Var p in Iter(players.values()))if(p.id!=u.id&&p.deck==n.id&&p.respawn<=0)return;
		_duel_over(n);
		forfeit(u,n);
	}
}
}
