#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Abnahmetests Schiff gegen Schiff, Schwimmer an NPC-Rümpfen und Blickrichtung in der Ego-Perspektive. Start: python Unity/Tools/Test.py collision   · Exit-Code = Anzahl Fehlschläge.</summary>
public sealed class TestCollision : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,4,0,0,1,0,2);
	public const double DT=1.0/60;
	public Var fails=0;
	public Var count=0;
	public Var spot;

	public TestCollision()
	{
		spot=Vector2.ZERO;
	}
	public static TestCollision New(){var o=new TestCollision();o._init();return o;}

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		count+=1;
		print((T(ok)?((Var)("PASS  ")):((Var)("FAIL  ")))+name+"   "+str(info));
		if(!T(ok))fails+=1;
		return default;
	}

	public Var _init()
	{
		Var t0=Time.get_ticks_msec();
		head_on();
		t_bone();
		gentle();
		mass_ratio();
		ram_npc();
		no_pvp();
		harbor();
		full_loop();
		swimmer_npc();
		look();
		cost();
		print(((Var)("COLLISION %s  %d/%d Prüfungen  %.1f s"))%A((fails==0?((Var)"PASS"):((Var)"FAIL")),count-fails,count,(Time.get_ticks_msec()-t0)/1000.0));
		quit(fails);
		return default;
	}

	// Meer mit n Spielern, jeder mit fertigem Schiff der Größe hull, ohne Anker, ohne Segel.
	public Var ocean(Var n)=>ocean(n,((Var)3));
	public Var ocean(Var n,Var hull)
	{
		n=toint(n);hull=toint(hull);
		Var sea=(Var)SimSea.New(1877);
		foreach(Var i in Iter(n)){
			Var u=sea.join(i+1,((Var)("qa-ram-%d"))%(i+1),"Mara",LOOK);
			{Var t1_=u.d;t1_.build_=SimBook.BUILT;}
			{Var t2_=u.d;t2_.hull_=hull;}
			u.respawn=0;
			Var s=sea.fleet[i+1];
			s.body=(Var)SimSailing.New(hull);
			s.anchor=false;
			s.line_=false;
			s.sail_=0;
			s.body.set_area(0);
		}
		if(spot==Vector2.ZERO)spot=_open_spot(sea);
		return sea;
	}

	// Offene See ohne Schutzzone, tief genug, weit weg von Land.
	public Var _open_spot(Var sea)
	{
		Var island=sea.world.islands[1];
		for(long _r=220,_re=900;_r<_re;_r+=20){
			Var r=_r;
			for(long _j=0,_je=16;_j<_je;_j++){
				Var j=_j;
				Var p=island.p+Vector2.UP.rotated(TAU*j/16.0)*(island.r1+r);
				Var clear=true;
				for(long _k=0,_ke=12;_k<_ke;_k++){
					Var k=_k;
					Var q=p+Vector2.UP.rotated(TAU*k/12.0)*45.0;
					if(sea.world.at(q)!=(-1)||T(sea.world.safe(q))||sea.world.floor_y(q)>(-4.0))clear=false;
				}
				if(T(clear)&&sea.world.at(p)==(-1)&&!T(sea.world.safe(p)))return p;
			}
		}
		return island.p+Vec2(0,island.r1+400);
	}

	public Var place(Var sea,Var id,Var p,Var yaw,Var speed)
	{
		id=toint(id);yaw=tofloat(yaw);speed=tofloat(speed);
		Var s=sea.fleet[id];
		s.p=p;
		s.yaw=yaw;
		{Var t3_=s.body;t3_.vel=SimBook.fwd(yaw)*speed;}
		{Var t4_=s.body;t4_.omega=0.0;}
		return default;
	}

	// Nur Segelschritt und Kontakte, ohne KI und Begegnungen.
	public Var step(Var sea,Var frames)=>step(sea,frames,callable());
	public Var step(Var sea,Var frames,Var every)
	{
		frames=toint(frames);
		foreach(Var i in Iter(frames)){
			sea.age+=DT;
			foreach(Var s in Iter(sea.fleet.values())){
				if(T(s.has("body"))&&!T(sea.unfinished(s.id)))sea.steer(s,DT);
			}
			sea.ship_contacts(DT);
			if(T(every.is_valid()))every.call(i);
		}
		return default;
	}

	// Größte Eindringtiefe zweier Rümpfe (Umrisspunkte im jeweils anderen Rumpf).
	public Var overlap(Var sea,Var a,Var ka,Var b,Var kb)
	{
		ka=toint(ka);kb=toint(kb);
		Var worst=0.0;
		foreach(Var pair in Iter(A(A(a,ka,b,kb),A(b,kb,a,ka)))){
			foreach(Var q in Iter(sea._outline(pair[1]))){
				Var w=pair[0].p+q.rotated(pair[0].yaw);
				worst=maxf(worst,-sea.deck_edge(((w-pair[2].p)).rotated(-(pair[2].yaw)),pair[3]));
			}
		}
		return tofloat(worst);
	}

	public Var momentum(Var ships)
	{
		Var m=Vector2.ZERO;
		foreach(Var s in Iter(ships))m+=s.body.vel*s.body.mass;
		return m;
	}

	// Drehimpuls um den Ursprung; at = Positionen (die Lagekorrektur verschiebt Rümpfe ohne Impuls).
	public Var spin(Var ships,Var at)
	{
		Var l=0.0;
		foreach(Var k in Iter(ships.size())){
			Var s=ships[k];
			l+=s.body.inertia.z*s.body.omega+s.body.mass*(at[k].x*s.body.vel.y-at[k].y*s.body.vel.x);
		}
		return tofloat(l);
	}

	public Var scale(Var ships)
	{
		Var m=0.0;
		foreach(Var s in Iter(ships))m+=s.body.mass*s.body.vel.length()+s.body.inertia.z*absf(s.body.omega);
		return tofloat(m);
	}

	public Var energy(Var ships)
	{
		Var e=0.0;
		foreach(Var s in Iter(ships))e+=0.5*s.body.mass*s.body.vel.length_squared()+0.5*s.body.inertia.z*s.body.omega*s.body.omega;
		return tofloat(e);
	}

	public Var head_on()
	{
		Var sea=ocean(2);
		sea.pvp=false;
		Var a=sea.fleet[1];
		Var b=sea.fleet[2];
		Var gap=SimBook.LENGTH[3]*0.5+1.0;
		Var hp0=(sea.players[1].d).hp;
		place(sea,1,spot-Vec2(gap,0),PI/2,3.0);
		place(sea,2,spot+Vec2(gap,0),-PI/2,3.0);
		Var deepest=0.0;
		Var conserved=true;
		Var lost=true;
		Var touched=false;
		for(long _i=0,_ie=240;_i<_ie;_i++){
			Var i=_i;
			sea.age+=DT;
			sea.steer(a,DT);
			sea.steer(b,DT);
			Var at=A(a.p,b.p);
			Var m0=momentum(A(a,b));
			Var l0=spin(A(a,b),at);
			Var e0=energy(A(a,b));
			Var tol=1e-5*scale(A(a,b))*(1.0+spot.length()*0.01);
			sea.ship_contacts(DT);
			Var m1=momentum(A(a,b));
			if(m1.distance_to(m0)>tol||absf(spin(A(a,b),at)-l0)>tol*100.0)conserved=false;
			if(energy(A(a,b))>e0*(1+1e-9)+1e-9)lost=false;
			if(m1!=m0||a.body.vel.x<2.0)touched=true;
			deepest=maxf(deepest,overlap(sea,a,3,b,3));
		}
		Var closing=b.body.vel.x-a.body.vel.x;
		check("Frontalstoß: Rümpfe dringen kaum ein",T(touched)&&deepest<0.45,((Var)("größte Eindringtiefe %.2f m"))%deepest);
		check("Frontalstoß: Impuls und Drehimpuls bleiben beim Stoß erhalten",conserved,"Kontakt ändert Σ m·v nicht");
		check("Frontalstoß: keine Energie aus dem Stoß",lost,"kinetische Energie fällt bei jedem Kontakt");
		check("Frontalstoß: Schiffe prallen voneinander ab",closing>0.2&&a.body.vel.x<0.5&&b.body.vel.x>(-0.5),((Var)("Trennungsgeschwindigkeit %.2f m/s (Annäherung 6 m/s)"))%closing);
		check("Frontalstoß ohne PvP: kein Schaden zwischen Spielern",(sea.players[1].d).hp==hp0,((Var)("hp %d → %d"))%A(hp0,(sea.players[1].d).hp));
		return default;
	}

	public Var t_bone()
	{
		Var sea=ocean(2);
		Var a=sea.fleet[1];
		Var b=sea.fleet[2];
		// B liegt quer (Bug nach Ost) südlich, A läuft mit 3 m/s von Nord auf die Mitte der Bordwand.
		place(sea,2,spot,PI/2,0.0);
		place(sea,1,spot-Vec2(0,SimBook.LENGTH[3]*0.5+SimBook.WIDTH[3]*0.5+0.6),PI,3.0);
		Var worst=A(0.0);
		step(sea,180,Lam(_q4=>{Var i=Arg(_q4,0);worst[0]=maxf(worst[0],overlap(sea,a,3,b,3));return default;}));
		Var deepest=worst[0];
		Var pushed=b.p.y-spot.y;
		check("Bug in Bordwand: getroffenes Schiff wird seitlich versetzt",pushed>0.3&&b.body.vel.y>(-0.05),((Var)("Versatz %.2f m nach Süd, v=%s"))%A(pushed,b.body.vel));
		check("Bug in Bordwand: Rammer verliert Fahrt",a.body.vel.dot(SimBook.fwd(a.yaw))<1.5,((Var)("Fahrt voraus %.2f m/s"))%a.body.vel.dot(SimBook.fwd(a.yaw)));
		check("Bug in Bordwand: Eindringtiefe klein",deepest<0.45,((Var)("%.2f m"))%deepest);
		return default;
	}

	public Var gentle()
	{
		Var sea=ocean(2);
		Var a=sea.fleet[1];
		Var b=sea.fleet[2];
		Var beam=SimBook.WIDTH[3]*0.49;
		place(sea,1,spot-Vec2(beam+0.15,0),0.0,0.0);
		place(sea,2,spot+Vec2(beam+0.15,0),0.0,0.0);
		{Var t5_=a.body;t5_.vel=Vec2(0.3,0);}
		Var worst=A(0.0,0.0);
		Var hp=(sea.players[1].d).hp+(sea.players[2].d).hp;
		step(sea,600,Lam(_q6=>{Var i=Arg(_q6,0);
			worst[0]=maxf(worst[0],maxf(a.body.vel.length(),b.body.vel.length()));
			worst[1]=maxf(worst[1],overlap(sea,a,3,b,3));
			return default;}));
		Var fastest=worst[0];
		Var deepest=worst[1];
		check("Sanfte Berührung längsseits: kein Aufschaukeln",fastest<0.45&&deepest<0.2&&sea.contact_count>0,((Var)("höchste Fahrt %.2f m/s, Eindringtiefe %.2f m"))%A(fastest,deepest));
		check("Sanfte Berührung: kein Schaden",(sea.players[1].d).hp+(sea.players[2].d).hp==hp,((Var)("hp %d"))%((sea.players[1].d).hp+(sea.players[2].d).hp));
		check("Sanfte Berührung: Schiffe kommen frei",overlap(sea,a,3,b,3)<0.05,((Var)("Rest %.3f m"))%overlap(sea,a,3,b,3));
		return default;
	}

	public Var mass_ratio()
	{
		Var sea=ocean(2);
		{Var t6_=sea.players[1].d;t6_.hull_=0;}
		{Var t7_=sea.fleet[1];t7_.body=(Var)SimSailing.New(0);}
		{Var t8_=sea.players[2].d;t8_.hull_=5;}
		{Var t9_=sea.fleet[2];t9_.body=(Var)SimSailing.New(5);}
		foreach(Var s in Iter(sea.fleet.values()))s.body.set_area(0);
		Var a=sea.fleet[1];
		Var b=sea.fleet[2];
		place(sea,2,spot,PI/2,0.0);
		place(sea,1,spot-Vec2(0,SimBook.WIDTH[5]*0.5+SimBook.LENGTH[0]*0.5+0.5),PI,3.0);
		// Die Strömung versetzt beide Schiffe. Gemessen wird nur der Stoß, deshalb treibt eine Fregatte ohne Jolle mit.
		Var calm=ocean(1);
		{Var t10_=calm.players[1].d;t10_.hull_=5;}
		{Var t11_=calm.fleet[1];t11_.body=(Var)SimSailing.New(5);}
		(calm.fleet[1].body).set_area(0);
		place(calm,1,spot,PI/2,0.0);
		step(calm,180);
		step(sea,180);
		Var big=b.p.distance_to(calm.fleet[1].p);
		check("Jolle gegen Fregatte: das schwere Schiff bewegt sich kaum",big<0.35&&a.body.vel.dot(SimBook.fwd(a.yaw))<0.8,((Var)("Fregatte versetzt %.2f m, Jolle %.2f m/s voraus"))%A(big,a.body.vel.dot(SimBook.fwd(a.yaw))));
		return default;
	}

	public Var ram_npc()
	{
		Var sea=ocean(1);
		Var a=sea.fleet[1];
		Var n=sea._spawn(1,spot,1,2);
		n.yaw=PI/2;
		n.speed=0.0;
		Var hp0=(sea.players[1].d).hp;
		Var life0=n.life;
		place(sea,1,spot-Vec2(0,SimBook.LENGTH[3]*0.5+SimBook.WIDTH[n.hull_]*0.5+0.6),PI,4.0);
		Var worst=A(0.0);
		// Nach dem Stoß dreht der Rammer ab (Fahrt aus dem Schiff), der NPC treibt aus.
		step(sea,60,Lam(_q6=>{Var i=Arg(_q6,0);worst[0]=maxf(worst[0],overlap(sea,a,3,n,n.hull_));return default;}));
		Var deepest=worst[0];
		Var fastest=n.get("push",Vector2.ZERO).length();
		{Var t12_=a.body;t12_.vel=Vector2.ZERO;}
		a.p-=Vec2(0,6);
		step(sea,180);
		Var moved=n.p.distance_to(spot);
		check("Rammen eines NPC-Seglers: beide Rümpfe nehmen Schaden",n.life<life0&&(sea.players[1].d).hp<hp0,((Var)("NPC %d → %d, eigenes Schiff %d → %d"))%A(life0,n.life,hp0,(sea.players[1].d).hp));
		check("NPC-Segler wird weggeschoben, Versatz klingt ab",moved>0.3&&fastest>0.5&&n.get("push",Vector2.ZERO).length()<0.2&&deepest<0.5,((Var)("Stoß %.2f m/s, Versatz %.2f m, Restdrift nach 3 s %.2f m/s, Eindringtiefe %.2f m"))%A(fastest,moved,n.get("push",Vector2.ZERO).length(),deepest));
		Var sea2=ocean(1);
		Var n2=sea2._spawn(1,spot,1,2);
		n2.yaw=PI/2;
		n2.speed=0.0;
		Var life2=n2.life;
		Var hp2=(sea2.players[1].d).hp;
		place(sea2,1,spot-Vec2(0,SimBook.LENGTH[3]*0.5+SimBook.WIDTH[n2.hull_]*0.5+0.4),PI,1.2);
		step(sea2,240);
		check("Langsames Anlegen am NPC (1,2 m/s): kein Schaden",n2.life==life2&&(sea2.players[1].d).hp==hp2&&sea2.contact_count>0,((Var)("NPC %d, Schiff %d, Kontakte %d"))%A(n2.life,(sea2.players[1].d).hp,sea2.contact_count));
		return default;
	}

	public Var no_pvp()
	{
		Var sea=ocean(2);
		sea.pvp=true;
		Var hp=(sea.players[2].d).hp;
		place(sea,2,spot,PI/2,0.0);
		place(sea,1,spot-Vec2(0,SimBook.LENGTH[3]*0.5+SimBook.WIDTH[3]*0.5+0.6),PI,4.0);
		step(sea,120);
		Var hit=(sea.players[2].d).hp<hp;
		Var sea2=ocean(2);
		sea2.pvp=true;
		{Var t13_=sea2.players[2];t13_.crew_=1;}
		Var hp2=(sea2.players[2].d).hp;
		place(sea2,2,spot,PI/2,0.0);
		place(sea2,1,spot-Vec2(0,SimBook.LENGTH[3]*0.5+SimBook.WIDTH[3]*0.5+0.6),PI,4.0);
		step(sea2,120);
		check("Rammen zwischen Spielern folgt den PvP-Regeln",T(hit)&&(sea2.players[2].d).hp==hp2,((Var)("Gegner beschädigt=%s, Crewmitglied unbeschädigt=%s"))%A(hit,(sea2.players[2].d).hp==hp2));
		return default;
	}

	// Acht Schiffe im Heimathafen: Liegeplätze überlappen nicht, nichts schiebt sich.
	public Var harbor()
	{
		Var sea=(Var)SimSea.New(1877);
		for(long _i=0,_ie=8;_i<_ie;_i++){
			Var i=_i;
			Var u=sea.join(i+1,((Var)("qa-berth-%d"))%(i+1),"Mara",LOOK);
			{Var t14_=u.d;t14_.build_=SimBook.BUILT;}
			{Var t15_=u.d;t15_.hull_=A(3,5,2,4,1,3,5,0)[i];}
			u.respawn=0;
			sea.spawn_boat(u,u.d.home);
		}
		Var touching=0;
		for(long _i2=0,_i2e=1200;_i2<_i2e;_i2++){
			Var i2=_i2;
			foreach(Var id in Iter(sea.players))sea.set_input(id,Vector2.ZERO,0,0);
			sea.update(DT);
		}
		Var ships=sea.fleet.values();
		foreach(Var i3 in Iter(ships.size())){
			for(long _j=L(i3+1),_je=L(ships.size());_j<_je;_j++){
				Var j=_j;
				if(overlap(sea,ships[i3],sea.size_of(ships[i3].id),ships[j],sea.size_of(ships[j].id))>0.0)touching+=1;
			}
		}
		check("Hafen mit 8 Schiffen vor Anker: keine Berührung in 20 s",touching==0&&sea.contact_count==0,((Var)("Paare in Berührung %d, Kontaktschritte %d"))%A(touching,sea.contact_count));
		return default;
	}

	// Mit sea.update (KI, Begegnungen) läuft der Kontakt im normalen Schritt.
	public Var full_loop()
	{
		Var sea=ocean(2);
		sea.pvp=false;
		Var a=sea.fleet[1];
		Var b=sea.fleet[2];
		Var far=spot+Vec2(1800,1800);
		for(long _k=0,_ke=40;_k<_ke;_k++){
			Var k=_k;
			if(sea.world.at(far)==(-1)&&!T(sea.world.safe(far)))break;
			far+=Vec2(97,-61);
		}
		Var gap=SimBook.LENGTH[3]*0.5+1.0;
		place(sea,1,far-Vec2(gap,0),PI/2,3.0);
		place(sea,2,far+Vec2(gap,0),-PI/2,3.0);
		foreach(Var id in Iter(sea.players)){
			{Var t16_=sea.players[id];t16_.p=sea.fleet[id].p;}
			sea.board(sea.players[id],id,false);
		}
		Var deepest=0.0;
		for(long _i=0,_ie=300;_i<_ie;_i++){
			Var i=_i;
			foreach(Var id2 in Iter(sea.players))sea.set_input(id2,Vector2.ZERO,0,0);
			sea.update(DT);
			deepest=maxf(deepest,overlap(sea,a,3,b,3));
		}
		Var aboard=sea.players[1].deck==1&&sea.players[2].deck==2;
		check("Spielschritt: Kontakt aktiv, Deckfiguren bleiben an Bord",deepest<0.45&&b.body.vel.x-a.body.vel.x>0.0&&T(aboard),((Var)("Eindringtiefe %.2f m, an Bord=%s"))%A(deepest,aboard));
		return default;
	}

	public Var swimmer_npc()
	{
		Var sea=ocean(1);
		Var u=sea.players[1];
		Var n=sea._spawn(1,spot,1,2);
		n.yaw=0.0;
		n.speed=0.0;
		Var side=SimBook.WIDTH[n.hull_]*0.5+3.0;
		u.p=spot+Vec2(side,0);
		u.y=sea.FLOAT_;
		u.wet=true;
		u.v=Vector2.ZERO;
		u.deck=0;
		Var closest=INF;
		Var inside=0;
		for(long _i=0,_ie=360;_i<_ie;_i++){
			Var i=_i;
			sea.set_input(1,Vec2(-1,0),0.0,0);
			sea.age+=DT;
			sea._walk(u,DT);
			Var e=sea.deck_edge(((u.p-n.p)).rotated(-n.yaw),n.hull_);
			closest=minf(closest,e);
			if(e<0.0)inside+=1;
		}
		check("Schwimmer an NPC-Bordwand: Rumpf schiebt hinaus",closest>0.1&&inside==0,((Var)("nächster Abstand %.2f m, Schritte im Rumpf %d"))%A(closest,inside));
		u.p=spot+Vec2(side,0);
		u.y=sea.FLOAT_;
		u.v=Vector2.ZERO;
		Var crossed=false;
		for(long _i2=0,_i2e=600;_i2<_i2e;_i2++){
			Var i2=_i2;
			sea.set_input(1,Vec2(-1,0),0.0,(i2<150?sea.DIVE:((Var)0)));
			sea.age+=DT;
			sea._walk(u,DT);
			if(u.p.x<spot.x-SimBook.WIDTH[n.hull_]*0.5-0.5){
				crossed=true;
				break;
			}
		}
		check("Unter dem Kiel eines NPC-Seglers durchtauchen",crossed,((Var)("Tiefgang %.2f m, Körper bei y %.2f m"))%A(SimRigProfile.DRAFT[n.hull_],u.y));
		return default;
	}

	public Var look()
	{
		Var sea=ocean(1);
		Var u=sea.players[1];
		u.p=spot+Vec2(0,0);
		u.y=sea.FLOAT_;
		u.wet=true;
		u.yaw=0.0;
		for(long _i=0,_ie=60;_i<_ie;_i++){
			Var i=_i;
			sea.set_input(1,Vec2(1,0),1.0,0,true);
			sea.age+=DT;
			sea._walk(u,DT);
		}
		Var follow=absf(wrapf(u.yaw-1.0,-PI,PI));
		for(long _i2=0,_i2e=60;_i2<_i2e;_i2++){
			Var i2=_i2;
			sea.set_input(1,Vec2(1,0),1.0,0,false);
			sea.age+=DT;
			sea._walk(u,DT);
		}
		Var run=absf(wrapf(u.yaw-SimBook.heading(Vec2(1,0)),-PI,PI));
		check("Ego-Blick: Körper folgt dem Blick, sonst der Laufrichtung",follow<0.02&&run<0.02,((Var)("Abweichung Blick %.3f rad, Lauf %.3f rad"))%A(follow,run));
		Var pkt=NetWire.controls(Vec2(0.5,-1),1.0,3,7,true);
		Var plain=NetWire.controls(Vec2(0.5,-1),1.0,3,7,false);
		check("Eingabepaket trägt das Blick-Flag",pkt.size()==11&&pkt[10]==1&&plain[10]==0&&pkt.decode_u32(6)==7&&pkt[5]==3,((Var)("%d Byte, Flag %d/%d"))%A(pkt.size(),pkt[10],plain[10]));
		return default;
	}

	// Rechenzeit: 32 Spielerschiffe in Gruppen und 60 NPC-Segler.
	public Var cost()
	{
		Var sea=ocean(32);
		for(long _i=0,_ie=32;_i<_ie;_i++){
			Var i=_i;
			Var cell=Vec2(i%8,floori(i/8.0))*45.0;
			place(sea,i+1,spot+cell+Vec2((i%2==0?((Var)0):((Var)4.0)),0),PI*0.5*(i%3),1.0);
		}
		for(long _k=0,_ke=60;_k<_ke;_k++){
			Var k=_k;
			Var n=sea._spawn(1,spot+Vec2(k%10,floori(k/10.0))*70.0+Vec2(20,400),1,2);
			n.speed=0.0;
		}
		Var t0=Time.get_ticks_usec();
		for(long _i2=0,_i2e=600;_i2<_i2e;_i2++){
			Var i2=_i2;
			sea.ship_contacts(DT);
		}
		Var per=(Time.get_ticks_usec()-t0)/600.0;
		check("Rechenzeit Kontakte: 32 Schiffe + 60 NPC-Segler",per<600.0,((Var)("%.0f µs je Schritt"))%per);
		return default;
	}
}
}
