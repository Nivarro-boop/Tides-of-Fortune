#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Canonical balances. Indices are stable identifiers on disk and on the wire.</summary>
public sealed class SimBook : RefCounted
{
	public const long VERSION=24;
	public const double CHEST_COOLDOWN=240.0;
	public const long PORT=27640;
	public const long LIMIT=32;
	public const double DAY=1440.0;
	public const double SCALE_SEA=1.95;
	public const double EDGE=6912.0*SCALE_SEA;
	public const double SEA_LEVEL=0.0;
	public const double DECK=1.18;
	public const double PIERY=1.12;
	public const double SAFE=76.0;
	// Die Strecke von Sonnenkai zur Sichelbucht bleibt in jeder Welt gleich.
	public static readonly Var DUCKS=A(D("name","Käpt’n Quak","p",Vec2(15,138),"bio","Hat den Hut eines Kapitäns gefunden und sich sofort selbst befördert.","line","Käpt’n Quak übernimmt das Kommando. Du darfst weiter lenken."),D("name","Krümel","p",Vec2(12,184),"bio","Wollte einen Keks angeln. Jetzt hängt der Keks am Haken und die Angel fehlt.","line","Krümel zählt die Kekse. Schon wieder einer weniger."),D("name","Prinz Paddel","p",Vec2(56,231),"bio","Sucht seit drei Tagen sein Königreich. Es war eine Sandburg.","line","Prinz Paddel ernennt dich zum Ritter der Badewanne."));
	public const long FLOCK=7;
	public const double WHISTLE_RANGE=34.0;
	public const double DUCK_REACH=8.5;
	public const double TAILWIND=5.0;
	public const double TAILWIND_INTERVAL=20.0;
	public static readonly Var HULLS=A("Jolle","Schaluppe","Schoner","Brigg","Fregatte","Galeone");
	public static readonly Var LENGTH=A(7.6,10.2,13.4,16.4,19.8,24.0);
	public static readonly Var WIDTH=A(3.1,4.1,5.2,6.0,7.0,8.3);
	public static readonly Var COST=A(0,470,1390,3000,6600,12800);
	public static readonly Var SPEED=A(12.5,15.0,17.4,18.4,19.3,20.0);
	public static readonly Var HP=A(130,205,310,460,645,920);
	public static readonly Var CARGO=A(15,30,55,85,125,185);
	public static readonly Var GUNS=A(1,2,3,4,5,6);
	public static readonly Var PARTS=A("Segeltuch","Spanten","Geschütze","Laderaum");
	public static readonly Var PART_EFFECT=A("+9 % Fahrt","+24 % Rumpf","+25 % Schaden","+18 Plätze");
	public static readonly Var DESIGN=A("Petrol","Zinnober","Lapislazuli","Sonnengold","Malachit","Obsidian","Elfenbein","Pflaume");
	public static readonly Var COLORS=A("147478","c74535","304d85","dc8a26","2c8254","26313c","eddab0","793860");
	public static readonly Var SAILS=A("Natur","Gestreift","Nachtschwarz","Kupferrot");
	public static readonly Var FLAGS=A("Windrose","Sichel","Stern","Raute","Wellen","Kreuz");
	public static readonly Var SKINS=A("f6bf8c","d98e5a","a35b36","75432e","472a24");
	public static readonly Var HAIR=A("2e1d20","754127","c46c36","e5b969","b6c4be");
	public static readonly Var HATS=A("Dreispitz","Kopftuch","Offenes Haar","Zylinder","Federhut");
	public static readonly Var COATS=A("Kapitänsmantel","Matrosenhemd","Freibeuterweste","Admiralsrock");
	public static readonly Var FACTIONS=A("Korallengilde","Freie Klingen","Gezeitenbund");
	public static readonly Var TRAITS=A("Fechtkunst","Seemannschaft","Bergung");
	public static readonly Var TRAIT_INFO=A("+4 Schaden pro Treffer","+4 % Segeltempo","+10 % Gold aus Truhen");
	public static readonly Var GOODS=A("Treibholz","Eisenerz","Fasern","Kokosnuss","Perle","Gewürze","Seide","Jade","Proviant","Planken","Stahlklinge","Lotuspanzer","Gezeitenopal","Sternensäbel","Tauchglocke","Schatzkarte","Pulverfass","Smaragdring","Schiffszwieback","Kompassfragment");
	public static readonly Var VALUE=A(7,14,8,6,52,23,36,44,18,19,105,150,210,510,165,65,36,340,32,90);
	public static readonly Var TIPS=A("Für Planken und Schiffsteile.","Zum Schmieden und für Geschütze.","Zum Nähen und Flechten.","Stellt 16 Leben wieder her.","Seltene Handelsware vom Meeresgrund.","Handelsware der südlichen Inseln.","Handelsware der Korallengilde.","Ein kostbarer grüner Stein.","Stellt 52 Leben wieder her.","Repariert 55 Rumpfpunkte an Bord.","Waffe · +14 Schaden","Rüstung · 28 % Schutz","Seltene Zutat für den Sternensäbel.","Waffe · +34 Schaden","Zubehör · doppelte Tauchzeit","Enthüllt ein geheimes Versteck.","Verstärkt die nächste Salve um 70 %.","Zubehör · +40 Leben","Heilt 85 Leben und füllt die Ausdauer.","Bruchstück eines alten Sternenkompasses.");
	public static readonly Var RARE=A(4,7,10,11,12,13,14,17,19);
	public static readonly Var EQUIP=D(10,0,11,1,13,0,14,2,17,2);
	public static readonly Var RECIPES=A(A(9,2,D(0,3)),A(8,2,D(3,3,2,1)),A(16,2,D(1,2,2,2)),A(10,1,D(1,5,0,2)),A(11,1,D(1,6,2,4,4,1)),A(14,1,D(1,3,4,2,2,4)),A(15,1,D(2,3,19,2)),A(13,1,D(10,1,12,2,7,3)),A(17,1,D(12,1,4,4,7,3)),A(18,3,D(8,2,5,1)));
	public static readonly Var ACH=A("Leinen los","Erste Beute","Kartenmeister","Wellenbrecher","Mast und Schot","Schatzflotte","Handwerkskunst","Tiefenjäger","Seeadler","Flottenadmiral","Diplomatie","Die ganze Welt","Eigener Kiel","Helfende Hand","Krakenbezwinger","Kolossbrecher","Lebensretter","Schiffbaumeister");
	public static readonly Var ACH_TEXT=A("Zum ersten Mal das Ruder übernehmen","Eine Truhe bergen","Drei geheime Schätze finden","Ein feindliches Schiff besiegen","Ein Schiff verbessern","5.000 Gold besitzen","Fünfmal etwas herstellen","Einen Leviathan besiegen","25 Inseln entdecken","Eine Galeone besitzen","10 Aufträge erfüllen","Alle Inseln entdecken","Das erste Boot selbst bauen","Beim Bau eines fremden Boots helfen","Den Kraken besiegen","Einen Steinkoloss stürzen","Ein bewusstloses Crewmitglied retten","Ein großes Schiff selbst bauen");
	// Bauphasen des ersten eigenen Boots: Name, Material (Warenindex: Menge), Hinweis.
	public static readonly Var BUILD=A(A("Kiel legen",D(0,3),"Der Kiel ist das Rückgrat deines Boots."),A("Spanten setzen",D(0,4,2,2),"Die Spanten geben dem Rumpf seine Form. Fasern binden sie fest."),A("Rumpf beplanken",D(9,4,1,2),"Planken entstehen mit K aus Treibholz. Erz liefert die Nägel."),A("Mast und Segel",D(0,2,2,3),"Ein Mast aus Treibholz, ein Segel aus Fasern. Dann folgt der Stapellauf."));
	public const long BUILT=4;
	// Neubau größerer Schiffe auf der Helling am Werftsteg eines Hafens.
	public static readonly Var YARD=A("Kiel strecken","Spanten setzen","Rumpf beplanken","Takelage und Geschütze");
	public static readonly Var YARD_TEXT=A("Ein langer Kiel aus Planken, mit Eisen verbolzt.","Die Spanten geben dem Rumpf seine Form. Fasern binden sie fest.","Planken schließen den Rumpf. Erz liefert Nägel und Beschläge.","Masten aus Fasertauen, Seide für die Segel und Pulver für die Geschütze.");
	public const long BERTHS=2;
	public static readonly Var QUEST=A("Schatzsuche","Kurierfahrt","Jagd auf Korsaren","Bergung","Kopfgeld","Bestienjagd","Materialauftrag");
	public static readonly Var ACTIONS=A("Angriff","Proviant","Reparatur","Pulver","Ausweichen");
	public static readonly Var WEATHERS=A("Sonnig","Passat","Regen","Gewitter","Morgennebel");
	public static readonly Var EVENTS=A("Treibgut","Schmugglerkonvoi","Leviathan","Goldflut","Krakenjagd");
	public static readonly Var ENEMIES=A("Strandräuber","Korsar","Segelhändler","Leviathan","Ruinenwächter","Klippenkrabbe","Schwarzer Kapitän","Kraken");
	// Weltbosse: Leben je Kämpfer steigt um diesen Anteil.
	public const double PARTY_SCALE=0.85;
	public static readonly Var COLOSSUS="Steinkoloss";
	public static readonly Var NAMES=A("Nora","Jaro","Sora","Alma","Tajo","Rani","Ivo","Mira","Cato","Mara","Keno","Isla","Nami","Amaro","Marin","Kaya");
	// Bauwerke im Heimatdorf, je drei Stufen. SUPPLY ist die Ware, NEED die Dorfstufe zum Freischalten.
	public static readonly Var DISTRICTS=A("Speicher","Markthalle","Gießerei","Werfthalle","Crewhaus","Sägewerk","Fischerhütte","Zollhaus","Bastion","Kapitänshaus");
	public static readonly Var DISTRICT_ICON=A("crate","trade","combat","ship","crew","hammer","food","gold","shield","star");
	public static readonly Var DISTRICT_BONUS=A("+12 Plätze im Laderaum","3 % günstiger einkaufen","+5 % Kanonenschaden","8 % billigere Werft","Crew flickt den Rumpf auf See","+1 Planke alle 2 Min.","+1 Proviant alle 2 Min.","+20 % Hafenzölle","+6 % Rumpf","+10 Leben");
	public static readonly Var DISTRICT_SUPPLY=A(0,2,1,9,2,0,2,9,1,6);
	public static readonly Var DISTRICT_PRICE=A(65,95,130,160,120,110,90,190,240,320);
	public static readonly Var DISTRICT_NEED=A(0,0,1,2,2,1,1,4,3,6);
	public const long GRADES=3;
	// Sägewerk und Fischerhütte: Ware, Sekunden je Lieferung und größter Vorrat in Lieferungen.
	public static readonly Var YIELDS=D(5,9,6,8);
	public const double YIELD_TIME=120.0;
	public const long YIELD_STORE=6;
	public static readonly Var CAPTAINS=A("Rotfeder","Die Nebelkrähe","Käpt’n Flintzahn");
	public static readonly Var HANDS=A("Lotsin","Bootsmann","Kanonierin","Schiffsarzt");
	public static readonly Var STANDS=A("Wartet am Stand der Händler","Wartet an der Werft","Wartet an der Auftragstafel","Wartet am Gildenhaus");
	public static readonly Var WAGES=A(60,80,115,95);
	public static readonly Var BENEFITS=A("Schnellerer Segeltrimm","55 % schnellere Ankerwinde","20 % kürzere Ladezeit","Doppelte Erholung außer Gefecht");
	// Keep the duel off the centerline, clear of the mainmast and helm on all hulls.
	public static readonly Var CAPTAIN_SPOT=Vec2(0.65,-0.32);
	public const double BALL_SPEED=42.0;
	public const double SHOT_TIME=2.1;
	public const double GRAPPLE_RATIO=0.52;
	// Geschütze. Je Seite GUNS[hull] Rohre; Seite -1 = Backbord (links), 1 = Steuerbord (rechts).
	// Lokale Lage wie u.local: x quer (Steuerbord +), y längs (achtern +). Dieselben Plätze wie im Modell (ArtShip.cs _deck).
	// Wer feuern will, muss an ein Geschütz gehen (E). Die ganze Batterie dieser Seite feuert dann in Blickrichtung,
	// begrenzt auf ±GUN_ARC um querab. Die Rohrerhöhung (0..1) bestimmt die Flugzeit und damit die Schussweite.
	public const double GUN_ARC=0.8;
	public static readonly Var GUN_TIME=A(0.62,2.67);
	public const double GUN_RELOAD=1.45;
	// Zielhilfe der Batterie, gemeinsam für Server und Visier: Liegt ein Ziel nahe der Schussrichtung
	// (wo es jetzt ist oder wo es sein wird) und im Schwenkbereich, kommt der Vorhaltepunkt zurück, sonst Vector2.INF.
	public const double GUN_LOCK=0.16;
	// Gasthäuser: Name je Hafen und Speisekarte [Name, Preis, Sättigung, Heilung in %, Beschreibung].
	public static readonly Var INNS=A("Zur Goldenen Möwe","Zum Rostigen Anker","Zur Singenden Seejungfrau","Zum Krakenarm","Zur Laterne","Zum Durstigen Fass","Zum Alten Leuchtfeuer","Zur Blauen Muschel");
	public static readonly Var INNKEEPERS=A("Wirtin Elsbeth","Wirt Hein Tiefgang","Wirtin Rosalind","Wirt Olav Kielholer");
	public static readonly Var DISHES=A(A("Fischsuppe",10,35,10,"Heiß und salzig. Sättigt für eine Weile."),A("Gegrillter Fisch mit Brot",22,60,30,"Frisch vom Kai. Stillt den Hunger und heilt."),A("Kapitänsplatte",45,100,100,"Satt, geheilt und 10 Min. gestärkt."),A("Ingwertee",8,10,0,"Wärmt die Knochen. Volle Ausdauer."));
	public static readonly Var RUMORS=A("Hinter dem Wachturm von Port Azura kreuzt ein Korsar mit schwarzem Großsegel.","Taucher erzählen von Wracks, deren Truhen noch voll sind. Halte im Wasser Strg.","Wer ein Schiff auf die Hälfte zusammenschießt, kann es entern. Die Matrosen zuerst!","Die Siegel der Gezeiten liegen oben auf den alten Ruinen. Kletter hinauf.","Ohne Rudergänger hält die Wache den letzten Kurs. Dann bleibt Zeit für die Geschütze.","Ein voller Magen hält länger durch. Hungrig erholt sich die Ausdauer kaum.","Schatzkarten führen zu Geheimverstecken. Die Markierung zeigt die Stelle.","Pulverfässer machen die nächste Breitseite stärker. Taste 3.");
	// Die Geschichte vom Sternenkompass steht in SimTale.
	public static Var STORY=>SimTale.STORY;
	// Posten der Deckmannschaft beim Entern (Schiffsrahmen): rund um den Kapitän, an die Rumpfgröße angepasst.
	public static readonly Var HAND_SPOTS=A(Vec2(-0.55,0.95),Vec2(0.95,1.25),Vec2(-0.75,-1.55),Vec2(1.05,-1.45));
	public const double HAND_REACH=2.05;
	// The delivery chain is independent of the ship's active contract.
	public static readonly Var NEIGHBORS=A(A("Nela","Liv","Ada","Ayla","Tilda","Elin"),A("Jaro","Ben","Teo","Kian","Lio","Finn"),A("Mina","Lotta","Yara","Kira","Noa","Iris"));
	public static readonly Var CALLINGS=A("Fischerin","Glasbläser","Leuchtfeuerwartin");

	public SimBook()
	{
	}
	public static SimBook New()=>new SimBook();

	public static Var duck_count(Var mask)
	{
		mask=toint(mask);
		Var found=0;
		foreach(Var i in Iter(DUCKS.size())){
			if(T(mask&(Shl(1,i))))found+=1;
		}
		return toint(found);
	}

	public static Var nearest_duck(Var p,Var mask)=>nearest_duck(p,mask,INF);
	public static Var nearest_duck(Var p,Var mask,Var reach)
	{
		mask=toint(mask);reach=tofloat(reach);
		Var result=-1;
		Var best=reach*reach;
		foreach(Var i in Iter(DUCKS.size())){
			if(T(mask&(Shl(1,i))))continue;
			Var distance=p.distance_squared_to(DUCKS[i].p);
			if(distance<=best){
				best=distance;
				result=i;
			}
		}
		return toint(result);
	}

	// Einmalige Rückfahrt vom ersten Schatz. Nur im entspannten Soloabenteuer.
	public static Var intro_return(Var d,Var p,Var boat)
	{
		Var q=d.quest;
		return tobool(T(q.get("intro",false))&&q.now>=q.amount&&T(boat.get("anchor",false))&&boat.winch==0&&p.distance_squared_to(boat.p)<=41.0*41.0);
	}

	/// Ausbaustufe eines Bauwerks. Alte Spielstände kennen nur die ersten drei.
	public static Var built(Var d,Var idx)
	{
		Var levels=d.get("village",A());
		return idx<levels.size()?levels[idx]:0;
	}

	public static Var unlocked(Var d,Var idx)
	{
		return tobool(built(d,idx)>0||village(d)>=DISTRICT_NEED[idx]);
	}

	public static Var building_cost(Var idx,Var level_)
	{
		idx=toint(idx);level_=toint(level_);
		return A(DISTRICT_PRICE[idx]*(level_+1),DISTRICT_SUPPLY[idx],(level_+1)*3);
	}

	public static Var village(Var d)
	{
		Var sum=0;
		foreach(Var level in Iter(d.get("village",A())))sum+=level;
		return toint(sum);
	}

	/// Wem welches Dorf im Heimathafen gehört: Platz zu Spielernummer. Teilen sich zwei einen Platz, geht das eigene Dorf vor, sonst das größere.
	public static Var residents(Var folk,Var who)
	{
		Var found=D();
		Var ids=folk.keys();
		ids.sort();
		foreach(Var id in Iter(ids)){
			Var q=folk[id].get("quarter",0);
			if(!T(found.has(q))||id==who||found[q]!=who&&village(folk[id])>village(folk[found[q]]))found[q]=id;
		}
		return found;
	}

	/// Farben der Flaggen über einem Hafen: die eigene zuerst, dann die der Mitspieler, höchstens drei.
	public static Var flags(Var port,Var d,Var folk,Var who)
	{
		Var colors=A();
		if(port==0||T(In(port,d.get("towns",A()))))colors.append(d.look_[4]);
		Var ids=folk.keys();
		ids.sort();
		foreach(Var id in Iter(ids)){
			if(colors.size()>=3)break;
			if(id!=who&&(port==0||T(In(port,folk[id].get("towns",A())))))colors.append(folk[id].look_[4]);
		}
		return colors;
	}

	public static Var full_village()
	{
		return toint(DISTRICTS.size()*GRADES);
	}

	public static Var required_village(Var d)
	{
		return toint(mini(9,1+d.get("towns",A()).size()));
	}

	/// Zölle aller eigenen Städte je zwei Minuten.
	public static Var toll(Var d)
	{
		return toint(floori(d.get("towns",A()).size()*35*(1.0+0.2*built(d,7))+0.001));
	}

	public static Var tribute(Var d,Var age)
	{
		age=tofloat(age);
		if(d.get("towns",A()).size()==0)return toint(0);
		Var periods=clampi(floori((age-d.get("tax_time",age))/120.0),0,6);
		return toint(periods*toll(d));
	}

	/// Fertige Ware in Sägewerk oder Fischerhütte.
	public static Var stock(Var d,Var idx,Var age)
	{
		Var level=built(d,idx);
		if(level==0||!T(YIELDS.has(idx)))return toint(0);
		Var since=d.get("yields",D()).get(idx,age);
		return toint(clampi(floori((age-since)/YIELD_TIME),0,YIELD_STORE)*level);
	}

	/// Werftpreis mit dem Nachlass der Werfthalle.
	public static Var yard_price(Var d,Var gold)
	{
		return toint(ceili(gold*(1.0-0.08*built(d,3))-0.001));
	}

	public static Var hull_price(Var d,Var hull)
	{
		return yard_price(d,COST[hull]);
	}

	public static Var repair_price(Var d)
	{
		return yard_price(d,ceili((max_hp(d)-d.hp)*0.23));
	}

	public static Var hero(Var name,Var look)
	{
		Var bag=A();
		bag.resize(GOODS.size());
		bag.fill(0);
		Var hold=bag.duplicate();
		bag[0]=4;
		bag[3]=3;
		bag[8]=3;
		bag[9]=2;
		bag[15]=1;
		return D("assist",true,"village",A(0,0,0,0,0,0,0,0,0,0),"yields",D(),"story",SimTale.fresh(),"towns",A(),"tax_time",0.0,"prize",hold.duplicate(),"raids",0,"camps",0,"hands",A(),"captains",A(),"mates",D(),"squad",A(),"stolen",A(),"name",name,"look",look.duplicate(),"gold",80,"xp",0,"rep",A(0,0,0),"skills",A(0,0,0),"bag",bag,"hold",hold,"gear",A(-1,-1,-1),"hull",0,"parts",A(0,0,0,0),"style",A(0,0,0,1),"boat","Morgenstern","hp",130,"medals",A(),"found",A(0),"quest",D(),"map",-1,"kills",0,"maps",0,"crafted",0,"done",0,"sea_wins",0,"boss",0,"tutorial",0,"ducks",0,"guild","","blocked",A(),"home",0,"looted",D(),"loot",0,"intro",true,"bought",A(0),"sunk",0,"standing",0,"scars",0,"seals",A(),"build",0,"yard",D(),"helped",0,"order",D());
	}

	public static Var resident(Var port,Var job)
	{
		port=toint(port);job=toint(job);
		Var names=A(A("Liv","Jaro","Nela","Otis"),A("Inés","Keno","Riva","Milo"),A("Ada","Bran","Suri","Enno"));
		return names[(port+toint(port/3.0))%3][job]+"  ·  "+HANDS[job];
	}

	public static Var enemy_name(Var kind,Var boss)
	{
		kind=toint(kind);boss=tobool(boss);
		return (T(boss)&&kind==4?COLOSSUS:ENEMIES[kind]);
	}

	public static Var max_hp(Var d)
	{
		return toint(roundi(HP[d.hull_]*(1.0+d.parts[1]*0.24+0.06*built(d,8))));
	}

	public static Var vitality(Var d)
	{
		return toint((d.gear[2]==17?((Var)140):((Var)100))+10*built(d,9));
	}

	public static Var capacity(Var d)=>capacity(d,((Var)(-1)));
	public static Var capacity(Var d,Var hull)
	{
		hull=toint(hull);
		return toint(CARGO[(hull<0?d.hull_:hull)]+d.parts[3]*18+12*built(d,0));
	}

	// A bulk trade walks the same supply curve as individual trades. A sale reverses
	// the most recent step before the spread is applied.
	public static Var trade_total(Var offer,Var amount)
	{
		amount=toint(amount);
		Var total=0;
		Var buying=amount>0;
		foreach(Var j in Iter(absi(amount))){
			Var stock=clampi(offer[4]+(T(buying)?j:-j-1),-16,16);
			Var multiplier=clampf(1.0+stock*0.028,0.64,1.56);
			total+=(T(buying)?maxi(2,ceili(offer[2]*multiplier)):maxi(1,floori(offer[3]*multiplier)));
		}
		return toint(total);
	}

	public static Var max_speed(Var d)
	{
		return tofloat(SPEED[d.hull_]*(1.0+0.09*d.parts[0]+0.04*d.skills[1]));
	}

	public static Var damage(Var d)
	{
		return toint(roundi((24+13*GUNS[d.hull_])*(1.0+0.25*d.parts[2]+0.05*built(d,2))));
	}

	public static Var melee(Var d)
	{
		return toint(22+4*d.skills[0]+(d.gear[0]==13?((Var)34):(d.gear[0]==10?((Var)14):((Var)0))));
	}

	public static Var level(Var xp)
	{
		xp=toint(xp);
		return toint(mini(50,1+floori((sqrt(1.0+xp/20.0)-1.0)*0.5)));
	}

	public static Var threshold(Var lv)
	{
		lv=toint(lv);
		return toint(80*(lv-1)*lv);
	}

	public static Var points(Var d)
	{
		return toint(level(d.xp)-1-d.skills[0]-d.skills[1]-d.skills[2]);
	}

	public static Var count(Var bag)
	{
		Var n=0;
		foreach(Var i in Iter(bag))n+=i;
		return toint(n);
	}

	// Verbesserungen gelten für die ganze Flotte. Den Preis bestimmt deshalb das größte eigene Schiff.
	public static Var upgrade(Var d,Var part)
	{
		part=toint(part);
		Var n=d.parts[part]+1;
		Var size=d.hull_;
		foreach(Var hull in Iter(d.bought))size=maxi(size,hull);
		return A(yard_price(d,55*n*(size+1)),A(2,0,1,0)[part],2*n+size);
	}

	// Noch fehlendes Material für die aktuelle Bauphase.
	public static Var build_missing(Var d)
	{
		Var @out=D();
		if(d.get("build",BUILT)>=BUILT)return @out;
		Var need=BUILD[d.build_][1];
		foreach(Var item in Iter(need)){
			Var have=toint(d.yard.get(item,0));
			if(have<need[item])@out[item]=need[item]-have;
		}
		return @out;
	}

	// Material einer Neubauphase. Größere Schiffe brauchen mehr.
	public static Var yard_need(Var hull,Var stage)
	{
		hull=toint(hull);stage=toint(stage);
		Var k=clampi(hull,1,5);
		{
			Var t1_=stage;
			if(t1_==0)return D(9,3+3*k,1,1+k);
			else if(t1_==1)return D(9,4+4*k,2,2+2*k);
			else if(t1_==2)return D(9,6+5*k,1,2+2*k);
		}
		return D(2,4+3*k,6,k,16,GUNS[k]);
	}

	// Anzahlung an die Werft beim Selbstbau.
	public static Var yard_fee(Var hull)
	{
		hull=toint(hull);
		return toint(roundi(COST[hull]*0.035)*10);
	}

	public static Var order_missing(Var d)
	{
		Var @out=D();
		Var order=d.get("order",D());
		if(T(order.is_empty()))return @out;
		Var need=yard_need(order.hull_,order.stage);
		foreach(Var item in Iter(need)){
			Var have=toint(order.yard.get(item,0));
			if(have<need[item])@out[item]=need[item]-have;
		}
		return @out;
	}

	public static Var order_text(Var d)
	{
		Var order=d.order;
		Var need=yard_need(order.hull_,order.stage);
		Var parts=A();
		foreach(Var item in Iter(need))parts.append(((Var)("%s %d/%d"))%A(GOODS[item],mini(toint(order.yard.get(item,0)),need[item]),need[item]));
		return ((Var)("  ·  ")).join(parts);
	}

	public static Var build_text(Var d)
	{
		Var parts=A();
		Var need=BUILD[d.build_][1];
		foreach(Var item in Iter(need))parts.append(((Var)("%s %d/%d"))%A(GOODS[item],mini(toint(d.yard.get(item,0)),need[item]),need[item]));
		return ((Var)("  ·  ")).join(parts);
	}

	public static Var allowed_look(Var l)
	{
		Var limits=A(SKINS.size(),HAIR.size(),HATS.size(),COATS.size(),DESIGN.size(),DESIGN.size(),3,3);
		// Older profiles end before the build of the body: 0 man, 1 woman.
		if(l.size()==limits.size()+1)limits.append(2);
		if(l.size()!=limits.size())return tobool(false);
		foreach(Var i in Iter(l.size())){
			if(type_of(l[i])!=K.TYPE_INT||l[i]<0||l[i]>=limits[i])return tobool(false);
		}
		return tobool(true);
	}

	// Freier Text für Chat und Meldungen: Satzzeichen bleiben. Steuerzeichen und Bildzeichen, die keine Schrift des Spiels kennt, fallen weg.
	public static Var clean_text(Var s)=>clean_text(s,((Var)98));
	public static Var clean_text(Var s,Var length)
	{
		length=toint(length);
		Var @out="";
		foreach(Var c in Iter(s)){
			Var x=c.unicode_at(0);
			if(x<32||x>=127&&x<160||x>=8203&&x<=8207||x>=8232&&x<=8238||x>=8288&&x<=8303||x>=55296&&x<=57343||x>=65024&&x<=65039||x==65279)continue;
			@out+=c;
		}
		return @out.strip_edges().left(length).strip_edges();
	}

	public static Var clean(Var s)=>clean(s,((Var)20));
	public static Var clean(Var s,Var length)
	{
		length=toint(length);
		Var @out="";
		foreach(Var c in Iter(s.strip_edges())){
			Var x=c.unicode_at(0);
			if((x>=48&&x<=57)||(x>=65&&x<=90)||(x>=97&&x<=122)||In(c,"äëöüáàéèñÄÖÜßÉ- '"))@out+=c;
			if(@out.length()>=length)break;
		}
		return @out.strip_edges();
	}

	public static Var gun_stations(Var hull)
	{
		hull=toint(hull);
		Var @out=A();
		Var count_=GUNS[hull];
		foreach(Var side in Iter(A(-1,1))){
			foreach(Var i in Iter(count_)){
				Var t=(count_==1?((Var)(-0.1)):lerpf(-0.255,0.25,tofloat(i)/(count_-1)));
				Var w=WIDTH[hull]*0.49*(1.0-0.82*smoothstep(0.18,0.51,-t)-0.25*smoothstep(0.29,0.47,t));
				@out.append(A(side,Vec2(side*(w-0.21),LENGTH[hull]*t)));
			}
		}
		return @out;
	}

	// Platz des Kanoniers hinter dem Rohr k (0-basiert).
	public static Var gunner_spot(Var hull,Var k)
	{
		hull=toint(hull);k=toint(k);
		Var s=gun_stations(hull)[k];
		return s[1]-Vec2(s[0]*0.95,0.0);
	}

	// Schussrichtung einer Batterie: gewünschter Kurs, auf den Schwenkbereich querab begrenzt.
	public static Var gun_aim(Var ship_yaw,Var side,Var aim)
	{
		ship_yaw=tofloat(ship_yaw);side=toint(side);aim=tofloat(aim);
		Var beam=ship_yaw+side*PI/2;
		return tofloat(wrapf(beam+clampf(angle_difference(beam,aim),-GUN_ARC,GUN_ARC),-PI,PI));
	}

	// Flugzeit (s) bei Rohrerhöhung elev 0..1. Schussweite = BALL_SPEED × Flugzeit (26..112 m).
	public static Var gun_time(Var elev)
	{
		elev=tofloat(elev);
		return tofloat(lerpf(GUN_TIME[0],GUN_TIME[1],clampf(elev,0.0,1.0)));
	}

	public static Var gun_elevation(Var time)
	{
		time=tofloat(time);
		return tofloat(clampf(inverse_lerp(GUN_TIME[0],GUN_TIME[1],time),0.0,1.0));
	}

	// Scheitelhöhe der Kugelbahn über der Abschusshöhe bei Flugzeit t (gestaucht, damit nahe Ziele treffbar bleiben).
	public static Var arc_height(Var t)
	{
		t=tofloat(t);
		return tofloat(clampf(9.81*t*t/8.0*0.55,0.6,5.0));
	}

	// Eine Schussseite nur nach Gegnern auswählen. Handelsschiffe bleiben neutrale
	// Ziele, die man bewusst von Hand anvisieren müsste. Vorhalten wie in gun_lock.
	public static Var broadside_target(Var world,Var mobs,Var p,Var yaw)=>broadside_target(world,mobs,p,yaw,((Var)0));
	public static Var broadside_target(Var world,Var mobs,Var p,Var yaw,Var side)
	{
		yaw=tofloat(yaw);side=toint(side);
		Var best=INF;
		Var result=D();
		foreach(Var n in Iter(mobs.values())){
			if(!In(n.kind,A(1,3,6,7))||n.life<=0||n.get("dive",0.0)>0||n.y<(-2.5))continue;
			if(In(n.kind,A(1,6))&&(T(n.boarded)||T(world.safe(n.p))))continue;
			Var gap=p.distance_to(n.p);
			if(gap>87.0||gap<0.01)continue;
			Var lead=lead_point(p,n);
			Var aim=heading(lead-p);
			Var delta=angle_difference(yaw,aim);
			Var bank=(delta>=0.0?((Var)1):((Var)(-1)));
			if(side!=0&&bank!=side)continue;
			Var off=absf(absf(delta)-PI/2.0);
			Var valid=off<=GUN_ARC;
			Var score=gap+off*32.0+(T(valid)?((Var)0.0):((Var)120.0));
			if(score>=best)continue;
			best=score;
			result=D("p",lead,"aim",aim,"side",bank,"valid",valid);
		}
		return result;
	}

	public static Var gun_lock(Var world,Var mobs,Var p,Var ship_yaw,Var side,Var course)
	{
		ship_yaw=tofloat(ship_yaw);side=toint(side);course=tofloat(course);
		Var target=cannon_target(world,mobs,p,fwd(course));
		if(T(target.is_empty()))return Vector2.INF;
		Var lead=lead_point(p,target);
		Var to_lead=heading(p.direction_to(lead));
		Var to_now=heading(p.direction_to(target.p));
		if(minf(absf(angle_difference(course,to_lead)),absf(angle_difference(course,to_now)))>=GUN_LOCK)return Vector2.INF;
		if(absf(angle_difference(gun_aim(ship_yaw,side,to_lead),to_lead))>0.01)return Vector2.INF;
		return lead;
	}

	// Mündung des Rohrs k (0-basiert) in Weltkoordinaten.
	public static Var gun_muzzle(Var hull,Var k,Var ship_p,Var ship_yaw)
	{
		hull=toint(hull);k=toint(k);ship_yaw=tofloat(ship_yaw);
		Var s=gun_stations(hull)[k];
		return ship_p+((s[1]+Vec2(s[0]*0.75,0.0))).rotated(ship_yaw);
	}

	// Shared by the server and the sight. Aim at a hull, then lead a crossing target.
	public static Var cannon_target(Var world,Var mobs,Var p,Var aim)
	{
		Var best=0.904;
		Var selected=D();
		foreach(Var n in Iter(mobs.values())){
			if(n.life<=0||!In(n.kind,A(1,2,3,6,7))||n.get("dive",0.0)>0||n.y<(-2.5))continue;
			Var distance=n.p.distance_to(p);
			if(distance>87.0||distance<0.01)continue;
			if(In(n.kind,A(1,2,6))&&(T(world.safe(n.p))||T(n.boarded)))continue;
			Var score=aim.dot(p.direction_to(n.p))-distance*0.0007;
			if(score>best){
				best=score;
				selected=n;
			}
		}
		return selected;
	}

	public static Var lead_point(Var p,Var n)
	{
		Var speed=BALL_SPEED;
		Var velocity=fwd(n.yaw)*n.speed;
		Var t=p.distance_to(n.p)/speed;
		for(long _i=0,_ie=2;_i<_ie;_i++){
			Var i=_i;
			t=p.distance_to(n.p+velocity*t)/speed;
		}
		return n.p+velocity*clampf(t,0.0,SHOT_TIME);
	}

	public static Var inn_name(Var port)
	{
		port=toint(port);
		return (port==0?INNS[0]:INNS[1+posmod(port*5+3,INNS.size()-1)]);
	}

	public static Var innkeeper(Var port)
	{
		port=toint(port);
		return (port==0?INNKEEPERS[0]:INNKEEPERS[1+posmod(port*7+1,INNKEEPERS.size()-1)]);
	}

	public static Var hand_spot(Var hull,Var i)
	{
		hull=toint(hull);i=toint(i);
		Var s=HAND_SPOTS[i];
		Var half=WIDTH[hull]*0.34;
		return Vec2(clampf(s.x,-half,half),s.y*clampf(LENGTH[hull]/10.0,0.8,1.6));
	}

	public static Var hand_at(Var ship,Var i)
	{
		i=toint(i);
		return ship.p+hand_spot(ship.hull_,i).rotated(ship.yaw);
	}

	public static Var captain_at(Var ship)
	{
		return ship.p+ship.get("cap",CAPTAIN_SPOT).rotated(ship.yaw);
	}

	public static Var ego_fov(Var fov)
	{
		fov=tofloat(fov);
		return tofloat(clampf(74.0+(fov-55.0)*0.52,62.0,98.0));
	}

	public static Var fwd(Var yaw)
	{
		yaw=tofloat(yaw);
		return Vector2.UP.rotated(yaw);
	}

	public static Var heading(Var dir)
	{
		return tofloat(atan2(dir.x,-dir.y));
	}

	public static Var vec(Var p,Var height)
	{
		height=tofloat(height);
		return Vec3(p.x,height,p.y);
	}

	public static Var hm(Var t)
	{
		t=tofloat(t);
		Var mins=toint(fposmod(t,DAY)*1440.0/DAY);
		return ((Var)("%02d:%02d"))%A(floori(mins/60.0),mins%60);
	}

	public static Var compass(Var yaw)
	{
		yaw=tofloat(yaw);
		return A("N","NO","O","SO","S","SW","W","NW")[posmod(roundi(yaw*4/PI),8)];
	}

	public static Var format_distance(Var m)
	{
		m=tofloat(m);
		return (m<1000?((Var)("%d m"))%roundi(m):figures("%.1f km",m/1000.0));
	}

	/// <summary>Text mit Zahlen in deutscher Schreibweise: Der Punkt zwischen zwei Ziffern wird zum Komma.</summary>
	public static Var figures(string format,Var values)
	{
		var text=(((Var)format)%values).Str.ToCharArray();
		for(int i=1;i<text.Length-1;i++)if(text[i]=='.'&&char.IsDigit(text[i-1])&&char.IsDigit(text[i+1]))text[i]=',';
		return new string(text);
	}

	/// <summary>„1 Karte“, sonst „3 Karten“.</summary>
	public static Var plural(Var n,string one,string many)=>str(n)+" "+(toint(n)==1?one:many);

	/// <summary>Der Schoner ist männlich, alle anderen Schiffe sind weiblich. Gibt die passende Form samt Namen der Bauart.</summary>
	public static Var hull_name(Var hull,string female,string male)=>(toint(hull)==2?male:female)+" "+HULLS[hull];

	/// <summary>Besitzform eines Namens: „Maras“, aber „Max’“ und „Klaus’“.</summary>
	public static Var whose(Var name)
	{
		string text=str(name).Str;
		return text+(text!=""&&"sßxzSXZ".IndexOf(text[text.Length-1])>=0?"’":"s");
	}

	// Shared by the reticle and server. Pick one visible land opponent in a narrow cone.
	public static Var northstar(Var world,Var mobs,Var origin,Var height,Var dir)
	{
		height=tofloat(height);
		Var target=D();
		Var best=INF;
		foreach(Var n in Iter(mobs.values())){
			if(!In(n.kind,A(0,4,5))||n.life<=0)continue;
			Var delta=n.p-origin;
			Var distance=delta.length();
			if(distance>32.0||absf(height-n.y)>7.0||delta.dot(dir)<0)continue;
			Var lateral=absf(delta.cross(dir));
			if(lateral>1.1+distance*0.115)continue;
			Var score=distance+lateral*4.0;
			if(score>=best)continue;
			Var clear=true;
			for(long _i=1,_ie=L(ceili(distance));_i<_ie;_i++){
				Var i=_i;
				Var t=tofloat(i)/distance;
				if(world.floor_y(origin.lerp(n.p,t))>lerpf(height+1.4,n.y+1.55,t)){
					clear=false;
					break;
				}
			}
			if(T(clear)){
				best=score;
				target=n;
			}
		}
		return target;
	}

	public static Var neighbor(Var port,Var i)
	{
		port=toint(port);i=toint(i);
		return NEIGHBORS[i][(port*(i+3)+port/5)%6];
	}

	public static Var doorstep(Var a,Var i)
	{
		i=toint(i);
		return a.p+Vec2(A(2.35,-2.83,2.85)[i],A(a.r*0.79,a.r*0.38,a.r*0.12)[i]);
	}

	public static Var errand(Var d,Var port)
	{
		port=toint(port);
		return toint(d.get("beacons",D()).get(port,0));
	}
}
}
