#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Corvin erzählt: Beginnt ein Kapitel, erscheint rechts sein Text, und seine Stimme spricht ihn.</summary>
public sealed class UiTale : Control
{
	public const double WIDTH=348.0;
	public Var app;
	public Var shown=D();
	Var game=Nil;
	int seen=-1;
	double wait=-1,left,age;
	bool spoken;

	public UiTale()
	{
		hooks|=Hook.process;
		hooks|=Hook.draw;
	}
	public static UiTale New()=>new UiTale();

	public Var setup(Var main)
	{
		app=main;
		mouse_filter=Control.MOUSE_FILTER_IGNORE;
		set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT);
		return default;
	}

	/// <summary>Text des laufenden Kapitels noch einmal erzählen, etwa aus dem Logbuch.</summary>
	public Var tell(Var d)
	{
		Var c=SimTale.now(d);
		bool over=T(c.is_empty());
		string text=(over?SimTale.EPILOGUE:c.tell_).Str;
		shown=D("title",over?"Ende der Geschichte":((Var)("Kapitel %d"))%(d.story_.chapter+1),"name",over?"Der Sternenkompass":c.title_,"goal",over?"":c.goal,
			"tell",fold(text,UiInk.TEXT,17,WIDTH-44),"how",over?A():fold(c["how"].Str,UiInk.TEXT,15,WIDTH-44));
		int chapter=over?SimTale.Letters.Length-1:(int)d.story_.chapter.I;
		shown["letter"]=fold(SimTale.Letters[chapter],UiInk.TEXT,15,WIDTH-44);
		shown["actNo"]=over?3:(int)c["act"].I;
		left=8.0+(text.Length+(over?0:c["how"].Str.Length))*0.055;
		age=0;
		say(text,over?"end":c["id"].Str);
		queue_redraw();
		return default;
	}

	public Var clear()
	{
		if(spoken&&!T(app.parley.open()))app.parley.voice.hush();
		spoken=false;
		shown=D();
		queue_redraw();
		return default;
	}

	// Corvins Kapitel sind fertig aufgenommen (tools/voice/narrate.py). Fehlt eine Aufnahme, spricht er Satz für Satz live.
	void say(string text,string id)
	{
		if(T(app.parley.open())||!T(app.options.get("voices",true)))return;
		Var voice=app.parley.voice;
		voice.hush();
		spoken=true;
		string file="res://assets/audio/corvin/"+id+".ogg";
		if(T(ResourceLoader.exists(file))){
			voice.play(load(file));
			return;
		}
		voice.warm(false);
		int from=0;
		for(int i=0;i<text.Length;i++){
			if(".!?".IndexOf(text[i])<0||i+1<text.Length&&text[i+1]!=' ')continue;
			// Kurze Ausrufe hängen am nächsten Satz, sonst klingen sie abgehackt.
			if(i-from<24&&i+1<text.Length)continue;
			voice.say(SimTale.teller(),text.Substring(from,i+1-from).Trim(),callable());
			from=i+1;
		}
	}

	/// <summary>Größte Schrift bis size, mit der text in die Breite passt.</summary>
	public static int room(Var text,Var font,int size,double width)
	{
		while(size>11&&font.get_string_size(text,0,-1,size).x.R>width)size--;
		return size;
	}

	static Var fold(string text,Var font,int size,double width)
	{
		Var lines=A();
		string line="";
		foreach(string word in text.Split(' ')){
			string more=line==""?word:line+" "+word;
			if(line!=""&&font.get_string_size(more,0,-1,size).x.R>width){
				lines.append(line);
				line=word;
			}
			else line=more;
		}
		if(line!="")lines.append(line);
		return lines;
	}

	public override Var _process(Var dt)
	{
		if(!T(app))return default;
		Var net=app.net;
		bool live=T(app.playing)&&T(net)&&T(net.linked)&&!T(net.training)&&T(net.d.has("story"));
		if(!live){
			game=Nil;
			if(!T(shown.is_empty()))clear();
			hide();
			return default;
		}
		int now=(int)net.d.story_.chapter.I;
		if(game!=net){
			// Neue Fahrt: Nur wer ganz am Anfang steht, hört gleich das erste Kapitel.
			game=net;
			seen=now;
			wait=now==0&&T(UiNavigation.free_boat(net.d))?1.6:-1;
		}
		else if(now!=seen){
			seen=now;
			wait=1.4;
		}
		bool open=T(app.front_.is_open())||T(app.photo);
		if(open==T(visible)){
			if(open)hide();
			else show();
		}
		if(open)return default;
		double step=dt.R;
		if(wait>=0){
			wait-=step;
			if(wait<0)tell(net.d);
		}
		if(T(shown.is_empty()))return default;
		Var voice=app.parley.voice;
		if(spoken)voice.place(app.stage.camera.camera.position_);
		age+=step;
		if(!spoken||!T(voice.speaking()))left-=step;
		else left=Math.Max(left-step,2.0);
		if(left<=0){
			spoken=false;
			shown=D();
		}
		queue_redraw();
		return default;
	}

	public override Var _draw()
	{
		if(T(shown.is_empty()))return default;
		double alpha=Math.Min(1,age/0.35)*Math.Min(1,Math.Max(0,left)/0.5);
		Var tell=shown["tell"],how=shown["how"],gauges=app.hud.gauges;
		bool more=how.size()>0;
		Var lines=shown["letter"];
		double h=110+lines.size().R*19+tell.size().R*23+(more?46+how.size().R*20:8);
		// Unter der Ortsangabe, mit Mitspielern auch unter der Crew-Zeile.
		double x=size.x.R-WIDTH-36,y=app.net.view_.players.size()>1?343:310;
		// Den Instrumenten am Ruder ausweichen: darunter, wenn dort Platz ist, sonst links daneben.
		if(gauges.size_.x.R>0&&T(gauges.intersects(Box2(x,y,WIDTH,h)))){
			double free=size.y.R-106-gauges.end_.y.R,letter=lines.size().R*19+27;
			// Reicht der Platz nicht, bleibt der Satz aus dem Bordbuch weg. Er steht auch im Logbuch.
			if(h>free&&h-letter<=free){
				h-=letter;
				lines=A();
			}
			if(h<=free)y=gauges.end_.y.R+10;
			else x=Math.Min(x,gauges.position_.x.R-WIDTH-12);
		}
		{Var t=modulate;t.a=alpha;modulate=t;}
		UiInk.plate(Me,Box2(x,y,WIDTH,h),UiInk.alpha(UiInk.INK,0.9),UiInk.alpha(UiInk.GOLD,0.72),8);
		// Kleine Seelandschaft im Kapitelkopf, pro Akt eine andere Tageszeit.
		int act=(int)shown["actNo"].I;
		Var sky=Col(act==0?"235465":act==1?"604460":act==2?"36364f":"91523f");
		draw_rect(Box2(x+6,y+6,WIDTH-12,53),sky);
		draw_circle(Vec2(x+309,y+29),15,UiInk.PALE,true,-1,true);
		draw_rect(Box2(x+6,y+40,WIDTH-12,19),UiInk.alpha(UiInk.INK,0.72));
		for(int j=0;j<4;j++)draw_line(Vec2(x+295+j*3,y+41+j*4),Vec2(x+323-j*3,y+41+j*4),UiInk.alpha(UiInk.GOLD,0.7),2);
		UiInk.icon(Me,"compass",Vec2(x+27,y+30),24,UiInk.GOLD);
		UiInk.lettering(Me,shown["title"]+"   ·   Corvin",Vec2(x+49,y+19),13,UiInk.GOLD);
		UiInk.lettering(Me,shown["name"],Vec2(x+49,y+39),room(shown["name"],UiInk.title_font,20,WIDTH-121),UiInk.PALE,UiInk.title_font);
		y+=77;
		if(lines.size()>0){
			UiInk.lettering(Me,"BORDBUCH   /   MIRAS HEIMKEHR",Vec2(x+22,y),13,UiInk.GOLD,UiInk.BOLD);
			y+=21;
			foreach(Var line in Iter(lines)){
				UiInk.lettering(Me,line,Vec2(x+22,y),15,UiInk.PALE,UiInk.TEXT);
				y+=19;
			}
			y+=6;
		}
		foreach(Var line in Iter(tell)){
			UiInk.lettering(Me,line,Vec2(x+22,y),17,UiInk.CREAM,UiInk.TEXT);
			y+=23;
		}
		if(!more)return default;
		y+=2;
		draw_line(Vec2(x+22,y),Vec2(x+WIDTH-22,y),UiInk.alpha(UiInk.BRASS,0.62),1);
		y+=18;
		UiInk.lettering(Me,UiInk.fit(shown["goal"],UiInk.BOLD,16,WIDTH-44),Vec2(x+22,y),16,UiInk.AQUA);
		y+=22;
		foreach(Var line in Iter(how)){
			UiInk.lettering(Me,line,Vec2(x+22,y),15,UiInk.SUB,UiInk.TEXT);
			y+=20;
		}
		return default;
	}
}
}
