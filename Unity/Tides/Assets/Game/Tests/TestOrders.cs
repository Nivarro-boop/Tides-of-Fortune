#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Spoken orders to the crew: understanding sentences and carrying them out in the world.</summary>
public sealed class TestOrders : SceneTree
{
	public static readonly Var LOOK=A(1,1,4,0,0,1,0,2);
	int fails;
	public static TestOrders New(){var o=new TestOrders();o._init();return o;}

	void Check(string name,bool ok,string info="")
	{
		print((ok?"PASS  ":"FAIL  ")+name+"   "+info);
		if(!ok)fails++;
	}

	void Words()
	{
		var list=new (string said,int what,int value)[]{
			("Segel setzen!",SimOrders.MORE,0),("Setzt die Segel",SimOrders.MORE,0),("Hisst die Segel, wir fahren los",SimOrders.MORE,0),("Mehr Segel",SimOrders.MORE,0),("Schneller!",SimOrders.MORE,0),
			("Alle Segel setzen",SimOrders.FULL,0),("Volle Fahrt voraus",SimOrders.FULL,0),("Volle Kraft",SimOrders.FULL,0),("Halbe Fahrt",SimOrders.HALF,0),
			("Weniger Segel",SimOrders.LESS,0),("Langsamer",SimOrders.LESS,0),("Segel einholen",SimOrders.STRIKE,0),("Holt die Segel ein!",SimOrders.STRIKE,0),("Alle Segel runter",SimOrders.STRIKE,0),("Stopp!",SimOrders.STRIKE,0),("Bergt die Segel",SimOrders.STRIKE,0),
			("Anker werfen",SimOrders.DROP,0),("Werft den Anker!",SimOrders.DROP,0),("Wir ankern hier",SimOrders.DROP,0),("Anker lichten",SimOrders.WEIGH,0),("Holt den Anker ein",SimOrders.WEIGH,0),("Anker hoch!",SimOrders.WEIGH,0),
			("Leinen los",SimOrders.CAST,0),("Ablegen!",SimOrders.CAST,0),("Legt ab",SimOrders.CAST,0),("Festmachen",SimOrders.MOOR,0),("Macht das Schiff fest",SimOrders.MOOR,0),("Leg an",SimOrders.MOOR,0),
			("Klar zur Wende",SimOrders.TACK,0),("Halse!",SimOrders.GYBE,0),("Beidrehen",SimOrders.HEAVE,0),
			("Kurs Nord",SimOrders.COURSE,0),("Kurs Nordost",SimOrders.COURSE,45),("Fahrt nach Osten",SimOrders.COURSE,90),("Kurs Süd-West",SimOrders.COURSE,225),("Richtung Westen bitte",SimOrders.COURSE,270),("Kurs Süden",SimOrders.COURSE,180),("Nach Nordosten",SimOrders.COURSE,45),("Dreh nach Nordwesten",SimOrders.COURSE,315),("Ostwärts",SimOrders.COURSE,90),
			("Backbord!",SimOrders.PORT,30),("20 Grad Steuerbord",SimOrders.STARBOARD,20),("Hart Backbord",SimOrders.PORT,80),("Etwas nach rechts",SimOrders.STARBOARD,12),("Kurs halten",SimOrders.STEADY,0),("Geradeaus",SimOrders.STEADY,0),
			("Feuer!",SimOrders.FIRE,0),("Feuer Backbord",SimOrders.FIRE_PORT,0),("Breitseite Steuerbord",SimOrders.FIRE_STARBOARD,0),("Schießt nach links",SimOrders.FIRE_PORT,0),
			("Repariert das Schiff",SimOrders.REPAIR,0),("Flickt das Leck",SimOrders.REPAIR,0),("Ich bin verletzt",SimOrders.HEAL,0),("Lagebericht",SimOrders.REPORT,0),("Wie steht es um das Schiff?",SimOrders.REPORT,0),("Wo ist der Feind?",SimOrders.ENEMY,0),
			("Fahr zum Ziel",SimOrders.GOAL,0),("Kurs auf den Wegpunkt",SimOrders.GOAL,0),("Ich übernehme das Ruder",SimOrders.HELM,0),
			("Nicht feuern!",0,1),("Kein Anker",0,1),("Hallo zusammen",0,0),("Wie geht es dir?",0,0),("Erzähl einen Witz",0,0),("",0,0),
			// Slightly misheard.
			("Siege einholen.",SimOrders.STRIKE,0),("Sägel setzen",SimOrders.MORE,0),("Lernen los!",SimOrders.CAST,0),("Leihen los",SimOrders.CAST,0),("Wände!",SimOrders.TACK,0),("Halsen",SimOrders.GYBE,0),("Anger werfen",SimOrders.DROP,0),("Kurz Nord",SimOrders.COURSE,0),
			("Bagbord",SimOrders.PORT,30),("Steuerboot",SimOrders.STARBOARD,30),("Fäuer!",SimOrders.FIRE,0),("Lagerbericht",SimOrders.REPORT,0),("Fest machen",SimOrders.MOOR,0),
			// Small talk stays small talk.
			("Hallo!",0,0),("Danke",0,0),("Frohes Fest!",0,0),("Frohe Weihnachten",0,0),("Wunderbar",0,0),("Verstanden",0,0),("Das ist lecker",0,0),("Frohen Heiligabend",0,0),("Nimm die Nordstern",0,0),("Wo ist das Lager?",0,0),("Schönes Feuerwerk",0,0),("Meine Weste ist nass",0,0),("Hervorragend",0,0),("Entschuldigung",0,0),("Hast du Hunger?",0,0),("Danke dir",0,0),("Guten Morgen",0,0),("Wer bist du?",0,0),("Singt ein Lied",0,0),("Wie ist das Wetter?",0,0),("Nein",0,0),("Ja",0,0),("Gute Arbeit",0,0),("Ich mag dich",0,0),("Was gibt es zu essen?",0,0),("Wie spät ist es?",0,0),("Du bist ein Esel",0,0),("Tschüss",0,0),("Wer seid ihr?",0,0)};
		int bad=0;
		foreach(var (said,what,value) in list){
			Var got=SimOrders.understand(said);
			if(got[0]==what&&got[1]==value)continue;
			bad++;
			print("      „"+said+"“ gave "+got[0].Str+","+got[1].Str+" instead of "+what+","+value);
		}
		Check("Sentences are understood",bad==0,(list.Length-bad)+" of "+list.Length);
	}

	Var sea,u,ship;
	void Fresh(int hull)
	{
		sea=(Var)SimSea.New(1877);
		u=sea.join(1,"qa-orders","Mara",LOOK);
		var data=u.d;data.hull_=hull;data.assist=true;
		sea.finish_build(u.id);
		sea.spawn_boat(u,0);
		ship=sea.fleet[u.id];
		u.deck=ship.id;u.y=SimBook.DECK;
		// Open water with a lot of room, so that no coast disturbs the course.
		double room=0;
		for(int i=0;i<900;i++){
			var p=Vec2(300.0+i%30*70,300.0+i/30*70);
			if(T(sea.world.safe(p)))continue;
			double free=999;
			foreach(Var isle in Iter(sea.world.islands))free=Math.Min(free,(isle.p.distance_to(p)-isle.r).R);
			if(free>room){room=free;ship.p=p;}
		}
		ship.yaw=1.5;
		u.p=ship.p;
		ship.anchor=false;ship.line_=false;ship.sail_=0;
		u.safe_until=99999.0;
	}
	string Order(int what,double value=0)
	{
		sea.notices.clear();
		u.ordered=-9.0;
		sea.command(u.id,"shout",what,value);
		foreach(Var n in Iter(sea.notices.get(u.id,A())))if(n[0]=="crew")return n[1].Str;
		return "";
	}
	void Run(double seconds)
	{
		for(int i=0;i<seconds*60;i++){
			u.stamp_=sea.age;
			u.life=SimBook.vitality(u.d);
			sea.update(1/60.0);
		}
	}

	void Sails()
	{
		Fresh(1);
		string a=Order(SimOrders.MORE);
		Check("Sails go up without anyone at the wheel",ship.sail_==2&&a.StartsWith("1|"),a);
		Order(SimOrders.COURSE,90);
		Run(25);
		double off=Math.Abs(angle_difference(ship.yaw,PI/2).R);
		Check("The crew steers east and gets under way",off<0.25&&ship.speed>1.0,off.ToString("0.00")+" rad off, "+ship.speed.Str+" m/s");
		Order(SimOrders.PORT,30);
		Run(12);
		off=Math.Abs(angle_difference(ship.yaw,PI/2-PI/6).R);
		Check("Port by 30 degrees",off<0.25,off.ToString("0.00"));
		sea.command(u.id,"helm");
		a=Order(SimOrders.COURSE,60);
		Check("A course order hands over the wheel",!T(u.helm_)&&!T(is_nan(ship.body.keep)),a);
		Order(SimOrders.STRIKE);
		Check("Sails come down",ship.sail_==0);
		ship.anchor=true;
		a=Order(SimOrders.MORE);
		Run(14);
		Check("Setting sail weighs the anchor first",!T(ship.anchor)&&ship.sail_>0,a);
		a=Order(SimOrders.CAST);
		Check("Loose lines are reported honestly",a.Contains("schon los"),a);
		a=Order(SimOrders.MOOR);
		Check("No mooring at sea",!T(ship.line_)&&a.Contains("klappt"),a);
		Order(SimOrders.FULL);
		Run(10);
		a=Order(SimOrders.TACK);
		int task=(int)ship.body.task.I;
		Run(40);
		Check("Tacking works from the deck",task>0&&ship.body.task==0&&!T(is_nan(ship.body.keep)),a+" task "+task+" then "+ship.body.task.Str+", phase "+ship.body.phase.Str+", speed "+ship.speed.Str+", sail "+ship.sail_.Str);
		a=Order(SimOrders.REPORT);
		Check("Report has speed and hull",a.Contains("Knoten")&&a.Contains("Prozent"),a);
	}

	void Fight()
	{
		Fresh(3);
		sea.mobs.clear();
		string a=Order(SimOrders.FIRE);
		Check("No gunner, no broadside",a.Contains("Kanonierin"),a);
		u.d.hands.append(2);
		a=Order(SimOrders.FIRE);
		Check("No target, no shot",a.Contains("Kein Ziel")&&ship.reload[0]<=0&&ship.reload[1]<=0,a);
		var n=sea._spawn(1,ship.p+SimBook.fwd(ship.yaw+PI/2)*45.0,1,2);
		n.speed=0.0;n.yaw=ship.yaw;
		a=Order(SimOrders.ENEMY);
		Check("Lookout reports the side",a.Contains("Steuerbord"),a);
		a=Order(SimOrders.FIRE_PORT);
		Check("The empty side stays silent",ship.reload[0]<=0,a);
		var elev=u.elev;
		a=Order(SimOrders.FIRE);
		Check("The gunner fires to starboard",ship.reload[1]>0&&u.gun==0&&u.elev==elev,a);
		double life=n.life.R;
		Run(3);
		Check("The broadside hits",n.life<life,life+" to "+n.life.Str);
		var d=u.d;d.hp=SimBook.max_hp(d)*0.5;
		{var bag=u.d.bag;bag[9]=0;}
		a=Order(SimOrders.REPAIR);
		Check("No planks, no repair",a.Contains("Planken"),a);
		{var bag=u.d.bag;bag[9]=2;}
		a=Order(SimOrders.REPAIR);
		Check("Repair uses a plank",u.repair>0,a);
		u.deck=0;
		a=Order(SimOrders.MORE);
		Check("Orders only count on board",a.Contains("an Bord"),a);
	}

	void Pilot()
	{
		Fresh(1);
		var other=sea.join(2,"qa-orders-2","Finn",LOOK);
		ship.pilot=2;
		string a=Order(SimOrders.STRIKE);
		Check("Nobody overrules the one at the wheel",a.Contains("Ruder"),a);
		other.deck=ship.id;
		ship.pilot=0;
		sea.notices.clear();
		sea.command(2,"shout",SimOrders.FULL,0);
		Check("Strangers cannot give orders",ship.sail_==0);
		sea.command(1,"shout",999,1);
		sea.command(1,"shout",-4,1);
		Check("Unknown orders do nothing",ship.sail_==0);
	}

	public Var _init()
	{
		Words();Sails();Fight();Pilot();
		print("ORDERS "+(fails==0?"PASS":"FAIL")+" "+fails);
		quit(fails);
		return default;
	}
}
}
