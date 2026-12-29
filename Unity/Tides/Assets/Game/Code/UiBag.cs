#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class UiBag : UiTalk
{
	public static readonly Var GOODS_FOR_SALE=A(0,1,2,3,4,5,6,7,8,9,15,16,18);
	public static readonly Var EQUIP_SLOTS=A("Waffe","Rüstung","Zubehör");
	public static readonly Var USES=D(3,"Essen",8,"Essen",9,"Reparieren",15,"Karte lesen",16,"Kanone laden",18,"Essen");

	public UiBag()
	{
	}
	public static new UiBag New()=>new UiBag();

	public Var _port()
	{
		Var i=net.view_.port;
		if(i<0){
			close();
			return default;
		}
		Var a=net.world.islands[i];
		frame(a.name_,"anchor");
		if(In(tab,A(1,2,3,4))){
			_conversation(i,tab-1);
			return default;
		}
		if(tab==5){
			_districts(i);
			return default;
		}
		Var ours=i==0||In(i,net.d.towns);
		Var title=(i==0?((Var)("Heimatdorf · Stufe %d / %d"))%A(SimBook.village(net.d),SimBook.full_village()):(T(ours)?((Var)("Deine Stadt")):((Var)"Freihafen")));
		txt(title,48,171,702,45,28,UiInk.PALE,UiInk.title_font);
		btn(763,169,427,49,(i==0?((Var)("Heimatdorf ausbauen")):((Var)("Stadt und Herrschaft"))),"flag",fn("go_tab").bind(5),"primary",false,!T(net.training));
		btn(763,229,427,44,"Zum Händler","trade",fn("open").bind("inventory",3));
		txt(SimBook.FACTIONS[a.faction]+"   ·   "+SimChart.REGIONS[a.region_],50,227,698,39,19,UiInk.SUB);
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var action=fn("open").bind("port",j+1);
			Var line2=SimBook.resident(i,j)+(In(j,net.d.hands)?((Var)("   ·   Stelle besetzt")):((Var)("   ·   Gespräch")));
			row(47+(j%2)*576,292+floori(j/2.0)*115,557,103,SimChart.STALLS[j],line2,A("trade","ship","book","crew")[j],action);
		}
		if(T(ours)){
			Var income=net.info.get("tax",0);
			btn(613,534,577,50,((Var)("Hafenzölle abholen · %d Gold"))%income,"gold",fn("command").bind("tax"),"base",false,income>0);
		}
		if(i==0)btn(48,534,532,50,"Zur schwarzen Flagge · Port Azura","compass",fn("_route").bind(net.world.dock(3),"Port Azura"));
		else{
			Var rival=SimBook.CAPTAINS[net.world.ports.find(i)%3];
			Var won=In(i,net.d.captains);
			if(T(won)){
				btn(48,534,532,50,(T(ours)?((Var)("Kurs auf Sonnenkai")):((Var)("Zur Stadtflagge"))),"compass",fn("_route").bind((T(ours)?net.world.dock(0):SimChart.flag_point(a)),(T(ours)?((Var)"Sonnenkai"):((Var)"Stadtflagge"))));
				if(!T(ours))txt("Zu Fuß am Wachturm mit E einnehmen",613,534,566,50,17,UiInk.SUB);
			}
			else{
				btn(48,534,532,50,rival+" herausfordern","combat",fn("_challenge").bind(i),"alert",false,!T(net.training));
				txt("Seegefecht  ·  89 m südlich vom Hauptsteg",613,534,566,50,17,UiInk.SUB);
			}
		}
		cap("Ankerplatz",49,592,479);
		txt(net.d.boat+"  ·  "+(T(net.info.moored_)?((Var)"Angelegt"):((Var)"Unterwegs")),50,623,596,45,20);
		btn(700,617,265,50,"Schiff rufen","anchor",fn("command").bind("recall"),"base",false,net.view_.me_.deck!=net.who&&net.d.build_>=SimBook.BUILT);
		btn(981,617,211,50,"Zurück","back",fn("close"),"primary");
		txt("Tipp: E an Bord · F Ruder · W segeln · Karte (M) zeigt nächstes Ziel.",50,682,596,34,15,UiInk.SUB);
		return default;
	}

	public Var _challenge(Var id)
	{
		id=toint(id);
		if(!T(net.info.moored_)||net.d.build_<SimBook.BUILT){
			app.tell("info","Sichere dein fertiges Schiff hier mit Anker oder Leinen.");
			return default;
		}
		command("duel");
		_route(net.world.dock(id)+Vec2(0,89),"Schwarze Flagge");
		{Var t1_=app.pin_;t1_.challenge=id;}
		return default;
	}

	public Var _districts(Var id)
	{
		id=toint(id);
		Var d=net.d;
		Var level=SimBook.village(d);
		Var need=SimBook.required_village(d);
		Var a=net.world.islands[id];
		Var owned=In(id,d.towns);
		Var won=In(id,d.captains);
		Var at_home=id==0;
		cap(((Var)("Sonnenkai   ·   Stufe %d / %d"))%A(level,SimBook.full_village()),48,163,553);
		txt((d.towns.size()==1?((Var)("%d Stadt")):((Var)("%d Städte")))%d.towns.size()+((Var)("   ·   %d Gold je 2 Min.   ·   Nächste Stadt ab Stufe %d"))%A(SimBook.toll(d),need),550,158,636,37,17,UiInk.GOLD,UiInk.BOLD,2);
		pip(49,204,1137,8,tofloat(level)/SimBook.full_village());
		if(T(at_home)){
			Var tale=SimTale.now(d);
			foreach(Var j in Iter(SimBook.DISTRICTS.size())){
				Var x=48+(j%5)*230;
				Var y=226+toint(j/5)*197;
				Var n=SimBook.built(d,j);
				Var open_=SimBook.unlocked(d,j);
				Var cost=SimBook.building_cost(j,n);
				Var item=cost[1];
				Var have=_have(item)+(T(net.info.moored_)?d.hold_[item]:((Var)0));
				Var wanted=!T(tale.is_empty())&&tale.kind=="build"&&tale["of"]==j&&n<tale.need;
				box(x,y,218,186,wanted);
				sym(SimBook.DISTRICT_ICON[j],x+14,y+13,28,(T(open_)?UiInk.GOLD:UiInk.SUB));
				txt(SimBook.DISTRICTS[j],x+50,y+7,160,34,17,(T(open_)?UiInk.PALE:UiInk.SUB),UiInk.title_font);
				foreach(Var k in Iter(SimBook.GRADES))pip(x+15+k*64,y+50,58,6,(n>k?1.0:0.0),UiInk.GOLD);
				paragraph(SimBook.DISTRICT_BONUS[j]+(T(In(j,A(4)))?"":" je Stufe"),x+14,y+63,196,40,14,(T(open_)?UiInk.CREAM:UiInk.SUB));
				if(!T(open_)){
					txt(((Var)("Ab Dorfstufe %d"))%SimBook.DISTRICT_NEED[j],x+14,y+142,190,30,15,UiInk.SUB,UiInk.BOLD,1);
					continue;
				}
				if(n<SimBook.GRADES)txt(((Var)("%s   %d / %d"))%A(SimBook.GOODS[item],have,cost[2]),x+14,y+105,192,26,15,(have>=cost[2]?UiInk.AQUA:UiInk.GOLD));
				btn(x+12,y+135,194,41,(n==SimBook.GRADES?((Var)"Ausgebaut"):(n==0?((Var)("Bauen · %d G")):((Var)("Ausbauen · %d G")))%cost[0]),"",fn("command").bind("develop",j),"primary",false,n<SimBook.GRADES&&d.gold>=cost[0]&&have>=cost[2]);
			}
			btn(49,633,270,44,"Material kaufen","trade",fn("open").bind("inventory",3));
			Var goods=A();
			foreach(Var k in Iter(SimBook.YIELDS.keys())){
				Var ready=SimBook.stock(d,k,net.view_.age);
				if(ready>0)goods.append(((Var)("%d %s"))%A(ready,SimBook.GOODS[SimBook.YIELDS[k]]));
			}
			btn(333,633,480,44,(T(goods.is_empty())?((Var)"Vorräte abholen"):((Var)(" und ")).join(goods)+" abholen"),"crate",fn("command").bind("harvest",-1),"base",false,!T(goods.is_empty()));
		}
		else{
			Var title=(T(owned)?"Deine Flagge weht über "+a.name_:(T(won)?((Var)("Der Wachturm ist frei")):((Var)("Die schwarze Flagge"))));
			txt(title,50,245,1110,57,27,UiInk.PALE,UiInk.title_font);
			paragraph((T(owned)?((Var)("Deine Händler gewähren hier 4 % Rabatt. In den eigenen Häfen und in Sonnenkai kannst du Zölle für bis zu sechs Zeiträume abholen.")):((Var)("1   Sichere dein Schiff im Hafen und besiege den Verteidiger südlich des Kais.\n2   Baue Sonnenkai auf Stufe %d aus.\n3   Geh zum Wachturm und hisse mit E deine Flagge."))%need),50,315,1110,137,21);
			if(T(owned))btn(49,485,512,50,((Var)("Zölle abholen · %d Gold"))%net.info.tax,"gold",fn("command").bind("tax"),"primary",false,net.info.tax>0);
			else if(!T(won))btn(49,485,512,50,"Verteidiger herausfordern","combat",fn("_challenge").bind(id),"alert");
			else {btn(49,485,512,50,"Stadtflagge markieren","flag",fn("_route").bind(SimChart.flag_point(a),"Stadtflagge"),"primary");}
			btn(49,625,431,48,"Kurs auf Sonnenkai","compass",fn("_route").bind(net.world.dock(0),"Heimatdorf"));
		}
		btn((T(at_home)?827:811),(T(at_home)?633:625),(T(at_home)?359:375),(T(at_home)?44:48),"Zum Hafen","back",fn("go_tab").bind(0));
		return default;
	}

	public Var _conversation(Var port,Var j)
	{
		port=toint(port);j=toint(j);
		Var d=net.d;
		Var a=net.world.islands[port];
		Var services=A(fn("open").bind("inventory",3),fn("open").bind("ship"),fn("open").bind("quests",1),fn("open").bind("crew",1));
		Var intro=A("Vom Leuchtturm aus sehe ich die schwarzen Segel vor Port Azura.","Der letzte Sturm hat uns drei Masten gekostet. Zwei hab ich schon ersetzt.","Eine schwarze Feder am Kai ist eine Herausforderung. Nimm sie nur mit vollen Vorräten an.","Hier kommen mehr Leute mit Splittern als mit Säbelwunden zu mir.");
		Var reply=A("Fahr den Steg von Süden an. Bei einer Bootslänge Abstand nimm das letzte Segel weg.","Ich halte die Kette frei. Wenn der Anker greift, lass das Schiff erst zur Ruhe kommen.","Bleib in Bewegung. Je mehr Treffer der Kapitän kassiert, desto schneller folgen seine Salven.","Geh nach dem Gefecht in Deckung. Ich bringe dich schneller wieder auf die Beine.");
		txt(SimBook.resident(port,j),66,168,982,53,30,UiInk.PALE,UiInk.title_font);
		line(65,236,1080);
		Var speech=(port==0?intro[j]:A("Ich lotse nur noch im Schutz der Dämmerung.","Sieh die Kerben im Steg. Das war die letzte Breitseite.","Ich kenne das Zeichen am Großmast.","Die Verwundeten erzählen alle dasselbe.")[j]+" "+SimBook.CAPTAINS[net.world.ports.find(port)%3]+" hat "+a.name_+" im Visier.");
		if(In(port,d.captains))speech="Seit eurem Sieg laufen die Händler wieder ein. "+a.name_+" steht in eurer Schuld.";
		paragraph((focus==1?reply[j]:speech),69,265,1050,124,23,UiInk.CREAM);
		btn(65,400,509,54,(focus!=1?((Var)("Was rätst du mir?")):((Var)("Was gibt es Neues?"))),"book",fn("open").bind("port",j+1,(focus==1?((Var)0):((Var)1))));
		btn(620,400,525,54,SimChart.STALLS[j],"anchor",services[j]);
		btn(69,595,380,51,"Ein wenig plaudern","crew",fn("converse").bind(port,SimFolk.VENDOR+j));
		Var hired=In(j,d.hands);
		btn(65,481,509,54,(T(hired)?d.mates.get(j,"In der Crew")+" an Bord":((Var)("Anheuern · %d Gold"))%SimBook.WAGES[j]),"crew",fn("command").bind("hire",j),"primary",false,!T(hired)&&!T(net.training)&&d.gold>=SimBook.WAGES[j]);
		txt(SimBook.BENEFITS[j],622,482,518,52,19,UiInk.AQUA);
		txt(((Var)("Crew   %d von 4"))%d.hands.size(),480,595,340,51,18,UiInk.SUB);
		btn(850,595,295,51,"Zum Hafen","back",fn("open").bind("port"));
		return default;
	}

	// Gasthaus am Markt: Speisekarte gegen Hunger, Geschichte vom Sternenkompass, Gerüchte und Aufträge.
	public Var _inn()
	{
		Var i=net.view_.port;
		Var d=net.d;
		if(i<0){
			close();
			return default;
		}
		frame("Gasthaus „"+SimBook.inn_name(i)+"“","food");
		Var hunger=tofloat(net.view_.get("hunger",d.get("hunger",100.0)));
		cap("Speisekarte",48,158,578);
		foreach(Var j in Iter(SimBook.DISHES.size())){
			Var meal=SimBook.DISHES[j];
			Var y=192+j*88;
			box(48,y,578,80);
			sym(A("food","food","star","lightning")[j],62,y+24,32,UiInk.GOLD);
			txt(meal[0],110,y+6,340,32,20,UiInk.PALE);
			txt(meal[4],110,y+38,340,34,14,UiInk.SUB,UiInk.TEXT,0,true);
			btn(462,y+16,150,48,((Var)("%d Gold"))%meal[1],"gold",fn("command").bind("eat",j),(j==0&&hunger<60.0?((Var)"primary"):((Var)"base")),false,d.gold>=meal[1]&&!T(net.training));
		}
		cap("Hunger",48,552,578);
		pip(48,590,450,12,hunger/100.0,(hunger>30.0?UiInk.GOLD:UiInk.RED));
		txt(((Var)("%d %% satt"))%roundi(hunger),510,576,116,38,17,(hunger>30.0?UiInk.PALE:UiInk.RED),UiInk.BOLD,2);
		txt("Taste 1 isst Proviant aus dem Rucksack.",48,606,578,30,15,UiInk.SUB,UiInk.TEXT);
		// Rechte Spalte: Wirt, Geschichte, Gerüchte.
		txt(SimBook.innkeeper(i),660,152,530,44,25,UiInk.PALE,UiInk.title_font);
		box(660,200,530,330);
		if(T(SimTale.over(d))){
			cap("Der Sternenkompass",684,216,482);
			paragraph("„"+SimTale.EPILOGUE+"“",684,254,482,220,19,UiInk.CREAM);
		}
		else{
			Var chapter=SimTale.now(d);
			Var where=chapter["where"];
			cap(((Var)("Kapitel %d von %d   ·   %s"))%A(d.story_.chapter+1,SimTale.STORY.size(),chapter.title_),684,216,482);
			paragraph("„"+chapter.tell_+"“",684,250,482,150,18,UiInk.CREAM);
			Var progress=SimTale.progress(d);
			txt(chapter.goal,684,404,482,30,17,UiInk.AQUA);
			pip(684,440,360,10,tofloat(progress)/chapter.need);
			txt(((Var)("%d / %d"))%A(progress,chapter.need),1056,428,110,32,17,UiInk.PALE,UiInk.BOLD,2);
			Var met=chapter.kind=="meet"&&i==0;
			Var done=T(SimTale.ready(d))||T(met);
			Var ready=T(done)&&(where=="inn"||where=="home"&&i==0);
			btn(684,466,482,48,(T(ready)?((Var)("Kapitel abschließen · %d Gold"))%chapter.gold:(T(done)&&where=="home"?"Corvin wartet in Sonnenkai":"Noch nicht erfüllt")),(T(ready)?"tick":"book"),fn("command").bind("story",1),"primary",false,T(ready)&&!T(net.training));
		}
		Var rumor=SimBook.RUMORS[posmod(i*3+toint(net.view_.get("age",0.0)/90.0),SimBook.RUMORS.size())];
		cap("Gerücht am Tresen",660,544,530);
		paragraph(rumor,660,578,530,52,15);
		btn(48,640,280,46,"Auftragsbrett","quest",fn("open").bind("quests",1));
		btn(343,640,283,46,"Hafenübersicht","anchor",fn("open").bind("port"));
		btn(660,640,306,46,((Var)("Tee für alle · %d Gold"))%SimTavern.ROUND_PRICE,"star",fn("_treat"),"base",false,d.gold>=SimTavern.ROUND_PRICE&&!T(net.training));
		btn(981,640,209,46,"Zurück","back",fn("close"),"primary");
		return default;
	}

	// Die Runde sieht man im Raum, darum schließt sich die Karte.
	public Var _treat()
	{
		net.@do("round");
		close();
		return default;
	}

	public Var _inventory()
	{
		Var d=net.d;
		frame("Inventar","bag");
		tabs(A("Rucksack","Laderaum","Handwerk","Markt","Fähigkeiten",((Var)("Beute · %d"))%SimBook.count(d.prize)),30,154,1181);
		{
			Var t2_=tab;
			if(t2_==0||t2_==1)_bag(d,tab==1);
			else if(t2_==2)_craft(d);
			else if(t2_==3)_market(d);
			else if(t2_==4)_skills(d);
			else if(t2_==5)_loot_tab(d);
		}
		return default;
	}

	public Var _loot_tab(Var d)
	{
		Var count=SimBook.count(d.prize);
		cap("Beutetruhe",42,222,491);
		Var raids=(d.raids==1?((Var)("1 Schiff")):((Var)("%d Schiffe"))%d.raids);
		Var finds=(d.loot==1?((Var)("1 Schatztruhe")):((Var)("%d Schatztruhen"))%d.loot);
		txt(raids+"   ·   "+finds+((Var)("   ·   %d Lager"))%d.camps,527,215,667,41,17,UiInk.SUB,UiInk.BOLD,2);
		Var items=A();
		foreach(Var i in Iter(d.prize.size())){
			if(d.prize[i]>0)items.append(i);
		}
		if(!In(focus,items))focus=(!T(items.is_empty())?items[0]:((Var)(-1)));
		box(40,275,546,391);
		foreach(Var j in Iter(items.size())){
			Var item=items[j];
			Var cell=btn(62+(j%5)*100,296+floori(j/5.0)*87,91,79,"",UiInk.item(item),fn("choose").bind(item),"cell",focus==item,true,"",SimBook.GOODS[item]);
			cell.shade=UiInk.item_color(item);
			cell.amount=d.prize[item];
		}
		if(count==0){
			sym("crate",260,361,82,UiInk.GOLD);
			txt("Noch keine Beute",66,457,480,49,23,UiInk.PALE,UiInk.title_font,1);
		}
		Var id=net.world.at(net.view_.me_.p);
		if(id>=0&&items.size()<=15){
			net.world.ensure(id);
			Var island=net.world.islands[id];
			Var best=INF;
			Var point=Vector2.ZERO;
			foreach(Var j2 in Iter(island.nodes_.size())){
				Var n=island.nodes_[j2];
				if(n[0]!=6||d.looted.get(id*100+j2,-1.0)>net.view_.age)continue;
				Var distance=net.view_.me_.p.distance_to(n[1]);
				if(distance<best){
					best=distance;
					point=n[1];
				}
			}
			if(best<INF)btn(62,588,502,51,"Truhe markieren · "+SimBook.format_distance(best),"compass",fn("_route").bind(point,"Schatztruhe"));
			else {txt("Alle Truhen auf dieser Insel sind offen.",62,588,502,51,17,UiInk.SUB,UiInk.TEXT,1);}
		}
		if(items.size()<=10)btn(62,526,502,47,"Schmugglerlager suchen","combat",fn("_raid_course"));
		box(608,275,586,391);
		if(focus>=0){
			_item_header(d,focus,635,300,518);
			txt(((Var)("Fundwert   ·   ca. %d Gold"))%(SimBook.VALUE[focus]*d.prize[focus]),636,455,522,35,17,UiInk.GOLD);
			btn(634,506,533,48,((Var)("Stapel nehmen · %d"))%d.prize[focus],"bag",fn("command").bind("prize",focus));
		}
		else{
			paragraph("Schwäche ein Schiff auf höchstens 52 % und wirf in der Nähe mit E den Enterhaken. An Deck schützen Matrosen den Kapitän. Fallen sie und sinkt er unter 40 %, streicht er die Flagge: Mehrbeute. Sonst plündere ab 25 % mit E. Auch an Land findest du Truhen.",640,308,516,245,20);
		}
		btn(634,588,533,51,"Alles in den Rucksack","bag",fn("command").bind("prize",-1),"primary",false,count>0);
		return default;
	}

	public Var _raid_course()
	{
		Var position_now=net.view_.me_.p;
		Var targets=net.world.islands.filter(Lam(_q1=>{Var a=Arg(_q1,0);return (Var)(In(a.kind,A(2,5))&&!T(a.landmark));}));
		targets.sort_custom(Lam(_q4=>{Var a2=Arg(_q4,0);Var b=Arg(_q4,1);return (Var)(a2.p.distance_squared_to(position_now)<b.p.distance_squared_to(position_now));}));
		foreach(Var isle in Iter(targets.slice(0,16))){
			net.world.ensure(isle.id);
			if(!T(isle.has("camp"))||net.d.looted.get(isle.id*100+isle.stash,-1.0)>net.view_.age)continue;
			_route(isle.camp,"Schmugglerlager · "+isle.name_);
			app.tell("info","Besiege die zwei Wachen beim roten Wimpel. Mit E plünderst du das Lager.");
			return default;
		}
		app.tell("info","Alle Lager in der Nähe sind bereits geplündert.");
		return default;
	}

	public Var _have(Var item)
	{
		item=toint(item);
		return net.d.bag[item]-toint(In(item,net.d.gear));
	}

	public Var _bag(Var d,Var hold)
	{
		hold=tobool(hold);
		Var data=(T(hold)?d.hold_:d.bag);
		if(focus<0||focus>=SimBook.GOODS.size()||data[focus]==0){
			focus=-1;
			foreach(Var i in Iter(data.size())){
				if(T(data[i])){
					focus=i;
					break;
				}
			}
		}
		Var other=!T(hold);
		Var accessible=T(net.info.moored_)||net.view_.me_.deck==net.who;
		Var items=A();
		foreach(Var i2 in Iter(data.size())){
			if(data[i2]>0)items.append(i2);
		}
		cap((T(hold)?"Ladung der "+d.boat:((Var)"Gegenstände")),37,218,429);
		txt((T(hold)?(((Var)("%d / %d Plätze"))%A(SimBook.count(data),SimBook.capacity(d))):SimBook.plural(SimBook.count(data),"Stück","Stücke")),472,215,181,31,16,UiInk.SUB,UiInk.BOLD,2);
		for(long _j=0,_je=20;_j<_je;_j++){
			Var j=_j;
			Var x=36+(j%5)*104;
			Var y=257+floori(j/5.0)*98;
			if(j>=items.size()){
				box(x,y,95,88,false,Col("132e3977"));
				continue;
			}
			Var i3=items[j];
			Var cell=btn(x,y,95,88,"",UiInk.item(i3),fn("choose").bind(i3),"cell",focus==i3,true,(In(i3,d.gear)&&T(other)?((Var)"E"):((Var)"")),SimBook.GOODS[i3]);
			cell.shade=UiInk.item_color(i3);
			cell.amount=data[i3];
		}
		box(559,257,98,382);
		for(long _j2=0,_j2e=3;_j2<_j2e;_j2++){
			Var j2=_j2;
			Var i4=d.gear[j2];
			Var y2=271+120*j2;
			if(i4<0)sym(A("sword","shield","ring")[j2],588,y2+18,40,UiInk.alpha(UiInk.SUB,0.43));
			else{
				Var eq=btn(570,y2,76,76,"",UiInk.item(i4),(!T(hold)?fn("choose").bind(i4):fn("open").bind("inventory",0,i4)),"icon",focus==i4&&!T(hold),true,"",SimBook.GOODS[i4]);
				eq.shade=UiInk.item_color(i4);
			}
			txt(EQUIP_SLOTS[j2],561,y2+77,95,24,14,UiInk.SUB,UiInk.TEXT,1);
		}
		Var desc=(!T(accessible)?((Var)("An Bord oder vor Anker kannst du Fracht umladen.")):((Var)("Markierte Ausrüstung wird beim Umladen geschützt.")));
		txt(desc,38,652,623,38,16,UiInk.SUB,UiInk.TEXT);
		box(681,221,526,469);
		if(focus<0){
			sym((T(hold)?((Var)"crate"):((Var)"bag")),909,294,66);
			txt((T(hold)?((Var)("Laderaum leer")):((Var)("Rucksack leer"))),714,386,456,46,24,UiInk.PALE,UiInk.title_font,1);
			txt((T(hold)?((Var)("Kaufe im Hafen Waren oder bringe sie aus dem Rucksack an Bord.")):((Var)("Halte an Land Ausschau nach Rohstoffen."))),741,439,401,87,18,UiInk.SUB,UiInk.TEXT,1,true);
			btn(783,584,318,48,(T(hold)?((Var)("Zum Markt")):((Var)("Zum Laderaum"))),(T(hold)?((Var)"trade"):((Var)"crate")),fn("go_tab").bind((T(hold)?((Var)3):((Var)1))));
			return default;
		}
		Var i5=focus;
		_item_header(d,i5,711,247,467);
		Var spare=(T(hold)?d.hold_[i5]:mini(_have(i5),SimBook.capacity(d)-SimBook.count(d.hold_)));
		line(715,384,453);
		txt("Rucksack",715,395,192,32,16,UiInk.SUB);
		txt(str(d.bag[i5]),938,395,230,32,17,UiInk.CREAM,UiInk.BOLD,2);
		txt("Laderaum",715,431,192,32,16,UiInk.SUB);
		txt(str(d.hold_[i5]),938,431,230,32,17,UiInk.CREAM,UiInk.BOLD,2);
		if(!T(hold)&&(In(i5,USES)||In(i5,SimBook.EQUIP))){
			Var use=USES.get(i5,(In(i5,d.gear)?((Var)"Ablegen"):((Var)"Ausrüsten")));
			btn(714,479,456,49,use,UiInk.item(i5),fn("command").bind("use",i5),"primary");
		}
		else if(T(hold))btn(714,479,456,49,"Auf dem Markt anbieten","trade",fn("go_tab").bind(3,i5),"base",false,net.view_.port>=0);
		else {btn(714,479,456,49,"Rezepte ansehen","hammer",fn("go_tab").bind(2));}
		_quant(715,550,456,mini(200,spare));
		btn(715,613,456,50,(T(hold)?((Var)("In den Rucksack")):((Var)("In den Laderaum"))),(T(hold)?((Var)"bag"):((Var)"crate")),fn("command").bind("store",i5,(T(hold)?-quantity:quantity)),"base",false,T(accessible)&&spare>=quantity);
		return default;
	}

	public Var _item_header(Var d,Var i,Var x,Var y,Var w)
	{
		i=toint(i);x=toint(x);y=toint(y);w=toint(w);
		Var col=UiInk.item_color(i);
		box(x,y,77,78,false,UiInk.alpha(col,0.095));
		sym(UiInk.item(i),x+14,y+13,49,col);
		cap((In(i,SimBook.RARE)?((Var)"Selten"):(i<8?((Var)"Handelsgut"):((Var)"Ausrüstung"))),x+96,y+3,w-97,col);
		txt(SimBook.GOODS[i],x+95,y+27,w-96,42,24,UiInk.PALE,UiInk.title_font);
		paragraph(SimBook.TIPS[i],x+3,y+79,w-5,52,17,UiInk.CREAM);
		return default;
	}

	public Var _quant(Var x,Var y,Var w,Var max_qty)
	{
		x=toint(x);y=toint(y);w=toint(w);max_qty=toint(max_qty);
		quantity=clampi(quantity,1,maxi(1,max_qty));
		txt("Anzahl",x,y,104,40,16,UiInk.SUB);
		btn(x+w-303,y,39,40,"","minus",fn("_amount").bind(quantity-1),"icon",false,quantity>1);
		txt(str(quantity),x+w-257,y,78,40,19,UiInk.CREAM,UiInk.BOLD,1);
		btn(x+w-177,y,39,40,"","plus",fn("_amount").bind(quantity+1),"icon",false,quantity<max_qty);
		btn(x+w-120,y,120,40,"Maximum","",fn("_amount").bind(max_qty),"base",false,quantity<max_qty);
		return default;
	}

	public Var _amount(Var n)
	{
		n=toint(n);
		quantity=maxi(1,n);
		refresh();
		return default;
	}

	public Var _craft(Var d)
	{
		if(focus<0||focus>=SimBook.RECIPES.size())focus=0;
		cap("Rezepte",37,218,483);
		foreach(Var j in Iter(SimBook.RECIPES.size())){
			Var r=SimBook.RECIPES[j];
			Var enough=true;
			foreach(Var n in Iter(r[2])){
				if(_have(n)<r[2][n])enough=false;
			}
			Var c=btn(35,251+44*j,480,40,SimBook.GOODS[r[0]],UiInk.item(r[0]),fn("choose").bind(j),"row",focus==j,true,(T(enough)?((Var)"Bereit"):((Var)"")));
			c.shade=UiInk.item_color(r[0]);
		}
		Var rec=SimBook.RECIPES[focus];
		box(539,220,666,468);
		_item_header(d,rec[0],569,246,598);
		line(570,386,600);
		cap("Zutaten im Rucksack",573,401,513);
		Var idx=0;
		Var available=true;
		foreach(Var i in Iter(rec[2])){
			Var y=433+45*idx;
			idx+=1;
			Var need=rec[2][i];
			Var count=_have(i);
			if(count<need)available=false;
			sym(UiInk.item(i),575,y+5,28,UiInk.item_color(i));
			txt(SimBook.GOODS[i],620,y,378,38,18);
			txt(((Var)("%d / %d"))%A(count,need),1000,y,166,38,18,(count>=need?UiInk.AQUA:UiInk.RED),UiInk.BOLD,2);
		}
		txt(((Var)("Ergibt %d × %s"))%A(rec[1],SimBook.GOODS[rec[0]]),572,610,280,50,17,UiInk.SUB,UiInk.TEXT);
		btn(855,609,315,51,(T(available)?((Var)"Herstellen"):((Var)("Zutaten fehlen"))),"hammer",fn("command").bind("craft",focus),"primary",false,available);
		return default;
	}

	public Var _market(Var d)
	{
		if(net.view_.port<0||T(net.info.prices_.is_empty())){
			_away("Markt","Kaufe Waren in einem Hafen und verkaufe sie in einer anderen Stadt. Ohne angedocktes Schiff landen Einkäufe im Rucksack.");
			return default;
		}
		Var a=net.world.islands[net.view_.port];
		cap(a.name_+"  ·  Markt",36,218,327);
		txt("Kauf      /    Verkauf",358,215,173,29,15,UiInk.SUB,UiInk.BOLD,2);
		Var items=GOODS_FOR_SALE.duplicate();
		foreach(Var i in Iter(SimBook.GOODS.size())){
			if(!In(i,items)&&(d.bag[i]>0||d.hold_[i]>0))items.append(i);
		}
		if(!In(focus,items))focus=items[0];
		sheet=mini(sheet,floori((items.size()-1)/10.0));
		foreach(Var j in Iter(mini(10,items.size()-sheet*10))){
			Var i2=items[sheet*10+j];
			Var price=net.info.prices_[i2];
			Var amounts=(In(i2,GOODS_FOR_SALE)?str(price[0]):((Var)("–")))+"      /      "+str(price[1]);
			Var c=btn(34,248+j*40,499,37,SimBook.GOODS[i2],UiInk.item(i2),fn("choose").bind(i2),"row",focus==i2,true,amounts);
			c.shade=UiInk.item_color(i2);
		}
		steps(70,651,417,items.size(),10);
		Var i3=focus;
		box(555,220,649,468);
		_item_header(d,i3,588,248,588);
		Var price2=net.info.prices_[i3];
		Var moored=net.info.moored_;
		Var free_=SimBook.capacity(d)-SimBook.count(d.hold_);
		Var buying_to_ship=moored;
		Var buy_count=0;
		if(In(i3,GOODS_FOR_SALE)){
			for(long _n=1,_ne=L(mini((T(buying_to_ship)?free_:((Var)25)),25)+1);_n<_ne;_n++){
				Var n=_n;
				if(SimBook.trade_total(price2,n)>d.gold)break;
				buy_count=n;
			}
		}
		Var sell_count=_have(i3)+(T(moored)?d.hold_[i3]:((Var)0));
		line(590,390,577);
		txt(((Var)("Rucksack     %d"))%d.bag[i3],590,406,240,37,17);
		txt(((Var)("Ladung     %d    ·    %d frei"))%A(d.hold_[i3],free_),825,406,340,37,17,UiInk.CREAM,UiInk.BOLD,2);
		_quant(590,458,579,mini(25,maxi(buy_count,sell_count)));
		Var cost=SimBook.trade_total(price2,quantity);
		Var proceeds=SimBook.trade_total(price2,-quantity);
		Var buy=(In(i3,GOODS_FOR_SALE)?((Var)("Kaufen    %d G"))%cost:((Var)"Unverkäuflich"));
		btn(589,527,280,52,buy,"gold",fn("command").bind("trade",i3,quantity,str(cost)),"primary",false,quantity<=buy_count);
		btn(886,527,282,52,((Var)("Verkaufen    %d G"))%proceeds,"trade",fn("command").bind("trade",i3,-quantity,str(proceeds)),"base",false,quantity<=sell_count);
		paragraph((T(buying_to_ship)?((Var)("Lieferung in den Laderaum. Der Gesamtpreis berücksichtigt die Nachfrage für jedes Stück.")):((Var)("Ohne angedocktes Schiff kommen Einkäufe direkt in den Rucksack."))),590,597,565,66,16);
		return default;
	}

	public Var _away(Var title,Var description)
	{
		Var i=net.world.nearest_port(net.view_.me_.p);
		Var a=net.world.islands[i];
		box(208,247,824,398);
		sym("anchor",591,287,59);
		txt(title+" im Hafen",236,363,765,41,26,UiInk.PALE,UiInk.title_font,1);
		txt(description,266,418,700,84,18,UiInk.SUB,UiInk.TEXT,1,true);
		btn(347,540,545,50,"Kurs auf "+a.name_+"   ·   "+SimBook.format_distance(a.p.distance_to(net.view_.me_.p)),"compass",fn("_route").bind(net.world.dock(i),a.name_),"primary");
		return default;
	}

	public Var _route(Var dest,Var label)
	{
		app.set_pin(dest,label);
		close();
		return default;
	}

	public Var _skills(Var d)
	{
		Var lv=SimBook.level(d.xp);
		preview_at(36,227,376,392,"pirate",d.look_,d.gear);
		txt(d.name_,37,625,375,37,24,UiInk.PALE,UiInk.title_font,1);
		txt(((Var)("Stufe %d  ·  %d Leben  ·  %d Schaden"))%A(lv,SimBook.vitality(d),SimBook.melee(d)),35,658,381,31,17,UiInk.SUB,UiInk.BOLD,1);
		Var pts=SimBook.points(d);
		cap("Fähigkeitspunkte   ·   "+str(pts),449,219,430);
		txt((lv<50?((Var)("Stufe %d   ·   %d / %d EP"))%A(lv,d.xp,SimBook.threshold(lv+1)):((Var)"Höchststufe")),818,214,380,34,17,UiInk.CREAM,UiInk.BOLD,2);
		pip(451,256,747,9,(lv<50?tofloat(d.xp-SimBook.threshold(lv))/(SimBook.threshold(lv+1)-SimBook.threshold(lv)):((Var)1.0)));
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var y=291+i*133;
			box(448,y,755,119);
			sym(A("sword","helm","treasure")[i],468,y+34,48);
			txt(SimBook.TRAITS[i],536,y+13,344,31,19,UiInk.PALE);
			txt(SimBook.TRAIT_INFO[i],536,y+47,349,26,16,UiInk.SUB,UiInk.TEXT);
			for(long _n=0,_ne=12;_n<_ne;_n++){
				Var n=_n;
				pip(537+n*28,y+87,22,6,(n<d.skills[i]?((Var)1.0):((Var)0)));
			}
			txt(((Var)("%d / 12"))%d.skills[i],878,y+18,88,65,17,UiInk.AQUA,UiInk.BOLD,1);
			btn(971,y+35,207,48,"Verbessern","plus",fn("command").bind("skill",i),"primary",false,pts>0&&d.skills[i]<12);
		}
		return default;
	}
}
}
