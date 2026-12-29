#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Abnahmetests für den Segelkern (SimSailing.cs). Start: python Unity/Tools/Test.py sailing Exit-Code = Anzahl fehlgeschlagener Prüfungen. Fester Startzustand, festes Wetter, keine Zufallsquellen außer einem fest geseedeten RandomNumberGenerator im Langlauf.</summary>
public sealed class TestSailing : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,4,0,0,1,0,2);
	public static readonly Var SCRIPT=A(A(0.5,2.6,Vec2(0,-1),0,""),A(20.0,21.5,Vec2(1,0),0,""),A(30.0,30.0,Vector2.ZERO,0,"center"),A(35.0,36.2,Vec2(-1,0),0,""),A(45.0,45.0,Vector2.ZERO,0,"center"),A(50.0,50.8,Vector2.ZERO,128,""),A(60.0,61.0,Vector2.ZERO,32,""),A(80.0,80.6,Vec2(0,1),0,""));
	public Var fails=0;
	public Var count=0;
	public Var brig_tack=-1.0;

	public TestSailing()
	{
	}
	public static TestSailing New(){var o=new TestSailing();o._init();return o;}

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		count+=1;
		print((T(ok)?((Var)("PASS  ")):((Var)("FAIL  ")))+name+"   "+str(info));
		if(!T(ok))fails+=1;
		return default;
	}

	public static Var kn(Var v)
	{
		v=tofloat(v);
		return tofloat(v*SimSailing.KN);
	}

	// Luftbewegung über Grund für Wind AUS Kompassrichtung deg.
	public static Var wind_from(Var deg_,Var knots)
	{
		deg_=tofloat(deg_);knots=tofloat(knots);
		return -SimBook.fwd(deg_to_rad(deg_))*kn(knots);
	}

	public Var make()=>make(((Var)0.0),((Var)0),((Var)3));
	public Var make(Var yaw_deg)=>make(yaw_deg,((Var)0),((Var)3));
	public Var make(Var yaw_deg,Var sail)=>make(yaw_deg,sail,((Var)3));
	public Var make(Var yaw_deg,Var sail,Var hull)
	{
		yaw_deg=tofloat(yaw_deg);sail=toint(sail);hull=toint(hull);
		Var d=SimBook.hero("Mara",LOOK);
		d.hull_=hull;
		Var r=(Var)SimSailing.New(hull);
		Var s=D("p",Vector2.ZERO,"yaw",wrapf(deg_to_rad(yaw_deg),-PI,PI),"speed",0.0,"sail",sail,"anchor",false,"line",false,"winch",0.0,"steer",0.0);
		return D("r",r,"d",d,"s",s,"t",0.0);
	}

	public Var tick(Var c)
	{
		c.t+=SimSailing.STEP;
		c.r.step(c.s,c.d,SimSailing.STEP,c.t);
		return default;
	}

	public Var run(Var c,Var seconds)=>run(c,seconds,callable());
	public Var run(Var c,Var seconds,Var every)
	{
		seconds=tofloat(seconds);
		foreach(Var i in Iter(toint(round(seconds*60.0)))){
			if(T(every.is_valid()))every.call(i);
			tick(c);
		}
		return default;
	}

	// Kursregler wie in den Probefahrten: Ruder-Sollwinkel aus Kursfehler und Drehrate.
	public Var helm(Var c,Var target_deg)=>helm(c,target_deg,((Var)0.5));
	public Var helm(Var c,Var target_deg,Var limit)
	{
		target_deg=tofloat(target_deg);limit=tofloat(limit);
		Var r=c.r;
		r.order=clampf(angle_difference(c.s.yaw,deg_to_rad(target_deg))*2.0-r.omega*2.7,-limit,limit);
		return default;
	}

	public static Var deg(Var yaw)
	{
		yaw=tofloat(yaw);
		return tofloat(fposmod(rad_to_deg(yaw),360.0));
	}

	public Var finite(Var r)
	{
		foreach(Var v in Iter(A(r.vel.x,r.vel.y,r.omega,r.roll_,r.pitch,r.height_,r.load_,r.rudder,r.tension,r.vertical.x,r.vertical.y,r.vertical.z))){
			if(!T(is_finite(v)))return tobool(false);
		}
		foreach(Var a in Iter(A(r.area_,r.trim,r.pressure,r.shadow))){
			foreach(Var v2 in Iter(a)){
				if(!T(is_finite(v2)))return tobool(false);
			}
		}
		return tobool(true);
	}

	public Var _init()
	{
		Var t0=Time.get_ticks_msec();
		calm();
		drift();
		apparent();
		north_crossing();
		quick_polar();
		sail_torque();
		heel();
		brig_tack=tack(true);
		tack(false);
		jibe();
		heave_to();
		sternway();
		gust_reef();
		coasting();
		energy();
		schooner();
		anchor_shallow();
		anchor_deep();
		anchor_drag();
		long_run();
		collision_and_resume();
		helm_rights();
		framerates();
		wire_lod();
		print(((Var)("SAILING %s  %d/%d Prüfungen  %.1f s"))%A((fails==0?((Var)"PASS"):((Var)"FAIL")),count-fails,count,(Time.get_ticks_msec()-t0)/1000.0));
		quit(fails);
		return default;
	}

	// 1  Ruhiges Wasser, Windstille, Start in Ruhe: kein Eigenantrieb, Ruder allein dreht nicht.
	public Var calm()
	{
		Var c=make(30.0,3);
		{Var t1_=c.r;t1_.air=Vector2.ZERO;}
		run(c,60.0,Lam(_q1=>{Var _i=Arg(_q1,0);{Var t2_=c.r;t2_.order=0.61;}return default;}));
		check("Windstille: kein Eigenantrieb",c.r.vel.length()<1e-5&&c.s.p.length()<1e-4,((Var)("v=%.7f m/s p=%.7f m"))%A(c.r.vel.length(),c.s.p.length()));
		check("Windstille: Ruder allein dreht nicht",absf(c.r.omega)<1e-6&&absf(angle_difference(c.s.yaw,deg_to_rad(30.0)))<1e-5,((Var)("rudder=%.2f rad omega=%.7f"))%A(c.r.rudder,c.r.omega));
		return default;
	}

	// 2  Gleichförmige Strömung, keine wirksame Segelfläche, Luft ruht relativ zum Wasser: Schiff treibt mit.
	public Var drift()
	{
		Var c=make(45.0,0);
		Var flow=Vec2(0.8,-0.5);
		{Var t3_=c.r;t3_.current=flow;}
		{Var t4_=c.r;t4_.air=flow;}
		run(c,240.0);
		check("Strömung: Schiff treibt mit dem Wasser",((c.r.vel-flow)).length()<0.01&&absf(c.r.omega)<1e-3,((Var)("v=%s Strom=%s Δ=%.4f m/s"))%A(c.r.vel,flow,((c.r.vel-flow)).length()));
		check("Strömung: Fahrt durchs Wasser ≈ 0",c.r.way<0.01,((Var)("%.4f m/s"))%c.r.way);
		return default;
	}

	// 3  Scheinbarer Wind aus Wind über Grund minus Schiffsgeschwindigkeit.
	public Var apparent()
	{
		Var cases=A(A("Rückenwind 10 kn, 4 kn Fahrt mit dem Wind",180.0,6.0),A("Gegenwind 10 kn, 4 kn Fahrt gegen den Wind",0.0,14.0),A("Seitenwind 10 kn, 4 kn Fahrt nach Ost",90.0,sqrt(116.0)));
		foreach(Var k in Iter(cases)){
			Var c=make(k[1],0);
			{Var t5_=c.r;t5_.air=wind_from(0.0,10.0);}
			{Var t6_=c.r;t6_.vel=SimBook.fwd(c.s.yaw)*kn(4.0);}
			tick(c);
			Var got=c.r.apparent_.length()/SimSailing.KN;
			check("Scheinbarer Wind: "+k[0],absf(got-k[2])<0.01,((Var)("%.3f kn (soll %.3f)"))%A(got,k[2]));
		}
		Var c2=make(90.0,0);
		{Var t7_=c2.r;t7_.air=wind_from(0.0,10.0);}
		{Var t8_=c2.r;t8_.vel=SimBook.fwd(c2.s.yaw)*kn(4.0);}
		tick(c2);
		Var from=deg(SimSailing.source(c2.r.apparent_));
		check("Scheinbarer Wind: Herkunft bei Seitenwind",absf(from-rad_to_deg(atan2(4.0,10.0)))<0.1,((Var)("%.2f° (soll 21,80°)"))%from);
		Var z=make(0.0,3);
		{Var t9_=z.r;t9_.air=Vector2.ZERO;}
		run(z,10.0);
		check("Nullwind: Herkunft definiert, keine ungültigen Werte",T(finite(z.r))&&SimSailing.source(z.r.apparent_)==0.0,((Var)("source=%.1f"))%SimSailing.source(z.r.apparent_));
		Var a=deg(SimSailing.source(wind_from(359.0,12.0)));
		Var b=deg(SimSailing.source(wind_from(1.0,12.0)));
		Var gap=absf(rad_to_deg(angle_difference(deg_to_rad(a),deg_to_rad(b))));
		check("Winkelwechsel über Nord: 359° und 1° liegen 2° auseinander",absf(gap-2.0)<1e-3&&absf(a-359.0)<1e-3&&absf(b-1.0)<1e-3,((Var)("%.3f° / %.3f° Abstand %.3f°"))%A(a,b,gap));
		Var pv=SimSailing.point_velocity(Vec2(0,-2),0.1,Vec2(0,-10));
		check("Punktgeschwindigkeit am Bug bei Drehung nach Steuerbord",pv.distance_to(Vec2(1,-2))<1e-6,str(pv));
		return default;
	}

	// 3b Drehung durch Nord ohne Sprung in Kräften, Fahrt oder Drehrate.
	public Var north_crossing()
	{
		Var c=make(320.0,3);
		{Var t10_=c.r;t10_.air=wind_from(90.0,12.0);}
		run(c,90.0,Lam(_q1=>{Var _i=Arg(_q1,0);helm(c,320.0);return default;}));
		Var worst=0.0;
		Var where="";
		Var crossed=false;
		// Sprung = Änderung der Beschleunigung von Schritt zu Schritt (zweite Differenz).
		Var last=A(c.r.omega,c.s.speed,c.s.yaw,0.0,0.0);
		for(long _i_=0,_i_e=3600;_i_<_i_e;_i_++){
			Var i=_i_;
			{Var t11_=c.r;t11_.order=0.35;}
			tick(c);
			if(last[2]<0&&c.s.yaw>=0&&absf(c.s.yaw)<0.5)crossed=true;
			Var dw=c.r.omega-last[0];
			Var dv=c.s.speed-last[1];
			Var jump=(i>0?maxf(absf(dw-last[3])*10.0,absf(dv-last[4])):((Var)0.0));
			if(jump>worst){
				worst=jump;
				where=((Var)("%.0f°@%d"))%A(deg(c.s.yaw),i);
			}
			last=A(c.r.omega,c.s.speed,c.s.yaw,dw,dv);
			if(T(crossed)&&deg(c.s.yaw)>30.0&&deg(c.s.yaw)<180.0)break;
		}
		check("Drehung 359°→0° stetig",T(crossed)&&worst<0.005&&T(finite(c.r)),((Var)("gekreuzt=%s max Sprung=%.4f bei %s"))%A(crossed,worst,where));
		return default;
	}

	// Schoner (Rumpf 2): Gaffelrigg läuft höher am Wind als die Brigg, Rumpfgeschwindigkeit begrenzt die Fahrt,
	// Wende, Halse und Beidrehen gelingen, vor dem Wind bleibt der Baum auf einer Seite.
	public Var schooner()
	{
		Var best=A(0.0,0.0,0.0);
		foreach(Var a in Iter(A(45.0,50.0,55.0))){
			Var c=settle(12.0,a,110.0,2);
			if(-c.r.vel.y/SimSailing.KN>best[0])best=A(-c.r.vel.y/SimSailing.KN,a,c.r.way/SimSailing.KN);
		}
		Var brig=0.0;
		foreach(Var a2 in Iter(A(60.0,65.0,70.0,75.0)))brig=maxf(brig,-(((settle(12.0,a2,110.0).r).vel).y)/SimSailing.KN);
		check("Schoner: höher am Wind als die Brigg",best[0]>brig*1.6&&best[1]<=55.0,((Var)("Schoner VMG %.2f kn bei %.0f° (%.2f kn Fahrt) · Brigg %.2f kn"))%A(best[0],best[1],best[2],brig));
		Var reach=settle(20.0,90.0,110.0,2);
		Var hull_speed=1.34*sqrt(SimBook.LENGTH[2]*3.281);
		Var fn_=reach.r.way/sqrt(9.81*SimBook.LENGTH[2]);
		check("Schoner: Rumpfgeschwindigkeit begrenzt halben Wind bei 20 kn",reach.r.way/SimSailing.KN<hull_speed*1.15&&reach.r.way/SimSailing.KN>hull_speed*0.85,((Var)("%.2f kn, Fn %.2f, Rumpfgeschwindigkeit %.1f kn"))%A(reach.r.way/SimSailing.KN,fn_,hull_speed));
		Var hard=settle(20.0,50.0,110.0,2);
		Var soft=settle(12.0,50.0,110.0,2);
		check("Schoner: krängt am Wind mit mehr Wind stärker, kentert nicht",absf(hard.r.roll_)>absf(soft.r.roll_)*1.5&&absf(hard.r.roll_)<deg_to_rad(28.0),((Var)("12 kn %.1f° · 20 kn %.1f°"))%A(rad_to_deg(soft.r.roll_),rad_to_deg(hard.r.roll_)));
		Var run_=settle(12.0,180.0,60.0,2);
		Var flips=0;
		Var side=signf(run_.r.trim[1]);
		Var mean=0.0;
		for(long _i=0,_ie=3600;_i<_ie;_i++){
			Var i=_i;
			helm(run_,180.0+3.0*sin(i*0.01));
			tick(run_);
			if(signf(run_.r.trim[1])!=side){
				flips+=1;
				side=signf(run_.r.trim[1]);
			}
			mean+=run_.r.way/SimSailing.KN/3600.0;
		}
		Var broad=(settle(12.0,150.0,110.0,2).r).way/SimSailing.KN;
		check("Schoner: platt vor dem Wind bleibt der Großbaum auf einer Seite",flips==0&&mean>broad*0.45&&mean<broad,((Var)("Seitenwechsel %d, platt %.2f kn, raumschots 150° %.2f kn"))%A(flips,mean,broad));
		Var t2=tack(true,2,55.0);
		tack(false,2,55.0);
		check("Schoner wendet schneller als die Brigg",t2>0&&brig_tack>0&&t2<brig_tack,((Var)("Schoner %.1f s · Brigg %.1f s bis zum neuen Kurs"))%A(t2,brig_tack));
		jibe(2);
		heave_to(2);
		return default;
	}

	public Var settle(Var wind,Var course)=>settle(wind,course,((Var)110.0),((Var)3));
	public Var settle(Var wind,Var course,Var seconds)=>settle(wind,course,seconds,((Var)3));
	public Var settle(Var wind,Var course,Var seconds,Var hull)
	{
		wind=tofloat(wind);course=tofloat(course);seconds=tofloat(seconds);hull=toint(hull);
		Var c=make(course,3,hull);
		{Var t12_=c.r;t12_.air=wind_from(0.0,wind);}
		run(c,seconds,Lam(_q5=>{Var _i=Arg(_q5,0);helm(c,course,0.61);return default;}));
		return c;
	}

	// 4  Kurzpolare bei 12 kn. Vollständige Polare: TestPolar.cs.
	public Var quick_polar()
	{
		Var stw=D();
		foreach(Var a in Iter(A(-150,-90,-60,60,90,150,180,70,75))){
			Var c=settle(12.0,a);
			stw[a]=A(c.r.way/SimSailing.KN,-c.r.vel.y/SimSailing.KN,c.s.speed);
		}
		Var sym=0.0;
		foreach(Var a2 in Iter(A(60,90,150)))sym=maxf(sym,absf(stw[a2][0]-stw[-a2][0]));
		check("Polare 12 kn: Symmetrie Backbord/Steuerbord",sym<0.05,((Var)("max Δ=%.3f kn"))%sym);
		check("Polare 12 kn: Höhe nach Luv bei 70° und 75°",stw[70][1]>0.3&&stw[75][1]>0.3,((Var)("VMG 70°=%.2f kn, 75°=%.2f kn"))%A(stw[70][1],stw[75][1]));
		check("Polare 12 kn: raumschots 150° schneller als platt vor dem Wind",stw[150][0]>stw[180][0]+0.3&&-stw[150][1]>stw[180][0],((Var)("150°=%.2f kn (VMG %.2f) · 180°=%.2f kn"))%A(stw[150][0],-stw[150][1],stw[180][0]));
		return default;
	}

	// Segelkräfte drehen das Schiff auch ohne Ruder: Klüver allein fällt ab, Gaffel allein luvt an.
	public Var sail_torque()
	{
		Var spin=A();
		foreach(Var j in Iter(A(2,3))){
			Var c=make(90.0,3);
			{Var t13_=c.r;t13_.spec=c.r.spec.duplicate(true);}
			{Var t14_=c.r.spec;t14_.rudder=0.0;}
			{Var t15_=c.r;t15_.air=wind_from(0.0,12.0);}
			c.r.set_area(3);
			{Var t16_=c.r;t16_.vel=SimBook.fwd(c.s.yaw)*2.0;}
			Var mean=0.0;
			for(long _i=0,_ie=900;_i<_ie;_i++){
				Var i=_i;
				for(long _k=0,_ke=4;_k<_ke;_k++){
					Var k=_k;
					{Var t17_=c.r.orders;t17_[k]=(k==j?((Var)1.0):((Var)0.0));}
				}
				{Var t18_=c.r;t18_.order=0.0;}
				tick(c);
				if(i>=300)mean+=c.r.omega/600.0;
			}
			spin.append(mean);
		}
		// Wind von Backbord (Nord) bei Kurs 090: Anluven = Drehung nach Norden = negative Drehrate.
		check("Segel drehen ohne Ruder: Klüver fällt ab, Gaffel luvt an",spin[0]>0.002&&spin[1]<(-0.002),((Var)("Klüver ω=%.4f, Gaffel ω=%.4f rad/s"))%spin);
		return default;
	}

	public Var heel()
	{
		Var c=settle(12.0,90.0);
		Var bare=settle(0.0,90.0,20.0);
		check("Krängung am Wind leicht, ohne Wind keine",absf(c.r.roll_)>0.01&&absf(c.r.roll_)<0.25&&absf(bare.r.roll_)<1e-4,((Var)("Krängung %.1f° / %.3f°"))%A(rad_to_deg(c.r.roll_),rad_to_deg(bare.r.roll_)));
		// Das Schiff neigt sich immer vom Wind weg, auch wenn die Rahsegel bei Wind schräg von vorn backstehen.
		string wrong="";
		for(int hull=0;hull<6;hull++)foreach(double angle in new[]{-45.0,45.0,-90.0,90.0,-135.0,135.0}){
			Var s=settle(12.0,angle,25.0,hull);
			double lean=0,air=0;
			run(s,6.0,Lam(_=>{lean+=s.r.roll_.R;air+=(s.r.air-s.r.vel).rotated(-s.s.yaw).x.R;return default;}));
			if(System.Math.Sign(lean)!=System.Math.Sign(air))wrong+=" "+hull+"/"+angle;
		}
		check("Neigung immer nach Lee",wrong=="","falsch: "+wrong);
		return default;
	}

	// 5  Wende: gelungen mit Anlauf, misslungen aus dem Stand.
	public Var tack(Var momentum)=>tack(momentum,((Var)3),((Var)75.0));
	public Var tack(Var momentum,Var hull)=>tack(momentum,hull,((Var)75.0));
	public Var tack(Var momentum,Var hull,Var course)
	{
		momentum=tobool(momentum);hull=toint(hull);course=tofloat(course);
		Var c=settle(12.0,course,40.0,hull);
		Var name=(hull==2?((Var)("Schoner: ")):((Var)""));
		Var done=-1.0;
		if(!T(momentum)){
			{Var t19_=c.r;t19_.vel=Vector2.ZERO;}
			{Var t20_=c.r;t20_.omega=0.0;}
		}
		c.r.maneuver(1,c.s.yaw);
		Var crossed=false;
		Var astern=false;
		Var recovery=false;
		Var last=c.s.yaw;
		for(long _i=0,_ie=4200;_i<_ie;_i++){
			Var i=_i;
			// Schratsegler: nach dem Fehlschlag (Crew meldet Rückfall) fällt der Rudergänger auf den alten Kurs ab.
			// Rahsegler: die Crew stellt die Rahen back und treibt den Bug herum, das Ruder bleibt gelegt.
			helm(c,(T(recovery)&&!T(momentum)&&hull<3?course:-course));
			if(T(momentum)&&c.s.speed<0.7){{Var t21_=c.r;t21_.order=(c.s.speed<(-0.15)?((Var)0.46):((Var)0.0));}}
			tick(c);
			if(last>0&&c.s.yaw<=0&&absf(c.s.yaw)<0.4)crossed=true;
			if(last<0&&c.s.yaw>=0&&absf(c.s.yaw)<0.4)crossed=false;
			if(absf(c.s.yaw)>2.8)astern=true;
			if(c.r.task==4)recovery=true;
			if(T(crossed)&&done<0&&absf(angle_difference(c.s.yaw,deg_to_rad(-course)))<deg_to_rad(8.0))done=i/60.0;
			last=c.s.yaw;
		}
		if(T(momentum)){
			check(name+((Var)("Wende mit Schwung: Bug geht durch Nord auf %.0f°"))%(360.0-course),T(crossed)&&!T(astern)&&absf(angle_difference(c.s.yaw,deg_to_rad(-course)))<deg_to_rad(8.0)&&c.s.speed>1.5,((Var)("Kurs %.0f°, Fahrt %.2f m/s, neuer Kurs nach %.1f s"))%A(deg(c.s.yaw),c.s.speed,done));
		}
		else{
			check(name+"Wende ohne Schwung scheitert, Crew fällt wieder ab",!T(crossed)&&T(recovery)&&c.s.yaw>0&&c.s.speed>0.4,((Var)("Kurs %.0f°, Fahrt %.2f m/s, Rückfall=%s"))%A(deg(c.s.yaw),c.s.speed,recovery));
		}
		return tofloat(done);
	}

	public Var jibe()=>jibe(((Var)3));
	public Var jibe(Var hull)
	{
		hull=toint(hull);
		Var c=settle(12.0,120.0,40.0,hull);
		c.r.maneuver(2,c.s.yaw);
		Var stern=false;
		Var bow=false;
		for(long _i=0,_ie=4200;_i<_ie;_i++){
			Var i=_i;
			helm(c,240.0);
			tick(c);
			if(absf(c.s.yaw)>PI-0.3)stern=true;
			if(absf(c.s.yaw)<0.5)bow=true;
		}
		check((hull==2?((Var)("Schoner: ")):((Var)""))+"Halse: Heck geht durch den Wind auf 240°",T(stern)&&!T(bow)&&absf(angle_difference(c.s.yaw,deg_to_rad(240.0)))<deg_to_rad(8.0)&&c.s.speed>2.0,((Var)("Kurs %.0f°, Fahrt %.2f m/s"))%A(deg(c.s.yaw),c.s.speed));
		return default;
	}

	public Var heave_to()=>heave_to(((Var)3));
	public Var heave_to(Var hull)
	{
		hull=toint(hull);
		Var c=settle(12.0,75.0,60.0,hull);
		Var before=c.r.way;
		c.r.maneuver(3,c.s.yaw);
		Var mean=0.0;
		for(long _i=0,_ie=3600;_i<_ie;_i++){
			Var i=_i;
			{Var t22_=c.r;t22_.order=-0.42;}
			tick(c);
			if(i>=1800)mean+=c.r.way/1800.0;
		}
		check((hull==2?((Var)("Schoner: ")):((Var)""))+"Beidrehen: langsame Drift statt Stopp per Befehl",mean<before*0.6&&mean>0.02&&T(finite(c.r)),((Var)("vorher %.2f m/s, beigedreht %.2f m/s"))%A(before,mean));
		return default;
	}

	// Rückwärtsfahrt: backgestellte Rahsegel treiben achteraus, gleicher Ruderausschlag dreht andersherum.
	public Var sternway()
	{
		Var c=make(0.0,3);
		{Var t23_=c.r;t23_.air=wind_from(0.0,12.0);}
		Var least=0.0;
		for(long _i=0,_ie=2400;_i<_ie;_i++){
			Var i=_i;
			{Var t24_=c.s;t24_.yaw=0.0;}
			{Var t25_=c.r;t25_.omega=0.0;}
			tick(c);
			least=minf(least,c.s.speed);
		}
		check("Rückwärtsfahrt: backstehende Rahsegel treiben achteraus, kein Vortrieb gegen den Wind",least<(-0.5)&&c.s.speed<0.0,((Var)("Bug fest auf 000°: min Fahrt voraus %.2f m/s, Ende %.2f m/s"))%A(least,c.s.speed));
		Var turn=A();
		foreach(Var v in Iter(A(2.5,-2.5))){
			Var k=make(0.0,0);
			{Var t26_=k.r;t26_.air=Vector2.ZERO;}
			{Var t27_=k.r;t27_.vel=SimBook.fwd(0.0)*v;}
			{Var t28_=k.r;t28_.rudder=0.4;}
			{Var t29_=k.r;t29_.order=0.4;}
			run(k,1.5);
			turn.append(k.r.omega);
		}
		check("Ruder kehrt bei Rückwärtsfahrt die Drehrichtung um",turn[0]*turn[1]<0.0&&absf(turn[1])>0.002,((Var)("ω voraus %.4f, achteraus %.4f"))%turn);
		return default;
	}

	// Reffen in der Böe senkt die Last; Crew braucht dafür Zeit.
	public Var gust_reef()
	{
		Var c=settle(12.0,90.0,90.0);
		Var calm_load=c.r.load_;
		{Var t30_=c.r;t30_.air=wind_from(0.0,24.0);}
		run(c,3.0,Lam(_q2=>{Var _i=Arg(_q2,0);helm(c,90.0);return default;}));
		Var gust=c.r.load_;
		{Var t31_=c.s;t31_.sail_=1;}
		run(c,0.5,Lam(_q5=>{Var _i2=Arg(_q5,0);helm(c,90.0);return default;}));
		Var early=c.r.area_[1];
		run(c,40.0,Lam(_q8=>{Var _i3=Arg(_q8,0);helm(c,90.0);return default;}));
		check("Böe: Überlast früh erkennbar",gust>calm_load*2.0,((Var)("Last %.2f → %.2f"))%A(calm_load,gust));
		check("Reffen braucht Zeit und senkt die Last",early>0.6&&c.r.area_[1]<0.35&&c.r.load_<gust*0.6,((Var)("Fläche nach 0,5 s %.2f, nach 40 s %.2f · Last %.2f"))%A(early,c.r.area_[1],c.r.load_));
		return default;
	}

	public Var coasting()
	{
		Var c=settle(12.0,90.0,90.0);
		Var v0=c.s.speed;
		{Var t32_=c.s;t32_.sail_=0;}
		Var start=c.s.p;
		run(c,8.0,Lam(_q3=>{Var _i=Arg(_q3,0);helm(c,90.0);return default;}));
		Var v8=c.s.speed;
		run(c,172.0,Lam(_q6=>{Var _i2=Arg(_q6,0);helm(c,90.0);return default;}));
		Var glide=c.s.p.distance_to(start);
		check("Ausgleiten nach dem Bergen",v8>v0*0.45&&glide>25.0&&c.r.way<0.9,((Var)("%.2f → %.2f m/s nach 8 s, %.0f m Weg, %.2f m/s nach 3 min"))%A(v0,v8,glide,c.r.way));
		return default;
	}

	// Passive Widerstände erzeugen relativ zum Wasser keine Energie.
	public Var energy()
	{
		Var c=make(0.0,0);
		{Var t33_=c.r;t33_.air=Vector2.ZERO;}
		{Var t34_=c.r;t34_.current=Vec2(0.4,0.2);}
		{Var t35_=c.r;t35_.vel=c.r.current+Vec2(1.0,-3.0);}
		{Var t36_=c.r;t36_.omega=0.06;}
		{Var t37_=c.r;t37_.rudder=0.3;}
		{Var t38_=c.r;t38_.order=0.3;}
		Var worst=-INF;
		Var e=_kinetic(c);
		for(long _i=0,_ie=3600;_i<_ie;_i++){
			Var i=_i;
			tick(c);
			Var n=_kinetic(c);
			worst=maxf(worst,n-e);
			e=n;
		}
		check("Passive Kräfte entziehen nur Energie",worst<=1e-6,((Var)("max ΔE pro Schritt %.6f J"))%worst);
		return default;
	}

	public Var _kinetic(Var c)
	{
		Var rel=c.r.vel-c.r.current;
		return tofloat(0.5*c.r.mass*rel.length_squared()+0.5*c.r.inertia.z*c.r.omega*c.r.omega);
	}

	public Var anchor_shallow()
	{
		Var c=make(20.0,0);
		{Var t39_=c.r;t39_.air=wind_from(0.0,12.0);}
		{Var t40_=c.r;t40_.depth=6.0;}
		{Var t41_=c.r;t41_.vel=SimBook.fwd(c.s.yaw)*0.5;}
		c.r.start_winch(c.s);
		Var held=0.0;
		Var far=0.0;
		Var swing=A(INF,-INF);
		for(long _i=0,_ie=7200;_i<_ie;_i++){
			Var i=_i;
			{Var t42_=c.r;t42_.order=0.0;}
			tick(c);
			held=maxf(held,c.r.secure);
			far=maxf(far,c.s.p.distance_to(c.r.bottom));
			if(i>3600){
				swing[0]=minf(swing[0],rad_to_deg(c.s.yaw));
				swing[1]=maxf(swing[1],rad_to_deg(c.s.yaw));
			}
		}
		check("Ankern in 6 m: Anker fällt, greift und hält",T(c.s.anchor)&&held>=4.0&&far<c.r.spec.rode+c.r.spec.length_,((Var)("Halt %.0f s, max Abstand %.1f m, Leine %.1f m"))%A(held,far,c.r.line_length));
		check("Ankern: Schiff schwojt mit dem Bug in den Wind",absf(angle_difference(c.s.yaw,0.0))<deg_to_rad(40.0),((Var)("Kurs %.0f°, Schwojbereich %.0f° … %.0f°"))%A(deg(c.s.yaw),swing[0],swing[1]));
		return default;
	}

	public Var anchor_deep()
	{
		Var c=make(0.0,0);
		{Var t43_=c.r;t43_.air=Vector2.ZERO;}
		{Var t44_=c.r;t44_.depth=60.0;}
		c.r.start_winch(c.s);
		Var paid=0.0;
		for(long _i=0,_ie=3600;_i<_ie;_i++){
			Var i=_i;
			tick(c);
			paid=maxf(paid,c.r.line_length);
		}
		check("Ankern in 60 m: Anker erreicht den Grund nicht, Winde holt ein",!T(c.s.anchor)&&c.s.winch==0.0&&c.r.line_length==0.0&&absf(paid-c.r.spec.rode)<0.2,((Var)("max Leine %.1f m von %.1f m"))%A(paid,c.r.spec.rode));
		return default;
	}

	public Var anchor_drag()
	{
		Var c=make(0.0,0);
		{Var t45_=c.r;t45_.air=wind_from(0.0,8.0);}
		{Var t46_=c.r;t46_.depth=5.0;}
		c.r.start_winch(c.s);
		run(c,30.0);
		Var spot=c.r.bottom;
		{Var t47_=c.r;t47_.air=wind_from(0.0,45.0);}
		{Var t48_=c.s;t48_.sail_=3;}
		Var dragged=false;
		for(long _i=0,_ie=3600;_i<_ie;_i++){
			Var i=_i;
			tick(c);
			dragged=T(dragged)||T(c.r.dragging);
		}
		check("Anker kann bei Überlast schleppen",T(c.s.anchor)&&T(dragged)&&c.r.bottom.distance_to(spot)>1.0,((Var)("Anker versetzt %.1f m"))%c.r.bottom.distance_to(spot));
		return default;
	}

	public Var long_run()
	{
		Var c=make(200.0,3);
		Var rng=(Var)new RandomNumberGenerator();
		rng.seed=4711;
		Var ok=true;
		Var top=0.0;
		Var roll=0.0;
		for(long _i=0,_ie=108000;_i<_ie;_i++){
			Var i=_i;
			Var t=i*SimSailing.STEP;
			{Var t49_=c.r;t49_.air=wind_from(30.0+25.0*sin(t*0.013),18.0+12.0*sin(t*0.05)+4.0*sin(t*0.71));}
			{Var t50_=c.r;t50_.current=Vec2(0.3*sin(t*0.002),0.2);}
			{Var t51_=c.r;t51_.swell=2.2;}
			if(i%120==0){
				{Var t52_=c.r;t52_.order=rng.randf_range(-0.61,0.61);}
				if(i%3600==0){{Var t53_=c.s;t53_.sail_=rng.randi_range(0,3);}}
				if(i%7200==0)c.r.maneuver(rng.randi_range(1,3),c.s.yaw);
				{Var t54_=c.r;t54_.trim_input=rng.randi_range(-1,1);}
			}
			tick(c);
			top=maxf(top,c.r.vel.length());
			roll=maxf(roll,absf(c.r.roll_));
			if(i%60==0&&(!T(finite(c.r))||absf(c.r.height_)>5.0)){
				ok=false;
				break;
			}
		}
		check("Langlauf 30 min Sturm: stabil, keine ungültigen Werte",T(ok)&&top<14.0&&roll<0.69,((Var)("max %.1f m/s, max Krängung %.0f°"))%A(top,rad_to_deg(roll)));
		return default;
	}

	// Kollision mit Land und Wiederaufnahme der Steuerung über die Seeschicht (SimSea.cs/SimVoyage.cs).
	public Var collision_and_resume()
	{
		Var net=(Var)NetChannel.New();
		net.train("Mara",LOOK,4);
		Var sea=net.sea;
		Var s=sea.fleet[1];
		Var island=sea.world.islands[1];
		sea.command(1,"helm");
		s.p=island.p-Vec2(0,island.r+40.0);
		s.yaw=PI;
		s.sail_=3;
		s.body.set_area(3);
		{Var t55_=s.body;t55_.area_=A(1.0,1.0,1.0,1.0);}
		{Var t56_=s.body;t56_.vel=SimBook.fwd(PI)*3.0;}
		Var inside=false;
		Var bumped=false;
		for(long _i=0,_ie=3600;_i<_ie;_i++){
			Var i=_i;
			sea.set_input(1,Vector2.ZERO,0,0);
			sea.update(SimSailing.STEP);
			if(!T(sea._ship_clear(s.p,s.yaw,3,s.body.draft)))inside=true;
			if(s.last_bump>0)bumped=true;
			if(T(bumped)&&i>600)break;
		}
		check("Kollision: Rumpf dringt nicht in Land ein",T(bumped)&&!T(inside)&&T(finite(s.body)),((Var)("Stoß=%s, Fahrt %.2f m/s"))%A(bumped,s.body.vel.length()));
		Var u=sea.players[1];
		sea.command(1,"helm");
		Var released=s.pilot==0&&!T(u.helm_);
		Var before=s.body.order;
		for(long _i2=0,_i2e=30;_i2<_i2e;_i2++){
			Var i2=_i2;
			sea.set_input(1,Vec2(1,0),0,0);
			sea.update(SimSailing.STEP);
		}
		Var ignored=absf(s.body.order-before)<1e-6;
		sea.command(1,"helm");
		Var back=s.pilot==1&&T(u.helm_);
		Var gap=s.p.distance_to(island.p);
		for(long _i3=0,_i3e=3600;_i3<_i3e;_i3++){
			Var i3=_i3;
			Var dir=Vec2(0,(s.sail_>(-1)?((Var)1):((Var)0)));
			sea.set_input(1,dir,0,0);
			sea.update(SimSailing.STEP);
		}
		check("Ruder freigeben und wieder übernehmen",T(released)&&T(ignored)&&T(back),((Var)("frei=%s Eingaben ignoriert=%s zurück=%s"))%A(released,ignored,back));
		check("Nach Grundberührung wieder frei: Segel bergen, achteraus pullen",s.p.distance_to(island.p)>gap+5.0&&T(finite(s.body)),((Var)("Abstand %.0f → %.0f m"))%A(gap,s.p.distance_to(island.p)));
		net.close();
		return default;
	}

	// Ruderrechte zwischen zwei Spielern, Figur auf Deck, Absprung.
	public Var helm_rights()
	{
		Var sea=(Var)SimSea.New(1877);
		Var a=sea.join(1,"qa-sail-1","Mara",LOOK);
		Var b=sea.join(2,"qa-sail-2","Jona",LOOK);
		foreach(Var _u in Iter(A(a,b))){
			Var u=_u;
			{Var t57_=u.d;t57_.build_=SimBook.BUILT;}
			{Var t58_=u.d;t58_.hull_=3;}
			u.respawn=0;
		}
		b.crew_=1;
		a.crew_=1;
		Var ship=sea.fleet[1];
		ship.body=(Var)SimSailing.New(3);
		ship.anchor=false;
		ship.line_=false;
		ship.p=sea.world.islands[1].p+Vec2(0,sea.world.islands[1].r+260.0);
		ship.yaw=PI/2;
		sea.board(a,1,true);
		sea.board(b,1,false);
		Var first=ship.pilot==1&&T(a.helm_);
		sea.take_helm(b);
		Var blocked=ship.pilot==1&&!T(b.helm_);
		sea.take_helm(a);
		sea.take_helm(b);
		Var swapped=ship.pilot==2&&T(b.helm_)&&!T(a.helm_);
		check("Ruder: keine Doppelbelegung, Übergabe",T(first)&&T(blocked)&&T(swapped),((Var)("erst=%s gesperrt=%s übergeben=%s"))%A(first,blocked,swapped));
		{Var t59_=ship.body;t59_.vel=SimBook.fwd(ship.yaw)*3.0;}
		{Var t60_=ship.body;t60_.omega=0.05;}
		a.local_=Vec2(0.6,2.0);
		Var drift_=0.0;
		for(long _i=0,_ie=300;_i<_ie;_i++){
			Var i=_i;
			sea.set_input(1,Vector2.ZERO,0,0);
			sea.set_input(2,Vector2.ZERO,0,0);
			{Var t61_=ship.body;t61_.order=0.3;}
			sea.update(SimSailing.STEP);
			drift_=maxf(drift_,a.p.distance_to(ship.p+a.local_.rotated(ship.yaw)));
		}
		check("Figur steht auf fahrendem, drehendem Deck ohne Rutschen",drift_<1e-3&&a.local_.distance_to(Vec2(0.6,2.0))<1e-4,((Var)("Abweichung %.6f m"))%drift_);
		Var side=SimBook.fwd(ship.yaw+PI/2);
		a.local_=Vec2(SimBook.WIDTH[3]*0.45,0.0);
		Var walk=Vector2.ZERO;
		Var deck=Vector2.ZERO;
		Var jumped=false;
		for(long _i2=0,_i2e=120;_i2<_i2e;_i2++){
			Var i2=_i2;
			walk=a.v;
			deck=SimSailing.point_velocity(ship.body.vel,ship.body.omega,a.p-ship.p);
			sea.set_input(1,side,0,sea.RUN);
			sea.update(SimSailing.STEP);
			if(a.deck==0){
				jumped=true;
				break;
			}
		}
		Var gained=a.v-walk;
		check("Absprung: Deckgeschwindigkeit genau einmal übergeben",T(jumped)&&gained.distance_to(deck)<1.6,((Var)("übernommen %s, Deckpunkt %s"))%A(gained,deck));
		sea.leave(2);
		check("Verbindungsabbruch gibt das Ruder frei",ship.pilot==0,((Var)("pilot=%d"))%ship.pilot);
		return default;
	}

	// 30, 60 und 144 Bilder pro Sekunde: dieselben zeitgestempelten Eingaben, fester Physikschritt.
	public Var framerates()
	{
		// a) Eingaben nach Zeitstempel je Physikschritt: Ergebnis muss bitgleich sein.
		Var @base=_replay(60,true);
		foreach(Var fps in Iter(A(30,144,60))){
			Var r=_replay(fps,true);
			check(((Var)("Zeitgestempelte Eingaben %d fps = 60 fps (bitgleich)"))%fps,r.p==@base.p&&r.v==@base.v&&r.yaw==@base.yaw&&T(r.finite_),((Var)("p=%s Kurs=%.4f°"))%A(r.p,deg(r.yaw)));
		}
		// b) Eingaben wie im Client nur zu Bildbeginn abgetastet: Abweichung nur durch Abtastraster.
		Var @ref=_replay(60,false);
		foreach(Var fps2 in Iter(A(30,144))){
			Var r2=_replay(fps2,false);
			Var dp=r2.p.distance_to(@ref.p);
			Var dv=r2.v.distance_to(@ref.v);
			Var dy=absf(rad_to_deg(angle_difference(r2.yaw,@ref.yaw)));
			check(((Var)("Bildabgetastet %d fps gegen 60 fps nach 120 s (Toleranz 2 m · 0,05 m/s · 1°)"))%fps2,dp<2.0&&dv<0.05&&dy<1.0&&T(r2.finite_),((Var)("Δp=%.3f m Δv=%.4f m/s Δkurs=%.3f°"))%A(dp,dv,dy));
		}
		return default;
	}

	// [von s, bis s, Richtung, Maske, Kommando]  Kommando "center" = Ruder mittschiffs (rig 0).
	// Netzsnapshot: entfernte fremde Schiffe mit reduzierten Daten, Darstellungsfelder identisch.
	public Var wire_lod()
	{
		Var Wire=script(typeof(NetWire));
		Var sea=(Var)SimSea.New(1877);
		Var a=sea.join(1,"qa-lod-1","Mara",LOOK);
		Var b=sea.join(2,"qa-lod-2","Jona",LOOK);
		Var @base=sea.world.islands[1].p+Vec2(0,sea.world.islands[1].r+300.0);
		foreach(Var _u in Iter(A(a,b))){
			Var u=_u;
			{Var t62_=u.d;t62_.build_=SimBook.BUILT;}
			{Var t63_=u.d;t63_.hull_=3;}
			Var ship=sea.fleet[u.id];
			ship.body=(Var)SimSailing.New(3);
			ship.anchor=false;
			ship.p=@base+Vec2((u.id-1)*150.0,0.0);
			sea.board(u,u.id,true);
			ship.sail_=3;
		}
		for(long _i=0,_ie=300;_i<_ie;_i++){
			Var i=_i;
			sea.set_input(1,Vector2.ZERO,0,0);
			sea.set_input(2,Vector2.ZERO,0,0);
			sea.update(SimSailing.STEP);
		}
		Var raw=Wire.local_state(sea,a);
		Var bytes=Wire.pack(raw);
		Var st=Wire.unpack(bytes,1);
		Var far=st.ships[2].rig;
		Var near=st.ships[1].rig;
		Var same=true;
		foreach(Var key in Iter(A("trim","area","pressure"))){
			for(long _j=0,_je=4;_j<_je;_j++){
				Var j=_j;
				same=T(same)&&absf(far[key][j]-((raw.ships[2].rig)[key])[j])<0.01;
			}
		}
		same=T(same)&&far.vel.distance_to((raw.ships[2].rig).vel)<0.01&&absf(far.roll_-(raw.ships[2].rig).roll_)<0.001;
		{Var t64_=raw.ships[2];t64_.far=false;}
		Var full=Wire.pack(raw).size();
		check("Netzsnapshot: fernes Schiff reduziert, Darstellungsdaten gleich",T(far.far)&&!T(near.far)&&T(same)&&full-bytes.size()==Wire.SHIP-Wire.SHIP_FAR,((Var)("%d B statt %d B, fern=%s nah=%s"))%A(bytes.size(),full,far.far,near.far));
		return default;
	}

	public Var _replay(Var fps,Var stamped)
	{
		fps=toint(fps);stamped=tobool(stamped);
		Var net=(Var)NetChannel.New();
		net.train("Mara",LOOK,4);
		Var sea=net.sea;
		Var s=sea.fleet[1];
		sea.command(1,"helm");
		Var frame=1.0/fps;
		Var clock=0.0;
		Var acc=0.0;
		Var ticks=0;
		Var ok=true;
		Var done=D();
		Var seen=A(Vector2.ZERO,0);
		while(ticks<7200){
			if(!T(stamped))seen=_sample(clock,done,sea);
			clock+=frame;
			acc+=frame;
			Var steps=0;
			while(acc>=SimSailing.STEP-1e-9&&steps<8&&ticks<7200){
				if(T(stamped))seen=_sample(ticks*SimSailing.STEP,done,sea);
				sea.set_input(1,seen[0],0,seen[1]);
				sea.update(SimSailing.STEP);
				acc-=SimSailing.STEP;
				ticks+=1;
				steps+=1;
			}
			if(!T(finite(s.body)))ok=false;
		}
		Var @out=D("p",s.p,"v",s.body.vel,"yaw",s.yaw,"finite",ok);
		net.close();
		return @out;
	}

	public Var _sample(Var t,Var done,Var sea)
	{
		t=tofloat(t);
		Var dir=Vector2.ZERO;
		Var mask=0;
		foreach(Var i in Iter(SCRIPT.size())){
			Var e=SCRIPT[i];
			if(e[4]!=""){
				if(t>=e[0]-1e-9&&!T(done.has(i))){
					done[i]=true;
					sea.command(1,"rig",0);
				}
			}
			else if(t>=e[0]-1e-9&&t<e[1]-1e-9){
				dir+=e[2];
				mask|=e[3];
			}
		}
		return A(dir,mask);
	}
}
}
