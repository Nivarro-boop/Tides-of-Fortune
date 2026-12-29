#pragma warning disable
using System;
using System.Collections.Generic;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Ausguck: meldet Angriffe, Ungeheuer, Land und das nahe Ziel, auch über offenen Menüs, und zeigt dort die laufende Fahrt.</summary>
public sealed class UiWatch : Control
{
	const double LOOK=0.2,HOLD=7;
	public Var app;
	Var ship_button;
	double age,next,shown=-99,hull=-1,life=-1,struck=-99,ground=-99,foot=-99;
	string text="",icon="info";
	Var hue;
	readonly HashSet<long> seen=new HashSet<long>();
	string goal_key="";
	Var world;
	// Letzte Meldungen, für Tests.
	public Var log=A();

	public UiWatch()
	{
		hooks|=Hook.process;
		hooks|=Hook.draw;
		hue=UiInk.RED;
	}
	public static UiWatch New()=>new UiWatch();

	public Var setup(Var main)
	{
		app=main;
		mouse_filter=Control.MOUSE_FILTER_IGNORE;
		set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT);
		ship_button=(Var)UiButton.New();
		ship_button.caption="Zum Schiff";
		ship_button.pic="sail";
		ship_button.size_=Vec2(168,38);
		ship_button.text_size=16;
		ship_button.visible=false;
		add_child(ship_button);
		(ship_button.pressed).connect(Lam(_=>app.front_.close()));
		return default;
	}

	/// <summary>Läuft die Fahrt hinter einem offenen Menü weiter?</summary>
	public bool under_way()
	{
		if(!T(app.playing)||!T(app.front_.is_open())||!T(app.net)||!T(app.net.linked)||T(app.net.paused)||T(app.net.view_.is_empty()))return false;
		return app.net.view_.me_.deck!=0&&app.front_.page!="talk";
	}

	static string Side(Var me,Var yaw,Var p)
	{
		double a=wrapf(SimBook.heading(me.direction_to(p))-yaw,-PI,PI).R*180/Math.PI;
		return Math.Abs(a)<35?"voraus":Math.Abs(a)>145?"achteraus":a>0?"an Steuerbord":"an Backbord";
	}

	void Call(string what,string pic,Var color,string sound)
	{
		log.append(what);
		if(log.size()>20)log.pop_front();
		app.sound_.play(sound);
		if(T(app.front_.is_open())){
			text=what;
			icon=pic;
			hue=color;
			shown=age;
		}
		else app.tell(pic=="heart"||pic=="combat"?"hurt":"pin",what);
	}

	public override Var _process(Var dt)
	{
		age+=dt.R;
		bool open=T(app)&&T(app.playing)&&T(app.front_.is_open());
		bool banner=open&&age-shown<HOLD;
		ship_button.visible=banner&&app.net.view_.me_.deck!=0;
		if(banner||under_way())queue_redraw();
		else if(visible_now)queue_redraw();
		if(age<next||!T(app)||!T(app.playing)||!T(app.net)||!T(app.net.linked)||T(app.net.view_.is_empty())||T(app.net.training))return default;
		next=age+LOOK;
		Scan(app.net,app.net.view_);
		return default;
	}
	bool visible_now;
	/// <summary>Steht gerade eine Warnung über dem Menü?</summary>
	public bool alarm()=>age-shown<HOLD&&T(app.front_.is_open());

	void Scan(Var net,Var v)
	{
		Var me=v.me_;
		if(!ReferenceEquals(world.O_,net.world.O_)){
			world=net.world;
			seen.Clear();
			goal_key="";
			hull=life=-1;
		}
		bool aboard=me.deck>0&&In(me.deck,v.ships);
		Var ship=aboard?v.ships[me.deck]:D(),here=aboard?ship.p:me.p,yaw=aboard?ship.yaw:me.yaw;
		// ---- Gegner und Ungeheuer
		double foe=1e9;
		string who="";
		foreach(Var n in Iter(v.mobs.values())){
			bool beast=n.kind==3||n.kind==7,pirate=n.kind==1||n.kind==6;
			double gap=n.p.distance_to(here).R;
			if(n.life<=0||n.boarded!=0&&!beast)continue;
			if(gap<foe&&(beast||pirate||n.kind==2)){foe=gap;who=SimBook.ENEMIES[n.kind].Str;}
			long id=n.id.I;
			if(gap>210){seen.Remove(id);continue;}
			if(!aboard){
				// An Land: nur vor Gegnern in der Nähe warnen, wenn ein Menü die Sicht nimmt.
				if(T(app.front_.is_open())&&In(n.kind,A(0,4,5))&&gap<13&&age-foot>14&&me.deck==0){
					foot=age;
					Call(SimBook.enemy_name(n.kind,n.get("boss",false)).Str+" greift an · "+Side(here,yaw,n.p),"combat",UiInk.RED,"strike");
				}
				continue;
			}
			if(!beast&&!pirate||gap>(beast?125:105)||T(v.safe_)||!seen.Add(id))continue;
			if(beast)Call(SimBook.ENEMIES[n.kind].Str+" "+Side(here,yaw,n.p)+" · "+(int)gap+" m","combat",UiInk.RED,"thunder");
			else Call((n.kind==6?"Schwarze Flagge":"Feindliches Schiff")+" "+Side(here,yaw,n.p)+" · "+(int)gap+" m","combat",UiInk.RED,"block");
		}
		// ---- Treffer am Schiff und an der eigenen Figur
		double now=net.d.hp.R,body=me.life.R;
		if(aboard&&me.deck==net.who&&hull>=0&&now<hull-0.5&&age-struck>9){
			struck=age;
			int left=(int)Math.Round(100*now/SimBook.max_hp(net.d).R);
			Call(foe<130?"Dein Schiff wird angegriffen · "+who+" · Rumpf "+left+" %":"Dein Schiff nimmt Schaden · Rumpf "+left+" %","heart",UiInk.RED,"wood");
		}
		else if(T(app.front_.is_open())&&life>=0&&body<life-1.5&&body>0&&age-struck>6){
			struck=age;
			Call("Du wirst angegriffen · "+(int)body+" Leben","heart",UiInk.RED,"hurt");
		}
		hull=now;
		life=body;
		if(!aboard)return;
		// ---- Ziel in der Nähe
		Var goal=UiNavigation.active(app);
		double speed=Math.Abs(ship.speed.R);
		if(!T(goal.is_empty())){
			double left=goal.p.distance_to(here).R;
			string key=goal.title_.Str+"|"+(int)(goal.p.x.R/25)+"|"+(int)(goal.p.y.R/25);
			if(goal.p.distance_to(here)>260&&key==goal_key)goal_key="";
			if(left<Math.Max(110,speed*22)&&left>18&&key!=goal_key&&!T(goal.get("hunt",false))){
				goal_key=key;
				Call("Ziel in Sicht · "+goal.title_.Str+" · "+(int)left+" m "+Side(here,yaw,goal.p),"compass",UiInk.GOLD,"award");
			}
		}
		// ---- Land voraus, wenn niemand hinschaut und kein Lotse steuert
		if(T(app.front_.is_open())&&!T(app.pilot.active_)&&speed>1.2&&age-ground>12){
			Var dir=SimBook.fwd(yaw)*(ship.speed>=0?1:-1);
			for(int k=1;k<=4;k++)if(net.world.floor_y(here+dir*speed*k*3)>-1.6){
				ground=age;
				Call("Land voraus! Noch "+(int)(speed*k*3)+" m","cross",UiInk.RED,"block");
				break;
			}
		}
	}

	public override Var _draw()
	{
		visible_now=false;
		if(!T(app)||!T(app.playing)||!T(app.front_.is_open())||!T(app.net)||T(app.net.view_.is_empty()))return default;
		double wide=size.x.R;
		if(age-shown<HOLD){
			visible_now=true;
			double t=age-shown,fade=Math.Min(1,Math.Min(t/0.15,(HOLD-t)/0.4)),glow=0.55+0.45*Math.Abs(Math.Sin(t*4));
			bool ride=T(ship_button.visible);
			double w=UiInk.BOLD.get_string_size(text,0,-1,20).x.R+76,all=w+(ride?176:0),x=(wide-all)*0.5;
			Var rect=Box2(x,8,all,46);
			UiInk.plate(Me,rect,UiInk.alpha(Col("2a1014"),0.97*fade),UiInk.alpha(hue,fade*glow),8,2.4);
			UiInk.icon(Me,icon,Vec2(x+28,31),26,UiInk.alpha(hue,fade));
			UiInk.lettering(Me,text,Vec2(x+54,31),20,UiInk.alpha(UiInk.CREAM,fade));
			ship_button.position_=Vec2(x+w,12);
		}
		if(!under_way())return default;
		visible_now=true;
		// Fahrtzeile unter dem Menü.
		Var v=app.net.view_,me=v.me_;
		string line;
		if(me.deck<0)line="Du bist auf einem feindlichen Schiff · Der Kampf geht weiter";
		else{
			if(!In(me.deck,v.ships))return default;
			Var s=v.ships[me.deck];
			double speed=Math.Abs(s.speed.R);
			line=T(s.anchor)?"Vor Anker":speed<0.3?"Das Schiff liegt still":"Fahrt läuft weiter  ·  "+(speed/SimSailing.KN).ToString("0.0").Replace('.',',')+" kn  ·  Kurs "+SimBook.compass(s.yaw).Str;
			Var goal=UiNavigation.active(app);
			if(!T(goal.is_empty()))line+="  ·  "+(T(app.pilot.active_)?"Lotse steuert: ":"Ziel: ")+goal.title_.Str+" "+SimBook.format_distance(goal.p.distance_to(s.p)).Str;
			else if(T(app.pilot.active_))line+="  ·  Lotse steuert";
			if(me.deck==app.net.who)line+="  ·  Rumpf "+(int)Math.Round(100*app.net.d.hp.R/SimBook.max_hp(app.net.d).R)+" %";
		}
		double width=UiInk.BOLD.get_string_size(line,0,-1,16).x.R+58;
		Var strip=Box2((wide-width)*0.5,size.y-37,width,31);
		UiInk.plate(Me,strip,UiInk.alpha(UiInk.INK,0.93),UiInk.alpha(UiInk.AQUA,0.6),7,1.2);
		UiInk.icon(Me,"sail",strip.position_+Vec2(20,15),19,UiInk.AQUA);
		UiInk.lettering(Me,line,strip.position_+Vec2(38,15),16,UiInk.PALE);
		return default;
	}
}
}
