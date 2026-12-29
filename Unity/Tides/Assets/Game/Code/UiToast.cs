#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiToast : Control
{
	public static readonly Var SKIN=D("anchor",A("anchor",UiInk.AQUA),"award",A("trophy",UiInk.GOLD),"save",A("save",UiInk.SUB),"loot",A("gold",UiInk.PALE),"pin",A("compass",UiInk.AQUA),"hurt",A("heart",UiInk.RED),"chat",A("chat",UiInk.COOL),"info",A("info",UiInk.CREAM));
	public Var app;
	public Var list=A();
	public Var age=0.0;

	public UiToast()
	{
		hooks|=Hook.process;
		hooks|=Hook.draw;
	}
	public static UiToast New()=>new UiToast();

	public Var setup(Var main)
	{
		app=main;
		mouse_filter=Control.MOUSE_FILTER_IGNORE;
		set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT);
		return default;
	}

	public Var clear()
	{
		list.clear();
		queue_redraw();
		return default;
	}

	public Var add(Var kind,Var msg)
	{
		if(T(msg.is_empty()))return default;
		if(!T(list.is_empty())&&list.back()[1]==msg&&age-list.back()[2]<0.81)return default;
		if(kind=="anchor"){
			for(long _i=L(list.size()-1),_ie=-1;_i>_ie;_i+=-1){
				Var i=_i;
				if(list[i][0]=="anchor")list.remove_at(i);
			}
		}
		list.append(A(kind,msg,age,(kind=="anchor"?((Var)1.9):(kind=="chat"||msg.length()>68?((Var)5.6):((Var)3.42)))));
		if(list.size()>4)list.pop_front();
		queue_redraw();
		return default;
	}

	public override Var _process(Var dt)
	{
		if(T(list.is_empty()))return default;
		age+=dt;
		for(long _i=L(list.size()-1),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			if(age-list[i][2]>=list[i][3])list.remove_at(i);
		}
		queue_redraw();
		return default;
	}

	public override Var _draw()
	{
		if(!T(app))return default;
		if(T(app.photo)&&!T(app.front_.is_open()))return default;
		Var y=(T(app.playing)&&!T(app.front_.is_open())?((Var)105.0):((Var)(((UiWatch)app.watch.O_).alarm()?62.0:24.0)));
		if(T(app.playing)&&!T(app.front_.is_open())&&T(app.net)){
			if(app.net.view_.me_.deck<0)y=216.0;
			foreach(Var mob in Iter(app.net.view_.mobs.values())){
				if(T(mob.get("boss",false))){
					y=218;
					break;
				}
			}
		}
		foreach(Var entry in Iter(list)){
			Var col=(In(entry[0],A("duck","gust"))?A("duck",UiInk.GOLD):SKIN.get(entry[0],SKIN.info));
			Var t=age-entry[2];
			Var alpha=smoothstep(0.0,0.154,t)*smoothstep(0.0,0.53,entry[3]-t);
			Var title=UiInk.fit(entry[1],UiInk.BOLD,16,721);
			Var w=UiInk.BOLD.get_string_size(title,0,-1,16).x+72;
			Var point=Vec2((size.x-w)*0.5,y+(1-alpha)*(-7));
			Var rect=Box2(point,Vec2(w,37));
			UiInk.plate(Me,rect,UiInk.alpha(UiInk.INK,alpha*0.924),UiInk.alpha(col[1],alpha*0.61),7,1.18);
			UiInk.icon(Me,col[0],point+Vec2(24,18),20,UiInk.alpha(col[1],alpha));
			UiInk.lettering(Me,title,point+Vec2(46,18),16,UiInk.alpha(UiInk.CREAM,alpha));
			y+=42.0*alpha;
		}
		return default;
	}
}
}
