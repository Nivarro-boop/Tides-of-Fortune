#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Zugerufene Befehle an Bord: Satz verstehen (läuft beim Spieler) und ausführen (läuft in der Welt).</summary>
public static class SimOrders
{
	public const int MORE=1,LESS=2,FULL=3,STRIKE=4,HALF=5,DROP=6,WEIGH=7,MOOR=8,CAST=9,TACK=10,GYBE=11,HEAVE=12,COURSE=13,PORT=14,STARBOARD=15,STEADY=16,
		FIRE=17,FIRE_PORT=18,FIRE_STARBOARD=19,REPAIR=20,HEAL=21,REPORT=22,ENEMY=23,GOAL=24,HELM=25;
	// Wer antwortet: 0 Lotsin, 1 Bootsmann, 2 Kanonierin, 3 Schiffsarzt.
	static int Role(int what)=>what>=FIRE&&what<=FIRE_STARBOARD||what==ENEMY?2:what==HEAL?3:what>=TACK&&what<=STEADY||what>=REPORT?0:1;

	// Reihenfolge zählt: Das Erste, das passt, gewinnt. Umlaute sind aufgelöst (VoiceWits.plain).
	static readonly (int what,string pattern)[] SAID={
		(ENEMY,"(wo|siehst|seht|sind|ist).*(feind|gegner|pirat|angreifer|monster)|feind(e)? in sicht|ausschau|ausguck"),
		(REPORT,"\\blage\\b|bericht|status|meldung|zustand|wie (steht|geht) es (um |dem |mit )?(das |dem )?(schiff|rumpf)|wie schnell|geschwindigkeit|wie viel fahrt"),
		(FIRE_PORT,"(feuer|schiess|breitseite|salve).*(backbord|links)|(backbord|links).*(feuer|schiess|breitseite|salve)"),
		(FIRE_STARBOARD,"(feuer|schiess|breitseite|salve).*(steuerbord|rechts)|(steuerbord|rechts).*(feuer|schiess|breitseite|salve)"),
		(FIRE,"\\bfeuern?\\b|schiess|breitseite|\\bsalve|kanonen? (los|abfeuern)"),
		(REPAIR,"reparier|\\bflick|\\bleckt?\\b|abdicht|planke|ausbesser"),
		(HEAL,"verband|verbinde|verletz|\\barzt|\\bwunden?\\b|\\bheil(en?|t)?\\b"),
		(WEIGH,"anker (lichten|hoch|auf|einholen|raus aus|heben|hieven)|(licht|hol|hiev|heb).* anker|anker .*(hoch|lichten|einholen)"),
		(DROP,"\\banker|\\bankern"),
		(CAST,"leinen? (los|loesen|ab|weg|einholen)|\\bableg|loes.* leine|wirf.* leinen? los|leinen loswerfen|leg(t|en)? ab\\b"),
		(MOOR,"fest ?mach|\\banleg|leinen? fest|vertaeu|mach.* fest|leg(t|en)? an\\b"),
		(GYBE,"\\bhalsen?\\b"),
		(TACK,"\\bwenden?\\b"),
		(HEAVE,"beidreh|beigedreht|beilieg|dreh.* bei\\b"),
		(STRIKE,"segel (runter|weg|bergen|einholen|streichen|ein|rein|aus dem wind)|(hol|berg|streich).* segel.*( ein| weg| runter| rein|$)|alle segel (runter|weg|ein)|\\banhalten|\\bstopp?\\b|halt an"),
		(FULL,"volle? (segel|fahrt|kraft|pulle)|alle segel|vollzeug|so schnell (wie|es)|volldampf|vollgas"),
		(HALF,"halbe (segel|fahrt|kraft)"),
		(LESS,"weniger (segel|fahrt|tuch)|langsamer|segel (kuerzen|reffen)|\\breff|brems"),
		(MORE,"mehr (segel|fahrt|tuch)|schneller|segel (setzen|setzten|hoch|hissen|raus|rauf|los)|(setz|hiss).* segel|\\bfahr(t)? los|\\blos ?fahren|los gehts|losgehts"),
		(GOAL,"(kurs|fahr|bring|segel|steuer).*\\b(ziel|wegpunkt|markierung|auftrag)|zum (ziel|wegpunkt)|lotse"),
		(HELM,"(ich|gib mir|lass mich).*(ruder|steuer)|ruder (ueber|frei)"),
		(STEADY,"kurs halten|halt.* kurs|geradeaus|recht so|ruder mittschiffs|mittschiffs|stuetz"),
		(COURSE,"\\b(nord|sued|ost|oest|west)(en|ost|oest|west|osten|westen|oestlich|westlich|lich|waerts)?\\b"),
		(PORT,"backbord|\\blinks\\b"),
		(STARBOARD,"steuerbord|\\brechts\\b"),
	};
	static readonly (string word,double angle)[] WIND={
		("nordost",45),("nordoest",45),("suedost",135),("suedoest",135),("suedwest",225),("nordwest",315),("nord ost",45),("sued ost",135),("sued west",225),("nord west",315),("nord",0),("ost",90),("oest",90),("sued",180),("west",270)};
	static readonly Var[] test=new Var[SAID.Length];

	// Die Erkennung verhört sich gern um ein, zwei Buchstaben: „Siege einholen“, „Lernen los“, „Wände!“.
	static readonly string[] WORDS="segel setzen einholen hissen bergen anker werfen lichten leinen festmachen ablegen anlegen wende halse beidrehen kurs halten nord nordost suedost sued suedwest west nordwest backbord steuerbord feuer breitseite reparieren lagebericht los ost".Split(' ');
	static readonly string[] KEEP="nicht kein keine keinen niemals".Split(' ');

	/// <summary>Wie viele Buchstaben man ändern muss, um von einem Wort zum anderen zu kommen.</summary>
	static int Gap(string a,string b)
	{
		var row=new int[b.Length+1];
		for(int j=0;j<row.Length;j++)row[j]=j;
		for(int i=1;i<=a.Length;i++){
			int old=row[0];
			row[0]=i;
			for(int j=1;j<=b.Length;j++){
				int up=row[j];
				row[j]=Math.Min(Math.Min(up,row[j-1])+1,old+(a[i-1]==b[j-1]?0:1));
				old=up;
			}
		}
		return row[b.Length];
	}

	/// <summary>Ersetzt fast richtige Wörter. Steht schon ein sicheres Befehlswort im Satz, dürfen die anderen stärker abweichen, lange Wörter immer.</summary>
	static string Mend(string said)
	{
		var part=said.Split(' ');
		bool sure=Array.Exists(part,w=>Array.IndexOf(WORDS,w)>=0);
		if(!sure&&part.Length>3)return said;
		for(int i=0;i<part.Length;i++){
			string w=part[i];
			if(w.Length<(sure?4:5)||Array.IndexOf(WORDS,w)>=0||Array.IndexOf(KEEP,w)>=0)continue;
			int allowed=w.Length>6||sure&&w.Length>4?2:1;
			foreach(string x in WORDS){
				if(x.Length<4||Math.Abs(x.Length-w.Length)>allowed)continue;
				int gap=Gap(w,x);
				if(gap<=allowed){allowed=gap-1;part[i]=x;}
			}
		}
		return string.Join(" ",part);
	}

	/// <summary>[Befehl, Zahl] oder [0,0]. Zahl: Kurs in Grad oder wie weit gedreht wird.</summary>
	public static Var understand(Var text)
	{
		string said=VoiceWits.plain(text).Str;
		Var order=Parse(said);
		if(order[0]!=0||order[1]!=0)return order;
		string again=Mend(said);
		return again==said?order:Parse(again);
	}

	static Var Parse(string said)
	{
		if(said=="")return A(0,0);
		// „Nicht feuern!“ darf keinen Schuss auslösen.
		bool halt=T(RegEx.create_from_string("\\b(nicht|kein|keine|keinen|niemals)\\b").search(said));
		for(int k=0;k<SAID.Length;k++){
			if(test[k]==Nil)test[k]=RegEx.create_from_string(SAID[k].pattern);
			if(!T(test[k].search(said)))continue;
			int what=SAID[k].what;
			if(halt&&what!=REPORT&&what!=ENEMY&&what!=HEAL)return A(0,1);
			if(what==COURSE){
				foreach(var (word,angle) in WIND)if(T(RegEx.create_from_string("\\b"+word).search(said)))return A(COURSE,angle);
				continue;
			}
			if(what==PORT||what==STARBOARD){
				int turn=30;
				var number=RegEx.create_from_string("\\b([0-9]{1,3})\\b").search(said);
				if(T(number))turn=Int(clampi(toint(number.get_string(1)),5,180));
				else if(T(RegEx.create_from_string("\\b(hart|scharf|voll)").search(said)))turn=80;
				else if(T(RegEx.create_from_string("\\b(leicht|bisschen|etwas|wenig)").search(said)))turn=12;
				return A(what,turn);
			}
			return A(what,0);
		}
		return A(0,0);
	}

	static readonly string[] ROSE={"Nord","Nordost","Ost","Südost","Süd","Südwest","West","Nordwest"};
	public static string Rose(double yaw)=>ROSE[Int(posmod(roundi(yaw/(PI/4)),8))];

	static void Answer(SimSea sea,Var u,int role,string text)=>sea.note(u.id,role+"|"+text,"crew");

	/// <summary>Führt einen Befehl aus. Jede Antwort sagt, was wirklich geschah.</summary>
	public static Var give(SimSea sea,Var u,Var what_,Var value)
	{
		int what=Int(what_);
		if(what<MORE||what>ENEMY||T(sea.practice))return default;
		if(sea.age-u.get("ordered",-9.0)<0.5)return default;
		u.ordered=sea.age;
		int role=Role(what);
		if(!In(u.deck,sea.fleet)||!T(sea.friendly(u.id,u.deck))){
			Answer(sea,u,role,"Das geht nur an Bord.");
			return default;
		}
		var ship=sea.fleet[u.deck];
		var d=sea.players[ship.id].d;
		var r=ship.body;
		bool other=T(ship.pilot)&&ship.pilot!=u.id;
		if(other&&what<=STEADY){
			Answer(sea,u,role,"Am Ruder steht schon jemand. Der gibt den Kurs vor.");
			return default;
		}
		if(d.hp<=0)return default;
		bool held=T(ship.anchor)||T(ship.line_)||ship.winch!=0;
		string text="";
		if(what<=STRIKE||what==HALF){
			int now=Int(ship.sail_);
			int goal=what==MORE?Level(now<=0?2:now+1):what==LESS?Level(now-1):what==FULL?3:what==HALF?2:0;
			if(goal>0&&ship.winch!=0){Answer(sea,u,1,"Die Winde läuft noch. Gleich!");return default;}
			if(goal>0&&T(ship.line_)){Answer(sea,u,1,"Wir liegen noch fest. Erst Leinen los!");return default;}
			if(goal>0&&T(ship.anchor)){
				sea.anchor_order(ship);
				u.sail_after=goal;
				Answer(sea,u,1,"Anker hoch, dann kommen die Segel!");
				return default;
			}
			if(goal==now)text=goal==0?"Die Segel sind schon unten.":goal==3?"Mehr Tuch haben wir nicht!":"So steht es schon.";
			else{
				ship.sail_=goal;
				ship.throttle=0;
				r.set_area(goal);
				if(goal>0&&!T(ship.pilot))Hold(ship,ship.yaw.R);
				text=goal==0?"Segel sind eingeholt!":goal==3?"Alle Segel gesetzt!":goal>now?"Segel stehen!":"Wir nehmen Tuch weg!";
			}
		}
		else if(what==DROP||what==WEIGH){
			bool down=what==DROP;
			if(ship.winch!=0)text="Die Winde läuft schon.";
			else if(T(ship.line_))text="Wir liegen an den Leinen. Den Anker brauchen wir nicht.";
			else if(T(ship.anchor)==down)text=down?"Der Anker liegt schon.":"Der Anker ist schon oben.";
			else{
				bool deep=down&&r.depth>r.spec.rode;
				if(deep)text="Hier ist es zu tief zum Ankern!";
				else{
					sea.anchor_order(ship);
					text=down?"Anker fällt!":"Anker auf!";
				}
			}
		}
		else if(what==CAST||what==MOOR){
			bool tie=what==MOOR;
			if(T(ship.line_)==tie)text=tie?"Wir sind schon fest.":"Die Leinen sind schon los.";
			else{
				// lines_order prüft Abstand, Winkel und Fahrt und meldet dem Steuermann den genauen Grund.
				var pilot=ship.pilot;
				ship.pilot=u.id;
				sea.lines_order(ship);
				ship.pilot=pilot;
				text=T(ship.line_)==tie?(tie?"Schiff ist fest!":"Leinen sind los!"):"Das klappt so nicht, Kapitän.";
			}
		}
		else if(what>=TACK&&what<=HEAVE){
			if(held)text="Erst müssen wir frei sein.";
			else if(ship.sail_<=0)text="Ohne Segel wird das nichts.";
			else{
				Crew(sea,u,ship);
				ship.steady_after=true;
				r.keep=ship.yaw;
				r.maneuver(what-TACK+1,ship.yaw);
				text=what==TACK?"Klar zum Wenden! Ree!":what==GYBE?"Achtung, Baum kommt! Halse!":"Wir drehen bei.";
			}
		}
		else if(what>=COURSE&&what<=STEADY){
			if(held)text="Erst müssen wir frei sein.";
			else{
				double turn=clampf(tofloat(value),-360,360).R*Math.PI/180;
				double yaw=what==COURSE?turn:what==PORT?ship.yaw.R-turn:what==STARBOARD?ship.yaw.R+turn:ship.yaw.R;
				Crew(sea,u,ship);
				r.task=0;
				Hold(ship,yaw);
				text=what==STEADY?"Kurs liegt an, "+Rose(yaw)+".":"Neuer Kurs "+Rose(yaw)+"!";
				if(ship.sail_<=0)text+=" Aber uns fehlen Segel.";
			}
		}
		else if(what>=FIRE&&what<=FIRE_STARBOARD)text=Fire(sea,u,ship,d,what);
		else if(what==REPAIR){
			if(d.hp>=SimBook.max_hp(d)&&r.damage_.max()==0.0&&r.broken==0.0)text="Der Rumpf ist heil!";
			else if(u.repair>0)text="Wir hämmern schon!";
			else if(u.d.bag[9]<=0)text="Uns fehlen Planken.";
			else{
				sea.use_item(u,9);
				text="Planken her! Wir flicken.";
			}
		}
		else if(what==HEAL){
			if(u.life>=SimBook.vitality(u.d))text="Du bist gesund wie ein Fisch.";
			else{
				int food=-1;
				foreach(Var i in Iter(A(8,3,18)))if(food<0&&u.d.bag[i]>0)food=Int(i);
				if(food<0)text="Ich brauche etwas zu essen für dich. Der Beutel ist leer.";
				else if(u.eat>0)text="Langsam kauen, Kapitän.";
				else{
					sea.use_item(u,food);
					text="Hier, iss das. Dann wird es besser.";
				}
			}
		}
		else if(what==REPORT){
			double knots=(r.vel-r.current).length().R/0.514;
			int hull=Int(roundi(100.0*d.hp/SimBook.max_hp(d)));
			text=(T(ship.line_)?"Wir liegen fest.":T(ship.anchor)?"Wir liegen vor Anker.":"Kurs "+Rose(ship.yaw.R)+", "+roundi(knots).Str+" Knoten.")+" Rumpf bei "+hull+" Prozent.";
			if(r.water>r.spec.mass*0.05)text+=" Wasser im Schiff!";
		}
		else if(what==ENEMY){
			Var near=Nil;
			double gap=220;
			foreach(Var n in Iter(sea.mobs.values())){
				if(!In(n.kind,A(1,3,6,7))||n.life<=0||T(n.get("boarded",false))||n.get("dive",0.0)>0)continue;
				double far=n.p.distance_to(ship.p).R;
				if(far<gap){gap=far;near=n;}
			}
			if(near==Nil)text="Kein Feind in Sicht!";
			else{
				double side=angle_difference(ship.yaw,SimBook.heading(near.p-ship.p)).R;
				text=(near.kind==3||near.kind==7?"Seeungeheuer":"Feindliches Schiff")+" "+(absf(side)<0.5?"voraus":absf(side)>2.6?"achteraus":side<0?"an Backbord":"an Steuerbord")+", "+(roundi(gap/10)*10).Str+" Meter!";
			}
		}
		Answer(sea,u,role,text);
		return default;
	}

	static int Int(Var v)=>(int)toint(v).I;
	static int Level(int v)=>v<0?0:v>3?3:v;

	// Der Spieler gibt das Ruder ab, die Wache steuert.
	static void Crew(SimSea sea,Var u,Var ship)
	{
		if(ship.pilot==u.id){
			sea.release(u);
			sea.note(u.id,"Die Crew steuert · F übernimmt das Ruder");
		}
	}

	static void Hold(Var ship,double yaw)
	{
		var body=ship.body;
		body.keep=wrapf(yaw,-PI,PI);
		ship.steady_after=false;
	}

	static string Fire(SimSea sea,Var u,Var ship,Var d,int what)
	{
		if(!In(2,d.hands))return "Ohne Kanonierin an Bord musst du selbst ans Geschütz.";
		if(T(sea.world.safe(ship.p)))return "Im Hafen wird nicht geschossen!";
		Var target=SimBook.broadside_target(sea.world,sea.mobs,ship.p,ship.yaw,what==FIRE_PORT?-1:what==FIRE_STARBOARD?1:0);
		if(T(target.is_empty()))return "Kein Ziel in Reichweite!";
		if(!T(target.valid))return "Dreh die Breitseite zum Feind, dann feuern wir.";
		if(ship.reload[target.side<0?0:1]>0)return "Wir laden noch!";
		Var stations=SimBook.gun_stations(d.hull_);
		int gun=0;
		for(int i=0;i<stations.size();i++)if(stations[i][0]==target.side){gun=i+1;break;}
		if(gun==0)return "Auf dieser Seite steht kein Geschütz.";
		var was=A(u.gun,u.yaw_input,u.elev,u.shot_);
		u.gun=gun;
		u.yaw_input=target.aim_;
		u.elev=SimBook.gun_elevation(target.p.distance_to(ship.p)/SimBook.BALL_SPEED);
		u.shot_=0.0;
		sea.fire(u);
		bool shot=ship.reload[target.side<0?0:1]>0;
		u.gun=was[0];
		u.yaw_input=was[1];
		u.elev=was[2];
		if(!shot)u.shot_=was[3];
		return shot?(target.side<0?"Feuer Backbord!":"Feuer Steuerbord!"):"Die Geschütze sind noch nicht klar.";
	}

	/// <summary>Jeden Schritt: Segel nach dem Ankerlichten, Kurs nach einem Manöver.</summary>
	public static void Tend(SimSea sea,Var ship)
	{
		var r=ship.body;
		if(!T(ship.get("steady_after",false)))return;
		if(T(ship.pilot)||T(ship.anchor)||T(ship.line_)||ship.sail_<=0){
			ship.steady_after=false;
			return;
		}
		if(!In(r.task,A(1,2,3))){
			Hold(ship,r.keep.R);
			return;
		}
		// Winkel zum Wind, auf den die Wache steuert: durch den Wind (Wende), vor dem Wind herum (Halse) oder dicht am Wind (beigedreht).
		double angle=r.task==1?(r.phase<2?-0.25:-0.95):r.task==2?(r.phase<2?Math.PI+0.3:Math.PI+0.75):0.9;
		double goal=wrapf(SimSailing.source(r.air-r.current)+r.side*angle,-PI,PI).R;
		// Treibt das Schiff im Wind rückwärts, wirkt das Ruder andersherum.
		if(ship.speed<-0.05)goal=ship.yaw.R-angle_difference(ship.yaw,goal).R;
		r.keep=wrapf(goal,-PI,PI);
	}

	public static void Mind(SimSea sea,Var u)
	{
		int goal=Int(u.get("sail_after",0));
		if(goal<=0)return;
		if(!In(u.deck,sea.fleet)){u.sail_after=0;return;}
		var ship=sea.fleet[u.deck];
		if(ship.winch!=0)return;
		u.sail_after=0;
		if(T(ship.anchor)||T(ship.line_)||T(ship.pilot)&&ship.pilot!=u.id)return;
		ship.sail_=goal;
		ship.body.set_area(goal);
		if(!T(ship.pilot))Hold(ship,ship.yaw.R);
	}
}
}
