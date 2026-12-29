#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class UiSocial : UiJournal
{

	public UiSocial()
	{
	}
	public static new UiSocial New()=>new UiSocial();

	public Var _crew()
	{
		frame("Mannschaft","crew");
		Var inbox=toint(net.info.invite!=0)+toint(net.info.ginvite!=0)+toint(!T(net.info.trade.is_empty()));
		_crew_tabs(inbox);
		if(tab==HIRE){
			_hiring();
			return default;
		}
		if(tab==4){
			_messages();
			return default;
		}
		if(tab==3){
			_mail();
			return default;
		}
		Var members=A();
		Var companions=0;
		Var chosen=A();
		foreach(Var p in Iter(net.info.people_)){
			if(p[4]==net.info.crew_)companions+=1;
			if(p[0]==net.who)continue;
			if(p[0]==focus)chosen=p;
			members.append(p);
		}
		if(T(chosen.is_empty())&&!T(members.is_empty())){
			chosen=members[0];
			focus=chosen[0];
		}
		Var online=net.role!=NetChannel.SOLO;
		cap((T(online)?("An Bord   ·   "+str(net.info.people_.size())+" online"):((Var)"Einzelspieler")),37,218,495);
		if(T(members.is_empty())){
			box(35,254,517,432);
			sym("crew",257,320,72);
			txt("Du segelst allein",56,413,476,44,23,UiInk.PALE,UiInk.title_font,1);
			Var description=(!T(online)?((Var)("Öffne im Hauptmenü den Mehrspielermodus, um zusammen zu segeln und zu handeln.")):((Var)("Sobald weitere Piraten beitreten, kannst du sie hier in deine Crew einladen.")));
			txt(description,78,466,432,99,18,UiInk.SUB,UiInk.TEXT,1,true);
			if(net.role==NetChannel.HOST)txt("Server   ·   UDP "+str(net.port),77,584,433,44,18,UiInk.AQUA,UiInk.BOLD,1);
		}
		else{
			sheet=mini(sheet,floori((members.size()-1)/6.0));
			foreach(Var j in Iter(mini(6,members.size()-sheet*6))){
				Var p2=members[j+sheet*6];
				Var sub="Stufe "+str(p2[2])+"  ·  "+(T(p2[5])?((Var)"Blockiert"):(p2[3]!=""?p2[3]:((Var)("Ohne Gilde"))));
				Var title=(p2[4]==net.info.crew_?((Var)"Crew"):(T(p2[6])?((Var)"Nah"):((Var)"")));
				row(34,253+j*64,515,60,p2[1],sub,(T(p2[5])?((Var)"lock"):((Var)"pirate")),fn("choose").bind(p2[0]),focus==p2[0],title);
			}
			steps(61,649,449,members.size(),6);
		}
		box(568,220,637,466);
		{
			Var t1_=tab;
			if(t1_==0)_crew_actions(chosen,companions);
			else if(t1_==1)_guild(chosen);
			else if(t1_==2)_player_trade(chosen);
			else if(t1_==5)_report(chosen);
		}
		return default;
	}

	public const int HIRE=6;

	void _crew_tabs(Var inbox)
	{
		string[] names={"Anheuern","Mitspieler","Gilde","Handel","Post"+(T(inbox)?"  ·  "+inbox.I:""),"Nachrichten","Melden"};
		int[] to={HIRE,0,1,2,3,4,5};
		double w=(1181-5.0*6)/7;
		for(int i=0;i<7;i++){
			var c=btn(30+i*(w+5),154,w,41,names[i],"",fn("go_tab").bind(to[i]),"tab",tab==to[i]);
			c.text_size=16;
		}
	}

	// Vier Leute für das eigene Schiff. Jeder Hafen hat sie an den Marktständen.
	void _hiring()
	{
		Var d=net.d,hands=d.hands;
		int port=(int)net.view_.port.I;
		cap("Deine Mannschaft   ·   "+hands.size().I+" von 4 an Bord",37,218,700);
		for(int j=0;j<4;j++){
			double x=35+j*296;
			bool hired=In(j,hands);
			int wage=(int)SimBook.WAGES[j].I;
			box(x,254,283,290);
			sym(A("compass","anchor","cannon","heart")[j],x+116,274,52,hired?UiInk.GOLD:UiInk.AQUA);
			txt(SimBook.HANDS[j],x+12,336,259,36,23,UiInk.PALE,UiInk.title_font,1);
			txt(hired?d.mates.get(j,"In der Crew")+" ist an Bord":SimBook.STANDS[j],x+12,372,259,26,15,hired?UiInk.GOLD:UiInk.SUB,UiInk.TEXT,1);
			txt(SimBook.BENEFITS[j],x+16,404,251,56,17,UiInk.CREAM,UiInk.TEXT,1,true);
			var b=btn(x+14,480,255,48,hired?"Angeheuert":"Anheuern  ·  "+wage+" Gold",hired?"tick":"crew",fn("command").bind("hire",j),"primary",false,!hired&&port>=0&&!T(net.training)&&T(d.gold>=wage));
			b.text_size=17;
		}
		int near=(int)net.world.nearest_port(net.view_.me_.p).I;
		if(hands.size()>=4)txt("Alle vier sind an Bord. Sie arbeiten von selbst und bleiben für immer.",40,562,1160,34,18,UiInk.AQUA);
		else if(port>=0)txt("Du bist im Hafen "+net.world.islands[port].name_+". Einmal zahlen, dann bleiben sie für immer an Bord.",40,562,1160,34,18,UiInk.AQUA);
		else txt("Anheuern geht in jedem Freihafen: hier auf dieser Seite oder an den vier Marktständen mit E.",40,562,1160,34,18,UiInk.AQUA);
		if(port<0)btn(37,614,380,50,"Kurs auf "+net.world.islands[near].name_,"compass",fn("_route").bind(net.world.dock(near),net.world.islands[near].name_),"primary");
		btn(port<0?430:37,614,380,50,"Handwerker im Werfthafen","hammer",fn("open").bind("ship",4));
		btn(port<0?823:430,614,380,50,"Kommandanten für Beuteschiffe","ship",fn("open").bind("ship",UiShipyard.CONQUERED));
	}

	public Var _crew_actions(Var p,Var n)
	{
		n=toint(n);
		txt("Deine Besatzung",598,246,568,42,24,UiInk.PALE,UiInk.title_font);
		Var captain=net.info.crew_==net.who;
		txt(((Var)("%d / 8 Plätze   ·   "))%n+(T(captain)?((Var)"Kapitän"):"Crew von "+_player_name(net.info.crew_)),599,295,575,36,18,UiInk.AQUA);
		paragraph("Crewmitglieder können an Bord deiner Schiffe gehen, das Ruder übernehmen, reparieren und gemeinsam kämpfen.",600,337,545,96,18,UiInk.CREAM);
		if(!T(p.is_empty())){
			btn(599,455,566,48,p[1]+" einladen","plus",fn("command").bind("invite",p[0]),"primary",false,T(captain)&&n<8&&p[4]!=net.info.crew_&&!T(p[5]));
			btn(599,517,268,47,"Handel","trade",fn("go_tab").bind(2,p[0]),"base",false,!T(p[5]));
			btn(885,517,280,47,(T(p[5])?((Var)"Freigeben"):((Var)"Blockieren")),"lock",fn("command").bind("block",p[0]));
		}
		if(n>1){
			btn(600,605,567,49,(T(captain)?((Var)("Crew auflösen")):((Var)("Crew verlassen"))),"exit",fn("confirm").bind("Die gemeinsame Crew verlassen?",fn("command").bind("leave")),"alert");
		}
		else{
			txt((T(net.info.pvp)?((Var)("PvP außerhalb der Häfen")):((Var)("PvE  ·  Kein Schaden zwischen Spielern"))),600,604,570,46,16,UiInk.SUB,UiInk.TEXT);
		}
		return default;
	}

	public Var _guild(Var p)
	{
		Var guild=net.d.guild;
		Var active=guild!="";
		txt((T(active)?guild:((Var)("Eine Gilde gründen"))),598,248,570,49,26,UiInk.PALE,UiInk.title_font);
		paragraph("Der Name deiner Gilde erscheint bei deinem Piraten. Über die Nachrichten kannst du dich mit anderen Mitgliedern auf diesem Server austauschen.",600,316,556,101,18,UiInk.CREAM);
		if(T(active)){
			Var count=net.info.people_.filter(Lam(_q3=>{Var r=Arg(_q3,0);return (Var)(r[3]==guild);})).size();
			txt(SimBook.plural(count,"Mitglied","Mitglieder")+" online",600,440,562,40,19,UiInk.AQUA);
			if(!T(p.is_empty())){
				btn(600,509,565,48,p[1]+" in die Gilde einladen","plus",fn("command").bind("guild_invite",p[0]),"primary",false,p[3]==""&&!T(p[5]));
			}
			btn(600,603,565,48,"Gilde verlassen","exit",fn("confirm").bind("Möchtest du die Gilde verlassen?",fn("command").bind("guild_leave")),"alert");
		}
		else{
			cap("Gildenname",600,462,560);
			(edit("guild",600,498,565,temp.guild,"Mindestens 3 Zeichen",18).text_submitted).connect(Lam(_q6=>{Var t=Arg(_q6,0);_start_guild();return default;}));
			btn(600,585,565,53,"Gilde gründen","flag",fn("_start_guild"),"primary");
		}
		return default;
	}

	public Var _start_guild()
	{
		if(SimBook.clean(temp.guild).length()<3)return app.tell("hurt","Gib mindestens drei Buchstaben ein.");
		command("guild",0,0,temp.guild);
		return default;
	}

	public Var _player_trade(Var p)
	{
		txt("Tausch am Kai",599,249,562,47,26,UiInk.PALE,UiInk.title_font);
		paragraph("Biete einer Person in deiner Nähe einen Gegenstand aus dem Rucksack an. Ihr müsst beide im Hafen sein und weniger als 12 m voneinander entfernt stehen.",600,306,562,96,17,UiInk.CREAM);
		Var list=A();
		foreach(Var i in Iter(SimBook.GOODS.size())){
			if(_have(i)>0)list.append(i);
		}
		if(T(p.is_empty())||T(list.is_empty())){
			txt((T(p.is_empty())?((Var)("Keine Handelspartner in Sicht.")):((Var)("Keine Ware im Rucksack."))),602,457,563,47,19,UiInk.SUB);
			return default;
		}
		if(!In(temp.offer_item,list))temp.offer_item=list[0];
		cycle(600,431,569,"Gegenstand",SimBook.GOODS[temp.offer_item],Lam(_q3=>{Var dir=Arg(_q3,0);
			temp.offer_item=list[posmod(list.find(temp.offer_item)+dir,list.size())];
			refresh();
			return default;}));
		txt("Preis in Gold",600,505,223,43,17,UiInk.SUB);
		edit("ask",819,505,348,temp.ask_,"0",5);
		Var ok=net.view_.port>=0&&T(p[6])&&!T(p[5]);
		btn(600,593,568,51,(T(ok)?"An "+p[1]+" senden":((Var)("Handel außer Reichweite"))),"trade",fn("_send_offer").bind(p[0]),"primary",false,ok);
		return default;
	}

	public Var _send_offer(Var peer)
	{
		peer=toint(peer);
		if(!T(temp.ask_.is_valid_int())||toint(temp.ask_)<0)return app.tell("hurt","Gib einen Preis von 0 bis 99999 ein.");
		command("offer",peer,temp.offer_item,temp.ask_);
		return default;
	}

	public Var _report(Var p)
	{
		txt("Spieler melden",600,250,560,46,24,UiInk.PALE,UiInk.title_font);
		if(T(p.is_empty())){
			paragraph("Um eine Meldung an die Serverleitung zu senden, wähle eine andere Person auf diesem Server aus.",601,323,532,125,18);
			return default;
		}
		paragraph("Die Meldung geht an die Leitung dieses Servers. Gib keine persönlichen Daten an. Eine Blockierung unterdrückt Nachrichten und neue Einladungen.",600,315,553,112,18,UiInk.CREAM);
		cap("Grund der Meldung",600,447,544);
		edit("reason",600,480,566,temp.reason,"Kurze Beschreibung",100);
		btn(600,575,240,54,(T(p[5])?((Var)"Freigeben"):((Var)"Blockieren")),"lock",fn("command").bind("block",p[0]));
		btn(853,575,312,54,"Melden","flag",fn("_ask_report").bind(p),"alert");
		return default;
	}

	public Var _ask_report(Var p)
	{
		if(SimBook.clean(temp.reason,100).length()<3)return app.tell("hurt","Beschreibe kurz den Grund für die Meldung.");
		confirm("Meldung über "+p[1]+" an diesen Server senden?",fn("command").bind("report",p[0],0,temp.reason));
		return default;
	}

	public Var _player_name(Var id)
	{
		id=toint(id);
		foreach(Var row_ in Iter(net.info.people_)){
			if(row_[0]==id)return row_[1];
		}
		return (Var)("Unbekannt");
	}

	public Var _mail()
	{
		Var inbox=A();
		if(T(net.info.invite))inbox.append(A(net.info.invite,"Crew-Einladung","join","crew"));
		if(T(net.info.ginvite))inbox.append(A(net.info.ginvite,"Gildeneinladung","guild_join","flag"));
		if(!T(net.info.trade.is_empty())){
			Var offer=net.info.trade;
			inbox.append(A(offer.from_,"1 × "+SimBook.GOODS[offer.item_]+" für "+str(offer.price)+" Gold","deal","trade"));
		}
		if(T(inbox.is_empty())){
			sym("letter",584,305,72);
			txt("Keine offene Post",260,406,720,54,23,UiInk.PALE,UiInk.title_font,1);
			txt("Hier erscheinen Angebote und Einladungen deiner Mitspieler.",192,485,857,38,18,UiInk.SUB,UiInk.TEXT,1);
			return default;
		}
		foreach(Var i in Iter(inbox.size())){
			Var msg=inbox[i];
			Var y=240+i*116;
			box(58,y,1117,104);
			sym(msg[3],88,y+33,38);
			txt(_player_name(msg[0]),152,y+14,653,34,18,UiInk.PALE);
			txt(msg[1],152,y+50,653,36,17,UiInk.SUB);
			Var ok=msg[2]!="guild_join"||net.d.guild=="";
			if(msg[2]=="deal")ok=net.d.gold>=net.info.trade.price;
			btn(878,y+26,267,50,(T(ok)?((Var)"Annehmen"):(msg[2]=="deal"?((Var)("Zu wenig Gold")):((Var)("Bereits Mitglied")))),"tick",fn("command").bind(msg[2],msg[0]),"primary",false,ok);
		}
		btn(771,615,400,52,"Alle ablehnen","cross",fn("command").bind("decline"));
		return default;
	}

	public Var _messages()
	{
		box(34,219,1171,370);
		Var lines=app.chat_log.slice(maxi(0,app.chat_log.size()-8));
		if(T(lines.is_empty()))txt("Bisher keine Nachrichten",60,371,1117,56,19,UiInk.SUB,UiInk.TEXT,1);
		foreach(Var i in Iter(lines.size()))txt(lines[i],61,240+i*41,1116,37,17,UiInk.CREAM,UiInk.TEXT);
		btn(33,610,175,47,A("Welt","Crew","Gilde")[temp.channel],"refresh",fn("_chat_mode"));
		Var editor=edit("chat",222,612,795,temp.chat,"Nachricht schreiben",98);
		editor.text_submitted.connect(Lam(_q3=>{Var t=Arg(_q3,0);_send_message();return default;}));
		btn(1032,610,173,47,"Senden","right",fn("_send_message"),"primary");
		txt("Ohne persönliche Angaben   ·   Kanal links wechseln",39,664,1164,27,15,UiInk.SUB,UiInk.TEXT);
		if(T(temp.get("focus_chat",false))){
			temp.focus_chat=false;
			editor.grab_focus_.call_deferred();
		}
		return default;
	}

	public Var _chat_mode()
	{
		temp.channel=posmod(temp.channel+1,3);
		if(temp.channel==2&&net.d.guild=="")temp.channel=0;
		refresh();
		return default;
	}

	public Var _send_message()
	{
		if(SimBook.clean_text(temp.chat)=="")return default;
		if(app.time-app.last_chat<1.17){
			app.tell("info","Warte kurz, bevor du erneut sendest.");
			return default;
		}
		app.last_chat=app.time;
		command("chat",temp.channel,0,temp.chat);
		temp.chat="";
		temp.focus_chat=true;
		refresh();
		return default;
	}

	public Var _ledger()
	{
		frame("Chronik","trophy");
		tabs(A("Reisebilanz","Erfolge","Rangliste","Städte"),30,154,1181);
		Var d=net.d;
		{
			Var t2_=tab;
			if(t2_==3)_domain(d);
			else if(t2_==0){
				preview_at(40,222,435,418,"pirate",d.look_,d.gear);
				txt(d.name_,43,643,430,45,24,UiInk.PALE,UiInk.title_font,1);
				Var rows=A(A("map","Inseln entdeckt",((Var)("%d / %d"))%A(d.found.size(),net.world.islands.size())),A("eye","Besondere Orte besucht",str(SimPlaces.Seen(d))),A("star","Gezeitensiegel",((Var)("%d / 9"))%d.seals.size()),A("treasure","Schätze",str(d.loot+d.maps)),A("book","Aufträge",str(d.done)),A("hammer","Gegenstände hergestellt",str(d.crafted)),A("ship","Schiffe in der Flotte",((Var)("%d / 6"))%d.bought.size()),A("sword","Gegner besiegt",str(d.kills)),A("cannon","Seesiege",str(d.sea_wins)),A("combat","Leviathane besiegt",str(d.boss)));
				foreach(Var i in Iter(rows.size())){
					Var y=222+46*i;
					box(507,y,694,41);
					sym(rows[i][0],527,y+8,25);
					txt(rows[i][1],575,y,383,41,17);
					txt(rows[i][2],973,y,198,41,19,UiInk.AQUA,UiInk.BOLD,2);
				}
			}
			else if(t2_==1){
				foreach(Var i2 in Iter(SimBook.ACH.size())){
					Var ok=In(i2,d.medals);
					Var x=33+(i2%3)*394;
					Var y2=216+floori(i2/3.0)*79;
					box(x,y2,385,72,false,(T(ok)?Col("155151a1"):Col("12323db0")));
					sym((T(ok)?((Var)"trophy"):((Var)"lock")),x+14,y2+19,32,(T(ok)?UiInk.GOLD:UiInk.SUB));
					txt(SimBook.ACH[i2],x+60,y2+7,312,30,18,(T(ok)?UiInk.PALE:UiInk.CREAM));
					txt(SimBook.ACH_TEXT[i2],x+60,y2+37,318,27,15,UiInk.SUB,UiInk.TEXT);
				}
			}
			else if(t2_==2){
				Var titles=A("Platz","Pirat","Gilde","EP","Gegner","Aufträge");
				Var cols=A(56,174,484,766,913,1044,1193);
				foreach(Var t in Iter(titles.size()))cap(titles[t],cols[t],228,cols[t+1]-cols[t]);
				Var entries=net.info.rank;
				if(T(entries.is_empty()))txt("Die Liste wird aktualisiert …",54,333,1125,49,18,UiInk.SUB,UiInk.TEXT,1);
				foreach(Var i3 in Iter(mini(8,maxi(0,entries.size()-sheet*8)))){
					Var j=i3+sheet*8;
					Var row_=entries[j];
					Var data=A(str(j+1),row_[0],(row_[4]!=""?row_[4]:((Var)("–"))),str(row_[1]),str(row_[2]),str(row_[3]));
					Var y3=265+i3*46;
					box(34,y3,1167,42);
					foreach(Var k in Iter(data.size()))txt(data[k],cols[k],y3,cols[k+1]-cols[k]-9,42,17,(j<3?UiInk.GOLD:UiInk.CREAM));
				}
				steps(413,649,421,entries.size(),8);
			}
		}
		return default;
	}

	public Var _domain(Var d)
	{
		Var w=net.world;
		Var home=w.islands[0];
		Var level=SimBook.village(d);
		Var unlocked=SimBook.required_village(d);
		Var port=net.view_.port;
		Var ours=port==0||In(port,d.towns);
		Var known=w.ports.duplicate();
		known.erase(0);
		Var pos=net.view_.me_.p;
		known.sort_custom(Lam(_q9=>{Var a=Arg(_q9,0);Var b=Arg(_q9,1);
			Var pending_a=In(a,d.captains)&&!In(a,d.towns);
			Var pending_b=In(b,d.captains)&&!In(b,d.towns);
			if(pending_a!=pending_b)return pending_a;
			return (Var)((w.islands[a].p).distance_squared_to(pos)<(w.islands[b].p).distance_squared_to(pos));
			}));
		box(38,221,432,455);
		sym("flag",62,247,34,UiInk.GOLD);
		txt(home.name_,110,239,319,45,24,UiInk.PALE,UiInk.title_font);
		txt(((Var)("Heimatdorf · Stufe %d / %d"))%A(level,SimBook.full_village()),62,291,384,32,18,UiInk.AQUA);
		pip(63,333,381,9,tofloat(level)/SimBook.full_village());
		foreach(Var j in Iter(SimBook.DISTRICTS.size())){
			Var x=63+(j%2)*194;
			Var y=350+toint(j/2)*25;
			sym(SimBook.DISTRICT_ICON[j],x,y+3,17);
			txt(SimBook.DISTRICTS[j],x+25,y,130,24,15);
			txt(str(SimBook.built(d,j)),x+150,y,30,24,15,(SimBook.built(d,j)>0?UiInk.GOLD:UiInk.SUB),UiInk.BOLD,2);
		}
		Var hint=(level<unlocked?((Var)("Für die nächste Stadt brauchst du Stufe %d in Sonnenkai."))%unlocked:((Var)("Besiege den Verteidiger im Zielhafen. Am Wachturm hisst du mit E die Flagge.")));
		if(d.towns.size()==known.size())hint="Deine Flagge weht in allen Häfen des Archipels.";
		paragraph(hint,63,476,381,76,17);
		btn(62,558,384,46,(port==0?((Var)("Dorf ausbauen")):((Var)("Kurs auf Sonnenkai"))),(port==0?((Var)"hammer"):((Var)"compass")),(port==0?fn("open").bind("port",5):fn("_route").bind(w.dock(0),home.name_)),"primary");
		Var income=net.info.tax;
		btn(62,614,384,43,(T(ours)?((Var)("Zölle abholen · %d Gold")):((Var)("Zölle in eigenen Häfen · %d Gold")))%income,"gold",fn("command").bind("tax"),"base",false,T(ours)&&income>0);
		cap(((Var)("Städte   ·   %d / %d"))%A(d.towns.size(),known.size()),497,222,336);
		txt(((Var)("%d Gold je 2 Minuten"))%SimBook.toll(d),829,216,360,41,17,UiInk.GOLD,UiInk.BOLD,2);
		sheet=mini(sheet,floori((known.size()-1)/6.0));
		foreach(Var k in Iter(mini(6,known.size()-sheet*6))){
			Var id=known[sheet*6+k];
			Var a2=w.islands[id];
			Var won=In(id,d.towns);
			Var take=In(id,d.captains)&&!T(won);
			Var status=(T(won)?((Var)("Deine Stadt")):(T(take)?((Var)("Flagge hissen")):((Var)"Verteidigt")));
			Var point=(T(take)?SimChart.flag_point(a2):w.dock(id));
			Var y=267+k*60;
			Var icon=(T(won)||T(take)?((Var)"flag"):((Var)"combat"));
			Var action=fn("_route").bind(point,a2.name_+(T(take)?((Var)(" · Stadtflagge")):((Var)"")));
			Var bt=btn(495,y,699,54,a2.name_,icon,action,"row",false,true,status+"   ·   "+SimBook.format_distance(pos.distance_to(point)),"Wegpunkt setzen");
			bt.shade=(T(won)?UiInk.GOLD:(T(take)?UiInk.AQUA:UiInk.RED));
		}
		steps(614,641,462,known.size(),6);
		return default;
	}
}
}
