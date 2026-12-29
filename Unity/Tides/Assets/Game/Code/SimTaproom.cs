#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Schankraum der Gasthäuser: Grundriss, Hindernisse, Plätze und Gäste. Server, Kamera und Darstellung lesen dieselben Zahlen. Der Raum liegt unsichtbar unter dem Haus (y = DEPTH) und ist überall gleich groß.</summary>
public sealed class SimTaproom : RefCounted
{
	public const long KEEPER=0,PLAYER_A=KEEPER+1,PLAYER_B=PLAYER_A+1,NAVIGATOR=PLAYER_B+1,MINSTREL=NAVIGATOR+1,SERVER=MINSTREL+1,DRINKER_A=SERVER+1,DRINKER_B=DRINKER_A+1,LONER=DRINKER_B+1,LEANER=LONER+1,CHAMPION=LEANER+1,CHALLENGER=CHAMPION+1,FAN=CHALLENGER+1,DANCER_A=FAN+1,DANCER_B=DANCER_A+1,DRUMMER=DANCER_B+1,WATCHER=DRUMMER+1,COMER=WATCHER+1;
	// Haltung 19: Armdrücken. AWAY: der Gast ist gerade nicht im Haus.
	public const long WRESTLE=19,DRUM=20,AWAY=-1;
	public static Var B=>script(typeof(SimBook));
	public const double DEPTH=-30.0;
	// Darunter gilt eine Höhe als "im Schankraum".
	public const double BELOW=-20.0;
	// Traufhöhe, First des offenen Dachstuhls und Boden der Galerie über dem Tresen.
	public const double CEILING=5.2;
	public const double RIDGE=7.8;
	// So hoch darf die Kamera steigen, sonst hängen die Kronleuchter im Bild.
	public const double EYE=3.95;
	public const double LOFT=3.1;
	public static readonly Var GALLERY=Box2(-3.9,-6.6,9.1,3.0);
	public static readonly Var HALF=Vec2(9.0,6.6);
	public static readonly Var DOOR=Vec2(0,6.6);
	public static readonly Var ENTRY=Vec2(0,3.6);
	public static readonly Var BAR=Vec2(0,-2.45);
	public static readonly Var HEARTH=Vec2(-8.4,-0.6);
	public static readonly Var PODIUM=Box2(5.3,-6.6,3.7,3.1);
	public const double PODIUM_H=0.3;
	public static readonly Var DRUMS=Vec2(8.0,-5.0);
	// Tresen, Seiten des Tresens, Kamin, Treppe zur Galerie, Fassstapel, Fass neben der Bühne, Galeriepfosten.
	public static readonly Var BLOCKS=A(Box2(-3.9,-4.15,7.8,0.95),Box2(-3.9,-6.6,0.6,2.5),Box2(3.3,-6.6,0.6,2.5),Box2(-9.0,-2.2,1.35,3.2),Box2(-7.7,-6.6,3.8,1.6),Box2(7.2,4.9,1.8,1.7),Box2(3.9,-6.6,1.4,1.2),Box2(5.0,-3.86,0.26,0.26));
	public static readonly Var STAIR_FOOT=Vec2(-8.3,-5.6);
	// Fass zum Armdrücken: Meister links, Herausforderer rechts. Tanzfläche vor der Bühne.
	public static readonly Var CASK=Vec2(-0.9,0.5);
	public const double CASK_R=0.42;
	public const double CASK_SEAT=0.68;
	public static readonly Var DANCE=Vec2(3.3,0.0);
	public static readonly Var TABLES=A(Vec2(-4.9,3.5),Vec2(5.1,3.1),Vec2(6.9,-0.6),Vec2(-4.4,-0.4));
	public const double TABLE_R=0.78;
	public const double SEAT_R=1.28;
	// Winkel der Hocker je Tisch (Einheitskreis, x nach rechts, y zur Tür).
	public static readonly Var STOOLS=A(A(0.4,2.0,3.5,5.1),A(0.2,1.8,3.3,4.9),A(2.0,3.6,5.0),A(0.5,2.5,5.4));
	public static readonly Var ARMCHAIR=Vec2(-6.5,1.75);
	public const long CAST=18;
	// Feste Gäste: Platznummer der Sitzenden als [Tisch, Hocker].
	public static readonly Var SITTING=D(PLAYER_A,A(0,2),PLAYER_B,A(0,3),DRINKER_A,A(1,0),DRINKER_B,A(1,3),LONER,A(2,0));
	public static readonly Var LIFE=A(A("Ich zapfe hier, seit das Haus steht. Und ich vergesse kein Gesicht und keine offene Rechnung.","Mein Eintopf hat schon Meutereien verhindert. Hunger macht böse, Suppe macht friedlich."),A("Jedes Schiff braucht jemanden, der den Rückweg kennt.","An den Riffen vor Sonnenkai erkennst du, wie tief dein Boot liegt."),A("Vor der Sichelbucht kannst du den Grund durchs Wasser sehen.","Ich zeichne jedes Wrack ein. Wer weiß, was da noch liegt."),A("Ich habe Karten gezeichnet, auf denen noch Drachen wohnten. Die meisten waren keine.","Sieben Spitzen hatte der Sternenkompass. Ich habe ihn einmal gesehen, als er noch ganz war."),A("Ich singe für Kupfer, für Suppe und manchmal nur für den Wind.","Jeder Hafen hat sein Lied. Dieses hier hat drei Strophen zu viel."),A("Vier Krüge in einer Hand, das ist Handwerk. Fünf ist Angeberei. Ich trage fünf.","Die Seeleute erzählen mir alles. Ich verrate nur die Hälfte."),A("Drei Monate auf See, und der erste Schluck schmeckt nach Festland.","Unser Kapitän sagt, wir laufen morgen aus. Das sagt er seit einer Woche."),A("Ich hab einen Kraken gesehen. So nah wie dich jetzt. Er hatte schlechtere Laune.","Wenn der Wind dreht, spüre ich es im Knie. Heute zwickt es."),A("Du hast mich hier nie gesehen. Trink aus und schau aufs Meer.","Ich handle mit Dingen, die vom Schiff gefallen sind. Manche hatten Hilfe beim Fallen."),A("Der Tresen trägt mich besser als meine Beine.","Ich warte auf jemanden. Seit acht Jahren. Gute Suppe hier."),A("Diesen Arm hat noch kein Matrose auf das Fass gedrückt. Setz dich, wenn du dich traust.","Kraft ist nur die Hälfte. Der Rest ist der richtige Augenblick."),A("Morgen gewinne ich. Das sage ich seit dem Frühjahr.","Mein Handgelenk ist blau, aber mein Stolz ist noch ganz."),A("Ich wette nie. Ich schaue nur sehr laut zu.","Letzte Woche ist das Fass umgefallen. Das war ein Abend!"),A("Drei Monate Seegang in den Beinen, da tanzt es sich von allein.","Komm auf die Tanzfläche! Schlechter als mein Vetter kannst du nicht sein."),A("Ich zähle die Schritte mit. Leise. Meistens richtig.","Wer hier tanzt, vergisst die Heuer und das Wetter."),A("Ich trommle auf allem, was hohl ist. Sogar auf Köpfen, wenn es sein muss.","Das Lied hält die Trommel zusammen. Und mich auch."),A("Von hier oben kannst du den ganzen Hafen überblicken.","Mein Zimmer liegt gleich hinter mir. Schlafen kann da keiner."),A("Nur ein Krug, dann muss ich weiter. Das war gestern auch der Plan.","Draußen wird es frisch. Hier drin nie."));
	// Runde der Bedienung: Tresen, Tische, zurück. Hält an jedem Tisch kurz an.
	public static readonly Var ROUND=A(Vec2(-1.9,-2.35),Vec2(-2.65,0.7),Vec2(-3.0,2.6),Vec2(-1.2,2.4),Vec2(2.6,2.2),Vec2(3.4,2.4),Vec2(4.9,1.3),Vec2(5.2,-0.2),Vec2(4.5,-1.75),Vec2(1.6,-1.75));
	public static readonly Var ROUND_STOP=A(5.0,0.0,3.2,0.0,0.0,3.2,0.0,2.8,0.0,0.0);
	// Wer kommt und geht: Weg von der Tür zum Tresen, dort ein Krug, dann wieder hinaus. Dauer der Runde in Sekunden.
	public static readonly Var VISIT=A(Vec2(0.55,6.1),Vec2(1.0,3.0),Vec2(1.0,-1.6),Vec2(0.5,-2.62));
	public const double VISIT_TIME=96.0;
	// Hafen: bis zu dieser Weltzeit sitzt ein Spieler am Fass, der Herausforderer steht solange daneben.
	public static Var taken=D();
	// Die Zeiten bleiben beim Wechsel der Welt stehen. Was weit in der Zukunft liegt, stammt aus einer anderen Welt und zählt nicht.
	public static bool Seated(Var port,Var age){double until=taken.get(port,-1.0).R,now=age.R;return until>now&&until<now+4.0;}
	public const double ROUND_PACE=1.25;
	// Gäste, die an ihrem Platz bleiben und Hindernisse sind.
	public static readonly Var SOLID=A(NAVIGATOR,MINSTREL,LEANER,PLAYER_A,PLAYER_B,DRINKER_A,DRINKER_B,LONER,CHAMPION,CHALLENGER,FAN,DRUMMER);
	public static Var cache=D();

	public SimTaproom()
	{
	}
	public static SimTaproom New()=>new SimTaproom();

	public static Var seat(Var table,Var k)
	{
		table=toint(table);k=toint(k);
		return TABLES[table]+Vector2.RIGHT.rotated(STOOLS[table][k])*SEAT_R;
	}

	// Alle Hocker als [Ort, Blickrichtung zum Tisch, Tisch, Nummer].
	public static Var stools()
	{
		Var @out=A();
		foreach(Var t in Iter(TABLES.size())){
			foreach(Var k in Iter(STOOLS[t].size())){
				Var p=seat(t,k);
				@out.append(A(p,SimBook.heading(p.direction_to(TABLES[t])),t,k));
			}
		}
		return @out;
	}

	// Die Leute im Schankraum eines Hafens. Namen und Gesichter hängen nur vom Hafen ab.
	public static Var people(Var port)
	{
		port=toint(port);
		if(T(cache.has(port)))return cache[port];
		Var rng=(Var)new RandomNumberGenerator();
		rng.seed=port*8191+77;
		Var @out=A();
		Var host=SimBook.innkeeper(port);
		foreach(Var k in Iter(CAST)){
			Var female=rng.randf()<0.5;
			Var title="Gast";
			Var job=SimFolk.SAILOR;
			if(k==KEEPER){
				female=host.begins_with("Wirtin");
				title=(T(female)?((Var)"Wirtin"):((Var)"Wirt"));
				job=SimFolk.COOK;
			}
			else if(k==NAVIGATOR){
				female=false;
				title="Alter Navigator";
				job=SimFolk.ELDER;
			}
			else if(k==MINSTREL){
				title=(T(female)?((Var)"Sängerin"):((Var)"Spielmann"));
				job=SimFolk.MINSTREL;
			}
			else if(k==SERVER){
				title="Bedienung";
				job=SimFolk.WATER;
			}
			else if(In(k,A(PLAYER_A,PLAYER_B)))title=(T(female)?((Var)"Lotsin"):((Var)"Lotse"));
			else if(k==LONER){
				title=(T(female)?((Var)"Schmugglerin"):((Var)"Schmuggler"));
				job=SimFolk.TRADER;
			}
			else if(k==CHAMPION){
				female=false;
				title="Meister im Armdrücken";
				job=SimFolk.SMITH;
			}
			else if(k==CHALLENGER)title=(T(female)?((Var)"Herausforderin"):((Var)"Herausforderer"));
			else if(k==DRUMMER){
				title=(T(female)?((Var)"Trommlerin"):((Var)"Trommler"));
				job=SimFolk.MINSTREL;
			}
			else if(In(k,A(DANCER_A,DANCER_B))){
				// Ein Paar.
				female=k==DANCER_A;
				title=(T(female)?((Var)"Tänzerin"):((Var)"Tänzer"));
			}
			else {title=SimFolk.JOBS[SimFolk.SAILOR][(T(female)?((Var)0):((Var)1))];}
			Var looks=(T(female)?SimFolk.LOOKS_W:SimFolk.LOOKS_M);
			Var look=looks[(rng.randi()%looks.size())].duplicate();
			look[0]=rng.randi()%5;
			look[4]=rng.randi()%8;
			look[5]=(look[4]+1+rng.randi()%6)%8;
			look[2]=A(2,1,0,4,4,1,1,2,0,2,3,1,0,4,2,3,1,0)[k];
			if(k==NAVIGATOR)look=A(1,4,0,0,2,3,2,2);
			if(k==KEEPER)look[3]=2;
			look.append((T(female)?((Var)1):((Var)0)));
			Var name=SimFolk._name(port+3,k*3+1,female);
			if(k==CHAMPION)look[3]=2;
			if(k==KEEPER)name=host.substr(host.find(" ")+1);
			if(k==NAVIGATOR)name=A("Corvin","Isidor","Ambros","Lorenz")[port%4];
			@out.append(D("i",SimFolk.GUEST+k,"name",name,"title",title,"female",female,"job",job,"look",look,"size",rng.randf_range(0.95,1.05),"mood",A(0,3,1,2,2,0,0,3,1,3,3,1,0,3,2,0,1,0)[k],"day",A(),"life",LIFE[k],"room",true));
		}
		cache[port]=@out;
		return @out;
	}

	public static Var person(Var port,Var k)
	{
		port=toint(port);k=toint(k);
		return (k>=0&&k<CAST?people(port)[k]:D());
	}

	public static Var _round(Var age)
	{
		age=tofloat(age);
		Var total=0.0;
		foreach(Var i in Iter(ROUND.size()))total+=ROUND_STOP[i]+ROUND[i].distance_to(ROUND[(i+1)%ROUND.size()])/ROUND_PACE;
		Var t=fposmod(age,total);
		foreach(Var i2 in Iter(ROUND.size())){
			Var from=ROUND[i2];
			Var to=ROUND[(i2+1)%ROUND.size()];
			if(t<ROUND_STOP[i2]){
				Var look=A(Vec2(-1.9,-4.0),TABLES[0],TABLES[0],TABLES[0],TABLES[1],TABLES[1],TABLES[2],TABLES[2],TABLES[2],TABLES[2])[i2];
				return A(from,SimBook.heading(from.direction_to(look)),(i2==0?((Var)SimFolk.TEND):((Var)SimFolk.TALK)));
			}
			t-=ROUND_STOP[i2];
			Var span=from.distance_to(to)/ROUND_PACE;
			if(t<span)return A(from.lerp(to,t/span),SimBook.heading(from.direction_to(to)),SimFolk.WALK);
			t-=span;
		}
		return A(ROUND[0],0.0,SimFolk.IDLE);
	}

	// [Ort im Raum, Blickrichtung, Tätigkeit] eines Gasts zur Weltzeit age.
	public static Var spot(Var port,Var k,Var age)
	{
		port=toint(port);k=toint(k);age=tofloat(age);
		Var beat=age+port*3.7;
		{
			Var t1_=k;
			if(t1_==KEEPER){
				// Am Tresen auf und ab: zapfen, einschenken, polieren.
				Var turn=fposmod(beat,24.0);
				Var from=A(-1.7,0.0,1.6)[toint(turn/8.0)];
				Var to=A(0.0,1.6,-1.7)[toint(turn/8.0)];
				Var part=fposmod(turn,8.0);
				Var step=clampf((part-6.0)/2.0,0.0,1.0);
				Var x=lerpf(from,to,step);
				if(step>0.0&&step<1.0)return A(Vec2(x,-4.85),PI*0.5*signf(to-from),SimFolk.WALK);
				return A(Vec2(x,-4.85),PI,(part<3.4?((Var)SimFolk.TEND):(part<4.6?((Var)SimFolk.TALK):((Var)SimFolk.IDLE))));
			}
			else if(t1_==NAVIGATOR)return A(ARMCHAIR,SimBook.heading(ARMCHAIR.direction_to(Vec2(-7.0,-0.8))),SimFolk.SIT);
			else if(t1_==MINSTREL){
				return A(PODIUM.get_center()+Vec2(-0.15,0.35),SimBook.heading(Vec2(-0.75,0.66)),(fposmod(beat,41.0)>35.0?((Var)SimFolk.IDLE):((Var)SimFolk.STRUM)));
			}
			else if(t1_==SERVER)return _round(beat);
			else if(t1_==CHAMPION)return A(CASK-Vec2(CASK_SEAT,0),SimBook.heading(Vector2.RIGHT),WRESTLE);
			else if(t1_==CHALLENGER){
				if(Seated(port,age))return A(CASK+Vec2(0.55,1.35),SimBook.heading(Vec2(-0.4,-1.0)),SimFolk.CHEER);
				return A(CASK+Vec2(CASK_SEAT,0),SimBook.heading(Vector2.LEFT),WRESTLE);
			}
			else if(t1_==FAN)return A(CASK+Vec2(-0.15,-1.25),SimBook.heading(Vec2(0.1,1.0)),(fposmod(beat,17.0)<6.0?((Var)SimFolk.CHEER):((Var)SimFolk.IDLE)));
			else if(In(t1_,A(DANCER_A,DANCER_B))){
				// Das Paar dreht sich langsam um die Mitte der Tanzfläche.
				Var way=Vector2.RIGHT.rotated(beat*0.45+(t1_==DANCER_A?((Var)0.0):((Var)PI)));
				return A(DANCE+way*0.62,SimBook.heading(-way),SimFolk.CHEER);
			}
			else if(t1_==DRUMMER)return A(DRUMS,SimBook.heading(Vec2(-0.75,0.66)),(fposmod(beat,41.0)>35.0?((Var)SimFolk.SIT):((Var)DRUM)));
			else if(t1_==WATCHER)return A(Vec2(2.55,-3.98),PI,(fposmod(beat*0.11,1.0)<0.5?((Var)SimFolk.IDLE):((Var)SimFolk.TALK)));
			else if(t1_==COMER)return _visit(beat);
			else if(t1_==LEANER){
				return A(Vec2(2.7,-2.62),SimBook.heading(Vec2(-0.8,-0.5)),(fposmod(beat*0.17,1.0)<0.4?((Var)SimFolk.TALK):((Var)SimFolk.IDLE)));
			}
		}
		Var place=SITTING[k];
		Var p=seat(place[0],place[1]);
		return A(p,SimBook.heading(p.direction_to(TABLES[place[0]])),SimFolk.SIT);
	}

	public static Var _visit(Var age)
	{
		Var t=fposmod(tofloat(age)+20.0,VISIT_TIME);
		Var walk=0.0;
		foreach(Var i in Iter(VISIT.size()-1))walk+=VISIT[i].distance_to(VISIT[i+1])/ROUND_PACE;
		Var stay=VISIT_TIME-22.0-walk*2.0;
		if(t>=walk&&t<walk+stay)return A(VISIT[-1],0.0,(fposmod(t,13.0)<5.0?((Var)SimFolk.TALK):((Var)SimFolk.IDLE)));
		Var back=t>=walk;
		Var left=(T(back)?t-walk-stay:t);
		foreach(Var i2 in Iter(VISIT.size()-1)){
			Var from=(T(back)?VISIT[VISIT.size()-1-i2]:VISIT[i2]);
			Var to=(T(back)?VISIT[VISIT.size()-2-i2]:VISIT[i2+1]);
			Var span=from.distance_to(to)/ROUND_PACE;
			if(left<span)return A(from.lerp(to,left/span),SimBook.heading(from.direction_to(to)),SimFolk.WALK);
			left-=span;
		}
		return A(VISIT[0],0.0,AWAY);
	}

	// Armdrücken ohne Spieler: Der Arm schwankt hin und her. Positiv drückt der Meister.
	public static Var tussle(Var age)
	{
		age=tofloat(age);
		return tofloat(clampf(0.42*sin(age*0.9)+0.3*sin(age*2.3+1.0)+0.12*sin(age*7.1),-0.8,0.8));
	}

	public static Var floor_at(Var q)
	{
		return tofloat(DEPTH+(T(PODIUM.has_point(q))?((Var)PODIUM_H):((Var)0.0)));
	}

	// Schiebt einen Kreis aus Wänden, Tresen, Tischen und sitzenden Gästen heraus.
	public static Var resolve(Var port,Var q,Var age)=>resolve(port,q,age,((Var)0.34));
	public static Var resolve(Var port,Var q,Var age,Var radius)
	{
		port=toint(port);age=tofloat(age);radius=tofloat(radius);
		for(long _pass_i=0,_pass_ie=2;_pass_i<_pass_ie;_pass_i++){
			Var pass_i=_pass_i;
			foreach(Var box in Iter(BLOCKS)){
				Var near=q.clamp(box.position_,box.end_);
				Var gap=q.distance_to(near);
				if(gap>=radius)continue;
				if(gap>0.0001)q=near+near.direction_to(q)*radius;
				else{
					// Mitten im Block: zur nächsten Kante hinaus.
					Var @out=A(q.x-box.position_.x,box.end_.x-q.x,q.y-box.position_.y,box.end_.y-q.y);
					Var side=@out.find(@out.min());
					if(side==0)q.x=box.position_.x-radius;
					else if(side==1)q.x=box.end_.x+radius;
					else if(side==2)q.y=box.position_.y-radius;
					else {q.y=box.end_.y+radius;}
				}
			}
			foreach(Var table in Iter(TABLES))q=_round_off(q,table,TABLE_R+radius);
			q=_round_off(q,CASK,CASK_R+radius);
			foreach(Var k in Iter(SOLID))q=_round_off(q,spot(port,k,age)[0],0.32+radius);
			foreach(Var k2 in Iter(A(SERVER,DANCER_A,DANCER_B,COMER))){
				Var where=spot(port,k2,age);
				if(where[2]!=AWAY)q=_round_off(q,where[0],0.24+radius);
			}
			q=q.clamp(-HALF+Vector2.ONE*radius,HALF-Vector2.ONE*radius);
		}
		return q;
	}

	public static Var _round_off(Var q,Var center,Var reach)
	{
		reach=tofloat(reach);
		Var gap=q.distance_to(center);
		if(gap>=reach)return q;
		return center+(gap>0.001?center.direction_to(q):Vector2.DOWN)*reach;
	}

	// Nächster Gast in Reichweite: [Nummer, Abstand] oder leer.
	public static Var nearest(Var port,Var q,Var age,Var reach)
	{
		port=toint(port);age=tofloat(age);reach=tofloat(reach);
		Var best=A();
		foreach(Var k in Iter(CAST)){
			Var where=spot(port,k,age);
			if(k==WATCHER||where[2]==AWAY)continue;
			Var gap=where[0].distance_to(q);
			// Die Bedienung läuft überall herum und soll keinem das Wort abschneiden.
			if(k==KEEPER)gap=INF;
			else if(k==SERVER)gap+=0.7;
			if(gap<reach){
				reach=gap;
				best=A(k,gap);
			}
		}
		return best;
	}

	// Freier Hocker in Reichweite oder leer: [Ort, Blickrichtung, Tisch, Nummer].
	public static Var free_stool(Var q,Var taken)=>free_stool(q,taken,((Var)0.95));
	public static Var free_stool(Var q,Var taken,Var reach)
	{
		reach=tofloat(reach);
		Var best=A();
		foreach(Var s in Iter(stools())){
			if(In(A(s[2],s[3]),SITTING.values()))continue;
			Var busy=false;
			foreach(Var p in Iter(taken)){
				if(s[0].distance_to(p)<0.6)busy=true;
			}
			Var gap=s[0].distance_to(q);
			if(T(busy)||gap>=reach)continue;
			reach=gap;
			best=s;
		}
		return best;
	}
}
}
