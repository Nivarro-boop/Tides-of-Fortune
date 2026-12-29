#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiAtlas : Control
{
	public static Var B=>script(typeof(SimBook));
	// Höhe des Ausschnitts in Metern. Die erste Stufe zeigt immer das ganze Meer.
	public static readonly Var LEVELS=A(SimBook.EDGE*2.1,14400.0,6300.0,2800.0,1200.0,480.0,210.0,96.0,44.0);
	static readonly string[] SIGHTS={"eye","wave","star","ship","leaf","cross","trade"};
	public static readonly Var WATER=A("224653","224854","24494c","164849","174553","164650","213940","1e5352","213e50");
	public Var shell;
	public Var net;
	public Var grab=false;
	public Var dragged=false;
	public Var start;
	public Var offset;
	public Var mag=1.0;
	public Var pos;
	public Var poi=A();
	public Var blink=0.0;
	public Var pending=0.0;
	public Var hover_pos;
	public Var show_labels=true;
	Var tags=A();

	public UiAtlas()
	{
		hooks|=Hook.process;
		hooks|=Hook.draw;
		hooks|=Hook.gui_input;
		start=Vector2.ZERO;
		offset=Vector2.ZERO;
		pos=Vector2.ZERO;
		hover_pos=Vector2.ZERO;
	}
	public static UiAtlas New()=>new UiAtlas();

	public Var setup(Var ui)
	{
		shell=ui;
		net=ui.net;
		clip_contents=true;
		mouse_filter=Control.MOUSE_FILTER_STOP;
		mouse_default_cursor_shape=Control.CURSOR_POINTING_HAND;
		sync();
		return default;
	}

	public Var sync()
	{
		mag=size.y/LEVELS[shell.map_zoom];
		if(shell.map_zoom==0)shell.map_scroll=Vector2.ZERO;
		pos=shell.map_scroll;
		offset=size*0.5-pos*mag;
		queue_redraw();
		return default;
	}

	public Var to_screen(Var pt)
	{
		return offset+pt*mag;
	}

	public Var to_sea(Var pt)
	{
		return (((pt-offset)/mag)).clamp(-Vector2.ONE*SimBook.EDGE,Vector2.ONE*SimBook.EDGE);
	}

	public Var change(Var amount)=>change(amount,Vec2(-1,-1));
	public Var change(Var amount,Var anchor)
	{
		amount=toint(amount);
		if(anchor.x<0)anchor=size*0.5;
		Var old=to_sea(anchor);
		shell.map_zoom=clampi(shell.map_zoom+amount,0,LEVELS.size()-1);
		mag=size.y/LEVELS[shell.map_zoom];
		shell.map_scroll=((old-(anchor-size*0.5)/mag)).clamp(-Vector2.ONE*SimBook.EDGE,Vector2.ONE*SimBook.EDGE);
		sync();
		shell.map_update();
		return default;
	}

	public override Var _process(Var dt)
	{
		pending+=dt;
		blink+=dt;
		if(pending>=0.21){
			pending=0.0;
			if(T(net)&&T(net.linked))queue_redraw();
		}
		return default;
	}

	public override Var _gui_input(Var e)
	{
		if((e.O_ is InputEventMouseButton)){
			if(T(e.pressed)&&e.button_index==K.MOUSE_BUTTON_WHEEL_UP)change(1,e.position_);
			else if(T(e.pressed)&&e.button_index==K.MOUSE_BUTTON_WHEEL_DOWN)change(-1,e.position_);
			else if(In(e.button_index,A(K.MOUSE_BUTTON_LEFT,K.MOUSE_BUTTON_RIGHT))){
				if(T(e.pressed)){
					start=e.position_;
					grab=true;
					dragged=false;
				}
				else if(T(grab)){
					grab=false;
					mouse_default_cursor_shape=Control.CURSOR_POINTING_HAND;
					if(!T(dragged))select(e.position_,e.button_index==K.MOUSE_BUTTON_RIGHT);
				}
			}
		}
		if((e.O_ is InputEventMouseMotion)){
			hover_pos=e.position_;
			if(T(grab)){
				if(e.position_.distance_to(start)>4)dragged=true;
				if(T(dragged)){
					mouse_default_cursor_shape=Control.CURSOR_DRAG;
					shell.map_scroll=((pos-e.relative/mag)).clamp(Vector2.ONE*(-SimBook.EDGE),Vector2.ONE*SimBook.EDGE);
					sync();
				}
			}
		}
		accept_event();
		return default;
	}

	public Var select(Var p,Var route)
	{
		route=tobool(route);
		Var pt=to_sea(p);
		Var pick=net.world.at(pt);
		if(pick>=0&&(net.world.islands[pick].p).distance_to(pt)>net.world.islands[pick].r*1.18)pick=-1;
		Var closest=15.0;
		foreach(Var entry in Iter(poi)){
			Var dist=entry[0].distance_to(p);
			if(dist<closest){
				pt=entry[1];
				pick=entry[2];
				closest=dist;
			}
		}
		shell.chart_point=pt;
		shell.focus=pick;
		if(shell.O_ is UiJournal journal)journal.EndSearch();
		shell.map_update();
		if(T(route))shell.mark_course();
		queue_redraw();
		return default;
	}

	// Orte einer Hafenstadt mit Namen: Gasthaus, Händler, Werft, Aufträge, Crew.
	void _places(Var a,Var icons,Var labels)
	{
		bool named=shell.map_zoom>=UiPlan.ZOOM;
		Var middle=UiPlan.Middle(net,a);
		foreach(Var s in Iter(UiPlan.Places(net,a))){
			if(In(s["icon"],A("anchor","cross")))continue;
			icons.append(A(s["p"],s["icon"],s["hue"],a.id));
			if(!named)continue;
			// Namen stehen neben dem Zeichen, links vom Markt links und rechts davon rechts.
			double half=UiInk.BOLD.get_string_size(s["title"],0,-1,16).x.R*0.5+19;
			Var at=to_screen(s["p"]);
			tags.append(A(at+Vec2(s["p"].x<middle.x?-half:half,0),s["title"]));
		}
	}

	public override Var _draw()
	{
		if(!T(is_instance_valid(shell))||!T(net)||!T(net.linked)||T(net.view_.is_empty()))return default;
		poi.clear();
		tags.clear();
		Var me=net.view_.me_;
		Var world=net.world;
		Var z=shell.map_zoom;
		Var rect=Box2(Vector2.ZERO,size);
		draw_rect(rect,Col("071f2b"));
		Var span=SimBook.EDGE*2/3.0;
		for(long _j=0,_je=3;_j<_je;_j++){
			Var j=_j;
			for(long _i=0,_ie=3;_i<_ie;_i++){
				Var i=_i;
				Var corner=to_screen(Vec2(i,j)*span-Vector2.ONE*SimBook.EDGE);
				Var r=Box2(corner,Vector2.ONE*span*mag);
				if(!T(r.intersects(rect)))continue;
				draw_rect(r.intersection(rect),Col(WATER[i+j*3]));
				if(z<3){
					Var p=r.get_center();
					UiInk.rose(Me,p,r.size_.x*0.42,UiInk.alpha(UiInk.CREAM,0.068));
				}
			}
		}
		Var stroke=Col("acd5b930");
		Var unit=span/8.0;
		for(long _j2=0,_j2e=25;_j2<_j2e;_j2++){
			Var j2=_j2;
			Var x=to_screen(Vec2(j2*unit-SimBook.EDGE,0)).x;
			Var y=to_screen(Vec2(0,j2*unit-SimBook.EDGE)).y;
			Var col=(j2%8==0?Col("ddc48f73"):stroke);
			Var start_pt=to_screen(-Vector2.ONE*SimBook.EDGE);
			Var end_pt=to_screen(Vector2.ONE*SimBook.EDGE);
			if(x>=0&&x<=size.x)draw_line(Vec2(x,start_pt.y),Vec2(x,end_pt.y),col,1.2,true);
			if(y>=0&&y<=size.y)draw_line(Vec2(start_pt.x,y),Vec2(end_pt.x,y),col,1.2,true);
		}
		Var labels=A();
		Var icons=A();
		Var discovered=net.d.found;
		foreach(Var a in Iter(world.islands)){
			Var p2=to_screen(a.p);
			Var r2=a.r*mag;
			if(!T(rect.grow(r2*1.36+17).has_point(p2)))continue;
			Var seen=In(a.id,discovered);
			Var hue=Col(UiNavigation.HUES[a.region_]);
			if(!T(seen))hue=hue.lerp(Col("989679"),0.54);
			Var border=(T(seen)?Col("ebcc90"):Col("ceb58a"));
			if(r2<=3.5)draw_circle(p2,maxf(r2,1.27),hue,true,-1,true);
			else{
				Var count=(r2<24?((Var)22):((Var)54));
				draw_colored_polygon(UiNavigation.coastline(a,p2,r2*1.13,count),Col("29757a"));
				draw_colored_polygon(UiNavigation.coastline(a,p2,r2,count),border);
				draw_colored_polygon(UiNavigation.coastline(a,p2,r2*0.86,count),hue);
				if(r2>25){
					Var pts=UiNavigation.coastline(a,p2,r2*0.65,count);
					pts.append(pts[0]);
					draw_polyline(pts,UiInk.alpha(UiInk.INK,0.34),1,true);
					if(r2>43)draw_colored_polygon(UiNavigation.coastline(a,p2,r2*0.39,count),UiInk.alpha(UiInk.INK,0.185));
				}
			}
			if(a.kind==0){
				if(z>=3)draw_arc(p2,a.safe_*mag,0,TAU,92,UiInk.alpha(UiInk.AQUA,0.58),1.25,true);
				Var owned=a.id==0||In(a.id,net.d.get("towns",A()));
				if(z>0)icons.append(A((z>=4?world.dock(a.id):a.p),(T(owned)?((Var)"flag"):((Var)"anchor")),(T(owned)?UiInk.GOLD:UiInk.AQUA),a.id));
				if(z>=4&&In(a.id,net.d.captains)&&!T(owned))icons.append(A(SimChart.flag_point(a),"flag",UiInk.GOLD,a.id));
				Var order=net.d.get("order",D());
				if(z>=3&&!T(order.is_empty())&&order.port==a.id)icons.append(A(SimChart.berth(a,order.slot,order.hull_),"hammer",UiInk.GOLD,a.id));
				// Auf der Weltkarte ist für Zeichen kein Platz, dort zeigt ein Punkt den Hafen.
				if(z==0)draw_circle(p2,2.52,UiInk.AQUA,true,-1,true);
				if(z>5){
					draw_line(to_screen(a.p+Vec2(0,a.r*0.71)),to_screen(world.dock(a.id))+Vector2.DOWN*mag*7,Col("a26b40"),3.65*mag);
					Var axis=SimChart.yard_axis();
					draw_line(to_screen(a.p+axis*(a.r-3.0)),to_screen(a.p+axis*(a.r+SimChart.SLIP_FAR)),Col("a26b40"),3.2*mag);
					{
						_places(a,icons,labels);
					}
				}
			}
			else if(T(a.landmark))icons.append(A(a.p,(In(a.id,net.d.seals)?((Var)"tick"):((Var)"star")),UiInk.GOLD,a.id));
			else if(T(seen)&&z>=2&&T(world.colossus(a.id)))icons.append(A(a.p,"combat",UiInk.RED,a.id));
			if(z>=5&&T(seen))icons.append(A(a.wreck,"anchor",UiInk.COOL,a.id));
			if(z>=5&&T(seen)&&a.kind!=0){
				// Besuchte Orte. Wer oben auf einem Turm war, kennt alle Orte der Insel.
				if(T(world.ready(a.id))&&T(a.has("places"))){
					bool all=false;
					for(int k=0;k<a.places.size();k++)all|=a.places[k][0]==SimPlaces.TOWER&&SimPlaces.Known(net.d,a,k);
					for(int k=0;k<a.places.size();k++)if(all||SimPlaces.Known(net.d,a,k))icons.append(A(a.places[k][1],SIGHTS[a.places[k][0].I],UiInk.AQUA,a.id));
				}
			}
			if(z>=3||(z==2&&(a.kind==0||T(a.landmark))))labels.append(A(p2+Vector2.UP*maxf(r2+10,25),a.name_,(T(seen)?UiInk.CREAM:UiInk.PAPER)));
			if(z>=2&&r2<=14.0)poi.append(A(p2,a.p,a.id));
		}
		if(z<=1){
			for(long _i3=0,_i3e=9;_i3<_i3e;_i3++){
				Var i3=_i3;
				Var p3=to_screen(Vec2(i3%3-1,floori(i3/3.0)-1)*span+Vector2.UP*span*0.22);
				Var fs=(z==0?((Var)14):((Var)17));
				Var txt=SimChart.REGIONS[i3];
				Var w=UiInk.BOLD.get_string_size(txt,0,-1,fs).x;
				UiInk.plate(Me,Box2(p3-Vec2(w*0.5+8,12),Vec2(w+16,24)),Col("0a222af5"),UiInk.alpha(UiInk.BRASS,0.4),4);
				UiInk.lettering(Me,txt,p3,fs,UiInk.CREAM,UiInk.BOLD,1);
			}
		}
		var marks=new System.Collections.Generic.List<(double x,double y,double r)>();
		void mark(Var at,Var icon,Var hue,Var r)
		{
			UiNavigation.place(Me,at,icon,hue,r);
			marks.Add((at.x.R,at.y.R,r.R));
		}
		Var goal=UiNavigation.active(shell.app);
		if(!T(goal.is_empty())){
			Var origin=to_screen(me.p);
			Var dst=to_screen(goal.p);
			if(origin.distance_to(dst)>12)draw_dashed_line(origin,dst,goal.col,1.5,6.0,true,true);
		}
		foreach(Var e in Iter(icons)){
			Var p4=to_screen(e[0]);
			poi.append(A(p4,e[0],e[3]));
			mark(p4,e[1],e[2],(z>=3?((Var)12):(z==1?((Var)8):((Var)10))));
		}
		Var v=net.view_;
		if(In(me.id,v.ships)){
			Var ship=v.ships[me.id];
			Var p5=to_screen(ship.p);
			if(me.deck!=me.id&&p5.distance_to(to_screen(me.p))>14){
				mark(p5,"sail",UiInk.PALE,12);
				poi.append(A(p5,ship.p,world.at(ship.p)));
			}
		}
		foreach(Var pl in Iter(v.players.values())){
			if(pl.id!=me.id&&net.meta_.get(pl.id,D()).get("crew",-1)==net.info.crew_)UiNavigation.arrow(Me,to_screen(pl.p),pl.yaw,8,UiInk.AQUA);
		}
		foreach(Var target in Iter(A(UiNavigation.secret(net),UiNavigation.mission(net),shell.app.pin_))){
			if(!T(target.is_empty())){
				Var p6=to_screen(target.p);
				mark(p6,target.icon_,target.col,13);
				poi.append(A(p6,target.p,target.id));
			}
		}
		if(!T(v.@event.is_empty())){
			mark(to_screen(v.@event.p),"lightning",UiInk.RED,12);
			poi.append(A(to_screen(v.@event.p),v.@event.p,-1));
		}
		// Namen zuletzt, damit kein Zeichen sie verdeckt. Liegt eins im Weg, rückt der Name darüber.
		foreach(Var a2 in Iter(labels)){
			double x=a2[0].x.R,y=a2[0].y.R,half=UiInk.BOLD.get_string_size(a2[1],0,-1,16).x.R*0.5;
			for(int turn=0;turn<4;turn++){
				double top=y;
				foreach(var m in marks)if(System.Math.Abs(m.x-x)<half+m.r&&System.Math.Abs(m.y-y)<m.r+9)top=System.Math.Min(top,m.y-m.r-10);
				if(top>=y)break;
				y=top;
			}
			UiInk.lettering(Me,a2[1],Vec2(x,y),16,a2[2],UiInk.BOLD,1,-1,1.0);
		}
		foreach(Var tag in Iter(tags))UiInk.lettering(Me,tag[1],tag[0],16,UiInk.CREAM,UiInk.BOLD,1,-1,1.0);
		Var here=to_screen(me.p);
		draw_circle(here,13.4+sin(blink*3)*2.1,UiInk.alpha(UiInk.CREAM,0.52),false,1.5,true);
		UiNavigation.arrow(Me,here,me.yaw,10,Color.WHITE);
		Var aim=to_screen(shell.chart_point);
		if(aim.distance_to(here)>10){
			for(long _i4=0,_i4e=4;_i4<_i4e;_i4++){
				Var i4=_i4;
				draw_arc(aim,17.0,PI*0.5*i4+0.14,PI*0.5*(i4+1)-0.14,16,UiInk.PALE,2,true);
			}
			UiInk.diamond(Me,aim,3.8,UiInk.PALE);
		}
		Var bar=A(4000,2000,1000,500,200,50,20,10,5)[z];
		Var @base=Vec2(24,size.y-28);
		UiInk.plate(Me,Box2(@base-Vec2(12,21),Vec2(114,39)),Col("09202bd4"),UiInk.alpha(UiInk.BRASS,0.66),3);
		draw_line(@base+Vector2.DOWN*7,@base+Vec2(bar*mag,7),UiInk.PALE,2);
		UiInk.lettering(Me,SimBook.format_distance(bar),@base-Vec2(0,6),14,UiInk.PALE);
		Var rose=Vec2(size.x-51,57);
		draw_circle(rose,39,Col("0c2731d6"),true,-1,true);
		UiInk.rose(Me,rose,35,UiInk.BRASS,0.0,UiInk.PALE);
		UiInk.lettering(Me,"N",rose+Vector2.UP*42,14,UiInk.CREAM,UiInk.BOLD,1,-1,0.9);
		draw_rect(rect,UiInk.alpha(UiInk.GOLD,0.61),false,2,true);
		return default;
	}
}
}
