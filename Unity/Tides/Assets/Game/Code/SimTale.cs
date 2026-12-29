#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Die feste Geschichte vom Sternenkompass: 21 Kapitel in vier Akten, immer in derselben Reihenfolge.
/// Es läuft immer genau ein Kapitel. Kapitel ohne Gasthaus schließen sich selbst ab, die anderen im Gasthaus.</summary>
public sealed class SimTale : RefCounted
{
	// Das eigene Bordbuch begleitet Corvins gesprochene Kapitel.
	public static readonly string[] Letters={
		"Meine Schwester Mira ist seit sieben Jahren verschollen. Heute kam Post von ihr.",
		"Auf dem Umschlag steht nur ein Wort in Miras Schrift. Sichelbucht.",
		"In der Truhe lag ein Bild von uns beiden. Wer hat Corvins Gesicht herausgerissen?",
		"Corvin war ihr Steuermann. Er kam allein zurück, mit einer Kiste voller Briefe.",
		"Im ersten Brief steckt blaues Segeltuch. Drei weiße Stiche. Miras Zeichen.",
		"Zwei Korsaren fahren unter genau diesem Tuch. Woher haben sie es?",
		"Die Splitter summen. Zwei kurze Töne, ein langer. Unser Pfiff von früher.",
		"Im Holz der alten Mühle finde ich dieselben drei Kerben wie an Miras Koje.",
		"Eine Planke trägt unter dem Teer einen Namen. Morgenröte.",
		"Mira war an Bord der Morgenröte. Im Wrack muss ihr letzter Eintrag liegen.",
		"„Wir sinken. Alle ins Beiboot. Corvin, hol Hilfe.“ Darunter ein Kurs.",
		"Zwölf Namen stehen am Rand. Ich lese sie meiner neuen Crew vor.",
		"Der Schwarze Kapitän hat Corvins Hilferuf abgefangen. Sieben Jahre lang.",
		"Sein Wachbuch nennt zwölf Gefangene. Neben Miras Namen steht „entflohen“.",
		"Am Mast flattert ein blauer Fetzen. Drei frische Stiche. Sie lebt.",
		"Unter dem Stoff eine Warnung. „Lösch die Feuer. Er folgt deinem Licht.“",
		"Hinter der Mauer sind wir sicher. Im Siegel sehe ich zwölf kleine Lichter.",
		"Elf Lichter treiben im Dunkeln. Das zwölfte blinkt. Mira führt sie heim.",
		"Ich lasse alle Fenster erhellen. Draußen antwortet ein winziger Funke.",
		"Etwas kreist um das Licht. Ich erkenne Miras Boot zwischen den Wellen.",
		"Die See ist still. Noch fünf Splitter, dann kann ich ihr den Weg zeigen.",
		"Zwei kurze Pfiffe, ein langer. Mira steht am Steg. Hinter ihr elf müde Gesichter.",
	};
	public const long FORMAT=2;
	public static readonly Var ACTS=A("Kiel und Kurs","Splitter aus Messing","Die schwarze Flagge","Der Sternenkompass");
	// kind: boat, intro, meet, build (of = Bauwerk), part (of = Bootsteil), hull, hands, towns, village, captains, seals,
	// fragments, trackN (Ereignisse vom Auftragstyp N seit Kapitelbeginn: 2 Seesieg, 3 Wrack, 5 Weltboss).
	// where: "" schließt überall ab, "inn" in jedem Gasthaus, "home" nur in der Goldenen Möwe.
	// gift: Bootsteil, das beim Abschluss kostenlos eine Stufe steigt.
	public static readonly Var STORY=A(
		_c("boat",0,"Ein eigener Kiel","Ohne Schiff bist du hier nur Strandgut. Am Steg von Sonnenkai liegt ein leerer Bauplatz. Bau dir etwas, das schwimmt. Danach reden wir weiter.",
			"Bau am Steg dein erstes Boot","Sammle Material mit E und bau es am Steg ein. Mit N nimmst du die kostenlose Jolle.","boat",1,40,40),
		_c("intro",0,"Die Truhe der Sichelbucht","In der Sichelbucht steht eine Truhe, die seit Jahren keiner holt. Angeblich spukt es dort. Unsinn! Es sind nur Möwen. Hol sie und bring sie heim.",
			"Gib die Truhe im Hafen ab","Folge dem goldenen Zeichen im Kompass. Zurück im Hafen gibst du mit N ab.","intro",1,60,60),
		_c("meet",0,"Der Fremde am Kamin","Du hast also Salz im Blut. Komm in die Goldene Möwe am Markt von Sonnenkai. Ich heiße Corvin, sitze am Kamin und suche etwas, das älter ist als dieser Hafen.",
			"Triff Corvin in der Goldenen Möwe","Das Gasthaus steht am Markt. Mit E gehst du hinein.","meet",1,60,60,"home"),
		_c("store",0,"Ein Dach für die Beute","Vor hundert Jahren zerbrach der Sternenkompass. Wer seine Splitter sucht, braucht einen Hafen, der hält. Fang klein an und bau einen Speicher.",
			"Bau den Speicher in Sonnenkai","Drück am Fahnenmast E oder im Hafen B und wähle Heimatdorf.","build",1,120,90,"",0),
		_c("sail",0,"Frisches Tuch","Mit diesem Lappen am Mast holt dich jede Möwe ein. Lass dir in der Werft neues Segeltuch aufziehen.",
			"Zieh in der Werft neue Segel auf","Anker im Hafen, öffne mit B die Werft und wähle Segeltuch.","part",1,120,90,"",0),
		_c("teeth",0,"Zähne zeigen","Die Korsaren jagen dieselben Splitter wie ich. Schick zwei von ihnen auf Grund. Dann bezahle ich dir bessere Geschütze.",
			"Besiege 2 Korsaren auf See","Geh mit 5 an ein Geschütz, ziele mit der Maus und feuere mit Linksklick.","track2",2,180,160,"inn",0,2),
		_c("splinter",1,"Splitter aus Messing","Der Kompass brach in viele Teile. Sie liegen in Truhen, Wracks und Schmugglerlagern. Bring mir drei davon, dann zeige ich dir, was sie können.",
			"Bring 3 Fragmente in ein Gasthaus","Fast jede Truhe enthält ein Fragment. Beute aus der Beutetruhe legst du zuerst in den Rucksack.","fragments",3,240,220,"inn"),
		_c("saw",1,"Das Sägewerk","Hörst du, wie sie summen? Der Weg wird lang, und unterwegs brechen Planken. Bau ein Sägewerk. Es arbeitet auch, wenn du auf See bist.",
			"Bau das Sägewerk in Sonnenkai","Das Sägewerk legt alle zwei Minuten Planken bereit. Hol sie dort mit E ab.","build",1,150,120,"",5),
		_c("ribs",1,"Rippen aus Eiche","Weiter draußen beißt das Meer. Verstärk deine Spanten, bevor es deinen Rumpf probiert.",
			"Verstärke die Spanten in der Werft","Anker im Hafen, öffne mit B die Werft und wähle Spanten.","part",1,150,130,"",1),
		_c("wreck",1,"Das Logbuch der Morgenröte","Die Morgenröte sank mit dem Logbuch des Kompassmachers. Tauch zu einem Wrack und durchsuch es. Und atme vorher tief ein.",
			"Durchsuche ein Wrack","Spring am Wrack mit G ins Wasser, tauch mit Strg und durchsuch es mit E.","track3",1,260,240,"inn",0,3),
		_c("sloop",1,"Ein Schiff mit Namen","Im Logbuch steht ein Kurs, weit nach draußen. Mit der Jolle kommst du da nie an. Kauf dir eine Schaluppe, oder bau sie selbst.",
			"Besorg dir eine Schaluppe","In der Werft unter Flotte kaufst du ein Schiff, unter Neubau baust du es selbst.","hull",1,260,260),
		_c("crew",1,"Hände an Deck","Mehr Schiff, mehr Arbeit. An den Marktständen suchen gute Leute eine Koje. Heuer eine Hand an, bevor es andere tun.",
			"Heuere ein Crewmitglied an","Sprich an einem der vier Marktstände mit den Leuten und wähle Anheuern.","hands",1,120,110),
		_c("dock",2,"Die Werfthalle","Das Logbuch nennt einen Namen: der Schwarze Kapitän. Wer gegen ihn fährt, kommt mit Löchern zurück. Bau eine Werfthalle, dann wird jede Reparatur billiger.",
			"Bau die Werfthalle in Sonnenkai","Drück am Fahnenmast E oder im Hafen B und wähle Heimatdorf.","build",1,180,170,"",3),
		_c("black",2,"Die Schwarze Flagge","Seine Hafenverteidiger halten die freien Häfen. Einer von ihnen hat das Siegel des Kompassmachers am Gürtel. Hol es dir!",
			"Besiege einen Hafenverteidiger","Anker in einem fremden Hafen und fordere den Verteidiger in der Hafenübersicht heraus.","captains",1,320,300,"inn",0,2),
		_c("colours",2,"Deine Farben im Wind","Der Wachturm steht leer. Hiss dort deine Flagge! Ab heute gehört dir mehr als ein Boot und ein Strand.",
			"Hisse deine Flagge in einer Stadt","Geh dort zum Fahnenmast und drück E.","towns",1,260,260),
		_c("wall",2,"Mauern aus Stein","Jetzt kennen sie deinen Namen. Und deinen Hafen. Bau eine Bastion, bevor sie mit zehn Segeln vor Sonnenkai stehen.",
			"Bau die Bastion in Sonnenkai","Drück am Fahnenmast E oder im Hafen B und wähle Heimatdorf.","build",1,220,220,"",8),
		_c("tide",3,"Stimmen der Gezeiten","Nur die Siegel der Gezeiten richten die Nadel aus. Sie liegen ganz oben auf den alten Tempeln. Kletter hinauf und schau nicht nach unten.",
			"Birg ein Siegel auf einem Tempel","Steig auf dem Tempel bis zur Spitze und drück E.","seals",1,360,340,"inn"),
		_c("town",3,"Aus dem Dorf wird eine Stadt","Die Nadel bewegt sich, und sie zeigt auf Sonnenkai. Auf deinen Hafen! Bau ihn aus, bis man seine Lichter vom Horizont aus sieht.",
			"Bau Sonnenkai auf Stufe 10 aus","Jede Ausbaustufe eines Bauwerks zählt.","village",10,420,360),
		_c("schooner",3,"Ein Schiff für die Tiefe","Was da unten schläft, knackt eine Schaluppe wie eine Nuss. Du brauchst einen Schoner. Besser noch mehr.",
			"Besorg dir einen Schoner","In der Werft unter Flotte kaufst du ein Schiff, unter Neubau baust du es selbst.","hull",2,480,400),
		_c("deep",3,"Der Herr der Tiefe","Etwas Großes bewacht die letzten Splitter. Leviathan, Krake oder Koloss, einer von ihnen muss fallen. Nimm Pulver mit. Viel Pulver.",
			"Besiege einen Weltboss","Der Steinkoloss steht immer auf seiner Insel. Leviathan und Krake melden sich als Weltereignis.","track5",1,480,420,"inn",0,1),
		_c("compass",3,"Der Sternenkompass","Fünf Splitter fehlen noch. Bring sie in die Goldene Möwe. Dann setzen wir den Kompass zusammen, du und ich, am Kamin, wo alles anfing.",
			"Bring 5 Fragmente nach Sonnenkai","Fast jede Truhe enthält ein Fragment. Beute aus der Beutetruhe legst du zuerst in den Rucksack.","fragments",5,900,800,"home"));
	public static readonly Var EPILOGUE="Alle sieben Spitzen leuchten! Hundert Jahre lang hat das keiner geschafft. Der Platz am Kamin gehört dir, solange die Goldene Möwe steht. Und wohin die Nadel jetzt zeigt? Das finden wir heraus.";
	// Die sieben Kapitel der alten Fassung an ihrer neuen Stelle.
	static readonly string[] OLD={"teeth","splinter","wreck","black","tide","deep","compass"};

	static Var _c(string id,int act,string title,string tell,string goal,string how,string kind,int need,int gold,int xp,string where="",int of=0,int gift=-1)
		=>D("id",id,"act",act,"title",title,"tell",tell,"goal",goal,"how",how,"kind",kind,"need",need,"gold",gold,"xp",xp,"where",where,"of",of,"gift",gift);

	public SimTale()
	{
	}
	public static SimTale New()=>new SimTale();

	public static Var fresh()=>D("v",FORMAT,"chapter",0,"count",0,"told",false,"past",A());

	/// <summary>Das laufende Kapitel oder ein leeres Wörterbuch, wenn die Geschichte zu Ende ist.</summary>
	public static Var now(Var d)
	{
		Var st=d.get("story",Nil);
		if(st.K_==0||st.get("v",0)!=FORMAT)return D();
		long i=st.chapter.I;
		return i<0||i>=STORY.size().I?D():STORY[i];
	}

	public static Var over(Var d)
	{
		Var st=d.get("story",Nil);
		return tobool(st.K_!=0&&st.get("v",0)==FORMAT&&st.chapter>=STORY.size());
	}

	/// <summary>Stand des laufenden Kapitels, höchstens so groß wie das Ziel.</summary>
	public static Var progress(Var d)
	{
		Var c=now(d);
		return T(c.is_empty())?0:Math.Min(c.need.I,reached(d,c));
	}

	public static Var ready(Var d)
	{
		Var c=now(d);
		return tobool(!T(c.is_empty())&&reached(d,c)>=c.need.I);
	}

	static long reached(Var d,Var c)
	{
		int of=(int)c["of"].I;
		switch(c.kind.Str){
			case "boat":return d.get("build",SimBook.BUILT)>=SimBook.BUILT?1:0;
			case "intro":return T(d.get("intro",false))?0:1;
			case "build":return SimBook.built(d,of).I;
			case "part":return d.parts[of].I;
			case "hull":{
				long best=d.hull_.I;
				foreach(Var h in Iter(d.bought))best=Math.Max(best,h.I);
				return best;
			}
			case "hands":return d.get("hands",A()).size().I;
			case "towns":return d.get("towns",A()).size().I;
			case "captains":return d.get("captains",A()).size().I;
			case "seals":return d.get("seals",A()).size().I;
			case "village":return SimBook.village(d).I;
			case "fragments":return d.bag[19].I;
		}
		return d.story_.count_.I;
	}

	/// <summary>Weiter zum nächsten Kapitel. Kapitel, die schon in der alten Fassung geschafft waren, fallen weg.</summary>
	public static Var advance(Var d)
	{
		Var st=d.story_;
		do st.chapter+=1;
		while(st.chapter<STORY.size()&&T(In(STORY[st.chapter]["id"],st["past"])));
		st.count_=0;
		st["told"]=false;
		return default;
	}

	/// <summary>Alten Spielstand übernehmen: Erledigtes bleibt erledigt, die Geschichte geht an der ersten offenen Stelle weiter.</summary>
	public static Var adopt(Var d)
	{
		Var old=d.get("story",D());
		if(old.get("v",0)==FORMAT)return default;
		Var st=fresh();
		long done=old.get("chapter",0).I;
		bool running=T(old.get("active",false));
		for(int i=0;i<OLD.Length&&i<done;i++)st["past"].append(OLD[i]);
		if(done>0||running)st["past"].append("meet");
		d.story_=st;
		while(st.chapter<STORY.size()){
			Var c=STORY[st.chapter];
			// Was im Gasthaus erzählt wird, bleibt offen, bis es dort erzählt ist.
			if(!T(In(c["id"],st["past"]))&&(c["where"]!=""||!T(ready(d))))break;
			st.chapter+=1;
		}
		if(running&&done<OLD.Length&&st.chapter<STORY.size()&&STORY[st.chapter]["id"]==OLD[done])st.count_=old.get("count",0);
		return default;
	}

	/// <summary>Corvin sitzt im Schankraum von Sonnenkai am Kamin. Seine Stimme erzählt auch unterwegs.</summary>
	public static Var teller()=>SimTaproom.person(0,SimTaproom.NAVIGATOR);
}
}
