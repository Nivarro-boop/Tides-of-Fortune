#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public partial class UiJournal : UiShipyard
{
	public static readonly Var FACTION_SIGILS=A("trade","combat","compass");
	public static readonly Var REGIONS_TEXT=A("Zwischen verschneiten Kiefern bewachen die Nordwinde den ersten Stern.","Über dem hellen Wasser liegt eine Insel, die man schon am weißen Sand erkennt.","Die roten Felsen bergen ein altes Tor hoch über dem Wüstenmeer.","Im dichten Dschungel ragt das Dach der alten Tempel aus den Baumkronen.","Die Seekarten des Sonnenkais zeigen eine große Insel im Nordosten der Bernsteinsee.","Jenseits der grünen Kalksteinsäulen erhebt sich das Heiligtum der Drachen.","Unter Basalt und Asche glüht ein Siegel, das den Ausbruch überstand.","Wo die Riffe im flachen Wasser leuchten, suchen Taucher nach dem Stern von Süden.","Folge dem Wind nach Südosten, bis hinter den Klippen ein letzter Tempel auftaucht.");

	public UiJournal()
	{
	}
	public static new UiJournal New()=>new UiJournal();

	ChartSearch atlasIndex;
	string atlasQuery = "";
	int atlasFilter;
	Var plan_for=-1;

	internal bool EndSearch(bool rebuild = true)
	{
		if (atlasIndex == null) return false;
		atlasIndex = null;
		atlasFilter = 0;
		atlasQuery = "";
		sheet = 0;
		if (rebuild) refresh();
		return true;
	}

	Var ToggleSearch()
	{
		if (!EndSearch()){
			atlasIndex = new ChartSearch(net.world);
			sheet = 0;
			refresh();
		}
		return default;
	}

	Var ShowIsland(int id)
	{
		Var a = net.world.islands[id];
		chart_point = a.kind == 0 ? net.world.dock(id) : a.p;
		map_scroll = chart_point;
		map_zoom = 5;
		focus = id;
		EndSearch();
		return default;
	}

	void IslandSearch()
	{
		const int perPage = 5;
		var hits = atlasIndex.Find(net.world, net.d.found, net.view_.me_.p, atlasQuery, atlasFilter);
		cap("Inselsuche",868,158,213);
		txt(hits.Count+" Treffer",1073,156,128,30,15,UiInk.AQUA,UiInk.BOLD,2);
		Var input = edit("island",867,191,334,atlasQuery,"Name, Meer oder Planquadrat",36);
		input.text_changed.connect(Lam(args=>{
			atlasQuery = Arg(args,0).Str;
			sheet = 0;
			refresh();
			return default;
		}));
		input.text_submitted.connect(Lam(args=>{
			if(atlasIndex == null) return default;
			var current = atlasIndex.Find(net.world, net.d.found, net.view_.me_.p, Arg(args,0).Str, atlasFilter);
			return current.Count > 0 ? ShowIsland(current[0]) : default;
		}));
		input.grab_focus();
		string[] filters = {"Alle","Häfen","Entdeckt"};
		for(int k=0; k<filters.Length; k++){
			int choice=k;
			Var button=btn(867+k*113,244,108,38,filters[k],"",Lam(_=>{
				atlasFilter=choice;
				sheet=0;
				refresh();
				return default;
			}),"tab",atlasFilter==k);
			button.text_size=16;
		}
		sheet = clampi(sheet,0,System.Math.Max(0,(hits.Count-1)/perPage));
		int start=(int)sheet.I*perPage;
		for(int j=0; j<perPage && start+j<hits.Count; j++){
			int id=hits[start+j];
			Var a=net.world.islands[id];
			Var point=a.kind==0?net.world.dock(id):a.p;
			Var glyph=a.kind==0?"anchor":T(a.landmark)?"star":In(id,net.d.found)?"flag":"compass";
			Var summary=SimChart.square(a.p)+"  ·  "+SimChart.REGIONS[a.region_]+"  ·  "+SimBook.format_distance(point.distance_to(net.view_.me_.p));
			Var item=row(867,294+j*70,334,64,a.name_,summary,glyph,Lam(_=>ShowIsland(id)),focus==id);
			item.text_size=17;
		}
		if(hits.Count==0){
			txt("Keine Insel gefunden",868,386,332,45,20,UiInk.PALE,UiInk.title_font,1);
			txt("Ändere den Suchbegriff oder wähle den Filter „Alle“.",880,438,308,70,17,UiInk.SUB,UiInk.TEXT,1,true);
		}
		if(hits.Count>perPage)steps(868,655,332,hits.Count,perPage);
		else txt(hits.Count>0?"Enter zeigt den ersten Treffer":"Esc schließt die Suche",868,652,332,41,15,UiInk.SUB,UiInk.TEXT,1);
	}

	public Var _map()
	{
		frame("Seekarte","map");
		map_area=(Var)UiAtlas.New();
		map_area.position_=Vec2(30,159);
		map_area.size_=Vec2(817,486);
		panel.add_child(map_area);
		map_area.setup(Me);
		btn(31,653,43,41,"","minus",fn("_zoom").bind(-1),"icon",false,true,"","Herauszoomen");
		btn(81,653,43,41,"","plus",fn("_zoom").bind(1),"icon",false,true,"","Hineinzoomen");
		btn(135,653,154,41,"Welt","compass",fn("_zoom_world"));
		btn(300,653,160,41,"Standort","target",fn("_center_me"));
		btn(471,653,170,41,plan?"Übersicht":"Inselplan",plan?"left":"pin",Lam(_=>TogglePlan()),plan?"primary":"base");
		btn(651,653,196,41,atlasIndex==null?"Insel suchen":"Zur Karte",atlasIndex==null?"compass":"left",Lam(_=>ToggleSearch()),"primary");
		if(atlasIndex!=null){
			IslandSearch();
			return default;
		}
		if(plan){
			IslandPlan();
			return default;
		}
		cap("Kartenausschnitt",868,158,329);
		cards.name_=txt("",867,188,332,42,21,UiInk.PALE,UiInk.title_font);
		cards.zone=txt("",868,230,330,31,16,UiInk.SUB);
		cards.desc=txt("",869,264,332,61,17,UiInk.CREAM,UiInk.TEXT,0,true);
		cards.range_=txt("",869,327,331,33,18,UiInk.AQUA);
		btn(867,374,334,47,"Wegpunkt setzen","pin",fn("mark_course"),"primary");
		btn(868,431,333,41,"Wegpunkt löschen","cross",fn("_clear_course"),"base",false,!T(app.pin_.is_empty()));
		line(868,490,332);
		Var shortcuts=_map_links();
		Var rows=mini(4,shortcuts.size());
		foreach(Var i in Iter(rows)){
			Var r=shortcuts[i];
			Var c=btn(867,506+i*47,333,42,r.title_,r.icon_,fn("_jump_map").bind(r),"row");
			c.text_size=16;
			c.shade=r.col;
		}
		map_update();
		return default;
	}

	public Var _map_links()
	{
		Var links=A();
		Var goal=UiNavigation.mission(net);
		if(!T(app.pin_.is_empty()))links.append(app.pin_);
		if(!T(goal.is_empty())){
			goal.title_="Auftrag · "+goal.title_;
			links.append(goal);
		}
		if(!T(net.view_.@event.is_empty())){
			Var ev=net.view_.@event;
			links.append(UiNavigation.target(ev.p,SimBook.EVENTS[ev.kind],"lightning",UiInk.RED));
		}
		if(net.d.map_>=0)links.append(UiNavigation.secret(net));
		if(In(net.who,net.view_.ships)){
			Var ship=net.view_.ships[net.who];
			links.append(UiNavigation.target(ship.p,net.d.boat,"ship",UiInk.PALE));
		}
		Var harbor=net.world.nearest_port(net.view_.me_.p);
		links.append(UiNavigation.target(net.world.dock(harbor),net.world.islands[harbor].name_,"anchor",UiInk.AQUA,harbor));
		return links;
	}

	public Var _jump_map(Var dst)
	{
		chart_point=dst.p;
		map_scroll=chart_point;
		focus=dst.id;
		map_zoom=5;
		if(EndSearch())return default;
		map_area.sync();
		map_update();
		return default;
	}

	public Var _center_me()
	{
		_jump_map(UiNavigation.target(net.view_.me_.p,"","",UiInk.AQUA,net.world.at(net.view_.me_.p)));
		return default;
	}

	public Var _zoom(Var dir)
	{
		dir=toint(dir);
		map_area.change(dir);
		return default;
	}

	public Var _zoom_world()
	{
		map_zoom=0;
		map_area.sync();
		map_update();
		return default;
	}

	public Var map_update()
	{
		if(plan&&atlasIndex==null&&focus!=plan_for){
			plan_for=focus;
			sheet=0;
			refresh();
		}
		if(plan||atlasIndex!=null||!T(is_instance_valid(map_area))||!T(cards.has("zone")))return default;
		Var i=SimChart.region(chart_point);
		Var dist=net.view_.me_.p.distance_to(chart_point);
		Var compass=(dist>=1?SimBook.compass(SimBook.heading(chart_point-net.view_.me_.p)):((Var)"Hier"));
		{Var t1_=cards.zone;t1_.text=SimChart.REGIONS[i]+"  /  "+SimChart.square(chart_point);}
		{Var t2_=cards.range_;t2_.text=compass+"   ·   "+SimBook.format_distance(dist);}
		if(focus>=0){
			Var a=net.world.islands[focus];
			{Var t3_=cards.name_;t3_.text=a.name_;}
			{Var t4_=cards.desc;t4_.text=SimChart.KINDS[a.kind]+"   ·   "+(a.kind==0?((Var)"Geschützt"):"Gefahr "+str(a.risk)+" / 6")+"\n"+(In(focus,net.d.found)?((Var)"Entdeckt"):((Var)"Unerforscht"));}
			if(a.kind==0){
				{Var t5_=cards.desc;t5_.text=(a.id==0?((Var)("Heimatdorf · Stufe %d"))%SimBook.village(net.d):(In(a.id,net.d.towns)?((Var)("Deine Stadt · 35 Gold je 2 Min.")):(In(a.id,net.d.captains)?((Var)("Flagge hissen")):((Var)("Freihafen · Verteidiger aktiv")))))+"\nVier Marktstände";}
			}
			if(T(a.landmark)){
				{Var t6_=cards.desc;t6_.text="Gezeitentempel   ·   "+(In(focus,net.d.seals)?((Var)("Siegel geborgen")):((Var)("Siegel offen")));}
			}
		}
		else{
			{Var t7_=cards.name_;t7_.text="Offene See";}
			{Var t8_=cards.desc;t8_.text=SimChart.REGION_INFO[i]+((Var)("\n%d von %d Inseln entdeckt"))%A(net.d.found.size(),net.world.islands.size());}
		}
		return default;
	}

	public Var mark_course()
	{
		Var title=(focus>=0?net.world.islands[focus].name_:"Wegpunkt "+SimChart.square(chart_point));
		app.set_pin(chart_point,title);
		refresh();
		return default;
	}

	public Var _clear_course()
	{
		if(T(app.pilot.active_)&&!T(app.pin_.is_empty())&&app.pilot.destination_.distance_to(app.pin_.p)<1.0){{Var t9_=app.pilot;t9_.active_=false;}}
		app.pin_=D();
		app.tell("info","Wegpunkt entfernt");
		refresh();
		return default;
	}

	public Var _zoom_to(Var point)=>_zoom_to(point,((Var)(-1)));
	public Var _zoom_to(Var point,Var id)
	{
		id=toint(id);
		open("map",0,id);
		map_scroll=point;
		chart_point=point;
		map_zoom=5;
		return default;
	}

	public Var _journal()
	{
		frame("Logbuch","book");
		tabs(A("Aktueller Auftrag","Auftragstafel","Neun Siegel","Schatzkarte","Fraktionen","Sternenkompass","Entenflotte"),30,154,1181);
		Var d=net.d;
		{
			Var t10_=tab;
			if(t10_==0)_current(d);
			else if(t10_==1)_requests(d);
			else if(t10_==2)_seals(d);
			else if(t10_==3)_treasure(d);
			else if(t10_==4)_factions(d);
			else if(t10_==5)_story(d);
			else if(t10_==6)_flotilla(d);
		}
		return default;
	}

	public Var _flotilla(Var d)
	{
		Var saved=d.get("ducks",0);
		Var count=SimBook.duck_count(saved);
		box(34,220,1172,120);
		sym("duck",61,240,73);
		txt("Die Entenflotte",152,237,485,41,26,UiInk.PALE,UiInk.title_font);
		txt(((Var)("%d / 3 gerettet"))%count,575,240,199,35,18,UiInk.AQUA,UiInk.BOLD,2);
		pip(154,283,620,9,count/3.0);
		Var hint=(saved==SimBook.FLOCK?((Var)("Drücke auf See 6 für den Entenchor.")):((Var)("Auf dem Weg zur Sichelbucht bis auf 34 m nähern und mit 6 pfeifen.")));
		if(saved==SimBook.FLOCK&&net.role==NetChannel.SOLO&&T(app.options.relaxed)){
			hint="6 gibt auf freier See bei vollen Segeln 5 s Rückenwind. Nach 20 s erneut bereit.";
		}
		txt(hint,154,298,660,29,16,UiInk.CREAM,UiInk.TEXT);
		txt("Enten am Schiff anzeigen",830,241,337,32,17,UiInk.SUB,UiInk.BOLD,1);
		toggle(831,279,336,app.options.flotilla,fn("_toggle_ducks"));
		foreach(Var i in Iter(SimBook.DUCKS.size())){
			Var duck=SimBook.DUCKS[i];
			Var collected=tobool(saved&(Shl(1,i)));
			Var x=34+i*395;
			box(x,354,382,334);
			Var tint=A(UiInk.AQUA,UiInk.RED,UiInk.VIOLET)[i];
			sym("duck",x+26,380,55,(T(collected)?UiInk.GOLD:UiInk.SUB));
			txt(duck.name_,x+95,379,265,36,23,UiInk.PALE,UiInk.title_font);
			txt(A("Kapitän","Kekswache","Hoheit")[i],x+96,413,252,23,16,tint);
			paragraph(duck.bio,x+27,460,327,76,17,UiInk.CREAM);
			Var status=(T(collected)?((Var)"Gerettet"):"Entfernung   "+SimBook.format_distance(duck.p.distance_to(net.view_.me_.p)));
			txt(status,x+27,538,324,30,17,(T(collected)?UiInk.AQUA:UiInk.SUB));
			Var payout=(saved==SimBook.FLOCK?((Var)("Zusammen 80 Gold und 60 EP")):(count==2&&!T(collected)?((Var)("60 Gold und 40 EP")):((Var)("10 Gold und 10 EP"))));
			txt(payout,x+27,568,330,28,16,UiInk.GOLD,UiInk.TEXT);
			if(T(collected))btn(x+25,611,332,51,"An Bord","tick",callable(),"base",false,false);
			else {btn(x+25,611,332,51,"Kurs setzen","compass",fn("_track_duck").bind(i),"primary",false,!T(net.training));}
		}
		return default;
	}

	public Var _toggle_ducks()
	{
		{Var t11_=app.options;t11_.flotilla=!T(app.options.flotilla);}
		app.save_config();
		refresh();
		return default;
	}

	public Var _track_duck(Var i)
	{
		i=toint(i);
		if(T(net.d.get("ducks",0)&(Shl(1,i))))return default;
		app.set_pin(SimBook.DUCKS[i].p,SimBook.DUCKS[i].name_);
		{Var t12_=app.pin_;t12_.duck=i;}
		{Var t13_=app.pin_;t13_.icon_="duck";}
		close();
		return default;
	}

	// Hauptstory   ·   Miras Heimkehr: vier Akte, rechts das laufende Kapitel.
	public Var _story(Var d)
	{
		Var at=toint(d.story_.chapter);
		box(34,220,620,468);
		cap("Hauptstory   ·   Miras Heimkehr",65,240,560);
		Var act=-1;
		Var x=62;
		Var y=0;
		foreach(Var i in Iter(SimTale.STORY.size())){
			Var c=SimTale.STORY[i];
			if(c["act"]!=act){
				act=c["act"];
				if(act==0||act==2){
					x=act==0?62:358;
					y=272;
				}
				else y+=8;
				txt(((Var)("Akt %d   ·   %s"))%A(act+1,SimTale.ACTS[act]),x,y,280,28,15,UiInk.GOLD);
				y+=29;
			}
			Var done=i<at;
			Var here=i==at;
			sym((T(done)?"tick":(T(here)?"compass":"lock")),x,y+4,18,(T(done)?UiInk.AQUA:(T(here)?UiInk.GOLD:UiInk.SUB)));
			txt((T(done)||T(here)?c.title_:"Noch verborgen"),x+28,y,256,27,16,(T(here)?UiInk.PALE:(T(done)?UiInk.CREAM:UiInk.SUB)),(T(here)?UiInk.BOLD:UiInk.TEXT));
			y+=28;
		}
		box(672,220,535,468);
		btn(1005,622,175,48,"Vorlesen","volume",fn("_read_out"),"base",false,T(app.options.get("voices",true)));
		if(T(SimTale.over(d))){
			txt("Der Sternenkompass",700,250,480,48,27,UiInk.PALE,UiInk.title_font);
			paragraph("„"+SimTale.EPILOGUE+"“",700,312,480,180,19,UiInk.CREAM);
			paragraph("Bordbuch   ·   "+SimTale.Letters[SimTale.Letters.Length-1],700,498,480,100,18,UiInk.GOLD);
			return default;
		}
		Var now=SimTale.now(d);
		txt(((Var)("Kapitel %d von %d"))%A(at+1,SimTale.STORY.size()),700,238,480,30,15,UiInk.GOLD);
		txt(now.title_,700,264,480,46,25,UiInk.PALE,UiInk.title_font);
		paragraph("„"+now.tell_+"“",700,310,480,92,16,UiInk.CREAM);
		paragraph("Bordbuch   ·   "+SimTale.Letters[(int)at.I],700,405,480,55,15,UiInk.GOLD);
		var progress=SimTale.progress(d);
		txt(now.goal,700,462,405,32,17,UiInk.AQUA);
		txt(((Var)("%d / %d"))%A(progress,now.need),1100,462,80,32,17,UiInk.PALE,UiInk.BOLD,2);
		pip(700,498,480,9,tofloat(progress)/now.need);
		paragraph((T(SimTale.ready(d))&&now["where"]!=""?(now["where"]=="home"?"Geschafft! Corvin wartet in der Goldenen Möwe in Sonnenkai.":"Geschafft! Erzähl in einem Gasthaus davon."):now["how"]),700,514,480,54,15);
		txt(((Var)("Belohnung   %d Gold   ·   %d EP"))%A(now.gold,now.xp)+(now["gift"]>=0?"   ·   "+SimBook.PARTS[now["gift"]]+" +1":""),700,578,480,30,16,UiInk.GOLD,UiInk.BOLD);
		btn(700,622,290,48,"Ziel anzeigen","compass",fn("_tale_course"),"primary",false,!T(UiNavigation.tale(net).is_empty()));
		return default;
	}

	public Var _read_out()
	{
		((GameClient)app.O_).tale.tell(net.d);
		return default;
	}

	public Var _tale_course()
	{
		Var goal=UiNavigation.tale(net);
		if(T(goal.is_empty()))return default;
		_route(goal.p,goal.title_);
		return default;
	}

	public Var _building(Var d)
	{
		box(34,220,734,468);
		cap("Sonnenkai · Werft",65,250,579);
		txt("Dein eigenes Boot",63,287,656,47,27,UiInk.PALE,UiInk.title_font);
		paragraph("Vor Baubeginn kannst du mit N eine kostenlose Jolle wählen. Für die Baubelohnung sammle mit E Holz, Fasern und Erz. Bringe alles zum Bauplatz am Steg. Mit E baut die Crew das Material ein und sägt bei Bedarf Planken.",65,336,653,104,18,UiInk.CREAM);
		foreach(Var i in Iter(SimBook.BUILT)){
			Var y=452+i*38;
			Var done=i<d.build_;
			sym((T(done)?((Var)"tick"):(i==d.build_?((Var)"hammer"):((Var)"lock"))),66,y+6,24,(T(done)?UiInk.AQUA:(i==d.build_?UiInk.GOLD:UiInk.SUB)));
			txt(SimBook.BUILD[i][0],102,y,240,36,18,(i==d.build_?UiInk.PALE:(T(done)?UiInk.CREAM:UiInk.SUB)),UiInk.BOLD);
			if(i==d.build_)txt(SimBook.build_text(d),340,y,380,36,16,UiInk.AQUA,UiInk.TEXT);
			else if(T(done))txt("Fertig",340,y,380,36,16,UiInk.SUB,UiInk.TEXT);
		}
		btn(65,622,318,49,"Handwerk öffnen","craft",fn("open").bind("inventory",2));
		btn(400,622,322,49,"Zum Bauplatz","compass",fn("_track_yard"),"primary");
		sym("ship",943,259,92);
		txt(SimBook.BUILD[d.build_][0],800,379,392,36,22,UiInk.PALE,UiInk.title_font,1);
		paragraph(SimBook.BUILD[d.build_][2],824,428,359,96,17);
		txt("Belohnung beim Stapellauf",800,540,392,30,16,UiInk.SUB,UiInk.TEXT,1);
		txt("60 Gold  ·  150 EP  ·  Erfolg",800,572,392,30,18,UiInk.GOLD,UiInk.BOLD,1);
		return default;
	}

	public Var _track_yard()
	{
		app.pin_=D();
		close();
		return default;
	}

	public Var _current(Var d)
	{
		if(T(UiNavigation.building(d))){
			_building(d);
			return default;
		}
		Var q=d.quest;
		if(T(q.is_empty())){
			if(net.view_.port<0){
				_away("Auftragstafel","Die nächste Reise beginnt im Hafen. Auf der Tafel warten sieben verschiedene Aufgaben.");
				return default;
			}
			box(237,241,768,423);
			sym("book",579,289,82);
			txt("Bereit zum Aufbruch",270,390,706,49,26,UiInk.PALE,UiInk.title_font,1);
			txt("Die Hafenmeister haben neue Aufträge für dich.",263,451,718,46,19,UiInk.SUB,UiInk.TEXT,1);
			btn(388,542,465,52,"Zur Auftragstafel","book",fn("go_tab").bind(1),"primary");
			return default;
		}
		box(34,220,734,468);
		cap(SimBook.FACTIONS[q.rep],65,250,579);
		txt((T(q.intro)?((Var)("Die erste Schatzfahrt")):SimBook.QUEST[q.type]),63,287,656,47,27,UiInk.PALE,UiInk.title_font);
		Var done=!T(UiNavigation.ongoing(q));
		Var stock=UiNavigation.material_stock(net);
		Var can_turn=UiNavigation.can_deliver(net);
		Var text=(T(done)?((Var)("Dein Auftrag ist erfüllt. Im Hafen holst du die Belohnung mit N oder hier im Logbuch ab.")):UiNavigation.INSTRUCTIONS[q.type]);
		if(T(q.intro)&&!T(done)){
			text="Drücke am Ruder N für den Lotsen zur Sichelbucht. Gehe nach dem Ankern mit G an Land und öffne die goldene Truhe mit E.";
		}
		paragraph(text,65,344,653,100,19,UiInk.CREAM);
		txt(UiNavigation.description(net.world,q),65,455,663,40,20,UiInk.AQUA);
		pip(65,506,657,9,clampf(tofloat((q.type==6?stock:q.now))/q.amount,0.0,1.0));
		_prize(q,66,535);
		if(T(can_turn))btn(65,609,657,49,"Belohnung abholen","gold",fn("command").bind("deliver"),"primary");
		else{
			Var goal=UiNavigation.mission(net);
			if(T(goal.is_empty())&&q.type==5&&!T(net.view_.@event.is_empty())&&In(net.view_.@event.kind,A(2,4))){
				goal=UiNavigation.target(net.view_.@event.p,SimBook.EVENTS[net.view_.@event.kind]);
			}
			if(!T(goal.is_empty())){
				btn(65,610,318,49,"Auf der Karte","map",fn("_zoom_to").bind(goal.p,goal.id));
				btn(400,610,322,49,"Ziel verfolgen","compass",fn("_track_objective"),"primary");
			}
			else {btn(65,610,657,49,"Auf See gehen","sail",fn("close"),"primary");}
		}
		sym(UiNavigation.SYMBOLS[q.type],943,259,92);
		txt("Auftrag von",800,379,392,30,17,UiInk.SUB,UiInk.TEXT,1);
		txt(net.world.islands[q.source_].name_,795,419,407,43,26,UiInk.PALE,UiInk.title_font,1);
		paragraph("Alle drei Aufträge erhältst du zusätzlich eine Schatzkarte.",824,490,359,78,17);
		btn(814,610,357,47,"Auftrag aufgeben","cross",fn("confirm").bind("Diesen Auftrag und den bisherigen Fortschritt aufgeben?",fn("command").bind("abandon")),"alert");
		return default;
	}

	public Var _track_objective()
	{
		app.pin_=D();
		if(net.d.quest.type==5&&!T(net.view_.@event.is_empty())&&In(net.view_.@event.kind,A(2,4))){
			app.set_pin(net.view_.@event.p,SimBook.EVENTS[net.view_.@event.kind]);
		}
		close();
		return default;
	}

	public Var _prize(Var q,Var x,Var y)
	{
		x=toint(x);y=toint(y);
		sym("gold",x,y+8,26);
		txt(((Var)("%d Gold"))%q.gold,x+36,y,152,42,18,UiInk.GOLD);
		sym("star",x+191,y+8,26,UiInk.AQUA);
		txt(((Var)("%d EP"))%q.xp,x+226,y,146,42,18,UiInk.AQUA);
		sym("flag",x+372,y+8,26,UiInk.VIOLET);
		txt("+12 Ruf",x+407,y,143,42,18,UiInk.VIOLET);
		return default;
	}

	public Var _requests(Var d)
	{
		if(net.view_.port<0||T(net.info.board_.is_empty())){
			_away("Aufträge","Besuche einen Hafen für neue Aufgaben. Durch steigenden Ruf erhältst du günstigere Preise.");
			return default;
		}
		if(focus<0||focus>=net.info.board_.size())focus=0;
		foreach(Var i in Iter(net.info.board_.size())){
			Var job=net.info.board_[i];
			row(34,219+i*68,510,62,SimBook.QUEST[i],SimBook.FACTIONS[job.rep],UiNavigation.SYMBOLS[i],fn("choose").bind(i),focus==i,((Var)("%d G"))%job.gold);
		}
		Var q=net.info.board_[focus];
		box(565,220,640,467);
		cap(SimBook.FACTIONS[q.rep],597,246,568);
		txt(SimBook.QUEST[q.type],595,284,567,42,25,UiInk.PALE,UiInk.title_font);
		txt(UiNavigation.description(net.world,q),597,339,567,37,19,UiInk.AQUA);
		paragraph(UiNavigation.INSTRUCTIONS[q.type],597,383,563,86,18,UiInk.CREAM);
		_prize(q,595,486);
		if(T(d.quest.is_empty()))btn(594,597,582,52,"Auftrag annehmen","tick",fn("_take").bind(focus),"primary");
		else{
			txt("Schließe zuerst deinen laufenden Auftrag ab.",597,542,570,42,16,UiInk.SUB,UiInk.TEXT);
			btn(594,597,582,52,"Aktueller Auftrag","book",fn("go_tab").bind(0));
		}
		return default;
	}

	public Var _take(Var idx)
	{
		idx=toint(idx);
		app.pin_=D();
		command("accept",idx);
		go_tab(0);
		return default;
	}

	public Var _seals(Var d)
	{
		Var ids=UiNavigation.seal_ids(net.world);
		if(!In(focus,ids)){
			Var best=INF;
			foreach(Var i in Iter(ids)){
				Var dist=net.view_.me_.p.distance_to(net.world.islands[i].p);
				if(!In(i,d.seals)&&dist<best){
					focus=i;
					best=dist;
				}
			}
			if(focus==(-1))focus=ids[0];
		}
		cap(((Var)("Gezeitensiegel   ·   %d / 9"))%d.seals.size(),39,217,449);
		foreach(Var j in Iter(ids.size())){
			Var i2=ids[j];
			Var a=net.world.islands[i2];
			Var c=btn(34,251+j*49,473,45,a.name_,(In(i2,d.seals)?((Var)"tick"):((Var)"star")),fn("choose").bind(i2),"row",focus==i2,true,SimBook.format_distance(a.p.distance_to(net.view_.me_.p)));
			c.shade=(In(i2,d.seals)?UiInk.AQUA:UiInk.GOLD);
		}
		Var a2=net.world.islands[focus];
		box(526,220,677,469);
		cap(SimChart.REGIONS[a2.region_]+"   /   "+SimChart.square(a2.p),559,248,573);
		txt(a2.name_,556,279,614,52,26,UiInk.PALE,UiInk.title_font);
		paragraph(REGIONS_TEXT[a2.region_],559,341,588,74,18,UiInk.CREAM);
		line(559,431,601);
		Var victory=(d.seals.size()==9?((Var)("Der Sternensäbel und der Smaragdring gehören dir.")):((Var)("Vereine alle neun Siegel für den Sternensäbel, einen Smaragdring und 4.900 Gold.")));
		paragraph((In(focus,d.seals)?((Var)("Das Siegel ist geborgen. ")):((Var)("Steige zum höchsten Altar auf und drücke E. ")))+victory,559,446,601,110,18);
		btn(559,591,267,52,"Auf der Karte","map",fn("_zoom_to").bind(a2.p,a2.id));
		btn(843,591,320,52,"Expeditionskurs","compass",fn("_route").bind(a2.p,a2.name_),"primary");
		return default;
	}

	public Var _treasure(Var d)
	{
		drawing(36,232,535,424,Lam(_q1=>{Var c=Arg(_q1,0);
			UiInk.rose(c,c.size_*0.5,194,UiInk.alpha(UiInk.GOLD,0.17),0,UiInk.alpha(UiInk.GOLD,0.23));
			UiNavigation.place(c,c.size_*0.5,"treasure",UiInk.GOLD,62);
			return default;}));
		cap("Geheime Verstecke   ·   "+str(d.maps)+" geborgen",599,256,599);
		Var text="Die nächste Spur";
		if(d.map_>=0)text=net.world.islands[d.map_].name_;
		txt(text,599,308,595,45,28,UiInk.PALE,UiInk.title_font);
		Var desc="Schatzkarten findest du im Handel und auf Reisen. Du kannst sie aus Fasern und Kompassfragmenten herstellen. Lies eine Karte, um den Fundort zu enthüllen.";
		if(d.map_>=0)desc="Suche die violette Markierung auf der Insel. Hebe mit E das Geheimversteck aus. Ein Gezeitenopal und Jade warten auf dich.";
		paragraph(desc,601,374,551,121,19,UiInk.CREAM);
		txt(SimBook.plural(d.bag[15],"Karte","Karten")+" im Rucksack",601,511,543,37,17,UiInk.SUB);
		if(d.map_>=0){
			Var p=net.world.marker(d.map_);
			btn(601,594,254,51,"Zur Karte","map",fn("_zoom_to").bind(p,d.map_));
			btn(870,594,293,51,"Kurs setzen","compass",fn("_route").bind(p,text),"primary");
		}
		else if(d.bag[15]>0)btn(601,594,560,51,"Schatzkarte lesen","map",fn("command").bind("use",15),"primary");
		else {btn(601,594,560,51,"Karte herstellen","hammer",fn("open").bind("inventory",2,6));}
		return default;
	}

	public Var _factions(Var d)
	{
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var x=34+i*393;
			box(x,225,379,453);
			sym(FACTION_SIGILS[i],x+155,267,71,A(UiInk.GOLD,UiInk.RED,UiInk.AQUA)[i]);
			txt(SimBook.FACTIONS[i],x+15,366,349,42,22,UiInk.PALE,UiInk.title_font,1);
			txt(((Var)("%d Ruf"))%d.rep[i],x+18,427,343,37,21,UiInk.CREAM,UiInk.BOLD,1);
			pip(x+53,483,273,7,minf(1,d.rep[i]/143.0));
			txt(SimBook.figures("%.1f %% Handelsvorteil",minf(10.0,d.rep[i]*0.07)),x+20,513,339,33,17,UiInk.AQUA,UiInk.BOLD,1);
			Var home=-1;
			Var distance=INF;
			foreach(Var id in Iter(net.world.ports)){
				Var a=net.world.islands[id];
				if(a.faction==i&&a.p.distance_to(net.view_.me_.p)<distance){
					distance=a.p.distance_to(net.view_.me_.p);
					home=id;
				}
			}
			if(home>=0)btn(x+25,588,328,47,net.world.islands[home].name_,"anchor",fn("_zoom_to").bind(net.world.dock(home),home));
		}
		return default;
	}
}
}
