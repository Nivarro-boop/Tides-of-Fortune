#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class UiTalk : UiHome
{

	public UiTalk()
	{
	}
	public static new UiTalk New()=>new UiTalk();

	public Var converse(Var id,Var i)
	{
		id=toint(id);i=toint(i);
		if(!T(app.parley.begin(id,i)))return default;
		open("talk");
		return default;
	}

	public Var _tell(Var text)
	{
		if(text.strip_edges()=="")return default;
		temp.say_="";
		app.parley.tell(text);
		refresh();
		return default;
	}

	public Var _talk()
	{
		Var parley=app.parley;
		if(!T(parley.open())){
			close();
			return default;
		}
		Var person=parley.person_;
		Var a=parley.isle();
		Var d=net.d;
		box(0,428,1240,294,true);
		txt(person.name_,30,440,330,40,28,UiInk.GOLD,UiInk.title_font);
		Var help=toint(d.get("friends",D()).get(a.id,0));
		Var bond=(parley.i>=SimFolk.NEIGHBOR?((Var)""):(help==0?((Var)("   ·   Du bist hier noch fremd")):(help<3?((Var)("   ·   Geschätzter Gast")):((Var)("   ·   Freund der Insel")))));
		txt(person.title_+"   ·   "+a.name_+bond,30,478,800,26,15,UiInk.AQUA);
		btn(1176,440,42,42,"","cross",fn("close"),"icon",false,true,"","Gespräch beenden · Esc");
		cards.you=txt("",30,506,1180,26,16,UiInk.SUB,UiInk.TEXT);
		cards.said=paragraph("",30,532,1180,72,22,UiInk.CREAM);
		Var mic=app.options.mic;
		btn(30,612,232,46,(T(mic)?((Var)("Mikrofon ist an")):((Var)("Mikrofon einschalten"))),(T(mic)?((Var)"tick"):((Var)"cross")),parley.microphone_.bind(!T(mic)),(!T(mic)?((Var)"primary"):((Var)"base")),mic,true,"","Aufnahmen bleiben auf diesem PC");
		cards.meter=drawing(276,612,330,46,fn("_meter"));
		Var field=edit("say",620,613,462,temp.get("say",""),"Oder hier schreiben und Eingabe drücken",200);
		field.text_submitted.connect(fn("_tell"));
		btn(1092,612,126,46,"Sagen","right",Lam(_q8=>{_tell(temp.get("say",""));return default;}));
		Var ctx=parley._context();
		Var chips=A(A("Wer bist du?","Wer bist du?"),A("Was gibt es Neues?","Was gibt es Neues?"),A("Wo ist der Hafen?","Wo ist der nächste Hafen?"),A("Brauchst du Hilfe?","Brauchst du Hilfe?"),A("Tschüss","Tschüss!"));
		if(!T(ctx.wish_.is_empty())&&!T(ctx.done)&&In(ctx.last,A("wish","give"))){
			chips[3]=A(((Var)("%s geben · %d / %d"))%A(SimBook.GOODS[ctx.wish_.item_],mini(ctx.have,ctx.wish_.n),ctx.wish_.n),"Hier, ich gebe dir das.");
		}
		foreach(Var k in Iter(chips.size()))btn(30+k*238,668,228,40,chips[k][0],"",fn("_tell").bind(chips[k][1]),"base");
		talk_tick();
		return default;
	}

	// Laufende Anzeigen ohne Neuaufbau der Seite, damit das Textfeld den Fokus behält.
	public Var talk_tick()
	{
		Var parley=app.parley;
		if(!T(cards.has("said"))||!T(is_instance_valid(cards.said)))return default;
		{Var t1_=cards.you;t1_.text=(parley.you!=""?((Var)("Du: „%s“"))%parley.you:((Var)""));}
		{Var t2_=cards.said;t2_.text=(parley.said!=""?((Var)("„%s“"))%parley.said:(T(parley.thinking)?((Var)("…")):((Var)"")));}
		cards.meter.queue_redraw();
		return default;
	}

	public Var _meter(Var c)
	{
		Var parley=app.parley;
		Var voice=parley.voice;
		Var hearing=voice.state_==voice.HEARING;
		Var hue=(T(hearing)?UiInk.RED:(T(voice.active_)?UiInk.AQUA:UiInk.SUB));
		UiInk.plate(c,Box2(Vec2(1,1),c.size_-Vec2(2,2)),Col("061a22"),UiInk.alpha(hue,0.7),5);
		c.draw_circle(Vec2(20,23),6.0+(T(hearing)?3.0*absf(sin(age*5.0)):((Var)0.0)),hue);
		UiInk.lettering(c,UiInk.fit(parley.state_text(),UiInk.BOLD,15,280),Vec2(40,17),15,UiInk.CREAM,UiInk.BOLD);
		UiInk.bar(c,Box2(Vec2(40,33),Vec2(276,5)),(T(voice.active_)?voice.level_:((Var)0.0)),hue);
		return default;
	}
}
}
