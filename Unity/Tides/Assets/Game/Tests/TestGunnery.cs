#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Bemannte Geschütze: Bemannen, Breitseite je Seite, Nachladen, Schwenkbereich, Weite über die Rohrerhöhung,</summary>
public sealed class TestGunnery : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var sea;
	public Var fails=0;
	public Var checks=0;

	public TestGunnery()
	{
		sea=(Var)SimSea.New();
	}
	public static TestGunnery New(){var o=new TestGunnery();o._init();return o;}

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

	public Var tick()=>tick(((Var)1));
	public Var tick(Var n)
	{
		n=toint(n);
		foreach(Var i in Iter(n)){
			sea.update(1.0/60);
			sea.pulses.clear();
			sea.notices.clear();
		}
		return default;
	}

	// Landepunkte aller Kugeln eines Spielers (Flugbahn bis zum Ende der Flugzeit).
	public Var landings(Var owner)
	{
		owner=toint(owner);
		Var @out=A();
		foreach(Var ball in Iter(sea.rounds)){
			if(ball.owner_==owner)@out.append(ball.p+ball.v*ball.ttl);
		}
		return @out;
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
					Var e=q+Vector2.RIGHT.rotated(TAU*k/16.0)*120.0;
					if(sea.world.ground(e)>(-3.0))clear=false;
				}
				if(T(clear))return q;
			}
		}
		return from;
	}

	public Var _init()
	{
		Var u=sea.join(1,"gunner","Ada",A(2,2,2,2,2,2,1,1));
		Var w=sea.join(2,"mate","Bo",A(1,1,1,1,1,1,0,0));
		Var s=sea.fleet[1];
		sea.finish_build(1);
		{Var t1_=u.d;t1_.hull_=2;}
		Var hull=2;
		Var stations=SimBook.gun_stations(hull);
		Var per_side=stations.size()/2;
		check(per_side==SimBook.GUNS[hull],"Geschütze je Seite",((Var)("%d"))%per_side);
		s.p=open_water(s.p);
		s.yaw=0.0;
		s.anchor=true;
		s.sail_=0;
		sea.board(u,1,true);
		sea.board(w,1,true);
		check(u.deck==1&&!T(sea.world.safe(s.p)),"Offenes Wasser an Bord",((Var)("deck=%d p=%s"))%A(u.deck,s.p));
		sea.release(u);
		// Ohne Geschütz feuert nichts, auch nicht am Ruder.
		sea.take_helm(u);
		sea.attack(u);
		check(T(sea.rounds.is_empty())&&T(u.helm_),"Am Ruder keine Salve");
		// Zum Backbord-Geschütz 1 gehen: Fokus zeigt das Geschütz, E bemannt es und gibt das Ruder frei.
		sea.release(u);
		u.local_=SimBook.gunner_spot(hull,0)+Vec2(0.3,0.2);
		Var focus=sea.find_focus(u);
		check(focus.size()==3&&focus[0]=="gun"&&focus[2]==1,"Fokus am Geschütz",str(focus));
		sea.command(1,"interact");
		check(u.gun==1&&!T(u.helm_)&&u.local_.distance_to(SimBook.gunner_spot(hull,0))<0.01,"Geschütz bemannt",((Var)("gun=%d local=%s"))%A(u.gun,u.local_));
		check(sea.find_focus(u)[0]=="gun"&&sea.find_focus(u)[2]==0,"Fokus: Geschütz verlassen");
		// Mitten an Deck ist kein Geschütz im Fokus, das Ruder bleibt erreichbar.
		w.local_=Vec2(0.0,0.0);
		check(T(sea.find_focus(w).is_empty())||sea.find_focus(w)[0]!="gun","Mitte des Decks: kein Geschütz",str(sea.find_focus(w)));
		// Besetztes Geschütz kann ein Zweiter nicht bemannen.
		w.local_=SimBook.gunner_spot(hull,0);
		sea.man_gun(w,1);
		check(w.gun==0,"Besetztes Geschütz bleibt beim Ersten");
		// Breitseite nach Backbord: Bug nach Norden, Backbord ist Westen.
		u.yaw_input=-PI/2;
		u.elev=0.5;
		u.shot_=0.0;
		sea.fire(u);
		Var shots=landings(1);
		check(shots.size()==per_side,"Eine Kugel je Rohr der Seite",((Var)("%d Kugeln"))%shots.size());
		check(s.reload[0]>0.0&&s.reload[1]==0.0,"Nur Backbord lädt nach",str(s.reload));
		Var spread=0.0;
		foreach(Var a in Iter(shots)){
			foreach(Var b in Iter(shots))spread=maxf(spread,a.distance_to(b));
		}
		check(spread<2.0,"Kugeln laufen auf einen Punkt zusammen",((Var)("Streuung %.2f m"))%spread);
		Var muzzle=SimBook.gun_muzzle(hull,0,s.p,s.yaw);
		Var expected=SimBook.BALL_SPEED*SimBook.gun_time(0.5);
		Var reach=(!T(shots.is_empty())?muzzle.distance_to(shots[0]):((Var)0.0));
		check(absf(reach-expected)<3.0,"Weite folgt der Rohrerhöhung",((Var)("%.1f m statt %.1f m"))%A(reach,expected));
		check(!T(shots.is_empty())&&shots[0].x<s.p.x-20.0,"Schuss geht nach Backbord",str(shots));
		Var count=sea.rounds.size();
		u.shot_=0.0;
		sea.fire(u);
		check(sea.rounds.size()==count,"Während des Nachladens keine zweite Salve");
		sea.rounds.clear();
		// Schwenkbereich: Ziel nach vorn wird auf querab ± GUN_ARC begrenzt.
		Var aim=SimBook.gun_aim(s.yaw,-1,0.0);
		check(absf(angle_difference(aim,-PI/2+SimBook.GUN_ARC))<0.001,"Schwenkbereich begrenzt",((Var)("%.3f"))%aim);
		// Kleinste und größte Weite.
		s.reload=A(0.0,0.0);
		u.shot_=0.0;
		u.yaw_input=-PI/2;
		u.elev=0.0;
		sea.fire(u);
		Var near=(!T(landings(1).is_empty())?muzzle.distance_to(landings(1)[0]):((Var)0.0));
		sea.rounds.clear();
		s.reload=A(0.0,0.0);
		u.shot_=0.0;
		u.elev=1.0;
		sea.fire(u);
		Var far=(!T(landings(1).is_empty())?muzzle.distance_to(landings(1)[0]):((Var)0.0));
		sea.rounds.clear();
		check(near>20.0&&near<32.0&&far>100.0&&far<120.0,"Weite von nah bis fern",((Var)("%.1f m bis %.1f m"))%A(near,far));
		// Zielhilfe: Ein Korsar querab, das Rohr zeigt etwas daneben. Die Kugeln treffen trotzdem und richten Schaden an.
		s.reload=A(0.0,0.0);
		u.shot_=0.0;
		u.elev=0.1;
		Var foe=sea._spawn(1,s.p+Vec2(-44,3),1,1);
		foe.delay_=99.0;
		foe.speed=0.0;
		Var start=foe.life;
		u.yaw_input=-PI/2+0.08;
		tick(1);
		sea.fire(u);
		Var @lock=SimBook.gun_lock(sea.world,sea.mobs,s.p,s.yaw,-1,SimBook.gun_aim(s.yaw,-1,u.yaw_input));
		check(@lock!=Vector2.INF,"Zielhilfe greift nahe am Visier");
		for(long _i=0,_ie=200;_i<_ie;_i++){
			Var i=_i;
			foe.p=s.p+Vec2(-44,3);
			sea.shots(1.0/60);
		}
		check(foe.life<start,"Salve trifft den Korsaren",((Var)("Leben %d von %d"))%A(foe.life,start));
		sea.mobs.clear();
		sea.rounds.clear();
		// Steuerbord lädt unabhängig.
		s.reload=A(1.0,0.0);
		u.shot_=0.0;
		sea.leave_gun(u);
		u.local_=SimBook.gunner_spot(hull,per_side);
		sea.man_gun(u,per_side+1);
		u.yaw_input=PI/2;
		sea.fire(u);
		check(!T(landings(1).is_empty())&&landings(1)[0].x>s.p.x+20.0&&s.reload[1]>0.0,"Steuerbord feuert, während Backbord lädt",str(s.reload));
		sea.rounds.clear();
		// Laufen verlässt das Geschütz.
		sea.set_input(1,Vec2(0,-1),0.0,0);
		tick(2);
		check(u.gun==0,"Laufen verlässt das Geschütz");
		sea.set_input(1,Vector2.ZERO,0.0,0);
		tick(1);
		// Ans Ruder gehen gibt das Geschütz frei.
		sea.man_gun(u,1);
		sea.take_helm(u);
		check(T(u.helm_)&&u.gun==0,"Ruder übernehmen gibt das Geschütz frei");
		sea.release(u);
		// Rohrerhöhung kommt über das Netz.
		Var pkt=NetWire.controls(Vector2.ZERO,0.3,SimSea.ATTACK,5,false,0.75);
		check(absf(NetWire.pitch_of(pkt)-0.75)<0.01&&(pkt[10]&1)==0,"Rohrerhöhung im Eingabepaket",((Var)("%.3f"))%NetWire.pitch_of(pkt));
		check(NetWire.pitch_of(NetWire.controls(Vector2.ZERO,0.3,0,5,true))<0.0&&NetWire.controls(Vector2.ZERO,0.3,0,5,true)[10]==1,"Ohne Erhöhung bleibt das Blick-Flag allein");
		sea.man_gun(u,(per_side>1?((Var)2):((Var)1)));
		sea.set_input(1,Vector2.ZERO,-PI/2,0,false,0.3);
		tick(1);
		check(absf(u.elev-0.3)<0.001,"Server übernimmt die Rohrerhöhung",((Var)("%.3f"))%u.elev);
		s.reload=A(1.2,0.4);
		Var state=NetWire.unpack(NetWire.pack(NetWire.local_state(sea,u)),1);
		Var me=state.me_;
		Var ship=state.ships.get(1,D());
		check(me.get("gun",0)==u.gun&&absf(me.get("elev",0.0)-0.3)<0.01,"Snapshot: Geschütz und Erhöhung",((Var)("%s %s"))%A(me.get("gun"),me.get("elev")));
		check(!T(ship.is_empty())&&absf(ship.reload[0]-1.2)<0.11&&absf(ship.reload[1]-0.4)<0.11,"Snapshot: Nachladen je Seite",str(ship.get("reload")));
		// Sicherer Hafen: Geschütze schweigen.
		s.reload=A(0.0,0.0);
		u.shot_=0.0;
		s.p=sea.world.dock(0)+Vec2(0,20);
		sea.fire(u);
		check(sea.rounds.is_empty(),"Im Hafen schweigen die Geschütze");
		// Von Bord gehen gibt das Geschütz frei.
		sea.leave_deck(u);
		check(u.gun==0,"Von Bord: Geschütz frei");
		print("GUNNERY ",(fails==0?((Var)"PASS"):((Var)"FAIL"))," checks=",checks," fails=",fails);
		quit(fails);
		return default;
	}
}
}
