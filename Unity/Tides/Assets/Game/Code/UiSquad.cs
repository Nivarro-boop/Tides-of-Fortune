#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Reiter „Erobert“ auf der Schiffsseite: gewonnene Schiffe, Kommandanten und Aufträge, dazu im Duell verlorene Schiffe.</summary>
public partial class UiShipyard
{
	public const int CONQUERED=5;
	bool swap;

	// Eroberte Schiffe, danach die verlorenen. focus zählt durch beide Listen.
	public Var _prizes(Var d)
	{
		Var all=A();
		foreach(Var r in Iter(d.get("squad",A())))all.append(r);
		foreach(Var r2 in Iter(d.get("stolen",A())))all.append(r2);
		return all;
	}

	Var _prize(Var d)
	{
		Var all=_prizes(d);
		return all.size()>0?all[clampi(focus,0,all.size()-1)]:D();
	}

	// Meldung nach dem Sieg: gleich das neue Schiff zeigen.
	public Var show_prize(Var id)
	{
		id=toint(id);
		int at=0;
		foreach(Var i in Iter(net.d["squad"].size()))if(net.d["squad"][i]["id"]==id)at=(int)i.I;
		return open("ship",CONQUERED,at);
	}

	void _conquests(Var d)
	{
		Var all=_prizes(d),fleet=d.get("squad",A());
		int own=(int)fleet.size().I,total=(int)all.size().I;
		cap("Eroberte Schiffe   ·   "+own+" von "+SimSquad.MOST,596,209,600);
		if(total==0){
			string[] head={"Schwächen","Entern","Duell gewinnen","Kommandant einsetzen"};
			string[] text={"Schieß ein feindliches Schiff unter 52 % Rumpf.","Geh längsseits und drück E. Besiege die Mannschaft.","Fordere den Kapitän. Q blockt seinen Hieb, dann schlag zu.","Er bringt dir die Hälfte jeder Beute oder segelt mit dir."};
			for(int k=0;k<4;k++){
				box(591,240+k*76,615,70);
				sym(A("cannon","ship","combat","crew")[k],608,262+k*76,28,UiInk.GOLD);
				txt((k+1)+"   "+head[k],654,246+k*76,530,28,18,UiInk.PALE);
				txt(text[k],654,274+k*76,540,28,15,UiInk.SUB,UiInk.TEXT);
			}
			paragraph("Wer das Duell gewinnt, bekommt beide Schiffe. Verlierst du, segelt der Gegner mit deinem davon, bis du es zurückholst.",596,556,610,60,16,UiInk.CREAM);
			return;
		}
		const int page=5;
		int chosen=System.Math.Clamp((int)focus.I,0,total-1);
		int first=System.Math.Clamp((int)sheet.I,0,(total-1)/page)*page;
		for(int k=0;k<page&&first+k<total;k++){
			int i=first+k;
			Var r=all[i];
			bool lost=i>=own;
			var c=btn(593,239+k*41,613,38,r["boat"]+"  ·  "+SimBook.HULLS[r["hull"]],lost?"lock":r["chief"]==""?"ship":"crew",Lam(_=>{swap=false;return choose(i);}),"row",i==chosen,true,lost?"Verloren":SimSquad.status(r));
			c.text_size=15;
			c.shade=lost?UiInk.RED:!SimSquad.fit(r)?UiInk.SUB:UiInk.AQUA;
		}
		if(total>page)steps(760,446,280,total,page);
		Var now=all[chosen];
		if(chosen>=own){_lost(d,now);return;}
		int id=(int)now["id"].I,task=(int)now["task"].I;
		bool led=now["chief"]!="";
		if(!led||swap){
			cap(led?"Neuen Kommandanten wählen":"Kommandant einsetzen",596,484,600);
			for(int k=0;k<3;k++){
				int pick=k;
				box(591+k*206,514,203,82);
				txt(SimSquad.SKILLS[k],599+k*206,551,187,20,14,UiInk.AQUA,UiInk.BOLD,1);
				txt(SimSquad.SKILL_TEXT[k],597+k*206,570,191,22,11,UiInk.SUB,UiInk.TEXT,1);
				var b=btn(597+k*206,519,191,31,SimSquad.candidate(now,k),"crew",Lam(_=>{swap=false;return command("squad",id,10+pick);}),led?"base":"primary");
				b.text_size=15;
			}
		}
		else{
			box(591,484,615,60);
			sym("crew",606,501,27,UiInk.GOLD);
			txt("Kommandant "+now["chief"]+"  ·  "+SimSquad.SKILLS[now["skill"]],648,488,400,27,16,UiInk.PALE);
			txt(now["trips"]>0?str(now["trips"])+" Fahrten  ·  "+str(now["gold"])+" Gold für dich":SimSquad.SKILL_TEXT[now["skill"]],648,514,400,24,14,UiInk.SUB,UiInk.TEXT);
			btn(1054,494,142,40,"Wechseln","trade",Lam(_=>{swap=true;return refresh();}));
			string[] what={"In den Hafen","Eigene Fahrten","Mit mir segeln"};
			int[] order={SimSquad.TRIPS,SimSquad.FLEET,SimSquad.HARBOUR};
			for(int k=0;k<3;k++){
				int mode=order[k];
				var b=btn(591+k*206,550,203,46,what[mode],A("anchor","gold","sail")[mode],fn("command").bind("squad",id,mode),task==mode?"primary":"base",task==mode,task==mode||mode==0||SimSquad.fit(now));
				b.text_size=16;
			}
		}
		if(!led&&!swap){
			var b1=btn(591,601,306,34,"Segelt mit dir","sail",fn("command").bind("squad",id,SimSquad.FLEET),"base",task==SimSquad.FLEET,SimSquad.fit(now));
			var b2=btn(900,601,306,34,"In den Hafen","anchor",fn("command").bind("squad",id,SimSquad.HARBOUR),"base",task==SimSquad.HARBOUR);
			b1.text_size=b2.text_size=15;
		}
		else txt(!SimSquad.fit(now)?"Die Mannschaft flickt den Rumpf. Danach ist das Schiff wieder bereit.":task==SimSquad.TRIPS?"Die Hälfte jeder Beute kommt von selbst zu dir. Ware liegt im Lager (I).":task==SimSquad.FLEET?"Fährt neben dir und feuert auf Gegner, die euch angreifen.":"Liegt sicher im Hafen und wird dort geflickt.",596,602,610,32,15,UiInk.CREAM,UiInk.TEXT);
		bool moored=T(net.info.moored_),known=In(now["hull"],d.bought);
		var take=btn(591,640,306,42,known?"Klasse schon in der Flotte":"Selbst übernehmen","tick",fn("confirm").bind("Die "+now["boat"]+" in deine eigene Flotte übernehmen? Der Kommandant geht von Bord.",fn("command").bind("squad",id,20)),"base",false,moored&&!known);
		var sell=btn(900,640,306,42,"Verkaufen  ·  "+SimSquad.value(now)+" Gold","gold",fn("confirm").bind("Die "+now["boat"].Str+" für "+SimSquad.value(now)+" Gold verkaufen?",fn("command").bind("squad",id,21)),"base",false,moored);
		take.text_size=sell.text_size=15;
	}

	// Im Duell verlorenes Schiff: hinfahren und zurückerobern oder im Hafen auslösen.
	void _lost(Var d,Var r)
	{
		int id=(int)r["id"].I,price=SimSquad.ransom(r);
		box(591,484,615,112);
		txt("Die "+r["boat"]+" fährt unter fremder Flagge",606,492,585,30,18,UiInk.PALE,UiInk.title_font);
		paragraph("Der Kapitän kreuzt dort, wo du das Duell verloren hast. Schwäche das Schiff, entere es und besiege ihn. Ein Hafen löst es auch gegen Gold aus.",606,524,585,68,15,UiInk.CREAM);
		txt("Entfernung  "+SimBook.format_distance(r["p"].distance_to(net.view_.me_.p)),596,600,610,32,16,UiInk.AQUA);
		btn(591,640,306,42,"Kurs setzen","compass",fn("_route").bind(r["p"],"Geraubtes Schiff · "+r["boat"]),"primary");
		btn(900,640,306,42,"Auslösen  ·  "+price+" Gold","gold",fn("confirm").bind("Die "+r["boat"].Str+" für "+price+" Gold auslösen?",fn("command").bind("squad",id,30)),"base",false,net.view_.port>=0&&d.gold>=price);
	}
}
}
