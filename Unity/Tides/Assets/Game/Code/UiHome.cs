#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class UiHome : UiShell
{
	public static readonly Var TONES=A("Pfirsich","Honig","Bronze","Kastanie","Ebenholz");
	public static readonly Var HAIR_NAMES=A("Schwarz","Kastanie","Kupfer","Gold","Silber");
	public static readonly Var OPTIONS=A("Hautton","Haarfarbe","Kopfbedeckung","Kleidung","Stofffarbe","Schärpe","Bart","Frisur","Statur");
	public static readonly Var LOOKS=A(TONES,HAIR_NAMES,SimBook.HATS,SimBook.COATS,SimBook.DESIGN,SimBook.DESIGN,A("Glatt","Kinnbart","Geflochten"),A("Kurz","Zopf","Lang"),A("Mann","Frau"));
	// Seefahrerhandbuch (F1, auch im Spiel): je Reiter acht Tasten und zwei Absätze.
	public static readonly Var HELP_TABS=A("Zu Fuß","Segeln","Kanonen und Entern","Gasthaus und Hunger","Navigation");
	public static readonly Var HELPS=A(A(A("W A S D","Laufen"),A("Umschalt","Sprinten und vom Deck springen"),A("Leertaste","Springen oder auftauchen"),A("Strg","Abtauchen"),A("E","Interagieren und einsammeln"),A("Linksklick","In Blickrichtung oder zum Cursor angreifen"),A("Q  /  C","Blocken oder ausweichen"),A("5 / V","Handkanone wechseln / winken")),A(A("F","Ruder übernehmen oder loslassen"),A("E","An Bord gehen, bauen oder entern"),A("W/S · ↑/↓","Segel setzen oder einholen"),A("A/D · ←/→","Nach Backbord oder Steuerbord"),A("Leertaste","Anker werfen oder lichten · X Leinen"),A("G","Anlanden oder an Bord gehen"),A("N","Lotse fährt zum Ziel oder Kartenpunkt"),A("7 halten","Der Crew zurufen: „Segel setzen“, „Kurs Nord“ …")),A(A("5 / F","Ans Geschütz, Seite wechseln / ans Ruder"),A("Maus","Richten nach Seite und Höhe"),A("Mausrad","Schussweite einstellen"),A("Linksklick","Salve dieser Seite feuern"),A("W A S D","Geschütz verlassen und weiterlaufen"),A("E an Bord","Enterhaken werfen (Gegner unter 52 %)"),A("Linksklick","Matrosen und Kapitän angreifen"),A("Q  /  C","Im Kapitänsduell blocken oder ausweichen")),A(A("Hungerleiste","Unter der Ausdauer, rot ab 30 %"),A("1","Proviant, Kokosnuss oder Zwieback essen"),A("E an der Tür","Gasthaus betreten"),A("Speisekarte","Suppe, Fisch, Kapitänsplatte, Ingwertee"),A("Hungrig","Ausdauer erholt sich langsamer"),A("Ohne Nahrung","Lebensverlust außer im entspannten Spiel"),A("J","Logbuch › Sternenkompass"),A("Gasthaus","Mit Corvin sprechen und Kapitel abschließen")),A(A("Z / Rechtsklick","Maus freigeben oder einfangen"),A("F5","Ego- und Außenansicht wechseln"),A("← / →","Kamera drehen (an Land)"),A("Mausrad","Kamera und Seekarte zoomen"),A("Pos1","Kamera nach Norden ausrichten"),A("I  /  K","Inventar und Handwerk"),A("J  /  M","Aufträge und Seekarte"),A("F10 / F12","Fotomodus an/aus · Bildschirmfoto")));
	public static readonly Var LESSONS=A(A("Erste Schritte","N gibt dir am Steg eine kostenlose Jolle. Mit E kannst du sie auch selbst bauen. Drücke F fürs Ruder, dann N für den Lotsen. Nach dem Ankern gehst du mit G an Land. Öffne die Truhe mit E und folge dem Kompass zurück zum Boot.","Pfeife unterwegs mit 6 die Enten herbei. Du findest sie unter J › Entenflotte. An Land ziehst du mit 5 die Handkanone und feuerst mit Linksklick. Im Hafen bleiben die Waffen gesichert."),A("Unter vollen Segeln","Im einfachen Modus legt W ab und beschleunigt. A und D drehen den Bug, S bremst. Halte die Leertaste zum Ankern. N startet den Lotsen zum Ziel oder Kartenpunkt. Mit WASD steuerst du wieder selbst.","Lässt du das Ruder mit F los, hält die Wache den letzten Kurs. So bleibt Zeit für die Geschütze. Läuft das Schiff auf Grund, gleitet es langsam ins nächste freie Wasser. F9 wechselt zwischen Direkt- und Handruder."),A("Breitseiten und Entern","Mit 5 springst du vom Ruder zum Geschütz. Noch einmal 5 wechselt die Seite. Du kannst auch an der Reling mit E ein Geschütz wählen. Ziele mit der Maus. Wird der Ring türkis, feuere mit Linksklick. F bringt dich zurück ans Ruder.","Schwäche ein Schiff auf die Hälfte und wirf mit E den Enterhaken. Du schwingst am Seil hinüber. Nach den Matrosen stellt sich der Kapitän zum Duell. Blocke mit Q, wenn er ausholt, dann schlag zu. Der Sieger bekommt beide Schiffe. Kommandanten setzt du unter H › Erobert ein."),A("Gasthaus und Hunger","Jede Hafenstadt hat am Markt ein Gasthaus. Warme Speisen stillen den Hunger und heilen, die Kapitänsplatte stärkt zehn Minuten lang. Unterwegs isst du mit Taste 1 Proviant aus dem Rucksack. Rennen und Schwimmen machen schneller hungrig, Rasten im Hafen langsamer.","Corvin erzählt am Kamin vom Sternenkompass. Die 21 Kapitel beginnen von selbst. Unter J siehst du dein Ziel und erfährst, wann du ins Gasthaus zurückkehren musst. Aufträge findest du am Auftragsbrett."),A("Die Inselwelt","M öffnet die Seekarte. Suche Inseln nach Namen, Meer oder Planquadrat. Enter zeigt den ersten Treffer. Ein Rechtsklick setzt einen Wegpunkt, „Inselplan“ zeigt Gasthaus und Händler. F2 wechselt zur kompakten Anzeige.","Jedes der neun Meere hütet ein Siegel. Die Treppen zum Altar liegen südlich der Tempel. Mit B baust du Sonnenkai aus. L › Städte zeigt Ziele und Zölle. I › Beute zeigt Schmugglerlager und Truhen."));

	public UiHome()
	{
	}
	public static new UiHome New()=>new UiHome();

	int LastPlayed(Var slots)
	{
		int last=-1;
		for(int i=0;i<3;i++){
			if(!T(slots[i].has("name")))continue;
			long when=slots[i]["saved_at"].I;
			if(last<0||when>slots[last]["saved_at"].I||(when==slots[last]["saved_at"].I&&app.options.last_slot==i))last=i;
		}
		return last;
	}

	public Var _resume_slot(Var pick)
	{
		var client=(GameClient)app.O_;
		client.slot_cache.clear();
		Var slot=app.slots()[pick];
		if(!T(slot.has("name"))){
			open("saves",0,pick);
			app.tell("info","Diese Reise ist nicht mehr verfügbar. Wähle einen Speicherplatz.");
			return default;
		}
		app.start_solo(pick,slot.world_key);
		return default;
	}

	public Var _main()
	{
		Var x=292;
		drawing(0,0,585,370,Lam(_q1=>{Var c=Arg(_q1,0);
			UiEmblem.stamp(c,Vec2(x,91),0.86);
			UiEmblem.lettering(c,Vec2(x,200));
			return default;}));
		Var slots=app.slots();
		int last=LastPlayed(slots);
		bool resume=last>=0;
		var play=btn(x-190,333,380,78,resume?"Weitersegeln":"In See stechen","",
			resume?fn("_resume_slot").bind(last):fn("open").bind("saves"),"main");
		if(resume){
			Var trip=slots[last];
			play.blurb=trip.boat+"   ·   Stufe "+str(SimBook.level(trip.xp))+"   ·   Platz 0"+str(last+1);
		}
		btn(x-190,426,185,41,"Hafenübung","anchor",app._request_.bind(D("kind","training")),"ghost",false,true,"","Am Steg ablegen und wieder anlegen");
		btn(x+5,426,185,41,"Segelkurs","sail",app._request_.bind(D("kind","course")),"ghost",false,true,"","Mit Wind und Handruder segeln lernen");
		Var labels=A("Mehrspieler","Pirat gestalten","Einstellungen","Spiel verlassen");
		Var pics=A("crew","pirate","settings","exit");
		Var paths=A("browser","editor","settings","exit");
		if(resume){
			labels.push_front("Reisen verwalten");
			pics.push_front("save");
			paths.push_front("saves");
		}
		int step=resume?45:55;
		for(int i=0;i<labels.size().I;i++){
			btn(x-190,476+step*i,380,step-1,labels[i],pics[i],fn("open").bind(paths[i]),"menu");
		}
		drawing(0,0,584,773,Lam(_q8=>{Var c2=Arg(_q8,0);UiInk.rule(c2,Vec2(x,709),161,UiInk.alpha(UiInk.GOLD,0.44));return default;}));
		btn(104,738,179,42,"Spielanleitung","book",fn("open").bind("help"),"ghost");
		btn(288,738,174,42,"Mitwirkende","info",fn("open").bind("credits"),"ghost");
		Var note=txt("BERNSTEINSEE     /     "+ProjectSettings.get_setting("application/config/version"),1065,755,333,27,13,UiInk.CREAM,UiInk.small_font,2);
		note.add_theme_color_override("font_shadow_color",Col("010b13e5"));
		note.add_theme_constant_override("shadow_offset_y",2);
		note.add_theme_constant_override("shadow_outline_size",4);
		if(app.updates.state_==app.Updates.State.READY){
			btn(1021,694,377,49,"Update "+app.updates.candidate.version+" bereit","refresh",fn("open").bind("settings",5),"primary");
		}
		return default;
	}

	public Var _short(Var title,Var subtitle,Var pic)=>_short(title,subtitle,pic,((Var)552),((Var)319));
	public Var _short(Var title,Var subtitle,Var pic,Var w)=>_short(title,subtitle,pic,w,((Var)319));
	public Var _short(Var title,Var subtitle,Var pic,Var w,Var ht)
	{
		w=toint(w);ht=toint(ht);
		Var x=(M.x-w)*0.5;
		Var y=(M.y-ht)*0.5;
		box(x,y,w,ht,true);
		sym(pic,598,y+25,44);
		txt(title,x+24,y+80,w-48,46,27,UiInk.PALE,UiInk.title_font,1);
		cards.status_=txt(subtitle,x+37,y+132,w-74,65,18,UiInk.SUB,UiInk.TEXT,1,true);
		return Vec2(x+35,y+ht-86);
	}

	public Var _exit()
	{
		Var msg="Deine Einstellungen bleiben gespeichert.";
		if(app.updates.state_==app.Updates.State.READY)msg=app.updates.status_;
		else if(T(app.updates.busy()))msg="Die Update-Prüfung wird beim nächsten Start wiederholt.";
		Var p=_short("Spiel verlassen",msg,"exit");
		btn(p.x,p.y,229,48,"Zurück","back",fn("back"));
		btn(p.x+251,p.y,230,48,"Beenden","exit",app.quit_game_,"alert");
		return default;
	}

	public Var _joining()
	{
		Var p=_short("Aufbruch",app.progress_text(),"compass");
		btn(p.x+100,p.y,282,48,"Abbrechen","cross",app.go_home_);
		return default;
	}

	public Var _fail()
	{
		Var p=_short("Aufbruch gescheitert",app.failure,"anchor");
		btn(p.x+104,p.y,274,48,"Zum Hauptmenü","back",app.go_home_,"primary");
		return default;
	}

	public Var _drill(Var which)
	{
		which=toint(which);
		app.toast.clear();
		net.@do("drill",which);
		app.stage.camera.reset();
		{Var t1_=app.stage.camera;t1_.manual=0;}
		close();
		return default;
	}

	public Var _pause()
	{
		bool training=T(net.training);
		Var x=training?400:118;
		box(x-46,30,532,660,true);
		if(!training)VoyageCard();
		drawing(0,0,1240,210,Lam(_q1=>{Var c=Arg(_q1,0);UiEmblem.stamp(c,Vec2(x+220,114),0.73);return default;}));
		txt((net.role==NetChannel.SOLO?((Var)"Ankerpause"):((Var)"Schiffsmenü")),x,179,440,48,30,UiInk.PALE,UiInk.title_font,1);
		Var mode=(net.role==NetChannel.SOLO?((Var)("Einzelspieler  ·  Zeit angehalten")):net.title_+"  ·  Die Welt läuft weiter");
		txt(mode,x,229,440,29,16,UiInk.SUB,UiInk.TEXT,1);
		btn(x,279,440,51,"Zurück zur Reise","sail",fn("close"),"primary",false,true,"Esc");
		if(net.role==NetChannel.CLIENT)btn(x,341,440,48,"Verbindung anzeigen","crew",fn("open").bind("crew"));
		else{
			if(T(net.training))btn(x,341,440,48,"Übung neu starten","anchor",fn("_drill").bind(0));
			else {btn(x,341,440,48,"Spiel speichern","save",fn("_save_now"));}
		}
		btn(x,399,440,48,"Spielanleitung","book",fn("open").bind("help"),"base",false,true,"F1");
		btn(x,457,440,48,"Einstellungen","settings",fn("open").bind("settings"));
		if(T(net.training)){
			for(long _j=0,_je=3;_j<_je;_j++){
				Var j=_j;
				btn(x+j*149,515,143,48,A("1  Kai","2  Wind","3  Anker")[j],"",fn("_drill").bind(j+1));
			}
		}
		else{
			btn(x,515,440,48,"Zum Heimathafen retten","anchor",fn("confirm").bind("Zurück zum Heimathafen? Dein Schiff bleibt auf See. Du kannst es am Kai zurückrufen.",fn("_rescue")));
		}
		Var desc=(net.role==NetChannel.HOST?((Var)("Server schließen, die Welt speichern und zum Hauptmenü zurückkehren?")):((Var)("Reise beenden und zum Hauptmenü zurückkehren?")));
		btn(x,589,440,51,"Reise beenden","exit",fn("confirm").bind(desc,app.go_home_),"alert");
		return default;
	}

	void VoyageCard()
	{
		Var d=net.d;
		Var v=net.view_;
		bool building=T(UiNavigation.building(d));
		box(620,30,548,660,true);
		cap(building?"Dein Pirat":SimBook.HULLS[d.hull_]+"  ·  "+d.name_,650,57,488,UiInk.GOLD,1);
		Var name=building?d.name_:d.boat;
		txt(name,649,84,490,48,UiTale.room(name,UiInk.title_font,30,486),UiInk.PALE,UiInk.title_font,1);
		if(building)preview_at(655,135,478,235,"pirate",d.look_,d.gear);
		else preview_at(653,130,482,245,"ship",A(d.hull_,d.style));
		Var place=net.world.location(v.me_.p)+"   ·   "+SimBook.hm(v.clock);
		txt(place,645,373,498,35,18,UiInk.AQUA,UiInk.BOLD,1);
		line(655,421,478);
		string[] icons={"pirate","gold","compass"};
		Var stats=A("Stufe "+str(SimBook.level(d.xp)),str(d.gold)+" Gold",SimBook.plural(d.found.size(),"Insel","Inseln"));
		for(int k=0;k<3;k++){
			int x=655+161*k;
			string glyph=icons[k];
			drawing(x,439,31,34,Lam(args=>{UiInk.icon(Arg(args,0),glyph,Vec2(16,17),22,UiInk.GOLD);return default;}));
			txt(stats[k],x+37,439,119,34,UiTale.room(stats[k],UiInk.BOLD,17,118),UiInk.CREAM,UiInk.BOLD);
		}
		line(655,489,478);
		Var chapter=SimTale.now(d);
		Var head=T(chapter.is_empty())?((Var)"Deine Reise"):((Var)("Kapitel %d   ·   %s"))%A(d.story_.chapter+1,chapter.title_);
		cap(UiInk.fit(head.to_upper(),UiInk.small_font,13,476),655,508,478);
		Var task=building?UiNavigation.build_tip(net):!T(d.quest.is_empty())?UiNavigation.description(net.world,d.quest):!T(chapter.is_empty())?chapter.goal:((Var)"Erkunde die neun Meere");
		if(T(UiNavigation.can_deliver(net)))task="Mit N die Belohnung abholen";
		txt(task,655,535,476,62,20,UiInk.PALE,UiInk.BOLD,0,true);
		line(655,607,478);
		Var note=net.role==NetChannel.CLIENT?((Var)"Die Reise wird auf dem Server gespeichert."):net.last_save>0?
			((Var)("Spielstand gesichert  ·  Welt %d"))%net.world.world_seed:((Var)"Deine Reise speichert automatisch.");
		cards["save_note"]=txt(note,652,622,484,40,16,UiInk.SUB,UiInk.TEXT,1);
	}

	public Var _rescue()
	{
		command("rescue");
		close();
		return default;
	}

	public Var _save_now()
	{
		bool ok=T(net.save());
		if(T(cards.has("save_note"))){
			Var label=cards["save_note"];
			label.text=ok?"Gespeichert   ·   "+SimBook.hm(net.view_.clock)+" Uhr im Spiel":"Speichern fehlgeschlagen. Prüfe den freien Speicher.";
			label.add_theme_color_override("font_color",ok?UiInk.AQUA:UiInk.RED);
		}
		if(ok)app.tell("save","Reise gespeichert");
		return default;
	}

	public Var _saves()
	{
		frame("Deine Reisen","compass",false);
		cap("Einzelspieler",39,107,318);
		btn(408,101,224,43,"Entspannt","heart",fn("_setting").bind("relaxed",true),"tab",app.options.relaxed,true,"","Halber Schaden, schnellere Erholung und Hilfe beim Segeln");
		btn(642,101,224,43,"Klassisch","compass",fn("_setting").bind("relaxed",false),"tab",!T(app.options.relaxed),true,"","Normale Schäden und Erholung");
		btn(898,101,303,43,"Pirat gestalten","pirate",fn("open").bind("editor"));
		Var data=app.slots();
		if(focus<0||focus>2){
			int last=LastPlayed(data);
			focus=last<0?clampi(app.options.last_slot,0,2):((Var)last);
		}
		if(!T(temp.has("solo_seed")))temp.solo_seed="1877";
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var s=data[i];
			Var y=156+i*131;
			Var title=(T(s.is_empty())?((Var)("Neue Reise")):(!T(s.has("name"))?((Var)("Datei nicht lesbar")):s.name_+"  ·  Stufe "+str(SimBook.level(s.xp))));
			Var line2=(T(s.is_empty())?((Var)("Freier Speicherplatz")):(!T(s.has("name"))?((Var)("Sicherung prüfen")):((Var)("%s  ·  %d Gold  ·  %s"))%A(SimBook.HULLS[s.hull_],s.gold,SimBook.plural(s.found.size(),"Insel","Inseln"))));
			row(37,y,527,113,title,line2,(T(s.is_empty())?((Var)"plus"):((Var)"ship")),fn("choose").bind(i),focus==i,"0"+str(i+1));
		}
		Var mode_text=(T(app.options.relaxed)?((Var)("Halber Schaden und kostenlose Reparaturen im Hafen.")):((Var)("Normaler Schaden. Reparaturen kosten Material.")));
		txt(mode_text,42,551,525,32,17,UiInk.AQUA,UiInk.BOLD);
		txt("Du kannst jederzeit wechseln. Die Reise speichert automatisch.",42,584,522,32,16,UiInk.SUB,UiInk.TEXT);
		btn(37,633,199,50,"Zurück","back",fn("back"));
		btn(249,633,315,50,"Reise-Archiv","book",fn("open").bind("archive",focus));
		Var s2=data[focus];
		box(589,156,615,459);
		if(T(s2.is_empty())){
			txt("Die Bernsteinsee",622,179,553,51,29,UiInk.PALE,UiInk.title_font);
			paragraph("In Sonnenkai bekommst du mit N eine Jolle oder baust dein Boot selbst. Drücke F am Steg und dann N für die erste Schatzfahrt.",624,250,515,88,18,UiInk.CREAM);
			line(624,356,539);
			cap("Weltenschlüssel",624,373,405);
			edit("solo_seed",624,406,322,temp.solo_seed,"1877",9);
			btn(959,406,205,43,"Zufällig","refresh",fn("_new_seed").bind("solo_seed"));
			paragraph("Der Schlüssel bestimmt die Lage und Form der Inseln. Für deine erste Reise empfehlen wir 1877.",624,467,522,62);
			txt("841 Inseln   ·   9 Meere   ·   60 Häfen",624,547,526,41,20,UiInk.AQUA);
		}
		else if(T(s2.has("name"))){
			preview_at(619,174,554,305,"ship",A(s2.hull_,s2.style));
			txt(s2.boat,612,477,570,41,27,UiInk.PALE,UiInk.title_font,1);
			txt(((Var)("%s  ·  %d Siegel  ·  Welt %d"))%A(SimBook.plural(s2.done,"Auftrag","Aufträge"),s2.get("seals",A()).size(),s2.world_key),612,527,570,32,18,UiInk.SUB,UiInk.BOLD,1);
			txt("Zuletzt gespeichert am "+s2.date,612,568,570,28,15,UiInk.SUB,UiInk.TEXT,1);
		}
		else {paragraph("Auch die Sicherung ist nicht lesbar. Die Dateien bleiben erhalten. Wähle eine andere Reise.",623,261,535,133,19);}
		if(T(s2.has("name"))){
			btn(590,633,213,50,"Archivieren","save",fn("confirm").bind("Reise archivieren und den Platz freigeben? Du kannst sie im Reise-Archiv zurückholen.",fn("_archive").bind(focus)));
		}
		btn(822,633,382,50,(T(s2.is_empty())?((Var)("Neue Reise beginnen")):((Var)"Weitersegeln")),"ship",fn("_begin_solo"),"primary",false,T(s2.is_empty())||T(s2.has("name")));
		return default;
	}

	string[] archived;
	readonly System.Collections.Generic.Dictionary<string,Var> archiveData=new System.Collections.Generic.Dictionary<string,Var>();

	public Var ArchivePage()
	{
		var client=(GameClient)app.O_;
		if(archived==null){
			archived=VoyageArchive.Names(client.qa.Str);
			archiveData.Clear();
		}
		frame("Reise-Archiv","book",false);
		btn(37,633,227,50,"Zurück","back",fn("back"));
		if(archived.Length==0){
			sym("compass",585,195,70);
			txt("Noch keine Reisen im Archiv",180,284,880,60,30,UiInk.PALE,UiInk.title_font,1);
			txt("Archiviere eine Reise, um den Speicherplatz für ein neues Abenteuer freizugeben.",122,361,996,36,19,UiInk.CREAM,UiInk.TEXT,1);
			txt("Von hier aus kannst du sie jederzeit auf einen freien Platz zurückholen.",122,399,996,36,18,UiInk.SUB,UiInk.TEXT,1);
			return default;
		}
		const int pageSize=5;
		int first=(int)sheet.I*pageSize;
		int end=System.Math.Min(archived.Length,first+pageSize);
		if(focus<first||focus>=end)focus=first;
		cap("Archivierte Reisen",39,102,490);
		for(int i=first;i<end;i++){
			string key=archived[i];
			if(!archiveData.TryGetValue(key,out Var profile))archiveData[key]=profile=VoyageArchive.Preview(client.qa.Str,key);
			var name=profile==Nil?((Var)"Datei nicht lesbar"):profile.name_+"  ·  "+profile.get("boat","Morgenstern");
			var desc=profile==Nil?((Var)"Die Dateien bleiben erhalten."):profile.date+"   ·   Stufe "+str(SimBook.level(profile.xp));
			row(37,141+(i-first)*89,545,80,name,desc,"ship",fn("choose").bind(i),focus==i);
		}
		steps(45,590,529,archived.Length,pageSize);
		var chosen=archived[focus.I];
		Var d=archiveData[chosen];
		box(609,143,593,463);
		if(d==Nil){
			paragraph("Diese Reise und ihre Sicherung sind beschädigt. Die Dateien bleiben im Archiv.",655,291,490,138,20);
			return default;
		}
		preview_at(624,156,562,257,"ship",A(d.hull_,d.get("style",A(0,0,0,1))));
		txt(UiInk.fit(d.get("boat","Morgenstern"),UiInk.title_font,26,525),630,427,551,41,26,UiInk.PALE,UiInk.title_font,1);
		txt(SimBook.HULLS[d.hull_]+"   ·   "+str(d.gold)+" Gold   ·   "+SimBook.plural(d.get("done",0),"Auftrag","Aufträge"),626,478,559,30,18,UiInk.CREAM,UiInk.BOLD,1);
		line(656,524,499);
		int dest=-1;
		Var slots=app.slots();
		for(int n=0;n<3;n++){
			int i=((int)tab.I+n)%3;
			if(T(slots[i].is_empty())){dest=i;break;}
		}
		txt(dest<0?"Archiviere zuerst eine andere Reise.":"Die Kopie im Archiv bleibt erhalten.",624,543,560,36,17,UiInk.SUB,UiInk.TEXT,1);
		btn(747,633,455,50,dest<0?"Alle Speicherplätze belegt":"Auf Platz 0"+(dest+1)+" wiederherstellen","save",fn("_restore_trip").bind(chosen,dest),"primary",false,dest>=0);
		return default;
	}

	public Var _restore_trip(Var name,Var target)
	{
		var client=(GameClient)app.O_;
		if(client.RestoreTrip(name.Str,(int)target.I)){
			client.options.last_slot=target;
			open("saves",0,target);
			app.tell("save","Reise wiederhergestellt. Das Original bleibt im Archiv.");
		}
		else{
			archived=null;
			app.tell("hurt","Kopieren fehlgeschlagen. Prüfe den freien Speicherplatz.");
			refresh();
		}
		return default;
	}

	public void ForgetArchive()
	{
		archived=null;
		archiveData.Clear();
	}

	public Var _archive(Var idx)
	{
		if(!T(app.archive_slot(idx)))app.tell("hurt","Das Archiv konnte nicht angelegt werden.");
		else {app.tell("save","Reise im Archiv gesichert.");}
		refresh();
		return default;
	}

	public Var _new_seed(Var k)
	{
		temp[k]=str(randi_range(10,999999999));
		refresh();
		return default;
	}

	public Var _begin_solo()
	{
		if(T(app.slots()[focus].is_empty())&&(!T(temp.solo_seed.is_valid_int())||toint(temp.solo_seed)<1)){
			app.tell("hurt","Verwende eine Zahl von 1 bis 999999999.");
			return default;
		}
		app.start_solo(focus,clampi(toint(temp.solo_seed),1,999999999));
		return default;
	}

	public Var _editor()
	{
		frame("Pirat gestalten","pirate",false);
		preview_at(45,93,494,506,"pirate",appearance);
		txt("Zum Drehen mit der Maus ziehen",54,604,471,32,16,UiInk.SUB,UiInk.TEXT,1);
		btn(128,645,328,45,"Zufälliges Aussehen","refresh",fn("_random_pirate"));
		cap("Name deines Piraten",587,94,572);
		(edit("pirate",587,124,594,new_name,"Name",20).text_changed).connect(Lam(_q0=>{Var t=Arg(_q0,0);new_name=t;return default;}));
		if(appearance.size()<9)appearance.append(0);
		for(long _i=0,_ie=9;_i<_ie;_i++){
			Var i=_i;
			Var n=A(8,0,7,1,6,2,3,4,5)[i];
			Var y=181+i*48;
			if(In(n,A(0,1,4,5))){
				txt(OPTIONS[n],589,y,206,42,16,UiInk.SUB);
				Var col=(n==0?SimBook.SKINS:(n==1?SimBook.HAIR:SimBook.COLORS));
				foreach(Var k in Iter(col.size())){
					Var c=btn(804+47*k,y,41,39,"","",fn("_select_color").bind(n,k),"color",appearance[n]==k,true,"",LOOKS[n][k]);
					c.shade=Col(col[k]);
				}
			}
			else {cycle(588,y,594,OPTIONS[n],LOOKS[n][appearance[n]],fn("_cycle_look").bind(n));}
		}
		line(584,620,605);
		btn(588,642,234,48,"Verwerfen","back",fn("back"));
		btn(838,642,343,48,"Übernehmen","tick",fn("_apply_look"),"primary");
		return default;
	}

	public Var _select_color(Var i,Var k)
	{
		i=toint(i);k=toint(k);
		appearance[i]=k;
		refresh();
		return default;
	}

	public Var _cycle_look(Var dir,Var i)
	{
		dir=toint(dir);i=toint(i);
		_select_color(i,posmod(appearance[i]+dir,LOOKS[i].size()));
		return default;
	}

	public Var _random_pirate()
	{
		for(long _i=0,_ie=9;_i<_ie;_i++){
			Var i=_i;
			appearance[i]=randi_range(0,LOOKS[i].size()-1);
		}
		refresh();
		return default;
	}

	public Var _apply_look()
	{
		Var clean=SimBook.clean(new_name,20);
		if(clean.length()<2){
			app.tell("hurt","Gib mindestens zwei Buchstaben oder Ziffern ein.");
			return default;
		}
		{Var t2_=app.options;t2_.name_=clean;}
		{Var t3_=app.options;t3_.look_=appearance.duplicate();}
		app.save_config();
		app.tell("save","Profil gespeichert · "+clean);
		if(previous=="saves")open("saves",0,temp.get("edit_slot",0));else open("main");
		return default;
	}

	public Var _browser()
	{
		frame("Mehrspieler","crew",false);
		tabs(A("Server finden","Server eröffnen"),33,100,1173);
		if(tab==0)_browse();
		else {_host();}
		return default;
	}

	public Var _browse()
	{
		cap("Lokales Netzwerk und bekannte Adressen",37,170,531);
		btn(566,158,174,43,"Aktualisieren","refresh",fn("_scan"));
		Var list=finder.servers;
		if(T(list.is_empty())){
			box(35,216,704,395);
			sym("compass",353,291,70);
			txt((T(finder.loading)?((Var)("Suche läuft …")):((Var)("Keine Server gefunden"))),55,390,663,40,22,UiInk.PALE,UiInk.title_font,1);
			Var desc="Bei einem privaten Server kannst du die Adresse rechts direkt eingeben.";
			if(finder.error_!="")desc=finder.error_;
			txt(desc,106,436,563,65,17,UiInk.SUB,UiInk.TEXT,1,true);
		}
		else{
			foreach(Var i in Iter(mini(5,list.size()-sheet*5))){
				Var k=i+sheet*5;
				Var entry=list[k];
				Var sub=((Var)("%s · %s · %s"))%A(entry.ip+":"+str(entry.port),(T(entry.pvp)?((Var)"PvP"):((Var)"PvE")),(T(entry.@private)?((Var)("Mit Passwort")):((Var)"Offen")));
				row(35,216+i*79,704,72,entry.name_,sub,(T(entry.@private)?((Var)"lock"):((Var)"anchor")),fn("_select_server").bind(k),focus==k,((Var)("%d / %d"))%A(entry.current,entry.max_));
			}
			steps(162,639,424,list.size(),5);
		}
		box(761,157,445,518);
		txt("Direkt verbinden",791,180,379,40,22,UiInk.PALE,UiInk.title_font);
		cap("Adresse oder Hostname",792,244,360);
		edit("server",792,272,383,temp.server,"127.0.0.1",126);
		cap("UDP-Port",792,333,360);
		edit("port",792,361,383,temp.port,"27640",5);
		cap("Passwort",792,422,360);
		(edit("password",792,450,383,temp.password,"Nur für geschützte Server",52,true).text_submitted).connect(Lam(_q6=>{Var t=Arg(_q6,0);_join();return default;}));
		txt("Als "+app.options.name_,792,515,384,47,18,UiInk.SUB,UiInk.TEXT);
		btn(792,593,383,51,"Beitreten","sail",fn("_join"),"primary");
		return default;
	}

	public Var _scan()
	{
		sheet=0;
		focus=-1;
		finder.refresh(app.options.recent);
		refresh();
		return default;
	}

	public Var _select_server(Var k)
	{
		k=toint(k);
		if(k>=finder.servers.size())return default;
		temp.server=finder.servers[k].ip;
		temp.port=str(finder.servers[k].port);
		temp.password="";
		choose(k);
		return default;
	}

	public Var _valid_port()
	{
		if(!T(temp.port.is_valid_int())||toint(temp.port)<1024||toint(temp.port)>65534){
			app.tell("hurt","Der UDP-Port muss zwischen 1024 und 65534 liegen.");
			return tobool(false);
		}
		return tobool(true);
	}

	public Var _join()
	{
		if(!T(_valid_port()))return default;
		if(T(temp.server.strip_edges().is_empty()))return app.tell("hurt","Gib eine Serveradresse ein.");
		app.join_game(temp.server.strip_edges(),toint(temp.port),temp.password);
		temp.password="";
		return default;
	}

	public Var _host()
	{
		box(34,162,692,514);
		cap("Servername",63,182,355);
		edit("title",63,212,630,temp.title_,"Bernsteinsee",30);
		cap("UDP-Port",63,277,204);
		edit("port",63,306,164,temp.port,"27640",5);
		cap("Spielplätze",260,277,203);
		cycle(258,307,195,"Max.",str(temp.slots_),fn("_slots"));
		cap("Weltenschlüssel",487,277,202);
		edit("seed",487,306,206,temp.seed,"1877",9);
		cap("Passwort",63,370,392);
		edit("password",63,400,630,temp.password,"Leer lassen für offenen Zugang",52,true);
		for(long _j=0,_je=2;_j<_je;_j++){
			Var j=_j;
			txt(A("Kämpfe zwischen Spielern","Im Serverbrowser sichtbar")[j],64,468+55*j,450,40,18);
			Var k=A("mode","listed")[j];
			toggle(565,468+55*j,128,temp[k],fn("_switch_temp").bind(k));
		}
		line(62,584,632);
		txt("Sonnenkai und alle Häfen bleiben geschützt.",64,596,626,52,16,UiInk.SUB,UiInk.TEXT);
		txt("Gemeinsam auf See",765,185,432,51,26,UiInk.PALE,UiInk.title_font);
		paragraph("Diese Welt wird auf deinem PC gespeichert. Derselbe Port setzt die vorhandene Welt mit ihrem ursprünglichen Schlüssel fort.",766,255,424,110,18);
		paragraph("Im lokalen Netzwerk finden andere deine Welt über den Browser. Über das Internet brauchen sie deine erreichbare Adresse und den UDP-Port.",766,382,424,119,18);
		paragraph("Beim Verlassen des Spiels wird die Sitzung für alle beendet.",766,506,424,70,17,UiInk.CREAM);
		btn(764,614,430,54,"Welt eröffnen","ship",fn("_launch_host"),"primary");
		return default;
	}

	public Var _slots(Var dir)
	{
		dir=toint(dir);
		temp.slots_=posmod(temp.slots_-1+dir,32)+1;
		refresh();
		return default;
	}

	public Var _switch_temp(Var k)
	{
		temp[k]=!T(temp[k]);
		refresh();
		return default;
	}

	public Var _launch_host()
	{
		if(!T(_valid_port()))return default;
		if(!T(temp.seed.is_valid_int())||toint(temp.seed)<1)return app.tell("hurt","Gib eine positive Zahl als Weltenschlüssel ein.");
		app.host_game(D("port",toint(temp.port),"title",temp.title_,"seed",toint(temp.seed),"listed",temp.listed,"pvp",temp.mode_,"max",temp.slots_,"password",temp.password));
		temp.password="";
		return default;
	}

	public Var _settings()
	{
		frame("Einstellungen","settings",false);
		tabs(A("Anzeige","Grafik","Ton und Kamera","Spiel","Segeln","Updates","Gespräche"),34,100,1171);
		box(34,159,717,481);
		Var hints=A();
		{
			Var t4_=tab;
			if(t4_==0){
				_setting_choice(0,"Anzeigemodus","display",A(0,1,2),app.DISPLAY_NAMES);
				Var screen=app.screen_index();
				Var full=DisplayServer.screen_get_size(screen);
				if(app.options.display_==0){
					Var sizes=app.window_sizes();
					Var size_names=sizes.map(Lam(_q4=>{Var s=Arg(_q4,0);return ((Var)("%d × %d"))%A(s.x,s.y);}));
					_setting_choice(1,"Fenstergröße","window",sizes.map(Lam(_q7=>{Var s2=Arg(_q7,0);return app.size_text(s2);})),size_names);
				}
				else {_setting_info(1,"Auflösung",((Var)("%d × %d  ·  Bildschirm"))%A(full.x,full.y));}
				Var count=DisplayServer.get_screen_count();
				if(count>1){
					Var screens=A(-1);
					Var screen_names=A("Automatisch");
					foreach(Var n in Iter(count)){
						Var s3=DisplayServer.screen_get_size(n);
						screens.append(n);
						screen_names.append(((Var)("Nr. %d  ·  %d × %d%s"))%A(n+1,s3.x,s3.y,(n==DisplayServer.get_primary_screen()?((Var)("  ·  Haupt")):((Var)""))));
					}
					_setting_choice(2,"Bildschirm","screen",screens,screen_names);
				}
				else {_setting_info(2,"Bildschirm",((Var)("Nr. 1  ·  %d × %d"))%A(full.x,full.y));}
				_setting_choice(3,"Bildrate","fps_limit",A(30,60,90,120,144,165,240,0),A("30 FPS","60 FPS","90 FPS","120 FPS","144 FPS","165 FPS","240 FPS","Unbegrenzt"));
				_setting_check(4,"Vertikale Synchronisation","vsync");
				_setting_check(5,"Im Hintergrund Strom sparen","idle_saver");
				hints=A("Anzeige","Das Fenster lässt sich frei ziehen und mit der Maus vergrößern. Randloses Fenster füllt den Bildschirm ohne Rahmen und wechselt schnell mit Alt+Tab. Vollbild übernimmt den Bildschirm exklusiv und läuft oft am flüssigsten.","F11 oder Alt+Eingabe wechselt jederzeit zwischen Fenster und Vollbild. Im Hintergrund läuft das Spiel mit höchstens 30 Bildern pro Sekunde.");
			}
			else if(t4_==1){
				_setting_choice(0,"Detailstufe","quality",A(0,1,2,3),A("Sparsam","Mittel","Hoch","Ultra"));
				_setting_choice(1,"Renderauflösung","render",app.RENDER_SCALES,app.RENDER_SCALES.map(Lam(_q14=>{Var v=Arg(_q14,0);return ((Var)("%d %%"))%v;})));
				_setting_choice(2,"Kantenglättung","aa",A(0,1,2,3),A("Aus","2× MSAA","4× MSAA","8× MSAA"));
				_setting_check(3,"Schatten  ·  ab Mittel","shadows");
				_setting_check(4,"Spiegelungen  ·  ab Hoch","reflections");
				_setting_check(5,"Ego-Perspektive  ·  F5","ego");
				_setting_range(7,"Helligkeit","brightness",6,13);
				Var angle=app.options.fov;
				txt((T(app.options.ego)?((Var)("Sichtfeld · Ego")):((Var)"Sichtfeld")),64,525,214,42,18);
				Var slider=(Var)new HSlider();
				slider.min_value=35;
				slider.max_value=100;
				slider.value_=angle;
				slider.position_=Vec2(314,535);
				slider.size_=Vec2(285,24);
				panel.add_child(slider);
				Var degrees=txt(str((T(app.options.ego)?roundi(SimBook.ego_fov(angle)):angle))+"°",622,525,89,42,18);
				slider.value_changed.connect(Lam(_q19=>{Var value=Arg(_q19,0);
					{Var t5_=app.options;t5_.fov=toint(value);}
					degrees.text=str((T(app.options.ego)?roundi(SimBook.ego_fov(value)):toint(value)))+"°";
					app.save_config();
					return default;}));
				hints=A("Darstellung","Die Detailstufe steuert Sichtweite, Vegetation, Licht und Wasser. Auf schwächeren Geräten helfen die Stufen Sparsam oder Mittel.","Eine geringere Renderauflösung berechnet die 3D-Welt mit weniger Pixeln und entlastet die Grafikkarte. Menüs und Schrift bleiben scharf.");
			}
			else if(t4_==2){
				_setting_range(0,"Gesamtlautstärke","volume",0,10);
				_setting_range(1,"Musik","music",0,10);
				_setting_range(2,"Effekte","effects",0,10);
				_setting_range(3,"Umgebung","ambience",0,10);
				_setting_range(4,"Mausempfindlichkeit","sensitivity",2,20);
				_setting_range(5,"Erschütterungen","shake",0,10);
				_setting_check(6,"Kamera folgt dem Schiff","follow");
				_setting_range(7,"Brandung","waves",0,10);
				hints=A("Auf dem Wasser","Die Maus dreht den Blick. Z gibt den Zeiger frei. F5 wechselt die Ansicht. Das Sichtfeld findest du unter Grafik.","Bei automatischer Kameraführung schwenkt der Blick kurz nach der letzten Drehung wieder in Fahrtrichtung.");
			}
			else if(t4_==3){
				string[] rows={"Missionstipps","Rohstoffe in der Nähe markieren","Schadenszahlen","Spielernamen","Netzwerk und Bildrate anzeigen","Chat im Spiel anzeigen","Einfache Bootssteuerung","Entspannt spielen   ·   nur Einzelspieler","Kompakte Anzeige   ·   F2"};
				string[] keys={"tutorial","nodes","numbers","names","stats","chat","comfort","relaxed","compact_hud"};
				// Neun Zeilen stehen enger als auf den anderen Seiten, damit alle im Kasten bleiben.
				for(int i=0;i<rows.Length;i++)_setting_check(i,rows[i],keys[i],51);
				hints=A("Deine Reise","Im entspannten Abenteuer sinkt der Schaden für dich und dein Schiff um die Hälfte. Du erholst dich schneller. Im Hafen wird dein festgemachtes oder verankertes Schiff kostenlos repariert.","F2 blendet die großen Anzeigen aus. Mit Z kannst du die Schaltflächen vorübergehend wieder einblenden. Die Hafenübung zeigt immer alle Hilfen.");
			}
			else if(t4_==4){
				foreach(Var i in Iter(app.SAIL_KEYS.size())){
					Var x=50+toint(i/10)*344;
					Var y=170+i%10*46;
					txt(app.SAIL_NAMES[i],x,y,193,39,16,UiInk.CREAM);
					Var label=UiHud.key_name(app.options.sail_keys[i]);
					btn(x+185,y,139,38,(app.rebind==i?((Var)("Drücken …")):label),"",fn("_listen").bind(i));
				}
				btn(791,506,391,49,"Standardbelegung","back",fn("_reset_keys"));
				hints=A("Am Steuer","Wähle eine Taste und drücke die neue Belegung. Esc bricht ab. Belegte Segeltasten tauschen die Plätze. An Land gelten weiterhin die normalen Tasten.",UiHud.key_name(app.options.sail_keys[5])+" trimmt am Rad. Taste 2 repariert im Abenteuer.");
			}
			else if(t4_==5){
				Var up=app.updates;
				_setting_info(0,"Installierte Version",up.current+"   ·   Windows x64");
				line(65,236,644);
				if(T(up.installed)){
					txt("Automatisch herunterladen und installieren",64,257,479,41,18);
					toggle(555,257,156,app.options.auto_updates,fn("_setting").bind("auto_updates",!T(app.options.auto_updates)));
				}
				else {txt("Manuelle Installation",64,257,618,41,18);}
				cap("Status",65,334,585);
				cards.update_status=paragraph(up.description(),65,369,617,85,19,UiInk.CREAM);
				if(T(up.installed)&&up.state_==app.Updates.State.READY){
					if(!T(app.playing))btn(64,478,644,50,"Jetzt installieren und neu starten","refresh",app.restart_for_update_,"primary");
					else {paragraph("Du kannst deine Reise in Ruhe fortsetzen.",65,476,620,49);}
				}
				else if(T(up.installed))btn(64,478,644,50,"Jetzt nach Updates suchen","refresh",up.check_,"base",false,!T(up.busy()));
				btn(64,547,644,50,"Downloads auf GitHub","book",sfn(typeof(OS),"shell_open").bind(up.RELEASES+"latest"));
				hints=A("Spielupdates","Beim Start sucht das Spiel auf GitHub nach neuen Versionen. Das Update lädt im Hintergrund und wird beim Beenden installiert. Du kannst auch offline spielen.","Die Signatur und der Inhalt jedes Updates werden geprüft. Spielstände und Einstellungen bleiben erhalten.");
			}
			else if(t4_==6){
				Var mind=app.parley.mind;
				mind.check();
				_setting_check(0,"Mikrofon für Gespräche und Crew","mic");
				_setting_check(1,"Im Gespräch freihändig   ·   sonst Leertaste halten","handsfree");
				_setting_check(2,"Bewohner sprechen laut","voices");
				_setting_range(3,"Lautstärke der Stimmen","speech",0,10);
				_setting_check(4,"Sprachmodell für freie Antworten","brain");
				line(65,474,644);
				cards.brain=paragraph(_brain_text(),65,482,617,64,17,UiInk.CREAM);
				Var ready_to_load=In(mind.status_,A(mind.EMPTY,mind.SLEEPING,mind.UNKNOWN))&&mind.model_=="";
				btn(64,566,644,50,(T(ready_to_load)?((Var)("Sprachmodell laden · %s"))%mind.MODEL_SIZE:(mind.status_==mind.PULLING?((Var)("Wird geladen …")):(mind.status_==mind.MISSING?((Var)("Ollama im Browser öffnen")):((Var)("Status prüfen"))))),"refresh",fn("_brain_button"),"base",false,mind.status_!=mind.PULLING);
				hints=A("Gespräche","Halte 7 und rufe der Crew zu: „Segel setzen“, „Kurs Nord“, „Feuer!“. Mit E sprichst du Bewohner an. Das Mikrofon ist nur offen, solange du 7 hältst oder ein Gespräch läuft. Aufnahmen bleiben auf diesem PC. Alle Stimmen sind künstlich.","Mit einem Sprachmodell antworten die Bewohner auf alles, was du sagst. Es läuft über das kostenlose Programm Ollama. Ohne Modell verstehen sie Fragen zu Insel, Leuten, Wegen und Wünschen.");
			}
		}
		txt(hints[0],786,193,403,49,26,UiInk.PALE,UiInk.title_font);
		paragraph(hints[1],788,261,399,140,18,UiInk.CREAM);
		line(787,430,395);
		paragraph(hints[2],788,444,395,tab==4?54:137,17);
		btn(786,590,399,50,"Fertig","tick",fn("back"),"primary");
		txt("Änderungen werden sofort übernommen.",41,655,685,36,16,UiInk.SUB,UiInk.TEXT);
		return default;
	}

	public Var _brain_text()
	{
		Var mind=app.parley.mind;
		if(!T(app.options.brain))return (Var)("Ausgeschaltet. Die Bewohner antworten mit ihrem eigenen Wissen.");
		{
			Var t6_=mind.status_;
			if(t6_==mind.READY)return "Bereit: "+mind.model_;
			else if(t6_==mind.PULLING)return ((Var)("%s von ollama.com   ·   %s"))%A(mind.MODEL,mind.note_);
			else if(t6_==mind.MISSING)return (Var)("Ollama ist nicht installiert. Die Bewohner antworten mit ihrem eigenen Wissen.");
			else if(t6_==mind.EMPTY||t6_==mind.SLEEPING){
				return (mind.note_!=""?mind.note_:((Var)("Noch kein Sprachmodell vorhanden. Empfohlen: %s (%s) von ollama.com."))%A(mind.MODEL,mind.MODEL_SIZE));
			}
		}
		return (Var)("Status wird geprüft …");
	}

	public Var _brain_button()
	{
		Var mind=app.parley.mind;
		if(mind.status_==mind.MISSING)OS.shell_open("https://ollama.com/download");
		else if(mind.status_==mind.READY)mind.check();
		else {mind.download();}
		refresh();
		return default;
	}

	public Var _listen(Var i)
	{
		app.rebind=i;
		refresh();
		return default;
	}

	public Var _reset_keys()
	{
		app.rebind=-1;
		_setting("sail_keys",app.SAIL_KEYS.duplicate());
		return default;
	}

	public Var _setting_check(Var i,Var title,Var k)=>_setting_check(i,title,k,((Var)58));
	public Var _setting_check(Var i,Var title,Var k,Var step)
	{
		Var y=177+toint(i)*step;
		txt(title,63,y,468,40,18,UiInk.CREAM);
		toggle(555,y,156,app.options[k],fn("_setting").bind(k,!T(app.options[k])));
		return default;
	}

	public Var _setting_choice(Var i,Var title,Var k,Var values,Var names)
	{
		i=toint(i);
		Var idx=maxi(0,values.find(app.options[k]));
		cycle(64,177+i*58,648,title,names[idx],Lam(_q6=>{Var delta=Arg(_q6,0);
			Var value=values[posmod(idx+delta,values.size())];
			if(k=="display")app.set_display(value);
			_setting(k,value);
			return default;}));
		return default;
	}

	public Var _setting_info(Var i,Var title,Var value)
	{
		i=toint(i);
		Var y=177+i*58;
		txt(title,64,y,233,41,16,UiInk.SUB);
		txt(value,297,y,415,41,17,UiInk.alpha(UiInk.CREAM,0.62),UiInk.BOLD,1);
		return default;
	}

	public Var _setting_range(Var i,Var title,Var k,Var lo,Var hi)
	{
		i=toint(i);lo=toint(lo);hi=toint(hi);
		Var n=roundi(app.options[k]*10);
		Var y=177+58*i;
		txt(title,64,y,263,42,17);
		btn(326,y,43,42,"","minus",fn("_setting").bind(k,(n-1)*0.1),"icon",false,n>lo);
		pip(381,y+18,208,7,tofloat(n)/hi);
		txt(((Var)("%d %%"))%(n*10),595,y,68,42,16,UiInk.PALE,UiInk.BOLD,1);
		btn(668,y,43,42,"","plus",fn("_setting").bind(k,(n+1)*0.1),"icon",false,n<hi);
		return default;
	}

	public Var _setting(Var k,Var value)
	{
		{Var t7_=app.options;t7_[k]=value;}
		app.apply_option(k);
		app.save_config();
		refresh();
		return default;
	}

	public Var _help()
	{
		frame("Seefahrerhandbuch","book",false);
		tabs(HELP_TABS,35,101,1169);
		box(34,164,598,513);
		foreach(Var i in Iter(mini(8,HELPS[tab].size()))){
			Var e=HELPS[tab][i];
			Var y=187+59*i;
			box(59,y,163,43,false,Col("071f2b"));
			txt(e[0],61,y,158,43,16,UiInk.GOLD,UiInk.BOLD,1);
			txt(e[1],246,y,373,43,17,UiInk.CREAM,UiInk.TEXT,0,true);
		}
		Var text=LESSONS[tab];
		txt(text[0],666,190,527,48,25,UiInk.PALE,UiInk.title_font);
		paragraph(text[1],669,250,507,152,19,UiInk.CREAM);
		line(670,419,505);
		paragraph(text[2],669,432,507,148,18);
		if(tab<HELP_TABS.size()-1)btn(899,622,280,48,"Weiter","right",fn("go_tab").bind(tab+1),"primary");
		else {btn(899,622,280,48,"Schließen","tick",fn("back"),"primary");}
		return default;
	}

	public Var _credits()
	{
		frame("Mitwirkende und Lizenzen","info",false);
		drawing(0,0,1240,675,Lam(_q0=>{Var c=Arg(_q0,0);
			UiEmblem.stamp(c,Vec2(302,271),0.9);
			UiEmblem.lettering(c,Vec2(302,389));
			return default;}));
		Var lines=A(
			A("Spielwelt, Grafik und Klang","Eigene Inseln, Schiffe, Musik und Klänge. Materialtexturen von Poly Haven (CC0), Quellen im Ordner Lizenzen."),
			A("Figuren und Bewegungen","Nach Vorlagen von Quaternius (CC0), für dieses Spiel in Blender umgebaut."),
			A("Stimmen","Alle Stimmen sind künstlich erzeugt: Pocket TTS von Kyutai (CC BY 4.0), Qwen3-TTS von Alibaba (Apache 2.0), ONNX Runtime von Microsoft (MIT)."),
			A("Unity","Entwickelt mit Unity und C#. Spielwelt, Schiffe und Figuren entstehen zur Laufzeit."),
			A("Schriften und Lizenztexte","Cinzel von Natanael Gama und Lato von Łukasz Dziedzic (SIL Open Font License 1.1). Alle Lizenztexte liegen im Ordner Lizenzen beim Spiel."));
		foreach(Var i in Iter(lines.size())){
			Var y=119+99*i;
			txt(lines[i][0],570,y,602,32,20,UiInk.PALE,UiInk.BOLD);
			paragraph(lines[i][1],570,y+28,607,56,16);
		}
		btn(570,623,603,49,"Zurück","back",fn("back"),"primary");
		return default;
	}
}
}
