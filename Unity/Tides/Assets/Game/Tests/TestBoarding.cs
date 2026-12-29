#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Enterkampf: Deckmannschaft aufstellen, Matrosen schlagen zu, gezielte Hiebe treffen Matrosen oder Kapitän,</summary>
public sealed class TestBoarding : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var fails=0;
	public Var checks=0;

	public TestBoarding()
	{
		sea=(Var)SimSea.New();
	}
	public static TestBoarding New(){var o=new TestBoarding();o._init();return o;}

	public Var check(Var ok,Var what)=>check(ok,what,((Var)""));
	public Var check(Var ok,Var what,Var detail)
	{
		ok=tobool(ok);
		checks+=1;
		if(T(ok))print("OK   ",what);
		else{
			fails+=1;
			print("FAIL ",what,"  ",detail);
		}
		return default;
	}

	public Var open_water(Var from)
	{
		for(long _r=60,_re=900;_r<_re;_r+=20){
			Var r=_r;
			for(long _j=0,_je=24;_j<_je;_j++){
				Var j=_j;
				Var q=from+Vector2.RIGHT.rotated(TAU*j/24.0)*r;
				if(T(sea.world.safe(q))||sea.world.ground(q)>(-6.0))continue;
				Var clear=true;
				for(long _k=0,_ke=16;_k<_ke;_k++){
					Var k=_k;
					if(sea.world.ground(q+Vector2.RIGHT.rotated(TAU*k/16.0)*120.0)>(-3.0))clear=false;
				}
				if(T(clear))return q;
			}
		}
		return from;
	}

	// Enterer steht vor Matrose i und blickt ihn an.
	public Var face_hand(Var u,Var n,Var i)
	{
		i=toint(i);
		Var spot=SimBook.hand_at(n,i);
		Var away=((SimBook.captain_at(n)-spot)).normalized();
		u.p=spot-away.rotated(0.9)*1.1;
		u.local_=((u.p-n.p)).rotated(-n.yaw);
		u.yaw_input=SimBook.heading(u.p.direction_to(spot));
		u.attack_=0.0;
		u.stamina=100.0;
		return default;
	}

	static void put(Var box,string key,Var value)=>box[key]=value;

	public Var _init()
	{
		Var u=sea.join(1,"raider","Ines",A(2,2,2,2,2,2,1,1));
		Var s=sea.fleet[1];
		sea.finish_build(1);
		s.p=open_water(s.p);
		s.yaw=0.0;
		s.anchor=true;
		sea.board(u,1,true);
		u.safe_until=0.0;
		{Var t1_=u.d;t1_.hp=SimBook.max_hp(u.d);}
		// Korsar mit Rang 2 neben dem Schiff, angeschlagen genug zum Entern.
		Var n=sea._spawn(1,s.p+Vec2(7,0),1,2);
		n.yaw=0.0;
		n.life=roundi(n.max_life*0.5);
		sea.age+=1.0;
		sea.command(1,"grapple");
		check(u.deck==n.id&&n.boarded==1,"Enterhaken und hinüber",((Var)("deck=%d"))%u.deck);
		check(T(n.has("crew"))&&n.crew_.size()==3,"Deckmannschaft nach Rang",((Var)("%d Matrosen"))%n.get("crew",A()).size());
		check(sea.crew_alive(n)==3,"Alle Matrosen kampfbereit");
		// Matrosen schlagen zu, wenn der Enterer in Reichweite steht.
		face_hand(u,n,0);
		Var life=u.life;
		foreach(Var _h in Iter(n.crew_)){
			Var h=_h;
			h.cool=0.0;
		}
		for(long _i=0,_ie=60;_i<_ie;_i++){
			Var i=_i;
			sea._naval_ai(n,u,1.9,1.0/60);
		}
		check(u.life<life,"Matrose trifft den Enterer",((Var)("Leben %d -> %d"))%A(life,u.life));
		u.life=SimBook.vitality(u.d);
		// Gezielter Hieb trifft den anvisierten Matrosen, nicht den Kapitän.
		Var cap_life=n.life;
		Var hp=n.crew_[0].hp;
		face_hand(u,n,0);
		sea.attack(u);
		check(n.crew_[0].hp<hp&&n.life==cap_life,"Hieb trifft den anvisierten Matrosen",((Var)("Matrose %d -> %d, Kapitän %d -> %d"))%A(hp,n.crew_[0].hp,cap_life,n.life));
		// Alle Matrosen niederringen.
		foreach(Var i2 in Iter(n.crew_.size())){
			for(long _k=0,_ke=12;_k<_ke;_k++){
				Var k=_k;
				if(n.crew_[i2].hp<=0)break;
				face_hand(u,n,i2);
				sea.attack(u);
			}
		}
		check(sea.crew_alive(n)==0,"Mannschaft überwältigt");
		// Erst jetzt stellt sich der Kapitän. Er holt sichtbar aus, ein Block öffnet seine Deckung.
		sea._naval_ai(n,u,1.9,1.0/60);
		check(T(n.has("duel"))&&n["duel"]["hp"]==n["duel"]["max"],"Duell beginnt nach der Mannschaft",str(n.get("duel",D())));
		check(NetWire.stance(NetWire.crew_bits(n))==0&&NetWire.local_state(sea,u).mobs[n.id].max_life==n["duel"]["max"],"Anzeige zeigt das Leben des Kapitäns");
		void face()
		{
			u.local_=n["cap"]+Vec2(0,1.6);
			u.p=n.p+u.local_.rotated(n.yaw);
			u.yaw=u.yaw_input=SimBook.heading(u.p.direction_to(SimBook.captain_at(n)));
			u.attack_=0.0;
			u.stamina=100.0;
		}
		// Ein Bild Spielzeit: Der Ablauf zieht die Ausholzeit in think() ab.
		void turn(){n.action_=maxf(0.0,n.action_-1.0/60);sea._naval_ai(n,u,1.9,1.0/60);}
		face();
		put(n["duel"],"mode",0);put(n["duel"],"t",0.0);put(n["duel"],"hp",n["duel"]["max"]);
		turn();
		check(n["duel"]["mode"]==1&&n.action_>0.6,"Kapitän holt aus",str(n["duel"]));
		life=u.life;
		int frames=0;
		while(n["duel"]["mode"]==1&&frames<120){face();turn();frames++;}
		check(u.life<life&&frames>25,"Hieb trifft nach dem Ausholen",((Var)("%d -> %d nach %d Bildern"))%A(life,u.life,frames));
		life=u.life;
		put(n["duel"],"mode",0);put(n["duel"],"t",0.0);put(n["duel"],"hp",n["duel"]["max"]);
		turn();
		u.guard=true;
		while(n["duel"]["mode"]==1){face();turn();}
		u.guard=false;
		check(n["duel"]["mode"]==2&&life-u.life<=4,"Block öffnet die Deckung",((Var)("%d -> %d"))%A(life,u.life));
		Var before=n["duel"]["hp"];
		face();
		sea.attack(u);
		Var full_hit=before-n["duel"]["hp"];
		put(n["duel"],"mode",3);
		before=n["duel"]["hp"];
		face();
		sea.attack(u);
		check(full_hit>30&&before-n["duel"]["hp"]<10&&n["duel"]["mode"]==1,"Parade dämpft den Hieb und er setzt nach",((Var)("%d gegen %d"))%A(full_hit,before-n["duel"]["hp"]));
		// Ein ganzes Duell mit Blocken, wenn er ausholt.
		u.life=SimBook.vitality(u.d);
		put(n["duel"],"mode",0);
		for(int i4=0;i4<60*90&&T(n.has("duel"))&&u.respawn<=0;i4++){
			u.guard=n["duel"]["mode"]==1;
			u.attack_=maxf(0.0,u.attack_-1.0/60);
			Var cool=u.attack_;
			face();
			u.attack_=cool;
			if(!T(u.guard)&&n["duel"]["mode"]!=3)sea.attack(u);
			turn();
			if(T(n.has("duel"))&&sea.deck_edge(n["cap"],n.hull_)>-0.2)check(false,"Kapitän bleibt an Deck",str(n["cap"]));
		}
		u.guard=false;
		check(T(n.get("struck",false))&&n.life>0&&u.respawn<=0,"Duell mit Blocken gewonnen",((Var)("Leben %d"))%u.life);
		Var focus=sea.find_focus(u);
		check(focus.size()==3&&focus[0]=="plunder","Fokus: Kapitulation annehmen",str(focus));
		n.delay_=0.0;
		life=u.life;
		for(long _i3=0,_i3e=120;_i3<_i3e;_i3++){
			Var i3=_i3;
			sea._naval_ai(n,u,1.9,1.0/60);
		}
		check(u.life==life&&n.action_==0.0,"Kapitän ergibt sich und schlägt nicht mehr");
		// Netzformat: lebende Matrosen und gestrichene Flagge.
		Var st=NetWire.local_state(sea,u);
		Var bits=st.mobs[n.id].crew_;
		Var back=(NetWire.unpack(NetWire.pack(st),1).mobs).get(n.id,D());
		check((bits&128)!=0&&(bits&15)==0&&back.get("crew",-1)==bits,"Snapshot trägt die Mannschaft",((Var)("bits=%d zurück=%s"))%A(bits,back.get("crew")));
		// Plündern: Kapitulation bringt eine Extra-Kiste und mehr Gold.
		Var prize=u.d.prize[9];
		Var gold=u.d.gold;
		sea.age+=1.0;
		sea.command(1,"interact");
		check(n.life==0&&u.deck==1,"Kapitulation angenommen, zurück an Bord",((Var)("Leben %d deck %d"))%A(n.life,u.deck));
		check(u.d.prize[9]>=prize+2+n.rank+1+n.rank&&u.d.gold>gold,"Extra-Kiste und Gold für die Kapitulation",((Var)("%d -> %d"))%A(prize,u.d.prize[9]));
		check(!T(n.has("crew"))&&!T(n.get("struck",false)),"Mannschaft nach dem Sieg aufgelöst");
		check(u.d["squad"].size()==1&&sea.escorts.size()==1&&u.d["squad"][0]["hull"]==n.hull_,"Das Schiff gehört dem Sieger",str(u.d["squad"]));
		// Verlassen und wieder entern setzt die Mannschaft nicht zurück.
		sea.mobs.clear();
		Var o=sea._spawn(1,s.p+Vec2(7,0),1,1);
		o.yaw=0.0;
		o.life=roundi(o.max_life*0.5);
		sea.age+=1.0;
		sea.command(1,"grapple");
		{Var t2_=o.crew_[0];t2_.hp=0;}
		sea.leave_deck(u);
		sea.board(u,1);
		sea.board(u,o.id);
		check(u.deck==o.id&&sea.crew_alive(o)==o.crew_.size()-1,"Mannschaft bleibt verwundet",((Var)("%d leben"))%sea.crew_alive(o));
		// Handelsschiff: zwei schwache Matrosen.
		sea.leave_deck(u);
		sea.board(u,1);
		sea.mobs.clear();
		Var trader=sea._spawn(2,s.p+Vec2(7,0),1,3);
		trader.yaw=0.0;
		trader.life=roundi(trader.max_life*0.5);
		sea.age+=1.0;
		sea.command(1,"grapple");
		check(trader.get("crew",A()).size()==2&&trader.crew_[0].max_<24+8*3,"Händler: zwei schwache Matrosen");
		print("BOARDING ",(fails==0?((Var)"PASS"):((Var)"FAIL"))," checks=",checks," fails=",fails);
		quit(fails);
		return default;
	}
}
}
