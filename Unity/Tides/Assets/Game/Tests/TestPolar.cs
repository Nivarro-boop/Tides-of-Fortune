#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Polare eines Rumpfs (Standard Brigg = Rumpf 3, Schoner = Rumpf 2): stationäre Fahrt je wahrem Windwinkel bei 6, 12 und 20 kn. Start: python Unity/Tools/Test.py polar [-- --quick] [-- --hull=2] Trimmverfahren: automatischer Crewtrimm (SimSailing.cs crew(), Rahen/Schoten auf |β|−21° zum scheinbaren Wind, begrenzt durch die Profilgrenzen), Segelstufe 3, Kursregler Ruder = 3,1·Kursfehler + 0,9·∫Kursfehler − 2,7·Drehrate (±35°). Wind kommt aus Nord, ohne Strom, ohne Seegang. Messfenster: letzte 10 s von 120 s. Ein Kurs gilt als haltbar, wenn der Kursfehler &lt; 2° bleibt, die Geschwindigkeit sich um &lt; 0,065 m/s ändert</summary>
public sealed class TestPolar : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var fails=0;
	public Var hull=3;

	public TestPolar()
	{
	}
	public static TestPolar New(){var o=new TestPolar();o._init();return o;}

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("PASS  ")):((Var)("FAIL  ")))+name+"   "+str(info));
		if(!T(ok))fails+=1;
		return default;
	}

	public Var sample(Var speed,Var deg,Var frames)
	{
		speed=tofloat(speed);deg=toint(deg);frames=toint(frames);
		Var r=(Var)SimSailing.New(hull);
		Var d=SimBook.hero("Mara",A(1,1,4,0,0,1,0,2));
		d.hull_=hull;
		Var target=deg_to_rad(deg);
		Var s=D("p",Vector2.ZERO,"yaw",wrapf(target,-PI,PI),"speed",0.0,"sail",3,"anchor",false,"line",false,"winch",0.0,"steer",0.0);
		r.air=Vector2.DOWN*speed*SimSailing.KN;
		Var error=0.0;
		Var last=Vector2.ZERO;
		Var integral=0.0;
		foreach(Var i in Iter(frames)){
			Var e=angle_difference(s.yaw,target);
			integral=clampf(integral+e*SimSailing.STEP,-0.4,0.4);
			r.order=clampf(e*3.1+integral*0.9-r.omega*2.7,-0.61,0.61);
			r.step(s,d,SimSailing.STEP,(i+1)*SimSailing.STEP);
			if(i==frames-600)last=r.vel;
			if(i>=frames-600)error=maxf(error,absf(e));
		}
		Var stable=error<deg_to_rad(2.0)&&r.vel.distance_to(last)<0.065&&s.speed>0.08;
		Var track=(r.vel.length()>0.01?SimBook.heading(r.vel):s.yaw);
		return D("stw",r.way/SimSailing.KN,"sog",r.vel.length()/SimSailing.KN,"vmg",-r.vel.y/SimSailing.KN,"speed",s.speed,"leeway",rad_to_deg(angle_difference(s.yaw,track)),"rudder",rad_to_deg(r.rudder),"error",rad_to_deg(error),"stable",stable,"heel",rad_to_deg(r.roll_));
	}

	public Var _init()
	{
		Var t0=Time.get_ticks_msec();
		Var user=OS.get_cmdline_user_args();
		Var quick=In("--quick",user);
		foreach(Var a in Iter(user)){
			if(T(a.begins_with("--hull=")))hull=toint(a.substr(7));
		}
		Var label=A("Jolle","Schaluppe","Schoner","Brigg","Fregatte","Galeone")[hull];
		print("Polare ",label," (Rumpf ",hull,")");
		Var levels=(T(quick)?A(12):A(6,12,20));
		Var angles=(T(quick)?A(-150,-90,-70,0,45,55,60,65,70,75,90,120,150,180):range(-180,181,5));
		Var frames=(T(quick)?((Var)3600):((Var)7200));
		Var rows=A("wind_kn,course_deg,twa_deg,stw_kn,sog_kn,vmg_north_kn,leeway_deg,heel_deg,rudder_deg,error_deg,holdable");
		Var table=D();
		foreach(Var speed in Iter(levels)){
			table[speed]=D();
			foreach(Var deg in Iter(angles)){
				Var m=sample(speed,deg,frames);
				{Var t1_=table[speed];t1_[deg]=m;}
				rows.append(((Var)("%d,%d,%d,%.3f,%.3f,%.3f,%.2f,%.2f,%.2f,%.2f,%s"))%A(speed,deg,absf(deg),m.stw,m.sog,m.vmg,m.leeway,m.heel_,m.rudder,m.error_,(T(m.stable)?((Var)"ja"):((Var)"nein"))));
			}
		}
		foreach(Var path in Iter(A(((Var)("res://.work/polar-%s.csv"))%label))){
			Var file=FileAccess.open(path,FileAccess.WRITE);
			foreach(Var line in Iter(rows))file.store_line(line);
			file.close();
		}
		foreach(Var speed2 in Iter(levels)){
			Var t=table[speed2];
			Var sym=0.0;
			Var tight=A(999,999);
			Var best=A(0.0,0);
			Var lost=A();
			foreach(Var deg2 in Iter(t)){
				Var m2=t[deg2];
				if(T(t.has(-deg2))&&T(m2.stable)&&T(t[-deg2].stable))sym=maxf(sym,absf(m2.stw-t[-deg2].stw));
				if(!T(m2.stable))lost.append(deg2);
				else if(m2.speed>0.3){
					if(deg2>0)tight[1]=mini(tight[1],deg2);
					if(deg2<0)tight[0]=mini(tight[0],-deg2);
				}
				if(T(m2.stable)&&m2.vmg>best[0])best=A(m2.vmg,deg2);
			}
			lost.sort();
			print(((Var)("%d kn: engster haltbarer Kurs Bb %d° / Stb %d° · bester Fortschritt nach Luv %.2f kn bei %d° · nicht haltbar: %s"))%A(speed2,tight[0],tight[1],best[0],best[1],str(lost)));
			check(((Var)("%d kn: Symmetrie Backbord/Steuerbord"))%speed2,sym<0.08,((Var)("max Δ=%.3f kn"))%sym);
			check(((Var)("%d kn: positive Fahrt nach Luv beim Kreuzen"))%speed2,best[0]>0.15,((Var)("%.2f kn bei %d°"))%best);
			check(((Var)("%d kn: kein dauerhafter Vortrieb direkt gegen den Wind"))%speed2,!((T(t[0].stable)&&t[0].speed>0.05)),((Var)("Kurs 000° nicht haltbar=%s, Fahrt voraus %.2f m/s, Kursfehler %.0f° (fällt ab)"))%A(!T(t[0].stable),t[0].speed,t[0].error_));
			if(T(t.has(150))&&T(t.has(180))){
				check(((Var)("%d kn: raumschots 150° schneller als vor dem Wind"))%speed2,t[150].stw>t[180].stw,((Var)("150°: %.2f kn · 180°: %.2f kn"))%A(t[150].stw,t[180].stw));
			}
		}
		if(!T(quick)){
			Var mono=table[6][90].stw<table[12][90].stw&&table[12][90].stw<table[20][90].stw;
			check("Mehr Wind ergibt mehr Fahrt (Kurs 090°)",mono,((Var)("6/12/20 kn: %.2f / %.2f / %.2f kn"))%A(table[6][90].stw,table[12][90].stw,table[20][90].stw));
		}
		print(((Var)("POLAR %s  %.1f s"))%A((fails==0?((Var)"PASS"):((Var)"FAIL")),(Time.get_ticks_msec()-t0)/1000.0));
		quit(fails);
		return default;
	}
}
}
