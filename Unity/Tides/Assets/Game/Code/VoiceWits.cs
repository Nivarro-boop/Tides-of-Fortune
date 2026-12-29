#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Versteht frei gesprochene Sätze ohne Sprachmodell und kennt die richtige Antwort aus der Spielwelt.</summary>
public sealed class VoiceWits : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	// Reihenfolge zählt: Das Erste, das passt, gewinnt. Muster gelten ab Wortanfang, Umlaute sind aufgelöst.
	public static readonly Var SENSE=A(A("bye","tschuess|tschuss|tschau|ciao|auf wiedersehen|bis bald|bis spaeter|bis dann|leb wohl|ich muss (los|weiter|gehen)|ich gehe jetzt|gute nacht"),A("ai","bist du (echt|real|ein computer|ein roboter|eine ki|kuenstlich|ein bot|ein mensch)|kuenstliche intelligenz|chatgpt|npc"),A("insult","idiot|dumm|bloed|arsch|scheiss|halt.* (maul|klappe)|haesslich|loser|trottel|depp|verpiss|hurens|wichs|fick"),A("give","hier (bitte|hast du|sind|ist|nimm)|ich (gebe|geb|bringe|bring|schenke|schenk) dir|nimm (das|die|den|es|sie)|ich hab(e)? (es|sie|alles|das|die|den) (dabei|mit|besorgt)|kannst du haben|da hast du"),A("wish","(brauchst|benoetigst|willst|moechtest|wuenschst) du (was|etwas|hilfe|meine|irgend|noch)|kann ich (dir |euch |irgendwie |was |etwas )*(helfen|tun|bringen)|soll ich (dir )?helfen|hilfe brauch|hast du (einen |ne |eine |ein |mir )*(auftrag|aufgabe|quest|arbeit|job)|auftrag|quest|aufgabe|gefallen tun|was fehlt (dir|euch)"),A("person",""),A("me","wer bin ich|kennst du mich|kennst du mich noch|erinnerst du dich|weisst du (noch )?wer ich"),A("port","hafen|haefen|stadt|anlegen|leuchtturm|wo (kann|kriege|bekomme) ich (was |etwas )?(kaufen|verkaufen)"),A("trade","kauf|verkauf|handel|haendler|preis|laden|markt|tausch|geschaeft|was kostet"),A("wreck","wrack|perle|tauch|unterwasser|gesunken"),A("chest","truhe|schatz|schaetze|gold finden|reich werden|karte"),A("camp","schmuggler|lager|raeuber|bandit|gefahr|gefaehrlich|feind|kaempf|angriff|ueberfall"),A("boss","koloss|ruine|tempel|monster|krake|leviathan|ungeheuer|seeungeheuer"),A("isle","naechste insel|andere insel|andere inseln|noch (eine )?insel|wohin (soll|kann) ich|wo soll ich hin"),A("weather","wetter|regen|sturm|sonne|sonnig|gewitter|nebel|wind|kalt|warm|heiss"),A("time","wie spaet|uhrzeit|wieviel uhr|wie viel uhr|welcher tag|wann wird es (dunkel|hell)"),A("people","leute|dorf|nachbarn|wer (wohnt|lebt)|bewohner|freunde"),A("joke","witz|bring mich zum lachen|was lustiges|etwas lustiges"),A("song","sing|lied|musik"),A("food","hunger|essen|trinken|durst|kochen|eintopf|suppe|schmeckt|frueh?stueck"),A("family","familie|mutter|vater|bruder|schwester|kinder|verheiratet|freundin|mann hast|frau hast"),A("love","liebe dich|liebst du|heirat|huebsch|schoen bist|du bist (nett|toll|cool|suess|lieb|super|schoen|lustig)|mag dich"),A("age","wie alt"),A("howare","wie geht|geht es dir|gehts|alles (gut|klar|okay|fit)|wie laeuft|was geht"),A("act","was (machst|tust|treibst|arbeitest) du|was machst|was baust|was (kochst|angelst|flickst)|bist du beschaeftigt"),A("who","wer bist|wie heisst|dein name|wie nennt man dich|was bist du|stell dich vor|beruf|erzaehl (mir )?(was |etwas )?(von|ueber) dir"),A("news","neuigkeit|neues|geruecht|was gibt|was ist (los|passiert)|gehoert|geheimnis|tipp|rat\\b"),A("land","insel|hier|gegend|ort|geschichte|erzaehl"),A("ship","schiff|boot|segel|kapitaen|meer|see\\b"),A("thanks","danke|dankeschoen|vielen dank|nett von dir"),A("hello","hallo|hi\\b|hey|servus|moin|ahoi|guten (tag|morgen|abend)|gruess|na\\b"),A("yes","ja\\b|jo\\b|klar|okay|ok\\b|gerne|natuerlich|mach ich|sicher|genau|stimmt"),A("no","nein|nee?\\b|noe|lieber nicht|keine lust|vielleicht spaeter"));
	public static readonly Var DEED=D(SimFolk.IDLE,"schaut sich um",SimFolk.WALK,"ist unterwegs",SimFolk.RUN,"rennt herum",SimFolk.CHOP,"arbeitet",SimFolk.SIT,"sitzt am Feuer",SimFolk.FISH,"angelt",SimFolk.TEND,"arbeitet",SimFolk.TALK,"plaudert",SimFolk.CHEER,"streckt sich",SimFolk.WAVE,"winkt",SimFolk.STRUM,"macht Musik");
	public static readonly Var JOKES=A("Was macht ein Pirat am Computer? Er drückt die Enter-Taste.","Warum können Möwen nicht pleitegehen? Sie haben immer einen großen Schnabel.","Treffen sich zwei Ankerketten. Sagt die eine: Lass uns abhängen.","Mein Vetter wollte Steuermann werden. Aber er hat das Ruder nicht herumgerissen.");
	public static readonly Var SONGS=A("Hejo, der Wind weht heim, die Laterne brennt am Kai. Den Rest singe ich nur nach der dritten Suppe.","La la la, und die Welle trug den Hut davon. Mehr Text hat das Lied nicht.","Drei Kapitäne saßen im Boot, einer hat gerudert, zwei wurden rot. Schön, oder?");
	public static readonly Var LOST=A("Das kenne ich nicht. Aber frag mich nach dem Hafen, den Leuten hier oder nach Neuigkeiten.","Hm, da muss ich passen. Von der Insel und vom Meer verstehe ich mehr.","Kluge Frage. Darüber denke ich heute Abend am Feuer nach.","Das hab ich noch nie gehört. Wie ist das bei euch auf dem Schiff?");
	public static readonly Var DEAF=A("Wie bitte? Die Brandung war zu laut.","Das hab ich nicht verstanden. Sag es noch einmal.","Sprich ruhig etwas lauter, ich hab Salz in den Ohren.");
	public static Var patterns=A();

	public VoiceWits()
	{
	}
	public static VoiceWits New()=>new VoiceWits();

	public static Var plain(Var text)
	{
		Var @out=text.to_lower();
		foreach(Var pair in Iter(A(A("ä","ae"),A("ö","oe"),A("ü","ue"),A("ß","ss"),A("’",""),A("'",""))))@out=@out.replace(pair[0],pair[1]);
		Var clean="";
		foreach(Var ch in Iter(@out))clean+=((ch>="a"&&ch<="z")||(ch>="0"&&ch<="9")?ch:((Var)(" ")));
		return ((Var)(" ")).join(clean.split(" ",false));
	}

	public static Var sense(Var text)=>sense(text,A());
	public static Var sense(Var text,Var names)
	{
		Var said=plain(text);
		if(said=="")return A("deaf",-1);
		if(T(patterns.is_empty())){
			foreach(Var entry in Iter(SENSE))patterns.append((entry[1]!=""?RegEx.create_from_string("\\b("+entry[1]+")"):Nil));
		}
		foreach(Var k in Iter(SENSE.size())){
			if(patterns[k]==Nil){
				foreach(Var j in Iter(names.size())){
					if(T(RegEx.create_from_string("\\b"+plain(names[j])+"\\b").search(said)))return A("person",j);
				}
			}
			else if(T(patterns[k].search(said)))return A(SENSE[k][0],-1);
		}
		return A("lost",-1);
	}

	// Antwort und Tat zu einem Satz: {intent, say, do, fact}. fact ist wahr, wenn die Antwort Tatsachen der Welt enthält.
	// ctx: clock, age, weather, event, d, act, wish, done, have, turn, last
	public static Var understand(Var world,Var a,Var person,Var text,Var ctx)
	{
		Var others=a.folk.filter(Lam(_q5=>{Var p=Arg(_q5,0);return (Var)(p.i!=person.i);}));
		Var meant=sense(text,others.map(Lam(_q8=>{Var p2=Arg(_q8,0);return p2.name_;})));
		Var intent=meant[0];
		Var turn=toint(ctx.get("turn",0));
		Var here=(a.kind==0?a.p:a.plaza);
		Var @out=D("intent",intent,"say","","do","","fact",true);
		// Ja und Nein beziehen sich auf den letzten Satz.
		if(intent=="yes"&&ctx.get("last","")=="wish"&&!T(ctx.wish_.is_empty())&&!T(ctx.done))intent="give";
		{
			Var t1_=intent;
			if(t1_=="deaf")@out.say_=DEAF[posmod(turn+person.i,DEAF.size())];
			else if(t1_=="bye"){
				@out.do_="bye";
				@out.say_=A(((Var)("Gute Reise, %s! Und immer eine Handbreit Wasser unter dem Kiel."))%ctx.d.name_,((Var)("Mach es gut, %s. Komm bald wieder!"))%ctx.d.name_,"Bis bald! Pass draußen auf dich auf.")[posmod(turn+person.i,3)];
				@out.fact=false;
			}
			else if(t1_=="ai")@out.say_=((Var)("Ich bin %s, eine Figur in deinem Abenteuer. Aber reden kann ich trotzdem mit dir!"))%person.name_;
			else if(t1_=="insult"){
				@out.say_=A("He! So redet man hier nicht. Fangen wir noch einmal an?","Das war nicht nett. Zum Glück hab ich heute gute Laune.","Solche Worte wirft man bei uns ins Meer.")[posmod(turn+person.i,3)];
				@out.fact=false;
			}
			else if(t1_=="wish"){
				if(T(ctx.wish_.is_empty()))@out.say_=SimGossip.NO_FAVOR[posmod(person.i+turn,3)];
				else if(T(ctx.done))@out.say_="Du hast mir heute schon geholfen. Das reicht für einen Tag. Danke!";
				else {@out.say_=ctx.wish_.text+((Var)(" Du bekommst dafür %d Gold."))%ctx.wish_.gold;}
			}
			else if(t1_=="give"){
				if(T(ctx.wish_.is_empty())||T(ctx.done))@out.say_="Das ist lieb, aber heute brauche ich nichts.";
				else if(ctx.have>=ctx.wish_.n){
					@out.do_="give";
					@out.say_=ctx.wish_.thanks;
				}
				else{
					@out.say_=((Var)("Du hast erst %d von %d Mal %s dabei. Komm wieder, wenn du alles hast."))%A(ctx.have,ctx.wish_.n,SimBook.GOODS[ctx.wish_.item_]);
				}
			}
			else if(t1_=="person"){
				Var who=others[meant[1]];
				Var spot=SimFolk.where(a,who,ctx.clock,ctx.age);
				Var self_spot=(person.i<SimFolk.NEIGHBOR?SimFolk.where(a,person,ctx.clock,ctx.age)[0]:here);
				if(T(spot[3]))@out.say_=((Var)("%s? Schläft im Haus. Komm bei Tag wieder."))%who.name_;
				else{
					Var gap=self_spot.distance_to(spot[0]);
					@out.say_=(who.job!=SimFolk.CHILD?((Var)("%s, unser%s %s, %s. "))%A(who.name_,(T(who.female)?((Var)"e"):((Var)"")),who.title_,DEED.get(spot[2],"ist hier")):((Var)("%s %s. "))%A(who.name_,DEED.get(spot[2],"ist hier")));
					@out.say_+=(gap<6.0?((Var)("Gleich hier neben uns.")):((Var)("Geh nach %s, etwa %d Meter."))%A(SimGossip.compass(self_spot,spot[0]),roundi(gap)));
				}
			}
			else if(t1_=="me"){
				Var help=toint(ctx.d.get("friends",D()).get(a.id,0));
				@out.say_=((Var)("Du bist %s, Kapitän auf Stufe %d."))%A(ctx.d.name_,SimBook.level(ctx.d.xp))+(help>0?((Var)(" Und du hast uns schon %d Mal geholfen."))%help:((Var)(" Viel mehr weiß ich noch nicht von dir.")));
			}
			else if(t1_=="port"||t1_=="trade"){
				Var port=(a.kind==0&&intent=="trade"?a.id:world.nearest_port(a.p,a.id));
				if(a.kind==0&&intent=="trade")@out.say_="Gleich hier am Markt! Vier Stände, faire Preise. Fast faire.";
				else if(port<0)@out.say_="Einen Hafen? Den suche ich selbst noch.";
				else{
					@out.do_="port";
					@out.say_=(intent=="trade"?((Var)("Kaufen und verkaufen kannst du in %s. "))%world.islands[port].name_:((Var)("Der nächste Hafen heißt %s. "))%world.islands[port].name_)+((Var)("%s nach %s. Ich zeichne es dir in die Karte."))%A(_meters(a.p.distance_to(world.islands[port].p)),SimGossip.compass(a.p,world.islands[port].p));
				}
			}
			else if(t1_=="wreck"){
				@out.do_="wreck";
				@out.say_=((Var)("Im %s liegt ein Wrack vor der Küste. Hol tief Luft und tauch hinunter. Ich markiere dir die Stelle."))%SimGossip.compass(here,a.wreck);
			}
			else if(t1_=="chest"){
				if(ctx.d.get("map",-1)==a.id){
					@out.do_="secret";
					@out.say_=((Var)("Deine Schatzkarte zeigt unsere Insel! Das Kreuz liegt im %s. Ich trage es dir ein."))%SimGossip.compass(here,world.marker(a.id));
				}
				else if(a.kind!=0){
					@out.do_="chest";
					@out.say_=((Var)("Im %s steht eine alte Truhe. Ich zeig dir auf der Karte, wo."))%SimGossip.compass(here,a.cache);
				}
				else {@out.say_="Hier im Hafen findest du höchstens Kupfer. Draußen auf den Inseln stehen Truhen, und vor jeder Küste liegt ein Wrack.";}
			}
			else if(t1_=="camp"){
				if(T(a.has("camp"))){
					@out.do_="camp";
					@out.say_=((Var)("Im %s haben Schmuggler ihr Lager, unter einem roten Wimpel. Zwei Wachen. Ich markiere es dir, aber sei vorsichtig!"))%SimGossip.compass(here,a.camp);
				}
				else {@out.say_="Hier ist es friedlich. Gefährlich wird es erst draußen, wenn schwarze Segel auftauchen.";}
			}
			else if(t1_=="boss"){
				if(T(world.colossus(a.id)))@out.say_="Bei den Ruinen steht ein Steinkoloss. Groß wie ein Haus. Geh da nicht allein hin!";
				else {@out.say_="Auf See gibt es den Kraken und den Leviathan. Wer sie sieht, holt besser Freunde. Hier bei uns gibt es nur Krabben.";}
			}
			else if(t1_=="isle"){
				Var isle=SimGossip._nearest_isle(world,a);
				if(T(isle.is_empty()))@out.say_="Weit und breit nur Wasser. Fahr zum nächsten Hafen und frag dort.";
				else{
					@out.do_="isle";
					@out.say_=((Var)("Fahr nach %s! %s nach %s. Dort leben auch Leute. Ich markiere es dir."))%A(isle.name_,_meters(a.p.distance_to(isle.p)),SimGossip.compass(a.p,isle.p));
				}
			}
			else if(t1_=="weather"){
				@out.say_=A("Klarer Himmel und Sonne. Besser wird es nicht.","Der Passat bläst kräftig. Gutes Segelwetter!","Es regnet. Gut für die Rüben, schlecht für die Wäsche.","Ein Gewitter! Bleib vom Mast weg, bis es vorbei ist.","Dichter Morgennebel. Warte lieber, bis du den Bug wieder siehst.")[clampi(ctx.weather,0,4)];
			}
			else if(t1_=="time"){
				@out.say_=((Var)("Es ist %s Uhr. %s"))%A(SimBook.hm(ctx.clock),A("Der Tag ist noch jung.","Früh am Morgen, die beste Zeit.","Bald sitzen alle am Feuer.","Eigentlich Zeit zum Schlafen.")[SimGossip.daytime(ctx.clock)]);
			}
			else if(t1_=="people")@out.say_=SimGossip.neighbors(a,person,turn);
			else if(t1_=="joke"){
				@out.say_=JOKES[posmod(turn+person.i,JOKES.size())];
				@out.fact=false;
			}
			else if(t1_=="song"){
				@out.say_=SONGS[posmod(turn+person.i,SONGS.size())];
				@out.fact=false;
			}
			else if(t1_=="food"){
				@out.say_=(a.kind!=0?A("Am Feuer gibt es Eintopf. Fisch, Kokosnuss und was der Garten hergibt.","Mittags essen wir alle zusammen auf dem Platz. Setz dich dazu!")[posmod(turn+person.i,2)]:((Var)("Geh ins Gasthaus! Dort riecht man die Suppe bis auf die Straße.")));
				@out.fact=false;
			}
			else if(t1_=="family"){
				@out.say_=(turn%2==0?SimGossip.PRIVATE[4]:((Var)("Hier sind wir alle eine Familie. Mit allem, was dazugehört. Auch mit dem Streit um das letzte Stück Fisch.")));
				@out.fact=false;
			}
			else if(t1_=="love"){
				@out.say_=(person.job==SimFolk.CHILD?((Var)("Hihi, danke!")):A("Du machst mich ganz verlegen. Danke!","Das hört man gern. Du bist auch in Ordnung, Kapitän.")[posmod(turn+person.i,2)]);
				@out.fact=false;
			}
			else if(t1_=="age"){
				@out.say_=(person.job==SimFolk.CHILD?(((Var)("Ich bin schon %d! Fast erwachsen."))%(7+person.i%4)):(person.job==SimFolk.ELDER?((Var)("Achtzig Sommer. Danach hab ich aufgehört zu zählen.")):((Var)("Alt genug, um es besser zu wissen, und jung genug, um es trotzdem zu tun."))));
			}
			else if(t1_=="howare"&&T(person.has("trade")))@out.say_=SimGossip.answer(world,a,person,1,turn,ctx);
			else if(t1_=="howare"){
				@out.say_=A("Gut! Die Sonne scheint, der Fisch beißt, was will man mehr?","Müde Beine, gute Laune. Und dir, Kapitän?","Mir geht es prächtig, seit du nachfragst.")[posmod(turn+person.i,3)];
				@out.fact=false;
			}
			else if(t1_=="act")@out.say_=SimGossip.answer(world,a,person,1,turn,ctx);
			else if(t1_=="who")@out.say_=SimGossip.answer(world,a,person,0,turn,ctx);
			else if(t1_=="news")@out.say_=SimGossip.answer(world,a,person,3,turn,ctx);
			else if(t1_=="land")@out.say_=SimGossip.answer(world,a,person,2,turn,ctx);
			else if(t1_=="ship"){
				@out.say_=A("Ein Schiff ist nur so gut wie die Hände, die es führen. Pflege deins!","Von hier oben sehen alle Segel gleich aus. Deins erkenne ich inzwischen.","Halte Planken bereit. Das Meer sucht sich immer die schwächste Stelle.")[posmod(turn+person.i,3)];
				@out.fact=false;
			}
			else if(t1_=="thanks"){
				@out.say_=A("Gern geschehen!","Dafür doch nicht.",((Var)("Immer wieder gern, %s."))%ctx.d.name_)[posmod(turn+person.i,3)];
				@out.fact=false;
			}
			else if(t1_=="hello"){
				@out.say_=A(((Var)("Hallo, %s! Was führt dich zu uns?"))%ctx.d.name_,"Ahoi! Schön, dass du da bist. Was möchtest du wissen?","Grüß dich! Erzähl, wie war die Überfahrt?")[posmod(turn+person.i,3)];
				@out.fact=false;
			}
			else if(t1_=="yes"){
				@out.say_=A("Abgemacht!","So hör ich das gern.","Dann sind wir uns ja einig.")[posmod(turn+person.i,3)];
				@out.fact=false;
			}
			else if(t1_=="no"){
				@out.say_=A("Schon gut. Vielleicht ein andermal.","Kein Problem. Das Meer läuft nicht weg.")[posmod(turn+person.i,2)];
				@out.fact=false;
			}
			else{
				@out.say_=LOST[posmod(turn+person.i,LOST.size())];
				@out.fact=false;
			}
		}
		return @out;
	}

	public static Var _meters(Var gap)
	{
		gap=tofloat(gap);
		return (gap<1000.0?((Var)("%d Meter"))%(roundi(gap/10.0)*10):((((Var)("%.1f Kilometer"))%(gap/1000.0))).replace(".",","));
	}
}
}
