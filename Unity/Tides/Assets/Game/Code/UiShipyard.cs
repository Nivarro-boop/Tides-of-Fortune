#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public partial class UiShipyard : UiBag
{
	public static readonly Var PART_ICONS=A("wind","shield","cannon","crate");

	public UiShipyard()
	{
	}
	public static new UiShipyard New()=>new UiShipyard();

	public Var _shipyard()
	{
		Var d=net.d;
		frame("Schiffswerft","ship");
		tabs(A("Werft","Flotte","Gestaltung","Neubau","Mitarbeiter","Erobert"),30,154,1181);
		// Die Schiffbauer arbeiten am Neubau, deshalb zeigt ihn auch ihre Seite.
		bool slip=tab==3||tab==4;
		if(tab==1&&(focus<0||focus>=SimBook.HULLS.size()))focus=d.hull_;
		Var order=d.get("order",D());
		if(tab==3&&(focus<1||focus>=SimBook.HULLS.size()||In(focus,d.bought))){
			focus=SimBook.HULLS.size()-1;
			for(long _i=1,_ie=L(SimBook.HULLS.size());_i<_ie;_i++){
				Var i=_i;
				if(!In(i,d.bought)){
					focus=i;
					break;
				}
			}
		}
		Var hull=(!In(tab,A(1,3))?d.hull_:focus);
		if(slip&&!T(order.is_empty()))hull=order.hull_;
		Var prize=tab==CONQUERED?_prize(d):D();
		if(!T(prize.is_empty()))hull=prize["hull"];
		Var data=d.duplicate();
		data.hull_=hull;
		// Eroberte Schiffe fahren ohne Umbauten.
		if(!T(prize.is_empty()))data.parts=A(0,0,0,0);
		Var look=A(hull,d.style);
		if(slip&&!T(order.is_empty()))look.append(order.stage);
		preview_at(32,216,538,333,"ship",look);
		Var title=(hull==d.hull_?d.boat:SimBook.HULLS[hull]);
		if(slip&&!T(order.is_empty()))title=SimBook.HULLS[hull]+" · im Bau";
		if(!T(prize.is_empty()))title=prize["boat"];
		txt(title,30,536,546,44,26,UiInk.PALE,UiInk.title_font,1);
		Var stats=A(A("shield",str(SimBook.max_hp(data))),A("wind",SimBook.figures("%.1f m/s",SimBook.max_speed(data))),A("cannon",str(SimBook.damage(data))),A("crate",str(SimBook.capacity(data))));
		Var hints=A("Rumpf","Tempo","Salve","Fracht");
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var x=44+j*132;
			sym(stats[j][0],x+4,600,26);
			txt(stats[j][1],x+36,594,100,36,17,UiInk.CREAM);
			txt(hints[j],x+4,633,118,29,15,UiInk.SUB,UiInk.TEXT);
		}
		Var moored=net.info.moored_;
		if(tab==1)_fleet(d,moored);
		else if(tab==2)_design(d,moored);
		else if(tab==3)_newbuild(d);
		else if(tab==4)_staff(d);
		else if(tab==CONQUERED)_conquests(d);
		else {_upgrades(d,moored);}
		return default;
	}

	public Var _upgrades(Var d,Var moored)
	{
		moored=tobool(moored);
		Var hp=SimBook.max_hp(d);
		Var bill=SimBook.repair_price(d);
		Var percent=tofloat(d.hp)/hp;
		cap(SimBook.HULLS[d.hull_]+"   ·   "+(T(moored)?((Var)"Gesichert"):((Var)"Unterwegs")),598,211,456);
		txt(((Var)("Rumpf    %d / %d"))%A(d.hp,hp),598,240,343,34,19);
		pip(599,284,341,9,percent,(percent>0.33?UiInk.AQUA:UiInk.RED));
		if(T(moored)){
			btn(963,239,239,53,(bill>0?((Var)("Reparieren  ·  %d G"))%bill:((Var)("Rumpf intakt"))),"repair",fn("command").bind("upgrade",4),"base",false,bill>0&&d.gold>=bill);
		}
		else if(net.view_.port>=0&&net.view_.me_.deck!=net.who)btn(963,239,239,53,"Schiff rufen","anchor",fn("command").bind("recall"));
		else {btn(963,239,239,53,"Planke einsetzen","plank",fn("command").bind("use",9),"base",false,net.view_.me_.deck>0&&bill>0&&d.bag[9]>0);}
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var val=d.parts[j];
			Var y=314+j*83;
			Var price=SimBook.upgrade(d,j);
			Var enough=val<5&&d.gold>=price[0]&&d.bag[price[1]]>=price[2];
			box(591,y,615,78);
			sym(PART_ICONS[j],607,y+21,33);
			txt(SimBook.PARTS[j],654,y+7,189,28,17,UiInk.PALE);
			txt(SimBook.PART_EFFECT[j],654,y+35,198,28,15,UiInk.SUB,UiInk.TEXT);
			for(long _n=0,_ne=5;_n<_ne;_n++){
				Var n=_n;
				pip(827+n*20,y+28,16,6,tofloat(val>n),UiInk.GOLD);
			}
			txt(((Var)("%d / 5"))%val,826,y+37,100,26,14,UiInk.SUB,UiInk.BOLD,1);
			Var cost=(val<5?(((Var)("%d G  ·  %d %s"))%A(price[0],price[2],SimBook.GOODS[price[1]])):((Var)"Maximalstufe"));
			Var buy=btn(943,y+15,244,49,cost,(val<5?((Var)"plus"):((Var)"tick")),fn("command").bind("upgrade",j),"primary",false,T(moored)&&T(enough));
			buy.text_size=16;
		}
		txt((T(moored)?((Var)("Material wird aus dem Rucksack genommen.")):((Var)("Für Umbauten muss dein Schiff im Hafen liegen."))),596,650,605,39,16,UiInk.SUB,UiInk.TEXT);
		return default;
	}

	public Var _fleet(Var d,Var moored)
	{
		moored=tobool(moored);
		cap("Schiffsklassen",596,209,412);
		foreach(Var i in Iter(SimBook.HULLS.size())){
			Var own=In(i,d.bought);
			Var text=(i==d.hull_?((Var)"Aktiv"):(T(own)?((Var)("Im Besitz")):((Var)("%d Gold"))%SimBook.hull_price(d,i)));
			if(!T(own)&&d.get("order",D()).get("hull",-1)==i)text="Im Bau";
			Var c=btn(593,239+51*i,613,47,SimBook.HULLS[i],"ship",fn("choose").bind(i),"row",i==focus,true,text);
			if(T(own))c.shade=UiInk.AQUA;
		}
		Var i2=focus;
		Var bought=In(i2,d.bought);
		Var fits=SimBook.count(d.hold_)<=SimBook.capacity(d,i2);
		Var building=!T(bought)&&d.get("order",D()).get("hull",-1)==i2;
		Var ok=T(moored)&&i2!=d.hull_&&(T(bought)||d.gold>=SimBook.hull_price(d,i2))&&T(fits)&&!T(building);
		Var status="Verbesserungen und Ladung wechseln mit dir.";
		if(!T(bought))status="Kaufen oder im Tab Neubau günstiger selbst bauen.";
		if(T(building))status="Diese Klasse entsteht gerade auf deiner Helling.";
		else if(!T(moored))status="Lege mit deinem Schiff in einem Hafen an.";
		else if(!T(fits))status="Für dieses Schiff ist zu viel Fracht an Bord.";
		else if(!T(bought)&&d.gold<SimBook.hull_price(d,i2))status=((Var)("Dir fehlen noch %d Gold."))%(SimBook.hull_price(d,i2)-d.gold);
		txt(status,596,556,610,44,17,UiInk.SUB,UiInk.TEXT);
		Var text2=(i2==d.hull_?((Var)("Aktives Schiff")):(T(bought)?((Var)("Schiff wechseln")):((Var)("Für %d Gold kaufen"))%SimBook.hull_price(d,i2)));
		Var action=fn("command").bind("hull",i2);
		if(!T(bought))action=fn("confirm").bind(SimBook.hull_name(i2,"Die","Den")+" für "+str(SimBook.hull_price(d,i2))+" Gold in deine Flotte aufnehmen?",action);
		btn(594,617,609,57,text2,"anchor",action,"primary",false,ok);
		return default;
	}

	// Neubau: größere Schiffe auf der Helling am Werftsteg selbst bauen.
	public Var _newbuild(Var d)
	{
		Var order=d.get("order",D());
		if(!T(order.is_empty())){
			_order(d,order);
			return default;
		}
		cap("Neubau auf der Helling",596,209,412);
		Var rows=0;
		for(long _i=1,_ie=L(SimBook.HULLS.size());_i<_ie;_i++){
			Var i=_i;
			if(In(i,d.bought))continue;
			btn(593,239+51*rows,613,47,SimBook.HULLS[i],"hammer",fn("choose").bind(i),"row",i==focus,true,((Var)("Anzahlung %d G"))%SimBook.yard_fee(i));
			rows+=1;
		}
		if(rows==0){
			paragraph("Deine Flotte ist komplett. Jede Schiffsklasse liegt schon in deinem Hafen bereit.",596,250,600,80,18,UiInk.CREAM);
			return default;
		}
		Var i2=focus;
		Var total=D();
		foreach(Var stage in Iter(SimBook.BUILT)){
			Var need=SimBook.yard_need(i2,stage);
			foreach(Var item in Iter(need))total[item]=total.get(item,0)+need[item];
		}
		Var parts=A();
		foreach(Var item2 in Iter(total))parts.append(((Var)("%d %s"))%A(total[item2],SimBook.GOODS[item2]));
		txt("Material gesamt",596,239+51*rows+4,600,30,15,UiInk.SUB,UiInk.TEXT);
		paragraph(((Var)("  ·  ")).join(parts),596,239+51*rows+30,610,52,16,UiInk.CREAM);
		Var fee=SimBook.yard_fee(i2);
		Var port=net.view_.port;
		Var ok=port>=0&&d.gold>=fee&&d.get("build",SimBook.BUILT)>=SimBook.BUILT;
		Var status="Vier Bauphasen. Bring Material zur Helling oder lass Schiffbauer arbeiten (Mitarbeiter).";
		if(port<0)status="Den Kiel legst du in der Werft eines Hafens.";
		else if(d.gold<fee)status=((Var)("Für die Anzahlung fehlen dir noch %d Gold."))%(fee-d.gold);
		txt(status,596,556,610,44,16,UiInk.SUB,UiInk.TEXT);
		Var where=(port>=0?net.world.islands[port].name_:((Var)""));
		Var action=fn("confirm").bind("Den Kiel für "+SimBook.hull_name(i2,"eine","einen")+" in "+where+" legen? Anzahlung: "+str(fee)+" Gold.",fn("command").bind("order",i2));
		btn(594,617,609,57,((Var)("Kiel legen  ·  %d Gold"))%fee,"hammer",action,"primary",false,ok);
		return default;
	}

	// Werfthafen in Sonnenkai: Ausbau, Mitarbeiter je Gewerk, Lohn und Depot.
	void _staff(Var d)
	{
		int level=SimStaff.level(d);
		bool here=T(net.view_.port==0);
		bool swims=T(d.get("build",SimBook.BUILT)>=SimBook.BUILT);
		string price(int n)=>SimStaff.COST[n,0]+" G  ·  "+SimStaff.COST[n,1]+" Planken";
		bool afford(int n)=>T(d.gold>=SimStaff.COST[n,0])&&T(d.bag[9]+(T(net.info.moored_)?d.hold_[9]:(Var)0)>=SimStaff.COST[n,1]);
		Var route=fn("_route").bind(SimStaff.desk(net.world.islands[0]),"Werfthafen");
		if(level==0){
			cap("Werfthafen in Sonnenkai",596,209,600);
			paragraph("Am Fuß des Werftstegs liegt ein altes Werftgelände. Bau es auf und heuere Leute an. Sie schlagen Holz, graben Erz, drehen Seile, nähen Segel und bauen an deinem neuen Schiff weiter, während du segelst.",596,244,610,104,17,UiInk.CREAM);
			for(int i=0;i<SimStaff.GRADES;i++){
				int y=362+i*56;
				box(591,y,615,50);
				sym("hammer",606,y+12,25,i==0?UiInk.GOLD:UiInk.SUB);
				txt("Stufe "+(i+1)+"  ·  "+SimStaff.PARTS[i],644,y+3,340,25,17,UiInk.PALE);
				txt(SimStaff.SLOTS*(i+1)+" Leute  ·  "+SimStaff.STORE*(i+1)+" Stück je Ware im Depot",644,y+25,340,22,14,UiInk.SUB,UiInk.TEXT);
				txt(price(i),984,y+12,210,28,15,UiInk.CREAM,UiInk.BOLD,2);
			}
			string why=!swims?"Bau zuerst dein erstes Boot fertig.":!here?"Aufbauen kannst du in Sonnenkai.":!afford(0)?"Gold oder Planken fehlen dir noch.":"Lohn zahlst du später nur für fertige Stücke.";
			txt(why,596,560,610,40,16,UiInk.SUB,UiInk.TEXT);
			if(here||!swims)btn(594,617,609,57,"Werfthafen aufbauen  ·  "+price(0),"hammer",fn("command").bind("wharf",0),"primary",false,swims&&afford(0));
			else btn(594,617,609,57,"Weg zum Werfthafen zeigen","compass",route,"primary");
			return;
		}
		int all=SimStaff.crew(d),places=SimStaff.places(d);
		cap("Werfthafen Stufe "+level+"   ·   "+all+" von "+places+" Plätzen besetzt",596,209,600);
		box(591,238,615,46);
		sym(level<SimStaff.GRADES?"hammer":"tick",604,249,24,UiInk.GOLD);
		if(level<SimStaff.GRADES){
			txt("Ausbau  ·  "+SimStaff.PARTS[level],640,241,330,23,16,UiInk.PALE);
			txt("+4 Plätze, +20 Lager, +25 % Tempo",640,261,330,20,14,UiInk.SUB,UiInk.TEXT);
			var grow=btn(972,242,228,38,price(level),"plus",fn("command").bind("wharf",0),"primary",false,here&&afford(level));
			grow.text_size=15;
		}
		else txt("Voll ausgebaut",640,238,330,46,16,UiInk.PALE);
		for(int i=0;i<SimStaff.KINDS;i++){
			int y=290+i*50,n=SimStaff.count(d,i),good=SimStaff.GOOD[i];
			string stop=n>0?SimStaff.halt(d,i):"";
			box(591,y,615,46);
			sym(A("plank","craft","wind","sail","cannon","hammer")[i],604,y+11,24,n>0?UiInk.GOLD:UiInk.SUB);
			txt(SimStaff.TRADES[i],640,y+2,230,24,16,n>0?UiInk.PALE:UiInk.CREAM);
			txt(n>0?SimStaff.status(d,i)+"  ·  Lohn "+SimStaff.WAGE[i]+" G":i==SimStaff.BUILDER?"Baut am Neubau weiter  ·  Lohn "+SimStaff.WAGE[i]+" G":"Liefert "+str(SimBook.GOODS[good]).ToString()+"  ·  Lohn "+SimStaff.WAGE[i]+" G",640,y+23,270,20,14,stop!=""?UiInk.RED:UiInk.SUB,UiInk.TEXT);
			if(good>=0){
				int kept=SimStaff.stored(d,i),room=SimStaff.room(d);
				txt(kept+" / "+room,908,y+5,78,22,15,kept>0?UiInk.AQUA:UiInk.SUB,UiInk.BOLD,1);
				pip(912,y+31,70,5,(double)kept/room,UiInk.AQUA);
			}
			btn(992,y+4,40,38,"","minus",fn("confirm").bind("Einen "+SimStaff.TRADES[i]+" entlassen? Das Handgeld gibt es nicht zurück.",fn("command").bind("staff",i,-1)),"base",false,here&&n>0);
			txt(n+" / "+SimStaff.MOST,1033,y+4,50,38,16,UiInk.CREAM,UiInk.BOLD,1);
			var more=btn(1084,y+4,116,38,SimStaff.FEE[i]+" G","plus",fn("command").bind("staff",i,1),"base",false,here&&n<SimStaff.MOST&&all<places&&T(d.gold>=SimStaff.FEE[i]));
			more.text_size=15;
		}
		int lying=0;
		for(int i=0;i<SimStaff.BUILDER;i++)lying+=SimStaff.stored(d,i);
		if(here){
			btn(594,596,300,46,"Alles abholen","crate",fn("command").bind("wharf",1),"primary",false,lying>0);
			btn(903,596,300,46,"Material einlagern","plus",fn("command").bind("wharf",2));
		}
		else btn(594,596,609,46,"Weg zum Werfthafen zeigen","compass",route);
		txt(here?"Lohn gibt es nur für fertige Stücke. 50 Gold bleiben immer in deiner Kasse.":"Deine Leute arbeiten auch, während du segelst. Leiten kannst du sie in Sonnenkai.",596,650,610,28,15,UiInk.SUB,UiInk.TEXT);
	}

	public Var _order(Var d,Var order)
	{
		Var a=net.world.islands[order.port];
		cap(SimBook.HULLS[order.hull_]+"   ·   Helling in "+a.name_,596,209,600);
		foreach(Var i in Iter(SimBook.BUILT)){
			Var y=239+i*50;
			Var done=i<order.stage;
			Var now=i==order.stage;
			box(591,y,615,45);
			sym((T(done)?((Var)"tick"):(T(now)?((Var)"hammer"):((Var)"lock"))),606,y+10,24,(T(done)?UiInk.AQUA:(T(now)?UiInk.GOLD:UiInk.SUB)));
			txt(SimBook.YARD[i],642,y+4,230,37,17,(T(now)?UiInk.PALE:(T(done)?UiInk.CREAM:UiInk.SUB)),UiInk.BOLD);
			if(T(now))txt(UiInk.fit(SimBook.order_text(d),UiInk.TEXT,15,320),872,y+4,326,37,15,UiInk.AQUA,UiInk.TEXT);
			else if(T(done))txt("Fertig",872,y+4,326,37,15,UiInk.SUB,UiInk.TEXT);
		}
		paragraph(SimBook.YARD_TEXT[order.stage],596,442,610,52,16,UiInk.CREAM);
		Var spot=SimChart.berth(a,order.slot,order.hull_);
		btn(594,503,300,48,"Zur Helling","compass",fn("_route").bind(spot,"Helling · "+SimBook.HULLS[order.hull_]));
		Var back_=SimBook.yard_fee(order.hull_)/2;
		btn(903,503,300,48,"Abbrechen","close",fn("confirm").bind(((Var)("Den Neubau abbrechen? Du bekommst %d Gold der Anzahlung zurück, verbautes Material ist verloren."))%back_,fn("command").bind("order",0)));
		Var here=net.view_.port==order.port;
		Var ship=net.view_.ships.get(net.who,D());
		Var hold=!T(ship.is_empty())&&ship.p.distance_to(spot)<150.0;
		Var give=false;
		foreach(Var item in Iter(SimBook.order_missing(d))){
			if(d.bag[item]>0||(T(hold)&&d.hold_[item]>0))give=true;
		}
		Var status="Liefere hier oder mit E an der Helling. Schiffbauer verbauen Ware aus dem Depot.";
		if(!T(here))status="Liefern kannst du im Hafen "+a.name_+".";
		else if(!T(give))status="Dir fehlt passendes Material im Rucksack oder Laderaum.";
		txt(status,596,560,610,44,16,UiInk.SUB,UiInk.TEXT);
		btn(594,617,609,57,"Material liefern","crate",fn("command").bind("supply"),"primary",false,T(here)&&T(give));
		return default;
	}

	public Var _design(Var d,Var moored)
	{
		moored=tobool(moored);
		if(!T(moored)){
			txt("Die Werkstatt",595,295,581,46,26,UiInk.PALE,UiInk.title_font);
			paragraph("Das Streichen und Umbenennen ist kostenlos. Ankere in einem Hafen und gehe dort in die Werft.",596,361,559,103,19,UiInk.CREAM);
			if(net.view_.port>=0)btn(596,509,588,50,"Schiff rufen","anchor",fn("command").bind("recall"),"base",false,net.view_.me_.deck!=net.who);
			else{
				Var id=net.world.nearest_port(net.view_.me_.p);
				btn(596,509,589,50,"Zum nächsten Hafen","compass",fn("_route").bind(net.world.dock(id),net.world.islands[id].name_));
			}
			return default;
		}
		cap("Schiffsname",597,223,450);
		(edit("boat",597,257,413,temp.boat,"Schiffsname",20).text_submitted).connect(Lam(_q3=>{Var t=Arg(_q3,0);_rename();return default;}));
		btn(1021,256,181,45,"Taufen","tick",fn("_rename"),"primary");
		line(598,328,605);
		Var titles=A("Rumpffarbe","Segel","Flaggensymbol","Flaggenfarbe");
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var y=356+j*69;
			if(In(j,A(0,3))){
				txt(titles[j],597,y,181,42,16,UiInk.SUB);
				foreach(Var k in Iter(SimBook.COLORS.size())){
					Var c=btn(805+50*k,y,43,41,"","",fn("command").bind("style",j,k),"color",k==d.style[j],true,"",SimBook.DESIGN[k]);
					c.shade=Col(SimBook.COLORS[k]);
				}
			}
			else {cycle(597,y,606,titles[j],((j==1?SimBook.SAILS:SimBook.FLAGS))[d.style[j]],fn("_new_style").bind(j));}
		}
		txt("Farbe, Segel und Flagge werden sofort angepasst.",599,637,589,39,16,UiInk.SUB,UiInk.TEXT);
		return default;
	}

	public Var _new_style(Var dir,Var j)
	{
		dir=toint(dir);j=toint(j);
		Var n=(j==1?SimBook.SAILS.size():SimBook.FLAGS.size());
		command("style",j,posmod(net.d.style[j]+dir,n));
		return default;
	}

	public Var _rename()
	{
		Var clean=SimBook.clean(temp.boat,20);
		if(clean.length()<2){
			app.tell("hurt","Gib mindestens zwei Buchstaben oder Ziffern ein.");
			return default;
		}
		temp.boat=clean;
		command("style",4,0,clean);
		return default;
	}
}
}
