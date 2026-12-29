#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class SimGossip : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var TOPICS=A("Wer bist du?","Was machst du gerade?","Erzähl mir von der Insel.","Gibt es Neuigkeiten?","Kennst du die Leute hier?");
	public static readonly Var WINDS=A("Norden","Nordosten","Osten","Südosten","Süden","Südwesten","Westen","Nordwesten");
	public static readonly Var HELLO=A(A("Ahoi! Schön, ein neues Gesicht zu sehen.","Willkommen! Setz dich, wenn du magst.","Na, das ist ja eine Freude. Besuch!"),A("Hm. Ein Kapitän. Was gibt es?","Du schon wieder? Na gut, ich hab einen Moment.","Wenn du nichts verkaufen willst, dann rede."),A("Oh! Ich war ganz in Gedanken. Hallo.","Hörst du die Brandung? Heute klingt sie wie ein Lied.","Hallo. Ich hab letzte Nacht von einem Schiff wie deinem geträumt."),A("Sieh dich um! Nirgends lebt es sich besser.","Guten Tag, Kapitän. Unsere Insel grüßt dich.","Du hast Glück. Du triffst genau die richtige Person."));
	public static readonly Var HELLO_CHILD=A("Bist du ein echter Pirat? Darf ich deinen Säbel sehen?","Fang mich doch! Ach so, du willst reden?","Ich bin schneller als du. Wetten?","Hast du schon mal einen Kraken gesehen? Einen großen?");
	public static readonly Var NIGHT=A("So spät noch unterwegs? Pass auf dich auf.","Leise, die anderen schlafen schon.","Nachts hört man hier nur das Feuer und die Wellen.");
	public static readonly Var LIFE=A(A("Ich halte die Augen offen, wenn die anderen schlafen. Seit ich Wache stehe, ist hier kein Huhn mehr verschwunden.","Früher bin ich selbst zur See gefahren. Drei Schiffbrüche. Danach war mir fester Boden lieber."),A("Schon mein Großvater hat hier geangelt. Vom selben Stein aus, mit derselben Geduld.","Ich kenne jede Strömung vor diesem Strand. Die Fische kennen mich leider auch."),A("Ich habe die ersten Hütten hier noch selbst gedeckt. Damals waren wir zu viert.","Achtzig Sommer habe ich gezählt. Danach hab ich mit dem Zählen aufgehört."),A("Ich koche für alle. Wer mithilft, bekommt den ersten Löffel. Wer meckert, spült.","Mein Eintopf hat schon zwei Streitereien und eine Hochzeit gerettet."),A("Holz lügt nicht. Ein Schlag, und du weißt, ob der Stamm gesund ist.","Ich fälle nur, was wir brauchen. Und für jeden Baum pflanze ich zwei neue."),A("Alles hier wächst, wenn man freundlich mit ihm redet. Bei Rüben muss man etwas lauter sein.","Mein Beet ist klein, aber es macht neun Leute satt."),A("Vierzig Eimer am Tag. Frag meine Schultern, die wissen es genau.","Süßwasser ist hier mehr wert als Gold. Gold kann man nicht trinken."),A("Gib mir Planken und zwei Wochen, dann schwimmt es. Gib mir vier, dann schwimmt es auch geradeaus.","Ich höre am Klang, ob ein Rumpf dicht ist. Deiner? Lass ihn mal nachsehen."),A("Fasern, Kokosnüsse, Beeren. Die Insel schenkt uns alles, man muss nur früh aufstehen.","Ich gehe jeden Tag einen anderen Weg. So wächst alles nach."),A("Netze flicken ist wie Geschichten erzählen: ein Knoten nach dem anderen.","Ich habe mal eine Perle im Netz gefunden. Die trägt jetzt meine Schwester."),A("Ich bin schon fast groß! Nächstes Jahr darf ich mit zum Fischen.","Wenn ich groß bin, werde ich Kapitän. Oder Möwe. Das weiß ich noch nicht."),A("Der Berg gibt nichts umsonst. Aber wenn er etwas gibt, dann glänzt es.","Erz riecht man. Glaub mir. Wie nasses Eisen nach einem Gewitter."),A("Ich tausche, was übrig ist, gegen das, was fehlt. So kommt jeder zu etwas.","Früher hatte ich einen Stand in Sonnenkai. Hier zahle ich keine Standgebühr."),A("Ich warte auf mein nächstes Schiff. Bis dahin erzähle ich vom letzten.","Sieben Häfen, sieben Lieder. Nur schwimmen hab ich nie gelernt."),A("Ein gutes Messer braucht drei Dinge: Hitze, Geduld und jemanden, der den Blasebalg tritt.","Ich schmiede Haken, Nägel und manchmal Säbel. Nägel sind schwieriger."),A("Ich singe für Kupfer, für Suppe und manchmal nur für den Wind.","Zu jedem Hafen kenne ich ein Lied. Die meisten handeln von Leuten, die ihn verpasst haben."));
	public static readonly Var PRIVATE=A("Abends sitze ich gern am Feuer und höre den Alten zu.","Mein größter Traum? Einmal alle neun Meere sehen und trotzdem zum Essen zurück sein.","Ich sammle Muscheln. Dreihundertelf Stück. Keine gleicht der anderen.","Ich kann drei Dinge richtig gut: früh aufstehen, laut lachen und Streit schlichten.","Meine Schwester lebt drüben auf der nächsten Insel. Bei klarem Wetter winken wir uns zu.","Unter uns: Ich habe Angst vor Krabben. Sag es niemandem.","Ich habe eine Flaschenpost verschickt. Seit zwei Jahren warte ich auf Antwort.","Wenn es donnert, zähle ich die Sekunden. Das hat mir meine Mutter beigebracht.");
	public static readonly Var DOING=D(SimFolk.CHOP,A("Siehst du doch. Schlag für Schlag, bis es passt.","Das hier muss vor dem Abend fertig sein. Heute Nacht wird es kühl."),SimFolk.FISH,A("Pst! Da unten steht einer, so lang wie mein Arm.","Angeln. Das heißt: warten, und dabei nicht ungeduldig aussehen."),SimFolk.TEND,A("Das hier braucht ruhige Hände. Gleich hab ich es.","Arbeit, wie jeden Tag. Wenn ich fertig bin, trage ich alles zum Platz."),SimFolk.SIT,A("Pause. Die hab ich mir verdient.","Ich sitze am Feuer und lasse den Tag vorbeiziehen. Setz dich dazu!"),SimFolk.WALK,A("Ich bin unterwegs. Unsere Wege sind kurz, aber man läuft sie oft.","Ich bringe das hier noch schnell weg, dann hab ich Zeit."),SimFolk.RUN,A("Rennen! Was denn sonst?","Wir spielen Schiff und Kraken. Ich bin der Kraken!"),SimFolk.TALK,A("Wir reden über das Wetter, die Preise und ein bisschen über dich.","Nur plaudern. Dabei erfährt man mehr als aus jeder Karte."),SimFolk.CHEER,A("Mich strecken! Erst dann ist der Kopf wach.","Ich bin gerade so gut gelaunt, dass ich nicht stillstehen kann."),SimFolk.STRUM,A("Ein neues Lied! Es handelt von einem Kapitän, der dir ähnlich sieht.","Ich übe noch. Der Refrain klingt schon fast nach Musik."),SimFolk.IDLE,A("Ich halte Ausschau. Man weiß nie, welches Segel als Nächstes auftaucht.","Einen Moment nur stehen und schauen. Das ist auch eine Kunst."),SimFolk.WAVE,A("Ich winke! Wer winkt, bekommt keinen Säbel ins Gesicht."));
	public static readonly Var LAND=A(A("Hier oben im Norden wächst das Moos sogar auf den Katzen.","Der Granit speichert die Kälte. Wir haben die dicksten Decken der ganzen See."),A("Weißer Sand, blaues Wasser. Man gewöhnt sich daran. Nein, gelogen: Man gewöhnt sich nie.","In den Buchten ist das Wasser so klar, dass man die Fische zählen kann."),A("Tagsüber brennt die Sonne, nachts klirren die Steine. Wer hier lebt, mag beides.","Such den Schatten der roten Felsnadeln. Dort findet man auch Wasser."),A("Im Regenwald ist es nie still. Wenn doch, dann solltest du gehen.","Alles wächst hier. Lass abends keinen Schuh draußen stehen."),A("Alle Handelswege kreuzen sich hier. Alle Halunken leider auch.","Die Bernsteinsee glänzt abends wie geschmolzener Honig."),A("Die Jadesäulen standen schon, bevor es Karten gab. Niemand weiß, wer sie gebaut hat.","Der Kalkstein ist voller Höhlen. Manche atmen."),A("Der Boden ist warm. Gut für die Füße, schlecht für die Nerven.","Wenn der Berg grollt, rücken wir die Teller von der Tischkante. Mehr nicht."),A("Tauch einmal am Riff, dann willst du nie wieder auf einen Mast klettern.","Die Perlenbänke gehören niemandem. Darum passen alle auf sie auf."),A("Der Wind biegt hier sogar die Meinung der Leute.","Bei Sturm binden wir die Dächer fest. Und den kleinen Bruder."));
	public static readonly Var SHAPE=A("","Die alten Tempelsteine sind älter als jedes Lied. Fass nichts an, was summt.","Der Dschungel gehört den Affen. Wir haben einen Vertrag: Sie werfen, wir ducken uns.","Der Vulkan schläft nur. Im Krater leuchtet es, sogar am Tag.","Bei Ebbe laufen wir fast bis zum Riff hinaus.","Von den Klippen siehst du Segel, lange bevor sie dich sehen.");
	public static readonly Var FAVORS=D(0,A("Uns geht das Treibholz aus. Bringst du mir {n}?","Danke! Damit brennt das Feuer die ganze Woche."),1,A("Für neue Werkzeuge brauche ich {n} Eisenerz.","Schönes Erz! Daraus werden Haken und Nägel."),2,A("Die Netze reißen schneller, als ich flicke. Hast du {n} Bündel Fasern?","Genau die richtigen. Heute Abend hält das Netz wieder."),3,A("Zum Fest fehlen noch Kokosnüsse. {n} Stück wären ein Traum.","Herrlich! Die erste schlagen wir sofort auf."),8,A("Der Fang war schlecht. Könntest du {n} Proviant entbehren?","Du rettest uns das Abendessen. Das vergessen wir nicht."),9,A("Mein Dach hat ein Loch. Mit {n} Planken wäre es dicht.","Die passen wie angegossen. Der Regen kann kommen!"),5,A("Ohne Gewürze schmeckt alles nach Fisch. Hast du {n} davon?","Riech mal! Heute wird gekocht wie im Palast."),4,A("Ich möchte jemandem eine Perle schenken. Bringst du mir {n}?","Sie ist wunderschön. Drück mir die Daumen!"));
	public static readonly Var NO_FAVOR=A("Heute fehlt uns nichts. Aber danke, dass du fragst!","Alles erledigt. Komm morgen wieder, irgendwas ist immer.","Mir reicht schon, dass du zuhörst.");
	public static readonly Var SHOUTS=A(A("Frischer Fang!","Guten Tag!","Ahoi!","Schöner Tag heute!"),A("Guten Morgen!","Schon wach?","Früh auf den Beinen!"),A("Guten Abend!","Setz dich ans Feuer!","Feierabend!"),A("Gute Nacht!","Leise …","Ruhige Wache."));

	public SimGossip()
	{
	}
	public static SimGossip New()=>new SimGossip();

	// Wie partner, dazu die eigenen Mitarbeiter im Werfthafen. d: Profil des Spielers.
	public static Var partner(Var a,Var i,Var d)
	{
		if(i>=SimFolk.STAFF&&i<SimFolk.CREW)return a.id==0?SimStaff.find(a,d,i):D();
		return partner(a,i);
	}

	// Gesprächspartner nach Nummer (Folk.NEIGHBOR, Folk.VENDOR). Leer, wenn es ihn auf dieser Insel nicht gibt.
	public static Var partner(Var a,Var i)
	{
		i=toint(i);
		if(i<0)return D();
		if(i<SimFolk.NEIGHBOR)return (T(a.has("folk"))&&i<a.folk.size()?a.folk[i]:D());
		if(a.kind!=0)return D();
		if(i>=SimFolk.GUEST)return SimTaproom.person(a.id,i-SimFolk.GUEST);
		if(i>=SimFolk.STAFF)return D();
		if(i<SimFolk.VENDOR){
			Var n=i-SimFolk.NEIGHBOR;
			if(n>2)return D();
			return D("i",i,"name",SimBook.neighbor(a.id,n),"title",SimBook.CALLINGS[n],"female",n!=1,"job",A(SimFolk.FISHER,SimFolk.SMITH,SimFolk.GUARD)[n],"look",SimFolk.neighbor_look(a.id,n),"mood",A(0,2,3)[n],"life",A(A("Seit meiner Kindheit fahre ich hinaus, wenn die Sterne noch stehen.","Mein Boot heißt Geduld. Es ist langsamer als alle anderen und kommt immer an."),A("Glas ist nur Sand, der Mut gefasst hat.","Meine Linsen drehen sich in jedem zweiten Leuchtturm dieser See."),A("Ich zünde das Licht an, wenn die Sonne geht. Wir lösen uns ab, sie und ich.","Wer mein Feuer sieht, ist fast zu Hause. Das ist ein guter Beruf."))[n]);
		}
		Var j=i-SimFolk.VENDOR;
		if(j>3)return D();
		return D("i",i,"name",SimBook.resident(a.id,j).get_slice("  ",0),"title",SimBook.HANDS[j],"female",In(j,A(0,2)),"job",A(SimFolk.SAILOR,SimFolk.CARPENTER,SimFolk.GUARD,SimFolk.ELDER)[j],"look",SimFolk.VENDOR_LOOKS[j],"mood",A(3,1,0,2)[j],"life",A(A("Ich lese Wellen wie andere Leute Briefe. Die meisten sind schlechte Nachrichten.","Ich habe hundert Schiffe in den Hafen gebracht. Und nur eins auf die Kaimauer."),A("Ein Schiff ist wie eine Suppe. Fehlt eine Zutat, merkst du es erst draußen.","Meine Hände sind voller Splitter. Jeder hat eine Geschichte."),A("Pulver, Kugel, Ruhe. Die Ruhe vergessen die meisten.","Mein bester Schuss ging daneben und traf den Richtigen."),A("Ich nähe Segel und Seeleute mit demselben Faden. Verrat es keinem.","Die beste Medizin? Nicht im Mast stehen, wenn es blitzt."))[j]);
	}

	// Was die drei Nachbarn zum zerbrochenen Leuchtfeuer sagen. stage: B.errand nach dem Ansprechen.
	public static Var errand_line(Var id,Var n,Var stage)
	{
		id=toint(id);n=toint(n);stage=toint(stage);
		if(stage>=3){
			return A("Die Boote sind alle heimgekehrt! Das verdanken wir dir.","Das Glas hält selbst dem Sturm stand. Du warst eine große Hilfe.","Heute Nacht sieht man uns bis zum Horizont. Danke, Kapitän!")[n];
		}
		if(stage==n+1){
			if(n==0)return ((Var)("Das Leuchtfeuer ist zerbrochen! Bring die Scherben zu %s am Markt."))%SimBook.neighbor(id,1);
			return ((Var)("Die neue Linse ist fertig. Bring sie vorsichtig zu %s am Turm!"))%SimBook.neighbor(id,2);
		}
		return A(((Var)("Unser Leuchtfeuer ist aus. Frag %s unten am Kai, was passiert ist."))%SimBook.neighbor(id,0),((Var)("Die Scherben vom Leuchtfeuer braucht %s am Markt."))%SimBook.neighbor(id,1),((Var)("%s am Turm wartet auf die neue Linse."))%SimBook.neighbor(id,2))[stage];
	}

	public static Var _variant(Var list,Var person,Var turn)=>_variant(list,person,turn,((Var)0));
	public static Var _variant(Var list,Var person,Var turn,Var salt)
	{
		turn=toint(turn);salt=toint(salt);
		return list[posmod(person.i*5+person.mood+salt+turn,list.size())];
	}

	public static Var compass(Var from,Var to)
	{
		return WINDS[posmod(roundi(SimBook.heading(from.direction_to(to))/(PI/4.0)),8)];
	}

	public static Var daytime(Var clock)
	{
		clock=tofloat(clock);
		Var h=clock/60.0;
		return toint((h<5.0||h>=22.0?((Var)3):(h<10.0?((Var)1):(h<17.5?((Var)0):((Var)2)))));
	}

	public static Var shout(Var person,Var clock,Var seed_value)
	{
		clock=tofloat(clock);seed_value=toint(seed_value);
		if(person.job==SimFolk.CHILD)return A("Hihi!","Fang mich!","Ein Pirat!","Schau mal!")[posmod(seed_value,4)];
		Var list=SHOUTS[daytime(clock)];
		return list[posmod(person.i+seed_value,list.size())];
	}

	// Was jemand bei der Arbeit vor sich hin sagt.
	public static Var mutter(Var person,Var act,Var seed_value)
	{
		act=toint(act);seed_value=toint(seed_value);
		if(person.job==SimFolk.CHILD)return shout(person,0.0,seed_value);
		Var list=D(SimFolk.CHOP,A("Hau ruck!","Noch ein Stück …","Das sitzt."),SimFolk.FISH,A("Komm schon, beiß an …","Pst!","War da was?"),SimFolk.TEND,A("Gleich fertig.","So, das hält.","Hm-hm-hmm …"),SimFolk.SIT,A("Ach, tut das gut.","Riecht nach Eintopf.","Was für ein Tag."),SimFolk.TALK,A("Nein, wirklich?","Und dann war er weg!","Das glaubst du nie."),SimFolk.STRUM,A("♪ Und der Wind trägt uns heim …","♪ Hejo, die See ist weit …"),SimFolk.WALK,A("Schnell noch rüber.","Wo hab ich nur …")).get(act,A("Schöner Wind heute.","Kein Segel in Sicht."));
		return list[posmod(person.i+seed_value,list.size())];
	}

	public static Var greeting(Var a,Var person,Var ctx)
	{
		if(person.job==SimFolk.CHILD)return _variant(HELLO_CHILD,person,0,a.id);
		if(T(person.has("trade")))return SimStaff.greeting(person,ctx.d);
		if(daytime(ctx.clock)==3)return _variant(NIGHT,person,0,a.id);
		Var known=toint(ctx.d.get("friends",D()).get(a.id,0));
		if(known>=3)return ((Var)("%s! Komm her! Wer uns so oft hilft, gehört zur Familie."))%ctx.d.name_;
		if(known>0)return ((Var)("%s! Schön, dass du wieder da bist. Alle reden noch von deiner Hilfe."))%ctx.d.name_;
		if(a.id>0&&In(a.id,ctx.d.get("towns",A())))return (Var)("Willkommen zurück! Seit deine Flagge weht, schlafen wir besser.");
		return HELLO[person.mood][posmod(a.id+person.i,3)];
	}

	// Antwort auf eine Frage. turn zählt, wie oft sie schon gestellt wurde.
	public static Var answer(Var world,Var a,Var person,Var topic,Var turn,Var ctx)
	{
		topic=toint(topic);turn=toint(turn);
		{
			Var t1_=topic;
			if(t1_==0){
				Var @base=(person.job!=SimFolk.CHILD?((Var)("%s, %s. "))%A(person.name_,person.title_):person.name_+"! ");
				Var stories=person.get("life",LIFE[person.job]);
				if(turn%3<2)return (turn==0?@base:((Var)""))+stories[posmod(turn+person.i,stories.size())];
				return _variant(PRIVATE,person,toint(turn/3.0),a.id);
			}
			else if(t1_==1){
				if(T(person.has("trade")))return SimStaff.report(ctx.d,(int)toint(person["trade"]).I);
				Var act=ctx.get("act",SimFolk.IDLE);
				if(ctx.weather==3&&turn==0)return (Var)("Bei dem Gewitter? Hoffen, dass die Dächer halten.");
				return _variant(DOING.get(act,DOING[SimFolk.IDLE]),person,turn);
			}
			else if(t1_==2){
				Var lines=LAND[a.region_].duplicate();
				if(a.kind!=0)lines.append(SHAPE[a.kind]);
				else {lines.append(((Var)("%s ist ein Freihafen. Hier zieht niemand den Säbel, sonst zieht der Turm die Glocke."))%a.name_);}
				if(T(a.landmark)){
					lines.append("Oben auf den Stufen liegt ein Siegel der Gezeiten. Bisher kam niemand mit trockenen Füßen und heiler Haut zurück.");
				}
				return lines[posmod(turn+person.i,lines.size())];
			}
			else if(t1_==3){
				Var news=rumors(world,a,ctx);
				return news[posmod(turn+person.i*2,news.size())];
			}
			else if(t1_==4)return neighbors(a,person,turn);
		}
		return (Var)("");
	}

	public static Var neighbors(Var a,Var person,Var turn)
	{
		turn=toint(turn);
		Var others=a.folk.filter(Lam(_q3=>{Var p=Arg(_q3,0);return (Var)(p.i!=person.i);}));
		if(T(others.is_empty()))return (Var)("Hier wohnt niemand außer mir und den Möwen.");
		Var who=others[posmod(turn*3+person.i,others.size())];
		Var line=A("{n}? Fleißig, pünktlich und singt leider auch so.","{w} weiß immer alles zuerst. Frag dort nach, wenn du etwas suchst.","Wenn du {n} triffst, sag schöne Grüße von mir!","{w} schuldet mir noch zwei Kokosnüsse. Aber ein gutes Herz!","Auf {n} ist Verlass. Bei jedem Sturm.","{w} hat mir das Schwimmen beigebracht. Seitdem kann ich gut tauchen.")[posmod(turn+person.i+who.i,6)];
		if(who.job==SimFolk.CHILD)line="{n} hält uns alle auf Trab. Gestern saß ein Krebs in meinem Stiefel.";
		return line.replace("{n}",who.name_).replace("{w}",who.name_+((Var)(", unser%s %s,"))%A((T(who.female)?((Var)"e"):((Var)"")),who.title_));
	}

	// Nur Dinge, die es wirklich gibt.
	public static Var rumors(Var world,Var a,Var ctx)
	{
		Var @out=A();
		Var here=(a.kind==0?a.p:a.plaza);
		if(T(a.has("camp"))){
			@out.append(((Var)("Im %s der Insel haben sich Schmuggler eingenistet. Zwei Wachen unter einem roten Wimpel. Uns lassen sie in Ruhe, noch."))%compass(here,a.camp));
		}
		if(T(world.colossus(a.id))){
			@out.append(((Var)("Bei den Ruinen im %s bewegt sich nachts ein Stein. Er ist so groß wie ein Haus, und er mag keinen Besuch."))%compass(here,a.p+Vector2.RIGHT.rotated(a.phase+PI)*a.r*0.3));
		}
		if(a.kind!=0)@out.append(((Var)("Im %s steht eine alte Truhe. Wir rühren sie nicht an. Du vielleicht?"))%compass(here,a.cache));
		@out.append(((Var)("Vor der Küste im %s liegt ein Wrack. Wer lange die Luft anhält, findet dort Perlen."))%compass(here,a.wreck));
		if(ctx.d.get("map",-1)==a.id){
			@out.append(((Var)("Eine Schatzkarte? Zeig her! Das Kreuz liegt im %s, keine Frage."))%compass(here,world.marker(a.id)));
		}
		Var port=world.nearest_port(a.p,a.id);
		if(port>=0){
			@out.append(((Var)("Der nächste Hafen heißt %s. %s nach %s, dann siehst du den Leuchtturm."))%A(world.islands[port].name_,SimBook.format_distance(a.p.distance_to(world.islands[port].p)),compass(a.p,world.islands[port].p)));
		}
		Var isle=_nearest_isle(world,a);
		if(!T(isle.is_empty())){
			@out.append(((Var)("Im %s liegt %s, %s von hier. Dort leben auch Leute. Grüß sie von uns!"))%A(compass(a.p,isle.p),isle.name_,SimBook.format_distance(a.p.distance_to(isle.p))));
		}
		@out.append(A("Klarer Himmel. Heute siehst du bis zur nächsten Insel.","Der Passat steht gut. Wer jetzt segelt, spart sich das Rudern.","Bei Regen beißen die Fische. Und die Mücken.","Das Gewitter zieht bald ab. Bleib solange vom Mast weg.","Im Morgennebel fahren nur Mutige und Verirrte.")[clampi(ctx.weather,0,4)]);
		if(ctx.get("event",-1)>=0){
			@out.append(((Var)("Ein Fischer hat es gesehen: %s, gar nicht weit von hier. Schau auf deine Karte!"))%SimBook.EVENTS[ctx.@event]);
		}
		return @out;
	}

	public static Var _nearest_isle(Var world,Var a)
	{
		Var best=INF;
		Var found=D();
		foreach(Var other in Iter(world.near_islands(a.p,900.0))){
			Var isle=world.islands[other];
			if(isle.id==a.id||isle.kind==0)continue;
			Var gap=isle.p.distance_squared_to(a.p);
			if(gap<best){
				best=gap;
				found=isle;
			}
		}
		return found;
	}

	// Täglich wechselnder Wunsch: {item, n, gold, xp, text, thanks} oder leer.
	public static Var wish(Var world,Var a,Var person,Var day)
	{
		day=toint(day);
		if(person.job==SimFolk.CHILD)return D();
		Var rng=(Var)new RandomNumberGenerator();
		rng.seed=world.world_seed+a.id*977+person.i*131+day*7717;
		if(rng.randf()>0.62)return D();
		Var item=A(0,2,3,0,8,1,9,2,5,4)[rng.randi()%10];
		Var n=(item==4?((Var)1):(In(item,A(5,8,9))?rng.randi_range(2,3):rng.randi_range(3,6)));
		return D("item",item,"n",n,"gold",roundi(SimBook.VALUE[item]*n*1.7)+12+a.risk*3,"xp",14+a.risk*3,"text",FAVORS[item][0].replace("{n}",str(n)),"thanks",FAVORS[item][1]);
	}

	public static Var key(Var id,Var i)
	{
		id=toint(id);i=toint(i);
		return toint(id*100+i);
	}

	public static Var today(Var age)
	{
		age=tofloat(age);
		return toint(toint(age/SimBook.DAY));
	}
}
}
