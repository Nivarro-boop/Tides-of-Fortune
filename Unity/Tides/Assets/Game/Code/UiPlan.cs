#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Inselplan auf der Seekarte: Gasthaus, Händler, Werft, Crew und alle anderen Orte einer Insel mit Namen und Weg.</summary>
public static class UiPlan
{
	// Ab dieser Kartenstufe stehen die Namen der Orte auf der Karte.
	public const int ZOOM=7;
	static readonly Var STALL_ICONS=A("trade","ship","quest","crew");
	static readonly Var STALL_NAMES=A("Händler","Werft","Auftragstafel","Gildenhaus");
	static readonly string[] SIGHTS={"eye","wave","star","ship","leaf","cross","trade"};

	static Var Spot(Var p,string icon,string title,string text,Var hue)=>D("p",p,"icon",icon,"title",title,"text",text,"hue",hue);

	/// <summary>Orte der Insel, das Wichtigste zuerst. Leer, solange niemand die Insel kennt.</summary>
	public static Var Places(Var net,Var a)
	{
		Var list=A(),d=net.d;
		if(a.kind!=0&&!In(a.id,d.found))return list;
		net.world.ensure(a.id);
		if(a.kind==0){
			Var inn=SimChart.inn(a);
			if(!T(inn.is_empty()))list.append(Spot(inn.door,"food","Gasthaus",SimBook.inn_name(a.id).Str+" · Essen, Würfeln, Gerüchte",UiInk.GOLD));
			string[] use={"Waren kaufen und verkaufen","Reparieren, umbauen, neue Schiffe","Aufträge annehmen und abgeben","Gilde, Gruppe und Post"};
			for(int k=0;k<4&&k<a.stalls.size();k++)list.append(Spot(a.stalls[k],STALL_ICONS[k].Str,STALL_NAMES[k].Str,use[k]+" · "+SimBook.HANDS[k].Str+" anheuern",UiInk.PALE));
			list.append(Spot(net.world.dock(a.id),"anchor","Hafensteg","Anlegen und Schiff rufen",UiInk.AQUA));
			if(a.id==0)list.append(Spot(SimStaff.desk(a),"hammer","Werfthafen","Handwerker für dein Depot",UiInk.GOLD));
			list.append(Spot(SimChart.flag_point(a),"flag",a.id==0?"Fahnenmast":"Stadtflagge",a.id==0?"Heimatdorf ausbauen":"Stadt einnehmen",UiInk.GOLD));
			for(int k=0;k<3;k++)list.append(Spot(SimBook.doorstep(a,k),"heart",SimBook.neighbor(a.id,k).Str,"Nachbar · Gespräche und Gefallen",UiInk.CREAM));
		}
		else{
			if(T(a.landmark))list.append(Spot(a.p,"star","Tempel",In(a.id,d.seals)?"Siegel geborgen":"Siegel noch offen",UiInk.GOLD));
			else if(T(net.world.colossus(a.id)))list.append(Spot(a.p,"combat","Koloss","Gefährlicher Wächter",UiInk.RED));
			if(T(a.has("camp")))list.append(Spot(a["camp"],"combat","Schmugglerlager","Bewachte Beute",UiInk.RED));
			if(T(a.has("places"))){
				bool all=false;
				for(int k=0;k<a.places.size();k++)all|=a.places[k][0]==SimPlaces.TOWER&&SimPlaces.Known(d,a,k);
				for(int k=0;k<a.places.size();k++)if(all||SimPlaces.Known(d,a,k))list.append(Spot(a.places[k][1],SIGHTS[a.places[k][0].I],SimPlaces.NAMES[a.places[k][0].I],"Besuchter Ort",UiInk.AQUA));
			}
		}
		list.append(Spot(a.wreck,"cross","Wrack","Tauchplatz vor der Küste",UiInk.COOL));
		return list;
	}

	/// <summary>Kartenstufe, bei der die Insel das Blatt füllt.</summary>
	public static int Fit(Var a)=>a.kind==0||a.r<36?ZOOM:ZOOM-1;

	/// <summary>Mitte des Plans: in Häfen zwischen Markt und Steg.</summary>
	public static Var Middle(Var net,Var a)=>a.kind==0?(a.stalls[0]+a.stalls[1])*0.5+Vec2(0,-4):a.p;
}

public partial class UiJournal
{
	bool plan;

	// Insel, auf der man steht, sonst die gewählte.
	int PlanIsland()
	{
		if(focus>=0)return (int)focus.I;
		return (int)net.world.at(net.view_.me_.p).I;
	}

	public Var TogglePlan()
	{
		plan=!plan;
		sheet=0;
		if(plan){
			int here=(int)net.world.at(net.view_.me_.p).I;
			int id=focus>=0?(int)focus.I:here>=0?here:(int)net.world.nearest_port(net.view_.me_.p).I;
			OpenPlan(id);
		}
		else refresh();
		return default;
	}

	public Var OpenPlan(int id)
	{
		Var a=net.world.islands[id];
		plan=true;
		sheet=0;
		focus=id;
		chart_point=a.p;
		net.world.ensure(id);
		map_scroll=UiPlan.Middle(net,a);
		map_zoom=UiPlan.Fit(a);
		if(!EndSearch())refresh();
		return default;
	}

	void IslandPlan()
	{
		const int page=7;
		int id=PlanIsland();
		if(id<0){
			cap("Inselplan",868,158,329);
			paragraph("Klick auf der Karte eine Insel an.",868,196,330,60,18,UiInk.CREAM);
			return;
		}
		Var a=net.world.islands[id],spots=UiPlan.Places(net,a),me=net.view_.me_.p;
		cap("Inselplan  ·  "+a.name_.Str,868,158,329);
		if(spots.size()==0){
			paragraph("Diese Insel hast du noch nicht betreten. Geh dort an Land, dann füllt sich der Plan.",868,196,330,110,18,UiInk.CREAM);
			btn(867,330,334,47,"Kurs auf die Insel","compass",fn("mark_course"),"primary");
			return;
		}
		int total=(int)spots.size().I;
		sheet=clampi(sheet,0,(total-1)/page);
		for(int j=0;j<page&&sheet*page+j<total;j++){
			Var s=spots[sheet*page+j];
			Var goal=s["p"];
			var c=row(867,194+j*63,334,59,s["title"],s["text"],s["icon"],Lam(_=>{
				chart_point=goal;
				app.set_pin(goal,s["title"]+" · "+a.name_);
				return refresh();
			}),!T(app.pin_.is_empty())&&app.pin_.p.distance_to(goal)<0.5,SimBook.format_distance(goal.distance_to(me)));
			c.text_size=17;
		}
		if(total>page)steps(868,643,332,total,page);
		txt("Klick zeigt den Weg dorthin",868,total>page?676:652,332,26,14,UiInk.SUB,UiInk.TEXT,1);
	}
}
}
