#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Abnahmetests Schwimmen und Tauchen (SimVoyage.cs: _walk, _float, _paddle, _hull_push). Start: python Unity/Tools/Test.py swimming   · Exit-Code = Anzahl Fehlschläge.</summary>
public sealed class TestSwimming : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public const double DT=1.0/60;
	public Var sea;
	public Var u;
	public Var fails=0;
	public Var count=0;
	public Var open;
	public Var near;

	public TestSwimming()
	{
		open=Vector2.ZERO;
		near=Vector2.ZERO;
	}
	public static TestSwimming New(){var o=new TestSwimming();o._init();return o;}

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
		sea=(Var)SimVoyage.New();
		sea.world=(Var)SimChart.New();
		u=sea.join(1,"swimmer","Mara",A(1,1,4,0,0,1,0,2));
		sea.finish_build(1);
		// Seegangstärke wie auf freier See (sonst setzt sie das eigene Schiff in field()).
		{Var t1_=sea.fleet[1].body;t1_.swell=1.0;}
		_find_water();
		floating();
		plunge();
		diving();
		strokes();
		drift();
		hull();
		floor_contact();
		print(((Var)("SWIMMING %s  %d/%d Prüfungen  %.1f s"))%A((fails==0?((Var)"PASS"):((Var)"FAIL")),count-fails,count,(Time.get_ticks_msec()-t0)/1000.0));
		quit(fails);
		return default;
	}

	public Var _find_water()
	{
		Var ship=sea.fleet[1];
		for(long _r=10,_re=400;_r<_re;_r+=6){
			Var r=_r;
			for(long _j=0,_je=24;_j<_je;_j++){
				Var j=_j;
				Var p=ship.p+Vector2.UP.rotated(TAU*j/24.0)*r;
				Var f=sea.world.floor_y(p);
				if(near==Vector2.ZERO&&f<(-5.5)&&sea.world.floor_y(p+Vec2(30,0))<(-5.5)&&sea.distance_to_deck(p,1)>8.0)near=p;
				if(open==Vector2.ZERO&&sea.world.at(p)==(-1)&&sea.world.at(p+Vec2(60,60))==(-1))open=p;
			}
			if(near!=Vector2.ZERO&&open!=Vector2.ZERO)break;
		}
		print(((Var)("Tiefes Wasser bei %s, offene See bei %s"))%A(near,open));
		return default;
	}

	public Var put(Var p)=>put(p,((Var)SimVoyage.FLOAT));
	public Var put(Var p,Var y)
	{
		y=tofloat(y);
		if(u.deck!=0)sea.leave_deck(u);
		u.p=p;
		u.y=y;
		u.v=Vector2.ZERO;
		u.vy=0.0;
		u.wet=true;
		u.depth=false;
		u.on_floor=false;
		u.stamina=100.0;
		u.air=100.0;
		return default;
	}

	public Var walk(Var frames)=>walk(frames,Vector2.ZERO,((Var)0),callable());
	public Var walk(Var frames,Var dir)=>walk(frames,dir,((Var)0),callable());
	public Var walk(Var frames,Var dir,Var mask)=>walk(frames,dir,mask,callable());
	public Var walk(Var frames,Var dir,Var mask,Var every)
	{
		frames=toint(frames);mask=toint(mask);
		sea.set_input(1,dir,0.0,mask);
		foreach(Var i in Iter(frames)){
			sea.age+=DT;
			sea._walk(u,DT);
			if(T(every.is_valid()))every.call(i);
		}
		return default;
	}

	public Var floating()
	{
		put(near);
		walk(300);
		Var worst=0.0;
		Var lo=INF;
		Var hi=-INF;
		for(long _i=0,_ie=600;_i<_ie;_i++){
			Var i=_i;
			walk(1);
			worst=maxf(worst,absf(u.y-sea.swim_surface(u)));
			lo=minf(lo,u.y);
			hi=maxf(hi,u.y);
		}
		check("Treiben: Körper bleibt an der Wasserlinie",worst<0.16&&T(u.wet)&&!T(u.depth)&&u.state_==5,((Var)("max Abstand %.3f m, Zustand %d"))%A(worst,u.state_));
		check("Treiben: Seegang hebt und senkt den Schwimmer",hi-lo>0.08,((Var)("Hub %.2f m"))%(hi-lo));
		return default;
	}

	public Var plunge()
	{
		// Sprung vom Deck: Scheitelpunkt 1,4 m über dem Deck, freier Fall ins tiefe Wasser.
		Var deepest=INF;
		Var entry=-1.0;
		Var back=-1.0;
		put(near,SimBook.DECK+1.4);
		u.wet=false;
		u.vy=0.0;
		sea.set_input(1,Vector2.ZERO,0.0,0);
		for(long _i=0,_ie=600;_i<_ie;_i++){
			Var i=_i;
			sea.age+=DT;
			sea._walk(u,DT);
			if(T(u.wet)&&entry<0)entry=i/60.0;
			if(T(u.wet))deepest=minf(deepest,u.y);
			if(entry>0&&back<0&&u.y>sea.swim_surface(u)-0.15&&i/60.0>entry+0.3)back=i/60.0-entry;
		}
		check("Sprung vom Deck: Körper taucht mit Schwung ein",deepest<SimVoyage.FLOAT-0.7&&deepest>(-4.0),((Var)("tiefster Punkt %.2f m (Wasserlinie %.2f m)"))%A(deepest,SimVoyage.FLOAT));
		check("Nach dem Eintauchen treibt der Körper von selbst auf",back>0.3&&back<6.0,((Var)("wieder oben nach %.1f s"))%back);
		return default;
	}

	public Var diving()
	{
		put(near);
		walk(60);
		Var start=u.y;
		Var speeds=A();
		sea.set_input(1,Vector2.ZERO,0.0,SimVoyage.DIVE);
		Var air=u.air;
		for(long _i=0,_ie=120;_i<_ie;_i++){
			Var i=_i;
			Var y=u.y;
			sea.age+=DT;
			sea._walk(u,DT);
			speeds.append((u.y-y)/DT);
		}
		Var sink=-speeds[speeds.size()-1];
		check("Abtauchen: zügig, aber mit Wasserwiderstand begrenzt",T(u.depth)&&u.state_==6&&sink>1.6&&sink<3.2,((Var)("nach 2 s %.2f m, Sinkrate %.2f m/s"))%A(u.y,sink));
		walk(180,Vector2.ZERO,SimVoyage.DIVE);
		check("Unter Wasser sinkt der Luftvorrat",u.air<air-8.0,((Var)("Luft %.0f → %.0f"))%A(air,u.air));
		Var low=u.y;
		Var up=A(0.0,0.0);
		sea.set_input(1,Vector2.ZERO,0.0,0);
		for(long _i2=0,_i2e=90;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var y2=u.y;
			sea.age+=DT;
			sea._walk(u,DT);
			up[0]=(u.y-y2)/DT;
		}
		sea.set_input(1,Vector2.ZERO,0.0,SimVoyage.RISE);
		for(long _i3=0,_i3e=60;_i3<_i3e;_i3++){
			Var i3=_i3;
			Var y3=u.y;
			sea.age+=DT;
			sea._walk(u,DT);
			up[1]=(u.y-y3)/DT;
		}
		check("Loslassen: leichter Auftrieb, Leertaste steigt schneller",up[0]>0.3&&up[0]<1.3&&up[1]>up[0]*1.8,((Var)("Auftrieb %.2f m/s, Aufsteigen %.2f m/s, Start %.2f m"))%A(up[0],up[1],low));
		walk(400,Vector2.ZERO,SimVoyage.RISE);
		check("Auftauchen erreicht die Wasserlinie und füllt die Luft",!T(u.depth)&&absf(u.y-sea.swim_surface(u))<0.2&&u.air>air-8.0,((Var)("y %.2f m, Luft %.0f"))%A(u.y,u.air));
		return default;
	}

	public Var strokes()
	{
		put(near);
		Var dir=Vec2(1,0);
		walk(20,dir);
		Var early=u.v.length();
		walk(60,dir);
		Var cruise=u.v.length();
		Var stamina=u.stamina;
		walk(120,dir,SimVoyage.RUN);
		Var sprint=u.v.length();
		Var tired=u.stamina;
		walk(18);
		Var glide=u.v.length();
		walk(180);
		Var rest=u.v.length();
		check("Schwimmzüge beschleunigen weich auf Reisetempo",early<cruise*0.75&&absf(cruise-SimVoyage.SWIM)<0.15,((Var)("nach 0,33 s %.2f m/s, Reisetempo %.2f m/s"))%A(early,cruise));
		check("Kraulen im Sprint ist schneller und kostet Ausdauer",sprint>cruise*1.3&&tired<stamina-20.0,((Var)("%.2f m/s, Ausdauer %.0f → %.0f"))%A(sprint,stamina,tired));
		check("Ohne Züge gleitet der Körper aus",glide>sprint*0.4&&rest<0.25,((Var)("0,3 s danach %.2f m/s, 3 s danach %.2f m/s"))%A(glide,rest));
		return default;
	}

	public Var drift()
	{
		put(open);
		Var start=u.p;
		Var expect=Vector2.ZERO;
		for(long _i=0,_ie=3600;_i<_ie;_i++){
			Var i=_i;
			expect+=Vec2(0.23*cos(sea.age*0.014+u.p.y*0.002),0.17*sin(sea.age*0.018+u.p.x*0.002))*DT;
			sea.set_input(1,Vector2.ZERO,0.0,0);
			sea.age+=DT;
			sea._walk(u,DT);
		}
		Var moved=u.p-start;
		check("Strömung versetzt Treibende in offener See",moved.distance_to(expect)<expect.length()*0.15+0.3&&expect.length()>3.0,((Var)("versetzt %.1f m, erwartet %.1f m"))%A(moved.length(),expect.length()));
		put(near+Vec2(0,0));
		Var shallow=Vector2.ZERO;
		for(long _r=4,_re=200;_r<_re;_r+=2){
			Var r=_r;
			for(long _j=0,_je=16;_j<_je;_j++){
				Var j=_j;
				Var p=(sea.world.at(near)>=0?sea.world.islands[sea.world.at(near)].p+Vector2.UP.rotated(TAU*j/16.0)*r:Vector2.ZERO);
				Var f=sea.world.floor_y(p);
				if(f<(-0.9)&&f>(-2.5)){
					shallow=p;
					break;
				}
			}
			if(shallow!=Vector2.ZERO)break;
		}
		if(shallow!=Vector2.ZERO){
			put(shallow);
			Var s0=u.p;
			walk(1200);
			check("In Ufernähe keine Strömung",u.p.distance_to(s0)<0.6,((Var)("versetzt %.2f m bei Grund %.1f m"))%A(u.p.distance_to(s0),sea.world.floor_y(s0)));
		}
		return default;
	}

	public Var hull()
	{
		Var ship=sea.fleet[1];
		Var kind=sea.size_of(1);
		Var side=SimBook.fwd(ship.yaw).rotated(PI/2);
		// Die Seite ohne Steg nehmen.
		if(sea.world.ground(ship.p+side*(SimBook.WIDTH[kind]*0.5+3.0))>(-0.6))side=-side;
		put(ship.p+side*(SimBook.WIDTH[kind]*0.5+3.0));
		Var inside=0;
		Var closest=INF;
		sea.set_input(1,-side,0.0,0);
		Var board=0;
		for(long _i=0,_ie=400;_i<_ie;_i++){
			Var i=_i;
			sea.age+=DT;
			sea._walk(u,DT);
			Var e=sea.distance_to_deck(u.p,1);
			closest=minf(closest,e);
			if(e<0.0)inside+=1;
			if(i==120)board=sea.near_ship(u);
		}
		check("Schwimmer prallen an der Bordwand ab statt hindurchzuschwimmen",inside==0&&closest<0.6,((Var)("nächster Abstand %.2f m, Schritte im Rumpf %d"))%A(closest,inside));
		check("An der Bordwand kann man an Bord gehen",board==1,((Var)("Schiff in Reichweite: %d, Abstand nach 6,7 s %.2f m"))%A(board,sea.distance_to_deck(u.p,1)));
		put(ship.p+side*(SimBook.WIDTH[kind]*0.5+3.0),-3.2);
		sea.set_input(1,-side,0.0,SimVoyage.DIVE);
		Var crossed=false;
		for(long _i2=0,_i2e=240;_i2<_i2e;_i2++){
			Var i2=_i2;
			sea.age+=DT;
			sea._walk(u,DT);
			if(sea.distance_to_deck(u.p,1)<(-0.5))crossed=true;
		}
		check("Unter dem Kiel hindurchtauchen ist möglich",T(crossed)&&u.y<(-ship.body.draft-0.7),((Var)("y %.2f m, Tiefgang %.2f m"))%A(u.y,ship.body.draft));
		return default;
	}

	public Var floor_contact()
	{
		put(near);
		walk(900,Vector2.ZERO,SimVoyage.DIVE);
		Var bottom=sea.world.floor_y(u.p);
		check("Grund begrenzt das Tauchen",u.y>=bottom-0.01&&u.y<bottom+0.5,((Var)("y %.2f m, Grund %.2f m"))%A(u.y,bottom));
		return default;
	}
}
}
