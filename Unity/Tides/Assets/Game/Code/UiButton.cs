#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiButton : BaseButton
{
	public Var caption="";
	public Var pic="";
	public Var key="";
	public Var skin="base";
	public Var selected=false;
	public Var amount=0;
	public Var shade;
	public Var transition=0.0;
	public Var text_size=17;
	public Var sense=false;
	public Var decorated=true;
	public Var blurb="";
	public Var angle=0.0;
	public Var pulse=0.0;

	public UiButton()
	{
		hooks|=Hook.process;
		hooks|=Hook.draw;
		shade=Color.TRANSPARENT;
	}
	public static UiButton New()=>new UiButton();

	public override Var _ready()
	{
		focus_mode=Control.FOCUS_ALL;
		mouse_default_cursor_shape=(!T(disabled)?((Var)Control.CURSOR_POINTING_HAND):((Var)Control.CURSOR_ARROW));
		mouse_entered.connect(fn("_hot").bind(true));
		mouse_exited.connect(fn("_hot").bind(false));
		focus_entered.connect(fn("_focus"));
		focus_exited.connect(fn("_focus"));
		button_down.connect(fn("queue_redraw"));
		button_up.connect(fn("queue_redraw"));
		set_process(false);
		return default;
	}

	public Var _hot(Var enter)
	{
		enter=tobool(enter);
		sense=enter;
		set_process(true);
		return default;
	}

	public Var _focus()
	{
		set_process(true);
		queue_redraw();
		return default;
	}

	public override Var _process(Var dt)
	{
		Var desired=((T(sense)||T(has_focus()))&&!T(disabled)?((Var)1.0):((Var)0.0));
		transition=move_toward(transition,desired,dt*7.7);
		queue_redraw();
		if(transition==desired)set_process(false);
		return default;
	}

	public override Var _draw()
	{
		Var hot=transition;
		Var box=Box2(Vec2(1,1),size-Vec2(2,2));
		Var p=size*0.5;
		if(T(is_pressed())&&!T(disabled))p.y+=1.2;
		Var color=UiInk.CREAM.lerp(Color.WHITE,hot);
		Var muted=UiInk.SUB;
		Var icon_col=UiInk.GOLD;
		Var pad=17.0;
		Var left=false;
		Var shift=0.0;
		Var f=UiInk.BOLD;
		Var font_size=text_size;
		Var icon_size=clampf(size.y*0.487,16,27);
		Var accent=UiInk.AQUA;
		if(T(selected))hot=maxf(hot,0.65);
		if(T(disabled)){
			color=Col("759398");
			muted=Col("668088");
			icon_col=Col("657e84");
		}
		{
			Var t1_=skin;
			if(t1_=="main"){
				Var turquoise=Col("0c5d5c").lerp(Col("147973"),hot);
				UiInk.plate(Me,Box2(box.position_+Vec2(0,5),box.size_),Col("020e17bf"),Color.TRANSPARENT,11);
				UiInk.plate(Me,box,(!T(disabled)?turquoise:UiInk.NAVY),UiInk.GOLD.lerp(Color.WHITE,hot),10,1.8);
				UiInk.plate(Me,box.grow(-5.0),Color.TRANSPARENT,UiInk.alpha(UiInk.GOLD,0.48+0.29*hot),7.5);
				foreach(Var side in Iter(A(-1,1))){
					Var q=p+Vec2((p.x-22)*side,0);
					UiInk.diamond(Me,q,4.7,UiInk.GOLD);
					UiInk.diamond(Me,q,8.0,UiInk.alpha(UiInk.GOLD,0.7),true);
					foreach(Var k in Iter(A(-1,1)))draw_line(q+Vec2(0,10*k),q+Vec2(0,16*k),UiInk.GOLD,1,true);
				}
				f=UiInk.title_font;
				font_size=23;
				if(blurb!=""){
					UiInk.lettering(Me,UiInk.fit(blurb,UiInk.TEXT,15,size.x-72),p+Vec2(0,16),15,Col("c3eee0"),UiInk.TEXT,1);
					p.y-=10;
				}
				icon_size=26;
			}
			else if(t1_=="menu"){
				left=true;
				pad=(pic==""?((Var)18.0):((Var)41.0));
				shift=(pic==""?((Var)0):hot*10);
				Var rect=Box2(box.position_+Vec2(16,3),box.size_-Vec2(32,6));
				UiInk.plate(Me,rect,UiInk.alpha(Col("267372"),hot*0.34),UiInk.alpha(UiInk.BRASS,hot*0.61),6);
				icon_col=UiInk.GOLD.lerp(UiInk.PALE,hot);
				if(hot>0.0&&pic!="")UiInk.icon(Me,"right",Vec2(size.x-46+hot*4,p.y),16,UiInk.alpha(UiInk.PALE,hot));
				f=UiInk.title_font;
				font_size=(pic==""?((Var)17):((Var)19));
				if(pic=="")left=false;
				color=UiInk.CREAM.lerp(UiInk.PALE,hot);
			}
			else if(t1_=="primary"||t1_=="alert"){
				Var active=(skin=="alert"?Col("9e4935"):Col("105953"));
				UiInk.plate(Me,box,(!T(disabled)?active.lerp(active.lightened(0.11),hot):Col("17323a")),(!T(disabled)?UiInk.GOLD.lerp(UiInk.PALE,hot):UiInk.alpha(UiInk.SUB,0.42)),6,1.25);
				if(!T(disabled))UiInk.plate(Me,box.grow(-3.4),Color.TRANSPARENT,UiInk.alpha(UiInk.GOLD,0.19+hot*0.27),4.0);
			}
			else if(t1_=="tab"){
				Var glow=(T(selected)?((Var)0.71):0.19+hot*0.26);
				UiInk.plate(Me,box,UiInk.alpha(Col("145155"),glow),UiInk.alpha(UiInk.GOLD,(T(selected)?((Var)0.68):0.06+hot*0.4)),4.4);
				color=(T(selected)?UiInk.PALE:UiInk.SUB.lerp(UiInk.CREAM,hot));
				icon_col=(T(selected)?UiInk.GOLD:UiInk.SUB.lerp(UiInk.PALE,hot));
				if(T(selected)){
					draw_line(Vec2(12,size.y-1),Vec2(size.x-12,size.y-1),UiInk.GOLD,2.4,true);
					UiInk.diamond(Me,Vec2(p.x,size.y-1),4.08,UiInk.GOLD);
				}
			}
			else if(t1_=="icon"||t1_=="ghost"){
				UiInk.plate(Me,box,UiInk.alpha(UiInk.TEAL,0.079+hot*0.44),UiInk.alpha(UiInk.GOLD,(skin=="icon"?((Var)0.32):((Var)0.0))+hot*0.53),5.0);
				icon_col=(!T(disabled)?UiInk.SUB.lerp(UiInk.GOLD,hot):UiInk.alpha(UiInk.SUB,0.54));
			}
			else if(t1_=="row"||t1_=="entry"){
				Var active2=(T(selected)?Col("135354"):Col("143542"));
				UiInk.plate(Me,box,active2.lerp(Col("205456"),hot*0.72),UiInk.alpha(UiInk.GOLD,(T(selected)?((Var)0.82):0.11+hot*0.53)),6);
				if(T(selected)){
					UiInk.diamond(Me,Vec2(4,p.y),4.5,UiInk.GOLD);
					color=UiInk.PALE;
				}
				left=true;
				pad=15;
				if(skin=="entry")p.y-=11.0;
				if(key==""&&skin=="entry")UiInk.icon(Me,"right",Vec2(size.x-24,size.y*0.5),16,UiInk.alpha(UiInk.CREAM,0.29+0.54*hot));
			}
			else if(t1_=="cell"){
				Var paper=(T(shade.a)?shade:UiInk.GOLD);
				Var bg=UiInk.NAVY.lerp(paper,(!T(selected)?((Var)0.07):((Var)0.187)));
				UiInk.plate(Me,box,bg,UiInk.alpha(paper,(T(selected)?((Var)0.89):0.29+hot*0.51)),6.0,(T(selected)?((Var)1.5):((Var)1.0)));
				if(T(selected))UiInk.plate(Me,box.grow(-4),Color.TRANSPARENT,UiInk.alpha(UiInk.PALE,0.36),4);
				UiInk.icon(Me,pic,Vec2(p.x,p.y-4),size.y*0.47,paper);
				UiInk.lettering(Me,str(amount),Vec2(size.x-8,size.y-13),15,UiInk.CREAM,UiInk.BOLD,2);
				if(key!="")UiInk.icon(Me,"tick",Vec2(13,13),16,UiInk.AQUA);
				return default;
			}
			else if(t1_=="color"){
				UiInk.plate(Me,box,shade,(T(selected)?Color.WHITE:UiInk.alpha(UiInk.CREAM,0.25+hot*0.55)),6,(T(selected)?((Var)2):((Var)1)));
				if(T(selected))UiInk.icon(Me,"tick",p,20,(shade.get_luminance()>0.51?UiInk.INK:Color.WHITE));
				return default;
			}
			else if(t1_=="toggle"){
				Var active3=(T(selected)?UiInk.TEAL:Col("123341"));
				UiInk.plate(Me,box,active3.lightened(hot*0.05),UiInk.alpha((T(selected)?UiInk.AQUA:UiInk.SUB),0.55+hot*0.38),6.0);
				icon_col=(T(selected)?UiInk.AQUA:UiInk.SUB);
				color=(T(selected)?UiInk.CREAM:UiInk.SUB);
			}
			else {UiInk.plate(Me,box,Col("153543").lerp(Col("205053"),hot),UiInk.alpha(UiInk.GOLD,0.39+hot*0.56),5.6);}
		}
		Var pic_space=(pic!=""?icon_size+(skin=="menu"?((Var)13):((Var)9.5)):((Var)0.0));
		Var tail=(key!=""?(UiInk.BOLD.get_string_size(key,K.HORIZONTAL_ALIGNMENT_LEFT,-1,14).x+18):((Var)0.0));
		Var max_text=size.x-(T(left)?pad*2:((Var)16))-pic_space-tail;
		if(skin=="entry"&&key=="")max_text-=20;
		Var print_txt=UiInk.fit(caption,f,font_size,max_text);
		Var extent=f.get_string_size(print_txt,K.HORIZONTAL_ALIGNMENT_LEFT,-1,font_size).x;
		Var start=(T(left)?(pad+shift):p.x-(extent+pic_space)*0.5);
		if(pic!=""){
			Var center=Vec2(start+icon_size*0.5,p.y);
			if(skin=="entry")center.y+=11.0;
			if(caption=="")center=p;
			UiInk.icon(Me,pic,center,icon_size,(shade.a==0?icon_col:shade));
		}
		if(print_txt!=""){
			UiInk.lettering(Me,print_txt,Vec2(start+pic_space,p.y),font_size,color,f,0,-1,(In(skin,A("main","menu"))?((Var)0.41):((Var)0.0)));
		}
		if(blurb!=""&&skin!="main")UiInk.lettering(Me,UiInk.fit(blurb,UiInk.TEXT,15,max_text),Vec2(start+pic_space,p.y+23),15,muted,UiInk.TEXT);
		if(key!="")UiInk.lettering(Me,key,Vec2(size.x-15,0.5*size.y),14,(!T(disabled)?UiInk.GOLD:muted),UiInk.BOLD,2);
		if(T(has_focus())&&!T(sense))UiInk.plate(Me,box.grow(-2.0),Color.TRANSPARENT,UiInk.alpha(UiInk.AQUA,0.71),6,1.25);
		return default;
	}
}
}
