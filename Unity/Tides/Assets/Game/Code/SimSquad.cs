#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Eroberte Schiffe: Kommandanten einsetzen, eigene Fahrten mit halber Beute, Geschwader neben dem eigenen Schiff und an Gegner verlorene Schiffe.</summary>
public class SimSquad : SimWharf
{
	// Was ein erobertes Schiff gerade tut.
	public const int HARBOUR=0,TRIPS=1,FLEET=2;
	public const int MOST=5;
	// Eine Fahrt dauert so lange (s). Die Hälfte der Beute kommt danach immer beim Spieler an.
	public const double TRIP=240,SHARE=0.5;
	// Unter diesem Anteil des Rumpfs bleibt ein Schiff im Hafen, bis die Mannschaft es geflickt hat.
	public const double FIT=0.4,MEND=0.004;
	public static readonly Var TASKS=A("Liegt im Hafen","Auf eigener Fahrt","Segelt mit dir");
	public static readonly Var SHIPS=A("Rote Möwe","Seewolf","Nachtigall","Sturmkrähe","Morgenröte","Silberdelfin","Windsbraut","Alte Liebe","Salzfee","Kormoran","Nebelhorn","Goldbarbe","Wellenreiter","Seestern","Eisvogel","Wanderfalke");
	// Drei Anwärter mit verschiedenen Stärken.
	public static readonly Var SKILLS=A("Handelsgespür","Kampferprobt","Kennt jede Strömung");
	public static readonly Var SKILL_TEXT=A("30 % mehr Gold auf Fahrten","Mehr Ware, stärkere Salven","Fahrten dauern ein Viertel kürzer");
	public static readonly Var VOYAGES=A("Kauffahrt","Kaperfahrt","Perlenfahrt","Holzfahrt","Erzfahrt","Schatzfahrt");
	static readonly int[][] CARGO={new[]{5,6,3},new[]{16,9,8},new[]{4,2},new[]{0,9},new[]{1,9},new[]{7,6,5}};
	double beat;

	public SimSquad()
	{
	}
	public static new SimSquad New()=>new SimSquad();

	static int Whole(Var x)=>(int)toint(x).I;
	static double Num(Var x)=>tofloat(x).R;

	// Fehlende Felder alter Spielstände ergänzen.
	public static void adopt(Var d)
	{
		if(!T(d.has("squad")))d["squad"]=A();
		if(!T(d.has("stolen")))d["stolen"]=A();
	}

	public static Var find(Var list,Var id)
	{
		foreach(Var r in Iter(list))if(r["id"]==id)return r;
		return D();
	}

	public static int full(Var r)=>(int)SimBook.HP[r["hull"]].I;
	public static bool fit(Var r)=>Num(r["hp"])>=full(r)*FIT;
	public static double span(Var r)=>TRIP*(r["skill"]==2?0.75:1.0);
	public static int value(Var r)=>Whole(SimBook.COST[r["hull"]])/4+60;
	public static int ransom(Var r)=>Whole(SimBook.COST[r["hull"]])*2/5;

	// Anwärter auf ein Kommando, je Schiff dieselben drei.
	public static Var candidate(Var r,int k)=>SimBook.NAMES[(Whole(r["id"])*5+k*7+Whole(r["hull"])*3)%Whole(SimBook.NAMES.size())];

	// Kurzer Stand für Listen: Auftrag und Restzeit oder Zustand.
	public static string status(Var r)
	{
		int task=Whole(r["task"]);
		if(!fit(r)&&task!=FLEET)return "Wird geflickt · "+(int)System.Math.Round(100.0*Num(r["hp"])/full(r))+" % Rumpf";
		if(task!=TRIPS)return TASKS[task].Str;
		return VOYAGES[r["trip"]].Str+" · zurück in "+System.Math.Max(1,(int)System.Math.Ceiling(Num(r["t"])/60))+" Min.";
	}

	int _next(Var d)
	{
		int id=Whole(d.get("squad_no",0))+1;
		d["squad_no"]=id;
		return id;
	}

	Var _enlist(Var d,Var hull,string name,double part)
	{
		int id=_next(d);
		Var r=D("id",id,"hull",hull,"boat",name,"hp",System.Math.Max(1,(int)System.Math.Round(SimBook.HP[hull].R*part)),"task",FLEET,"chief","","skill",-1,"t",0.0,"trip",0,"trips",0,"gold",0);
		d["squad"].append(r);
		return r;
	}

	// ---------------------------------------------------------------- Sieg und Niederlage im Duell
	// Nach dem gewonnenen Duell gehört das fremde Schiff dem Sieger. Ein zurückerobertes kommt in die eigene Flotte.
	public override Var capture(Var n,Var u)
	{
		if(T(practice))return false;
		Var d=u.d;
		if(T(n.has("debt")))return true;
		if(d["squad"].size()>=MOST){
			note(u.id,"Deine Flotte ist voll. Das Schiff wird geplündert und versenkt.");
			return false;
		}
		Var r=_enlist(d,n.hull_,SHIPS[(Whole(d.get("squad_no",0))+Whole(n.hull_)*3)%Whole(SHIPS.size())].Str,0.6);
		_launch(u,r,n.p,n.yaw);
		mark(u);
		note(u.id,"Die "+r["boat"]+" gehört dir · H   Kommandant einsetzen","award");
		note(u.id,str(r["id"]),"squad");
		return true;
	}

	// Das Duell ist verloren: Der Sieger segelt mit beiden Schiffen davon. Die Jolle ersetzt die Werft kostenlos.
	public override Var forfeit(Var u,Var n)
	{
		if(T(practice)||u.return_ship!=u.id&&u.return_ship!=0)return default;
		Var d=u.d,boat=fleet[u.id];
		int hull=Whole(d.hull_);
		foreach(Var p in Iter(players.values()))if(p.deck==u.id)leave_deck(p);
		if(hull==0){
			spawn_boat(u,d.home);
			d.hp=SimBook.max_hp(d);
			mark(u);
			return note(u.id,"Duell verloren · Der Kapitän nimmt deine Jolle mit. Die Werft stellt dir eine neue.","hurt");
		}
		Var r=D("id",_next(d),"hull",hull,"boat",d.boat,"p",boat.p,"rank",n.rank,"hold",A());
		d.bought.erase(hull);
		int rest=0;
		foreach(Var own in Iter(d.bought))rest=System.Math.Max(rest,Whole(own));
		d.hull_=rest;
		if(!In(rest,d.bought))d.bought.append(rest);
		d.hp=SimBook.max_hp(d);
		// Was nicht in das kleinere Schiff passt, bleibt beim Sieger und kommt mit dem Schiff zurück.
		Var kept=A();
		kept.resize(SimBook.GOODS.size());
		kept.fill(0);
		int over=Whole(SimBook.count(d.hold_))-Whole(SimBook.capacity(d));
		for(int i=0;i<Whole(kept.size())&&over>0;i++){
			int take=System.Math.Min(over,Whole(d.hold_[i]));
			{Var t=d.hold_;t[i]-=take;}
			kept[i]=take;
			over-=take;
		}
		r["hold"]=kept;
		d["stolen"].append(r);
		_thief(u,r);
		spawn_boat(u,d.home);
		mark(u);
		return note(u.id,"Duell verloren · Der Kapitän nimmt die "+r["boat"]+" mit. Hol sie dir zurück! Kurs unter H → Erobert","hurt");
	}

	Var _thief(Var u,Var r)
	{
		Var foe=_spawn(1,r["p"],-1,r["rank"],true);
		foe.hull_=r["hull"];
		foe.life=foe.max_life=SimBook.HP[r["hull"]]/2;
		foe["thief"]=u.uid;
		foe["debt"]=r["id"];
		foe.rage=1;
		return foe;
	}

	// Verlorenes Schiff kehrt zurück, samt der Ladung, die an Bord blieb.
	void _return(Var u,Var id)
	{
		Var d=u.d,r=find(d["stolen"],id);
		if(T(r.is_empty()))return;
		d["stolen"].erase(r);
		for(int i=0;i<Whole(r["hold"].size());i++){Var t=d.prize;t[i]+=r["hold"][i];}
		string name="Die "+r["boat"].Str;
		if(!In(r["hull"],d.bought)){
			d.bought.append(r["hull"]);
			note(u.id,name+" gehört wieder dir · Wechseln im Hafen unter H → Flotte","award");
		}
		else if(d["squad"].size()<MOST){
			_enlist(d,r["hull"],r["boat"].Str,0.6);
			note(u.id,name+" gehört wieder dir und segelt im Geschwader","award");
		}
		else{
			d.gold+=value(r);
			note(u.id,name+" ist verkauft · +"+value(r)+" Gold","loot");
		}
		mark(u);
	}

	public override Var defeat(Var n,Var u)
	{
		base.defeat(n,u);
		if(!T(n.has("debt")))return default;
		foreach(Var p in Iter(players.values()))if(p.uid==n["thief"])_return(p,n["debt"]);
		mobs.erase(n.id);
		return default;
	}

	// ---------------------------------------------------------------- Befehle
	// b: 0 bis 2 Auftrag, 10 bis 12 Kommandant, 20 selbst übernehmen, 21 verkaufen, 30 auslösen.
	public Var squad(Var u,Var id,Var b)
	{
		if(T(practice))return default;
		Var d=u.d;
		int act=Whole(b);
		if(act==30){
			Var lost=find(d["stolen"],id);
			if(T(lost.is_empty()))return default;
			if(world.port_at(u.p)<0)return note(u.id,"Lösegeld nimmt nur ein Hafen an.");
			if(d.gold<ransom(lost))return note(u.id,"Zu wenig Gold.");
			d.gold-=ransom(lost);
			foreach(Var foe in Iter(mobs.values()))if(foe.get("debt",-1)==id&&foe["thief"]==u.uid&&foe.boarded==0)mobs.erase(foe.id);
			_return(u,id);
			return default;
		}
		Var r=find(d["squad"],id);
		if(T(r.is_empty()))return default;
		if(act>=10&&act<13){
			r["chief"]=candidate(r,act-10);
			r["skill"]=act-10;
			note(u.id,r["chief"]+" führt jetzt die "+r["boat"]+" · "+SKILLS[act-10],"award");
		}
		else if(act==20||act==21){
			if(!T(moored(u)))return note(u.id,"Dafür muss dein Schiff im Hafen liegen.");
			if(act==20){
				if(In(r["hull"],d.bought))return note(u.id,"Diese Klasse gehört schon zu deiner Flotte.");
				d.bought.append(r["hull"]);
				note(u.id,"Die "+r["boat"]+" liegt jetzt unter Flotte bereit","award");
			}
			else{
				d.gold+=value(r);
				note(u.id,"Die "+r["boat"]+" ist verkauft · +"+str(value(r))+" Gold","loot");
			}
			d["squad"].erase(r);
			_recall(u.id,r["id"]);
		}
		else if(act>=HARBOUR&&act<=FLEET&&act!=Whole(r["task"])){
			if(act!=HARBOUR&&!fit(r))return note(u.id,"Die "+r["boat"]+" muss erst geflickt werden.");
			if(act==TRIPS){
				if(r["chief"]=="")return note(u.id,"Setze zuerst einen Kommandanten ein.");
				_depart(r);
				note(u.id,r["chief"]+" sticht in See · Die Hälfte der Beute gehört immer dir","award");
			}
			else if(act==FLEET)note(u.id,"Die "+r["boat"]+" schließt sich dir an","award");
			else note(u.id,"Die "+r["boat"]+" läuft den Hafen an");
			r["task"]=act;
		}
		mark(u);
		return default;
	}

	void _depart(Var r)
	{
		r["trip"]=rng.randi()%VOYAGES.size();
		r["t"]=span(r);
	}

	// ---------------------------------------------------------------- Fahrten, einmal je Sekunde
	public Var squad_step(Var u)
	{
		if(T(practice))return default;
		Var d=u.d;
		foreach(Var r_ in Iter(d["squad"])){
			Var r=r_;
			int task=Whole(r["task"]),max=full(r);
			if(task!=FLEET&&Num(r["hp"])<max){
				bool was=fit(r);
				int part=(int)(20*Num(r["hp"])/max);
				r["hp"]=System.Math.Min(max,Num(r["hp"])+max*MEND);
				if(!was&&fit(r))note(u.id,"Die "+r["boat"]+" ist wieder seetüchtig");
				if(part!=(int)(20*Num(r["hp"])/max))mark(u);
			}
			if(task!=TRIPS||!fit(r))continue;
			// Der Client zeigt nur Minuten, also reicht eine Nachricht je Minute.
			double left=Num(r["t"]);
			r["t"]=left-1.0;
			if(System.Math.Ceiling(left/60)!=System.Math.Ceiling((left-1)/60))mark(u);
			if(Num(r["t"])<=0)_deliver(u,r);
		}
		foreach(Var r2 in Iter(d["stolen"]))_haunt(u,r2);
		return default;
	}

	void _deliver(Var u,Var r)
	{
		Var d=u.d;
		int hull=Whole(r["hull"]),skill=Whole(r["skill"]),trip=Whole(r["trip"]);
		int gold=(int)System.Math.Round((70+35*hull)*rng.randf_range(0.8,1.25).R*(skill==0?1.3:1.0));
		int ware=CARGO[trip][(int)(rng.randi()%CARGO[trip].Length).I];
		int goods=4+2*hull+(skill==1?2+hull:0);
		int mine=(int)System.Math.Ceiling(gold*SHARE),part=(int)System.Math.Ceiling(goods*SHARE);
		{Var t=d.prize;t[ware]+=part;}
		r["trips"]=Whole(r["trips"])+1;
		r["gold"]=Whole(r["gold"])+mine;
		d.gold+=mine;
		note(u.id,"Die "+r["boat"]+" · "+VOYAGES[trip]+" beendet · Dein Anteil: "+str(mine)+" Gold und "+str(part)+" "+SimBook.GOODS[ware],"loot");
		_depart(r);
		mark(u);
	}

	// Der Dieb kreuzt dort, wo das Schiff verloren ging, sobald der Besitzer in die Nähe kommt.
	void _haunt(Var u,Var r)
	{
		Var foe=Nil;
		foreach(Var n in Iter(mobs.values()))if(n.get("debt",-1)==r["id"]&&n["thief"]==u.uid)foe=n;
		if(foe!=Nil){
			r["p"]=foe.start_;
			if(foe.boarded==0&&foe.p.distance_to(u.p)>420)mobs.erase(foe.id);
		}
		else if(r["p"].distance_to(u.p)<240&&u.respawn<=0)_thief(u,r);
	}

	// ---------------------------------------------------------------- Geschwader
	Var _launch(Var u,Var r,Var p,Var yaw)
	{
		mob_seq+=1;
		int max=full(r);
		Var e=D("id",-mob_seq,"owner",u.id,"unit",r["id"],"p",p,"y",0.0,"yaw",yaw,"kind",1,"hull",r["hull"],"speed",0.0,"life",System.Math.Max(1,Whole(r["hp"])),"max_life",max,"rank",1,"boarded",0,"hit",0.0,"action",0.0,"cool",3.0,"dest",p,"start",p,"wander",0.0,"leave",0.0);
		escorts[e.id]=e;
		return e;
	}

	Var _escort(Var owner,Var unit)
	{
		foreach(Var e in Iter(escorts.values()))if(e.owner_==owner&&e["unit"]==unit&&e["leave"]<=0)return e;
		return Nil;
	}

	// Ein Begleiter verlässt den Verband und segelt davon.
	void _recall(Var owner,Var unit)
	{
		Var e=_escort(owner,unit);
		if(e!=Nil)e["leave"]=45.0;
	}

	// Freie Stelle hinter dem eigenen Schiff, weit genug weg, dass niemand auftaucht.
	Var _astern(Var boat,Var hull)
	{
		foreach(double far in new[]{125.0,150.0,100.0,75.0})for(int k=0;k<9;k++){
			Var p=boat.p-SimBook.fwd(boat.yaw+(k%2==0?1:-1)*(k+1)/2*0.35)*far;
			if(T(_ship_clear(p,boat.yaw,hull)))return p;
		}
		return Vector2.INF;
	}

	// Platz im Verband: abwechselnd rechts und links, nach hinten gestaffelt. Im Hafen wartet er auf Reede.
	Var _slot(Var boat,Var hull,int i,out bool resting)
	{
		double side=i%2==0?1:-1;
		int port=Whole(world.port_at(boat.p));
		resting=port>=0;
		if(port>=0)return world.dock(port)+Vec2(side*(14+i*11),82+i*6);
		double wide=(SimBook.WIDTH[size_of(boat.id)].R+SimBook.WIDTH[hull].R)*0.5+11;
		return boat.p+Vec2(side*wide,10+i/2*30).rotated(boat.yaw);
	}

	public Var convoy(Var dt)
	{
		if(T(practice))return default;
		beat-=dt.R;
		if(beat<=0){
			beat=0.5;
			foreach(Var e_ in Iter(escorts.values())){
				Var e0=e_;
				if(!In(e0.owner_,players)){escorts.erase(e0.id);continue;}
				Var rec=find(players[e0.owner_].d["squad"],e0["unit"]);
				if(e0["leave"]<=0&&(T(rec.is_empty())||Whole(rec["task"])!=FLEET))e0["leave"]=45.0;
			}
			foreach(Var u in Iter(players.values())){
				if(T(unfinished(u.id)))continue;
				foreach(Var r in Iter(u.d["squad"])){
					if(Whole(r["task"])!=FLEET||_escort(u.id,r["id"])!=Nil)continue;
					Var spot=_astern(fleet[u.id],r["hull"]);
					if(spot!=Vector2.INF)_launch(u,r,spot,fleet[u.id].yaw);
				}
			}
		}
		if(escorts.size()==0)return default;
		var turn=new System.Collections.Generic.Dictionary<long,int>();
		foreach(Var e in Iter(escorts.values())){
			// Verlässt der Besitzer die Welt, segeln seine Schiffe mit.
			if(!In(e.owner_,fleet)){escorts.erase(e.id);continue;}
			long owner=e.owner_.I;
			turn.TryGetValue(owner,out int i);
			turn[owner]=i+1;
			_sail(e,fleet[e.owner_],i,dt);
		}
		return default;
	}

	void _sail(Var e,Var boat,int i,Var dt)
	{
		e.hit=maxf(0.0,e.hit-dt);
		e.action_=maxf(0.0,e.action_-dt);
		e["cool"]-=dt;
		Var gap=boat.p.distance_to(e.p);
		if(e["leave"]>0){
			e["leave"]-=dt;
			if(e["leave"]<=0||gap>190){escorts.erase(e.id);return;}
			_steer(e,SimBook.heading(boat.p.direction_to(e.p)),false,9.0,dt);
			return;
		}
		if(gap>210){
			Var spot=_astern(boat,e.hull_);
			if(spot!=Vector2.INF){e.p=spot;e.yaw=boat.yaw;e.speed=boat.speed;}
			return;
		}
		Var goal=_slot(boat,e.hull_,i,out bool resting);
		// Längsseits zuerst gerade ausrichten und Abstand gewinnen, sonst dreht er in das eigene Schiff.
		Var seat=(e.p-boat.p).rotated(-boat.yaw);
		int mine=Whole(size_of(boat.id));
		double beam=(SimBook.WIDTH[mine].R+SimBook.WIDTH[e.hull_].R)*0.5,body=(SimBook.LENGTH[mine].R+SimBook.LENGTH[e.hull_].R)*0.5;
		double beside=System.Math.Abs(seat.x.R);
		if(System.Math.Abs(seat.y.R)<body+2&&beside<beam+SimBook.LENGTH[e.hull_].R*0.42){
			e.yaw=lerp_angle(e.yaw,boat.yaw,minf(1,dt*(beside<beam+2?2.2:0.8)));
			e.speed=move_toward(e.speed,maxf(0.0,boat.speed*(seat.y>0?0.8:1.1)),dt*2.5);
			Var slide=e.p+SimBook.fwd(e.yaw)*e.speed*dt+Vec2(seat.x>=0?1:-1,0).rotated(boat.yaw)*dt*(beside<beam+2?4.0:1.8);
			if(Open(e,slide,e.yaw,false))e.p=slide;
			if(e["cool"]<=0)_salvo(e,boat);
			return;
		}
		Var way=goal-e.p;
		double left=way.length().R,run=resting?0:System.Math.Max(0,boat.speed.R);
		if(left<7&&run<0.8){
			e.speed=move_toward(e.speed,0.0,dt*2.0);
			if(!resting)e.yaw=lerp_angle(e.yaw,boat.yaw,minf(1,dt*0.4));
			Var glide=e.p+SimBook.fwd(e.yaw)*e.speed*dt;
			if(Open(e,glide,e.yaw,false))e.p=glide;
		}
		else{
			// Dicht am Platz hält er Kurs und Fahrt des Führungsschiffs, weiter weg nimmt er Kurs auf den Platz.
			Var ahead=SimBook.fwd(boat.yaw);
			double along=way.dot(ahead).R;
			bool near=left<30&&run>=0.8;
			Var aim=near?way+ahead*(18+run*2.5):way;
			double pace=near?System.Math.Clamp(run+along*0.35,1.0,run+5):System.Math.Min(15,System.Math.Max(3,run*0.6+left*0.22));
			_steer(e,SimBook.heading(aim),false,pace,dt);
		}
		foreach(Var other in Iter(escorts.values())){
			if(other.id==e.id||other.p.distance_squared_to(e.p)>196)continue;
			Var push=e.p+other.p.direction_to(e.p)*dt*1.6;
			if(Open(e,push,e.yaw,false))e.p=push;
		}
		if(e["cool"]<=0)_salvo(e,boat);
	}

	// Begleiter schießen auf Gegner in der Nähe. Enterbare Schiffe schonen sie, die gehören dem Kapitän.
	void _salvo(Var e,Var boat)
	{
		e["cool"]=0.7;
		if(T(world.safe(e.p)))return;
		Var foe=Nil;
		double best=54;
		foreach(Var n in Iter(mobs.values())){
			if(!In(n.kind,A(1,2,3,6,7))||n.life<=0||n.boarded!=0||n.dive>0||T(world.safe(n.p)))continue;
			if(n.kind==2&&n.rage<=0||n.kind==1&&n.home==1&&n.rage<=0)continue;
			if(In(n.kind,SAILING)&&n.life<=n.max_life*SimBook.GRAPPLE_RATIO)continue;
			double far=n.p.distance_to(e.p).R;
			if(far<best){best=far;foe=n;}
		}
		if(foe==Nil)return;
		Var rec=find(players[e.owner_].d["squad"],e["unit"]);
		double time=System.Math.Max(best,6)/SimBook.BALL_SPEED;
		Var dir=e.p.direction_to(foe.p+SimBook.fwd(foe.yaw)*foe.speed*time).rotated(rng.randf_range(-0.05,0.05));
		int damage=(int)System.Math.Round((8+5*e.hull_.R)*(rec.get("skill",-1)==1?1.35:1.0));
		_round(e.owner_,e.p+dir*2.2,dir,damage,SimBook.BALL_SPEED,time,SimBook.arc_height(time));
		effect("blast",e.p,1.4,SimBook.heading(dir));
		e["cool"]=5.0+rng.randf().R;
	}

	public override Var hurt_escort(Var e,Var damage)
	{
		Var u=players.get(e.owner_,D());
		if(T(u.is_empty())||T(world.safe(e.p)))return default;
		if(T(relaxed))damage=ceili(damage*0.5);
		e.life=maxi(0,e.life-damage);
		e.hit=0.22;
		effect("wood",e.p,1,damage);
		Var r=find(u.d["squad"],e["unit"]);
		if(T(r.is_empty()))return default;
		r["hp"]=e.life;
		if(e.life<=0){
			// Kein Schiff geht so verloren: Es schleppt sich in den Hafen und wird dort geflickt.
			r["hp"]=(int)(full(r)*0.15);
			r["task"]=HARBOUR;
			escorts.erase(e.id);
			effect("smoke",e.p,1.0);
			note(u.id,"Die "+r["boat"]+" ist schwer beschädigt und läuft den Hafen an","hurt");
		}
		mark(u);
		return default;
	}
}
}
