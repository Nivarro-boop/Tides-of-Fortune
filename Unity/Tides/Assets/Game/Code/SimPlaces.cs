#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Besondere Orte im Inneren der größeren Inseln: wo sie stehen und was man dort tun kann.</summary>
public static class SimPlaces
{
	public const int TOWER=0,SPRING=1,STONES=2,HULK=3,GROVE=4,GRAVE=5,HUT=6,KINDS=7;
	public static readonly string[] NAMES={"Aussichtsturm","Klare Quelle","Steinkreis","Gestrandetes Schiff","Obsthain","Kapitänsgrab","Verlassene Hütte"};
	static readonly string[] DEEDS={"Aussichtsturm besteigen","Aus der Quelle trinken","Steinkreis berühren","Gestrandetes Schiff durchsuchen","Früchte pflücken","Kapitänsgrab ausheben","Verlassene Hütte durchsuchen"};
	// Freier Platz ringsum und fester Kern, durch den man nicht läuft.
	static readonly double[] ROOM={4.2,4.0,5.6,6.4,6.0,3.4,4.6},KEEP={3.6,3.5,4.9,5.4,6.4,2.9,3.9},CORE={1.9,2.0,0,2.1,0,1.1,2.7};
	// So nah muss man an den Kern heran, um den Ort zu benutzen, und so uneben darf der Boden höchstens sein.
	static readonly double[] REACH={2.0,2.0,4.4,2.0,5.4,2.0,2.0},SLOPE={1.2,1.1,1.5,2.2,1.7,1.4,1.3};
	const double PAUSE=900;

	/// <summary>Wie viele Orte auf eine Insel passen.</summary>
	public static int Count(double r)=>Math.Max(0,Math.Min(6,(int)((r-38)/22)));

	/// <summary>Wählt die Plätze. Das Ergebnis hängt nur von der Karte ab und ist auf jedem Rechner gleich.</summary>
	public static void Lay(SimChart world,Var a,Var reserved)
	{
		a.places=A();
		if(a.kind==0)return;
		double r=a.r.R,phase=a.phase.R;
		int wanted=Count(r),first=(int)posmod(a.id*3+world.world_seed,KINDS).I;
		for(int n=0;n<wanted;n++){
			int kind=(first+n*3)%KINDS;
			for(int j=0;j<150;j++){
				double share=(j*0.61803+n*0.29)%1.0;
				var at=a.p+Vector2.RIGHT.rotated(phase+1.3+n*1.1+j*2.39996)*r*(kind==HULK?0.72+0.3*share:0.24+0.6*share);
				double level=SimChart.land(a,at).R;
				if(kind==HULK?level<0.25||level>1.15:level<1.25||level>9)continue;
				if(at.distance_to(a.plaza)<17+ROOM[kind]||at.distance_to(a.wreck)<12)continue;
				if(T(world._blocked(a,at,reserved,KEEP[kind]))||world.resolve(at,ROOM[kind]*0.55)!=at)continue;
				double low=99,high=-99;
				for(int k=0;k<6;k++){
					double y=SimChart.land(a,at+Vector2.RIGHT.rotated(k*Math.PI/3)*ROOM[kind]*0.6).R;
					low=Math.Min(low,y);high=Math.Max(high,y);
				}
				if(high-low>SLOPE[kind]||low<(kind==HULK?-0.6:0.8))continue;
				var away=at-a.p;
				a.places.append(A(kind,at,atan2(away.x,away.y)));
				reserved.append(A(at,KEEP[kind]));
				if(CORE[kind]>0)world._obstacle(at,CORE[kind]);
				if(kind==STONES)for(int k=0;k<8;k++)world._obstacle(at+Vector2.RIGHT.rotated(k*Math.PI/4)*3.6,0.55);
				if(kind==GROVE)for(int k=0;k<6;k++)world._obstacle(Tree(at,k),0.3);
				break;
			}
		}
	}

	public static Var Tree(Var at,int k)=>at+Vector2.RIGHT.rotated(k*Math.PI/3+0.4)*(k%2==0?3.4:4.6);

	static long Code(Var a,int k)=>-(a.id.I*10+k+1);

	/// <summary>Nummer des Orts in Reichweite oder −1.</summary>
	public static int Near(Var u,Var a)
	{
		if(!T(a.has("places")))return -1;
		int found=-1;double best=9;
		for(int k=0;k<a.places.size();k++){
			int kind=(int)a.places[k][0].I;
			double gap=u.p.distance_to(a.places[k][1]).R-CORE[kind];
			if(gap<REACH[kind]&&gap<best){best=gap;found=k;}
		}
		return found;
	}

	public static Var Focus(SimVoyage sea,Var u,Var a)
	{
		int k=Near(u,a);
		if(k<0||T(sea.practice)||T(u.wet))return A();
		int kind=(int)a.places[k][0].I;
		// Turm und Quelle sind immer offen. Alles andere muss erst nachwachsen oder neu angespült werden.
		if(kind!=TOWER&&kind!=SPRING&&u.d.looted.get(Code(a,k),-1.0)>sea.age)return A();
		return A("place",DEEDS[kind],k);
	}

	/// <summary>War dieser Spieler schon hier?</summary>
	public static bool Known(Var d,Var a,int k)=>T(d.has("sights"))&&T(In(Code(a,k),d["sights"]));

	public static int Seen(Var d)=>T(d.has("sights"))?(int)d["sights"].size().I:0;

	public static void Use(SimSea sea,Var u,Var a,int k)
	{
		if(u.deck!=0||k!=Near(u,a))return;
		int kind=(int)a.places[k][0].I;
		long code=Code(a,k);
		if(kind!=TOWER&&kind!=SPRING&&u.d.looted.get(code,-1.0)>sea.age)return;
		var d=u.d;
		var looted=d.looted;looted[code]=sea.age+PAUSE;
		if(!T(d.has("sights")))d["sights"]=A();
		if(!In(code,d["sights"])){
			d["sights"].append(code);
			int seen=Seen(d);
			sea.reward(u,30+15*a.risk,35,"Neuer Ort · "+NAMES[kind]+" · "+seen+" gefunden");
			if(seen==10||seen==25||seen==50||seen==100)sea.reward(u,seen*20,seen*6,seen+" Orte entdeckt!");
		}
		sea.mark(u);
		if(kind==TOWER){
			int fresh=0;
			foreach(Var b in Iter(sea.world.islands)){
				if(In(b.id,d.found)||b.p.distance_to(a.p)>1500)continue;
				d.found.append(b.id);
				fresh++;
			}
			// Der nächste ungeöffnete Schatz der Insel kommt auf die Karte.
			Var chest=Nil;double best=9999;
			for(int i=0;i<a.nodes_.size();i++){
				var n=a.nodes_[i];
				if(n[0]!=6||d.looted.get(a.id*100+i,-1.0)>sea.age)continue;
				double gap=u.p.distance_to(n[1]).R;
				if(gap<best){best=gap;chest=n[1];}
			}
			sea.note(u.id,fresh>0?SimBook.plural(fresh,"Insel","Inseln")+" in der Ferne entdeckt · M öffnet die Karte":"Weite Sicht. Alle Inseln ringsum kennst du schon.","award");
			if(chest!=Nil)sea.note(u.id,chest.x.Str.Replace(',','.')+"|"+chest.y.Str.Replace(',','.')+"|Truhe auf "+a.name_.Str,"spot");
		}
		else if(kind==SPRING){
			u.life=SimBook.vitality(d);
			u.stamina=100.0;
			sea.effect("heal",u.p,u.y);
			sea.note(u.id,"Frisches Wasser · Gesundheit und Ausdauer sind voll");
		}
		else if(kind==STONES){
			sea.put(u,19,1);
			sea.reward(u,0,60+10*a.risk,"Die Steine summen · Kompassfragment");
			sea.effect("level",u.p,u.y);
		}
		else if(kind==HULK){
			sea.put(u,9,3);
			sea.put(u,2,2);
			sea.reward(u,40+15*a.risk,30,"Laderaum durchsucht · 3 Planken, 2 Fasern");
			sea.effect("wood",a.places[k][1],u.y);
		}
		else if(kind==GROVE){
			sea.put(u,3,4);
			sea.put(u,8,1);
			sea.reward(u,0,15,"Früchte gepflückt · 4 Kokosnüsse, 1 Proviant");
			sea.effect("gather",a.places[k][1],u.y);
		}
		else if(kind==GRAVE){
			sea.put(u,4,1);
			sea.reward(u,90+30*a.risk,55,"Grabbeigaben eines alten Kapitäns · 1 Perle");
			sea.effect("treasure",a.places[k][1],u.y);
		}
		else{
			sea.put(u,8,2);
			sea.put(u,16,1);
			sea.reward(u,25+10*a.risk,25,"Vorräte gefunden · 2 Proviant, 1 Pulverfass");
			sea.effect("gather",a.places[k][1],u.y);
		}
	}
}
}
