#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Festfahren und Kurshalten (SimVoyage.cs: steer, _grounding, _ease_off, release). Start: python Unity/Tools/Test.py grounding   · Exit-Code = Anzahl Fehlschläge. 1. Ein Schiff, das schon in seiner Lage aufsitzt (mehr Tiefgang durch Ladung), friert nicht ein, sondern gleitet ins freie Wasser und lässt sich danach wieder segeln. 2. Am Ufer anliegend darf der Bug auf der Stelle wegdrehen.</summary>
public sealed class TestGrounding : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,4,0,0,1,0,2);
	public Var fails=0;
	public Var count=0;

	public TestGrounding()
	{
	}
	public static TestGrounding New(){var o=new TestGrounding();o._init();return o;}

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		count+=1;
		print((T(ok)?((Var)("PASS  ")):((Var)("FAIL  ")))+name+"   "+str(info));
		if(!T(ok))fails+=1;
		return default;
	}

	public Var fresh(Var hull)
	{
		hull=toint(hull);
		Var sea=(Var)SimSea.New(1877);
		Var u=sea.join(1,"qa-grounding","Mara",LOOK);
		{Var t1_=u.d;t1_.hull_=hull;}
		{Var t2_=u.d;t2_.assist=true;}
		sea.finish_build(u.id);
		sea.spawn_boat(u,0);
		Var ship=sea.fleet[u.id];
		u.deck=ship.id;
		u.p=ship.p;
		u.y=SimBook.DECK;
		return A(sea,u,ship);
	}

	public Var run(Var sea,Var seconds)=>run(sea,seconds,callable());
	public Var run(Var sea,Var seconds,Var every)
	{
		seconds=tofloat(seconds);
		foreach(Var i in Iter(toint(round(seconds*60.0)))){
			if(T(every.is_valid()))every.call();
			sea.update(1.0/60.0);
		}
		return default;
	}

	// Sucht nahe am Kai eine Lage, die leer frei ist, mit voller Ladung aber aufsitzt.
	public Var shallow_spot(Var sea,Var ship,Var hull,Var light,Var heavy)
	{
		hull=toint(hull);light=tofloat(light);heavy=tofloat(heavy);
		Var dock=sea.world.dock(0);
		for(long _ring=4,_ringe=60;_ring<_ringe;_ring+=2){
			Var ring=_ring;
			for(long _i=0,_ie=24;_i<_ie;_i++){
				Var i=_i;
				Var p=dock+Vector2.UP.rotated(TAU*i/24.0)*ring;
				if(T(sea._ship_clear(p,ship.yaw,hull,light))&&sea._grounding(p,ship.yaw,hull,heavy)>0.05)return p;
			}
		}
		return Vector2.INF;
	}

	public Var _init()
	{
		// --- 1. Festgefahren durch Ladung ---------------------------------------------------------
		Var a=fresh(1);
		Var sea=a[0];
		Var u=a[1];
		Var ship=a[2];
		Var r=ship.body;
		ship.anchor=false;
		r.prepare(ship,u.d);
		Var light=r.draft;
		foreach(Var i in Iter(u.d.hold_.size())){{Var t3_=u.d.hold_;t3_[i]=40;}}
		r.prepare(ship,u.d);
		Var heavy=r.draft;
		check("Ladung erhöht den Tiefgang",heavy>light+0.05,((Var)("%.2f -> %.2f m"))%A(light,heavy));
		Var spot=shallow_spot(sea,ship,u.d.hull_,light,heavy);
		check("Flache Stelle am Kai gefunden",spot!=Vector2.INF,str(spot));
		if(spot!=Vector2.INF){
			ship.p=spot;
			Var start=ship.p;
			sea.take_helm(u);
			run(sea,12.0);
			Var depth=sea._grounding(ship.p,ship.yaw,u.d.hull_,r.draft);
			check("Aufsitzendes Schiff gleitet frei",depth<=0.0&&ship.p.distance_to(start)>0.05,((Var)("Tiefe %.2f m, versetzt %.1f m"))%A(depth,ship.p.distance_to(start)));
			check("Freigleiten ohne Sprung",ship.p.distance_to(start)<20.0,((Var)("%.1f m"))%ship.p.distance_to(start));
			// Danach wieder fahrbar: Segel setzen, Schiff bewegt sich und bleibt frei.
			Var before=ship.p;
			u.mask=SimSea.COMFORT;
			run(sea,6.0,Lam(_q12=>{
				u.input_=Vec2(0,-1);
				u.stamp_=sea.age;
				return default;}));
			u.input_=Vector2.ZERO;
			run(sea,6.0,Lam(_q13=>{u.stamp_=sea.age;return default;}));
			check("Nach dem Freikommen wieder segelbar",ship.p.distance_to(before)>2.0&&T(sea._ship_clear(ship.p,ship.yaw,u.d.hull_,r.draft)),((Var)("%.1f m"))%ship.p.distance_to(before));
		}
		// --- 2. Am Ufer anliegend wegdrehen -------------------------------------------------------
		a=fresh(0);
		sea=a[0];
		u=a[1];
		ship=a[2];
		ship.anchor=false;
		sea.take_helm(u);
		// Bug genau aufs Land richten und anlegen lassen, bis er aufläuft.
		Var land=Vector2.INF;
		Var island=sea.world.islands[sea.world.at(sea.world.dock(0))];
		land=island.p;
		ship.yaw=SimBook.heading(ship.p.direction_to(land));
		ship.sail_=1;
		ship.body.set_area(1);
		u.mask=SimSea.COMFORT;
		Var bumped=false;
		for(long _i2=0,_i2e=900;_i2<_i2e;_i2++){
			Var i2=_i2;
			u.input_=Vector2.ZERO;
			u.stamp_=sea.age;
			Var last=ship.last_bump;
			sea.update(1.0/60.0);
			if(ship.last_bump!=last){
				bumped=true;
				break;
			}
		}
		check("Schiff läuft aufs Ufer",bumped);
		Var yaw0=ship.yaw;
		ship.sail_=0;
		ship.body.set_area(0);
		run(sea,4.0,Lam(_q21=>{
			u.input_=Vec2(1,0);
			u.mask=SimSea.COMFORT;
			u.stamp_=sea.age;
			return default;}));
		Var turned=absf(angle_difference(yaw0,ship.yaw));
		check("Am Ufer: Bug dreht weg",turned>0.5,((Var)("%.2f rad"))%turned);
		// --- 3. Kurshalten ohne Rudergänger ------------------------------------------------------
		a=fresh(1);
		sea=a[0];
		u=a[1];
		ship=a[2];
		ship.anchor=false;
		sea.take_helm(u);
		// Frei auf See setzen, mit Fahrt.
		ship.p=Vec2(0,0);
		for(long _tries=0,_triese=400;_tries<_triese;_tries++){
			Var tries=_tries;
			Var p=Vec2(sea.rng.randf_range(-3000,3000),sea.rng.randf_range(-3000,3000));
			if(sea.world.at(p)==(-1)){
				ship.p=p;
				break;
			}
		}
		u.p=ship.p;
		ship.yaw=0.7;
		ship.sail_=2;
		ship.body.set_area(2);
		u.mask=SimSea.COMFORT;
		run(sea,8.0,Lam(_q26=>{
			u.input_=Vector2.ZERO;
			u.stamp_=sea.age;
			return default;}));
		Var course=ship.yaw;
		sea.take_helm(u);
		check("Ruder losgelassen",!T(u.helm_)&&ship.pilot==0);
		Var worst=0.0;
		Var from=ship.p;
		run(sea,25.0,Lam(_q30=>{worst=maxf(worst,absf(angle_difference(course,ship.yaw)));return default;}));
		check("Wache hält den Kurs",worst<0.12&&ship.p.distance_to(from)>20.0,((Var)("Abweichung %.3f rad, Strecke %.0f m"))%A(worst,ship.p.distance_to(from)));
		u.deck=0;
		run(sea,0.5);
		check("Niemand an Bord: kein Kurshalten",is_nan(ship.body.keep));
		print(((Var)("GROUNDING %s checks=%d fails=%d"))%A((fails==0?((Var)"PASS"):((Var)"FAIL")),count,fails));
		quit(fails);
		return default;
	}
}
}
