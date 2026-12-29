#pragma warning disable
using System;
using System.Collections.Generic;
using System.Reflection;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Behobene Fehler, die nicht wiederkommen sollen: Zahlen und Namen im Text, halbe Emojis, Tastennamen, Bordbuch, Hilferuf am Boden, ruhige Gegnerschiffe, kaputte Nachrichten.</summary>
public sealed class TestMending : SceneTree
{
	public const double DT=1.0/60.0;
	const BindingFlags INSIDE=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
	public Var fails=0;

	public static TestMending New(){var o=new TestMending();o._init();return o;}

	void Check(bool ok,string what,string detail="")
	{
		print((ok?"OK   ":"FAIL ")+what+(ok||detail==""?"":"  "+detail));
		if(!ok)fails+=1;
	}
	void Same(Var got,string want,string what)=>Check(got.Str==want,what,"„"+got.Str+"“ statt „"+want+"“");

	public Var _init()
	{
		int faults=(int)G.Faults;
		Words();
		Halves();
		Keys();
		Story();
		Helpless();
		Ships();
		Damaged();
		Check(G.Faults==faults,"Keine Skriptfehler",(G.Faults-faults)+" neue");
		print("MENDING ",fails==0?"PASS":"FAIL",", errors=",fails);
		quit(fails);
		return default;
	}

	void Words()
	{
		Same(SimBook.figures("%.1f km",1.25),"1,2 km","Komma statt Punkt");
		Same(SimBook.figures("%d. Rang · %.2f",A(3,0.5)),"3. Rang · 0,50","Punkte hinter Ordnungszahlen bleiben");
		Same(SimBook.format_distance(1500),"1,5 km","Entfernung in Kilometern");
		Same(SimBook.format_distance(420.4),"420 m","Entfernung in Metern");
		Same(SimBook.plural(1,"Karte","Karten"),"1 Karte","Einzahl");
		Same(SimBook.plural(0,"Karte","Karten"),"0 Karten","Keine ist Mehrzahl");
		Same(SimBook.plural(3,"Karte","Karten"),"3 Karten","Mehrzahl");
		Same(SimBook.hull_name(2,"Deine","Dein"),"Dein "+SimBook.HULLS[2].Str,"Der Schoner ist männlich");
		Same(SimBook.hull_name(3,"Deine","Dein"),"Deine "+SimBook.HULLS[3].Str,"Andere Schiffe sind weiblich");
		Same(SimBook.whose("Mara"),"Maras","Besitzform");
		Same(SimBook.whose("Klaus"),"Klaus’","Besitzform nach s");
		Same(SimBook.whose("Max"),"Max’","Besitzform nach x");
		Same(SimBook.whose(""),"s","Leerer Name stört nicht");
	}

	void Halves()
	{
		string boat="\u26F5",smile="\U0001F600",half="\uD83D";
		Same(SimBook.clean_text("Ahoi "+smile+"Maat"+half),"Ahoi Maat","Chat ohne kleine Bilder und halbe Zeichen");
		Same(SimBook.clean_text("Grüße, Süßer – ß"),"Grüße, Süßer – ß","Umlaute bleiben");
		UiInk.fonts();
		foreach(string s in new[]{smile,half,"a"+half,half+"a","\uDE00",boat}){
			double wide=UiInk.title_font.get_string_size(s,0,-1,20).x.R;
			Check(wide>=0&&!double.IsNaN(wide)&&wide<200,"Breite von "+s.Length+" Zeichen ist messbar",wide.ToString());
			s.GetHashCode();
			((Var)s).hash();
		}
		var line=new LineEdit();
		var put=typeof(LineEdit).GetMethod("Put",INSIDE);
		void Type(string s)=>put.Invoke(line,new object[]{s});
		Type("Ahoi");Type(smile);Type(half);Type(" Käpt’n"+smile+"!");
		Same(line.text,"Ahoi Käpt’n!","Eingabefeld nimmt keine kleinen Bilder");
		line.select_all();Type(smile);
		Same(line.text,"Ahoi Käpt’n!","Ein kleines Bild löscht die Auswahl nicht");
		line.free();
	}

	void Keys()
	{
		var names=new HashSet<string>();
		var empty=new List<string>();
		foreach(long k in new long[]{K.KEY_SPACE,K.KEY_SHIFT,K.KEY_CTRL,K.KEY_ALT,K.KEY_COMMA,K.KEY_PERIOD,K.KEY_ENTER,K.KEY_KP_ENTER,K.KEY_LEFT,K.KEY_RIGHT,K.KEY_UP,K.KEY_DOWN,K.KEY_W,K.KEY_A,K.KEY_1,4194438,4194447}){
			string n=UiHud.key_name(k).Str;
			if(n.Trim()==""||!names.Add(n))empty.Add(k+"="+n);
		}
		Check(empty.Count==0,"Jede Taste hat einen eigenen Namen",string.Join(", ",empty));
		Same(UiHud.key_name(4194440),"Num 2","Ziffernblock");
	}

	void Story()
	{
		Check(SimTale.Letters.Length==SimTale.STORY.size().I+1,"Zu jedem Kapitel gibt es einen Eintrag im Bordbuch und einen am Ende",SimTale.Letters.Length+" zu "+SimTale.STORY.size().Str);
		foreach(string s in SimTale.Letters)if(s.Trim().Length<20)Check(false,"Eintrag im Bordbuch ist gefüllt",s);
		// Corvins Tafel steht zwischen Ortsangabe (mit Mitspielern 343) und Menüleiste (750 von 810).
		UiInk.fonts();
		var fold=typeof(UiTale).GetMethod("fold",INSIDE);
		double Rows(string text,int size)=>((Var)fold.Invoke(null,new object[]{text,UiInk.TEXT,size,UiTale.WIDTH-44})).size().R;
		double most=0;string which="";
		for(int i=0;i<SimTale.STORY.size().I;i++){
			Var c=SimTale.STORY[i];
			double h=110+Rows(SimTale.Letters[i],15)*19+Rows(c.tell_.Str,17)*23+46+Rows(c["how"].Str,15)*20;
			if(h>most){most=h;which=c.title_.Str;}
		}
		Check(343+most<=750,"Corvins Tafel passt über die Menüleiste",which+" ist "+most+" hoch");
		print("Höchste Tafel: ",most," ",which);
	}

	Var Sea(int crew)
	{
		Var sea=(Var)SimSea.New(1877);
		sea.next_event=1e9;
		sea.next_weather=1e9;
		for(int i=1;i<=crew;i++){
			sea.join(i,"mending-"+i,"Maat "+i,A(1,1,2,0,1,1,0,2));
			sea.finish_build(i);
		}
		return sea;
	}

	void Helpless()
	{
		Var sea=Sea(2),u=sea.players[1],v=sea.players[2];
		sea.age+=30.0;
		sea.notices.clear();
		u.respawn=9.0;
		sea.command(1,"chat",0,0,"Hilfe am Nordstrand");
		Check(str(sea.notices.get(2,A())).Str.Contains("Hilfe am Nordstrand"),"Wer am Boden liegt, kann um Hilfe rufen",str(sea.notices).Str);
		int gold=(int)u.d.gold.I;
		sea.command(1,"block",2);
		Check(In(v.uid,u.d.blocked),"Wer am Boden liegt, kann blockieren");
		Var p=u.p;
		sea.command(1,"interact");
		Check(u.p==p&&u.d.gold==gold&&u.respawn>0,"Sonst geht am Boden nichts");
	}

	// Rundfahrten um Inseln: Gegnerschiffe drehen nie sprunghaft und laufen kaum auf.
	void Ships()
	{
		var r=new Random(4);
		Var s=Sea(1),u=s.players[1],d=u.d;
		d.hull_=3;d.build_=4;d.bought.append(3);d.hp=SimBook.max_hp(d);
		s.spawn_boat(u,0);
		int jumps=0,ground=0,looks=0;double minutes=0,most=0;
		var last=new Dictionary<long,double>();
		for(int k=0;k<26;k++){
			int id=r.Next(1,841);
			s.world.ensure(id);
			Var isle=s.world.islands[id];
			double at=r.NextDouble()*Math.PI*2,way=k%2==0?1:-1,ring=Math.Max(isle.r.R+24,T(isle.has("safe"))?isle.safe_.R+10:0)+r.Next(12);
			last.Clear();
			for(int t=0;t<20*60;t++){
				at+=way*4.2/ring/60;
				Var p=isle.p+Vec2(Math.Cos(at),Math.Sin(at))*ring,f=s.fleet[1];
				f.p=p;f.yaw=SimBook.heading(Vec2(-Math.Sin(at),Math.Cos(at))*way);f.anchor=false;f.line_=false;
				d.hp=SimBook.max_hp(d);u.life=SimBook.vitality(d);
				if(u.deck!=1)s.board(u,1,true);
				u.p=p;
				s.update(DT);
				s.notices.clear();s.pulses.clear();s.dirty.clear();
				foreach(Var n in Iter(s.mobs.values())){
					if(!In(n.kind,A(1,2,3,6))||n.life<=0||n.boarded!=0)continue;
					if(n.p.distance_to(p).R>130){last.Remove(n.id.I);continue;}
					if(last.TryGetValue(n.id.I,out double was)){
						double by=Math.Abs(Math.IEEERemainder(n.yaw.R-was,Math.PI*2));
						most=Math.Max(most,by);
						if(by>.35)jumps++;
						minutes+=DT/60;
						if(t%20==0){looks++;if(!T(s._ship_clear(n.p,n.yaw,n.hull_)))ground++;}
					}
					last[n.id.I]=n.yaw.R;
				}
			}
		}
		Check(minutes>1,"Genug Gegnerschiffe gesehen",minutes.ToString("0.0")+" Minuten");
		Check(jumps==0,"Gegnerschiffe drehen nie sprunghaft",jumps+" Sprünge, größter "+most.ToString("0.00"));
		Check(ground<=looks*.06,"Gegnerschiffe laufen kaum auf",ground+" von "+looks);
	}

	void Damaged()
	{
		var h=NetChannel.New();
		Var host=h;
		bool up=T(host.serve(D("port",28317,"slot","mending-host","max",4,"bind","127.0.0.1","listed",false,"seed",1877),true,"Wirt",A(1,1,2,0,1,1,0,2)));
		Check(up&&!T(host.sea.pvp),"Kampf gegen Mitspieler ist aus, solange ihn niemand einschaltet");
		host.close();
		var whole=typeof(NetChannel).GetMethod("Whole",INSIDE);
		bool Whole(Var v)=>(bool)whole.Invoke(null,new object[]{v});
		Check(Whole(A("profile",D()))&&Whole(A("effects",A()))&&Whole(A("welcome",1,2,"Welt",D(),D(),D())),"Richtige Nachrichten gelten");
		int bad=0;
		foreach(Var v in new Var[]{A(7),A(D()),A("welcome"),A("welcome",1,2,3,D(),D(),D()),A("welcome",1,2,"Welt",A(),D(),D()),A("profile"),A("profile",A()),A("meta",3),A("info","x"),A("messages",D()),A("effects",1)})if(Whole(v))bad++;
		Check(bad==0,"Unvollständige Nachrichten eines Servers werden übergangen",bad+" angenommen");
		var good=System.Text.Encoding.UTF8.GetBytes(new string('m',5000)+"Mara");
		var packed=Squeeze.Pack(good);
		Check(System.Text.Encoding.UTF8.GetString(Squeeze.Unpack(packed,good.Length)).EndsWith("Mara"),"Packen und Auspacken");
		foreach(int size in new[]{-1,int.MaxValue,int.MinValue})Check(Squeeze.Unpack(packed,size).Length==0,"Unmögliche Größe "+size+" ergibt nichts");
		var r=new Random(2);
		int thrown=0;
		for(int i=0;i<400;i++){
			var b=(byte[])packed.Clone();
			for(int k=0;k<1+i%5;k++)b[r.Next(b.Length)]=(byte)r.Next(256);
			if(i%3==0)Array.Resize(ref b,r.Next(b.Length));
			try{Squeeze.Unpack(b,good.Length);}catch(Exception e){thrown++;if(thrown==1)print(e.Message);}
		}
		Check(thrown==0,"Beschädigte Daten werfen keinen Fehler",thrown.ToString());
	}
}
}
