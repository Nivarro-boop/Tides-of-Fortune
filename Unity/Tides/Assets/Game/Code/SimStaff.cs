#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Werfthafen in Sonnenkai und seine Mitarbeiter: Gewerke, Preise, Plätze und wer gerade wo arbeitet. Alles reine Rechnung, Server und Spieler kommen auf dasselbe.</summary>
public sealed class SimStaff : RefCounted
{
	// Gewerke. Die ersten fünf liefern Ware ins Depot, die Schiffbauer bauen den Neubau weiter.
	public static readonly Var TRADES=A("Holzfäller","Erzgräber","Seiler","Segelmacher","Pulvermacher","Schiffbauer");
	public static readonly Var TITLES=A(A("Holzfällerin","Holzfäller"),A("Erzgräberin","Erzgräber"),A("Seilerin","Seiler"),A("Segelmacherin","Segelmacher"),A("Pulvermacherin","Pulvermacher"),A("Schiffbauerin","Schiffbauer"));
	public static readonly Var JOBS=A(SimFolk.WOODCUTTER,SimFolk.MINER,SimFolk.GATHERER,SimFolk.NETS,SimFolk.SMITH,SimFolk.CARPENTER);
	public static readonly Var ACTS=A(SimFolk.CHOP,SimFolk.CHOP,SimFolk.TEND,SimFolk.TEND,SimFolk.TEND,SimFolk.CHOP);
	public const int KINDS=6,BUILDER=5;
	// Ware je Gewerk, Sekunden je Stück und Kopf, Lohn je Stück, Handgeld beim Anheuern.
	public static readonly int[] GOOD={9,1,2,6,16,-1};
	public static readonly double[] TIME={60,75,60,140,140,15};
	public static readonly int[] WAGE={8,6,4,16,16,4};
	public static readonly int[] FEE={60,70,50,110,120,90};
	// Höchstens so viele je Gewerk, Plätze und Lagerraum je Stufe, Tempo je weiterer Stufe.
	public const int MOST=3,SLOTS=4,STORE=20,GRADES=3;
	public const double HASTE=0.25;
	// Unter diesen Betrag drückt kein Lohn die Kasse.
	public const int RESERVE=50;
	// Ausbau je Stufe: Gold und Planken.
	public static readonly int[,] COST={{120,6},{380,14},{900,24}};
	public static readonly Var PARTS=A("Werfthalle und Tor","Ladekran","Helgen mit Gerüst");

	// Lageplan: k Meter vom Ufer Richtung Meer (negativ = landeinwärts), s Meter quer zum Werftsteg.
	public static readonly double[,] BENCH={{-9.5,-6.0},{-19.9,-6.5},{-14.0,-10.0},{-15.5,-5.8},{-4.5,-12.5},{-5.6,4.9}};
	public static readonly double[] HALL={-17.0,10.6},CRANE={-3.5,-5.6},SLIP={-4.0,9.6},GATE={-21.9,0.0},DESK={-9.3,4.3},FRONT={-9.3,2.9};
	// Plätze der Arbeiter an ihrer Werkbank, längs und quer. Die ersten drei gehören dem eigenen Trupp, die übrigen Mitspielern.
	static readonly double[][] STAND={
		new[]{0.0,1.9,-1.15,1.75,1.15,1.75,-1.8,1.1,1.8,1.1,-0.6,2.5},
		new[]{0.0,1.15,-1.05,0.95,1.05,1.0,-0.5,1.75,0.55,1.8,1.6,1.4},
		new[]{-1.5,0.95,0.8,0.95,2.9,0.95,-2.7,0.95,-0.35,0.95,1.9,0.95},
		new[]{-0.8,1.15,0.1,1.2,1.0,1.15,-1.6,0.6,1.9,1.15,-1.8,1.5},
		new[]{-0.6,1.0,0.6,1.15,-1.4,1.35,1.5,1.5,-0.1,1.85,1.0,2.0},
		new[]{0.0,-1.0,-0.9,-0.95,0.9,-0.95,-1.6,-0.4,1.6,-0.4,0.45,-1.5}};
	static readonly Var LIFE=A(
		A("Seit ich denken kann, stehe ich an der Säge. Gutes Holz erkennt man am Klang.","Eiche für den Kiel, Kiefer für den Mast. Wer das verwechselt, geht baden."),
		A("Früher bin ich in Stollen gekrochen. Hier habe ich Seeluft und einen Chef, der zahlt.","Im Erz steckt der halbe Rumpf: Nägel, Bolzen, Beschläge."),
		A("Drei Litzen, ein Drall, und alles gut gespannt. So wird ein Tau daraus.","An meinen Seilen hing schon mancher Kapitän. Keins ist gerissen."),
		A("Ein Segel ist wie ein Hemd. Sitzt es schlecht, friert der ganze Kahn.","Zehn Stiche je Handbreit, sonst holt es der erste Sturm."),
		A("Bleib mit der Laterne da drüben, ja? Hier steht genug, um uns alle zu lüften.","Ruhige Hände und keine Eile. Darum habe ich noch alle Finger."),
		A("Ich habe mehr Kiele gelegt als Eier gegessen. Und ich esse gern Eier.","Ein Schiff baut man von unten nach oben. Bei Ausreden ist es umgekehrt."));
	static readonly Var HELLO=A("Ahoi, Chef! Alles im Griff.","Chef! Schau dich ruhig um.","Moin, Chef. Pass auf, wo du hintrittst.","Da ist ja der Chef. Was gibt es?");
	static readonly double[] HOLD={26,30,34,38,34,22};

	public static SimStaff New()=>new SimStaff();

	static double Num(Var x)=>tofloat(x).R;
	static int Whole(Var x)=>(int)toint(x).I;
	static string Text(Var x)=>str(x).ToString();

	// Fehlende Felder alter Spielstände ergänzen.
	public static void adopt(Var d)
	{
		if(!T(d.has("wharf")))d["wharf"]=0;
		if(!T(d.has("staff")))d["staff"]=A();
		if(!T(d.has("depot")))d["depot"]=A();
		if(!T(d.has("shift")))d["shift"]=A();
		while(d["staff"].size()<KINDS)d["staff"].append(0);
		while(d["depot"].size()<KINDS-1)d["depot"].append(0);
		while(d["shift"].size()<KINDS)d["shift"].append(0.0);
	}

	public static int level(Var d)=>System.Math.Clamp(Whole(d.get("wharf",0)),0,GRADES);

	public static int count(Var d,int trade)
	{
		Var s=d.get("staff",A());
		return trade<Whole(s.size())?System.Math.Clamp(Whole(s[trade]),0,MOST):0;
	}

	public static int crew(Var d)
	{
		int sum=0;
		for(int t=0;t<KINDS;t++)sum+=count(d,t);
		return sum;
	}

	public static int places(Var d)=>SLOTS*level(d);
	public static int room(Var d)=>STORE*level(d);

	public static int stored(Var d,int trade)
	{
		Var s=d.get("depot",A());
		return trade<Whole(s.size())?Whole(s[trade]):0;
	}

	public static int trade_of(int good)=>System.Array.IndexOf(GOOD,good);

	// Sekunden, bis das Gewerk mit allen Köpfen ein Stück fertig hat.
	public static double pace(Var d,int trade)=>TIME[trade]/(System.Math.Max(1,count(d,trade))*(1.0+HASTE*(System.Math.Max(1,level(d))-1)));

	// Ware, die ein Schiffbauer als Nächstes verbaut, sonst -1.
	public static int next_good(Var d)
	{
		foreach(Var item in Iter(SimBook.order_missing(d))){
			int t=trade_of(Whole(item));
			if(t>=0&&stored(d,t)>0)return Whole(item);
		}
		return -1;
	}

	// Warum ein Gewerk gerade ruht. Leer, solange gearbeitet wird.
	public static string halt(Var d,int trade)
	{
		if(trade==BUILDER){
			if(T(d.get("order",D()).is_empty()))return "Kein Neubau";
			if(next_good(d)<0)return "Material fehlt";
		}
		else if(stored(d,trade)>=room(d))return "Depot voll";
		if(Num(d.gold)-WAGE[trade]<RESERVE)return "Gold fehlt";
		return "";
	}

	// Welche Stufe des Werfthafens in Sonnenkai steht: die höchste aller anwesenden Spieler.
	public static int shown(Var profile,Var folk)
	{
		int best=level(profile);
		foreach(Var q in Iter(folk.values()))best=System.Math.Max(best,level(q));
		return best;
	}

	// ---------------------------------------------------------------- Lageplan
	public static Var at(Var a,double k,double s)
	{
		Var d=SimChart.yard_axis();
		return a.p+d*(a.r+k)+d.orthogonal()*s;
	}

	public static Var desk(Var a)=>at(a,FRONT[0],FRONT[1]);

	// Bäume und Fundstücke bleiben vom Gelände weg, Bauten und Werkbänke sind fest.
	public static void fence(SimChart world,Var a,Var reserved)
	{
		foreach(var z in new[]{(-20.0,10.0,4.6),(-14.0,10.0,4.6),(-8.0,9.6,4.4),(-3.0,9.6,4.4),(1.5,9.6,3.8),(-3.5,-5.6,3.4),(-19.9,-6.0,3.4),(-15.0,-6.0,3.2),(-9.5,-6.0,3.2),
			(-16.5,-10.2,2.8),(-12.5,-10.2,2.8),(-4.5,-12.0,3.0),(-20.0,4.6,2.8),(-15.5,4.6,2.8),(-11.0,4.4,2.8),(-6.0,4.4,2.8),(-6.6,-8.8,2.2),(-21.9,0.0,3.2),(-21.0,0.0,2.8),(-17.0,0.0,2.8),(-13.0,0.0,2.8)})
			reserved.append(A(at(a,z.Item1,z.Item2),z.Item3));
		void wall(double k,double s,double r)=>world._obstacle(at(a,k,s),r);
		for(int i=0;i<4;i++)for(int j=0;j<3;j++)wall(HALL[0]-3.3+2.2*i,HALL[1]-1.7+1.7*j,1.25);
		for(int i=0;i<5;i++){
			wall(SLIP[0]-4.6+2.1*i,SLIP[1]-1.7,1.55);
			wall(SLIP[0]-4.6+2.1*i,SLIP[1]+1.7,1.55);
		}
		wall(CRANE[0],CRANE[1],1.72);
		foreach(double s in new[]{-2.6,2.6})wall(GATE[0],s,0.42);
		// Säge, Erzhaufen, Reeperbahn, Segeltisch, Pulverhütte, Bock der Schiffbauer, Tisch mit Plänen, Stapelplatz.
		foreach(double x in new[]{-1.1,0.0,1.1})wall(BENCH[0,0]+x,BENCH[0,1]-0.35,0.72);
		foreach(double x in new[]{-0.6,0.6})wall(BENCH[1,0]+x,BENCH[1,1]-0.35,0.8);
		for(int i=0;i<7;i++)wall(BENCH[2,0]-3.9+1.3*i,BENCH[2,1]-0.1,0.55);
		foreach(double x in new[]{-0.9,0.0,0.9})wall(BENCH[3,0]+x,BENCH[3,1]-0.1,0.68);
		foreach(double x in new[]{-0.6,0.5})wall(BENCH[4,0]+x,BENCH[4,1]-0.1,0.7);
		foreach(double x in new[]{-0.7,0.0,0.7})wall(BENCH[5,0]+x,BENCH[5,1],0.42);
		foreach(double x in new[]{-0.4,0.4})wall(DESK[0]+x,DESK[1],0.45);
		for(int i=0;i<KINDS-1;i++)foreach(double x in new[]{-0.4,0.4})wall(stack(i)+x,5.75,0.72);
	}

	// Stapel eines Gewerks vor der Halle: Mitte längs des Stegs.
	public static double stack(int trade)=>-20.4+1.85*trade;

	// Stapel im Depot, null bis vier Lagen.
	public static int heap(Var d,int trade)
	{
		int n=stored(d,trade);
		return n<=0?0:n<8?1:n<21?2:n<41?3:4;
	}

	// ---------------------------------------------------------------- Mitarbeiter
	static Var person(Var a,string owner,int trade,int place,int number)
	{
		int seed=(int)posmod(hash(owner),1000).I;
		int i=trade*MOST+place;
		bool female=(seed+i*7+i/3)%2==0;
		Var list=female?SimFolk.WOMEN:SimFolk.MEN;
		Var looks=female?SimFolk.LOOKS_W:SimFolk.LOOKS_M;
		int job=Whole(JOBS[trade]);
		Var look=looks[(seed+i*3)%Whole(looks.size())].duplicate();
		look[2]=SimFolk.HAT_FOR[job];
		look.append(female?1:0);
		return D("i",number,"name",list[(seed+i*5)%Whole(list.size())],"female",female,"job",job,"title",TITLES[trade][female?0:1],"look",look,"size",0.95+0.03*((seed+i)%4),"mood",(seed+i)%4,"day",A(),"trade",trade,"life",LIFE[trade]);
	}

	static Var route(Var a,params double[] p)
	{
		var @out=A();
		for(int i=0;i<p.Length;i+=2)@out.append(at(a,p[i],p[i+1]));
		return Pack2(@out);
	}

	// Arbeitsweg: vom Stapel zur Werkbank. late: Er holt am Stapel, statt dort abzuliefern.
	static Var haul(Var a,Var d,int trade,int place,Var order,string rest)
	{
		double drop=stack(trade)+(place%3-1)*0.45,x,s,face=1;
		if(trade==BUILDER&&!T(order.is_empty())&&Whole(order.port)==0){
			// Am Werftsteg neben dem Rumpf.
			double side=Whole(order.slot)==0?-1:1,half=Num(SimBook.LENGTH[order.hull_]);
			x=4.5+half*0.78+(place%3-1)*half*0.36;
			s=side*0.95;
			double fetch=stack(place%(KINDS-1))+0.2;
			return D("path",route(a,fetch,4.45,fetch,2.2,-3.0,side*0.5,x,side*0.5,x,s),"yaw",SimBook.heading(SimChart.yard_axis().orthogonal()*side),"late",true,"rest",rest);
		}
		double[] spot=STAND[trade];
		x=BENCH[trade,0]+spot[place*2];
		s=BENCH[trade,1]+spot[place*2+1];
		Var path;
		if(trade==BUILDER){
			// Holt Planken vom ersten Stapel und bleibt am Bock.
			path=route(a,stack(4)+0.6,4.45,stack(4)+0.6,2.4,x,2.4,x,s);
			face=1;
		}
		else{
			face=-1;
			if(trade==2)path=route(a,drop,4.45,drop,2.4,-12.35,-2.6,-12.35,-8.5,x,s);
			else if(trade==4)path=route(a,drop,4.45,drop,2.4,-6.55,-2.6,-6.55,-10.6,x,s);
			else path=route(a,drop,4.45,drop,2.4,x,-2.9,x,s);
		}
		return D("path",path,"yaw",SimBook.heading(SimChart.yard_axis().orthogonal()*face),"late",trade==BUILDER,"rest",rest);
	}

	static Var worker(Var a,Var d,string owner,int trade,int place,int number,Var order,string rest)
	{
		Var one=person(a,owner,trade,place%MOST,number);
		Var h=haul(a,d,trade,place,order,rest);
		h.reach=SimFolk._length(h.path);
		h.hold_=HOLD[trade]+3.0*(place%3);
		h.act=ACTS[trade];
		h.beat=place*17.0+trade*9.0;
		h.drop=SimBook.heading(SimChart.yard_axis().orthogonal());
		one["haul"]=h;
		return one;
	}

	// Eigene Leute eines Spielers: ansprechbar unter 300 + Gewerk * 4 + Platz.
	public static Var own(Var a,Var d)
	{
		Var @out=A();
		if(level(d)<=0)return @out;
		for(int t=0;t<KINDS;t++){
			int n=count(d,t);
			if(n<=0)continue;
			string rest=halt(d,t);
			for(int j=0;j<n;j++)@out.append(worker(a,d,Text(d.name_),t,j,(int)SimFolk.STAFF+t*4+j,d.get("order",D()),rest));
		}
		return @out;
	}

	public static Var find(Var a,Var d,Var i)
	{
		int number=Whole(i)-(int)SimFolk.STAFF;
		int t=number/4,j=number%4;
		if(number<0||t>=KINDS||j>=count(d,t)||level(d)<=0)return D();
		return worker(a,d,Text(d.name_),t,j,Whole(i),d.get("order",D()),halt(d,t));
	}

	// Alle sichtbaren Leute auf dem Gelände: die eigenen, dann je Gewerk bis zu drei von Mitspielern.
	public static Var all(Var a,Var d,Var folk,Var who)
	{
		Var @out=own(a,d);
		var used=new int[KINDS];
		foreach(Var id in Iter(folk)){
			if(T(id==who))continue;
			Var q=folk[id];
			if(level(q)<=0)continue;
			// Öffentlich ist der Neubau eine Liste: Klasse, Hafen, Liegeplatz, Phase.
			Var o=q.get("order",A());
			Var order=T(o.is_empty())?D():D("hull",o[0],"port",o[1],"slot",o[2]);
			for(int t=0;t<KINDS;t++){
				int n=count(q,t);
				bool berth=t==BUILDER&&!T(order.is_empty())&&Whole(order.port)==0;
				for(int j=0;j<n;j++){
					if(!berth&&used[t]>=MOST)break;
					int place=berth?j:MOST+used[t]++;
					@out.append(worker(a,q,Text(q.name_),t,place,1000+Whole(id)%1000000*32+t*4+j,order,""));
				}
			}
		}
		return @out;
	}

	// Ort und Tätigkeit wie SimFolk.where: [Ort, Blickrichtung, Tätigkeit, im Haus, trägt etwas].
	public static Var where(Var person,Var age)
	{
		Var h=person["haul"];
		Var end=h.path[-1];
		if(h["rest"]!="")return A(end,h.yaw,SimFolk.IDLE,false,false);
		Var turn=SimFolk._shift(fposmod(age+h.beat,1.0e6),h.reach,h.hold_);
		if(turn[1]==0)return A(end,h.yaw,h.act,false,false);
		Var spot=SimFolk._along(h.path,turn[0]);
		if(turn[1]==1)return A(spot[0],SimBook.heading(-spot[1]),SimFolk.WALK,false,!T(h["late"]));
		if(turn[1]==2)return A(spot[0],h.drop,SimFolk.TEND,false,false);
		return A(spot[0],SimBook.heading(spot[1]),SimFolk.WALK,false,h["late"]);
	}

	// Nächster eigener Mitarbeiter: [Nummer, Abstand] oder leer.
	public static Var nearest(Var a,Var d,Var p,Var age,Var reach)
	{
		Var best=A();
		if(level(d)<=0||a.id!=0||p.distance_squared_to(at(a,-8.0,0.0))>3600.0)return best;
		foreach(Var one in Iter(own(a,d))){
			Var gap=where(one,age)[0].distance_to(p);
			if(gap<reach){
				reach=gap;
				best=A(one.i,gap);
			}
		}
		return best;
	}

	// ---------------------------------------------------------------- Texte
	public static string status(Var d,int trade)
	{
		int n=count(d,trade);
		if(n<=0)return "Niemand angeheuert";
		string stop=halt(d,trade);
		if(stop!="")return "Pause · "+stop;
		return (trade==BUILDER?"Baut alle ":"1 Stück alle ")+Whole(ceili(pace(d,trade)))+" s"+(trade==BUILDER?" ein Teil ein":"");
	}

	public static Var greeting(Var person,Var d)
	{
		string stop=halt(d,Whole(person["trade"]));
		if(stop=="Gold fehlt")return "Chef, die Kasse ist leer. Ohne Lohn ruht die Arbeit.";
		if(stop=="Depot voll")return "Chef, das Depot ist voll. Hol etwas ab, dann geht es weiter.";
		return HELLO[posmod(person.i+person.mood,4)];
	}

	// Was ein Mitarbeiter über seine Arbeit erzählt.
	public static string report(Var d,int trade)
	{
		string stop=halt(d,trade);
		if(trade==BUILDER){
			Var o=d.get("order",D());
			if(T(o.is_empty()))return "Gerade liegt kein Neubau auf der Helling. Bestell in der Werft ein Schiff, dann legen wir los.";
			string stage=Text(SimBook.YARD[o.stage]);
			if(stop=="Gold fehlt")return "Ohne Lohn ruht der Hammer. Unter "+RESERVE+" Gold greifen wir deine Kasse nicht an.";
			if(stop!=""){
				var need=A();
				foreach(Var item in Iter(SimBook.order_missing(d)))need.append(Text(SimBook.order_missing(d)[item])+" "+Text(SimBook.GOODS[item]));
				return "Für "+Text(SimBook.hull_name(o.hull_,"deine","deinen"))+" fehlen im Depot noch "+Text(((Var)" und ").join(need))+".";
			}
			return Text(SimBook.hull_name(o.hull_,"Deine","Dein"))+" wächst. Wir sind bei „"+stage+"“ und schaffen alle "+Whole(ceili(pace(d,trade)))+" Sekunden ein Teil.";
		}
		string good=Text(SimBook.GOODS[GOOD[trade]]);
		if(stop=="Depot voll")return "Das Depot ist voll mit "+good+". Hol etwas ab, dann geht es weiter.";
		if(stop!="")return "Ohne Lohn ruht die Arbeit. Unter "+RESERVE+" Gold greifen wir deine Kasse nicht an.";
		return "Läuft gut. Im Depot liegen "+stored(d,trade)+" von "+room(d)+" "+good+". Das nächste Stück ist bald fertig.";
	}
}
}
